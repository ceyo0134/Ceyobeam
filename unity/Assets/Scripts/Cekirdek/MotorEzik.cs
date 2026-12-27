using System;
using System.Collections.Generic;

namespace Ceyobeam.Cekirdek
{
    /// <summary>
    /// Motorun ve radyatorun ezilmesi: motor cevresinde 5x3x8 noktalik bir kafes. Duvar, direk, yer ya da geri kacan on travers
    /// noktalari iter; ezilme komsulara ve geriye dogru yayilir, kalicidir. Goruntu ayni kafesle bukulur.
    /// </summary>
    public sealed partial class Arac
    {
        public const int EX = 5, EY = 3, EZ = 8, EN = EX * EY * EZ;
        public const double EX0 = -.32, EY0 = -.15, EZ0 = -.37, DEX = .16, DEY = .285, DEZ = .93 / 7;      // motor kokune gore metre (Bavara boyunda)
        public readonly double[] ezik = new double[EN * 3]; public bool ezikVar;
        /// <summary>Gorsel motorun krank ekseni: motor noktalarinin ortasina gore yeri ve boy orani.</summary>
        public V3 motorKok; public double motorBoy = 1;
        public double saftHiz, saftAciArka, saftBurul; V3 carpYon = new V3(0, 0, 1); readonly double[] silEz = new double[SIL];

        void MotorYerlestir()
        {
            motorKok = esle.Yer(0, .36, 1.27) - MotorOrta(true); double dik = (esle.Yer(0, .93, 1.27).y - esle.Yer(0, .15, 1.27).y) / .78, uzun = (esle.Yer(0, .4, 2.05).z - esle.Yer(0, .4, .8).z) / 1.25, en = esle.Yer(.6, .4, 1.4).x / .6;
            motorBoy = M.Clamp(Math.Min(dik, Math.Min(uzun, en)), .55, 1.25); for (int i = 0; i < SIL; i++) silZ[i] = .25 - .1 * i;
            if (mot == null) return; motorBoy = mot.ozel ? mot.boy : Math.Min(motorBoy, mot.boy); motorKok = mot.krank - MotorOrta(true); if (mot.ters) motorKok = new V3(-motorKok.x, motorKok.y, -motorKok.z); if (mot.ozel) for (int i = 0; i < sil; i++) silZ[i] = mot.z[i] / motorBoy;
        }
        static int Ei(int x, int y, int z) { return (z * EY + y) * EX + x; }
        /// <summary>Kafesteki kaymanin p noktasindaki degeri (motor ekseninde).</summary>
        public V3 EzikAl(double x, double y, double z)
        {
            double fx = M.Clamp((x - EX0) / DEX, 0, EX - 1.001), fy = M.Clamp((y - EY0) / DEY, 0, EY - 1.001), fz = M.Clamp((z - EZ0) / DEZ, 0, EZ - 1.001); int ix = (int)fx, iy = (int)fy, iz = (int)fz; fx -= ix; fy -= iy; fz -= iz; V3 s = new V3();
            for (int k = 0; k < 8; k++) { int j = Ei(ix + (k & 1), iy + (k >> 1 & 1), iz + (k >> 2)) * 3; double w = ((k & 1) == 0 ? 1 - fx : fx) * ((k & 2) == 0 ? 1 - fy : fy) * ((k & 4) == 0 ? 1 - fz : fz); s = s + new V3(ezik[j], ezik[j + 1], ezik[j + 2]) * w; }
            return s;
        }

