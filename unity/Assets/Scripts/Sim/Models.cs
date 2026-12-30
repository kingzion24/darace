using System;
using System.Collections.Generic;

namespace Darace.Sim
{
    /// <summary>
    /// The 3D models, built from simple shapes in code. Sizes are metres.
    /// x is right, y is forward, z is up, and the model stands on z = 0.
    /// </summary>
    public class ModelMaker
    {
        public readonly MeshLists Mesh; double ox, oy, oz, ux, uy; // where the model stands and which way its front points
        public ModelMaker(MeshLists into = null) { Mesh = into ?? new MeshLists(); Place(0, 0, 0, 1); }
        /// <summary>Put what follows at a spot in the town (game coordinates, y south) facing (hx, hy).</summary>
        public ModelMaker Place(double x, double y, double hx, double hy, double z = 0) { ox = x; oy = y; oz = z; ux = hx; uy = hy; local = false; return this; }
        /// <summary>For a model that Unity moves about: front along +y.</summary>
        public ModelMaker Local() { local = true; return this; }
        /// <summary>Builds something turned by an angle where the model stands.</summary>
        public void Turned(double by, Action build) { double x = ux, y = uy, c = Math.Cos(by), s = Math.Sin(by); ux = x * c - y * s; uy = x * s + y * c; build(); ux = x; uy = y; }
        bool local;
        /// <summary>Pictures per metre, for surfaces with a pattern.</summary>
        public double Uv = 0;

        public int V(double x, double y, double z, uint col)
        {
            double u = Uv > 0 ? (x + y) * Uv : 0.5, v = Uv > 0 ? z * Uv + (x - y) * Uv * 0.07 : 0.5; if (local) return Mesh.Vert(x, -y, z, u, v, col);
            return Mesh.Vert(ox + ux * y - uy * x, oy + uy * y + ux * x, oz + z, u, v, col);
        }
        /// <summary>A point that knows which way it faces and where it lies on its picture.</summary>
        public int Point(double x, double y, double z, double nx, double ny, double nz, double u, double v, uint col)
        {
            double a = local ? nx : ux * ny - uy * nx, b = local ? ny : -(uy * ny + ux * nx); Mesh.Nrm.Add((float)a); Mesh.Nrm.Add((float)b); Mesh.Nrm.Add((float)-nz); if (local) return Mesh.Vert(x, -y, z, u, v, col); return Mesh.Vert(ox + ux * y - uy * x, oy + uy * y + ux * x, oz + z, u, v, col);
        }
        public static uint Shade(uint c, double k)
        {
            uint P(int s) { double v = (c >> s & 255) * k; return (uint)(v > 255 ? 255 : v); }
            return P(24) << 24 | P(16) << 16 | P(8) << 8 | (c & 255);
        }

        /// <summary>A box whose top can be smaller or shifted: y0..y1 and half width w at the bottom, ty0..ty1 and tw at the top.</summary>
        public Block Box(double y0, double y1, double w, double z0, double z1, uint col, double? ty0 = null, double? ty1 = null, double? tw = null, double x = 0)
        {
            var b = new Block { M = this, X = x, Y0 = y0, Y1 = y1, W = w, Z0 = z0, Z1 = z1, T0 = ty0 ?? y0, T1 = ty1 ?? y1, TW = tw ?? w };
            foreach (var s in "FBLRT") b.Paint(s, 0, 1, 0, 1, col, 0); double low = Math.Min(w, (y1 - y0) / 2); if (z0 <= 0.05 && z1 > 0.25 && low > 0.05) Edge(x, (y0 + y1) / 2, w, (y1 - y0) / 2, Math.Min(2, 0.25 + 0.5 * Math.Min(z1, low * 3)), 0.55); return b;
        }

        public class Block
        {
            public ModelMaker M; public double X, Y0, Y1, W, Z0, Z1, T0, T1, TW;
            /// <summary>Paints part of one side: F front, B back, L left, R right, T top. u runs along the side, v runs up (or forward on top), both 0..1.</summary>
            public Block Paint(char side, double u0, double u1, double v0, double v1, uint col, double lift = 0.015)
            {
                uint top = col, low = side == 'T' ? col : Shade(col, 0.9);
                int P(double u, double v, uint c)
                {
                    double w = W + (TW - W) * v, a = Y0 + (T0 - Y0) * v, b = Y1 + (T1 - Y1) * v, z = Z0 + (Z1 - Z0) * v;
                    switch (side)
                    {
                        case 'F': return M.V(X + w * (2 * u - 1), b + lift, z, c);
                        case 'B': return M.V(X + w * (2 * u - 1), a - lift, z, c);
                        case 'L': return M.V(X - w - lift, a + (b - a) * u, z, c);
                        case 'R': return M.V(X + w + lift, a + (b - a) * u, z, c);
                        default: return M.V(X + TW * (2 * u - 1), T0 + (T1 - T0) * v, Z1 + lift, c);
                    }
                }
                M.Mesh.Quad(P(u0, v0, low), P(u0, v1, top), P(u1, v1, top), P(u1, v0, low)); return this;
            }
            public Block Both(double u0, double u1, double v0, double v1, uint col) => Paint('L', u0, u1, v0, v1, col).Paint('R', u0, u1, v0, v1, col);
            /// <summary>A row of n windows on both sides.</summary>
            public Block Windows(int n, double u0, double u1, double v0, double v1, uint col, double gap = 0.12)
            { double s = (u1 - u0) / n; for (int i = 0; i < n; i++) Both(u0 + s * (i + gap / 2), u0 + s * (i + 1 - gap / 2), v0, v1, col); return this; }
        }

