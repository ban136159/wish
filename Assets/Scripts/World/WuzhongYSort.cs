using UnityEngine;
using UnityEngine.Rendering;

/// <summary>按落地点排序。组合建筑只调整根 SortingGroup，保留屋顶、门与墙的内部顺序。</summary>
[DisallowMultipleComponent]
public class WuzhongYSort : MonoBehaviour
{
    [Tooltip("手动指定门槛或脚底，优先于自动取底边。")]
    [SerializeField] private Transform footAnchor;
    [Tooltip("旧场景沿用偏移量。新挂载的单张图默认取实际世界底边。")]
    [SerializeField] private bool useSpriteBottom;
    [SerializeField] private float footOffsetY = -1f;
    [SerializeField, Min(1)] private int orderScale = 100;
    [SerializeField] private SpriteRenderer targetRenderer;
    private SortingGroup group;

    public const int GroundOrder = -32000;
    public const int RoadOrder = -31900;

    public static int Order(float y, int scale = 100)
    {
        return Mathf.RoundToInt(Mathf.Clamp(-y * Mathf.Max(1, scale), -30000, 30000));
    }

    private void Reset()
    {
        targetRenderer = GetComponent<SpriteRenderer>();
        footOffsetY = 0;
        useSpriteBottom = targetRenderer != null;
    }

    public void SetAnchor(Transform anchor, float offset = 0f)
    {
        footAnchor = anchor;
        footOffsetY = offset;
        Apply();
    }

    private void Awake()
    {
        group = GetComponent<SortingGroup>();
        if (targetRenderer == null) targetRenderer = GetComponent<SpriteRenderer>();
        Apply();
    }

    private void LateUpdate() => Apply();

    private void Apply()
    {
        float y = footAnchor != null ? footAnchor.position.y :
            useSpriteBottom && targetRenderer != null ? targetRenderer.bounds.min.y : transform.position.y;
        int order = Order(y + footOffsetY, orderScale);
        if (group != null && group.enabled) group.sortingOrder = order;
        else if (targetRenderer != null) targetRenderer.sortingOrder = order;
    }
}
