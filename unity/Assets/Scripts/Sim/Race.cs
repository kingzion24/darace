using System;
using System.Collections.Generic;

namespace Darace.Sim
{
    /// <summary>All the numbers that make each vehicle feel different. Tune them here, then raise Race.Version.</summary>
    public class VehicleSpec
    {
        public string Id, Name, Blurb;
        /// <summary>Mass in tonnes, with driver and passengers. Top is the speed on a flat road with no wind shelter. Corner and Brake are the most the tyres can give, in m/s2.</summary>
        public double Mass, Top, Brake, Corner, TurnRadius, SteerRate, Radius, Reach, Half, HoleLoss;
        /// <summary>Engine: Pull is the push in first gear (m/s2), Gears the speed at which each gear runs out, Shift how long a change takes, Drag the wind.</summary>
        public double Pull, Shift, Drag; public double[] Gears;
        /// <summary>High is how far the weight sits up, against the length between the wheels: more means more dive and lighter back wheels when braking. Peak is the slip angle (radians) at which the tyres hold best.</summary>
        public double High, Peak;
        /// <summary>How fast the weight moves over in a corner (RollK), how soon it stops rocking (RollC), and how much grip is missing until it has settled (Sway).</summary>
        public double RollK, RollC, Sway;
        /// <summary>Suspension: stiffness, damping, how hard bumps throw it up, and how much grip it loses while it is up.</summary>
        public double Spring, Damp, Kick, Hop;
        /// <summary>In a drift: how much the back tyres still hold.</summary>
        public double DriftGrip;
        public bool Tips;           // bajaji: three wheels, so it can lift one and fall over
        /// <summary>The fastest a crash can spin it, in radians a second. The bodaboda rider catches the bike, so he still faces the road and can ride on.</summary>
        public double Whirl = 5;
        public bool Slips;          // bajaji: traffic moves over for it, and squeezing past gives a boost
        public static readonly VehicleSpec[] All =
        {
            new VehicleSpec { Id = "daladala", Name = "Daladala", Blurb = "Heavy and fastest flat out. Brake early for corners.",
                Mass = 5, Top = 38, Brake = 12, Corner = 13, TurnRadius = 7.5, SteerRate = 4, Radius = 1.1, Reach = 2.0, Half = 3.1, HoleLoss = 0.1,
                Pull = 9, Shift = 0.3, Drag = 0.0011, Gears = new[] { 9, 15, 22, 30, 39.0 }, High = 0.27, Peak = 0.13,
                RollK = 26, RollC = 5, Sway = 0.2, Spring = 75, Damp = 5.5, Kick = 0.5, Hop = 1.6, DriftGrip = 0.62 },
            new VehicleSpec { Id = "boda", Name = "Bodaboda", Blurb = "Quick off the line and sharp in turns. Light, so a crash takes most of your speed.",
                Mass = 0.3, Top = 32, Brake = 13, Corner = 16, TurnRadius = 3.5, SteerRate = 8, Radius = 0.5, Reach = 0.7, Half = 1.3, HoleLoss = 0.2,
                Pull = 12, Shift = 0.14, Drag = 0.0026, Gears = new[] { 9, 14, 20, 26, 33.0 }, High = 0.42, Peak = 0.1,
                RollK = 200, RollC = 24, Sway = 0.1, Spring = 230, Damp = 15, Kick = 1.1, Hop = 3, DriftGrip = 0.7, Whirl = 1.2 },
            new VehicleSpec { Id = "bajaji", Name = "Bajaji", Blurb = "Slowest engine, but traffic makes room for it. Turn too hard and it falls over.",
                Mass = 0.6, Top = 28, Brake = 11, Corner = 13, TurnRadius = 4, SteerRate = 7, Radius = 0.65, Reach = 0.8, Half = 1.5, HoleLoss = 0.16, Slips = true,
                Pull = 10, Shift = 0.2, Drag = 0.0031, Gears = new[] { 8, 14, 21, 29.0 }, High = 0.35, Peak = 0.12,
                RollK = 85, RollC = 8, Sway = 0.15, Spring = 150, Damp = 9, Kick = 0.9, Hop = 2.4, DriftGrip = 0.66, Tips = true },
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
            new TrafficKind { Sprite = "traffic_daladala", HalfL = 3.1, HalfW = 1.15, Mass = 5, Weight = 12 },
            new TrafficKind { Sprite = "traffic_bajaji", HalfL = 1.5, HalfW = 0.75, Mass = 0.6, Weight = 12 },
            new TrafficKind { Sprite = "traffic_boda", HalfL = 1.3, HalfW = 0.5, Mass = 0.3, Weight = 8 },
            new TrafficKind { Sprite = "traffic_truck", HalfL = 4.2, HalfW = 1.2, Mass = 9, Weight = 6 },
            new TrafficKind { Sprite = "traffic_brt", HalfL = 6, HalfW = 1.22, Mass = 12, Weight = 0 },
        };
        public const int Brt = 9;
    }

    public class TrafficCar
    {
        public int Kind, Dir, Strip, Row; public double Speed, Now = 10, Lane, Side, SideV, Push, Stun, Far, Spin; public bool Passed; public uint Luck;
        public double S, X, Y, Hx, Hy, Level;      // where it is this tick, and how high the road there runs above the ground
        public int ActiveTick = -9, Next; public double Waited, OffX, OffY, LastX, LastY, SeenX, SeenY;
    }

