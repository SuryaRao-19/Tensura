using UnityEngine;

namespace TempestOrigins.UI
{
    /// <summary>
    /// Shared dark obsidian + violet + gold palette matching Tempest Origins visual identity.
    /// </summary>
    public static class ThemePalette
    {
        public static readonly Color Background = Hex("#0b0d10");
        public static readonly Color Card = Hex("#171b22");
        public static readonly Color Border = Hex("#30363d");
        public static readonly Color Violet = Hex("#8b5cf6");
        public static readonly Color VioletLight = Hex("#a78bfa");
        public static readonly Color Gold = Hex("#ffd992");
        public static readonly Color Ink = Hex("#f0f6fc");
        public static readonly Color Danger = Hex("#ff988a");
        public static readonly Color Essence = Hex("#91ffda");

        private static Color Hex(string hex)
        {
            return ColorUtility.TryParseHtmlString(hex, out var c) ? c : Color.white;
        }
    }
}
