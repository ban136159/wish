using UnityEngine;
using static DialogueChoice;

/// <summary>仅挂在归村场景上。复用玩家、交互检测、背包、对话和事件中心。</summary>
[DefaultExecutionOrder(-50)]
public sealed class WuzhongVillageChapter : MonoBehaviour
{
    private VillageArt art;
    private VillageLayout map;
    private VillageHud hud;
    private DialogueManager dialogue;
    private InventorySystem bag;
    private ItemDefinition lamp, key, letter, page, register, bell;
    private Rigidbody2D player;
    private PlayerInteractor interactor;
    private Camera view;
    private AudioSource audioSource;
    private AudioClip low, high;
    private bool inside, trusted, altarRead, melody, finished;
    private string ending;
    private const float HouseX = -8f;

    private void Start()
    {
        art = new VillageArt();
        bag = InventorySystem.Instance;
        if (bag == null) bag = new GameObject("InventorySystem").AddComponent<InventorySystem>();
        if (FindObjectOfType<InventoryUI>() == null) new GameObject("InventoryUI").AddComponent<InventoryUI>();
        dialogue = DialogueManager.Instance;
        if (dialogue == null) dialogue = new GameObject("DialogueManager").AddComponent<DialogueManager>();
        dialogue.BuildView(art.Cast[0]);
        hud = new VillageHud(art);
        PrepareItems();

        map = new VillageLayout(transform, art);
        map.Build();
        SpawnPlayer();
        PlaceStory();
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        low = Tone(220);
        high = Tone(330);
        WuzhongEvents.ItemAdded += OnPickup;
        if (!Has(letter)) bag.AddItem(letter);
        Say("沈度", "信上只有一行字。『阿度，天黑前，把我的名字带回来。』",
            "纸角那枚指印，我认得。小时候，母亲总用它替我在作业本上签名。");
    }

    private void PrepareItems()
    {
        letter = Item("letter","家书","信封缠着红线。拆开后，背面还有几个小字。",art.Props[9],
            "阿度，天黑前，把我的名字带回来。背面写着『进村先找林婆婆』。");
        lamp = Item("lantern","引路灯","灯芯浸过桐油。装备后照亮身边的雾，能看清沈家门锁。",art.Cast[11],null,EquipmentSlot.MainHand);
        key = Item("key","老宅铜钥匙","钥匙柄有一道缺口，和沈家门上的铜锁正好相合。",art.Props[8]);
        page = Item("page","族谱残页","从樟木箱夹层取出的半页薄纸，背面透着一圈红印。",art.Props[10],
            "无名祭后，沈氏一人除籍。姓名一栏被水泡开了。红印出自祠堂。");
        register = Item("ferry","渡口登记簿","最后一页夹了两张同日的船票。",art.Props[10],
            "那年七月十四，去程两人，回程一人。孩子由林家代领。");
        bell = Item("bell","引魂铃","无名墓前的小铜铃。带上它，去北山找守钟人。",art.Props[15],
            "绳结里缝着一小截红线。和家书上的线一模一样。");
    }

    private ItemDefinition Item(string id, string title, string detail, Sprite icon, string read = null,
        EquipmentSlot slot = EquipmentSlot.None)
    {
        string fullId = "wz.return." + id;
        foreach (var entry in bag.Items)
            if (entry.item != null && entry.item.ItemId == fullId) return entry.item;
        return ItemDefinition.Create(fullId,title,detail,icon,slot,read);
    }

    private bool Has(ItemDefinition item) => bag.Count(item) > 0;
    private void Give(ItemDefinition item)
    {
        if (!Has(item)) bag.AddItem(item);
    }

