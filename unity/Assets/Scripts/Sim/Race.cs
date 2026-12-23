using System;
using System.Collections.Generic;

namespace Darace.Sim
{
    /// <summary>All the numbers that make each vehicle feel different. Tune them here, then raise Race.Version.</summary>
    public class VehicleSpec
    {
        public string Id, Name, Blurb;
        public double Mass, Top, Accel, Brake, Corner, TurnRadius, SteerRate, Grip, Radius, Reach, Half, HoleLoss;
        /// <summary>How fast the weight moves over in a corner (RollK), how soon it stops rocking (RollC), and how much grip is missing until it has settled (Sway).</summary>
        public double RollK, RollC, Sway;
        /// <summary>Suspension: stiffness, damping, how hard bumps throw it up, and how much grip it loses while it is up.</summary>
        public double Spring, Damp, Kick, Hop;
        /// <summary>In a drift: how much tighter it turns, how much the tyres still hold sideways, and how much of the slide becomes speed again.</summary>
        public double DriftTurn, DriftGrip, DriftKeep;
        public bool Tips;           // bajaji: three wheels, so one lifts when it is thrown about
        public bool Slips;          // bajaji: traffic moves over for it, and squeezing past gives a boost
        public static readonly VehicleSpec[] All =
        {
            new VehicleSpec { Id = "daladala", Name = "Daladala", Blurb = "Heavy and fastest flat out. Brake early for corners.",
                Mass = 7, Top = 40, Accel = 9, Brake = 24, Corner = 19, TurnRadius = 9, SteerRate = 5, Grip = 5, Radius = 1.1, Reach = 2.0, Half = 3.1, HoleLoss = 0.14,
                RollK = 26, RollC = 5, Sway = 0.3, Spring = 75, Damp = 5.5, Kick = 0.5, Hop = 1.6, DriftTurn = 1.45, DriftGrip = 0.3, DriftKeep = 0.35 },
            new VehicleSpec { Id = "boda", Name = "Bodaboda", Blurb = "Quick off the line and sharp in turns. One crash costs you.",
                Mass = 0.4, Top = 33, Accel = 14, Brake = 30, Corner = 38, TurnRadius = 4.5, SteerRate = 10, Grip = 11, Radius = 0.5, Reach = 0.7, Half = 1.3, HoleLoss = 0.3,
                RollK = 200, RollC = 24, Sway = 0.1, Spring = 230, Damp = 15, Kick = 1.1, Hop = 3, DriftTurn = 1.3, DriftGrip = 0.45, DriftKeep = 0.3 },
            new VehicleSpec { Id = "bajaji", Name = "Bajaji", Blurb = "Slowest engine, but it slips through traffic and gains speed.",
                Mass = 0.8, Top = 28, Accel = 9, Brake = 24, Corner = 26, TurnRadius = 5, SteerRate = 8, Grip = 8, Radius = 0.7, Reach = 0.8, Half = 1.5, HoleLoss = 0.24, Slips = true,
                RollK = 85, RollC = 8, Sway = 0.18, Spring = 150, Damp = 9, Kick = 0.9, Hop = 2.4, DriftTurn = 1.35, DriftGrip = 0.4, DriftKeep = 0.4, Tips = true },
        };
    }

    public class TrafficKind
    {
        public string Sprite; public double HalfL, HalfW, Mass; public int Weight;
        public static readonly TrafficKind[] All =
        {
            new TrafficKind { Sprite = "traffic_car_white", HalfL = 2.1, HalfW = 0.9, Mass = 1.4, Weight = 22 },
            new TrafficKind { Sprite = "traffic_car_silver", HalfL = 2.1, HalfW = 0.9, Mass = 1.4, Weight = 14 },
            new TrafficKind { Sprite = "traffic_car_red", HalfL = 2.1, HalfW = 0.9, Mass = 1.4, Weight = 9 },
            new TrafficKind { Sprite = "traffic_car_blue", HalfL = 2.1, HalfW = 0.9, Mass = 1.4, Weight = 9 },
            new TrafficKind { Sprite = "traffic_taxi", HalfL = 2.1, HalfW = 0.9, Mass = 1.4, Weight = 8 },
            new TrafficKind { Sprite = "traffic_daladala", HalfL = 3.1, HalfW = 1.15, Mass = 4, Weight = 12 },
            new TrafficKind { Sprite = "traffic_bajaji", HalfL = 1.5, HalfW = 0.75, Mass = 0.8, Weight = 12 },
            new TrafficKind { Sprite = "traffic_boda", HalfL = 1.3, HalfW = 0.5, Mass = 0.4, Weight = 8 },
            new TrafficKind { Sprite = "traffic_truck", HalfL = 4.2, HalfW = 1.2, Mass = 9, Weight = 6 },
            new TrafficKind { Sprite = "traffic_brt", HalfL = 6, HalfW = 1.22, Mass = 12, Weight = 0 },
        };
        public const int Brt = 9;
    }

    public class TrafficCar
    {
        public int Kind, Dir, Strip, Row; public double Speed, Now = 10, Lane, Side, SideV, Push, Stun, Far; public bool Passed; public uint Luck;
        public double S, X, Y, Hx, Hy;      // where it is this tick
        public int ActiveTick = -9, Next; public double Waited, OffX, OffY, LastX, LastY, SeenX, SeenY;
    }

