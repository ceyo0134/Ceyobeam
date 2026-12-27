using System;
using System.Collections.Generic;
using System.Threading;
using Unity.IL2CPP.CompilerServices;

namespace Ceyobeam.Cekirdek
{
    /// <summary>
    /// Arabanin baska arabaya degmesi. Her arabanin carpisma noktalari, digerinin ezilen yuzeyine (en yakin uc noktasindan
    /// kurulan duzleme) itilir; ayni kuvvet ters yonde o noktalara biner. Iki govde de kendi sasisiyle ezilir.
    /// </summary>
    [Il2CppSetOption(Option.NullChecks, false)]
    [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
    public sealed partial class Arac
    {
        public bool uyku; public double durgun; public Arac[] komsu = new Arac[0];
        public double kx0, kx1, ky0, ky1, kz0, kz1;      // bagli govdenin kutusu
        double[] dX, dY, dZ, dN; bool[] dVar, dYuz; int[] dDam; int dam = 1;

        /// <summary>Kopan parcalar haric arabanin kutusu; sure icinde gidecegi yol kadar buyutulur.</summary>
        public void KutuBul(double sure)
        {
            kx0 = ky0 = kz0 = 1e9; kx1 = ky1 = kz1 = -1e9;
            for (int i = 0; i < nn; i++)
            {
                int p = part[i]; if (p > 0 && p < 13 && kopuk[p] || p >= 17 && p < 21 && tekerKopuk[p - 17]) continue; double q = sure * 1.3, x = px[i], y = py[i], z = pz[i], a = vx[i] * q, b = vy[i] * q, c = vz[i] * q;
                if (x + Math.Min(a, 0) < kx0) kx0 = x + Math.Min(a, 0); if (x + Math.Max(a, 0) > kx1) kx1 = x + Math.Max(a, 0); if (y + Math.Min(b, 0) < ky0) ky0 = y + Math.Min(b, 0); if (y + Math.Max(b, 0) > ky1) ky1 = y + Math.Max(b, 0); if (z + Math.Min(c, 0) < kz0) kz0 = z + Math.Min(c, 0); if (z + Math.Max(c, 0) > kz1) kz1 = z + Math.Max(c, 0);
            }
            const double P = .22; kx0 -= P; ky0 -= P; kz0 -= P; kx1 += P; ky1 += P; kz1 += P;
        }
        public bool Kesisir(Arac b) { return kx0 < b.kx1 && b.kx0 < kx1 && ky0 < b.ky1 && b.ky0 < ky1 && kz0 < b.kz1 && b.kz0 < kz1; }
        /// <summary>Parcalarin ortalama hizlarinin en buyugu: ince titresim uykuya engel olmaz.</summary>
        public double EnHizli()
        {
            double[] q = hizT ?? (hizT = new double[84]); Array.Clear(q, 0, 84); for (int i = 0; i < nn; i++) { int o = part[i] * 4; q[o] += vx[i]; q[o + 1] += vy[i]; q[o + 2] += vz[i]; q[o + 3]++; }
            double e = 0; for (int o = 0; o < 84; o += 4) if (q[o + 3] > 0 && o != 36 && o != 40) e = Math.Max(e, Math.Sqrt(q[o] * q[o] + q[o + 1] * q[o + 1] + q[o + 2] * q[o + 2]) / q[o + 3]); return e;
        }
        double[] hizT;

        void Yer(int s)
        {
            if (dDam[s] == dam) return; dDam[s] = dam; double x = 0, y = 0, z = 0; for (int k = s * 8; k < s * 8 + 8; k++) { double w = sW[k]; int i = sIdx[k]; x += px[i] * w; y += py[i] * w; z += pz[i] * w; }
            dX[s] = x; dY[s] = y; dZ[s] = z;
        }
        void Eksen3(int a, int b, int c, int d, out V3 r, out V3 u, out V3 f)
        {   // a,b on sol-sag ; c,d arka sol-sag
            f = ((Pn(a) + Pn(b)) - (Pn(c) + Pn(d))).Norm; V3 s = (Pn(b) - Pn(a)) + (Pn(d) - Pn(c)); u = V3.Cross(f, s).Norm; r = V3.Cross(u, f);
        }
        /// <summary>Butun carpisma noktalarinin yerini ve disa bakan yonunu gunceller.</summary>
        void YuzeyGuncelle()
        {
            if (dX == null) { dX = new double[ns]; dY = new double[ns]; dZ = new double[ns]; dN = new double[ns * 3]; dVar = new bool[ns]; dYuz = new bool[ns]; dDam = new int[ns]; }
            dam++; V3 r, u, f, r2, u2, f2; Eksen3(eks[0], eks[1], eks[2], eks[3], out r, out u, out f); r2 = r; u2 = u; f2 = f; if (bolundu) Eksen3(rf[2], rf[3], rf[10], rf[11], out r2, out u2, out f2);
            for (int s = 0; s < ns; s++)
            {
                int p = sPart[s]; dVar[s] = !(sKapali[s] || p > 0 && p < 13 && kopuk[p] || sState[s] > 0 && sState[s] < 7 && durum[sState[s]] == 2); if (!dVar[s]) continue; Yer(s);
                bool ar = false; if (bolundu) { int o = s * 8, e = o; for (int k = o + 1; k < o + 8; k++) if (sW[k] > sW[e]) e = k; ar = taraf[sIdx[e]] < 0; }
                V3 n = ar ? r2 * sNx[s] + u2 * sNy[s] + f2 * sNz[s] : r * sNx[s] + u * sNy[s] + f * sNz[s]; dN[s * 3] = n.x; dN[s * 3 + 1] = n.y; dN[s * 3 + 2] = n.z; dYuz[s] = p == 0 || !kilitAcik[p] && !sarkan[p];      // acik kapinin yonu bilinmez: yalniz nokta olarak carpar
            }
        }

        /// <summary>Iki arabanin temas adaylari.</summary>
        public class Cift
        {
            public Arac A, B; int kalan; readonly List<int> ab = new List<int>(), ba = new List<int>(), ta = new List<int>(), tb = new List<int>(), sasi = new List<int>(); public bool temas; bool yakin;
            public void Adim()
            {
                if (--kalan <= 0) Yenile(); if (!yakin) return; A.dam++; B.dam++;
                Isle(A, B, ab); Isle(B, A, ba); Tekerle(A, B, ta); Tekerle(B, A, tb); Sasiler();
            }
            void Yenile()
            {
                double hz = (A.Vn(A.eks[0]) - B.Vn(B.eks[0])).Len; A.KutuBul(0); B.KutuBul(0); if (!A.Kesisir(B)) { yakin = false; ab.Clear(); ba.Clear(); ta.Clear(); tb.Clear(); sasi.Clear(); kalan = Math.Max(1, Math.Min(8, (int)(.10 / (hz * DT + 1e-6)))); return; }
                yakin = true; kalan = Math.Max(2, Math.Min(16, (int)(.07 / (hz * DT + 1e-6)))); A.YuzeyGuncelle(); B.YuzeyGuncelle(); Ara(A, B, ab); Ara(B, A, ba); TekerAra(A, B, ta); TekerAra(B, A, tb); SasiAra();
            }
            // her a noktasi icin en yakin uc b noktasi: [a, b0, b1, b2]
            static void Ara(Arac a, Arac b, List<int> l)
            {
                l.Clear(); double[] X = b.dX, Y = b.dY, Z = b.dZ, N = b.dN; double x0 = Math.Max(a.kx0, b.kx0), x1 = Math.Min(a.kx1, b.kx1), y0 = Math.Max(a.ky0, b.ky0), y1 = Math.Min(a.ky1, b.ky1), z0 = Math.Max(a.kz0, b.kz0), z1 = Math.Min(a.kz1, b.kz1);
                int[] ic = b.dIc ?? (b.dIc = new int[b.ns]); int n = 0; for (int s = 0; s < b.ns; s++) if (b.dVar[s] && b.dYuz[s] && X[s] > x0 - .2 && X[s] < x1 + .2 && Y[s] > y0 - .2 && Y[s] < y1 + .2 && Z[s] > z0 - .2 && Z[s] < z1 + .2) ic[n++] = s; if (n < 3) return;
                for (int s = 0; s < a.ns; s++)
                {
                    if (!a.dVar[s]) continue; double x = a.dX[s], y = a.dY[s], z = a.dZ[s]; if (x < x0 || x > x1 || y < y0 || y > y1 || z < z0 || z > z1) continue; double nx = a.dN[s * 3], ny = a.dN[s * 3 + 1], nz = a.dN[s * 3 + 2]; bool yon = a.dYuz[s];
                    int e0 = -1, e1 = -1, e2 = -1; double d0 = .2, d1 = .2, d2 = .2;      // en cok ~45 cm
                    for (int q = 0; q < n; q++)
                    {
                        int t = ic[q]; double dx = X[t] - x, dy = Y[t] - y, dz = Z[t] - z, d = dx * dx + dy * dy + dz * dz; if (d >= d2) continue; if (yon && nx * N[t * 3] + ny * N[t * 3 + 1] + nz * N[t * 3 + 2] > .35) continue;
                        if (d < d0) { d2 = d1; e2 = e1; d1 = d0; e1 = e0; d0 = d; e0 = t; } else if (d < d1) { d2 = d1; e2 = e1; d1 = d; e1 = t; } else { d2 = d; e2 = t; }
                    }
                    if (e2 >= 0) { l.Add(s); l.Add(e0); l.Add(e1); l.Add(e2); }
                }
            }
            void Isle(Arac a, Arac b, List<int> l)
            {
                double[] N = b.dN; double ust = 22000 * Math.Min(a.kut, b.kut);
                for (int q = 0; q < l.Count; q += 4)
                {
                    int s = l[q], t0 = l[q + 1], t1 = l[q + 2], t2 = l[q + 3]; a.Yer(s); b.Yer(t0); b.Yer(t1); b.Yer(t2); double x = a.dX[s], y = a.dY[s], z = a.dZ[s];
                    double w0 = 1 / (K2(b, t0, x, y, z) + .004), w1 = 1 / (K2(b, t1, x, y, z) + .004), w2 = 1 / (K2(b, t2, x, y, z) + .004), wt = 1 / (w0 + w1 + w2); w0 *= wt; w1 *= wt; w2 *= wt;
                    double nx = N[t0 * 3] * w0 + N[t1 * 3] * w1 + N[t2 * 3] * w2, ny = N[t0 * 3 + 1] * w0 + N[t1 * 3 + 1] * w1 + N[t2 * 3 + 1] * w2, nz = N[t0 * 3 + 2] * w0 + N[t1 * 3 + 2] * w1 + N[t2 * 3 + 2] * w2, nl = Math.Sqrt(nx * nx + ny * ny + nz * nz); if (nl < .3) continue; nl = 1 / nl; nx *= nl; ny *= nl; nz *= nl;
                    double ox = b.dX[t0] * w0 + b.dX[t1] * w1 + b.dX[t2] * w2 - x, oy = b.dY[t0] * w0 + b.dY[t1] * w1 + b.dY[t2] * w2 - y, oz = b.dZ[t0] * w0 + b.dZ[t1] * w1 + b.dZ[t2] * w2 - z, g = ox * nx + oy * ny + oz * nz; if (g <= 0 || g > .34) continue;
                    if (ox * ox + oy * oy + oz * oz - g * g > .045) continue;      // yuzeyin kenarindan disarida
                    double ax = 0, ay = 0, az = 0, bx = 0, by = 0, bz = 0; a.Hizi(s, 1, ref ax, ref ay, ref az); b.Hizi(t0, w0, ref bx, ref by, ref bz); b.Hizi(t1, w1, ref bx, ref by, ref bz); b.Hizi(t2, w2, ref bx, ref by, ref bz); ax -= bx; ay -= by; az -= bz;
                    double vn = ax * nx + ay * ny + az * nz, me = 1 / (a.TersK(s, 1) + b.TersK(t0, w0) + b.TersK(t1, w1) + b.TersK(t2, w2)), F = me * (.045 * Math.Min(g, .12) * M.Clamp01(1 - vn / 1.2) / (DT * DT) - .34 * vn / DT); if (F <= 0) continue; if (F > ust) F = ust;
                    double tx = ax - nx * vn, ty = ay - ny * vn, tz = az - nz * vn, vt = Math.Sqrt(tx * tx + ty * ty + tz * tz), ft = Math.Min(.45 * F, .3 * me * vt / DT), fk = vt > 1e-6 ? ft / vt : 0, X = nx * F - tx * fk, Y = ny * F - ty * fk, Z = nz * F - tz * fk; temas = true;
                    a.Bas(s, X, Y, Z, 1); b.Bas(t0, -X, -Y, -Z, w0); b.Bas(t1, -X, -Y, -Z, w1); b.Bas(t2, -X, -Y, -Z, w2); a.Iz(s, F, vn, vt, ft, x, y, z); b.Iz(t0, F, vn, vt, ft, x, y, z);
                }
            }
            // sasi noktalari birbirine kure olarak deger: govdeler ezilse de arabalar ic ice gecmez
            const double SD = .31;
            void SasiAra()
            {
                sasi.Clear(); for (int i = 0; i < A.nFrame; i++)
                {
                    double x = A.px[i], y = A.py[i], z = A.pz[i]; if (x < B.kx0 || x > B.kx1 || y < B.ky0 || y > B.ky1 || z < B.kz0 || z > B.kz1) continue;
                    for (int j = 0; j < B.nFrame; j++) { double dx = B.px[j] - x, dy = B.py[j] - y, dz = B.pz[j] - z; if (dx * dx + dy * dy + dz * dz < .24) { sasi.Add(i); sasi.Add(j); } }
                }
            }
            void Sasiler()
            {
                double ust = 60000 * Math.Min(A.kut, B.kut);
                for (int q = 0; q < sasi.Count; q += 2)
                {
                    int i = sasi[q], j = sasi[q + 1]; double nx = A.px[i] - B.px[j], ny = A.py[i] - B.py[j], nz = A.pz[i] - B.pz[j], l = nx * nx + ny * ny + nz * nz; if (l >= SD * SD || l < 1e-8) continue; l = Math.Sqrt(l); double g = SD - l; l = 1 / l; nx *= l; ny *= l; nz *= l;
                    double vx = A.vx[i] - B.vx[j], vy = A.vy[i] - B.vy[j], vz = A.vz[i] - B.vz[j], vn = vx * nx + vy * ny + vz * nz, me = 1 / (A.im[i] * Math.Max(1, A.kat[i]) + B.im[j] * Math.Max(1, B.kat[j])), F = me * (.045 * Math.Min(g, .12) * M.Clamp01(1 - vn / 1.2) / (DT * DT) - .34 * vn / DT); if (F <= 0) continue; if (F > ust) F = ust; temas = true;
                    double c, X = nx * F, Y = ny * F, Z = nz * F, vt = Math.Sqrt(Math.Max(0, vx * vx + vy * vy + vz * vz - vn * vn)); if (vt > .05) { c = Math.Min(.3 * F, .3 * me * vt / DT) / vt; X -= (vx - nx * vn) * c; Y -= (vy - ny * vn) * c; Z -= (vz - nz * vn) * c; }
                    A.fx[i] += X; A.fy[i] += Y; A.fz[i] += Z; B.fx[j] -= X; B.fy[j] -= Y; B.fz[j] -= Z; A.katY[i] += 1; B.katY[j] += 1; if (vn < -1.6 && F > 400) { A.vurusT[0] = A.zamanS; B.vurusT[0] = B.zamanS; if (F > A.darbe) { A.darbe = F; A.darbeYer = A.Pn(i); A.darbeId = 0; } }
                }
            }
            static double K2(Arac b, int t, double x, double y, double z) { x -= b.dX[t]; y -= b.dY[t]; z -= b.dZ[t]; return x * x + y * y + z * z; }
            // tekerler digerinin govdesine silindir olarak deger
            static void TekerAra(Arac a, Arac b, List<int> l)
            {
                l.Clear(); for (int w = 0; w < 4; w++) { if (a.tekerKopuk[w]) continue; V3 c = a.tekerC[w]; double r = a.R[w] + .16; r *= r; for (int s = 0; s < b.ns; s++) if (b.dVar[s] && K2(b, s, c.x, c.y, c.z) < r) { l.Add(w); l.Add(s); } }
            }
            void Tekerle(Arac a, Arac b, List<int> l)
            {
                for (int q = 0; q < l.Count; q += 2)
                {
                    int w = l[q], s = l[q + 1]; if (a.tekerKopuk[w]) continue; b.Yer(s); V3 A = a.tekerEks[w], d = new V3(b.dX[s], b.dY[s], b.dZ[s]) - a.tekerC[w]; double e = V3.Dot(d, A); if (Math.Abs(e) >= a.YG[w]) continue; V3 rd = d - A * e; double rl = rd.Len, r = a.R[w]; if (rl >= r || rl < .02) continue;
                    double gr = r - rl, ga = a.YG[w] - Math.Abs(e); V3 n = gr < ga * 1.5 ? rd * (1 / rl) : A * Math.Sign(e); double g = gr < ga * 1.5 ? gr : ga;
                    double bx = 0, by = 0, bz = 0; b.Hizi(s, 1, ref bx, ref by, ref bz); V3 vc = new V3(); double mh = 0; for (int k = 0; k < 4; k++) { int i = a.hub[w, k]; vc = vc + a.Vn(i) * a.hubC[w, k]; mh += a.hubC[w, k] * a.hubC[w, k] * a.im[i] * Math.Max(1, a.kat[i]); } V3 v = new V3(bx, by, bz) - vc - V3.Cross(A, d) * a.omega[w];
                    double vn = V3.Dot(v, n), me = 1 / (b.TersK(s, 1) + mh), F = me * (.035 * Math.Min(g, .12) * M.Clamp01(1 - vn / 1.2) / (DT * DT) - .3 * vn / DT); if (F <= 0) continue; F = Math.Min(F, 60000 * Math.Min(a.kut, b.kut)); V3 t = v - n * vn; double vt = t.Len, ft = Math.Min(.6 * F, .15 * me * vt / DT); V3 K = n * F - t * (vt > 1e-6 ? ft / vt : 0); temas = true;
                    b.Bas(s, K.x, K.y, K.z, 1); for (int k = 0; k < 4; k++) { int i = a.hub[w, k]; double c = -a.hubC[w, k]; a.katY[i] += Math.Abs(c); a.fx[i] += K.x * c; a.fy[i] += K.y * c; a.fz[i] += K.z * c; } a.omega[w] -= V3.Dot(A, V3.Cross(d, K)) * DT / a.IW[w];
                    if (F > 5000 * a.kut && vn < -1.5) a.tekerVurus[w] = a.zamanS; b.Iz(s, F, vn, vt, ft, b.dX[s], b.dY[s], b.dZ[s]); if (F > a.darbe && vn < -.8) { a.darbe = F; a.darbeYer = a.tekerC[w]; a.darbeId = 0; }
                }
            }
        }
        int[] dIc; double[] kat, katY;       // noktaya ayni anda binen temas sayisi: cok temasta kuvvet paylasilir, titreme olmaz
        internal void KatDevir() { if (kat == null) { kat = new double[nn]; katY = new double[nn]; } double[] q = kat; kat = katY; katY = q; Array.Clear(katY, 0, nn); }
        double TersK(int s, double c) { double t = 0; for (int k = s * 8; k < s * 8 + 8; k++) { double w = sW[k] * c; if (w == 0) continue; int i = sIdx[k]; double n = kat[i]; t += w * w * im[i] * (n > 1 ? n : 1); } return t; }
        void Hizi(int s, double c, ref double x, ref double y, ref double z) { for (int k = s * 8; k < s * 8 + 8; k++) { double w = sW[k] * c; int i = sIdx[k]; x += vx[i] * w; y += vy[i] * w; z += vz[i] * w; } }
        void Bas(int s, double X, double Y, double Z, double c) { for (int k = s * 8; k < s * 8 + 8; k++) { double w = sW[k] * c; int i = sIdx[k]; fx[i] += X * w; fy[i] += Y * w; fz[i] += Z * w; katY[i] += w < 0 ? -w : w; } }
        // carpmanin izleri: darbe, cizik, cam/far kuvveti, kivilcim
        void Iz(int s, double N, double vn, double vt, double ft, double x, double y, double z)
        {
            if (vn < -1.6 && N > 400 * kut) { vurusT[sPart[s]] = zamanS; if (vn < -3 && N > 3000 * kut) { double f = (z - merkez.z) * ileri.z + (x - merkez.x) * ileri.x, r = (x - merkez.x) * sag.x + (z - merkez.z) * sag.z; tekerVurus[(f > 0 ? 0 : 2) + (r > 0 ? 1 : 0)] = zamanS; } }
            if (vt > 1.5 && N > 150 * kut) { double c = ft * vt * DT / (2600 * kut); for (int q = s * 8; q < s * 8 + 8; q++) if (Math.Abs(sW[q]) > .1) { int i = sIdx[q]; cizik[i] = Math.Min(1, cizik[i] + c * Math.Abs(sW[q])); } }
            if (vt > 2 && ft * vt > surtunme) { surtunme = ft * vt; surtunmeYer = new V3(x, y, z); } if (vn < -.8 && N > darbe) { darbe = N; darbeYer = new V3(x, y, z); darbeId = sPart[s]; } if (sState[s] > 0) durumDarbe[sState[s]] += N * DT / (kut * sag_);
        }
    }

    /// <summary>Haritadaki butun arabalar. Duran arabalar uyur (islemci harcamaz); birbirine degebilecekler ayni is parcaciginda birlikte hesaplanir.</summary>
    public class Filo
    {
        public readonly List<Arac> arabalar = new List<Arac>(); double birikim; readonly Dictionary<long, Arac.Cift> cift = new Dictionary<long, Arac.Cift>(); readonly List<Grup> gruplar = new List<Grup>(); Thread[] isci; readonly Semaphore is_ = new Semaphore(0, 64), bitti = new Semaphore(0, 64); volatile bool son; int sira; int adim; Arac aktif; Girdi girdi; Exception hata;
        class Grup { public List<Arac> a = new List<Arac>(); public List<Arac.Cift> c = new List<Arac.Cift>(); }
        public int Uyanik { get { int n = 0; foreach (Arac a in arabalar) if (!a.uyku) n++; return n; } }

        public void Ekle(Arac a) { arabalar.Add(a); cift.Clear(); a.uyku = false; a.durgun = 0; }
        public void Cikar(Arac a) { arabalar.Remove(a); cift.Clear(); foreach (Arac b in arabalar) { b.uyku = false; b.durgun = 0; } }
        /// <summary>Yeri degisen arabanin eski temaslari unutulur.</summary>
        public void Uyandir(Arac a) { a.uyku = false; a.durgun = 0; cift.Clear(); }
        public void Bitir() { son = true; if (isci != null) is_.Release(isci.Length); }

        public void Ilerlet(double sure, Arac aktif, Girdi g) { birikim += Math.Min(sure, .05); int n = (int)(birikim / Arac.DT); birikim -= n * Arac.DT; if (n > 0) Adimla(n, aktif, g); }
        public void Adimla(int n, Arac akt, Girdi g)
        {
            adim = n; aktif = akt; girdi = g; double sure = n * Arac.DT; int N = arabalar.Count; if (akt != null) akt.uyku = false; foreach (Arac a in arabalar) a.detay = a == akt; foreach (Arac a in arabalar) if (a.cekici != null) { bool u = a.uyku && a.cekici.uyku; a.uyku = a.cekici.uyku = u; } foreach (Arac a in arabalar) a.KutuBul(a.uyku ? 0 : sure);
            for (bool d = true; d;) { d = false; foreach (Arac a in arabalar) if (!a.uyku) foreach (Arac b in arabalar) if (b.uyku && a.Kesisir(b)) { b.uyku = false; b.durgun = 0; b.KutuBul(sure); d = true; } }
            int[] kok = new int[N]; for (int i = 0; i < N; i++) kok[i] = i; List<int> es = new List<int>();
            for (int i = 0; i < N; i++) for (int j = i + 1; j < N; j++) { bool bag = arabalar[i].cekici == arabalar[j] || arabalar[j].cekici == arabalar[i]; if (arabalar[i].uyku && arabalar[j].uyku || !bag && (arabalar[i].uyku || arabalar[j].uyku || !arabalar[i].Kesisir(arabalar[j]) || arabalar[i].Bagdas(arabalar[j]))) continue; if (bag) { arabalar[i].uyku = arabalar[j].uyku = false; } else { es.Add(i); es.Add(j); } int x = kok[i], y = kok[j]; if (x != y) for (int k = 0; k < N; k++) if (kok[k] == y) kok[k] = x; }
            for (int i = 0; i < N; i++) if (!arabalar[i].uyku) { List<Arac> l = new List<Arac>(); for (int j = 0; j < N; j++) if (j != i && (arabalar[j].merkez - arabalar[i].merkez).Len < 40) l.Add(arabalar[j]); arabalar[i].komsu = l.ToArray(); }
            gruplar.Clear(); int once = akt != null ? arabalar.IndexOf(akt) : -1; if (once >= 0) once = kok[once];
            for (int t = 0; t < 2; t++) for (int r = 0; r < N; r++)
                {
                    if (arabalar[r].uyku || kok[r] != r && Array.IndexOf(kok, r) < 0 || (r == once) != (t == 0)) continue; Grup q = new Grup(); for (int i = 0; i < N; i++) if (kok[i] == r && !arabalar[i].uyku) q.a.Add(arabalar[i]); if (q.a.Count == 0) continue;
                    for (int k = 0; k < es.Count; k += 2) if (kok[es[k]] == r) { long id = (long)es[k] << 32 | (uint)es[k + 1]; Arac.Cift c; if (!cift.TryGetValue(id, out c)) cift[id] = c = new Arac.Cift { A = arabalar[es[k]], B = arabalar[es[k + 1]] }; c.temas = false; q.c.Add(c); } gruplar.Add(q);
                }
            sira = 0; int yard = gruplar.Count - 1;
            if (yard > 0)
            {
                if (isci == null) { isci = new Thread[Math.Max(1, Math.Min(3, Environment.ProcessorCount - 2))]; for (int i = 0; i < isci.Length; i++) { isci[i] = new Thread(Isci) { IsBackground = true, Name = "Fizik" + (i + 2) }; isci[i].Start(); } }
                yard = Math.Min(yard, isci.Length); is_.Release(yard); Calis(); for (int i = 0; i < yard; i++) bitti.WaitOne();
            }
            else Calis();
            foreach (Arac a in arabalar) if (!a.uyku) { double h = a == aktif ? 9 : a.hiz.Len; a.durgun = h > .15 ? 0 : a.durgun + sure * (a.EnHizli() < .18 ? 1 : .25); }
            foreach (Grup q in gruplar) { bool uyu = true; foreach (Arac a in q.a) if (a.durgun <= 1) uyu = false; if (uyu) foreach (Arac a in q.a) a.uyku = true; }      // birbirine degenler birlikte uyur
            if (hata != null) { Exception e = hata; hata = null; throw new Exception("fizik", e); }
        }
        void Isci() { while (true) { is_.WaitOne(); if (son) return; Calis(); bitti.Release(); } }
        void Calis()
        {
            int k; while ((k = Interlocked.Increment(ref sira) - 1) < gruplar.Count) try
                {
                    Grup g = gruplar[k]; Arac[] a = g.a.ToArray(); Arac.Cift[] c = g.c.ToArray(); System.Array.Sort(a, (p, q) => (p.dorseMi ? 1 : 0) - (q.dorseMi ? 1 : 0)); foreach (Arac x in a) x.Basla(adim, x == aktif ? girdi : x.disVar ? x.dis : new Girdi { elFreni = 1 });
                    for (int i = 0; i < adim; i++) { for (int j = 0; j < a.Length; j++) a[j].Kuvvet(); if (c.Length > 0) { for (int j = 0; j < a.Length; j++) a[j].KatDevir(); for (int j = 0; j < c.Length; j++) c[j].Adim(); } for (int j = 0; j < a.Length; j++) if (a[j].cekici != null) a[j].BagAdim(); for (int j = 0; j < a.Length; j++) a[j].Yurut(); }
                    foreach (Arac x in a) x.Bitir(adim);
                }
                catch (Exception e) { hata = e; }
        }
    }
}
