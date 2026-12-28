using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Ceyobeam.Cekirdek;
using UnityEngine;

namespace Ceyobeam
{
    /// <summary>
    /// "-test -shotdir klasor" ile (ya da Android'de com.ceyo test dosyasiyla) calisan otomatik deneme:
    /// surus, carpisma, takla, kopan parcalar, kameralar, menu ve grafik kademeleri; ekran goruntusu + sonuc dosyasi yazar.
    /// </summary>
    public class TestRobotu : MonoBehaviour
    {
        Oyun o; string dir; readonly List<string> sonuc = new List<string>(); int hata, kaldi; Girdi g; float dt = 1 / 30f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Basla()
        {
            string[] a = Environment.GetCommandLineArgs(); string d = null; for (int i = 0; i < a.Length; i++) if (a[i] == "-shotdir" && i + 1 < a.Length) d = a[i + 1]; bool t = Array.IndexOf(a, "-test") >= 0;
#if UNITY_ANDROID && !UNITY_EDITOR
            string f = Path.Combine(Application.persistentDataPath, "test.txt"); if (File.Exists(f)) { t = true; d = Path.Combine(Application.persistentDataPath, "shots"); File.Delete(f); }
#endif
            if (!t) return; TestRobotu r = new GameObject("TestRobotu").AddComponent<TestRobotu>(); r.dir = d ?? "shots"; Directory.CreateDirectory(r.dir);
        }
        void Log(string m, string s, LogType t) { if (t == LogType.Error || t == LogType.Exception || t == LogType.Assert) { hata++; sonuc.Add("KONSOL HATASI: " + m + "\n" + s); } }
        void Yaz(string s) { sonuc.Add(s); Debug.Log("[TEST] " + s); File.WriteAllLines(Path.Combine(dir, "sonuc.txt"), sonuc.ToArray()); }
        void Kontrol(string ad, bool ok, string ek = "") { if (!ok) kaldi++; Yaz((ok ? "GECTI  " : "KALDI  ") + ad + (ek != "" ? "  (" + ek + ")" : "")); }

        IEnumerator Cek(string ad)
        {
            yield return new WaitForEndOfFrame(); Texture2D t = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0); t.Apply(false); File.WriteAllBytes(Path.Combine(dir, ad + ".jpg"), t.EncodeToJPG(82)); Destroy(t);
        }
        IEnumerator Sur(float sn, float gaz, float dir_ = 0, float fren = 0, float el = 0) { g = new Girdi { gaz = gaz, direksiyon = dir_, fren = fren, elFreni = el }; for (float t = 0; t < sn; t += dt * o.zaman) yield return null; }
        void Koy(double x, double z, double yaw, double kmh, double y = 0) { o.Isinla(o.konum); double h; V3 n; int yz; o.sehir.Zemin(x, z, out h, out n, out yz); o.arac.Sifirla(new V3(x, h + y, z), yaw, kmh / 3.6); o.kam.Ziplat(); }
        string Parca() { string s = ""; for (int p = 1; p < 13; p++) { if (o.arac.kopuk[p]) s += " kopuk" + p; else if (o.arac.kilitAcik[p]) s += " acik" + p; } for (int w = 0; w < 4; w++) if (o.arac.tekerKopuk[w]) s += " teker" + w; return s; }

