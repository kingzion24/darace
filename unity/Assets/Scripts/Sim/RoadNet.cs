using System;
using System.Collections.Generic;

namespace Darace.Sim
{
    /// <summary>How the streets join up. Traffic uses it to drive on from one street into the next, and the guide uses it to find the way.
    /// Traffic affects the race, so the rules at the top of World.cs hold here too.</summary>
    public class RoadNet
    {
        /// <summary>From strip A at SA metres you can turn into strip B at SB metres.</summary>
        public struct Joint { public int A, B; public double SA, SB; }
        public readonly List<Joint>[] Joints; readonly World w;
        /// <summary>One way to go on at the end of a street. Straight is 1 for straight on, 0 for a right angle.</summary>
        public struct Exit { public int Strip, Dir; public double S, Straight, Right; } // Right: 1 for a right angle to the right, -1 to the left
        /// <summary>Where a car can go at the end of strip i: [i, 0] driving along it, [i, 1] driving against it.</summary>
        public readonly Exit[][] Exits;
        /// <summary>A side street a car can turn into on the way: where it leaves, and how often cars do. As many leave as come in, so no road fills up.</summary>
        public struct Off { public double S, Chance; public Exit To; }
        /// <summary>The side streets of each strip in driving order, numbered like Exits.</summary>
        public readonly Off[][] Offs;
        /// <summary>Streets that begin at the edge of the map: strip and direction. Cars that leave the map come back here.</summary>
        public readonly List<Exit> Entries = new List<Exit>();

