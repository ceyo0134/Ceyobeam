using Ceyobeam.Cekirdek;
using UnityEngine;

namespace Ceyobeam
{
    /// <summary>Butun sesler koddan uretilir: sirali alti silindir motor, lastik, ruzgar, carpma, cam, surtunme.</summary>
    public class Sesler : MonoBehaviour
    {
        AudioSource motor, motorY, lastik, ruzgar, surt; AudioSource[] tek; int ti; AudioClip[] carp; AudioClip cam, patla, kapi; const int HZ = 24000; float gazS, sonCarp; AudioClip motorKlip, ozelKlip; float ozelDevir;
        delegate float Fn(int i, int n);
        static AudioClip Yap(string ad, float sn, Fn f, bool dongu)
        {
            int n = (int)(sn * HZ); float[] d = new float[n]; float en = .001f; for (int i = 0; i < n; i++) { d[i] = f(i, n); en = Mathf.Max(en, Mathf.Abs(d[i])); }
            if (dongu) { int k = n / 12; float[] e = new float[n - k]; for (int i = 0; i < n - k; i++) { e[i] = d[i]; if (i < k) { float t = (float)i / k; e[i] = d[i] * t + d[n - k + i] * (1 - t); } } d = e; n -= k; }
            for (int i = 0; i < n; i++) d[i] = d[i] / en * .9f; AudioClip c = AudioClip.Create(ad, n, 1, HZ, false); c.SetData(d, 0); return c;
        }
        AudioSource K(AudioClip c, bool dongu) { AudioSource s = gameObject.AddComponent<AudioSource>(); s.clip = c; s.loop = dongu; s.playOnAwake = false; s.volume = 0; s.spatialBlend = 0; if (dongu) s.Play(); return s; }

        public void Kur()
        {
            System.Random r = new System.Random(5); Fn beyaz = (i, n) => (float)(r.NextDouble() * 2 - 1);
            // motor: 3000 d/d temel, 6 silindir -> 150 Hz atesleme; tam periyot dongu
            int per = HZ / 25; int nm = per * 4; float[] genl = { .5f, .35f, 1f, .25f, .3f, .75f, .2f, .22f, .45f, .12f, .12f, .28f, .08f, .08f, .16f };
            Fn mt = (i, n) => { float t = i / (float)HZ, s = 0; for (int h = 0; h < genl.Length; h++) s += genl[h] * Mathf.Sin(2 * Mathf.PI * 50 * (h + 1) * .5f * 2 * t + h * h * 1.3f); s *= 1 + .18f * Mathf.Sin(2 * Mathf.PI * 25 * t); return (float)System.Math.Tanh(s * .8f); };
            float[] md = new float[nm]; for (int i = 0; i < nm; i++) md[i] = mt(i, nm) * .8f; AudioClip mc = AudioClip.Create("motor", nm, 1, HZ, false); mc.SetData(md, 0);
            float[] my = new float[nm]; for (int i = 0; i < nm; i++) { float t = i / (float)HZ; float s = 0; for (int h = 6; h < 30; h += 3) s += Mathf.Sin(2 * Mathf.PI * 50 * h * t + h) / (h * .16f); my[i] = (float)System.Math.Tanh(s * .55f) * .6f; } AudioClip myc = AudioClip.Create("motorY", nm, 1, HZ, false); myc.SetData(my, 0);
            motorKlip = mc; motor = K(mc, true); motorY = K(myc, true);
            float b0 = 0, b1 = 0, b2 = 0; lastik = K(Yap("lastik", 1.2f, (i, n) => { float w = beyaz(i, n); b0 += .22f * (w - b0 - b1 * .5f); b1 += .22f * b0; float t = i / (float)HZ; return b0 * .7f + .35f * Mathf.Sin(2 * Mathf.PI * (760 + 40 * Mathf.Sin(t * 31)) * t) * (.6f + .4f * w); }, true), true);
            ruzgar = K(Yap("ruzgar", 2f, (i, n) => { b2 += .06f * (beyaz(i, n) - b2); return b2; }, true), true);
            float s0 = 0, s1 = 0; surt = K(Yap("surt", 1f, (i, n) => { float w = beyaz(i, n); s0 += .5f * (w - s0); s1 += .05f * (s0 - s1); return (s0 - s1) * (.5f + .5f * Mathf.Abs(Mathf.Sin(i * .0031f) * Mathf.Sin(i * .0117f))); }, true), true);
            carp = new AudioClip[4]; for (int c = 0; c < 4; c++) { float l = 0; float f0 = 58 + c * 17; float[] me = { 412 + c * 71, 893 + c * 53, 1541 - c * 88, 2310 + c * 40 }; carp[c] = Yap("carp" + c, .9f, (i, n) => { float t = i / (float)HZ, w = beyaz(i, n); l += .25f * (w - l); float s = l * Mathf.Exp(-t * 9) * 1.5f + Mathf.Sin(2 * Mathf.PI * f0 * t * (1 - t * .3f)) * Mathf.Exp(-t * 11) * 1.3f; foreach (float q in me) s += Mathf.Sin(2 * Mathf.PI * q * t) * Mathf.Exp(-t * (13 + q * .006f)) * .16f; if (t > .06f) s += w * Mathf.Exp(-(t - .06f) * 14) * .35f * (Mathf.Sin(t * 300) > .3f ? 1 : .2f); return s; }, false); }
            cam = Yap("cam", .8f, (i, n) => { float t = i / (float)HZ, s = beyaz(i, n) * Mathf.Exp(-t * 26); for (int k = 0; k < 9; k++) { float tk = t - k * .045f - .01f; if (tk > 0) s += Mathf.Sin(2 * Mathf.PI * (2900 + k * 613 % 3700) * tk) * Mathf.Exp(-tk * 38) * .5f; } return s; }, false);
            float p0 = 0; patla = Yap("patla", .5f, (i, n) => { float t = i / (float)HZ; p0 += .4f * (beyaz(i, n) - p0); return p0 * Mathf.Exp(-t * 22) + Mathf.Sin(2 * Mathf.PI * 90 * t) * Mathf.Exp(-t * 18); }, false);
            float k0 = 0; kapi = Yap("kapi", .35f, (i, n) => { float t = i / (float)HZ; k0 += .15f * (beyaz(i, n) - k0); return k0 * Mathf.Exp(-t * 25) * 2 + Mathf.Sin(2 * Mathf.PI * 130 * t) * Mathf.Exp(-t * 30); }, false);
            tek = new AudioSource[6]; for (int i = 0; i < 6; i++) tek[i] = K(null, false); AudioListener.volume = Ayar.Ses ? 1 : 0;
        }
        /// <summary>Mod arabasinin kendi motor sesi; null ise oyunun sesi.</summary>
        public void MotorSesi(Ses s)
        {
            AudioClip eski = ozelKlip; ozelKlip = null; if (s != null) { ozelKlip = AudioClip.Create("modMotor", s.d.Length, 1, s.hz, false); ozelKlip.SetData(s.d, 0); ozelDevir = (float)s.devir; }
            motor.Stop(); motor.clip = ozelKlip != null ? ozelKlip : motorKlip; motor.loop = true; motor.volume = 0; motor.Play(); if (eski != null) Destroy(eski);
        }
        void Cal(AudioClip c, float v, float p) { AudioSource s = tek[ti = (ti + 1) % tek.Length]; s.clip = c; s.volume = Mathf.Clamp01(v); s.pitch = p; s.Play(); }

