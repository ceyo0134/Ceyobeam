using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Ceyobeam.Cekirdek;
using Unity.Collections;
using Unity.Networking.Transport;
using Unity.Networking.Transport.Relay;
using Unity.Networking.Transport.Utilities;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Lobbies;
using Unity.Services.Lobbies.Models;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using UnityEngine;

namespace Ceyobeam
{
    /// <summary>
    /// Online oyun: oda listesi Unity Lobby'de, baglanti Unity Relay uzerinden. Odayi kuran telefon ortadadir.
    /// Mesaj duzeni Cekirdek/Oda.cs icinde; burada yalniz baglanti vardir.
    /// </summary>
    public class Online : MonoBehaviour
    {
        const string SIFRE_ON = "ceyobeam:";                 // servis en az 8 harf sifre ister
        public string durum = "", odaAdi = ""; public bool hata, mesgul, bagli; public int kisi = 4;
        public bool Acik { get { return driver.IsCreated; } }
        public readonly List<Lobby> odalar = new List<Lobby>();
        public Action degisti; public int tamir; Oyun o;

        NetworkDriver driver; NetworkPipeline guvenli; bool kuran; Oda oda; string odaNo = "";
        class Hat { public NetworkConnection c; public float son; }
        readonly Dictionary<int, Hat> hatlar = new Dictionary<int, Hat>(); int hatSayac, deneme; readonly Dictionary<int, string> kimlikler = new Dictionary<int, string>();
        float gonderT, kalpT, hasarT, zorlaT, sonT, listeT; long sonImza; int sonKisi;

        public void Kur(Oyun oyun) { o = oyun; }
        void De(string s, bool h = false) { durum = s; hata = h; if (degisti != null) degisti(); }
        public int Oyuncu { get { return oda == null ? 0 : oda.Oyuncu; } }

        static Task giris;
        /// <summary>Oda listesi giris yaparken ODA KUR'a basilirsa ikinci giris baslatilmaz, ayni is beklenir.</summary>
        Task Giris()
        {
            if (giris == null || giris.IsCompleted && (giris.IsFaulted || giris.IsCanceled || !AuthenticationService.Instance.IsSignedIn)) giris = GirisYap();
            return giris;
        }
        async Task GirisYap()
        {
            if (string.IsNullOrEmpty(Application.cloudProjectId)) throw new InvalidOperationException("Online bu sürümde kurulmadı.");
            if (Application.internetReachability == NetworkReachability.NotReachable) throw new InvalidOperationException("İnternet yok.");
            if (UnityServices.State != ServicesInitializationState.Initialized) await UnityServices.InitializeAsync();
            if (!AuthenticationService.Instance.IsSignedIn) await AuthenticationService.Instance.SignInAnonymouslyAsync();
        }
        static string Acikla(Exception e)
        {
            LobbyServiceException l = e as LobbyServiceException;
            if (l != null)
            {
                if (l.Reason == LobbyExceptionReason.IncorrectPassword) return "Şifre yanlış.";
                if (l.Reason == LobbyExceptionReason.LobbyFull) return "Oda dolu.";
                if (l.Reason == LobbyExceptionReason.LobbyNotFound) return "Oda kapanmış. YENİLE'ye bas.";
                if (l.Reason == LobbyExceptionReason.RateLimited) return "Çok hızlı bastın, biraz bekle.";
            }
            if (e is InvalidOperationException) return e.Message;
            string m = e.Message ?? ""; if (m.Length > 90) m = m.Substring(0, 90);
            return "Bağlanamadı: " + m;
        }

        public async void Listele()
        {
            if (mesgul || Acik || Time.unscaledTime < listeT) return; listeT = Time.unscaledTime + 1.2f; int bu = ++deneme; De("Odalar aranıyor...");
            try
            {
                await Giris(); QueryResponse q = await LobbyService.Instance.QueryLobbiesAsync();
                if (bu != deneme || this == null) return;
                odalar.Clear(); foreach (Lobby l in q.Results) { DataObject v; if (l.Data != null && l.Data.TryGetValue("v", out v) && v.Value == Oda.SURUM.ToString()) odalar.Add(l); }
                De(odalar.Count == 0 ? "Açık oda yok. Sen bir tane kur." : "Girmek istediğin odaya dokun.");
            }
            catch (Exception e) { Debug.LogWarning("online liste: " + e); if (bu == deneme) De(Acikla(e), true); }
        }

