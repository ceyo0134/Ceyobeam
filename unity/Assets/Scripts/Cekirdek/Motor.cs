using System;

namespace Ceyobeam.Cekirdek
{
    public enum SilHal : byte { Saglam, Ezik, Patlak, Erimis }

    /// <summary>
    /// Sirali alti silindirli motorun hesabi. Her silindirin gaz basinci krank acisina gore yurutulur (emme, sikistirma,
    /// yanma, egzoz); basinc pistonu iter, pistonlarin toplami krank torkunu verir. Silindirler ayri ayri bozulur.
    /// Isi, su, yag, zincir, saft ve akslar da buradadir. Olculer SI.
    /// </summary>
    public sealed partial class Arac
    {
        public const int SIL = 6;      // en cok silindir
        /// <summary>Modun motoru (yoksa null: Bavara'nin alti silindiri) ve calisan silindir sayisi.</summary>
        public readonly MotorModel mot; public readonly int sil = 6; public bool MotorArkada { get { return mot != null && mot.arkada; } }
        /// <summary>Motorun ustundeki kapak: onde kaput, arkada bagaj.</summary>
        public int MotorKapak { get { return MotorArkada ? 4 : 1; } }
        const double KOL = .045, BIYEL = .148, PIS = .0055418, KURS = PIS * .09, OLU = KURS / 8.3, HAVA = 1e5, SURT = 38;
        /// <summary>Atesleme sirasi (derece): 3 silindir 1-2-3, 4 silindir 1-3-4-2, 6 silindir 1-5-3-6-2-4.</summary>
        public static double[] AtesDerece(int n) { return n == 3 ? new double[] { 0, 240, 480 } : n == 4 ? new double[] { 0, 540, 180, 360 } : new double[] { 0, 480, 240, 600, 120, 360 }; }
        double[] ates; readonly double[] silZ = new double[SIL];
        /// <summary>Yakit isisinin pistona gecen payi; saglam motorda tork egrisini tutturur (denemeyle bulundu).</summary>
        const double VERIM = .478; static readonly double[] POMPA = { 0, 0, 0, 10.5, 14, 0, 21 };

        public readonly double[] silCan = new double[SIL], silIsi = new double[SIL], silBasinc = new double[SIL], silTepe = new double[SIL];
        public readonly SilHal[] silHal = new SilHal[SIL]; public readonly bool[] aksKopuk = new bool[4];
        public double krankAci, yag = 1, yatak = 1, suKacak, yagKacak, saftEgri, saftAci, motorKayma, zorlama;
        public bool kilitli, zincirOn, zincirArka, saftKopuk, conta;      // zincirOn, zincirArka: o zincir koptu
        /// <summary>Iki zincir de koptu: supaplar durur, motor calismaz.</summary>
        public bool zincirKopuk { get { return zincirOn && zincirArka; } }
        public bool detay = true;      // detay: basinc hesabi yalniz surulen arabada
        double dayGuc = 1, dayHiz = 380, torkOrt, yuk, motorDik0, saftBoy0 = 1; readonly double[] silDayan = new double[SIL], silYakit = new double[SIL];

        /// <summary>Arabanin yapildigi guc ve hiz. Ayarlarda bunun cok ustune cikilirsa pistonlar dayanmaz.</summary>
        public void MotorDayanimi(double beygir, double hiz) { dayGuc = Math.Max(1, beygir / BEYGIR); dayHiz = Math.Max(380, hiz * 1.05); }
        public int BozukSilindir { get { int n = 0; for (int i = 0; i < sil; i++) if (silHal[i] != SilHal.Saglam) n++; return n; } }