        // ---- her fizik adiminda: motorun ve radyatorun duvara, direge degmesi
        const double TK = 1.4e6, TC = 2600; bool ezDeg, motorYakin; readonly List<Cisim> motorAday = new List<Cisim>(); static readonly int[] ezYuz = YuzNokta();
        static int[] YuzNokta() { List<int> l = new List<int>(); for (int k = 0; k < EZ; k++) for (int j = 0; j < EY; j++) for (int i = 0; i < EX; i++) if (k >= 6 || i == 0 || i == EX - 1 || j == 0 || k == 0) l.Add(Ei(i, j, k)); return l.ToArray(); }
        /// <summary>Yakinda cisim var mi: yoksa temas hesabi hic calismaz.</summary>
        void MotorTemasHazirla()
        {
            motorAday.Clear(); motorYakin = false; if (cisimler == null) return; V3 o = MotorOrta(false); foreach (Cisim c in aday[0]) { if (c.yikildi) continue; double x = Math.Max(c.minx - o.x, o.x - c.maxx), z = Math.Max(c.minz - o.z, o.z - c.maxz); if (x < 1.6 && z < 1.6) motorAday.Add(c); }
            motorYakin = motorAday.Count > 0; if (hiz.Len > 3) carpYon = hiz.Norm;
        }
        void MotorTemas()
        {
            V3 o, r, u, f; MotorEksen(out o, out r, out u, out f); if (f.Len < .5 || r.Len < .5) return; double B = motorBoy; V3 O = o + r * motorKok.x + u * motorKok.y + f * motorKok.z, vo = new V3(); for (int k = 0; k < 8; k++) vo = vo + Vn(eng[k]); vo = vo * .125;
            for (int c = 0; c < motorAday.Count; c++)
            {
                Cisim q = motorAday[c];
                for (int m_ = 0; m_ < ezYuz.Length; m_++)
                {
                    int id = ezYuz[m_], n = id * 3, k = id / (EX * EY), j = id / EX % EY, i = id % EX; double x = EX0 + i * DEX + ezik[n], y = EY0 + j * DEY + ezik[n + 1], z = EZ0 + k * DEZ + ezik[n + 2]; V3 w = O + (r * x + u * y + f * z) * B, g = w - q.c, N; double p;
                    if (q.silindir)
                    {
                        double R0 = q.r + .07, d2 = g.x * g.x + g.z * g.z; if (g.y < 0 || g.y > q.boy || d2 > R0 * R0) continue; double d = Math.Sqrt(d2); p = R0 - d; N = d > 1e-4 ? new V3(g.x / d, 0, g.z / d) : carpYon * -1; if (V3.Dot(N, carpYon) > .3) { double t = V3.Dot(g, carpYon); N = carpYon * -1; p = Math.Min(.2, t + Math.Sqrt(Math.Max(0, R0 * R0 - (d2 - t * t)))); }
                    }
                    else
                    {
                        double a = V3.Dot(g, q.ex), b = V3.Dot(g, q.ey), e = V3.Dot(g, q.ez), pa = q.hx - Math.Abs(a), pb = q.hy - Math.Abs(b), pe = q.hz - Math.Abs(e); if (pa <= 0 || pb <= 0 || pe <= 0) continue;
                        if (pe <= pa && pe <= pb) { p = pe; N = q.ez * Math.Sign(e); } else if (pa <= pb) { p = pa; N = q.ex * Math.Sign(a); } else { p = pb; N = q.ey * Math.Sign(b); }
                    }
                    // blok 24 kN'a kadar direnir, ustunde o nokta kalici ezilir; radyator cok yumusaktir
                    double akma = (k == EZ - 1 ? 1500 : k == EZ - 2 ? 42000 : 18000) * kut * sag_, F = TK * kut * p; if (F > akma) { double fazla = p - akma / (TK * kut); V3 d = N * (fazla / B); ezik[n] = M.Clamp(ezik[n] + V3.Dot(d, r), -.3, .3); ezik[n + 1] = M.Clamp(ezik[n + 1] + V3.Dot(d, u), -.25, .25); ezik[n + 2] = M.Clamp(ezik[n + 2] + V3.Dot(d, f), -.5, .3); F = akma; ezDeg = true; }
                    F -= TC * kut * V3.Dot(vo, N) * Math.Min(1, p * 60); if (F <= 0) continue; F = Math.Min(F, akma * 1.4);
                    // kuvvet motorun sekiz noktasina, degdigi yere yakin olana daha cok
                    double sx = M.Clamp01(.5 + (x + motorKok.x) / .4 * .5), sy = M.Clamp01(.5 + (y + motorKok.y) / .38 * .5), sz = M.Clamp01(.5 + (z + motorKok.z) / .56 * .5);
                    for (int h = 0; h < 8; h++) { double ag = ((h & 1) == 0 ? 1 - sx : sx) * ((h & 2) == 0 ? 1 - sy : sy) * ((h & 4) == 0 ? sz : 1 - sz) * F; int e_ = eng[h]; fx[e_] += N.x * ag; fy[e_] += N.y * ag; fz[e_] += N.z * ag; }
                }
            }
        }

