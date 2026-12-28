using System;
using System.Collections;
using System.IO;
using Ceyobeam.Cekirdek;
using UnityEngine;

namespace Ceyobeam
{
    /// <summary>"-film sahne -shotdir klasor": tanitim filminin karelerini sabit 30 kare/sn ile tek tek ceker. Ekranda dugme yoktur.</summary>
    public partial class Film : MonoBehaviour
    {
        Oyun o; string dir; int no; Girdi g; Func<float, Kare> cek; float t; const float DT = 1 / 24f; int sira, bas, son_ = 99999;
        struct Kare { public Vector3 yer, bak; public float fov; public Kare(Vector3 y, Vector3 b, float f) { yer = y; bak = b; fov = f; } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Basla()
        {
            string[] a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-film"), d = Array.IndexOf(a, "-shotdir"); if (i < 0 || d < 0) return;
            Film f = new GameObject("Film").AddComponent<Film>(); f.dir = a[d + 1]; f.sahne = a[i + 1]; Directory.CreateDirectory(f.dir);
        }
        string sahne;
        /// <summary>Arabanin bu karede cizilen durusu. Fizik ayri is parcaciginda yururken okunursa araba kameraya gore titrer; o yuzden fizik baslamadan saklanir.</summary>
        public static Action kare; Vector3 pM, pS, pU, pF, pH;
        void Poz() { Arac a = o.arac; pM = AracGorsel.U(a.merkez); pS = AracGorsel.U(a.sag); pU = AracGorsel.U(a.yukari); pF = AracGorsel.U(a.ileri); pH = AracGorsel.U(a.hiz); }
        void OnDestroy() { kare = null; }
        Vector3 Yer(float r, float u, float f) { return pM + pS * r + pU * u + pF * f; }
        static float Yum(float x) { x = Mathf.Clamp01(x); return x * x * x * (x * (x * 6 - 15) + 10); }
        void LateUpdate()
        {
            if (toplan) Toplan(); if (cek == null) return; Kare k = cek(t); Transform c = o.kam.transform; c.SetPositionAndRotation(k.yer, Quaternion.LookRotation(k.bak - k.yer)); o.kam.cam.fieldOfView = k.fov; o.kam.cam.nearClipPlane = .1f; foreach (Camera q in c.GetComponentsInChildren<Camera>()) q.fieldOfView = k.fov; o.sehirG.Gizle(k.yer);
        }
        IEnumerator Cek(int kare, Action<int> her = null)
        {
            if (canli) { for (float s = 0, d = kare / 30f; s < d; s += Adim) { t = s / d; yield return null; } yield break; }
            kare = Mathf.RoundToInt(kare * DT * 30); for (int i = 0; i < kare; i++)
            {
                t = kare > 1 ? i / (float)(kare - 1) : 0; if (true) { if (her != null) her(i); yield return Cek1(t); continue; } if (her != null) her(i); yield return new WaitForEndOfFrame();
                Texture2D x = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false); x.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0); x.Apply(false); File.WriteAllBytes(Path.Combine(dir, "k" + (no++).ToString("00000") + ".jpg"), x.EncodeToJPG(95)); Destroy(x); yield return null;
            }
        }
        IEnumerator Bekle(int kare) { for (int i = 0; i < kare; i++) yield return null; }
        void Koy(double x, double z, double yaw, double kmh) { o.Isinla(o.konum); double h; V3 n; int yz; o.sehir.Zemin(x, z, out h, out n, out yz); o.arac.Sifirla(new V3(x, h, z), yaw, kmh / 3.6); Poz(); }
        void Arayuz(bool v) { o.ui.GetComponent<Canvas>().enabled = v; }
        IEnumerator Yukle(string ad, string kaynak) { string y = Path.Combine(dir, ad + ".cybem"); File.WriteAllBytes(y, Resources.Load<TextAsset>(kaynak).bytes); o.DosyaGeldi("OK|" + ad + ".cybem|" + y); for (int i = 0; i < 9000 && o.yukleme != null; i++) yield return null; yield return Bekle(3); File.Delete(y); }

