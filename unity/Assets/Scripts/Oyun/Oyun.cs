using System;
using System.Collections.Generic;
using System.Threading;
using Ceyobeam.Cekirdek;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ceyobeam
{
    /// <summary>Oyunun ana dongusu. Fizik ayri is parcaciginda 2000 Hz calisir, cizim onu beklemez.</summary>
    public class Oyun : MonoBehaviour
    {
        public static Oyun I;
        public Arac arac; public Sehir sehir; public AracGorsel gorsel; public SehirGorsel sehirG; public Kamera kam; public Efektler efekt; public Sesler ses; public Arayuz ui;
        public bool duraklat = true, far; public float zaman = 1, fizikMs; public Func<Girdi> bot; public float botDt;
        public int konum; Light gunes; ReflectionProbe yansima; float yansimaT;
        Thread is_; readonly AutoResetEvent git = new AutoResetEvent(false), bitti = new AutoResetEvent(false); volatile bool son; bool calisiyor; Girdi girdi; double adim; Exception hata; float girdiFren;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Basla() { if (I == null) new GameObject("Oyun").AddComponent<Oyun>(); }

        void Awake()
        {
            I = this; Screen.sleepTimeout = SleepTimeout.NeverSleep; Time.fixedDeltaTime = .02f; Ayar.Uygula();
            gunes = new GameObject("Gunes").AddComponent<Light>(); gunes.type = LightType.Directional; gunes.color = new Color(1, .955f, .87f); gunes.intensity = 1.25f; gunes.transform.rotation = Quaternion.Euler(44, 38, 0); gunes.shadowStrength = .78f; gunes.shadowBias = .04f; gunes.shadowNormalBias = .3f;
            Material gok = new Material(Resources.Load<Shader>("Golge/Gok")); RenderSettings.skybox = gok; RenderSettings.sun = gunes;
            RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = new Color(.52f, .60f, .70f); RenderSettings.ambientEquatorColor = new Color(.46f, .48f, .50f); RenderSettings.ambientGroundColor = new Color(.24f, .23f, .22f);
            kam = new GameObject("Kamera").AddComponent<Kamera>();
            sehir = new Sehir(); sehirG = new GameObject("Sehir").AddComponent<SehirGorsel>(); sehirG.Kur(sehir);
            arac = new Arac(Resources.Load<TextAsset>("bavara").bytes) { zemin = sehir, cisimler = sehir.cisimler };
            gorsel = new GameObject("Bavara M Sport").AddComponent<AracGorsel>(); gorsel.Kur(arac);
            efekt = new GameObject("Efektler").AddComponent<Efektler>(); efekt.Kur(); ses = new GameObject("Sesler").AddComponent<Sesler>(); ses.Kur();
            yansima = new GameObject("Yansima").AddComponent<ReflectionProbe>(); yansima.mode = ReflectionProbeMode.Realtime; yansima.refreshMode = ReflectionProbeRefreshMode.ViaScripting; yansima.timeSlicingMode = ReflectionProbeTimeSlicingMode.IndividualFaces; yansima.resolution = 128; yansima.size = Vector3.one * 5000; yansima.nearClipPlane = 2.8f; yansima.farClipPlane = 300; yansima.hdr = false; yansima.boxProjection = false; yansima.importance = 1;
            ui = new GameObject("Arayuz").AddComponent<Arayuz>(); ui.Kur(this);
            Isinla(0); GrafikDegisti(Ayar.Grafik);
            is_ = new Thread(Isci) { IsBackground = true, Priority = System.Threading.ThreadPriority.AboveNormal, Name = "Fizik" }; is_.Start();
        }

        public void GrafikDegisti(int g)
        {
            if (kam == null) return; kam.cam.farClipPlane = Ayar.Uzak; if (gunes != null) gunes.shadows = g == 0 ? LightShadows.None : g == 1 ? LightShadows.Hard : LightShadows.Soft;
            if (yansima != null) { yansima.resolution = g == 2 ? 256 : 128; yansimaT = 0; }
            if (sehirG != null && arac != null) sehirG.HepsiniGizle(AracGorsel.U(arac.merkez));
        }

        void Isci()
        {
            System.Diagnostics.Stopwatch s = new System.Diagnostics.Stopwatch();
            while (true) { git.WaitOne(); if (son) return; try { s.Restart(); arac.Ilerlet(adim, girdi); fizikMs = Mathf.Lerp(fizikMs, (float)s.Elapsed.TotalMilliseconds, .1f); } catch (Exception e) { hata = e; } bitti.Set(); }
        }
        void Bekle() { if (calisiyor) { bitti.WaitOne(); calisiyor = false; if (hata != null) { Debug.LogException(hata); hata = null; arac.Sifirla(arac.merkez, 0); } } }
        void OnDestroy() { Bekle(); son = true; git.Set(); }
        void OnApplicationPause(bool d) { if (d && ui != null && !duraklat && bot == null) ui.Menu(true); }

        double YerY(double x, double z) { double h; V3 n; int yz; sehir.Zemin(x, z, out h, out n, out yz); return h; }
        public void Isinla(int k) { Bekle(); konum = k; double[] d = sehir.noktalar[k].Value; arac.Sifirla(new V3(d[0], YerY(d[0], d[2]) + d[1], d[2]), d[3]); efekt.Temizle(); kam.Ziplat(); sehirG.HepsiniGizle(AracGorsel.U(arac.merkez)); yansimaT = 0; }
        /// <summary>Araci oldugu yerde tamir eder; bir seyin icindeyse son baslangic noktasina doner.</summary>
        public void Sifirla()
        {
            Bekle(); V3 m = arac.merkez, f = arac.ileri; double yaw = Math.Atan2(f.x, f.z), y = YerY(m.x, m.z);
            if (Math.Abs(m.x) > 860 || Math.Abs(m.z) > 860) { Isinla(konum); return; }
            List<Cisim> l = new List<Cisim>(); V3 en = m; bool bos = false;
            for (int hal = 0; hal < 14 && !bos; hal++) for (int q = 0; q < (hal == 0 ? 1 : 12) && !bos; q++)
                {
                    double a = q * Math.PI / 6, x = m.x + Math.Cos(a) * hal * 1.2, z = m.z + Math.Sin(a) * hal * 1.2; sehir.cisimler.Bul(x - 2.6, x + 2.6, -100, z - 2.6, z + 2.6, l); bos = true;
                    foreach (Cisim c in l) { bool alcak = !c.silindir && c.ey.y > .98 && c.maxy < YerY(x, z) + .3; if (!alcak && !(c.silindir && c.dayanim > 0 && c.dayanim < 5000)) { bos = false; break; } }
                    if (bos) en = new V3(x, 0, z);
                }
            if (!bos) { Isinla(konum); return; }
            y = YerY(en.x, en.z); sehir.cisimler.Bul(en.x - 2.5, en.x + 2.5, -100, en.z - 2.5, en.z + 2.5, l); foreach (Cisim c in l) if (!c.silindir && c.maxy < y + .3) y = Math.Max(y, c.maxy);
            arac.Sifirla(new V3(en.x, y + .03, en.z), yaw); kam.Ziplat(); ses.Kapi();
        }
        public void Duzelt() { Bekle(); arac.Duzelt(); }
        public void HaritaOnar() { Bekle(); sehirG.Onar(); }

        static readonly string[] ParcaAd = { "", "Kaput", "Ön tampon", "Arka tampon", "Bagaj kapağı", "Sol ön kapı", "Sağ ön kapı", "Sol arka kapı", "Sağ arka kapı", "Sol ayna", "Sağ ayna", "Sol çamurluk", "Sağ çamurluk" };
        static readonly string[] TekerAd = { "Sol ön", "Sağ ön", "Sol arka", "Sağ arka" };
        public readonly Dictionary<string, int> sayac = new Dictionary<string, int>();

        void Olaylar()
        {
            while (arac.olaylar.Count > 0)
            {
                Olay o = arac.olaylar.Dequeue(); Vector3 y = AracGorsel.U(o.yer), v = AracGorsel.U(o.hiz); string k = o.tur.ToString(); int s; sayac.TryGetValue(k, out s); sayac[k] = s + 1;
                switch (o.tur)
                {
                    case OlayTur.Carpma: efekt.Carp(y, v, (float)o.guc); ses.Carp((float)o.guc); kam.Sars(Mathf.Clamp01((float)o.guc / 220000)); break;
                    case OlayTur.CamCatladi: ses.Cam(); break;
                    case OlayTur.CamKirildi: efekt.Cam(y, v, Ayar.Grafik == 0 ? 45 : 90, o.id <= 2 ? .65f : .15f); ses.Cam(); break;
                    case OlayTur.FarKirildi: efekt.Cam(y, v, 22, .25f); ses.Cam(); break;
                    case OlayTur.ParcaKoptu: ui.Bildir(ParcaAd[o.id] + " koptu!"); ses.Kapi(); break;
                    case OlayTur.KilitAcildi: ui.Bildir(ParcaAd[o.id] + (o.id == 1 || o.id == 4 ? " açıldı" : " kilidi kırıldı")); ses.Kapi(); break;
                    case OlayTur.TekerKoptu: ui.Bildir(TekerAd[o.id] + " tekerlek koptu!"); ses.Patla(); break;
                    case OlayTur.LastikPatladi: ui.Bildir(TekerAd[o.id] + " lastik patladı!"); ses.Patla(); break;
                    case OlayTur.MotorBozuldu: ui.Bildir("Motor durdu!"); break;
                    case OlayTur.DirekKirildi: sehirG.Devir(o.id, v, y); break;
                }
            }
        }

        void Update()
        {
            Bekle();
            float dt = bot != null && botDt > 0 ? botDt : Mathf.Min(Time.unscaledDeltaTime, .05f);
            ui.Oku(); girdi = bot != null ? bot() : ui.girdi; arac.destek = Ayar.Destek; Olaylar();
            gorsel.Guncelle(arac, arac.vites == 0 ? (float)girdi.gaz : (float)girdi.fren, arac.vites == 0, far);
            float oz = duraklat ? 0 : zaman; if (Time.timeScale != oz) Time.timeScale = oz;
            if (!duraklat) efekt.Guncelle(arac, dt * zaman);
            ses.Guncelle(arac, dt, zaman, duraklat); kam.Guncelle(arac, sehir, dt); sehirG.Gizle(kam.transform.position); ui.Guncelle(arac, dt);
            yansimaT -= dt; if (yansimaT < 0) { yansima.transform.position = AracGorsel.U(arac.merkez) + Vector3.up * 1.1f; yansima.RenderProbe(); yansimaT = Ayar.Grafik == 2 ? .8f : Ayar.Grafik == 1 ? 3 : 12; }
            if (!duraklat) { adim = dt * zaman; calisiyor = true; git.Set(); }
        }
    }
}