    [Flags] public enum Input : byte { None = 0, Left = 1, Right = 2, Brake = 4, Gas = 8 }
    public enum EventKind { Crash, Scrape, Slip, Rescue, Finish, Pothole, Busted, Unseen, Bump, Drift }
    /// <summary>What traffic police stop you for, if they see it.</summary>
    public enum Offence { None, Speeding, WrongWay, BusLane, Crash }
    public struct RaceEvent { public EventKind Kind; public double X, Y, Power; }

    /// <summary>One race. Same route, vehicle and inputs always give the same result.</summary>
    public class Race
    {
        /// <summary>Raise this when physics, traffic or the map change: old times stop being comparable.</summary>
        public const int Version = 7;
        public const int Hz = 60, MaxTicks = Hz * 60 * 10;
        /// <summary>Traffic police: how far they see you, how close they judge your speed, and how long a stop takes.</summary>
        public const double BackSpeed = 5, SpeedLimit = 50 / 3.6, SeeRange = 36, SeeAngle = 0.55, SpeedRange = 28, StopSeconds = 3;
        const double Dt = 1.0 / Hz, Range = 250, FinishRadius = 15;

        public readonly World World; public readonly Route Route; public readonly VehicleSpec V;
        public double X, Y, Hx, Hy, Vx, Vy, Steer, Boost, Stun, Held; public int Tick; public bool Finished, Sliding;
        /// <summary>Weight: Roll is 1 when it has gone fully over to the left (a hard right turn), Pitch is -1 under full braking. Z is how far the body is above its rest, in metres.</summary>
        public double Roll, Pitch, Z; double rollV, pitchV, vz, lastF, pulled; int lastHump = -1;
        /// <summary>Drifting starts with a tap on the brake in a hard turn. DriftTime is how long this one has lasted.</summary>
        public bool Drifting, Tipping; public double DriftTime; double driftSide; int backTicks;
        public int StripUnder = -1; public readonly List<RaceEvent> Events = new List<RaceEvent>();
        public readonly List<TrafficCar> Active = new List<TrafficCar>();
        readonly List<TrafficCar> cars = new List<TrafficCar>(); double safeX, safeY, safeHx, safeHy, nextX, nextY, nextHx, nextHy; int stuckTicks, lastHole = -1, seenTicks; readonly bool[] stopped; readonly int[] sins;
        /// <summary>What the driver is doing wrong right now, what they were last stopped for, and by which policeman (-1 when free).</summary>
        public Offence Doing, Caught; public int Cop = -1;
        public double Speed => Vx * Hx + Vy * Hy;

        public Race(World w, int route, int vehicle, bool traffic = true)
        {
            World = w; Route = w.Routes[route]; V = VehicleSpec.All[vehicle];
            Route.Ways[0].Line.Sample(4, out X, out Y, out Hx, out Hy); safeX = X; safeY = Y; safeHx = nextHx = Hx; safeHy = nextHy = Hy; nextX = X; nextY = Y;
            stopped = new bool[w.Police.Length]; sins = new int[w.Police.Length]; uint seed = 77; if (traffic) for (int i = 0; i < w.Strips.Length; i++) MakeTraffic(i, ref seed);
        }

        static double Rnd(ref uint s) { s = s * 1664525u + 1013904223u; return (s >> 8) / 16777216.0; }

        void MakeTraffic(int strip, ref uint seed)
        {
            var st = World.Strips[strip]; double gap = RoadNet.Gap(st.Class); bool brt = st.Class == "busway"; int each = st.Each, n = st.OneWay ? each : 2 * each; if (gap <= 0) return;
            for (int k = 0; k < n; k++)
                for (double s = gap * Rnd(ref seed); s < st.Line.Length - 12; s += Math.Max(brt ? 120 : 17, gap * (0.35 + 1.3 * Rnd(ref seed))))
                { var c = new TrafficCar { Kind = brt ? TrafficKind.Brt : Pick(ref seed), Luck = seed }; Enter(c, strip, k < each ? 1 : -1, s, k % each); c.Now = c.Speed; cars.Add(c); }
        }
        /// <summary>Puts a car on a street. Lane 0 is next to the kerb and the slowest.</summary>
        void Enter(TrafficCar c, int strip, int dir, double s, int lane)
        { var st = World.Strips[strip]; lane = Math.Min(lane, st.Each - 1); c.Strip = strip; c.Dir = dir; c.S = s; c.Row = lane; c.Lane = st.LaneAt(lane); c.Speed = st.Class == "busway" ? 15 : st.Each > 1 ? 10 + 3 * lane : 10; var offs = World.Net.Offs[2 * strip + (dir > 0 ? 0 : 1)]; c.Next = 0; while (c.Next < offs.Length && (offs[c.Next].S - s) * dir < 0.5) c.Next++; }
        /// <summary>At the end of a street a car drives on into the next one: mostly straight on, sometimes round the corner. It never just disappears while you can see it.</summary>
        void DriveOn(TrafficCar c)
        {
            var st = World.Strips[c.Strip]; var exits = World.Net.Exits[2 * c.Strip + (c.Dir > 0 ? 0 : 1)]; double over = c.Dir > 0 ? c.S - st.Line.Length : -c.S;
            if (exits.Length > 0)
            {
                int pick = 0; for (int i = 1; i < exits.Length; i++) if (exits[i].Straight > exits[pick].Straight) pick = i; if (exits[pick].Straight < 0.8 || Rnd(ref c.Luck) < 0.2) pick = (int)(Rnd(ref c.Luck) * exits.Length);
                Enter(c, exits[pick].Strip, exits[pick].Dir, exits[pick].S + exits[pick].Dir * over, c.Row); return;
            }
            if (!st.OneWay) { Enter(c, c.Strip, -c.Dir, c.Dir > 0 ? st.Line.Length - over : over, c.Row); return; } // a dead end: turn round
            c.S = st.Line.Length; if (c.ActiveTick >= Tick - 1) return; // the edge of the map: wait there until nobody looks, then come in somewhere else
            var all = World.Net.Entries; for (int t = 0; t < 4 && all.Count > 0; t++)
            {
                var e = all[(int)(Rnd(ref c.Luck) * all.Count)]; if (World.Strips[e.Strip].Class == "busway" != (c.Kind == TrafficKind.Brt)) continue; World.Strips[e.Strip].Line.Sample(e.S, out var x, out var y, out _, out _);
                if ((x - X) * (x - X) + (y - Y) * (y - Y) > (Range + 20) * (Range + 20)) { Enter(c, e.Strip, e.Dir, e.S + 1, c.Row); return; }
            }
        }
        static int Pick(ref uint seed)
        {
            double r = Rnd(ref seed) * 100; for (int i = 0; i < TrafficKind.All.Length; i++) { r -= TrafficKind.All[i].Weight; if (r < 0) return i; }
            return 0;
        }

