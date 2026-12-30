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

        /// <summary>Where the camera sits for each vehicle (daladala, bodaboda, bajaji): metres behind it, and metres up. It looks over the low roofs.</summary>
        public static readonly float[] CameraBack = { 13f, 9.5f, 10f }, CameraUp = { 10.5f, 8f, 8.4f };
        /// <summary>How far down the camera looks, in degrees. More shows more of the roofs and less of the road ahead.</summary>
        public const float CameraDown = 27f;
        public const float CameraWide = 72f;          // how wide the view is, in degrees; it opens a little more at speed
        public const float SeeFrom = 90f, SeeTo = 420f; // where the haze starts, and where it hides everything (metres)
        /// <summary>Most ghosts loaded for one race. Raise it for strong phones and fast connections (the server allows 200).</summary>
        public const int Ghosts = 60;

        /// <summary>Quiet seconds after a call to prayer before the next mosque you pass may call. Each mosque calls once in a race.</summary>
        public const float PrayerGap = 120f;

        /// <summary>Seconds from GO! until you can drive. The camera circles the starting point first, and the last 3 are counted down. Races with a code take theirs from the score server: OpeningMs in server/Program.cs.</summary>
        public const float Opening = 10f;

        public static readonly Color Ink = Hex(0x14182B), Cream = Hex(0xFFF6DC), Sun = Hex(0xFFC52E), Red = Hex(0xE8452C), Sea = Hex(0x17868F), Sand = Hex(0xD9B98A), Green = Hex(0x1F9D6B), Blue = Hex(0x2A6FD1);
        /// <summary>The sky follows the clock in Dar. To look at another hour, put it here, e.g. 18.4 for sunset or 21 for night. -1 is the real time. The colours are in Sim/Daylight.cs.</summary>
        public static float Hour = -1;
        public const float SunTurn = 34.2f;           // where the sun is in the photographed sky: degrees clockwise from north
        public const float Shadows = 90f;             // how far away shadows are drawn (metres)
        public const float CloudWide = 640f;          // after how many metres the clouds repeat; smaller makes smaller clouds
        /// <summary>Where the wind blows the shade of the clouds: metres a second to the east and to the north. In December it comes from the north-east.</summary>
        public static readonly Vector2 Wind = new Vector2(-4f, -5f);
        /// <summary>How strong the shafts of light from the sun are, and how dark the corners of the picture. 0 is none.</summary>
        public const float Shafts = 0.9f, Corners = 0.22f;
        static Color Hex(int v) => new Color((v >> 16 & 255) / 255f, (v >> 8 & 255) / 255f, (v & 255) / 255f);
        public static string Clock(int ms) => $"{ms / 60000}:{ms / 1000 % 60:00}.{ms / 10 % 100:00}";
    }
}
