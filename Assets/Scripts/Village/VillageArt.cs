using System;
using UnityEngine;

/// <summary>图集坐标以左上为原点。按实际可见边界切图，四个朝向以同一脚底为原点。</summary>
public sealed class VillageArt
{
    public readonly Sprite[] Buildings, Cast, Props;

    public VillageArt()
    {
        Buildings = Read("Village", 1536, 1024, new[] {
            new RectInt(46,83,415,386), new RectInt(519,57,500,421), new RectInt(1140,10,286,485),
            new RectInt(28,539,455,455), new RectInt(530,541,476,455), new RectInt(1064,581,443,401)
        });
        Cast = Read("Cast", 1448, 1086, new[] {
            new RectInt(20,17,350,355), new RectInt(381,24,337,348), new RectInt(729,23,321,349), new RectInt(1061,19,368,353),
            new RectInt(133,385,154,305), new RectInt(471,389,170,301), new RectInt(817,386,155,304), new RectInt(1136,385,211,305),
            new RectInt(135,731,140,315), new RectInt(478,731,140,315), new RectInt(828,732,135,314), new RectInt(1177,719,132,339)
        });
        Props = Read("Props", 1254, 1254, new[] {
            new RectInt(7,4,307,303), new RectInt(342,10,250,297), new RectInt(640,76,294,199), new RectInt(965,31,274,276),
            new RectInt(51,331,210,281), new RectInt(387,322,155,291), new RectInt(636,327,296,287), new RectInt(959,375,282,201),
            new RectInt(88,641,140,282), new RectInt(331,690,276,224), new RectInt(662,650,239,273), new RectInt(944,672,297,221),
            new RectInt(48,954,219,290), new RectInt(315,1019,310,164), new RectInt(638,1038,291,145), new RectInt(1010,945,188,296)
        });
    }

    private static Sprite[] Read(string name, int width, int height, RectInt[] regions)
    {
        Texture2D sheet = Resources.Load<Texture2D>("Wuzhong/" + name);
        if (sheet == null) throw new InvalidOperationException("缺失雾钟图集 " + name);
        float sx = (float)sheet.width / width, sy = (float)sheet.height / height;
        var sprites = new Sprite[regions.Length];
        for (int i = 0; i < regions.Length; i++)
        {
            RectInt r = regions[i];
            var rect = new Rect(r.x * sx, (height - r.yMax) * sy, r.width * sx, r.height * sy);
            // 统一一单位高，摆放时按目标世界高度等比缩放。
            sprites[i] = Sprite.Create(sheet, rect, new Vector2(.5f, 0), rect.height, 0, SpriteMeshType.FullRect);
            sprites[i].name = name + "_" + i;
        }
        return sprites;
    }
}
