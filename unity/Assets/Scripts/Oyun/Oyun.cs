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
            I = this; Screen.sleepTimeout = SleepTimeout.NeverSleep; Time.fixedDeltaTime = .02f; Ayar.TamEkran(); Ayar.Uygula();
            gunes = new GameObject("Gunes").AddComponent<Light>(); gunes.type = LightType.Directional; gunes.color = new Color(1, .955f, .87f); gunes.intensity = 1.55f; gunes.transform.rotation = Quaternion.Euler(44, 38, 0); gunes.shadowStrength = .78f; gunes.shadowBias = .04f; gunes.shadowNormalBias = .3f;
            Material gok = new Material(Resources.Load<Shader>("Golge/Gok")); RenderSettings.skybox = gok; RenderSettings.sun = gunes;
            RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = new Color(.66f, .74f, .84f); RenderSettings.ambientEquatorColor = new Color(.58f, .60f, .62f); RenderSettings.ambientGroundColor = new Color(.32f, .31f, .29f);
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom; RenderSettings.customReflectionTexture = Yansit();
            kam = new GameObject("Kamera").AddComponent<Kamera>();
            sehir = new Sehir(); sehirG = new GameObject("Sehir").AddComponent<SehirGorsel>(); sehirG.Kur(sehir);
            BavaraKur();
            efekt = new GameObject("Efektler").AddComponent<Efektler>(); efekt.Kur(); ses = new GameObject("Sesler").AddComponent<Sesler>(); ses.Kur();
            yansima = new GameObject("Yansima").AddComponent<ReflectionProbe>(); yansima.mode = ReflectionProbeMode.Realtime; yansima.refreshMode = ReflectionProbeRefreshMode.ViaScripting; yansima.timeSlicingMode = ReflectionProbeTimeSlicingMode.IndividualFaces; yansima.resolution = 128; yansima.size = Vector3.one * 5000; yansima.nearClipPlane = 2.8f; yansima.farClipPlane = 300; yansima.hdr = false; yansima.boxProjection = false; yansima.importance = 1;
            ui = new GameObject("Arayuz").AddComponent<Arayuz>(); ui.Kur(this);
            Isinla(0); GrafikDegisti(Ayar.Grafik);
            string ya = Modlar.Yarim, ak = Modlar.Aktif; if (ya != "") { Modlar.Yarim = ""; Modlar.Aktif = ""; ui.ModMesaj("\"" + ya + "\" açılırken oyun kapanmış. Bavara ile devam ediliyor.", true); } else if (ak != "" && Modlar.Var(ak)) AracSec(ak);
            is_ = new Thread(Isci) { IsBackground = true, Priority = System.Threading.ThreadPriority.AboveNormal, Name = "Fizik" }; is_.Start();
            Invoke("Cubuk", 1); Invoke("Cubuk", 4);
            Debug.Log("CEYOBEAM_HAZIR " + SystemInfo.graphicsDeviceName + " " + Screen.width + "x" + Screen.height);
        }

        public void GrafikDegisti(int g)
        {
            if (kam == null) return; kam.cam.farClipPlane = Ayar.Uzak; if (gunes != null) gunes.shadows = g == 0 ? LightShadows.None : g == 1 ? LightShadows.Hard : LightShadows.Soft;
            if (yansima != null) { yansima.resolution = g == 2 ? 256 : 128; yansimaT = 0; }
            if (sehirG != null && arac != null) sehirG.HepsiniGizle(AracGorsel.U(arac.merkez));
        }

        // Dusuk ayarda da boya parlasin: gokyuzu + bina siluetinden kucuk hazir yansima
        static Cubemap Yansit()
        {
            const int N = 64; Cubemap c = new Cubemap(N, TextureFormat.RGBA32, true) { name = "yansima" }; Vector3 g = new Vector3(-.5f, .7f, -.5f).normalized;
            for (int f = 0; f < 6; f++) for (int j = 0; j < N; j++) for (int i = 0; i < N; i++)
                    {
                        float a = (i + .5f) / N * 2 - 1, b = 1 - (j + .5f) / N * 2; Vector3 d = f == 0 ? new Vector3(1, b, -a) : f == 1 ? new Vector3(-1, b, a) : f == 2 ? new Vector3(a, 1, -b) : f == 3 ? new Vector3(a, -1, b) : f == 4 ? new Vector3(a, b, 1) : new Vector3(-a, b, -1); d.Normalize();
                        float az = Mathf.Atan2(d.x, d.z) * 7, bina = .10f + .16f * Mathf.PerlinNoise(Mathf.Floor(az) * 3.7f + 9, 2.3f); Color k = d.y < -.01f ? new Color(.20f, .20f, .21f) : d.y < bina ? new Color(.34f, .35f, .37f) * (.7f + .6f * Mathf.PerlinNoise(Mathf.Floor(az) * 1.9f, 8)) : Color.Lerp(new Color(.80f, .87f, .94f), new Color(.30f, .50f, .80f), Mathf.Pow(d.y, .6f));
                        k += new Color(1, .95f, .85f) * Mathf.Pow(Mathf.Clamp01(Vector3.Dot(d, g)), 60) * .8f; k.a = 1; c.SetPixel((CubemapFace)f, i, j, k);
                    }
            c.Apply(true); c.SmoothEdges(2); c.Apply(true); return c;
        }

        // ------------------------------------------------------------ araba secimi ve modlar
        public string aracAd = ""; public AracAyar ayar; public Modlar.Is yukleme; int yarimKare;
        void BavaraKur() { arac = new Arac(Resources.Load<TextAsset>("bavara").bytes) { zemin = sehir, cisimler = sehir.cisimler }; gorsel = new GameObject("Bavara M Sport").AddComponent<AracGorsel>(); gorsel.Kur(arac); aracAd = ""; ayar = Modlar.AyarAl(""); arac.AyarUygula(ayar); if (ses != null) ses.MotorSesi(null); }
        public void AracSec(string ad) { if (yukleme != null) return; if (ad == "") { if (aracAd != "") { Bekle(); Destroy(gorsel.gameObject); BavaraKur(); Isinla(konum); Resources.UnloadUnusedAssets(); } Modlar.Aktif = ""; ui.ModMesaj(Modlar.BAVARA + " seçildi.", false); return; } Baslat(Modlar.Yukle(ad)); }
        void Baslat(Modlar.Is s) { yukleme = s; Modlar.Yarim = s.ad; ui.ModMesaj(s.ad + " yükleniyor...", false); }
        /// <summary>Android dosya secicisi bitince Java tarafindan cagrilir.</summary>
        public void DosyaGeldi(string s)
        {
            string[] p = s.Split('|'); if (p[0] == "IPTAL") { ui.ModMesaj("Dosya seçilmedi.", false); return; } if (p[0] != "OK" || p.Length < 3) { ui.ModMesaj("Dosya alınamadı: " + (p.Length > 1 ? p[1] : ""), true); return; }
            if (yukleme != null) return; try { string ad = Modlar.AdBul(p[1]); Baslat(Modlar.Yukle(ad, p[2])); } catch (ModHata e) { ui.ModMesaj(e.Message, true); }
        }
        public void PaketYazildi(string s) { string[] p = s.Split('|'); if (p[0] == "OK") ui.ModMesaj("Kaydedildi: İndirilenler > Ceyobeam > " + p[1] + ".  Bunu ve 3D modeli yapay zekâya at.", false); else ui.ModMesaj(p[0] == "IPTAL" ? "Kaydedilmedi." : "Kaydedilemedi: " + (p.Length > 1 ? p[1] : ""), true); }
        public void AyarDegisti() { Modlar.AyarYaz(aracAd, ayar); Bekle(); arac.AyarUygula(ayar); Isinla(konum); }

        void ModBak()
        {
            if (yarimKare > 0 && --yarimKare == 0) Modlar.Yarim = "";                      // mod birkac kare sorunsuz cizildi
            if (yukleme == null || !yukleme.bitti) return; Modlar.Is s = yukleme; yukleme = null;
            if (s.hata != null) { Modlar.Yarim = ""; ui.ModMesaj(s.hata, true); if (Modlar.Aktif == s.ad) Modlar.Aktif = aracAd; return; }
            AracGorsel g = null;
            try
            {
                g = new GameObject(s.ad).AddComponent<AracGorsel>(); g.Kur(s.arac, s.model);
                if (s.yeni && !s.guncel) PlayerPrefs.DeleteKey("ayar:" + s.ad); Destroy(gorsel.gameObject); gorsel = g; arac = s.arac; arac.saglamTeker = true; arac.zemin = sehir; arac.cisimler = sehir.cisimler; aracAd = s.ad; ses.MotorSesi(s.model.ses); ayar = Modlar.AyarAl(s.ad); arac.AyarUygula(ayar); Isinla(konum); Modlar.Aktif = s.ad; yarimKare = 40;
                ui.ModMesaj(s.ad + (s.guncel ? " güncellendi" : " hazır") + (s.model.ses != null ? " (kendi motor sesiyle)." : ".") + (s.uyari != "" ? "  " + s.uyari : ""), false); Resources.UnloadUnusedAssets();
            }
            catch (Exception e) { Debug.LogWarning("mod gorseli: " + e); if (g != null && g != gorsel) Destroy(g.gameObject); Modlar.Yarim = ""; ui.ModMesaj("Mod çizilemedi: " + e.Message, true); }
        }

        void Isci()
        {
            System.Diagnostics.Stopwatch s = new System.Diagnostics.Stopwatch();
            while (true) { git.WaitOne(); if (son) return; try { s.Restart(); arac.Ilerlet(adim, girdi); fizikMs = Mathf.Lerp(fizikMs, (float)s.Elapsed.TotalMilliseconds, .1f); } catch (Exception e) { hata = e; } bitti.Set(); }
        }
        void Bekle() { if (calisiyor) { bitti.WaitOne(); calisiyor = false; if (hata != null) { Debug.LogException(hata); hata = null; arac.Sifirla(arac.merkez, 0); } } }
        void OnDestroy() { Bekle(); son = true; git.Set(); }
        void Cubuk() { Ayar.TamEkran(); }
        void OnApplicationFocus(bool v) { if (v) Ayar.TamEkran(); }
        void OnApplicationPause(bool d) { if (d && ui != null && !duraklat && bot == null) ui.Menu(true); }

        double YerY(double x, double z) { double h; V3 n; int yz; sehir.Zemin(x, z, out h, out n, out yz); return h; }
        public void Isinla(int k) { Bekle(); konum = k; double[] d = sehir.noktalar[k].Value; arac.Sifirla(new V3(d[0], YerY(d[0], d[2]) + d[1], d[2]), d[3]); efekt.Temizle(); kam.Ziplat(); sehirG.HepsiniGizle(AracGorsel.U(arac.merkez)); yansimaT = 0; }
        /// <summary>Araci oldugu yerde tamir eder; bir seyin icindeyse son baslangic noktasina doner.</summary>
        public void Sifirla()
        {
            Bekle(); V3 m = arac.merkez, f = arac.ileri; double yaw = Math.Atan2(f.x, f.z), y = YerY(m.x, m.z);
            if (Math.Abs(m.x) > 860 || Math.Abs(m.z) > 860) { Isinla(konum); return; }
            List<Cisim> l = new List<Cisim>(); V3 en = m; bool bos = false; double yari = Math.Max(2.6, arac.Boy * .5 + .2);
            for (int hal = 0; hal < 14 && !bos; hal++) for (int q = 0; q < (hal == 0 ? 1 : 12) && !bos; q++)
                {
                    double a = q * Math.PI / 6, x = m.x + Math.Cos(a) * hal * 1.2, z = m.z + Math.Sin(a) * hal * 1.2; sehir.cisimler.Bul(x - yari, x + yari, -100, z - yari, z + yari, l); bos = true;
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
                    case OlayTur.CamKirildi: efekt.Cam(y, v, Ayar.Grafik == 0 ? 14 : 28, o.id <= 2 ? .65f : .15f); ses.Cam(); break;
                    case OlayTur.CamDokuldu: efekt.Cam(y, v, Ayar.Grafik == 0 ? 8 : 16, o.id <= 2 ? .6f : .2f); ses.CamDok(); break;
                    case OlayTur.Sarkti: ui.Bildir(ParcaAd[o.id] + " sarkıyor!"); ses.Sark(); break;
                    case OlayTur.Bolundu: ui.Bildir("ARABA İKİYE BÖLÜNDÜ!"); ses.Yirtil(); efekt.Carp(y, v, 200000); kam.Sars(1); break;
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
            Bekle(); ModBak();
            float dt = bot != null && botDt > 0 ? botDt : Mathf.Min(Time.unscaledDeltaTime, .05f);
            ui.Oku(); girdi = bot != null ? bot() : ui.girdi; arac.destek = Ayar.Destek; Olaylar();
            gorsel.Guncelle(arac, arac.vites == 0 ? (float)girdi.gaz : (float)girdi.fren, arac.vites == 0, far);
            float oz = duraklat ? 0 : zaman; if (Time.timeScale != oz) Time.timeScale = oz;
            if (!duraklat) efekt.Guncelle(arac, dt * zaman);
            ses.Guncelle(arac, dt, zaman, duraklat); gorsel.CamKoyu(kam.mod == 3); kam.Guncelle(arac, sehir, dt); sehirG.Gizle(kam.transform.position); ui.Guncelle(arac, dt);
            yansimaT -= dt; if (yansimaT < 0) { yansima.transform.position = AracGorsel.U(arac.merkez) + Vector3.up * 1.1f; yansima.RenderProbe(); yansimaT = Ayar.Grafik == 2 ? .8f : Ayar.Grafik == 1 ? 3 : 12; }
            if (!duraklat) { adim = dt * zaman; calisiyor = true; git.Set(); }
        }
    }
}
