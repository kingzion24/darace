using System;
using System.Collections.Generic;

namespace Darace.Sim
{
    /// <summary>Somebody who belongs to a stretch of street. Where they are at any tick follows from these numbers alone, so nobody has to be moved while no player is near.</summary>
    public class Folk
    {
        public int Id, Strip, Kind; /// <summary>Walks up and down along the street, crosses it now and then, or stands.</summary>
        public const int Along = 0, Across = 1, Stands = 2;
        /// <summary>Where on the street, how far from its middle, how fast they walk (m/s), and a number from 0 to 1 that makes each one different.</summary>
        public double S, Side, Pace, Luck, X, Y;
        /// <summary>The stretch they walk without meeting a wall, a pole or another road. Worked out when first needed. None: there is no room for them.</summary>
        public double Lo, Hi; public bool None; internal volatile bool Ready;
    }

    /// <summary>One of the people near the player.</summary>
    public class Walker
    {
        public Folk F; /// <summary>Their own clock, in ticks. It stands still while they wait at the kerb or lie in the road.</summary>
        public int T; /// <summary>Where they are, which way they face, and how fast they move.</summary>
        public double X, Y, Hx, Hy, Now; /// <summary>How far they have stepped aside from where they would be.</summary>
        public double OffX, OffY; /// <summary>Seconds until they are on their feet again, how fast they still slide, and how long they have seen something coming.</summary>
        public double Down, SlideX, SlideY, Alert; public bool Crossing, InRoad, Dodging; internal double carX, carY;
    }

    public partial class World
    {
        /// <summary>Everybody in town, and who belongs to each square of the map.</summary>
        public Folk[] Folks = new Folk[0]; List<int>[] folkCells; /// <summary>From this many people per metre on, they walk in the road between the cars.</summary>
        const double Dense = 0.4; public List<int> FolksNear(double x, double y) => folkCells == null ? None : At(folkCells, x, y);
        void Populate()
        {
            var all = new List<Folk>(); folkCells = new List<int>[cols * rows]; for (int i = 0; i < Strips.Length; i++)
            {
                var st = Strips[i]; if (st.Line.Length < 8 || st.Class == "busway" || st.Class == "service") continue; uint seed = (uint)i * 7919u + 13u; double Next() { seed = seed * 1664525u + 1013904223u; return (seed >> 8) / 16777216.0; } Next();
                for (double s = 2; s < st.Line.Length - 2;)
                {
                    st.Line.Sample(s, out double x, out double y, out double tx, out double ty); double many = st.PeopleAt(s); if (many <= 0) { s += 10; continue; } double at = s; s += Math.Min(40, (0.3 + 1.4 * Next()) / many);
                    double kind = Next(), where = Next(), side = Next() < 0.5 ? -1 : 1, pace = 0.95 + 0.6 * Next(), luck = Next(); if (st.LiftAt(at) > 0.05) continue; bool dense = many >= Dense;
                    var f = new Folk { Id = all.Count, Strip = i, S = at, Pace = pace, Luck = luck, X = x, Y = y, Kind = kind < (dense ? 0.66 : 0.74) ? Folk.Along : kind < (dense ? 0.84 : many > 0.1 ? 0.9 : 0.84) && st.Half < 7 ? Folk.Across : Folk.Stands };
                    double kerb = st.Half + 0.4 + 1.2 * where; // on the paving
                    if (dense && f.Kind != Folk.Across) { double q = Next(); double open = Math.Min(0.15, 0.1 / many), paved = st.Class == "primary" || st.Class == "secondary" || st.Class == "trunk" ? 0.75 : 0.45; kerb = q < paved ? kerb : q < 1 - open || f.Kind == Folk.Stands ? st.Half - 0.1 - 1.0 * where : st.Half * where; } // where the crush is, they share the road with the cars; the main roads have a pavement to walk on
                    if (dense && many < 1 && (kerb < st.Half || f.Kind == Folk.Across) && RoadGapExcept(x, y, i) < 12) { kerb = st.Half + 0.4 + 1.2 * where; if (f.Kind == Folk.Across) f.Kind = Folk.Along; } // at a big junction they keep to the paving, or it locks up; only in the market streets they walk everywhere
                    f.Side = side * kerb; Fill(folkCells, all.Count, x, y, x, y); all.Add(f);
                }
            }
            Folks = all.ToArray();
        }
        /// <summary>Works out how far somebody can walk. It follows from the map alone, so it is the same for everybody.</summary>
        public void Settle(Folk f)
        {
            if (f.Ready) return; var st = Strips[f.Strip]; double lo = f.S, hi = f.S; bool none = false;
            bool Free(double s, double side)
            {
                if (s < 1 || s > st.Line.Length - 1 || st.LiftAt(s) > 0.05) return false; st.Line.Sample(s, out double x, out double y, out double tx, out double ty); x -= ty * side; y += tx * side; if (RoadGapExcept(x, y, f.Strip) < 0.2 || Blocked(x, y, 0.25) || InWater(x, y)) return false;
                foreach (int i in PostsNear(x, y)) { var q = Posts[i]; double dx = x - q.X, dy = y - q.Y, r = q.R + 0.3; if (dx * dx + dy * dy < r * r) return false; } return true;
            }
            if (f.Kind == Folk.Across) { double half = st.Half + 0.6; none = !Free(f.S, half) || !Free(f.S, -half); }
            else
            {
                none = !Free(f.S, f.Side); if (!none && f.Kind == Folk.Along)
                {
                    double most = 8 + 16 * f.Luck; while (hi - f.S < most && Free(hi + 1.5, f.Side)) hi += 1.5; while (f.S - lo < most && Free(lo - 1.5, f.Side)) lo -= 1.5;
                }
            }
            f.Lo = lo; f.Hi = hi; f.None = none; f.Ready = true;
        }
    }

