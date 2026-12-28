using System;
using System.Collections.Generic;
using System.IO;

namespace Ceyobeam.Cekirdek
{
    /// <summary>
    /// Mod arabasina kirilma iskeleti kurar. Sasi, motor ve aski iskeleti Bavara'dan alinip arabanin olcusune gore eksen eksen esnetilir;
    /// kaput, kapi, tampon gibi paneller arabanin kendi yuzeyinden orulur ve sasiye mentese/kilitle baglanir. (Python karsiligi: Araclar/fizik_kur.py)
    /// </summary>
    public class IskeletKur
    {
        const double DT = Arac.DT;
        struct Yay { public int a, b, tip, grup; public double k, c, y, kop, oran; }
        class Panel { public double m, sp, geri, hF, lF, akma; public double[][] ment, kilit; public Panel(double m, double sp, double geri, double[][] ment, double hF, double[][] kilit, double lF, double akma) { this.m = m; this.sp = sp; this.geri = geri; this.ment = ment; this.hF = hF; this.kilit = kilit; this.lF = lF; this.akma = akma; } }

        // Bavara panel kutulari: mentese ve kilit yerleri mod panelinin kutusuna oranla tasinir
        static readonly double[][] KUTU = { null, new[] { -.724, .735, .746, .724, .966, 2.153 }, new[] { -.919, .118, 1.825, .919, .789, 2.286 }, new[] { -.938, .199, -2.522, .938, .786, -1.66 }, new[] { -.632, .613, -2.425, .632, 1.06, -1.87 },
            new[] { -.908, .247, -.396, -.609, 1.319, .74 }, new[] { .609, .247, -.396, .908, 1.319, .74 }, new[] { -.912, .272, -1.445, -.608, 1.322, -.335 }, new[] { .608, .272, -1.445, .912, 1.322, -.353 }, new[] { -1.021, .925, .303, -.762, 1.076, .545 }, new[] { .762, .925, .303, 1.021, 1.076, .545 }, new[] { -.933, .156, .74, -.598, .959, 1.84 }, new[] { .598, .156, .74, .933, .959, 1.84 } };
        static double[] D(double x, double y, double z) { return new[] { x, y, z }; }
        static double[][] Cift(params double[][] p) { List<double[]> l = new List<double[]>(); foreach (double[] q in p) if (q[0] != 0) l.Add(D(-q[0], q[1], q[2])); l.AddRange(p); return l.ToArray(); }
        static readonly double[][] YOK = new double[0][];
        static Panel Tanim(int p)
        {
            double s = p % 2 == 0 ? 1 : -1;
            switch (p)
            {
                case 1: return new Panel(17, .25, .06, Cift(D(.60, .95, .80)), 5200, new[] { D(-.18, .77, 2.10), D(.18, .77, 2.10) }, 2300, 1500);
                case 2: return new Panel(15, .24, .07, YOK, 0, Cift(D(.88, .55, 1.86), D(.60, .30, 2.15), D(.30, .72, 2.20), D(.60, .15, 2.0)), 2000, 900);
                case 3: return new Panel(15, .25, .07, YOK, 0, Cift(D(.88, .62, -1.72), D(.55, .30, -2.4), D(.40, .55, -2.4), D(.80, .30, -1.9)), 2000, 1000);
                case 4: return new Panel(15, .24, .06, Cift(D(.52, 1.05, -1.95)), 5000, new[] { D(-.12, .66, -2.38), D(.12, .66, -2.38) }, 2600, 1700);
                case 5: case 6: return new Panel(27, .25, .09, new[] { D(s * .92, .38, .70), D(s * .90, .84, .70) }, 8500, new[] { D(s * .92, .66, -.33) }, 4000, 2800);
                case 7: case 8: s = p == 8 ? 1 : -1; return new Panel(27, .25, .09, new[] { D(s * .92, .38, -.40), D(s * .90, .84, -.40) }, 8500, new[] { D(s * .92, .72, -1.22) }, 4000, 2800);
                case 9: case 10: s = p == 10 ? 1 : -1; return new Panel(1.6, .14, .05, YOK, 0, new[] { D(s * .78, .97, .42), D(s * .80, 1.0, .50), D(s * .78, .94, .36) }, 900, 600);
                default: s = p == 12 ? 1 : -1; return new Panel(8, .24, .05, YOK, 0, new[] { D(s * .74, .93, .80), D(s * .66, .86, 1.45), D(s * .91, .35, .82), D(s * .62, .78, 1.80), D(s * .90, .60, 1.80) }, 2400, 1000);
            }
        }

