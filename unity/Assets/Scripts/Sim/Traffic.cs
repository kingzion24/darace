using System;
using System.Collections.Generic;

namespace Darace.Sim
{
    /// <summary>A car, bus or bodaboda in the town's traffic. It drives like a real one: the front wheels follow the road and the back wheels roll after them, so it never slides sideways or turns on the spot.</summary>
    public class TrafficCar
    {
        public int Id, Kind, Dir, Strip, Row; public double Speed, Now = 10, Lane, Side, SideV, Push, Stun, Far, Spin; public bool Passed; public uint Luck;
        /// <summary>Where it is this tick, and how high the road there runs above the ground. S is how far along the street its front wheels are.</summary>
        public double S, X, Y, Hx, Hy, Level;
        public int ActiveTick = -9, Next; public double Waited, Patience, Follow = -1;
        /// <summary>The middle between the back wheels, and how far a crash has put the car off its way. That shrinks as it drives on.</summary>
        public double BackX, BackY, OffX, OffY; public bool Loose;
        /// <summary>The next street it will take, and where it leaves this one. Edge: the street stops here at the edge of the map, or it stands in the queue there.</summary>
        public RoadNet.Exit To; public bool Planned, Built, Curving, Edge; public double Leave;
        /// <summary>The curve from this street into the next: four points, where it starts and ends, how long it is, how far along it the car is (0 to 1), and how fast it can be taken.</summary>
        public double X0, Y0, X1, Y1, X2, Y2, X3, Y3, Start, End, Long, U, TurnSpeed, Swing, TurnLane, LiftA, LiftB;
        /// <summary>Letting the player through, and standing at a red light or behind someone who does. Lean, Dip, Rolled and Bent are only for the picture: out of the corner, down at the front when braking, how far the wheels have rolled, and how sharply it turns (1 / radius, right is more).</summary>
        public bool Yields; public double Lean, Dip, Rolled, Bent, CrowdAt; /// <summary>When the red light that holds it, or the queue it stands in, was last seen red. Handed back from car to car. Two cars that only wait for each other cannot keep it fresh, so after a while they stop being a queue.</summary>
        public int Red = -999; public const int Fresh = 3 * Race.Hz;
    }

    /// <summary>How the town's traffic drives.</summary>
    public partial class Race
    {
        readonly List<TrafficCar> cars = new List<TrafficCar>(), moving = new List<TrafficCar>(); bool began;
        /// <summary>A car far from the player is moved on only once in so many ticks, that much further each time. Nobody sees it, and it is most of the work of a race for the server and the phone.</summary>
        const int Rest = 8;

        void MakeTraffic(int strip, ref uint seed)
        {
            var st = World.Strips[strip]; double gap = RoadNet.Gap(st.Class); bool brt = st.Class == "busway"; int each = st.Each, n = st.OneWay ? each : 2 * each; if (gap <= 0) return;
            for (int k = 0; k < n; k++)
                for (double s = gap * Rnd(ref seed); s < st.Line.Length - 12; s += Math.Max(brt ? 120 : 17, gap * (0.35 + 1.3 * Rnd(ref seed))))
                { var c = new TrafficCar { Id = cars.Count, Kind = brt ? TrafficKind.Brt : Pick(ref seed), Luck = seed }; Enter(c, strip, k < each ? 1 : -1, s, k % each); c.Now = c.Speed; cars.Add(c); }
        }
        static int Pick(ref uint seed)
        {
            double r = Rnd(ref seed) * 100; for (int i = 0; i < TrafficKind.All.Length; i++) { r -= TrafficKind.All[i].Weight; if (r < 0) return i; }
            return 0;
        }
        /// <summary>Puts a car on a street. Lane 0 is next to the kerb and the slowest.</summary>
        void Enter(TrafficCar c, int strip, int dir, double s, int row)
        {
            var st = World.Strips[strip]; row = Math.Max(0, Math.Min(row, st.Each - 1)); c.Strip = strip; c.Dir = dir; c.S = s; c.Row = row; c.Lane = st.LaneAt(row); c.Speed = st.Class == "busway" ? 15 : st.Each > 1 ? 10 + 3 * row : 10; c.Planned = c.Built = c.Curving = c.Edge = false;
            var offs = World.Net.Offs[2 * strip + (dir > 0 ? 0 : 1)]; c.Next = 0; while (c.Next < offs.Length && (offs[c.Next].S - s) * dir < 0.5) c.Next++;
        }
        /// <summary>The lane a car takes in its next street: straight on it keeps its own, to the left it takes the one at the kerb, to the right the one at the middle.</summary>
        int NewRow(TrafficCar c) => Math.Min(World.Strips[c.To.Strip].Each - 1, c.To.Straight > 0.75 ? c.Row : c.To.Right > 0 ? 99 : 0);