        public void Step(Input input)
        {
            Events.Clear(); if (Finished) return; Tick++;
            Drive(input); X += Vx * Dt; Y += Vy * Dt;
            MoveTraffic(); HitTraffic(); HitBuildings(); KeepOnRoad(); RoadConditions(); Suspension(); Police(); Rescue(input);
            double fx = X - Route.FinishX, fy = Y - Route.FinishY;
            if (fx * fx + fy * fy < FinishRadius * FinishRadius) { Finished = true; Emit(EventKind.Finish, X, Y, 1); }
        }

        void Emit(EventKind k, double x, double y, double p) => Events.Add(new RaceEvent { Kind = k, X = x, Y = y, Power = p });

        void Drive(Input input)
        {
            World.RoadGap(X, Y, out StripUnder);
            double f = Speed, rx = -Hy, ry = Hx, lat = Vx * rx + Vy * ry;
            double want = ((input & Input.Right) != 0 ? 1 : 0) - ((input & Input.Left) != 0 ? 1 : 0), step = V.SteerRate * Dt;
            bool brake = (input & Input.Brake) != 0, gas = (input & Input.Gas) != 0 && !brake, back = brake && Held <= 0; if (Held > 0) { Held = Math.Max(0, Held - (f < 1 ? Dt : 0)); brake = true; }
            Steer += Math.Max(-step, Math.Min(step, want - Steer));

            Boost = Math.Max(0, Boost - Dt); Stun = Math.Max(0, Stun - Dt);
            double top = V.Top + (Boost > 0 ? 7 : 0), r = f / top;
            double load = 1 - Math.Min(0.75, V.Hop * Math.Max(0, Z)); // light wheels do not hold the road
            if (!Drifting) { if (brake && Held <= 0 && f > 11 && Math.Abs(Steer) > 0.5) { Drifting = true; DriftTime = 0; driftSide = Steer > 0 ? 1 : -1; } }
            else
            {   // straighten up or steer against it to come out; a long, clean one pays back a little speed
                DriftTime += Dt; if (f < 8 || Held > 0 || Steer * driftSide < 0.15) { Drifting = false; if (f >= 8 && Held <= 0 && DriftTime > 0.6) { Boost = Math.Max(Boost, Math.Min(1, DriftTime * 0.5)); Emit(EventKind.Drift, X, Y, Math.Min(1, DriftTime / 2)); } }
            }
            backTicks = back && f < 0.5 ? backTicks + 1 : 0;
            if (f < 0 && !back) f = Math.Min(0, f + (gas || brake ? 14 : 4) * Dt); // rolling backwards: gas or a policeman stops it
            else if (backTicks > Hz / 5) f = Math.Max(-BackSpeed, f - 6 * Dt); // brake held after stopping: reverse
            else if (brake) f = Math.Max(0, f - V.Brake * (Drifting ? 0.6 : 1) * load * Dt);
            else if (f > top) f -= Math.Min(f - top, 6 * Dt);
            else if (!gas) f = Math.Max(0, f - (1.8 + 0.09 * f) * Dt); // foot off the gas: it rolls out
            else if (Stun <= 0) f += V.Accel * (Boost > 0 ? 1.8 : 1) * (1 - r * r) * (Drifting ? 0.7 : 1) * Dt;

            Sliding = Drifting;
            // the tyres only bite fully once the weight has gone over, and braking puts weight on the front wheels
            double hold = V.Corner * (Drifting ? V.DriftTurn : 1) * load * (1 - V.Sway * Math.Min(1, Math.Abs(Steer - Roll))) * (1 - 0.15 * Math.Max(-1, Math.Min(1, Pitch))) * (Tipping ? 0.8 : 1);
            double a = Steer * Math.Min(f / V.TurnRadius, hold / Math.Max(f, 1)) * Dt;
            f -= Math.Abs(Steer) * Math.Min(1, f / V.Top) * V.Accel * 0.35 * Dt;     // turning scrubs speed
            double slip = lat * Math.Min(1, V.Grip * (Drifting ? V.DriftGrip : 1) * load * Dt); lat -= slip; if (Drifting && f < top) f += Math.Abs(slip) * V.DriftKeep;
            Tipping = V.Tips && f > 14 && Math.Abs(Roll) > 1.12; if (Tipping) f -= 4 * Dt;
            pulled = a * f / Dt / V.Corner; Weight(f);
            Vx = Hx * f + rx * lat; Vy = Hy * f + ry * lat;
            double a2 = a * a, sn = a * (1 - a2 / 6 + a2 * a2 / 120), cs = 1 - a2 / 2 + a2 * a2 / 24;
            double hx = Hx * cs - Hy * sn, hy = Hx * sn + Hy * cs, n = Math.Sqrt(hx * hx + hy * hy); Hx = hx / n; Hy = hy / n;
        }

