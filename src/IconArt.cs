using System.Collections.Generic;
using UnityEngine;

namespace GKItemChest
{
    /// <summary>
    /// Item icons at any size. The game's icon art has a pure blue marker line round every item that its own shader hides;
    /// it is taken out here. Whole-number sizes are drawn pixel for pixel, in-between sizes from an enlarged copy, so an
    /// icon takes up the same share of its cell at every resolution.
    /// </summary>
    public static class IconArt
    {
        class Sheet { public Color32[] Px; public int W, H; }
        static readonly Dictionary<Texture, Sheet> Sheets = new Dictionary<Texture, Sheet>();
        static readonly Dictionary<Sprite, Texture2D[]> Baked = new Dictionary<Sprite, Texture2D[]>();
        const int MaxUp = 6;

        /// <summary>Drops the readable copies of the icon sheets (the finished icons stay).</summary>
        public static void Forget() => Sheets.Clear();

        /// <param name="unit">Virtual units per icon pixel, before fitting it to the room there is.</param>
        public static void Draw(Sprite s, Rect cell, float unit, float room)
        {
            if (s == null || Event.current.type != EventType.Repaint) return;
            var tr = s.textureRect;
            unit = Mathf.Min(unit, room / Mathf.Max(1f, Mathf.Max(tr.width, tr.height)));
            float k = Mathf.Max(0.01f, GUI.matrix.m00), real = unit * k;
            int up = Mathf.Abs(real - Mathf.Round(real)) < 0.02f && real > 0.9f ? 1 : Mathf.Clamp(Mathf.CeilToInt(real), 2, MaxUp);
            var tex = Get(s, up);
            if (tex == null) return;
            float w = tr.width * unit, h = tr.height * unit;
            GUI.DrawTexture(new Rect(GameArt.Snap(cell.center.x - w / 2f, k), GameArt.Snap(cell.center.y - h / 2f, k), w, h), tex);
        }

        static Texture2D Get(Sprite s, int up)
        {
            if (!Baked.TryGetValue(s, out var set)) Baked[s] = set = new Texture2D[MaxUp + 1];
            if (set[up] != null) return set[up];
            var sheet = Read(s.texture);
            if (sheet == null) return null;
            var tr = s.textureRect;
            int x0 = Mathf.RoundToInt(tr.x), y0 = Mathf.RoundToInt(tr.y), w = Mathf.Max(1, Mathf.RoundToInt(tr.width)), h = Mathf.Max(1, Mathf.RoundToInt(tr.height));
            var clear = new Color32(0, 0, 0, 0);
            var px = new Color32[w * up * h * up];
            for (int y = 0; y < h * up; y++)
                for (int x = 0; x < w * up; x++)
                {
                    int sx = x0 + x / up, sy = y0 + y / up;
                    var c = sx < 0 || sy < 0 || sx >= sheet.W || sy >= sheet.H ? clear : sheet.Px[sy * sheet.W + sx];
                    px[y * w * up + x] = c.a == 0 || c.b >= 250 && c.r <= 6 && c.g <= 6 ? clear : c;
                }
            var t = new Texture2D(w * up, h * up, TextureFormat.RGBA32, false) { filterMode = up > 1 ? FilterMode.Bilinear : FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            t.SetPixels32(px);
            t.Apply(false, true);
            return set[up] = t;
        }

        /// <summary>A readable copy of an icon sheet (the originals aren't CPU-readable).</summary>
        static Sheet Read(Texture2D tex)
        {
            if (tex == null) return null;
            if (Sheets.TryGetValue(tex, out var sh)) return sh;
            var rt = RenderTexture.GetTemporary(tex.width, tex.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var prev = RenderTexture.active;
            try
            {
                Graphics.Blit(tex, rt);
                RenderTexture.active = rt;
                var copy = new Texture2D(tex.width, tex.height, TextureFormat.RGBA32, false);
                copy.ReadPixels(new Rect(0, 0, tex.width, tex.height), 0, 0);
                copy.Apply();
                sh = new Sheet { Px = copy.GetPixels32(), W = tex.width, H = tex.height };
                Object.Destroy(copy);
            }
            finally { RenderTexture.active = prev; RenderTexture.ReleaseTemporary(rt); }
            return Sheets[tex] = sh;
        }
    }
}
