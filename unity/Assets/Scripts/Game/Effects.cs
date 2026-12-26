using UnityEngine;

namespace Darace
{
    /// <summary>The costly extras of the picture: glow, shafts of light, mirrors in water, grass, depth in surfaces. A computer gets all of them, a phone a lighter set, and a phone that drops frames none. Colour grading costs almost nothing and is always on.</summary>
    public static class Effects
    {
        public const int None = 0, Light = 1, Full = 2;
        /// <summary>What is drawn now: None, Light or Full.</summary>
        public static int Level { get; private set; }
        static int allowed, first = -1;
        /// <summary>The player's choice in the menu. "Fast look" switches all extras off.</summary>
        public static bool Rich { get => PlayerPrefs.GetInt("rich", 1) == 1; set { PlayerPrefs.SetInt("rich", value ? 1 : 0); Set(value ? first : allowed); } } // choosing it again also brings back what was dropped
        /// <summary>The most this device should draw.</summary>
        public static void Set(int most)
        {
            allowed = most; if (first < 0 || Time.frameCount < 5) first = most; Level = Rich ? most : None; Shader.SetGlobalVector("_DaraceFancy", new Vector4(Level > None ? 1 : 0, Level == Full ? 1 : 0, 0, 0)); if (Level == None) Shader.SetGlobalFloat("_DaraceMirrorOn", 0);
        }
    }
}