        /// <summary>The body leans out of corners and dips under braking, on springs, so it arrives late and rocks a little.</summary>
        void Weight(double f)
        {
            double push = Math.Max(-1, Math.Min(1, (f - lastF) / Dt / V.Brake)); lastF = f;
            rollV += ((pulled - Roll) * V.RollK - rollV * V.RollC) * Dt; Roll += rollV * Dt; pitchV += ((push - Pitch) * V.RollK * 1.3 - pitchV * V.RollC * 1.3) * Dt; Pitch += pitchV * Dt;
        }
        void Suspension()
        {
            double f = Speed; int over = -1;
            foreach (int i in World.HumpsNear(X, Y))
            {
                var h = World.Humps[i]; double dx = X - h.X, dy = Y - h.Y; if (Math.Abs(dx * h.Tx + dy * h.Ty) > 1 || Math.Abs(-dx * h.Ty + dy * h.Tx) > h.Half + 0.4) continue; over = i; if (i == lastHump || f < 5) continue;
                vz += Math.Min(3.2, f * 0.13) * V.Kick; double loss = V.HoleLoss * 0.7 * Math.Max(0, Math.Min(1, (f - 8) / 20)); Vx *= 1 - loss; Vy *= 1 - loss; Emit(EventKind.Bump, h.X, h.Y, Math.Min(1, f / 30));
            }
            lastHump = over;
            vz += (-V.Spring * Z - V.Damp * vz) * Dt; Z = Math.Max(-0.2, Math.Min(0.5, Z + vz * Dt));
        }

        void MoveTraffic()
        {
            Active.Clear();
            foreach (var c in cars)
            {
                var l = World.Strips[c.Strip].Line; if (c.Dir > 0 ? c.S > l.Length : c.S < 0) { DriveOn(c); l = World.Strips[c.Strip].Line; }
                var offs = World.Net.Offs[2 * c.Strip + (c.Dir > 0 ? 0 : 1)];
                if (c.Next < offs.Length && (c.S - offs[c.Next].S) * c.Dir > 0) { var q = offs[c.Next++]; if (Rnd(ref c.Luck) < q.Chance) { Enter(c, q.To.Strip, q.To.Dir, q.To.S, c.Row); l = World.Strips[c.Strip].Line; } }
                bool near = X > l.MinX - Range && X < l.MaxX + Range && Y > l.MinY - Range && Y < l.MaxY + Range; double tx = 0, ty = 0, dx = 0, dy = 0, far = 0;
                if (near) { l.Sample(c.S, out c.X, out c.Y, out tx, out ty); tx *= c.Dir; ty *= c.Dir; c.X -= ty * c.Lane; c.Y += tx * c.Lane; dx = c.X - X; dy = c.Y - Y; far = dx * dx + dy * dy; near = far < Range * Range; }
                if (!near) { c.S += c.Dir * c.Speed * Dt; c.Passed = false; continue; }
                double rx = c.X, ry = c.Y; if (c.ActiveTick < Tick - 1) { c.Hx = tx; c.Hy = ty; c.OffX = c.OffY = 0; }
                else
                {   // a corner or a new street is taken smoothly: what is left of the jump shrinks away
                    double jx = c.LastX - rx, jy = c.LastY - ry; if (jx * jx + jy * jy > 0.36) { c.OffX = c.SeenX - rx; c.OffY = c.SeenY - ry; c.Side = 0; } double turn = Math.Min(1, 4.5 * Dt), hx = c.Hx + (tx - c.Hx) * turn, hy = c.Hy + (ty - c.Hy) * turn; if (c.Hx * tx + c.Hy * ty < -0.7) { hx -= c.Hy * 0.08; hy += c.Hx * 0.08; }
                    double n = Math.Sqrt(hx * hx + hy * hy); c.Hx = hx / n; c.Hy = hy / n; c.OffX *= 1 - 2.2 * Dt; c.OffY *= 1 - 2.2 * Dt;
                }
                c.LastX = rx; c.LastY = ry; c.X = rx + c.OffX - ty * c.Side; c.Y = ry + c.OffY + tx * c.Side; c.SeenX = c.X; c.SeenY = c.Y; c.Far = far; c.ActiveTick = Tick; Active.Add(c);
            }
            foreach (var c in Active)
            {
                double go = c.Speed; if (c.Far < 130 * 130)
                {
                    double dx = c.X - X, dy = c.Y - Y, ahead = -(dx * c.Hx + dy * c.Hy), across = -(dx * -c.Hy + dy * c.Hx), fwd = dx * Hx + dy * Hy; var kind = TrafficKind.All[c.Kind]; // player seen from the car; car seen from the player
                    bool wait = c.Stun > 0 || (ahead > 0 && ahead < kind.HalfL + V.Half + 3 && Math.Abs(across) < kind.HalfW + 0.8 && Speed < c.Speed);
                    bool held = wait; if (!wait && c.Waited < 4) foreach (var o in Active)
                    {   // keep a gap to whoever is in front, also where streets come together
                        double ex = o.X - c.X, ey = o.Y - c.Y; if (o == c || ex > 14 || ex < -14 || ey > 14 || ey < -14) continue; double f = ex * c.Hx + ey * c.Hy, side = -ex * c.Hy + ey * c.Hx; var k = TrafficKind.All[o.Kind];
                        if (f > 0.5 && f < kind.HalfL + k.HalfL + 2.5 && Math.Abs(side) < 1.3 && o.Hx * c.Hx + o.Hy * c.Hy > 0.3) { wait = true; break; }
                    }
                    c.Waited = c.Waited >= 4 ? (c.Waited > 6 ? 0 : c.Waited + Dt) : wait && !held ? c.Waited + Dt : Math.Max(0, c.Waited - Dt); if (wait) go = 0; double home = 0; // nobody waits for ever: after four seconds they squeeze through
                    if (V.Slips && fwd > -4 && fwd < 30 && Math.Abs(across) < 2.6 && c.Kind != TrafficKind.Brt) home = across > 0 ? -1.5 : 1.5;
                    c.Side += Math.Max(-3 * Dt, Math.Min(3 * Dt, (c.Stun > 0 ? c.Side : home) - c.Side));
                }
                else c.Side += Math.Max(-3 * Dt, Math.Min(3 * Dt, -c.Side));
                c.Now += Math.Max(-14 * Dt, Math.Min(6 * Dt, go - c.Now)); if (c.Stun > 0) c.Now = 0;
                c.S += c.Dir * (c.Now + c.Push) * Dt; c.Push *= 1 - 2.5 * Dt; c.Stun = Math.Max(0, c.Stun - Dt); c.Side += c.SideV * Dt; c.SideV *= 1 - 4 * Dt;
            }
        }