    private void SpawnPlayer()
    {
        var go = new GameObject("沈度");
        go.tag = "Player";
        go.transform.position = new Vector3(0,-10.6f,0);
        var visual = new GameObject("Visual");
        visual.transform.SetParent(go.transform,false);
        visual.transform.localScale = new Vector3(1.28f,1.28f,1);
        visual.AddComponent<SpriteRenderer>().sprite = art.Cast[4];
        player = go.AddComponent<Rigidbody2D>();
        player.gravityScale = 0;
        player.freezeRotation = true;
        player.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        var feet = go.AddComponent<CapsuleCollider2D>();
        feet.direction = CapsuleDirection2D.Horizontal;
        feet.size = new Vector2(.48f,.26f);
        feet.offset = new Vector2(0,.13f);
        go.AddComponent<PlayerController>().SetSprites(art.Cast[4],art.Cast[10],art.Cast[8],art.Cast[9]);
        interactor = go.AddComponent<PlayerInteractor>();
        interactor.SetReach(1.03f);
        map.AttachLamp();
        view = Camera.main;
        view.backgroundColor = new Color(.045f,.075f,.077f);
        view.transform.position = go.transform.position + Vector3.back * 10;
        view.gameObject.AddComponent<WuzhongCameraFollow2D>().Follow(go.transform);
    }

    private void PlaceStory()
    {
        map.Place("林婆婆",art.Cast[5],.85f,-9.66f,1.28f,.74f);
        map.Point("与林婆婆交谈",.85f,-9.66f,Grandmother);
        map.Point("看路牌",-1.8f,-9.8f,() => Say("路牌","西巷沈宅，向北祠堂。过桥去渡口。牌背有人刻着一只小小的铜铃。"));
        map.Point("开沈家老宅的门",HouseX,-5.88f,OldHouse,1.54f);
        map.Point("调查樟木箱",VillageLayout.RoomX+3.45f,1.15f,Chest,1.13f);
        map.Point("查看家祭",VillageLayout.RoomX,2,() => Say("沈度","相框里只剩一块褪色的绒布。母亲的照片去哪儿了？"));
        map.Point("回到西巷",VillageLayout.RoomX,-3.92f,() => MoveHouse(false),2.7f);
        map.Point("查阅祠堂族谱",0,3.05f,Hall,2.2f);
        map.Point("查看供桌",-2.65f,2.1f,() => Say("沈度","有一只供杯的杯底还温着。香灰里，压着半枚渡口的船票。"));
        map.Point("听旧戏台的鼓点",-10,2.86f,Stage,2);
        map.Point("查看戏服箱",-12.8f,1.46f,() => Say("戏服箱","箱盖上敲出三个浅窝，一大、一小、一大。旁边写着『低、高、低』。"));
        map.Place("苏晚",art.Cast[6],15.23f,-.88f,1.28f,.74f);
        map.Point("与苏晚交谈",15.23f,-.88f,SuWan);
        map.Point("翻看渡口登记簿",16,.9f,Ferry);
        map.Point("查看无名墓",-15.3f,9.14f,Grave);
        map.Point("辨认旧祭坛",-18,7.5f,() => Say("旧祭坛","碑石上刻着周玄清的名字。『钟响三遍，莫替旁人应声。』"));
        map.Point("推开林中小屋",-17.7f,14.51f,() => Say("周玄清的手记","我教徒弟守钟，却没告诉他，钟里困着喊不出名字的人。"));
        map.Place("守钟人",art.Cast[7],.96f,13.74f,1.28f,.74f);
        map.Point("与守钟人交谈",.96f,13.74f,Keeper);
        map.Point("叩响古钟",0,15.02f,Keeper,1.62f);
        map.Point("沿山路出村",0,-14f,() => Say("沈度",finished ? ending : "鞋印从雾里绕了回来，正好停在我脚下。"),2.9f);
    }

    private void Say(string speaker, params string[] lines) => dialogue.StartDialogue(speaker,lines);
    private void Speak(int face, string who, string line, params DialogueChoice[] choices)
    {
        dialogue.StartDialogue(who,new[] { line },choices,art.Cast[face]);
    }