        readonly ModOku mod; public readonly Esleme e = new Esleme(); public double enUzun, tahminKutle; readonly Random rnd = new Random(7);
        readonly List<V3> yer = new List<V3>(); readonly List<double> kutle = new List<double>(); readonly List<int> part = new List<int>(); readonly List<Yay> yay = new List<Yay>(); readonly HashSet<long> var_ = new HashSet<long>();
        int nF; int[] hub, hw, eng, rf;

        public IskeletKur(ModOku m) { mod = m; }

        /// <summary>Sablon (bavara.bytes) + mod modeli -> Arac'in okudugu CBM2 verisi.</summary>
        public byte[] Kur(byte[] sablon)
        {
            Esle(); SablonOku(sablon); Paneller(); Kararlilik();
            MemoryStream ms = new MemoryStream(1 << 22); BinaryWriter w = new BinaryWriter(ms);
            // yalnizca kullanilan koseler
            int nv0 = mod.P.Count / 3, nv = 0, nt = 0; int[] yeni = new int[nv0]; for (int i = 0; i < nv0; i++) yeni[i] = -1; List<int> eski = new List<int>();
            foreach (ModMalzeme q in mod.malzeme) { nt += q.ucgen.Count / 3; foreach (int i in q.ucgen) if (yeni[i] < 0) { yeni[i] = nv++; eski.Add(i); } }
            MemoryStream os = new MemoryStream(); int ns = Ornekler(new BinaryWriter(os));
            w.Write(new[] { 'C', 'B', 'M', '2' }); w.Write(yer.Count); w.Write(yay.Count); w.Write(ns); w.Write(nv); w.Write(nt); w.Write(mod.malzeme.Count); w.Write(nF);
            for (int i = 0; i < 4; i++) { V3 c = tyer[i]; w.Write(c.x); w.Write(c.y); w.Write(c.z); w.Write(tR[i]); w.Write(mod.tekerG[i]); }
            foreach (double[] q in new[] { e.z, e.y, e.xOn, e.xAr }) foreach (double d in q) w.Write(d);
            foreach (V3 p in yer) Y(w, p); foreach (double d in kutle) w.Write((float)d); foreach (int i in part) w.Write(i);
            foreach (Yay b in yay) { w.Write(b.a); w.Write(b.b); w.Write(b.tip); w.Write(b.grup); }
            foreach (Yay b in yay) { w.Write((float)b.k); w.Write((float)b.c); w.Write((float)b.y); w.Write((float)b.kop); w.Write((float)b.oran); }
            foreach (int[] q in new[] { hub, hw, eng, rf }) foreach (int i in q) w.Write(i);
            os.WriteTo(ms);
            foreach (int i in eski) Y(w, mod.Q(i)); foreach (int i in eski) for (int k = 0; k < 3; k++) w.Write(mod.N[i * 3 + k]); foreach (int i in eski) for (int k = 0; k < 2; k++) w.Write(mod.U[i * 2 + k]);
            int[] tur = new int[nv0]; foreach (ModMalzeme q in mod.malzeme) foreach (int i in q.ucgen) tur[i] = q.tur;
            foreach (int i in eski) { w.Write(tur[i]); w.Write(mod.parca[i]); w.Write(mod.durum[i]); }
            int[] id = new int[nv * 4]; float[] ag = new float[nv * 4]; Kapla(eski, id, ag); foreach (int i in id) w.Write(i); foreach (float f in ag) w.Write(f);
            foreach (ModMalzeme q in mod.malzeme) { w.Write(q.ucgen.Count / 3); foreach (int i in q.ucgen) w.Write(yeni[i]); }
            w.Flush(); return ms.ToArray();
        }
        static void Y(BinaryWriter w, V3 p) { w.Write((float)p.x); w.Write((float)p.y); w.Write((float)p.z); }

