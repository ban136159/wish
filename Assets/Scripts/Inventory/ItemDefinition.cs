using UnityEngine;

/// <summary>
/// 可在 Project 面板中创建的物品配置。用 Create > Wu Zhong > Item Definition 创建。
/// </summary>
[CreateAssetMenu(fileName = "NewItem", menuName = "Wu Zhong/Item Definition")]
public sealed class ItemDefinition : ScriptableObject
{
    [Header("基础信息")]
    [SerializeField] private string itemId;
    [SerializeField] private string displayName;
    [TextArea(2, 5)] [SerializeField] private string description;
    [SerializeField] private Sprite icon;
    [Min(1)] [SerializeField] private int maxStack = 99;

    [Header("装备")]
    [SerializeField] private bool isEquipment;
    [SerializeField] private EquipmentSlot equipmentSlot;

    [Header("使用")]
    [Tooltip("勾选后可在背包中使用；实际效果通过 ItemUsed 事件交给具体玩法系统处理。")]
    [SerializeField] private bool isUsable;
    [Tooltip("使用后是否消耗 1 个。装备类物品不会因此被消耗。")]
    [SerializeField] private bool consumeOnUse = true;
    [TextArea(1, 3)]
    [SerializeField] private string useMessage = "使用了物品。";

    public string ItemId => itemId;
    public string DisplayName => string.IsNullOrWhiteSpace(displayName) ? name : displayName;
    public string Description => description;
    public Sprite Icon => icon;
    public int MaxStack => Mathf.Max(1, maxStack);
    public bool IsEquipment => isEquipment;
    public EquipmentSlot Slot => equipmentSlot;
    public bool IsUsable => isUsable;
    public bool ConsumeOnUse => consumeOnUse;
    public string UseMessage => useMessage;

    // 运行时构造的剧情道具与 Inspector 中的物品共用同一套背包 API。
    public static ItemDefinition Create(string id, string title, string details, Sprite image,
        EquipmentSlot slot = EquipmentSlot.None, string readText = null, bool consumable = false)
    {
        var item = CreateInstance<ItemDefinition>();
        item.name = item.itemId = id;
        item.displayName = title;
        item.description = details;
        item.icon = image;
        item.isEquipment = slot != EquipmentSlot.None;
        item.equipmentSlot = slot;
        item.isUsable = !string.IsNullOrEmpty(readText);
        item.useMessage = readText;
        item.consumeOnUse = consumable;
        return item;
    }

    private void OnValidate()
    {
        if (string.IsNullOrWhiteSpace(itemId))
            itemId = name;
        maxStack = Mathf.Max(1, maxStack);
    }
}

public enum EquipmentSlot
{
    None,
    Head,
    Body,
    Accessory,
    MainHand,
    OffHand
}