    [Flags] public enum Input : byte { None = 0, Left = 1, Right = 2, Brake = 4, Gas = 8 }
    public enum EventKind { Crash, Scrape, Slip, Rescue, Finish, Pothole, Busted, Unseen, Bump, Drift, Fall, Rise }
    /// <summary>What traffic police stop you for, if they see it.</summary>
    public enum Offence { None, Speeding, WrongWay, BusLane, Crash }
    public struct RaceEvent { public EventKind Kind; public double X, Y, Power; }

    /// <summary>One race. Same route, vehicle and inputs always give the same result.</summary>
    public class Race
    {
        /// <summary>Raise this when physics, traffic or the map change: old times stop being comparable.</summary>
        public const int Version = 20;
        public const int Hz = 60, MaxTicks = Hz * 60 * 15;
        /// <summary>Traffic police: how far they see you, how close they judge your speed, and how long a stop takes.</summary>
        public const double BackSpeed = 5, SpeedLimit = 50 / 3.6, SeeRange = 36, SeeAngle = 0.55, SpeedRange = 28, StopSeconds = 3;
        const double Dt = 1.0 / Hz, Range = 250, FinishRadius = 15;

        public readonly World World; public readonly Route Route; public readonly VehicleSpec V;
        public double X, Y, Hx, Hy, Vx, Vy, Steer, Boost, Stun, Held; public int Tick; public bool Finished, Sliding;
        /// <summary>How high the road here runs above the ground (on a flyover), and how steep it climbs the way the vehicle points: 0.05 is five metres up in a hundred.</summary>
        public double Level, Grade; double safeLevel, nextLevel;
        /// <summary>Weight: Roll is 1 when it has gone fully over to the left (a hard right turn), Pitch is -1 under full braking. Z is how far the body is above its rest, in metres.</summary>
        public double Roll, Pitch, Z; double rollV, pitchV, vz, lastF, pulled, tipV, shiftT, gap, shaken; int lastHump = -1;
        /// <summary>Drifting starts with a tap on the brake in a hard turn. DriftTime is how long this one has lasted.</summary>
        public bool Drifting; public double DriftTime;
        /// <summary>Turning speed of the vehicle itself, in radians a second, to the right. The tyres decide it, not the steering.</summary>
        public double Turn;
        /// <summary>Which gear, how fast the engine turns (1 is the most), and how much a bus or truck in front keeps the wind off you (0 to 1).</summary>
        public int Gear; public double Rpm = 0.3, Draft;
        /// <summary>How far it has tipped over: 0 on its wheels, 1 (left) or -1 (right) on its side. Down counts the seconds until it stands again. Dusty: a wheel runs on the sand at the edge.</summary>
        public double Tip, Down; public bool Dusty; public bool Tipping => Tip != 0 && Down <= 0;
        double driftSide, upHx, upHy; int backTicks; bool kerbed; double rough, triedX, triedY; int tried; uint uneven = 5;
        /// <summary>Beside the road: 0 on the tarmac, 1 on the paving, 2 on grass or earth.</summary>
        public int Ground;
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

        /// <summary>How much of its grip a tyre gives at a slip angle, where 1 is the best angle: it bites, peaks, and then lets go a little.</summary>
        static double Bite(double s) { double c = 2 * s / (1 + s * s); return s > 1 ? Math.Max(0.8, c) : s < -1 ? Math.Min(-0.8, c) : c; }