        // ------------------------------------------------------------ olcu
        readonly V3[] tyer = new V3[4]; readonly double[] tR = new double[4]; int[] gUc; V3 gA, gB;
        void Esle()
        {
            for (int k = 0; k < 2; k++)
            {   // sag-sol esit olsun
                V3 a = mod.tekerYer[k * 2], b = mod.tekerYer[k * 2 + 1]; double x = (b.x - a.x) * .5, y = (a.y + b.y) * .5, z = (a.z + b.z) * .5, r = (mod.tekerR[k * 2] + mod.tekerR[k * 2 + 1]) * .5; y = Math.Min(y, r + .35);
                tyer[k * 2] = new V3(-x, y, z); tyer[k * 2 + 1] = new V3(x, y, z); tR[k * 2] = tR[k * 2 + 1] = r;
            }
            gA = new V3(1e9, 1e9, 1e9); gB = -gA; double cam = 1e9, onCam = 1e9, hw_ = 0, zon = tyer[0].z, zar = tyer[2].z, iz = Math.Max(tyer[1].x, tyer[3].x);
            foreach (ModMalzeme m in mod.malzeme) foreach (int i in m.ucgen)
                {
                    int p = mod.parca[i]; if (p == 9 || p == 10 || p >= 13) continue; V3 q = mod.Q(i); gA = new V3(Math.Min(gA.x, q.x), Math.Min(gA.y, q.y), Math.Min(gA.z, q.z)); gB = new V3(Math.Max(gB.x, q.x), Math.Max(gB.y, q.y), Math.Max(gB.z, q.z));
                    int d = mod.durum[i]; if (d >= 3 && d <= 6) cam = Math.Min(cam, q.y); else if (d == 1) onCam = Math.Min(onCam, q.y); if (m.tur == 0 && q.z < zon && q.z > zar && q.y < tyer[0].y * 2.6) hw_ = Math.Max(hw_, Math.Abs(q.x));
                }
            double hub = (tyer[0].y + tyer[2].y) * .5, ust = Math.Max(gB.y, hub + .45); double bel = cam < 1e8 ? cam : onCam < 1e8 ? onCam : hub + (ust - hub) * .55; bel = M.Clamp(bel, hub + (ust - hub) * .35, hub + (ust - hub) * .75);
            e.z = new[] { Math.Max(gB.z, zon + .42), zon, zar, Math.Min(gA.z, zar - .42) }; e.y = new[] { 0, hub, bel, ust };
            for (int k = 0; k < 2; k++) { double t = tyer[k * 2 + 1].x; double[] q = { 0, t, Math.Max(t + .07, Math.Min(hw_, t + .45)) }; if (k == 0) e.xOn = q; else e.xAr = q; }
            enUzun = e.z[0] - e.z[3]; tahminKutle = M.Clamp(1634 * (enUzun * ust * iz * 2) / (4.808 * 1.427 * 1.608), 650, 4500);
        }