        /// <summary>Chooses the next street in good time: sometimes a side street on the way, and at the end mostly straight on. Look is how many metres ahead the driver thinks.</summary>
        void Decide(TrafficCar c, double look)
        {
            var st = World.Strips[c.Strip]; int way = 2 * c.Strip + (c.Dir > 0 ? 0 : 1), each = st.Each; var offs = World.Net.Offs[way];
            while (c.Next < offs.Length && (offs[c.Next].S - c.S) * c.Dir < look)
            {
                var q = offs[c.Next++]; bool turns = q.To.Straight < 0.75; if (turns && each > 1 && q.Chance < 1 && c.Row != (q.To.Right > 0 ? each - 1 : 0)) continue; // only from the lane on that side
                if (Rnd(ref c.Luck) < q.Chance * (turns ? each : 1)) { c.To = q.To; c.Leave = q.S; c.Planned = true; return; }
            }
            double end = c.Dir > 0 ? st.Line.Length : 0; if ((end - c.S) * c.Dir >= look) return; var exits = World.Net.Exits[way];
            if (exits.Length > 0)
            {
                int pick = 0; for (int i = 1; i < exits.Length; i++) if (exits[i].Straight > exits[pick].Straight) pick = i; if (exits[pick].Straight < 0.8 || Rnd(ref c.Luck) < 0.2) pick = (int)(Rnd(ref c.Luck) * exits.Length); c.To = exits[pick];
            }
            else if (!st.OneWay) c.To = new RoadNet.Exit { Strip = c.Strip, Dir = -c.Dir, S = end, Straight = -1, Right = 1 }; // a dead end: turn round
            else { c.Edge = true; return; }
            c.Leave = end; c.Planned = true;
        }
        /// <summary>A car nobody sees goes from street to street without a curve. At the edge of the map it waits until nobody looks, or until the player is well past, and then comes in somewhere else.</summary>
        void Skip(TrafficCar c)
        {
            if (c.Curving) { Enter(c, c.To.Strip, c.To.Dir, c.To.S + c.To.Dir * c.End, NewRow(c)); return; }
            if (!c.Planned) Decide(c, 0); if (c.Planned) { double over = (c.S - c.Leave) * c.Dir; if (over >= 0) Enter(c, c.To.Strip, c.To.Dir, c.To.S + c.To.Dir * over, NewRow(c)); return; }
            var st = World.Strips[c.Strip]; if (st.Line.Length > c.S) return; c.S = st.Line.Length; Leave(c);
        }
        void Leave(TrafficCar c)
        {
            var all = World.Net.Entries; for (int t = 0; t < 4 && all.Count > 0; t++)
            {
                var e = all[(int)(Rnd(ref c.Luck) * all.Count)]; if (World.Strips[e.Strip].Class == "busway" != (c.Kind == TrafficKind.Brt)) continue; World.Strips[e.Strip].Line.Sample(e.S, out var x, out var y, out _, out _);
                if ((x - X) * (x - X) + (y - Y) * (y - Y) > (Range + 20) * (Range + 20)) { Enter(c, e.Strip, e.Dir, e.S + 1, c.Row); return; }
            }
        }