    /// <summary>The people of Dar: they walk, cross and stand about, step aside for you when they see you in time, and hold you up when you hit one. Everybody meets the same people, at any hour, and the score server too.</summary>
    public partial class Race
    {
        /// <summary>How long you stand still after hitting somebody, and the speed from which it counts (m/s). Slower than that you push through and they step aside.</summary>
        public const double HelpSeconds = 4, Knock = 3;
        /// <summary>People within this many metres of the player are moved about.</summary>
        public const double Sight = 78; const double Lies = 3.4; const double Body = 0.24;
        public readonly List<Walker> Walkers = new List<Walker>(); /// <summary>Whom you hit and are helping up, or null, and how many it were in this race.</summary>
        public Walker Hurt; public int Hits; bool[] about; int early; readonly bool people;

        /// <summary>Before the start, for the picture only: the people walk about while the camera circles. The race itself begins with everybody in their own place again.</summary>
        public void Idle(int ticksLeft) { if (Tick > 0 || !people) return; if (about == null || Math.Abs(early + ticksLeft) > 30) { early = -ticksLeft; about = null; } early = Math.Min(-1, early + 1); MovePeople(early); }

        void Gather(int clock)
        {
            const double far = Sight + 12; for (int i = Walkers.Count - 1; i >= 0; i--) { var k = Walkers[i]; double dx = k.X - X, dy = k.Y - Y; if (dx * dx + dy * dy < far * far || k == Hurt) continue; about[k.F.Id] = false; Walkers[i] = Walkers[Walkers.Count - 1]; Walkers.RemoveAt(Walkers.Count - 1); }
            for (double y = Y - Sight; y < Y + Sight + World.Cell; y += World.Cell) for (double x = X - Sight; x < X + Sight + World.Cell; x += World.Cell) foreach (int i in World.FolksNear(x, y))
            {
                if (about[i]) continue; var f = World.Folks[i]; double dx = f.X - X, dy = f.Y - Y; if (dx * dx + dy * dy > Sight * Sight) continue; World.Settle(f); if (f.None) { about[i] = true; continue; }
                var k = new Walker { F = f, T = clock }; Where(k, out k.X, out k.Y, out k.Hx, out k.Hy, out _); about[i] = true; Walkers.Add(k);
            }
        }
        /// <summary>Where somebody is by their own clock, and which way they go.</summary>
        void Where(Walker k, out double x, out double y, out double hx, out double hy, out bool walks)
        {
            var f = k.F; var st = World.Strips[f.Strip]; double t = k.T * Dt, s = f.S, side = f.Side, tx, ty; int way = 1; k.Crossing = false; if (f.Kind == Folk.Across)
            {
                Turns(f, out double wait, out double go); double q = t + f.Luck * 2 * (wait + go), round = 2 * (wait + go); q -= Math.Floor(q / round) * round; if (q >= wait + go) { q -= wait + go; way = -1; } double half = st.Half + 0.6; walks = k.Crossing = q >= wait;
                side = -way * half + way * 2 * half * Math.Max(0, (q - wait) / go); st.Line.Sample(s, out x, out y, out tx, out ty); x -= ty * side; y += tx * side; hx = -ty * way; hy = tx * way; return;
            }
            double l = f.Hi - f.Lo; walks = f.Kind == Folk.Along && l > 3; if (walks) { double q = t * f.Pace + f.Luck * 2 * l; q -= Math.Floor(q / (2 * l)) * 2 * l; if (q < l) s = f.Lo + q; else { s = f.Hi - (q - l); way = -1; } }
            st.Line.Sample(s, out x, out y, out tx, out ty); x -= ty * side; y += tx * side; if (walks) { hx = tx * way; hy = ty * way; } else { double a = f.Luck * 4 - 2, n = Math.Sqrt(1 + a * a); hx = (tx * a + ty * (side > 0 ? 1 : -1)) / n; hy = (ty * a - tx * (side > 0 ? 1 : -1)) / n; } // standing, they look towards the road
        }
        void Turns(Folk f, out double wait, out double go) { wait = 3 + 9 * f.Luck; go = 2 * (World.Strips[f.Strip].Half + 0.6) / (f.Pace + 0.25); }
        /// <summary>About to step off the kerb: is there time? Some judge it closer than others.</summary>
        bool MayCross(Walker k, double hx, double hy)
        {
            bool Comes(double px, double py, double vx, double vy, double half, double time)
            {
                double v = Math.Sqrt(vx * vx + vy * vy), dx = k.X + hx * 3 - px, dy = k.Y + hy * 3 - py; if (v < 0.8) return dx * dx + dy * dy < (half + 1) * (half + 1); double f = (dx * vx + dy * vy) / v; return f > -half - 1 && f < half + v * time && Math.Abs(dx * vy - dy * vx) / v < 6;
            }
            if (Level < 2 && Comes(X, Y, Vx, Vy, V.Half, 2 + 1.6 * k.F.Luck)) return false; foreach (var c in Active) { double dx = c.X - k.X, dy = c.Y - k.Y; if (dx * dx + dy * dy < 45 * 45 && c.Level < 2 && Comes(c.X, c.Y, c.Hx * c.Now, c.Hy * c.Now, TrafficKind.All[c.Kind].HalfL, 2.2)) return false; }
            return true;
        }