    private void Grandmother()
    {
        if (Has(lamp))
        {
            Speak(1,"林婆婆", trusted ? "你娘怕黑。回来的路上，替她把灯举高些。" : "灯别灭。西巷里，破了二楼窗纸的就是你家。");
            return;
        }
        Speak(1,"林婆婆","阿度，你还认得我吗？那年送你上船，你攥着我的袖子，怎么也不肯撒手。",
            Option("递给她那封家书",() => TakeLamp(true)),
            Option("只问回老宅的路",() => TakeLamp(false)),
            Option("先去别处看看"));
    }

    private void TakeLamp(bool showLetter)
    {
        trusted = showLetter;
        Give(lamp);
        Give(key);
        Speak(1,"林婆婆",trusted ? "这线是我替你娘系的。拿好灯和钥匙。进了西巷老宅，摸摸东边那口樟木箱的底。"
            : "灯和钥匙收好。沿着石板路往北走，头一个岔口向西拐。");
    }

    private void OldHouse()
    {
        if (!Has(key)) { Say("沈度","锁眼里塞着半截红线。林婆婆也许还留着钥匙。"); return; }
        if (!bag.IsEquipped(lamp)) { Say("沈度","雾把锁眼遮住了。按 I 打开行囊，选中引路灯，按 E 装备。"); return; }
        dialogue.StartDialogue("沈度",new[] { "钥匙转了半圈，门里传来一声轻响。" },
            new[] { Option("提灯进去", () => MoveHouse(true)),Option("先留在门外") });
    }

    private void MoveHouse(bool enter)
    {
        inside = enter;
        Vector2 dest = enter ? new Vector2(VillageLayout.RoomX,-2.36f) : new Vector2(HouseX,-6.75f);
        player.velocity = Vector2.zero;
        player.position = dest;
        player.transform.position = dest;
        view.GetComponent<WuzhongCameraFollow2D>().Snap();
        WuzhongInput.Consume();
    }

    private void Chest()
    {
        if (Has(page)) { Say("沈度","夹层已经空了。"); return; }
        if (!bag.IsEquipped(lamp)) { Say("沈度","得把引路灯提起来，才能看清箱底的缝。"); return; }
        Give(page);
        Say("沈度","箱底钉着半页族谱。我的名字还在，往上那一行，纸薄得能透过灯光。","剩下半页，应该还在祠堂。");
    }

    private void Hall()
    {
        if (!Has(page)) { Say("祠堂","门环上缠着白布。缝里露出半枚残印，像是从族谱上撕下来的。"); return; }
        if (!altarRead) WuzhongEvents.RaiseClueDiscovered("wz.rite","无名祭","一人除籍，满村归家。");
        altarRead = true;
        Say("沈度","残页的红印正好拼全。『无名祭，一人除籍，满村归家。』","边上另有一行小字。『渡口留名，戏台留声。』");
    }

    private void SuWan()
    {
        Speak(2,"苏晚",Has(register) ? "渡簿上的墨能洗掉，戏台记下的声音洗不掉。"
            : "那晚她把你抱上船，自己却留在岸边。渡簿还锁在我身后的箱子里。",
            Option("问她最后听到了什么",() => Speak(2,"苏晚","三记锣。头尾沉，中间脆。她唱完这句，雾就起来了。")),
            Option("告辞"));
    }

    private void Ferry()
    {
        Give(register);
        Say("渡口登记簿","七月十四，母子二人。回程的人数被人改成了『一』。纸背是一个孩子歪歪扭扭的手印。");
    }

    private void Stage()
    {
        if (melody) { Say("旧戏台","帷幕不再动了。那一句唱词还在耳边。『西林无名，铃下有声。』"); return; }
        audioSource.PlayOneShot(low);
        dialogue.StartDialogue("旧戏台",new[] { "台下传来第一声低锣。该怎样接下去？" },new[] {
            Option("先高后低",() => { Play(true); melody = true; Say("旧戏台","幕帘轻轻扬起。『西林无名，铃下有声。』"); }),
            Option("先低后高",() => { Play(false); Say("沈度","声音断了。看看台边的戏服箱，也许能找到谱子。"); }),
            Option("暂时离开") });
    }

