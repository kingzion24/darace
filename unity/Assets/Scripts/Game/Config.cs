using UnityEngine;

namespace Darace
{
    /// <summary>The things you are most likely to want to change.</summary>
    public static class Config
    {
        public const string Studio = "Hareha Labs";
        public const string GameName = "Do You Know Dar?";
        /// <summary>Shown on shared score cards, e.g. "play.example.com". Empty means: use the address the game is running on.</summary>
        public const string PlayAt = "";
        /// <summary>Score server used while you play inside the Unity editor. On the web the game uses its own address.</summary>
        public const string EditorServer = "http://localhost:8080/";

        public const float CameraTilt = 14f;          // 0 = straight down, 45 = strong 2.5D
        public const float CameraHeight = 95f, ViewWidth = 31f, MinViewHeight = 44f;
        /// <summary>Most ghosts loaded for one race. Raise it for strong phones and fast connections (the server allows 200).</summary>
        public const int Ghosts = 60;

        public static readonly Color Ink = Hex(0x14182B), Cream = Hex(0xFFF6DC), Sun = Hex(0xFFC52E), Red = Hex(0xE8452C), Sea = Hex(0x17868F), Sand = Hex(0xD9B98A), Green = Hex(0x1F9D6B), Blue = Hex(0x2A6FD1);
        static Color Hex(int v) => new Color((v >> 16 & 255) / 255f, (v >> 8 & 255) / 255f, (v & 255) / 255f);
        public static string Clock(int ms) => $"{ms / 60000}:{ms / 1000 % 60:00}.{ms / 10 % 100:00}";
    }
}
