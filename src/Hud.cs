using UnityEngine;

namespace GKItemChest
{
    public static class Hud
    {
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

