using System;
using System.Collections.Generic;

namespace Ceyobeam.Cekirdek
{
    public enum Yuz { Asfalt, Kaldirim, Cim, Renk, Beton, CepheA, CepheB, CepheC, CepheD, CepheE, Vitrin, SAYI }
    public enum Esya { Lamba, Trafik, Tabela, Cop, Musluk, Koni, Varil, Bank, SAYI }

    /// <summary>Ucgen torbasi: Unity tarafi bunu Mesh'e cevirir.</summary>
    public class Orgu
    {
        public readonly List<float> p = new List<float>(), n = new List<float>(), uv = new List<float>(), c = new List<float>();
        public readonly List<int> t = new List<int>();
        public int V(V3 a, V3 nn, double u, double v, V3 col)
        {
            p.Add((float)a.x); p.Add((float)a.y); p.Add((float)a.z); n.Add((float)nn.x); n.Add((float)nn.y); n.Add((float)nn.z);
            uv.Add((float)u); uv.Add((float)v); c.Add((float)col.x); c.Add((float)col.y); c.Add((float)col.z); return p.Count / 3 - 1;
        }
        /// <summary>Saat yonunde (Unity on yuz) dortgen.</summary>
        public void Dort(V3 a, V3 b, V3 cc, V3 d, double u, double v, V3 col)
        {
            V3 nn = V3.Cross(b - a, d - a).Norm;
            int i = V(a, nn, 0, 0, col); V(b, nn, 0, v, col); V(cc, nn, u, v, col); V(d, nn, u, 0, col);
            t.Add(i); t.Add(i + 1); t.Add(i + 2); t.Add(i); t.Add(i + 2); t.Add(i + 3);
        }
    }

    /// <summary>
    /// "Ceyo Koyu": oyunun kendi ozgun sehri. Merkez caddeler, cevre yolu, parklar, sanayi bolgesi,
    /// guneyde carpisma test alani, doguda engebeli arazi. Tamami koddan, ayni tohumla uretilir.
    /// </summary>
    public class Sehir : IZemin
    {
        public const double HC = 4;                     // arazi izgarasi
        public const int HN = 440;                      // 1760 m
        public const double H0 = -880;
        public const double PARCA = 110;
        readonly float[] yuk = new float[(HN + 1) * (HN + 1)];
        readonly byte[] duzMu = new byte[HN * HN];
        public readonly CisimIzgara cisimler = new CisimIzgara();
        public readonly Dictionary<long, Orgu> orguler = new Dictionary<long, Orgu>();   // (parca, yuzey)
        public class EsyaYer { public Esya tur; public V3 yer; public double yaw; public Cisim cisim; }
        public readonly List<EsyaYer> esyalar = new List<EsyaYer>();
        public readonly List<KeyValuePair<string, double[]>> noktalar = new List<KeyValuePair<string, double[]>>();
        readonly Random r = new Random(4711);

        static readonly double[] YolX = { -330, -220, -110, 0, 110, 220, 330 }, YolZ = { -330, -220, -110, 0, 110, 220, 330 };
        static double Gen(int i) { return i == 3 ? 12 : (i == 0 || i == 6 ? 9 : 7.5); }   // yarim genislik

        public Sehir()
        {
            Arazi();
            Zeminler();
            Yollar();
            for (int i = 0; i < 6; i++) for (int j = 0; j < 6; j++) Ada(i, j);
            TestAlani();
            Cevre();
            noktalar.Add(new KeyValuePair<string, double[]>("Şehir Merkezi", new[] { 4.0, 0, -80, 0 }));
            noktalar.Add(new KeyValuePair<string, double[]>("Çarpışma Test Alanı", new[] { 0.0, 0, -455, Math.PI }));
            noktalar.Add(new KeyValuePair<string, double[]>("Yarım Köprü", new[] { -100.0, 0, -430, Math.PI }));
            noktalar.Add(new KeyValuePair<string, double[]>("Arazi Pisti", new[] { 425.0, 0, 0, Math.PI / 2 }));
            noktalar.Add(new KeyValuePair<string, double[]>("Çevre Yolu", new[] { -380.0, 0, -250, 0 }));
        }

        // ------------------------------------------------------------ arazi
        static double Dalga(double x, double z)
        {
            double a = Math.Sin(x * .031 + 1.3) * Math.Cos(z * .027) * 3.2 + Math.Sin(x * .062 - z * .045) * 1.5 + Math.Sin(z * .09 + x * .02) * .8;
            return a + 3.2;
        }
        double Ham(double x, double z)
        {
            double h = 0;
            h += Dalga(x, z) * M.Smooth(455, 520, x) * M.Smooth(-420, -350, z) * (1 - M.Smooth(380, 440, z));       // dogu arazisi
            double kn = Math.Max(Math.Max(Math.Abs(x) - 640, z - 480), -z - 760);                                    // dis daglar
            if (kn > 0) h += Math.Pow(kn, 1.25) * .20 * (1 + .35 * Math.Sin(x * .021) * Math.Cos(z * .024));
            return h;
        }
        static bool Patika(double x, double z)
        {   // arazide dolanan toprak yol
            if (x < 440 || x > 640) return false;
            double s = Math.Sin(z * .022) * 45 + 545; if (Math.Abs(x - s) < 6 && Math.Abs(z) < 330) return true;
            return Math.Abs(z) < 6 && x < s;
        }
        void Arazi()
        {
            for (int j = 0; j <= HN; j++) for (int i = 0; i <= HN; i++) yuk[j * (HN + 1) + i] = (float)Ham(H0 + i * HC, H0 + j * HC);
            for (int j = 0; j < HN; j++) for (int i = 0; i < HN; i++) duzMu[j * HN + i] = (byte)(yuk[j * (HN + 1) + i] == 0 && yuk[j * (HN + 1) + i + 1] == 0 && yuk[(j + 1) * (HN + 1) + i] == 0 && yuk[(j + 1) * (HN + 1) + i + 1] == 0 ? 1 : 0);
        }

