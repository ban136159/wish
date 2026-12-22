#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 在当前打开的场景中补齐背包运行对象与 NPC 对话立绘 UI。
/// 不重建场景、不移动现有对象；已有系统会被复用。
/// 菜单：Tools/Wu Zhong/Setup Inventory and Dialogue UI
/// </summary>
public static class WuzhongIntegrationSetup
{
    [MenuItem("Tools/Wu Zhong/Setup Inventory and Dialogue UI")]
    public static void Setup()
    {
        EnsureInventory();
        EnsureDialogueUI();
        EnsureEventSystem();
        EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        EditorUtility.DisplayDialog("雾钟", "背包与对话立绘 UI 已检查/补齐。请保存当前场景，并在 Play 模式测试。", "确定");
    }

    private static void EnsureInventory()
    {
        if (Object.FindObjectOfType<InventorySystem>(true) == null)
        {
            GameObject go = new GameObject("InventorySystem");
            Undo.RegisterCreatedObjectUndo(go, "Create InventorySystem");
            go.AddComponent<InventorySystem>();
        }

        if (Object.FindObjectOfType<InventoryUI>(true) == null)
        {
            GameObject go = new GameObject("InventoryUI");
            Undo.RegisterCreatedObjectUndo(go, "Create InventoryUI");
            go.AddComponent<InventoryUI>();
        }
    }

    private static void EnsureDialogueUI()
    {
        DialogueManager manager = Object.FindObjectOfType<DialogueManager>(true);
        if (manager == null)
        {
            GameObject managerObject = new GameObject("DialogueManager");
            Undo.RegisterCreatedObjectUndo(managerObject, "Create DialogueManager");
            manager = managerObject.AddComponent<DialogueManager>();
        }

        var serialized = new SerializedObject(manager);
        GameObject panel = serialized.FindProperty("dialoguePanel").objectReferenceValue as GameObject;
        Canvas canvas = panel != null ? panel.GetComponentInParent<Canvas>(true) : null;
        if (canvas == null)
        {
            GameObject canvasObject = new GameObject("Dialogue Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Undo.RegisterCreatedObjectUndo(canvasObject, "Create Dialogue Canvas");
            canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        }

        if (panel == null)
        {
            panel = CreateUIObject("Dialogue Panel", canvas.transform);
            RectTransform rect = panel.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0f);
            rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = new Vector2(0, 70);
            rect.sizeDelta = new Vector2(980, 390);
            Image bg = panel.AddComponent<Image>();
            bg.color = new Color(0.045f, 0.04f, 0.035f, 0.94f);
            Undo.RegisterCreatedObjectUndo(panel, "Create Dialogue Panel");
            serialized.FindProperty("dialoguePanel").objectReferenceValue = panel;
        }

        TMP_Text speaker = serialized.FindProperty("speakerText").objectReferenceValue as TMP_Text;
        if (speaker == null)
        {
            speaker = CreateText("Speaker Name", panel.transform, 30, new Vector2(110, 145), new Vector2(690, 60));
            serialized.FindProperty("speakerText").objectReferenceValue = speaker;
        }

        TMP_Text dialogue = serialized.FindProperty("dialogueText").objectReferenceValue as TMP_Text;
        if (dialogue == null)
        {
            dialogue = CreateText("Dialogue Text", panel.transform, 26, new Vector2(110, -10), new Vector2(690, 220));
            dialogue.alignment = TextAlignmentOptions.TopLeft;
            serialized.FindProperty("dialogueText").objectReferenceValue = dialogue;
        }

        TMP_Text hint = serialized.FindProperty("continueHintText").objectReferenceValue as TMP_Text;
        if (hint == null)
        {
            hint = CreateText("Continue Hint", panel.transform, 20, new Vector2(110, -155), new Vector2(690, 45));
            hint.alignment = TextAlignmentOptions.Right;
            serialized.FindProperty("continueHintText").objectReferenceValue = hint;
        }

        Image portrait = serialized.FindProperty("speakerPortraitImage").objectReferenceValue as Image;
        if (portrait == null)
        {
            GameObject portraitObject = CreateUIObject("NPC Portrait", panel.transform);
            RectTransform rect = portraitObject.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 0.5f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.anchoredPosition = new Vector2(28, 0);
            rect.sizeDelta = new Vector2(190, 280);
            portrait = portraitObject.AddComponent<Image>();
            portrait.preserveAspect = true;
            portrait.enabled = false;
            serialized.FindProperty("speakerPortraitImage").objectReferenceValue = portrait;
            Undo.RegisterCreatedObjectUndo(portraitObject, "Create NPC Portrait Image");
        }

        serialized.ApplyModifiedPropertiesWithoutUndo();
        panel.SetActive(false);
        EditorUtility.SetDirty(manager);
    }

    private static void EnsureEventSystem()
    {
        if (Object.FindObjectOfType<EventSystem>() != null) return;
        GameObject go = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        Undo.RegisterCreatedObjectUndo(go, "Create EventSystem");
    }

    private static GameObject CreateUIObject(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go;
    }

    private static TMP_Text CreateText(string name, Transform parent, int fontSize, Vector2 position, Vector2 size)
    {
        GameObject go = CreateUIObject(name, parent);
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        TMP_Text text = go.AddComponent<TextMeshProUGUI>();
        text.enableAutoSizing = true;
        text.fontSizeMin = 17;
        text.fontSizeMax = fontSize;
        text.fontSize = fontSize;
        text.color = new Color(0.92f, 0.87f, 0.76f, 1f);
        text.text = name == "Speaker Name" ? "人物姓名" : (name == "Continue Hint" ? "按 E 继续" : "对话内容将在这里显示。");
        text.enableWordWrapping = true;
        return text;
    }
}
#endif
