using System;
using System.Collections;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Ceyobeam.Cekirdek;
using UnityEngine;
using UnityEngine.Networking;

namespace Ceyobeam
{
    /// <summary>
    /// Oyundan mod gonderme ve silme istegi. Her sey aracidan (Cloudflare) gecer; oyunda hicbir GitHub anahtari yoktur.
    /// Modun sifresi yalniz bu telefonda saklanir.
    /// </summary>
    public class Gonder : MonoBehaviour
    {
        /// <summary>Bu telefondan gonderilen mod: yerel araba adina gore saklanir.</summary>
        public class Kayit { public string id = "", ad = "", sifre = "", bilet = ""; public bool silme; }

        public string durum = ""; public bool hata, mesgul; public Action degisti;
        string araci = "";

        static string Anahtar(string yerel) { return "benim:" + yerel; }
        public static Kayit Al(string yerel)
        {
            string s = PlayerPrefs.GetString(Anahtar(yerel), ""); if (s == "") return null; string[] p = s.Split('\n'); if (p.Length < 5) return null;
            return new Kayit { id = p[0], ad = p[1], sifre = p[2], bilet = p[3], silme = p[4] == "1" };
        }
        static void Yaz(string yerel, Kayit k) { if (k == null) PlayerPrefs.DeleteKey(Anahtar(yerel)); else PlayerPrefs.SetString(Anahtar(yerel), k.id + "\n" + k.ad + "\n" + k.sifre + "\n" + k.bilet + "\n" + (k.silme ? "1" : "0")); PlayerPrefs.Save(); }

        void De(string s, bool h = false) { durum = s; hata = h; if (degisti != null) degisti(); }
        void Bitir(string s, bool h = false) { mesgul = false; De(s, h); }
        static string Json_(params string[] ciftler)
        {
            StringBuilder b = new StringBuilder("{");
            for (int i = 0; i + 1 < ciftler.Length; i += 2) { if (i > 0) b.Append(','); b.Append(Tirnak(ciftler[i])).Append(':').Append(ciftler[i + 1]); }
            return b.Append('}').ToString();
        }
        public static string Tirnak(string s) { StringBuilder b = new StringBuilder("\""); foreach (char c in s ?? "") if (c == '"' || c == '\\') b.Append('\\').Append(c); else if (c < 32) b.Append(' '); else b.Append(c); return b.Append('"').ToString(); }
        static string Al_(Dictionary<string, object> o, string k) { object v; return o != null && o.TryGetValue(k, out v) && v is string ? (string)v : ""; }

        /// <summary>Istegi yollar; cevap JSON'u ya da hata yazisini verir.</summary>
        IEnumerator Iste(UnityWebRequest r, Action<Dictionary<string, object>, string> son, Action<float> ilerle = null)
        {
            using (r)
            {
                r.downloadHandler = r.downloadHandler ?? new DownloadHandlerBuffer(); r.SendWebRequest(); float oran = -1;
                while (!r.isDone) { if (ilerle != null && Mathf.Abs(r.uploadProgress - oran) > .01f) { oran = r.uploadProgress; ilerle(Mathf.Clamp01(oran)); } yield return null; }
                Dictionary<string, object> o = null; try { o = Json.Oku(r.downloadHandler.text) as Dictionary<string, object>; } catch (Exception) { }
                if (r.result != UnityWebRequest.Result.Success || o == null) { string h = Al_(o, "hata"); son(null, h != "" ? h : "Bağlantı kurulamadı. İnternetini kontrol et."); }
                else son(o, null);
            }
        }
        static UnityWebRequest Post(string url, string govde, string bilet = null)
        {
            UnityWebRequest r = new UnityWebRequest(url, "POST") { timeout = 60 }; r.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(govde)); r.SetRequestHeader("Content-Type", "application/json"); if (bilet != null) r.SetRequestHeader("X-Bilet", bilet); return r;
        }

        IEnumerator Adres()
        {
            if (araci != "") yield break; string h = null;
            yield return Iste(UnityWebRequest.Get(ModIndir.DEPO + "ayar.json?" + DateTime.UtcNow.Ticks / 600000000), (o, e) => { h = e; if (o != null) araci = Al_(o, "araci"); });
            if (!araci.StartsWith("https://")) { araci = ""; Bitir(h ?? "Gönderme şu an kapalı.", true); }
        }