        /// <summary>A soft dark edge on the ground round something that stands on it. A negative half length means it is round. Things that Unity moves about have none.</summary>
        public void Edge(double x, double y, double half, double length, double reach, double dark, bool filled = false)
        {
            if (local || Mesh.Edges == null) return; double gx = ox + ux * y - uy * x, gy = oy + uy * y + ux * x; if (length < 0) Contact.Round(Mesh.Edges(), gx, gy, half, half + reach, dark, filled); else Contact.Box(Mesh.Edges(), gx, gy, ux, uy, length, half, reach, dark, filled);
        }
        /// <summary>A round bar between two points, r0 thick at the start and r1 at the end.</summary>
        public ModelMaker Rod(double x0, double y0, double z0, double x1, double y1, double z1, double r0, double r1, uint col, int n = 6, bool caps = false, uint? cap = null)
        {
            double dx = x1 - x0, dy = y1 - y0, dz = z1 - z0, l = Math.Sqrt(dx * dx + dy * dy + dz * dz); dx /= l; dy /= l; dz /= l;
            double ax, ay, az; if (Math.Abs(dz) < 0.9) { ax = -dy; ay = dx; az = 0; } else { ax = 0; ay = dz; az = -dy; } double al = Math.Sqrt(ax * ax + ay * ay + az * az); ax /= al; ay /= al; az /= al; double bx = dy * az - dz * ay, by = dz * ax - dx * az, bz = dx * ay - dy * ax;
            int o = Mesh.Count; double foot = dz > 0 ? r0 : r1; if (Math.Min(z0, z1) <= 0.05 && Math.Abs(dz) > 0.9 && Math.Abs(z1 - z0) > 0.25 && foot >= 0.06) Edge(dz > 0 ? x0 : x1, dz > 0 ? y0 : y1, foot, -1, Math.Min(1.5, 0.2 + foot * 1.6), 0.55);
            for (int k = 0; k <= n; k++)
            {
                double t = k * Math.PI * 2 / n, c = Math.Cos(t), s = Math.Sin(t), nx = ax * c + bx * s, ny = ay * c + by * s, nz = az * c + bz * s; uint q = col;
                V(x0 + nx * r0, y0 + ny * r0, z0 + nz * r0, q); V(x1 + nx * r1, y1 + ny * r1, z1 + nz * r1, q);
            }
            for (int k = 0; k < n; k++) Mesh.Quad(o + 2 * k, o + 2 * k + 1, o + 2 * k + 3, o + 2 * k + 2);
            if (caps) for (int e = 0; e < 2; e++)
            {
                double px = e == 0 ? x0 : x1, py = e == 0 ? y0 : y1, pz = e == 0 ? z0 : z1, r = e == 0 ? r0 : r1; uint q = cap ?? Shade(col, 0.95); int m = V(px, py, pz, q);
                for (int k = 0; k <= n; k++) { double t = k * Math.PI * 2 / n, c = Math.Cos(t) * r, s = Math.Sin(t) * r; V(px + ax * c + bx * s, py + ay * c + by * s, pz + az * c + bz * s, q); } for (int k = 0; k < n; k++) { Mesh.Tri.Add(m); Mesh.Tri.Add(m + 1 + k); Mesh.Tri.Add(m + 2 + k); }
            }
            return this;
        }
        /// <summary>A thin square bar between two points given as (y, x, z), for rails and posts.</summary>
        public void Bar(double y0, double x0, double z0, double y1, double x1, double z1, double r, uint col) => Rod(x0, y0, z0, x1, y1, z1, r, r, col, 4);
        /// <summary>A block centred at (y along, x across) with half sizes.</summary>
        public void Slab(double y, double x, double hy, double hx, double z0, double z1, uint col) => Box(y - hy, y + hy, hx, z0, z1, col, x: x);
        /// <summary>A sloping sheet from (x0, z0) to (x1, z1), y0..y1 long.</summary>
        public void Sheet(double y0, double y1, double x0, double z0, double x1, double z1, double thick, uint col)
        {
            double w = Math.Sqrt((x1 - x0) * (x1 - x0) + (z1 - z0) * (z1 - z0)); int P(double x, double y, double z, double v) { int i = V(x, y, z, col); Mesh.Uv[2 * i] = (float)(y * Uv); Mesh.Uv[2 * i + 1] = (float)(v * Uv); return i; }
            for (int k = 0; k < 2; k++) { double t = k * thick; Mesh.Quad(P(x0, y0, z0 - t, 0), P(x1, y0, z1 - t, w), P(x1, y1, z1 - t, w), P(x0, y1, z0 - t, 0)); } Mesh.Quad(P(x0, y0, z0, 0), P(x0, y0, z0 - thick, 0), P(x0, y1, z0 - thick, 0), P(x0, y1, z0, 0));
        }
        public void Gable(double y, double w, double z0, double z1, uint col) { int a = V(-w, y, z0, col); V(w, y, z0, col); V(0, y, z1, col); Mesh.Tri.Add(a); Mesh.Tri.Add(a + 1); Mesh.Tri.Add(a + 2); }
        public ModelMaker Wheel(double x, double y, double r, double w)
        {
            Rod(x - w, y, r, x + w, y, r, r, r, 0x18181AFF, 14, true, 0x141416FF); foreach (int s in new[] { -1, 1 })
            {
                Rod(x + s * w, y, r, x + s * (w + 0.012), y, r, r * 0.66, r * 0.62, 0xB4B9BC07, 12, true, 0x2A2C2FC0); Rod(x + s * w, y, r, x + s * (w + 0.03), y, r, r * 0.2, r * 0.16, 0xC4C9CC06, 6, true); for (int k = 0; k < 5; k++) { double a = k * Math.PI * 0.4; Rod(x + s * (w + 0.014), y, r, x + s * (w + 0.014), y + Math.Cos(a) * r * 0.6, r + Math.Sin(a) * r * 0.6, r * 0.1, r * 0.08, 0xC4C9CC06, 3); }
            }
            return this;
        }
        /// <summary>A squashed ball; lit from above.</summary>
        public ModelMaker Ball(double x, double y, double z, double rx, double ry, double rz, uint col, int seg = 8, int rings = 5, double rough = 0, int seed = 0)
        {
            int o = Mesh.Count;
            for (int i = 0; i <= rings; i++) for (int k = 0; k <= seg; k++)
            {
                double p = Math.PI * i / rings, t = 2 * Math.PI * k / seg, nz = Math.Cos(p), s = Math.Sin(p), nx = Math.Cos(t) * s, ny = Math.Sin(t) * s, b = 1 + rough * Math.Sin((k % seg) * 2.3 + i * 1.9 + seed);
                V(x + nx * rx * b, y + ny * ry * b, z + nz * rz * b, Shade(col, 0.95 + 0.05 * nz + rough * 0.5 * Math.Sin((k % seg) * 3.1 + i * 2.7 + seed)));
            }
            for (int i = 0; i < rings; i++) for (int k = 0; k < seg; k++) { int a = o + i * (seg + 1) + k; Mesh.Quad(a, a + 1, a + seg + 2, a + seg + 1); }
            return this;
        }
        /// <summary>A stuffed bag: a box with every corner rounded off and a lumpy top.</summary>
        public void Sack(double x, double y, double z, double rx, double ry, double rz, uint col)
        {
            int seg = 16, rings = 8, o = Mesh.Count; double P(double v) => Math.Sign(v) * Math.Pow(Math.Abs(v), 0.45);
            for (int i = 0; i <= rings; i++) for (int k = 0; k <= seg; k++) { double p = Math.PI * i / rings, t = 2 * Math.PI * k / seg, s = P(Math.Sin(p)), b = 1 + 0.04 * Math.Sin((k % seg) * 2.1 + i + x * 9); V(x + P(Math.Cos(t)) * s * rx * b, y + P(Math.Sin(t)) * s * ry * b, z + P(Math.Cos(p)) * rz * (1 + 0.1 * Math.Sin((k % seg) * 1.3 + y * 5)), col); }
            for (int i = 0; i < rings; i++) for (int k = 0; k < seg; k++) { int a = o + i * (seg + 1) + k; Mesh.Quad(a, a + 1, a + seg + 2, a + seg + 1); }
        }
    }