        public void Zemin(double x, double z, out double h, out V3 n, out int yuzey)
        {
            double fx = (x - H0) / HC, fz = (z - H0) / HC; int i = (int)fx, j = (int)fz;
            if (fx < 0 || fz < 0 || i >= HN || j >= HN) { h = 0; n = new V3(0, 1, 0); yuzey = 1; return; }
            yuzey = Yuzey(x, z);
            if (duzMu[j * HN + i] == 1) { h = 0; n = new V3(0, 1, 0); return; }
            double u = fx - i, v = fz - j; int k = j * (HN + 1) + i;
            double a = yuk[k], b = yuk[k + 1], c = yuk[k + HN + 1], d = yuk[k + HN + 2], dx, dz;
            if (u > v) { dx = b - a; dz = d - b; } else { dx = d - c; dz = c - a; }     // gorsel ucgenlerle ayni bolme (a-d kosegeni)
            h = a + dx * u + dz * v;
            double l = 1 / Math.Sqrt(dx * dx + dz * dz + HC * HC); n = new V3(-dx * l, HC * l, -dz * l);
        }

        static int Yuzey(double x, double z)
        {
            if (Math.Abs(x) <= 345 && Math.Abs(z) <= 345) return 0;
            if (z < -345 && z > -720 && Math.Abs(x) < 190) return 0;
            if (z > -10 && z < 10 && x > 0 && x < 445) return 0;
            if (Math.Abs(x) < 395 && Math.Abs(z) < 395) { double d = CevreUzak(x, z); if (Math.Abs(d) < 10) return 0; }
            return Patika(x, z) ? 2 : 1;
        }
        static double CevreUzak(double x, double z)
        {   // koseleri yuvarlak kare cevre yolunun orta cizgisine uzaklik
            const double K = 375, RR = 90; double ax = Math.Abs(x) - (K - RR), az = Math.Abs(z) - (K - RR);
            double d = ax > 0 && az > 0 ? Math.Sqrt(ax * ax + az * az) : Math.Max(ax, az); return d - RR;
        }

        // ------------------------------------------------------------ yardimcilar
        static readonly V3 UST = new V3(0, 1, 0);
        Orgu O(double x, double z, Yuz y)
        {
            long k = (((long)Math.Floor(x / PARCA) + 100) * 1000 + (long)Math.Floor(z / PARCA) + 100) * 100 + (int)y; Orgu o;
            if (!orguler.TryGetValue(k, out o)) orguler[k] = o = new Orgu(); return o;
        }
        void Yer(double x0, double z0, double x1, double z1, double y, Yuz yz, V3 col, double doku = 8)
        {
            for (double x = x0; x < x1 - 1e-6;)
            {
                double xe = Math.Min(x1, (Math.Floor(x / PARCA + 1e-9) + 1) * PARCA);
                for (double z = z0; z < z1 - 1e-6;)
                {
                    double ze = Math.Min(z1, (Math.Floor(z / PARCA + 1e-9) + 1) * PARCA);
                    Orgu o = O((x + xe) / 2, (z + ze) / 2, yz);
                    int i = o.V(new V3(x, y, z), UST, x / doku, z / doku, col); o.V(new V3(x, y, ze), UST, x / doku, ze / doku, col); o.V(new V3(xe, y, ze), UST, xe / doku, ze / doku, col); o.V(new V3(xe, y, z), UST, xe / doku, z / doku, col);
                    o.t.Add(i); o.t.Add(i + 1); o.t.Add(i + 2); o.t.Add(i); o.t.Add(i + 2); o.t.Add(i + 3);
                    z = ze;
                }
                x = xe;
            }
        }
        static readonly V3 BEYAZ = new V3(.86, .86, .84), SARI = new V3(.92, .70, .12), KIRMIZI = new V3(.75, .10, .08);