        bool HitCar;
        void HitTraffic()
        {
            HitCar = false;
            foreach (var c in Active)
            {
                double dx = X - c.X, dy = Y - c.Y; var k = TrafficKind.All[c.Kind]; double reach = k.HalfL + V.Half + 3; if (dx * dx + dy * dy > reach * reach) continue;
                if (V.Slips)
                {   // passes through; a clean squeeze past any car gives a push
                    double al = dx * c.Hx + dy * c.Hy, ac = Math.Abs(-dx * c.Hy + dy * c.Hx);
                    if (!c.Passed && ac < k.HalfW + 2.6 && Math.Abs(al) < k.HalfL && Speed > 12) { c.Passed = true; Boost = 0.7; Emit(EventKind.Slip, c.X, c.Y, 1); }
                    if (ac < k.HalfW + 0.2 && Math.Abs(al) < k.HalfL + 0.6) { Vx *= 1 - 0.5 * Dt; Vy *= 1 - 0.5 * Dt; }
                    continue;
                }
                for (int e = -1; e <= 1; e += 2)
                {
                    double px = X + Hx * V.Reach * e, py = Y + Hy * V.Reach * e; double nx, ny, pen;
                    if (!CircleBox(px - c.X, py - c.Y, V.Radius, c.Hx, c.Hy, k.HalfL, k.HalfW, out nx, out ny, out pen)) continue;
                    double cv = c.Stun > 0 ? 0 : c.Now, vn = (Vx - c.Hx * cv) * nx + (Vy - c.Hy * cv) * ny, share = k.Mass / (k.Mass + V.Mass);
                    X += nx * pen; Y += ny * pen; if (vn >= 0) continue;
                    double j = -vn * (V.Mass > 1 ? 1.05 : 1.25); Vx += nx * j * share; Vy += ny * j * share;
                    // shove the car out of the way: sideways, away from us, and along its lane
                    double give = j * (1 - share), across = -(X - c.X) * c.Hy + (Y - c.Y) * c.Hx, away = across > 0 ? -1 : 1;
                    c.SideV = Math.Max(-11, Math.Min(11, c.SideV * 0.5 + away * Math.Min(11, give * 1.5))); c.Push = Math.Max(-20, Math.Min(20, c.Push - (nx * c.Hx + ny * c.Hy) * give));
                    if (-vn > 4)
                    {
                        HitCar = true; c.Stun = 1.6; if (V.Mass < 1 && -vn > 9) { Stun = 0.7; Vx *= 0.6; Vy *= 0.6; }
                        Emit(EventKind.Crash, px - nx * V.Radius, py - ny * V.Radius, Math.Min(1, -vn / 25));
                    }
                }
            }
        }

        /// <summary>Circle at (x,y) relative to a box whose long axis is (ux,uy). Gives the push-out direction.</summary>
        static bool CircleBox(double x, double y, double r, double ux, double uy, double hl, double hw, out double nx, out double ny, out double pen)
        {
            double a = x * ux + y * uy, b = -x * uy + y * ux; nx = ny = pen = 0;
            double ca = Math.Max(-hl, Math.Min(hl, a)), cb = Math.Max(-hw, Math.Min(hw, b)), da = a - ca, db = b - cb, d2 = da * da + db * db, na, nb;
            if (d2 > r * r) return false;
            if (d2 > 1e-9) { double d = Math.Sqrt(d2); na = da / d; nb = db / d; pen = r - d; }
            else if (hl - Math.Abs(a) < hw - Math.Abs(b)) { na = a > 0 ? 1 : -1; nb = 0; pen = hl - Math.Abs(a) + r; }
            else { na = 0; nb = b > 0 ? 1 : -1; pen = hw - Math.Abs(b) + r; }
            nx = na * ux - nb * uy; ny = na * uy + nb * ux; return true;
        }

