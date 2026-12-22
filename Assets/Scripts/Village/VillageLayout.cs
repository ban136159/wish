using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>本章的手工布局。坐标是门槛或脚底，阻挡范围只覆盖基座。</summary>
public sealed class VillageLayout
{
    public const float RoomX = 60f;
    private readonly Transform root;
    private readonly VillageArt art;
    private readonly Sprite glow = VillageGround.SoftLight(false);
    private readonly Sprite fog = VillageGround.SoftLight(true);
    private readonly List<Transform> clouds = new List<Transform>();
    private readonly List<Transform> ripples = new List<Transform>();
    private readonly List<Sprite> terrain = new List<Sprite>();
    private Transform boat;
    private SpriteRenderer handLamp, warmLight;
    private Vector3 boatOrigin;

    public VillageLayout(Transform parent, VillageArt sprites)
    {
        root = parent;
        art = sprites;
    }

    private GameObject At(string title, float x, float y)
    {
        var go = new GameObject(title);
        go.transform.SetParent(root, false);
        go.transform.position = new Vector3(x,y,0);
        return go;
    }

    private SpriteRenderer Draw(string title, Sprite sprite, float x, float y, float height, int order)
    {
        var go = At(title, x, y);
        go.transform.localScale = new Vector3(height,height,1);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = order;
        return sr;
    }

    private SpriteRenderer Haze(string title, float x, float y, float w, float h, Color color, int order)
    {
        var sr = Draw(title, order == 31000 ? fog : glow, x,y,1,order);
        sr.transform.localScale = new Vector3(w,h,1);
        sr.color = color;
        return sr;
    }

    private void Barrier(string label, float x, float y, float w, float h)
    {
        At(label, x, y).AddComponent<BoxCollider2D>().size = new Vector2(w,h);
    }

    public SpriteRenderer Place(string title, Sprite sprite, float x, float y, float height,
        float footprint = 0, float depth = .38f)
    {
        var sr = Draw(title, sprite, x,y,height,WuzhongYSort.Order(y));
        sr.color = new Color(.87f,.92f,.92f);
        float width = height * sprite.bounds.size.x;
        Haze("落影", x, y+.04f, width * 1.46f, Mathf.Min(height * .45f,1.35f),
            new Color(.015f,.03f,.03f,.68f), -31500);
        if (footprint > 0)
        {
            var box = sr.gameObject.AddComponent<BoxCollider2D>();
            box.offset = new Vector2(0, depth * .5f / height);
            box.size = new Vector2(width * footprint / height, depth / height);
        }
        return sr;
    }

    public GameObject Point(string title, float x, float y, Action action, float width = .68f)
    {
        var go = At(title, x, y);
        var trigger = go.AddComponent<BoxCollider2D>();
        trigger.isTrigger = true;
        trigger.size = new Vector2(width,.45f);
        go.AddComponent<VillagePoint>().Bind(title, action);
        return go;
    }

    private void House(int id, string title, float x,float y,float h)
    {
        Place(title, art.Buildings[id], x,y,h,.86f,h * .38f);
    }

    private void Tree(float x, float y, bool bare = false)
    {
        var sr = Place("古树", art.Props[bare ? 1 : 0], x,y,1.92f,.26f,.44f);
        sr.flipX = Mathf.Sin(x * 27f + y) > 0;
    }

    private void Lantern(float x, float y)
    {
        Place("引路灯", art.Props[5], x,y,1.68f,.36f,.24f);
        Haze("灯晕", x+.2f,y+1.08f,2.1f,2.1f,new Color(1,.32f,.08f,.26f), 30010);
    }

    private void Ground(bool interior)
    {
        Sprite ground = VillageGround.Create(interior);
        terrain.Add(ground);
        Draw(interior ? "旧木地板" : "雾隐村 · 石板路与河湾", ground,
            interior ? RoomX : 0, 0, 1, WuzhongYSort.GroundOrder);
    }

