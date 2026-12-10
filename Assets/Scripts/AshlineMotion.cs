using UnityEngine;

public partial class Ashline {
    const float RefugeRadius=5;
    float stridePhase,landing,swingLength=.36f;
    bool FindRefuge(out int shelter) {
        shelter=0;
        float nearest=RefugeRadius;
        foreach(int site in world.shelters) {
            float distance=Mathf.Abs(world.x-site);
            if(distance<=nearest){nearest=distance;shelter=site;}
        }
        return nearest<=RefugeRadius && Mathf.Abs(world.x-shelter)<=RefugeRadius && world.shelters.Contains(shelter);
    }
    void Withdraw(int site,float dt) {
        windup=0;dashTime=0;dashHit=false;touchDelay=.6f;
        float away=enemy>=site?1:-1;
        float edge=site+away*(RefugeRadius+3);
        if(Mathf.Abs(enemy-site)<RefugeRadius+3) enemy=Mathf.MoveTowards(enemy,edge,dt*4.5f);
    }
    void DrawExplorer(float x,float feet,bool inside) {
        float walk=Mathf.Sin(stridePhase);
        bool moving=Mathf.Abs(speed)>.05f;
        bool air=!inside && world.y>Ground(world.x)+.06f;
        float squash=inside?0:Mathf.Sin(Mathf.PI*Mathf.Clamp01(landing/.17f));
        float breath=Mathf.Sin(world.time*3.2f);
        float phase=1-Mathf.Clamp01(swing/Mathf.Max(.01f,swingLength));
        bool striking=!inside && swing>0;
        float anticipation=striking?Mathf.Sin(Mathf.PI*Mathf.Clamp01(phase/.32f)):0;
        float follow=striking?Mathf.Sin(Mathf.PI*Mathf.Clamp01((phase-.23f)/.77f)):0;
        float lean=facing*((moving?3:0)-anticipation*10+follow*13);
        float scale=inside?1.12f:1;
        float h=(52+(moving?1-Mathf.Abs(walk)*2:breath*.8f)-squash*7-anticipation*3)*scale;
        float w=(46+squash*5)*scale;
        float bounce=moving && !air ? Mathf.Abs(walk)*2.4f : 0;
        float bottom=feet-bounce;
        string pose="idle";
        if(!inside && hurtFlash>.15f) pose="hit";
        else if(air) pose="jump";
        else if(squash>.55f || anticipation>.7f) pose="duck";
        else if(moving) pose=Mathf.Abs(walk)<.25f?"idle":walk>0?"walk_a":"walk_b";
        var original=GUI.matrix;
        GUIUtility.RotateAroundPivot(lean,new Vector2(x,bottom));
        Art("character_beige_"+pose,x,bottom,w,h,facing<0);
        bool held=world.equipped>0 || world.blade || world.axe;
        if(!inside && held) {
            string tool=chopping && world.axe?"hatchet":world.equipped>0?WeaponIcons[world.equipped-1]:world.blade?"knife":"hatchet";
            float angle=striking?Mathf.Lerp(-76,89,Mathf.SmoothStep(0,1,(phase-.24f)/.36f))*Mathf.Sin(Mathf.PI*Mathf.Clamp01(phase)) : 12+walk*(moving?8:0);
            float handX=x+facing*(9+follow*6),handY=bottom-h*.39f;
            GUIUtility.RotateAroundPivot(facing*angle,new Vector2(handX,handY));
            Art(tool,handX+facing*9,handY+6,24,34,facing<0);
        }
        GUI.matrix=original;
        if(striking && chopping && phase>.40f) {
            float fly=(phase-.40f)/.60f;
            for(int i=0;i<4;i++)Box(x+facing*(12+fly*(10+i*4)),feet-19-fly*(24+i*4)+fly*fly*23,3,2,
                IsTree(targetCell)?new Color(.84f,.60f,.35f,1-fly):new Color(.73f,.79f,.80f,1-fly));
        }
    }
}