        /// <summary>Kutu gorseli + (istenirse) carpisma cismi. yaw/pitch radyan.</summary>
        public Cisim Kutu(V3 c, double hx, double hy, double hz, Yuz yz, V3 col, double yaw = 0, double pitch = 0, bool cisim = true, double doku = 4, Yuz? ust = null, bool alt = false, double surt = .55)
        {
            Cisim k = Cisim.Kutu(c, hx, hy, hz, yaw, pitch); k.surt = surt;
            Orgu o = O(c.x, c.z, yz), u = O(c.x, c.z, ust ?? yz); V3 X = k.ex * hx, Y = k.ey * hy, Z = k.ez * hz;
            double du = 1 / doku;
            Yan(o, c, X, Y, Z, hx * 2 * du, hy * 2 * du, col); Yan(o, c, -X, Y, -Z, hx * 2 * du, hy * 2 * du, col);
            Yan(o, c, Z, Y, -X, hz * 2 * du, hy * 2 * du, col); Yan(o, c, -Z, Y, X, hz * 2 * du, hy * 2 * du, col);
            u.Dort(c - X + Y - Z, c - X + Y + Z, c + X + Y + Z, c + X + Y - Z, hx * 2 * du, hz * 2 * du, ust.HasValue ? new V3(.55, .55, .56) : col);
            if (alt) u.Dort(c - X - Y + Z, c - X - Y - Z, c + X - Y - Z, c + X - Y + Z, hx * 2 * du, hz * 2 * du, col);
            if (cisim) cisimler.Ekle(k);
            return k;
        }
        // Z yonune bakan yuz
        static void Yan(Orgu o, V3 c, V3 X, V3 Y, V3 Z, double u, double v, V3 col) { o.Dort(c + X - Y + Z, c + X + Y + Z, c - X + Y + Z, c - X - Y + Z, u, v, col); }

        public static void Silindir(Orgu o, V3 a, double r0, double r1, double boy, int n, V3 col, bool kapak = true)
        {
            for (int i = 0; i < n; i++)
            {
                double t0 = i * 2 * Math.PI / n, t1 = (i + 1) * 2 * Math.PI / n; V3 d0 = new V3(Math.Cos(t0), 0, Math.Sin(t0)), d1 = new V3(Math.Cos(t1), 0, Math.Sin(t1)); V3 up = new V3(0, boy, 0);
                int k = o.V(a + d0 * r0, d0, 0, 0, col); o.V(a + d0 * r1 + up, d0, 0, 1, col); o.V(a + d1 * r1 + up, d1, 1, 1, col); o.V(a + d1 * r0, d1, 1, 0, col);
                o.t.Add(k); o.t.Add(k + 1); o.t.Add(k + 2); o.t.Add(k); o.t.Add(k + 2); o.t.Add(k + 3);
                if (kapak && r1 > .001) { int q = o.V(a + up, UST, 0, 0, col); o.V(a + d1 * r1 + up, UST, 0, 0, col); o.V(a + d0 * r1 + up, UST, 0, 0, col); o.t.Add(q); o.t.Add(q + 1); o.t.Add(q + 2); }
            }
        }

        static readonly double[] EsyaR = { .11, .10, .05, .30, .14, .20, .30, .45 }, EsyaBoy = { 7.5, 5.2, 2.6, 1.0, .8, .72, .95, .8 }, EsyaGuc = { 42000, 38000, 9000, 3500, 16000, 300, 1200, 7000 };
        public void Koy(Esya e, double x, double z, double yaw, double y = -99)
        {
            double h; V3 n; int yz; if (y < -50) { Zemin(x, z, out h, out n, out yz); y = h; }
            Cisim c = Cisim.Direk(new V3(x, y, z), EsyaR[(int)e], EsyaBoy[(int)e], EsyaGuc[(int)e]); c.tur = (int)e; c.gorsel = esyalar.Count; cisimler.Ekle(c);
            esyalar.Add(new EsyaYer { tur = e, yer = new V3(x, y, z), yaw = yaw, cisim = c });
        }

        void Agac(double x, double z, double y, double b = 1)
        {
            Orgu o = O(x, z, Yuz.Renk); double s = b * (.8 + r.NextDouble() * .5), g = r.NextDouble() * .06;
            Silindir(o, new V3(x, y, z), .22 * s, .14 * s, 2.6 * s, 6, new V3(.27, .19, .12), false);
            V3 ye = new V3(.13 + g, .30 + g * 1.5, .10);
            for (int k = 0; k < 3; k++)
            {   // koseli tac: ust uste kirik toplar
                double rr = (1.7 - k * .35) * s, yy = y + (2.5 + k * 1.05) * s, ox = (r.NextDouble() - .5) * .7 * s, oz = (r.NextDouble() - .5) * .7 * s; V3 c0 = new V3(x + ox, yy, z + oz); V3 cl = ye * (.85 + k * .16);
                Silindir(o, c0 - new V3(0, rr * .15, 0), rr * .45, rr, rr * .55, 7, cl, false); Silindir(o, c0 + new V3(0, rr * .4, 0), rr, rr * .45, rr * .7, 7, cl * 1.1);
            }
            cisimler.Ekle(Cisim.Direk(new V3(x, y - .3, z), .24 * s, 3.4 * s));
        }

