using System;
using Ceyobeam.Cekirdek;
using Unity.Collections;
using Unity.Networking.Transport;
using Unity.Networking.Transport.Relay;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using UnityEngine;

namespace Ceyobeam
{
    /// <summary>
    /// Iki kisilik online oyun. Unity Relay uzerinden: biri oda kurar, digeri oda koduyla girer.
    /// Herkes kendi arabasini kendi telefonunda hesaplar; karsiya yer, yon, hiz ve girdi gider.
    /// </summary>
    public class Online : MonoBehaviour
    {
        const byte SURUM = 1;
        public string kod = "", durum = ""; public bool hata, mesgul, bagli; public bool Acik { get { return driver.IsCreated; } }
        public Action degisti; Oyun o;
        NetworkDriver driver; NetworkConnection bag; bool kuran; float gonderT, sonGelen; int deneme, sonTamir = -1; public int tamir;
        readonly float[] d = new float[AgDurum.SAYI];

        public void Kur(Oyun oyun) { o = oyun; }
        void De(string s, bool h = false) { durum = s; hata = h; if (degisti != null) degisti(); }

        async System.Threading.Tasks.Task Giris()
        {
            if (string.IsNullOrEmpty(Application.cloudProjectId)) throw new InvalidOperationException("YOK");
            if (UnityServices.State != ServicesInitializationState.Initialized) await UnityServices.InitializeAsync();
            if (!AuthenticationService.Instance.IsSignedIn) await AuthenticationService.Instance.SignInAnonymouslyAsync();
        }
        void Hata(Exception e)
        {
            Debug.LogWarning("online: " + e); Kapat();
            De(e.Message == "YOK" ? "Online bu sürümde henüz kurulmadı." : Application.internetReachability == NetworkReachability.NotReachable ? "İnternet yok." : "Bağlanamadı. Kodu ve interneti kontrol et, tekrar dene.", true);
        }

        public async void OdaKur()
        {
            if (mesgul || Acik) return; mesgul = true; int bu = ++deneme; De("Oda kuruluyor...");
            try
            {
                await Giris(); Allocation a = await RelayService.Instance.CreateAllocationAsync(1); string k = await RelayService.Instance.GetJoinCodeAsync(a.AllocationId);
                if (bu != deneme || this == null) return;
                Baslat(AllocationUtils.ToRelayServerData(a, "dtls"));
                if (driver.Bind(NetworkEndpoint.AnyIpv4) != 0 || driver.Listen() != 0) throw new Exception("dinlenemedi");
                kuran = true; kod = k; mesgul = false; De("Oda hazır. Kodu arkadaşına söyle, o girene kadar oyunu kapatma.");
            }
            catch (Exception e) { if (bu == deneme) Hata(e); }
        }
        public async void Katil(string girilen)
        {
            if (mesgul || Acik) return; girilen = (girilen ?? "").Trim().ToUpperInvariant(); if (girilen.Length < 6) { De("Önce oda kodunu yaz.", true); return; }
            mesgul = true; int bu = ++deneme; De("Odaya giriliyor...");
            try
            {
                await Giris(); JoinAllocation a = await RelayService.Instance.JoinAllocationAsync(girilen);
                if (bu != deneme || this == null) return;
                Baslat(AllocationUtils.ToRelayServerData(a, "dtls"));
                kuran = false; kod = girilen; bag = driver.Connect(); sonGelen = Time.unscaledTime;
            }
            catch (Exception e) { if (bu == deneme) Hata(e); }
        }
        void Baslat(RelayServerData veri)
        {
            NetworkSettings s = new NetworkSettings(); s.WithRelayParameters(ref veri); driver = NetworkDriver.Create(s); bag = default(NetworkConnection);
        }
        public void Ayril() { deneme++; bool vardi = Acik || mesgul; Kapat(); if (vardi) De("Odadan çıkıldı."); }
        void Kapat()
        {
            bool vardi = bagli; bagli = mesgul = false; kod = ""; sonTamir = -1;
            if (driver.IsCreated) { if (bag.IsCreated) { driver.Disconnect(bag); driver.ScheduleUpdate().Complete(); } driver.Dispose(); }
            bag = default(NetworkConnection); if (vardi && o != null) o.OnlineBitti();
        }
        void OnDestroy() { o = null; Kapat(); }

        void Baglandi() { bagli = true; mesgul = false; sonGelen = Time.unscaledTime; o.OnlineBasladi(kuran); De("Bağlandı. İyi çarpışmalar!"); }
        void Koptu(string neden) { Kapat(); De(neden, true); o.ui.Bildir(neden); }

        /// <summary>Oyun dongusunden, fizik is parcacigi dururken cagrilir.</summary>
        public void Isle()
        {
            if (!driver.IsCreated) return; driver.ScheduleUpdate().Complete();
            if (kuran)
            {
                NetworkConnection c;
                while ((c = driver.Accept()) != default(NetworkConnection))
                {
                    if (bagli) { driver.Disconnect(c); continue; }      // oda dolu
                    bag = c; Baglandi();
                }
            }
            if (bag.IsCreated)
            {
                DataStreamReader r; NetworkEvent.Type t;
                while (driver.IsCreated && (t = driver.PopEventForConnection(bag, out r)) != NetworkEvent.Type.Empty)
                {
                    if (t == NetworkEvent.Type.Connect) Baglandi();
                    else if (t == NetworkEvent.Type.Disconnect) { Koptu(bagli ? "Diğer oyuncu ayrıldı." : "Odaya girilemedi."); return; }
                    else if (t == NetworkEvent.Type.Data) Oku(ref r);
                }
            }
            if (!bagli) { if (!kuran && bag.IsCreated && Time.unscaledTime - sonGelen > 20) Koptu("Oda cevap vermedi."); return; }
            if (Time.unscaledTime - sonGelen > 12) { Koptu("Bağlantı koptu."); return; }
            gonderT -= Time.unscaledDeltaTime; if (gonderT <= 0) { gonderT = .05f; Gonder(); }
        }
        void Oku(ref DataStreamReader r)
        {
            if (!bagli || r.Length != 3 + AgDurum.SAYI * 4 || r.ReadByte() != SURUM) return;
            int vites = r.ReadByte(), tm = r.ReadByte(); for (int i = 0; i < d.Length; i++) d[i] = r.ReadFloat();
            AgDurum h = new AgDurum(); if (!h.Oku(d)) return; h.vites = Mathf.Clamp(vites, 0, 8); h.tamir = tm; sonGelen = Time.unscaledTime;
            bool onar = sonTamir >= 0 && tm != sonTamir; sonTamir = tm; o.OnlineDurum(h, onar);
        }
        void Gonder()
        {
            AgDurum h = o.OnlineBen(); DataStreamWriter w; if (driver.BeginSend(bag, out w) != 0) return;
            w.WriteByte(SURUM); w.WriteByte((byte)h.vites); w.WriteByte((byte)tamir); h.Yaz(d); for (int i = 0; i < d.Length; i++) w.WriteFloat(d[i]);
            driver.EndSend(w);
        }
    }
}