        /// <summary>Lays the curve into the next street: as tight as this vehicle can turn, from lane to lane. Before a sharp left turn it swings out a little, as drivers do.</summary>
        void Build(TrafficCar c)
        {
            var net = World.Net; var k = TrafficKind.All[c.Kind]; var to = World.Strips[c.To.Strip]; int d = c.To.Dir; c.TurnLane = to.LaneAt(NewRow(c)); double room = d > 0 ? to.Line.Length - c.To.S : c.To.S;
            net.Lane(c.Strip, c.Dir, c.Leave - c.Dir * 2, c.Lane, out var ax, out var ay, out var tx, out var ty); net.Lane(c.To.Strip, d, c.To.S + d * 2, c.TurnLane, out var bx, out var by, out var ux, out var uy);
            double sin = tx * uy - ty * ux, dot = tx * ux + ty * uy, before = 5, after = 5; c.Swing = 0; c.TurnSpeed = 99;
            if (dot < -0.8) { double wide = Math.Sqrt((bx - ax) * (bx - ax) + (by - ay) * (by - ay)); before = 1; after = 3; c.TurnSpeed = Math.Max(2.5, Math.Min(6, Math.Sqrt(1.7 * wide))); }
            else if (Math.Abs(sin) > 0.3)
            {
                if (sin < -0.6 && c.Kind != TrafficKind.Brt) c.Swing = Math.Min(1.1, 0.35 * k.HalfL); double r = (sin < 0 ? 2.2 : 3.2) * k.HalfL, reach = Math.Min(14, r * Math.Abs(sin) / Math.Max(0.2, 1 + dot)); c.TurnSpeed = Math.Sqrt(3.4 * r / Math.Max(0.5, Math.Abs(sin)));
                ax -= ty * c.Swing; ay += tx * c.Swing; bx -= uy * c.Swing; by += ux * c.Swing; double wx = bx - ax, wy = by - ay, a = (wx * uy - wy * ux) / sin, b = (wx * ty - wy * tx) / sin; // where the two lanes cross
                before = Math.Max(1, Math.Min(18, 2 - a + reach)); after = Math.Max(1, Math.Min(18, 2 + b + reach));
            }
            c.Start = c.Leave - c.Dir * before; c.End = Math.Min(after, room * 0.8); foreach (var q in World.LightsOn[c.Strip]) if (q.Dir == c.Dir && (q.S - c.Start) * c.Dir > 0 && (c.Leave - q.S) * c.Dir > 0) c.Start = q.S + c.Dir * 0.1; // never past a stop line inside the curve
            if ((c.Start - c.S) * c.Dir < 0) c.Start = c.S;
            c.LiftB = to.LiftAt(c.To.S + d * c.End); net.Lane(c.To.Strip, d, c.To.S + d * c.End, c.TurnLane + c.Swing, out c.X3, out c.Y3, out ux, out uy); net.Lane(c.Strip, c.Dir, c.Start, c.Lane + c.Swing, out c.X0, out c.Y0, out tx, out ty); Bend(c, tx, ty, ux, uy); c.Built = true;
        }
        void Bend(TrafficCar c, double tx, double ty, double ux, double uy)
        {
            double dx = c.X3 - c.X0, dy = c.Y3 - c.Y0, q = 1 - (tx * ux + ty * uy), hold = Math.Sqrt(dx * dx + dy * dy) * (0.333 - 0.053 * q + 0.11 * q * q); if (q > 1.8) hold = Math.Max(hold, 1.9 * TrafficKind.All[c.Kind].HalfL);
            c.X1 = c.X0 + tx * hold; c.Y1 = c.Y0 + ty * hold; c.X2 = c.X3 - ux * hold; c.Y2 = c.Y3 - uy * hold; c.Long = 0; double px = c.X0, py = c.Y0; for (int i = 1; i <= 8; i++) { Curve(c, i / 8.0, out var x, out var y, out _, out _, out _); c.Long += Math.Sqrt((x - px) * (x - px) + (y - py) * (y - py)); px = x; py = y; } c.Long = Math.Max(0.1, c.Long);
        }
        static void Curve(TrafficCar c, double u, out double x, out double y, out double tx, out double ty, out double pace)
        {
            double v = 1 - u, a = v * v * v, b = 3 * v * v * u, d = 3 * v * u * u, e = u * u * u; x = a * c.X0 + b * c.X1 + d * c.X2 + e * c.X3; y = a * c.Y0 + b * c.Y1 + d * c.Y2 + e * c.Y3;
            a = 3 * v * v; b = 6 * v * u; d = 3 * u * u; tx = a * (c.X1 - c.X0) + b * (c.X2 - c.X1) + d * (c.X3 - c.X2); ty = a * (c.Y1 - c.Y0) + b * (c.Y2 - c.Y1) + d * (c.Y3 - c.Y2); pace = Math.Max(0.05, Math.Sqrt(tx * tx + ty * ty)); tx /= pace; ty /= pace;
        }
        /// <summary>Where its front wheels will be, that many metres further on.</summary>
        void Ahead(TrafficCar c, double far, out double x, out double y)
        {
            if (c.Built)
            {
                double to = c.Curving ? 0 : Math.Max(0, (c.Start - c.S) * c.Dir), left = c.Curving ? (1 - c.U) * c.Long : c.Long; if (far >= to)
                {
                    far -= to; if (far < left) { Curve(c, (c.Curving ? c.U : 0) + far / c.Long, out x, out y, out _, out _, out _); return; }
                    World.Net.Lane(c.To.Strip, c.To.Dir, c.To.S + c.To.Dir * (c.End + far - left), c.TurnLane, out x, out y, out _, out _); return;
                }
            }
            World.Net.Lane(c.Strip, c.Dir, c.S + c.Dir * far, c.Lane, out x, out y, out _, out _);
        }
        static double Wheels(TrafficKind k) => 1.24 * k.HalfL; // from the front wheels to the back wheels
        /// <summary>Pushes a car out of the way.</summary>
        static void Shove(TrafficCar c, double dx, double dy) { c.X += dx; c.Y += dy; c.BackX += dx; c.BackY += dy; c.OffX += dx; c.OffY += dy; }