        // ------------------------------------------------------------ zemin gorseli
        void Zeminler()
        {
            V3 cim = new V3(1, 1, 1);
            Yer(-880, -880, -396.0, 880, -.02, Yuz.Cim, cim); // batisi asagida egimli kisimlar ayri cizilir
            // egimli hucreler
            for (int j = 0; j < HN; j++) for (int i = 0; i < HN; i++)
                {
                    if (duzMu[j * HN + i] == 1) continue;
                    double x = H0 + i * HC, z = H0 + j * HC; Orgu o = O(x + 1, z + 1, Yuz.Cim); int k = j * (HN + 1) + i;
                    V3 a = new V3(x, yuk[k], z), b = new V3(x + HC, yuk[k + 1], z), c = new V3(x, yuk[k + HN + 1], z + HC), d = new V3(x + HC, yuk[k + HN + 2], z + HC);
                    int q = o.p.Count / 3; V3[] ps = { a, c, d, b };
                    foreach (V3 p in ps) { V3 kc = Renk(p); o.V(p, Normal(p.x, p.z), p.x / 8, p.z / 8, kc); }
                    o.t.Add(q); o.t.Add(q + 1); o.t.Add(q + 2); o.t.Add(q); o.t.Add(q + 2); o.t.Add(q + 3);
                }
            Yer(-396, 396, 880, 880, -.02, Yuz.Cim, cim); Yer(-396, -880, 880, -396, -.02, Yuz.Cim, cim); Yer(396, -396, 880, 396, -.02, Yuz.Cim, cim);
            Yer(-396, -396, 396, 396, -.02, Yuz.Cim, cim);
        }
        V3 Normal(double x, double z) { double e = HC; double dx = Ham(x + e, z) - Ham(x - e, z), dz = Ham(x, z + e) - Ham(x, z - e); return new V3(-dx, 2 * e, -dz).Norm; }
        static V3 Renk(V3 p)
        {
            if (Patika(p.x, p.z)) return new V3(1.75, .95, .62);
            double kaya = M.Smooth(14, 45, p.y); return new V3(1 + kaya * .45, 1 - kaya * .04, 1 + kaya * .95);
        }

        // ------------------------------------------------------------ yollar
        void Yollar()
        {
            V3 b = new V3(1, 1, 1);
            Yer(-345, -345, 345, 345, 0, Yuz.Asfalt, b, 10);
            // cizgiler
            for (int i = 0; i < 7; i++)
            {
                double g = Gen(i);
                for (int j = 0; j < 6; j++)
                {
                    double a = YolZ[j] + Gen(j) + 7, e = YolZ[j + 1] - Gen(j + 1) - 7;
                    if (i == 3) { Serit(true, YolX[i] - .25, a, e, .14, SARI, 0); Serit(true, YolX[i] + .25, a, e, .14, SARI, 0); Serit(true, YolX[i] - 6, a, e, .13, BEYAZ, 4); Serit(true, YolX[i] + 6, a, e, .13, BEYAZ, 4); Serit(false, YolZ[i] - .25, a, e, .14, SARI, 0); Serit(false, YolZ[i] + .25, a, e, .14, SARI, 0); Serit(false, YolZ[i] - 6, a, e, .13, BEYAZ, 4); Serit(false, YolZ[i] + 6, a, e, .13, BEYAZ, 4); }
                    else { Serit(true, YolX[i], a, e, .13, BEYAZ, 3); Serit(false, YolZ[i], a, e, .13, BEYAZ, 3); }
                    // yaya gecitleri + dur cizgisi
                    Gecit(true, YolX[i], g, a - 4.5); Gecit(true, YolX[i], g, e + 1.5); Gecit(false, YolZ[i], g, a - 4.5); Gecit(false, YolZ[i], g, e + 1.5);
                }
            }
            // cevre yolu
            Cevreyolu();
            // baglanti yollari: dogu arazi, guney test alani
            Yer(330, -9, 446, 9, .004, Yuz.Asfalt, b, 10); Serit(false, 0, 348, 444, .14, SARI, 0);
            Yer(-9, -430, 9, -330, .004, Yuz.Asfalt, b, 10); Serit(true, 0, -428, -348, .14, SARI, 0);
            Yer(-190, -720, 190, -425, .004, Yuz.Asfalt, new V3(.92, .92, .95), 10);
        }
        void Serit(bool dik, double s, double a, double e, double w, V3 col, double kesik)
        {
            double y = .014; if (kesik <= 0) { if (dik) Yer(s - w / 2, a, s + w / 2, e, y, Yuz.Renk, col); else Yer(a, s - w / 2, e, s + w / 2, y, Yuz.Renk, col); return; }
            for (double q = a; q < e - 1; q += kesik * 2) { double q1 = Math.Min(e, q + kesik); if (dik) Yer(s - w / 2, q, s + w / 2, q1, y, Yuz.Renk, col); else Yer(q, s - w / 2, q1, s + w / 2, y, Yuz.Renk, col); }
        }
        void Gecit(bool dik, double s, double g, double a)
        {
            for (double q = -g + .7; q < g - .6; q += 1.25) if (dik) Yer(s + q, a, s + q + .55, a + 3, .014, Yuz.Renk, BEYAZ); else Yer(a, s + q, a + 3, s + q + .55, .014, Yuz.Renk, BEYAZ);
        }
        void Cevreyolu()
        {
            const double K = 375, RR = 90; List<V3> yol = new List<V3>(); double d = K - RR;
            double[][] kose = { new[] { d, d, 0.0 }, new[] { -d, d, 90 }, new[] { -d, -d, 180 }, new[] { d, -d, 270 } };
            foreach (double[] k in kose) for (int i = 0; i <= 12; i++) { double t = (k[2] + i * 7.5) * Math.PI / 180; yol.Add(new V3(k[0] + Math.Cos(t) * RR, 0, k[1] + Math.Sin(t) * RR)); }
            List<V3> ince = new List<V3>();
            for (int i = 0; i < yol.Count; i++) { V3 a = yol[i], b = yol[(i + 1) % yol.Count]; int n = Math.Max(1, (int)((b - a).Len / 14)); for (int k = 0; k < n; k++) ince.Add(a + (b - a) * ((double)k / n)); }
            int m = ince.Count; double yolU = 0;
            for (int i = 0; i < m; i++)
            {
                V3 a = ince[i], b = ince[(i + 1) % m], t0 = (b - ince[(i + m - 1) % m]).Norm, t1 = (ince[(i + 2) % m] - a).Norm; V3 r0 = new V3(t0.z, 0, -t0.x), r1 = new V3(t1.z, 0, -t1.x); V3 y = new V3(0, .008, 0);
                double L = (b - a).Len; Orgu o = O((a.x + b.x) / 2, (a.z + b.z) / 2, Yuz.Asfalt);
                Bant(o, a + y, b + y, r0, r1, -10, 10, yolU / 10, (yolU + L) / 10, new V3(1, 1, 1), true);
                Orgu c = O((a.x + b.x) / 2, (a.z + b.z) / 2, Yuz.Renk); y = new V3(0, .02, 0);
                Bant(c, a + y, b + y, r0, r1, -.32, -.18, 0, 1, SARI); Bant(c, a + y, b + y, r0, r1, .18, .32, 0, 1, SARI); Bant(c, a + y, b + y, r0, r1, -9.5, -9.35, 0, 1, BEYAZ); Bant(c, a + y, b + y, r0, r1, 9.35, 9.5, 0, 1, BEYAZ);
                if (i % 2 == 0) { Bant(c, a + y, a + (b - a) * .45 + y, r0, r1, -5, -4.87, 0, 1, BEYAZ); Bant(c, a + y, a + (b - a) * .45 + y, r0, r1, 4.87, 5, 0, 1, BEYAZ); }
                // dis bariyer (baglanti agizlarinda bosluk)
                V3 o0 = a + r0 * 11, o1 = b + r1 * 11, om = (o0 + o1) * .5; if (Math.Abs(om.x) < 16 && om.z < 0) { yolU += L; continue; } if (Math.Abs(om.z) < 16 && om.x > 0) { yolU += L; continue; }
                V3 dd = o1 - o0; Kutu(om + new V3(0, .42, 0), .16, .42, dd.Len / 2 + .05, Yuz.Beton, i % 6 == 0 ? new V3(.95, .55, .45) : new V3(1, 1, 1), Math.Atan2(dd.x, dd.z), 0, true, 3, null, false, .35);
                if (i % 4 == 2) Koy(Esya.Lamba, a.x + r0.x * 12.5, a.z + r0.z * 12.5, Math.Atan2(-r0.x, -r0.z));
                yolU += L;
            }
        }
        static void Bant(Orgu o, V3 a, V3 b, V3 r0, V3 r1, double s0, double s1, double v0, double v1, V3 col, bool doku = false)
        {
            double u0 = doku ? s0 / 10 : 0, u1 = doku ? s1 / 10 : 1;
            int k = o.V(a + r0 * s0, UST, u0, v0, col); o.V(b + r1 * s0, UST, u0, v1, col); o.V(b + r1 * s1, UST, u1, v1, col); o.V(a + r0 * s1, UST, u1, v0, col);
            o.t.Add(k); o.t.Add(k + 1); o.t.Add(k + 2); o.t.Add(k); o.t.Add(k + 2); o.t.Add(k + 3);
        }