    public static class Models
    {
        // the last two digits say how rough it is; 00 to 0F are bare metal, see Paint.shader
        const uint Glass = 0x121A20FF & 0xFFFFFF14, Red = 0xA32A1CFF & 0xFFFFFF48, Sun = 0xD9981FFF & 0xFFFFFF50, White = 0xD2CFC5FF & 0xFFFFFF50, Dark = 0x1B1B1EFF & 0xFFFFFFB0, Lamp = 0xFFF3C4FF & 0xFFFFFF30, Tail = 0xB5170FFF & 0xFFFFFF38, Steel = 0xB9BEC307;

        /// <summary>Where the detailed models come from: give it a name, get the file Resources/Models/name.bytes. Made by tools/models/build.mjs.</summary>
        public static Func<string, byte[]> Load;
        /// <summary>What belongs to a vehicle besides its shape. Fork: a point on the line the bars turn about (forward, height) and the way that line points (forward, up), all 0 for cars. Head and Tail: the lamps (beside the middle, forward, height).</summary>
        public class Fitting { public double[] Fork, Head, Tail; public bool Single => Head[0] == 0; }
        static readonly Dictionary<string, Fitting> fittings = new Dictionary<string, Fitting>();
        public static Fitting Fit(string name) { if (!fittings.TryGetValue(name, out var f)) { Vehicle(name); fittings.TryGetValue(name, out f); } return f; }
        /// <summary>Vehicles that differ only in their paint share one picture; far away every model has a small one of its own.</summary>
        public static string Picture(string name) => name.EndsWith("_far") ? name : name.StartsWith("traffic_bajaji") ? "bajaji" : name == "traffic_boda" ? "boda" : name == "traffic_daladala" ? "daladala" : name;
        /// <summary>A detailed model by name, e.g. "daladala" or "traffic_taxi". Its picture is Resources/Models/name.jpg, see Picture. Vehicles also say what rolls and steers, and how much the rider's body (0 moves fully, 125 not at all) and his left foot (130 fully, 252 not at all) sway, in the last part of the colour. tools/models/vehicles.py explains the file.</summary>
        public static MeshLists Vehicle(string name)
        {
            var b = Load(name); int n = BitConverter.ToInt32(b, 0), t = BitConverter.ToInt32(b, 4), o = 8; var m = new MeshLists();
            for (int i = 0; i < n; i++, o += 24)
            {
                for (int k = 0; k < 3; k++) { m.Pos.Add(BitConverter.ToSingle(b, o + 4 * k)); m.Nrm.Add((sbyte)b[o + 12 + k] / 127f); } m.Uv.Add(BitConverter.ToSingle(b, o + 16)); m.Uv.Add(BitConverter.ToSingle(b, o + 20)); for (int k = 0; k < 4; k++) m.Col.Add(255);
            }
            for (int i = 0; i < t; i++, o += 2) m.Tri.Add(BitConverter.ToUInt16(b, o)); if (o >= b.Length) return m;
            float Next() { o += 4; return BitConverter.ToSingle(b, o - 4); }
            double[] Few(int k) { var r = new double[k]; for (int i = 0; i < k; i++) r[i] = Next(); return r; }
            int kinds = BitConverter.ToInt32(b, o); o += 4; var wheel = new float[3 * kinds]; for (int i = 0; i < wheel.Length; i++) wheel[i] = Next(); fittings[name] = new Fitting { Fork = Few(4), Head = Few(3), Tail = Few(3) };
            for (int i = 0; i < n; i++, o += 6) { int k = 3 * b[o]; m.Turn.Add(wheel[k + 1]); m.Turn.Add(wheel[k]); m.Turn.Add(wheel[k + 2]); m.Turn.Add(b[o + 1] / 255f); for (int c = 0; c < 3; c++) m.Col[4 * i + c] = b[o + 3 + c]; m.Col[4 * i + 3] = b[o + 2]; } return m;
        }
        /// <summary>Adds a detailed model that stands still, facing (hx, hy). With a colour it is made of that alone, like a statue.</summary>
        public static void Stand(SurfaceSet s, string name, double x, double y, double hx, double hy, double z = 0, uint? colour = null)
        {
            var from = Vehicle(name); var m = s.On(colour == null ? "model " + name : "statue"); int first = m.Count; uint c = colour ?? 0xFFFFFFFF;
            for (int i = 0; i < from.Count; i++)
            {
                double px = from.Pos[3 * i], py = from.Pos[3 * i + 1], nx = from.Nrm[3 * i], ny = from.Nrm[3 * i + 1]; m.Vert(x + hx * py - hy * px, y + hy * py + hx * px, z - from.Pos[3 * i + 2], from.Uv[2 * i], from.Uv[2 * i + 1], c);
                m.Nrm.Add((float)(hx * ny - hy * nx)); m.Nrm.Add((float)-(hy * ny + hx * nx)); m.Nrm.Add(from.Nrm[3 * i + 2]);
            }
            foreach (int t in from.Tri) m.Tri.Add(first + t);
        }