        IEnumerator Start()
        {
            if (canli) yield break; o = Oyun.I; while (o == null || o.ui == null) { yield return null; o = Oyun.I; }
            Time.captureFramerate = 24; o.botDt = DT; o.bot = () => g; Poz(); kare = Poz; { string[] a = Environment.GetCommandLineArgs(); int q = Array.IndexOf(a, "-aralik"); if (q > 0) { bas = int.Parse(a[q + 1]); son_ = int.Parse(a[q + 2]); } } Ayar.Grafik = 2; QualitySettings.antiAliasing = 4; yield return Bekle(5); o.ui.Menu(false); Arayuz(false); g = new Girdi { elFreni = 1 }; o.zaman = 1;
            UnityEngine.Random.InitState(7); float[] bol = { 0, 3.2f, 5.1f, 7.3f, 9.8f, 11.55f, 13.2f, 16, 18.05f, 19.55f, 22.3f }; int bn; if (int.TryParse(sahne, out bn) && bn >= 11 && bn <= 20) yield return ToplanFilm(bol[bn - 11], bol[bn - 10]); else if (sahne == "21") yield return Yol(); else if (sahne == "22") yield return Carp();
            else if (sahne == "1")
            {   // duran araba, kamera yaklasir; kaput acilir, motor gorunur; rontgen
                o.Isinla(0); cek = s => new Kare(Yer(3, .6f, 9), Yer(0, .7f, 0), 45); yield return Bekle(40);
                cek = s => { float q = Yum(s); return new Kare(Vector3.Lerp(Yer(5.2f, .45f, 11), Yer(2.5f, .85f, 4.6f), q), Yer(0, .62f, Mathf.Lerp(0, .9f, q)), Mathf.Lerp(38, 44, q)); }; yield return Cek(135);
                cek = s => { float q = Yum(s); return new Kare(Vector3.Lerp(Yer(2.1f, 1.75f, 4.3f), Yer(.75f, 1.85f, 3.35f), q), Yer(0, .72f, 1.45f), 44); }; yield return Cek(115, i => { if (i == 8) o.KaputTus(); });
                o.KaputTus(); yield return Bekle(70); o.kam.rontgen = 1;
                cek = s => { float q = Yum(s); return new Kare(Vector3.Lerp(Yer(-4.6f, 1.0f, .6f), Yer(-1.95f, .78f, 1.55f), q), Yer(0, .60f, Mathf.Lerp(.4f, 1.25f, q)), 42); }; yield return Cek(110);
            }
            else if (sahne == "2")
            {   // uzaktan kosup duvara carpma: yaklasinca agir cekim, motor acik
                Koy(0, -610, Math.PI, 0); o.kam.rontgen = 1; g = new Girdi { elFreni = 1 }; cek = s => new Kare(new Vector3(-3.4f, .55f, -617), Yer(0, .6f, 0), 40); yield return Bekle(25); g = new Girdi { gaz = 1 };
                cek = s => new Kare(new Vector3(-3.4f, .55f, -619), Yer(0, .65f, .4f), 46); yield return Cek(58);
                cek = s => { float q = Yum(s); return new Kare(Vector3.Lerp(Yer(6.2f, 1.5f, -2.0f), Yer(3.9f, 1.05f, 1.3f), q), Yer(0, .62f, Mathf.Lerp(.3f, 1.0f, q)), 46); };
                int say = 0; while (say++ < 90 && o.arac.merkez.z > -674) yield return Cek1(say / 75f);
                // son metreler: zaman yavaslar
                Vector3 y0 = o.kam.transform.position, b0 = Yer(0, .62f, 1.0f); float gec = 0; bool degdi = false; int son = 0; cek = s => { float q = Yum(gec); Vector3 m = Yer(0, .64f, 1.25f); m.z = Mathf.Max(m.z, -688.2f); return new Kare(Vector3.Lerp(Yer(3.9f, 1.05f, 1.3f), new Vector3(3.3f, 1.12f, -686.3f), q) + Titre(son), m, Mathf.Lerp(46, 40, q)); };
                for (int i = 0; i < 330 && son < 190; i++)
                {
                    float d = (float)o.arac.merkez.z + 688.5f - 2.36f; if (d < .06f) degdi = true; if (degdi) son++; o.zaman = degdi ? (son < 125 ? .045f : Mathf.Lerp(.045f, .22f, (son - 125) / 65f)) : Mathf.Lerp(.05f, 1, Mathf.Clamp01((d - .3f) / 10)); if (d < 9) gec = Mathf.Min(1, gec + 1 / 60f); g = new Girdi { gaz = degdi ? 0 : 1 }; yield return Cek1(0);
                }
                // sonuc: normal hiz, genis aci, kabuk gorunur
                o.kam.rontgen = 0; o.zaman = .5f; Vector3 c0 = AracGorsel.U(o.arac.merkez); cek = s => { float q = Yum(s); return new Kare(c0 + Vector3.Lerp(new Vector3(5.2f, 1.7f, 3.2f), new Vector3(6.6f, 2.3f, 5.2f), q), Yer(0, .6f, .8f), 46); }; yield return Cek(100, i => { if (i == 30) o.zaman = 1; });
            }
            else if (sahne == "3")
            {   // tir: dorse ayri doner
                yield return Yukle("Ceyo Tir", "Mod/ornektir"); Koy(-14, -470, Math.PI, 34); g = new Girdi { gaz = .5, direksiyon = 0 }; Vector3 m0 = Vector3.zero; cek = s => new Kare(Yer(9, 6, 10), Yer(0, 1.4f, -4), 50); yield return Bekle(35);
                cek = s => { float q = Yum(s); Vector3 m = AracGorsel.U(o.arac.merkez * .55 + o.arac.dorse.merkez * .45); return new Kare(m + Quaternion.Euler(0, Mathf.Lerp(-35, 40, q), 0) * new Vector3(-13, Mathf.Lerp(3.4f, 9.5f, q), -9), m + Vector3.up * 1.2f, 50); }; yield return Cek(135, i => { g = new Girdi { gaz = .55, direksiyon = i < 12 ? 0 : .8 }; });
            }
            else
            {   // mod sayfasi ve modun kendi motoru
                yield return Yukle("Ceyo Tir", "Mod/ornektir"); yield return Yukle("Mavi Bavara", "Mod/ornek"); o.Isinla(0); g = new Girdi { elFreni = 1 }; cek = s => new Kare(Yer(3.6f, 1.1f, 6), Yer(0, .7f, 0), 44); yield return Bekle(30); o.ui.Menu(true); o.ui.Bas("modlar"); Arayuz(true); yield return Bekle(5); yield return Cek(85);
                o.ui.Menu(false); Arayuz(false); o.kam.rontgen = 0; cek = s => { float a = Mathf.Lerp(-25, 35, Yum(s)) * Mathf.Deg2Rad, r = Mathf.Lerp(6.6f, 5.2f, Yum(s)); return new Kare(Yer(Mathf.Cos(a) * r, 1.15f, Mathf.Sin(a) * r), Yer(0, .62f, .3f), 44); }; yield return Cek(130, i => { if (i == 50) o.kam.rontgen = 1; });
            }
            File.WriteAllText(Path.Combine(dir, "bitti.txt"), no + " kare"); Application.Quit(0);
        }
        IEnumerator Cek1(float s) { t = Mathf.Clamp01(s); int n = sira++; if (!canli) { if (n >= son_) { File.WriteAllText(Path.Combine(dir, "bitti.txt"), no + " kare"); Application.Quit(0); yield break; } bool ciz = n >= bas; if (o.kam.cam.enabled != ciz) o.kam.cam.enabled = ciz; if (!ciz) { yield return new WaitForEndOfFrame(); GeriAl(); yield return null; yield break; } } yield return new WaitForEndOfFrame(); if (canli) { GeriAl(); yield return null; yield break; } Texture2D x = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false); x.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0); x.Apply(false); File.WriteAllBytes(Path.Combine(dir, "k" + (no++).ToString("00000") + ".jpg"), x.EncodeToJPG(95)); Destroy(x); GeriAl(); yield return null; }
        static Vector3 Titre(int k) { if (k <= 0 || k > 60) return Vector3.zero; float g = Mathf.Exp(-k * .07f) * .05f; return new Vector3(Mathf.Sin(k * 2.1f), Mathf.Cos(k * 2.7f), 0) * g; }
    }
}