        // ------------------------------------------------------------ sehir adalari
        static readonly V3[] CepheRenk = { new V3(.93, .88, .80), new V3(.80, .62, .50), new V3(.75, .80, .85), new V3(.90, .90, .88), new V3(.72, .55, .48), new V3(.62, .70, .72), new V3(.95, .82, .62), new V3(.70, .72, .66) };

        void Ada(int i, int j)
        {
            double x0 = YolX[i] + Gen(i), x1 = YolX[i + 1] - Gen(i + 1), z0 = YolZ[j] + Gen(j), z1 = YolZ[j + 1] - Gen(j + 1), cx = (x0 + x1) / 2, cz = (z0 + z1) / 2, kh = .10;
            Kutu(new V3(cx, kh / 2, cz), (x1 - x0) / 2, kh / 2, (z1 - z0) / 2, Yuz.Kaldirim, new V3(1, 1, 1), 0, 0, true, 3);
            // sokak esyalari
            for (double q = 12; q < x1 - x0 - 8; q += 26) { Koy(Esya.Lamba, x0 + q, z0 + .9, Math.PI, kh); Koy(Esya.Lamba, x0 + q + 8, z1 - .9, 0, kh); }
            for (double q = 16; q < z1 - z0 - 8; q += 26) { Koy(Esya.Lamba, x0 + .9, z0 + q, -Math.PI / 2, kh); Koy(Esya.Lamba, x1 - .9, z0 + q + 7, Math.PI / 2, kh); }
            Koy(Esya.Trafik, x0 + .8, z1 - .8, 0, kh); Koy(Esya.Trafik, x1 - .8, z0 + .8, Math.PI, kh);
            Koy(Esya.Musluk, x0 + 1.2, z0 + 20 + r.Next(30), 0, kh); Koy(Esya.Cop, x1 - 1.4, z0 + 12 + r.Next(40), 0, kh); Koy(Esya.Cop, x0 + 14 + r.Next(40), z0 + 1.5, 0, kh);
            Koy(Esya.Tabela, x0 + 6, z0 + 1, Math.PI, kh); Koy(Esya.Tabela, x1 - 6, z1 - 1, 0, kh);
            for (int k = 0; k < 3; k++) Koy(Esya.Bank, x0 + 20 + r.Next((int)(x1 - x0 - 40)), k % 2 == 0 ? z0 + 3 : z1 - 3, k % 2 == 0 ? Math.PI : 0, kh);

            int tip = (i == 2 && j == 3) || (i == 4 && j == 1) || (i == 1 && j == 5) ? 1 : (i == 0 && j <= 1) || (i == 1 && j == 0) ? 2 : (i == 3 && j == 2) ? 3 : 0;
            double g = 5.5;
            if (tip == 1)
            {   // park
                Kutu(new V3(cx, kh + .02, cz), (x1 - x0) / 2 - g, .03, (z1 - z0) / 2 - g, Yuz.Cim, new V3(1, 1.08, .95), 0, 0, true, 8, null, false, .7);
                for (int k = 0; k < 26; k++) { double ax = x0 + g + 4 + r.NextDouble() * (x1 - x0 - 2 * g - 8), az = z0 + g + 4 + r.NextDouble() * (z1 - z0 - 2 * g - 8); if (Math.Abs(ax - cx) < 13 && Math.Abs(az - cz) < 13) continue; Agac(ax, az, kh, 1.15); }
                Kutu(new V3(cx, kh + .35, cz), 6, .35, 6, Yuz.Beton, new V3(1, 1, 1), Math.PI / 4); Kutu(new V3(cx, kh + 2.4, cz), .7, 1.8, .7, Yuz.Beton, new V3(.9, .88, .8)); return;
            }
            if (tip == 2)
            {   // sanayi: depolar + konteynerler
                Kutu(new V3(cx, 5 + kh, cz + 16), (x1 - x0) / 2 - 14, 5, 15, Yuz.CepheE, new V3(.80, .82, .84), 0, 0, true, 5, Yuz.Beton);
                V3[] kr = { new V3(.62, .16, .10), new V3(.10, .26, .48), new V3(.16, .40, .20), new V3(.72, .46, .08), new V3(.5, .5, .5) };
                for (int k = 0; k < 9; k++) { double ax = x0 + 14 + (k % 5) * 15.5, az = z0 + 13 + (k / 5) * 9; if (ax > x1 - 12) continue; int kat = 1 + r.Next(3); for (int q = 0; q < kat; q++) Kutu(new V3(ax, kh + 1.3 + q * 2.6, az), 6.05, 1.3, 1.22, Yuz.Renk, kr[r.Next(5)], (r.NextDouble() - .5) * .05, 0, true, 2, null, false, .4); }
                return;
            }
            if (tip == 3)
            {   // meydan ve otopark
                Yer(x0 + 6, z0 + 6, x1 - 6, z1 - 6, kh + .012, Yuz.Asfalt, new V3(.95, .95, 1), 10);
                for (double q = x0 + 12; q < x1 - 12; q += 3) { Yer(q, z0 + 10, q + .12, z0 + 15.5, kh + .03, Yuz.Renk, BEYAZ); Yer(q, z1 - 15.5, q + .12, z1 - 10, kh + .03, Yuz.Renk, BEYAZ); }
                for (int k = 0; k < 4; k++) Agac(x0 + 9 + k * 24, cz, kh, 1); for (int k = 0; k < 10; k++) Koy(Esya.Koni, cx - 14 + k * 3, cz + 14 + Math.Sin(k) * 3, 0, kh);
                return;
            }
            // binalar: adanin dort kenarina dizilir, merkeze dogru yukselir
            double merkez = 1 - Math.Min(1, Math.Sqrt(cx * cx + cz * cz) / 330);
            for (int kenar = 0; kenar < 2; kenar++)
            {
                double q = x0 + g; while (q < x1 - g - 9)
                {
                    double w = Math.Min(14 + r.NextDouble() * 16, x1 - g - q); if (x1 - g - q - w < 9) w = x1 - g - q; double de = 17 + r.NextDouble() * 12; double z = kenar == 0 ? z0 + g + de / 2 : z1 - g - de / 2;
                    Bina(q + w / 2, z, w / 2 - (r.NextDouble() < .3 ? .9 : .02), de / 2, kh, merkez); q += w;
                }
            }
            double oz0 = z0 + g + 30, oz1 = z1 - g - 30;
            if (oz1 - oz0 > 14) { Bina(x0 + g + 10, (oz0 + oz1) / 2, 10, (oz1 - oz0) / 2 - 1.2, kh, merkez); Bina(x1 - g - 10, (oz0 + oz1) / 2, 10, (oz1 - oz0) / 2 - 1.2, kh, merkez); for (int k = 0; k < 3; k++) Agac(cx - 10 + k * 10, cz + (r.NextDouble() - .5) * 10, kh, .95); }
            for (double q = z0 + 24; q < z1 - 20; q += 19) { Agac(x0 + 2.6, q, kh, .62); Agac(x1 - 2.6, q + 6, kh, .62); }
        }