        // ------------------------------------------------------------ sasi + motor + aski
        void SablonOku(byte[] s)
        {
            BinaryReader b = new BinaryReader(new MemoryStream(s)); if (new string(b.ReadChars(4)) != "CBM1") throw new ModHata("Oyunun araç şablonu bozuk."); int nn = b.ReadInt32(), nb = b.ReadInt32(); b.ReadInt32(); b.ReadInt32(); b.ReadInt32(); b.ReadInt32(); nF = b.ReadInt32(); int n = nF + 16;
            V3[] X = new V3[nn]; for (int i = 0; i < nn; i++) X[i] = new V3(b.ReadSingle(), b.ReadSingle(), b.ReadSingle()); double[] m = new double[nn]; for (int i = 0; i < nn; i++) m[i] = b.ReadSingle(); int[] pr = new int[nn]; for (int i = 0; i < nn; i++) pr[i] = b.ReadInt32();
            Yay[] y = new Yay[nb]; for (int i = 0; i < nb; i++) { y[i].a = b.ReadInt32(); y[i].b = b.ReadInt32(); y[i].tip = b.ReadInt32(); y[i].grup = b.ReadInt32(); }
            for (int i = 0; i < nb; i++) { y[i].k = b.ReadSingle(); y[i].c = b.ReadSingle(); y[i].y = b.ReadSingle(); y[i].kop = b.ReadSingle(); y[i].oran = b.ReadSingle(); }
            hub = T(b, 16); hw = T(b, 8); eng = T(b, 8); rf = T(b, 28);
            for (int i = 0; i < n; i++) { yer.Add(e.Yer(X[i])); kutle.Add(m[i]); part.Add(pr[i]); }
            Dictionary<int, int> es = MotorTasi(); HashSet<long> tek = new HashSet<long>();
            for (int i = 0; i < nb; i++)
            {
                Yay q = y[i]; if (q.a >= n || q.b >= n) continue;
                if (es != null) { bool ea = Array.IndexOf(eng, q.a) >= 0, eb = Array.IndexOf(eng, q.b) >= 0; if (ea != eb) { int m_ = ea ? q.a : q.b, s_ = es[(ea ? q.b : q.a) * 1000 + m_]; q.a = m_; q.b = s_; if (!tek.Add((long)q.tip << 48 | An(m_, s_))) continue; } }
                yay.Add(q); var_.Add(An(q.a, q.b));
            }
        }
        /// <summary>Motoru arkada olan arabada motor kutlesi de arkaya gecer: baglari yeni yerindeki sasi noktalarina tasinir. Agirlik dagilimi gercekten degisir.</summary>
        Dictionary<int, int> MotorTasi()
        {
            if (mod.motor == null || !mod.motor.arkada) return null; V3 c0 = new V3(); foreach (int i in eng) c0 = c0 + yer[i] * .125; V3 kay = c0 - e.Yer(0, .36, 1.27); if (mod.motor.ters) kay = new V3(-kay.x, kay.y, -kay.z); V3 d = mod.motor.krank + kay - c0;
            HashSet<int> mt = new HashSet<int>(eng); Dictionary<int, int> es = new Dictionary<int, int>();
            foreach (int m in eng)
            {   // her motor noktasi icin eski komsusunun yeni yerdeki karsiligi; ayni noktaya iki bag dusmesin
                HashSet<int> dolu = new HashSet<int>();
                for (int i = 0; i < nF + 16; i++) { if (mt.Contains(i)) continue; V3 h = yer[i] + d; int en = -1; double u = 1e9; for (int k = 0; k < nF; k++) if (!mt.Contains(k) && !(dolu.Contains(k) && (yer[i] - yer[m]).Len < 1.2)) { double l = (yer[k] - h).Len; if (l < u) { u = l; en = k; } } es[i * 1000 + m] = en; if ((yer[i] - yer[m]).Len < 1.2) dolu.Add(en); }
            }
            foreach (int m in eng) yer[m] = yer[m] + d; return es;
        }
        static int[] T(BinaryReader b, int n) { int[] a = new int[n]; for (int i = 0; i < n; i++) a[i] = b.ReadInt32(); return a; }
        static long An(int a, int b) { return a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a; }

        // ------------------------------------------------------------ yuzey ornekleme
        struct Ornek { public V3 q, n; public int durum; }
        /// <summary>Arabanin ekseninden disari bakan yon; modelin normallerine guvenilmez.</summary>
        V3 Disari(V3 q, V3 n, int p) { V3 o = new V3(0, e.y[1] + (e.y[2] - e.y[1]) * .5, M.Clamp(q.z, e.z[2], e.z[1])), d = q - o; if (p == 1) d = new V3(0, 1, 0); return V3.Dot(n, d) < 0 ? -n : n; }

