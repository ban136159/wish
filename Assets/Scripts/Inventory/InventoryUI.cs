using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 背包 UI：I 键开关、鼠标选择物品、查看说明、使用/装备。
/// 可继续绑定旧版 panel / inventoryText；未绑定时会自动创建简洁 UI。
/// </summary>
public sealed class InventoryUI : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    [SerializeField] private TMP_Text inventoryText;
    [SerializeField] private KeyCode toggleKey = KeyCode.I;

    private readonly List<Button> itemButtons = new List<Button>();
    private ItemDefinition selectedItem;
    private TMP_Text detailText;
    private Button actionButton;
    private TMP_Text actionButtonText;
    private CanvasGroup panelGroup;
    private bool builtRuntimeUI;
    private InventorySystem subscribedInventory;

    private void Awake()
    {
        if (panel == null || panel == gameObject)
            BuildRuntimeUI();
        else
        {
            panelGroup = panel.GetComponent<CanvasGroup>();
            if (panelGroup == null) panelGroup = panel.AddComponent<CanvasGroup>();
            SetVisible(false);
        }
    }

    private void OnEnable()
    {
        EnsureInventorySubscription();
        WuzhongEvents.ItemAdded += OnItemAdded;
        WuzhongEvents.ItemUsed += OnItemUsed;
        Refresh();
    }

    private void OnDisable()
    {
        if (subscribedInventory != null)
            subscribedInventory.Changed -= Refresh;
        subscribedInventory = null;
        WuzhongEvents.ItemAdded -= OnItemAdded;
        WuzhongEvents.ItemUsed -= OnItemUsed;
    }

    private void Update()
    {
        EnsureInventorySubscription();
        if (Input.GetKeyDown(toggleKey))
            Toggle();
    }

    private void EnsureInventorySubscription()
    {
        InventorySystem current = InventorySystem.Instance;
        if (current == subscribedInventory) return;
        if (subscribedInventory != null) subscribedInventory.Changed -= Refresh;
        subscribedInventory = current;
        if (subscribedInventory != null) subscribedInventory.Changed += Refresh;
    }

    public void Toggle()
    {
        if (panel == null) return;
        bool show = panelGroup == null || panelGroup.alpha < 0.5f;
        SetVisible(show);
        if (show) Refresh();
    }

    private void SetVisible(bool visible)
    {
        if (panel == null) return;
        if (panelGroup == null) panelGroup = panel.GetComponent<CanvasGroup>();
        if (panelGroup == null) panelGroup = panel.AddComponent<CanvasGroup>();
        panelGroup.alpha = visible ? 1f : 0f;
        panelGroup.interactable = visible;
        panelGroup.blocksRaycasts = visible;
    }

    private void BuildRuntimeUI()
    {
        builtRuntimeUI = true;
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null)
        {
            GameObject canvasObject = new GameObject("Inventory Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;
        }

        panel = CreateUIObject("Inventory Panel", canvas.transform);
        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(760, 900);
        Image bg = panel.AddComponent<Image>();
        bg.color = new Color(0.08f, 0.075f, 0.07f, 0.96f);
        panelGroup = panel.AddComponent<CanvasGroup>();

        TMP_Text title = CreateText("背包", panel.transform, 34, new Vector2(0, 400), new Vector2(650, 70));
        title.alignment = TextAlignmentOptions.Center;
        CreateButton("关闭", panel.transform, new Vector2(300, 400), new Vector2(110, 54), () => SetVisible(false));

        detailText = CreateText("选择一个物品查看详情。", panel.transform, 23, new Vector2(155, 180), new Vector2(330, 280));
        detailText.alignment = TextAlignmentOptions.TopLeft;
        actionButton = CreateButton("使用物品", panel.transform, new Vector2(155, -40), new Vector2(260, 66), UseSelectedItem);
        actionButtonText = actionButton.GetComponentInChildren<TMP_Text>();
        CreateText("I：打开/关闭背包　鼠标：选择物品", panel.transform, 18, new Vector2(0, -390), new Vector2(680, 45));
        SetVisible(false);

        if (FindObjectOfType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
    }

    private static GameObject CreateUIObject(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go;
    }

    private TMP_Text CreateText(string value, Transform parent, int size, Vector2 position, Vector2 dimensions)
    {
        GameObject go = CreateUIObject("Text", parent);
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = dimensions;
        TMP_Text text = go.AddComponent<TextMeshProUGUI>();
        text.text = value;
        text.fontSize = size;
        text.color = new Color(0.91f, 0.86f, 0.73f, 1f);
        text.enableWordWrapping = true;
        return text;
    }

    private Button CreateButton(string label, Transform parent, Vector2 position, Vector2 dimensions, UnityEngine.Events.UnityAction callback)
    {
        GameObject go = CreateUIObject(label + " Button", parent);
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = dimensions;
        Image image = go.AddComponent<Image>();
        image.color = new Color(0.24f, 0.20f, 0.16f, 1f);
        Button button = go.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(callback);
        TMP_Text text = CreateText(label, go.transform, 22, Vector2.zero, dimensions - new Vector2(12, 8));
        text.alignment = TextAlignmentOptions.Center;
        return button;
    }

    public void Refresh()
    {
        InventorySystem inventory = InventorySystem.Instance;
        if (inventory == null)
        {
            if (inventoryText != null) inventoryText.text = "背包系统尚未初始化";
            if (detailText != null) detailText.text = "背包系统尚未初始化";
            return;
        }

        itemButtons.Clear();
        System.Text.StringBuilder output = new System.Text.StringBuilder("物品列表\n\n");
        foreach (InventorySystem.InventoryEntry entry in inventory.Items)
        {
            if (entry.item == null) continue;
            output.Append(entry.item.DisplayName).Append(" × ").Append(entry.quantity).AppendLine();
        }
        if (inventory.Items.Count == 0) output.Append("暂无道具");
        if (inventoryText != null) inventoryText.text = output.ToString();

        if (builtRuntimeUI)
        {
            // Rebuild clickable rows in the left column.
            for (int i = panel.transform.childCount - 1; i >= 0; i--)
            {
                Transform child = panel.transform.GetChild(i);
                if (child.name.StartsWith("Item Row"))
                    Destroy(child.gameObject);
            }

            int row = 0;
            foreach (InventorySystem.InventoryEntry entry in inventory.Items)
            {
                if (entry.item == null) continue;
                ItemDefinition captured = entry.item;
                Button button = CreateButton(captured.DisplayName + " × " + entry.quantity,
                    panel.transform, new Vector2(-250, 285 - row * 64), new Vector2(310, 54),
                    () => SelectItem(captured));
                button.name = "Item Row " + row;
                TMP_Text rowLabel = button.GetComponentInChildren<TMP_Text>();
                if (rowLabel != null)
                {
                    rowLabel.alignment = TextAlignmentOptions.Left;
                    RectTransform labelRect = rowLabel.rectTransform;
                    labelRect.offsetMin = new Vector2(52, 4);
                    labelRect.offsetMax = new Vector2(-6, -4);
                }
                if (captured.Icon != null)
                {
                    GameObject iconObject = CreateUIObject("Item Icon", button.transform);
                    RectTransform iconRect = iconObject.GetComponent<RectTransform>();
                    iconRect.anchorMin = iconRect.anchorMax = new Vector2(0f, 0.5f);
                    iconRect.pivot = new Vector2(0f, 0.5f);
                    iconRect.anchoredPosition = new Vector2(8, 0);
                    iconRect.sizeDelta = new Vector2(38, 38);
                    Image iconImage = iconObject.AddComponent<Image>();
                    iconImage.sprite = captured.Icon;
                    iconImage.preserveAspect = true;
                }
                itemButtons.Add(button);
                row++;
            }
        }

        if (selectedItem != null && inventory.Count(selectedItem) <= 0)
            selectedItem = null;
        UpdateSelectedDetails();
    }

    private void SelectItem(ItemDefinition item)
    {
        selectedItem = item;
        UpdateSelectedDetails();
    }

    private void UpdateSelectedDetails()
    {
        if (detailText == null) return;
        if (selectedItem == null)
        {
            detailText.text = "选择一个物品查看详情。";
            if (actionButton != null) actionButton.interactable = false;
            return;
        }

        InventorySystem inventory = InventorySystem.Instance;
        detailText.text = selectedItem.DisplayName + "\n\n" +
            selectedItem.Description + "\n\n持有数量：" +
            (inventory != null ? inventory.Count(selectedItem).ToString() : "0");
        if (actionButtonText != null)
            actionButtonText.text = selectedItem.IsEquipment ? "装备" : "使用";
        if (actionButton != null)
            actionButton.interactable = selectedItem.IsEquipment || selectedItem.IsUsable;
    }

    private void UseSelectedItem()
    {
        if (selectedItem == null || InventorySystem.Instance == null) return;
        if (!InventorySystem.Instance.Use(selectedItem))
            Debug.Log("该物品当前无法使用。");
        Refresh();
    }

    private void OnItemAdded(string id, string displayName, int amount)
    {
        Refresh();
    }

    private void OnItemUsed(ItemDefinition item)
    {
        Refresh();
    }
}
