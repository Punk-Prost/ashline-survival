using UnityEngine;

public partial class Ashline {
    int Entrance => Mathf.FloorToInt(world.x/20)*20+10;
    int District => Biome(Entrance);
    string DistrictSky => District==1 ? "sky-city" : District==2 ? "sky-mill" : "background_color_trees";
    string SiteName => District==1 ? "Заброшенный дом" : "Сборочный цех";
    bool AtEntrance => District!=0 && Mathf.Abs(world.x-Entrance)<1.6f && Mathf.Abs(world.y-Ground(world.x))<1;
    static readonly float[] Stations={310,660};
    float searchTime;
    int searching=-1;
    void DrawFronts(int center) {
        int first=Mathf.FloorToInt((center-30)/20f)*20+10;
        for(int door=first;door<center+32;door+=20) {
            int type=Biome(door);
            if(type!=0) Art(type==1?"ruin-front":"mill-front",ScreenX(door),Surface(door)+4,type==1?287:357,type==1?188:224);
        }
    }
    int StationNear() {
        for(int i=0;i<Stations.Length;i++) if(Mathf.Abs(world.roomX-Stations[i])<64) return i;
        return -1;
    }
    bool HandleRoom() {
        if(!world.indoors) {
            if(!AtEntrance || !Input.GetKeyDown(KeyCode.W)) return false;
            world.indoors=true; world.roomX=108; world.x=Entrance; world.y=Ground(world.x);
            vertical=0; speed=0; searchTime=0; searching=-1;
            return true;
        }
        float dt=Time.deltaTime;
        world.time+=dt;
        speed=(Input.GetKey(KeyCode.D)?1:0)-(Input.GetKey(KeyCode.A)?1:0);
        if(speed!=0) facing=speed;
        world.roomX=Mathf.Clamp(world.roomX+speed*195*dt,95,852);
        if(world.roomX<153 && Input.GetKeyDown(KeyCode.W)) {
            world.indoors=false; searchTime=0; speed=0; return true;
        }
        int station=StationNear();
        if(station!=searching) {searchTime=0; searching=station;}
        if(station>=0 && !world.searched.Contains(Entrance+station) && Input.GetKey(KeyCode.E)) {
            searchTime+=dt;
            if(searchTime>=1) {
                world.searched.Add(Entrance+station);
                if(District==1) {
                    if(station==0){world.food+=3; Tell("Найдено: 3 порции провизии");}
                    else {world.water+=2; world.wood++; Tell("Найдено: 2 воды и 1 древесина");}
                } else {
                    if(station==0){world.ore+=4; Tell("Найдено: 4 металла");}
                    else {world.ore+=2; world.trophies[2]++; Tell("Найдено: шестерня и 2 металла");}
                }
                searchTime=0;
            }
        } else searchTime=0;
        autosave+=dt;
        if(autosave>=30 || Input.GetKeyDown(KeyCode.F5)){Save();autosave=0;}
        return true;
    }
    void DrawRoom() {
        Box(0,64,960,412,Ink);
        Art(District==1?"room-city":"room-mill",480,459,840,300);
        Caption(69,86,460,46,SiteName,28);
        int done=(world.searched.Contains(Entrance)?1:0)+(world.searched.Contains(Entrance+1)?1:0);
        Caption(682,104,230,24,"Обыскано   "+done+" / 2",16,"#edd39b");
        int near=StationNear();
        for(int i=0;i<Stations.Length;i++) {
            float x=Stations[i];
            bool empty=world.searched.Contains(Entrance+i);
            Art(District==1?"block_planks":"block_strong_empty",x,410,51,40);
            string title=District==1?(i==0?"Буфет":"Кладовая"):(i==0?"Ящик деталей":"Ремонтный шкаф");
            Box(x-77,315,154,25,Ink);
            Caption(x-70,315,141,24,empty?"Обыскано":title,14,empty?"#9caeaa":"#f6d592");
        }
        Art("character_beige_"+(speed==0?"idle":((int)(world.time*8)%2==0?"walk_a":"walk_b")),world.roomX,414,50,62,facing<0);
        if(world.roomX<153) GUI.Box(new Rect(65,420,155,25),"W  •  На улицу");
        if(near>=0 && !world.searched.Contains(Entrance+near)) {
            GUI.Box(new Rect(Stations[near]-92,420,184,25),"Удерживать E  •  Обыск");
            Box(Stations[near]-85,446,170*searchTime,4,Gold);
        }
    }
}