        List<Ornek> Yuzey(int p, int adet, Func<ModMalzeme, V3, bool> sec)
        {
            List<int> u = new List<int>(); List<double> al = new List<double>(); double top = 0;
            foreach (ModMalzeme m in mod.malzeme) for (int i = 0; i < m.ucgen.Count; i += 3) if (mod.parca[m.ucgen[i]] == p)
                    {
                        V3 a = mod.Q(m.ucgen[i]), b = mod.Q(m.ucgen[i + 1]), c = mod.Q(m.ucgen[i + 2]); if (!sec(m, (a + b + c) * (1 / 3.0))) continue; double q = V3.Cross(b - a, c - a).Len; if (q < 1e-9) continue; top += q; al.Add(top); u.Add(m.ucgen[i]); u.Add(m.ucgen[i + 1]); u.Add(m.ucgen[i + 2]);
                    }
            List<Ornek> l = new List<Ornek>(); if (top < .004) return l;
            for (int s = 0; s < adet; s++)
            {
                int k = al.BinarySearch((s + rnd.NextDouble()) / adet * top); if (k < 0) k = ~k; if (k >= al.Count) k = al.Count - 1; double r1 = rnd.NextDouble(), r2 = rnd.NextDouble(); if (r1 + r2 > 1) { r1 = 1 - r1; r2 = 1 - r2; }
                V3 a = mod.Q(u[k * 3]), b = mod.Q(u[k * 3 + 1]) - a, c = mod.Q(u[k * 3 + 2]) - a, q = a + b * r1 + c * r2; l.Add(new Ornek { q = q, n = Disari(q, V3.Cross(b, c).Norm, p), durum = mod.durum[u[k * 3]] });
            }
            return l;
        }
        static List<int> Seyrelt(List<Ornek> Q, List<int> tohum, double sp, int encok)
        {
            List<int> s = new List<int>(tohum); if (s.Count == 0) s.Add(0); double[] d = new double[Q.Count]; for (int i = 0; i < d.Length; i++) d[i] = 1e9; int k = 0;
            while (true) { for (; k < s.Count; k++) { V3 q = Q[s[k]].q; for (int i = 0; i < d.Length; i++) { double l = (Q[i].q - q).Len; if (l < d[i]) d[i] = l; } } int e = 0; for (int i = 1; i < d.Length; i++) if (d[i] > d[e]) e = i; if (d[e] <= sp || s.Count >= encok) return s; s.Add(e); }
        }
        static int EnYakin(List<Ornek> Q, V3 h) { int e = 0; double d = 1e9; for (int i = 0; i < Q.Count; i++) { double l = (Q[i].q - h).Len; if (l < d) { d = l; e = i; } } return e; }

        // ------------------------------------------------------------ paneller
        void Ekle(int a, int b, int tip, double k, double c, double y, double kop, int grup, double oran = 1) { yay.Add(new Yay { a = a, b = b, tip = tip, k = k, c = c, y = y, kop = kop, grup = grup, oran = oran }); }
        List<int> Sirala(V3 q, IList<int> h) { List<int> l = new List<int>(h); double[] d = new double[l.Count]; int[] o = l.ToArray(); for (int i = 0; i < o.Length; i++) d[i] = (yer[o[i]] - q).Len; Array.Sort(d, o); return new List<int>(o); }

