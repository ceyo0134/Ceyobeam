using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Ceyobeam.Cekirdek;
using UnityEngine;
using UnityEngine.Networking;

namespace Ceyobeam
{
    /// <summary>Mod sitesindeki listeyi okur, resimleri ve arabalari indirir. Internet yoksa oyunun geri kalani etkilenmez.</summary>
    public class ModIndir : MonoBehaviour
    {
        public const string SITE = "https://ceyo0134.github.io/ceyobeam-modlar/"; public const string DEPO = "https://raw.githubusercontent.com/ceyo0134/ceyobeam-modlar/gh-pages/";
        static readonly Regex Guvenli = new Regex(@"^https://github\.com/ceyo0134/ceyobeam-modlar/releases/download/[\w.\-]+/[\w.\-]+\.cybem$");
        public class Mod { public string id, ad, yapan, url, resim, sha; public long boyut; public int surum, indirme; public Texture2D doku; public bool resimIstendi; public string yerel; }
        public readonly List<Mod> liste = new List<Mod>(); public bool yukleniyor, iniyor; public string durum = ""; public bool hata; public Action degisti; float sonListe = -999;

        void De(string s, bool h = false) { durum = s; hata = h; if (degisti != null) degisti(); }
        static string Yazi(Dictionary<string, object> o, string k) { object v; return o.TryGetValue(k, out v) && v is string ? (string)v : ""; }
        static double Sayi(Dictionary<string, object> o, string k) { object v; return o.TryGetValue(k, out v) && v is double ? (double)v : 0; }

        public void Yenile(bool zorla = false) { if (yukleniyor || iniyor || !zorla && liste.Count > 0 && Time.unscaledTime - sonListe < 120) { De(durum, hata); return; } StartCoroutine(ListeAl()); }
        IEnumerator ListeAl()
        {
            yukleniyor = true; De("Liste alınıyor...");
            using (UnityWebRequest r = UnityWebRequest.Get(DEPO + "liste.json?" + DateTime.UtcNow.Ticks / 600000000))
            {
                r.timeout = 20; yield return r.SendWebRequest(); yukleniyor = false;
                if (r.result != UnityWebRequest.Result.Success) { De("Liste alınamadı. İnternetini kontrol edip yeniden dene.", true); yield break; }
                try
                {
                    Dictionary<string, Texture2D> eski = new Dictionary<string, Texture2D>(); foreach (Mod m in liste) if (m.doku != null) eski[m.resim] = m.doku; liste.Clear();
                    foreach (object q in (List<object>)((Dictionary<string, object>)Json.Oku(r.downloadHandler.text))["modlar"])
                    {
                        Dictionary<string, object> o = q as Dictionary<string, object>; if (o == null) continue; Mod m = new Mod { id = Yazi(o, "id"), ad = Yazi(o, "ad"), yapan = Yazi(o, "yapan"), url = Yazi(o, "url"), resim = Yazi(o, "resim"), sha = Yazi(o, "sha"), boyut = (long)Sayi(o, "boyut"), surum = (int)Sayi(o, "surum"), indirme = (int)Sayi(o, "indirme") };
                        if (!Guvenli.IsMatch(m.url) || m.sha.Length != 64 || m.boyut <= 0 || m.boyut > 101L << 20) continue; try { m.yerel = Modlar.AdBul(m.ad + ".cybem"); } catch (ModHata) { continue; }
                        Texture2D t; if (eski.TryGetValue(m.resim, out t)) { m.doku = t; m.resimIstendi = true; eski.Remove(m.resim); } liste.Add(m);
                    }
                    foreach (Texture2D t in eski.Values) Destroy(t); sonListe = Time.unscaledTime; De(liste.Count == 0 ? "Henüz mod yok. SİTEYİ AÇ'a basıp ilk modu sen gönder." : "Bir arabaya dokun, iner ve sürmeye hazır olur.");
                }
                catch (Exception e) { Debug.LogWarning("mod listesi: " + e.Message); De("Liste okunamadı. Biraz sonra yeniden dene.", true); }
            }
        }

        public void ResimIste(Mod m) { if (m.resimIstendi || !Regex.IsMatch(m.resim, @"^resim/[a-z0-9\-]+\.jpg$")) return; m.resimIstendi = true; StartCoroutine(ResimAl(m)); }
        IEnumerator ResimAl(Mod m)
        {
            using (UnityWebRequest r = UnityWebRequestTexture.GetTexture(DEPO + m.resim, true)) { r.timeout = 20; yield return r.SendWebRequest(); if (r.result == UnityWebRequest.Result.Success) { m.doku = DownloadHandlerTexture.GetContent(r); m.doku.wrapMode = TextureWrapMode.Clamp; } else m.resimIstendi = false; }
            if (degisti != null) degisti();
        }

