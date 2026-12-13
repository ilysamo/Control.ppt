using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text;

namespace ControlPpt
{
    /// <summary>
    /// Gerador de QR Code (modo byte, correção de erro nível M, versões 1 a 10),
    /// sem depender de internet nem de bibliotecas externas.
    /// </summary>
    static class QrCode
    {
        // Por versão (índice = versão), nível M: total de codewords, EC por bloco, blocos do grupo 1, dados no grupo 1, blocos do grupo 2, dados no grupo 2
        static readonly int[,] TableM = {
            {0,0,0,0,0,0},
            {26,10,1,16,0,0},
            {44,16,1,28,0,0},
            {70,26,1,44,0,0},
            {100,18,2,32,0,0},
            {134,24,2,43,0,0},
            {172,16,4,27,0,0},
            {196,18,4,31,0,0},
            {242,22,2,38,2,39},
            {292,22,3,36,2,37},
            {346,26,4,43,1,44},
        };

        /// <summary>Retorna a matriz [y, x]; true = módulo escuro.</summary>
        public static bool[,] Encode(string text)
        {
            byte[] data = Encoding.UTF8.GetBytes(text);
            int ver = 0, dataCap = 0;
            for (int v = 1; v <= 10; v++)
            {
                int cap = TableM[v, 2] * TableM[v, 3] + TableM[v, 4] * TableM[v, 5];
                int countBits = v <= 9 ? 8 : 16;
                if (4 + countBits + data.Length * 8 <= cap * 8) { ver = v; dataCap = cap; break; }
            }
            if (ver == 0) throw new ArgumentException("Texto grande demais para o QR Code.");

            // ---- bits de dados ----
            List<bool> bits = new List<bool>();
            AppendBits(bits, 0x4, 4);
            AppendBits(bits, data.Length, ver <= 9 ? 8 : 16);
            foreach (byte b in data) AppendBits(bits, b, 8);
            int capBits = dataCap * 8;
            AppendBits(bits, 0, Math.Min(4, capBits - bits.Count));
            AppendBits(bits, 0, (8 - bits.Count % 8) % 8);
            for (int pad = 0xEC; bits.Count < capBits; pad ^= 0xEC ^ 0x11) AppendBits(bits, pad, 8);
            byte[] dataCw = new byte[dataCap];
            for (int i = 0; i < bits.Count; i++) if (bits[i]) dataCw[i >> 3] |= (byte)(1 << (7 - (i & 7)));

            // ---- blocos + Reed-Solomon + intercalação ----
            int ecLen = TableM[ver, 1];
            byte[] divisor = RsDivisor(ecLen);
            List<byte[]> dBlocks = new List<byte[]>(), eBlocks = new List<byte[]>();
            int pos = 0;
            for (int g = 0; g < 2; g++)
            {
                int count = TableM[ver, 2 + g * 2], len = TableM[ver, 3 + g * 2];
                for (int k = 0; k < count; k++)
                {
                    byte[] blk = new byte[len];
                    Array.Copy(dataCw, pos, blk, 0, len);
                    pos += len;
                    dBlocks.Add(blk);
                    eBlocks.Add(RsRemainder(blk, divisor));
                }
            }
            List<byte> all = new List<byte>();
            int maxLen = 0;
            foreach (byte[] b in dBlocks) maxLen = Math.Max(maxLen, b.Length);
            for (int i = 0; i < maxLen; i++) foreach (byte[] b in dBlocks) if (i < b.Length) all.Add(b[i]);
            for (int i = 0; i < ecLen; i++) foreach (byte[] b in eBlocks) all.Add(b[i]);

            // ---- matriz ----
            int size = ver * 4 + 17;
            bool[,] mod = new bool[size, size];
            bool[,] fn = new bool[size, size];

            for (int i = 0; i < size; i++) { Set(mod, fn, 6, i, i % 2 == 0); Set(mod, fn, i, 6, i % 2 == 0); }
            Finder(mod, fn, size, 3, 3);
            Finder(mod, fn, size, size - 4, 3);
            Finder(mod, fn, size, 3, size - 4);
            int[] al = AlignPositions(ver, size);
            for (int i = 0; i < al.Length; i++)
                for (int j = 0; j < al.Length; j++)
                {
                    bool corner = (i == 0 && j == 0) || (i == 0 && j == al.Length - 1) || (i == al.Length - 1 && j == 0);
                    if (corner) continue;
                    for (int dy = -2; dy <= 2; dy++)
                        for (int dx = -2; dx <= 2; dx++)
                            Set(mod, fn, al[i] + dx, al[j] + dy, Math.Max(Math.Abs(dx), Math.Abs(dy)) != 1);
                }
            DrawFormat(mod, fn, size, 0); // reserva a área
            if (ver >= 7)
            {
                int rem = ver;
                for (int i = 0; i < 12; i++) rem = (rem << 1) ^ ((rem >> 11) * 0x1F25);
                int vbits = (ver << 12) | rem;
                for (int i = 0; i < 18; i++)
                {
                    bool bit = ((vbits >> i) & 1) != 0;
                    int a = size - 11 + i % 3, b = i / 3;
                    Set(mod, fn, a, b, bit);
                    Set(mod, fn, b, a, bit);
                }
            }

            // dados em zigue-zague
            int bitIdx = 0, totalBits = all.Count * 8;
            for (int right = size - 1; right >= 1; right -= 2)
            {
                if (right == 6) right = 5;
                for (int vert = 0; vert < size; vert++)
                    for (int j = 0; j < 2; j++)
                    {
                        int x = right - j;
                        bool upward = ((right + 1) & 2) == 0;
                        int y = upward ? size - 1 - vert : vert;
                        if (!fn[y, x] && bitIdx < totalBits)
                        {
                            mod[y, x] = ((all[bitIdx >> 3] >> (7 - (bitIdx & 7))) & 1) != 0;
                            bitIdx++;
                        }
                    }
            }

            // escolhe a melhor máscara
            int best = 0, bestScore = int.MaxValue;
            for (int m = 0; m < 8; m++)
            {
                bool[,] t = (bool[,])mod.Clone();
                ApplyMask(t, fn, size, m);
                DrawFormat(t, fn, size, m);
                int sc = Penalty(t, size);
                if (sc < bestScore) { bestScore = sc; best = m; }
            }
            ApplyMask(mod, fn, size, best);
            DrawFormat(mod, fn, size, best);
            return mod;
        }