        void Paneller()
        {
            List<int> sasi = new List<int>(); for (int i = 0; i < nF; i++) if (Array.IndexOf(eng, i) < 0) sasi.Add(i); int ilkYay = yay.Count; int[][] dugum = new int[13][];
            for (int p = 1; p < 13; p++)
            {
                List<Ornek> Q = Yuzey(p, 4000, (m, c) => m.tur != 10 && m.tur != 11); if (Q.Count == 0) { for (int i = 0; i < mod.parca.Count; i++) if (mod.parca[i] == p) mod.parca[i] = 0; continue; }
                Panel t = Tanim(p); V3 a = new V3(1e9, 1e9, 1e9), b = -a; foreach (Ornek o in Q) { a = new V3(Math.Min(a.x, o.q.x), Math.Min(a.y, o.q.y), Math.Min(a.z, o.q.z)); b = new V3(Math.Max(b.x, o.q.x), Math.Max(b.y, o.q.y), Math.Max(b.z, o.q.z)); }
                double[] K = KUTU[p]; List<int> toh = new List<int>(); int nh = 0;
                foreach (double[][] g in new[] { t.ment, t.kilit }) { foreach (double[] h in g) { int s = EnYakin(Q, new V3(a.x + (b.x - a.x) * (h[0] - K[0]) / (K[3] - K[0]), a.y + (b.y - a.y) * (h[1] - K[1]) / (K[4] - K[1]), a.z + (b.z - a.z) * (h[2] - K[2]) / (K[5] - K[2]))); if (!toh.Contains(s)) toh.Add(s); } if (g == t.ment) nh = toh.Count; }
                double sp = t.sp; int en = p >= 9 && p <= 10 ? 14 : 30; List<int> sec = Seyrelt(Q, toh, sp, 60); while (sec.Count > en && sp < 3) { sp *= 1.12; sec = Seyrelt(Q, toh, sp, 60); }
                int bas = yer.Count; List<V3> nrm = new List<V3>(); foreach (int s in sec) { yer.Add(Q[s].q); part.Add(p); kutle.Add(1); nrm.Add(Q[s].n); }
                foreach (int s in Seyrelt(Q, new List<int> { sec.Count > toh.Count ? sec[toh.Count] : sec[0] }, sp * 1.45, 24))
                { V3 n = new V3(); foreach (Ornek o in Q) if ((o.q - Q[s].q).Len < .1) n = n + o.n; yer.Add(Q[s].q - n.Norm * t.geri); part.Add(p); kutle.Add(1); }
                int say = yer.Count - bas; dugum[p] = new int[say]; for (int i = 0; i < say; i++) { dugum[p][i] = bas + i; kutle[bas + i] = t.m / say; }
                for (int i = 0; i < say; i++) { List<int> l = Sirala(yer[bas + i], dugum[p]); int c = 0; foreach (int j in l) { if (j == bas + i) continue; if ((yer[j] - yer[bas + i]).Len > sp * 1.95 && c >= 5) break; if (var_.Add(An(bas + i, j))) Ekle(bas + i, j, 0, -1, .12, t.akma, .85, p); c++; } }
                IList<int> hedef = p >= 9 && p <= 10 && dugum[p - 4] != null ? (IList<int>)dugum[p - 4] : sasi;
                for (int k = 0; k < toh.Count; k++)
                {
                    int g = 0; List<int> l = Sirala(yer[bas + k], hedef); for (int j = 0; j < Math.Min(8, l.Count) && g < 5; j++) { if ((yer[l[j]] - yer[bas + k]).Len < .05) continue; double F = k < nh ? t.hF : t.lF; Ekle(bas + k, l[j], 0, -2, .15, F * .7, F, (k < nh ? 100 : 200) + p); g++; }
                }
                // kapi/ayna uc noktadan asili kalinca buyuk arabalarda kendi kendine donuyordu: kilide uzak noktalardan ek tutamak
                if (p >= 5 && p <= 10)
                {
                    List<int> tut = new List<int>(); for (int k = 0; k < toh.Count; k++) tut.Add(k); int ekN = p >= 9 ? 4 : 5;
                    for (int t0 = 0; t0 < ekN && tut.Count < sec.Count; t0++)
                    {
                        int en_ = -1; double ed = -1; for (int k = 0; k < sec.Count; k++) { double d = 1e9; foreach (int q in tut) d = Math.Min(d, (yer[bas + k] - yer[bas + q]).Len); if (d > ed) { ed = d; en_ = k; } }
                        tut.Add(en_); int g = 0; List<int> l = Sirala(yer[bas + en_], hedef); for (int j = 0; j < l.Count && g < 4; j++) { if ((yer[l[j]] - yer[bas + en_]).Len < .05) continue; Ekle(bas + en_, l[j], 0, -2, .15, t.lF * .5, t.lF * .6, 200 + p); g++; }
                    }
                }
                if (p >= 9 && p <= 10) continue;
                for (int k = 0; k < sec.Count; k++)
                {   // panel iceri giremesin
                    int g = 0; foreach (int j in Sirala(yer[bas + k], sasi)) { V3 v = yer[j] - yer[bas + k]; double L = v.Len; if (L > .9 || g >= 2) break; if (V3.Dot(v, nrm[k]) / (L + 1e-9) > -.45) continue; Ekle(bas + k, j, 1, -1, .2, 2500, 1e9, 300 + p, .9); g++; }
                }
                if (nh > 0 && p >= 5 && toh.Count > nh) foreach (int j in sasi) if (Math.Abs(yer[j].x - yer[bas].x) < .25 && (yer[j] - yer[bas]).Len < .5) { Ekle(bas + nh, j, 2, -1, .3, 5000, 1e9, 300 + p, 1.18); break; }
            }
            // sertlik: her noktada toplam k < oran * m/dt^2
            int nn = yer.Count; int[] der = new int[nn]; foreach (Yay q in yay) { der[q.a]++; der[q.b]++; }
            for (int i = ilkYay; i < yay.Count; i++) { Yay q = yay[i]; double k = Math.Min(kutle[q.a] / der[q.a], kutle[q.b] / der[q.b]) * .55 / (DT * DT); q.k = Math.Min(k, q.k == -1 ? 2.5e5 : 6e5); q.c = 2 * q.c * Math.Sqrt(q.k / (1 / kutle[q.a] + 1 / kutle[q.b])); yay[i] = q; }
        }

