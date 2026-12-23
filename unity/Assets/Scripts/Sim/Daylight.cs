using System;

namespace Darace.Sim
{
    /// <summary>The light in Dar es Salaam at a moment: where the sun is, its colour, the sky, and whether the lamps are on. Only for the picture; it never touches a race. All colours are linear light.</summary>
    public class Daylight
    {
        const double Lat = -6.81, Lon = 39.28, Rad = Math.PI / 180;
        /// <summary>At midday the real sun stands almost overhead and shadows vanish. The light never goes above this, so there is always a soft shadow beside things.</summary>
        const double Tallest = 44;
        /// <summary>Degrees: clockwise from north, and above the horizon.</summary>
        public double SunTurn, SunHeight;
        /// <summary>The light that throws shadows: the sun, or the moon at night.</summary>
        public double KeyTurn, KeyHeight; public double[] Key, Haze, FromSky, FromSide, FromGround;
        /// <summary>How the photographed midday sky is coloured now.</summary>
        public double[] Sky;
        /// <summary>0 by day, 1 when street lamps, windows and headlights are on. Stars come out later.</summary>
        public double Lamps, Stars;

        // sun height, then red green blue of: sun or moon, haze, light from above, from the side, from the ground, sky picture
        static readonly double[][] Hours =
        {
            new[] { -12, .070, .090, .140, .040, .041, .058, .076, .092, .144, .084, .078, .090, .058, .048, .038, .016, .024, .052 },
            new[] {  -6, .000, .000, .000, .130, .118, .185, .115, .130, .215, .130, .115, .150, .070, .055, .048, .075, .085, .170 },
            new[] {  -1, .000, .000, .000, .420, .270, .245, .200, .200, .300, .260, .200, .210, .120, .088, .068, .300, .250, .330 },
            new[] {   4, 1.15, .550, .200, .660, .430, .300, .280, .280, .380, .320, .260, .250, .160, .110, .075, .620, .500, .500 },
            new[] {  14, 1.75, 1.13, .610, .690, .560, .520, .360, .390, .600, .370, .340, .460, .230, .170, .110, .960, .860, .860 },
            new[] {  32, 1.56, 1.24, .800, .560, .600, .730, .300, .370, .640, .290, .300, .460, .210, .165, .105, .960, .970, 1.03 }, // warm sun, cool blue and purple shade
        };

        /// <summary>The time in Dar, which is three hours ahead of UTC all year.</summary>
        public static DateTime Clock(DateTime utc) => utc.AddHours(3);
        public static Daylight At(DateTime utc)
        {
            double day = utc.DayOfYear - 1 + utc.TimeOfDay.TotalDays, year = 2 * Math.PI * day / 365.25;
            double tilt = 0.006918 - 0.399912 * Math.Cos(year) + 0.070257 * Math.Sin(year) - 0.006758 * Math.Cos(2 * year) + 0.000907 * Math.Sin(2 * year);
            double off = 229.18 * (0.000075 + 0.001868 * Math.Cos(year) - 0.032077 * Math.Sin(year) - 0.014615 * Math.Cos(2 * year) - 0.040849 * Math.Sin(2 * year)); // minutes
            double hour = ((utc.TimeOfDay.TotalHours + off / 60 + Lon / 15 - 12) * 15) * Rad, lat = Lat * Rad;
            double up = Math.Sin(lat) * Math.Sin(tilt) + Math.Cos(lat) * Math.Cos(tilt) * Math.Cos(hour), east = -Math.Cos(tilt) * Math.Sin(hour), north = Math.Cos(lat) * Math.Sin(tilt) - Math.Sin(lat) * Math.Cos(tilt) * Math.Cos(hour);
            var o = new Daylight { SunTurn = (Math.Atan2(east, north) / Rad + 360) % 360, SunHeight = Math.Asin(Math.Max(-1, Math.Min(1, up))) / Rad };
            int k = 0; while (k < Hours.Length - 2 && o.SunHeight > Hours[k + 1][0]) k++; double[] a = Hours[k], b = Hours[k + 1]; double t = Math.Max(0, Math.Min(1, (o.SunHeight - a[0]) / (b[0] - a[0])));
            double[] Mix(int c) { var m = new double[3]; for (int i = 0; i < 3; i++) m[i] = a[1 + 3 * c + i] + (b[1 + 3 * c + i] - a[1 + 3 * c + i]) * t; return m; }
            o.Key = Mix(0); o.Haze = Mix(1); o.FromSky = Mix(2); o.FromSide = Mix(3); o.FromGround = Mix(4); o.Sky = Mix(5);
            bool moon = o.SunHeight < -3; o.KeyTurn = moon ? (o.SunTurn + 180) % 360 : o.SunTurn; o.KeyHeight = moon ? 50 : Math.Max(2.5, Math.Min(Tallest, o.SunHeight)); // the change happens while neither gives light
            o.Lamps = Ease((5 - o.SunHeight) / 7); o.Stars = Ease((-6 - o.SunHeight) / 6); return o;
        }
        static double Ease(double t) { t = Math.Max(0, Math.Min(1, t)); return t * t * (3 - 2 * t); }
    }
}