        Oda.AracBilgi Benim()
        {
            Oda.AracBilgi a = new Oda.AracBilgi { ad = o.aracAd, ayar = o.ayar.Yaz() };
            if (o.aracAd != "") a.sha = Modlar.Ozet(Modlar.Dosya(o.aracAd));
            return a;
        }
        /// <summary>null: araba odada kullanilabilir (oyunun kendi arabasi ya da sitede yayinda olan mod).</summary>
        Task<string> Denetle(string sha)
        {
            TaskCompletionSource<string> t = new TaskCompletionSource<string>();
            if (sha == "") t.SetResult(null); else o.StartCoroutine(o.ui.Indirici.Sitede(sha, s => t.SetResult(s)));
            return t.Task;
        }
        string odaModlari = "";
        /// <summary>Odadayken araba degisince digerlerine haber verir. Sitede olmayan mod digerlerinde Bavara gorunur.</summary>
        public async void AracDegisti()
        {
            if (!bagli || oda == null) return; Oda simdiki = oda;
            try
            {
                Oda.AracBilgi a = Benim(); string neden = await Denetle(a.sha);
                if (this == null || oda != simdiki || a.ad != o.aracAd) return;      // bu arada cikildi ya da araba yine degisti
                if (neden != null) { o.ui.Bildir(neden + " Diğerleri seni Bavara görüyor."); a = new Oda.AracBilgi(); }
                oda.AracDegisti(a); sonImza = 0; zorlaT = 0;
            }
            catch (Exception e) { Debug.LogWarning("online araba degisimi: " + e); }
        }

        public async void OdaKur(string ad, string sifre, int enCok, string modlar)
        {
            if (mesgul || Acik) return; if (o.yukleme != null) { De("Araban yüklensin, sonra bas.", true); return; }
            mesgul = true; int bu = ++deneme; De("Oda kuruluyor..."); string kurulan = "";
            try
            {
                Oda.AracBilgi benim = Benim(); string neden = await Denetle(benim.sha); if (neden != null) throw new InvalidOperationException(neden); await Giris();
                if (bu != deneme || this == null) return;
                odaModlari = "";
                Allocation a = await RelayService.Instance.CreateAllocationAsync(enCok - 1); string kod = await RelayService.Instance.GetJoinCodeAsync(a.AllocationId);
                if (bu != deneme || this == null) return;
                Baslat(AllocationUtils.ToRelayServerData(a, "dtls"));
                if (driver.Bind(NetworkEndpoint.AnyIpv4) != 0 || driver.Listen() != 0) throw new InvalidOperationException("Oda açılamadı.");
                CreateLobbyOptions s = new CreateLobbyOptions
                {
                    Password = sifre == "" ? null : SIFRE_ON + sifre,
                    Data = new Dictionary<string, DataObject> { { "v", new DataObject(DataObject.VisibilityOptions.Public, Oda.SURUM.ToString()) }, { "r", new DataObject(DataObject.VisibilityOptions.Member, kod) } }
                };
                if (modlar != "") s.Data["m"] = new DataObject(DataObject.VisibilityOptions.Member, modlar);
                Lobby l = await LobbyService.Instance.CreateLobbyAsync(ad, enCok, s); kurulan = l.Id;
                if (bu != deneme || this == null) { Sil(kurulan); return; }
                kuran = true; odaNo = l.Id; odaAdi = ad; kisi = enCok; mesgul = false;
                oda = new Oda(true, enCok, o.konum, benim, AuthenticationService.Instance.PlayerId); Bagla();
                bagli = true; sonKisi = 1; o.OnlineBasladi(0, o.konum); o.OdaModlariAl(modlar.Split(',')); De("Oda hazır. Arkadaşların listeden \"" + ad + "\" odasına girsin.");
            }
            catch (Exception e) { Debug.LogWarning("online kur: " + e); if (kurulan != "") Sil(kurulan); if (bu == deneme) { Kapat(); De(Acikla(e), true); } }
        }