        void MoveTraffic()
        {
            moving.Clear(); moving.AddRange(Active); Active.Clear(); int first = Tick % Rest; for (int i = began ? first : 0; i < cars.Count; i += began ? Rest : 1) if (cars[i].ActiveTick < Tick - 1) moving.Add(cars[i]); began = true; // the ones near the player last time, and one in eight of all others
            foreach (var c in moving)
            {
                bool rested = c.ActiveTick < Tick - 1; var road = World.Strips[c.Strip]; var l = road.Line; bool near = X > l.MinX - Range && X < l.MaxX + Range && Y > l.MinY - Range && Y < l.MaxY + Range; double tx = 0, ty = 0, x = 0, y = 0, far = 0;
                if (near)
                {
                    if (c.Curving) { Curve(c, Math.Min(1, c.U), out x, out y, out tx, out ty, out _); if (c.U >= 1) { double side = c.Swing; Enter(c, c.To.Strip, c.To.Dir, c.To.S + c.To.Dir * c.End, NewRow(c)); c.Side = side; road = World.Strips[c.Strip]; } }
                    else if (c.Edge && c.Now < 1 && (c.X - X) * Hx + (c.Y - Y) * Hy < -80) { Leave(c); if (!c.Edge) { c.ActiveTick = -9; continue; } }
                    if (!c.Curving)
                    {
                        World.Net.Lane(c.Strip, c.Dir, c.S, c.Lane + c.Side, out x, out y, out tx, out ty);
                        if (c.Built && (c.S - c.Start) * c.Dir >= 0 && c.Stun <= 0) { World.Net.Lane(c.To.Strip, c.To.Dir, c.To.S + c.To.Dir * c.End, c.TurnLane + c.Swing, out _, out _, out var ux, out var uy); c.X0 = x; c.Y0 = y; Bend(c, tx, ty, ux, uy); c.LiftA = road.LiftAt(c.S); c.Curving = true; c.U = 0; c.Side = 0; }
                    }
                    double dx = x - X, dy = y - Y; far = dx * dx + dy * dy; near = far < Range * Range;
                }
                if (!near) { if (c.Curving || c.Stun > 0) c.Stun = 0; c.Now = c.Speed; c.S += c.Dir * c.Speed * Dt * (rested ? Rest : 1); c.Passed = c.Yields = c.Built = false; Skip(c); continue; }
                if (c.ActiveTick < Tick - 1 && Tick > 1 && far > 225 * 225 && Taken(c)) { c.Side = 0; continue; } // it comes into view behind the car that is already there, not inside it
                double lift = c.Curving ? c.LiftA + (c.LiftB - c.LiftA) * c.U : road.LiftAt(c.S); if (lift != 0 || c.Level != 0) c.Level = c.ActiveTick < Tick - 1 || Math.Abs(lift - c.Level) < 0.1 ? lift : c.Level + (lift - c.Level) * 0.15;
                var k = TrafficKind.All[c.Kind]; double wheels = Wheels(k);
                if (c.ActiveTick < Tick - 1) { c.Hx = tx; c.Hy = ty; c.OffX = c.OffY = c.Lean = c.Dip = c.Bent = 0; c.Loose = false; c.BackX = x - tx * wheels; c.BackY = y - ty * wheels; }
                if (c.Stun > 0)
                {   // just hit: it slides and spins until the driver has it back
                    double a = c.Spin * Dt, gx = c.Hx * c.Push - c.Hy * c.SideV, gy = c.Hy * c.Push + c.Hx * c.SideV, hx = c.Hx - c.Hy * a, hy = c.Hy + c.Hx * a, n = Math.Sqrt(hx * hx + hy * hy); c.X += gx * Dt; c.Y += gy * Dt; if (!c.Curving) c.S += c.Dir * (gx * tx + gy * ty) * Dt;
                    c.Hx = hx / n; c.Hy = hy / n; c.Push = gx * c.Hx + gy * c.Hy; c.SideV = -gx * c.Hy + gy * c.Hx; c.Spin *= 1 - 1.8 * Dt; c.BackX = c.X - c.Hx * wheels / 2; c.BackY = c.Y - c.Hy * wheels / 2; c.Loose = true;
                }
                else
                {
                    if (c.Loose) { c.OffX = c.X + c.Hx * wheels / 2 - x; c.OffY = c.Y + c.Hy * wheels / 2 - y; c.Loose = false; }
                    x += c.OffX; y += c.OffY; double keep = Math.Max(0, 1 - 0.2 * Math.Abs(c.Now + c.Push) * Dt); c.OffX *= keep; c.OffY *= keep;
                    double dx = x - c.BackX, dy = y - c.BackY, n = Math.Sqrt(dx * dx + dy * dy); if (n > 0.01) { dx /= n; dy /= n; double gone = (c.Now + c.Push) * Dt; if (gone > 0.004) c.Bent += (Math.Max(-0.3, Math.Min(0.3, (c.Hx * dy - c.Hy * dx) / gone)) - c.Bent) * Math.Min(1, gone * 1.5); c.Lean += ((c.Hx * dy - c.Hy * dx) / Dt * c.Now - c.Lean) * 0.1; c.Hx = dx; c.Hy = dy; } // the front wheels lead, the back wheels follow
                    c.BackX = x - c.Hx * wheels; c.BackY = y - c.Hy * wheels; c.X = x - c.Hx * wheels / 2; c.Y = y - c.Hy * wheels / 2;
                }
                c.Rolled += (c.Now + c.Push) * Dt; c.Far = far; c.ActiveTick = Tick; Active.Add(c); if (!c.Planned) Decide(c, 45); if (c.Planned && !c.Built) Build(c);
            }
            Draft = 0; foreach (var c in Active) Pace(c);
        }

