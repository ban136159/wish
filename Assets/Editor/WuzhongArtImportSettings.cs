#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

/// <summary>
/// 为复制到 Assets/WuzhongArt 的美术资源设置 Unity 2D 导入参数。
/// 菜单：Tools/Wu Zhong/Configure Imported Art
/// </summary>
public static class WuzhongArtImportSettings
{
    private const string ArtRoot = "Assets/WuzhongArt";

    [MenuItem("Tools/Wu Zhong/Configure Imported Art")]
    public static void Configure()
    {
        string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { ArtRoot });
        int changed = 0;

        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) continue;

            bool referenceSheet = path.Contains("/ReferenceSheets/");
            importer.textureType = referenceSheet ? TextureImporterType.Default : TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = !referenceSheet;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;

            if (path.Contains("/Characters/Player/"))
                importer.spritePixelsPerUnit = 64f;
            else if (path.Contains("/Buildings/"))
                importer.spritePixelsPerUnit = 128f;
            else if (path.Contains("/NPC/Portraits/"))
                importer.spritePixelsPerUnit = 100f;

            importer.SaveAndReimport();
            changed++;
        }

        AssetDatabase.Refresh();
        EditorUtility.DisplayDialog("雾钟美术导入", "已配置 " + changed + " 张图片。角色 PPU=64，建筑 PPU=128，NPC 立绘 PPU=100；参考图集保留为普通纹理。", "确定");
    }
}
#endif