        public async void Katil(Lobby l, string sifre)
        {
            if (mesgul || Acik) return; if (o.yukleme != null) { De("Araban yüklensin, sonra bas.", true); return; }
            mesgul = true; int bu = ++deneme; De("Odaya giriliyor..."); string girilen = "";
            try
            {
                Oda.AracBilgi benim = Benim(); string neden = await Denetle(benim.sha); if (neden != null) throw new InvalidOperationException(neden); await Giris();
                if (bu != deneme || this == null) return;
                JoinLobbyByIdOptions s = new JoinLobbyByIdOptions { Password = l.HasPassword ? SIFRE_ON + sifre : null };
                Lobby g = await LobbyService.Instance.JoinLobbyByIdAsync(l.Id, s); girilen = g.Id;
                if (bu != deneme || this == null) { Cik(girilen); return; }
                DataObject md; odaModlari = g.Data.TryGetValue("m", out md) ? md.Value : "";
                JoinAllocation a = await RelayService.Instance.JoinAllocationAsync(g.Data["r"].Value);
                if (bu != deneme || this == null) { Cik(girilen); return; }
                Baslat(AllocationUtils.ToRelayServerData(a, "dtls"));
                kuran = false; odaNo = girilen; odaAdi = g.Name; kisi = g.MaxPlayers;
                oda = new Oda(false, kisi, 0, benim, AuthenticationService.Instance.PlayerId); Bagla();
                hatlar[0] = new Hat { c = driver.Connect(), son = Time.unscaledTime };
            }
            catch (Exception e)
            {
                Debug.LogWarning("online katil: " + e); if (girilen != "") Cik(girilen);
                if (bu == deneme) { Kapat(); De(l.HasPassword && e is LobbyServiceException && girilen == "" ? Acikla(e) + " Şifreyi kontrol et." : Acikla(e), true); }
            }
        }

        void Baslat(RelayServerData veri)
        {
            NetworkSettings s = new NetworkSettings(); s.WithRelayParameters(ref veri);
            s.WithReliableStageParameters(windowSize: 32); s.WithNetworkConfigParameters(sendQueueCapacity: 512, receiveQueueCapacity: 512);
            driver = NetworkDriver.Create(s); guvenli = driver.CreatePipeline(typeof(ReliableSequencedPipelineStage)); hatlar.Clear(); kimlikler.Clear(); hatSayac = 0;
        }

        void Bagla()
        {
            oda.Gonder = Gonder;
            oda.Kes = no => { Hat h; if (hatlar.TryGetValue(no, out h)) { driver.Disconnect(h.c); hatlar.Remove(no); oda.Koptu(no); } };
            oda.Girdim = (no, konum) => { bagli = true; mesgul = false; o.OnlineBasladi(no, konum); o.OdaModlariAl(odaModlari.Split(',')); De("Odadasın. Arabalar yükleniyor olabilir."); };
            oda.AracGeldi = (no, a) => o.OnlineArac(no, a);
            oda.HasarGeldi = (no, v) => o.OnlineHasar(no, v);
            oda.DurumGeldi = (no, h, onar) => o.OnlineDurum(no, h, onar);
            oda.Gitti = no => { o.OnlineGitti(no); string k; if (kuran && kimlikler.TryGetValue(no, out k)) { kimlikler.Remove(no); At(odaNo, k); } };
            oda.OyuncuKimlik = (no, k) => kimlikler[no] = k;
        }

        bool Gonder(int no, byte[] m, bool garanti)
        {
            Hat h; if (!driver.IsCreated || !hatlar.TryGetValue(no, out h)) return false;
            DataStreamWriter w; if (driver.BeginSend(garanti ? guvenli : NetworkPipeline.Null, h.c, out w, m.Length) != 0) return false;
            for (int i = 0; i < m.Length; i++) w.WriteByte(m[i]);
            return driver.EndSend(w) >= 0;
        }