    public void Build()
    {
        Ground(false);
        Barrier("村西", -22,-1,1,52);
        Barrier("东岸", 22,-1,1,52);
        Barrier("南山道", 0,-15,46,1);
        Barrier("钟楼山界", 0,21,46,1);
        for (int side = -1; side <= 1; side += 2)
        for (int n = 0; n < 42; n++)
        {
            float y = side * (VillageGround.BridgeHalfWidth + n * .55f + .275f);
            Barrier("河道", VillageGround.River(y), y, VillageGround.RiverHalfWidth * 2 + .12f,.55f);
        }

        House(0,"西街民居", -16,-5.7f,4.5f);
        House(3,"沈家老宅", -8,-5.7f,5.1f);
        House(0,"东街民居", 5.35f,-5.65f,4.25f);
        House(0,"南街旧铺", -5.5f,-13.6f,4.1f);
        House(3,"南街客栈", 5.45f,-13.35f,4.3f);
        House(1,"沈氏祠堂", 0,3.25f,6.3f);
        House(4,"旧戏台", -10,3.05f,5.3f);
        House(2,"北山钟楼", 0,15.2f,7.6f);
        House(5,"渡口", 17,2.35f,4.6f);
        House(0,"渡工旧居", 17,-7,4.2f);
        House(0,"林中小屋", -17.7f,14.7f,3.9f);

        Place("路牌",art.Props[12],-1.8f,-9.8f,1.25f,.43f);
        Place("戏服箱",art.Props[7],-12.8f,1.6f,.74f,.95f);
        Place("空板凳",art.Props[14],-7.1f,1.5f,.62f,.9f);
        Place("供桌",art.Props[6],-2.65f,2.27f,1.12f,.9f);
        Place("旧祭坛",art.Props[6],-18,7.7f,1.22f,.9f);
        Place("无名墓",art.Props[4],-15.3f,9.3f,1.34f,.86f);
        for (int i=0; i<4; i++) Place("青石碑",art.Props[4],-19.55f + 1.41f*i,11.6f,.96f,.88f);
        Place("旧渡簿",art.Props[7],16,1.06f,.74f,.86f);
        boat = Place("乌篷船",art.Props[13],VillageGround.River(-4),-4,1.17f).transform;
        boatOrigin = boat.position;
        Lantern(-1.85f,-7.2f);
        Lantern(1.81f,-11.9f);
        Lantern(-5,-6);
        Lantern(3.17f,2.24f);
        Lantern(-3.85f,2.67f);
        Lantern(7.48f,1.44f);
        Lantern(14.5f,-1.68f);
        Lantern(-2.34f,14.8f);
        Lantern(2.34f,14.8f);
        foreach (Vector2 pos in new[] { new Vector2(-3,-11), new Vector2(3.2f,-8.26f),
            new Vector2(-12.9f,-5), new Vector2(-4,-3.1f), new Vector2(4.4f,-1.8f),
            new Vector2(-5,5.8f), new Vector2(5.35f,4), new Vector2(4.45f,9),
            new Vector2(-13.3f,6.75f), new Vector2(-18,3), new Vector2(20.3f,1),
            new Vector2(15.5f,-8.65f), new Vector2(-7.3f,12.63f) }) Tree(pos.x,pos.y,pos.x < -10);
        for (int n = 0; n < 21; n++)
        {
            float x = -22 + 2.1f * n;
            if (Mathf.Abs(x)>2.5f && Mathf.Abs(x-10)>2.6f)
            {
                Tree(x,18.9f + Mathf.Sin(n), n % 4 == 0);
                Tree(x,-16.25f + .42f * Mathf.Sin(n * 3));
            }
            Tree(-21, n * 1.75f - 14, n % 3 == 0);
            Tree(21.23f, n * 1.75f - 14, n % 5 == 0);
            float y = n * 1.63f - 14;
            if (Mathf.Abs(y) > 2.35f)
                Place("芦苇",art.Props[3],VillageGround.River(y) + (n%2 == 0 ? -2 : 2), y, .96f,.54f);
        }
        for (int i = 0; i < 26; i++)
        {
            float y = i * 1.3f - 14;
            if (Mathf.Abs(y) < 2) continue;
            var ripple = Haze("水波",VillageGround.River(y),y,1.6f,.093f,new Color(.7f,.92f,.85f,.38f),-31850);
            ripples.Add(ripple.transform);
        }
        for (int i = 0; i < 32; i++)
        {
            var mist = Haze("山雾", -23 + i%5 * 10, -16 + i/5 * 6 + Mathf.Sin(i)*2,
                19,6,new Color(.45f,.67f,.63f,.24f),31000);
            clouds.Add(mist.transform);
        }

        Ground(true);
        Barrier("老宅北墙",RoomX,4.6f,13,.45f);
        Barrier("老宅南墙",RoomX,-4.6f,13,.45f);
        Barrier("老宅西墙",RoomX-6,0,.45f,10);
        Barrier("老宅东墙",RoomX+6,0,.45f,10);
        Place("家祭",art.Props[6],RoomX,2.2f,1.8f,.88f,.75f);
        Place("樟木箱",art.Props[7],RoomX+3.45f,1.28f,1.12f,.9f,.66f);
        Place("长凳",art.Props[14],RoomX-3,0,.72f,.86f);
        Place("门闩",art.Props[12],RoomX-1,-4.2f,.87f);
        Lantern(RoomX-4.75f,2);
        Lantern(RoomX+1,-4.2f);
    }

    public void AttachLamp()
    {
        handLamp = Draw("手提灯",art.Cast[11],0,0,.58f,0);
        warmLight = Haze("手提灯光",0,0,4,4,new Color(1,.56f,.17f,.27f),30008);
        handLamp.enabled = warmLight.enabled = false;
    }

    public void Animate(Vector3 feet, bool lit)
    {
        float time = Time.time;
        boat.position = boatOrigin + Vector3.up * (.055f * Mathf.Sin(time*1.5f));
        for (int i=0; i<ripples.Count; i++)
        {
            var t = ripples[i];
            float y = t.position.y;
            t.position = new Vector3(VillageGround.River(y) + Mathf.Sin(time*.76f + i*12),y,0);
        }
        for (int i=0; i<clouds.Count; i++)
        {
            var t = clouds[i];
            t.position = new Vector3(-23 + i%5 * 10 + 5*Mathf.Sin(time*.082f+i*2.7f),t.position.y,0);
        }
        handLamp.enabled = warmLight.enabled = lit;
        if (!lit) return;
        handLamp.transform.position = feet + new Vector3(.395f,.19f+.025f*Mathf.Sin(time*5),0);
        handLamp.sortingOrder = WuzhongYSort.Order(feet.y) + 2;
        warmLight.transform.position = handLamp.transform.position + Vector3.up * .35f;
    }

    public void Dispose()
    {
        foreach (var sprite in terrain)
        {
            UnityEngine.Object.Destroy(sprite.texture);
            UnityEngine.Object.Destroy(sprite);
        }
        UnityEngine.Object.Destroy(glow.texture);
        UnityEngine.Object.Destroy(fog.texture);
        UnityEngine.Object.Destroy(glow);
        UnityEngine.Object.Destroy(fog);
    }
}