        /// <summary>The vehicle on its tyres. Front and back wheels each have the grip their share of the weight gives them, and use it up between turning, braking and pulling away.</summary>
        void Drive(Input input)
        {
            double high = Level; gap = World.Under(X, Y, ref Level, out StripUnder); if (Tick > 1) { double most = (0.4 + 0.12 * Math.Sqrt(Vx * Vx + Vy * Vy)) * Dt; Level = Math.Max(high - most, Math.Min(high + most, Level)); } // where two ramps part there is a small step: the wheels take it as a slope
            if (gap > 0 && Level < World.Reach) Level *= Math.Max(0, 1 - gap); Climb(); Dusty = gap + V.Radius > -0.45; Ground = gap <= 0 || Level >= Low ? 0 : gap < 1.9 && StripUnder >= 0 && World.Strips[StripUnder].Class != "service" ? 1 : 2;
            double f = Speed, lat = Vy * Hx - Vx * Hy; Boost = Math.Max(0, Boost - Dt); Stun = Math.Max(0, Stun - Dt); if (Down > 0) { Lie(f, lat); return; }
            double want = ((input & Input.Right) != 0 ? 1 : 0) - ((input & Input.Left) != 0 ? 1 : 0), step = V.SteerRate * Dt; Steer += Math.Max(-step, Math.Min(step, want - Steer));
            bool brake = (input & Input.Brake) != 0, gas = (input & Input.Gas) != 0 && !brake, back = brake && Held <= 0; if (Held > 0) { Held = Math.Max(0, Held - (f < 1 ? Dt : 0)); brake = true; }
            double fast = Math.Max(4, Math.Abs(f)), wheels = 2 * V.Reach; // distance between front and back wheels

            // a tap on the brake in a hard turn makes the back step out; holding the turn keeps it out, straightening up brings it back
            if (!Drifting) { if (brake && Held <= 0 && f > 10 && Math.Abs(Steer) > 0.5) { Drifting = true; DriftTime = 0; driftSide = Steer > 0 ? 1 : -1; Emit(EventKind.Drift, X, Y, Math.Min(1, f / 30)); } }
            else { DriftTime += Dt; if (f < 7 || Held > 0 || Steer * driftSide < 0.15) Drifting = false; }

            // engine and gearbox
            var gears = V.Gears; shiftT = Math.Max(0, shiftT - Dt); Rpm = Math.Max(0.3, Math.Min(1.05, f / gears[Gear]));
            if (shiftT <= 0) { if (f > gears[Gear] * 0.96 && Gear < gears.Length - 1 && gas) { Gear++; shiftT = V.Shift; } else if (Gear > 0 && f < gears[Gear - 1] * 0.75) Gear--; }
            double ratio = gears[0] / gears[Gear], pull = 0, drag = V.Drag * (1 - 0.6 * Draft) * f * Math.Abs(f) + (f > 0.1 ? 0.15 + (Ground == 2 ? 0.5 + 0.03 * f : Ground == 1 ? 0.3 : 0) : 0); // grass and earth hold the wheels back a little
            if (gas && Stun <= 0 && shiftT <= 0) pull = f < 0 ? V.Pull : Rpm >= 1.05 ? 0 : V.Pull * ratio * (1 - 1.1 * (Rpm - 0.65) * (Rpm - 0.65)); if (gas && Boost > 0) pull += 2.5;
            if (!gas && !brake && f > 0) drag += 0.9 + 3 * ratio * Rpm; // foot off the gas: the engine holds it back
            backTicks = back && f < 0.5 ? backTicks + 1 : 0; bool reverse = backTicks > Hz / 5; if (reverse) { brake = false; pull = f > -BackSpeed ? -5 : 0; drag = 0; }

            // where the weight is: forward under braking, off the road over a bump, and less grip until it has gone over in a corner
            double load = (1 - Math.Min(0.75, V.Hop * Math.Max(0, Z))) * (Ground == 2 ? 0.74 : Dusty ? 0.82 : 1) * (1 - V.Sway * Math.Min(1, Math.Abs(Steer - Roll))), front = Math.Max(0.12, Math.Min(0.88, 0.5 - V.High * Pitch));
            double turnF = Math.Max(0.4, Math.Min(0.6, 0.5 - V.High * 0.4 * Pitch)), gripF = V.Corner * load * turnF, gripR = V.Corner * load * (1 - turnF) * 1.25, brakeF = 0, brakeR = 0;
            if (brake) { brakeF = Math.Min(0.95 * gripF, V.Brake * front); brakeR = Math.Min(0.95 * gripR, V.Brake * (1 - front)); }
            pull = Math.Max(-0.95 * gripR, Math.Min(0.95 * gripR, pull));
            double sideF = Math.Sqrt(gripF * gripF - brakeF * brakeF), sideR = Math.Sqrt(gripR * gripR - Math.Max(brakeR * brakeR, pull * pull)) * (Drifting ? V.DriftGrip : 1);

            // the driver turns the wheels as far as the tyres can use at this speed, and steers against a slide
            double use = V.Tips ? 0.74 + 0.26 * Math.Max(0, Math.Min(1, (f - 13) / 7)) : 1, lockTo = Math.Min(wheels / V.TurnRadius, wheels * V.Corner * use / (fast * fast) + V.Peak * use * 0.55);
            double slipR = (lat - V.Reach * Turn) / fast, over = f > 4 ? Math.Max(0, Math.Abs(slipR) - V.Peak * 0.7) * (slipR > 0 ? 1 : -1) : 0, wheel = Math.Max(-0.6, Math.Min(0.6, Steer * lockTo + over * 1.1));
            double w2 = wheel * wheel, sn = wheel * (1 - w2 / 6 + w2 * w2 / 120), cs = 1 - w2 / 2 + w2 * w2 / 24, side = 0; Sliding = f > 4 && (Drifting || Math.Abs(slipR) > V.Peak * 1.5);
            const int Parts = 2; const double H = Dt / Parts; double spin = 1 / (V.Reach * V.Reach * 1.15), was = f;
            for (int n = 0; n < Parts; n++)
            {
                double slipF = ((lat + V.Reach * Turn) * cs - f * sn) / fast; slipR = (lat - V.Reach * Turn) / fast;
                double fy = -sideF * Bite(slipF / V.Peak), ry = -sideR * Bite(slipR / V.Peak); side = fy * cs + ry;
                double along = pull - drag - fy * sn - 9.8 * Grade, stop = brakeF * cs + brakeR, df = along + Turn * lat, dl = side - Turn * f, dw = (fy * cs - ry) * V.Reach * spin;
                f += df * H; if (stop > 0) f = f > 0 ? Math.Max(0, f - stop * H) : Math.Min(0, f + stop * H); lat += dl * H; Turn += dw * H;
            }
            if (shaken > 0) shaken -= Dt;
            else if (f > 3)
            {   // the driver catches a slide before it becomes a spin; just after a crash nobody can
                double far = Math.Abs(lat) / fast, most = V.Corner / fast * (Drifting ? Math.Max(0.3, 1.5 - Math.Max(0, far - 0.3) * 3) : 1.1 - Math.Min(0.6, far)), more = Math.Abs(Turn) - most;
                if (more > 0) Turn -= (Turn > 0 ? more : -more) * 12 * Dt;
            }
            if (Math.Abs(f) < 0.6 && !gas && !reverse) { lat *= 0.7; Turn *= 0.7; if (f < 0 || Math.Abs(f) < 0.02) f *= 0.5; }
            if (f < 0 && !reverse && !gas) f = Math.Min(0, f + 4 * Dt);
            pulled = side / V.Corner; Weight(f); Tilt(f); Rotate(Turn * Dt); Vx = Hx * f - Hy * lat; Vy = Hy * f + Hx * lat;
        }
        /// <summary>Hills: the weight pulls you back on the way up and pushes you on the way down. Over the top the body rises and the tyres hold less; in a dip it sinks.</summary>
        void Climb()
        {
            const double reach = 7; double was = Grade, x = Hx * reach, y = Hy * reach, up = World.Ground(X + x, Y + y) - World.Ground(X - x, Y - y); if (StripUnder >= 0 && World.Strips[StripUnder].Up != null) up += World.LiftOn(StripUnder, X + x * 0.5, Y + y * 0.5, Level) * 2 - World.LiftOn(StripUnder, X - x * 0.5, Y - y * 0.5, Level) * 2;
            Grade = Math.Max(-0.2, Math.Min(0.2, up / (2 * reach))); if (Tick > 1) vz -= Math.Max(-0.12, Math.Min(0.12, (Grade - was) * Speed)) * 0.5;
        }
        void Rotate(double a)
        {
            double a2 = a * a, sn = a * (1 - a2 / 6 + a2 * a2 / 120), cs = 1 - a2 / 2 + a2 * a2 / 24, hx = Hx * cs - Hy * sn, hy = Hx * sn + Hy * cs, n = Math.Sqrt(hx * hx + hy * hy); Hx = hx / n; Hy = hy / n;
        }
        /// <summary>Three wheels: when the weight goes too far over, the inner one lifts. Let go of the turn in time and it comes down again. Too late, and it is on its side.</summary>
        void Tilt(double f)
        {
            if (!V.Tips) return; double way = Tip != 0 ? (Tip > 0 ? 1 : -1) : Roll > 0 ? 1 : -1, t = Tip * way; tipV += (Roll * way * 9.5 - 8.8 * (1 - t)) * Dt; t += tipV * Dt; if (t <= 0) { t = 0; tipV = 0; }
            Tip = t * way; if (t >= 1) Fall(way);
        }
        void Fall(double way) { if (Down > 0) return; Down = 2.2; Tip = way; tipV = 0; upHx = Hx; upHy = Hy; Drifting = false; Boost = 0; Emit(EventKind.Fall, X, Y, 1); }
        /// <summary>On its side: it scrapes along until it stops, then people help it up.</summary>
        void Lie(double f, double lat)
        {
            double v = Math.Sqrt(f * f + lat * lat), left = Math.Max(0, v - 6.5 * Dt); if (v > 1e-6) { Vx *= left / v; Vy *= left / v; } Turn *= 1 - 1.5 * Dt; Rotate(Turn * Dt); Steer = 0; Gear = 0; Rpm = 0.3; pulled = 0; Weight(f); Sliding = left > 1;
            if (left < 1 && Down < 1.8 && StripUnder >= 0)
            {   // before it stands they swing it round along the street, the way it was going, so it can drive straight on
                World.Along(StripUnder, X, Y, out double tx, out double ty); double same = tx * upHx + ty * upHy; if (same < 0) { tx = -tx; ty = -ty; } double off = Hx * ty - Hy * tx, a = Hx * tx + Hy * ty < 0 ? (off < 0 ? -1 : 1) : off; Rotate(Math.Max(-2.6, Math.Min(2.6, a * 8)) * Dt);
            }
            if (left < 1) { Vx = Vy = Turn = 0; Down -= Dt; if (Down <= 0) { Down = Tip = tipV = Roll = rollV = 0; Emit(EventKind.Rise, X, Y, 1); } }
        }

