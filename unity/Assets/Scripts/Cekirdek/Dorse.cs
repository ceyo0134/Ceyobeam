using System;
using System.Collections.Generic;

namespace Ceyobeam.Cekirdek
{
    /// <summary>Dorttek fazla teker: gorunur, doner, yere basar. Yuku bagli oldugu ana teker (ust) tasir.</summary>
    public struct EkTeker { public int ust; public V3 yer; public double r; }

    /// <summary>
    /// Buyuk araclar: cok aksli tekerler, cekiciye tek noktadan (king pin) bagli dorse, elle acilan kaput.
    /// Dorse motoru olmayan ayri bir Arac'tir; on tekerleri gorunmez, bagli degilken destek ayagi olarak yere basar.
    /// </summary>
    public sealed partial class Arac
    {
        // ------------------------------------------------------------ kurulus
        /// <summary>Mod modelinden arac (ve varsa dorsesini) kurar. v, dv: IskeletKur ciktilari.</summary>
        public static Arac Kur(ModOku m, byte[] v, byte[] dv)
        {
            Arac a = new Arac(v, m.motor); a.ek = m.ekTeker.ToArray(); if (m.dorse == null || dv == null) return a;
            Arac d = new Arac(dv); d.dorseMi = true; d.ek = m.dorse.ekTeker.ToArray(); d.saglamTeker = true; a.dorse = d; d.sahip = a; a.pimC = m.pim; d.pimC = m.pim - new V3(0, 0, m.dorseZ); a.dorseZ = m.dorseZ;
            a.PimKur(); d.PimKur(); a.Bagla(true); a.Sifirla(new V3(), 0); return a;
        }
        public EkTeker[] ek = new EkTeker[0]; public bool dorseMi; public Arac dorse, sahip, cekici;      // dorse: cekicinin dorsesi. sahip: dorsenin cekicisi. cekici: su an bagli oldugu cekici
        public bool DorseBagli { get { return dorse != null && dorse.cekici == this; } }
        /// <summary>Dorsesiyle birlikte boyu.</summary>
        public double TamBoy { get { return DorseBagli ? Boy + dorse.Boy * .8 : Boy; } }
        V3 pimC; double dorseZ; int[] pimN; double[] pimW; V3 bagKay; double bagT; public double bagKuvvet; double bagUzun;

        /// <summary>Pimin yuku yakindaki sekiz sasi noktasina, toplam moment dogru kalacak sekilde dagitilir.</summary>
        void PimKur()
        {
            List<int> l = new List<int>(); for (int i = 0; i < nFrame; i++) if (Array.IndexOf(eng, i) < 0) l.Add(i); l.Sort((a, b) => (P0(a) - pimC).Len.CompareTo((P0(b) - pimC).Len)); int K = Math.Min(12, l.Count); pimN = l.GetRange(0, K).ToArray(); pimW = Yay(pimN, pimC);
        }
        double[] Yay(int[] n, V3 q)
        {
            int K = n.Length; double[,] A = new double[4, 5]; double[][] X = new double[K][]; double[] w = new double[K];
            for (int i = 0; i < K; i++) { V3 d = P0(n[i]) - q; X[i] = new[] { 1, d.x, d.y, d.z }; w[i] = 1 / (V3.Dot(d, d) + .3); for (int a = 0; a < 4; a++) for (int b = 0; b < 4; b++) A[a, b] += w[i] * X[i][a] * X[i][b]; }
            for (int a = 0; a < 4; a++) A[a, a] += 1e-6; A[0, 4] = 1;
            for (int a = 0; a < 4; a++) { int e = a; for (int b = a + 1; b < 4; b++) if (Math.Abs(A[b, a]) > Math.Abs(A[e, a])) e = b; for (int c = 0; c < 5; c++) { double g = A[a, c]; A[a, c] = A[e, c]; A[e, c] = g; } for (int b = 0; b < 4; b++) if (b != a) { double r = A[b, a] / A[a, a]; for (int c = a; c < 5; c++) A[b, c] -= r * A[a, c]; } }
            double[] f = new double[K]; double t = 0; for (int i = 0; i < K; i++) { double s = 0; for (int a = 0; a < 4; a++) s += X[i][a] * A[a, 4] / A[a, a]; f[i] = w[i] * s; t += f[i]; } for (int i = 0; i < K; i++) f[i] /= t; return f;
        }
        public V3 PimYer { get { V3 s = new V3(); for (int i = 0; i < pimN.Length; i++) s = s + Pn(pimN[i]) * pimW[i]; return s; } }
        V3 PimHiz { get { V3 s = new V3(); for (int i = 0; i < pimN.Length; i++) s = s + Vn(pimN[i]) * pimW[i]; return s; } }
        double PimTers { get { double s = 0; for (int i = 0; i < pimN.Length; i++) s += pimW[i] * pimW[i] * im[pimN[i]]; return s; } }
        void PimBas(V3 F) { for (int i = 0; i < pimN.Length; i++) { int n = pimN[i]; double w = pimW[i]; fx[n] += F.x * w; fy[n] += F.y * w; fz[n] += F.z * w; } }