        void MotorEzDenetle(double dt)
        {
            V3 o, r, u, f; MotorEksen(out o, out r, out u, out f); if (f.Len < .5 || r.Len < .5) return; double B = motorBoy; V3 O = o + r * motorKok.x + u * motorKok.y + f * motorKok.z;
            double yh; V3 yn; int yz; zemin.Zemin(O.x, O.z, out yh, out yn, out yz); bool yerYakin = O.y - yh < .45 * B;
            // on travers: sol ve sag uc ayri ayri geri kacabilir
            V3 tl = Pn(rf[8]) - O, tr = Pn(rf[9]) - O; double zl = V3.Dot(tl, f) / B, zr = V3.Dot(tr, f) / B, xl = V3.Dot(tl, r) / B, xr = V3.Dot(tr, r) / B, z0 = (OnTraversIlk.z - MotorOrta(true).z - motorKok.z) / B, pay = .02; bool trv = !bolundu && !MotorArkada && xr - xl > .2 && Math.Min(zl, zr) < z0 - .03;
            bool deg = ezDeg; ezDeg = false;
            for (int k = 0; k < EZ; k++) for (int j = 0; j < EY; j++) for (int i = 0; i < EX; i++)
                    {
                        int n = Ei(i, j, k) * 3; double x = EX0 + i * DEX + ezik[n], y = EY0 + j * DEY + ezik[n + 1], z = EZ0 + k * DEZ + ezik[n + 2]; V3 w = O + (r * x + u * y + f * z) * B, d = new V3();
                        if (yerYakin && w.y < yh) d = d + new V3(0, yh - w.y, 0);
                        double lz = 0; if (trv && k == EZ - 1) { double s = M.Clamp01((x - xl) / (xr - xl)), son_ = zl + (zr - zl) * s - pay; if (z > son_) lz = son_ - z; }
                        if (d.Len > .004 || lz < -.004)
                        {
                            double L = d.Len; if (L > .25) d = d * (.25 / L); double ex = V3.Dot(d, r) / B, ey = V3.Dot(d, u) / B, ez = Math.Min(V3.Dot(d, f) / B, lz); if (V3.Dot(d, f) > 0) ez = V3.Dot(d, f) / B;
                            ezik[n] = M.Clamp(ezik[n] + ex, -.3, .3); ezik[n + 1] = M.Clamp(ezik[n + 1] + ey, -.25, .25); ezik[n + 2] = M.Clamp(ezik[n + 2] + ez, -.5, .3); deg = true;
                        }
                    }
            if (deg)
            {
                ezikVar = true;
                // sikisma arkaya aktarilir: radyatorle motor arasi bosluk, blogun icinde ise daha sert
                for (int j = 0; j < EY; j++) for (int i = 0; i < EX; i++) for (int k = EZ - 1; k > 0; k--) { int a = Ei(i, j, k) * 3 + 2, b = Ei(i, j, k - 1) * 3 + 2; double en = ezik[a] + DEZ * (k == EZ - 1 ? .92 : .45); if (ezik[b] > en) ezik[b] = en; }
                // komsu noktalar da cekilir: tek nokta sivri kalmaz
                for (int k = 0; k < EZ; k++) for (int j = 0; j < EY; j++) for (int i = 0; i < EX; i++) for (int c = 0; c < 3; c++)
                            {
                                int n = Ei(i, j, k) * 3 + c; double v = ezik[n], e = v; if (i > 0) e = Uzak(e, ezik[n - 3] * .55); if (i < EX - 1) e = Uzak(e, ezik[n + 3] * .55); if (j > 0) e = Uzak(e, ezik[n - EX * 3] * .6); if (j < EY - 1) e = Uzak(e, ezik[n + EX * 3] * .6); ezik[n] = e;
                            }
            }
            if (!ezikVar) return;
            double onEz = EzikAl(0, .2, EZ0 + 6 * DEZ).Len, kar = 0, rd = 0; for (int i = 0; i < EX; i++) { for (int k = 1; k < 6; k++) kar = Math.Max(kar, V(Ei(i, 0, k)).Len); for (int j = 0; j < EY; j++) rd = Math.Max(rd, V(Ei(i, j, EZ - 1)).Len); }
            if (!MotorArkada) suKacak = Math.Max(suKacak, M.Clamp((rd - .03) * .7, 0, .12)); if (kar > .06) yagKacak = Math.Max(yagKacak, .02 + (kar - .06) * .4);
            int ezilen = 0; for (int i = 0; i < sil; i++)
            {
                double z = silZ[i]; silEz[i] = Math.Max(Math.Max(EzikAl(0, .14, z).Len, EzikAl(0, .30, z).Len), .8 * Math.Max(EzikAl(-.16, .2, z).Len, EzikAl(.16, .2, z).Len));
                if (silHal[i] == SilHal.Saglam && silEz[i] > .045 + .03 * silDayan[i]) SilindirBoz(i, SilHal.Ezik); if (silHal[i] != SilHal.Saglam) ezilen++;
            }
            double arEz = Math.Max(EzikAl(0, .2, -.33).Len, EzikAl(0, .36, -.33).Len); ZincirBak(ref zincirOn, onEz > .17, 0); ZincirBak(ref zincirArka, arEz > .13, 1); if (zincirKopuk) MotorOl(OlayTur.MotorBozuldu);
            if (ezilen >= sil - 1) MotorOl(OlayTur.MotorBozuldu);
        }
        /// <summary>Iki zincirden biri kopsa da oteki eksantrikleri cevirmeyi surdurur.</summary>
        void ZincirBak(ref bool kopuk_, bool kop, int hangi) { if (kopuk_ || !kop) return; kopuk_ = true; olaylar.Enqueue(new Olay { tur = OlayTur.ZincirKoptu, id = hangi, yer = MotorOrta(false), hiz = hiz }); }
        V3 V(int n) { return new V3(ezik[n * 3], ezik[n * 3 + 1], ezik[n * 3 + 2]); }
        static double Uzak(double a, double b) { return Math.Abs(b) > Math.Abs(a) ? b : a; }