        void Bina(double x, double z, double hx, double hz, double y, double merkez)
        {
            int c = r.Next(5); Yuz yz = Yuz.CepheA + c; V3 col = c == 2 ? new V3(.85, .92, 1) : CepheRenk[r.Next(CepheRenk.Length)];
            double kat = 3.2; int n = 2 + r.Next(3) + (int)(merkez * merkez * r.NextDouble() * 24);
            Kutu(new V3(x, y + 2, z), hx, 2, hz, Yuz.Vitrin, col, 0, 0, true, 4, Yuz.Beton);
            double h = n * kat; Kutu(new V3(x, y + 4 + h / 2, z), hx, h / 2, hz, yz, col, 0, 0, true, kat, Yuz.Beton);
            Kutu(new V3(x, y + 4.05, z), hx + .22, .14, hz + .22, Yuz.Renk, col * .5, 0, 0, false);
            double ust = y + 4 + h;
            if (n > 9 && hx > 7) { double k2 = (3 + r.Next(6)) * kat; Kutu(new V3(x, ust + k2 / 2, z), hx * .68, k2 / 2, hz * .68, yz, col, 0, 0, false, kat, Yuz.Beton); ust += k2; Orgu o = O(x, z, Yuz.Renk); if (r.NextDouble() < .5) Silindir(o, new V3(x, ust, z), .12, .05, 9, 5, new V3(.6, .1, .08)); }
            else Kutu(new V3(x + hx * .3, ust + .8, z), 1.8, .8, 1.5, Yuz.Beton, new V3(.9, .9, .9), 0, 0, false);
            for (int k = 0; k < 4; k++) { double s = k < 2 ? 1 : -1; if (k % 2 == 0) Kutu(new V3(x + s * (hx - .12), ust > y + 4 + h ? y + 4 + h + .4 : ust + .4, z), .12, .4, hz, Yuz.Renk, col * .62, 0, 0, false); else Kutu(new V3(x, y + 4 + h + .4, z + s * (hz - .12)), hx, .4, .12, Yuz.Renk, col * .62, 0, 0, false); }
        }