        void Kararlilik()
        {
            int nn = yer.Count; double[] sk = new double[nn], sc = new double[nn]; foreach (Yay q in yay) { sk[q.a] += q.k; sk[q.b] += q.k; sc[q.a] += q.c; sc[q.b] += q.c; }
            for (int i = 0; i < yay.Count; i++) { Yay q = yay[i]; if (q.tip == 3) continue; double f = 1; foreach (int j in new[] { q.a, q.b }) f = Math.Min(f, Math.Min(.95 * kutle[j] / (DT * DT) / sk[j], .5 * kutle[j] / DT / sc[j])); if (f < 1) { q.k *= f; q.c *= f; yay[i] = q; } }
        }

        // ------------------------------------------------------------ kaplama agirliklari
        void Kapla(List<int> v, int[] id, float[] ag)
        {
            int[][] g = new int[13][]; for (int p = 0; p < 13; p++) { List<int> l = new List<int>(); for (int i = 0; i < yer.Count; i++) if (part[i] == p) l.Add(i); g[p] = l.ToArray(); }
            double[] ed = new double[5]; int[] ei = new int[5];
            for (int i = 0; i < v.Count; i++)
            {
                int p = mod.parca[v[i]]; if (p >= 13) { id[i * 4] = yer.Count + p - 13; ag[i * 4] = 1; continue; }
                V3 q = mod.Q(v[i]); for (int k = 0; k < 5; k++) { ed[k] = 1e18; ei[k] = 0; }
                foreach (int j in g[p]) { V3 d = yer[j] - q; double l = d.x * d.x + d.y * d.y + d.z * d.z; if (l >= ed[4]) continue; int k = 4; while (k > 0 && ed[k - 1] > l) { ed[k] = ed[k - 1]; ei[k] = ei[k - 1]; k--; } ed[k] = l; ei[k] = j; }
                double r = Math.Sqrt(Math.Min(ed[4], 1e6)) * 1.0001 + 1e-6, top = 0; for (int k = 0; k < 4; k++) { double a = ed[k] > 1e17 ? 0 : Math.Pow(Math.Max(0, 1 / Math.Max(Math.Sqrt(ed[k]), .015) - 1 / Math.Max(r, .016)), 1.5) + 1e-9; id[i * 4 + k] = ei[k]; ag[i * 4 + k] = (float)a; top += a; }
                for (int k = 0; k < 4; k++) ag[i * 4 + k] /= (float)top;
            }
        }