        /// <summary>The body leans out of corners and dips under braking, on springs, so it arrives late and rocks a little.</summary>
        void Weight(double f)
        {
            double push = Math.Max(-1, Math.Min(1, (f - lastF) / Dt / V.Brake)); lastF = f;
            rollV += ((pulled - Roll) * V.RollK - rollV * V.RollC) * Dt; Roll += rollV * Dt; pitchV += ((push - Pitch) * V.RollK * 1.3 - pitchV * V.RollC * 1.3) * Dt; Pitch += pitchV * Dt;
        }
        void Suspension()
        {
            double f = Speed; int over = -1; rough += Math.Abs(f) * Dt; if (Ground > 0 && rough > (Ground == 1 ? 3.5 : 2)) { rough = 0; vz += (Rnd(ref uneven) - 0.35) * Math.Min(1, Math.Abs(f) / 15) * (Ground == 1 ? 0.7 : 1.5) * V.Kick; } // uneven ground
            if (Level < 0.5) foreach (int i in World.HumpsNear(X, Y))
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
                if (near) { var road = World.Strips[c.Strip]; if (road.Up != null || c.Level != 0) { double lift = road.LiftAt(c.S); c.Level = c.ActiveTick < Tick - 1 || Math.Abs(lift - c.Level) < 0.1 ? lift : c.Level + (lift - c.Level) * 0.15; } l.Sample(c.S, out c.X, out c.Y, out tx, out ty); tx *= c.Dir; ty *= c.Dir; c.X -= ty * c.Lane; c.Y += tx * c.Lane; dx = c.X - X; dy = c.Y - Y; far = dx * dx + dy * dy; near = far < Range * Range; }
                if (!near) { c.S += c.Dir * c.Speed * Dt; c.Passed = false; continue; }
                double rx = c.X, ry = c.Y; if (c.ActiveTick < Tick - 1) { c.Hx = tx; c.Hy = ty; c.OffX = c.OffY = 0; }
                else
                {   // a corner or a new street is taken smoothly: what is left of the jump shrinks away
                    double jx = c.LastX - rx, jy = c.LastY - ry; if (jx * jx + jy * jy > 0.36) { c.OffX = c.SeenX - rx; c.OffY = c.SeenY - ry; c.Side = 0; } double turn = Math.Min(1, 4.5 * Dt), hx = c.Hx + (tx - c.Hx) * turn, hy = c.Hy + (ty - c.Hy) * turn; if (c.Hx * tx + c.Hy * ty < -0.7) { hx -= c.Hy * 0.08; hy += c.Hx * 0.08; }
                    double n = Math.Sqrt(hx * hx + hy * hy); if (c.Stun > 0) { hx = c.Hx - c.Hy * c.Spin * Dt; hy = c.Hy + c.Hx * c.Spin * Dt; c.Spin *= 1 - 1.8 * Dt; n = Math.Sqrt(hx * hx + hy * hy); } c.Hx = hx / n; c.Hy = hy / n; c.OffX *= 1 - 2.2 * Dt; c.OffY *= 1 - 2.2 * Dt;
                }
                c.LastX = rx; c.LastY = ry; c.X = rx + c.OffX - ty * c.Side; c.Y = ry + c.OffY + tx * c.Side; c.SeenX = c.X; c.SeenY = c.Y; c.Far = far; c.ActiveTick = Tick; Active.Add(c);
            }
            Draft = 0;
            foreach (var c in Active)
            {
                double go = c.Speed; if (c.Far < 130 * 130 && !Apart(c.Level, Level))
                {
                    double dx = c.X - X, dy = c.Y - Y, ahead = -(dx * c.Hx + dy * c.Hy), across = -(dx * -c.Hy + dy * c.Hx), fwd = dx * Hx + dy * Hy; var kind = TrafficKind.All[c.Kind]; // player seen from the car; car seen from the player
                    bool wait = c.Stun > 0 || (ahead > 0 && ahead < kind.HalfL + V.Half + 3 && Math.Abs(across) < kind.HalfW + 0.8 && Speed < c.Speed);
                    bool held = wait; if (!wait && c.Waited < 4) foreach (var o in Active)
                    {   // keep a gap to whoever is in front, also where streets come together
                        double ex = o.X - c.X, ey = o.Y - c.Y; if (o == c || ex > 14 || ex < -14 || ey > 14 || ey < -14 || Apart(o.Level, c.Level)) continue; double f = ex * c.Hx + ey * c.Hy, side = -ex * c.Hy + ey * c.Hx; var k = TrafficKind.All[o.Kind];
                        if (f > 0.5 && f < kind.HalfL + k.HalfL + 2.5 && Math.Abs(side) < 1.3 && o.Hx * c.Hx + o.Hy * c.Hy > 0.3) { wait = true; break; }
                    }
                    c.Waited = c.Waited >= 4 ? (c.Waited > 6 ? 0 : c.Waited + Dt) : wait && !held ? c.Waited + Dt : Math.Max(0, c.Waited - Dt); if (wait) go = 0; double home = 0; // nobody waits for ever: after four seconds they squeeze through
                    if (fwd > 2 && fwd < 18 && c.Hx * Hx + c.Hy * Hy > 0.8 && Math.Abs(dx * -Hy + dy * Hx) < 1.6) Draft = Math.Max(Draft, Math.Min(1, (kind.HalfW - 0.5) * 1.5) * Math.Min(1, (18 - fwd) / 8)); // out of the wind
                    if (V.Slips && fwd > -4 && fwd < 30 && Math.Abs(across) < 2.6 && c.Kind != TrafficKind.Brt) home = across > 0 ? -1.5 : 1.5;
                    c.Side += Math.Max(-3 * Dt, Math.Min(3 * Dt, (c.Stun > 0 ? c.Side : home) - c.Side));
                }
                else c.Side += Math.Max(-3 * Dt, Math.Min(3 * Dt, -c.Side));
                c.Now += Math.Max(-14 * Dt, Math.Min(6 * Dt, go - c.Now)); if (c.Stun > 0) c.Now = 0;
                c.S += c.Dir * (c.Now + c.Push) * Dt; c.Push *= 1 - 2.5 * Dt; c.Stun = Math.Max(0, c.Stun - Dt); c.Side += c.SideV * Dt; c.SideV *= 1 - 4 * Dt;
            }
        }

