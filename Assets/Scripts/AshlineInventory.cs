using UnityEngine;

public partial class Ashline {
    enum Panel { Closed, Bag, Craft }
    Panel panel;
    int selectedItem, selectedRecipe;
    float windup, hurtFlash;
    static readonly string[] Titles = {"Древесина","Металл","Провизия","Вода","Топор","Клинок","Убежище","Костёр"};
    static readonly string[] Icons = {"block_planks","rock","mushroom_red","canteen","hatchet","knife","cabin","campfire"};
    static readonly string[] Notes = {
        "Строительный материал для инструментов, убежища и костра.",
        "Нужен для лезвий и очага. Добывается из камней.",
        "Одна порция восстанавливает 30 сытости. Нужна для отдыха у огня.",
        "Один глоток восстанавливает 40 единиц воды.",
        "Срубает дерево за два удара. Используется автоматически при рубке.",
        "Увеличивает урон в ближнем бою до 28. Используется при атаке.",
        "Станет точкой возрождения. Размещается там, где стоит герой.",
        "Позволяет лечиться за провизию. Размещается у своего убежища."
    };
    static readonly int[] WoodCost = {2,0,5,3}, OreCost = {1,3,0,1};
    static readonly Color Ink = new Color(.075f,.12f,.13f), Tile = new Color(.13f,.20f,.21f),
        Active = new Color(.19f,.31f,.30f), Gold = new Color(.95f,.72f,.36f);
    int Cell => Mathf.RoundToInt(world.x/2)*2;
    void TogglePanel(Panel next) { panel = panel == next ? Panel.Closed : next; }
    int Count(int id) {
        switch(id) {
            case 0: return world.wood; case 1: return world.ore;
            case 2: return world.food; case 3: return world.water;
            case 4: return world.axe ? 1 : 0; default: return world.blade ? 1 : 0;
        }
    }
    void Consume(int quickSlot) {
        if (quickSlot == 0 && world.food > 0 && world.hunger < 100) {
            world.food--; world.hunger = Mathf.Min(100,world.hunger+30);
        }
        if (quickSlot == 1 && world.water > 0 && world.thirst < 100) {
            world.water--; world.thirst = Mathf.Min(100,world.thirst+40);
        }
    }
    string Blocked(int recipe) {
        if (world.indoors && recipe>=2) return "Строительство доступно снаружи";
        if ((recipe==0 && world.axe) || (recipe==1 && world.blade)) return "Уже в рюкзаке";
        if (recipe==2 && world.shelters.Contains(Cell)) return "Здесь уже есть убежище";
        if (recipe==3 && world.campfires.Contains(Cell)) return "Костёр уже построен";
        if (recipe==3 && !world.shelters.Contains(Cell)) return "Нужно своё убежище";
        if (world.wood<WoodCost[recipe] || world.ore<OreCost[recipe]) return "Не хватает материалов";
        return "";
    }
    void Make(int recipe) {
        string reason=Blocked(recipe);
        if (reason.Length>0) { Tell(reason); return; }
        world.wood-=WoodCost[recipe]; world.ore-=OreCost[recipe];
        switch(recipe) {
            case 0: world.axe=true; break;
            case 1: world.blade=true; break;
            case 2: world.shelters.Add(Cell); world.camp=Cell; break;
            case 3: world.campfires.Add(Cell); break;
        }
        Tell("Готово: "+Titles[4+recipe]);
    }
    void TickEnemyStrike(float dt) {
        hurtFlash=Mathf.Max(0,hurtFlash-dt);
        bool inReach=Mathf.Abs(enemy-world.x)<1.5f && Mathf.Abs(world.y-Ground(enemy))<1.05f;
        if(windup>0) {
            windup-=dt;
            if(windup<=0) {
                touchDelay=1.15f;
                if(inReach) {world.health=Mathf.Max(0,world.health-Strike[species]); hurtFlash=.55f;}
            }
        } else if(inReach && touchDelay<=0) windup=Warning[species];
    }
    void Caption(float x,float y,float w,float h,string label,int size=15,string color="#e6efdf") {
        GUI.Label(new Rect(x,y,w,h),"<size="+size+"><color="+color+">"+label+"</color></size>");
    }
    bool Hit(float x,float y,float w,float h) => GUI.Button(new Rect(x,y,w,h),"",GUIStyle.none);
    void DrawStatus(int center) {
        Art("character_beige_idle",31,55,40,45);
        Caption(55,4,230,25,"ЗДОРОВЬЕ  "+Mathf.CeilToInt(world.health)+" / 100",15);
        Box(58,32,180,12,Tile); Box(58,32,1.8f*Mathf.Clamp(world.health,0,100),12,hurtFlash>0?Color.white:new Color(.86f,.31f,.30f));
        Caption(270,7,350,26,"Сытость  "+(int)world.hunger+"      Вода  "+(int)world.thirst+"      Силы  "+(int)world.stamina);
        Caption(270,31,300,24,new string[]{"Лес","Разрушенный город","Промзона"}[Biome(center)]+"   /   "+(Night?"Ночь":"День"),13,"#9cb4b0");
        if(GUI.Button(new Rect(665,15,130,36),"Рюкзак  [Tab]") && !paused) TogglePanel(Panel.Bag);
        if(GUI.Button(new Rect(803,15,140,36),"Крафт  [K]") && !paused) TogglePanel(Panel.Craft);
        if(hurtFlash>0) {
            Box(0,66,960,405,new Color(.83f,.12f,.08f,hurtFlash*.35f));
            Caption(499,302,60,35,"−"+Strike[species],22,"#fff1df");
        }
    }
    void DrawPack() {
        Box(0,0,960,540,new Color(.02f,.04f,.045f,.70f));
        Box(94,74,772,388,Ink); Box(94,74,772,3,Gold);
        Caption(119,90,280,42,panel==Panel.Bag?"Рюкзак":"Мастерская",29);
        if(GUI.Button(new Rect(534,94,105,31),"Инвентарь")) panel=Panel.Bag;
        if(GUI.Button(new Rect(645,94,100,31),"Рецепты")) panel=Panel.Craft;
        if(GUI.Button(new Rect(754,94,89,31),"Закрыть")) {panel=Panel.Closed;return;}
        Box(118,140,724,1,Active);
        if(GUI.Button(new Rect(688,429,153,25), huntPage ? "‹  Основное" : (panel==Panel.Bag ? "Трофеи и оружие  ›" : "Трофейное оружие  ›"))) huntPage=!huntPage;
        if(huntPage) DrawHuntPage(); else if(panel==Panel.Bag) DrawInventory(); else DrawRecipes();
    }
    void DrawInventory() {
        Caption(119,150,400,24,"ПРЕДМЕТЫ",13,"#9cb4b0");
        for(int i=0;i<6;i++) {
            int x=119+i%3*117,y=181+i/3*115;
            Box(x,y,109,105,i==selectedItem?Active:Tile);
            if(i==selectedItem) Box(x,y,109,3,Gold);
            Art(Icons[i],x+54,y+62,43,45);
            Caption(x+6,y+66,100,24,Titles[i],14);
            Caption(x+76,y+4,33,23,"×"+Count(i),13);
            if(Hit(x,y,109,105)) selectedItem=i;
        }
        int id=selectedItem;
        Caption(500,166,320,45,Titles[id],27);
        Caption(500,217,316,83,Notes[id]);
        Caption(500,302,300,32,"В наличии    "+Count(id),17,"#f0bd72");
        if(id==2 || id==3) {
            GUI.enabled=Count(id)>0 && (id==2?world.hunger:world.thirst)<100;
            if(GUI.Button(new Rect(501,362,280,40),id==2?"Съесть одну порцию":"Выпить воду")) { slot=id-2; Consume(slot); }
            GUI.enabled=true;
        }
    }
    void DrawRecipes() {
        Caption(119,150,340,25,"РЕЦЕПТЫ",13,"#9cb4b0");
        for(int i=0;i<4;i++) {
            int y=179+i*58;
            Box(119,y,331,51,i==selectedRecipe?Active:Tile);
            if(i==selectedRecipe) Box(119,y,3,51,Gold);
            Art(Icons[i+4],151,y+43,36,36);
            Caption(182,y+11,218,29,Titles[i+4],18);
            if(Hit(119,y,331,51)) selectedRecipe=i;
        }
        int r=selectedRecipe;
        Caption(481,161,351,42,Titles[r+4],27);
        Caption(481,212,345,63,Notes[r+4]);
        Caption(481,279,350,25,"МАТЕРИАЛЫ  /  ЕСТЬ И НУЖНО",13,"#9cb4b0");
        int row=0;
        if(WoodCost[r]>0) Caption(481,305+row++*25,335,25,"Древесина     "+world.wood+" / "+WoodCost[r],16,world.wood>=WoodCost[r]?"#cae0cb":"#ffab93");
        if(OreCost[r]>0) Caption(481,305+row*25,335,25,"Металл            "+world.ore+" / "+OreCost[r],16,world.ore>=OreCost[r]?"#cae0cb":"#ffab93");
        string reason=Blocked(r);
        GUI.enabled=reason.Length==0;
        if(GUI.Button(new Rect(482,373,340,41),reason.Length>0?reason:(r<2?"Создать":"Построить здесь"))) Make(r);
        GUI.enabled=true;
    }
}


