using UnityEngine;

public partial class Ashline {
    void UpdateCamp(int cell) {
        if (Input.GetKeyDown(KeyCode.G)) {
            if (!world.shelters.Contains(cell)) Tell("Костёр можно поставить у своего убежища");
            else if (world.campfires.Contains(cell)) Tell("Здесь уже горит костёр");
            else if (world.wood < 3 || world.ore < 1) Tell("Для костра нужны 3 древесины и 1 металл");
            else {
                world.wood -= 3;
                world.ore--;
                world.campfires.Add(cell);
                Tell("Костёр разожжён");
            }
        }
        if (!Input.GetKeyDown(KeyCode.R)) return;
        if (!world.campfires.Contains(cell)) Tell("Для отдыха подойди к костру");
        else if (world.health >= 100) Tell("Здоровье уже восстановлено");
        else if (Mathf.Abs(enemy - world.x) < 3) Tell("Сперва отгони противника");
        else if (world.food < 1) Tell("Для отдыха нужна одна порция еды");
        else {
            world.food--;
            world.health = Mathf.Min(100,world.health + 30);
            Tell("Отдых у костра восстановил здоровье");
        }
    }
    void DrawCampfire(int cell) {
        float x = ScreenX(cell) + 32;
        float y = Surface(cell + 1);
        float flicker = Mathf.Sin(world.time * 9);
        Art("campfire", x, y, 39, 45 + flicker * 3);
        for (int i=0; i<3; i++) {
            float rise = Mathf.Repeat(world.time * .65f + i / 3f, 1);
            Box(x + Mathf.Sin(rise*5+i)*6,y-24-rise*27,2,2,
                new Color(1,.66f,.20f,1-rise));
        }
    }
}
