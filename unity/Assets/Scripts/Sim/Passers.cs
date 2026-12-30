using System;

namespace Darace.Sim
{
    /// <summary>
    /// The people of Dar, modelled in Blender (art/people, turned into game files by tools/models/people.py): those who walk in the street, and those who stand at stalls and doors, sell, sit or direct the traffic. All grown up, about 1.72 m tall, facing +y.
    /// Each comes four times: 3 close by (3,400 triangles), 2 across the street (1,200), 1 further off (300) and 0 far away (140). Everybody has their own place on one shared picture, people.jpg, and for versions 1 and 0 on peoplefar.jpg.
    /// Walkers are drawn standing straight and the shader People swings their limbs, so every point says which limb it is on: uv.x = limb * 2 + place on the picture, uv.y = person * 2 + place on the picture.
    /// </summary>
    public static class Passers
    {
        /// <summary>How many different people walk about. Whoever walks past is look number Id % Looks.</summary>
        public const int Looks = 24;
        /// <summary>The looks after those: people who stay where they are.</summary>
        public const int Stopping = 24, Watching = 25, Cook = 26, Coffee = 27, Trader = 28;
        /// <summary>Which shape each look has; the same shape comes in other clothes and with other skin. In the order of WEARS, counted as in SHAPES, in tools/models/people.py.</summary>
        static readonly int[] Shapes = { 0, 1, 2, 3, 4, 5, 6, 8, 9, 10, 7, 2, 1, 8, 4, 0, 3, 7, 5, 1, 2, 9, 10, 6, 11, 12, 13, 14, 15, 15 };
        /// <summary>How many squares the two pictures have, across and down.</summary>
        const int Wide = 6, High = 5, Far = 8;

        class Shape { public int Points; public double[] At, Turn, Uv; public byte[] Shine, Limb; public int[] Tri; }
        static Shape[] all;
        static Shape Of(int look, int level)
        {
            if (all == null)
            {
                var b = Models.Load("people"); int o = 4; var read = new Shape[BitConverter.ToInt32(b, 0) * 4]; for (int k = 0; k < read.Length; k++)
                {
                    int n = BitConverter.ToInt32(b, o), t = BitConverter.ToInt32(b, o + 4); o += 8; var s = read[k] = new Shape { Points = n, At = new double[3 * n], Turn = new double[3 * n], Uv = new double[2 * n], Shine = new byte[n], Limb = new byte[n], Tri = new int[t] };
                    for (int i = 0; i < n; i++, o += 15) { for (int j = 0; j < 3; j++) { s.At[3 * i + j] = BitConverter.ToInt16(b, o + 2 * j) / 12000.0; s.Turn[3 * i + j] = (sbyte)b[o + 6 + j] / 127.0; } for (int j = 0; j < 2; j++) s.Uv[2 * i + j] = BitConverter.ToUInt16(b, o + 9 + 2 * j) / 65535.0; s.Shine[i] = b[o + 13]; s.Limb[i] = b[o + 14]; }
                    for (int i = 0; i < t; i++, o += 2) s.Tri[i] = BitConverter.ToUInt16(b, o);
                }
                all = read;
            }
            return all[Shapes[look] * 4 + 3 - level];
        }
        /// <summary>Where a point of somebody lies on the shared picture.</summary>
        static void Place(int look, int level, Shape s, int i, out double u, out double v)
        {
            int at = level > 1 ? look : 2 * look + 1 - level, wide = level > 1 ? Wide : Far, high = level > 1 ? High : Far; u = (at % wide + s.Uv[2 * i]) / wide; v = 1 - (at / wide + s.Uv[2 * i + 1]) / high;
        }
        /// <summary>Adds a walker to the mesh that Game/Crowd.cs draws. "who" is their number in it.</summary>
        public static void Walker(MeshLists m, int look, int level, int who)
        {
            var s = Of(look, level); int first = m.Count; for (int i = 0; i < s.Points; i++) { Place(look, level, s, i, out var u, out var v); m.Vert(s.At[3 * i], -s.At[3 * i + 1], s.At[3 * i + 2], s.Limb[i] * 2 + u, who * 2 + v, 0xFFFFFF00u | s.Shine[i]); m.Nrm.Add((float)s.Turn[3 * i]); m.Nrm.Add((float)s.Turn[3 * i + 1]); m.Nrm.Add((float)-s.Turn[3 * i + 2]); }
            foreach (int t in s.Tri) m.Tri.Add(first + t);
        }
        /// <summary>Adds somebody who stays where they are, to a mesh of the surface "folk": x to their right, y forward and z up from where the model maker stands; back turns them round.</summary>
        public static void Stand(ModelMaker m, int look, double x = 0, double y = 0, double z = 0, bool back = false, int level = 2)
        {
            var s = Of(look, level); int first = m.Mesh.Count, r = back ? -1 : 1; for (int i = 0; i < s.Points; i++) { Place(look, level, s, i, out var u, out var v); m.Point(x + r * s.At[3 * i], y + r * s.At[3 * i + 1], z + s.At[3 * i + 2], r * s.Turn[3 * i], r * s.Turn[3 * i + 1], s.Turn[3 * i + 2], u, v, 0xFFFFFF00u | s.Shine[i]); }
            foreach (int t in s.Tri) m.Mesh.Tri.Add(first + t);
        }
        /// <summary>Somebody who stands about: the number decides who. Now and then it is a coffee seller with his brass jug.</summary>
        public static int Anyone(int who) { unchecked { uint h = (uint)who * 2654435761u; h ^= h >> 15; h *= 2246822519u; h ^= h >> 13; return h % 23 == 0 ? Coffee : (int)(h / 23 % Looks); } }
        /// <summary>A traffic policeman: watching with his hands behind his back, or stopping you with a hand up.</summary>
        public static MeshLists Officer(bool stop) { var m = new ModelMaker().Local(); Stand(m, stop ? Stopping : Watching, level: 3); return m.Mesh; }
    }
}