        // ------------------------------------------------------------ carpisma test alani
        void TestAlani()
        {
            V3 bt = new V3(1, 1, 1);
            // duvar 1: kalin beton, serbest hizlanma seridi
            Kutu(new V3(0, 2.2, -690), 12, 2.2, 1.5, Yuz.Beton, bt); Cizgili(0, 2.2, -688.45, 12, 2.2);
            Serit(true, -4, -686, -470, .15, SARI, 0); Serit(true, 4, -686, -470, .15, SARI, 0);
            for (int k = 0; k < 4; k++) Yer(-4, -520 - k * 40, 4, -519.6 - k * 40, .02, Yuz.Renk, BEYAZ);
            // duvar 2: yarim (ofset) engel, duvar 3: 30 derece egik
            Kutu(new V3(32.2, 1.2, -640), 2, 1.2, 2, Yuz.Beton, bt); Cizgili(32.2, 1.2, -637.95, 2, 1.2); Serit(true, 26, -636, -470, .15, BEYAZ, 3); Serit(true, 34, -636, -470, .15, BEYAZ, 3);
            Kutu(new V3(60, 2, -640), 9, 2, 1, Yuz.Beton, bt, .55);
            // direkler
            for (int k = 0; k < 4; k++) { Orgu o = O(84 + k * 6, -640, Yuz.Beton); Silindir(o, new V3(84 + k * 6, 0, -640 + k * 12), .3, .3, 5, 10, bt); cisimler.Ekle(Cisim.Direk(new V3(84 + k * 6, 0, -640 + k * 12), .3, 5)); }
            // rampalar: egim (ic yuz -z'ye tirmanir)
            Rampa(-30, -560, 4, 10, 1.6, Math.PI); Rampa(-45, -580, 4.5, 16, 3.4, Math.PI); Rampa(-62.2, -540, 1.0, 9, 1.25, Math.PI);  // sonuncu: takla rampasi
            // tumsekler, kasisler
            for (int k = 0; k < 9; k++) { Orgu o = O(120, -500 - k * 7, Yuz.Renk); Kutu(new V3(120, -.05, -500 - k * 7), 6, .12, .55, Yuz.Renk, k % 2 == 0 ? SARI : new V3(.12, .12, .12), 0, .0); }
            for (int k = 0; k < 10; k++) Kutu(new V3(k % 2 == 0 ? 138 : 142.4, -.05, -500 - k * 5), 1.8, .13, .9, Yuz.Beton, bt);
            // basamaklar
            for (int k = 0; k < 9; k++) Kutu(new V3(160, .07 * (k + 1), -520 - k * 1.1), 7, .07 * (k + 1), .55, Yuz.Beton, new V3(.9, .9, .92)); Kutu(new V3(160, .63, -537), 7, .63, 7, Yuz.Beton, bt);
            // variller ve koniler
            for (int s = 0; s < 5; s++) for (int k = 0; k <= s; k++) Koy(Esya.Varil, -20 + (k - s / 2.0) * .75, -640 - s * .7, 0);
            for (int k = 0; k < 14; k++) Koy(Esya.Koni, -85, -470 - k * 15, 0);
            // yarim kopru: uzun rampa, 9 m yukseklikte biter
            double L = 90, H = 9, ang = Math.Atan2(H, L), hyp = Math.Sqrt(L * L + H * H);
            Kutu(new V3(-120, H / 2 - .4, -480 - L / 2), 7, .4, hyp / 2, Yuz.Asfalt, bt, Math.PI, ang, true, 10, null, true); Kutu(new V3(-120, H - .4, -570 - 25), 7, .4, 25, Yuz.Asfalt, bt, 0, 0, true, 10, null, true);
            foreach (int s in new[] { -1, 1 }) { Kutu(new V3(-120 + s * 7.1, H / 2 + .35, -480 - L / 2), .12, .45, hyp / 2, Yuz.Beton, bt, Math.PI, ang, true, 3); Kutu(new V3(-120 + s * 7.1, H + .35, -595), .12, .45, 25, Yuz.Beton, bt, 0, 0, true, 3); }
            for (int k = 0; k < 4; k++) foreach (int s in new[] { -1, 1 }) { double z = -535 - k * 27, yh = Math.Min(H, (-480 - z) / L * H) - .8; Kutu(new V3(-120 + s * 5, yh / 2, z), .6, yh / 2, .6, Yuz.Beton, bt); }
            Kutu(new V3(-120, 1, -672), 8, 1, 5, Yuz.Beton, bt); // karsi engel
            // cevresi
            for (int k = 0; k < 19; k++) { double x = -180 + k * 20; Kutu(new V3(x, .45, -724), 9.9, .45, .25, Yuz.Beton, k % 2 == 0 ? bt : new V3(.95, .4, .3), 0, 0, true, 3); }
            for (int k = 0; k < 14; k++) foreach (int s in new[] { -1, 1 }) Kutu(new V3(s * 194, .45, -440 - k * 20), .25, .45, 9.9, Yuz.Beton, k % 2 == 0 ? bt : new V3(.95, .4, .3), 0, 0, true, 3);
            for (int k = 0; k < 6; k++) { Koy(Esya.Lamba, -150 + k * 60, -432, Math.PI); }
        }
        void Cizgili(double x, double y, double z, double hx, double hy)
        {
            Orgu o = O(x, z, Yuz.Renk); int n = (int)(hx * 1.2) + 2; double w = 2 * hx / n;
            for (int k = 0; k < n; k++) { double a = x + hx - k * w; o.Dort(new V3(a, y - hy, z), new V3(a, y + hy, z), new V3(a - w, y + hy, z), new V3(a - w, y - hy, z), 1, 1, k % 2 == 0 ? KIRMIZI : BEYAZ); }
        }
        void Rampa(double x, double z, double hw, double L, double H, double yaw)
        {
            double ang = Math.Atan2(H, L), hyp = Math.Sqrt(L * L + H * H), s = Math.Sin(yaw), c = Math.Cos(yaw);
            Kutu(new V3(x + s * L / 2, H / 2 - .1, z + c * L / 2), hw, .1, hyp / 2, Yuz.Renk, SARI, yaw, ang, true, 4, null, true, .8);
            Kutu(new V3(x + s * (L - .25), H / 2 - .12, z + c * (L - .25)), hw - .05, H / 2 - .1, .2, Yuz.Renk, new V3(.2, .2, .2), yaw);
            for (int k = -1; k <= 1; k += 2) for (int q = 1; q < 4; q++) { double f = q / 4.0, hh = H * f / 2 - .1; if (hh > .05) Kutu(new V3(x + s * L * f + c * k * (hw - .15), hh, z + c * L * f - s * k * (hw - .15)), .1, hh, .1, Yuz.Renk, new V3(.2, .2, .2), yaw); }
        }

