using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class FieldDrop {
    public float x;
    public int kind;
}

public partial class Ashline {
    int species, huntSelection;
    bool huntPage;
    static readonly string[] Creatures={"Лесной шершень","Руинная крыса","Пила-разведчик"};
    static readonly string[] Materials={"Янтарное жало","Изогнутый клык","Шестерня"};
    static readonly string[] Arms={"Янтарная пика","Клыковый нож","Ударный молот"};
    static readonly string[] TrophyIcons={"sting","fang","gear"}, WeaponIcons={"thorn","tusk","breaker"};
    static readonly string[] FramesA={"bee_a","mouse_walk_a","saw_a"}, FramesB={"bee_b","mouse_walk_b","saw_b"};
    static readonly string[] Habitat={"Лес","Разрушенный город","Промзона"};
    static readonly string[] Role={"Длинное древко держит врага на расстоянии.","Короткий замах позволяет быстро атаковать снова.","Тяжёлый удар особенно эффективен против брони пилы."};
    static readonly int[] Vitality={32,45,65}, Strike={8,10,16}, Power={32,26,52}, Metal={1,2,3};
    static readonly float[] Pace={1.85f,2.15f,1.15f}, Warning={.45f,.35f,.85f}, Reach={3.2f,1.9f,2.25f}, Delay={.55f,.24f,.82f};
    int WeaponDamage => world.equipped==0 ? (world.blade?28:12) : Power[world.equipped-1];
    float WeaponReach => world.equipped==0 ? 2 : Reach[world.equipped-1];
    float WeaponDelay => world.equipped==0 ? .35f : Delay[world.equipped-1];
    void PrepareHunt() {
        Array.Resize(ref world.trophies,3);
        Array.Resize(ref world.weapons,3);
        if(world.drops==null) world.drops=new List<FieldDrop>();
        if(world.equipped<0 || world.equipped>3 || (world.equipped>0 && world.weapons[world.equipped-1]==0)) world.equipped=0;
        huntPage=false; huntSelection=0;
    }
    void DropTrophy() {
        world.drops.Add(new FieldDrop{x=enemy,kind=species});
        Tell(Creatures[species]+" повержен · Q подобрать");
    }
    void CollectDrops() {
        for(int i=world.drops.Count-1;i>=0;i--) {
            FieldDrop drop=world.drops[i];
            if(Mathf.Abs(world.x-drop.x)>3.8f || Mathf.Abs(world.y-Ground(drop.x))>1.8f) continue;
            world.trophies[drop.kind]++;
            world.ore++;
            world.drops.RemoveAt(i);
            Tell("+1 "+Materials[drop.kind]+"   ·   +1 металл");
        }
    }
    void DrawHuntWorld() {
        foreach(var drop in world.drops) {
            float x=ScreenX(drop.x);
            if(x<0 || x>960) continue;
            float y=Surface(drop.x)-5+Mathf.Sin(world.time*4)*3;
            Art(TrophyIcons[drop.kind],x,y,32,32);
            if(Mathf.Abs(drop.x-world.x)<=3.8f) Caption(x-12,y-56,50,24,"[Q]",14,"#fff0a8");
        }
        float height=species==0 ? (dashTime>0 ? 3+32*Mathf.Abs(2*dashTime/.48f-1) : 32+Mathf.Sin(world.time*5)*5) : 0;
        float px=ScreenX(enemy), py=Surface(enemy)-height;
        Art((int)(world.time*7)%2==0?FramesA[species]:FramesB[species],px,py,48,42,enemy<world.x);
        Box(px-76,py-83,152,21,new Color(.06f,.12f,.13f,.87f));
        Caption(px-69,py-84,145,24,Creatures[species],13);
        if(world.shelters.Count>0 && Mathf.Abs(world.camp-world.x)>4) {
            bool left=world.camp<world.x;
            Caption(left?18:772,75,177,28,(left?"‹  ":"")+"Лагерь  "+Mathf.RoundToInt(Mathf.Abs(world.camp-world.x))+" м"+(left?"":"  ›"),15,"#fff2bf");
        }
    }
    void DrawHuntPage() {
        bool craft=panel==Panel.Craft;
        Caption(119,149,330,26,craft?"ТРОФЕЙНОЕ ОРУЖИЕ":"ТРОФЕИ И СНАРЯЖЕНИЕ",14,"#ecc984");
        for(int i=0;i<3;i++) {
            int y=183+i*70;
            Box(119,y,333,61,i==huntSelection?Active:Tile);
            if(i==huntSelection) Box(119,y,3,61,Gold);
            Art(craft?WeaponIcons[i]:TrophyIcons[i],152,y+49,40,40);
            Caption(185,y+4,250,29,craft?Arms[i]:Materials[i],18);
            Caption(185,y+32,250,25,craft?Habitat[i]:"В рюкзаке: "+world.trophies[i],13,"#a9c6ba");
            if(Hit(119,y,333,61)) huntSelection=i;
        }
        int n=huntSelection;
        Caption(479,160,355,43,Arms[n],25);
        Caption(479,207,349,60,Role[n],15);
        Caption(479,265,355,27,"Урон "+Power[n]+"   ·   Дальность "+Reach[n].ToString("0.0")+"   ·   "+Delay[n].ToString("0.00")+" с",15,"#f0bd72");
        Caption(479,300,345,25,Materials[n]+"   "+world.trophies[n]+" / 1",16);
        Caption(479,329,345,26,"Металл   "+world.ore+" / "+Metal[n],16);
        bool owned=world.weapons[n]>0, equipped=world.equipped==n+1;
        bool canMake=world.trophies[n]>0 && world.ore>=Metal[n];
        GUI.enabled=owned || (craft && canMake);
        string action=owned?(equipped?"Убрать оружие":"Экипировать"):(!craft?"Создаётся в мастерской":canMake?"Создать и экипировать":"Не хватает материалов");
        if(GUI.Button(new Rect(480,373,342,41),action)) {
            if(!owned) {
                world.trophies[n]--; world.ore-=Metal[n]; world.weapons[n]=1;
            }
            world.equipped=equipped?0:n+1;
        }
        GUI.enabled=true;
    }
}