        /// <summary>Metres until it is in its next street; a large number when it does not turn soon.</summary>
        static double ToJoin(TrafficCar c) => c.Curving ? (1 - c.U) * c.Long : c.Built ? Math.Max(0, (c.Start - c.S) * c.Dir) + c.Long : 1e9;
        /// <summary>Whether two cars come together in the lane c turns into. Lead is how far the other is in front, negative when it comes behind; goes: it drives on that street already and arrives at about the same time.</summary>
        static bool Merges(TrafficCar c, TrafficCar o, double join, out double lead, out bool goes)
        {
            lead = 0; goes = false; double end = c.To.S * c.To.Dir + c.End, left;
            if (!o.Curving && o.Strip == c.To.Strip && o.Dir == c.To.Dir && Math.Abs(o.Lane - c.TurnLane) < 2) { left = end - o.S * o.Dir; goes = !c.Curving && left < join + 10; }
            else { left = ToJoin(o); if (left > o.Long + 10 || o.To.Strip != c.To.Strip || o.To.Dir != c.To.Dir || Math.Abs(o.TurnLane - c.TurnLane) > 2) return false; left += end - o.To.S * o.To.Dir - o.End; }
            lead = join - left; if (lead == 0) lead = c.Id > o.Id ? 0 : -1; return lead < 24 && lead > -24;
        }
        bool Taken(TrafficCar c)
        {
            foreach (var o in Active) if (o.Strip == c.Strip && o.Dir == c.Dir && o.Row == c.Row && !o.Curving && Math.Abs(o.S - c.S) < TrafficKind.All[o.Kind].HalfL + TrafficKind.All[c.Kind].HalfL + 2) return true; return false;
        }