    private void Grave()
    {
        if (Has(bell)) { Say("无名墓","石缝里只剩一小段红线。"); return; }
        if (!altarRead || !melody || !Has(register))
        {
            Say("沈度","碑上有三道浅槽。左边像祠堂的印，中间刻了一艘船，右边是半张戏脸。");
            return;
        }
        Give(bell);
        Say("沈度","我念出渡簿上的日期，低声哼完那句戏。石缝里滚出一枚小铃，铃身刻着一个『沈』字。");
    }

    private void Keeper()
    {
        if (finished) { Say("沈度",ending); return; }
        if (!Has(bell)) { Speak(3,"守钟人","师父周玄清留下两只铃。一只挂在这里，另一只替她守着西林那座空坟。"); return; }
        Speak(3,"守钟人","你若应声，她就能听见。可钟要是认出了你，你就得留下。想好了吗？",
            Option("替母亲应这一声",() => Finish(true)),
            Option("把铃系回钟绳",() => Finish(false)),
            Option("再想一想"));
    }

    private void Finish(bool stay)
    {
        finished = true;
        ending = stay ? "我接过守钟人的绳。雾散时，山道上多了一双向南的脚印。"
            : "小铃替我应了一声。山道尽头，有人朝我招手。这一回，我记得她的脸。";
        Play(stay);
        Say("沈度",ending);
    }

    private string Goal()
    {
        if (finished) return "尾声   /   沿南山道回望故乡";
        if (inside) return Has(page) ? "从南门回到西巷" : "调查屋内东侧的樟木箱";
        if (!Has(lamp)) return "村口   /   与林婆婆交谈";
        if (!Has(page) && !bag.IsEquipped(lamp)) return "按 I 打开行囊，选中引路灯并按 E 装备";
        if (!Has(page)) return "北行至第一个路口，向西进沈家老宅";
        if (!altarRead) return "沿主街向北，在广场祠堂核对残页";
        if (!Has(register)) return "从广场向东过桥，找到渡口登记簿";
        if (!melody) return "到广场西侧的旧戏台，续上最后两声锣";
        if (!Has(bell)) return "向西北走，调查荒林中的无名墓";
        return "沿祠堂两侧绕向北山，找守钟人";
    }

    private void Update()
    {
        WuzhongInput.MapOpen = !InventoryUI.IsOpen && !WuzhongInput.InDialogue && Input.GetKey(KeyCode.M);
    }

    private void OnDisable() => WuzhongInput.MapOpen = false;

    private void LateUpdate()
    {
        if (player == null) return;
        view.orthographicSize = Mathf.Max(5.45f,3.75f / Mathf.Max(.35f,view.aspect));
        map.Animate(player.transform.position,bag.IsEquipped(lamp));
        hud.Draw(player.position,inside,Goal(),interactor.CurrentPrompt);
    }

    private void OnPickup(string id,string title,int amount) => hud.Notify("收入行囊   " + title + " × " + amount);

    private static AudioClip Tone(float frequency)
    {
        const int rate = 22050;
        var samples = new float[rate];
        for (int i=0; i<samples.Length; i++)
        {
            float t = (float)i/rate;
            float a = 2 * Mathf.PI * frequency * t;
            samples[i] = .19f * Mathf.Exp(-5*t) * (Mathf.Sin(a) + .46f*Mathf.Sin(2.73f*a) + .27f*Mathf.Sin(4.19f*a));
        }
        var clip = AudioClip.Create("铜锣",rate,1,rate,false);
        clip.SetData(samples,0);
        return clip;
    }

    private void Play(bool bright)
    {
        audioSource.PlayOneShot(bright ? high : low);
        StartCoroutine(SecondBeat(bright ? low : high));
    }

    private System.Collections.IEnumerator SecondBeat(AudioClip clip)
    {
        yield return new WaitForSeconds(.38f);
        audioSource.PlayOneShot(clip);
    }

    private void OnDestroy()
    {
        WuzhongEvents.ItemAdded -= OnPickup;
        hud?.Dispose();
        map?.Dispose();
        if (low != null) Destroy(low);
        if (high != null) Destroy(high);
    }
}
