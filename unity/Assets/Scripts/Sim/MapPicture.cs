using System;

namespace Darace.Sim
{
    /// <summary>Draws the briefing map: all streets, with only the suggested (middle) road marked. Pixels are RGBA, bottom row first.</summary>
    public class MapPicture
    {
        public readonly int W, H; public readonly byte[] Pixels; double x0, y0, k;

        public MapPicture(World w, Route r, int width, int height, int picked = 1)
        {
            W = width; H = height; Pixels = new byte[W * H * 4]; double ax = 1e9, ay = 1e9, bx = -1e9, by = -1e9;
            foreach (var q in r.Ways) { ax = Math.Min(ax, q.Line.MinX); ay = Math.Min(ay, q.Line.MinY); bx = Math.Max(bx, q.Line.MaxX); by = Math.Max(by, q.Line.MaxY); }
            k = Math.Min((W - 150) / (bx - ax), (H - 150) / (by - ay)); x0 = (ax + bx) / 2 - W / 2.0 / k; y0 = (ay + by) / 2 - H / 2.0 / k;
            for (int j = 0; j < H; j++) for (int i = 0; i < W; i++) Set(j * W + i, w.InWater(x0 + i / k, y0 + (H - 1 - j) / k) ? 0x7CC4C4u : 0xF1DFBCu);
            foreach (var s in w.Strips) if (s.Class != "service") Stroke(s.Line, Math.Max(1.6, s.Half * k), 0xFFFFFF);
            for (int i = 0; i < r.Ways.Length; i++) if (i != picked) { Stroke(r.Ways[i].Line, 5, 0x14182B); Stroke(r.Ways[i].Line, 3, 0x8FA6B4); } Stroke(r.Ways[picked].Line, 8, 0x14182B); Stroke(r.Ways[picked].Line, 5, 0xE8452C);
        }
        /// <summary>Where a game position lands on the picture, 0..1 from bottom left.</summary>
        public void Find(double x, double y, out float u, out float v) { u = (float)((x - x0) * k / W); v = (float)(1 - (y - y0) * k / H); }
        void Set(int i, uint c) { Pixels[4 * i] = (byte)(c >> 16); Pixels[4 * i + 1] = (byte)(c >> 8); Pixels[4 * i + 2] = (byte)c; Pixels[4 * i + 3] = 255; }

        void Stroke(Polyline l, double r, uint c)
        {
            for (int n = 1; n < l.X.Length; n++)
            {
                double ax = (l.X[n - 1] - x0) * k, ay = (l.Y[n - 1] - y0) * k, bx = (l.X[n] - x0) * k, by = (l.Y[n] - y0) * k, dx = bx - ax, dy = by - ay, q = Math.Max(1e-9, dx * dx + dy * dy);
                int i0 = Math.Max(0, (int)(Math.Min(ax, bx) - r - 1)), i1 = Math.Min(W - 1, (int)(Math.Max(ax, bx) + r + 1)), j0 = Math.Max(0, (int)(Math.Min(ay, by) - r - 1)), j1 = Math.Min(H - 1, (int)(Math.Max(ay, by) + r + 1));
                for (int j = j0; j <= j1; j++) for (int i = i0; i <= i1; i++)
                {
                    double t = Math.Max(0, Math.Min(1, ((i - ax) * dx + (j - ay) * dy) / q)), ex = i - ax - t * dx, ey = j - ay - t * dy, a = Math.Min(1, r - Math.Sqrt(ex * ex + ey * ey) + 0.5); if (a <= 0) continue;
                    int o = ((H - 1 - j) * W + i) * 4; for (int b = 0; b < 3; b++) Pixels[o + b] = (byte)(Pixels[o + b] + ((int)(c >> (16 - 8 * b) & 255) - Pixels[o + b]) * a);
                }
            }
        }
    }
}
