using System;

namespace Darace.Sim
{
    /// <summary>Opens a gzip file. Written out here because it must work the same in every browser, and .NET's own needs a native library that is not certain to be in a web build.</summary>
    public static class Unzip
    {
        static readonly int[] Length = { 3, 4, 5, 6, 7, 8, 9, 10, 11, 13, 15, 17, 19, 23, 27, 31, 35, 43, 51, 59, 67, 83, 99, 115, 131, 163, 195, 227, 258 }, More = { 0, 0, 0, 0, 0, 0, 0, 0, 1, 1, 1, 1, 2, 2, 2, 2, 3, 3, 3, 3, 4, 4, 4, 4, 5, 5, 5, 5, 0 };
        static readonly int[] Back = { 1, 2, 3, 4, 5, 7, 9, 13, 17, 25, 33, 49, 65, 97, 129, 193, 257, 385, 513, 769, 1025, 1537, 2049, 3073, 4097, 6145, 8193, 12289, 16385, 24577 }, BackMore = { 0, 0, 0, 0, 1, 1, 2, 2, 3, 3, 4, 4, 5, 5, 6, 6, 7, 7, 8, 8, 9, 9, 10, 10, 11, 11, 12, 12, 13, 13 };
        static readonly int[] Order = { 16, 17, 18, 0, 8, 7, 9, 6, 10, 5, 11, 4, 12, 3, 13, 2, 14, 1, 15 };

        /// <summary>A file that is not packed comes back as it is (some web servers unpack on the way). A damaged one throws FormatException.</summary>
        public static byte[] Open(byte[] b)
        {
            if (b == null || b.Length == 0) throw new FormatException("empty"); if (b.Length < 18 || b[0] != 31 || b[1] != 139) return b;
            // the web build does not report a wrong index, so everything that can go wrong in the packed data is asked for; the catch is for the server and the editor
            try { return new Work(b).Run(); } catch (IndexOutOfRangeException) { throw new FormatException("cut short"); }
        }

        class Work
        {
            readonly byte[] b; readonly byte[] o; int at, bits, n, to;
            public Work(byte[] b)
            {
                this.b = b; int f = b[3]; at = 10; if ((f & 4) != 0) at += 2 + b[at] + b[at + 1] * 256; if ((f & 8) != 0) while (b[at++] != 0) { } if ((f & 16) != 0) while (b[at++] != 0) { } if ((f & 2) != 0) at += 2;
                long size = BitConverter.ToUInt32(b, b.Length - 4); if (size > b.Length * 1100L) throw new FormatException("wrong length"); o = new byte[size]; // the last four bytes say how long it is unpacked
            }
            void Need(int k) { while (n < k) { if (at >= b.Length) throw new FormatException("cut short"); bits |= b[at++] << n; n += 8; } }
            int Bits(int k) { if (k == 0) return 0; Need(k); int v = bits & (1 << k) - 1; bits >>= k; n -= k; return v; }
            void Put(int v) { if (to >= o.Length) throw new FormatException("too long"); o[to++] = (byte)v; }

            /// <summary>One code: a table that gives, for the next 15 bits, the symbol and how many of the bits belong to it.</summary>
            static int[] Table(byte[] len, int from, int count)
            {
                var many = new int[16]; for (int i = 0; i < count; i++) many[len[from + i]]++; many[0] = 0; var next = new int[16]; for (int i = 1, c = 0; i < 16; i++) next[i] = c = c + many[i - 1] << 1; int max = 1; for (int i = 1; i < 16; i++) if (many[i] > 0) max = i;
                var t = new int[(1 << max) + 1]; t[1 << max] = max; for (int s = 0; s < count; s++)
                {
                    int l = len[from + s]; if (l == 0) continue; int c = next[l]++, r = 0; for (int i = 0; i < l; i++) r |= (c >> i & 1) << l - 1 - i; if (r >= 1 << max) throw new FormatException("bad code"); for (int i = r; i < 1 << max; i += 1 << l) t[i] = s << 4 | l;
                }
                return t;
            }
            int Symbol(int[] t)
            {
                int max = t[t.Length - 1]; while (n < max && at < b.Length) { bits |= b[at++] << n; n += 8; } int e = t[bits & (1 << max) - 1], l = e & 15; if (l == 0 || l > n) throw new FormatException("bad code"); bits >>= l; n -= l; return e >> 4;
            }
            public byte[] Run()
            {
                for (bool last = false; !last;)
                {
                    last = Bits(1) == 1; int kind = Bits(2); if (kind == 3) throw new FormatException("bad block");
                    if (kind == 0) { at -= n >> 3; bits = n = 0; if (at + 4 > b.Length) throw new FormatException("cut short"); int l = b[at] | b[at + 1] << 8; at += 4; if (at + l > b.Length) throw new FormatException("cut short"); for (int i = 0; i < l; i++) Put(b[at++]); continue; } // plain bytes, from the next whole one: give back those that were read ahead
                    int[] lit, dist; if (kind == 1) { var f = new byte[320]; for (int i = 0; i < 288; i++) f[i] = (byte)(i < 144 ? 8 : i < 256 ? 9 : i < 280 ? 7 : 8); for (int i = 288; i < 320; i++) f[i] = 5; lit = Table(f, 0, 288); dist = Table(f, 288, 32); }
                    else
                    {
                        int a = Bits(5) + 257, d = Bits(5) + 1, c = Bits(4) + 4; var cl = new byte[19]; for (int i = 0; i < c; i++) cl[Order[i]] = (byte)Bits(3); var small = Table(cl, 0, 19); var len = new byte[a + d];
                        for (int i = 0; i < a + d;) { int s = Symbol(small); if (s < 16) { len[i++] = (byte)s; continue; } byte v = s == 16 ? len[i - 1] : (byte)0; int r = s == 16 ? 3 + Bits(2) : s == 17 ? 3 + Bits(3) : 11 + Bits(7); while (r-- > 0) len[i++] = v; }
                        lit = Table(len, 0, a); dist = Table(len, a, d);
                    }
                    while (true)
                    {
                        int s = Symbol(lit); if (s < 256) { Put(s); continue; } if (s == 256) break; s -= 257; if (s > 28) throw new FormatException("bad code"); int l = Length[s] + Bits(More[s]), q = Symbol(dist); if (q > 29) throw new FormatException("bad code"); int far = Back[q] + Bits(BackMore[q]); if (far > to || to + l > o.Length) throw new FormatException("bad copy"); for (; l-- > 0; to++) o[to] = o[to - far];
                    }
                }
                if (to != o.Length) throw new FormatException("wrong length"); return o;
            }
        }
    }
}