        // ---- things that stand still: a list of what to build for each block of town, so only the blocks near you are made ----
        public static void Street(World w, Action<double, double, Action<SurfaceSet>> put)
        {
            void At(double x, double y, double hx, double hy, Action<ModelMaker> make) => put(x, y, s => make(new ModelMaker(s.On("paint")).Place(x, y, hx, hy)));
            var t = w.Data.trees;
            for (int j = 0; j + 3 < t.Length; j += 4)
            {
                double r = t[j + 2] / 10.0, a = j * 37 % 628 / 100.0; int kind = t[j + 3], i = j / 4;
                double px = t[j] / 10.0, py = t[j + 1] / 10.0; if (kind < 2) { put(px, py, s => { if (kind == 0 && Painted.Town(w)) Painted.Tree(s, px, py, r, i, (m, c, mid, a, b, col) => Card(m, c, mid, a, b, 0.02, 0.47, 0.53, 0.96, col)); else if (kind == 0) Mango(s, px, py, r, i); else Palm(s, px, py, r, i); }); continue; }
                At(px, py, Math.Cos(a), Math.Sin(a), m => { if (kind == 4) Boat(m, r); else Stall(m, r, kind == 2 ? Red : 0x1B86C9FFu, i); });
                if (kind != 4) put(px, py, s => { var m = new ModelMaker(s.On("folk")).Place(px, py, Math.Cos(a), Math.Sin(a)); Passers.Stand(m, Passers.Anyone(i * 2 + 1), -0.1, -0.35); if (i % 3 != 0) Passers.Stand(m, Passers.Anyone(i * 2 + 2), 0.5, 1.35, back: true); }); // who sells, and who buys
            }
            foreach (var z in w.Police)
            {   // the policeman himself moves, so RaceView draws him
                w.Kerb(z, 7, 1.7, out var px, out var py); put(px, py, s => { Stand(s, "police_car", px, py, z.Tx, z.Ty); Contact.Box(s.On("contact"), px, py, z.Tx, z.Ty, 1.9, 0.7, 0.7, 0.75, true); });
                for (int i = 0; i < 3; i++) { w.Kerb(z, i * 1.6 - 5, 0.35, out var cx, out var cy); At(cx, cy, 0, 1, Cone); } w.Kerb(z, -40, 0.9, out var gx, out var gy); At(gx, gy, z.Tx, z.Ty, m => m.Rod(0, 0.05, 0, 0, 0.05, 2.3, 0.05, 0.05, Steel));
            }
            var b = w.Data.blocks ?? new int[0]; for (int i = 0; i + 3 < b.Length; i += 4) { uint c = i / 4 % 2 == 0 ? 0xC9C5BCFFu : 0xBDB8AEFFu; At(b[i] / 10.0, b[i + 1] / 10.0, b[i + 2] / 1000.0, b[i + 3] / 1000.0, m => { m.Box(-0.98, 0.98, 0.3, 0, 0.28, c); m.Box(-0.98, 0.98, 0.28, 0.28, 0.9, c, -0.98, 0.98, 0.1); }); }
            foreach (var s in w.Data.signs) At(s.x / 10.0, s.y / 10.0, 0, 1, m => m.Rod(0, 0, 0, 0, 0, 3.2, 0.06, 0.05, Steel));
            foreach (var q in w.Data.named) { if (q.c < 0) continue; Landmarks.Name(q, out var x, out var y, out var z, out var tx, out var ty, out _, out var wide, out var high); Painted.Hang(w, q, high, ref x, ref y, ref z); uint c = q.c != 0 ? (uint)q.c << 8 | 0xFF : q.n.Length % 3 == 0 ? 0x16305AFFu : q.n.Length % 3 == 1 ? 0x23262BFFu : 0x7A1F1CFFu; put(x, y, s => { s.Foot.Hold(w.FloorAt(x + tx, y + ty)); new ModelMaker(s.On("paint")).Place(x, y, tx, ty).Box(0.03, 0.12, wide, z - high, z + high, c); s.Foot.Follow(); }); }
            foreach (var q in w.Data.stops) put(q.x / 10.0, q.y / 10.0, s => Landmarks.Station(s, q));
            if (Stations.On) foreach (var q in w.Data.waits ?? new SpotData[0]) put(q.x / 10.0, q.y / 10.0, s => Stations.Waiting(s, q, false));
            foreach (var q in w.Boards) put(q.x / 10.0, q.y / 10.0, s => TownMesh.Board(s, q));
            foreach (var q in w.Lights) if (q.HasPole) put(q.Px, q.Py, s => Signal(s, w, q));
        }
        /// <summary>One lamp box of a traffic light: its middle, and the way it looks. X and Y are on the map, Z is metres above the ground at the foot of the pole.</summary>
        public class Head { public double X, Y, Z, Tx, Ty; }
        /// <summary>How far the arm of a traffic light reaches over the road: over the second lane on wide roads, 0 on others.</summary>
        static double Arm(World w, TrafficLight q) { var r = w.Strips[q.Strip]; return r.Class == "busway" || r.Each < 2 || Math.Abs(q.Side) < r.Half ? 0 : Math.Abs(q.Side) - r.Half + 0.4 + r.LaneWidth * 1.35; }
        /// <summary>The lamp boxes of a light: one on the pole, and one on the arm over the road.</summary>
        public static List<Head> Heads(World w, TrafficLight q)
        {
            var l = new List<Head>(); if (!q.HasPole) return l; l.Add(new Head { X = q.Px - q.Tx * 0.3, Y = q.Py - q.Ty * 0.3, Z = 3.2, Tx = -q.Tx, Ty = -q.Ty }); double arm = Arm(w, q); if (arm > 0) { double to = q.Side < 0 ? arm : -arm; l.Add(new Head { X = q.Px - q.Ty * to - q.Tx * 0.3, Y = q.Py + q.Tx * to - q.Ty * 0.3, Z = 5.7, Tx = -q.Tx, Ty = -q.Ty }); }
            return l;
        }
        /// <summary>Where the three lenses sit in a lamp box, counted from its middle: green, amber, red.</summary>
        public static readonly double[] Lens = { -0.56, 0, 0.56 };
        /// <summary>A traffic light: a pole at the stop line, an arm over a wide road, and black boxes with a white edge. The view lights the lamps, because they change.</summary>
        static void Signal(SurfaceSet s, World w, TrafficLight q)
        {
            const uint pole = 0xB2B7BB09, black = 0x17181AFF & 0xFFFFFF90, rim = 0xE8E6DEFF; double arm = Arm(w, q), side = q.Side < 0 ? -1 : 1; var m = new ModelMaker(s.On("paint")).Place(q.Px, q.Py, -q.Tx, -q.Ty); m.Rod(0, 0, 0, 0, 0, 0.35, 0.2, 0.2, pole, 8); m.Rod(0, 0, 0.3, 0, 0, arm > 0 ? 6.1 : 4.1, 0.1, 0.075, pole, 8, true);
            if (arm > 0) { m.Bar(0, 0, 5.6, 0, side * arm, 6.05, 0.055, pole); m.Bar(0, 0, 4.7, 0, side * arm * 0.4, 5.72, 0.035, pole); }
            for (int i = 0; i < 6; i++) m.Rod(0, 0, 0.35 + i * 0.3, 0, 0, 0.65 + i * 0.3, 0.115, 0.115, i % 2 == 0 ? 0xE0B02AFFu : 0x1B1B1EFFu, 8);
            foreach (var h in Heads(w, q))
            {
                var b = new ModelMaker(s.On("paint")).Place(h.X, h.Y, h.Tx, h.Ty); bool big = h.Z > 4; double wide = big ? 0.64 : 0.46, tall = big ? 1.16 : 1.0; b.Box(-0.2, -0.17, wide, h.Z - tall, h.Z + tall, rim); b.Box(-0.17, -0.15, wide - 0.05, h.Z - tall + 0.05, h.Z + tall - 0.05, black); b.Box(-0.16, 0.02, 0.33, h.Z - 0.88, h.Z + 0.88, black);
                foreach (double at in Lens) { b.Rod(0, 0.0, h.Z + at, 0, 0.035, h.Z + at, 0.24, 0.24, 0x2C2E30A0, 12, true); b.Box(0.02, 0.26, 0.26, h.Z + at + 0.23, h.Z + at + 0.26, black); }
            }
        }
        /// <summary>The number of the block of town a point is in, and the middle of a block from its number.</summary>
        public static long Block(double x, double y, double size = MapMesh.Chunk) => ((long)Math.Floor(x / size) + 1000) * 100000 + (long)Math.Floor(y / size) + 1000;
        public static void Middle(long block, out double x, out double y, double size = MapMesh.Chunk) { x = (block / 100000 - 1000 + 0.5) * size; y = (block % 100000 - 1000 + 0.5) * size; }

