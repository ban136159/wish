using UnityEngine;
using UnityEngine.UI;
using static WuzhongView;

public sealed class VillageHud
{
    private readonly Canvas canvas;
    private readonly Text objective, prompt, notice;
    private readonly RectTransform marker;
    private readonly GameObject map;
    private float remaining;

    public VillageHud(VillageArt art)
    {
        canvas = Overlay("雾钟 · 探索", 35);
        var top = Panel(canvas.transform,"手记",0,-91,948,112,Ink);
        top.rectTransform.anchorMin = top.rectTransform.anchorMax = new Vector2(.5f,1);
        Picture(top.transform,-406,0,80,76,art.Props[11]);
        objective = Label(top.transform,"",39,20,786,58,31,TextAnchor.MiddleLeft,Gold);
        Label(top.transform,"WASD 移动     Shift 跑     I 行囊     按住 M 看地图",39,-26,786,40,24,TextAnchor.MiddleLeft);
        var bottom = Panel(canvas.transform,"附近",0,91,594,82,Ink);
        bottom.rectTransform.anchorMin = bottom.rectTransform.anchorMax = new Vector2(.5f,0);
        prompt = Label(bottom.transform,"",0,0,552,62,31);
        notice = Label(canvas.transform,"",0,-205,850,70,31,TextAnchor.MiddleCenter,Paper);
        notice.rectTransform.anchorMin = notice.rectTransform.anchorMax = new Vector2(.5f,1);
        var frame = Panel(canvas.transform,"雾隐村",0,0,966,930,Ink);
        map = frame.gameObject;
        var t = frame.transform;
        Label(t,"雾 隐 村     /     北",0,403,800,66,35,TextAnchor.MiddleCenter,Gold);
        Panel(t,"街",0,-75,795,23,Jade);
        Panel(t,"巷",-28,-201,342,18,Jade);
        Panel(t,"山路",0,-63,22,613,Jade);
        for (int i=-14; i<=20; i++)
            Panel(t,"河",VillageGround.River(i)*19,(i-4)*18,70,19,new Color(.14f,.31f,.34f));
        Panel(t,"桥",209,-72,126,27,new Color(.49f,.34f,.22f));
        Pin(t,"村口",0,-11,art.Props[12]);
        Pin(t,"沈宅",-8,-6,art.Buildings[3]);
        Pin(t,"祠堂",0,3,art.Buildings[1]);
        Pin(t,"旧戏台",-10,3,art.Buildings[4]);
        Pin(t,"渡口",17,2,art.Buildings[5]);
        Pin(t,"无名墓",-15,9,art.Props[4]);
        Pin(t,"钟楼",0,15,art.Buildings[2]);
        Pin(t,"林中小屋",-18,15,art.Buildings[0]);
        Label(t,"朱红方印为当前位置    /    松开 M 返回",0,-410,840,62,26);
        marker = Panel(t,"位置",0,0,24,24,Gold).rectTransform;
        Panel(marker,"印",0,0,18,18,new Color(.93f,.19f,.13f));
        map.SetActive(false);
    }

    private static void Pin(Transform parent,string title,float x,float y,Sprite sprite)
    {
        float u=x*19, v=(y-4)*18;
        Picture(parent,u,v+29,94,69,sprite);
        Label(parent,title,u,v-22,134,40,25);
    }

    public void Notify(string text)
    {
        notice.text = text;
        remaining = 2.35f;
    }

    public void Draw(Vector2 feet, bool inside, string goal, string target)
    {
        canvas.enabled = !WuzhongInput.InDialogue && !InventoryUI.IsOpen;
        if (!canvas.enabled) return;
        objective.text = goal;
        prompt.transform.parent.gameObject.SetActive(!string.IsNullOrEmpty(target));
        if (!string.IsNullOrEmpty(target)) prompt.text = "[ E ]   " + target;
        map.SetActive(WuzhongInput.MapOpen);
        if (inside) feet = new Vector2(-8,-6);
        marker.anchoredPosition = new Vector2(feet.x*19,(feet.y-4)*18);
        remaining -= Time.unscaledDeltaTime;
        notice.enabled = remaining > 0;
    }

    public void Dispose()
    {
        if (canvas != null) Object.Destroy(canvas.gameObject);
    }
}