        /// <summary>Telefondaki modlardan sitede yayinda olanlarin ozetleri (en cok 20).</summary>
        public IEnumerator Yayindakiler(Action<string> son)
        {
            Yenile(true); while (yukleniyor) yield return null;
            List<string> l = new List<string>();
            foreach (string ad in Modlar.Liste())
            {
                if (ad == "" || l.Count >= 20) continue; string sha = null; try { sha = Modlar.Ozet(Modlar.Dosya(ad)); } catch (Exception e) { Debug.LogWarning("oda modu: " + e.Message); }
                if (sha != null && liste.Exists(x => x.sha == sha)) l.Add(sha); yield return null;
            }
            son(string.Join(",", l.ToArray()));
        }

        /// <summary>Online icin: bu dosya sitede yayinda mi? son(null) evet, degilse nedeni.</summary>
        public IEnumerator Sitede(string sha, Action<string> son)
        {
            Yenile(true); while (yukleniyor) yield return null;
            if (liste.Exists(x => x.sha == sha)) son(null); else son(hata ? "Mod listesi alınamadı. İnternetini kontrol et." : "Seçili mod GitHub'da yok. Önce MOD GÖNDER ile gönder ya da başka araba seç.");
        }

        /// <summary>Online: baska oyuncunun modunu yalniz bellege indirir. Sitede yoksa ya da inmezse son(null, neden).</summary>
        public IEnumerator Getir(string ad, string sha, Action<int> yuzde, Action<byte[], string> son)
        {
            Yenile(true); while (yukleniyor) yield return null;
            Mod m = liste.Find(x => x.sha == sha) ?? liste.Find(x => string.Equals(x.yerel, ad, StringComparison.OrdinalIgnoreCase));
            if (m == null) { son(null, hata ? "mod listesi alınamadı" : "mod sitesinde yok"); yield break; }
            using (UnityWebRequest r = UnityWebRequest.Get(m.url))
            {
                r.SendWebRequest(); ulong alinan = 0; float dur = Time.unscaledTime; int bildirilen = -25;
                while (!r.isDone) { if (r.downloadedBytes != alinan) { alinan = r.downloadedBytes; dur = Time.unscaledTime; } if (Time.unscaledTime - dur > 30) { r.Abort(); break; } int p = Mathf.Clamp((int)(alinan * 100 / (ulong)m.boyut), 0, 99); if (p >= bildirilen + 25) { bildirilen = p; yuzde(p); } yield return null; }
                if (r.result != UnityWebRequest.Result.Success) { son(null, "indirilemedi"); yield break; }
                byte[] d = r.downloadHandler.data; if (d.Length != m.boyut || Modlar.Ozet(d) != m.sha) { son(null, "dosya bozuk indi"); yield break; }
                son(d, null);
            }
        }

        /// <summary>0 yok, 1 yuklu, 2 yeni surumu var.</summary>
        public int Hal(Mod m) { return !Modlar.Kurulu(m.yerel) ? 0 : PlayerPrefs.GetString("inen:" + m.yerel, "") == m.id + ":" + m.surum ? 1 : 2; }
        public void Sec(Mod m) { if (iniyor || Oyun.I.yukleme != null) { De("Önceki araba bitsin, sonra bas."); return; } if (Hal(m) == 1) { Oyun.I.AracSec(m.yerel); return; } StartCoroutine(Indir(m)); }
        IEnumerator Indir(Mod m)
        {
            iniyor = true; string y = Path.Combine(Application.temporaryCachePath, "inen.cybem"), h = null; if (File.Exists(y)) File.Delete(y);
            using (UnityWebRequest r = new UnityWebRequest(m.url, UnityWebRequest.kHttpVerbGET))
            {
                r.downloadHandler = new DownloadHandlerFile(y) { removeFileOnAbort = true }; r.SendWebRequest(); ulong son = 0; float dur = Time.unscaledTime;
                while (!r.isDone) { if (r.downloadedBytes != son) { son = r.downloadedBytes; dur = Time.unscaledTime; } if (Time.unscaledTime - dur > 30) { r.Abort(); break; } De(m.ad + " iniyor  %" + Mathf.Clamp((int)(son * 100 / (ulong)m.boyut), 0, 100)); yield return new WaitForSecondsRealtime(.2f); }
                if (r.result != UnityWebRequest.Result.Success) h = r.error != null && r.responseCode == 404 ? "Bu mod kaldırılmış." : "İndirme yarıda kesildi. Yeniden dene.";
            }
            if (h == null)
            {
                try { if (new FileInfo(y).Length != m.boyut) h = "Dosya eksik indi. Yeniden dene."; else using (SHA256 s = SHA256.Create()) using (FileStream f = File.OpenRead(y)) if (BitConverter.ToString(s.ComputeHash(f)).Replace("-", "").ToLowerInvariant() != m.sha) h = "Dosya bozuk indi. Yeniden dene."; }
                catch (Exception e) { h = "Dosya yazılamadı: " + e.Message; }
            }
            iniyor = false; if (h != null) { De(h, true); if (File.Exists(y)) File.Delete(y); yield break; }
            while (Oyun.I.yukleme != null) yield return null; De(m.ad + " indi, araba kuruluyor..."); Oyun.I.InenYukle(m.yerel, y, m.id + ":" + m.surum);
        }
    }
}
