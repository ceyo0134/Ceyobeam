using System;
using System.Collections.Generic;

namespace Ceyobeam.Cekirdek
{
    /// <summary>Dunyadaki sabit cisim: dondurulmus kutu ya da dik silindir (direk, agac).</summary>
    public class Cisim
    {
        public bool silindir;
        public V3 c;                 // merkez (silindirde taban)
        public V3 ex, ey, ez;        // eksenler
        public double hx, hy, hz;    // yari olculer
        public double r, boy;        // silindir
        public double surt = .55;
        public double dayanim;       // 0: kirilmaz; >0: bu kuvvet (N) asilinca devrilir
        public bool yikildi;
        public int gorsel = -1;      // Unity tarafinda hangi nesne
        public int tur;
        public double minx, maxx, minz, maxz, maxy;

        public static Cisim Kutu(V3 c, double hx, double hy, double hz, double yaw = 0, double pitch = 0)
        {
            Cisim k = new Cisim { c = c, hx = hx, hy = hy, hz = hz };
            double cy = Math.Cos(yaw), sy = Math.Sin(yaw), cp = Math.Cos(pitch), sp = Math.Sin(pitch);
            k.ex = new V3(cy, 0, -sy);
            k.ez = new V3(sy * cp, sp, cy * cp);   // pitch > 0: +z ucu yukari
            k.ey = V3.Cross(k.ez, k.ex);
            k.Sinir();
            return k;
        }

        public static Cisim Direk(V3 taban, double r, double boy, double dayanim = 0)
        {
            Cisim k = new Cisim { silindir = true, c = taban, r = r, boy = boy, dayanim = dayanim };
            k.ex = new V3(1, 0, 0); k.ey = new V3(0, 1, 0); k.ez = new V3(0, 0, 1);
            k.Sinir();
            return k;
        }

        void Sinir()
        {
            double wx, wz, wy;
            if (silindir) { wx = wz = r; wy = boy; maxy = c.y + boy; }
            else
            {
                wx = Math.Abs(ex.x) * hx + Math.Abs(ey.x) * hy + Math.Abs(ez.x) * hz;
                wz = Math.Abs(ex.z) * hx + Math.Abs(ey.z) * hy + Math.Abs(ez.z) * hz;
                wy = Math.Abs(ex.y) * hx + Math.Abs(ey.y) * hy + Math.Abs(ez.y) * hz;
                maxy = c.y + wy;
            }
            minx = c.x - wx; maxx = c.x + wx; minz = c.z - wz; maxz = c.z + wz;
        }
    }

    public interface IZemin
    {
        /// <summary>Zemin yuksekligi, normali ve yuzey turu (0 asfalt, 1 cim, 2 toprak, 3 beton).</summary>
        void Zemin(double x, double z, out double h, out V3 n, out int yuzey);
    }

    public class CisimIzgara
    {
        const double H = 12;
        readonly Dictionary<long, List<Cisim>> hucre = new Dictionary<long, List<Cisim>>();
        public readonly List<Cisim> hepsi = new List<Cisim>();
        int damga;
        readonly Dictionary<Cisim, int> gorulen = new Dictionary<Cisim, int>();

        static long K(int i, int j) { return ((long)i << 32) ^ (uint)j; }

        public Cisim Ekle(Cisim c)
        {
            hepsi.Add(c);
            int x0 = (int)Math.Floor(c.minx / H), x1 = (int)Math.Floor(c.maxx / H), z0 = (int)Math.Floor(c.minz / H), z1 = (int)Math.Floor(c.maxz / H);
            for (int i = x0; i <= x1; i++)
                for (int j = z0; j <= z1; j++)
                {
                    List<Cisim> l;
                    if (!hucre.TryGetValue(K(i, j), out l)) hucre[K(i, j)] = l = new List<Cisim>();
                    l.Add(c);
                }
            return c;
        }

        readonly List<Cisim> gecici = new List<Cisim>();
        /// <summary>a'dan b'ye giden dogru bir cisme giriyorsa ilk giris orani (kamera icin); yoksa 1.</summary>
        public double Engel(V3 a, V3 b)
        {
            const double P = .3; Bul(Math.Min(a.x, b.x) - P, Math.Max(a.x, b.x) + P, Math.Min(a.y, b.y) - P, Math.Min(a.z, b.z) - P, Math.Max(a.z, b.z) + P, gecici); double en = 1; V3 d = b - a;
            foreach (Cisim c in gecici)
            {
                if (c.silindir) continue; V3 o = a - c.c; double t0 = 0, t1 = 1; V3[] e = { c.ex, c.ey, c.ez }; double[] h = { c.hx + P, c.hy + P, c.hz + P }; bool ic = true;
                for (int k = 0; k < 3 && t0 <= t1; k++)
                {
                    double q = V3.Dot(o, e[k]), v = V3.Dot(d, e[k]); if (Math.Abs(q) > h[k]) ic = false; if (Math.Abs(v) < 1e-9) { if (Math.Abs(q) > h[k]) t0 = 2; continue; }
                    double x = (-h[k] - q) / v, y = (h[k] - q) / v; if (x > y) { double z = x; x = y; y = z; } if (x > t0) t0 = x; if (y < t1) t1 = y;
                }
                if (!ic && t0 <= t1 && t0 < en) en = t0;
            }
            return en;
        }

        public void Bul(double minx, double maxx, double miny, double minz, double maxz, List<Cisim> sonuc) { lock (gorulen) Bul_(minx, maxx, miny, minz, maxz, sonuc); }      // arabalar ayri is parcaciklarinda sorabilir
        void Bul_(double minx, double maxx, double miny, double minz, double maxz, List<Cisim> sonuc)
        {
            sonuc.Clear();
            damga++;
            int x0 = (int)Math.Floor(minx / H), x1 = (int)Math.Floor(maxx / H), z0 = (int)Math.Floor(minz / H), z1 = (int)Math.Floor(maxz / H);
            if ((long)(x1 - x0 + 1) * (z1 - z0 + 1) > 400) return;
            for (int i = x0; i <= x1; i++)
                for (int j = z0; j <= z1; j++)
                {
                    List<Cisim> l;
                    if (!hucre.TryGetValue(K(i, j), out l)) continue;
                    for (int q = 0; q < l.Count; q++)
                    {
                        Cisim c = l[q];
                        if (c.yikildi || c.maxx < minx || c.minx > maxx || c.maxz < minz || c.minz > maxz || c.maxy < miny) continue;
                        int d;
                        if (gorulen.TryGetValue(c, out d) && d == damga) continue;
                        gorulen[c] = damga;
                        sonuc.Add(c);
                    }
                }
        }
    }
}
