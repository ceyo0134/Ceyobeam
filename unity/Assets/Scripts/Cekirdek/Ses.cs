using System;
using System.Collections.Generic;

namespace Ceyobeam.Cekirdek
{
    /// <summary>Moddan gelen motor sesi: WAV okur, en duzgun yerini bulur ve dikissiz donguye cevirir.</summary>
    public class Ses
    {
        public float[] d; public int hz; public double devir = 3000;

        public static Ses Oku(byte[] b, double devir)
        {
            if (b == null || b.Length < 44 || b[0] != 'R' || b[1] != 'I' || b[2] != 'F' || b[3] != 'F' || b[8] != 'W' || b[9] != 'A') throw new ModHata("Motor sesi WAV değil.");
            int o = 12, tur = 0, kan = 0, hz = 0, bit = 0, vo = -1, vn = 0;
            while (o + 8 <= b.Length)
            {
                string ad = "" + (char)b[o] + (char)b[o + 1] + (char)b[o + 2] + (char)b[o + 3]; int n = BitConverter.ToInt32(b, o + 4); o += 8; if (n < 0 || n > b.Length - o) n = b.Length - o;
                if (ad == "fmt " && n >= 16) { tur = BitConverter.ToUInt16(b, o); kan = BitConverter.ToUInt16(b, o + 2); hz = BitConverter.ToInt32(b, o + 4); bit = BitConverter.ToUInt16(b, o + 14); if (tur == 0xFFFE && n >= 26) tur = BitConverter.ToUInt16(b, o + 24); }
                else if (ad == "data" && vo < 0) { vo = o; vn = n; }
                o += n + (n & 1);
            }
            bool uygun = tur == 1 && (bit == 8 || bit == 16 || bit == 24 || bit == 32) || tur == 3 && bit == 32; if (vo < 0 || !uygun || kan < 1 || kan > 8 || hz < 8000 || hz > 192000) throw new ModHata("Motor sesinin biçimi desteklenmiyor. 16 bit PCM WAV olmalı.");
            int w = bit / 8, say = (int)Math.Min(vn / (w * kan), 60L * hz), bol = Math.Max(1, (int)Math.Round(hz / 32000.0)); float[] m = new float[say / bol];
            for (int i = 0; i < m.Length; i++)
            {   // tek kanala indir, gerekirse seyrelt
                double t = 0; for (int s = 0; s < bol; s++) for (int k = 0; k < kan; k++) { int q = vo + ((i * bol + s) * kan + k) * w; t += w == 1 ? (b[q] - 128) / 128.0 : w == 2 ? BitConverter.ToInt16(b, q) / 32768.0 : w == 3 ? ((b[q] << 8 | b[q + 1] << 16 | b[q + 2] << 24) >> 8) / 8388608.0 : tur == 3 ? BitConverter.ToSingle(b, q) : BitConverter.ToInt32(b, q) / 2147483648.0; }
                m[i] = (float)(t / (bol * kan)); if (float.IsNaN(m[i]) || float.IsInfinity(m[i])) m[i] = 0;
            }
            Ses r = new Ses { hz = hz / bol, devir = devir >= 500 && devir <= 12000 ? devir : 3000 }; r.d = Dongu(m, r.hz); return r;
        }

        static float[] Dongu(float[] m, int hz)
        {
            double ort = 0; foreach (float f in m) ort += f; ort /= Math.Max(1, m.Length); double top = 0; for (int i = 0; i < m.Length; i++) { m[i] -= (float)ort; top += m[i] * (double)m[i]; }
            if (m.Length < hz * .3) throw new ModHata("Motor sesi çok kısa. En az yarım saniye olmalı."); if (Math.Sqrt(top / m.Length) < .0015) throw new ModHata("Motor sesi boş (sessiz).");
            // 50 ms parcalarin gurlugu ve tizligi; en az degisen bolge dongu olur (gaza basma, vites, sessizlik disarida kalir)
            int p = hz / 20, n = m.Length / p; double[] g = new double[n], z = new double[n]; double en = 0;
            for (int i = 0; i < n; i++) { int c = 0; for (int k = i * p; k < (i + 1) * p; k++) { g[i] += m[k] * m[k]; if (k > 0 && m[k] > 0 != m[k - 1] > 0) c++; } g[i] = Math.Sqrt(g[i] / p); z[i] = c + 2; en = Math.Max(en, g[i]); }
            int boy = Math.Min(n, 56), bas = 0; double iyi = 1e9;
            for (int i = 0; i + boy <= n; i++)
            {
                double a = 0, b = 0; for (int k = i; k < i + boy; k++) { a += g[k]; b += z[k]; } a /= boy; b /= boy; double va = 0, vb = 0; for (int k = i; k < i + boy; k++) { va += (g[k] - a) * (g[k] - a); vb += (z[k] - b) * (z[k] - b); }
                double puan = Math.Sqrt(va / boy) / (a + 1e-6) + Math.Sqrt(vb / boy) / b + (a < en * .3 ? 5 : 0); if (puan < iyi) { iyi = puan; bas = i; }
            }
            int s0 = bas * p, L = boy * p, gec = Math.Min(hz / 8, L / 5), pen = Math.Min(hz / 25, gec), en2 = L - gec, son = en2; double ek = -2;
            // dongu sonu, basla en cok benzeyen yere alinir: dalga ayni fazda birlesir
            for (int e = en2 - Math.Min(hz / 12, L / 5); e <= en2; e++) { double xy = 0, xx = 1e-9, yy = 1e-9; for (int k = 0; k < pen; k += 2) { double x = m[s0 + k], y = m[s0 + e + k]; xy += x * y; xx += x * x; yy += y * y; } double c = xy / Math.Sqrt(xx * yy); if (c > ek) { ek = c; son = e; } }
            float[] r = new float[son]; double tepe = 1e-6;
            for (int i = 0; i < son; i++) { double v = m[s0 + i]; if (i < gec) { double t = (double)i / gec; v = ek > .5 ? v * t + m[s0 + son + i] * (1 - t) : v * Math.Sqrt(t) + m[s0 + son + i] * Math.Sqrt(1 - t); } r[i] = (float)v; }
            double k2 = 0; foreach (float f in r) { tepe = Math.Max(tepe, Math.Abs(f)); k2 += f * f; } double kat = Math.Min(.95 / tepe, .30 / Math.Sqrt(k2 / son)); for (int i = 0; i < son; i++) r[i] *= (float)kat; return r;
        }
    }
}