        public RoadNet(World world)
        {
            w = world; int n = w.Strips.Length; bends = new double[n][]; for (int i = 0; i < n; i++) bends[i] = Bends(w.Strips[i].Line); Joints = new List<Joint>[n]; for (int i = 0; i < n; i++) Joints[i] = new List<Joint>(); var seen = new HashSet<long>();
            foreach (var cell in w.RoadCells)
            {
                if (cell == null) continue;
                for (int p = 0; p < cell.Count; p++) for (int q = p + 1; q < cell.Count; q++)
                {
                    int i = cell[p] >> 12, j = cell[q] >> 12; if (i == j || Bus(i) != Bus(j) || !seen.Add((long)cell[p] << 32 | (uint)cell[q])) continue; Cross(i, cell[p] & 4095, j, cell[q] & 4095);
                }
            }
            for (int i = 0; i < n; i++) for (int e = 0; e < 2; e++)
            {   // the end of a street that stops just short of another, or runs into its side
                var l = w.Strips[i].Line; double s = e == 0 ? 0 : l.Length; l.Sample(s, out var x, out var y, out _, out _);
                foreach (int j in Around(x, y)) if (j != i && Bus(i) == Bus(j)) { double d = Nearest(j, x, y, out double at); if (d < w.Strips[j].Half + 3) Add(i, s, j, at); }
            }
            for (int i = 0; i < n; i++) if (Ring(i)) Joints[i].Add(new Joint { A = i, B = i, SA = w.Strips[i].Line.Length, SB = 0 });
            Exits = new Exit[2 * n][];
            for (int i = 0; i < n; i++) for (int back = 0; back < 2; back++) Exits[2 * i + back] = back == 1 && w.Strips[i].OneWay ? new Exit[0] : FindExits(i, back == 1 ? -1 : 1);
            Offs = new Off[2 * n][]; for (int i = 0; i < n; i++) for (int back = 0; back < 2; back++) Offs[2 * i + back] = back == 1 && w.Strips[i].OneWay ? new Off[0] : FindOffs(i, back == 1 ? -1 : 1);
            var fed = new bool[2 * n]; foreach (var l in Offs) foreach (var x in l) fed[2 * x.To.Strip + (x.To.Dir > 0 ? 0 : 1)] = true; foreach (var l in Exits) foreach (var x in l) if (x.Dir > 0 ? x.S < 12 : x.S > w.Strips[x.Strip].Line.Length - 12) fed[2 * x.Strip + (x.Dir > 0 ? 0 : 1)] = true;
            for (int i = 0; i < n; i++) if (w.Strips[i].OneWay && !fed[2 * i] && w.Strips[i].Line.Length > 40 && !w.Strips[i].Class.EndsWith("_link", StringComparison.Ordinal)) Entries.Add(new Exit { Strip = i, Dir = 1, S = 0 });
        }
        /// <summary>A roundabout: a street that ends where it began.</summary>
        bool Ring(int i) { var l = w.Strips[i].Line; int n = l.X.Length - 1; double dx = l.X[0] - l.X[n], dy = l.Y[0] - l.Y[n]; return l.Length > 20 && dx * dx + dy * dy < 9; }
        /// <summary>A point in a lane, seen by a driver going in direction dir: right is metres to the right of the road's middle. Round a bend the lane bends too, without a step.</summary>
        public void Lane(int strip, int dir, double s, double right, out double x, out double y, out double tx, out double ty)
        {
            var l = w.Strips[strip].Line; var S = l.S; int a = 0, b = S.Length - 1; while (b - a > 1) { int m = (a + b) >> 1; if (S[m] <= s) a = m; else b = m; }
            double q = Math.Max(1e-9, S[b] - S[a]), t = Math.Max(0, Math.Min(1, (s - S[a]) / q)), over = s < 0 ? s : s > l.Length ? s - l.Length : 0; var n = bends[strip];
            tx = n[2 * a] + (n[2 * b] - n[2 * a]) * t; ty = n[2 * a + 1] + (n[2 * b + 1] - n[2 * a + 1]) * t; q = dir / Math.Max(1e-9, Math.Sqrt(tx * tx + ty * ty)); tx *= q; ty *= q;
            x = l.X[a] + (l.X[b] - l.X[a]) * t + tx * over * dir - ty * right; y = l.Y[a] + (l.Y[b] - l.Y[a]) * t + ty * over * dir + tx * right;
        }
        readonly double[][] bends; // which way each road runs at each of its points, halfway between the piece before and the piece after
        static double[] Bends(Polyline l)
        {
            int n = l.X.Length; var o = new double[2 * n]; for (int i = 0; i < n; i++)
            {
                double x = 0, y = 0; for (int k = Math.Max(1, i); k <= Math.Min(n - 1, i + 1); k++) { double dx = l.X[k] - l.X[k - 1], dy = l.Y[k] - l.Y[k - 1], q = Math.Sqrt(dx * dx + dy * dy); if (q > 1e-9) { x += dx / q; y += dy / q; } }
                double m = Math.Sqrt(x * x + y * y); if (m < 1e-6) { x = 1; y = 0; m = 1; } o[2 * i] = x / m; o[2 * i + 1] = y / m;
            }
            return o;
        }
        bool Bus(int i) => w.Strips[i].Class == "busway";
        List<int> Around(double x, double y) { var o = new List<int>(); foreach (int v in w.RoadsNear(x, y)) if (!o.Contains(v >> 12)) o.Add(v >> 12); return o; }
        void Add(int i, double si, int j, double sj)
        {
            if (Math.Abs(w.Strips[i].LiftAt(si) - w.Strips[j].LiftAt(sj)) > 1) return; // one passes over the other
            foreach (var q in Joints[i]) if (q.B == j && Math.Abs(q.SA - si) < 7 && Math.Abs(q.SB - sj) < 7) return;
            Joints[i].Add(new Joint { A = i, B = j, SA = si, SB = sj }); Joints[j].Add(new Joint { A = j, B = i, SA = sj, SB = si });
        }
        void Cross(int i, int a, int j, int b)
        {
            var p = w.Strips[i].Line; var q = w.Strips[j].Line; double ax = p.X[a - 1], ay = p.Y[a - 1], ux = p.X[a] - ax, uy = p.Y[a] - ay, bx = q.X[b - 1], by = q.Y[b - 1], vx = q.X[b] - bx, vy = q.Y[b] - by, d = ux * vy - uy * vx; if (Math.Abs(d) < 1e-6) return;
            double t = ((bx - ax) * vy - (by - ay) * vx) / d, k = ((bx - ax) * uy - (by - ay) * ux) / d; if (t < 0 || t > 1 || k < 0 || k > 1) return;
            Add(i, p.S[a - 1] + t * (p.S[a] - p.S[a - 1]), j, q.S[b - 1] + k * (q.S[b] - q.S[b - 1]));
        }
        /// <summary>How far strip j's middle is from a point, and where along it.</summary>
        public double Nearest(int j, double x, double y, out double at)
        {
            var l = w.Strips[j].Line; double best = 1e18; at = 0;
            for (int k = 1; k < l.X.Length; k++)
            {
                double dx = l.X[k] - l.X[k - 1], dy = l.Y[k] - l.Y[k - 1], q = Math.Max(1e-9, dx * dx + dy * dy), t = Math.Max(0, Math.Min(1, ((x - l.X[k - 1]) * dx + (y - l.Y[k - 1]) * dy) / q)), ex = x - l.X[k - 1] - t * dx, ey = y - l.Y[k - 1] - t * dy, d = ex * ex + ey * ey;
                if (d < best) { best = d; at = l.S[k - 1] + t * (l.S[k] - l.S[k - 1]); }
            }
            return Math.Sqrt(best);
        }
        /// <summary>Metres between cars in one lane of a kind of road; 0 for no traffic.</summary>
        public static double Gap(string kind)
        {
            switch (kind)
            {
                case "trunk": case "primary": return 100;
                case "secondary": case "tertiary": return 84;
                case "trunk_link": case "primary_link": case "secondary_link": case "tertiary_link": return 90;
                case "residential": case "unclassified": return 120;
                case "busway": return 330;
                default: return 0;
            }
        }
        double Flow(int i) { var s = w.Strips[i]; double g = Gap(s.Class); return g > 0 ? s.Each * (s.Each > 1 ? 11.5 : 10) / g : 0; }
        Off[] FindOffs(int i, int dir)
        {
            var l = w.Strips[i].Line; var o = new List<Off>();
            foreach (var q in Joints[i])
            {
                if (q.B == i || q.SA < 9 || q.SA > l.Length - 9) continue; var to = w.Strips[q.B]; double len = to.Line.Length; if (len < 14 || Flow(q.B) <= 0) continue; int d = q.SB < 9 ? 1 : q.SB > len - 9 && !to.OneWay ? -1 : 0; if (d == 0) continue; // only streets that begin here
                l.Sample(q.SA, out _, out _, out var hx, out var hy); to.Line.Sample(q.SB + d * 5, out _, out _, out var tx, out var ty); if ((hx * tx + hy * ty) * dir * d < -0.6) continue; double share = Flow(q.B) / Flow(i) / (w.Strips[i].OneWay ? 1 : 2);
                o.Add(new Off { S = q.SA, Chance = Math.Min(0.6, share), To = new Exit { Strip = q.B, Dir = d, S = q.SB, Straight = (hx * tx + hy * ty) * dir * d, Right = (hx * ty - hy * tx) * dir * d } });
            }
            if (w.Strips[i].OneWay && FindExits(i, dir).Length == 0)
            {   // no way on at the end: everyone takes the last street before it
                Off last = default; double at = -1; foreach (var q in Joints[i])
                {
                    if (q.B == i || q.SA < Math.Max(9, l.Length - 60) || q.SA <= at || w.Strips[q.B].Line.Length - q.SB < 14 || Flow(q.B) <= 0) continue; l.Sample(q.SA, out _, out _, out var hx, out var hy); w.Strips[q.B].Line.Sample(q.SB + 5, out _, out _, out var tx, out var ty); double dot = hx * tx + hy * ty; if (dot < -0.5) continue;
                    at = q.SA; last = new Off { S = at, Chance = 1, To = new Exit { Strip = q.B, Dir = 1, S = q.SB, Straight = dot, Right = hx * ty - hy * tx } };
                }
                if (at >= 0) { o.RemoveAll(q => q.S >= at); o.Add(last); }
            }
            o.Sort((a, b) => a.S != b.S ? (a.S.CompareTo(b.S) * dir) : a.To.Strip.CompareTo(b.To.Strip)); return o.ToArray();
        }
        Exit[] FindExits(int i, int dir)
        {
            var l = w.Strips[i].Line; double end = dir > 0 ? l.Length : 0; l.Sample(dir > 0 ? Math.Max(0, end - 3) : Math.Min(3, l.Length), out _, out _, out var hx, out var hy); hx *= dir; hy *= dir; var o = new List<Exit>();
            foreach (var q in Joints[i])
            {
                if (Math.Abs(q.SA - end) > 9) continue; var to = w.Strips[q.B];
                for (int d = 1; d >= -1; d -= 2)
                {
                    if (d < 0 && to.OneWay) continue; double left = d > 0 ? to.Line.Length - q.SB : q.SB; if (left < Math.Min(14, to.Line.Length * 0.6)) continue;
                    to.Line.Sample(q.SB + d * 4, out _, out _, out var tx, out var ty); double dot = (tx * hx + ty * hy) * d; if (dot > -0.6) o.Add(new Exit { Strip = q.B, Dir = d, S = q.SB, Straight = dot, Right = (hx * ty - hy * tx) * d });
                }
            }
            if (o.Count == 0 && w.Strips[i].OneWay && Gap(w.Strips[i].Class) > 0)
            {   // where a divided road leaves the map, cars turn round into the other side
                l.Sample(end, out var x, out var y, out _, out _); double best = 26 * 26; for (int j = 0; j < w.Strips.Length; j++)
                {
                    var to = w.Strips[j]; if (j == i || !to.OneWay || Bus(i) != Bus(j) || to.Line.Length < 20 || Gap(to.Class) <= 0 || Math.Abs(to.LiftAt(0) - w.Strips[i].LiftAt(end)) > 1) continue; to.Line.Sample(0, out var px, out var py, out _, out _); double ex = px - x, ey = py - y, far = ex * ex + ey * ey, right = hx * ey - hy * ex; if (far >= best || right < -1) continue;
                    to.Line.Sample(4, out _, out _, out var tx, out var ty); double dot = tx * hx + ty * hy; if (dot > 0.3) continue; best = far; o.Clear(); o.Add(new Exit { Strip = j, Dir = 1, S = 0, Straight = dot, Right = 1 });
                }
            }
            return o.ToArray();
        }
    }

