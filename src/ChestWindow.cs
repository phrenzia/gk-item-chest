using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace GKItemChest
{
    /// <summary>The item window: tabs, a search box, an amount picker and a grid of every item.</summary>
    public class ChestWindow
    {
        public const float VW = 1280, VH = 880;
        int _tab;
        int _amountIx = 1;
        string _search = "";
        Vector2 _scroll;
        static readonly int[] Amounts = { 1, 5, 10, 25, 50, 100 };

        public void Draw(Plugin p)
        {
            // dim the world, swallow clicks outside the window
            Look.Fill(new Rect(-2000, -2000, 6000, 6000), new Color(0, 0, 0, 0.55f));
            var win = new Rect(170, 60, 940, 760);
            Look.Window(win);
            float pad = Mathf.Max(14f, Look.Margin + 6f);
            float x = win.x + pad, w = win.width - pad * 2, y = win.y + pad;

            // header: title, search, close
            var bar = new Rect(x, y, w, 46);
            Look.Strip(bar);
            const string title = "Item Chest";
            float tw = Look.TextW(title, 24, FontStyle.Bold) + 8;
            Look.Label(new Rect(x + 14, y, tw, 46), title, 24, Look.Title, FontStyle.Bold, TextAnchor.MiddleLeft);

            var sr = new Rect(x + 14 + tw + 24, y + 8, 300, 30);
            Look.Fill(sr, Look.Outline);
            Look.Fill(new Rect(sr.x + 1, sr.y + 1, sr.width - 2, sr.height - 2), Look.Hex("15161B"));
            var st = new GUIStyle(GUI.skin.textField) { fontSize = 15, padding = new RectOffset(8, 8, 5, 4) };
            st.normal.background = st.focused.background = st.hover.background = Look.Solid(new Color(0, 0, 0, 0));
            st.normal.textColor = st.focused.textColor = st.hover.textColor = Look.Text;
            GUI.SetNextControlName("gkic_search");
            string ns = GUI.TextField(new Rect(sr.x + 2, sr.y + 2, sr.width - 4, sr.height - 4), _search, 40, st);
            if (ns != _search) { _search = ns; _scroll = Vector2.zero; }
            if (string.IsNullOrEmpty(_search) && GUI.GetNameOfFocusedControl() != "gkic_search")
                Look.Label(new Rect(sr.x + 10, sr.y, sr.width - 20, sr.height), "Search items...", 13, Look.Text2, FontStyle.Normal, TextAnchor.MiddleLeft);

            if (Look.Button(new Rect(bar.xMax - 112, y + 8, 104, 30), "Close (Esc)", Look.Red, 13)) { p.Close(); return; }
            y += 56;

            // tabs
            var tabBar = new Rect(x, y, w, 38);
            Look.Strip(tabBar);
            var counts = Catalog.Tabs.Select(t => t == "All" ? Catalog.All.Count : Catalog.All.Count(e => e.Tab == t)).ToArray();
            float tx = x + 4, avail = w - 8;
            var widths = Catalog.Tabs.Select((t, i) => Look.TextW(t + " " + counts[i], 13, FontStyle.Bold) + 20).ToArray();
            float scale = Mathf.Min(1f, (avail - (widths.Length - 1) * 3) / widths.Sum());
            for (int i = 0; i < Catalog.Tabs.Length; i++)
            {
                float tw2 = widths[i] * scale;
                if (Look.Tab(new Rect(tx, y + 4, tw2, 30), Catalog.Tabs[i] + " " + counts[i], _tab == i, 13)) { _tab = i; _scroll = Vector2.zero; }
                tx += tw2 + 3;
            }
            y += 48;

            // amount picker
            Look.Label(new Rect(x + 4, y, 120, 32), "Amount:", 14, Look.Text, FontStyle.Bold, TextAnchor.MiddleLeft);
            float ax = x + 4 + Look.TextW("Amount:", 14, FontStyle.Bold) + 14;
            for (int i = 0; i < Amounts.Length; i++)
            {
                var ar = new Rect(ax + i * 62, y + 2, 56, 28);
                if (Look.Button(ar, Amounts[i].ToString(), _amountIx == i ? Look.Gold : Look.Dark, 13)) _amountIx = i;
            }
            Look.Label(new Rect(x, y, w - 4, 32), "Left-click: add  -  Right-click: add a full stack", 12, Look.Text2, FontStyle.Normal, TextAnchor.MiddleRight);
            y += 40;
            Look.Sep(x, y, w);
            y += 8;

            // grid
            string tab = Catalog.Tabs[_tab];
            string q = (_search ?? "").Trim().ToLowerInvariant();
            var items = Catalog.All.Where(e => (tab == "All" || e.Tab == tab) && (q.Length == 0 || e.Name.ToLowerInvariant().Contains(q))).ToList();
            var gridRect = new Rect(x, y, w, win.yMax - pad - y);
            const float cell = 64, gap = 6;
            int cols = Mathf.Max(1, Mathf.FloorToInt((gridRect.width - 14 + gap) / (cell + gap)));
            float gw = cols * (cell + gap) - gap;
            float gx0 = (gridRect.width - 14 - gw) / 2f;
            int rows = (items.Count + cols - 1) / cols;
            float inner = Mathf.Max(gridRect.height, rows * (cell + gap));
            if (items.Count == 0)
                Look.Label(new Rect(x, y + 30, w, 30), q.Length > 0 ? "No items match \"" + _search + "\"." : "No items here.", 14, Look.Text2, FontStyle.Normal, TextAnchor.UpperCenter);

            _scroll = Look.BeginScroll(gridRect, _scroll, new Rect(0, 0, gridRect.width - 14, inner));
            Catalog.Entry hovered = null;
            int first = Mathf.Max(0, Mathf.FloorToInt(_scroll.y / (cell + gap)) * cols);
            int last = Mathf.Min(items.Count, first + (Mathf.CeilToInt(gridRect.height / (cell + gap)) + 1) * cols);
            for (int i = first; i < last; i++)
            {
                var e = items[i];
                var r = new Rect(gx0 + (i % cols) * (cell + gap), (i / cols) * (cell + gap), cell, cell);
                bool hover = r.Contains(Event.current.mousePosition) && new Rect(0, _scroll.y, gridRect.width, gridRect.height).Contains(Event.current.mousePosition);
                Look.Cell(r, hover);
                DrawIcon(e.Icon, r);
                int stars = Catalog.Stars(e.Id);
                for (int s = 0; s < stars; s++)
                {
                    var sr2 = new Rect(r.x + 5 + s * 9, r.yMax - 13, 8, 8);
                    Look.Fill(sr2, Look.Outline);
                    Look.Fill(new Rect(sr2.x + 1, sr2.y + 1, 6, 6), Look.Hex("F0C24A"));
                }
                if (hover) hovered = e;
                int c = hover ? Look.Click(r) : 0;
                if (c == 1) p.Give(e, Amounts[_amountIx]);
                else if (c == 2) p.Give(e, Math.Max(1, e.Def.stack_count));
            }
            GUI.EndScrollView();

            Look.Click(new Rect(-2000, -2000, 6000, 6000));
            if (hovered != null) Look.Tooltip(hovered.Name + (Catalog.Stars(hovered.Id) > 0 ? "  (quality " + Catalog.Stars(hovered.Id) + ")" : ""), "Stack of " + Math.Max(1, hovered.Def.stack_count) + "  -  click to add " + Amounts[_amountIx]);
        }

        /// <summary>Draws an item sprite centred in a cell, at a whole-pixel scale so it stays crisp.</summary>
        static void DrawIcon(Sprite s, Rect cell)
        {
            if (s == null || Event.current.type != EventType.Repaint) return;
            var tr = s.textureRect;
            float k = GUI.matrix.m00;
            float room = (cell.width - 12) * k;
            float px = Mathf.Max(1f, Mathf.Floor(room / Mathf.Max(tr.width, tr.height)));
            float dw = tr.width * px / k, dh = tr.height * px / k;
            var dst = new Rect(Mathf.Round((cell.center.x - dw / 2f) * k) / k, Mathf.Round((cell.center.y - dh / 2f) * k) / k, dw, dh);
            var tex = s.texture;
            GUI.DrawTextureWithTexCoords(dst, tex, new Rect(tr.x / tex.width, tr.y / tex.height, tr.width / tex.width, tr.height / tex.height));
        }
    }
}