        /// <summary>How fast a car goes now: slower into a corner, behind others and at a crossing, and letting the player through.</summary>
        void Pace(TrafficCar c)
        {
            var kind = TrafficKind.All[c.Kind]; double go = Math.Min(c.Speed, Crawl(c)), home = 0, brake = 9, gain = 3; c.Yields = false;
            if (c.Curving) go = Math.Min(go, c.TurnSpeed); else if (c.Built) { double to = Math.Max(0, (c.Start - c.S) * c.Dir); go = Math.Min(go, Math.Sqrt(c.TurnSpeed * c.TurnSpeed + 6 * to)); if (to < 14) home = c.Swing; }
            if (c.Edge) go = Math.Min(go, Math.Sqrt(5 * Math.Max(0, World.Strips[c.Strip].Line.Length - (c.Kind == TrafficKind.Brt ? 14 : 1) - c.S)));
            bool wait = false, queue = false, red = false; if (!c.Curving) foreach (var q in World.LightsOn[c.Strip])
            {
                double to = (q.S - c.S) * c.Dir - 0.38 * kind.HalfL - 0.3; if (q.Dir != c.Dir || to < -0.5 || to > 70) continue; if (c.Kind != TrafficKind.Brt && to < 55) home = c.Row > 0 ? 0.65 : -0.65; // drivers wait to the side of their lane, so a boda, or you, can go through between them
                int shows = World.Shows(q, Tick); if (shows == 0 || shows == 1 && c.Now * c.Now > 9 * Math.Max(0, to)) continue; // too close to stop for amber
                go = Math.Min(go, Math.Sqrt(6.4 * Math.Max(0, to))); red = true; if (to < 2) queue = true; break;
            }
            if ((Tick + c.Id) % 3 == 0 || c.Follow < 0) Watch(c, kind); if (c.Follow < go) { go = c.Follow; wait |= go < 0.5; } 
            if (!Apart(c.Level, Level)) Mind(c, kind, red, ref go, ref home, ref brake, ref gain, ref wait);
            if (queue) c.Red = Tick; else queue = Tick - c.Red < TrafficCar.Fresh; c.Waited = queue ? 0 : c.Waited >= 5 ? (c.Waited > 7 ? 0 : c.Waited + Dt) : wait && c.Now < 0.5 && !c.Yields ? c.Waited + Dt : Math.Max(0, c.Waited - Dt); // nobody waits for ever: after five seconds they squeeze through
            double was = c.Now; if (c.Stun > 0) c.Now = 0; else { c.Now += Math.Max(-brake * Dt, Math.Min(gain * Dt, go - c.Now)); double shift = Math.Min(3, 0.4 + c.Now * 0.16) * Dt; c.Side += Math.Max(-shift, Math.Min(shift, home - c.Side)); c.Side += c.SideV * Dt; }
            c.Dip += ((c.Now - was) / Dt - c.Dip) * 0.08; double step = (c.Now + (c.Stun > 0 ? 0 : c.Push)) * Dt; if (c.Curving) { Curve(c, c.U, out _, out _, out _, out _, out var pace); c.U = Math.Max(0, c.U + step / Math.Max(pace, 0.6 * c.Long)); } else c.S += c.Dir * step;
            c.Push *= 1 - 2.5 * Dt; c.SideV *= 1 - 4 * Dt; c.Stun = Math.Max(0, c.Stun - Dt);
        }