    /// <summary>Shows the way to the finish along the road the player picked, and back to it, or on by another street, after a wrong turn. Only for the screen.</summary>
    public class Guide
    {
        readonly World w; readonly RoadNet net;
        class Node { public int Strip; public double S, Left = 1e18; public Node Next; /// <summary>Places on other streets from where you can turn in here.</summary>
            public readonly List<Node> From = new List<Node>(); }
        readonly List<Node>[] on; readonly Polyline way;
        /// <summary>The road ahead, in game metres, already on the correct side of the street.</summary>
        public readonly List<double> X = new List<double>(), Y = new List<double>();
        /// <summary>The next turn: -1 left, 1 right, 0 none in sight. TurnIn is metres to it and Street what you turn into.</summary>
        public int Turn; public double TurnIn; public string Street = "";
        /// <summary>True when the player faces away from where they should go. Lost means no street is near.</summary>
        public bool Back, Lost; public double SecondsLeft; int strip = -1, side = 1;

        public Guide(World world, int route, int choice)
        {
            w = world; net = w.Net; var r = w.Routes[route]; way = r.Ways[choice].Line; int n = w.Strips.Length; on = new List<Node>[n];
            for (int i = 0; i < n; i++)
            {
                on[i] = new List<Node>(); if (!Use(i)) continue; Put(i, 0); Put(i, w.Strips[i].Line.Length); foreach (var q in net.Joints[i]) Put(i, q.SA); on[i].Sort((a, b) => a.S.CompareTo(b.S));
            }
            for (int i = 0; i < n; i++) if (Use(i)) { foreach (var q in net.Joints[i]) if (Use(q.B)) Put(q.B, q.SB).From.Add(Put(i, q.SA)); if (w.Strips[i].OneWay) { var last = on[i][on[i].Count - 1]; foreach (var a in on[i]) if (a != last && last.S - a.S < 10) a.From.Add(last); } } // a one-way street overlaps the one it runs into, so its last few metres still count as the junction
            // from the finish backwards over every street
            var open = new SortedSet<(double, int, int)>(); var index = new Dictionary<Node, (int, int)>(); for (int i = 0; i < n; i++) for (int k = 0; k < on[i].Count; k++) index[on[i][k]] = (i, k);
            void Reach(Node a, double left, Node next) { if (left >= a.Left - 1e-9) return; var id = index[a]; if (a.Left < 1e17) open.Remove((a.Left, id.Item1, id.Item2)); a.Left = left; a.Next = next; open.Add((left, id.Item1, id.Item2)); }
            var end = way; end.Sample(end.Length, out var fx, out var fy, out var gx, out var gy); int goal = Find(fx, fy, gx, gy, out goalS); GoalStrip = goal;
            if (goal >= 0) foreach (var a in on[goal]) { double d = goalS - a.S; if (d >= 0 || !w.Strips[goal].OneWay) Reach(a, Cost(goal, a.S, goalS), null); }
            while (open.Count > 0)
            {
                var m = open.Min; open.Remove(m); var b = on[m.Item2][m.Item3]; bool one = w.Strips[b.Strip].OneWay; if (b.Left < m.Item1) continue;
                if (m.Item3 > 0) { var a = on[m.Item2][m.Item3 - 1]; Reach(a, b.Left + Cost(b.Strip, a.S, b.S), b); } if (!one && m.Item3 + 1 < on[m.Item2].Count) { var a = on[m.Item2][m.Item3 + 1]; Reach(a, b.Left + Cost(b.Strip, a.S, b.S), b); }
                foreach (var a in b.From) Reach(a, b.Left + 1.5, b);
            }
        }
        double goalS; readonly int GoalStrip;
        bool Use(int i) => w.Strips[i].Class != "busway" && w.Strips[i].Class != "service";
        Node Put(int i, double s) { foreach (var a in on[i]) if (Math.Abs(a.S - s) < 0.01) return a; var o = new Node { Strip = i, S = s }; on[i].Add(o); return o; }
        /// <summary>Seconds along a street; the picked road counts for much less, so the guide sticks to it.</summary>
        double Cost(int i, double a, double b)
        {
            var st = w.Strips[i]; double t = 0, from = Math.Min(a, b), to = Math.Max(a, b), pace = st.Class == "trunk" || st.Class == "primary" ? 30 : st.Class == "residential" || st.Class == "unclassified" ? 18 : 25;
            for (double s = from; s < to;) { double e = Math.Min(to, s + 20); st.Line.Sample((s + e) / 2, out var x, out var y, out var tx, out var ty); t += (e - s) / pace * (OnWay(x, y, tx, ty) ? 0.25 : 1); s = e; } return t;
        }
        bool OnWay(double x, double y, double tx, double ty)
        {
            for (int k = 1; k < way.X.Length; k++)
            {
                double ax = way.X[k - 1], ay = way.Y[k - 1], dx = way.X[k] - ax, dy = way.Y[k] - ay, q = dx * dx + dy * dy; if (q < 1e-6 || Math.Abs(x - ax) > 8 + Math.Sqrt(q) || Math.Abs(y - ay) > 8 + Math.Sqrt(q)) continue;
                double t = Math.Max(0, Math.Min(1, ((x - ax) * dx + (y - ay) * dy) / q)), ex = x - ax - t * dx, ey = y - ay - t * dy; if (ex * ex + ey * ey < 36 && Math.Abs(dx * tx + dy * ty) > 0.7 * Math.Sqrt(q)) return true;
            }
            return false;
        }
        /// <summary>The street under or beside a point that best fits a direction.</summary>
        int Find(double x, double y, double hx, double hy, out double at)
        {
            int best = -1; double low = 1e9; at = 0; var done = new List<int>();
            foreach (int v in w.RoadsNear(x, y))
            {
                int i = v >> 12; if (done.Contains(i) || !Use(i)) continue; done.Add(i); double d = net.Nearest(i, x, y, out double s) - w.Strips[i].Half; w.Strips[i].Line.Sample(s, out _, out _, out var tx, out var ty); double dot = tx * hx + ty * hy; if (!w.Strips[i].OneWay) dot = Math.Abs(dot);
                double score = Math.Max(0, d) + (1 - dot) * 6 + (i == strip ? 0 : 1); if (score < low) { low = score; best = i; at = s; }
            }
            return best;
        }