        void HitBuildings()
        {
            for (int e = -1; e <= 1; e += 2)
            {
                double px = X + Hx * V.Reach * e, py = Y + Hy * V.Reach * e;
                foreach (int i in World.BuildingsNear(px, py))
                {
                    var b = World.Buildings[i]; double nx, ny, pen;
                    if (!CircleBox(px - b.X, py - b.Y, V.Radius, b.Ux, b.Uy, b.W, b.D, out nx, out ny, out pen)) continue;
                    X += nx * pen; Y += ny * pen; px += nx * pen; py += ny * pen; double vn = Vx * nx + Vy * ny; if (vn >= 0) continue;
                    Vx -= nx * vn * 1.2; Vy -= ny * vn * 1.2; Vx *= 1 - 0.8 * Dt; Vy *= 1 - 0.8 * Dt;
                    // turn the nose along the wall so nobody gets stuck head-on
                    double side = Hx * -ny + Hy * nx; double t = (side >= 0 ? 1 : -1) * 2.2 * Dt * e; double hx = Hx - ny * t, hy = Hy + nx * t, n = Math.Sqrt(hx * hx + hy * hy); Hx = hx / n; Hy = hy / n;
                    if (-vn > 5) { Emit(EventKind.Crash, px - nx * V.Radius, py - ny * V.Radius, Math.Min(1, -vn / 25)); if (V.Mass < 1 && -vn > 14) Stun = 0.6; }
                    else if (-vn > 1) Emit(EventKind.Scrape, px, py, 0.2);
                }
            }
        }

        /// <summary>The kerb holds the vehicle: it can lean over it a little, never leave the street. It slides along instead of stopping dead.</summary>
        void KeepOnRoad()
        {
            double limit = 0.5 - V.Radius; for (int again = 0; again < 3; again++)
            {
                double over = World.RoadGap(X, Y, out double nx, out double ny) - limit; if (over <= 0) return;
                X -= nx * over; Y -= ny * over; double vn = Vx * nx + Vy * ny; if (vn <= 0) continue;
                Vx -= nx * vn; Vy -= ny * vn; Vx *= 1 - 0.6 * Dt; Vy *= 1 - 0.6 * Dt;
                double outward = Hx * nx + Hy * ny; if (outward > 0)
                {   // the nose comes round along the kerb the shorter way, or the way you steer when you hit it head on
                    double way = outward > 0.8 && Steer > 0.3 ? 1 : outward > 0.8 && Steer < -0.3 ? -1 : Hy * nx - Hx * ny >= 0 ? 1 : -1, t = way * Math.Min(1, 0.3 + outward * 2) * 2.4 * Dt, hx = Hx - Hy * t, hy = Hy + Hx * t, n = Math.Sqrt(hx * hx + hy * hy); Hx = hx / n; Hy = hy / n;
                }
                if (vn > 3) { vz += Math.Min(1.4, vn * 0.12) * V.Kick; Emit(EventKind.Scrape, X + nx * V.Radius, Y + ny * V.Radius, Math.Min(0.6, vn / 20)); }
            }
        }

        void RoadConditions()
        {
            double f = Speed; int hit = -1;
            foreach (int i in World.HolesNear(X, Y))
            {
                var h = World.Holes[i]; double dx = h.X - X, dy = h.Y - Y, along = dx * Hx + dy * Hy, across = -dx * Hy + dy * Hx;
                if (Math.Abs(along) > V.Half || Math.Abs(across) > h.R + V.Radius * 0.7) continue; hit = i;
                if (i == lastHole || f < 9) continue;
                double loss = V.HoleLoss * Math.Min(1, f / 28), kick = (across > 0 ? -1 : 1) * f * 0.09; Vx = Vx * (1 - loss) - Hy * kick; Vy = Vy * (1 - loss) + Hx * kick;
                vz -= Math.Min(3, f * 0.11) * V.Kick; Emit(EventKind.Pothole, h.X, h.Y, Math.Min(1, f / 30)); lastHole = i; break;
            }
            if (hit < 0) lastHole = -1;
        }

        /// <summary>Where a policeman looks: at the traffic coming to him, across the road to the traffic going away, then off to the pavement for a while.</summary>
        public void Look(int cop, out double lx, out double ly)
        {
            var z = World.Police[cop]; double t = (Tick + cop * 211) % (13 * Hz) * Dt, k = t < 3.5 ? 0 : t < 4.5 ? (t - 3.5) * 2 : t < 6.5 ? 2 : t < 7 ? 2 + (t - 6.5) * 2 : t < 12.5 ? 3 : 3 + (t - 12.5) * 2; // quarter turns
            double across = -(z.X - z.Px) * z.Ty + (z.Y - z.Py) * z.Tx > 0 ? 1 : -1, rx = -z.Ty * across, ry = z.Tx * across; // towards the road
            double a = k <= 1 ? k - 1 : k <= 3 ? 1 - Math.Abs(k - 2) : 3 - k, b = k <= 2 ? 1 - Math.Abs(k - 1) : k <= 3 ? 2 - k : k - 4; lx = z.Tx * a + rx * b; ly = z.Ty * a + ry * b; double n = Math.Sqrt(lx * lx + ly * ly); lx /= n; ly /= n;
        }
        /// <summary>True when he is facing the player's side, however far. For the warning on screen.</summary>
        public bool Watched(int cop) { var z = World.Police[cop]; Look(cop, out var lx, out var ly); double dx = X - z.Px, dy = Y - z.Py; return dx * lx + dy * ly > SeeAngle * Math.Sqrt(dx * dx + dy * dy); }
        /// <summary>True when that policeman can see the player: near enough, in front of him, and not behind a building or a big vehicle.</summary>
        public bool Sees(int cop)
        {
            var z = World.Police[cop]; double dx = X - z.Px, dy = Y - z.Py, d2 = dx * dx + dy * dy; if (d2 > SeeRange * SeeRange) return false;
            if (d2 > 4) { Look(cop, out var lx, out var ly); if (dx * lx + dy * ly < SeeAngle * Math.Sqrt(d2)) return false; }
            foreach (var c in Active)
            {   // where the line of sight crosses the long middle of a bus or truck
                var k = TrafficKind.All[c.Kind]; if (k.HalfL < 3) continue; double ex = c.X - z.Px, ey = c.Y - z.Py, cross = dx * c.Hy - dy * c.Hx; if (Math.Abs(cross) < 1e-6) continue;
                double t = (ex * c.Hy - ey * c.Hx) / cross, s = (ex * dy - ey * dx) / cross; if (t > 0.02 && t < 0.98 && Math.Abs(s) < k.HalfL) return false;
            }
            return World.Clear(z.Px, z.Py, X, Y);
        }