        /// <summary>Dorseyi baglar. zorla: yeri tam oturuyor sayilir. Uzaksa false.</summary>
        public bool Bagla(bool zorla)
        {
            if (dorse == null || bolundu && !zorla) return false; if (!zorla) { V3 k = dorse.PimYer - PimYer; if (Math.Sqrt(k.x * k.x + k.z * k.z) > 1.3 || Math.Abs(k.y) > .9 || yukari.y < .8 || dorse.yukari.y < .8) return false; dorse.bagKay = k; } else dorse.bagKay = new V3();
            dorse.cekici = this; dorse.bagT = 0; dorse.bagUzun = 0; dorse.uyku = false; dorse.durgun = 0; return true;
        }
        public void Ayir() { if (dorse == null) return; dorse.cekici = null; dorse.uyku = false; dorse.durgun = 0; }
        void DorseSifirla(V3 yer, double yaw, double hizBas) { if (dorse == null) return; Bagla(true); dorse.Sifirla(yer + new V3(Math.Sin(yaw) * dorseZ, 0, Math.Cos(yaw) * dorseZ), yaw, hizBas); }

        /// <summary>Dorse icin her fizik adiminda: pim iki aracta da ayni yerde kalir, dorse yalniz saga sola serbest doner.</summary>
        internal void BagAdim()
        {
            Arac c = cekici; if (c == null) return; bagT += DT; V3 kay = bagKay * Math.Exp(-bagT * 4); V3 d = c.PimYer + kay - PimYer, v = c.PimHiz - PimHiz; double me = 1 / (PimTers + c.PimTers);
            V3 F = d * (.035 * me / (DT * DT)) + v * (.30 * me / DT); double L = F.Len, enk = 620000 * Math.Min(1.5, Math.Max(c.kut, kut)); if (L > enk) { F = F * (enk / L); bagUzun += DT; } else bagUzun = Math.Max(0, bagUzun - DT * .5);
            bagKuvvet = L; if (bagUzun > .035 || d.Len > .35 && bagT > .5) { cekici = null; olaylar.Enqueue(new Olay { tur = OlayTur.DorseKoptu, yer = PimYer, hiz = hiz }); return; }
            PimBas(F); c.PimBas(F * -1);
            // tabla: yana yatmayi birlikte tasirlar; 80 dereceden sonra dorse kabine dayanir
            double I = Math.Min(kutle0 * kut, c.kutle0 * c.kut) * .5; V3 e = V3.Cross(yukari, c.yukari); double rol = V3.Dot(e, ileri); V3 T = ileri * (rol * I * 60 - V3.Dot(DonusHiz() - c.DonusHiz(), ileri) * I * 5);
            double yaw = Math.Atan2(V3.Dot(V3.Cross(c.ileri, ileri), c.yukari), V3.Dot(c.ileri, ileri)), as_ = Math.Abs(yaw) - 1.40; if (as_ > 0) T = T - c.yukari * (Math.Sign(yaw) * Math.Min(as_, .5) * I * 700 + V3.Dot(DonusHiz() - c.DonusHiz(), c.yukari) * I * 30);
            T = T - c.yukari * (V3.Dot(DonusHiz() - c.DonusHiz(), c.yukari) * I * .25);      // tablanin surtunmesi: dorse sallanmaz
            Moment(govdeN, T); c.Moment(c.govdeN, T * -1);
        }
        V3 DonusHiz()
        {   // sasinin dort ucundan aci hizi
            V3 on = (Vn(eks[0]) + Vn(eks[1])) * .5 - (Vn(eks[2]) + Vn(eks[3])) * .5, yn = (Vn(eks[1]) + Vn(eks[3])) * .5 - (Vn(eks[0]) + Vn(eks[2])) * .5; double lz = Math.Max(.5, P0(eks[0]).z - P0(eks[2]).z), lx = Math.Max(.2, P0(eks[1]).x - P0(eks[0]).x);
            return yukari * (V3.Dot(on, sag) / lz) - sag * (V3.Dot(on, yukari) / lz) + ileri * (V3.Dot(yn, yukari) / lx);
        }
        /// <summary>Dorsenin sofor yerine gecen hali: yalniz cekicinin freni gelir.</summary>
        void DorseSur()
        {
            motorTork = 0; dirA = 0; devir = 0; yuk = 0; for (int i = 0; i < 4; i++) tekFren[i] = 0; destek = true;
            if (cekici != null) { frenTork = cekici.frenTork / cekici.kut * kut * 1.2; elTork = cekici.elTork / cekici.kut * kut; if (cekici.vites == 0 && cekici.gosterGaz > .05) frenTork = 0; } else { frenTork = 6000 * kut; elTork = 3400 * kut; }
        }

