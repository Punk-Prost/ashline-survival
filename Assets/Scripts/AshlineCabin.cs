using UnityEngine;

public partial class Ashline {
    bool AtCabinChest => world.inShelter && Mathf.Abs(world.roomX-320)<67;
    bool AtCabinBed => Mathf.Abs(world.roomX-687)<85;
    bool HandleCabin(){
        if(!world.inShelter){
            if(!AtBase || !Input.GetKeyDown(AtEntrance?KeyCode.S:KeyCode.W)) return false;
            world.x=Cell;
            world.y=Ground(world.x);
            world.indoors=true;
            world.inShelter=true;
            world.roomX=125;
            vertical=speed=0;
            swing=0;
            return true;
        }
        float dt=Time.deltaTime;
        world.time+=dt;
        speed=(Input.GetKey(KeyCode.D)?1:0)-(Input.GetKey(KeyCode.A)?1:0);
        if(speed!=0) facing=speed;
        stridePhase+=Mathf.Abs(speed)*dt*13;
        world.roomX=Mathf.Clamp(world.roomX+195*speed*dt,100,854);
        if(world.roomX<170 && Input.GetKeyDown(KeyCode.W)){
            world.indoors=world.inShelter=false;
            speed=0;
            return true;
        }
        if(AtCabinBed && Input.GetKeyDown(KeyCode.E)){
            if(Night){
                world.time=(Mathf.Floor(world.time/180f)+1)*180f;
                world.stamina=100;
                Save();
                Tell("Рассвело. Вы выспались");
            } else Tell("Сейчас день. Спать можно ночью");
        }
        autosave+=dt;
        if(autosave>=30 || Input.GetKeyDown(KeyCode.F5)){Save();autosave=0;}
        return true;
    }
    void DrawCabin(){
        Box(0,64,960,412,Ink);
        Art(Night?"shelter-night":"shelter-dawn",480,459,840,300);
        Caption(69,87,480,45,"Своё убежище",29);
        Caption(710,101,150,27,Night?"Ночь":"День",17,"#efd093");
        DrawExplorer(world.roomX,412,true);
        if(AtCabinChest) GUI.Box(new Rect(222,420,197,26),"H  •  Открыть ящик");
        if(AtCabinBed) GUI.Box(new Rect(568,420,244,26),Night?"E  •  Спать до утра":"Кровать  •  Дневное время");
        if(world.roomX<170) GUI.Box(new Rect(77,420,150,26),"W  •  На улицу");
    }
}