        void MovePeople(int clock)
        {
            if (!people) return; if (about == null || Tick == 1) { about = new bool[World.Folks.Length]; Walkers.Clear(); Hurt = null; Gather(clock); } else if (clock % 10 == 0) Gather(clock);
            bool here = Level < 2; double speed = Speed; foreach (var k in Walkers)
            {
                double wasX = k.X, wasY = k.Y, gx = wasX - X, gy = wasY - Y; int step = gx * gx + gy * gy > 45 * 45 ? 4 : 1; if (step > 1 && (clock + k.F.Id) % 4 != 0) continue; double dt = step * Dt; // far away, one step in four is enough
                if (k.Down > 0)
                {   // knocked over: a short slide, then up again
                    k.Down -= dt; k.OffX += k.SlideX * dt; k.OffY += k.SlideY * dt; k.X += k.SlideX * dt; k.Y += k.SlideY * dt; k.SlideX *= 1 - 5 * dt; k.SlideY *= 1 - 5 * dt; k.Now = 0; if (k.Down <= 0) { k.Down = 0; k.Alert = 0; } continue;
                }
                k.T += step; Where(k, out double x, out double y, out double hx, out double hy, out bool walks);
                if (k.Crossing) { k.T -= step; Where(k, out _, out _, out _, out _, out bool before); if (before) k.T += step; else if (MayCross(k, hx, hy)) k.T += step; else { x = k.X - k.OffX; y = k.Y - k.OffY; walks = false; } k.Crossing = walks; }
                double off = Math.Sqrt(k.OffX * k.OffX + k.OffY * k.OffY), px = 0, py = 0; bool hold = false; k.InRoad = k.Crossing || off > 0.4 || Math.Abs(k.F.Side) < World.Strips[k.F.Strip].Half + 0.3;
                double dx = x + k.OffX - X, dy = y + k.OffY - Y; if (here && dx * dx + dy * dy < 256)
                {   // the player: they notice late, and then step aside the shorter way
                    double f = dx * Hx + dy * Hy, side = -dx * Hy + dy * Hx, to = speed < -0.3 ? -f : f, fast = Math.Abs(speed), sees = fast < 0.3 ? V.Half + 0.7 : V.Half + Math.Min(8 + 4 * k.F.Luck, 1.2 + fast * 1.5); if (Held > 0) sees = Math.Max(sees, V.Half + 5);
                    if (to > -V.Half - 0.4 && to < sees)
                    {
                        double room = Math.Abs(side) - V.Radius; if (room < 0.8) { k.Alert += dt; if (k.Alert > 0.25 + 0.35 * k.F.Luck || fast < 2) { double go = side >= 0 ? 1.7 + 0.7 * k.F.Luck : -1.7 - 0.7 * k.F.Luck; px = -Hy * go; py = Hx * go; } } else if (room < 1.3) hold = true;
                    }
                    else k.Alert = Math.Max(0, k.Alert - dt);
                }
                if (k.InRoad && (step > 1 || (clock + k.F.Id) % 3 == 0))
                {
                    k.carX = k.carY = 0; foreach (var c in Active)
                    {
                        double ex = x + k.OffX - c.X, ey = y + k.OffY - c.Y; if (ex > 14 || ex < -14 || ey > 14 || ey < -14 || c.Level > 2) continue; var q = TrafficKind.All[c.Kind]; double f = ex * c.Hx + ey * c.Hy, side = -ex * c.Hy + ey * c.Hx, room = Math.Abs(side) - q.HalfW; if (f < -q.HalfL - 0.3 || f > q.HalfL + 1 + c.Now * 0.9 || room > 0.75) continue;
                        double go = (side >= 0 ? 1 : -1) * (room < 0.3 && f < q.HalfL + 0.3 ? 3 : 1.6); k.carX = -c.Hy * go; k.carY = c.Hx * go; break;
                    }
                }
                px += k.carX; py += k.carY; k.Dodging = px != 0 || py != 0; if (k.Dodging)
                {
                    double ox = k.OffX + px * dt, oy = k.OffY + py * dt; if (ox * ox + oy * oy < 36 && !World.Blocked(x + ox, y + oy, 0.2)) { k.OffX = ox; k.OffY = oy; }
                }
                else if (off > 0 && !hold) { double keep = Math.Max(0, 1 - 0.9 * dt / off); k.OffX *= keep; k.OffY *= keep; }
                k.X = x + k.OffX; k.Y = y + k.OffY; double mx = (k.X - wasX) / dt, my = (k.Y - wasY) / dt, m = Math.Sqrt(mx * mx + my * my); k.Now += (Math.Min(3, m) - k.Now) * 0.2 * step; if (m > 0.4) { hx = mx / m; hy = my / m; }
                hx = k.Hx + (hx - k.Hx) * 0.12 * step; hy = k.Hy + (hy - k.Hy) * 0.12 * step; double n = Math.Sqrt(hx * hx + hy * hy); if (n > 0.05) { k.Hx = hx / n; k.Hy = hy / n; } else { k.Hx = -k.Hy; k.Hy = hx; }
            }
        }

