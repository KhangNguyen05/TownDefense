using UnityEngine;

namespace TowerDefense.Gameplay
{
    /// <summary>
    /// Localization helper (currently locked to English as base language for full WebGL font compatibility).
    /// Automatically sanitizes non-ASCII symbols so WebGL default fonts never render blank glyphs.
    /// </summary>
    public static class TDLoc
    {
        public static bool IsEnglish
        {
            get => true;
            set { }
        }

        public static void Toggle() { }

        public static string T(string vi, string en)
        {
            if (string.IsNullOrEmpty(en)) return "";
            return en
                .Replace("★", "Stars")
                .Replace("☆", "")
                .Replace("•", "|")
                .Replace("—", "-")
                .Replace("–", "-")
                .Replace("▶", ">")
                .Replace("◀", "<")
                .Replace("→", "->")
                .Replace("∞", "INF");
        }

        public static float GetHudScale()
        {
            return Mathf.Clamp(Mathf.Min(Screen.width / 1152f, Screen.height / 640f), 0.85f, 1.55f);
        }
    }
}