        void MotorSifirla()
        {
            if (ates == null) { ates = AtesDerece(sil); for (int i = 0; i < sil; i++) ates[i] *= Math.PI / 180; }
            for (int i = 0; i < SIL; i++) { silCan[i] = 1; silIsi[i] = 200; silBasinc[i] = HAVA; silTepe[i] = 0; silHal[i] = SilHal.Saglam; silYakit[i] = 0; silDayan[i] = .9 + .25 * rnd.NextDouble(); }
            for (int w = 0; w < 4; w++) aksKopuk[w] = false;
            yag = yatak = 1; suKacak = yagKacak = saftEgri = motorKayma = torkOrt = yuk = zorlama = 0; kilitli = zincirOn = zincirArka = saftKopuk = conta = false;
            Array.Clear(ezik, 0, ezik.Length); Array.Clear(silEz, 0, SIL); ezikVar = false; saftHiz = saftAci = saftAciArka = saftBurul = saftArkaHiz = 0; MotorYerlestir(); motorDik0 = MotorOrta(true).y; saftBoy0 = (DifOrta(true) - MotorOrta(true)).Len;
        }
        V3 DifOrta(bool ilk) { V3 s = new V3(); for (int k = 0; k < 8; k++) s = s + (ilk ? P0(dif[k]) : Pn(dif[k])); return s * .125; }
        /// <summary>Arka diferansiyelin su anki yeri.</summary>
        public V3 Diferansiyel { get { return DifOrta(false); } }
        public V3 DiferansiyelIlk { get { return DifOrta(true); } }
        public int Cekis { get { return surus; } }
        /// <summary>Motor blogunun yeri ve eksenleri (gorsel motor buna baglanir).</summary>
        public void MotorEksen(out V3 o, out V3 r, out V3 u, out V3 f)
        {
            o = MotorOrta(false); f = new V3(); r = new V3(); for (int k = 0; k < 8; k++) { V3 p = Pn(eng[k]); f = f + p * ((k & 4) == 0 ? 1 : -1); r = r + p * ((k & 1) == 0 ? -1 : 1); }
            f = f.Norm; u = V3.Cross(f, r).Norm; r = V3.Cross(u, f);
        }
        public V3 MotorIlk { get { return MotorOrta(true); } }
        /// <summary>On travers (radyatorun bagli oldugu yer) ne kadar geri kacti.</summary>
        public V3 OnTravers { get { return (Pn(rf[8]) + Pn(rf[9])) * .5; } }
        public V3 OnTraversIlk { get { return (P0(rf[8]) + P0(rf[9])) * .5; } }

        static double Hacim(double a) { double s = KOL * Math.Sin(a); return OLU + PIS * (KOL + BIYEL - KOL * Math.Cos(a) - Math.Sqrt(BIYEL * BIYEL - s * s)); }
        static double Yanma(double a) { double u = (a + 12 * Math.PI / 180) / (62 * Math.PI / 180); return u <= 0 ? 0 : u >= 1 ? 1 : 1 - Math.Exp(-5 * u * u * u); }

        /// <summary>Istenen torku (saglam motor icin) yakit miktarina cevirir, basinclari dt boyunca yurutur, krankta kalan torku verir.</summary>
        double MotorHesap(double istek, double dt)
        {
            double w = devir * Math.PI / 30, da = w * dt; if (da <= 0) return 0;
            if (!detay) { double c = 0; for (int i = 0; i < sil; i++) c += silCan[i]; krankAci = (krankAci + da) % (4 * Math.PI); return istek * c / sil; }
            double emme = HAVA * Math.Max(.35, .3 + 2 * istek / 650), Q = (istek + SURT + POMPA[sil]) * 4 * Math.PI / sil / VERIM, is_ = 0;
            int n = Math.Max(1, (int)Math.Ceiling(da / (4 * Math.PI / 180))); double h = da / n, sonum = Math.Exp(-dt * 2);
            for (int i = 0; i < sil; i++)
            {
                double a = (krankAci - ates[i]) % (4 * Math.PI); if (a < 0) a += 4 * Math.PI;
                double p = silBasinc[i], v = Hacim(a), tepe = 0, kacak = (1 - silCan[i]) * 3.5; bool delik = silHal[i] == SilHal.Patlak || silHal[i] == SilHal.Ezik; if (zincirKopuk) kacak = 40;
                double yanO = Yanma(a > 2 * Math.PI ? a - 4 * Math.PI : a);
                for (int k = 0; k < n; k++)
                {
                    double g0 = a; a += h; if (a >= 4 * Math.PI) a -= 4 * Math.PI; double v2 = Hacim(a), p0 = p;
                    if (delik) p = HAVA;
                    else if (a > 2.44 && a < 6.46) p += (HAVA * 1.15 - p) * Math.Min(1, h * 9);          // egzoz acik
                    else if (a >= 6.46 && a < 10.0) p += (emme - p) * Math.Min(1, h * 12);               // emme acik
                    else
                    {
                        if (g0 < 12.2 && a >= 12.2) silYakit[i] = motorOldu ? 0 : Q * (silCan[i] > .3 ? .4 + .6 * silCan[i] : 0);      // kompresyon yoksa atesleyemez
                        double y = Yanma(a > 2 * Math.PI ? a - 4 * Math.PI : a), dq = y - yanO; yanO = y;
                        p *= Math.Pow(v / v2, 1.33); if (dq > 0) p += .33 * silYakit[i] * dq / v2; p += (HAVA - p) * Math.Min(1, kacak * h);
                    }
                    is_ += ((p + p0) * .5 - HAVA) * (v2 - v); v = v2; if (p > tepe) tepe = p;
                }
                silBasinc[i] = p; silTepe[i] = Math.Max(tepe, silTepe[i] * sonum);
            }
            krankAci = (krankAci + da) % (4 * Math.PI);
            // volan bir cevrimin dalgasini duzler
            torkOrt += (is_ / da - torkOrt) * M.Clamp01(dt * Math.Max(6, w / (4 * Math.PI)));
            return istek <= 0 ? 0 : M.Clamp(torkOrt - SURT, -80, istek * 1.25 + 40);
        }

