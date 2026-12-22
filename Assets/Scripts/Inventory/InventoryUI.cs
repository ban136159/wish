using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static WuzhongView;

/// <summary>复用已有背包与 TMP 绑定。固定六行翻页，物品变化时只更新内容。</summary>
[DefaultExecutionOrder(-80)]
public sealed class InventoryUI : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    [SerializeField] private TMP_Text inventoryText;
    [SerializeField] private KeyCode toggleKey = KeyCode.I;

    private const int PageSize = 6;
    private static InventoryUI open;
    public static bool IsOpen => open != null;
    private InventorySystem bag;
    private Canvas canvas;
    private CanvasGroup visibility;
    private readonly Button[] rows = new Button[PageSize];
    private readonly Text[] labels = new Text[PageSize];
    private readonly Image[] icons = new Image[PageSize];
    private Text detail, actionLabel, pages, slots, feedback;
    private Image preview;
    private Button action;
    private int index;
    private string message;
    private int Count => bag == null ? 0 : bag.Items.Count;
    private ItemDefinition Selected => index < Count ? bag.Items[index].item : null;

    private void Awake()
    {
        if (panel == null || panel == gameObject) BuildRuntimeUI();
        visibility = panel.GetComponent<CanvasGroup>();
        if (visibility == null) visibility = panel.AddComponent<CanvasGroup>();
        SetVisible(false);
    }

    private void OnEnable()
    {
        Bind();
        WuzhongEvents.DialogueStarted += OnDialogue;
    }

    private void Bind()
    {
        if (bag == InventorySystem.Instance) return;
        if (bag != null) bag.Changed -= Refresh;
        bag = InventorySystem.Instance;
        if (bag != null) bag.Changed += Refresh;
        Refresh();
    }

    private void OnDialogue(string speaker, string[] lines)
    {
        if (open == this) SetVisible(false);
    }

    private void OnDisable()
    {
        SetVisible(false);
        WuzhongEvents.DialogueStarted -= OnDialogue;
        if (bag != null) bag.Changed -= Refresh;
        bag = null;
    }

    private void OnDestroy()
    {
        if (canvas != null) Destroy(canvas.gameObject);
    }

    private void Update()
    {
        Bind();
        if (WuzhongInput.InDialogue || WuzhongInput.Consumed) return;
        if (Input.GetKeyDown(toggleKey)) { Toggle(); return; }
        if (open != this) return;
        if (Input.GetKeyDown(KeyCode.Escape)) { SetVisible(false); return; }
        if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W)) Select(index - 1);
        else if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) Select(index + 1);
        else if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.mouseScrollDelta.y > 0) Select(index - PageSize);
        else if (Input.GetKeyDown(KeyCode.RightArrow) || Input.mouseScrollDelta.y < 0) Select(index + PageSize);
        else if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Return)) UseSelectedItem();
    }

    public void Toggle()
    {
        if (WuzhongInput.InDialogue || (IsOpen && open != this)) return;
        message = "";
        SetVisible(open != this);
        if (open == this) Refresh();
    }

    private void SetVisible(bool visible)
    {
        if (visible) open = this;
        else if (open == this) { open = null; WuzhongInput.Consume(); }
        if (visibility == null) return;
        if (visible && !panel.activeSelf) panel.SetActive(true);
        visibility.alpha = visible ? 1f : 0f;
        visibility.interactable = visibility.blocksRaycasts = visible;
    }

    private void BuildRuntimeUI()
    {
        canvas = Overlay("雾钟 · 行囊", 70);
        var frame = Panel(canvas.transform, "行囊", 0, 0, 968, 936, Ink);
        frame.raycastTarget = true;
        panel = frame.gameObject;
        var t = frame.transform;
        Panel(t, "上沿", 0, 466, 968, 4, Gold);
        Label(t, "行  囊", -335, 399, 200, 80, 48, TextAnchor.MiddleLeft, Gold);
        MakeButton(t, "关闭  I", 368, 399, 148, 60, () => SetVisible(false));
        slots = Label(t, "", 0, 308, 874, 64, 28, TextAnchor.MiddleLeft);
        Panel(t, "分隔", 0, 263, 876, 2, Jade);
        for (int row = 0; row < PageSize; row++)
        {
            int local = row;
            var b = MakeButton(t, "", -232, 204 - 84 * row, 412, 76,
                () => Select(index / PageSize * PageSize + local));
            rows[row] = b;
            labels[row] = b.GetComponentInChildren<Text>();
            labels[row].alignment = TextAnchor.MiddleLeft;
            labels[row].rectTransform.sizeDelta = new Vector2(314, 68);
            labels[row].rectTransform.anchoredPosition = new Vector2(37, 0);
            icons[row] = Picture(b.transform, -165, 0, 60, 60, null);
        }
        MakeButton(t, "上页", -369, -307, 134, 58, () => Select(index - PageSize));
        MakeButton(t, "下页", -98, -307, 134, 58, () => Select(index + PageSize));
        pages = Label(t, "", -232, -307, 118, 60, 24);
        preview = Picture(t, 232, 170, 150, 146, null);
        detail = Label(t, "", 232, -79, 402, 310, 30, TextAnchor.UpperLeft);
        action = MakeButton(t, "使用", 232, -300, 400, 74, UseSelectedItem, Seal);
        actionLabel = action.GetComponentInChildren<Text>();
        feedback = Label(t, "", 0, -400, 888, 91, 26, TextAnchor.MiddleCenter, Gold);
    }

    private void Select(int target)
    {
        index = Mathf.Clamp(target, 0, Mathf.Max(0, Count - 1));
        message = "";
        Refresh();
    }

    private void UseSelectedItem()
    {
        var item = Selected;
        if (item == null) return;
        WuzhongInput.Consume();
        if (bag.IsEquipped(item))
        {
            bag.Unequip(item.Slot);
            message = "已卸下 " + item.DisplayName;
        }
        else if (bag.Use(item))
            message = item.IsEquipment ? "已装备 " + item.DisplayName : item.UseMessage;
        else message = "请在对应地点交互时使用。";
        Refresh();
    }

    private static string SlotName(EquipmentSlot slot)
    {
        switch (slot)
        {
            case EquipmentSlot.Head: return "头部";
            case EquipmentSlot.Body: return "衣物";
            case EquipmentSlot.MainHand: return "右手";
            case EquipmentSlot.OffHand: return "左手";
            default: return "随身";
        }
    }

    public void Refresh()
    {
        index = Mathf.Clamp(index, 0, Mathf.Max(0, Count - 1));
        int first = index / PageSize * PageSize;
        var item = Selected;
        string equipped = "";
        if (bag != null)
            foreach (var slot in bag.Equipped)
                equipped += SlotName(slot.Key) + "  " + slot.Value.DisplayName + "     ";
        if (equipped.Length == 0) equipped = "尚未装备";
        string summary = item == null ? "行囊里空空的。" :
            item.DisplayName + "  × " + bag.Count(item) + "\n\n" + item.Description;
        string help = string.IsNullOrEmpty(message) ? "W / S  选择      ← →  翻页      E  操作      Esc  返回" : message;
        string verb = item == null ? "使用" : bag.IsEquipped(item) ? "卸下" :
            item.IsEquipment ? "装备 · " + SlotName(item.Slot) : item.IsUsable ? "使用" : "剧情物品";
        string legacy = "";
        for (int i = 0; i < PageSize; i++)
        {
            int n = first + i;
            if (rows[i] != null) rows[i].gameObject.SetActive(n < Count);
            if (n >= Count) continue;
            var entry = bag.Items[n];
            string title = entry.item.DisplayName + " × " + entry.quantity + (bag.IsEquipped(entry.item) ? "  已装备" : "");
            legacy += (index == n ? "> " : "   ") + title + "\n";
            if (rows[i] == null) continue;
            rows[i].image.color = index == n ? Seal : Jade;
            labels[i].text = title;
            icons[i].sprite = entry.item.Icon;
            icons[i].enabled = entry.item.Icon != null;
        }
        if (inventoryText != null)
            inventoryText.text = equipped + "\n" + legacy + "\n" + summary + "\n" + verb + "\n" + help;
        if (canvas == null) return;
        slots.text = equipped;
        pages.text = (index / PageSize + 1) + " / " + Mathf.Max(1, (Count + PageSize - 1) / PageSize);
        detail.text = summary;
        preview.sprite = item == null ? null : item.Icon;
        preview.enabled = preview.sprite != null;
        action.interactable = item != null && (item.IsEquipment || item.IsUsable);
        actionLabel.text = verb;
        feedback.text = help;
    }
}