        /// <summary>Robot denetimi: aracinin verdigi soruya kucuk bir hesapla cevap bulur.</summary>
        static string Coz(string soru, int zorluk)
        {
            using (SHA256 sha = SHA256.Create())
                for (int i = 0; i < 1 << 26; i++)
                {
                    byte[] h = sha.ComputeHash(Encoding.UTF8.GetBytes(soru + ":" + i)); uint v = (uint)(h[0] << 24 | h[1] << 16 | h[2] << 8 | h[3]);
                    if (v >> (32 - zorluk) == 0) return i.ToString();
                }
            return "";
        }
        IEnumerator Robot(Action<string> son)
        {
            string soru = ""; int zorluk = 0; string h = null;
            yield return Iste(UnityWebRequest.Get(araci + "/soru"), (o, e) => { h = e; if (o != null) { soru = Al_(o, "soru"); object z; if (o.TryGetValue("zorluk", out z) && z is double) zorluk = (int)(double)z; } });
            if (soru == "" || zorluk < 1 || zorluk > 24) { Bitir(h ?? "Robot denetimi alınamadı.", true); yield break; }
            Task<string> t = Task.Run(() => Coz(soru, zorluk)); while (!t.IsCompleted) yield return null;
            son(Json_("soru", Tirnak(soru), "cevap", Tirnak(t.Result)));
        }

        public void Yolla(string yerel, string ad, string yapan, string kaynak, string aciklama, byte[] mod, byte[] resim)
        {
            if (mesgul) return; mesgul = true; StartCoroutine(Gonderim(yerel, ad, yapan, kaynak, aciklama, mod, resim));
        }
        IEnumerator Gonderim(string yerel, string ad, string yapan, string kaynak, string aciklama, byte[] mod, byte[] resim)
        {
            De("Hazırlanıyor..."); yield return Adres(); if (!mesgul) yield break;
            string robot = null; yield return Robot(x => robot = x); if (robot == null) yield break;
            Kayit eski = Al(yerel); bool guncelle = eski != null && eski.id != "";
            List<string> g = new List<string> { "ad", Tirnak(ad), "yapan", Tirnak(yapan), "kaynak", Tirnak(kaynak), "aciklama", Tirnak(aciklama), "boyut", mod.Length.ToString(), "hak", "true", "robot", robot };
            if (guncelle) g.AddRange(new[] { "mod", Tirnak(eski.id), "sifre", Tirnak(eski.sifre) });
            string bilet = "", sifre = "", h = null;
            yield return Iste(Post(araci + "/basla", Json_(g.ToArray())), (o, e) => { h = e; if (o != null) { bilet = Al_(o, "bilet"); sifre = Al_(o, "sifre"); } });
            if (bilet == "") { Bitir(h ?? "Gönderilemedi.", true); yield break; }
            // sifre hemen saklanir: baglanti koparsa bile kaybolmaz
            Kayit k = new Kayit { id = guncelle ? eski.id : "", ad = ad, sifre = guncelle ? eski.sifre : sifre, bilet = bilet }; Yaz(yerel, k);
            if (resim != null) yield return Iste(Dosya(araci + "/dosya/resim", resim, bilet), (o, e) => { });      // resim gitmese de mod gider
            De("Yükleniyor... %0"); h = null; bool tamam = false;
            yield return Iste(Dosya(araci + "/dosya/mod", mod, bilet), (o, e) => { h = e; tamam = o != null; }, p => De("Yükleniyor... %" + (int)(p * 100)));
            if (tamam) { tamam = false; yield return Iste(Post(araci + "/bitir", "{}", bilet), (o, e) => { h = e; tamam = o != null; }); }
            if (!tamam) { if (!guncelle) Yaz(yerel, null); else Yaz(yerel, eski); Bitir("Gönderilemedi: " + (h ?? "bağlantı koptu"), true); yield break; }
            yield return Izle(yerel);
        }
        static UnityWebRequest Dosya(string url, byte[] veri, string bilet)
        {
            UnityWebRequest r = UnityWebRequest.Put(url, veri); r.SetRequestHeader("Content-Type", "application/octet-stream"); r.SetRequestHeader("X-Bilet", bilet); return r;
        }

