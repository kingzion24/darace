using System;
using System.Collections.Generic;

namespace Darace.Sim
{
    /// <summary>A box round something, level with the world: y points south and z up, in metres from the sea.</summary>
    public struct Bulk { public float X0, X1, Y0, Y1, Top; }

    /// <summary>
    /// Which parts of the town are behind buildings, seen from one point. Only for the picture: the race knows nothing of it.
    /// Round the eye go 4096 lines of sight, numbered by Round, which is quicker to work out than an angle. For each one it is noted how steeply you must look up to see over the buildings that end within 14 m, 20 m and so on. Something is hidden when it lies lower than that on every line that meets it.
    /// </summary>
    public class Skyline
    {
        public const double Reach = 200; const int Lines = 4096; const double Turn = 4.0 / Lines;
        static readonly double[] Bands = { 14, 20, 28, 40, 56, 80, 112, 150, Reach }; static readonly float[] Cos = new float[Lines], Sin = new float[Lines];
        readonly float[][] over = new float[Bands.Length][]; double ex, ey, ez; bool looked;
        static Skyline() { for (int i = 0; i < Lines; i++) { double t = (i + 0.5) * Turn, c = t < 2 ? 1 - t : t - 3, s = t < 1 ? t : t < 3 ? 2 - t : t - 4, l = Math.Sqrt(c * c + s * s); Cos[i] = (float)(c / l); Sin[i] = (float)(s / l); } }
        public Skyline() { for (int i = 0; i < over.Length; i++) over[i] = new float[Lines]; }

        /// <summary>Looks round from a point. standing says which buildings are on screen already: the others hide nothing.</summary>
        public void Look(World w, double x, double y, double z, bool[] standing)
        {
            ex = x; ey = y; ez = z; looked = true; foreach (var o in over) Array.Clear(o, 0, Lines);
            for (int i = 0; i < w.Buildings.Length; i++)
            {
                var b = w.Buildings[i]; double dx = b.X - x, dy = b.Y - y; if (dx > Reach || dx < -Reach || dy > Reach || dy < -Reach || !standing[i] || b.Style == 13) continue; // the walls of a church can turn see-through, see Window in Darace.cginc
                Painted.Solid(w, b, i + 1, out double W, out double D, out double H); double rise = w.FloorOf(b) + H - z - 0.5; if (rise < 0.2) continue; // you look over it, or will when the camera rises a little
                double a = dx * b.Ux + dy * b.Uy, c = -dx * b.Uy + dy * b.Ux, fa = Math.Abs(a) + W, fc = Math.Abs(c) + D, far = Math.Sqrt(fa * fa + fc * fc); int band = 0; while (band < Bands.Length && Bands[band] < far) band++; if (band == Bands.Length) continue;
                if (Math.Abs(a) < W + 3 && Math.Abs(c) < D + 3) continue; // so close that one step to the side shows what is behind it
                double middle = Round(dy, dx), low = 0, high = 0; for (int k = 0; k < 4; k++) { double p = k < 2 ? W : -W, q = k % 2 == 0 ? D : -D, t = Apart(Round(dy + b.Uy * p + b.Ux * q, dx + b.Ux * p - b.Uy * q) - middle); if (t < low) low = t; if (t > high) high = t; }
                var line = over[band]; for (int n = (int)Math.Ceiling((middle + low) / Turn - 0.5), end = (int)Math.Floor((middle + high) / Turn - 0.5); n <= end; n++)
                {   // where the line goes into the box
                    int l = n & Lines - 1; double u = Cos[l] * b.Ux + Sin[l] * b.Uy, v = -Cos[l] * b.Uy + Sin[l] * b.Ux, into = 0, outof = 1e9;
                    if (Math.Abs(u) > 1e-9) { double s = (a - W) / u, t = (a + W) / u; into = Math.Max(into, Math.Min(s, t)); outof = Math.Min(outof, Math.Max(s, t)); } else if (Math.Abs(a) > W) continue;
                    if (Math.Abs(v) > 1e-9) { double s = (c - D) / v, t = (c + D) / v; into = Math.Max(into, Math.Min(s, t)); outof = Math.Min(outof, Math.Max(s, t)); } else if (Math.Abs(c) > D) continue;
                    if (outof <= into || into < 0.1) continue; float steep = (float)(rise / into); if (steep > line[l]) line[l] = steep;
                }
            }
            for (int k = 1; k < over.Length; k++) { var near = over[k - 1]; var line = over[k]; for (int l = 0; l < Lines; l++) if (near[l] > line[l]) line[l] = near[l]; }
        }
        /// <summary>Which way something lies, from 0 up to 4: 1 for each quarter turn. It grows like the angle, only not evenly.</summary>
        static double Round(double y, double x) { double t = y / (Math.Abs(x) + Math.Abs(y)); return x < 0 ? 2 - t : y < 0 ? 4 + t : t; }
        static double Apart(double t) => t > 2 ? t - 4 : t < -2 ? t + 4 : t;

