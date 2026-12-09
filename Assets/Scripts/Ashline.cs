using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

[Serializable]
public class Expedition {
    public int seed, wood, ore, food = 2, water = 2, camp;
    public float x, y, health = 100, hunger = 90, thirst = 90, stamina = 100, time;
    public bool axe, blade;
    public List<int> harvested = new List<int>(), shelters = new List<int>();
}

public class Ashline : MonoBehaviour {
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
            if (!load) world.y = Ground(0);
            menu = paused = false;
            vertical = attackDelay = touchDelay = autosave = 0;
            ResetEnemy();
        } catch (Exception e) { notice = e.Message; }
    }
    void ResetEnemy() { enemy = world.x + 14; enemyHealth = 40; }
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
        if (Input.GetKeyDown(KeyCode.Escape)) paused = !paused;
        if (paused) return;
        float dt = Time.deltaTime;
        world.time += dt;
        float direction = (Input.GetKey(KeyCode.D) ? 1 : 0) - (Input.GetKey(KeyCode.A) ? 1 : 0);
        bool sprint = direction != 0 && Input.GetKey(KeyCode.LeftShift) && world.stamina > 2;
        speed = direction * (sprint ? 6 : 3.5f);
        world.stamina = Mathf.Clamp(world.stamina + dt * (sprint ? -10 : 5),0,100);
        if (world.y <= Ground(world.x) + .01f && Input.GetKeyDown(KeyCode.Space)) vertical = 7;
        world.x += speed * dt;
        vertical -= 17 * dt;
        world.y = Mathf.Max(Ground(world.x), world.y + vertical * dt);
        if (world.y <= Ground(world.x)) vertical = 0;
        world.hunger = Mathf.Max(0,world.hunger - dt * .23f);
        world.thirst = Mathf.Max(0,world.thirst - dt * .34f);
        if (world.hunger == 0 || world.thirst == 0) world.health -= 2 * dt;
        int cell = Mathf.RoundToInt(world.x / 2) * 2;
        if (Input.GetKeyDown(KeyCode.E) && Node(cell)) {
            world.harvested.Add(cell);
            world.wood += Biome(cell) == 0 ? 4 : 1;
            world.ore += world.axe ? 3 : 1;
            world.food++; world.water++;
        }
        if (Input.GetKeyDown(KeyCode.C) && !world.axe && world.wood >= 2 && world.ore >= 1) {
            world.wood -= 2; world.ore--; world.axe = true;
        }
        if (Input.GetKeyDown(KeyCode.V) && !world.blade && world.ore >= 3) { world.ore -= 3; world.blade = true; }
        if (Input.GetKeyDown(KeyCode.B) && world.wood >= 5 && !world.shelters.Contains(cell)) {
            world.wood -= 5; world.shelters.Add(cell); world.camp = cell;
        }
        if (Input.GetKeyDown(KeyCode.Alpha1)) slot = 0;
        if (Input.GetKeyDown(KeyCode.Alpha2)) slot = 1;
        if (Input.GetKeyDown(KeyCode.F)) {
            if (slot == 0 && world.food > 0) { world.food--; world.hunger = Mathf.Min(100,world.hunger + 30); }
            if (slot == 1 && world.water > 0) { world.water--; world.thirst = Mathf.Min(100,world.thirst + 40); }
        }
        enemy = Mathf.MoveTowards(enemy,world.x,dt * (Night ? 1.8f : 1));
        attackDelay -= dt; touchDelay -= dt;
        if (Input.GetMouseButtonDown(0) && attackDelay <= 0 && Mathf.Abs(enemy-world.x)<2) {
            enemyHealth -= world.blade ? 28 : 12; attackDelay = .35f;
            enemy += enemy >= world.x ? 1 : -1;
            if (enemyHealth <= 0) { world.ore++; ResetEnemy(); }
        }
        if (Mathf.Abs(enemy-world.x)<.8f && Mathf.Abs(world.y-Ground(enemy))<1 && touchDelay<=0) {
            world.health -= 10; touchDelay = 1.3f;
        }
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
        Box(0,0,960,540,Night ? new Color(.09f,.13f,.22f) : new Color(.58f,.72f,.72f));
        int center = Mathf.FloorToInt(world.x);
        for(int i=center-22;i<=center+22;i++) {
            float x=480+(i-world.x)*24, y=400-Ground(i)*24;
            int b=Biome(i);
            if(i%4==0) Box(x,y-65-b*12,63,110,new Color(.3f,.4f,.43f));
            Box(x,y,25,540-y,new Color(.23f,.21f,.18f));
            Box(x,y,25,5,b==0 ? new Color(.32f,.48f,.27f) : new Color(.58f,.44f,.32f));
            if(Node(i)) {
                Box(x-4,y-24,8,24,new Color(.37f,.26f,.18f));
                Box(x-10,y-32,20,16,b==0 ? new Color(.18f,.4f,.26f) : new Color(.58f,.39f,.22f));
            }
            if(world.shelters.Contains(i)) {
                Box(x-22,y-47,44,47,new Color(.5f,.32f,.19f)); Box(x-27,y-50,54,7,Color.gray); Box(x-6,y-26,12,26,Color.black);
            }
        }
        float py=400-world.y*24;
        Box(472,py-31,16,22,new Color(.89f,.59f,.21f)); Box(474,py-42,12,12,new Color(.8f,.68f,.52f));
        float stride=Mathf.Abs(speed)>.1f ? Mathf.Sin(world.time*14)*3 : 0;
        Box(472+stride,py-10,6,10,Color.black); Box(482-stride,py-10,6,10,Color.black);
        Box(468+(enemy-world.x)*24,378-Ground(enemy)*24,24,22,new Color(.58f,.2f,.22f));
        Box(0,0,960,66,new Color(.08f,.13f,.14f));
        GUI.Label(new Rect(16,6,940,24),$"ASHLINE     {new string[]{"Лес","Разрушенный город","Промзона"}[Biome(center)]}    {(Night?"Ночь":"День")}     Здоровье {world.health:0}    Сытость {world.hunger:0}    Вода {world.thirst:0}    Силы {world.stamina:0}");
        GUI.Label(new Rect(16,32,940,28),$"Древесина {world.wood}    Металл {world.ore}    [1] Еда {world.food}    [2] Вода {world.water}    Выбрано: {(slot==0?"еда":"вода")}    Топор {(world.axe?"✓":"—")}    Клинок {(world.blade?"✓":"—")}");
        GUI.Label(new Rect(15,479,935,60),"A/D ходьба • Shift бег • Пробел прыжок • E собрать • F использовать • ЛКМ удар • Esc пауза\nC топор (2 дерева + металл) • V клинок (3 металла) • B убежище (5 дерева) • F5 сохранить");
        if (paused && GUI.Button(new Rect(350,230,260,48),"Сохранить и выйти в меню")) { Save(); menu=true; }
    }
}