        // ------------------------------------------------------------ carpisma noktalari
        int Ornekler(BinaryWriter w)
        {
            // govdede yalnizca dis kabuk carpisir: alti yonden bakinca en distaki yuzeyler
            const double G = .12; Dictionary<int, double>[] dis = new Dictionary<int, double>[6]; for (int i = 0; i < 6; i++) dis[i] = new Dictionary<int, double>();
            Func<V3, int, int> hucre = (q, k) => { double a = k == 0 ? q.y : q.x, b = k == 2 ? q.y : q.z; return ((int)Math.Floor(a / G) + 500) * 1000 + (int)Math.Floor(b / G) + 500; }; Func<V3, int, double> der = (q, k) => k == 0 ? q.x : k == 1 ? q.y : q.z;
            double alt = .30 * Math.Min(tR[0], tR[2]);   // yere degen golge/etek parcalari araci tekerlerinden kaldirmasin
            Func<ModMalzeme, V3, bool> kati = (m, c) => m.tur != 10 && m.tur != 11 && m.tur != 8 && c.y > alt; List<Ornek>[] hep = new List<Ornek>[13]; for (int p = 0; p < 13; p++) hep[p] = Yuzey(p, p == 0 ? 16000 : 5000, kati);
            foreach (List<Ornek> l in hep) foreach (Ornek o in l) for (int k = 0; k < 6; k++) { int h = hucre(o.q, k / 2); double d = der(o.q, k / 2) * (k % 2 == 0 ? 1 : -1), v; if (!dis[k].TryGetValue(h, out v) || d > v) dis[k][h] = d; }
            hep[0] = hep[0].FindAll(o => { for (int k = 0; k < 6; k++) if (der(o.q, k / 2) * (k % 2 == 0 ? 1 : -1) > dis[k][hucre(o.q, k / 2)] - .09) return true; return false; });
            double sp = .17; int n = 0; List<int>[] sec = new List<int>[13]; double en = Math.Max(1, enUzun / 4.8); sp *= en;
            for (int tur = 0; tur < 6; tur++, sp *= 1.13) { n = 0; for (int p = 0; p < 13; p++) { sec[p] = hep[p].Count == 0 ? new List<int>() : Seyrelt(hep[p], new List<int>(), p == 9 || p == 10 ? .12 : sp, 900); n += sec[p].Count; } if (n < 860) break; }
            for (int p = 0; p < 13; p++)
            {
                List<int> g = new List<int>(); for (int i = 0; i < yer.Count; i++) if (part[i] == p) g.Add(i);
                foreach (int s in sec[p])
                {
                    V3 q = hep[p][s].q; List<int> l = Sirala(q, g); double[] f = null; bool ok = false; int K = 0;
                    foreach (int k0 in new[] { 6, 8, 10 }) { K = Math.Min(k0, l.Count); f = Agirlik(q, l, K); double b = 0; foreach (double x in f) b = Math.Max(b, Math.Abs(x)); if (b < 1) { ok = true; break; } }
                    if (!ok) { double t = 0; for (int i = 0; i < K; i++) { double d = (yer[l[i]] - q).Len; f[i] = 1 / (d * d + .01); t += f[i]; } for (int i = 0; i < K; i++) f[i] /= t; }
                    int[] o = new int[K]; double[] an = new double[K]; for (int i = 0; i < K; i++) { o[i] = i; an[i] = -Math.Abs(f[i]); } Array.Sort(an, o); int m8 = Math.Min(8, K); double tp = 0; for (int i = 0; i < m8; i++) tp += f[o[i]];
                    w.Write(p); w.Write(hep[p][s].durum); for (int i = 0; i < 8; i++) w.Write(i < m8 ? l[o[i]] : 0); for (int i = 0; i < 8; i++) w.Write(i < m8 ? (float)(f[o[i]] / tp) : 0f); Y(w, q); Y(w, hep[p][s].n);
                }
            }
            w.Flush(); return n;
        }
        /// <summary>toplam(f)=1 ve toplam(f x)=q saglayan, yakin noktalara oncelik veren agirliklar.</summary>
        double[] Agirlik(V3 q, List<int> l, int K)
        {
            double[,] A = new double[4, 5]; double[][] X = new double[K][]; double[] w = new double[K];
            for (int i = 0; i < K; i++) { V3 d = yer[l[i]] - q; X[i] = new[] { 1, d.x, d.y, d.z }; w[i] = 1 / (V3.Dot(d, d) + .01); for (int a = 0; a < 4; a++) for (int b = 0; b < 4; b++) A[a, b] += w[i] * X[i][a] * X[i][b]; }
            for (int a = 0; a < 4; a++) A[a, a] += 1e-6; A[0, 4] = 1;
            for (int a = 0; a < 4; a++) { int e = a; for (int b = a + 1; b < 4; b++) if (Math.Abs(A[b, a]) > Math.Abs(A[e, a])) e = b; for (int c = 0; c < 5; c++) { double g = A[a, c]; A[a, c] = A[e, c]; A[e, c] = g; } for (int b = 0; b < 4; b++) if (b != a) { double r = A[b, a] / A[a, a]; for (int c = a; c < 5; c++) A[b, c] -= r * A[a, c]; } }
            double[] f = new double[K]; double t = 0; for (int i = 0; i < K; i++) { double s = 0; for (int a = 0; a < 4; a++) s += X[i][a] * A[a, 4] / A[a, a]; f[i] = w[i] * s; t += f[i]; } for (int i = 0; i < K; i++) f[i] /= t; return f;
        }
    }
}