        public void Guncelle(Arac a, float dt, float zaman, bool dur)
        {
            float z = Mathf.Lerp(.35f, 1, zaman); gazS = Mathf.Lerp(gazS, (float)a.gosterGaz, dt * 8); float rpm = (float)a.devir, p = Mathf.Max(.12f, rpm / 3000f) * z; bool c = !a.motorOldu && !dur;
            motor.pitch = p; motorY.pitch = p; motor.volume = c ? .20f + .22f * gazS : 0; if (ozelKlip != null) { motor.pitch = Mathf.Clamp(Mathf.Pow(rpm / ozelDevir, .8f), a.motorOldu ? .1f : .35f, 2.8f) * z; motor.volume = c ? .42f + .50f * gazS : 0; }   // kayit cok kalinlasip bozulmasin
            motorY.volume = c && ozelKlip == null ? (.03f + .20f * gazS) * Mathf.Clamp01(rpm / 5000) : 0;
            // bozuk silindir: sirasi gelince motor bosluk verir, ses tekler
            int bz = a.BozukSilindir; if (bz > 0 && c) { float t = Mathf.Repeat(Time.time * Mathf.Clamp(rpm / 120, 4, 22), 1), q = t < bz / (float)a.sil ? .25f : 1; motor.volume *= q; motorY.volume *= q; motor.pitch *= 1 - .05f * bz * (1 - q); }
            float k = 0; for (int w = 0; w < 4; w++) if (a.temas[w] && a.tekerYuzey[w] != 1 && a.tekerYuzey[w] != 2) k = Mathf.Max(k, (float)a.kayma[w]); lastik.volume = dur ? 0 : Mathf.Lerp(lastik.volume, Mathf.Clamp01((k - 1.6f) * .09f) * .5f, dt * 10); lastik.pitch = (.85f + Mathf.Clamp(k * .02f, 0, .4f)) * z;
            float h = (float)a.hiz.Len; ruzgar.volume = dur ? 0 : Mathf.Clamp01(h * h / 3600) * .45f; ruzgar.pitch = (.7f + h * .012f) * z;
            surt.volume = dur ? 0 : Mathf.Lerp(surt.volume, Mathf.Clamp01((float)a.surtunme / 90000) * .6f, dt * 14); surt.pitch = z * (.8f + Mathf.Clamp01(h / 40) * .4f);
        }
        public void Carp(float guc) { if (Time.unscaledTime - sonCarp < .06f) return; sonCarp = Time.unscaledTime; float g = Mathf.Clamp01(Mathf.Log10(guc / 7000f) / 1.1f); Cal(carp[Random.Range(0, 4)], .15f + g * .85f, Random.Range(.85f, 1.1f) * Mathf.Lerp(1.25f, .82f, g)); }
        public void Cam() { Cal(cam, .55f, Random.Range(.85f, 1.2f)); } public void CamDok() { Cal(cam, .22f, Random.Range(1.15f, 1.6f)); } public void Yirtil() { Cal(carp[0], 1, .55f); Cal(carp[2], .9f, .75f); Cal(patla, .7f, .6f); } public void Sark() { Cal(carp[3], .45f, 1.35f); }
        public void Patla() { Cal(patla, .8f, 1); } public void Kapi() { Cal(kapi, .6f, Random.Range(.9f, 1.1f)); }
    }
}