        static void AppendBits(List<bool> bits, int val, int len)
        {
            for (int i = len - 1; i >= 0; i--) bits.Add(((val >> i) & 1) != 0);
        }

        static void Set(bool[,] mod, bool[,] fn, int x, int y, bool dark)
        {
            mod[y, x] = dark;
            fn[y, x] = true;
        }

        static void Finder(bool[,] mod, bool[,] fn, int size, int cx, int cy)
        {
            for (int dy = -4; dy <= 4; dy++)
                for (int dx = -4; dx <= 4; dx++)
                {
                    int x = cx + dx, y = cy + dy;
                    if (x < 0 || y < 0 || x >= size || y >= size) continue;
                    int d = Math.Max(Math.Abs(dx), Math.Abs(dy));
                    Set(mod, fn, x, y, d != 2 && d != 4);
                }
        }

        static int[] AlignPositions(int ver, int size)
        {
            if (ver == 1) return new int[0];
            int num = ver / 7 + 2;
            int step = (ver * 4 + num * 2 + 1) / (num * 2 - 2) * 2;
            int[] r = new int[num];
            r[0] = 6;
            for (int i = num - 1, p = size - 7; i >= 1; i--, p -= step) r[i] = p;
            return r;
        }

        static void DrawFormat(bool[,] mod, bool[,] fn, int size, int mask)
        {
            int data = (0 << 3) | mask; // nível M = 00
            int rem = data;
            for (int i = 0; i < 10; i++) rem = (rem << 1) ^ ((rem >> 9) * 0x537);
            int bits = ((data << 10) | rem) ^ 0x5412;
            Func<int, bool> bit = i => ((bits >> i) & 1) != 0;

            for (int i = 0; i <= 5; i++) Set(mod, fn, 8, i, bit(i));
            Set(mod, fn, 8, 7, bit(6));
            Set(mod, fn, 8, 8, bit(7));
            Set(mod, fn, 7, 8, bit(8));
            for (int i = 9; i < 15; i++) Set(mod, fn, 14 - i, 8, bit(i));
            for (int i = 0; i < 8; i++) Set(mod, fn, size - 1 - i, 8, bit(i));
            for (int i = 8; i < 15; i++) Set(mod, fn, 8, size - 15 + i, bit(i));
            Set(mod, fn, 8, size - 8, true);
        }

