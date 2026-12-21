using UnityEngine;

namespace GKItemChest
{
    /// <summary>A small pixel-art wooden chest with iron bands, for the hotbar slot.</summary>
    public static class ChestArt
    {
        public const int W = 18, H = 16;

        // K outline, D dark wood, W wood, L light wood, I iron, i iron highlight, G gold lock, g lock shadow
        static readonly string[] Art =
        {
            "..KKKKKKKKKKKKKK..",
            ".KLLLLLLLLLLLLLLK.",
            "KLWWWWWWWWWWWWWWLK",
            "KIiIIIIIIIIIIIiIIK",
            "KWWWWWWWWWWWWWWWWK",
            "KDWWWWWWWWWWWWWWDK",
            "KKKKKKKKGGKKKKKKKK",
            "KIiIIIIKGgKIIIiIIK",
            "KLWWWWWWKKWWWWWWLK",
            "KWWWWWWWWWWWWWWWWK",
            "KWWWWWWWWWWWWWWWWK",
            "KDWWWWWWWWWWWWWWDK",
            "KIiIIIIIIIIIIIiIIK",
            "KDDDDDDDDDDDDDDDDK",
            ".KKKKKKKKKKKKKKKK.",
            "..................",
        };

        static Texture2D _tex;

        static Color C(char ch)
        {
            switch (ch)
            {
                case 'K': return Hex("1A110B");
                case 'D': return Hex("5A3A20");
                case 'W': return Hex("8A5A30");
                case 'L': return Hex("B07A44");
                case 'I': return Hex("5E6670");
                case 'i': return Hex("A8AFB8");
                case 'G': return Hex("F0C24A");
                case 'g': return Hex("A47A1E");
                default: return new Color(0, 0, 0, 0);
            }
        }

        static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }

        public static Texture2D Get()
        {
            if (_tex != null) return _tex;
            _tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                    _tex.SetPixel(x, H - 1 - y, C(Art[y][x]));
            _tex.Apply();
            return _tex;
        }
    }
}
