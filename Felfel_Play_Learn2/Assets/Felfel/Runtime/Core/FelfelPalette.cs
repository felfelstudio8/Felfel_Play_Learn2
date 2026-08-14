using UnityEngine;

namespace Felfel.Core
{
    /// <summary>
    /// The palette tokens documented in Assets/Felfel/Art/PALETTE.md, measured from the
    /// approved art. Code and composers reference these instead of typing hex values, so a
    /// palette change is one edit and the validator can flag strays.
    /// </summary>
    public static class FelfelPalette
    {
        public static readonly Color CreamSunrise = Hex(0xF7EABE);
        public static readonly Color CreamDeep    = Hex(0xF9E0A2);
        public static readonly Color GoldenLight  = Hex(0xE9C97A);
        public static readonly Color GoldenDeep   = Hex(0xD6B744);
        public static readonly Color EmeraldLeaf  = Hex(0x52674B);
        public static readonly Color EmeraldDeep  = Hex(0x2F4A3A);
        public static readonly Color OliveLight   = Hex(0x7D8359);
        public static readonly Color TealSky      = Hex(0x6B93AB);
        public static readonly Color BerryRed     = Hex(0xD2361F);
        public static readonly Color BerryBright  = Hex(0xEB2F25);
        public static readonly Color AmberShape   = Hex(0xE57202);
        public static readonly Color AmberGlow    = Hex(0xFAAE13);
        public static readonly Color NawwaraGold  = Hex(0xFADD3A);
        public static readonly Color FlowerViolet = Hex(0x9B7EDB);
        public static readonly Color EarthBrown   = Hex(0x47200F);

        public static Color Hex(int rgb, float a = 1f) => new Color(
            ((rgb >> 16) & 0xFF) / 255f,
            ((rgb >> 8) & 0xFF) / 255f,
            (rgb & 0xFF) / 255f, a);

        /// <summary>Relative luminance per WCAG 2.1, used by the high-contrast checks.</summary>
        public static float Luminance(Color c)
        {
            return 0.2126f * SrgbToLinear(c.r) + 0.7152f * SrgbToLinear(c.g) + 0.0722f * SrgbToLinear(c.b);
        }

        private static float SrgbToLinear(float v)
        {
            return v <= 0.03928f ? v / 12.92f : Mathf.Pow((v + 0.055f) / 1.055f, 2.4f);
        }

        public static float ContrastRatio(Color a, Color b)
        {
            float la = Luminance(a), lb = Luminance(b);
            if (la < lb) { float tmp = la; la = lb; lb = tmp; }
            return (la + 0.05f) / (lb + 0.05f);
        }
    }
}
