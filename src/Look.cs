using System;
using System.Collections.Generic;
using UnityEngine;

namespace GKItemChest
{
    /// <summary>Drawing helpers in the game's own style: dark windows, brown strips, game buttons and pixel text (see GameArt).</summary>
    public static class Look
    {
        public static readonly Color Slate = Hex("1E1F25");
        public static readonly Color Text = Hex("E6DCC6");
        public static readonly Color Text2 = Hex("9C968A");
        public static readonly Color Title = Hex("E9BE81");
        public static readonly Color Yellow = Hex("FFE35A");
        public static readonly Color Outline = Hex("120F0C");
        public static readonly Color Edge = Hex("1A140E");
        public static readonly Color Dark = Hex("3A2E22");
        public static readonly Color Blue = Hex("2D4E86");
        public static readonly Color Red = Hex("9B2C1E");
        public static readonly Color Green = Hex("3F5A3A");
        public static readonly Color Gold = Hex("F4D58A");

        static readonly Dictionary<Color, Texture2D> Tex = new Dictionary<Color, Texture2D>();
        static readonly Dictionary<string, GUIStyle> Styles = new Dictionary<string, GUIStyle>();

        public static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }

        public static Texture2D Solid(Color c)
        {
            if (Tex.TryGetValue(c, out var t) && t != null) return t;
            t = new Texture2D(1, 1, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
            t.SetPixel(0, 0, c); t.Apply();
            Tex[c] = t;
            return t;
        }

        public static void Fill(Rect r, Color c)
        {
            var old = GUI.color; GUI.color = Color.white;
            GUI.DrawTexture(r, Solid(c));
            GUI.color = old;
        }

        public static void Window(Rect r)
        {
            if (!GameArt.Sliced(r, "main_window", 26, 24, 26, 24)) { Fill(r, Edge); Fill(new Rect(r.x + 2, r.y + 2, r.width - 4, r.height - 4), Slate); }
        }

        public static float Margin => GameArt.Sprite("main_window") != null ? 9 * GameArt.Unit : 8;

        public static void Strip(Rect r)
        {
            if (!GameArt.Sliced(r, "char_wndw_header_back_up", 4, 4, 4, 4)) { Fill(r, Hex("1A120B")); Fill(new Rect(r.x + 1, r.y + 1, r.width - 2, r.height - 2), Hex("6E5234")); }
        }

        /// <summary>An inventory cell, like the game's item slots.</summary>
        public static void Cell(Rect r, bool hover)
        {
            float m = 4 * GameArt.Unit; // the art has 4 empty pixels all round
            if (!GameArt.Sliced(new Rect(r.x - m, r.y - m, r.width + 2 * m, r.height + 2 * m), "icon_frame", 10, 10, 10, 10)) { Fill(r, Hex("101116")); Fill(new Rect(r.x + 1, r.y + 1, r.width - 2, r.height - 2), Hex("2A2B33")); }
            if (hover) { Fill(r, new Color(1, 1, 1, 0.08f)); Frame(r, Title, 0.9f); }
        }

        public static void Frame(Rect r, Color c, float a = 1f)
        {
            float u = Mathf.Max(1f, GameArt.Unit / 2f);
            c.a *= a;
            Fill(new Rect(r.x, r.y, r.width, u), c);
            Fill(new Rect(r.x, r.yMax - u, r.width, u), c);
            Fill(new Rect(r.x, r.y, u, r.height), c);
            Fill(new Rect(r.xMax - u, r.y, u, r.height), c);
        }

        public static void Sep(float x, float y, float w)
        {
            float u = Mathf.Max(1f, GameArt.Unit / 2f);
            Fill(new Rect(x, y, w, u), Hex("0D0D11"));
            Fill(new Rect(x, y + u, w, u), Hex("3A3C46"));
        }

        // ---------- text ----------

        static GUIStyle S(int size, Color color, FontStyle fs, TextAnchor a, bool wrap = false)
        {
            string key = size + "|" + ColorUtility.ToHtmlStringRGBA(color) + "|" + fs + "|" + a + "|" + wrap;
            if (Styles.TryGetValue(key, out var st)) return st;
            st = new GUIStyle(GUI.skin.label) { fontSize = size, fontStyle = fs, alignment = a, wordWrap = wrap, clipping = TextClipping.Clip, padding = new RectOffset(0, 0, 0, 0), margin = new RectOffset(0, 0, 0, 0) };
            st.normal.textColor = color;
            Styles[key] = st;
            return st;
        }

        static GameArt.Face FaceOf(int size, FontStyle fs) => fs == FontStyle.BoldAndItalic ? GameArt.Face.Bold : fs == FontStyle.Bold ? (size >= 17 ? GameArt.Face.Title : GameArt.Face.Bold) : GameArt.Face.Regular;

        static bool Light(Color c) => c.r * 0.3f + c.g * 0.59f + c.b * 0.11f > 0.45f;

        public static void Label(Rect r, string text, int size, Color color, FontStyle fs = FontStyle.Normal, TextAnchor a = TextAnchor.UpperLeft, bool wrap = false)
        {
            if (GameArt.FontsReady) { GameArt.Text(r, text, size, color, FaceOf(size, fs), a, wrap, Light(color) ? Outline : (Color?)null); return; }
            GUI.Label(r, text ?? "", S(size, color, fs, a, wrap));
        }

        public static float TextW(string text, int size, FontStyle fs = FontStyle.Normal)
            => GameArt.FontsReady ? GameArt.Width(text, size, FaceOf(size, fs)) : S(size, Text, fs, TextAnchor.UpperLeft).CalcSize(new GUIContent(text ?? "")).x;

        public static float LineH(int size, FontStyle fs = FontStyle.Normal) => GameArt.FontsReady ? GameArt.LineH(size, FaceOf(size, fs)) : size + 4;

        static int Fit(Rect r, string text, int size, FontStyle fs)
        {
            while (size > 8 && (TextW(text, size, fs) > r.width - 10 || LineH(size, fs) > r.height - 6)) size--;
            return size;
        }

        // ---------- buttons ----------

        /// <summary>Game-style button. Blue, Red, Green or Gold pick the plate; anything else is the dark one.</summary>
        public static bool Button(Rect r, string text, Color bg, int size = 13, bool enabled = true)
        {
            bool hover = enabled && r.Contains(Event.current.mousePosition);
            var old = GUI.color;
            if (!enabled) GUI.color = new Color(1, 1, 1, 0.45f);
            bool drawn;
            if (bg == Blue) drawn = GameArt.Sliced(r, "main_window_hat_frame", 12, 5, 12, 5);
            else if (bg == Red) drawn = GameArt.Sliced(r, "button_red_thin", 3, 3, 3, 3);
            else if (bg == Green) drawn = GameArt.Sliced(r, "trade_wndw_button_green", 4, 4, 4, 4);
            else if (bg == Gold) drawn = GameArt.Sliced(r, "char_wndw_header_back_up", 4, 4, 4, 4);
            else drawn = GameArt.Sliced(r, "button_border", 3, 3, 3, 3);
            if (!drawn) Fill(r, bg);
            if (hover) Fill(r, new Color(1, 1, 1, 0.09f));
            Color tc = bg == Gold ? Yellow : Text;
            if (hover) tc = Color.Lerp(tc, Color.white, 0.35f);
            Label(r, text, Fit(r, text, size, FontStyle.Bold), tc, FontStyle.Bold, TextAnchor.MiddleCenter);
            GUI.color = old;
            if (!enabled) return false;
            return GUI.Button(r, GUIContent.none, GUIStyle.none);
        }

        /// <summary>A tab on a brown header bar: the selected tab gets the dark plate and yellow text.</summary>
        public static bool Tab(Rect r, string text, bool on, int size = 13)
        {
            bool hover = r.Contains(Event.current.mousePosition);
            if (on)
            {
                if (!GameArt.Sliced(r, "char_wndw_bag_inventory_header_bg", 6, 4, 6, 6)) Fill(r, Hex("2A1E14"));
                Frame(r, Title, 0.8f);
            }
            else if (hover) Fill(r, new Color(0, 0, 0, 0.18f));
            Label(r, text, Fit(r, text, size, FontStyle.Bold), on ? Yellow : (hover ? Color.white : Hex("F1E2C2")), FontStyle.Bold, TextAnchor.MiddleCenter);
            return GUI.Button(r, GUIContent.none, GUIStyle.none);
        }

        public static int Click(Rect r)
        {
            var e = Event.current;
            if (e.type == EventType.MouseDown && r.Contains(e.mousePosition))
            {
                int b = e.button;
                e.Use();
                return b == 1 ? 2 : b == 0 ? 1 : 0;
            }
            return 0;
        }

        public static void Tooltip(string tip, string sub = null)
        {
            if (string.IsNullOrEmpty(tip)) return;
            float w = Mathf.Max(TextW(tip, 13, FontStyle.Bold), string.IsNullOrEmpty(sub) ? 0 : TextW(sub, 12));
            float lh = LineH(13, FontStyle.Bold) + 6, sh = string.IsNullOrEmpty(sub) ? 0 : LineH(12) + 4;
            var m = Event.current.mousePosition;
            var r = new Rect(m.x + 16, m.y + 18, w + 22, lh + sh + 10);
            var gm = GUI.matrix;
            var vis = Rect.MinMaxRect(-gm.m03 / gm.m00, -gm.m13 / gm.m11, (Screen.width - gm.m03) / gm.m00, (Screen.height - gm.m13) / gm.m11);
            if (r.xMax > vis.xMax) r.x = m.x - r.width - 8;
            if (r.yMax > vis.yMax) r.y = m.y - r.height - 8;
            if (!GameArt.Sliced(r, "button_border", 3, 3, 3, 3)) { Fill(r, Edge); Fill(new Rect(r.x + 1, r.y + 1, r.width - 2, r.height - 2), Dark); }
            Label(new Rect(r.x + 11, r.y + 5, w + 4, lh), tip, 13, Yellow, FontStyle.Bold, TextAnchor.MiddleLeft);
            if (sh > 0) Label(new Rect(r.x + 11, r.y + 5 + lh, w + 4, sh), sub, 12, Text2, FontStyle.Normal, TextAnchor.MiddleLeft);
        }

        // ---------- scroll view in the game's colours ----------

        static GUIStyle _vbar, _vthumb;

        public static Vector2 BeginScroll(Rect r, Vector2 pos, Rect inner)
        {
            var skin = GUI.skin;
            if (_vbar == null)
            {
                _vbar = new GUIStyle(skin.verticalScrollbar) { name = "gkicbar", fixedWidth = 8, border = new RectOffset(0, 0, 0, 0), margin = new RectOffset(4, 0, 0, 0), padding = new RectOffset(0, 0, 0, 0) };
                _vbar.normal.background = Solid(new Color(0, 0, 0, 0.35f));
                _vthumb = new GUIStyle(skin.verticalScrollbarThumb) { name = "gkicbarthumb", fixedWidth = 8, border = new RectOffset(0, 0, 0, 0), padding = new RectOffset(0, 0, 0, 0) };
                _vthumb.normal.background = Solid(Hex("8D8A84"));
                _vthumb.hover.background = _vthumb.active.background = Solid(Hex("B8B2A6"));
            }
            var customs = skin.customStyles ?? new GUIStyle[0];
            if (Array.IndexOf(customs, _vthumb) < 0)
            {
                var list = new List<GUIStyle>(customs) { _vthumb };
                skin.customStyles = list.ToArray();
            }
            return GUI.BeginScrollView(r, pos, inner, false, false, GUIStyle.none, _vbar);
        }
    }
}