        /// <summary>How fast a car may go because of the others and of bends in the street. A driver looks twenty times a second, which is often enough and saves the server work.</summary>
        void Watch(TrafficCar c, TrafficKind kind)
        {
            c.Follow = 99;
            if (!c.Curving)
            {   // a bend in the street itself
                World.Net.Lane(c.Strip, c.Dir, c.S + c.Dir * 7, 0, out _, out _, out var bx, out var by); double off = 2 - 2 * (bx * c.Hx + by * c.Hy); if (off > 0.03) c.Follow = Math.Min(c.Follow, Math.Max(3, Math.Sqrt(24 / Math.Sqrt(off))));
            }
            if (c.Waited < 5 && c.Far < 60 * 60) MindPeople(c, kind);
            double join = ToJoin(c); bool joins = join < c.Long + 10; if (c.Waited < 5 || c.Edge) foreach (var o in Active)
            {   // keep a gap to whoever is in front, also where streets come together
                double ex = o.X - c.X, ey = o.Y - c.Y; if (ex > 24 || ex < -24 || ey > 24 || ey < -24 || o == c || Apart(o.Level, c.Level)) continue; if (joins && Merges(c, o, join, out double lead, out bool goes))
                {   // two cars into one lane: the nearer one goes first, and who drives on the street already goes before who turns into it
                    double most1 = lead >= 0 ? Math.Max(0, (lead - kind.HalfL - TrafficKind.All[o.Kind].HalfL - 1.8) * 1.4 + o.Now) : goes ? Math.Sqrt(6 * Math.Max(0, join - c.Long - 0.5)) : 99; if (most1 < c.Follow) { c.Follow = most1; if (o.Now < 1 && o.Strip == c.To.Strip && !o.Curving) c.Red = Math.Max(c.Red, o.Red); } // not from one who waits in the other road: each would keep the other waiting
                }
                double f = ex * c.Hx + ey * c.Hy; if (f < -0.5 || f < 0.5 && c.Id < o.Id) continue;
                double side = Math.Abs(-ex * c.Hy + ey * c.Hx), same = o.Hx * c.Hx + o.Hy * c.Hy, across = Math.Abs(o.Hx * c.Hy - o.Hy * c.Hx); var k = TrafficKind.All[o.Kind]; double wide = kind.HalfW + k.HalfW * Math.Abs(same) + k.HalfL * across, gap = f - kind.HalfL - k.HalfL * Math.Abs(same) - k.HalfW * across;
                if (same < 0.3 && o.Stun <= 0)
                {   // someone crosses: whoever is already in the other's way goes first
                    if (same < -0.7 || gap > 5 || side > wide + 0.6) continue; double back = -(ex * o.Hx + ey * o.Hy); if (back > 0.5 && Math.Abs(ex * o.Hy - ey * o.Hx) < k.HalfW + kind.HalfW * Math.Abs(same) + kind.HalfL * across + 0.6 && c.Id < o.Id) continue;
                }
                else if (side > wide - 0.15) continue;
                double most = Math.Max(0, (gap - 1.8) * 1.4 + Math.Max(0, same) * o.Now); if (most < c.Follow) { c.Follow = most; if (same > 0.3 && o.Now < 1 && !(c.Curving && !o.Curving && o.Strip != c.To.Strip)) c.Red = Math.Max(c.Red, o.Red); /* who is in the crossing already is past that light, and must get out of it */ if (o.Edge && o.Strip == c.Strip && o.Now < 1) c.Edge = true; }
            }
        }