        /// <summary>A painted tree of our own, in a yard (Painted.cs).</summary>
        public static void Leafy(SurfaceSet s, double px, double py, double r, int seed) => Painted.Tree(s, px, py, r, seed, (m, c, mid, a, b, col) => Card(m, c, mid, a, b, 0.02, 0.47, 0.53, 0.96, col));
        /// <summary>One flat card with a picture of leaves. The light treats it as part of a round crown.</summary>
        static void Card(MeshLists m, double[] c, double[] mid, double[] a, double[] b, double u0, double u1, double v0, double v1, uint col, double droop = 0)
        {
            int o = m.Count; for (int i = 0; i < 4; i++)
            {
                double s = i == 0 || i == 3 ? -1 : 1, t = i < 2 ? -1 : 1, x = c[0] + a[0] * s + b[0] * t, y = c[1] + a[1] * s + b[1] * t, z = c[2] + a[2] * s + b[2] * t; m.Vert(x, y, z, s < 0 ? u0 : u1, t < 0 ? v0 : v1, col);
                double nx = x - mid[0], ny = y - mid[1], nz = (z - mid[2]) * 1.3 + 0.8, l = Math.Sqrt(nx * nx + ny * ny + nz * nz); m.Nrm.Add((float)(nx / l)); m.Nrm.Add((float)(-ny / l)); m.Nrm.Add((float)(-nz / l));
            }
            m.Quad(o, o + 1, o + 2, o + 3);
        }
        static double Rnd(int s) { double v = Math.Abs((s * 7919L % 10007) * 0.009993); return v - Math.Floor(v); }
        /// <summary>A green bush, or one covered in flowers (1 pink, 2 yellow). It can also hang on a wall at height z.</summary>
        public static void Bush(SurfaceSet set, double x, double y, double r, double h, int flowers, int i, double z = 0)
        {
            var leaf = set.On("leaves"); var mid = new[] { x, y, z + h * 0.3 }; int n = 8; for (int k = 0; k < n; k++)
            {
                double a = k * 2.39996 + i, up = (k + 0.5) / n, side = Math.Sqrt(1 - up * up * 0.8), S = r * (0.72 + 0.2 * Rnd(i + k * 11)); var c = new[] { x + Math.Cos(a) * r * 0.5 * side, y + Math.Sin(a) * r * 0.5 * side, z + h * (0.32 + 0.42 * up) }; double t = a + 1.2 * Rnd(i * 3 + k), lay = 0.25 + 0.6 * up;
                double[] A = { -Math.Sin(t) * S, Math.Cos(t) * S, 0 }, B = { -Math.Cos(t) * S * lay, -Math.Sin(t) * S * lay, S * (1.1 - lay * 0.6) }; uint col = ModelMaker.Shade(0xFFFFFFFF, 0.66 + 0.34 * up); if (flowers > 0 && k % 5 != 1) { double u = flowers == 1 ? 0.02 : 0.27; Card(leaf, c, mid, A, B, u, u + 0.21, 0.02, 0.23, col); } else Card(leaf, c, mid, A, B, 0.02, 0.47, 0.53, 0.96, col);
            }
        }
        /// <summary>A tuft of long grass: two cards crossed.</summary>
        public static void Tuft(SurfaceSet set, double x, double y, double r, int i)
        {
            var leaf = set.On("leaves"); double a = i * 1.7, h = r * 0.4; var mid = new[] { x, y, -r }; for (int k = 0; k < 2; k++) { double t = a + k * 1.45; Card(leaf, new[] { x, y, h }, mid, new[] { Math.Cos(t) * r, Math.Sin(t) * r, 0 }, new[] { 0, 0, h }, 0.01, 0.49, 0.255, 0.47, 0xF4FFE0FF); }
        }
        /// <summary>A round leafy tree: a ball of leaf sprays, dark underneath and bright on top.</summary>
        static void Mango(SurfaceSet set, double x, double y, double r, int i)
        {
            double h = 2.3 + i % 5 * 0.25, R = r * 1.3; var m = new ModelMaker(set.On("bark")) { Uv = 0.7 }.Place(x, y, 1, 0); m.Rod(0, 0, 0, 0.05, 0, 0.5, 0.42, 0.29, 0xFFFFFFFF, 8); m.Rod(0.05, 0, 0.5, 0.1, 0, h, 0.29, 0.2, 0xFFFFFFFF, 8); var leaf = set.On("leaves"); var mid = new[] { x, y, h + R * 0.3 }; uint g = i % 4 == 0 ? 0xE6F2D0FFu : i % 4 == 1 ? 0xFFFFFFFFu : i % 4 == 2 ? 0xD2EAC4FFu : 0xFFF6C8FFu; bool bloom = i % 13 == 5; // now and then one in flower
            for (int k = 0; k < 4; k++) { double a = k * 1.57 + i; m.Rod(0.1, 0, h - 0.3, Math.Cos(a) * R * 0.55, Math.Sin(a) * R * 0.55, h + R * 0.45, 0.13, 0.05, 0xFFFFFFFF, 5); }
            int n = 52; for (int k = 0; k < n; k++)
            {   // spread evenly over a slightly squashed ball; each spray lies along the surface, so the crown looks full from every side
                double t = (k + 0.5) / n, cz = 1 - 1.75 * t, sz = Math.Sqrt(Math.Max(0, 1 - cz * cz)), a = k * 2.39996 + i, lump = 0.78 + 0.16 * Rnd(i * 53 + k) + 0.1 * Math.Sin(a * 3 + i) * sz, nx = Math.Cos(a) * sz, ny = Math.Sin(a) * sz; var c = new[] { x + nx * R * lump, y + ny * R * lump, h + R * 0.5 + cz * R * 0.74 * lump };
                double S = R * (0.36 + 0.1 * Rnd(k * 7 + i)), turn = Rnd(k * 3 + i) * 6.28, ex = -Math.Sin(a), ey = Math.Cos(a), fx = -Math.Cos(a) * cz, fy = -Math.Sin(a) * cz, fz = sz, out1 = 0.45 * (Rnd(k + i * 5) - 0.5), ct = Math.Cos(turn), st = Math.Sin(turn);
                double[] A = { (ex * ct + fx * st + nx * out1) * S, (ey * ct + fy * st + ny * out1) * S, (fz * st + cz * out1) * S }, B = { (fx * ct - ex * st - nx * out1) * S, (fy * ct - ey * st - ny * out1) * S, (fz * ct - cz * out1) * S };
                uint col = ModelMaker.Shade(g, 0.5 + 0.5 * Math.Pow((cz + 0.75) / 1.75, 0.8)); if (bloom && k % 3 != 0) Card(leaf, c, mid, A, B, 0.27, 0.48, 0.02, 0.23, col); else Card(leaf, c, mid, A, B, 0.02, 0.47, 0.53, 0.96, col);
            }
        }
        static void Palm(SurfaceSet set, double x, double y, double r, int i)
        {
            double h = 6 + i % 7 * 0.6, bend = 0.6 + i % 3 * 0.35, L = Math.Max(2.6, r * 1.25), a0 = i * 1.7, bx = Math.Cos(a0) * bend, by = Math.Sin(a0) * bend; var m = new ModelMaker(set.On("bark")) { Uv = 0.8 }.Place(x, y, 1, 0); double[] pz = { 0, h * 0.35, h * 0.7, h }, pb = { 0, 0.18, 0.55, 1 }, pr = { 0.27, 0.19, 0.16, 0.14 };
            for (int k = 0; k < 3; k++) m.Rod(by * pb[k], bx * pb[k], pz[k], by * pb[k + 1], bx * pb[k + 1], pz[k + 1], pr[k], pr[k + 1], 0xE9E2D6FF, 8); double cx = x + bx, cy = y + by; var leaf = set.On("leaves");
            for (int k = 0; k < 13; k++)
            {
                double a = k * 2.39996 + i, up = 0.75 - 1.25 * k / 13, c = Math.Cos(a), s = Math.Sin(a), wide = L * 0.2; double[] d = new double[5], z = new double[5]; double slope = up; for (int q = 1; q < 5; q++) { double l = L / 4; d[q] = d[q - 1] + l * Math.Cos(slope); z[q] = z[q - 1] + l * Math.Sin(slope); slope -= 0.42; }
                for (int side = -1; side <= 1; side += 2)
                {   // each half of the leaf hangs down a little from its spine
                    int o = leaf.Count; for (int q = 0; q < 5; q++) for (int e = 0; e < 2; e++) { double w = e * wide * side; leaf.Vert(cx + c * d[q] - s * w, cy + s * d[q] + c * w, h + z[q] - e * wide * 0.45, 0.75 + e * side * 0.225, 0.02 + q * 0.225, 0xECF2D8FF); double nx = c * 0.35 - s * side * 0.3, ny = s * 0.35 + c * side * 0.3; leaf.Nrm.Add((float)nx); leaf.Nrm.Add((float)-ny); leaf.Nrm.Add(-0.88f); }
                    for (int q = 0; q < 4; q++) leaf.Quad(o + 2 * q, o + 2 * q + 2, o + 2 * q + 3, o + 2 * q + 1);
                }
            }
            var nut = new ModelMaker(set.On("paint")).Place(cx, cy, 1, 0); for (int k = 0; k < 5; k++) nut.Ball(Math.Cos(k * 1.26) * 0.24, Math.Sin(k * 1.26) * 0.24, h - 0.2, 0.15, 0.15, 0.18, 0x8A9A3AA0, 7, 5);
        }
        static void Stall(ModelMaker m, double r, uint col, int i)
        {
            m.Edge(0, 0, r * 0.45, -1, r * 0.75, 0.45, true); // the shade under the parasol
            m.Rod(0, 0, 0, 0, 0, 2.5, 0.04, 0.04, Steel, 5); int n = 8, o = m.Mesh.Count;
            for (int k = 0; k < n; k++) { double a = k * Math.PI * 2 / n, b = (k + 1) * Math.PI * 2 / n; uint c = ModelMaker.Shade(k % 2 == 0 ? col : White, 1 - 0.14 * (Math.Cos(a) + 1) / 2); int t = m.V(0, 0, 2.75, c), p = m.V(Math.Cos(a) * r, Math.Sin(a) * r, 2.15, c), q = m.V(Math.Cos(b) * r, Math.Sin(b) * r, 2.15, c); m.Mesh.Tri.Add(t); m.Mesh.Tri.Add(p); m.Mesh.Tri.Add(q); }
            m.Box(0.15, 0.75, 0.6, 0, 0.75, 0x9A6B3FFF); for (int k = 0; k < 5; k++) m.Ball(-0.42 + k * 0.21, 0.45, 0.84, 0.11, 0.13, 0.11, k % 2 == 0 ? 0xF39A2BFFu : i % 2 == 0 ? 0x5DAF3EFFu : 0xD9382CFFu, 5, 4);
        }
        static void Boat(ModelMaker m, double r)
        {
            double l = r * 1.2; var b = m.Box(-l * 0.8, l * 0.75, l * 0.22, 0, 0.75, White, -l * 0.9, l, l * 0.3); b.Both(0, 1, 0.6, 0.85, 0x1B86C9FF).Paint('T', 0.12, 0.88, 0.06, 0.9, 0x9A6B3FFF); m.Rod(0, l * 0.15, 0.7, 0, l * 0.15, l * 1.1 + 1, 0.07, 0.05, 0x6E4E36FF);
            int o = m.V(0, l * 0.75, 0.9, 0xF3E7CBFF); m.V(0.05, -l * 0.6, l * 1.15 + 1, 0xFFF8E6FF); m.V(l * 0.12, -l * 0.75, 1.1, 0xE7D9B8FF); m.Mesh.Tri.Add(o); m.Mesh.Tri.Add(o + 1); m.Mesh.Tri.Add(o + 2);
        }
        static void Cone(ModelMaker m) { m.Box(-0.22, 0.22, 0.22, 0, 0.05, Dark); m.Rod(0, 0, 0.05, 0, 0, 0.32, 0.17, 0.115, 0xF0641EFF, 8); m.Rod(0, 0, 0.32, 0, 0, 0.5, 0.115, 0.075, White, 8); m.Rod(0, 0, 0.5, 0, 0, 0.72, 0.075, 0.03, 0xF0641EFF, 8, true); }
        /// <summary>The arch you drive under at the end.</summary>
        public static MeshLists Finish(double half)
        {
            var m = new ModelMaker().Local(); foreach (int s in new[] { -1, 1 }) { m.Box(-0.3, 0.3, 0.3, 0, 6.6, Red, x: s * (half + 0.6)); m.Box(-0.5, 0.5, 0.5, 0, 0.6, Dark, x: s * (half + 0.6)); }
            var b = m.Box(-0.25, 0.25, half + 0.9, 5, 7.2, 0x14182BFF); int n = 18; for (int i = 0; i < n; i++) for (int j = 0; j < 2; j++) { uint c = (i + j) % 2 == 0 ? White : Dark; b.Paint('B', i / (double)n, (i + 1) / (double)n, j * 0.09, j * 0.09 + 0.09, c); }
            return m.Mesh;
        }
    }
}