        static void ApplyMask(bool[,] mod, bool[,] fn, int size, int m)
        {
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    if (fn[y, x]) continue;
                    bool inv;
                    switch (m)
                    {
                        case 0: inv = (x + y) % 2 == 0; break;
                        case 1: inv = y % 2 == 0; break;
                        case 2: inv = x % 3 == 0; break;
                        case 3: inv = (x + y) % 3 == 0; break;
                        case 4: inv = (x / 3 + y / 2) % 2 == 0; break;
                        case 5: inv = x * y % 2 + x * y % 3 == 0; break;
                        case 6: inv = (x * y % 2 + x * y % 3) % 2 == 0; break;
                        default: inv = ((x + y) % 2 + x * y % 3) % 2 == 0; break;
                    }
                    if (inv) mod[y, x] = !mod[y, x];
                }
        }

        static int Penalty(bool[,] m, int size)
        {
            int score = 0, dark = 0;
            for (int pass = 0; pass < 2; pass++)
                for (int a = 0; a < size; a++)
                {
                    int run = 1;
                    for (int b = 1; b < size; b++)
                    {
                        bool cur = pass == 0 ? m[a, b] : m[b, a];
                        bool prev = pass == 0 ? m[a, b - 1] : m[b - 1, a];
                        if (cur == prev) { run++; if (run == 5) score += 3; else if (run > 5) score++; }
                        else run = 1;
                    }
                }
            for (int y = 0; y < size - 1; y++)
                for (int x = 0; x < size - 1; x++)
                {
                    bool c = m[y, x];
                    if (c == m[y, x + 1] && c == m[y + 1, x] && c == m[y + 1, x + 1]) score += 3;
                }
            for (int y = 0; y < size; y++) for (int x = 0; x < size; x++) if (m[y, x]) dark++;
            int total = size * size;
            int k = (Math.Abs(dark * 20 - total * 10) + total - 1) / total - 1;
            score += Math.Max(0, k) * 10;
            return score;
        }

        static int GfMul(int x, int y)
        {
            int z = 0;
            for (int i = 7; i >= 0; i--)
            {
                z = (z << 1) ^ ((z >> 7) * 0x11D);
                z ^= ((y >> i) & 1) * x;
            }
            return z;
        }

        static byte[] RsDivisor(int degree)
        {
            byte[] r = new byte[degree];
            r[degree - 1] = 1;
            int root = 1;
            for (int i = 0; i < degree; i++)
            {
                for (int j = 0; j < degree; j++)
                {
                    r[j] = (byte)GfMul(r[j], root);
                    if (j + 1 < degree) r[j] ^= r[j + 1];
                }
                root = GfMul(root, 0x02);
            }
            return r;
        }

        static byte[] RsRemainder(byte[] data, byte[] divisor)
        {
            byte[] r = new byte[divisor.Length];
            foreach (byte b in data)
            {
                int factor = b ^ r[0];
                Array.Copy(r, 1, r, 0, r.Length - 1);
                r[r.Length - 1] = 0;
                for (int i = 0; i < r.Length; i++) r[i] ^= (byte)GfMul(divisor[i], factor);
            }
            return r;
        }

        // ---------- desenho ----------

        public static Bitmap ToBitmap(string text, int pixelsPerModule)
        {
            bool[,] m = Encode(text);
            int n = m.GetLength(0), quiet = 4, px = pixelsPerModule;
            int dim = (n + quiet * 2) * px;
            Bitmap bmp = new Bitmap(dim, dim);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.White);
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                        if (m[y, x]) g.FillRectangle(Brushes.Black, (x + quiet) * px, (y + quiet) * px, px, px);
            }
            return bmp;
        }

        public static string ToSvg(string text)
        {
            bool[,] m = Encode(text);
            int n = m.GetLength(0), q = 4, dim = n + q * 2;
            StringBuilder sb = new StringBuilder();
            sb.Append("<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 ").Append(dim).Append(' ').Append(dim)
              .Append("\" shape-rendering=\"crispEdges\"><rect width=\"100%\" height=\"100%\" fill=\"#fff\"/><path fill=\"#000\" d=\"");
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                    if (m[y, x]) sb.Append('M').Append(x + q).Append(',').Append(y + q).Append("h1v1h-1z");
            sb.Append("\"/></svg>");
            return sb.ToString();
        }
    }
}
