using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>方形设计安全区，横屏与 9:16 均至少留出 1080×1080。旧场景可继续用已有 TMP 引用。</summary>
public static class WuzhongView
{
    public static readonly Color Ink = new Color32(17, 30, 31, 248);
    public static readonly Color Jade = new Color32(39, 62, 61, 255);
    public static readonly Color Paper = new Color32(235, 226, 199, 255);
    public static readonly Color Gold = new Color32(217, 180, 113, 255);
    public static readonly Color Seal = new Color32(143, 54, 40, 255);
    private static Font font;

    public static Canvas Overlay(string name, int order)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = order;
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        if (Object.FindObjectOfType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        return canvas;
    }

    public static RectTransform Box(Transform parent, string name, float x, float y, float w, float h)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
        rect.sizeDelta = new Vector2(w, h);
        rect.anchoredPosition = new Vector2(x, y);
        return rect;
    }

    public static Image Panel(Transform parent, string name, float x, float y, float w, float h, Color color)
    {
        var image = Box(parent, name, x, y, w, h).gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    public static Image Picture(Transform parent, float x, float y, float w, float h, Sprite sprite)
    {
        var image = Panel(parent, "图像", x, y, w, h, Color.white);
        image.preserveAspect = true;
        image.sprite = sprite;
        image.enabled = sprite != null;
        return image;
    }

    public static Text Label(Transform parent, string value, float x, float y, float w, float h,
        int size = 30, TextAnchor align = TextAnchor.MiddleCenter, Color? color = null)
    {
        var text = Box(parent, "文字", x, y, w, h).gameObject.AddComponent<Text>();
        if (font == null)
        {
            font = Resources.Load<Font>("Wuzhong/Chinese");
            if (font == null)
                font = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei", "SimHei", "SimSun",
                    "PingFang SC", "Noto Sans CJK SC", "Source Han Sans SC", "WenQuanYi Zen Hei", "Arial" }, 40);
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }
        text.font = font;
        text.fontSize = size;
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = Mathf.Min(19, size);
        text.resizeTextMaxSize = size;
        text.color = color ?? Paper;
        text.alignment = align;
        text.raycastTarget = false;
        text.text = value;
        return text;
    }

    public static Button MakeButton(Transform parent, string title, float x, float y, float w, float h,
        UnityEngine.Events.UnityAction onClick, Color? tint = null)
    {
        var bg = Panel(parent, title, x, y, w, h, tint ?? Jade);
        bg.raycastTarget = true;
        var button = bg.gameObject.AddComponent<Button>();
        button.targetGraphic = bg;
        // 方向键和回车由背包统一处理，避免重复提交。
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        button.onClick.AddListener(onClick);
        Label(bg.transform, title, 0, 0, w - 14, h - 6, 28);
        return button;
    }
}