        static double Rasgele(Random r, double a, double b) { return a + (b - a) * r.NextDouble(); }
        public V3 SilindirYer(int i) { V3 o, r, u, f; MotorEksen(out o, out r, out u, out f); return o + u * (.25 * esle.y[2] / .93) + f * (motorKok.z + silZ[i] * motorBoy); }

        /// <summary>Isinma, su, yag, piston dayanimi, ezilme, saft ve aks kopmasi.</summary>
        void MotorDenetle(double dt)
        {
            if (dorseMi) return; SaftDon(dt); if (disVar) return;      // baskasinin arabasi: hasari sahibi bildirir
            V3 mo = MotorOrta(false); double on = V3.Dot((Pn(rf[8]) + Pn(rf[9])) * .5 - mo, ileri) / onMesafe0;
            if (!bolundu)
            {
                double ky = motorKayma0 - V3.Dot(mo - merkez, ileri); motorKayma = Math.Max(motorKayma, MotorArkada ? Math.Abs(ky) : ky);
                if (!MotorArkada) suKacak = Math.Max(suKacak, M.Clamp((.6 - on) * .15, 0, .08)); else suKacak = Math.Max(suKacak, M.Clamp((OnTraversIlk.z - V3.Dot(OnTravers - merkez, ileri) - .12) * .3, 0, .12));      // radyator onde kaldi
                double dik = Math.Abs(V3.Dot(mo - merkez, yukari) - motorDik0); if (dik > .11 || motorKayma > .24) yagKacak = Math.Max(yagKacak, .03 + Math.Max(0, dik - .11) * .5);
                MotorEzDenetle(dt); if (motorKayma > .42) MotorOl(OlayTur.MotorBozuldu);
                SaftBak();
            }
            else saftKopuk = true;
            radyator = Math.Max(0, radyator - suKacak * dt); bool doner = !motorOldu && devir > 200; if (doner) yag = Math.Max(0, yag - yagKacak * dt);

            double oran = doner ? yuk * guc : 0, d7 = doner ? devir / 7000 : 0, asiri = guc / dayGuc;
            // su varken termostat isiyi 90-100 arasinda tutar; su bitince yalniz havaya atilir
            double term = M.Clamp01((isi - 86) / 12), sogut = (radyator * term * 13 * (1 + .6 * M.Clamp01(Math.Abs(hizIleri) / 25)) + .35) * (isi - 30) / 70;
            isi = M.Clamp(isi + dt * ((doner ? 1 : 0) + 6 * oran * d7 * Math.Max(1, asiri) - sogut), 20, 400);
            if (doner && isi > 135 && !conta) { conta = true; suKacak = Math.Max(suKacak, .02); int c = rnd.Next(sil - 1); for (int k = c; k < c + 2; k++) silCan[k] = Math.Min(silCan[k], .62); olaylar.Enqueue(new Olay { tur = OlayTur.ContaYandi, yer = mo, hiz = hiz }); }

            // piston dayanimi: basinc (ya da asiri devirli ayar) sinirin ustundeyse yorulur; cok isinirsa erir
            double hizZor = M.Clamp(maxHiz * 3.6 / dayHiz, 1, 2); hizZor *= hizZor; double top = 0; zorlama = 0;
            for (int i = 0; i < sil; i++)
            {
                if (silHal[i] == SilHal.Saglam)
                {
                    silIsi[i] = M.Move(silIsi[i], isi + (doner ? 60 + 110 * yuk * d7 * asiri * silCan[i] : 0), dt * 70);
                    if (doner)
                    {
                        double z = yuk * asiri * hizZor / (1.45 * silDayan[i] * Math.Sqrt(sag_)), er = (silIsi[i] - 300 * silDayan[i]) / 300; zorlama = Math.Max(zorlama, Math.Max(z, 1 + er));
                        if (z > 1) silCan[i] -= dt * (z - 1) * .45; if (er > 0) silCan[i] -= dt * er * .9; if (isi > 155 + 180 * (silDayan[i] - .9)) silCan[i] -= dt * .3;
                        if (silCan[i] <= .2 + 2.4 * (1.15 - silDayan[i])) SilindirBoz(i, z > 1 ? SilHal.Patlak : SilHal.Erimis);
                    }
                }
                else silIsi[i] = M.Move(silIsi[i], isi, dt * 12);
                top += silCan[i];
            }
            if (doner)
            {
                if (yag < .12) { yatak -= dt * (.02 + .07 * d7); if (yatak <= 0) { kilitli = true; MotorOl(OlayTur.MotorKilitlendi); } }
                if (isi > 215) { kilitli = true; MotorOl(OlayTur.MotorKilitlendi); }
                if (top < 1.7) MotorOl(OlayTur.MotorBozuldu);      // bir silindirle rolantide duramaz
            }
            gucKat = motorOldu ? 0 : top / sil;
        }