        /// <summary>What a driver does about the player: keep behind, move over for a bajaji, and at a junction let them through. He brakes late and goes on as soon as they are past, so it stays close.</summary>
        void Mind(TrafficCar c, TrafficKind kind, bool red, ref double go, ref double home, ref double brake, ref double gain, ref bool wait)
        {
            double dx = c.X - X, dy = c.Y - Y, ahead = -(dx * c.Hx + dy * c.Hy), across = dx * c.Hy - dy * c.Hx, fwd = dx * Hx + dy * Hy, facing = c.Hx * Hx + c.Hy * Hy; // player seen from the car; car seen from the player
            if (ahead > 0 && Math.Abs(across) < kind.HalfW + 0.8 && Speed < c.Speed) { double gap = ahead - kind.HalfL - V.Half, most = Math.Max(0, (gap - 1.5) * 1.6 + Math.Max(0, Vx * c.Hx + Vy * c.Hy)); if (most < go) { go = most; wait |= go < 0.5; brake = 14; } }
            if (fwd > 2 && fwd < 18 && facing > 0.8 && Math.Abs(dx * -Hy + dy * Hx) < 1.6) Draft = Math.Max(Draft, Math.Min(1, (kind.HalfW - 0.5) * 1.5) * Math.Min(1, (18 - fwd) / 8)); // out of the wind
            if (V.Slips && fwd > -4 && fwd < 30 && Math.Abs(across) < 2.6 && facing > 0.5 && c.Kind != TrafficKind.Brt) home = across > 0 ? -1.5 : 1.5;

            double v = Math.Sqrt(Vx * Vx + Vy * Vy); if (v < 5 || c.Stun > 0 || c.Far > 70 * 70) return; double px = Vx / v, py = Vy / v, lane = V.Radius + kind.HalfW + 0.3, nose = 0.38 * kind.HalfL, body = 2 * kind.HalfL;
            if (dx * px + dy * py < -4 || facing > 0.7 && Math.Abs(dx * -py + dy * px) < lane) return; // behind, or in front in the same lane
            if (facing < -0.7 && !c.Curving && !(c.Built && c.To.Right > 0.5)) { if (Math.Abs(dx * -py + dy * px) < lane + 1) home = -0.8; return; } // you come towards him on his side: he keeps to the kerb
            double enter = -1, leave = 99, at = 0; for (double q = 0; q <= 30; q += 2)
            {   // where his way crosses the player's
                Ahead(c, q, out var x, out var y); double u = (x - X) * px + (y - Y) * py, side = Math.Abs(-(x - X) * py + (y - Y) * px); if (u > 0 && side < lane) { if (enter < 0) { enter = q; at = u; } } else if (enter >= 0) { leave = q; break; }
            }
            if (enter < 0 || at > 6 + v * 3.2) return; double mine = Math.Max(0, at - V.Half - 1) / v, pass = (at + V.Half + 1.5) / v, pace = Math.Max(2.5, Math.Max(c.Now, Math.Min(go, c.Now + 2))), comes = Math.Max(0, enter - nose - 0.5) / pace, gone = leave > 90 ? 99 : (leave + body) / pace;
            if (gone < mine - 0.15 || comes > pass + 0.1) return; // they miss each other anyway
            double room = enter - nose - 0.9; if (room > 0 && c.Now * c.Now < 2 * 12 * room) { double most = Math.Sqrt(2 * 7 * Math.Max(0, room - 0.2)); if (most < go) { go = most; brake = 12; } c.Yields = true; }
            else if (leave < 90 && !red) { go = Math.Max(go, Math.Min(12, c.Now + 4)); gain = 6; c.Yields = true; } // too late to stop: he clears the way
        }
    }
}
