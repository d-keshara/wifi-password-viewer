// A small QR code encoder (ISO/IEC 18004): byte mode, error correction M, versions 1 to 10 (up to 213 bytes).
// Enough for any WiFi name and password, so the app needs no outside library.
using System;
using System.Collections.Generic;
using System.Text;

public static class QrCode
{
    static readonly int[] EccPerBlock = { 10, 16, 26, 18, 24, 16, 18, 22, 22, 26 };
    static readonly int[] Blocks = { 1, 1, 1, 2, 2, 4, 4, 4, 5, 5 };

    // mask -1 picks the best of the eight patterns
    public static bool[,] Encode(string text, int mask)
    {
        byte[] bytes = Encoding.UTF8.GetBytes(text);
        int version = 0, dataLen = 0;
        for (int v = 1; v <= 10; v++)
        {
            int capacity = RawBytes(v) - EccPerBlock[v - 1] * Blocks[v - 1];
            if (4 + (v < 10 ? 8 : 16) + bytes.Length * 8 <= capacity * 8) { version = v; dataLen = capacity; break; }
        }
        if (version == 0) throw new ArgumentException("Too long for a QR code.");

        var bits = new List<bool>();
        Add(bits, 4, 4);                                  // byte mode
        Add(bits, bytes.Length, version < 10 ? 8 : 16);
        foreach (byte b in bytes) Add(bits, b, 8);
        Add(bits, 0, Math.Min(4, dataLen * 8 - bits.Count));
        Add(bits, 0, (8 - bits.Count % 8) % 8);
        for (int pad = 0xEC; bits.Count < dataLen * 8; pad ^= 0xEC ^ 0x11) Add(bits, pad, 8);
        var data = new byte[dataLen];
        for (int i = 0; i < bits.Count; i++) if (bits[i]) data[i / 8] |= (byte)(0x80 >> (i % 8));

        byte[] codewords = Interleave(data, version);
        int size = version * 4 + 17;
        var dark = new bool[size, size];                  // [y, x]
        var fixedCell = new bool[size, size];
        DrawPatterns(dark, fixedCell, version);
        DrawData(dark, fixedCell, codewords);

        if (mask < 0)
        {
            int best = int.MaxValue;
            for (int m = 0; m < 8; m++)
            {
                ApplyMask(dark, fixedCell, m); DrawFormat(dark, fixedCell, m);
                int penalty = Penalty(dark);
                if (penalty < best) { best = penalty; mask = m; }
                ApplyMask(dark, fixedCell, m);            // XOR again undoes it
            }
        }
        ApplyMask(dark, fixedCell, mask); DrawFormat(dark, fixedCell, mask);
        return dark;
    }

    static void Add(List<bool> bits, int value, int length)
    {
        for (int i = length - 1; i >= 0; i--) bits.Add(((value >> i) & 1) != 0);
    }

    static int RawBytes(int v)
    {
        int result = (16 * v + 128) * v + 64;
        if (v >= 2) { int n = v / 7 + 2; result -= (25 * n - 10) * n - 55; if (v >= 7) result -= 36; }
        return result / 8;
    }

    static byte Multiply(int x, int y)
    {
        int z = 0;
        for (int i = 7; i >= 0; i--) { z = (z << 1) ^ ((z >> 7) * 0x11D); z ^= ((y >> i) & 1) * x; }
        return (byte)z;
    }

    static byte[] Interleave(byte[] data, int version)
    {
        int blocks = Blocks[version - 1], ecc = EccPerBlock[version - 1], raw = RawBytes(version);
        int shortBlocks = blocks - raw % blocks, shortData = raw / blocks - ecc;

        // Reed-Solomon generator polynomial
        var gen = new byte[ecc]; gen[ecc - 1] = 1; int root = 1;
        for (int i = 0; i < ecc; i++)
        {
            for (int j = 0; j < ecc; j++) { gen[j] = Multiply(gen[j], root); if (j + 1 < ecc) gen[j] ^= gen[j + 1]; }
            root = Multiply(root, 2);
        }

        var parts = new List<byte[]>(); var checks = new List<byte[]>();
        for (int b = 0, at = 0; b < blocks; b++)
        {
            var part = new byte[shortData + (b < shortBlocks ? 0 : 1)];
            Array.Copy(data, at, part, 0, part.Length); at += part.Length;
            var rem = new byte[ecc];
            foreach (byte value in part)
            {
                int factor = value ^ rem[0];
                Array.Copy(rem, 1, rem, 0, ecc - 1); rem[ecc - 1] = 0;
                for (int j = 0; j < ecc; j++) rem[j] ^= Multiply(gen[j], factor);
            }
            parts.Add(part); checks.Add(rem);
        }
        var result = new List<byte>();
        for (int i = 0; i <= shortData; i++) foreach (var part in parts) if (i < part.Length) result.Add(part[i]);
        for (int i = 0; i < ecc; i++) foreach (var check in checks) result.Add(check[i]);
        return result.ToArray();
    }

    static void Set(bool[,] dark, bool[,] fixedCell, int x, int y, bool on) { dark[y, x] = on; fixedCell[y, x] = true; }