        /// <summary>An offence only counts when a policeman sees it. Then he stops you. If nobody looks, you get away with it.</summary>
        void Police()
        {
            double f = Speed; if (Held <= 0) Cop = -1; Doing = f > 3 ? World.RoadRule(X, Y, Hx, Hy) : Offence.None; if (HitCar) Doing = Offence.Crash;
            bool fast = f > SpeedLimit + 0.8, seen = false;
            for (int i = 0; i < stopped.Length; i++)
            {
                var z = World.Police[i]; double dx = X - z.Px, dy = Y - z.Py, d2 = dx * dx + dy * dy;
                if (d2 > 60 * 60) { if (sins[i] > Hz / 2 && !stopped[i]) Emit(EventKind.Unseen, X, Y, 1); sins[i] = 0; stopped[i] = false; continue; }
                if (stopped[i] || Held > 0) continue; var what = Doing != Offence.None ? Doing : fast && d2 < SpeedRange * SpeedRange ? Offence.Speeding : Offence.None;
                if (what == Offence.None || d2 > SeeRange * SeeRange) continue; if (what != Offence.Speeding) sins[i]++; if (!Sees(i)) continue; seen = true;
                if (what != Offence.Crash && ++seenTicks < Hz / 5) continue; // a glimpse is not enough
                stopped[i] = true; Held = StopSeconds; Cop = i; Caught = what; seenTicks = 0; Emit(EventKind.Busted, X, Y, 1);
            }
            if (!seen) seenTicks = 0;
        }

        void Rescue(Input input)
        {
            if (StripUnder >= 0 && World.RoadGap(X, Y, out _) < -1 && Tick % 60 == 0 && Speed > 6)
            { safeX = nextX; safeY = nextY; safeHx = nextHx; safeHy = nextHy; nextX = X; nextY = Y; nextHx = Hx; nextHy = Hy; }
            double v2 = Vx * Vx + Vy * Vy; stuckTicks = v2 < 4 && (input & Input.Gas) != 0 && (input & Input.Brake) == 0 && Held <= 0 ? stuckTicks + 1 : 0;
            if (stuckTicks < 2 * Hz) return;
            X = nextX = safeX; Y = nextY = safeY; Hx = nextHx = safeHx; Hy = nextHy = safeHy; Vx = Vy = 0; Roll = rollV = Pitch = pitchV = Z = vz = lastF = 0; Drifting = false; Stun = 0.3; stuckTicks = 0; Emit(EventKind.Rescue, X, Y, 1);
        }
    }

    /// <summary>The player's inputs for a whole race, packed small enough to send with a score.</summary>
    public class Replay
    {
        readonly List<byte> data = new List<byte>(); Input last; int run;
        public void Add(Input i) { if (run > 0 && i != last) Flush(); last = i; run++; }
        void Flush() { uint v = (uint)run << 4 | (uint)last; while (v > 127) { data.Add((byte)(v | 128)); v >>= 7; } data.Add((byte)v); run = 0; }
        public byte[] ToBytes() { if (run > 0) Flush(); return data.ToArray(); }

        public static List<KeyValuePair<Input, int>> Decode(byte[] b)
        {
            var o = new List<KeyValuePair<Input, int>>(); long total = 0;
            for (int i = 0; i < b.Length;)
            {
                uint v = 0; int sh = 0; byte c;
                do { if (i >= b.Length || sh > 28) return null; c = b[i++]; v |= (uint)(c & 127) << sh; sh += 7; } while (c > 127);
                total += v >> 4; if (v >> 4 == 0 || total > Race.MaxTicks) return null; o.Add(new KeyValuePair<Input, int>((Input)(v & 15), (int)(v >> 4)));
            }
            return o;
        }

        /// <summary>Drives the whole race again. Returns the finishing tick, or -1 if it never finishes.</summary>
        public static int Verify(World w, int route, int vehicle, byte[] bytes)
        {
            var runs = Decode(bytes); if (runs == null) return -1; var r = new Race(w, route, vehicle);
            foreach (var k in runs) for (int i = 0; i < k.Value; i++) { r.Step(k.Key); if (r.Finished) return r.Tick; }
            return -1;
        }
    }

