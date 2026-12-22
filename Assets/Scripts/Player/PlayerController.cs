using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 《雾钟》主角控制器：四方向移动、按住 Shift 跑步、待机呼吸、移动微动和 Y 轴显示排序。
/// 根物体负责 Rigidbody2D 移动；SpriteRenderer 可放在根物体或 Visual 子物体上。
/// 不会自动创建或修改碰撞箱。
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController : MonoBehaviour
{
    [Header("移动设置")]
    [SerializeField, Min(0f)] private float moveSpeed = 3.5f;

    [SerializeField] private bool fourDirections = true;
    [SerializeField, Min(1f)] private float runMultiplier = 1.6f;
    private bool running;

    [Header("方向图（保留旧场景的斜向素材）")]
    [SerializeField] private Sprite downSprite;
    [SerializeField] private Sprite upSprite;
    [SerializeField] private Sprite leftSprite;
    [SerializeField] private Sprite rightSprite;
    [SerializeField] private Sprite downLeftSprite;
    [SerializeField] private Sprite downRightSprite;
    [SerializeField] private Sprite upLeftSprite;
    [SerializeField] private Sprite upRightSprite;

    [Header("Y轴遮挡排序")]
    [Tooltip("有独立的脚底节点时指定，节点不要跟随呼吸或步幅动画。")]
    [SerializeField] private Transform footAnchor;
    [Tooltip("没有手动偏移时，按静止姿势下的图片底边排序。根节点已在脚下的旧场景可以关闭。")]
    [SerializeField] private bool useSpriteFeet = true;
    [Tooltip("保留旧场景的根节点手动偏移。")]
    [SerializeField] private float sortOffsetY = 0f;
    [Tooltip("每个 Unity 单位转换成的排序刻度。必须与场景建筑的 WuzhongYSort 保持一致。")]
    [SerializeField, Min(1)] private int sortOrderScale = 100;

    [Header("待机呼吸")]
    [Tooltip("待机时轻微缩放幅度。设为 0 可关闭。")]
    [SerializeField, Range(0f, 0.08f)] private float idleBreathAmount = 0.025f;
    [SerializeField, Min(0f)] private float idleBreathSpeed = 2.2f;

    [Header("移动上下微动")]
    [Tooltip("每次上下摆动的高度（Unity 单位）。设为 0 可关闭。")]
    [SerializeField, Range(0f, 0.2f)] private float moveBobAmount = 0.08f;
    [Tooltip("上下摆动速度。")]
    [SerializeField, Min(0f)] private float moveBobSpeed = 10f;

    private Rigidbody2D rb;
    private SortingGroup sortingGroup;
    private SpriteRenderer spriteRenderer;
    private Transform visualRoot;
    private Vector2 moveInput;
    private Vector2 lastFacing = Vector2.down;
    private Vector3 visualStartPosition;
    private Vector3 visualStartScale;
    private float animationTime;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        sortingGroup = GetComponent<SortingGroup>();
        rb.gravityScale = 0f;
        rb.freezeRotation = true;

        spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer == null)
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();

        if (spriteRenderer != null && spriteRenderer.transform == transform)
        {
            SpriteRenderer source = spriteRenderer;
            GameObject visualObject = new GameObject("Visual");
            visualRoot = visualObject.transform;
            visualRoot.SetParent(transform, false);
            visualRoot.localPosition = Vector3.zero;
            visualRoot.localRotation = Quaternion.identity;
            visualRoot.localScale = Vector3.one;

            SpriteRenderer target = visualObject.AddComponent<SpriteRenderer>();
            target.sprite = source.sprite;
            target.color = source.color;
            target.sharedMaterial = source.sharedMaterial;
            target.sortingLayerID = source.sortingLayerID;
            target.sortingOrder = source.sortingOrder;
            target.flipX = source.flipX;
            target.flipY = source.flipY;
            target.drawMode = source.drawMode;
            target.maskInteraction = source.maskInteraction;
            target.enabled = source.enabled;
            target.spriteSortPoint = source.spriteSortPoint;
            source.enabled = false;
            spriteRenderer = target;
        }
        else if (spriteRenderer != null)
        {
            visualRoot = spriteRenderer.transform;
        }

        if (visualRoot != null)
        {
            visualStartPosition = visualRoot.localPosition;
            visualStartScale = visualRoot.localScale;
        }
        else
        {
            Debug.LogWarning("PlayerController：找不到 SpriteRenderer，请给 Player 添加角色图片。", this);
        }

        UpdateFacingSprite();
    }

    public void SetSprites(Sprite front, Sprite back, Sprite left, Sprite right)
    {
        downSprite = front;
        upSprite = back;
        leftSprite = left;
        rightSprite = right;
        UpdateFacingSprite();
    }

    private void Update()
    {
        // 对话期间锁定移动，避免角色在阅读台词或选择选项时继续行走。
        if (WuzhongInput.BlockWorld)
        {
            moveInput = Vector2.zero;
            return;
        }

        // 支持旧 Input Manager 的方向键与 WASD。
        moveInput = new Vector2(
            Input.GetAxisRaw("Horizontal"),
            Input.GetAxisRaw("Vertical")
        );
        if (fourDirections && moveInput.x != 0 && moveInput.y != 0)
        {
            if (Mathf.Abs(moveInput.x) > Mathf.Abs(moveInput.y)) moveInput.y = 0;
            else moveInput.x = 0;
        }
        moveInput.Normalize();
        running = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);

        if (moveInput.sqrMagnitude > 0.001f)
        {
            // 保留斜向信息，供八方向图片选择使用。
            lastFacing = moveInput;
            UpdateFacingSprite();
        }
    }

    private void FixedUpdate()
    {
        Vector2 velocity = WuzhongInput.BlockWorld ? Vector2.zero :
            moveInput * (moveSpeed * (running ? runMultiplier : 1f));
#if UNITY_6000_0_OR_NEWER
        rb.linearVelocity = velocity;
#else
        rb.velocity = velocity;
#endif
    }

    private void LateUpdate()
    {
        if (visualRoot == null || spriteRenderer == null)
            return;

        // 与 WuzhongYSort 使用相同的公式和刻度：
        // Y 越低（越靠近屏幕前方），sortingOrder 越大。
        float sortY = transform.position.y + sortOffsetY;
        if (footAnchor != null) sortY = footAnchor.position.y;
        else if (useSpriteFeet && Mathf.Approximately(sortOffsetY, 0f) && spriteRenderer.sprite != null)
        {
            // 使用动画前的本地姿势，避免每一次抬脚都切换到屋檐后面。
            Bounds bounds = spriteRenderer.sprite.bounds;
            float bottom = spriteRenderer.flipY ? -bounds.max.y : bounds.min.y;
            Vector3 point = visualStartPosition + visualRoot.localRotation * (Vector3.up * (bottom * visualStartScale.y));
            sortY = visualRoot.parent.TransformPoint(point).y;
        }
        int order = WuzhongYSort.Order(sortY, sortOrderScale) + 1;
        if (sortingGroup != null && sortingGroup.enabled) sortingGroup.sortingOrder = order;
        else spriteRenderer.sortingOrder = order;

        animationTime += Time.deltaTime;
        bool isMoving = moveInput.sqrMagnitude > 0.001f;

        float breath = Mathf.Sin(animationTime * idleBreathSpeed) * idleBreathAmount;
        float scaleX = 1f + breath * (isMoving ? 0.35f : 1f);
        float scaleY = 1f - breath * 0.25f;
        visualRoot.localScale = new Vector3(
            visualStartScale.x * scaleX,
            visualStartScale.y * scaleY,
            visualStartScale.z
        );

        float bob = isMoving
            ? Mathf.Abs(Mathf.Sin(animationTime * moveBobSpeed)) * (Mathf.Abs(lastFacing.x) > 0f ? 0.35f : 0.6f) * moveBobAmount
            : 0f;
        visualRoot.localPosition = visualStartPosition + Vector3.up * bob;
    }

    private void UpdateFacingSprite()
    {
        if (spriteRenderer == null)
            return;

        Sprite targetSprite;

        // 当 X、Y 都有输入时，使用对应的独立斜向图片。
        if (Mathf.Abs(lastFacing.x) > 0.1f && Mathf.Abs(lastFacing.y) > 0.1f)
        {
            if (lastFacing.x < 0f)
                targetSprite = lastFacing.y > 0f ? upLeftSprite : downLeftSprite;
            else
                targetSprite = lastFacing.y > 0f ? upRightSprite : downRightSprite;
        }
        else if (Mathf.Abs(lastFacing.y) > 0.1f)
        {
            targetSprite = lastFacing.y > 0f ? upSprite : downSprite;
        }
        else
        {
            targetSprite = lastFacing.x < 0f ? leftSprite : rightSprite;
        }

        // 对应方向未配置图片时，保留上一张有效图片，避免角色变空白。
        if (targetSprite != null)
            spriteRenderer.sprite = targetSprite;
    }

    private void OnValidate()
    {
        moveSpeed = Mathf.Max(0f, moveSpeed);
        sortOrderScale = Mathf.Max(1, sortOrderScale);
        idleBreathSpeed = Mathf.Max(0f, idleBreathSpeed);
        moveBobSpeed = Mathf.Max(0f, moveBobSpeed);
    }
}