        /// <summary>Cekici ile kendi dorsesi: bagliyken ve altina geri girerken birbirine carpmaz.</summary>
        internal bool Bagdas(Arac b) { Arac d = dorseMi ? this : b, c = dorseMi ? b : this; return d.dorseMi && d.sahip == c && (d.cekici == c || (d.PimYer - c.PimYer).Len < 4 && V3.Dot(d.ileri, c.ileri) > .4); }

        // ------------------------------------------------------------ cok aksli tekerler
        double[] ekAci, ekY;
        /// <summary>Ek tekerlerin goruntu donusumleri: ana tekerle ayni hizda doner, her biri kendi yerindeki zemine basar.</summary>
        void EkCerceve(float[] cik, V3 koken)
        {
            if (ekY == null) ekY = new double[ek.Length];
            for (int i = 0; i < ek.Length; i++)
            {
                EkTeker q = ek[i]; int w = q.ust; V3 A = tekerEks[w]; if (A.Len < .5) A = sag; V3 u = V3.Cross(Pn(hub[w, 0]) - Pn(hub[w, 1]), A).Norm; u = V3.Cross(A, u).Norm; V3 f = V3.Cross(A, u), C;
                if (tekerKopuk[w] || bolundu) C = tekerC[w] + A * (q.yer.x - tekerYer[w].x) + u * (q.yer.y - tekerYer[w].y) + f * (q.yer.z - tekerYer[w].z);
                else
                {
                    C = merkez + sag * q.yer.x + yukari * q.yer.y + ileri * q.yer.z; double h; V3 n; int yz; zemin.Zemin(C.x, C.z, out h, out n, out yz); double y = yukari.y > .5 ? M.Clamp((h + q.r - .015 - C.y) / yukari.y, -.14, .16) : -.10; ekY[i] += (y - ekY[i]) * .5; C = C + yukari * ekY[i];
                }
                double t = aci[w] * R[w] / q.r, c = Math.Cos(t), s = Math.Sin(t); Rijit(cik, nn + 8 + i, A, u * c + f * s, f * c - u * s, C - koken, q.yer);
            }
        }

