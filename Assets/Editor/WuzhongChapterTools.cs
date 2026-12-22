#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class WuzhongChapterTools
{
    public const string ChapterPath = "Assets/Scenes/WuzhongVillage_Return.unity";

    [MenuItem("雾钟/打开归村篇")]
    public static void Open()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            EditorSceneManager.OpenScene(ChapterPath);
    }

    [MenuItem("雾钟/遮挡/让选中建筑按底边排序")]
    public static void SortSelection()
    {
        var player = Object.FindObjectOfType<PlayerController>();
        var actor = player == null ? null : player.GetComponentInChildren<SpriteRenderer>();
        int count = 0;
        foreach (var root in Selection.transforms)
        {
            if (EditorUtility.IsPersistent(root) || root.GetComponentInChildren<PlayerController>() != null ||
                root.GetComponentInParent<PlayerController>() != null) continue;
            var sprites = root.GetComponentsInChildren<SpriteRenderer>();
            if (sprites.Length == 0) continue;
            var lowest = sprites[0];
            foreach (var sprite in sprites)
                if (sprite.bounds.min.y < lowest.bounds.min.y) lowest = sprite;
            var group = root.GetComponent<SortingGroup>();
            if (sprites.Length > 1 || lowest.transform != root || group != null)
            {
                if (group == null) group = Undo.AddComponent<SortingGroup>(root.gameObject);
                Undo.RecordObject(group,"建筑外部排序层");
                group.sortingLayerID = actor != null ? actor.sortingLayerID : lowest.sortingLayerID;
                foreach (var child in root.GetComponentsInChildren<WuzhongYSort>())
                {
                    if (child.transform == root) continue;
                    Undo.RecordObject(child,"统一由建筑根节点计算顺序");
                    child.enabled = false;
                }
            }
            else if (actor != null)
            {
                Undo.RecordObject(lowest,"角色与建筑使用相同排序层");
                lowest.sortingLayerID = actor.sortingLayerID;
            }
            var sort = root.GetComponent<WuzhongYSort>();
            if (sort == null) sort = Undo.AddComponent<WuzhongYSort>(root.gameObject);
            Undo.RecordObject(sort,"按底边排序");
            sort.enabled = true;
            var data = new SerializedObject(sort);
            data.FindProperty("targetRenderer").objectReferenceValue = lowest;
            data.FindProperty("useSpriteBottom").boolValue = true;
            data.FindProperty("footOffsetY").floatValue = 0;
            if (player != null)
                data.FindProperty("orderScale").intValue = new SerializedObject(player).FindProperty("sortOrderScale").intValue;
            data.ApplyModifiedProperties();
            EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
            count++;
        }
        Debug.Log($"已为 {count} 栋选中建筑设置底边排序。可将门槛 Transform 指定为 Foot Anchor，再按需保存场景。");
    }
}
#endif
