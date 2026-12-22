using System;
using System.Collections.Generic;
using System.Globalization;

namespace Ceyobeam.Cekirdek
{
    /// <summary>Oyuncunun MODLAR menusunden ya da mod dosyasindan verdigi surus ayarlari.</summary>
    public class AracAyar
    {
        public static readonly string[] Ad = { "hiz", "guc", "agirlik", "tutus", "suspansiyon", "fren", "saglamlik" };
        public static readonly double[] Alt = { 60, 40, 500, .4, .4, .3, .3 }, Ust = { 500, 2000, 6000, 1.8, 2.5, 2, 4 }, Adim = { 20, 20, 50, .05, .1, .1, .1 };
        public double[] d = { 320, 510, 1634, 1, 1, 1, 1 };   // km/s, beygir, kg, kat, kat, kat, kat
        public int cekis = 1;                                 // 0 on, 1 arka, 2 dort

        public AracAyar Kopya() { return new AracAyar { d = (double[])d.Clone(), cekis = cekis }; }
        public void Sinirla() { for (int i = 0; i < d.Length; i++) d[i] = double.IsNaN(d[i]) ? 1 : M.Clamp(d[i], Alt[i], Ust[i]); if (cekis < 0 || cekis > 2) cekis = 1; }
        public void Degistir(int i, int yon) { d[i] = M.Clamp(Math.Round((d[i] + yon * Adim[i]) / Adim[i]) * Adim[i], Alt[i], Ust[i]); }
        public bool Ayni(AracAyar o) { for (int i = 0; i < d.Length; i++) if (Math.Abs(d[i] - o.d[i]) > 1e-6) return false; return cekis == o.cekis; }

        public static readonly string[] CekisAd = { "on", "arka", "dort" };
        public string Yaz()
        {
            string s = "{\n"; for (int i = 0; i < Ad.Length; i++) s += "  \"" + Ad[i] + "\": " + d[i].ToString("0.###", CultureInfo.InvariantCulture) + ",\n";
            return s + "  \"cekis\": \"" + CekisAd[cekis] + "\"\n}\n";
        }
        /// <summary>Json nesnesindeki bilinen alanlari ustune yazar; eksik ya da bozuk alan eski degerinde kalir.</summary>
        public void Oku(object json)
        {
            Dictionary<string, object> o = json as Dictionary<string, object>; if (o == null) return; object v;
            for (int i = 0; i < Ad.Length; i++) if (o.TryGetValue(Ad[i], out v)) { double q; if (v is double) d[i] = (double)v; else if (v is string && double.TryParse((string)v, NumberStyles.Float, CultureInfo.InvariantCulture, out q)) d[i] = q; }
            if (o.TryGetValue("cekis", out v))
            {
                string s = Isim.Sade(v as string ?? ""); if (s.StartsWith("on") || s == "fwd") cekis = 0; else if (s.StartsWith("arka") || s == "rwd") cekis = 1; else if (s.StartsWith("dort") || s.StartsWith("4") || s == "awd") cekis = 2;
            }
            Sinirla();
        }
    }

    /// <summary>Bavara iskeletinin olcusunden baska bir arabanin olcusune, eksen eksen parcali dogrusal esleme.</summary>
    public class Esleme
    {
        // referans kesitler (Bavara M Sport)
        public static readonly double[] TZ = { 2.286, 1.427, -1.427, -2.522 }, TY = { 0, .318, .93, 1.427 }, TX = { 0, .804, .943 };
        public const double TR = .335, TG = .11;
        public double[] z = (double[])TZ.Clone(), y = (double[])TY.Clone(), xOn = (double[])TX.Clone(), xAr = (double[])TX.Clone();

        static double Ara(double[] t, double[] m, double v)
        {
            int n = t.Length; bool artan = t[1] > t[0]; int i = 0; while (i < n - 2 && (artan ? v > t[i + 1] : v < t[i + 1])) i++;
            return m[i] + (m[i + 1] - m[i]) * (v - t[i]) / (t[i + 1] - t[i]);
        }
        public V3 Yer(V3 p) { return Yer(p.x, p.y, p.z); }
        public V3 Yer(double px, double py, double pz)
        {
            double k = M.Clamp01((pz - TZ[2]) / (TZ[1] - TZ[2])), a = Math.Abs(px), xx = Ara(TX, xOn, a) * k + Ara(TX, xAr, a) * (1 - k);
            return new V3(px < 0 ? -xx : xx, Ara(TY, y, py), Ara(TZ, z, pz));
        }
    }
}