        bool HitCar;
        /// <summary>One is on the flyover and the other under it.</summary>
        public static bool Apart(double a, double b) => a - b > 2.5 || b - a > 2.5;
        void HitTraffic()
        {
            HitCar = false;
            foreach (var c in Active)
            {
                double dx = X - c.X, dy = Y - c.Y; var k = TrafficKind.All[c.Kind]; double reach = k.HalfL + V.Half + 3; if (dx * dx + dy * dy > reach * reach || Apart(c.Level, Level)) continue;
                if (V.Slips)
                {   // a clean squeeze past any car gives a push
                    double al = dx * c.Hx + dy * c.Hy, ac = Math.Abs(-dx * c.Hy + dy * c.Hx);
                    if (!c.Passed && c.Stun <= 0 && ac < k.HalfW + 2.6 && Math.Abs(al) < k.HalfL && Speed > 12) { c.Passed = true; Boost = 0.7; Emit(EventKind.Slip, c.X, c.Y, 1); }
                }
                for (int e = -1; e <= 1; e += 2)
                {
                    double px = X + Hx * V.Reach * e, py = Y + Hy * V.Reach * e; double nx, ny, pen;
                    if (!CircleBox(px - c.X, py - c.Y, V.Radius, c.Hx, c.Hy, k.HalfL, k.HalfW, out nx, out ny, out pen)) continue;
                    double share = k.Mass / (k.Mass + V.Mass), across = -nx * c.Hy + ny * c.Hx; X += nx * pen * share; Y += ny * pen * share; c.Side -= across * pen * (1 - share);
                    // two bodies meet at one point: the lighter one is thrown, and whoever is hit off centre spins
                    double qx = px - nx * V.Radius, qy = py - ny * V.Radius, ax = qx - X, ay = qy - Y, bx = qx - c.X, by = qy - c.Y, go = c.Now + c.Push, ux = c.Hx * go - c.Hy * c.SideV - by * c.Spin, uy = c.Hy * go + c.Hx * c.SideV + bx * c.Spin;
                    double wx = Vx - ay * Turn - ux, wy = Vy + ax * Turn - uy, vn = wx * nx + wy * ny; if (vn >= 0) continue;
                    double ia = V.Mass * V.Reach * V.Reach * 1.15, ib = k.Mass * (k.HalfL * k.HalfL + k.HalfW * k.HalfW) / 3, an = ax * ny - ay * nx, bn = bx * ny - by * nx;
                    double j = -1.15 * vn / (1 / V.Mass + an * an / ia + 1 / k.Mass + bn * bn / ib), vt = -wx * ny + wy * nx, rub = Math.Max(-0.25 * j, Math.Min(0.25 * j, -vt * 0.3 * Math.Min(V.Mass, k.Mass))), jx = nx * j - ny * rub, jy = ny * j + nx * rub;
                    Vx += jx / V.Mass; Vy += jy / V.Mass; Turn = Math.Max(-V.Whirl, Math.Min(V.Whirl, Turn + (ax * jy - ay * jx) / ia)); double hit = j / V.Mass; if (hit > 3) shaken = Math.Min(0.9, hit * 0.08);
                    if (-vn > 4 && c.Stun <= 0) { c.Push += c.Now; c.Now = 0; }
                    c.Push = Math.Max(-25, Math.Min(25, c.Push - (jx * c.Hx + jy * c.Hy) / k.Mass)); c.SideV = Math.Max(-11, Math.Min(11, c.SideV - (jy * c.Hx - jx * c.Hy) / k.Mass)); 
                    if (V.Tips) { double lean = (jy * Hx - jx * Hy) / V.Mass; if (Math.Abs(lean) > 3) { if (Tip == 0) Tip = lean > 0 ? 0.01 : -0.01; tipV += Math.Abs(lean) * 0.22; } }
                    if (-vn > 4)
                    {
                        HitCar = true; c.Stun = 1.4 + Math.Min(1.2, j / k.Mass * 0.1); c.Spin = Math.Max(-4, Math.Min(4, c.Spin - (bx * jy - by * jx) / ib)); Emit(EventKind.Crash, qx, qy, Math.Min(1, -vn / 25));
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

        /// <summary>Walls, trunks, poles and columns. Beside the road a wall is felt before it is touched: the last metre slows you and turns you along it.</summary>
        void HitBuildings()
        {
            const double Room = 1.2;
            // first trees, poles and stalls, then the walls: between a stall and a house, the house has the last word
            if (Level < Low) for (int e = -1; e <= 1; e++)
            {
                double px = X + Hx * V.Reach * e, py = Y + Hy * V.Reach * e; foreach (int i in World.PostsNear(px, py))
                {
                    var q = World.Posts[i]; double dx = px - q.X, dy = py - q.Y, d = Math.Sqrt(dx * dx + dy * dy), pen = V.Radius + q.R - d; if (pen > 0 && d > 1e-6) Bounce(ref px, ref py, dx / d, dy / d, pen, e);
                }
            }
            for (int e = -1; e <= 1; e++)
            {   // the back, the middle and the front: with the ends alone, the corner of a kiosk could reach in between them
                bool beside = e != 0 && gap > 0 && Level < Low;
                double px = X + Hx * V.Reach * e, py = Y + Hy * V.Reach * e, nx, ny, pen;
                foreach (int i in World.BuildingsNear(px, py))
                {
                    var b = World.Buildings[i]; if (Level > b.H || !CircleBox(px - b.X, py - b.Y, V.Radius + (beside ? Room : 0), b.Ux, b.Uy, b.W, b.D, out nx, out ny, out pen)) continue;
                    if (beside) { Ease(-nx, -ny, Math.Min(1, pen / Room)); pen -= Room; if (pen <= 0) continue; } Bounce(ref px, ref py, nx, ny, pen, e);
                }
            }
        }
        /// <summary>Something solid pushes one end of the vehicle out along (nx, ny).</summary>
        void Bounce(ref double px, ref double py, double nx, double ny, double pen, int e)
        {
            X += nx * pen; Y += ny * pen; px += nx * pen; py += ny * pen; double vn = Vx * nx + Vy * ny; if (vn >= 0) return;
            Vx -= nx * vn * 1.2; Vy -= ny * vn * 1.2; Vx *= 1 - 0.8 * Dt; Vy *= 1 - 0.8 * Dt;
            // turn the nose along the wall so nobody gets stuck head-on
            Turn *= 0.9; double side = Hx * -ny + Hy * nx; double t = (side >= 0 ? 1 : -1) * 2.2 * Dt * e; double hx = Hx - ny * t, hy = Hy + nx * t, n = Math.Sqrt(hx * hx + hy * hy); Hx = hx / n; Hy = hy / n;
            if (-vn > 5) Emit(EventKind.Crash, px - nx * V.Radius, py - ny * V.Radius, Math.Min(1, -vn / 25));
            else if (-vn > 1) Emit(EventKind.Scrape, px, py, 0.2);
        }
        /// <summary>Soft ground that gives way: it takes the speed towards (ox, oy) out bit by bit and brings the nose round. how: 0 to 1.</summary>
        void Ease(double ox, double oy, double how)
        {
            double vn = Vx * ox + Vy * oy; if (vn <= 0) return; double k = Math.Min(1, 14 * how * Dt); Vx -= ox * vn * k; Vy -= oy * vn * k; Vx *= 1 - 0.5 * how * Dt; Vy *= 1 - 0.5 * how * Dt; Along(ox, oy, how * 1.6);
        }
        /// <summary>The nose comes round along an edge the shorter way, or the way you steer when you meet it head on.</summary>
        void Along(double ox, double oy, double rate)
        {
            double outward = Hx * ox + Hy * oy; if (Down > 0 || outward <= 0) return; double way = outward > 0.8 && Steer > 0.3 ? 1 : outward > 0.8 && Steer < -0.3 ? -1 : Hy * ox - Hx * oy >= 0 ? 1 : -1; Rotate(way * Math.Min(1, 0.3 + outward * 2) * rate * Dt);
        }

        /// <summary>Below this height beside the road is open ground; on a ramp or a bridge above it, the edge is solid.</summary>
        const double Low = 0.25;
        /// <summary>You can leave the road over the kerb and drive on the paving, grass and earth. For 5 metres nothing holds you; after that the ground gets softer and turns you back, before you are among the houses.</summary>
        void KeepOnRoad()
        {
            if (Level >= Low) { Parapet(); return; }
            bool off = gap > 0; if (off != kerbed) { kerbed = off; if (Speed > 3 && StripUnder >= 0 && World.Strips[StripUnder].Class != "service") { vz += Math.Min(2.2, 0.6 + Speed * 0.07) * V.Kick; Emit(EventKind.Bump, X, Y, Math.Min(0.8, Speed / 40)); } }
            if (!off) return; double nx, ny, ramp = World.RampGap(X, Y, Level, out nx, out ny) - V.Radius; if (ramp < 0) { double px = X, py = Y; Bounce(ref px, ref py, nx, ny, -ramp, 1); }
            const double Free = 5; double far = World.RoadGap(X, Y, out nx, out ny); if (far > Free) Ease(nx, ny, Math.Min(1, (far - Free) / (World.Verge - Free)));
            bool wet = World.InWater(X + nx * 1.5, Y + ny * 1.5); if (!wet && World.InWater(X + nx * 4, Y + ny * 4)) Ease(nx, ny, 0.7);
            double over = wet ? 0.1 : far - World.Verge; if (over <= 0) return; X -= nx * over; Y -= ny * over; double vn = Vx * nx + Vy * ny; if (vn <= 0) return; Vx -= nx * vn; Vy -= ny * vn; Along(nx, ny, 2.4);
        }
        /// <summary>The solid edge of a flyover: you slide along it instead of stopping dead.</summary>
        void Parapet()
        {
            kerbed = false; double limit = 0.5 - V.Radius; for (int again = 0; again < 3; again++)
            {
                double over = World.RoadGapAt(X, Y, Level, out double nx, out double ny) - limit; if (over <= 0) return;
                X -= nx * over; Y -= ny * over; double vn = Vx * nx + Vy * ny; if (vn <= 0) continue;
                Vx -= nx * vn; Vy -= ny * vn; Vx *= 1 - 0.6 * Dt; Vy *= 1 - 0.6 * Dt; Turn *= 0.85; Along(nx, ny, 2.4);
                if (vn > 3) { vz += Math.Min(1.4, vn * 0.12) * V.Kick; Emit(EventKind.Scrape, X + nx * V.Radius, Y + ny * V.Radius, Math.Min(0.6, vn / 20)); }
            }
        }

        void RoadConditions()
        {
            double f = Speed; int hit = -1; if (Level > 0.5) return;
            foreach (int i in World.HolesNear(X, Y))
            {
                var h = World.Holes[i]; double dx = h.X - X, dy = h.Y - Y, along = dx * Hx + dy * Hy, across = -dx * Hy + dy * Hx;
                if (Math.Abs(along) > V.Half || Math.Abs(across) > h.R + V.Radius * 0.7) continue; hit = i;
                if (i == lastHole || f < 9) continue;
                double loss = V.HoleLoss * Math.Min(1, f / 28), kick = (across > 0 ? -1 : 1) * f * 0.09; Vx = Vx * (1 - loss) - Hy * kick; Vy = Vy * (1 - loss) + Hx * kick;
                vz -= Math.Min(3, f * 0.11) * V.Kick; rollV += (across > 0 ? 1 : -1) * Math.Min(1.6, f * 0.06) * V.Kick; Emit(EventKind.Pothole, h.X, h.Y, Math.Min(1, f / 30)); lastHole = i; break;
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
            var z = World.Police[cop]; double dx = X - z.Px, dy = Y - z.Py, d2 = dx * dx + dy * dy; if (d2 > SeeRange * SeeRange || Level > 2.5) return false;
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
            double f = Speed; if (Held <= 0) Cop = -1; Doing = f > 3 ? World.RoadRule(X, Y, Hx, Hy, Level) : Offence.None; if (HitCar) Doing = Offence.Crash;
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
            if (StripUnder >= 0 && World.RoadGapAt(X, Y, Level, out _, out _) < -1 && Tick % 60 == 0 && Speed > 6)
            { safeX = nextX; safeY = nextY; safeHx = nextHx; safeHy = nextHy; safeLevel = nextLevel; nextLevel = Level; nextX = X; nextY = Y; nextHx = Hx; nextHy = Hy; }
            double v2 = Vx * Vx + Vy * Vy; stuckTicks = v2 < 4 && (input & Input.Gas) != 0 && (input & Input.Brake) == 0 && Held <= 0 && Down <= 0 ? stuckTicks + 1 : 0;
            // caught in a corner between walls beside the road: six seconds of trying without getting anywhere
            if (Ground == 0 || Held > 0 || Down > 0 || Math.Abs(X - triedX) + Math.Abs(Y - triedY) > 9) { triedX = X; triedY = Y; tried = 0; } else if ((input & (Input.Gas | Input.Brake)) != 0) tried++;
            if (stuckTicks < 2 * Hz && tried < 6 * Hz) return; tried = 0;
            X = nextX = safeX; Y = nextY = safeY; Hx = nextHx = safeHx; Hy = nextHy = safeHy; Level = nextLevel = safeLevel; Vx = Vy = 0; Roll = rollV = Pitch = pitchV = Z = vz = lastF = Turn = Tip = tipV = Down = 0; Gear = 0; Drifting = false; Stun = 0.3; stuckTicks = 0; Emit(EventKind.Rescue, X, Y, 1);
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
        readonly Race r; readonly RouteTracker t; double lane; bool blocked; int slow, backing, tries, lost; Input away;
        public double Care = 1;
        readonly Polyline line; readonly int way; Guide home; double hx1, hy1; bool strayed;
        public Bot(Race race, int way = 0) { r = race; this.way = way; t = new RouteTracker(race.Route.Ways[way]); line = race.Route.Ways[way].Line; }
        public Input Next()
        {
            t.Update(r.X, r.Y); var l = line; double f = Math.Max(r.Speed, 4), x, y, tx, ty;
            if (r.Tick % 5 == 0)
            {
                double best = -1e9; int pick = 0;
                for (int k = -1; k <= 1; k++)
                {
                    double o = k * 1.9, free = 60;
                    foreach (var c in r.Active)
                    {
                        if (Race.Apart(c.Level, r.Level)) continue; double dx = c.X - r.X, dy = c.Y - r.Y, fw = dx * r.Hx + dy * r.Hy; if (fw < -3 || fw > 60) continue;
                        l.Sample(Math.Min(l.Length, t.S + fw), out x, out y, out tx, out ty); double side = -(c.X - x) * ty + (c.Y - y) * tx; if (Math.Abs(side - o) < TrafficKind.All[c.Kind].HalfW + r.V.Radius + 0.5) free = Math.Min(free, fw);
                    }
                    double score = free - Math.Abs(o - lane) * 2; if (score > best) { best = score; pick = k; }
                }
                lane = pick * 1.9; blocked = best + Math.Abs(pick * 1.9 - lane) * 2 < f * 0.75 && f > 12;
            }
            l.Sample(Math.Min(l.Length, t.S + 5 + f * 0.42), out x, out y, out tx, out ty); x -= ty * lane; y += tx * lane;
            l.Sample(t.S, out var wayX, out var wayY, out _, out _); double off = Math.Max(Math.Abs(wayX - r.X), Math.Abs(wayY - r.Y)); if (off > 14 || r.StripUnder < 0) strayed = true; else if (off < 8) strayed = false; // no road here on this floor: it is below the bridge it should be on
            if (strayed)
            {   // ended up in another street: follow the arrows back, like a player
                if (home == null) home = new Guide(r.World, Array.IndexOf(r.World.Routes, r.Route), way); if (r.Tick % 15 == 0 || hx1 == 0) { home.Update(r.X, r.Y, r.Hx, r.Hy, 60, r.Level); int k = 0; while (k < home.X.Count - 1 && (home.X[k] - r.X) * (home.X[k] - r.X) + (home.Y[k] - r.Y) * (home.Y[k] - r.Y) < 81) k++; if (home.X.Count > 0) { hx1 = home.X[k]; hy1 = home.Y[k]; } }
                if (hx1 != 0) { x = hx1; y = hy1; }
            }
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
            if (blocked || strayed && f > 7) i |= Input.Brake;
            foreach (var z in r.World.Police)
            {
                double a = (z.X - r.X) * z.Tx + (z.Y - r.Y) * z.Ty - Race.SpeedRange, c = Math.Abs(-(z.X - r.X) * z.Ty + (z.Y - r.Y) * z.Tx);
                if (c < 20 && a > -2 * Race.SpeedRange - 2 && a < 60 && r.Hx * z.Tx + r.Hy * z.Ty > 0 && f > Math.Sqrt(Race.SpeedLimit * Race.SpeedLimit + 1.6 * r.V.Brake * Math.Max(0, a - 2))) i |= Input.Brake;
            }
            if (backing > 0) { backing--; return away | Input.Brake; } lost = dot < 0 ? lost + 1 : 0; if (r.Speed > 12) tries = 0; slow = r.Speed < 3 && r.Held <= 0 && r.Down <= 0 ? slow + 1 : 0; // stuck against something: back out, turning the other way
            if (slow > 80 || lost > 200) { slow = lost = 0; backing = 85 + 60 * Math.Min(3, tries++); away = (i & Input.Right) != 0 ? Input.Left : (i & Input.Left) != 0 ? Input.Right : r.Tick % 2 == 0 ? Input.Left : Input.Right; }
            return (i & Input.Brake) != 0 ? i : i | Input.Gas;
        }
    }
}