        static async void Sil(string id) { try { await LobbyService.Instance.DeleteLobbyAsync(id); } catch (Exception e) { Debug.LogWarning("oda sil: " + e.Message); } }
        static async void At(string id, string kimlik) { try { await LobbyService.Instance.RemovePlayerAsync(id, kimlik); } catch (Exception e) { Debug.LogWarning("odadan cikar: " + e.Message); } }
        static void Cik(string id) { At(id, AuthenticationService.Instance.PlayerId); }

        public void Ayril() { deneme++; bool vardi = Acik || mesgul; Kapat(); if (vardi) De("Odadan çıkıldı."); }
        void Kapat()
        {
            bool vardi = bagli; bagli = mesgul = false;
            if (odaNo != "") { if (kuran) Sil(odaNo); else Cik(odaNo); odaNo = ""; }
            if (driver.IsCreated) { foreach (Hat h in hatlar.Values) driver.Disconnect(h.c); driver.ScheduleUpdate().Complete(); driver.Dispose(); }
            hatlar.Clear(); oda = null; odalar.Clear(); if (vardi && o != null) o.OnlineBitti();
        }
        void OnDestroy() { o = null; Kapat(); }
        void Koptu(string neden) { Kapat(); De(neden, true); o.ui.Bildir(neden); }

        /// <summary>Oyun dongusunden, fizik is parcacigi dururken cagrilir.</summary>
        public void Isle()
        {
            if (!driver.IsCreated || oda == null) return; driver.ScheduleUpdate().Complete();
            float simdi = Time.unscaledTime;
            if (simdi - sonT > 3) foreach (Hat h in hatlar.Values) h.son = simdi;      // uygulama arkadaydi: hemen kopmus sayma
            sonT = simdi;
            if (kuran)
            {
                NetworkConnection c;
                while ((c = driver.Accept()) != default(NetworkConnection)) { int no = ++hatSayac; hatlar[no] = new Hat { c = c, son = simdi }; oda.Baglandi(no); }
            }
            foreach (int no in new List<int>(hatlar.Keys))
            {
                Hat h; DataStreamReader r; NetworkEvent.Type t;
                while (oda != null && hatlar.TryGetValue(no, out h) && (t = driver.PopEventForConnection(h.c, out r)) != NetworkEvent.Type.Empty)
                {
                    h.son = simdi;
                    if (t == NetworkEvent.Type.Connect) oda.Baglandi(no);
                    else if (t == NetworkEvent.Type.Disconnect) { Dustu(no); break; }
                    else if (t == NetworkEvent.Type.Data) { byte[] m = new byte[r.Length]; for (int i = 0; i < m.Length; i++) m[i] = r.ReadByte(); oda.Veri(no, m); }
                }
                if (oda == null) return;
                if (hatlar.TryGetValue(no, out h) && simdi - h.son > 20) { driver.Disconnect(h.c); Dustu(no); if (oda == null) return; }
            }
            if (!bagli) return;
            if (kuran) { kalpT -= Time.unscaledDeltaTime; if (kalpT <= 0) { kalpT = 14; Kalp(); } if (oda.Oyuncu != sonKisi) { sonKisi = oda.Oyuncu; if (degisti != null) degisti(); } }
            gonderT -= Time.unscaledDeltaTime; if (gonderT <= 0) { gonderT = .05f; oda.DurumYolla(o.OnlineBen(), tamir); }
            hasarT -= Time.unscaledDeltaTime; zorlaT -= Time.unscaledDeltaTime;
            if (hasarT <= 0) { hasarT = .5f; long imza = o.arac.HasarImza(); if (imza != sonImza || zorlaT <= 0) { sonImza = imza; zorlaT = 4; oda.HasarYolla(o.arac.HasarYaz()); } }
            oda.Adim();
        }
        void Dustu(int no)
        {
            hatlar.Remove(no);
            if (!kuran) Koptu(bagli ? "Oda kapandı." : "Odaya girilemedi."); else oda.Koptu(no);
        }
        async void Kalp() { try { await LobbyService.Instance.SendHeartbeatPingAsync(odaNo); } catch (Exception e) { Debug.LogWarning("oda kalp: " + e.Message); } }
    }
}