        // ------------------------------------------------------------ elle acilan kaput (motor arkadaysa bagaj)
        int kapak; readonly List<int> kapakBag = new List<int>(); bool kapakIlk; public double KapakAci; int[] kapakN, kapakM;
        public bool KapakAcik { get { return kapak != 0 || kilitAcik[MotorKapak] || kopuk[MotorKapak]; } }
        /// <summary>Kaputu acar ya da kapatir. 0: olmadi, 1: aciliyor, 2: kapaniyor.</summary>
        public int KapakBas()
        {
            int p = MotorKapak; if (!varParca[p] || kopuk[p] || mentN[p] <= 0) return 0; if (kapak == 1) { kapak = -1; return 2; }
            if (kapakN == null) { HashSet<int> mt = new HashSet<int>(); List<int> l = new List<int>(); for (int i = 0; i < nn; i++) if (part[i] == p) l.Add(i); for (int i = 0; i < nb; i++) if (bg[i] == 100 + p) { if (part[ba[i]] == p) mt.Add(ba[i]); if (part[bb[i]] == p) mt.Add(bb[i]); } kapakN = l.ToArray(); kapakM = new int[mt.Count]; mt.CopyTo(kapakM); if (kapakM.Length == 0) return 0; }
            if (kapak == 0) { kapakIlk = kilitAcik[p]; kapakBag.Clear(); for (int i = 0; i < nb; i++) if (bg[i] == 200 + p && bOk[i]) { bOk[i] = false; kapakBag.Add(i); } kilitAcik[p] = true; } kapak = 1; uyku = false; return 1;
        }
        void KapakSifirla() { kapak = 0; kapakBag.Clear(); }
        /// <summary>Gazli amortisor gibi: kaputu menteseleri etrafinda hedef aciya iter.</summary>
        void KapakKuvvet()
        {
            int p = MotorKapak; if (kopuk[p]) { kapak = 0; return; } if (kapak > 0 && Math.Abs(hizIleri) > 5) kapak = -1;      // ruzgar kaputu cama vurmasin: hareket edince kendiliginden kapanir
            V3 H = new V3(), H0 = new V3(), O = new V3(), O0 = new V3(), vh = new V3(); foreach (int i in kapakM) { H = H + Pn(i); H0 = H0 + P0(i); vh = vh + Vn(i); } double t = 1.0 / kapakM.Length; H = H * t; H0 = H0 * t; vh = vh * t; foreach (int i in kapakN) { O = O + Pn(i); O0 = O0 + P0(i); } t = 1.0 / kapakN.Length; O = O * t - H; O0 = O0 * t - H0;
            double yon = O0.z >= 0 ? 1 : -1, a0 = Math.Atan2(O0.y, Math.Abs(O0.z)), a = Math.Atan2(V3.Dot(O, yukari), V3.Dot(O, ileri) * yon) - a0; V3 eks = sag * -yon;      // eks etrafinda + donus kapagi kaldirir
            double w = 0, r2 = 0; foreach (int i in kapakN) { V3 r = Pn(i) - H; w += V3.Dot(V3.Cross(r, Vn(i) - vh), eks); r2 += V3.Dot(r, r); } w /= Math.Max(1e-6, r2); KapakAci = a; double hedef = kapak > 0 ? 1.0 : -.01, al = M.Clamp((hedef - a) * (kapak < 0 ? 90 : 45), -60, 22) - w * 11 + 7;
            foreach (int i in kapakN) { V3 F = V3.Cross(eks, Pn(i) - H) * (m[i] * al); fx[i] += F.x; fy[i] += F.y; fz[i] += F.z; }
            if (kapak < 0 && a < .03 && Math.Abs(w) < .6) { foreach (int i in kapakBag) { bOk[i] = true; bRest[i] = (Pn(ba[i]) - Pn(bb[i])).Len; } kapakBag.Clear(); kilitAcik[p] = kapakIlk; kapak = 0; }
        }
    }
}