        void Cevre()
        {
            for (int k = 0; k < 420; k++)
            {
                double x = -620 + r.NextDouble() * 1240, z = -740 + r.NextDouble() * 1210;
                if (Math.Abs(x) < 398 && Math.Abs(z) < 398) { continue; }
                if (z < -400 && Math.Abs(x) < 205 || Math.Abs(x) < 22 && z < 0 || Patika(x, z) || Patika(x + 6, z) || Patika(x - 6, z) || x > 380 && x < 470 && Math.Abs(z) < 25) continue;
                double h; V3 n; int yz; Zemin(x, z, out h, out n, out yz); Agac(x, z, h - .1, 1.3);
            }
            for (int k = 0; k < 40; k++)
            {   // arazide kayalar
                double x = 470 + r.NextDouble() * 170, z = -300 + r.NextDouble() * 620; if (Patika(x, z) || Patika(x + 6, z) || Patika(x - 6, z) || Patika(x, z + 6) || Patika(x, z - 6)) continue; double h; V3 n; int yz; Zemin(x, z, out h, out n, out yz);
                double s = .4 + r.NextDouble() * 1.1; Kutu(new V3(x, h + s * .2, z), s, s * .6, s * .8, Yuz.Renk, new V3(.36, .35, .33), r.NextDouble() * 3, (r.NextDouble() - .5) * .6);
            }
        }
    }
}