        /// <summary>Is all of it behind buildings? When in doubt, no.</summary>
        public bool Hides(in Bulk q)
        {
            if (!looked) return false; double x0 = q.X0 - ex, x1 = q.X1 - ex, y0 = q.Y0 - ey, y1 = q.Y1 - ey, nx = x0 > 0 ? x0 : x1 < 0 ? -x1 : 0, ny = y0 > 0 ? y0 : y1 < 0 ? -y1 : 0, near = Math.Sqrt(nx * nx + ny * ny); if (near < Bands[0]) return false;
            int band = Bands.Length - 1; while (Bands[band] > near) band--; float steep = (float)Math.Max(0, (q.Top - ez) / near); var line = over[band];
            double middle = Round((y0 + y1) / 2, (x0 + x1) / 2), low = 0, high = 0; for (int k = 0; k < 4; k++) { double t = Apart(Round(k < 2 ? y0 : y1, k % 2 == 0 ? x0 : x1) - middle); if (t < low) low = t; if (t > high) high = t; }
            for (int n = (int)Math.Floor((middle + low) / Turn - 0.5), end = (int)Math.Ceiling((middle + high) / Turn - 0.5); n <= end; n++) if (line[n & Lines - 1] <= steep) return false;
            return true;
        }

        /// <summary>The boxes round a mesh, one for each square of the town that it has triangles in. A mesh with a tower at one end is not as high as the tower everywhere.</summary>
        public static Bulk[] Boxes(MeshLists m, double size = 16)
        {
            var o = new Dictionary<long, Bulk>(); long last = long.MinValue; Bulk b = default; var P = m.Pos; const float room = 0.3f;
            for (int t = 0; t < m.Tri.Count; t += 3)
            {
                int i = 3 * m.Tri[t], j = 3 * m.Tri[t + 1], k = 3 * m.Tri[t + 2]; float x0 = Math.Min(P[i], Math.Min(P[j], P[k])), x1 = Math.Max(P[i], Math.Max(P[j], P[k])), y0 = -Math.Max(P[i + 1], Math.Max(P[j + 1], P[k + 1])), y1 = -Math.Min(P[i + 1], Math.Min(P[j + 1], P[k + 1])), top = -Math.Min(P[i + 2], Math.Min(P[j + 2], P[k + 2]));
                long key = Models.Block((x0 + x1) / 2, (y0 + y1) / 2, size); if (key != last) { if (last != long.MinValue) o[last] = b; last = key; if (!o.TryGetValue(key, out b)) b = new Bulk { X0 = 1e9f, X1 = -1e9f, Y0 = 1e9f, Y1 = -1e9f, Top = -1e9f }; }
                if (x0 - room < b.X0) b.X0 = x0 - room; if (x1 + room > b.X1) b.X1 = x1 + room; if (y0 - room < b.Y0) b.Y0 = y0 - room; if (y1 + room > b.Y1) b.Y1 = y1 + room; if (top + room > b.Top) b.Top = top + room;
            }
            if (last != long.MinValue) o[last] = b; var all = new Bulk[o.Count]; o.Values.CopyTo(all, 0); return all;
        }
    }
}
