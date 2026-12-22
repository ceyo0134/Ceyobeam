using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using Ceyobeam.Cekirdek;
using UnityEngine;

namespace Ceyobeam
{
    /// <summary>Yuklu mod arabalari, araba basina surus ayarlari ve mod paketi. Ad "" ise oyunun kendi arabasi.</summary>
    public static class Modlar
    {
        public const string BAVARA = "Bavara M Sport"; const string UZANTI = ".cybem";
        public class Is { public string ad; public ModOku model; public Arac arac; public AracAyar ozgun; public string hata, uyari; public bool yeni, guncel; public volatile bool bitti; }

        static string Klasor { get { string k = Path.Combine(Application.persistentDataPath, "modlar"); Directory.CreateDirectory(k); return k; } }
        static string Yol(string ad, string uz = UZANTI) { return Path.Combine(Klasor, ad + uz); }
        public static string Ad(string ad) { return string.IsNullOrEmpty(ad) ? BAVARA : ad; }
        public static string Aktif { get { return PlayerPrefs.GetString("mod", ""); } set { PlayerPrefs.SetString("mod", value); PlayerPrefs.Save(); } }
        /// <summary>Yukleme sirasinda oyun kapandiysa bir sonraki acilista o mod acilmaz.</summary>
        public static string Yarim { get { return PlayerPrefs.GetString("modYarim", ""); } set { PlayerPrefs.SetString("modYarim", value); PlayerPrefs.Save(); } }

        public static List<string> Liste()
        {
            List<string> l = new List<string>(); foreach (string f in Directory.GetFiles(Klasor, "*" + UZANTI)) l.Add(Path.GetFileNameWithoutExtension(f)); l.Sort(StringComparer.OrdinalIgnoreCase); l.Insert(0, ""); return l;
        }
        public static bool Var(string ad) { return string.IsNullOrEmpty(ad) || File.Exists(Yol(ad)); }

        // ---- ayarlar
        public static AracAyar Ozgun(string ad)
        {
            AracAyar a = new AracAyar(); try { if (!string.IsNullOrEmpty(ad) && File.Exists(Yol(ad, ".json"))) a.Oku(Json.Oku(File.ReadAllText(Yol(ad, ".json")))); } catch (Exception e) { Debug.LogWarning("mod ayari: " + e.Message); } return a;
        }
        public static AracAyar AyarAl(string ad) { AracAyar a = Ozgun(ad); string s = PlayerPrefs.GetString("ayar:" + ad, ""); try { if (s != "") a.Oku(Json.Oku(s)); } catch (Exception e) { Debug.LogWarning("ayar: " + e.Message); } return a; }
        public static void AyarYaz(string ad, AracAyar a) { PlayerPrefs.SetString("ayar:" + ad, a.Yaz()); PlayerPrefs.Save(); }

        // ---- yukleme
        /// <summary>Gelen dosyanin adindan mod adini cikarir; uzantisi .cybem degilse hata verir.</summary>
        public static string AdBul(string dosya)
        {
            int i = dosya.LastIndexOf(UZANTI, StringComparison.OrdinalIgnoreCase); if (i <= 0 || dosya.Length - i > UZANTI.Length + 8) throw new ModHata("\"" + dosya + "\" bir .cybem dosyası değil. Yalnızca .cybem yüklenir.");
            StringBuilder b = new StringBuilder(); foreach (char c in dosya.Substring(0, i)) if (char.IsLetterOrDigit(c) || c == ' ' || c == '_' || c == '-' || c == '(' || c == ')') b.Append(c); string s = System.Text.RegularExpressions.Regex.Replace(b.ToString().Trim(), @"(\s*\(\d+\))+$", "");   // telefon ikinci indirmeye "(1)" ekler: ayni araba sayilir
            if (s.Length > 24) s = s.Substring(0, 24).Trim(); if (s == "") s = "mod"; foreach (string v in Liste()) if (string.Equals(v, s, StringComparison.OrdinalIgnoreCase)) return v; return s;   // ayni isim: var olan arabanin ustune
        }