        IEnumerator Start()
        {
            Application.logMessageReceived += Log; o = Oyun.I; while (o == null || o.ui == null) { yield return null; o = Oyun.I; }
            o.bot = () => g; o.botDt = dt; for (int i = 0; i < 6; i++) yield return null; Arac a = o.arac;
            Kontrol("varsayilan grafik Dusuk", PlayerPrefs.HasKey("grafik") || Ayar.Grafik == 0); yield return Cek("01_menu"); Kontrol("menuden SUR", o.ui.Bas("devam") && !o.duraklat);
            yield return Sur(1, 0, 0, 0, 1); yield return Cek("02_sehir_dusuk"); Kontrol("durus", a.hiz.Len < .1, "v " + a.hiz.Len.ToString("0.000"));
            yield return Sur(5, 1); double v5 = a.hizIleri * 3.6; Kontrol("hizlanma 5 sn", v5 > 80, v5.ToString("0") + " km/s"); yield return Cek("03_surus"); Vector3 y0 = AracGorsel.U(a.merkez); bool durdu = false; g = new Girdi { fren = 1 }; for (float t = 0; t < 5 && !durdu; t += dt) { durdu = a.hizIleri < .6; yield return null; } float dm = (AracGorsel.U(a.merkez) - y0).magnitude; Kontrol("fren", durdu && dm < 55, "durma mesafesi " + dm.ToString("0") + " m");
            yield return Sur(1.5f, 0, 0, 1); Kontrol("geri vites", a.hizIleri < -1, (a.hizIleri * 3.6).ToString("0.0") + " km/s");
            // viraj ve el freni
            Koy(0, -470, Math.PI, 60); yield return Sur(1.4f, .4f, 1); V3 f0 = a.ileri; yield return Sur(.6f, .4f, 1); Kontrol("saga donus", a.sapma > .25, "yaw " + a.sapma.ToString("0.00")); Koy(0, -470, Math.PI, 60); yield return Sur(1.4f, .4f, -1); Kontrol("sola donus", a.sapma < -.25, "yaw " + a.sapma.ToString("0.00"));
            Koy(20, -470, Math.PI, 80); yield return Sur(.5f, 0, 1); yield return Sur(1.1f, 0, 1, 0, 1); Kontrol("el freni savurma", Math.Abs(Math.Atan2(a.yanal, a.hizIleri)) > .25, "kayma acisi " + (Math.Atan2(a.yanal, a.hizIleri) * 57.3).ToString("0")); yield return Cek("04_elfreni");
            // kameralar
            Koy(4, -80, 0, 50); for (int k = 0; k < Kamera.Ad.Length; k++) { yield return Sur(.5f, .3f); if (k == Kamera.UCAN) { o.kam.Dondur(new Vector2(60, -40)); Vector3 e0 = o.kam.transform.position; yield return Sur(1, .4f); Kontrol("ucan kamera arabayla gidiyor", (o.kam.transform.position - e0).magnitude > 5); } yield return Cek("05_kamera_" + k); Kontrol("kamera " + Kamera.Ad[k], o.kam.mod == k); o.ui.Bas("kamera"); }
            // carpismalar: hiz ve aci serisi
            double[] hizlar = { 30, 60, 90, 130 }; double onceki = -1; for (int i = 0; i < 4; i++)
            {
                Koy(0, -676, Math.PI, hizlar[i]); o.kam.Degistir(0); o.kam.Dondur(new Vector2(560, -20)); yield return Sur(.28f, 0); if (i == 1) yield return Cek("06_duvar60_an"); yield return Sur(2.2f, 0, 0, 0); o.kam.Dondur(new Vector2(130, 0)); yield return null; yield return Cek("06_duvar" + hizlar[i]); double h = a.HasarYuzde(); Kontrol("duvar " + hizlar[i] + " km/s", h > onceki, "hasar %" + h.ToString("0") + Parca()); onceki = h;
            }
            Koy(32.2 - 1.3, -622, Math.PI, 90); o.kam.Dondur(new Vector2(500, 0)); yield return Sur(2.5f, 0); yield return Cek("07_ofset90"); Kontrol("ofset 90", a.HasarYuzde() > 15, "hasar %" + a.HasarYuzde().ToString("0") + Parca());
            Koy(84, -626, Math.PI, 70); o.kam.Dondur(new Vector2(620, 0)); yield return Sur(2.5f, 0); yield return Cek("08_direk70"); Kontrol("direk 70", a.HasarYuzde() > 10, "hasar %" + a.HasarYuzde().ToString("0") + Parca());
            Koy(-62.2 - .95, -505, Math.PI, 130); bool ters = false; g = default(Girdi); for (float t = 0; t < 7; t += dt) { if (a.yukari.y < 0) ters = true; if (t > 1.62f && t < 1.62f + dt) yield return Cek("09_takla_an"); yield return null; } yield return Cek("09_takla"); Kontrol("takla", ters, "hasar %" + a.HasarYuzde().ToString("0") + Parca()); o.ui.Bas("cevir"); yield return Sur(1.5f, 0, 0, 0, 1); Kontrol("cevir dugmesi", a.yukari.y > .8);
            Koy(-120, -470, Math.PI, 95); yield return Sur(4.4f, 1); yield return Cek("10_kopru_ucus"); yield return Sur(3.5f, 0); yield return Cek("10_kopru_son"); Kontrol("kopruden atlama", a.HasarYuzde() > 2, "hasar %" + a.HasarYuzde().ToString("0") + Parca());
            // esya devirme
            int d0; o.sayac.TryGetValue("DirekKirildi", out d0); Koy(-20, -622, Math.PI, 60); yield return Sur(1.2f, 0); yield return Cek("11_variller"); int d1; o.sayac.TryGetValue("DirekKirildi", out d1); Kontrol("variller savruldu", d1 > d0, (d1 - d0) + " esya");
            Koy(425, 0, Math.PI / 2, 40); yield return Sur(6, .7f); yield return Cek("12_arazi"); Kontrol("arazi", a.merkez.x > 440, "x " + a.merkez.x.ToString("0") + " y " + a.merkez.y.ToString("0.0"));
            // agir cekim, sifirlama, harita onarma
            o.ui.Bas("yavas"); Kontrol("agir cekim", o.zaman < .5f); o.ui.Bas("yavas"); o.ui.Bas("yavas"); Kontrol("normal hiz", o.zaman > .9f); o.ui.Bas("sifirla"); yield return Sur(1, 0, 0, 0, 1); Kontrol("sifirlama tamir eder", a.HasarYuzde() < 1); o.HaritaOnar(); Kontrol("harita onarildi", o.sehir.cisimler.hepsi.TrueForAll(c => !c.yikildi));
            // grafik kademeleri
            for (int k = 0; k < 3; k++) { o.Isinla(0); o.ui.Menu(true); Kontrol("grafik menusu " + Ayar.GrafikAd[k], o.ui.Bas("grafik" + k) && Ayar.Grafik == k); if (k == 2) { for (int q = 0; q < 3; q++) yield return null; yield return Cek("13_menu_yuksek"); } o.ui.Menu(false); if (k == 2) o.ui.Bas("far"); o.kam.Dondur(new Vector2(640, 10)); yield return Sur(1.2f, 0, 0, 0, 1); yield return Cek("13_grafik_" + k); }
            Koy(4, -60, 0, 0); o.kam.Dondur(new Vector2(170, 30)); yield return Sur(.7f, 0, 0, 0, 1); yield return Cek("14_cadde_yuksek"); o.kam.Dondur(new Vector2(420, -90)); yield return Sur(.2f, 0, 0, 0, 1); yield return Cek("14_yansima"); o.kam.Dondur(new Vector2(-500, 0)); yield return Sur(.2f, 0, 0, 0, 1); yield return Cek("14_yansima2"); Koy(0, -676, Math.PI, 75); o.kam.Dondur(new Vector2(560, 10)); { Ayar.Grafik = 0; yield return Sur(2.4f, 0); Ayar.Grafik = 2; yield return Sur(.1f, 0); } yield return Cek("15_yuksek_hasar"); o.kam.Dondur(new Vector2(-330, 0)); yield return null; yield return Cek("15_yuksek_hasar2");
            // yandan direge: ikiye bolunme, dokulen cam, sarkan parca
            { Koy(84, -626, Math.PI / 2, 0); for (int i = 0; i < a.nn; i++) { a.vx[i] = 0; a.vz[i] = -150 / 3.6; } o.kam.Degistir(1); yield return Sur(.3f, 0); yield return Cek("20_bolunme_an"); yield return Sur(2.5f, 0); yield return Cek("20_bolunme"); Kontrol("ikiye bolunme", a.bolundu, "orta " + a.ortaEzik.ToString("0.00") + Parca()); o.kam.Degistir(0); o.Sifirla(); yield return null; Kontrol("bolunme tamiri", !a.bolundu && a.HasarYuzde() < 1); }
            // ikinci araba: koy, carp, gec, basa al, sil
            { Koy(0, -470, 0, 0); o.durus = 0; o.ui.Bas("arabaKoy"); yield return Cek("21_koy_sayfasi"); Kontrol("araba koy", o.ui.Bas("koy0") && o.arabalar.Count == 2); yield return Sur(.5f, 0, 0, 0, 1); Arac b = o.arabalar[1].a; for (int i = 0; i < a.nn; i++) a.vz[i] = 80 / 3.6; for (int w = 0; w < 4; w++) a.omega[w] = 80 / 3.6 / a.R[w]; yield return Sur(1.2f, 0); yield return Cek("21_iki_araba"); yield return Sur(2, 0, 0, 1); yield return Cek("21_iki_araba_son"); Kontrol("iki araba ezildi", a.HasarYuzde() > 4 && b.HasarYuzde() > 4, "%" + a.HasarYuzde().ToString("0") + " / %" + b.HasarYuzde().ToString("0")); o.ui.Bas("arabaGec"); yield return Sur(.5f, 0); Kontrol("arabaya gec", o.arac == b); o.ui.Bas("basaAl"); yield return Sur(.5f, 0, 0, 0, 1); Kontrol("basa al", a.HasarYuzde() < 1 && b.HasarYuzde() < 1); o.ArabayaGec(); o.DigerSil(); Kontrol("diger sil", o.arabalar.Count == 1 && o.arac == a); }
            // calisan motor: rontgen, yakin bakis, ezilme, patlama
            { Koy(4, -80, 0, 30); o.kam.Degistir(0); o.kam.Dondur(new Vector2(420, 0)); o.ui.Bas("motor"); yield return Sur(1.2f, .8f); yield return Cek("23_rontgen"); o.ui.Bas("motor"); yield return Sur(.8f, .8f); yield return Cek("23_motor_yakin"); Koy(0, -676, Math.PI, 55); yield return Sur(2, 0); yield return Cek("23_motor_ezik"); Kontrol("motor ezildi", a.BozukSilindir > 0 && a.BozukSilindir < 6, a.BozukSilindir + " silindir");
              Koy(4, -80, 0, 40); { AracAyar z = o.ayar.Kopya(); z.d[1] = 2000; a.AyarUygula(z); } g = new Girdi { gaz = 1 }; for (float t = 0; t < 6 && a.BozukSilindir < 2; t += dt) yield return null; yield return Sur(.12f, 1); yield return Cek("23_motor_patladi"); Kontrol("piston patladi", a.BozukSilindir > 0, a.BozukSilindir + " silindir"); a.AyarUygula(o.ayar); o.ui.Bas("motor"); Kontrol("rontgen kapandi", o.kam.rontgen == 0); }
            // kaput elle acilir, kapanir
            { Koy(4, -80, 0, 0); o.kam.Dondur(new Vector2(700, 40)); yield return Sur(.5f, 0, 0, 0, 1); o.ui.Bas("kaput"); yield return Sur(1.6f, 0, 0, 0, 1); yield return Cek("25_kaput"); Kontrol("kaput acildi", a.KapakAci > .5, (a.KapakAci * 57).ToString("0") + " derece"); o.ui.Bas("kaput"); yield return Sur(2, 0, 0, 0, 1); Kontrol("kaput kapandi", !a.KapakAcik); Koy(0, -676, Math.PI, 95); yield return Sur(1.6f, 0); yield return Cek("25_motor_dagildi"); }
            // tir: dorse ayri doner, birakilir, baglanir
            { string ty = Path.Combine(dir, "tirdeneme.cybem"); File.WriteAllBytes(ty, Resources.Load<TextAsset>("Mod/ornektir").bytes); o.DosyaGeldi("OK|tirdeneme.cybem|" + ty); for (int i = 0; i < 4000 && o.yukleme != null; i++) yield return null; yield return null; yield return null; a = o.arac; Kontrol("tir yuklendi", o.aracAd == "tirdeneme" && a.DorseBagli && a.ek.Length == 4, "ek teker " + a.ek.Length); yield return Sur(1, 0, 0, 0, 1); o.kam.Dondur(new Vector2(300, 0)); yield return null; yield return Cek("26_tir");
              Koy(0, -470, Math.PI, 30); yield return Sur(2.6f, .5f, 1); o.kam.Dondur(new Vector2(250, 60)); yield return null; yield return Cek("26_tir_donus"); double ac = Math.Acos(Math.Min(1, V3.Dot(a.ileri, a.dorse.ileri))) * 57.3; Kontrol("dorse ayri donuyor", ac > 8, ac.ToString("0") + " derece"); Koy(0, -470, 0, 0); yield return Sur(1, 0, 0, 0, 1); o.ui.Bas("dorse"); yield return Sur(3, .6f); yield return Cek("26_tir_ayrildi"); Kontrol("dorse birakildi", !a.DorseBagli && (a.merkez - a.dorse.merkez).Len > 8);
              Koy(0, -676, Math.PI, 70); yield return Sur(2, 0); yield return Cek("26_tir_carpti"); o.ui.Menu(true); o.ui.Bas("modlar"); o.ui.Bas("modSil"); o.ui.Bas("modSil"); yield return null; Kontrol("tir silindi", o.aracAd == "" && o.arabalar.Count == 1, o.arabalar.Count + " araba"); o.ui.Menu(false); a = o.arac; }
            // mod: paketteki ornek araba yuklenir, surulur, carpilir, silinir
            { string my = Path.Combine(dir, "deneme.cybem"); File.WriteAllBytes(my, Resources.Load<TextAsset>("Mod/ornek").bytes); o.ui.Menu(true); Kontrol("modlar sayfasi", o.ui.Bas("modlar")); o.DosyaGeldi("OK|deneme.cybem|" + my); for (int i = 0; i < 4000 && o.yukleme != null; i++) yield return null; yield return null; yield return null; yield return Cek("17_modlar"); Kontrol("mod yuklendi", o.aracAd == "deneme"); a = o.arac;
              o.ui.Bas("arti0"); o.ui.Bas("eksi1"); o.ui.Bas("cekis2"); yield return null; o.ui.Bas("modGeri"); o.ui.Bas("devam"); a = o.arac; Kontrol("mod ayari islendi", Modlar.AyarAl("deneme").cekis == 2); yield return Sur(4, 1); yield return Cek("18_mod_surus"); Kontrol("modun kendi motoru", a.mot != null && a.mot.ozel && a.sil == 4, a.sil + " silindir"); Koy(4, -80, 0, 30); o.kam.Dondur(new Vector2(300, 0)); o.ui.Bas("motor"); yield return Sur(1, .8f); yield return Cek("24_mod_rontgen"); o.ui.Bas("motor"); yield return Sur(.7f, .8f); yield return Cek("24_mod_motor_yakin"); o.ui.Bas("motor"); Koy(4, -80, 0, 30); yield return Sur(4, 1); Kontrol("mod hizlandi", a.hizIleri * 3.6 > 60, (a.hizIleri * 3.6).ToString("0") + " km/s"); Koy(0, -676, Math.PI, 75); o.kam.Dondur(new Vector2(560, 10)); yield return Sur(2.4f, 0); yield return Cek("19_mod_hasar"); Kontrol("mod hasari", a.HasarYuzde() > 10, "hasar %" + a.HasarYuzde().ToString("0") + Parca());
              o.DosyaGeldi("OK|resim.png|" + my); Kontrol("yanlis uzanti reddedildi", o.yukleme == null && o.aracAd == "deneme"); Kontrol("mod paketi", File.Exists(Modlar.PaketYaz(o.ayar, "deneme"))); o.ui.Menu(true); o.ui.Bas("modlar"); o.ui.Bas("modSil"); o.ui.Bas("modSil"); yield return null; Kontrol("mod silindi", o.aracAd == "" && !Modlar.Var("deneme")); o.ui.Menu(false); a = o.arac; }
            // uzun rastgele surus: patlama / NaN denetimi
            Ayar.Grafik = 0; if (o.far) o.ui.Bas("far"); o.Isinla(0); System.Random r = new System.Random(3); bool nan = false; for (int i = 0; i < 24; i++) { yield return Sur(1.2f, (float)r.NextDouble() < .8f ? 1 : 0, (float)r.NextDouble() * 2 - 1, r.NextDouble() < .15 ? 1 : 0); if (double.IsNaN(a.merkez.x) || a.hiz.Len > 120) { nan = true; break; } } yield return Cek("16_rastgele"); Kontrol("rastgele surus kararli", !nan, "hasar %" + a.HasarYuzde().ToString("0") + Parca());
            // FILM tusu: bastan sona oynar, sonra oyun eski haline doner
            { Ayar.Grafik = 2; o.Isinla(0); Func<Girdi> eb = o.bot; float ed = o.botDt; Film.hizli = 5; Film.Oynat(); Kontrol("film basladi", Film.acik); int fn = 0; for (int i = 0; i < 1500 && Film.acik; i++) { yield return null; if (i > 40 && i % 22 == 0 && fn < 16) yield return Cek("30_film_" + (fn++).ToString("00")); } Kontrol("film bitti", !Film.acik); Film.hizli = 1; o.bot = eb; o.botDt = ed; o.ui.Menu(false); yield return Sur(1, 0, 0, 0, 1); Kontrol("filmden sonra araba saglam", a.HasarYuzde() < 1 && o.sehirG.gameObject.activeSelf); yield return Cek("31_film_sonra"); }
            Ayar.Grafik = 0; Kontrol("konsol hatasiz", hata == 0, hata + " hata"); Yaz("fizik " + o.fizikMs.ToString("0.00") + " ms/kare"); Yaz(kaldi == 0 && hata == 0 ? "SONUC: BASARILI" : "SONUC: " + kaldi + " KALDI, " + hata + " HATA"); yield return null; Application.Quit(kaldi == 0 && hata == 0 ? 0 : 3);
        }
    }
}