        /// <summary>Patlayan silindirin cevresinde blok disari siser.</summary>
        void BlokSisir(int i) { ezikVar = true; int k = (int)Math.Round((silZ[i] - EZ0) / DEZ); for (int x = 0; x < EX; x++) for (int j = 1; j < EY; j++) { int n = Ei(x, j, k) * 3; ezik[n] += (x - 2) * .012; if (j == 2) ezik[n + 1] += .035 - Math.Abs(x - 2) * .008; } }

        /// <summary>Saftin gercek donusu: tekerden gelen hiz, diferansiyel oraniyla. Koparsa on yarisi motorla, arka yarisi tekerle doner.</summary>
        void SaftDon(double dt)
        {
            double w = 0; int c = 0; for (int i = 2; i < 4; i++) if (!tekerKopuk[i]) { w += omega[i]; c++; } w = c > 0 ? w / c * son : 0;
            double sz = devir * Math.PI / 30 / Math.Max(.5, Math.Abs(Vites[vites == 1 ? 2 : vites])) * (vites == 0 ? -1 : 1); saftHiz = saftKopuk ? (motorOldu ? 0 : sz) : w;
            saftBurul += (M.Clamp(motorTork / son / 9000, -.12, .12) - saftBurul) * M.Clamp01(dt * 14); if (saftKopuk) saftBurul = 0;      // tork altinda burulur
            saftAci = (saftAci + saftHiz * dt) % (2 * Math.PI); saftAciArka = (saftAciArka + w * dt) % (2 * Math.PI); saftArkaHiz = w;
        }
        public double saftArkaHiz;
    }
}
