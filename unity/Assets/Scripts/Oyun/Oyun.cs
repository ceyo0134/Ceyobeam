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
        public Arac arac; public Sehir sehir; public AracGorsel gorsel; public SehirGorsel sehirG; public Kamera kam; public Efektler efekt; public Sesler ses; public Arayuz ui; public Online online;
        public bool duraklat = true, far; public float zaman = 1, fizikMs; public Func<Girdi> bot; public float botDt;
        /// <summary>Haritadaki bir araba. Surulen araba da bu listededir.</summary>
        public class Araba { public string ad; public Arac a; public AracGorsel g; public AracAyar ayar; public Ses ses; public V3 yer; public double yaw; public bool cizildi, uzak; public MotorGorsel mg; public ModOku model; public Araba bas; }      // bas: dorse ise cekicisi
        public readonly List<Araba> arabalar = new List<Araba>(); public Araba su; readonly Filo filo = new Filo(); public const int ENCOK = 6; public int durus;      // durus: 0 yan, 1 karsi, 2 ayni yon
        public int konum; public Light gunes; public ReflectionProbe yansima; float yansimaT;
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
            kam = new GameObject("Kamera").AddComponent<Kamera>(); kam.gameObject.AddComponent<YolYansima>();
            sehir = new Sehir(); sehirG = new GameObject("Sehir").AddComponent<SehirGorsel>(); sehirG.Kur(sehir);
            BavaraKur();
            efekt = new GameObject("Efektler").AddComponent<Efektler>(); efekt.Kur(); ses = new GameObject("Sesler").AddComponent<Sesler>(); ses.Kur();
            yansima = new GameObject("Yansima").AddComponent<ReflectionProbe>(); yansima.mode = ReflectionProbeMode.Realtime; yansima.refreshMode = ReflectionProbeRefreshMode.ViaScripting; yansima.timeSlicingMode = ReflectionProbeTimeSlicingMode.IndividualFaces; yansima.resolution = 128; yansima.size = Vector3.one * 5000; yansima.nearClipPlane = 2.8f; yansima.farClipPlane = 300; yansima.hdr = false; yansima.boxProjection = false; yansima.importance = 1;
            online = new GameObject("Online").AddComponent<Online>(); online.Kur(this);
            ui = new GameObject("Arayuz").AddComponent<Arayuz>(); ui.Kur(this);
            Isinla(0); GrafikDegisti(Ayar.Grafik);
            Modlar.OdaTemizle(); if (Modlar.Yarim == "") Modlar.HepsiniHazirla();      // mod acarken kapandiysa bu sefer hazirlama
            string ya = Modlar.Yarim, ak = Modlar.Aktif; if (ya != "") { Modlar.Yarim = ""; Modlar.Aktif = ""; ui.ModMesaj("\"" + ya + "\" açılırken oyun kapanmış. Bavara ile devam ediliyor.", true); } else if (ak != "" && Modlar.Var(ak)) AracSec(ak);
            is_ = new Thread(Isci) { IsBackground = true, Priority = System.Threading.ThreadPriority.AboveNormal, Name = "Fizik" }; is_.Start();
            Invoke("Cubuk", 1); Invoke("Cubuk", 4);
            Debug.Log("CEYOBEAM_HAZIR " + SystemInfo.graphicsDeviceName + " " + Screen.width + "x" + Screen.height);
        }

        public void GrafikDegisti(int g)
        {
            if (kam == null) return; kam.cam.farClipPlane = Ayar.Uzak; if (gunes != null) gunes.shadows = g == 0 ? LightShadows.None : g == 1 ? LightShadows.Hard : LightShadows.Soft;
            if (yansima != null) { yansima.resolution = g == 2 ? 256 : 128; yansima.hdr = g == 2; yansimaT = 0; }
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
        Araba BavaraYap() { Araba b = new Araba { ad = "", a = new Arac(Resources.Load<TextAsset>("bavara").bytes), g = new GameObject("Bavara M Sport").AddComponent<AracGorsel>() }; b.g.Kur(b.a); return Ekle(b); }
        Araba Ekle(Araba b) { b.a.zemin = sehir; b.a.cisimler = sehir.cisimler; b.ayar = Modlar.AyarAl(b.ad); { AracAyar oz = Modlar.Ozgun(b.ad); b.a.MotorDayanimi(oz.d[1], oz.d[0]); } b.a.AyarUygula(b.ayar); b.mg = new GameObject("motor " + b.ad).AddComponent<MotorGorsel>(); b.mg.Kur(b.a); arabalar.Add(b); filo.Ekle(b.a); DorseEkle(b); return b; }
        /// <summary>Tirin dorsesi listede ayri araba olarak durur; cekicisiyle birlikte sifirlanir ve silinir.</summary>
        void DorseEkle(Araba b)
        {
            Arac d = b.a.dorse; if (d == null || b.model == null || b.model.dorse == null) return; AracGorsel g = new GameObject(b.ad + " dorse").AddComponent<AracGorsel>(); g.Kur(d, b.model.dorse); AracAyar q = new AracAyar(); q.d[2] = 6000; q.d[6] = b.ayar.d[6]; q.d[4] = b.ayar.d[4];
            d.zemin = sehir; d.cisimler = sehir.cisimler; d.AyarUygula(q); arabalar.Add(new Araba { ad = b.ad, a = d, g = g, ayar = q, bas = b }); filo.Ekle(d);
        }
        /// <summary>Dorseyi baglar ya da birakir.</summary>
        public void DorseTus()
        {
            if (arac.dorse == null) return; Bekle(); if (arac.DorseBagli) { if (arac.hiz.Len > 2) { ui.Bildir("Dorseyi bırakmak için dur"); return; } arac.Ayir(); filo.Uyandir(arac); ses.Kapi(); ui.Bildir("Dorse bırakıldı"); return; }
            if (arac.Bagla(false)) { filo.Uyandir(arac); filo.Uyandir(arac.dorse); ses.Kapi(); ui.Bildir("Dorse bağlandı"); } else ui.Bildir("Çekiciyi dorsenin altına geri geri yanaştır, sonra bas");
        }
        public void KaputTus() { Bekle(); int k = arac.KapakBas(); ses.Kapi(); string ad = arac.MotorArkada ? "Arka kapak" : "Kaput"; ui.Bildir(k == 0 ? ad + (arac.kopuk[arac.MotorKapak] ? " zaten kopmuş" : " bu arabada açılmıyor, MOTOR'a bas") : k == 1 ? ad + " açıldı" : ad + " kapanıyor"); }
        /// <summary>Dorse bu yere duz olarak sigar mi?</summary>
        bool DorseSigar(double x, double z, double yaw, Araba b) { if (b.a.dorse == null) return true; double s = Math.Sin(yaw), c = Math.Cos(yaw); for (double d = 3; d < b.a.dorse.Boy + 2; d += 2.5) if (!Bos(x - s * d, z - c * d, 1.6, b)) return false; return true; }
        void Cikar(Araba b) { if (!arabalar.Contains(b)) return; foreach (Araba q in arabalar.FindAll(k => k.bas == b)) Cikar(q); arabalar.Remove(b); filo.Cikar(b.a); Destroy(b.g.gameObject); if (b.mg != null) Destroy(b.mg.gameObject); }
        /// <summary>Direksiyona bu arabada gecilir; oteki el freni cekili kalir.</summary>
        void Bin(Araba b) { if (gorsel != null) gorsel.CamKoyu(false); su = b; arac = b.a; gorsel = b.g; aracAd = b.ad; ayar = b.ayar; filo.Uyandir(b.a); if (ses != null) ses.MotorSesi(b.ses); }
        void Degistir(Araba yeni) { Araba eski = su; Bin(yeni); if (eski != null) { arabalar.Remove(yeni); arabalar.Insert(Math.Max(0, arabalar.IndexOf(eski)), yeni); Cikar(eski); } }
        void BavaraKur() { Degistir(BavaraYap()); }

        // ------------------------------------------------------------ haritaya baska araba koyma
        bool koy;
        public void ArabaKoy(string ad)
        {
            if (Kilitli()) return;
            if (yukleme != null) { ui.Bildir("Önceki araba yükleniyor, bekle"); return; } if (arabalar.Count >= ENCOK) { ui.Bildir("En çok " + ENCOK + " araba olabilir. Önce diğerlerini sil."); return; }
            if (ad != "") { koy = true; Baslat(Modlar.Yukle(ad)); return; } Bekle(); YerineKoy(BavaraYap());
        }
        void YerineKoy(Araba b)
        {
            V3 m = arac.merkez, f = arac.ileri; double yon = Math.Atan2(f.x, f.z), c = Math.Cos(yon), s = Math.Sin(yon), yaw = yon + (durus == 0 ? Math.PI / 2 : durus == 1 ? Math.PI : 0), yari = Math.Max(2.6, b.a.Boy * .5 + .2), ilk = arac.Boy * .5 + yari + 5;
            foreach (double yan in new[] { 0, 3.5, -3.5, 7, -7, 12, -12 }) for (double d = ilk; d < ilk + 26; d += 2.5)
                {
                    double x = m.x + s * d + c * yan, z = m.z + c * d - s * yan; if (Math.Abs(x) > 860 || Math.Abs(z) > 860 || !Bos(x, z, yari, b) || !DorseSigar(x, z, yaw, b)) continue;
                    b.yer = new V3(x, Ust(x, z) + .03, z); b.yaw = yaw; b.a.Sifirla(b.yer, yaw); filo.Uyandir(b.a); su.yer = new V3(m.x, Ust(m.x, m.z) + .03, m.z); su.yaw = yon; ui.Bildir(Modlar.Ad(b.ad) + " kondu  (" + arabalar.Count + " / " + ENCOK + ")"); return;
                }
            Cikar(b); ui.Bildir("Önünde boş yer yok. Açık bir yere sürüp tekrar dene.");
        }
        public void ArabayaGec() { if (Kilitli()) return; if (arabalar.FindAll(k => k.bas == null).Count < 2) { ui.Bildir("Önce ARABA KOY ile bir araba koy"); return; } Bekle(); List<Araba> ana = arabalar.FindAll(k => k.bas == null); Bin(ana[(ana.IndexOf(su) + 1) % ana.Count]); kam.Ziplat(); yansimaT = 0; sehirG.HepsiniGizle(AracGorsel.U(arac.merkez)); ui.Bildir(Modlar.Ad(su.ad) + " (" + (ana.IndexOf(su) + 1) + " / " + ana.Count + ")"); }
        /// <summary>Butun arabalari tamir edip araba konurken durduklari yere alir: ayni carpma yeniden denenebilir.</summary>
        public void BasaAl() { Bekle(); foreach (Araba b in arabalar) if (!b.uzak && b.bas == null) { b.a.Sifirla(b.yer, b.yaw); filo.Uyandir(b.a); } online.tamir = (online.tamir + 1) & 255; efekt.Temizle(); kam.Ziplat(); sehirG.HepsiniGizle(AracGorsel.U(arac.merkez)); ui.Bildir("Arabalar başa alındı"); }
        public void DigerSil() { if (Kilitli()) return; Bekle(); foreach (Araba b in arabalar.ToArray()) if (b != su && b.bas != su) Cikar(b); Resources.UnloadUnusedAssets(); ui.Bildir("Diğer arabalar silindi"); }
        /// <summary>Verilen yerde duvar, esya ya da baska araba yok mu?</summary>
        bool Bos(double x, double z, double yari, Araba haric)
        {
            List<Cisim> l = new List<Cisim>(); sehir.cisimler.Bul(x - yari, x + yari, -100, z - yari, z + yari, l); double y = YerY(x, z);
            foreach (Cisim c in l) { bool alcak = !c.silindir && c.ey.y > .98 && c.maxy < y + .3; if (!alcak && !(c.silindir && c.dayanim > 0 && c.dayanim < 5000)) return false; }
            foreach (Araba b in arabalar) if (b != haric && b.bas != haric) { double dx = b.a.merkez.x - x, dz = b.a.merkez.z - z, u = yari + b.a.Boy * .5; if (dx * dx + dz * dz < u * u) return false; }
            return true;
        }
        double Ust(double x, double z) { double y = YerY(x, z); List<Cisim> l = new List<Cisim>(); sehir.cisimler.Bul(x - 2.5, x + 2.5, -100, z - 2.5, z + 2.5, l); foreach (Cisim c in l) if (!c.silindir && c.maxy < y + .3) y = Math.Max(y, c.maxy); return y; }
        public void AracSec(string ad) { if (yukleme != null || Baglaniyor()) return; if (!Modlar.OdadaGorunur(ad)) { ui.ModMesaj("Odadayken yalnız oda arabaları seçilebilir.", true); return; } if (ad == "") { if (aracAd != "") { Bekle(); V3 m = arac.merkez, f = arac.ileri; BavaraKur(); Otur(m, f); Resources.UnloadUnusedAssets(); } Modlar.Aktif = ""; ui.ModMesaj(Modlar.BAVARA + " seçildi.", false); return; } GitHubDenetimi(() => Modlar.Dosya(ad), () => Baslat(Modlar.Yukle(ad))); }
        bool denetliyor;
        /// <summary>Online odadayken yalniz GitHub'da (mod sitesinde) yayinda olan moda gecilir.</summary>
        void GitHubDenetimi(Func<byte[]> dosya, Action devam)
        {
            if (!online.bagli) { devam(); return; }
            if (denetliyor) { ui.Bildir("Mod kontrol ediliyor, bekle"); return; }
            string sha; try { sha = Modlar.Ozet(dosya()); } catch (Exception e) { ui.ModMesaj("Mod okunamadı: " + e.Message, true); return; }
            StartCoroutine(Denetim(sha, devam));
        }
        System.Collections.IEnumerator Denetim(string sha, Action devam)
        {
            denetliyor = true; ui.ModMesaj("GitHub'da var mı bakılıyor...", false); string neden = null;
            yield return ui.Indirici.Sitede(sha, s => neden = s);
            denetliyor = false;
            if (neden != null) { ui.ModMesaj(neden, true); ui.Bildir(neden); }
            else if (yukleme == null && !Baglaniyor()) devam();
        }
        void Baslat(Modlar.Is s) { yukleme = s; Modlar.Yarim = s.ad; if (!s.bitti) ui.ModMesaj(s.ad + " yükleniyor...", false); }
        /// <summary>Android dosya secicisi bitince Java tarafindan cagrilir.</summary>
        public void DosyaGeldi(string s)
        {
            string[] p = s.Split('|'); if (p[0] == "IPTAL") { ui.ModMesaj("Dosya seçilmedi.", false); return; } if (p[0] != "OK" || p.Length < 3) { ui.ModMesaj("Dosya alınamadı: " + (p.Length > 1 ? p[1] : ""), true); return; }
            if (yukleme != null || Baglaniyor()) return; if (online.bagli) { ui.ModMesaj("Odadayken mod yüklenemez. Oda arabalarından seç.", true); return; } try { string ad = Modlar.AdBul(p[1]); GitHubDenetimi(() => System.IO.File.ReadAllBytes(p[2]), () => Baslat(Modlar.Yukle(ad, p[2]))); } catch (ModHata e) { ui.ModMesaj(e.Message, true); }
        }
        string inen;
        public void InenYukle(string ad, string yol, string surum) { if (yukleme != null || Baglaniyor()) return; if (online.bagli) { ui.ModMesaj("Odadayken mod indirilemez. Odadan çıkınca indir.", true); return; } inen = surum; Baslat(Modlar.Yukle(ad, yol)); }
        public void PaketYazildi(string s) { string[] p = s.Split('|'); if (ui.GonderBitti(p)) return; if (p[0] == "OK") ui.ModMesaj("Kaydedildi: İndirilenler > Ceyobeam > " + p[1] + ".  Bunu ve 3D modeli yapay zekâya at.", false); else ui.ModMesaj(p[0] == "IPTAL" ? "Kaydedilmedi." : "Kaydedilemedi: " + (p.Length > 1 ? p[1] : ""), true); }
        public void AyarDegisti() { Modlar.AyarYaz(aracAd, ayar); { AracAyar oz = Modlar.Ozgun(aracAd); if (ayar.d[1] > oz.d[1] * 1.3 || ayar.d[0] > Math.Max(440, oz.d[0] * 1.2)) ui.Bildir("DİKKAT: motor bu ayara dayanmaz, tam gazda pistonlar patlar"); } if (online.Acik) { ui.Bildir("Ayar odadan çıkınca uygulanır"); return; } Bekle(); su.ayar = ayar; arac.AyarUygula(ayar); Isinla(konum); }

        void ModBak()
        {
            if (yarimKare > 0 && --yarimKare == 0) Modlar.Yarim = "";                      // mod birkac kare sorunsuz cizildi
            if (yukleme == null || !yukleme.bitti) return; Modlar.Is s = yukleme; yukleme = null;
            bool ek = koy; koy = false; string si = inen; inen = null; if (s.hata != null) { Modlar.Yarim = ""; ui.ModMesaj(s.hata, true); if (Modlar.Aktif == s.ad) Modlar.Aktif = aracAd; return; }
            AracGorsel g = null;
            try
            {
                g = new GameObject(s.ad).AddComponent<AracGorsel>(); g.Kur(s.arac, s.model);
                if (s.yeni) { if (!s.guncel) PlayerPrefs.DeleteKey("ayar:" + s.ad); if (si != null) PlayerPrefs.SetString("inen:" + s.ad, si); else PlayerPrefs.DeleteKey("inen:" + s.ad); } s.arac.saglamTeker = true; Araba b = Ekle(new Araba { ad = s.ad, a = s.arac, g = g, ses = s.model.ses, model = s.model }); yarimKare = 40; if (ek) { YerineKoy(b); return; }
                V3 om = arac.merkez, of = arac.ileri; Degistir(b); Otur(om, of); Modlar.Aktif = s.ad;
                ui.ModMesaj(s.ad + (s.guncel ? " güncellendi" : " hazır") + (s.model.ses != null ? " (kendi motor sesiyle)." : ".") + (s.uyari != "" ? "  " + s.uyari : ""), false); Resources.UnloadUnusedAssets();
            }
            catch (Exception e) { Debug.LogWarning("mod gorseli: " + e); if (g != null && g != gorsel) { Araba q = arabalar.Find(k => k.g == g); if (q != null) Cikar(q); else Destroy(g.gameObject); } Modlar.Yarim = ""; ui.ModMesaj("Mod çizilemedi: " + e.Message, true); }
        }

        void Isci()
        {
            System.Diagnostics.Stopwatch s = new System.Diagnostics.Stopwatch();
            while (true) { git.WaitOne(); if (son) return; try { s.Restart(); filo.Ilerlet(adim, arac, girdi); fizikMs = Mathf.Lerp(fizikMs, (float)s.Elapsed.TotalMilliseconds, .1f); } catch (Exception e) { hata = e; } bitti.Set(); }
        }
        public void Bekle() { if (calisiyor) { bitti.WaitOne(); calisiyor = false; if (hata != null) { Debug.LogException(hata); hata = null; foreach (Araba b in arabalar) { if (b.bas != null) continue; double y = double.IsNaN(b.a.merkez.x) ? 0 : 1; b.a.Sifirla(y == 0 ? b.yer : b.a.merkez, b.yaw); filo.Uyandir(b.a); } } } }
        void OnDestroy() { Bekle(); son = true; git.Set(); filo.Bitir(); }
        void Cubuk() { Ayar.TamEkran(); }
        void OnApplicationFocus(bool v) { if (v) Ayar.TamEkran(); }
        void OnApplicationPause(bool d) { if (d && ui != null && !duraklat && bot == null) ui.Menu(true); }

        /// <summary>Surulen arabayi onden capraz ceker: mod sitesindeki resim.</summary>
        public Texture2D ArabaCek(int W, int H)
        {
            Vector3 m = AracGorsel.U(arac.merkez), f = AracGorsel.U(arac.ileri), r = AracGorsel.U(arac.sag); float b = Mathf.Clamp((float)arac.Boy / 4.8f, .7f, 2.2f); Vector3 bak = m + Vector3.up * .62f * b, yer = bak; double en = -1;
            foreach (Vector2 q in new[] { new Vector2(1, 1), new Vector2(1, -1), new Vector2(-1, 1), new Vector2(-1, -1) }) { Vector3 y = bak + (f * 4.9f * q.x + r * 3.9f * q.y) * b + Vector3.up * .95f * b; double e = sehir.cisimler.Engel(new V3(bak.x, bak.y, bak.z), new V3(y.x, y.y, y.z)); if (e > en + .01) { en = e; yer = y; } }
            GameObject g = new GameObject("resimKamera"); Camera c = g.AddComponent<Camera>(); c.CopyFrom(kam.cam); c.transform.SetPositionAndRotation(yer, Quaternion.LookRotation(bak - yer)); c.fieldOfView = 34; c.nearClipPlane = .1f; gorsel.CamKoyu(false);
            RenderTexture t = RenderTexture.GetTemporary(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB, 4), o = RenderTexture.active; c.targetTexture = t; c.aspect = (float)W / H; c.Render(); RenderTexture.active = t; Texture2D k = new Texture2D(W, H, TextureFormat.RGB24, false); k.ReadPixels(new Rect(0, 0, W, H), 0, 0); k.Apply(false); RenderTexture.active = o; c.targetTexture = null; RenderTexture.ReleaseTemporary(t); Destroy(g); return k;
        }

        double YerY(double x, double z) { double h; V3 n; int yz; sehir.Zemin(x, z, out h, out n, out yz); return h; }
        public void Isinla(int k) { Bekle(); konum = k; if (online != null) online.tamir = (online.tamir + 1) & 255; double[] d = sehir.noktalar[k].Value; double x = d[0], z = d[2], yari = Math.Max(2.6, arac.Boy * .5 + .2);
            if (arabalar.Count > 1) for (int q = 0; q < 12; q++) { double o = (q + 1) / 2 * 7 * (q % 2 == 0 ? 1 : -1), xx = d[0] + Math.Sin(d[3]) * o, zz = d[2] + Math.Cos(d[3]) * o; bool dolu = false; foreach (Araba b in arabalar) if (b != su && b.bas != su) { double ax = b.a.merkez.x - xx, az = b.a.merkez.z - zz, u = yari + b.a.Boy * .5; if (ax * ax + az * az < u * u) dolu = true; } if (!dolu && (q == 0 || Bos(xx, zz, yari, su))) { x = xx; z = zz; break; } }
            if (arac.dorse != null) for (int q = 0; q < 14; q++) { double o = q * 3, xx = x + Math.Sin(d[3]) * o, zz = z + Math.Cos(d[3]) * o; if (Bos(xx, zz, yari, su) && DorseSigar(xx, zz, d[3], su)) { x = xx; z = zz; break; } }
            su.yer = new V3(x, YerY(x, z) + d[1], z); su.yaw = d[3]; arac.Sifirla(su.yer, d[3]); filo.Uyandir(arac); efekt.Temizle(); kam.Ziplat(); sehirG.HepsiniGizle(AracGorsel.U(arac.merkez)); yansimaT = 0; }
        /// <summary>Araci oldugu yerde tamir eder; bir seyin icindeyse son baslangic noktasina doner.</summary>
        public void Sifirla()
        {
            Bekle(); V3 m = arac.merkez, f = arac.ileri; double yaw = Math.Atan2(f.x, f.z), y = YerY(m.x, m.z);
            if (Math.Abs(m.x) > 860 || Math.Abs(m.z) > 860) { Isinla(konum); return; }
            V3 en = m; bool bos = false; double yari = Math.Max(2.6, arac.Boy * .5 + .2);
            for (int hal = 0; hal < 14 && !bos; hal++) for (int q = 0; q < (hal == 0 ? 1 : 12) && !bos; q++)
                {
                    double a = q * Math.PI / 6, x = m.x + Math.Cos(a) * hal * 1.2, z = m.z + Math.Sin(a) * hal * 1.2; bos = Bos(x, z, yari, su);
                    if (bos) en = new V3(x, 0, z);
                }
            if (bos && arac.dorse != null) { bos = false; foreach (double k in new[] { 0, .5, -.5, 1, -1, 1.57, -1.57, 2.4, -2.4, Math.PI }) if (DorseSigar(en.x, en.z, yaw + k, su)) { yaw += k; bos = true; break; } }
            if (!bos) { Isinla(konum); return; }
            online.tamir = (online.tamir + 1) & 255; y = Ust(en.x, en.z); arac.Sifirla(new V3(en.x, y + .03, en.z), yaw); filo.Uyandir(arac); kam.Ziplat(); ses.Kapi();
        }
        public void Duzelt() { Bekle(); arac.Duzelt(); }

        public void HaritaOnar() { Bekle(); sehirG.Onar(); }

        // ------------------------------------------------------------ online
        class Uzak { public Oda.AracBilgi bilgi; public Araba b; public Modlar.Is yukle; public byte[] veri, hasar; public AgDurum son; public bool durumVar, olmadi, gecici; }      // gecici: mod inene kadar gosterilen Bavara
        readonly Dictionary<int, Uzak> uzaklar = new Dictionary<int, Uzak>(); int odaKonum;
        bool Kilitli() { if (online == null || !online.Acik && !online.mesgul) return false; ui.Bildir("Online odadayken bu yapılamaz"); return true; }
        bool Baglaniyor() { if (online == null || !online.mesgul && (!online.Acik || online.bagli)) return false; ui.Bildir("Odaya bağlanınca tekrar dene"); return true; }
        /// <summary>Araba degisince: tek basinayken baslangic noktasi; online'da oldugu yerde kalir ve digerlerine bildirilir.</summary>
        void Otur(V3 m, V3 f)
        {
            if (!online.bagli) { Isinla(konum); return; }
            double yaw = Math.Atan2(f.x, f.z); su.yer = new V3(m.x, Ust(m.x, m.z) + .03, m.z); su.yaw = yaw; arac.Sifirla(su.yer, yaw); filo.Uyandir(arac); efekt.Temizle(); kam.Ziplat(); online.AracDegisti();
        }
        Uzak UzakAl(int no) { Uzak u; if (!uzaklar.TryGetValue(no, out u)) uzaklar[no] = u = new Uzak(); return u; }
        /// <summary>Oyuncu numarasina gore baslangic yeri: kuran noktada, digerleri arkasinda sirayla.</summary>
        void Yerlestir(int no, Arac a, out V3 yer, out double yaw)
        {
            double[] d = sehir.noktalar[odaKonum].Value; yaw = d[3]; double x = d[0], z = d[2], yari = Math.Max(2.6, a.Boy * .5 + .2);
            for (int q = 0; q < 6 && no > 0; q++)
            {
                double geri = 7.5 * no, yan = (q + 1) / 2 * 4 * (q % 2 == 0 ? -1 : 1), xx = d[0] - Math.Sin(yaw) * geri + Math.Cos(yaw) * yan, zz = d[2] - Math.Cos(yaw) * geri - Math.Sin(yaw) * yan;
                if (q == 0 || Bos(xx, zz, yari, su)) { x = xx; z = zz; }
                if (Bos(xx, zz, yari, su)) break;
            }
            yer = new V3(x, YerY(x, z) + d[1], z);
        }
        public void OnlineBasladi(int no, int harita)
        {
            Bekle(); foreach (Araba b in arabalar.ToArray()) if (b != su && b.bas != su) Cikar(b); uzaklar.Clear(); odaKonum = Mathf.Clamp(harita, 0, sehir.noktalar.Count - 1); konum = odaKonum;
            V3 yer; double yaw; Yerlestir(no, arac, out yer, out yaw); su.yer = yer; su.yaw = yaw; arac.Sifirla(yer, yaw); filo.Uyandir(arac); efekt.Temizle(); kam.Ziplat(); sehirG.HepsiniGizle(AracGorsel.U(arac.merkez)); zaman = 1;
        }
        int odaNesli;
        /// <summary>Odayi kuranin modlarini gecici olarak indirip MODLAR listesine ekler.</summary>
        public void OdaModlariAl(string[] ozetler)
        {
            Modlar.OdaBasla(); odaOncesi = ""; AracDenetle(ozetler); ui.ModListesiDegisti(); StartCoroutine(OdaModlari(ozetler, ++odaNesli));
        }
        string odaOncesi = "";
        /// <summary>Odaya oda arabasi olmayan bir modla girildiyse Bavara'ya gecilir; odadan cikinca eski araba geri gelir.</summary>
        void AracDenetle(string[] ozetler)
        {
            if (aracAd == "") return; string sha = "";
            try { sha = Modlar.Ozet(Modlar.Dosya(aracAd)); } catch (Exception e) { Debug.LogWarning("oda araci: " + e.Message); }
            if (Array.IndexOf(ozetler, sha) >= 0) return;
            odaOncesi = aracAd; Bekle(); V3 m = arac.merkez, f = arac.ileri; BavaraKur(); Otur(m, f); ui.Bildir("Bu modun oda arabalarında yok, Bavara'ya geçildi");
        }
        System.Collections.IEnumerator OdaModlari(string[] ozetler, int bu)
        {
            ModIndir ind = ui.Indirici; ind.Yenile(true); while (ind.yukleniyor) yield return null;
            int say = 0;
            foreach (string sha in ozetler)
            {
                if (bu != odaNesli || say >= 20) yield break;
                ModIndir.Mod m = ind.liste.Find(x => x.sha == sha); say++; if (m == null) continue; if (Modlar.Kurulu(m.yerel)) { Modlar.OdaGoster(m.yerel); ui.ModListesiDegisti(); continue; }
                byte[] veri = null; yield return ind.Getir(m.ad, sha, p => { }, (d, h) => veri = d);
                if (bu != odaNesli) yield break; if (veri == null) { ui.Bildir(m.ad + " inemedi"); continue; }
                try { Modlar.OdaEkle(m.yerel, veri); Modlar.OdaGoster(m.yerel); ui.Bildir(m.ad + " listene geldi (" + say + " / " + ozetler.Length + ")"); ui.ModListesiDegisti(); }
                catch (Exception e) { Debug.LogWarning("oda modu: " + e.Message); ui.Bildir(m.ad + " kaydedilemedi"); }
            }
        }
        public void OnlineBitti()
        {
            Bekle(); odaNesli++;
            if (Modlar.OdaMi(aracAd)) { BavaraKur(); Isinla(konum); Modlar.Aktif = ""; } foreach (Uzak u in uzaklar.Values) if (u.b != null && arabalar.Contains(u.b)) Cikar(u.b); uzaklar.Clear(); Modlar.OdaTemizle(); ui.ModListesiDegisti(); Resources.UnloadUnusedAssets(); if (odaOncesi != "") { string onceki = odaOncesi; odaOncesi = ""; if (aracAd != onceki && Modlar.Var(onceki)) AracSec(onceki); }
        }
        public void OnlineArac(int no, Oda.AracBilgi a)
        {
            Uzak u = UzakAl(no); UzakKaldir(u); u.bilgi = a; u.yukle = null; u.veri = null; u.hasar = null; u.olmadi = false;
            if (a.sha != "") StartCoroutine(UzakIndir(no, u, a));
        }
        void UzakKaldir(Uzak u) { if (u.b != null && arabalar.Contains(u.b)) { Bekle(); Cikar(u.b); } u.b = null; u.gecici = false; }
        /// <summary>Once telefondaki ayni dosya, yoksa mod sitesi. Telefona hicbir sey yazilmaz.</summary>
        System.Collections.IEnumerator UzakIndir(int no, Uzak u, Oda.AracBilgi a)
        {
            byte[] veri = null; string neden = null;
            try { foreach (string ad in Modlar.Liste()) if (string.Equals(ad, a.ad, StringComparison.OrdinalIgnoreCase) && ad != "") { byte[] d = Modlar.Dosya(ad); if (Modlar.Ozet(d) == a.sha) veri = d; } }
            catch (Exception e) { Debug.LogWarning("online mod: " + e.Message); }
            if (veri == null) yield return ui.Indirici.Getir(a.ad, a.sha, p => ui.Bildir(a.ad + " iniyor %" + p), (d, h) => { veri = d; neden = h; });
            Uzak simdi; if (!uzaklar.TryGetValue(no, out simdi) || simdi != u || u.bilgi != a) yield break;      // oyuncu cikti ya da araba degistirdi
            if (veri != null) u.veri = veri; else { ui.Bildir(a.ad + ": " + neden + ", yerine Bavara gösteriliyor"); a.sha = ""; a.ayar = ""; u.gecici = false; }
        }
        public void OnlineHasar(int no, byte[] v) { Uzak u = UzakAl(no); u.hasar = v; if (u.b != null && !u.gecici && u.b.a.HasarOku(v)) Uyan(u.b); }
        void Uyan(Araba b) { b.a.uyku = false; b.a.durgun = 0; b.cizildi = false; }
        public void OnlineGitti(int no) { Uzak u; if (!uzaklar.TryGetValue(no, out u)) return; uzaklar.Remove(no); UzakKaldir(u); Resources.UnloadUnusedAssets(); ui.Bildir("Bir oyuncu ayrıldı"); }
        public AgDurum OnlineBen() { return new AgDurum { yer = arac.merkez, ileri = arac.ileri, yukari = arac.yukari, hiz = arac.hiz, girdi = duraklat ? new Girdi { elFreni = 1 } : girdi, vites = arac.vites }; }

        /// <summary>Gelen arabalar sirayla (her seferinde biri) yuklenir.</summary>
        void OnlineAdim()
        {
            if (!online.bagli) return; bool yukleniyor = false;
            foreach (Uzak u in uzaklar.Values) if (u.yukle != null) yukleniyor = true;
            foreach (var q in uzaklar)
            {
                Uzak u = q.Value; if (u.bilgi == null || u.olmadi) continue;
                if (u.b == null) { UzakKoy(q.Key, u, null); continue; }      // mod hazir olana kadar (ya da hic yoksa) Bavara
                if (u.yukle == null) { if (u.veri != null && !yukleniyor) { u.yukle = Modlar.YukleGecici(u.bilgi.ad, u.veri); u.veri = null; yukleniyor = true; } continue; }
                if (!u.yukle.bitti) continue;
                Modlar.Is s = u.yukle; u.yukle = null;
                if (s.hata != null) { ui.Bildir(u.bilgi.ad + " açılamadı: " + s.hata); u.bilgi.sha = ""; u.gecici = false; }
                else { UzakKaldir(u); UzakKoy(q.Key, u, s); }
            }
        }
        void UzakKoy(int no, Uzak u, Modlar.Is s)
        {
            Araba b = null; AracGorsel g = null; bool gecici = s == null && u.bilgi.sha != "";
            try
            {
                Bekle();
                if (s == null) b = BavaraYap();
                else { g = new GameObject(u.bilgi.ad).AddComponent<AracGorsel>(); g.Kur(s.arac, s.model); s.arac.saglamTeker = true; b = Ekle(new Araba { ad = u.bilgi.ad, a = s.arac, g = g, model = s.model }); }
                if (!gecici && u.bilgi.ayar != "") { AracAyar a = new AracAyar(); a.Oku(Json.Oku(u.bilgi.ayar)); a.Sinirla(); b.ayar = a; b.a.AyarUygula(a); }
            }
            catch (Exception e) { Debug.LogWarning("online araba: " + e); if (b == null) { if (g != null) Destroy(g.gameObject); u.olmadi = true; return; } }
            b.uzak = true; b.a.disVar = true; u.b = b; u.gecici = gecici;
            V3 yer; double yaw; if (u.durumVar) { yer = u.son.yer - new V3(0, .02, 0); yaw = Math.Atan2(u.son.ileri.x, u.son.ileri.z); } else Yerlestir(no, b.a, out yer, out yaw);
            b.yer = yer; b.yaw = yaw; b.a.Sifirla(yer, yaw); filo.Uyandir(b.a); if (!gecici && u.hasar != null) b.a.HasarOku(u.hasar);
        }
        public void OnlineDurum(int no, AgDurum h, bool onar)
        {
            Uzak u = UzakAl(no); u.son = h; u.durumVar = true; if (u.b == null) return; Arac a = u.b.a; a.dis = h.girdi; a.vites = h.vites;
            h.yer = h.yer + h.hiz * .08;                                  // yolda gecen sure kadar ileri al
            if (onar) { double yaw = Math.Atan2(h.ileri.x, h.ileri.z); a.Sifirla(h.yer - new V3(0, .02, 0), yaw); a.vites = h.vites; filo.Uyandir(a); u.b.cizildi = false; u.hasar = null; return; }
            double fark = (h.yer - a.merkez).Len, aci = (h.ileri - a.ileri).Len + (h.yukari - a.yukari).Len;
            if (fark < .08 && aci < .04 && h.hiz.Len < .3) return;         // duruyorsa uyuyabilsin
            a.uyku = false; a.durgun = 0; a.AgDuzelt(h, fark > 6 || aci > 1.2 ? 1 : .15);
        }

        static readonly string[] ParcaAd = { "", "Kaput", "Ön tampon", "Arka tampon", "Bagaj kapağı", "Sol ön kapı", "Sağ ön kapı", "Sol arka kapı", "Sağ arka kapı", "Sol ayna", "Sağ ayna", "Sol çamurluk", "Sağ çamurluk" };
        static readonly string[] TekerAd = { "Sol ön", "Sağ ön", "Sol arka", "Sağ arka" };
        public readonly Dictionary<string, int> sayac = new Dictionary<string, int>();

        void Olaylar()
        {
            foreach (Araba b in arabalar) Olaylar(b.a, b == su, (float)(b.a.merkez - arac.merkez).Len);
        }
        void Yaz(bool ben, string s) { if (ben) ui.Bildir(s); }
        void Olaylar(Arac arac, bool ben, float uzak)
        {
            if (uzak > 120) { arac.olaylar.Clear(); return; }
            while (arac.olaylar.Count > 0)
            {
                Olay o = arac.olaylar.Dequeue(); Vector3 y = AracGorsel.U(o.yer), v = AracGorsel.U(o.hiz); string k = o.tur.ToString(); int s; sayac.TryGetValue(k, out s); sayac[k] = s + 1;
                switch (o.tur)
                {
                    case OlayTur.Carpma: efekt.Carp(y, v, (float)o.guc); ses.Carp((float)o.guc); if (ben) kam.Sars(Mathf.Clamp01((float)o.guc / 220000)); break;
                    case OlayTur.CamCatladi: ses.Cam(); break;
                    case OlayTur.CamKirildi: efekt.Cam(y, v, Ayar.Grafik == 0 ? 14 : 28, o.id <= 2 ? .65f : .15f); ses.Cam(); break;
                    case OlayTur.CamDokuldu: efekt.Cam(y, v, Ayar.Grafik == 0 ? 8 : 16, o.id <= 2 ? .6f : .2f); ses.CamDok(); break;
                    case OlayTur.Sarkti: Yaz(ben, ParcaAd[o.id] + " sarkıyor!"); ses.Sark(); break;
                    case OlayTur.Bolundu: ui.Bildir(ben ? "ARABA İKİYE BÖLÜNDÜ!" : "DİĞER ARABA İKİYE BÖLÜNDÜ!"); ses.Yirtil(); efekt.Carp(y, v, 200000); kam.Sars(ben ? 1 : .3f); break;
                    case OlayTur.FarKirildi: efekt.Cam(y, v, 22, .25f); ses.Cam(); break;
                    case OlayTur.ParcaKoptu: Yaz(ben, ParcaAd[o.id] + " koptu!"); ses.Kapi(); break;
                    case OlayTur.KilitAcildi: Yaz(ben, ParcaAd[o.id] + (o.id == 1 || o.id == 4 ? " açıldı" : " kilidi kırıldı")); ses.Kapi(); break;
                    case OlayTur.TekerKoptu: Yaz(ben, TekerAd[o.id] + " tekerlek koptu!"); ses.Patla(); break;
                    case OlayTur.LastikPatladi: Yaz(ben, TekerAd[o.id] + " lastik patladı!"); ses.Patla(); break;
                    case OlayTur.MotorBozuldu: Yaz(ben, "Motor durdu!"); break;
                    case OlayTur.PistonPatladi: { Yaz(ben, (o.id + 1) + ". piston PATLADI!"); efekt.Patlama(y, v, AracGorsel.U(arac.yukari)); ses.Patla(); ses.Carp(60000); if (ben) kam.Sars(.5f); Araba pb = arabalar.Find(q => q.a == arac); if (pb != null && pb.mg != null) pb.mg.Firlat(o.id, v); break; }
                    case OlayTur.PistonEridi: Yaz(ben, (o.id + 1) + ". piston eridi!"); ses.Kapi(); break;
                    case OlayTur.PistonEzildi: Yaz(ben, (o.id + 1) + ". piston ezildi!"); ses.Kapi(); break;
                    case OlayTur.ContaYandi: Yaz(ben, "Hararet! Silindir contası yandı"); break;
                    case OlayTur.ZincirKoptu: Yaz(ben, (o.id == 0 ? "Ön" : "Arka") + " zincir koptu!"); ses.Kapi(); break;
                    case OlayTur.MotorKilitlendi: Yaz(ben, "Motor kilitlendi!"); ses.Carp(40000); break;
                    case OlayTur.SaftKoptu: Yaz(ben, "Şaft koptu!"); ses.Carp(40000); break;
                    case OlayTur.AksKoptu: Yaz(ben, TekerAd[o.id] + " aks koptu!"); ses.Kapi(); break;
                    case OlayTur.DorseKoptu: if (arac.sahip == this.arac) ui.Bildir("DORSE KOPTU!"); ses.Carp(90000); break;
                    case OlayTur.DirekKirildi: sehirG.Devir(o.id, v, y); break;
                }
            }
        }

        void MotorGoster(float dt)
        {
            foreach (Araba b in arabalar)
            {
                bool ron = b == su && kam.rontgen > 0, acik = (b.a.kopuk[b.a.MotorKapak] || b.a.kilitAcik[b.a.MotorKapak] || b.a.bolundu) && (b.a.merkez - arac.merkez).Len < 30; acik |= Film.motorHep && b == su; if (b.mg != null) b.mg.Guncelle(ron || acik && kam.rontgen == 0, ron, dt, zaman);
            }
            if (su.mg != null) kam.motorYer = su.mg.Orta; MotorGorsel.UcanlariYuru(dt, (x, z) => (float)YerY(x, z));
        }
        void Update()
        {
            Bekle(); ModBak(); online.Isle(); OnlineAdim();
            bool akis = !duraklat || online.bagli; if (online.bagli) zaman = 1;      // online'da menu acikken de dunya durmaz
            float dt = bot != null && botDt > 0 ? botDt : Mathf.Min(Time.unscaledDeltaTime, .05f);
            ui.Oku(); girdi = bot != null ? bot() : ui.girdi; arac.destek = Ayar.Destek; Olaylar();
            gorsel.Guncelle(arac, arac.vites == 0 ? (float)girdi.gaz : (float)girdi.fren, arac.vites == 0, far); su.cizildi = false;
            foreach (Araba b in arabalar) { bool yakin = b == su || (b.a.merkez - arac.merkez).Len < 260; if (b.g.govde.enabled != yakin) { b.g.govde.enabled = yakin; if (b.g.camR != null) b.g.camR.enabled = yakin; } if (b != su && yakin && !(b.a.uyku && b.cizildi)) { b.g.Guncelle(b.a, 0, false, false); b.cizildi = b.a.uyku; } }
            MotorGoster(akis ? dt * zaman : 0); float oz = akis ? zaman : 0; if (Time.timeScale != oz) Time.timeScale = oz;
            if (akis) foreach (Araba b in arabalar) if (!b.a.uyku) efekt.Guncelle(b.a, dt * zaman, b.g.boyaRengi);
            ses.Guncelle(arac, dt, zaman, !akis); gorsel.CamKoyu(kam.mod == 3); kam.Guncelle(arac, sehir, dt); sehirG.Gizle(kam.transform.position); ui.Guncelle(arac, dt);
            yansimaT -= dt; if (yansimaT < 0) { yansima.transform.position = AracGorsel.U(arac.merkez) + Vector3.up * 1.1f; yansima.RenderProbe(); yansimaT = Film.motorHep ? .3f : Ayar.Grafik == 2 ? .3f : Ayar.Grafik == 1 ? 3 : 12; }
            if (duraklat) girdi = new Girdi { elFreni = 1 };
            if (Film.kare != null) Film.kare();
            if (akis) { adim = dt * zaman; calisiyor = true; git.Set(); }
        }
    }
}
