#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>运行中只读检查。无需移动玩家，不触发任务或变更背包。</summary>
public static class WuzhongReturnChecks
{
    [MenuItem("雾钟/检查归村篇运行状态")]
    public static void Check()
    {
        if (!Application.isPlaying || SceneManager.GetActiveScene().path != WuzhongChapterTools.ChapterPath)
        {
            Debug.LogWarning("请先在归村篇进入 Play，再运行检查。");
            return;
        }
        var player = Object.FindObjectOfType<PlayerController>();
        CheckState(player != null && player.GetComponent<PlayerInteractor>() != null, "主角与交互器");
        CheckState(Camera.main != null && Camera.main.GetComponent<WuzhongCameraFollow2D>() != null, "跟随相机");
        CheckState(InventorySystem.Instance != null && Object.FindObjectOfType<InventoryUI>() != null, "行囊");
        CheckState(DialogueManager.Instance != null,"对话管理器");
        var points = Object.FindObjectsOfType<VillagePoint>();
        CheckState(points.Length == 18, "交互点数量");
        foreach (var point in points)
        {
            var trigger = point.GetComponent<Collider2D>();
            CheckState(trigger != null && trigger.isTrigger && !string.IsNullOrEmpty(point.InteractionPrompt),point.name);
        }
        var buildings = Object.FindObjectsOfType<SpriteRenderer>();
        int houses = 0;
        foreach (var sr in buildings)
        {
            if (sr.sprite == null || !sr.sprite.name.StartsWith("Village_",StringComparison.Ordinal)) continue;
            houses++;
            var order = sr.sortingOrder;
            float y = sr.transform.position.y;
            CheckState(order == WuzhongYSort.Order(y) && order < WuzhongYSort.Order(y-.1f) &&
                order > WuzhongYSort.Order(y+.1f),sr.name + " 门槛前后排序");
            CheckState(sr.GetComponent<BoxCollider2D>() != null,sr.name + " 基座");
        }
        CheckState(houses == 11,"房屋数量");
        Canvas.ForceUpdateCanvases();
        foreach (var canvas in Object.FindObjectsOfType<Canvas>())
        {
            if (!canvas.name.StartsWith("雾钟 · ",StringComparison.Ordinal)) continue;
            foreach (var label in canvas.GetComponentsInChildren<Text>(true))
            {
                Rect r = label.rectTransform.rect;
                CheckState(r.width > 0 && r.height > 0,canvas.name + " 文本尺寸");
                CheckState(label.font != null && label.font.HasCharacter('雾'),canvas.name + " 中文字形");
            }
        }
        Debug.Log("归村篇运行检查通过。已检查主角、相机、行囊、对话、中文字体、18 个交互点和 11 栋建筑。");
    }

    private static void CheckState(bool ok, string subject)
    {
        if (!ok) throw new InvalidOperationException("雾钟检查未通过 · " + subject);
    }
}
#endif
