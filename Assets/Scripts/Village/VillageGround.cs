using UnityEngine;

/// <summary>按世界坐标绘制石板、河岸和木桥。水线的几何数据也供河道阻挡与漂浮物使用。</summary>
public static class VillageGround
{
    public const int Extent = 34;
    public const int Density = 24;
    public const float BridgeHalfWidth = 1.35f;
    public const float RiverHalfWidth = 1.9f;
    public static float River(float y) => 11f + Mathf.Sin(y * .26f) * 1.2f + Mathf.Sin(y * .64f) * .32f;

    private static int Noise(int x, int y)
    {
        unchecked
        {
            int n = x * 15731 + y * 789221;
            n = (n << 13) ^ n;
            return (n * (n * n * 15731 + 789221) + 1376312589) & 0x7fffffff;
        }
    }

    private static Color32 Tint(int r, int g, int b, int v)
    {
        return new Color32((byte)(r + v), (byte)(g + v), (byte)(b + v), 255);
    }

    public static Sprite Create(bool indoors)
    {
        int size = (indoors ? 18 : Extent * 2) * Density;
        var pixels = new Color32[size * size];
        for (int j = 0; j < size; j++)
        {
            float y = (j - size / 2f) / Density;
            float river = River(y);
            float lane = Mathf.Sin(y * .46f) * .43f;
            for (int i = 0; i < size; i++)
            {
                float x = (i - size / 2f) / Density;
                int hash = Noise(i, j);
                int grain = hash % 9 - 4;
                int patch = Noise(i / 4, j / 4) % 7 - 3;
                int variation = Noise(i / 19, j / 17) % 7 - 3;
                int v = grain + patch + variation;
                Color32 color;
                float bank = Mathf.Abs(x - river) - RiverHalfWidth;
                if (indoors)
                {
                    int row = j / 10;
                    int board = (i + row * 23) % 63;
                    int wood = grain + Noise((i + row * 23) / 63, row) % 12;
                    color = Mathf.Abs(x) > 6 || Mathf.Abs(y) > 4.5f ? Tint(12,20,22,0) :
                        j % 10 == 0 || board == 0 ? Tint(32,28,25,grain) : Tint(68,49,39,wood);
                }
                else if (Mathf.Abs(y) < BridgeHalfWidth && Mathf.Abs(x - 11) < 3.4f)
                {
                    int board = i % 9;
                    int level = Mathf.Abs(y) > 1.21f ? -16 : board == 0 ? -38 : board == 1 ? 17 : 0;
                    if ((j % 52 == 0 || j % 52 == 51) && board == 5) level = -30;
                    color = Tint(102,77,54,grain + level + Noise(i / 9,j / 17) % 9);
                }
                else if (bank < .2f + v * .01f)
                {
                    if (bank > -.12f) color = Tint(62,77,70, v * 2);
                    else color = Tint(22,55,59,grain + Noise(i / 11, j / 2) % 9 + (bank > -.28f ? 12 : 0));
                }
                else
                {
                    float edge = Mathf.Min(Mathf.Abs(x - lane) - 1.38f, Mathf.Abs(y) - 1.32f);
                    if (x > -10 && x < 7) edge = Mathf.Min(edge, Mathf.Abs(y + 7) - 1.09f);
                    if (y > 0 && y < 11) edge = Mathf.Min(edge, Mathf.Abs(x + 10) - .95f);
                    if (y > 11 && y < 15) edge = Mathf.Min(edge, Mathf.Abs(x + 4) - 1.03f);
                    edge = Mathf.Min(edge, Mathf.Max(Mathf.Abs(x) - 4.4f, Mathf.Abs(y - 1) - 2.8f));
                    if (edge < variation * .06f + patch * .035f + grain * .014f)
                    {
                        int r = j / 10, k = i + r * 11, brick = Noise(k / 21, r);
                        int d = Mathf.Min(j % 10, k % 21);
                        int cut = d == 0 || (j % 10 == 9 && k % 21 == 20) ? -29 : d == 1 ? 9 : 0;
                        color = Tint(77,87,84,grain + patch + brick % 15 + cut);
                    }
                    else
                    {
                        int moss = (hash % 29 == 0 ? 17 : 0) + v + Noise(i/7,j/9) % 7;
                        color = Tint(36,56,49,moss);
                    }
                }
                pixels[j * size + i] = color;
            }
        }
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.SetPixels32(pixels);
        tex.Apply(false, true);
        return Sprite.Create(tex, new Rect(0,0,size,size), new Vector2(.5f,.5f), Density, 0, SpriteMeshType.FullRect);
    }

    public static Sprite SoftLight(bool mist)
    {
        const int size = 128;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        for (int j = 0; j < size; j++)
        for (int i = 0; i < size; i++)
        {
            float x = (i - 64f) / 64f, y = (j - 64f) / 64f;
            float falloff = Mathf.Clamp01(1 - x*x - y*y);
            float alpha = falloff * falloff;
            if (mist) alpha *= .32f + .8f * Mathf.PerlinNoise(x * 4 + 5, y * 3 + 5);
            tex.SetPixel(i, j, new Color(1,1,1,alpha));
        }
        tex.Apply(false,true);
        return Sprite.Create(tex, new Rect(0,0,size,size), new Vector2(.5f,.5f), size, 0, SpriteMeshType.FullRect);
    }
}