        static byte[] sablon, teker;
        /// <summary>Modeli ayri is parcaciginda okur ve iskeletini kurar. gelen: yeni secilen dosyanin yolu (yoksa kayitli mod).</summary>
        public static Is Yukle(string ad, string gelen = null)
        {
            Is s = new Is { ad = ad, yeni = gelen != null, guncel = gelen != null && Var(ad) }; if (sablon == null) sablon = Resources.Load<TextAsset>("bavara").bytes; if (teker == null) teker = Resources.Load<TextAsset>("Mod/teker").bytes; string yol = gelen ?? Yol(ad), kalici = Yol(ad), js = Yol(ad, ".json");
            new Thread(() =>
            {
                try
                {
                    byte[] d = File.ReadAllBytes(yol); ModOku m = new ModOku(d, teker); IskeletKur k = new IskeletKur(m); byte[] v = k.Kur(sablon); s.arac = new Arac(v); s.model = m;
                    AracAyar a = new AracAyar(); a.d[2] = Math.Round(k.tahminKutle / 50) * 50; a.Oku(m.ayarJson); a.Sinirla(); s.ozgun = a; s.uyari = string.Join("  ", m.uyari.ToArray());
                    if (gelen != null) { File.Copy(gelen, kalici, true); File.WriteAllText(js, a.Yaz()); }
                }
                catch (ModHata e) { s.hata = e.Message; }
                catch (OutOfMemoryException) { s.hata = "Telefonun belleği bu modele yetmedi. Daha hafif bir model dene."; }
                catch (Exception e) { s.hata = "Mod açılamadı: " + e.Message; Debug.LogWarning("mod: " + e); }
                s.bitti = true;
            }) { IsBackground = true, Name = "ModYukle" }.Start();
            return s;
        }
        /// <summary>Online'da baska oyuncunun modu: yalniz bellekte acilir, telefona hicbir sey yazilmaz.</summary>
        public static Is YukleGecici(string ad, byte[] veri)
        {
            Is s = new Is { ad = ad }; if (sablon == null) sablon = Resources.Load<TextAsset>("bavara").bytes; if (teker == null) teker = Resources.Load<TextAsset>("Mod/teker").bytes;
            new Thread(() =>
            {
                try { ModOku m = new ModOku(veri, teker); IskeletKur k = new IskeletKur(m); byte[] v = k.Kur(sablon); s.arac = new Arac(v); s.model = m; }
                catch (OutOfMemoryException) { s.hata = "telefonun belleği yetmedi"; }
                catch (Exception e) { s.hata = e.Message; Debug.LogWarning("online mod: " + e); }
                s.bitti = true;
            }) { IsBackground = true, Name = "ModGecici" }.Start();
            return s;
        }
        public static void Sil(string ad) { if (string.IsNullOrEmpty(ad)) return; foreach (string u in new[] { UZANTI, ".json" }) if (File.Exists(Yol(ad, u))) File.Delete(Yol(ad, u)); PlayerPrefs.DeleteKey("ayar:" + ad); PlayerPrefs.DeleteKey("inen:" + ad); if (Aktif == ad) Aktif = ""; }

        public static byte[] Dosya(string ad) { return File.ReadAllBytes(Yol(ad)); }
        public static bool Inen(string ad) { return PlayerPrefs.GetString("inen:" + ad, "") != ""; }

        // ---- paket
        public static string PaketYaz(AracAyar a, string ad)
        {
            List<KeyValuePair<string, byte[]>> l = new List<KeyValuePair<string, byte[]>>();
            l.Add(new KeyValuePair<string, byte[]>("README.md", new UTF8Encoding(false).GetBytes(Resources.Load<TextAsset>("Mod/readme").text.Replace("{AD}", ad))));
            l.Add(new KeyValuePair<string, byte[]>("motor.glb", Resources.Load<TextAsset>("Mod/motor").bytes)); l.Add(new KeyValuePair<string, byte[]>("MOTOR_LISANS.txt", Resources.Load<TextAsset>("Mod/motorlisans").bytes)); l.Add(new KeyValuePair<string, byte[]>("ayarlar.json", new UTF8Encoding(false).GetBytes(a.Yaz())));
            l.Add(new KeyValuePair<string, byte[]>("kontrol.py", Resources.Load<TextAsset>("Mod/kontrol").bytes)); l.Add(new KeyValuePair<string, byte[]>("bol.py", Resources.Load<TextAsset>("Mod/bol").bytes)); l.Add(new KeyValuePair<string, byte[]>("bavara_teker.glb", Resources.Load<TextAsset>("Mod/teker").bytes)); l.Add(new KeyValuePair<string, byte[]>("ornek_araba.cybem", Resources.Load<TextAsset>("Mod/ornek").bytes));
            string y = Path.Combine(Application.temporaryCachePath, "ceyobeam_mod.zip"); File.WriteAllBytes(y, Paket.Zip(l, DateTime.Now)); return y;
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        static AndroidJavaObject Etkinlik { get { return new AndroidJavaClass("com.unity3d.player.UnityPlayer").GetStatic<AndroidJavaObject>("currentActivity"); } }
        public static void DosyaSec() { new AndroidJavaClass("com.ceyo.ceyobeam.CeyobeamDosya").CallStatic("sec", Etkinlik, "Oyun"); }
        public static void PaketVer(string yol, string ad) { new AndroidJavaClass("com.ceyo.ceyobeam.CeyobeamDosya").CallStatic("kaydet", Etkinlik, "Oyun", yol, ad); }
#else
        // bilgisayar denemesi: "-mod dosya.cybem"
        public static void DosyaSec() { string[] a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-mod"); Oyun.I.DosyaGeldi(i >= 0 && i + 1 < a.Length ? "OK|" + Path.GetFileName(a[i + 1]) + "|" + a[i + 1] : "IPTAL"); }
        public static void PaketVer(string yol, string ad) { string k = Path.Combine(Application.persistentDataPath, ad); File.Copy(yol, k, true); Oyun.I.PaketYazildi("OK|" + ad); }
#endif
    }
}