        /// <summary>Works out the way on from where the player is. Look is how many metres ahead to show.</summary>
        public void Update(double x, double y, double hx, double hy, double look = 160, double level = 0)
        {
            X.Clear(); Y.Clear(); Turn = 0; TurnIn = 0; Back = Lost = false; int i = -1; double s = 0, low = 1e17; Node to = null; int dir = 1; bool here = false; var done = new List<int>();
            foreach (int v in w.RoadsNear(x, y))
            {   // of all streets the player touches: the one from which they arrive soonest, unless they clearly drive along another
                int k = v >> 12; if (done.Contains(k) || !Use(k)) continue; done.Add(k); var r = w.Strips[k]; double gap = net.Nearest(k, x, y, out double at0) - r.Half; if (Math.Abs(r.LiftAt(at0) - level) > (gap > 0.5 ? 0.4 : 1.2)) continue; /* a road beside a ramp, but lower, can't be reached from it */ r.Line.Sample(at0, out _, out _, out var tx, out var ty); double facing = tx * hx + ty * hy, away = Math.Max(0, gap) * 1.2 + (k == strip ? 0 : 0.4);
                void Try(Node a, int d, double t) { t += away + (1 - d * facing) * (r.OneWay ? 4 : 3) + (k == strip && d != side ? 0.6 : 0); if (t < low) { low = t; i = k; s = at0; to = a; dir = d; here = a == null; SecondsLeft = t; } }
                if (k == GoalStrip && (goalS >= at0 || !r.OneWay)) Try(null, goalS >= at0 ? 1 : -1, Cost(k, at0, goalS));
                Node ahead = null, behind = null; foreach (var a in on[k]) { if (a.S >= at0 && ahead == null) ahead = a; if (a.S <= at0) behind = a; if (Math.Abs(a.S - at0) < 9 && a.Left < 1e16 && a.Next != null && a.Next.Strip != k) Try(a, facing >= 0 || r.OneWay ? 1 : -1, a.Left + 0.3); } // inside a junction you can still turn
                if (ahead != null && ahead.Left < 1e16) Try(ahead, 1, ahead.Left + Cost(k, at0, ahead.S)); if (!r.OneWay && behind != null && behind.Left < 1e16) Try(behind, -1, behind.Left + Cost(k, at0, behind.S));
            }
            if (i < 0) { Lost = true; return; }
            var st = w.Strips[i]; st.Line.Sample(s, out _, out _, out var sx, out var sy); strip = i; side = dir; Back = (sx * hx + sy * hy) * dir < -0.35;
            // walk along it
            double gone = 0; int at = i; double pos = s; Street = st.Name; string now = st.Name; double[] last = null; int guard = 0;
            void Walk(int road, double from, double until)
            {
                var r = w.Strips[road]; int d = until >= from ? 1 : -1; double off = r.OneWay ? 0 : -r.Each * r.LaneWidth / 2;
                for (double q = from; ; q += d * 3)
                {
                    bool end = d > 0 ? q >= until : q <= until; if (end) q = until; r.Line.Sample(q, out var px, out var py, out var ux, out var uy); ux *= d; uy *= d; px -= uy * off; py += ux * off;
                    if (last == null || (px - last[0]) * (px - last[0]) + (py - last[1]) * (py - last[1]) > 1) { if (last != null) gone += Math.Sqrt((px - last[0]) * (px - last[0]) + (py - last[1]) * (py - last[1])); X.Add(px); Y.Add(py); names.Add(r.Name); last = new[] { px, py }; }
                    if (end || gone > look) break;
                }
            }
            names.Clear(); if (here) Walk(i, s, goalS);
            while (to != null && gone < look && guard++ < 60)
            {
                if (to.Strip == at && (to.S >= pos || !w.Strips[at].OneWay) && !(Math.Abs(to.S - pos) < 9 && to.Next != null && to.Next.Strip != at)) { Walk(at, pos, to.S); pos = to.S; } else { at = to.Strip; pos = to.S; } var was = to; to = to.Next; if (to == null && was.Strip == GoalStrip) Walk(at, pos, goalS);
            }
            FindTurn(hx, hy);
        }
        readonly List<string> names = new List<string>();
        void FindTurn(double hx, double hy)
        {
            int n = X.Count; if (n < 4) return; var d = new double[n]; for (int k = 1; k < n; k++) d[k] = d[k - 1] + Math.Sqrt((X[k] - X[k - 1]) * (X[k] - X[k - 1]) + (Y[k] - Y[k - 1]) * (Y[k] - Y[k - 1]));
            for (int k = 1; k + 1 < n; k++)
            {
                int a = k, b = k; while (a > 0 && d[k] - d[a] < 9) a--; while (b < n - 1 && d[b] - d[k] < 11) b++; if (d[b] - d[k] < 7) return;
                double ux = X[k] - X[a], uy = Y[k] - Y[a], vx = X[b] - X[k], vy = Y[b] - Y[k], l = Math.Sqrt((ux * ux + uy * uy) * (vx * vx + vy * vy)); if (l < 1e-6) continue; double sin = (ux * vy - uy * vx) / l, cos = (ux * vx + uy * vy) / l;
                if (cos < 0.74) { Turn = sin > 0 ? 1 : -1; TurnIn = d[k]; Street = names[b]; return; }
            }
        }
    }
}
