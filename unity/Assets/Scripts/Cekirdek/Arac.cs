using System;
using System.Collections.Generic;
using System.IO;
using Unity.IL2CPP.CompilerServices;

namespace Ceyobeam.Cekirdek
{
    public struct Girdi
    {
        public double gaz, fren, direksiyon, elFreni;   // 0..1, direksiyon -1..1
    }

    /// <summary>
    /// Nokta-yay (node-beam) yumusak govdeli arac. Gorunen her ezilme, kopma ve surus degisikligi
    /// bu noktalarin hareketinden cikar; hazir animasyon yoktur.
    /// </summary>
    [Il2CppSetOption(Option.NullChecks, false)]
    [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
    public sealed partial class Arac
    {
        public const double DT = 1.0 / 2000;
        const double G = 9.81;

        // ---- veri
        public int nn, nb, ns, nv, nt, nFrame;
        public double[] X0, Y0, Z0;                       // dinlenme konumu
        public double[] px, py, pz, vx, vy, vz, fx, fy, fz, m, im;
        public int[] part;
        int[] ba, bb, bt, bg;
        double[] bk, bc, by0, bbr, bar, bL0, bRest, bY;
        bool[] bOk; int[] bagS;
        public double[] hasar;                            // nokta basina kalici ezilme (m)
        // carpisma noktalari
        int[] sPart, sState, sIdx; double[] sW; public float[] sPos; double[] sEm; double[] sNx, sNy, sNz;
        // gorsel
        public float[] vPos, vNor, vUv, vW; public int[] vMeta, vIdx; public int[][] tris;
        // teker
        public readonly int[,] hub = new int[4, 4];
        readonly int[] rot = new int[4], yay = new int[4], eng = new int[8], rf = new int[28];
        readonly double[,] hubC = new double[4, 4], hubA = new double[4, 4];  // merkez ve eksen ucu agirliklari
        public readonly double[] omega = new double[4], aci = new double[4], yukN = new double[4], kayma = new double[4], lastikHava = new double[4], egrilik = new double[4];
        readonly double[] bsx = new double[4], bsy = new double[4];
        public readonly bool[] tekerKopuk = new bool[4], temas = new bool[4];
        public readonly int[] tekerYuzey = new int[4];
        public readonly V3[] temasYer = new V3[4], tekerC = new V3[4], tekerEks = new V3[4];
        readonly double[] rotBoy0 = new double[4], rotHiz = new double[4];
        public readonly double[] R = { .335, .335, .335, .335 }, YG = { .11, .11, .11, .11 }; readonly double[] IW = { 1.35, 1.35, 1.35, 1.35 };
        public readonly V3[] tekerYer = new V3[4];        // dinlenme halinde teker merkezleri
        public Esleme esle = new Esleme();
        double dingil = 2.854, iz = 1;                    // iz: teker aciklignin Bavara'ya orani
        public readonly bool[] varParca = new bool[13], varDurum = new bool[13];

        // ---- ayarlar (hepsi ozgun degerlerden yeniden hesaplanir)
        double[] m0, k0, c0, y00, br0, em0; public double kutle0;
        double devrilmez = 1, kut = 1, guc = 1, tut = 1, sert = 1, frenK = 1, sag_ = 1, maxHiz = 1e9, kd = .47, son = Son; int surus = 1; readonly double[] yayOn = { 3700, 3500 };

        // ---- durum
        public readonly int[] durum = new int[13];        // 0 saglam 1 catlak 2 kirik  (cam, far, ayna)
        public readonly bool[] kopuk = new bool[13], kilitAcik = new bool[13];
        readonly int[] mentN = new int[13], kilitN = new int[13], kilitT = new int[13], mentT = new int[13];
        readonly double[] kopmaT = new double[13];
        readonly double[] durumDarbe = new double[13];
        public readonly Queue<Olay> olaylar = new Queue<Olay>();
        public IZemin zemin; public CisimIzgara cisimler;
        public V3 ileri, sag, yukari, merkez, hiz;        // govde ekseni
        public double hizIleri, yanal, sapma;
        public double surtunme; public V3 surtunmeYer;    // kivilcim/ses
        public double darbe;                              // son adimdaki en buyuk carpma kuvveti
        double darbeSon; double t;
        public bool destek = true;

        // ---- guc aktarma
        static readonly double[] Vites = { -3.72, 0, 5.0, 3.2, 2.143, 1.72, 1.313, 1.0, .823, .64 };
        const double Son = 3.15, BEYGIR = 510, RELANTI = 800, KIRMIZI = 7200;
        public int vites = 2; public double devir = RELANTI, gucKat = 1, isi = 90, radyator = 1, gosterGaz;
        public bool motorOldu;
        double vitesT, dirA; public double Direksiyon { get { return dirA; } }
        double motorKayma0, onMesafe0;
        readonly Random rnd = new Random(12345);

        readonly List<Cisim>[] aday = new List<Cisim>[17];
        readonly double[] pmin = new double[17 * 3], pmax = new double[17 * 3];

        public Arac(byte[] veri, MotorModel motor = null)
        {
            mot = motor; if (motor != null) sil = motor.sil;
            using (BinaryReader b = new BinaryReader(new MemoryStream(veri)))
            {
                string im_ = new string(b.ReadChars(4)); if (im_ != "CBM1" && im_ != "CBM2") throw new Exception("arac dosyasi bozuk");
                nn = b.ReadInt32(); nb = b.ReadInt32(); ns = b.ReadInt32(); nv = b.ReadInt32(); nt = b.ReadInt32(); int nm = b.ReadInt32(); nFrame = b.ReadInt32();
                for (int w = 0; w < 4; w++) tekerYer[w] = new V3(w % 2 == 0 ? -.804 : .804, .318, w < 2 ? 1.427 : -1.427);
                if (im_ == "CBM2")
                {   // mod araci: teker olculeri + iskelet eslemesi
                    for (int w = 0; w < 4; w++) { tekerYer[w] = new V3(b.ReadDouble(), b.ReadDouble(), b.ReadDouble()); R[w] = b.ReadDouble(); YG[w] = b.ReadDouble(); }
                    foreach (double[] q in new[] { esle.z, esle.y, esle.xOn, esle.xAr }) for (int i = 0; i < q.Length; i++) q[i] = b.ReadDouble();
                    dingil = (tekerYer[0].z + tekerYer[1].z - tekerYer[2].z - tekerYer[3].z) * .5; iz = (tekerYer[1].x - tekerYer[0].x + tekerYer[3].x - tekerYer[2].x) / 3.216;
                }
                X0 = new double[nn]; Y0 = new double[nn]; Z0 = new double[nn]; m = new double[nn]; im = new double[nn]; part = new int[nn];
                for (int i = 0; i < nn; i++) { X0[i] = b.ReadSingle(); Y0[i] = b.ReadSingle(); Z0[i] = b.ReadSingle(); }
                for (int i = 0; i < nn; i++) { m[i] = b.ReadSingle(); im[i] = 1 / m[i]; }
                for (int i = 0; i < nn; i++) part[i] = b.ReadInt32();
                ba = new int[nb]; bb = new int[nb]; bt = new int[nb]; bg = new int[nb];
                for (int i = 0; i < nb; i++) { ba[i] = b.ReadInt32(); bb[i] = b.ReadInt32(); bt[i] = b.ReadInt32(); bg[i] = b.ReadInt32(); }
                bk = new double[nb]; bc = new double[nb]; by0 = new double[nb]; bbr = new double[nb]; bar = new double[nb]; bL0 = new double[nb]; bRest = new double[nb]; bY = new double[nb]; bOk = new bool[nb]; bagS = new int[nn];
                for (int i = 0; i < nb; i++) { bk[i] = b.ReadSingle(); bc[i] = b.ReadSingle(); by0[i] = b.ReadSingle(); bbr[i] = b.ReadSingle(); bar[i] = b.ReadSingle(); }
                for (int w = 0; w < 4; w++) for (int k = 0; k < 4; k++) hub[w, k] = b.ReadInt32();
                for (int w = 0; w < 4; w++) { rot[w] = b.ReadInt32(); yay[w] = b.ReadInt32(); }
                for (int k = 0; k < 8; k++) eng[motor != null && motor.ters ? k ^ 5 : k] = b.ReadInt32();
                for (int k = 0; k < rf.Length; k++) rf[k] = b.ReadInt32();
                sPart = new int[ns]; sState = new int[ns]; sIdx = new int[ns * 8]; sW = new double[ns * 8]; sPos = new float[ns * 3]; sEm = new double[ns]; sNx = new double[ns]; sNy = new double[ns]; sNz = new double[ns];
                for (int i = 0; i < ns; i++)
                {
                    sPart[i] = b.ReadInt32(); sState[i] = b.ReadInt32();
                    for (int k = 0; k < 8; k++) sIdx[i * 8 + k] = b.ReadInt32();
                    for (int k = 0; k < 8; k++) sW[i * 8 + k] = b.ReadSingle();
                    for (int k = 0; k < 3; k++) sPos[i * 3 + k] = b.ReadSingle();
                    sNx[i] = b.ReadSingle(); sNy[i] = b.ReadSingle(); sNz[i] = b.ReadSingle();
                    double w = 0; for (int k = 0; k < 8; k++) w += sW[i * 8 + k] * sW[i * 8 + k] * im[sIdx[i * 8 + k]];
                    sEm[i] = 1 / w;
                }
                vPos = F(b, nv * 3); vNor = F(b, nv * 3); vUv = F(b, nv * 2); vMeta = I(b, nv * 3); vIdx = I(b, nv * 4); vW = F(b, nv * 4);
                tris = new int[nm][];
                for (int k = 0; k < nm; k++) tris[k] = I(b, b.ReadInt32() * 3);
            }
            px = new double[nn]; py = new double[nn]; pz = new double[nn]; vx = new double[nn]; vy = new double[nn]; vz = new double[nn];
            fx = new double[nn]; fy = new double[nn]; fz = new double[nn]; hasar = new double[nn];
            for (int i = 0; i < nb; i++)
            {
                double dx = X0[ba[i]] - X0[bb[i]], dy = Y0[ba[i]] - Y0[bb[i]], dz = Z0[ba[i]] - Z0[bb[i]];
                bL0[i] = Math.Sqrt(dx * dx + dy * dy + dz * dz);
                int g = bg[i];
                if (g >= 100 && g < 200) mentT[g - 100]++; else if (g >= 200 && g < 300) kilitT[g - 200]++;
            }
            for (int w = 0; w < 4; w++)
            {
                V3 c = tekerYer[w];
                Agirlik(w, c, hubC); Agirlik(w, c + new V3(1, 0, 0), hubA);
                rotBoy0[w] = bL0[rot[w]];
            }
            for (int i = 0; i < nn; i++) if (part[i] < 13) varParca[part[i]] = true;
            sPay = new double[ns]; double uOn = -9, uAr = 9; for (int i = 0; i < ns; i++) { uOn = Math.Max(uOn, sPos[i * 3 + 2]); uAr = Math.Min(uAr, sPos[i * 3 + 2]); }
            for (int i = 0; i < ns; i++) if (sPart[i] == 0) { double z = sPos[i * 3 + 2]; if (varParca[2] && z > uOn - .85) sPay[i] = TAMPON; else if (varParca[3] && z < uAr + .70) sPay[i] = -TAMPON; }
            for (int i = 0; i < nv; i++) { int d = vMeta[i * 3 + 2]; if (d > 0 && d < 13) varDurum[d] = true; }
            m0 = (double[])m.Clone(); k0 = (double[])bk.Clone(); c0 = (double[])bc.Clone(); y00 = (double[])by0.Clone(); br0 = (double[])bbr.Clone(); em0 = (double[])sEm.Clone();
            // yaylarin durgun yuku agirlik merkezinden bulunur
            double Ms = 0, Mz = 0, My = 0; for (int i = 0; i < nn; i++) { kutle0 += m[i]; My += m[i] * Y0[i]; if (part[i] < 13) { Ms += m[i]; Mz += m[i] * Z0[i]; } }
            double pay_ = M.Clamp((Mz / Ms - (tekerYer[2].z + tekerYer[3].z) * .5) / dingil, .25, .75); yayOn[0] = 3700 * Ms * pay_ / (1462.2 * .5217); yayOn[1] = 3500 * Ms * (1 - pay_) / (1462.2 * .4783);
            devrilmez = M.Clamp(.70 * (.804 * iz) / (My / kutle0), .45, 1);   // yuksek ve dar araclar duz yolda kendi kendine devrilmesin
            // tahrik tepkisini tasiyan arka alt sasi noktalari
            for (int k = 0; k < 8; k++)
            {
                V3 h = esle.Yer((k & 1) == 0 ? -.42 : .42, (k & 2) == 0 ? .27 : .52, (k & 4) == 0 ? -1.10 : -1.80), g = esle.Yer((k & 1) == 0 ? -.42 : .42, (k & 2) == 0 ? .25 : .50, (k & 4) == 0 ? 1.08 : 1.78); double e = 1e9, e2 = 1e9;
                for (int i = 0; i < nFrame; i++) { double d = (P0(i) - h).Len; if (d < e) { e = d; dif[k] = i; } d = (P0(i) - g).Len; if (d < e2) { e2 = d; difOn[k] = i; } }
            }
            for (int k = 0; k < 8; k++) govdeN[k] = rf[k];
            for (int k = 0; k < 4; k++) eks[k] = rf[k]; taraf = new sbyte[nn]; sKapali = new bool[ns]; cizik = new double[nn];
            { List<int> l = new List<int>(); V3 a = esle.Yer(.35, .3, .62), b = esle.Yer(.35, .3, -.95); for (int i = 0; i < nFrame; i++) if (Array.IndexOf(eng, i) < 0 && Math.Abs(X0[i]) < a.x && Y0[i] < esle.Yer(0, .45, 0).y && Z0[i] < a.z && Z0[i] > b.z) l.Add(i); ortaN = l.ToArray(); }
            for (int i = 0; i < aday.Length; i++) aday[i] = new List<Cisim>();
            KomsuKur(); parcaKutu();
            AyarUygula(new AracAyar { d = new double[] { 320, BEYGIR, kutle0, 1, 1, 1, 1 } });
        }

        public double Boy { get { return esle.z[0] - esle.z[3]; } }
        V3 kY0, kY1, kY2, kX;
        void parcaKutu() { kY0 = esle.Yer(.8, .78, 1.95); kY1 = esle.Yer(.8, .92, -2.2); kY2 = esle.Yer(.8, 1.32, .75); kX = esle.Yer(.8, .2, -1.55); }

        /// <summary>Surus ayarlarini uygular ve araci sifirlar. Butun kuvvetler agirlikla birlikte olceklenir; boylece her agirlikta hesap kararli kalir.</summary>
        public void AyarUygula(AracAyar a)
        {
            double f = kut = a.d[2] / kutle0; tut = a.d[3] * devrilmez; sert = a.d[4]; frenK = a.d[5]; sag_ = a.d[6]; surus = a.cekis; guc = a.d[1] / BEYGIR;
            maxHiz = a.d[0] / 3.6; kd = Math.Min(.47, .9 * 380000 * guc / (maxHiz * maxHiz * maxHiz)) ; son = Son * Math.Min(1, 425 / a.d[0]);
            for (int i = 0; i < nn; i++) { m[i] = m0[i] * f; im[i] = 1 / m[i]; }
            for (int i = 0; i < ns; i++) sEm[i] = em0[i] * f;
            for (int i = 0; i < nb; i++)
            {
                double s = bt[i] == 3 ? sert : 1; bk[i] = k0[i] * f * s; bc[i] = c0[i] * f * Math.Sqrt(s); by0[i] = y00[i] * f * sag_;
                bbr[i] = bg[i] >= 100 && bg[i] < 300 ? br0[i] * f * sag_ : br0[i];
            }
            for (int w = 0; w < 4; w++) IW[w] = 1.35 * f * (R[w] / .335) * (R[w] / .335);
            Sifirla(merkez, Math.Atan2(ileri.x, ileri.z));
        }

        static float[] F(BinaryReader b, int n) { float[] a = new float[n]; byte[] q = b.ReadBytes(n * 4); Buffer.BlockCopy(q, 0, a, 0, q.Length); return a; }
        static int[] I(BinaryReader b, int n) { int[] a = new int[n]; byte[] q = b.ReadBytes(n * 4); Buffer.BlockCopy(q, 0, a, 0, q.Length); return a; }

        // dortyuzlu icinde barisentrik agirlik
        void Agirlik(int w, V3 p, double[,] cik)
        {
            V3 a = P0(hub[w, 0]), b = P0(hub[w, 1]) - a, c = P0(hub[w, 2]) - a, d = P0(hub[w, 3]) - a; p = p - a;
            double det = V3.Dot(b, V3.Cross(c, d));
            double wb = V3.Dot(p, V3.Cross(c, d)) / det, wc = V3.Dot(b, V3.Cross(p, d)) / det, wd = V3.Dot(b, V3.Cross(c, p)) / det;
            cik[w, 0] = 1 - wb - wc - wd; cik[w, 1] = wb; cik[w, 2] = wc; cik[w, 3] = wd;
        }

        V3 P0(int i) { return new V3(X0[i], Y0[i], Z0[i]); }
        public V3 Pn(int i) { return new V3(px[i], py[i], pz[i]); }
        public V3 Vn(int i) { return new V3(vx[i], vy[i], vz[i]); }

        /// <summary>Araci tamir edip verilen yere koyar.</summary>
        public void Sifirla(V3 yer, double yaw, double hizBas = 0)
        {
            double c = Math.Cos(yaw), s = Math.Sin(yaw);
            for (int i = 0; i < nn; i++)
            {
                px[i] = yer.x + X0[i] * c + Z0[i] * s; pz[i] = yer.z - X0[i] * s + Z0[i] * c; py[i] = yer.y + Y0[i] + .02;
                vx[i] = s * hizBas; vy[i] = 0; vz[i] = c * hizBas; hasar[i] = 0;
            }
            for (int i = 0; i < nb; i++)
            {
                bOk[i] = true; bRest[i] = bL0[i] * bar[i];
                // her sifirlamada malzeme dayanimi biraz degisir: ayni carpma birebir ayni sonucu vermez
                bY[i] = by0[i] * (bg[i] < 20 ? .88 + .24 * rnd.NextDouble() : 1);
            }
            Array.Clear(bagS, 0, nn); for (int i = 0; i < nb; i++) if (bt[i] == 0) { bagS[ba[i]]++; bagS[bb[i]]++; }
            for (int w = 0; w < 4; w++)
            {
                bRest[yay[w]] = bL0[yay[w]] + yayOn[w / 2] * kut / bk[yay[w]];
                rotBoy0[w] = bL0[rot[w]]; rotHiz[w] = 0; omega[w] = hizBas / R[w]; bsx[w] = bsy[w] = 0; tekerKopuk[w] = false; lastikHava[w] = 1; egrilik[w] = 0;
            }
            if (bolundu) { bolundu = false; kom = kom_; komX = komX_; komInv = komInv_; komE = komE_; parcaN = null; Array.Clear(taraf, 0, nn); Array.Clear(sKapali, 0, ns); for (int k = 0; k < 4; k++) eks[k] = rf[k]; }
            ortaEzik = 0; Array.Clear(cizik, 0, nn); boyaIzleri.Clear(); izGuc = 0; ezP.Clear(); ezW.Clear(); ezK.Clear();
            for (int i = 0; i < 13; i++) { camDok[i] = camHedef[i] = 0; sarkan[i] = false; sarkYay[i] = -1; durum[i] = 0; durumDarbe[i] = 0; kopuk[i] = false; kilitAcik[i] = false; mentN[i] = mentT[i]; kilitN[i] = kilitT[i]; }
            vites = 2; devir = RELANTI; gucKat = 1; isi = 90; radyator = 1; motorOldu = false; MotorSifirla(); dirA = 0; vitesT = 0; darbeSon = 0; sapmaDolu = 0; niyet = 0; duz = 0;
            olaylar.Clear(); for (int i = 0; i < 13; i++) vurusT[i] = -9; for (int i = 0; i < 4; i++) tekerVurus[i] = -9; zamanS = 0;
            Eksen();
            KapakSifirla(); DorseSifirla(yer, yaw, hizBas); onMesafe0 = V3.Dot((P0(rf[8]) + P0(rf[9])) * .5 - MotorOrta(true), new V3(0, 0, 1));
            motorKayma0 = V3.Dot(MotorOrta(true), new V3(0, 0, 1));
            if (hizBas > 1) for (vites = 2; vites < 9 && Rpm(vites) > 5200; ) vites++;
        }

        V3 MotorOrta(bool ilk) { V3 s = new V3(); for (int k = 0; k < 8; k++) s = s + (ilk ? P0(eng[k]) : Pn(eng[k])); return s * .125; }

        /// <summary>Hasari koruyarak araci tekerleri ustune cevirir.</summary>
        public void Duzelt()
        {
            V3 f = new V3(ileri.x, 0, ileri.z).Norm; if (f.Len < .5) f = new V3(0, 0, 1);
            V3 r = V3.Cross(new V3(0, 1, 0), f); V3 o = merkez; double alt = 1e9;
            double h; V3 n; int yz; zemin.Zemin(o.x, o.z, out h, out n, out yz);
            V3[] q = new V3[nn]; double yakin_ = Math.Max(4.5, Boy * .5 + 1.5);
            for (int i = 0; i < nn; i++)
            {
                V3 d = Pn(i) - o; V3 l = new V3(V3.Dot(d, sag), V3.Dot(d, yukari), V3.Dot(d, ileri));
                if (d.Len > yakin_) { q[i] = Pn(i); continue; }
                q[i] = o + r * l.x + new V3(0, 1, 0) * l.y + f * l.z; alt = Math.Min(alt, q[i].y);
            }
            for (int i = 0; i < nn; i++)
            {
                if ((Pn(i) - o).Len > yakin_) continue;
                px[i] = q[i].x; py[i] = q[i].y - alt + h + .35; pz[i] = q[i].z; vx[i] = vy[i] = vz[i] = 0;
            }
            for (int w = 0; w < 4; w++) omega[w] = 0;
            Eksen();
        }

        void Eksen()
        {
            V3 on = (Pn(eks[0]) + Pn(eks[1])) * .5, ar = (Pn(eks[2]) + Pn(eks[3])) * .5;
            ileri = (on - ar).Norm;
            V3 s = (Pn(eks[1]) - Pn(eks[0])) + (Pn(eks[3]) - Pn(eks[2]));
            yukari = V3.Cross(ileri, s).Norm; sag = V3.Cross(yukari, ileri);
            V3 o0 = (P0(eks[0]) + P0(eks[1]) + P0(eks[2]) + P0(eks[3])) * .25;
            merkez = (on + ar) * .5 - sag * o0.x - yukari * o0.y - ileri * o0.z;
            hiz = (Vn(eks[0]) + Vn(eks[1]) + Vn(eks[2]) + Vn(eks[3])) * .25;
            hizIleri = V3.Dot(hiz, ileri); yanal = V3.Dot(hiz, sag);
            V3 dv = (Vn(eks[0]) + Vn(eks[1])) * .5 - (Vn(eks[2]) + Vn(eks[3])) * .5;
            sapma = V3.Dot(dv, sag) / (P0(eks[0]).z - P0(eks[2]).z);
        }

        // ------------------------------------------------------------ yeni hasar durumlari
        public bool saglamTeker;                                       // mod arabasi: teker yamulmaz, yalniz sert carpmada kopar
        public bool bolundu; public sbyte[] taraf; bool[] sKapali;      // ikiye ayrilinca +1 on yari, -1 arka yari
        public readonly double[] camDok = new double[13]; readonly double[] camHedef = new double[13];   // dokulen cam orani 0..1
        public readonly bool[] sarkan = new bool[13]; readonly int[] sarkYay = new int[13]; readonly double[] sarkOmr = new double[13];
        public double[] cizik;                                         // nokta basina soyulan boya 0..1
        public struct BoyaIz { public V3 yer, n, yon; public double boy; }
        public readonly Queue<BoyaIz> boyaIzleri = new Queue<BoyaIz>(); BoyaIz izSon; double izGuc;
        readonly List<int> ezP = new List<int>(), ezW = new List<int>(); readonly List<Arac> ezK = new List<Arac>(); readonly int[] eks = new int[4]; int[] kom_; double[] komX_, komInv_; int[] ortaN;

        double birikim;
        /// <summary>Gercek sureyi sabit fizik adimlarina boler.</summary>
        public void Ilerlet(double sure, Girdi g)
        {
            birikim += Math.Min(sure, .05);
            int n = (int)(birikim / DT);
            birikim -= n * DT;
            if (n > 0) Adimla(n, g);
        }

        public void Adimla(int n, Girdi g) { Basla(n, g); for (int i = 0; i < n; i++) { Kuvvet(); Yurut(); } Bitir(n); }
        internal void Basla(int n, Girdi g) { Adaylar(n * DT); Eksen(); MotorTemasHazirla(); Surus(n * DT, g); darbe = 0; surtunme = 0; }
        internal void Bitir(int n)
        {
            t += n * DT;
            Eksen();
            if (izGuc > 0) { izSon.boy = Math.Min(1.2, izSon.boy * n * DT + .04); if (boyaIzleri.Count < 40) boyaIzleri.Enqueue(izSon); izGuc = 0; }
            Denetle(n * DT);
        }

        // ------------------------------------------------------------ suruculuk
        bool Tahrik(int w) { return !dorseMi && !bolundu && !aksKopuk[w] && !(saftKopuk && w >= 2) && (surus == 2 || (surus == 1) == (w >= 2)); }
        double Rpm(int v) { double w = 0; int c = 0; for (int i = 0; i < 4; i++) if (Tahrik(i) && !tekerKopuk[i]) { w += omega[i] * R[i]; c++; } return (c > 0 ? w / c : 0) / .335 * Vites[v] * son * 9.5493; }

        static double TorkEgri(double rpm)
        {
            if (rpm < 1000) return 260 + (rpm - 600) * .2;
            if (rpm < 2750) return 340 + (rpm - 1000) * .177;
            if (rpm < 5500) return 650;
            if (rpm < 6250) return 650 - (rpm - 5500) * .092;
            return Math.Max(0, 581 - (rpm - 6250) * .14);
        }

        double motorTork, frenTork, elTork, tcK = 1; readonly double[] tekFren = new double[4]; double duz, sapmaDolu, niyet, hasarliDon; readonly int[] govdeN = new int[8];

        void Surus(double dt, Girdi g)
        {
            if (dorseMi) { DorseSur(); return; }
            double v = hizIleri, av = Math.Abs(v);
            // direksiyon: hiz arttikca azalan en buyuk aci + dokunmatik icin hafif ters direksiyon destegi
            double enCok = Math.Min(.60, dingil * 14 * tut / Math.Max(9, v * v) + .085);
            double hedef = g.direksiyon * enCok; niyet = M.Move(niyet, hedef, dt * 1.6);
            if (destek && v > 6)
            {
                double beta = Math.Atan2(yanal - sapma * 1.4, v);
                // surucu viraja basarken ters direksiyon yalnizca belirgin savrulmada ve yumusak; birakinca tam
                bool virajda = g.direksiyon * beta < 0 && Math.Abs(g.direksiyon) > .3; double esik = virajda ? .24 : .06;
                if (Math.Abs(beta) > esik) hedef += (beta - Math.Sign(beta) * esik) * .75;
            }
            // direksiyon ortadayken duz gitsin: kucuk sapmalar yavasca toplanip geri alinir
            if (Math.Abs(g.direksiyon) > .02 || av < 4 || g.elFreni > .1) duz = 0; else { duz = M.Clamp(duz + sapma * dt, -.05, .05); if (destek && v > 0) hedef -= M.Clamp(duz * .5, -.014, .014); }
            hedef = M.Clamp(hedef, -.60, .60);
            dirA = M.Move(dirA, hedef, dt * (Math.Abs(hedef) < Math.Abs(dirA) ? 4.0 : 2.8) * (.55 + .45 * M.Clamp01(1 - av / 60)));
            for (int w = 0; w < 2; w++) if (bOk[rot[w]]) RotAyar(w, dt);

            hasarliDon = 0; bool onBozuk = false, yerde = false; for (int w = 0; w < 4; w++) { if (temas[w]) yerde = true; if (w < 2 && (tekerKopuk[w] || !bOk[rot[w]] || lastikHava[w] < .5 || egrilik[w] > .05)) onBozuk = true; }
            if (onBozuk && yerde && yukari.y > .6 && av > .8 && Math.Abs(g.direksiyon) > .05) hasarliDon = g.direksiyon * Math.Sign(v) * Math.Min(Math.Min(.95, av / 5.5), 9 / av);
            // vites: dururken frene basmak geri vitese alir
            double gaz = g.gaz, fren = g.fren;
            if (vites == 0) { if (gaz > .05 && v > -1.2) { vites = 2; vitesT = .15; } }
            else if (fren > .05 && gaz < .05 && v < .6) { vites = 0; vitesT = .15; }
            if (vites == 0) { double q = gaz; gaz = fren; fren = q; }
            else if (vites >= 2)
            {
                double rpm = Rpm(vites);
                if (vitesT <= -.25)
                {
                    double yukariRpm = 2600 + 4350 * Math.Pow(gaz, 1.1), asagiRpm = 1250 + 2300 * gaz;
                    if (vites < 9 && (rpm > yukariRpm && TahrikKayma() < 1.2 || rpm > 6950)) { vites++; vitesT = .13; }
                    else if (vites > 2 && rpm < asagiRpm && Rpm(vites - 1) < 6500) { vites--; vitesT = .16; }
                }
            }
            vitesT -= dt;
            gosterGaz = gaz;

            // motor devri ve kavrama (tork konvertoru kalkista kayar)
            double bag = Math.Abs(Rpm(vites));
            double hedefRpm = Math.Max(bag, motorOldu ? 0 : RELANTI + gaz * 1900 * M.Clamp01(1 - bag / 3200));
            if (vitesT > 0) hedefRpm = Math.Max(hedefRpm, devir - 9000 * dt);
            bool bosta = true; if (bolundu) destek = false; for (int w = 0; w < 4; w++) if (Tahrik(w) && !tekerKopuk[w]) bosta = false;
            if (bosta) hedefRpm = motorOldu ? 0 : RELANTI + gaz * (KIRMIZI - RELANTI);
            devir = M.Move(devir, hedefRpm, (hedefRpm > devir ? 14000 : 9000) * dt);
            if (kilitli) devir = M.Move(devir, 0, 20000 * dt);
            else if (!motorOldu && detay) { int bz = BozukSilindir; if (bz > 0) devir = Math.Max(250, devir + Math.Sin(krankAci * .5) * (18 + 22 * bz) * (devir < 1500 ? 1.6 : 1)); }      // eksik silindirle titrer
            double tork = 0; yuk = motorOldu ? 0 : gaz;
            if (!motorOldu)
            {
                double kis = isi > 118 ? M.Clamp(1 - (isi - 118) / 80, .35, 1) : 1, sinir = M.Clamp01((maxHiz + .6 - av) / 1.5); yuk = gaz * kis * (vitesT > 0 ? 0 : sinir);
                tork = MotorHesap(TorkEgri(devir) * gaz * guc * kis * sinir, dt) * (1 - .12 * saftEgri);
                if (devir < 2600 && bag < devir) tork *= 1 + .6 * (1 - bag / Math.Max(devir, 1));
                tork *= M.Clamp01((KIRMIZI + 250 - bag) / 400);
                if (vites == 0) tork *= .7 * M.Clamp01((13.5 + v) / 2.5);
            }
            if (motorOldu) MotorHesap(0, dt); tork -= Math.Sign(Rpm(vites)) * (kilitli ? 420 * M.Clamp01(bag / 300) : (1 - gaz) * (motorOldu ? 90 : 55) * M.Clamp01(bag / 1500));
            if (vitesT > 0 || bosta) tork = 0;
            motorTork = tork * Vites[vites] * son * .93;
            if (vites >= 2 && gaz < .02 && fren < .02 && av < 2.2 && !motorOldu) motorTork = 260 * kut;   // otomatik vites surunmesi
            frenTork = fren * 3600 * kut * frenK; elTork = g.elFreni * 3400 * kut;
            // dengeleme (ESC): savrulurken tek teker freni
            for (int i = 0; i < 4; i++) tekFren[i] = 0;
            if (destek && v > 9 && g.elFreni < .1)
            {
                double istenen = v * Math.Tan(niyet) / (dingil * (1 + v * v / 1600));
                double fark = sapma - M.Clamp(istenen, -12.5 * tut / v, 12.5 * tut / v);
                double es = .22 - .14 * M.Clamp01((v - 14) / 16), af = Math.Abs(fark), beta = Math.Abs(Math.Atan2(yanal, v));
                if (af > es) tekFren[fark > 0 ? 0 : 1] = kut * Math.Min(1900, (af - es) * 5200);
                if (vites >= 2 && motorTork > 0) motorTork *= 1 - .85 * Math.Max(M.Clamp01((af - es) * 5) * (fark * sapma > 0 ? 1 : 0), M.Clamp01((beta - .10) * 7));   // savrulurken gazi kis
            }
        }

        double OranKayma(int w) { return tekerKopuk[w] ? 0 : (omega[w] * R[w] - hizIleri) * Math.Sign(Vites[vites]) / Math.Max(3, Math.Abs(hizIleri)); }
        double TahrikKayma() { double e = 0; int c = 0; for (int w = 0; w < 4; w++) if (Tahrik(w)) { e += kayma[w]; c++; } return e * 2 / Math.Max(1, c); }

        void RotAyar(int w, double dt)
        {
            // rot kolu ucunu direksiyon ekseni (alt-ust rotil) etrafinda dondurup gereken rot boyunu bulur
            V3 U = P0(hub[w, 0]), L = P0(hub[w, 1]), T = P0(hub[w, 2]);
            int ic = ba[rot[w]] == hub[w, 2] ? bb[rot[w]] : ba[rot[w]]; V3 inn = P0(ic);
            double a = dirA; // ackermann
            bool icTeker = (a > 0) == (w == 1);
            if (Math.Abs(a) > 1e-4) { double rr = dingil / Math.Tan(Math.Abs(a)); a = Math.Sign(a) * Math.Atan(dingil / (rr + (icTeker ? -.5 : .5) * iz)); }
            V3 k = (U - L).Norm, d = T - L; double c = Math.Cos(a), s = Math.Sin(a);
            V3 q = d * c + V3.Cross(k, d) * s + k * (V3.Dot(k, d) * (1 - c));
            double boy = (L + q - inn).Len;
            rotHiz[w] = (boy - rotBoy0[w]) / Math.Max(1, Math.Round(dt / DT));   // kalici egrilik korunur
        }

        // ------------------------------------------------------------ cevre adaylari
        void Adaylar(double dt)
        {
            for (int p = 0; p < 17; p++) for (int k = 0; k < 3; k++) { pmin[p * 3 + k] = 1e9; pmax[p * 3 + k] = -1e9; }
            for (int i = 0; i < nn; i++)
            {
                int p = part[i]; if (p >= 17) p -= 4;
                double e = .35 + (Math.Abs(vx[i]) + Math.Abs(vz[i])) * dt * 1.5; if (p >= 13) e += .3;
                int o = p * 3;
                if (px[i] - e < pmin[o]) pmin[o] = px[i] - e; if (px[i] + e > pmax[o]) pmax[o] = px[i] + e;
                if (py[i] - e < pmin[o + 1]) pmin[o + 1] = py[i] - e;
                if (pz[i] - e < pmin[o + 2]) pmin[o + 2] = pz[i] - e; if (pz[i] + e > pmax[o + 2]) pmax[o + 2] = pz[i] + e;
            }
            if (cisimler != null) for (int p = 0; p < 17; p++) if (p >= 13 || varParca[p]) cisimler.Bul(pmin[p * 3], pmax[p * 3], pmin[p * 3 + 1], pmin[p * 3 + 2], pmax[p * 3 + 2], aday[p]);
        }

        // ------------------------------------------------------------ tek fizik adimi
        /// <summary>Kirilma olculeri. Panel/govde: ilk boya gore en cok uzama ve kisalma. Mentese/kilit: kac metre sokulunce ve dayanimin kac katinda kopar.</summary>
        public static double PANEL_UZ = 1.05, PANEL_KIS = .45, GOVDE_UZ = 1.06, YIRTIK = 1.45, MENT_AC = .06, KILIT_AC = .035, MENT_F = 3, KILIT_F = 1.7, TAMPON = .11; double[] sPay;
        internal void Kuvvet()
        {
            double[] px = this.px, py = this.py, pz = this.pz, vx = this.vx, vy = this.vy, vz = this.vz, fx = this.fx, fy = this.fy, fz = this.fz;
            // yercekimi + hava
            double hv = hiz.Len, ds = kd * hv / (kut * kutle0 * (1600 / 1634.2)), bas = .10 * hv * hv / 1600;
            for (int i = 0; i < nn; i++) { double q = m[i]; fx[i] = -vx[i] * ds * q; fy[i] = -(G + bas) * q - vy[i] * ds * q; fz[i] = -vz[i] * ds * q; }
            if (motorYakin && !dorseMi) MotorTemas(); if (kapak != 0) KapakKuvvet();
            for (int i = 0; i < nb; i++)
            {
                if (!bOk[i]) continue;
                int a = ba[i], b = bb[i];
                double dx = px[b] - px[a], dy = py[b] - py[a], dz = pz[b] - pz[a];
                double L = Math.Sqrt(dx * dx + dy * dy + dz * dz);
                double u = L - bRest[i]; int tp = bt[i];
                if (tp == 1) { if (u >= 0) continue; } else if (tp == 2) { if (u <= 0) continue; }
                double il = 1 / (L + 1e-9); dx *= il; dy *= il; dz *= il;
                double rv = (vx[b] - vx[a]) * dx + (vy[b] - vy[a]) * dy + (vz[b] - vz[a]) * dz;
                double F = bk[i] * u;
                if (tp == 0 || tp == 4)
                {
                    int gg = bg[i]; double Y = bY[i]; if (gg > 0 && gg < 13) Y *= akmaK[gg]; else if (gg >= 20 && gg < 24 && (saglamTeker || zamanS - tekerVurus[gg - 20] > .35)) Y = 1e12;   // darbe yoksa aski ve rot bukulmez
                    if (F > Y || F < -Y)
                    {
                        // akma: dinlenme boyu kalici degisir. Sac ezilir ve katlanir ama lastik gibi uzamaz: uzama siniri dar, kisalma siniri genis
                        int g = gg; bool panel = g > 0 && g < 13, bag = g >= 100 && g < 300; double l0 = bL0[i];
                        double d = F > 0 ? (F - Y) / bk[i] : (F + Y) / bk[i], yeni = bRest[i] + d, alt = l0 * (panel ? PANEL_KIS : .30), ust = l0 * (panel ? PANEL_UZ : g == 0 ? GOVDE_UZ : 9);
                        if (yeni < alt) { yeni = Math.Min(bRest[i], alt); F = Math.Max(F, -Y * 6); }
                        else if (yeni > ust) { yeni = Math.Max(bRest[i], ust); F = Math.Min(F, Y * 8); }
                        else F = F > 0 ? Y : -Y;
                        d = yeni - bRest[i]; bRest[i] = yeni; double ad = Math.Abs(d); bY[i] = Math.Min(bY[i] * (1 + ad / l0 * .5), by0[i] * 1.8 + 1);
                        hasar[a] += ad * .2; hasar[b] += ad * .2;
                        if (bag)
                        {   // mentese ve kilit: once egilir, ancak yerinden iyice sokulunce ya da cok sert cekilince kopar. Ezilmek baglantiyi koparmaz
                            bool ment = g < 200, kapi = g >= 205 && g <= 208; double ac = L - l0;
                            if (ac > (ment ? MENT_AC : kapi ? KILIT_AC * 1.6 : KILIT_AC) + .06 * l0 || bk[i] * u > bbr[i] * (ment ? MENT_F : kapi ? KILIT_F * 1.6 : KILIT_F)) { Kop(i); continue; }
                        }
                        else if (g == 0 || panel) { if (L > l0 * YIRTIK && bagS[a] > 5 && bagS[b] > 5) { Kop(i); continue; } }      // yalniz cok asiri cekmede yirtilir
                        else if (Math.Abs(L / l0 - 1) > bbr[i]) { Kop(i); continue; }
                    }
                }
                else if (tp == 3)
                {
                    F = Math.Max(F, -9e4 * kut);
                    if (L > bL0[i] * bbr[i] && !saglamTeker) { Kop(i); continue; }
                    double cc = rv < 0 ? bc[i] * .8 : bc[i] * 1.15;                 // sikisma / acilma amortisoru
                    F += M.Clamp(cc * rv, -9000 * kut, 9000 * kut); rv = 0;
                }
                else if (tp == 2 && L > bL0[i] * bbr[i] * 1.0 + 1e3) continue;
                F += bc[i] * rv;
                if (tp == 1 && F > 0) F = 0; else if (tp == 2 && F < 0) F = 0;
                double X = F * dx, Y1 = F * dy, Z = F * dz;
                fx[a] += X; fy[a] += Y1; fz[a] += Z; fx[b] -= X; fy[b] -= Y1; fz[b] -= Z;
            }
            // direksiyon her fizik adiminda azar azar islenir: dusuk FPS'te kare basi atlama rot kolunu bukup koparmasin
            for (int w = 0; w < 2; w++) if (rotHiz[w] != 0 && bOk[rot[w]]) { bRest[rot[w]] += rotHiz[w]; rotBoy0[w] += rotHiz[w]; }
            // cekis denetimi: arka teker kaymasini sinirlar
            double hed = 1;
            if (destek && gosterGaz > 0) { double k = 0; for (int w = 0; w < 4; w++) if (Tahrik(w)) k = Math.Max(k, OranKayma(w)); double es = .10 - .045 * M.Clamp01(Math.Abs(dirA) * 9) * M.Clamp01((Math.Abs(hizIleri) - 9) / 8); if (k > es) hed = M.Clamp(1 - (k - es) * 9, .08, 1); }
            tcK += (hed - tcK) * .02;
            for (int w = 0; w < 4; w++) Teker(w);
            if (hasarliDon != 0)
            {   // on teker kirik/kopukken de dondurulebilsin: govdeye sinirli donme momenti
                double fk = hasarliDon - sapma; Moment(govdeN, yukari * M.Clamp(fk * 14000 * kut, -11000 * kut, 11000 * kut));
            }
            Govde();
            DirekYay(); if (ezP.Count > 0) ParcaEz();
            if (acikVar) AcikPanel();
        }
        internal void Yurut()
        {
            double[] px = this.px, py = this.py, pz = this.pz, vx = this.vx, vy = this.vy, vz = this.vz, fx = this.fx, fy = this.fy, fz = this.fz;
            if (--sonumS <= 0) { sonumS = 8; Sondur(8 * DT); }
            for (int i = 0; i < nn; i++)
            {
                double q = im[i] * DT;
                vx[i] += fx[i] * q; vy[i] += fy[i] * q; vz[i] += fz[i] * q;
                px[i] += vx[i] * DT; py[i] += vy[i] * DT; pz[i] += vz[i] * DT;
            }
        }

        void Kop(int i)
        {
            int g = bg[i];
            if (g >= 100 && g < 300 && sarkYay[g % 100] == i && sarkOmr[g % 100] > 0) return;      // sarkan parcayi tutan son bag: omru bitince kopar
            bOk[i] = false; bagS[ba[i]]--; bagS[bb[i]]--;
            if (g >= 200 && g < 300)
            {
                int p = g - 200; kilitN[p]--;
                if (kilitN[p] <= kilitT[p] * .4 && !kilitAcik[p]) { kilitAcik[p] = true; if (mentT[p] > 0) olaylar.Enqueue(new Olay { tur = OlayTur.KilitAcildi, id = p, yer = Pn(ba[i]), hiz = Vn(ba[i]) }); }
            }
            else if (g >= 100 && g < 200) mentN[g - 100]--;
        }

        // ------------------------------------------------------------ teker + lastik
        const double SC = 1.45, SB = 1 / SC;
        static readonly double[] MuYuzey = { 1.22, .68, .78, 1.15 };

        void Teker(int w)
        {
            int h0 = hub[w, 0], h1 = hub[w, 1], h2 = hub[w, 2], h3 = hub[w, 3];
            double c0 = hubC[w, 0], c1 = hubC[w, 1], c2 = hubC[w, 2], c3 = hubC[w, 3], a0 = hubA[w, 0] - c0, a1 = hubA[w, 1] - c1, a2 = hubA[w, 2] - c2, a3 = hubA[w, 3] - c3;
            V3 C = new V3(px[h0] * c0 + px[h1] * c1 + px[h2] * c2 + px[h3] * c3, py[h0] * c0 + py[h1] * c1 + py[h2] * c2 + py[h3] * c3, pz[h0] * c0 + pz[h1] * c1 + pz[h2] * c2 + pz[h3] * c3);
            V3 A = new V3(px[h0] * a0 + px[h1] * a1 + px[h2] * a2 + px[h3] * a3, py[h0] * a0 + py[h1] * a1 + py[h2] * a2 + py[h3] * a3, pz[h0] * a0 + pz[h1] * a1 + pz[h2] * a2 + pz[h3] * a3).Norm;
            V3 Vc = new V3(vx[h0] * c0 + vx[h1] * c1 + vx[h2] * c2 + vx[h3] * c3, vy[h0] * c0 + vy[h1] * c1 + vy[h2] * c2 + vy[h3] * c3, vz[h0] * c0 + vz[h1] * c1 + vz[h2] * c2 + vz[h3] * c3);
            tekerC[w] = C; tekerEks[w] = A; if (dorseMi && w < 2 && cekici != null) { temas[w] = false; yukN[w] = 0; omega[w] = 0; return; }      // bagliyken destek ayaklari havada
            double r = R[w] * (lastikHava[w] > .5 ? 1 : .80);
            double sf = lastikHava[w] > .5 ? 1 : .45;
            double topFx = 0, topN = 0; V3 F = new V3(), Tq = new V3(); int yz = 0; double enN = 0;

            double gh; V3 gn; int gy;
            zemin.Zemin(C.x, C.z, out gh, out gn, out gy); if (ezP.Count > 0) gh += ezH[w];
            double hz = (C.y - gh) * gn.y, na = V3.Dot(gn, A);
            double Re = r * Math.Sqrt(Math.Max(0, 1 - na * na)) + YG[w] * Math.Abs(na);
            bool ana = false;
            if (hz < Re) { Temas(w, gn, Re, Re - hz, C, A, Vc, gy, true, sf, ref F, ref Tq, ref topFx, ref topN, ref enN); yz = gy; ana = true; temasYer[w] = C - gn * hz; }
            List<Cisim> ad = aday[13 + w];
            for (int q = 0; q < ad.Count; q++)
            {
                Cisim k = ad[q]; if (k.yikildi) continue;
                V3 n; double uz;
                V3 d = C - k.c;
                if (k.silindir)
                {
                    if (d.y > k.boy || d.y < -r) continue;
                    double l = Math.Sqrt(d.x * d.x + d.z * d.z); if (l < 1e-6) continue; n = new V3(d.x / l, 0, d.z / l); uz = l - k.r;
                }
                else
                {
                    double lx = V3.Dot(d, k.ex), ly = V3.Dot(d, k.ey), lz = V3.Dot(d, k.ez);
                    double qx = M.Clamp(lx, -k.hx, k.hx), qy = M.Clamp(ly, -k.hy, k.hy), qz = M.Clamp(lz, -k.hz, k.hz);
                    double ox = lx - qx, oy = ly - qy, oz = lz - qz, l = Math.Sqrt(ox * ox + oy * oy + oz * oz);
                    if (l > 1e-6) { n = k.ex * (ox / l) + k.ey * (oy / l) + k.ez * (oz / l); uz = l; }
                    else
                    {   // merkez kutunun icinde: en yakin yuzden cikar
                        double ax = k.hx - Math.Abs(lx), ay = k.hy - Math.Abs(ly), az = k.hz - Math.Abs(lz);
                        if (ay <= ax && ay <= az) { n = k.ey * Math.Sign(ly); uz = -ay; } else if (ax <= az) { n = k.ex * Math.Sign(lx); uz = -ax; } else { n = k.ez * Math.Sign(lz); uz = -az; }
                    }
                }
                double na2 = V3.Dot(n, A), Re2 = r * Math.Sqrt(Math.Max(0, 1 - na2 * na2)) + YG[w] * Math.Abs(na2);
                if (uz >= Re2) continue;
                double onceN = topN; bool ust = n.y > .75;
                Temas(w, n, Re2, Re2 - uz, C, A, Vc, 3, ust && !ana, sf, ref F, ref Tq, ref topFx, ref topN, ref enN);
                if (ust) { temasYer[w] = C - n * uz; yz = 3; ana = true; }
                double Nk = topN - onceN;
                if (k.dayanim > 0 && Nk > k.dayanim) Yik(k, C, Vc);
                if (!ust && Nk > 5000 * kut)
                {
                    if (V3.Dot(Vc, n) < -1.5) tekerVurus[w] = zamanS;
                    if (Nk > darbe) darbe = Nk;
                    if (saglamTeker) { if (Nk > 125000 * kut * sag_ && !tekerKopuk[w]) TekerKopar(w); }
                    else if (Nk > 42000 * kut * sag_ && lastikHava[w] > .5) { lastikHava[w] = 0; olaylar.Enqueue(new Olay { tur = OlayTur.LastikPatladi, id = w, yer = C, hiz = Vc }); }
                }
            }
            if (topN > 38000 * kut) tekerVurus[w] = zamanS;      // cok sert inis
            temas[w] = topN > 1; tekerYuzey[w] = yz; yukN[w] = topN;
            if (!ana) { bsx[w] *= .99; bsy[w] *= .99; }

            // teker donusu
            double Td = 0, Tb = 0;
            if (!tekerKopuk[w])
            {
                if (Tahrik(w))
                {
                    int o = w ^ 1; double pay = surus == 2 ? (w < 2 ? .4 : .6) : 1, mt = motorTork * pay;
                    if (surus == 2) { int q = (w + 2) % 4, q2 = q ^ 1; if (!Tahrik(q) && !Tahrik(q2)) mt = motorTork; }
                    double kilit = tekerKopuk[o] || aksKopuk[o] ? 0 : M.Clamp((omega[o] - omega[w]) * 180, -1, 1) * Math.Min(Math.Abs((omega[o] - omega[w]) * 180), 90 * kut + .30 * Math.Abs(mt));
                    Td = mt * .5 * tcK + kilit;
                    if (tekerKopuk[o] || aksKopuk[o]) Td = mt * .25 * tcK;
                }
                if (w >= 2) Tb += elTork;
                double f = frenTork * (w < 2 ? 1 : .55);
                if (destek && f > 0 && Math.Abs(hizIleri) > 2.5)
                {   // ABS
                    double s = (Math.Abs(hizIleri) - Math.Abs(omega[w]) * R[w]) / Math.Abs(hizIleri);
                    if (s > .12) f *= M.Clamp(1 - (s - .12) * 12, 0, 1);
                }
                Tb += f + tekFren[w] + egrilik[w] * 380 * kut;
            }
            Tb += topN * .0045 * (lastikHava[w] > .5 ? 1 : 9) + .3;
            double om = omega[w] + (Td - topFx * r) / IW[w] * DT;
            double db = Tb / IW[w] * DT, uygulanan;
            if (Math.Abs(om) <= db) { uygulanan = -om; om = 0; } else { uygulanan = -Math.Sign(om) * db; om += uygulanan; }
            omega[w] = M.Clamp(om, -420, 420); aci[w] += omega[w] * DT;
            if (saglamTeker && tekerKopuk[w]) { F = F - Vc * (40 * kut); omega[w] *= 1 - .9 * DT; }      // kopan teker biraz yuvarlanip oldugu yerde yatar
            // porya: kuvvet teker merkezine; moment eksen disi + fren tepkisi
            // (teker acisal hizi A yonunde pozitif = ileri donme; +x sag, ileri +z icin donme vektoru +A)
            double tpB = -uygulanan * IW[w] / DT;
            Tq = Tq - A * V3.Dot(Tq, A) + A * tpB;
            if (!tekerKopuk[w])
            {   // direksiyon/burc amortisoru: tekerin govdeye gore sapma ve kamber salinimini sondurur
                V3 dA = new V3(vx[h0] * a0 + vx[h1] * a1 + vx[h2] * a2 + vx[h3] * a3, vy[h0] * a0 + vy[h1] * a1 + vy[h2] * a2 + vy[h3] * a3, vz[h0] * a0 + vz[h1] * a1 + vz[h2] * a2 + vz[h3] * a3);
                double sp = V3.Dot(dA, ileri) + sapma;      // A = sag: saga donuste sapma > 0 iken dA.ileri = -sapma
                Tq = Tq + yukari * M.Clamp(sp * 150, -900, 900) * kut;
                if (zamanS - tekerVurus[w] > .35)
                {
                    bool rk = !bOk[rot[w]]; double pay = rk || egrilik[w] >= .05 ? .02 : .14;   // rot kirik ya da aks egik olsa da teker direksiyonu izler
                    double ac = Math.Atan2(-V3.Dot(A, ileri), V3.Dot(A, sag)), fk = (w < 2 ? dirA : 0) - ac;
                    double sr = 9000; if (w >= 2) { sr = 60000; pay = .003; }   // arka teker burclari esneyip kendi kendine direksiyon kirmasin (hizda savrulma yapiyordu)
                    if (Math.Abs(fk) > pay) { V3 dm = yukari * (M.Clamp((fk - Math.Sign(fk) * pay) * sr, -3500, 3500) * kut); Tq = Tq + dm; if (w >= 2) Moment(dif, -dm); }
                }
            }
            fx[h0] += F.x * c0; fy[h0] += F.y * c0; fz[h0] += F.z * c0; fx[h1] += F.x * c1; fy[h1] += F.y * c1; fz[h1] += F.z * c1;
            fx[h2] += F.x * c2; fy[h2] += F.y * c2; fz[h2] += F.z * c2; fx[h3] += F.x * c3; fy[h3] += F.y * c3; fz[h3] += F.z * c3;
            hk[0] = h0; hk[1] = h1; hk[2] = h2; hk[3] = h3; Moment(hk, Tq);
            if (Td != 0) Moment(w < 2 ? difOn : dif, A * -Td);
        }

        readonly int[] hk = new int[4], dif = new int[8], difOn = new int[8];

        void Temas(int w, V3 n, double Re, double gir, V3 C, V3 A, V3 Vc, int yuzey, bool ana, double sf, ref V3 F, ref V3 Tq, ref double topFx, ref double topN, ref double enN)
        {
            double vn = V3.Dot(Vc, n);
            double kt = 270000 * sf * kut, asir = gir - .075;                     // jant tabani
            double N = kt * gir - 1900 * kut * vn; if (asir > 0) N += 900000 * kut * asir;
            if (N <= 0) return; N = Math.Min(N, 160000 * kut);
            V3 tt = V3.Cross(A, n); double tl = tt.Len; if (tl < .05) { tt = V3.Cross(new V3(.3, .1, .9), n); tl = tt.Len; }
            tt = tt * (1 / tl); V3 ll = V3.Cross(n, tt);
            double vt = V3.Dot(Vc, tt), vs = vt - omega[w] * Re, vl = V3.Dot(Vc, ll);
            double mu = tut * MuYuzey[yuzey] * (w >= 2 ? 1.05 : 1) * M.Clamp(1.07 - .07 * N / (4200 * kut), .72, 1.1); if (sf < .9) mu *= .62;
            double fl, fs;
            if (ana)
            {
                // firca lastik modeli: temas yamasi teget esnemesi (gevseme boyu) -> doyan kuvvet egrisi
                double kx = 118 * N, ky = (w < 2 ? 80 : 108) * N, ay = Math.Abs(vt), sx = bsx[w], sy = bsy[w];
                sx += (vs - ay / .26 * sx) * DT; sy += (vl - ay / .28 * sy) * DT;
                double D = mu * N, qx = kx * sx / D, qy = ky * sy / D, q = Math.Sqrt(qx * qx + qy * qy);
                if (q > 7) { double s = 7 / q; sx *= s; sy *= s; qx *= s; qy *= s; q = 7; }
                bsx[w] = sx; bsy[w] = sy;
                double g = q < 1e-6 ? 1 : Math.Sin(SC * Math.Atan(SB * q)) / q;
                fs = -D * g * qx; fl = -D * g * qy;
                double sn = 2600 * kut * M.Clamp01(1.3 - q * .35);
                fs -= M.Clamp(sn * vs, -D * .25, D * .25); fl -= M.Clamp(sn * vl, -D * .25, D * .25);
                double top = Math.Sqrt(fs * fs + fl * fl); if (top > D) { fs *= D / top; fl *= D / top; }
                kayma[w] = kayma[w] * .98 + .02 * Math.Sqrt(vs * vs + vl * vl) * M.Clamp01((q - 1.6) * .8);
            }
            else
            {
                double hzz = Math.Sqrt(vs * vs + vl * vl) + .4, D = mu * .8 * N;
                fs = -D * vs / hzz; fl = -D * vl / hzz;
            }
            V3 f = n * N + tt * fs + ll * fl;
            F = F + f; Tq = Tq + V3.Cross(n * -Re, f);
            topFx += fs; topN += N; if (N > enN) enN = N;
        }

        /// <summary>Nokta kumesine net kuvvet olusturmadan moment uygular.</summary>
        void Moment(int[] g, V3 T)
        {
            double M0 = 0, cx = 0, cy = 0, cz = 0;
            for (int k = 0; k < g.Length; k++) { double q = m[g[k]]; M0 += q; cx += px[g[k]] * q; cy += py[g[k]] * q; cz += pz[g[k]] * q; }
            cx /= M0; cy /= M0; cz /= M0;
            double xx = 0, yy = 0, zz = 0, xy = 0, xz = 0, yz = 0;
            for (int k = 0; k < g.Length; k++)
            {
                int i = g[k]; double x = px[i] - cx, y = py[i] - cy, z = pz[i] - cz, q = m[i];
                xx += q * (y * y + z * z); yy += q * (x * x + z * z); zz += q * (x * x + y * y); xy -= q * x * y; xz -= q * x * z; yz -= q * y * z;
            }
            double A = yy * zz - yz * yz, B = xz * yz - xy * zz, Cc = xy * yz - xz * yy, det = xx * A + xy * B + xz * Cc;
            if (Math.Abs(det) < 1e-9) return; det = 1 / det;
            double D = xx * zz - xz * xz, E = xy * xz - xx * yz, FF = xx * yy - xy * xy;
            double ax = (A * T.x + B * T.y + Cc * T.z) * det, ay = (B * T.x + D * T.y + E * T.z) * det, az = (Cc * T.x + E * T.y + FF * T.z) * det;
            for (int k = 0; k < g.Length; k++)
            {
                int i = g[k]; double x = px[i] - cx, y = py[i] - cy, z = pz[i] - cz, q = m[i];
                fx[i] += q * (ay * z - az * y); fy[i] += q * (az * x - ax * z); fz[i] += q * (ax * y - ay * x);
            }
        }

        // ------------------------------------------------------------ govde carpismasi
        void Govde()
        {
            for (int s = 0; s < ns; s++)
            {
                if (sKapali[s]) continue; int p = sPart[s]; if (sState[s] > 0 && sState[s] < 7 && durum[sState[s]] == 2) continue;   // kirik camin carpismasi yok
                int o = s * 8; double x = 0, y = 0, z = 0;
                y = py[sIdx[o]] * sW[o] + py[sIdx[o + 1]] * sW[o + 1] + py[sIdx[o + 2]] * sW[o + 2] + py[sIdx[o + 3]] * sW[o + 3] + py[sIdx[o + 4]] * sW[o + 4] + py[sIdx[o + 5]] * sW[o + 5] + py[sIdx[o + 6]] * sW[o + 6] + py[sIdx[o + 7]] * sW[o + 7];
                List<Cisim> ad = aday[p];
                bool yakin = y < zeminUst;
                if (!yakin && ad.Count == 0) continue;
                for (int k = o; k < o + 8; k++) { double q = sW[k]; int i = sIdx[k]; x += px[i] * q; z += pz[i] * q; }
                if (yakin)
                {
                    double h; V3 n; int yz; zemin.Zemin(x, z, out h, out n, out yz);
                    double g = (h - y) * n.y;
                    if (g > 0) Tepki(s, o, n, g, yz == 0 || yz == 3 ? .55 : .7, null, x, y, z);
                }
                if (sPay[s] != 0 && !kopuk[sPay[s] > 0 ? 2 : 3]) { x += ileri.x * sPay[s]; z += ileri.z * sPay[s]; }      // tamponun arkasindaki sac engele tampon kalinligi kadar once dayanir
                for (int c = 0; c < ad.Count; c++)
                {
                    Cisim k = ad[c]; if (k.yikildi) continue;
                    double dx = x - k.c.x, dy = y - k.c.y, dz = z - k.c.z;
                    if (k.silindir)
                    {
                        if (dy < 0 || dy > k.boy) continue; double l2 = dx * dx + dz * dz; if (l2 >= k.r * k.r) continue;
                        double l = Math.Sqrt(l2) + 1e-9; Tepki(s, o, new V3(dx / l, 0, dz / l), k.r - l, k.surt, k, x, y, z); continue;
                    }
                    double ly = dx * k.ey.x + dy * k.ey.y + dz * k.ey.z, gy = k.hy - Math.Abs(ly); if (gy <= 0) continue;
                    double lx = dx * k.ex.x + dy * k.ex.y + dz * k.ex.z, gx = k.hx - Math.Abs(lx); if (gx <= 0) continue;
                    double lz = dx * k.ez.x + dy * k.ez.y + dz * k.ez.z, gz = k.hz - Math.Abs(lz); if (gz <= 0) continue;
                    if (gy <= gx && gy <= gz) Tepki(s, o, ly > 0 ? k.ey : -k.ey, gy, k.surt, k, x, y, z);
                    else if (gx <= gz) Tepki(s, o, lx > 0 ? k.ex : -k.ex, gx, k.surt, k, x, y, z);
                    else Tepki(s, o, lz > 0 ? k.ez : -k.ez, gz, k.surt, k, x, y, z);
                }
            }
        }

        public double zeminUst = 1.2;   // cekirdek: aracin altindaki en yuksek zemin + pay (Denetle gunceller)

        void Tepki(int s, int o, V3 n, double g, double mu, Cisim k, double x, double y, double z)
        {
            double ux = 0, uy = 0, uz = 0;
            for (int q = o; q < o + 8; q++) { double w = sW[q]; int i = sIdx[q]; ux += vx[i] * w; uy += vy[i] * w; uz += vz[i] * w; }
            double vn = ux * n.x + uy * n.y + uz * n.z, me = sEm[s];
            double N = me * (.055 * Math.Min(g, .12) / (DT * DT) - .32 * vn / DT);
            if (N <= 0) return; N = Math.Min(N, 90000 * kut);
            double tx = ux - n.x * vn, ty = uy - n.y * vn, tz = uz - n.z * vn, vt = Math.Sqrt(tx * tx + ty * ty + tz * tz);
            double ft = Math.Min(mu * N, .3 * me * vt / DT); double fk = vt > 1e-6 ? ft / vt : 0;
            double X = n.x * N - tx * fk, Y = n.y * N - ty * fk, Z = n.z * N - tz * fk;
            for (int q = o; q < o + 8; q++) { double w = sW[q]; int i = sIdx[q]; fx[i] += X * w; fy[i] += Y * w; fz[i] += Z * w; }
            if (vn < -1.6 && N > 400 * kut) { vurusT[sPart[s]] = zamanS; if (vn < -3 && N > 3000 * kut) tekerVurus[(z - merkez.z) * ileri.z + (x - merkez.x) * ileri.x > 0 ? ((x - merkez.x) * sag.x + (z - merkez.z) * sag.z > 0 ? 1 : 0) : ((x - merkez.x) * sag.x + (z - merkez.z) * sag.z > 0 ? 3 : 2)] = zamanS; }   // yere surtme darbe sayilmaz
            if (vt > 1.5 && N > 150 * kut)
            {   // surten yerin boyasi soyulur
                double c = ft * vt * DT / (2600 * kut); for (int q = o; q < o + 8; q++) { double w = Math.Abs(sW[q]); if (w > .1) { int i = sIdx[q]; double z0 = cizik[i] + c * w; cizik[i] = z0 > 1 ? 1 : z0; } }
                if (k != null && k.dayanim <= 0 && N * vt > izGuc && vt > 2.5 && N > 500 * kut) { izGuc = N * vt; izSon = new BoyaIz { yer = new V3(x, y, z) + n * g, n = n, yon = new V3(tx / vt, ty / vt, tz / vt), boy = vt }; }
            }
            if (vt > 2 && ft * vt > surtunme) { surtunme = ft * vt; surtunmeYer = new V3(x, y, z); }
            if (vn < -.8 && N > darbe) { darbe = N; darbeYer = new V3(x, y, z); darbeId = sPart[s]; }
            int st = sState[s]; if (st > 0) durumDarbe[st] += N * DT / (kut * sag_);
            if (k != null && k.dayanim > 0) { k_topla += N; k_son = k; if (N > k.dayanim * .35 || k_topla > k.dayanim) { k_topla = 0; Yik(k, new V3(x, y, z), new V3(ux, uy, uz)); } }
        }
        double k_topla; Cisim k_son; V3 darbeYer; int darbeId;

        void Yik(Cisim k, V3 yer, V3 v) { k.yikildi = true; olaylar.Enqueue(new Olay { tur = OlayTur.DirekKirildi, id = cisimler.hepsi.IndexOf(k), yer = yer, hiz = v }); }

        // ------------------------------------------------------------ jole onleme
        readonly double[] tekerVurus = { -9, -9, -9, -9 }, vurusT = new double[13], akmaK = { 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1 }; int[][] parcaN; int sonumS = 1; double zamanS;

        /// <summary>
        /// Her parcanin rijit hareketini bulur ve noktalarin bundan sapan (sallanma) hizini sondurur. Cizgisel ve acisal
        /// momentum degismez. Carpma surerken kapali/zayiftir: ezilme fizigine dokunmaz, yalnizca sonrasindaki titremeyi alir.
        /// </summary>
        void Sondur(double dt)
        {
            zamanS += dt;
            if (parcaN == null) { parcaN = new int[14][]; for (int p = 0; p < 14; p++) { List<int> l = new List<int>(); int pp = p == 13 ? 0 : p; if (p < 13 || bolundu) for (int i = 0; i < nn; i++) if (part[i] == pp && (pp > 0 || !bolundu || (taraf[i] < 0) == (p == 13))) l.Add(i); parcaN[p] = l.ToArray(); } }
            for (int pq = 0; pq < 14; pq++)
            {
                int p = pq == 13 ? 0 : pq; if (!varParca[p] || parcaN[pq].Length < 4) continue; double gecen = zamanS - vurusT[p]; double g0 = zamanS - vurusT[0];
                akmaK[p] = p == 0 || kopuk[p] || gecen < .25 ? 1 : 2.6;          // darbe almayan panel sarsintidan bukulmez
                double hiz_ = p == 0 ? 45 * M.Clamp01((gecen - .10) * 6) : 12 + 95 * M.Clamp01((Math.Min(gecen, g0 + .05) - .06) * 8);
                if (hiz_ <= 0) continue; double k = 1 - Math.Exp(-hiz_ * dt); int[] n = parcaN[pq];
                double M0 = 0, cx = 0, cy = 0, cz = 0, ux = 0, uy = 0, uz = 0;
                for (int q = 0; q < n.Length; q++) { int i = n[q]; double w = m[i]; M0 += w; cx += w * px[i]; cy += w * py[i]; cz += w * pz[i]; ux += w * vx[i]; uy += w * vy[i]; uz += w * vz[i]; }
                M0 = 1 / M0; cx *= M0; cy *= M0; cz *= M0; ux *= M0; uy *= M0; uz *= M0;
                double xx = 0, yy = 0, zz = 0, xy = 0, xz = 0, yz = 0, Lx = 0, Ly = 0, Lz = 0;
                for (int q = 0; q < n.Length; q++)
                {
                    int i = n[q]; double w = m[i], x = px[i] - cx, y = py[i] - cy, z = pz[i] - cz, a = vx[i] - ux, b = vy[i] - uy, c = vz[i] - uz;
                    xx += w * (y * y + z * z); yy += w * (x * x + z * z); zz += w * (x * x + y * y); xy -= w * x * y; xz -= w * x * z; yz -= w * y * z;
                    Lx += w * (y * c - z * b); Ly += w * (z * a - x * c); Lz += w * (x * b - y * a);
                }
                double A = yy * zz - yz * yz, B = xz * yz - xy * zz, C = xy * yz - xz * yy, det = xx * A + xy * B + xz * C; if (Math.Abs(det) < 1e-12) continue; det = 1 / det;
                double D = xx * zz - xz * xz, E = xy * xz - xx * yz, F = xx * yy - xy * xy;
                double ox = (A * Lx + B * Ly + C * Lz) * det, oy = (B * Lx + D * Ly + E * Lz) * det, oz = (C * Lx + E * Ly + F * Lz) * det;
                for (int q = 0; q < n.Length; q++)
                {
                    int i = n[q]; double x = px[i] - cx, y = py[i] - cy, z = pz[i] - cz;
                    vx[i] += (ux + oy * z - oz * y - vx[i]) * k; vy[i] += (uy + oz * x - ox * z - vy[i]) * k; vz[i] += (uz + ox * y - oy * x - vz[i]) * k;
                }
            }
        }

        // ------------------------------------------------------------ acik / kopuk paneller: hava kuvveti + govdeye carpma
        bool acikVar;
        void AcikPanel()
        {
            for (int i = nFrame; i < nn; i++)
            {
                int p = part[i]; if (p >= 13 || !(kopuk[p] || kilitAcik[p])) continue;
                double v = Math.Sqrt(vx[i] * vx[i] + vy[i] * vy[i] + vz[i] * vz[i]);
                double al = Math.Min(.022 * v, m[i] * 900);
                double nxx = pN[p].x, nyy = pN[p].y, nzz = pN[p].z, vn = vx[i] * nxx + vy[i] * nyy + vz[i] * nzz, f = al * 2.6 * vn;
                fx[i] -= vx[i] * al * .35 + nxx * f; fy[i] -= vy[i] * al * .35 + nyy * f; fz[i] -= vz[i] * al * .35 + nzz * f;
                if (p == 1 && !kopuk[1]) { double kal = .0075 * v * v; fx[i] += nxx * kal; fy[i] += nyy * kal; fz[i] += nzz * kal; }   // kaput altina giren hava
                if (!kopuk[p] || t - kopmaT[p] < .12) continue;
                // kopan parca aracin icinden gecemesin: govde ekseninde uc kutu
                double dx = px[i] - merkez.x, dy = py[i] - merkez.y, dz = pz[i] - merkez.z;
                double lx = dx * sag.x + dy * sag.y + dz * sag.z; if (lx > kY2.x || lx < -kY2.x) continue;
                double lz = dx * ileri.x + dy * ileri.y + dz * ileri.z; if (lz > kY0.z || lz < kY1.z) continue;
                double ly = dx * yukari.x + dy * yukari.y + dz * yukari.z; double ust = lz > kY2.z ? kY0.y : (lz < kX.z ? kY1.y : kY2.y); if (ly > ust || ly < kX.y) continue;
                double gu = ust - ly, gs = kY2.x - Math.Abs(lx); double gd = ly - kX.y; V3 n = gd < .30 && gd < gs ? -yukari : gu < gs ? yukari : sag * Math.Sign(lx); double gg = Math.Min(Math.Min(gd < .30 ? gd : gu, gs), .1);   // altta kalan parca yukari firlamasin, ustunden gecilsin
                double rvn = (vx[i] - hiz.x) * n.x + (vy[i] - hiz.y) * n.y + (vz[i] - hiz.z) * n.z;
                double N = m[i] * (.004 * gg / (DT * DT) - .05 * rvn / DT); if (N <= 0) continue;
                fx[i] += n.x * N; fy[i] += n.y * N; fz[i] += n.z * N; double pay = -N / 8;
                for (int k = 12; k < 20; k++) { int j = rf[k]; fx[j] += n.x * pay; fy[j] += n.y * pay; fz[j] += n.z * pay; }
            }
        }
        readonly V3[] pN = new V3[13]; int[][] pU;

        void PanelNormal()
        {
            if (pU == null)
            {
                pU = new int[13][];
                for (int p = 1; p < 13; p++)
                {   if (!varParca[p]) continue; // birbirinden uzak uc nokta
                    int a = -1, b = -1, c = -1; double e = -1;
                    for (int i = nFrame; i < nn; i++) if (part[i] == p) { if (a < 0) a = i; }
                    for (int i = nFrame; i < nn; i++) if (part[i] == p) { double d = (P0(i) - P0(a)).Len; if (d > e) { e = d; b = i; } }
                    e = -1; for (int i = nFrame; i < nn; i++) if (part[i] == p) { double d = V3.Cross(P0(i) - P0(a), P0(b) - P0(a)).Len; if (d > e) { e = d; c = i; } }
                    V3 n = V3.Cross(P0(b) - P0(a), P0(c) - P0(a)); V3 dis = P0(a) + P0(b) + P0(c) - new V3(0, 1.8, 0); if (p == 1 || p == 4) dis = new V3(0, 1, 0);
                    pU[p] = V3.Dot(n, dis) > 0 ? new[] { a, b, c } : new[] { a, c, b };
                }
            }
            for (int p = 1; p < 13; p++) if (varParca[p]) pN[p] = V3.Cross(Pn(pU[p][1]) - Pn(pU[p][0]), Pn(pU[p][2]) - Pn(pU[p][0])).Norm;
        }

        // ------------------------------------------------------------ kare basina bir kez: olaylar, mekanik hasar
        double Gerinim(int a, int b) { double l0 = (P0(rf[a]) - P0(rf[b])).Len; return Math.Abs((Pn(rf[a]) - Pn(rf[b])).Len / l0 - 1); }

        static readonly int[][] CamCift = {
            null,
            new[] { 16, 13, 17, 12, 16, 17, 12, 13, 16, 12, 17, 13 },
            new[] { 14, 19, 15, 18, 14, 15, 18, 19, 14, 18, 15, 19 },
            new[] { 16, 20, 12, 22, 20, 22 }, new[] { 17, 21, 13, 23, 21, 23 },
            new[] { 22, 14, 20, 18, 14, 18 }, new[] { 23, 15, 21, 19, 15, 19 } };

        void Denetle(double dt)
        {
            k_topla = 0;
            double en = -1e9; for (int k = 0; k < 5; k++) { double h; V3 n; int yz; zemin.Zemin(merkez.x + (k == 1 ? 6 : k == 2 ? -6 : 0), merkez.z + (k == 3 ? 6 : k == 4 ? -6 : 0), out h, out n, out yz); en = Math.Max(en, h); }
            zeminUst = en + 1.2; if (bolundu) zeminUst = 1e9; for (int p = 1; p < 13; p++) if (kopuk[p]) zeminUst = 1e9;
            if (darbe > 9000 && (darbe > darbeSon * 1.3 || t - darbeZ > .12)) { olaylar.Enqueue(new Olay { tur = OlayTur.Carpma, id = darbeId, yer = darbeYer, hiz = hiz, guc = darbe }); darbeZ = t; }
            darbeSon = darbe;
            // camlar: once catlar, sonra delinir, sonra parca parca dokulur. On cam yapistirmalidir, cogu yerinde kalir
            for (int c = 1; c <= 6; c++)
            {
                if (durum[c] == 2 || !varDurum[c]) continue; double g = 0; int[] q = CamCift[c]; for (int k = 0; k < q.Length; k += 2) g = Math.Max(g, Gerinim(q[k], q[k + 1]));
                double vur = durumDarbe[c]; int kapi = c - 3 + 5;
                if (c == 1)
                {
                    if (durum[1] == 0 && (g > .016 || vur > 6 || bolundu)) { durum[1] = 1; Yay(OlayTur.CamCatladi, 1); }
                    if (durum[1] == 1) { double h = Math.Max((g - .045) / .14, vur / 700); if (bolundu) h = 1; if (h > camHedef[1]) camHedef[1] = Math.Min(1, h); if (darbe > 30000 * kut && camHedef[1] > .05) camHedef[1] = Math.Min(1, camHedef[1] + dt * 1.2); }
                }
                else if (durum[c] == 0 && (bolundu || g > (c == 2 ? .055 : .05) || vur > 25 || c > 2 && (kopuk[kapi] || PartHasar(kapi) > .035))) { durum[c] = 1; camHedef[c] = 1; Yay(OlayTur.CamKirildi, c); }
                if (camHedef[c] > camDok[c])
                {
                    double o = camDok[c]; camDok[c] = Math.Min(camHedef[c], o + dt * (c == 1 ? .9 : o < .12 ? .35 : 2.2)); if ((int)(o * 6) != (int)(camDok[c] * 6)) Yay(OlayTur.CamDokuldu, c);
                    if (camDok[c] > .985) durum[c] = 2;
                }
            }
            for (int f = 7; f <= 10; f++)
            {
                if (durum[f] == 2 || !varDurum[f]) continue; int s = (f - 7) % 2;
                int a = f < 9 ? 24 + s : 26 + s, b = f < 9 ? 0 + s : 2 + s;
                double g = Gerinim(a, b); if (g > .045 || durumDarbe[f] > 30) { durum[f] = 2; Yay(OlayTur.FarKirildi, f); }
            }
            for (int f = 11; f <= 12; f++) if (varDurum[f] && durum[f] == 0 && (durumDarbe[f] > 1.5 || kopuk[f - 2])) { durum[f] = 2; }
            for (int f = 0; f < 13; f++) durumDarbe[f] *= Math.Exp(-dt * 4);
            // paneller
            acikVar = false;
            for (int p = 1; p < 13; p++)
            {
                bool birak = varParca[p] && !kopuk[p] && mentN[p] <= mentT[p] * .3 && kilitN[p] <= kilitT[p] * .3;
                if (birak && !sarkan[p] && (p == 2 || p == 3 || p >= 9) && rnd.NextDouble() < (bolundu ? .3 : .8)) { if (Sarkit(p)) birak = false; }
                else if (birak && sarkan[p])
                {   // tek yerden asili: suruklendikce yorulur
                    double v = hiz.Len; sarkOmr[p] -= dt * (.12 + v / 14); if (sarkOmr[p] > 0) birak = false; else sarkYay[p] = -1;
                }
                if (birak)
                {
                    sarkan[p] = false;
                    kopuk[p] = true; kopmaT[p] = t;
                    for (int i = 0; i < nb; i++) { int g = bg[i]; if (g == 100 + p || g == 200 + p || g == 300 + p) bOk[i] = false; }
                    int u = pU[p][0]; olaylar.Enqueue(new Olay { tur = OlayTur.ParcaKoptu, id = p, yer = Pn(u), hiz = Vn(u) });
                    if (p == 5 || p == 6) { }
                }
                if (kopuk[p] || (kilitAcik[p] && mentT[p] > 0)) acikVar = true;
            }
            PanelNormal(); EzListe(); if (!bolundu) BolunmeBak();
            // tekerler: kol sayisi, egrilik
            for (int w = 0; w < 4; w++)
            {
                int say = 0, kol = 0;
                for (int i = 0; i < nb; i++) if (bg[i] == 20 + w && bt[i] != 1 && bt[i] != 2 && !(IsHub(w, ba[i]) && IsHub(w, bb[i]))) { kol++; if (bOk[i]) say++; }
                if (!tekerKopuk[w] && say <= 1) TekerKopar(w);
                V3 r = tekerC[w] - merkez; V3 l = new V3(V3.Dot(r, sag), V3.Dot(r, yukari), V3.Dot(r, ileri));
                if (!tekerKopuk[w] && !bolundu && (l - tekerYer[w]).Len > .75) TekerKopar(w);
                // teker camurluga/sasiye girdiyse surtup frenler
                double kay = Math.Abs(l.z - tekerYer[w].z) + Math.Max(0, Math.Abs(tekerYer[w].x) - .104 - Math.Abs(l.x));
                egrilik[w] = tekerKopuk[w] || saglamTeker || bolundu ? 0 : M.Clamp01((kay - .06) * 5);
            }
            MotorDenetle(dt);
        }
        void TekerKopar(int w)
        {
            tekerKopuk[w] = true; for (int i = 0; i < nb; i++) if (bg[i] == 20 + w && !(IsHub(w, ba[i]) && IsHub(w, bb[i]))) bOk[i] = false;
            olaylar.Enqueue(new Olay { tur = OlayTur.TekerKoptu, id = w, yer = tekerC[w], hiz = Vn(hub[w, 0]) });
        }

        /// <summary>Baglari kopan paneli tek bir bagla asili birakir. Saglam bag kalmadiysa en ucta olani yeniden kullanir.</summary>
        bool Sarkit(int p)
        {
            int sec = -1; double en = -1;
            for (int i = 0; i < nb; i++)
            {
                int g = bg[i]; if (g != 100 + p && g != 200 + p) continue; double L = (Pn(ba[i]) - Pn(bb[i])).Len; if (L > bL0[i] + .22) continue;
                double puan = (bOk[i] ? 10 : 0) + Math.Abs(X0[ba[i]]) - (L - bL0[i]) * 4; if (puan > en) { en = puan; sec = i; }
            }
            if (sec < 0) return false;
            for (int i = 0; i < nb; i++) { int g = bg[i]; if ((g == 100 + p || g == 200 + p) && i != sec) bOk[i] = false; }
            bOk[sec] = true; bRest[sec] = Math.Max(.04, (Pn(ba[sec]) - Pn(bb[sec])).Len); bY[sec] = 1e12; sarkYay[p] = sec; sarkan[p] = true; sarkOmr[p] = 3 + rnd.NextDouble() * 9; mentN[p] = 0; kilitN[p] = 0; kilitAcik[p] = true;
            olaylar.Enqueue(new Olay { tur = OlayTur.Sarkti, id = p, yer = Pn(ba[sec]), hiz = Vn(ba[sec]) }); return true;
        }

        int[] sasiYay;
        /// <summary>
        /// Ince direkler carpisma noktalarinin arasindan gecmesin: sasi yaylarini dogru parcasi sayip direge degdirir.
        /// Boylece govde diregin cevresinde bukulur.
        /// </summary>
        void DirekYay()
        {
            List<Cisim> ad = aday[0]; for (int c = 0; c < ad.Count; c++)
            {
                Cisim k = ad[c]; if (!k.silindir || k.yikildi) continue; double kx = k.c.x, kz = k.c.z, uz = Boy * .5 + 1; double ox = kx - merkez.x, oz = kz - merkez.z; if (!bolundu && ox * ox + oz * oz > uz * uz) continue;
                if (sasiYay == null) { List<int> l = new List<int>(); for (int i = 0; i < nb; i++) if (bg[i] == 0 && bt[i] == 0 && ba[i] < nFrame && bb[i] < nFrame && Array.IndexOf(eng, ba[i]) < 0 && Array.IndexOf(eng, bb[i]) < 0) l.Add(i); sasiYay = l.ToArray(); }
                double R0 = k.r + .03, tn = 0;
                for (int q = 0; q < sasiYay.Length; q++)
                {
                    int i = sasiYay[q]; if (!bOk[i]) continue; int a = ba[i], b = bb[i]; double ax = px[a] - kx, az = pz[a] - kz, bx = px[b] - kx, bz = pz[b] - kz; if (ax > R0 && bx > R0 || ax < -R0 && bx < -R0 || az > R0 && bz > R0 || az < -R0 && bz < -R0) continue;
                    double dx = bx - ax, dz = bz - az, l2 = dx * dx + dz * dz, u = l2 > 1e-6 ? -(ax * dx + az * dz) / l2 : .5; if (u < 0) u = 0; else if (u > 1) u = 1; double nx = ax + dx * u, nz = az + dz * u, d = Math.Sqrt(nx * nx + nz * nz); if (d >= R0 || d < 1e-4) continue;
                    double y = py[a] + (py[b] - py[a]) * u - k.c.y; if (y < 0 || y > k.boy) continue; nx /= d; nz /= d; double w = 1 - u, vx_ = vx[a] * w + vx[b] * u, vz_ = vz[a] * w + vz[b] * u, vn = vx_ * nx + vz_ * nz, me = 1 / (w * w * im[a] + u * u * im[b]);
                    double N = me * (.03 * Math.Min(R0 - d, .15) / (DT * DT) - .16 * vn / DT); if (N <= 0) continue; if (N > 60000 * kut) N = 60000 * kut; tn += N;
                    fx[a] += nx * N * w; fz[a] += nz * N * w; fx[b] += nx * N * u; fz[b] += nz * N * u; if (vn < -1.6) { vurusT[0] = zamanS; if (N > darbe) { darbe = N; darbeYer = new V3(kx + nx * d, y + k.c.y, kz + nz * d); darbeId = 0; } }
                }
                if (k.dayanim > 0 && tn > 0) { k_topla += tn; if (tn > k.dayanim * .35 || k_topla > k.dayanim) { k_topla = 0; Yik(k, darbeYer, hiz); } }
            }
        }

        // ------------------------------------------------------------ yoldaki parcanin ustunden gecme
        void EzListe()
        {
            ezP.Clear(); ezW.Clear(); ezK.Clear();
            for (int q = -1; q < komsu.Length; q++) { Arac k = q < 0 ? this : komsu[q]; if (k.acikVar) for (int p = 1; p < 13; p++)
            {
                if (!k.kopuk[p] || k.t - k.kopmaT[p] < .25 || k.pU == null || k.pU[p] == null) continue; V3 c = (k.Pn(k.pU[p][0]) + k.Pn(k.pU[p][1]) + k.Pn(k.pU[p][2])) * (1 / 3.0);
                for (int w = 0; w < 4; w++) if (!tekerKopuk[w] && (tekerC[w] - c).Len < 2.4 + Math.Abs(hizIleri) * .04) { ezP.Add(p); ezW.Add(w); ezK.Add(k); }
            } }
        }
        readonly double[] ezH = new double[4];               // tekerin altindaki parcanin yuksekligi: teker onu yolun cikintisi gibi tirmanir
        void ParcaEz()
        {
            for (int w = 0; w < 4; w++) ezH[w] = 0;
            for (int q = 0; q < ezP.Count; q++)
            {
                int w = ezW[q]; V3 C = tekerC[w], A = tekerEks[w]; double r = R[w], gen = YG[w] + .13; Arac K = ezK[q]; int[] l = K.parcaN != null ? K.parcaN[ezP[q]] : null; if (l == null) continue; double[] px = K.px, py = K.py, pz = K.pz, vx = K.vx, vy = K.vy, vz = K.vz;
                double gh; V3 gn; int gy; zemin.Zemin(C.x, C.z, out gh, out gn, out gy); double ux = A.z, uz = -A.x, ul = Math.Sqrt(ux * ux + uz * uz); if (ul < .3) continue; ux /= ul; uz /= ul; double H = 0; int say = 0;
                for (int tur = 0; tur < 2; tur++)
                {
                    if (tur == 1 && say == 0) break; double bas = tur == 1 ? Math.Min(yukN[w] + 500 * kut, 9000 * kut) / Math.Max(3, say) : 0;
                    for (int k = 0; k < l.Length; k++)
                    {
                        int i = l[k]; double dx = px[i] - C.x, dz = pz[i] - C.z; if (dx > r || dx < -r || dz > r || dz < -r) continue; double sn = dx * ux + dz * uz, en = -dx * uz + dz * ux; if (en > gen || en < -gen || sn > .8 * r || sn < -.8 * r) continue;
                        double h = py[i] - gh - (r - Math.Sqrt(r * r - sn * sn)); if (h < .012 || py[i] > C.y) continue;
                        if (tur == 0) { say++; if (h > H) H = h; }
                        else if (K == this) { fy[i] -= bas + m[i] * .02 * Math.Max(0, vy[i]) / DT; double c = m[i] * .01 / DT; fx[i] -= vx[i] * c; fz[i] -= vz[i] * c; }      // ezilir, savrulmaz
                    }
                }
                if (say > 0) ezH[w] = Math.Max(ezH[w], M.Clamp(H, .03, .15));
            }
        }

        // ------------------------------------------------------------ ikiye bolunme
        public double ortaEzik;                             // taban tunelinin yana kaymasi (m)
        void BolunmeBak()
        {
            double en = 0; int e = -1; for (int k = 0; k < ortaN.Length; k++) { int i = ortaN[k]; double d = Math.Abs(V3.Dot(Pn(i) - merkez, sag) - X0[i]); if (d > en) { en = d; e = i; } }
            ortaEzik = Math.Max(ortaEzik * .98, en); if (en > BOLME * sag_ && e >= 0) Bol(Z0[e]);
        }
        public static double BOLME = .36;

        void Bol(double z)
        {
            z = M.Clamp(z + .02, esle.Yer(0, .2, -.55).z, esle.Yer(0, .2, .30).z); bolundu = true; bolZ = z - .02; motorOldu = true; destek = false;
            double[] pz0 = new double[13]; int[] ps = new int[13]; for (int i = nFrame; i < nn; i++) if (part[i] < 13) { pz0[part[i]] += Z0[i]; ps[part[i]]++; }
            for (int i = 0; i < nn; i++) { int p = part[i]; bool on = p == 0 ? Array.IndexOf(eng, i) >= 0 || Z0[i] > z : p >= 17 ? p < 19 : pz0[p] / ps[p] > z; taraf[i] = (sbyte)(on ? 1 : -1); }
            for (int i = 0; i < nb; i++) if (bOk[i] && taraf[ba[i]] != taraf[bb[i]]) { if (bg[i] >= 100 && bg[i] < 300) { sarkOmr[bg[i] % 100] = 0; Kop(i); } bOk[i] = false; }
            for (int i = 0; i < ns; i++) { double a = 0, b = 0; for (int k = i * 8; k < i * 8 + 8; k++) if (taraf[sIdx[k]] > 0) a += Math.Abs(sW[k]); else b += Math.Abs(sW[k]); sKapali[i] = Math.Min(a, b) > .02; }
            kom_ = kom; komX_ = komX; komInv_ = komInv; komE_ = komE; KomsuKur(); parcaN = null;
            // surucu tarafi (on yari) kameranin ve gostergelerin izledigi govdedir
            eks[0] = rf[8]; eks[1] = rf[9]; eks[2] = rf[0]; eks[3] = rf[1];
            Eksen(); olaylar.Enqueue(new Olay { tur = OlayTur.Bolundu, yer = merkez, hiz = hiz });
        }

        double darbeZ = -1;
        bool IsHub(int w, int i) { return hub[w, 0] == i || hub[w, 1] == i || hub[w, 2] == i || hub[w, 3] == i; }
        double PartHasar(int p) { double s = 0; int c = 0; for (int i = nFrame; i < nn; i++) if (part[i] == p) { s += hasar[i]; c++; } return c > 0 ? s / c : 0; }
        void Yay(OlayTur tr, int c)
        {
            V3 s = new V3(); V3 v = new V3(); int say = 0;
            for (int i = 0; i < ns; i++) if (sState[i] == c) { s = s + new V3(sPos[i * 3], sPos[i * 3 + 1], sPos[i * 3 + 2]); say++; }
            if (say > 0) s = s * (1.0 / say); v = hiz;
            olaylar.Enqueue(new Olay { tur = tr, id = c, yer = merkez + sag * s.x + yukari * s.y + ileri * s.z, hiz = v });
        }

        /// <summary>En cok bukulen rot kolunun kalici boy degisimi (m); kopuksa 9.</summary>
        public double RotHasar() { double e = 0; for (int w = 0; w < 4; w++) e = Math.Max(e, bOk[rot[w]] ? Math.Abs(bRest[rot[w]] - rotBoy0[w]) : 9); return e; }
        public string YayDokum(int g)
        {
            string s = "";
            for (int i = 0; i < nb; i++) if (bg[i] == g) s += string.Format("tip{0} {1}-{2} L0 {3:0.000} L {4:0.000} dinlenme {5:0.000} k {6:0} F {7:0}\n", bt[i], ba[i], bb[i], bL0[i], (Pn(ba[i]) - Pn(bb[i])).Len, bRest[i], bk[i], bk[i] * ((Pn(ba[i]) - Pn(bb[i])).Len - bRest[i]));
            return s;
        }

        /// <summary>Toplam hasar yuzdesi (gosterge icin).</summary>
        public double HasarYuzde()
        {
            double s = 0; for (int i = 0; i < nFrame; i++) s += Math.Min(hasar[i], .35);
            double y = s / (nFrame * .16) * 60; for (int p = 1; p < 13; p++) if (kopuk[p]) y += p >= 9 ? 1.5 : 5; for (int w = 0; w < 4; w++) if (tekerKopuk[w]) y += 8; for (int c = 1; c < 11; c++) y += durum[c] * .8; if (motorOldu) y += 15; if (bolundu) y += 40;
            return M.Clamp(y, 0, 100);
        }

        // ------------------------------------------------------------ gorsel iskelet: her nokta icin yerel donusum
        int[] kom; double[] komX, komInv, komE, komE_; const int KS = 8;
        public int CerceveSayisi { get { return nn + 8 + ek.Length; } }

        void KomsuKur()
        {
            kom = new int[nn * KS]; komX = new double[nn * KS * 3]; komInv = new double[nn * 9]; komE = new double[nn];
            for (int i = 0; i < nn; i++)
            {
                List<KeyValuePair<double, int>> l = new List<KeyValuePair<double, int>>();
                for (int j = 0; j < nn; j++) if (j != i && part[j] == part[i] && taraf[j] == taraf[i]) l.Add(new KeyValuePair<double, int>((P0(i) - P0(j)).Len, j));
                l.Sort((a, b) => a.Key.CompareTo(b.Key));
                double a00 = 0, a01 = 0, a02 = 0, a11 = 0, a12 = 0, a22 = 0;
                for (int k = 0; k < KS; k++)
                {
                    int j = k < l.Count ? l[k].Value : i; kom[i * KS + k] = j; V3 d = P0(j) - P0(i); double w = k < l.Count ? 1 / (d.Len * d.Len + .02) : 0;
                    a00 += w * d.x * d.x; a01 += w * d.x * d.y; a02 += w * d.x * d.z; a11 += w * d.y * d.y; a12 += w * d.y * d.z; a22 += w * d.z * d.z;
                    komX[(i * KS + k) * 3] = d.x * w; komX[(i * KS + k) * 3 + 1] = d.y * w; komX[(i * KS + k) * 3 + 2] = d.z * w;
                }
                double e = (a00 + a11 + a22) * (part[i] == 9 || part[i] == 10 ? .25 : part[i] > 0 && part[i] < 13 ? .05 : .004) + 1e-9; komE[i] = e; /* kucuk panellerde nokta azdir: ayna, kapi kendi kendine burkulmasin */ a00 += e; a11 += e; a22 += e;
                double A = a11 * a22 - a12 * a12, B = a02 * a12 - a01 * a22, C = a01 * a12 - a02 * a11, det = 1 / (a00 * A + a01 * B + a02 * C);
                int o = i * 9; komInv[o] = A * det; komInv[o + 1] = B * det; komInv[o + 2] = C * det; komInv[o + 3] = B * det; komInv[o + 4] = (a00 * a22 - a02 * a02) * det; komInv[o + 5] = (a01 * a02 - a00 * a12) * det;
                komInv[o + 6] = C * det; komInv[o + 7] = komInv[o + 5]; komInv[o + 8] = (a00 * a11 - a01 * a01) * det;
            }
        }

        /// <summary>
        /// Goruntu icin 3x4 donusumler (satir satir, 16 float: 3 satir + [hasar,0,0,0]). Konumlar 'koken'e gore.
        /// Kose: p = F * (v - X_i) + x_i  => 4. sutun = x_i - F X_i
        /// </summary>
        public void Cerceve(float[] cik, V3 koken)
        {
            for (int i = 0; i < nn; i++)
            {
                double m00 = 0, m01 = 0, m02 = 0, m10 = 0, m11 = 0, m12 = 0, m20 = 0, m21 = 0, m22 = 0;
                for (int k = i * KS; k < i * KS + KS; k++)
                {
                    int j = kom[k]; double dx = px[j] - px[i], dy = py[j] - py[i], dz = pz[j] - pz[i], X = komX[k * 3], Y = komX[k * 3 + 1], Z = komX[k * 3 + 2];
                    m00 += dx * X; m01 += dx * Y; m02 += dx * Z; m10 += dy * X; m11 += dy * Y; m12 += dy * Z; m20 += dz * X; m21 += dz * Y; m22 += dz * Z;
                }
                int o = i * 9; double[] q = komInv;
                // duzenlilestirme payi sasi eksenine dogru
                // (yoksa duz bir yuzeye dizilmis noktalarda o yuzeye dik yon sifira cokerdi: govdenin ortasi dururken bile egri gorunurdu)
                if (part[i] >= 13 || !kopuk[part[i]]) { double e = komE[i]; m00 += sag.x * e; m01 += yukari.x * e; m02 += ileri.x * e; m10 += sag.y * e; m11 += yukari.y * e; m12 += ileri.y * e; m20 += sag.z * e; m21 += yukari.z * e; m22 += ileri.z * e; }
                double f00 = m00 * q[o] + m01 * q[o + 3] + m02 * q[o + 6], f01 = m00 * q[o + 1] + m01 * q[o + 4] + m02 * q[o + 7], f02 = m00 * q[o + 2] + m01 * q[o + 5] + m02 * q[o + 8];
                double f10 = m10 * q[o] + m11 * q[o + 3] + m12 * q[o + 6], f11 = m10 * q[o + 1] + m11 * q[o + 4] + m12 * q[o + 7], f12 = m10 * q[o + 2] + m11 * q[o + 5] + m12 * q[o + 8];
                double f20 = m20 * q[o] + m21 * q[o + 3] + m22 * q[o + 6], f21 = m20 * q[o + 1] + m21 * q[o + 4] + m22 * q[o + 7], f22 = m20 * q[o + 2] + m21 * q[o + 5] + m22 * q[o + 8];
                // sutun boylarini sinirla (kopan yaylarda patlama olmasin)
                double s0 = Sin(f00, f10, f20), s1 = Sin(f01, f11, f21), s2 = Sin(f02, f12, f22);
                f00 *= s0; f10 *= s0; f20 *= s0; f01 *= s1; f11 *= s1; f21 *= s1; f02 *= s2; f12 *= s2; f22 *= s2;
                double ox = px[i] - koken.x, oy = py[i] - koken.y, oz = pz[i] - koken.z;
                Yaz(cik, i, f00, f01, f02, ox - f00 * X0[i] - f01 * Y0[i] - f02 * Z0[i], f10, f11, f12, oy - f10 * X0[i] - f11 * Y0[i] - f12 * Z0[i], f20, f21, f22, oz - f20 * X0[i] - f21 * Y0[i] - f22 * Z0[i], hasar[i], cizik[i], taraf[i]);
            }
            for (int w = 0; w < 4; w++)
            {
                V3 C = tekerC[w], A = tekerEks[w]; if (A.Len < .5) { A = sag; C = merkez; }
                V3 u = V3.Cross(Pn(hub[w, 0]) - Pn(hub[w, 1]), A).Norm; u = V3.Cross(A, u).Norm; V3 f = V3.Cross(A, u);   // A=sag, u=yukari, f=ileri
                // f = A x u : sag x yukari = ileri (sol el degil, bilesen carpimi x cross y = z)
                V3 c0 = tekerYer[w];
                double c = Math.Cos(aci[w]), s = Math.Sin(aci[w]);
                V3 u2 = u * c + f * s, f2 = f * c - u * s;  // ileri giderken ust kisim one doner
                Rijit(cik, nn + w, A, u2, f2, C - koken, c0); Rijit(cik, nn + 4 + w, A, u, f, C - koken, c0);
            }
            EkCerceve(cik, koken);
        }

        static double Sin(double a, double b, double c) { double l = Math.Sqrt(a * a + b * b + c * c); return l > 1.35 ? 1.35 / l : (l < .35 ? .35 / (l + 1e-6) : 1); }
        static void Yaz(float[] o, int i, double a, double b, double c, double d, double e, double f, double g, double h, double j, double k, double l, double mm, double dm, double cz = 0, double tr = 0)
        {
            int q = i * 16; o[q] = (float)a; o[q + 1] = (float)b; o[q + 2] = (float)c; o[q + 3] = (float)d; o[q + 4] = (float)e; o[q + 5] = (float)f; o[q + 6] = (float)g; o[q + 7] = (float)h;
            o[q + 8] = (float)j; o[q + 9] = (float)k; o[q + 10] = (float)l; o[q + 11] = (float)mm; o[q + 12] = (float)dm; o[q + 13] = (float)cz; o[q + 14] = (float)tr; o[q + 15] = 0;
        }
        static void Rijit(float[] o, int i, V3 r, V3 u, V3 f, V3 c, V3 c0)
        {
            Yaz(o, i, r.x, u.x, f.x, c.x - r.x * c0.x - u.x * c0.y - f.x * c0.z, r.y, u.y, f.y, c.y - r.y * c0.x - u.y * c0.y - f.y * c0.z, r.z, u.z, f.z, c.z - r.z * c0.x - u.z * c0.y - f.z * c0.z, 0);
        }
    }
}