        /// <summary>Gonderilen modun kontrol sonucunu bekler.</summary>
        IEnumerator Izle(string yerel)
        {
            Kayit k = Al(yerel); if (k == null || k.bilet == "") { mesgul = false; yield break; }
            De("Kontrol ediliyor... (birkaç dakika sürebilir)");
            for (int i = 0; i < 72; i++)
            {
                string d = "", m = "", no = "";
                yield return Biletli(UnityWebRequest.Get(araci + "/durum"), k.bilet, (o, e) => { d = Al_(o, "durum"); m = Al_(o, "mesaj"); no = Al_(o, "mod"); });
                if (d == "yayinda") { k.id = no; k.bilet = ""; Yaz(yerel, k); Bitir("Kabul edildi! Modun yayında."); yield break; }
                if (d == "red") { k.bilet = ""; Yaz(yerel, k.id == "" ? null : k); Bitir("Reddedildi: " + m, true); yield break; }
                if (d == "yukleniyor") { k.bilet = ""; Yaz(yerel, k.id == "" ? null : k); Bitir("Yükleme yarım kalmış, yeniden gönder.", true); yield break; }
                float son = Time.unscaledTime + 5; while (Time.unscaledTime < son) yield return null;
            }
            Bitir("Kontrol hâlâ sürüyor. Sonra bu sayfayı yeniden aç.");
        }
        IEnumerator Biletli(UnityWebRequest r, string bilet, Action<Dictionary<string, object>, string> son) { r.SetRequestHeader("X-Bilet", bilet); return Iste(r, son); }

        /// <summary>Sayfa acilinca: yarim kalan kontrol ya da bekleyen silme var mi bakar.</summary>
        public void Bak(string yerel)
        {
            if (mesgul) return; Kayit k = Al(yerel); if (k == null) return;
            if (k.bilet != "") { mesgul = true; StartCoroutine(Devam(yerel)); } else if (k.silme) { mesgul = true; StartCoroutine(SilmeBak(yerel)); }
        }
        IEnumerator Devam(string yerel) { yield return Adres(); if (mesgul) yield return Izle(yerel); }

        public void Sil(string yerel) { Kayit k = Al(yerel); if (mesgul || k == null || k.id == "" || k.silme) return; mesgul = true; StartCoroutine(Silme(yerel, k)); }
        IEnumerator Silme(string yerel, Kayit k)
        {
            De("Silme isteği gönderiliyor..."); yield return Adres(); if (!mesgul) yield break;
            string robot = null; yield return Robot(x => robot = x); if (robot == null) yield break;
            string h = null; bool tamam = false;
            yield return Iste(Post(araci + "/sil", Json_("mod", Tirnak(k.id), "sifre", Tirnak(k.sifre), "robot", robot)), (o, e) => { h = e; tamam = o != null; });
            if (!tamam) { Bitir(h ?? "Gönderilemedi.", true); yield break; }
            k.silme = true; Yaz(yerel, k); Bitir("Onay bekleniyor... Site sahibi onaylayınca silinir.");
        }
        /// <summary>Site listesine bir kez bakar: mod gittiyse onaylanmis, "silme: red" ise reddedilmis demektir.</summary>
        IEnumerator SilmeBak(string yerel)
        {
            Kayit k = Al(yerel); if (k == null) { mesgul = false; yield break; }
            List<object> l = null; object v;
            yield return Iste(UnityWebRequest.Get(ModIndir.DEPO + "liste.json?" + DateTime.UtcNow.Ticks / 100000000), (o, e) => { if (o != null && o.TryGetValue("modlar", out v)) l = v as List<object>; });
            Dictionary<string, object> m = null; if (l != null) foreach (object q in l) { Dictionary<string, object> d = q as Dictionary<string, object>; if (d != null && Al_(d, "id") == k.id) m = d; }
            if (l != null && m == null) { Yaz(yerel, null); Bitir("Silindi: mod siteden kaldırıldı."); }
            else if (m != null && Al_(m, "silme") == "red") { k.silme = false; Yaz(yerel, k); Bitir("Silme reddedildi, mod duruyor.", true); }
            else Bitir("Onay bekleniyor... Site sahibi onaylayınca silinir.");
        }
    }
}
