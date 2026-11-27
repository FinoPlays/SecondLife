// LZO1X-Entpacker in reinem C# (fuer alte TMNF-Dateien), damit keine native DLL noetig ist.
// Nach dem Ablauf von lzo1x_decompress_safe (minilzo), mit Grenzpruefungen.
using System;
using System.IO;

namespace SecondSkin
{
    public sealed class ManagedLzo : GBX.NET.Extensions.ILzo
    {
        public void Decompress(in Span<byte> input, byte[] output)
        {
            var src = input.ToArray();
            int n = Lzo1x.Decompress(src, output);
            if (n != output.Length) throw new InvalidDataException("LZO: " + n + " statt " + output.Length + " Bytes");
        }

        public byte[] Compress(byte[] data) { throw new NotSupportedException("LZO-Packen wird nicht gebraucht"); }
    }

    public static class Lzo1x
    {
        static InvalidDataException Bad() { return new InvalidDataException("LZO-Daten beschädigt"); }

        public static int Decompress(byte[] ip_, byte[] op_)
        {
            int ip = 0, op = 0, t, m;
            int inLen = ip_.Length, outLen = op_.Length;

            if (inLen == 0) throw Bad();
            if (ip_[0] > 17)
            {
                t = ip_[ip++] - 17;
                if (t < 4) goto match_next;
                Lit(ip_, ref ip, op_, ref op, t, inLen, outLen);
                goto first_literal_run;
            }

        loop:
            if (ip >= inLen) throw Bad();
            t = ip_[ip++];
            if (t >= 16) goto match;
            if (t == 0)
            {
                while (true) { if (ip >= inLen) throw Bad(); if (ip_[ip] != 0) break; t += 255; ip++; }
                t += 15 + ip_[ip++];
            }
            Lit(ip_, ref ip, op_, ref op, t + 3, inLen, outLen);

        first_literal_run:
            if (ip >= inLen) throw Bad();
            t = ip_[ip++];
            if (t >= 16) goto match;
            if (ip >= inLen) throw Bad();
            m = op - (1 + 0x0800) - (t >> 2) - (ip_[ip++] << 2);
            Copy(op_, ref op, m, 3, outLen);
            goto match_done;

        match:
            if (t >= 64)
            {
                if (ip >= inLen) throw Bad();
                m = op - 1 - ((t >> 2) & 7) - (ip_[ip++] << 3);
                t = (t >> 5) - 1;
                Copy(op_, ref op, m, t + 2, outLen);
                goto match_done;
            }
            else if (t >= 32)
            {
                t &= 31;
                if (t == 0)
                {
                    while (true) { if (ip >= inLen) throw Bad(); if (ip_[ip] != 0) break; t += 255; ip++; }
                    t += 31 + ip_[ip++];
                }
                if (ip + 1 >= inLen) throw Bad();
                m = op - 1 - ((ip_[ip] | (ip_[ip + 1] << 8)) >> 2);
                ip += 2;
            }
            else if (t >= 16)
            {
                m = op - ((t & 8) << 11);
                t &= 7;
                if (t == 0)
                {
                    while (true) { if (ip >= inLen) throw Bad(); if (ip_[ip] != 0) break; t += 255; ip++; }
                    t += 7 + ip_[ip++];
                }
                if (ip + 1 >= inLen) throw Bad();
                m -= (ip_[ip] | (ip_[ip + 1] << 8)) >> 2;
                ip += 2;
                if (m == op) return op;   // Ende
                m -= 0x4000;
            }
            else
            {
                if (ip >= inLen) throw Bad();
                m = op - 1 - (t >> 2) - (ip_[ip++] << 2);
                Copy(op_, ref op, m, 2, outLen);
                goto match_done;
            }
            Copy(op_, ref op, m, t + 2, outLen);

        match_done:
            t = ip_[ip - 2] & 3;
            if (t == 0) goto loop;

        match_next:
            Lit(ip_, ref ip, op_, ref op, t, inLen, outLen);
            if (ip >= inLen) throw Bad();
            t = ip_[ip++];
            goto match;
        }

        static void Lit(byte[] s, ref int ip, byte[] d, ref int op, int n, int inLen, int outLen)
        {
            if (ip + n > inLen || op + n > outLen) throw Bad();
            Buffer.BlockCopy(s, ip, d, op, n);
            ip += n; op += n;
        }

        static void Copy(byte[] d, ref int op, int m, int n, int outLen)
        {
            if (m < 0 || op + n > outLen) throw Bad();
            for (int i = 0; i < n; i++) d[op++] = d[m++];   // darf ueberlappen
        }
    }
}
