using System;
using System.Drawing;
using System.Windows.Forms;

namespace Demo.UI
{
    public enum AppTheme
    {
        Light,
        Dark,
        Cyber
    }

    public static class ThemeManager
    {
        public static AppTheme CurrentTheme { get; private set; }

        static ThemeManager()
        {
            CurrentTheme = AppTheme.Cyber;
        }

        public static readonly Color Primary = Color.FromArgb(0, 163, 255);
        public static readonly Color Secondary = Color.FromArgb(0, 212, 255);
        public static readonly Color Accent = Color.FromArgb(0, 255, 198);
        public static readonly Color Bg = Color.FromArgb(15, 23, 42);
        public static readonly Color Card = Color.FromArgb(30, 41, 59);
        public static readonly Color CardHover = Color.FromArgb(40, 55, 75);
        public static readonly Color Success = Color.FromArgb(0, 230, 118);
        public static readonly Color Warning = Color.FromArgb(255, 193, 7);
        public static readonly Color Error = Color.FromArgb(255, 82, 82);
        public static readonly Color TextPrimary = Color.FromArgb(255, 255, 255);
        public static readonly Color TextSecondary = Color.FromArgb(203, 213, 225);
        public static readonly Color Border = Color.FromArgb(51, 65, 85);
        public static readonly Color GlassBg = Color.FromArgb(30, 41, 59);

        public static Color HexToColor(string hex)
        {
            int argb = int.Parse(hex.Replace("#", ""), System.Globalization.NumberStyles.HexNumber);
            return Color.FromArgb(argb | unchecked((int)0xFF000000));
        }

        public static void ApplyTheme(Form form, AppTheme theme)
        {
            CurrentTheme = theme;
        }

        public static Color GetCardColor()
        {
            return Card;
        }

        public static Color GetCardHoverColor()
        {
            return CardHover;
        }
    }
}
