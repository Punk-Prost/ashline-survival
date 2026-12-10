using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class Depot {
    public int cell;
    public int[] stock=new int[7];
}
public partial class Ashline {
    static readonly string[] SiteTitles={"Квартиры","Аптека","Продуктовый магазин","Грузовой склад","Ремонтный цех"};
    static readonly string[,] CacheNames={{"Буфет","Электропроводка"},{"Аптечка","Запас растворов"},{"Прилавок","Холодильник"},{"Стеллаж","Аккумуляторный отсек"},{"Щитовая","Радиомастерская"}};
    static readonly string[] Cargo={"Древесина","Металл","Провизия","Вода","Жало","Клык","Шестерня"};
    static readonly string[] Parts={"Провод · квартиры","Аккумулятор · склад","Радиодеталь · цех"};
    int mapCenter;
    float dashTime,dashDirection;
    bool dashHit;
    Texture2D beam;
    bool AtBase => !world.indoors && world.shelters.Contains(Cell);
    int Site(int door) {
        int cycle=Mathf.FloorToInt(door/60f);
        return Biome(door)==1 ? (cycle%3+3)%3 : 3+(cycle%2+2)%2;
    }
    bool NeedsPower => Site(Entrance)==4 && !world.powered.Contains(Entrance);
    void PrepareJourney() {
        world.mapped=world.mapped??new List<int>(); world.markers=world.markers??new List<int>();
        world.powered=world.powered??new List<int>(); world.fused=world.fused??new List<int>();
        world.recovered=world.recovered??new List<int>(); world.depots=world.depots??new List<Depot>();
        mapCenter=Entrance;
    }
    bool JourneyKeys() {
        if(!world.mapped.Contains(Entrance)) world.mapped.Add(Entrance);
        if(Input.GetKeyDown(KeyCode.M)){mapCenter=Entrance;TogglePanel(Panel.Map);return true;}
        if((AtBase || AtCabinChest) && Input.GetKeyDown(KeyCode.H)){TogglePanel(Panel.Depot);return true;}
        if(panel!=Panel.Closed) return false;
        if(Input.GetKeyDown(KeyCode.L)) world.torch=!world.torch;
        if(Input.GetKeyDown(KeyCode.J) && world.medicine>0 && world.health<100) {
            world.medicine--; world.health=Mathf.Min(100,world.health+40);Tell("Аптечка: +40 здоровья");
        }
        return false;
    }
    int PartAt(int site) => site==0?1:site==3?2:site==4?4:0;
    bool CanSearch(int station) {
        if(!world.searched.Contains(Entrance+station)) return true;
        if(station==0 && NeedsPower && !world.fused.Contains(Entrance)) return true;
        return station==1 && PartAt(Site(Entrance))!=0 && !world.recovered.Contains(Entrance) && !world.radioFixed;
    }
    void SearchSite(int station) {
        int site=Site(Entrance);
        string result="";
        if(!world.searched.Contains(Entrance+station)) {
            world.searched.Add(Entrance+station);
            if(site==1){if(station==0){world.medicine+=2;result="Аптечки +2 (J)";}else{world.water+=3;result="Вода +3";}}
            else if(site==2){if(station==0){world.food+=5;result="Провизия +5";}else{world.water+=4;result="Вода +4";}}
            else if(site==0){if(station==0){world.food+=3;result="Провизия +3";}else{world.water+=2;world.wood++;result="Вода +2, древесина +1";}}
            else {int amount=station==0?4:2;world.ore+=amount;result="Металл +"+amount;if(site==4 && station==1)world.trophies[2]++;}
        }
        if(site==4 && station==0 && !world.fused.Contains(Entrance)){world.fused.Add(Entrance);result+=" · Предохранитель";}
        int bit=PartAt(site);
        if(station==1 && bit!=0 && !world.radioFixed && !world.recovered.Contains(Entrance)){
            world.recovered.Add(Entrance);world.radioParts|=bit;result+=" · "+Parts[bit==1?0:bit==2?1:2].Split('·')[0];
        }
        Tell(result.Trim(' ','·'));
    }
    void ElectricControls(){
        if(NeedsPower && Mathf.Abs(world.roomX-470)<65 && Input.GetKeyDown(KeyCode.P)){
            if(world.fused.Contains(Entrance)){world.powered.Add(Entrance);Tell("Питание включено. Секция открыта");}
            else Tell("Предохранитель в щитовой слева");
        }
    }
    void DrawSiteFeatures(){
        int site=Site(Entrance);
        if(site==1){
            Box(428,197,52,53,new Color(.22f,.42f,.35f));Box(449,203,10,40,Color.white);Box(434,218,40,10,Color.white);
        } else if(site==2 || site==3) {
            for(int k=0;k<5;k++) Art(site==2?"canteen":"block_planks",195+k*73,299,site==2?22:43,35);
        }
        if(NeedsPower){Box(522,188,23,222,Ink);for(int i=0;i<9;i++)Box(524,197+i*23,19,5,Gold);}
    }
    void DrawLighting(){
        if(!NeedsPower) return;
        if(!world.torch)Box(60,159,840,300,new Color(.025f,.045f,.06f,.83f));
        else {
            if(beam==null){
                beam=new Texture2D(128,64,TextureFormat.RGBA32,false);beam.wrapMode=TextureWrapMode.Clamp;
                for(int y=0;y<64;y++)for(int x=0;x<128;x++){
                    float d=new Vector2((x-64)/44f,(y-32)/27f).magnitude;
                    beam.SetPixel(x,y,new Color(.025f,.045f,.06f,.83f*Mathf.SmoothStep(0,1,d)));
                }
                beam.Apply();
            }
            float center=world.roomX+facing*50;
            GUI.DrawTextureWithTexCoords(new Rect(60,159,840,300),beam,new Rect(.5f+(60-center)/430f,.5f+(365-459)/260f,840/430f,300/260f));
        }
        Caption(70,124,814,28,Mathf.Abs(world.roomX-470)<65?"P  •  Установить предохранитель в щиток":"L  •  Фонарь     /     Обыщите щитовую и включите питание у перегородки",14,"#efd193");
    }
    void EnemyManeuver(float dt) {
        if(dashTime>0){
            float duration=species==0?.48f:species==1?.25f:.8f;
            float step=Mathf.Min(dt,dashTime);
            float previous=enemy;
            enemy+=dashDirection*(species==0?8:species==1?13:9)*step;
            dashTime-=dt;
            float height=species==0?1.55f*Mathf.Abs(2*Mathf.Clamp01(dashTime/duration)-1):0;
            float dx=Mathf.Abs(world.x-Mathf.Clamp(world.x,Mathf.Min(previous,enemy),Mathf.Max(previous,enemy)));
            if(!dashHit && dx<.9f && Mathf.Abs(world.y-Ground(enemy)-height)<1){
                world.health=Mathf.Max(0,world.health-Strike[species]);hurtFlash=.55f;dashHit=true;
            }
            if(dashTime<=0)touchDelay=species==2?1.8f:1.1f;
            return;
        }
        if(windup>0){
            windup-=dt;
            if(windup<=0){dashTime=species==0?.48f:species==1?.25f:.8f;dashHit=false;}
        } else if(touchDelay<=0 && Mathf.Abs(enemy-world.x)<(species==2?5:species==0?3:2.4f)){
            dashDirection=enemy>world.x?-1:1;windup=Warning[species];
        }
    }
    void DrawJourneyPanel(){
        Box(0,0,960,540,new Color(.02f,.04f,.04f,.7f));Box(68,77,824,389,Ink);Box(68,77,824,3,Gold);
        bool map=panel==Panel.Map;
        Caption(92,89,600,44,map?"Карта разведки":"Запасы убежища",27);
        if(GUI.Button(new Rect(784,95,85,30),"Закрыть"))panel=Panel.Closed;
        if(map)DrawDistrictMap();else DrawDepot();
        Box(93,348,773,1,Active);
        Caption(95,358,745,27,world.radioFixed?"Радио работает · сигнал передан":"Первая экспедиция  /  Починить радио в убежище",18,"#eac887");
        for(int i=0;i<3;i++)Caption(96+i*255,394,247,32,((world.radioParts&(1<<i))!=0?"✓  ":"○  ")+Parts[i],15);
        if(!map && !world.radioFixed){
            GUI.enabled=world.radioParts==7;
            if(GUI.Button(new Rect(595,425,266,30),"Собрать и включить радио")){world.radioFixed=true;Save();}
            GUI.enabled=true;
        }
    }
    void DrawDistrictMap(){
        if(GUI.Button(new Rect(93,151,40,33),"‹"))mapCenter-=60;
        if(GUI.Button(new Rect(826,151,40,33),"›"))mapCenter+=60;
        for(int i=-2;i<=2;i++){
            int door=mapCenter+i*20,x=141+(i+2)*135;
            bool known=world.mapped.Contains(door);
            Box(x,143,129,135,known?Active:Tile);
            if(door==Entrance)Box(x,143,129,3,Gold);
            if(!known){Caption(x+9,187,111,44,"Не разведано",14);continue;}
            int biome=Biome(door);
            Caption(x+7,153,116,30,Habitat[biome],13);
            Caption(x+7,183,117,52,biome==0?"Лесная тропа":SiteTitles[Site(door)],15);
            int count=(world.searched.Contains(door)?1:0)+(world.searched.Contains(door+1)?1:0);
            string state=biome==0?"":count+" / 2";
            Caption(x+7,233,119,28,(door==Entrance?"Вы здесь  ":"")+state,13,"#efce8c");
            if(GUI.Button(new Rect(x,282,129,27),world.markers.Contains(door)?"Снять метку":"Отметить")){
                if(!world.markers.Remove(door))world.markers.Add(door);
            }
        }
        Caption(95,317,740,27,"Золотая линия — текущий район. Счётчик показывает обысканные контейнеры.",14);
    }
    void DrawDepot(){
        Depot box=world.depots.Find(item=>item.cell==Cell);
        if(box==null){box=new Depot{cell=Cell};world.depots.Add(box);}
        for(int i=0;i<7;i++){
            int x=96+(i%4)*192,y=144+(i/4)*86;
            int carried=i<4?Count(i):world.trophies[i-4];
            Caption(x,y,183,29,Cargo[i]+"   "+carried+" / "+box.stock[i],15);
            GUI.enabled=carried>0;
            if(GUI.Button(new Rect(x,y+32,81,28),"Положить"))MoveCargo(box,i,1);
            GUI.enabled=box.stock[i]>0;
            if(GUI.Button(new Rect(x+84,y+32,82,28),"Забрать"))MoveCargo(box,i,-1);
            GUI.enabled=true;
        }
        Caption(96,316,720,24,"Количество: рюкзак / ящик. Запасы остаются в этом убежище.",14);
    }
    void MoveCargo(Depot box,int id,int amount){
        box.stock[id]+=amount;
        switch(id){
            case 0:world.wood-=amount;break;case 1:world.ore-=amount;break;
            case 2:world.food-=amount;break;case 3:world.water-=amount;break;
            default:world.trophies[id-4]-=amount;break;
        }
    }
}

