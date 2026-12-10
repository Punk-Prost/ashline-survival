using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

[Serializable]
public class Expedition {
    public int seed, wood, ore, food = 2, water = 2, camp;
    public float x, y, health = 100, hunger = 90, thirst = 90, stamina = 100, time;
    public List<int> campfires = new List<int>();
    public int[] trophies, weapons;
    public int equipped;
    public List<FieldDrop> drops;
    public List<int> mapped, markers, powered, fused, recovered;
    public List<Depot> depots;
    public int medicine, radioParts;
    public bool radioFixed, torch;
    public bool indoors, inShelter;
    public float roomX;
    public List<int> searched;
    public bool axe, blade; public int treesFelled, enemiesDefeated;
    public List<int> harvested = new List<int>(), shelters = new List<int>();
}

public partial class Ashline : MonoBehaviour {
    Expedition world;
    bool menu = true, paused;
    float vertical, enemy, enemyHealth, attackDelay, touchDelay, autosave, speed;
    int slot;
    string notice = "";
    string SavePath => Path.Combine(Application.persistentDataPath, "expedition.json");
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() {
        if (!FindAnyObjectByType<Ashline>()) new GameObject("Ashline").AddComponent<Ashline>();
    }
    int Biome(int cell) => Mathf.FloorToInt(Mathf.Repeat(Mathf.Floor(cell / 20f) + world.seed % 3, 3));
    float Ground(float x) => 2 * Mathf.PerlinNoise(x * .16f + 8192, world.seed * .01f);
    bool Node(int i) => i % 2 == 0 && !world.harvested.Contains(i);
    void StartTrip(bool load) {
        try {
            world = load ? JsonUtility.FromJson<Expedition>(File.ReadAllText(SavePath)) : new Expedition { seed = UnityEngine.Random.Range(1,99999) };
            if (world.campfires == null) world.campfires = new List<int>();
            PrepareHunt();
            PrepareJourney();
            if(world.searched==null) world.searched=new List<int>();
            if(world.inShelter && !world.shelters.Contains(Cell)) world.inShelter=false;
            if(world.inShelter) world.indoors=true;
            else if(Biome(Entrance)==0) world.indoors=false;
            searchTime=0;
            if (!load) world.y = Ground(0);
            menu = paused = false; panel = Panel.Closed; hurtFlash = 0;
            vertical = attackDelay = touchDelay = autosave = 0; hits = 0; fallTimer = swing = fallenEnemyTime = 0;
            ResetEnemy();
        } catch (Exception e) { notice = e.Message; }
    }
    void ResetEnemy() {
        int start = Mathf.FloorToInt(world.x/20)*20;
        enemy = world.x-start < 10 ? Mathf.Min(start+19,world.x+14) : Mathf.Max(start,world.x-14);
        species = Biome(Mathf.FloorToInt(enemy));
        enemyHealth = Vitality[species]; windup = 0; touchDelay = 0; dashTime=0;
    }
    void Save() {
        if (world == null) return;
        try {
            File.WriteAllText(SavePath + ".tmp", JsonUtility.ToJson(world));
            if (File.Exists(SavePath)) File.Replace(SavePath + ".tmp",SavePath,null);
            else File.Move(SavePath + ".tmp",SavePath);
            notice = "Мир сохранён";
        } catch (IOException e) { notice = e.Message; }
    }
    void OnApplicationQuit() { Save(); }
    void Update() {
        if (menu) return;
        if (Input.GetKeyDown(KeyCode.Escape)) {
            if (panel != Panel.Closed) { panel = Panel.Closed; return; }
            paused = !paused;
        }
        if (!paused && (Input.GetKeyDown(KeyCode.Tab) || Input.GetKeyDown(KeyCode.I))) TogglePanel(Panel.Bag);
        if (!paused && Input.GetKeyDown(KeyCode.K)) TogglePanel(Panel.Craft);
        if (!paused && JourneyKeys()) return;
        if (panel != Panel.Closed) return;
        if (paused) return;
        if (HandleCabin() || HandleRoom()) return;
        float dt = Time.deltaTime;
        world.time += dt;
        float direction = (Input.GetKey(KeyCode.D) ? 1 : 0) - (Input.GetKey(KeyCode.A) ? 1 : 0);
        bool sprint = direction != 0 && Input.GetKey(KeyCode.LeftShift) && world.stamina > 2;
        if (direction != 0) facing = direction;
        speed = direction * (sprint ? 6 : 3.5f);
        world.stamina = Mathf.Clamp(world.stamina + dt * (sprint ? -10 : 5),0,100);
        if (world.y <= Ground(world.x) + .01f && Input.GetKeyDown(KeyCode.Space)) vertical = 7;
        stridePhase += Mathf.Abs(speed)*dt*3.6f;
        bool airborne = world.y > Ground(world.x)+.04f;
        world.x += speed * dt;
        vertical -= 17 * dt;
        world.y = Mathf.Max(Ground(world.x), world.y + vertical * dt);
        landing=Mathf.Max(0,landing-dt);
        if (world.y <= Ground(world.x)) { if(airborne && vertical < -2) landing=.17f; vertical = 0; }
        world.hunger = Mathf.Max(0,world.hunger - dt * .23f);
        world.thirst = Mathf.Max(0,world.thirst - dt * .34f);
        if (world.hunger == 0 || world.thirst == 0) world.health -= 2 * dt;
        int cell = Mathf.RoundToInt(world.x / 2) * 2;
        swing = Mathf.Max(0, swing - dt);
        fallTimer = Mathf.Max(0, fallTimer - dt);
        fallenEnemyTime = Mathf.Max(0, fallenEnemyTime - dt);
        if (cell != targetCell) { targetCell = cell; hits = 0; }
        if (Input.GetKey(KeyCode.E) && Node(cell) && swing <= 0 && Mathf.Abs(world.y-Ground(cell)) < 1.7f) {
            facing = cell < world.x ? -1 : 1;
            chopping = true; swingLength=swing=.36f;
            if (++hits >= WorkNeeded(cell)) {
                bool tree = IsTree(cell);
                if (tree) { fallCell = cell; fallTimer = .6f; world.treesFelled++; }
                world.harvested.Add(cell);
                world.wood += tree ? 5 : 1;
                world.ore += tree ? 1 : 3;
                world.food++; world.water++;
                Tell(tree ? "+5 древесины · +1 металл" : "+3 металла · +1 древесина");
                hits = 0;
            }
        }
        if (Input.GetKeyDown(KeyCode.C)) Make(0);
        if (Input.GetKeyDown(KeyCode.V)) Make(1);
        if (Input.GetKeyDown(KeyCode.B)) Make(2);
        if (Input.GetKeyDown(KeyCode.G)) Make(3);
        UpdateCamp(cell);
        if (Input.GetKeyDown(KeyCode.Alpha1)) slot = 0;
        if (Input.GetKeyDown(KeyCode.Alpha2)) slot = 1;
        if (Input.GetKeyDown(KeyCode.F)) Consume(slot);
        if (Input.GetKeyDown(KeyCode.Q)) CollectDrops();
        if (Mathf.Abs(enemy-world.x)>22) ResetEnemy();
        bool sheltered=FindRefuge(out int shelter);
        if(sheltered) Withdraw(shelter,dt);
        else if (dashTime<=0 && windup <= 0) enemy = Mathf.MoveTowards(enemy,world.x,dt * Pace[species] * (Night ? 1.35f : 1));
        attackDelay -= dt; touchDelay -= dt;
        if (Input.GetMouseButton(0) && attackDelay <= 0 && swing <= 0) {
            chopping = false; swingLength=swing = Mathf.Min(.32f,WeaponDelay); attackDelay = WeaponDelay;
            if (Mathf.Abs(enemy-world.x)<WeaponReach && Mathf.Abs(world.y-Ground(enemy)) < 1.7f) {
            facing = enemy < world.x ? -1 : 1;
            enemyHealth -= WeaponDamage; attackDelay = WeaponDelay;
            enemy += enemy >= world.x ? 1 : -1;
            if (enemyHealth <= 0) { fallenEnemyX = enemy; fallenEnemyTime = .6f; world.enemiesDefeated++; DropTrophy(); ResetEnemy(); }
            }
        }
        if(!sheltered) TickEnemyStrike(dt);
        else hurtFlash=Mathf.Max(0,hurtFlash-dt);
        if (world.health <= 0) {
            world.x = world.camp; world.y = Ground(world.x); vertical = 0;
            world.health = world.hunger = world.thirst = 85;
            world.wood = world.wood*7/10; world.ore = world.ore*7/10;
            world.food = world.food*7/10; world.water = world.water*7/10; ResetEnemy(); Save();
        }
        autosave += dt;
        if (autosave >= 30 || Input.GetKeyDown(KeyCode.F5)) { Save(); autosave = 0; }
    }
    bool Night => world.time % 180 > 100;
    void Box(float x,float y,float w,float h,Color color) {
        GUI.color = color; GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture); GUI.color = Color.white;
    }
    void OnGUI() {
        GUI.matrix = Matrix4x4.Scale(new Vector3(Screen.width/960f,Screen.height/540f,1));
        if (menu) {
            Box(0,0,960,540,new Color(.08f,.15f,.17f));
            GUI.Label(new Rect(360,152,260,60),"<size=42><b>ASHLINE</b></size>");
            if (GUI.Button(new Rect(360,236,240,42),"Новая экспедиция")) StartTrip(false);
            if (File.Exists(SavePath) && GUI.Button(new Rect(360,290,240,42),"Продолжить")) StartTrip(true);
            GUI.Label(new Rect(200,360,560,40),notice); return;
        }
        if(world.inShelter) DrawCabin(); else if(world.indoors) DrawRoom(); else DrawLandscape();
        int center = Mathf.FloorToInt(world.x);
        Box(0,0,960,66,new Color(.08f,.13f,.14f));
        DrawStatus(center);
        Box(0,472,960,68,new Color(.06f,.12f,.14f,.93f));
        if (world.time < messageUntil) GUI.Box(new Rect(330,84,300,27), notice);
        GUI.Label(new Rect(15,479,935,60),world.inShelter ? "A/D перемещение   •   E у кровати — спать до утра   •   H у ящика — запасы   •   W у двери — выйти   •   F5 сохранить" : world.indoors ? "A/D перемещение     •     Удерживать E у контейнера — обыскать     •     W у двери — выйти     •     F5 сохранить" : "A/D ходьба • Shift бег • Пробел прыжок • держать E — рубить / добывать • F использовать • держать ЛКМ — атаковать • Esc пауза\nTab инвентарь   •   K меню крафта   •   Q подобрать трофей   •   R отдых   •   F5 сохранить");
        if(panel==Panel.Map || panel==Panel.Depot) DrawJourneyPanel();
        else if (panel != Panel.Closed) DrawPack();
        else if(!paused && !world.indoors) Caption(16,70,480,24,AtBase ? "H  •  Ящик и радио     M  •  Карта" : "M  •  Карта и задание",14);
        if (paused && GUI.Button(new Rect(350,230,260,48),"Сохранить и выйти в меню")) { Save(); menu=true; }
    }
}