    /// <summary>Plays back a recorded race one tick at a time (the ghost you race against).</summary>
    public class Ghost
    {
        public readonly Race Race; readonly List<KeyValuePair<Input, int>> runs; int k, n;
        public Ghost(World w, int route, int vehicle, byte[] bytes) { Race = new Race(w, route, vehicle); runs = Replay.Decode(bytes) ?? new List<KeyValuePair<Input, int>>(); }
        public void Step() { if (k >= runs.Count || Race.Finished) return; Race.Step(runs[k].Key); if (++n >= runs[k].Value) { k++; n = 0; } }
    }

    /// <summary>How far along the suggested route a position is. Used for guidance only, never for scoring.</summary>
    public class RouteTracker
    {
        readonly Polyline l; int seg = 1; public double S, Off;
        public RouteTracker(Way w) { l = w.Line; }
        public void Update(double x, double y)
        {
            Scan(x, y, Math.Max(1, seg - 6), Math.Min(l.X.Length - 1, seg + 14)); if (Off > 45) Scan(x, y, 1, l.X.Length - 1);
        }
        void Scan(double x, double y, int a, int b)
        {
            double best = 1e18;
            for (int k = a; k <= b; k++)
            {
                double ax = l.X[k - 1], ay = l.Y[k - 1], dx = l.X[k] - ax, dy = l.Y[k] - ay, q = Math.Max(1e-9, dx * dx + dy * dy), t = Math.Max(0, Math.Min(1, ((x - ax) * dx + (y - ay) * dy) / q));
                double ex = x - ax - t * dx, ey = y - ay - t * dy, d = ex * ex + ey * ey; if (d < best) { best = d; seg = k; S = l.S[k - 1] + t * (l.S[k] - l.S[k - 1]); }
            }
            Off = Math.Sqrt(best);
        }
        public double Remaining => l.Length - S;
        public double Length => l.Length;
    }

    /// <summary>A simple driver, for the menu background and for balancing the vehicles.</summary>
    public class Bot
    {
        readonly Race r; readonly RouteTracker t; double lane; bool blocked;
        public double Care = 1;
        readonly Polyline line;
        public Bot(Race race, int way = 0) { r = race; t = new RouteTracker(race.Route.Ways[way]); line = race.Route.Ways[way].Line; }
        public Input Next()
        {
            t.Update(r.X, r.Y); var l = line; double f = Math.Max(r.Speed, 4), x, y, tx, ty;
            if (r.Tick % 5 == 0 && !r.V.Slips)
            {
                double best = -1e9; int pick = 0;
                for (int k = -1; k <= 1; k++)
                {
                    double o = k * 1.9, free = 60;
                    foreach (var c in r.Active)
                    {
                        double dx = c.X - r.X, dy = c.Y - r.Y, fw = dx * r.Hx + dy * r.Hy; if (fw < -3 || fw > 60) continue;
                        l.Sample(Math.Min(l.Length, t.S + fw), out x, out y, out tx, out ty); double side = -(c.X - x) * ty + (c.Y - y) * tx; if (Math.Abs(side - o) < TrafficKind.All[c.Kind].HalfW + r.V.Radius + 0.5) free = Math.Min(free, fw);
                    }
                    double score = free - Math.Abs(o - lane) * 2; if (score > best) { best = score; pick = k; }
                }
                lane = pick * 1.9; blocked = best + Math.Abs(pick * 1.9 - lane) * 2 < f * 0.75 && f > 12;
            }
            l.Sample(Math.Min(l.Length, t.S + 5 + f * 0.42), out x, out y, out tx, out ty); x -= ty * lane; y += tx * lane;
            double ax = x - r.X, ay = y - r.Y, d = Math.Sqrt(ax * ax + ay * ay) + 1e-9, cross = (r.Hx * ay - r.Hy * ax) / d, dot = (r.Hx * ax + r.Hy * ay) / d; if (dot < 0) cross = cross < 0 ? -1 : 1;
            Input i = Input.None; double dead = 0.03 + 0.02 * Math.Abs(r.Steer);
            if (cross > dead) i = Input.Right; else if (cross < -dead) i = Input.Left;
            double hx0, hy0; l.Sample(t.S, out _, out _, out hx0, out hy0);
            for (double q = 8; q < 14 + f * f / (1.7 * r.V.Brake); q += 6)
            {   // slow down in time for the sharpest bend in stopping range
                double ux, uy, wx, wy; l.Sample(Math.Min(l.Length, t.S + q), out _, out _, out ux, out uy); l.Sample(Math.Min(l.Length, t.S + q + 14), out _, out _, out wx, out wy);
                double bend = Math.Abs(ux * wy - uy * wx); if (ux * wx + uy * wy < 0) bend = 1; if (bend < 0.12) continue;
                double safe = Math.Sqrt(r.V.Corner * 14 / bend) * 0.95 * Care, can = Math.Sqrt(safe * safe + 1.7 * r.V.Brake * Math.Max(0, q - 8)); if (f > can) { i |= Input.Brake; break; }
            }
            if (blocked) i |= Input.Brake;
            foreach (var z in r.World.Police)
            {
                double a = (z.X - r.X) * z.Tx + (z.Y - r.Y) * z.Ty - Race.SpeedRange, c = Math.Abs(-(z.X - r.X) * z.Ty + (z.Y - r.Y) * z.Tx);
                if (c < 20 && a > -2 * Race.SpeedRange - 2 && a < 60 && r.Hx * z.Tx + r.Hy * z.Ty > 0 && f > Math.Sqrt(Race.SpeedLimit * Race.SpeedLimit + 1.6 * r.V.Brake * Math.Max(0, a - 2))) i |= Input.Brake;
            }
            return (i & Input.Brake) != 0 ? i : i | Input.Gas;
        }
    }
}
