using UnityEngine;
using System.Collections.Generic;

public partial class Ashline {
    readonly Dictionary<string,Texture2D> art = new Dictionary<string,Texture2D>();
    float facing = 1, swing, fallTimer, fallenEnemyX, fallenEnemyTime, messageUntil;
    int hits, targetCell, fallCell;
    bool chopping;
    void Awake() {
        foreach (var image in Resources.LoadAll<Texture2D>("AshArt")) art.Add(image.name,image);
    }
    bool IsTree(int cell) => cell % 6 == 0 && Biome(cell)==0;
    int WorkNeeded(int cell) => IsTree(cell) ? (world.axe ? 2 : 4) : 2;
    void Tell(string message) { notice = message; messageUntil = world.time + 2; }
    void Art(string name,float x,float bottom,float w,float h,bool mirror=false) {
        var rect = new Rect(x-w/2,bottom-h,w,h);
        GUI.DrawTextureWithTexCoords(rect,art[name], mirror ? new Rect(1,0,-1,1) : new Rect(0,0,1,1));
    }
    float ScreenX(float x) => 480 + (x-world.x)*24;
    float Surface(float x) => 400-Ground(x)*24;
    void Tree(int cell, float rotation) {
        float x=ScreenX(cell), y=Surface(cell);
        float h=142+Mathf.Abs(cell % 17);
        var matrix=GUI.matrix;
        GUIUtility.RotateAroundPivot(rotation,new Vector2(x,y));
        Art("canopy",x,y,102,h);
        GUI.matrix=matrix;
    }
    void DrawLandscape() {
        Box(0,0,960,540,new Color(.66f,.83f,.85f));
        float offset=Mathf.Repeat(world.x*5,768);
        for(int k=-1;k<3;k++) Art(DistrictSky,384+768*k-offset,425,769,390);
        int center=Mathf.FloorToInt(world.x);
        for(int i=center-23;i<=center+23;i++) {
            float x=ScreenX(i), y=Surface(i);
            Art("terrain_grass_block_center",x,y+195,25,196);
            Art(Biome(i)==0?"terrain_grass_block_top":"terrain_stone_block_top",x,y+24,25,24);
            if (Biome(i)==0 && i%5==1) Art("grass",x,y,18,16);
        }
        DrawFronts(center);
        for(int i=center-23;i<=center+23;i++) {
            float x=ScreenX(i),y=Surface(i);
            if(Node(i)) {
                if(IsTree(i)) Tree(i,i==targetCell && chopping ? Mathf.Sin(swing*26)*swing*9 : 0);
                else Art("rock",x,y,29,27);
            }
            if(world.shelters.Contains(i)) Art("cabin",x,y,98,75);
        }
        for (int i=center-23;i<=center+23;i++)
            if(world.campfires.Contains(i)) DrawCampfire(i);
        if(fallTimer>0) Tree(fallCell,(1-fallTimer/.6f)*85);
        DrawExplorer(480,400-world.y*24,false);
        DrawHuntWorld();
        if(windup>0) GUI.Label(new Rect(ScreenX(enemy)-6,Surface(enemy)-64,30,30),"<size=24><color=#ffbe64><b>!</b></color></size>");
        if(enemyHealth<Vitality[species]) {
            Box(ScreenX(enemy)-16,Surface(enemy)-34,32,4,Color.black);
            Box(ScreenX(enemy)-16,Surface(enemy)-34,32*enemyHealth/Vitality[species],4,new Color(.96f,.45f,.27f));
        }
        if(hits>0 && Node(targetCell)) {
            Box(ScreenX(targetCell)-18,Surface(targetCell)-64,36,5,Color.black);
            Box(ScreenX(targetCell)-18,Surface(targetCell)-64,36f*hits/WorkNeeded(targetCell),5,Color.yellow);
        }
        if(Night) Box(0,66,960,406,new Color(.04f,.07f,.23f,.50f));
        if(AtBase) GUI.Box(new Rect(323,366,314,26),(AtEntrance?"S":"W")+"  •  Войти в своё убежище");
        if(AtEntrance) GUI.Box(new Rect(335,391,290,28),"W  •  Войти: "+SiteName);
        if(FindRefuge(out _)) {
            Box(734,75,213,31,new Color(.08f,.24f,.19f,.94f));
            Caption(746,79,196,24,"Убежище  •  безопасно",15,"#c6efd0");
        }
        int nearby = Mathf.RoundToInt(world.x / 2) * 2;
        if(world.campfires.Contains(nearby))
            GUI.Box(new Rect(335,424,290,27),"R  •  Поесть у огня  /  +30 здоровья");
    }
}







