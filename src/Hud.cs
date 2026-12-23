using UnityEngine;

namespace GKItemChest
{
    public static class Hud
    {
        static int _left = -1, _right;

        /// <summary>Size and spacing of the mod buttons beside the hotbar. All mods work it out the same way, so the row lines up;
        /// on a narrow screen it shrinks to stay on it.</summary>
        public static void Slots(Rect bar, float k, out float size, out float gap)
        {
            if (_left < 0)
            {
                var mods = BepInEx.Bootstrap.Chainloader.PluginInfos;
                _left = (mods.ContainsKey("gkbonesteed.mount") ? 1 : 0) + (mods.ContainsKey("gkenergypotion.tonic") ? 2 : 0) + (mods.ContainsKey("gkbodydelivery.button") ? 1 : 0);
                _right = Mathf.Max(1, (mods.ContainsKey("gkitemchest.chest") ? 1 : 0) + (mods.ContainsKey("gkenergydrain.button") ? 1 : 0));
            }
            size = Mathf.Round(bar.height * 0.7f); gap = 14 * k;
            float f = Mathf.Min((Screen.width - bar.xMax - 4) / (_right * (gap + size)), _left > 0 ? (bar.x - 4) / (_left * (gap + size)) : 1f);
            if (f >= 1f) return;
            f = Mathf.Max(0.3f, f);
            size = Mathf.Floor(size * f); gap = Mathf.Floor(gap * f);
        }

        /// <summary>Screen-space rect (IMGUI coordinates, y down) covering every visible NGUI widget under t.</summary>
        public static Rect ScreenRectOf(Transform t)
        {
            var cam = MainGame.me?.gui_cam;
            if (cam == null || t == null) return Rect.zero;
            float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
            foreach (var w in t.GetComponentsInChildren<UIWidget>(false))
            {
                if (w == null || !w.isVisible || w.width <= 2 || w.height <= 2) continue;
                foreach (var c in w.worldCorners)
                {
                    var s = cam.WorldToScreenPoint(c);
                    minX = Mathf.Min(minX, s.x); maxX = Mathf.Max(maxX, s.x);
                    minY = Mathf.Min(minY, s.y); maxY = Mathf.Max(maxY, s.y);
                }
            }
            if (minX == float.MaxValue) return Rect.zero;
            return new Rect(minX, Screen.height - maxY, maxX - minX, maxY - minY);
        }
    }
}