        void MotorOl(OlayTur neden) { if (motorOldu) return; motorOldu = true; olaylar.Enqueue(new Olay { tur = neden, yer = MotorOrta(false), hiz = hiz }); }

        void SaftBak()
        {
            if (surus != 0 && !saftKopuk && !MotorArkada)
            {
                double boy = (DifOrta(false) - MotorOrta(false)).Len / saftBoy0; saftEgri = Math.Max(saftEgri, M.Clamp01(Math.Max(0, ortaEzik - .04) * 3.5 + Math.Max(0, Math.Abs(boy - 1) - .03) * 4));
                if (boy < .86 || boy > 1.07 || ortaEzik > .26) { saftKopuk = true; olaylar.Enqueue(new Olay { tur = OlayTur.SaftKoptu, yer = (DifOrta(false) + MotorOrta(false)) * .5, hiz = hiz }); }
            }
            for (int w = 0; w < 4; w++)
            {
                if (aksKopuk[w] || !(surus == 2 || (surus == 1) == (w >= 2))) continue; if (tekerKopuk[w]) { aksKopuk[w] = true; continue; }
                V3 r = tekerC[w] - merkez, l = new V3(V3.Dot(r, sag), V3.Dot(r, yukari), V3.Dot(r, ileri));
                if (tekerC[w].Len > 0 && (l - tekerYer[w]).Len > .30) { aksKopuk[w] = true; olaylar.Enqueue(new Olay { tur = OlayTur.AksKoptu, id = w, yer = tekerC[w], hiz = hiz }); }
            }
        }

        void SilindirBoz(int i, SilHal h)
        {
            silHal[i] = h; silCan[i] = 0; V3 y = SilindirYer(i);
            if (h == SilHal.Patlak) { yagKacak = Math.Max(yagKacak, .04); BlokSisir(i); KaputaVur(i); olaylar.Enqueue(new Olay { tur = OlayTur.PistonPatladi, id = i, yer = y, hiz = hiz }); }
            else olaylar.Enqueue(new Olay { tur = h == SilHal.Erimis ? OlayTur.PistonEridi : OlayTur.PistonEzildi, id = i, yer = y, hiz = hiz });
        }

        /// <summary>Bloktan cikan piston kaputu alttan vurur: ilkinde kilit kirilir, birkacindan sonra kaput ucar.</summary>
        void KaputaVur(int i)
        {
            int kp = MotorKapak; if (!varParca[kp] || kopuk[kp]) return; V3 y = SilindirYer(i); int kacinci = 0; for (int k = 0; k < sil; k++) if (silHal[k] == SilHal.Patlak) kacinci++;
            for (int n = nFrame; n < nn; n++)
            {
                if (part[n] != kp) continue; V3 d = Pn(n) - y; double yan = d.Len, g = Math.Exp(-yan * yan * 3.5) * Rasgele(rnd, 13, 18); vx[n] += yukari.x * g + ileri.x * g * .25; vy[n] += yukari.y * g + ileri.y * g * .25; vz[n] += yukari.z * g + ileri.z * g * .25; hasar[n] += .05 * g / 18;
            }
            for (int b = 0; b < nb; b++) if (bOk[b] && (bg[b] == 200 + kp || bg[b] == 100 + kp && kacinci >= Math.Max(2, sil / 2))) Kop(b);
            if (!kilitAcik[kp]) { kilitAcik[kp] = true; olaylar.Enqueue(new Olay { tur = OlayTur.KilitAcildi, id = kp, yer = y, hiz = hiz }); }
        }
    }
}