    static void DrawPatterns(bool[,] dark, bool[,] fixedCell, int version)
    {
        int size = dark.GetLength(0);
        for (int i = 0; i < size; i++) { Set(dark, fixedCell, 6, i, i % 2 == 0); Set(dark, fixedCell, i, 6, i % 2 == 0); }

        // Three finder squares with their white border
        foreach (var c in new[] { new[] { 3, 3 }, new[] { size - 4, 3 }, new[] { 3, size - 4 } })
            for (int dy = -4; dy <= 4; dy++)
                for (int dx = -4; dx <= 4; dx++)
                {
                    int x = c[0] + dx, y = c[1] + dy, d = Math.Max(Math.Abs(dx), Math.Abs(dy));
                    if (x >= 0 && x < size && y >= 0 && y < size) Set(dark, fixedCell, x, y, d != 2 && d != 4);
                }

        if (version >= 2)
        {
            int n = version / 7 + 2, step = (version * 4 + n * 2 + 1) / (n * 2 - 2) * 2;
            var pos = new int[n]; pos[0] = 6;
            for (int i = n - 1, p = size - 7; i >= 1; i--, p -= step) pos[i] = p;
            for (int i = 0; i < n; i++)
                for (int j = 0; j < n; j++)
                {
                    if ((i == 0 && j == 0) || (i == 0 && j == n - 1) || (i == n - 1 && j == 0)) continue;
                    for (int dy = -2; dy <= 2; dy++)
                        for (int dx = -2; dx <= 2; dx++)
                            Set(dark, fixedCell, pos[i] + dx, pos[j] + dy, Math.Max(Math.Abs(dx), Math.Abs(dy)) != 1);
                }
        }

        DrawFormat(dark, fixedCell, 0);                   // reserves the cells

        if (version >= 7)
        {
            int rem = version;
            for (int i = 0; i < 12; i++) rem = (rem << 1) ^ ((rem >> 11) * 0x1F25);
            int bits = (version << 12) | rem;
            for (int i = 0; i < 18; i++)
            {
                bool on = ((bits >> i) & 1) != 0; int a = size - 11 + i % 3, b = i / 3;
                Set(dark, fixedCell, a, b, on); Set(dark, fixedCell, b, a, on);
            }
        }
    }

    static void DrawFormat(bool[,] dark, bool[,] fixedCell, int mask)
    {
        int size = dark.GetLength(0), data = mask;        // error correction M is 00
        int rem = data;
        for (int i = 0; i < 10; i++) rem = (rem << 1) ^ ((rem >> 9) * 0x537);
        int bits = ((data << 10) | rem) ^ 0x5412;
        Func<int, bool> bit = i => ((bits >> i) & 1) != 0;

        for (int i = 0; i <= 5; i++) Set(dark, fixedCell, 8, i, bit(i));
        Set(dark, fixedCell, 8, 7, bit(6)); Set(dark, fixedCell, 8, 8, bit(7)); Set(dark, fixedCell, 7, 8, bit(8));
        for (int i = 9; i < 15; i++) Set(dark, fixedCell, 14 - i, 8, bit(i));
        for (int i = 0; i < 8; i++) Set(dark, fixedCell, size - 1 - i, 8, bit(i));
        for (int i = 8; i < 15; i++) Set(dark, fixedCell, 8, size - 15 + i, bit(i));
        Set(dark, fixedCell, 8, size - 8, true);
    }

    static void DrawData(bool[,] dark, bool[,] fixedCell, byte[] data)
    {
        int size = dark.GetLength(0), i = 0;
        for (int right = size - 1; right >= 1; right -= 2)
        {
            if (right == 6) right = 5;
            for (int step = 0; step < size; step++)
                for (int j = 0; j < 2; j++)
                {
                    int x = right - j;
                    int y = ((right + 1) & 2) == 0 ? size - 1 - step : step;
                    if (!fixedCell[y, x] && i < data.Length * 8)
                    {
                        dark[y, x] = ((data[i >> 3] >> (7 - (i & 7))) & 1) != 0;
                        i++;
                    }
                }
        }
    }

    static void ApplyMask(bool[,] dark, bool[,] fixedCell, int mask)
    {
        int size = dark.GetLength(0);
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                if (fixedCell[y, x]) continue;
                bool flip;
                switch (mask)
                {
                    case 0: flip = (x + y) % 2 == 0; break;
                    case 1: flip = y % 2 == 0; break;
                    case 2: flip = x % 3 == 0; break;
                    case 3: flip = (x + y) % 3 == 0; break;
                    case 4: flip = (x / 3 + y / 2) % 2 == 0; break;
                    case 5: flip = x * y % 2 + x * y % 3 == 0; break;
                    case 6: flip = (x * y % 2 + x * y % 3) % 2 == 0; break;
                    default: flip = ((x + y) % 2 + x * y % 3) % 2 == 0; break;
                }
                dark[y, x] ^= flip;
            }
    }

    // Lower is easier for a camera to read
    static int Penalty(bool[,] dark)
    {
        int size = dark.GetLength(0), result = 0, total = 0;
        for (int across = 0; across < 2; across++)
            for (int a = 0; a < size; a++)
            {
                var line = new StringBuilder("0000");
                for (int b = 0; b < size; b++) line.Append((across == 0 ? dark[a, b] : dark[b, a]) ? '1' : '0');
                line.Append("0000");
                string s = line.ToString();
                for (int i = 4, run = 1; i < size + 4; i++, run++)
                    if (i == size + 3 || s[i] != s[i + 1]) { if (run >= 5) result += run - 2; run = 0; }
                for (int i = 0; i + 11 <= s.Length; i++)
                {
                    string part = s.Substring(i, 11);
                    if (part == "00001011101" || part == "10111010000") result += 40;
                }
            }
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                if (dark[y, x]) total++;
                if (x < size - 1 && y < size - 1 && dark[y, x] == dark[y, x + 1] && dark[y, x] == dark[y + 1, x] && dark[y, x] == dark[y + 1, x + 1]) result += 3;
            }
        result += ((Math.Abs(total * 20 - size * size * 10) + size * size - 1) / (size * size) - 1) * 10;
        return result;
    }
}