        /// <summary>Touching somebody slowly pushes them aside. Faster, they fall, and you stop to help them up.</summary>
        void HitPeople()
        {
            if (Hurt != null && Held <= 0) Hurt = null; if (Level > 2) return; foreach (var k in Walkers)
            {
                double dx = k.X - X, dy = k.Y - Y, reach = V.Half + 1; if (dx * dx + dy * dy > reach * reach) continue; for (int e = -1; e <= 1; e++)
                {
                    dx = k.X - X - Hx * V.Reach * e; dy = k.Y - Y - Hy * V.Reach * e; double d = Math.Sqrt(dx * dx + dy * dy), pen = V.Radius + Body - d; if (pen <= 0 || d < 1e-6) continue; dx /= d; dy /= d; double hit = Vx * dx + Vy * dy;
                    k.X += dx * pen; k.Y += dy * pen; k.OffX += dx * pen; k.OffY += dy * pen; if (hit < Knock || k.Down > 0 || Held > 0 || Down > 0) continue; // already stopping: the others jump clear
                    k.Down = Lies; k.SlideX = dx * Math.Min(6, hit * 0.5); k.SlideY = dy * Math.Min(6, hit * 0.5); k.Now = 0; double loss = Math.Min(0.3, 0.08 / (V.Mass + 0.08)); Vx *= 1 - loss; Vy *= 1 - loss; Hits++; Hurt = k; Held = HelpSeconds; Cop = -1; Drifting = false; Boost = 0; Emit(EventKind.Person, k.X, k.Y, Math.Min(1, hit / 20)); break;
                }
            }
        }
        /// <summary>Is a car or somebody on foot right in front of you?</summary>
        public bool Queued
        {
            get
            {
                bool Ahead(double x, double y, double half, double wide) { double dx = x - X, dy = y - Y, f = dx * Hx + dy * Hy; return f > 0 && f < V.Half + half + 2.5 && Math.Abs(-dx * Hy + dy * Hx) < V.Radius + wide + 0.2; }
                foreach (var c in Active) if (c.Far < 200 && !Apart(c.Level, Level) && Ahead(c.X, c.Y, TrafficKind.All[c.Kind].HalfL, TrafficKind.All[c.Kind].HalfW)) return true; if (Level < 2) foreach (var k in Walkers) if (Ahead(k.X, k.Y, Body, Body)) return true; return false;
            }
        }
        /// <summary>How fast a car can get along between the people of its street.</summary>
        double Crawl(TrafficCar c)
        {
            if (!people || c.Kind == TrafficKind.Brt) return 99; if (c.CrowdAt == 0 || (Tick + c.Id) % 30 == 0) c.CrowdAt = c.Level > 1 ? 0.001 : 0.001 + World.Strips[c.Strip].PeopleAt(c.S); return c.CrowdAt < 0.25 ? 99 : Math.Max(3, 10 - 9 * (c.CrowdAt - 0.25));
        }
        /// <summary>A driver stops for whoever crosses, and creeps on behind people who step aside.</summary>
        void MindPeople(TrafficCar c, TrafficKind kind)
        {
            c.Patience = Math.Max(0, Math.Min(4, c.Patience + (c.Now < 0.6 ? 3 : -1) * Dt)); bool creep = c.Curving || c.Patience > 1.5; // where the crossing never ends, they edge forward and people let them; in the middle of a junction at once, or it locks up
            foreach (var k in Walkers)
            {
                if (!k.InRoad) continue; double ex = k.X - c.X, ey = k.Y - c.Y; if (ex > 16 || ex < -16 || ey > 16 || ey < -16) continue; double f = ex * c.Hx + ey * c.Hy - kind.HalfL, side = Math.Abs(-ex * c.Hy + ey * c.Hx) - kind.HalfW; if (f < -0.5 || side > (k.Crossing ? 1 : 0.35)) continue;
                double most = Math.Max(k.Down > 0 ? 0 : c.Curving ? 2.6 : creep ? 1.7 : k.Crossing ? 0 : 1.3, (f - 0.8) * 1.4); if (most < c.Follow) c.Follow = most;
            }
        }
    }
}
