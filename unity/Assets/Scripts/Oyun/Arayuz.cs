using System;
using System.Collections;
using System.Collections.Generic;
using Ceyobeam.Cekirdek;
using UnityEngine;
using UnityEngine.UI;

namespace Ceyobeam
{
    /// <summary>Dokunmatik kontroller, gostergeler ve menu. Cok parmakli dokunma dogrudan okunur.</summary>
    public class Arayuz : MonoBehaviour
    {
        class Dugme { public RectTransform r; public Image im; public Action bas; public bool basili, menu, tekrar; public Color c; public Text t; public Func<bool> secili; public string ad; }
        readonly List<Dugme> dugmeler = new List<Dugme>(); Oyun o; public Girdi girdi; RectTransform kok, hud, menu; Font font; Sprite yuvar, kutu, ok;
        Dugme sol, sag, gaz, fren, el; Text hizT, vitesT, hasarT, bilgiT, fpsT, kamT, menuBaslik; Image rpm, dirG; float gz, fr, dr, bilgiS, fpsS; int fpsN; readonly List<string> bilgi = new List<string>();
        readonly Dictionary<int, int> parmak = new Dictionary<int, int>();   // parmak -> 0 bakis, 1 dugme
        Vector2 fare; float ikiUzak; public bool MenuAcik { get { return menu.gameObject.activeSelf; } }
        static readonly Color CAM = new Color(.05f, .07f, .10f, .46f), VUR = new Color(1f, .42f, .08f, 1);

        static Sprite Sekil(int n, Func<float, float, float> f, Vector4 kenar)
        {
            Texture2D t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; Color[] c = new Color[n * n];
            for (int j = 0; j < n; j++) for (int i = 0; i < n; i++) c[j * n + i] = new Color(1, 1, 1, Mathf.Clamp01(f(i + .5f - n / 2f, j + .5f - n / 2f) + .5f)); t.SetPixels(c); t.Apply(false, true);
            return Sprite.Create(t, new Rect(0, 0, n, n), Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect, kenar);
        }
        RectTransform Kutu(string ad, Transform ust, Vector2 cap, Vector2 yer, Vector2 boy)
        {
            GameObject g = new GameObject(ad, typeof(RectTransform)); g.transform.SetParent(ust, false); RectTransform r = (RectTransform)g.transform; r.anchorMin = r.anchorMax = r.pivot = cap; r.anchoredPosition = yer; r.sizeDelta = boy; return r;
        }
        Image Resim(RectTransform r, Sprite s, Color c) { Image i = r.gameObject.AddComponent<Image>(); i.sprite = s; i.color = c; i.raycastTarget = false; if (s == kutu) i.type = Image.Type.Sliced; return i; }
        Text Yazi(RectTransform ust, string s, int boy, TextAnchor a, Color c, bool kalin = true)
        {
            RectTransform r = Kutu("yazi", ust, Vector2.one * .5f, Vector2.zero, Vector2.zero); r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; Text t = r.gameObject.AddComponent<Text>(); t.font = font; t.text = s; t.fontSize = boy; t.alignment = a; t.color = c; t.fontStyle = kalin ? FontStyle.Bold : FontStyle.Normal; t.raycastTarget = false; t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow; return t;
        }
        Dugme D(string ad, RectTransform ust, Vector2 cap, Vector2 yer, Vector2 boy, Sprite s, string yazi, int punto, Action bas, bool m = false, Func<bool> sec = null)
        {
            RectTransform r = Kutu(ad, ust, cap, yer, boy); Dugme d = new Dugme { r = r, im = Resim(r, s, CAM), bas = bas, c = m ? new Color(.17f, .21f, .28f, .94f) : CAM, menu = m, secili = sec, ad = ad }; if (yazi != null) d.t = Yazi(r, yazi, punto, TextAnchor.MiddleCenter, Color.white); dugmeler.Add(d); return d;
        }
        void Simge(Dugme d, float aci, float b) { RectTransform r = Kutu("ok", d.r, Vector2.one * .5f, Vector2.zero, Vector2.one * b); Resim(r, ok, Color.white); r.localRotation = Quaternion.Euler(0, 0, aci); }

        public void Kur(Oyun oy)
        {
            o = oy; Input.multiTouchEnabled = true; font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); yuvar = Sekil(128, (x, y) => 62 - Mathf.Sqrt(x * x + y * y), Vector4.zero);
            kutu = Sekil(64, (x, y) => { float a = Mathf.Max(Mathf.Abs(x) - 14, 0), b = Mathf.Max(Mathf.Abs(y) - 14, 0); return 17 - Mathf.Sqrt(a * a + b * b); }, Vector4.one * 22); ok = Sekil(96, (x, y) => Mathf.Min(x + 30, (34 - x) * .5f * 1.05f - Mathf.Abs(y) + 4), Vector4.zero);
            Canvas c = gameObject.AddComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; CanvasScaler s = gameObject.AddComponent<CanvasScaler>(); s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; s.referenceResolution = new Vector2(1280, 720); s.matchWidthOrHeight = 1;
            kok = Kutu("guvenli", transform, Vector2.zero, Vector2.zero, Vector2.zero); hud = Kutu("hud", kok, Vector2.zero, Vector2.zero, Vector2.zero); hud.anchorMax = Vector2.one;
            Vector2 sa = new Vector2(0, 0), sg = new Vector2(1, 0), us = new Vector2(1, 1), ul = new Vector2(0, 1), or = new Vector2(.5f, 0);
            sol = D("sol", hud, sa, new Vector2(34, 34), new Vector2(168, 168), yuvar, null, 0, null); Simge(sol, 180, 92); sag = D("sag", hud, sa, new Vector2(222, 34), new Vector2(168, 168), yuvar, null, 0, null); Simge(sag, 0, 92);
            gaz = D("gaz", hud, sg, new Vector2(-34, 34), new Vector2(150, 206), kutu, "GAZ", 32, null); fren = D("fren", hud, sg, new Vector2(-204, 34), new Vector2(150, 150), kutu, "FREN\nGERİ", 25, null); el = D("el", hud, sg, new Vector2(-374, 34), new Vector2(118, 118), yuvar, "EL\nFRENİ", 21, null);
            Vector2 tb = new Vector2(120, 62); D("menu", hud, us, new Vector2(-24, -20), tb, kutu, "MENÜ", 21, () => Menu(true)); D("sifirla", hud, us, new Vector2(-154, -20), tb, kutu, "SIFIRLA", 21, o.Sifirla); D("cevir", hud, us, new Vector2(-284, -20), tb, kutu, "ÇEVİR", 21, o.Duzelt);
            D("kamera", hud, us, new Vector2(-24, -92), tb, kutu, "KAMERA", 21, () => { o.kam.Degistir(o.kam.mod + 1); Bildir("Kamera: " + Kamera.Ad[o.kam.mod] + (o.kam.mod == Kamera.UCAN ? ". Parmağınla bak, İLERİ ile uç" : "")); }); D("yavas", hud, us, new Vector2(-154, -92), tb, kutu, "AĞIR\nÇEKİM", 19, () => { o.zaman = o.zaman > .9f ? .25f : o.zaman > .2f ? .08f : 1; Bildir(o.zaman > .9f ? "Normal hız" : "Ağır çekim " + (o.zaman > .2f ? "1/4" : "1/12")); }, false, () => o.zaman < .9f); D("far", hud, us, new Vector2(-284, -92), tb, kutu, "FAR", 21, () => o.far = !o.far, false, () => o.far);
            D("arabaKoy", hud, us, new Vector2(-24, -164), tb, kutu, "ARABA\nKOY", 19, () => { Menu(true); KoyAc(); }); D("arabaGec", hud, us, new Vector2(-154, -164), tb, kutu, "ARABAYA\nGEÇ", 19, o.ArabayaGec); D("basaAl", hud, us, new Vector2(-284, -164), tb, kutu, "BAŞA\nAL", 19, o.BasaAl);
            D("motor", hud, us, new Vector2(-414, -20), tb, kutu, "MOTOR", 21, () => { o.kam.rontgen = (o.kam.rontgen + 1) % 3; if (o.kam.rontgen == 2 && (o.kam.mod == 2 || o.kam.mod == 3 || o.kam.mod >= 5)) o.kam.Degistir(0); motP.gameObject.SetActive(o.kam.rontgen > 0); Bildir(o.kam.rontgen == 0 ? "Motor görünümü kapandı" : o.kam.rontgen == 1 ? "Motor görünüyor. Yaklaşmak için bir daha bas" : "Motora yakın. Parmağınla döndür"); }, false, () => o.kam.rontgen > 0); MotorKur();
            D("kaput", hud, us, new Vector2(-414, -92), tb, kutu, "KAPUT", 21, o.KaputTus); dorseD = D("dorse", hud, us, new Vector2(-414, -164), tb, kutu, "DORSE\nBIRAK", 19, o.DorseTus); dorseD.r.gameObject.SetActive(false);
            ucI = D("ucIleri", hud, sa, new Vector2(34, 216), new Vector2(116, 74), kutu, "İLERİ", 20, null); ucG = D("ucGeri", hud, sa, new Vector2(158, 216), new Vector2(116, 74), kutu, "GERİ", 20, null); ucA = D("ucAraba", hud, sa, new Vector2(282, 216), new Vector2(140, 74), kutu, "ARABAYLA\nGİT", 18, () => { o.kam.arabayla = !o.kam.arabayla; Bildir(o.kam.arabayla ? "Kamera arabayla birlikte gidiyor" : "Kamera olduğu yerde duruyor"); }, false, () => o.kam.arabayla); foreach (Dugme q in new[] { ucI, ucG, ucA }) q.r.gameObject.SetActive(false);
            // gosterge
            RectTransform g = Kutu("gosterge", hud, or, new Vector2(0, 22), new Vector2(270, 118)); Resim(g, kutu, new Color(.04f, .05f, .08f, .55f)); hizT = Yazi(g, "0", 62, TextAnchor.UpperCenter, Color.white); hizT.rectTransform.offsetMin = new Vector2(-40, 0); hizT.rectTransform.offsetMax = new Vector2(-40, -2);
            Text km = Yazi(g, "km/s", 20, TextAnchor.UpperRight, new Color(.75f, .8f, .86f), false); km.rectTransform.offsetMax = new Vector2(-20, -40); vitesT = Yazi(g, "D1", 26, TextAnchor.UpperRight, VUR); vitesT.rectTransform.offsetMax = new Vector2(-20, -8);
            RectTransform rz = Kutu("devir", g, sa, new Vector2(18, 16), new Vector2(234, 12)); Resim(rz, kutu, new Color(1, 1, 1, .16f)); RectTransform rd = Kutu("dolu", rz, sa, Vector2.zero, new Vector2(0, 12)); rpm = Resim(rd, null, VUR);
            RectTransform dz = Kutu("direksiyon", hud, or, new Vector2(0, 148), new Vector2(200, 8)); Resim(dz, kutu, new Color(1, 1, 1, .22f)); dirG = Resim(Kutu("uc", dz, Vector2.one * .5f, Vector2.zero, new Vector2(20, 20)), yuvar, Color.white);
            RectTransform h = Kutu("hasar", hud, ul, new Vector2(24, -20), new Vector2(230, 62)); Resim(h, kutu, new Color(.04f, .05f, .08f, .50f)); hasarT = Yazi(h, "", 21, TextAnchor.MiddleCenter, Color.white);
            RectTransform f = Kutu("fps", hud, ul, new Vector2(30, -86), new Vector2(230, 26)); fpsT = Yazi(f, "", 16, TextAnchor.MiddleLeft, new Color(1, 1, 1, .7f), false);
            RectTransform b = Kutu("bilgi", hud, new Vector2(.5f, 1), new Vector2(0, -164), new Vector2(600, 130)); bilgiT = Yazi(b, "", 25, TextAnchor.UpperCenter, Color.white); bilgiT.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, .75f);
            SemaKur(); MenuKur(); ModKur(); KoyKur(); IndirKur(); GonderKur(); OnlineKur(); Menu(true); GuvenliAlan();
        }

        // motor paneli: silindirlerin durumu, su, yag, saft
        RectTransform motP; readonly Image[] silR = new Image[6]; readonly Text[] silY = new Text[6]; Text motT;
        void MotorKur()
        {
            motP = Kutu("motorP", hud, new Vector2(0, 1), new Vector2(130, -116), new Vector2(290, 172)); Resim(motP, kutu, new Color(.04f, .05f, .08f, .62f)); Vector2 ul = new Vector2(0, 1);
            for (int i = 0; i < 6; i++) { RectTransform r = Kutu("sil" + i, motP, ul, new Vector2(12 + i * 45, -10), new Vector2(41, 46)); silR[i] = Resim(r, kutu, Color.white); silY[i] = Yazi(r, (i + 1).ToString(), 22, TextAnchor.MiddleCenter, Color.white); }
            RectTransform t = Kutu("yazilar", motP, ul, new Vector2(14, -60), new Vector2(268, 108)); motT = Yazi(t, "", 18, TextAnchor.UpperLeft, Color.white, false); motP.gameObject.SetActive(false);
        }
        Dugme dorseD, ucI, ucG, ucA;
        void MotorCiz(Arac a)
        {
            bool dv = a.dorse != null; if (dorseD.r.gameObject.activeSelf != dv) dorseD.r.gameObject.SetActive(dv); if (dv) { string dy = a.DorseBagli ? "DORSE\nBIRAK" : "DORSE\nBAĞLA"; if (dorseD.t.text != dy) dorseD.t.text = dy; }
            if (!motP.gameObject.activeSelf) return; double bar = 0;
            for (int i = 0; i < 6; i++) { bool vs = i < a.sil; if (silR[i].gameObject.activeSelf != vs) silR[i].gameObject.SetActive(vs); if (!vs) continue; SilHal h = a.silHal[i]; bar = Math.Max(bar, a.silTepe[i]); silR[i].color = h != SilHal.Saglam ? KOP : Color.Lerp(ACK, new Color(.2f, .58f, .32f, .95f), (float)M.Clamp01(a.silCan[i] * 2 - 1)); silY[i].text = h == SilHal.Patlak ? "X" : h == SilHal.Erimis ? "≈" : h == SilHal.Ezik ? "–" : (i + 1).ToString(); }
            string s = a.bolundu || a.saftKopuk ? "KOPUK" : a.saftEgri > .1 ? "eğri" : "sağlam"; if (a.Cekis == 0) s = "yok (önden çekiş)"; else if (a.MotorArkada && !a.bolundu) s = "yok (motor arkada)"; int ak = 0; for (int w = 0; w < 4; w++) if (a.aksKopuk[w]) ak++;
            motT.text = "Isı " + a.isi.ToString("0") + "°   Su %" + (a.radyator * 100).ToString("0") + "   Yağ %" + (a.yag * 100).ToString("0") + "\nDevir " + (a.devir / 10).ToString("0") + "0   Basınç " + (bar / 1e5).ToString("0") + " bar\nŞaft: " + s + (ak > 0 ? "   Kopuk aks: " + ak : "") + (a.zincirOn || a.zincirArka ? "   Zincir: " + (a.zincirKopuk ? "ikisi kopuk" : a.zincirOn ? "ön kopuk" : "arka kopuk") : "") + "\n" + (a.kilitli ? "MOTOR KİLİTLİ" : a.motorOldu ? "MOTOR ÖLDÜ" : a.zorlama > 1 ? "AŞIRI ZORLANIYOR!" : a.isi > 118 ? "HARARET!" : a.BozukSilindir > 0 ? (6 - a.BozukSilindir) + " silindirle çalışıyor" : "Motor sağlam");
            motT.color = a.motorOldu || a.zorlama > 1 || a.isi > 118 ? new Color(1, .6f, .45f) : Color.white;
        }

        // kus bakisi hasar semasi: beyaz saglam, turuncu acik/ezik, kirmizi kopuk
        readonly Image[] sema = new Image[18];
        void SemaKur()
        {
            RectTransform s = Kutu("sema", hud, new Vector2(0, 1), new Vector2(24, -116), new Vector2(96, 172)); Resim(s, kutu, new Color(.04f, .05f, .08f, .42f));
            float[][] k = { new[] { 0f, 4, 30, 40 }, new[] { 0f, 44, 34, 30 }, new[] { 0f, 71, 44, 9 }, new[] { 0f, -72, 44, 9 }, new[] { 0f, -47, 32, 26 }, new[] { -22f, 12, 7, 24 }, new[] { 22f, 12, 7, 24 }, new[] { -22f, -14, 7, 24 }, new[] { 22f, -14, 7, 24 }, new[] { -30f, 26, 6, 5 }, new[] { 30f, 26, 6, 5 }, new[] { -22f, 44, 7, 32 }, new[] { 22f, 44, 7, 32 },
                new[] { -34f, 46, 9, 22 }, new[] { 34f, 46, 9, 22 }, new[] { -34f, -44, 9, 22 }, new[] { 34f, -44, 9, 22 }, new[] { 0f, 44, 16, 14 } };
            for (int i = 0; i < 18; i++) sema[i] = Resim(Kutu("p" + i, s, Vector2.one * .5f, new Vector2(k[i][0], k[i][1]), new Vector2(k[i][2], k[i][3])), null, Color.white);
        }
        static readonly Color SAG = new Color(.86f, .90f, .95f, .85f), ACK = new Color(1f, .56f, .10f, .95f), KOP = new Color(.92f, .12f, .10f, .95f);
        void SemaGuncelle(Arac a)
        {
            sema[0].color = Color.Lerp(SAG, KOP, (float)a.HasarYuzde() / 70);
            for (int p = 1; p < 13; p++) sema[p].color = a.kopuk[p] ? KOP : a.kilitAcik[p] || a.sarkan[p] ? ACK : SAG;
            for (int w = 0; w < 4; w++) sema[13 + w].color = a.tekerKopuk[w] ? KOP : a.lastikHava[w] < .5 || a.egrilik[w] > .15 ? ACK : new Color(.45f, .5f, .58f, .95f);
            sema[17].color = a.motorOldu ? KOP : a.gucKat < .97 || a.radyator < .8 ? ACK : new Color(.35f, .75f, .45f, .95f);
        }

        void MenuKur()
        {
            menu = Kutu("menu", kok, Vector2.zero, Vector2.zero, Vector2.zero); menu.anchorMax = Vector2.one; menu.offsetMin = new Vector2(-300, -100); menu.offsetMax = new Vector2(300, 100); Resim(menu, null, new Color(.02f, .03f, .05f, .80f));
            RectTransform p = ana = Kutu("panel", menu, Vector2.one * .5f, Vector2.zero, new Vector2(1120, 640)); Vector2 ul = new Vector2(0, 1);
            RectTransform bs = Kutu("baslik", p, ul, new Vector2(0, 4), new Vector2(520, 84)); menuBaslik = Yazi(bs, "CEYOBEAM", 66, TextAnchor.MiddleLeft, Color.white); RectTransform al = Kutu("alt", p, ul, new Vector2(4, -76), new Vector2(520, 30)); altT = Yazi(al, "", 20, TextAnchor.MiddleLeft, new Color(1, .62f, .32f), false);
            Vector2 b = new Vector2(500, 64);
            Dugme dv = D("devam", p, ul, new Vector2(0, -128), new Vector2(200, 82), kutu, "SÜR", 34, () => Menu(false), true); dv.c = VUR; D("modlar", p, ul, new Vector2(210, -128), new Vector2(140, 82), kutu, "MODLAR", 23, () => ModAc(true), true); D("online", p, ul, new Vector2(360, -128), new Vector2(140, 82), kutu, "ONLINE", 23, OnlineAc, true);
            Baslik(p, 0, -226, "NEREDE?"); for (int i = 0; i < o.sehir.noktalar.Count; i++) { int k = i; D("konum" + i, p, ul, new Vector2(0, -262 - i * 60), new Vector2(500, 52), kutu, o.sehir.noktalar[i].Key, 23, () => { o.Isinla(k); Menu(false); }, true, () => o.konum == k); }
            Baslik(p, 580, -10, "GRAFİK"); D("yansima", p, ul, new Vector2(944, 0), new Vector2(172, 40), kutu, "Yansıma", 19, () => { Ayar.Yansima = !Ayar.Yansima || Ayar.Grafik != 2; if (Ayar.Yansima && Ayar.Grafik != 2) Ayar.Grafik = 2; }, true, () => Ayar.YansimaAcik); for (int i = 0; i < 3; i++) { int k = i; D("grafik" + i, p, ul, new Vector2(580 + i * 182, -46), new Vector2(172, 72), kutu, Ayar.GrafikAd[i], 25, () => Ayar.Grafik = k, true, () => Ayar.Grafik == k); }
            Baslik(p, 580, -140, "SÜRÜŞ DESTEĞİ (ABS, çekiş, denge)"); Ikili(p, -176, "destek", "Açık", "Kapalı", () => Ayar.Destek, v => Ayar.Destek = v);
            Baslik(p, 580, -258, "DİREKSİYON"); Ikili(p, -294, "egim", "Telefonu eğ", "Düğmeler", () => Ayar.Egim, v => Ayar.Egim = v);
            Baslik(p, 580, -376, "SES"); Ikili(p, -412, "ses", "Açık", "Kapalı", () => Ayar.Ses, v => Ayar.Ses = v);
            D("onar", p, ul, new Vector2(580, -506), new Vector2(263, 60), kutu, "Haritayı onar", 22, () => { o.HaritaOnar(); Menu(false); }, true); D("tamir", p, ul, new Vector2(853, -506), new Vector2(263, 60), kutu, "Aracı tamir et", 22, () => { o.Sifirla(); Menu(false); }, true);
            D("yapimcilar", p, ul, new Vector2(580, -578), new Vector2(263, 50), kutu, "YAPIMCILAR", 20, () => YapimciAc(true), true); D("film", p, ul, new Vector2(853, -578), new Vector2(263, 50), kutu, "FİLM ÇEK", 20, () => Film.Oynat(), true);
            RectTransform y = yapS = Kutu("yapimciSayfa", menu, Vector2.one * .5f, Vector2.zero, new Vector2(1120, 640)); RectTransform yb = Kutu("baslik", y, new Vector2(.5f, .5f), new Vector2(0, 90), new Vector2(900, 60)); Yazi(yb, "YAPIMCILAR", 34, TextAnchor.MiddleCenter, new Color(.68f, .75f, .84f));
            RectTransform ya = Kutu("ad", y, new Vector2(.5f, .5f), Vector2.zero, new Vector2(900, 110)); Yazi(ya, "ceyo0134", 78, TextAnchor.MiddleCenter, Color.white); D("yapimciGeri", y, new Vector2(.5f, .5f), new Vector2(0, -130), new Vector2(240, 66), kutu, "GERİ", 25, () => YapimciAc(false), true).c = VUR; y.gameObject.SetActive(false);
        }
        RectTransform yapS; void YapimciAc(bool ac) { ana.gameObject.SetActive(!ac); yapS.gameObject.SetActive(ac); }
        void Baslik(RectTransform p, float x, float y, string s) { RectTransform r = Kutu("b", p, new Vector2(0, 1), new Vector2(x + 4, y), new Vector2(500, 30)); Yazi(r, s, 18, TextAnchor.MiddleLeft, new Color(.68f, .75f, .84f)); }
        void Ikili(RectTransform p, float y, string ad, string a, string b, Func<bool> al, Action<bool> ver)
        { D(ad + "1", p, new Vector2(0, 1), new Vector2(580, y), new Vector2(263, 64), kutu, a, 23, () => ver(true), true, () => al()); D(ad + "0", p, new Vector2(0, 1), new Vector2(853, y), new Vector2(263, 64), kutu, b, 23, () => ver(false), true, () => !al()); }

        // ------------------------------------------------------------ modlar sayfasi
        RectTransform ana, modS; Text altT, mesajT, sayfaT, ayarB; readonly Dugme[] satir = new Dugme[5]; readonly Text[] deger = new Text[7]; Dugme silD; int sayfa; float silS; bool ayarKirli; List<string> modL = new List<string>();
        static readonly string[] AyarAd = { "Hız", "Güç", "Ağırlık", "Yol tutuşu", "Süspansiyon", "Fren", "Sağlamlık" };
        void ModKur()
        {
            RectTransform p = modS = Kutu("modlar", menu, Vector2.one * .5f, Vector2.zero, new Vector2(1120, 640)); Vector2 ul = new Vector2(0, 1); RectTransform bs = Kutu("baslik", p, ul, new Vector2(0, 4), new Vector2(520, 70)); Yazi(bs, "MODLAR", 52, TextAnchor.MiddleLeft, Color.white);
            D("modGeri", p, ul, new Vector2(956, -4), new Vector2(160, 62), kutu, "GERİ", 25, () => ModAc(false), true).c = VUR;
            Baslik(p, 0, -84, "ARABA SEÇ");
            for (int i = 0; i < 5; i++) { int k = i; satir[i] = D("araba" + i, p, ul, new Vector2(0, -118 - i * 58), new Vector2(500, 52), kutu, "", 23, () => { int n = sayfa * 5 + k; if (n < modL.Count) { AyarKaydet(); o.AracSec(modL[n]); ModYenile(); } }, true, () => sayfa * 5 + k < modL.Count && modL[sayfa * 5 + k] == o.aracAd); }
            D("onceki", p, ul, new Vector2(0, -410), new Vector2(76, 48), kutu, "<", 26, () => { sayfa = Mathf.Max(0, sayfa - 1); ModYenile(); }, true); RectTransform sr = Kutu("sayfa", p, ul, new Vector2(80, -410), new Vector2(100, 48)); sayfaT = Yazi(sr, "", 20, TextAnchor.MiddleCenter, Color.white, false); D("sonraki", p, ul, new Vector2(184, -410), new Vector2(76, 48), kutu, ">", 26, () => { if ((sayfa + 1) * 5 < modL.Count) sayfa++; ModYenile(); }, true);
            silD = D("modSil", p, ul, new Vector2(270, -410), new Vector2(230, 48), kutu, "SEÇİLİ MODU SİL", 19, ModSil, true);
            Baslik(p, 0, -470, "YENİ ARABA EKLE"); D("zip", p, ul, new Vector2(174, -504), new Vector2(158, 64), kutu, "ZIP KAYDET", 20, ZipSor, true); D("modIndir", p, ul, new Vector2(0, -504), new Vector2(164, 64), kutu, "MOD İNDİR", 21, IndirAc, true).c = VUR; D("modYukle", p, ul, new Vector2(342, -504), new Vector2(158, 64), kutu, "MOD YÜKLE", 20, () => { AyarKaydet(); if (o.yukleme == null) { ModMesaj(".cybem dosyasını seç", false); Modlar.DosyaSec(); } }, true);
            RectTransform ab = Kutu("ayarB", p, ul, new Vector2(584, -84), new Vector2(530, 30)); ayarB = Yazi(ab, "", 18, TextAnchor.MiddleLeft, new Color(.68f, .75f, .84f));
            for (int i = 0; i < 7; i++)
            {
                int k = i; float y = -118 - i * 49; RectTransform l = Kutu("ad", p, ul, new Vector2(584, y), new Vector2(200, 44)); Yazi(l, AyarAd[i], 22, TextAnchor.MiddleLeft, Color.white); Dugme a = D("eksi" + i, p, ul, new Vector2(780, y), new Vector2(92, 44), kutu, "–", 28, () => AyarOyna(k, -1), true), b = D("arti" + i, p, ul, new Vector2(1024, y), new Vector2(92, 44), kutu, "+", 28, () => AyarOyna(k, 1), true); a.tekrar = b.tekrar = true;
                RectTransform d = Kutu("deger", p, ul, new Vector2(876, y), new Vector2(144, 44)); deger[i] = Yazi(d, "", 22, TextAnchor.MiddleCenter, new Color(1, .72f, .45f));
            }
            RectTransform cl = Kutu("ad", p, ul, new Vector2(584, -461), new Vector2(200, 44)); Yazi(cl, "Çekiş", 22, TextAnchor.MiddleLeft, Color.white); string[] ca = { "Ön", "Arka", "4x4" }; for (int i = 0; i < 3; i++) { int k = i; D("cekis" + i, p, ul, new Vector2(780 + i * 114, -461), new Vector2(108, 44), kutu, ca[i], 21, () => { o.ayar.cekis = k; ayarKirli = true; }, true, () => o.ayar.cekis == k); }
            D("ozgun", p, ul, new Vector2(580, -516), new Vector2(536, 52), kutu, "ORİJİNALE DÖN", 22, () => { o.ayar = Modlar.Ozgun(o.aracAd); ayarKirli = true; ModYenile(); }, true);
            RectTransform mr = Kutu("mesaj", p, ul, new Vector2(4, -580), new Vector2(1112, 62)); mesajT = Yazi(mr, "", 20, TextAnchor.UpperLeft, Color.white, false); mesajT.horizontalOverflow = HorizontalWrapMode.Wrap; modS.gameObject.SetActive(false);
        }
        // ------------------------------------------------------------ mod gonderme sayfasi: resmi ceker, zip'i hazirlar, GitHub formunu acar
        const string FORM = "https://github.com/ceyo0134/ceyobeam-modlar/issues/new"; RectTransform gonS; RawImage gonR; Texture2D gonDoku; Text gonM, gonA; Dugme gonZip, gonForm; readonly Text[] gonT = new Text[4]; readonly string[] gonV = { "", "", "", "" }; bool gonHak, gonBekle; TouchScreenKeyboard klavye; int klavyeNo;
        static readonly string[] GonAd = { "Araba adı", "Takma adın", "Model kimin?", "Açıklama" }, GonBos = { "Dokun ve yaz", "Boşsa Adsız yazar", "Örnek: kendim yaptım", "İstersen boş bırak" }; static readonly int[] GonEn = { 24, 24, 200, 300 };
        public void ModListesiDegisti() { if (modS != null && modS.gameObject.activeSelf) ModYenile(); }
        public ModIndir Indirici { get { return indir; } }
        void GonderKur()
        {
            RectTransform p = gonS = Kutu("gonder", menu, Vector2.one * .5f, Vector2.zero, new Vector2(1120, 640)); Vector2 ul = new Vector2(0, 1); RectTransform bs = Kutu("baslik", p, ul, new Vector2(0, 4), new Vector2(620, 70)); Yazi(bs, "MOD GÖNDER", 52, TextAnchor.MiddleLeft, Color.white); D("gonGeri", p, ul, new Vector2(956, -4), new Vector2(160, 62), kutu, "GERİ", 25, () => { gonS.gameObject.SetActive(false); klavye = null; IndirAc(); }, true).c = VUR;
            RectTransform a = Kutu("araba", p, ul, new Vector2(4, -76), new Vector2(500, 34)); gonA = Yazi(a, "", 20, TextAnchor.MiddleLeft, new Color(.68f, .75f, .84f)); gonR = Kutu("resim", p, ul, new Vector2(0, -114), new Vector2(500, 281)).gameObject.AddComponent<RawImage>(); gonR.raycastTarget = false; D("gonCek", p, ul, new Vector2(0, -405), new Vector2(500, 56), kutu, "RESMİ YENİDEN ÇEK", 21, () => StartCoroutine(ResimCek()), true);
            for (int i = 0; i < 4; i++) { int k = i; float y = -114 - i * 66; RectTransform l = Kutu("ad", p, ul, new Vector2(530, y), new Vector2(170, 58)); Yazi(l, GonAd[i], 21, TextAnchor.MiddleLeft, Color.white); Dugme d = D("gonYaz" + i, p, ul, new Vector2(700, y), new Vector2(416, 58), kutu, "", 20, () => YaziAc(k), true); gonT[i] = d.t; d.t.alignment = TextAnchor.MiddleLeft; d.t.rectTransform.offsetMin = new Vector2(16, 0); d.t.rectTransform.offsetMax = new Vector2(-12, 0); d.t.horizontalOverflow = HorizontalWrapMode.Wrap; d.t.verticalOverflow = VerticalWrapMode.Truncate; }
            D("gonHak", p, ul, new Vector2(530, -384), new Vector2(586, 56), kutu, "Bu modeli paylaşma hakkım var", 21, () => { gonHak = !gonHak; GonderCiz(); }, true, () => gonHak); gonZip = D("gonZip", p, ul, new Vector2(530, -452), new Vector2(288, 70), kutu, "1. ZIP HAZIRLA", 23, () => StartCoroutine(GonderZip()), true); gonForm = D("gonForm", p, ul, new Vector2(828, -452), new Vector2(288, 70), kutu, "2. FORMU AÇ", 23, FormAc, true);
            RectTransform mr = Kutu("mesaj", p, ul, new Vector2(4, -534), new Vector2(1112, 106)); gonM = Yazi(mr, "", 20, TextAnchor.UpperLeft, Color.white, false); gonM.horizontalOverflow = HorizontalWrapMode.Wrap; gonS.gameObject.SetActive(false);
        }
        void GonDe(string s, bool hata = false) { gonM.text = s; gonM.color = hata ? new Color(1, .45f, .35f) : new Color(.75f, .95f, .78f); }
        bool gonHazir;
        void GonderAc()
        {
            if (o.yukleme != null) { indM.text = "Araba yüklensin, sonra bas."; return; } if (o.aracAd == "") { indM.text = "Önce MODLAR sayfasında göndereceğin arabayı seç. Bavara gönderilemez."; indM.color = new Color(1, .45f, .35f); return; } if (Modlar.Inen(o.aracAd)) { indM.text = o.aracAd + " zaten siteden inmiş, yeniden gönderilemez."; indM.color = new Color(1, .45f, .35f); return; }
            gonV[0] = o.aracAd; gonV[1] = PlayerPrefs.GetString("takma", ""); gonV[2] = gonV[3] = ""; gonHak = gonHazir = gonBekle = false; indS.gameObject.SetActive(false); gonS.gameObject.SetActive(true); GonDe("Bilgileri doldur, sonra 1. ZIP HAZIRLA'ya bas. Göndermek için ücretsiz GitHub hesabı gerekir."); GonderCiz(); indir.Yenile(true); o.Sifirla(); StartCoroutine(ResimCek());
        }
        IEnumerator ResimCek() { yield return null; yield return null; yield return new WaitForEndOfFrame(); if (!gonS.gameObject.activeInHierarchy) yield break; if (gonDoku != null) Destroy(gonDoku); gonDoku = o.ArabaCek(960, 540); gonR.texture = gonDoku; gonHazir = false; GonderCiz(); }
        void GonderCiz() { if (gonS == null || !gonS.gameObject.activeInHierarchy) return; gonA.text = "GÖNDERİLECEK ARABA:  " + Modlar.Ad(o.aracAd); for (int i = 0; i < 4; i++) { gonT[i].text = gonV[i] == "" ? GonBos[i] : gonV[i]; gonT[i].color = gonV[i] == "" ? new Color(.6f, .67f, .75f) : Color.white; } gonZip.c = gonHazir ? new Color(.17f, .21f, .28f, .94f) : VUR; gonForm.c = gonHazir ? VUR : new Color(.12f, .14f, .18f, .94f); }
        void YaziAc(int i) { if (gonBekle || !TouchScreenKeyboard.isSupported) return; klavyeNo = i; klavye = TouchScreenKeyboard.Open(gonV[i], TouchScreenKeyboardType.Default, false, false, false, false, GonAd[i], GonEn[i]); }
        void KlavyeBak()
        {
            if (klavye == null) return; string s = klavye.text ?? ""; s = System.Text.RegularExpressions.Regex.Replace(s, "[\\x00-\\x1f<>`]", " "); if (s.Length > GonEn[klavyeNo]) s = s.Substring(0, GonEn[klavyeNo]); if (s != gonV[klavyeNo] && klavye.status != TouchScreenKeyboard.Status.Canceled) { gonV[klavyeNo] = s; gonHazir = false; GonderCiz(); }
            if (klavye.status != TouchScreenKeyboard.Status.Visible) { gonV[klavyeNo] = gonV[klavyeNo].Trim(); klavye = null; GonderCiz(); }
        }
        static string JsonYazi(string s) { System.Text.StringBuilder b = new System.Text.StringBuilder("\""); foreach (char c in s) if (c == '"' || c == '\\') b.Append('\\').Append(c); else if (c < 32) b.Append(' '); else b.Append(c); return b.Append('"').ToString(); }
        IEnumerator GonderZip()
        {
            if (gonBekle) yield break; klavye = null; string ad = gonV[0].Trim(); if (!System.Text.RegularExpressions.Regex.IsMatch(ad, @"^[\w \-()]{2,24}$")) { GonDe("Araba adı 2-24 harf olmalı; harf, rakam, boşluk ve tire kullan.", true); yield break; } if (!gonHak) { GonDe("Önce \"Bu modeli paylaşma hakkım var\" düğmesine bas.", true); yield break; } if (gonDoku == null) { GonDe("Önce resmi çek.", true); yield break; }
            gonBekle = true; GonDe("Sitedeki isimlere bakılıyor..."); indir.Yenile(true); while (indir.yukleniyor) yield return null; if (indir.hata) { gonBekle = false; GonDe(indir.durum, true); yield break; }
            if (indir.liste.Exists(m => string.Equals(m.ad, ad, StringComparison.OrdinalIgnoreCase))) { gonBekle = false; GonDe("\"" + ad + "\" adında bir mod sitede zaten var, gönderilemez. Başka isim yaz.", true); yield break; }
            GonDe("Zip hazırlanıyor..."); yield return null; yield return null;
            try
            {
                List<KeyValuePair<string, byte[]>> l = new List<KeyValuePair<string, byte[]>>(); l.Add(new KeyValuePair<string, byte[]>("bilgi.json", new System.Text.UTF8Encoding(false).GetBytes("{\"ad\":" + JsonYazi(ad) + ",\"yapan\":" + JsonYazi(gonV[1].Trim()) + ",\"kaynak\":" + JsonYazi(gonV[2].Trim()) + ",\"aciklama\":" + JsonYazi(gonV[3].Trim()) + "}")));
                l.Add(new KeyValuePair<string, byte[]>("mod.cybem", Modlar.Dosya(o.aracAd))); l.Add(new KeyValuePair<string, byte[]>("resim.jpg", gonDoku.EncodeToJPG(88))); byte[] z = Paket.Zip(l, DateTime.Now, true); if (z.Length > 25 << 20) { gonBekle = false; GonDe("Mod paketi " + (z.Length / 1048576f).ToString("0") + " MB oldu. GitHub en çok 25 MB kabul ediyor, modeldeki resimleri küçült.", true); yield break; }
                PlayerPrefs.SetString("takma", gonV[1].Trim()); string y = System.IO.Path.Combine(Application.temporaryCachePath, "gonder.zip"); System.IO.File.WriteAllBytes(y, z); string b = Isim.Sade(ad); Modlar.PaketVer(y, (b == "" ? "araba" : b) + "_mod.zip");
            }
            catch (Exception e) { gonBekle = false; GonDe("Hazırlanamadı: " + e.Message, true); }
        }
        /// <summary>Zip Indirilenler'e yazilinca cagrilir; gonderme sayfasina ait degilse false.</summary>
        public bool GonderBitti(string[] p)
        {
            if (!gonBekle) return false; gonBekle = false; if (p[0] != "OK") { GonDe(p[0] == "IPTAL" ? "Kaydedilmedi." : "Kaydedilemedi: " + (p.Length > 1 ? p[1] : ""), true); return true; }
            gonHazir = true; GonderCiz(); GonDe("Hazır: İndirilenler > Ceyobeam > " + p[1] + "\nŞimdi 2. FORMU AÇ'a bas. Açılan sayfada yazı kutusunun altındaki ataç düğmesinden bu zip'i seç, kutuda adı çıkınca yeşil Create'e bas. Sonucu o sayfada yazar."); return true;
        }
        void FormAc() { if (!gonHazir) { GonDe("Önce 1. ZIP HAZIRLA'ya bas.", true); return; } Application.OpenURL(FORM + "?title=" + Uri.EscapeDataString("Mod: " + gonV[0].Trim()) + "&body=" + Uri.EscapeDataString("Zip dosyasını buraya ekle:\n\n")); }

        // ------------------------------------------------------------ online sayfasi
        RectTransform onS, onDis, onIc; Text onM, onOdaBilgi, onSayfaT, onKisiT; Dugme onAdD, onSifreD; readonly Dugme[] onSatir = new Dugme[5];
        TouchScreenKeyboard kodKlavye; Action<string> klavyeBitti; string odaAdV = "", odaSifreV = ""; int odaKisi = 4, onSayfa;
        static string Temiz(string s, int en) { s = System.Text.RegularExpressions.Regex.Replace(s ?? "", "[\\x00-\\x1f<>]", "").Trim(); return s.Length > en ? s.Substring(0, en) : s; }
        void OnlineKur()
        {
            RectTransform p = onS = Kutu("online", menu, Vector2.one * .5f, Vector2.zero, new Vector2(1120, 640)); Vector2 ul = new Vector2(0, 1); RectTransform bs = Kutu("baslik", p, ul, new Vector2(0, 4), new Vector2(620, 70)); Yazi(bs, "ONLINE", 52, TextAnchor.MiddleLeft, Color.white);
            D("onGeri", p, ul, new Vector2(956, -4), new Vector2(160, 62), kutu, "GERİ", 25, () => { onS.gameObject.SetActive(false); ana.gameObject.SetActive(true); }, true).c = VUR;
            onDis = Kutu("dis", p, ul, Vector2.zero, new Vector2(1120, 540));
            Baslik(onDis, 0, -84, "AÇIK ODALAR"); D("onYenile", onDis, ul, new Vector2(430, -72), new Vector2(200, 54), kutu, "YENİLE", 22, () => o.online.Listele(), true);
            for (int i = 0; i < 5; i++) { int k = i; onSatir[i] = D("oda" + i, onDis, ul, new Vector2(0, -136 - i * 68), new Vector2(630, 60), kutu, "", 23, () => OdaDokun(onSayfa * 5 + k), true); }
            D("onOnce", onDis, ul, new Vector2(0, -480), new Vector2(96, 50), kutu, "<", 26, () => { onSayfa = Mathf.Max(0, onSayfa - 1); OnlineCiz(); }, true); RectTransform sr = Kutu("sayfa", onDis, ul, new Vector2(100, -480), new Vector2(120, 50)); onSayfaT = Yazi(sr, "", 20, TextAnchor.MiddleCenter, Color.white, false);
            D("onSonra", onDis, ul, new Vector2(224, -480), new Vector2(96, 50), kutu, ">", 26, () => { onSayfa++; OnlineCiz(); }, true);
            Baslik(onDis, 670, -84, "KENDİ ODANI KUR");
            onAdD = D("onAd", onDis, ul, new Vector2(670, -136), new Vector2(446, 66), kutu, "", 22, () => Klavye(odaAdV, "Oda adı", 20, s => odaAdV = Temiz(s, 20)), true);
            onSifreD = D("onSifre", onDis, ul, new Vector2(670, -210), new Vector2(446, 66), kutu, "", 22, () => Klavye(odaSifreV, "Şifre (boş bırakılabilir)", 20, s => odaSifreV = Temiz(s, 20)), true);
            D("onAz", onDis, ul, new Vector2(670, -284), new Vector2(100, 66), kutu, "–", 32, () => { odaKisi = Mathf.Max(2, odaKisi - 1); OnlineCiz(); }, true);
            RectTransform kr = Kutu("kisi", onDis, ul, new Vector2(776, -284), new Vector2(234, 66)); onKisiT = Yazi(kr, "", 24, TextAnchor.MiddleCenter, Color.white);
            D("onCok", onDis, ul, new Vector2(1016, -284), new Vector2(100, 66), kutu, "+", 32, () => { odaKisi = Mathf.Min(Oda.ENCOK, odaKisi + 1); OnlineCiz(); }, true);
            D("onKur", onDis, ul, new Vector2(670, -372), new Vector2(446, 90), kutu, "ODA KUR", 30, () => o.online.OdaKur(odaAdV == "" ? "Ceyobeam odası" : odaAdV, odaSifreV, odaKisi, OdaSecilen()), true).c = VUR;
            onModD = D("onMod", onDis, ul, new Vector2(670, -470), new Vector2(446, 66), kutu, "", 22, OdaSecAc, true); OdaSecKur();
            onIc = Kutu("ic", p, ul, Vector2.zero, new Vector2(1120, 540));
            RectTransform br = Kutu("bilgi", onIc, ul, new Vector2(0, -130), new Vector2(1116, 170)); onOdaBilgi = Yazi(br, "", 44, TextAnchor.MiddleCenter, new Color(1, .72f, .45f));
            D("onSur", onIc, ul, new Vector2(140, -340), new Vector2(400, 90), kutu, "SÜR", 36, () => Menu(false), true).c = VUR;
            D("onAyril", onIc, ul, new Vector2(580, -340), new Vector2(400, 90), kutu, "ODADAN ÇIK", 28, () => o.online.Ayril(), true);
            RectTransform mr = Kutu("mesaj", p, ul, new Vector2(4, -545), new Vector2(1112, 94)); onM = Yazi(mr, "", 22, TextAnchor.MiddleCenter, Color.white, false); onM.horizontalOverflow = HorizontalWrapMode.Wrap;
            o.online.degisti = OnlineCiz; onS.gameObject.SetActive(false);
        }
        // ---- oda arabalari: GitHub'daki modlardan secilenler odaya girenlerin listesine gecici gelir
        const int ODA_MOD_EN = 20; RectTransform odaS; Text odaSM, odaSN; Dugme onModD; readonly Dugme[] odaSatir = new Dugme[6]; int odaSayfa; readonly HashSet<string> odaSecim = new HashSet<string>();
        ModIndir.Mod OdaMod(int i) { int n = odaSayfa * 6 + i; return n < indir.liste.Count ? indir.liste[n] : null; }
        string OdaSecilen() { return string.Join(",", new List<string>(odaSecim).ToArray()); }
        void OdaSecKur()
        {
            RectTransform p = odaS = Kutu("odaArac", menu, Vector2.one * .5f, Vector2.zero, new Vector2(1120, 640)); Vector2 ul = new Vector2(0, 1); RectTransform bs = Kutu("baslik", p, ul, new Vector2(0, 4), new Vector2(620, 70)); Yazi(bs, "ODA ARABALARI", 46, TextAnchor.MiddleLeft, Color.white);
            D("odaTamam", p, ul, new Vector2(956, -4), new Vector2(160, 62), kutu, "TAMAM", 25, () => { odaS.gameObject.SetActive(false); onS.gameObject.SetActive(true); OnlineCiz(); }, true).c = VUR;
            for (int i = 0; i < 6; i++) { int k = i; odaSatir[i] = D("odaMod" + i, p, ul, new Vector2(0, -90 - i * 70), new Vector2(1116, 62), kutu, "", 23, () => OdaSec(k), true, () => { ModIndir.Mod m = OdaMod(k); return m != null && odaSecim.Contains(m.sha); }); }
            D("odaOnce", p, ul, new Vector2(0, -522), new Vector2(96, 54), kutu, "<", 26, () => { odaSayfa = Mathf.Max(0, odaSayfa - 1); OdaSecCiz(); }, true); RectTransform sr = Kutu("sayfa", p, ul, new Vector2(100, -522), new Vector2(120, 54)); odaSN = Yazi(sr, "", 20, TextAnchor.MiddleCenter, Color.white, false); D("odaSonra", p, ul, new Vector2(224, -522), new Vector2(96, 54), kutu, ">", 26, () => { odaSayfa++; OdaSecCiz(); }, true);
            RectTransform mr = Kutu("mesaj", p, ul, new Vector2(340, -522), new Vector2(776, 90)); odaSM = Yazi(mr, "", 20, TextAnchor.MiddleLeft, Color.white, false); odaSM.horizontalOverflow = HorizontalWrapMode.Wrap; odaS.gameObject.SetActive(false);
        }
        void OdaSecAc() { onS.gameObject.SetActive(false); odaS.gameObject.SetActive(true); indir.Yenile(true); OdaSecCiz(); }
        void OdaSec(int i)
        {
            ModIndir.Mod m = OdaMod(i); if (m == null) return;
            if (!odaSecim.Remove(m.sha)) { if (odaSecim.Count >= ODA_MOD_EN) { odaSM.text = "En çok " + ODA_MOD_EN + " araba seçebilirsin."; return; } odaSecim.Add(m.sha); }
            OdaSecCiz();
        }
        void OdaSecCiz()
        {
            if (odaS == null || !odaS.gameObject.activeSelf) return;
            if (!indir.yukleniyor && !indir.hata && indir.liste.Count > 0) odaSecim.RemoveWhere(x => !indir.liste.Exists(m => m.sha == x));      // sitede yenilenen ya da silinen mod
            odaSayfa = Mathf.Clamp(odaSayfa, 0, Mathf.Max(0, (indir.liste.Count - 1) / 6)); odaSN.text = (odaSayfa + 1) + " / " + (Mathf.Max(0, indir.liste.Count - 1) / 6 + 1);
            long boy = 0; foreach (ModIndir.Mod m in indir.liste) if (odaSecim.Contains(m.sha) && !Modlar.Kurulu(m.yerel)) boy += m.boyut;
            for (int i = 0; i < 6; i++) { ModIndir.Mod m = OdaMod(i); odaSatir[i].r.gameObject.SetActive(m != null); if (m != null) odaSatir[i].t.text = (odaSecim.Contains(m.sha) ? "SEÇİLİ   " : "") + Temiz(m.ad, 30) + "     " + (m.boyut / 1048576.0).ToString("0.0") + " MB     " + Temiz(m.yapan, 20); }
            odaSM.text = indir.yukleniyor ? "Liste alınıyor..." : indir.hata ? indir.durum : odaSecim.Count + " araba seçili. Odaya girenler yaklaşık " + (boy >> 20) + " MB indirir.";
        }
        void OnlineAc() { AyarKaydet(); ana.gameObject.SetActive(false); onS.gameObject.SetActive(true); OnlineCiz(); if (!o.online.Acik) o.online.Listele(); }
        void Klavye(string ilkYazi, string baslik, int en, Action<string> bitti)
        {
            if (o.online.mesgul || !TouchScreenKeyboard.isSupported) return; klavyeBitti = bitti; kodKlavye = TouchScreenKeyboard.Open(ilkYazi, TouchScreenKeyboardType.Default, false, false, false, false, baslik, en);
        }
        void OdaDokun(int n)
        {
            if (n >= o.online.odalar.Count || o.online.mesgul) return; var l = o.online.odalar[n];
            if (l.HasPassword) { onM.text = "Bu oda şifreli: şifreyi yaz."; Klavye("", "Oda şifresi", 20, s => o.online.Katil(l, Temiz(s, 20))); } else o.online.Katil(l, "");
        }
        void OnlineCiz()
        {
            if (onS == null) return; Online n = o.online; onDis.gameObject.SetActive(!n.Acik); onIc.gameObject.SetActive(n.Acik);
            onModD.t.text = "ODA ARABALARI: " + (odaSecim.Count == 0 ? "seç (dokun)" : odaSecim.Count + " seçili"); onAdD.t.text = odaAdV == "" ? "Oda adı: dokun ve yaz" : "Oda adı: " + odaAdV; onSifreD.t.text = odaSifreV == "" ? "Şifre: yok (dokun)" : "Şifre: " + odaSifreV; onKisiT.text = odaKisi + " KİŞİ";
            onSayfa = Mathf.Clamp(onSayfa, 0, Mathf.Max(0, (n.odalar.Count - 1) / 5)); onSayfaT.text = (onSayfa + 1) + " / " + (Mathf.Max(0, n.odalar.Count - 1) / 5 + 1);
            for (int i = 0; i < 5; i++)
            {
                int k = onSayfa * 5 + i; bool var_ = k < n.odalar.Count; onSatir[i].r.gameObject.SetActive(var_); if (!var_) continue; var l = n.odalar[k];
                onSatir[i].t.text = Temiz(l.Name, 20) + "     " + (l.MaxPlayers - l.AvailableSlots) + " / " + l.MaxPlayers + (l.HasPassword ? "     ŞİFRELİ" : "");
            }
            onOdaBilgi.text = n.bagli ? Temiz(n.odaAdi, 20) + "\n" + n.Oyuncu + " / " + n.kisi + " oyuncu" : "Bağlanıyor...";
            onM.text = n.durum; onM.color = n.hata ? new Color(1, .45f, .35f) : Color.white;
        }
        void KodBak()
        {
            if (kodKlavye == null || kodKlavye.status == TouchScreenKeyboard.Status.Visible) return;
            bool tamam = kodKlavye.status == TouchScreenKeyboard.Status.Done; string s = kodKlavye.text; kodKlavye = null; Action<string> b = klavyeBitti; klavyeBitti = null;
            if (tamam && b != null) { b(s); OnlineCiz(); }
        }

        // ------------------------------------------------------------ mod indirme sayfasi
        class Kart { public Dugme d; public RawImage r; public Text ad, alt; } RectTransform indS; Text indM, indN; readonly Kart[] kart = new Kart[6]; int indSayfa; ModIndir indir;
        void IndirKur()
        {
            indir = new GameObject("ModIndir").AddComponent<ModIndir>(); indir.degisti = () => { IndirCiz(true); GonderCiz(); OdaSecCiz(); }; RectTransform p = indS = Kutu("indir", menu, Vector2.one * .5f, Vector2.zero, new Vector2(1120, 640)); Vector2 ul = new Vector2(0, 1); RectTransform bs = Kutu("baslik", p, ul, new Vector2(0, 4), new Vector2(520, 70)); Yazi(bs, "MOD İNDİR", 52, TextAnchor.MiddleLeft, Color.white);
            D("indGonder", p, ul, new Vector2(330, -4), new Vector2(220, 62), kutu, "MOD GÖNDER", 22, GonderAc, true);
            D("indSite", p, ul, new Vector2(560, -4), new Vector2(212, 62), kutu, "SİTEYİ AÇ", 22, () => Application.OpenURL(ModIndir.SITE), true); D("indYenile", p, ul, new Vector2(782, -4), new Vector2(164, 62), kutu, "YENİLE", 22, () => indir.Yenile(true), true); D("indGeri", p, ul, new Vector2(956, -4), new Vector2(160, 62), kutu, "GERİ", 25, () => { indS.gameObject.SetActive(false); modS.gameObject.SetActive(true); ModYenile(); }, true).c = VUR;
            for (int i = 0; i < 6; i++)
            {
                int k = i; Kart q = kart[i] = new Kart(); q.d = D("ind" + i, p, ul, new Vector2(i % 3 * 375, -80 - i / 3 * 254), new Vector2(366, 246), kutu, null, 0, () => { int n = indSayfa * 6 + k; if (n < indir.liste.Count) { AyarKaydet(); indir.Sec(indir.liste[n]); } }, true);
                RectTransform r = Kutu("resim", q.d.r, ul, new Vector2(8, -8), new Vector2(350, 172)); q.r = r.gameObject.AddComponent<RawImage>(); q.r.raycastTarget = false; q.r.uvRect = new Rect(0, .063f, 1, .874f); RectTransform a = Kutu("ad", q.d.r, ul, new Vector2(14, -182), new Vector2(338, 32)); q.ad = Yazi(a, "", 22, TextAnchor.MiddleLeft, Color.white); RectTransform b = Kutu("alt", q.d.r, ul, new Vector2(14, -211), new Vector2(338, 28)); q.alt = Yazi(b, "", 17, TextAnchor.MiddleLeft, new Color(.72f, .8f, .88f), false);
            }
            D("indOnceki", p, ul, new Vector2(0, -590), new Vector2(76, 50), kutu, "<", 26, () => { indSayfa = Mathf.Max(0, indSayfa - 1); IndirCiz(true); }, true); RectTransform sr = Kutu("sayfa", p, ul, new Vector2(80, -590), new Vector2(100, 50)); indN = Yazi(sr, "", 20, TextAnchor.MiddleCenter, Color.white, false); D("indSonraki", p, ul, new Vector2(184, -590), new Vector2(76, 50), kutu, ">", 26, () => { if ((indSayfa + 1) * 6 < indir.liste.Count) indSayfa++; IndirCiz(true); }, true);
            RectTransform mr = Kutu("mesaj", p, ul, new Vector2(280, -590), new Vector2(836, 50)); indM = Yazi(mr, "", 20, TextAnchor.MiddleLeft, Color.white, false); indM.horizontalOverflow = HorizontalWrapMode.Wrap; indS.gameObject.SetActive(false);
        }
        void IndirAc() { AyarKaydet(); modS.gameObject.SetActive(false); indS.gameObject.SetActive(true); IndirCiz(true); indir.Yenile(); }
        void IndirCiz(bool mesaj)
        {
            if (indS == null || !indS.gameObject.activeInHierarchy) return; List<ModIndir.Mod> l = indir.liste; indSayfa = Mathf.Clamp(indSayfa, 0, Mathf.Max(0, (l.Count - 1) / 6)); indN.text = (indSayfa + 1) + " / " + (Mathf.Max(0, l.Count - 1) / 6 + 1); if (mesaj) { indM.text = indir.durum; indM.color = indir.hata ? new Color(1, .45f, .35f) : new Color(.75f, .95f, .78f); }
            for (int i = 0; i < 6; i++)
            {
                int n = indSayfa * 6 + i; Kart q = kart[i]; q.d.r.gameObject.SetActive(n < l.Count); if (n >= l.Count) continue; ModIndir.Mod m = l[n]; indir.ResimIste(m); q.r.texture = m.doku; q.r.color = m.doku != null ? Color.white : new Color(.1f, .13f, .17f); q.ad.text = m.ad; int h = indir.Hal(m);
                q.alt.text = (h == 1 ? "YÜKLÜ, seçmek için dokun" : (h == 2 ? "GÜNCELLE  •  " : "") + (m.boyut / 1048576f).ToString("0.0") + " MB  •  " + m.yapan);
            }
        }

        // ------------------------------------------------------------ araba koyma sayfasi
        RectTransform koyS; Text koyT, koyN; readonly Dugme[] koySatir = new Dugme[6]; int koySayfa; List<string> koyL = new List<string>();
        void KoyKur()
        {
            RectTransform p = koyS = Kutu("koy", menu, Vector2.one * .5f, Vector2.zero, new Vector2(1120, 640)); Vector2 ul = new Vector2(0, 1); RectTransform bs = Kutu("baslik", p, ul, new Vector2(0, 4), new Vector2(620, 70)); Yazi(bs, "ARABA KOY", 52, TextAnchor.MiddleLeft, Color.white); D("koyGeri", p, ul, new Vector2(956, -4), new Vector2(160, 62), kutu, "GERİ", 25, () => Menu(false), true).c = VUR;
            Baslik(p, 0, -84, "ÖNÜNE HANGİ ARABA GELSİN?"); for (int i = 0; i < 6; i++) { int k = i; koySatir[i] = D("koy" + i, p, ul, new Vector2(0, -118 - i * 66), new Vector2(500, 58), kutu, "", 23, () => { int n = koySayfa * 6 + k; if (n < koyL.Count) { string ad = koyL[n]; Menu(false); o.ArabaKoy(ad); } }, true); }
            D("koyOnceki", p, ul, new Vector2(0, -522), new Vector2(96, 54), kutu, "<", 26, () => { koySayfa = Mathf.Max(0, koySayfa - 1); KoyYenile(); }, true); RectTransform sr = Kutu("sayfa", p, ul, new Vector2(100, -522), new Vector2(120, 54)); koyT = Yazi(sr, "", 20, TextAnchor.MiddleCenter, Color.white, false); D("koySonraki", p, ul, new Vector2(224, -522), new Vector2(96, 54), kutu, ">", 26, () => { if ((koySayfa + 1) * 6 < koyL.Count) koySayfa++; KoyYenile(); }, true);
            Baslik(p, 580, -84, "NASIL DURSUN?"); string[] dr = { "Yan", "Karşılıklı", "Aynı yöne" }; for (int i = 0; i < 3; i++) { int k = i; D("durus" + i, p, ul, new Vector2(580 + i * 182, -118), new Vector2(172, 72), kutu, dr[i], 23, () => o.durus = k, true, () => o.durus == k); }
            RectTransform kn = Kutu("sayi", p, ul, new Vector2(584, -226), new Vector2(530, 34)); koyN = Yazi(kn, "", 22, TextAnchor.MiddleLeft, Color.white); D("koyBasa", p, ul, new Vector2(580, -270), new Vector2(536, 66), kutu, "HEPSİNİ TAMİR ET VE BAŞA AL", 22, () => { Menu(false); o.BasaAl(); }, true); D("koySil", p, ul, new Vector2(580, -346), new Vector2(536, 66), kutu, "DİĞER ARABALARI SİL", 22, () => { o.DigerSil(); KoyYenile(); }, true);
            RectTransform ac = Kutu("aciklama", p, ul, new Vector2(584, -432), new Vector2(530, 150)); Text a = Yazi(ac, "Araba, sürdüğün arabanın önüne konur. ARABAYA GEÇ ile diğer arabayı sürersin. Aynı anda çok araba çarpışırsa telefon yavaşlayabilir.", 20, TextAnchor.UpperLeft, new Color(.75f, .82f, .9f), false); a.horizontalOverflow = HorizontalWrapMode.Wrap; koyS.gameObject.SetActive(false);
        }
        void KoyAc() { ana.gameObject.SetActive(false); koyS.gameObject.SetActive(true); KoyYenile(); }
        void KoyYenile() { koyL = Modlar.Gorunen(); koySayfa = Mathf.Clamp(koySayfa, 0, (koyL.Count - 1) / 6); for (int i = 0; i < 6; i++) { int n = koySayfa * 6 + i; koySatir[i].r.gameObject.SetActive(n < koyL.Count); if (n < koyL.Count) koySatir[i].t.text = Modlar.Ad(koyL[n]); } koyT.text = (koySayfa + 1) + " / " + ((koyL.Count - 1) / 6 + 1); koyN.text = "Haritadaki araba:  " + o.arabalar.Count + " / " + Oyun.ENCOK; }
        public void ModAc(bool ac) { AyarKaydet(); ana.gameObject.SetActive(!ac); modS.gameObject.SetActive(ac); if (ac) { if (o.yukleme == null && mesajT.text == "") ModMesaj("Hazır araba için MOD İNDİR. Kendin yapacaksan ZIP KAYDET'e bas, zip ile 3D modeli yapay zekâya at, gelen .cybem dosyasını MOD YÜKLE ile seç.", false); ModYenile(); } }
        void AyarOyna(int i, int y) { o.ayar.Degistir(i, y); ayarKirli = true; DegerYaz(); }
        void AyarKaydet() { if (!ayarKirli) return; ayarKirli = false; o.AyarDegisti(); }
        void DegerYaz() { for (int i = 0; i < 7; i++) { double v = o.ayar.d[i]; deger[i].text = i == 0 ? v.ToString("0") + " km/s" : i == 1 ? v.ToString("0") + " bg" : i == 2 ? v.ToString("0") + " kg" : "%" + (v * 100).ToString("0"); } }
        void ModYenile()
        {
            if (modS == null) return; modL = Modlar.Gorunen(); sayfa = Mathf.Clamp(sayfa, 0, (modL.Count - 1) / 5); for (int i = 0; i < 5; i++) { int n = sayfa * 5 + i; satir[i].r.gameObject.SetActive(n < modL.Count); if (n < modL.Count) satir[i].t.text = Modlar.Ad(modL[n]) + (Modlar.OdaMi(modL[n]) ? "  (oda)" : ""); }
            sayfaT.text = (sayfa + 1) + " / " + ((modL.Count - 1) / 5 + 1); silD.r.gameObject.SetActive(o.aracAd != ""); silD.t.text = "SEÇİLİ MODU SİL"; silS = 0; ayarB.text = "AYARLAR:  " + Modlar.Ad(o.aracAd); altT.text = Modlar.Ad(o.aracAd) + "  •  gerçek hasar fiziği"; DegerYaz();
        }
        void ModSil() { if (o.aracAd == "" || o.yukleme != null) return; if (Time.unscaledTime > silS) { silS = Time.unscaledTime + 4; silD.t.text = "EMİN MİSİN? SİL"; return; } string ad = o.aracAd; ayarKirli = false; o.AracSec(""); Modlar.Sil(ad); ModMesaj(ad + " silindi.", false); ModYenile(); }
        void ZipSor()
        {
            if (!TouchScreenKeyboard.isSupported) { ZipKaydet("ceyobeam_mod"); return; }
            ModMesaj("Yeni arabanın adını yaz. Zip ve mod bu adı taşıyacak.", false); klavyeBitti = ZipKaydet; kodKlavye = TouchScreenKeyboard.Open("", TouchScreenKeyboardType.Default, false, false, false, false, "Yeni arabanın adı", 24);
        }
        void ZipKaydet(string ad)
        {
            ad = System.Text.RegularExpressions.Regex.Replace(ad ?? "", @"[^\w \-()]", "").Trim(); if (ad.Length > 24) ad = ad.Substring(0, 24).Trim();
            if (ad.Length < 2) { ModMesaj("Ad en az 2 harf olmalı.", true); return; }
            try { ModMesaj("Zip hazırlanıyor...", false); Modlar.PaketVer(Modlar.PaketYaz(o.ayar, ad), ad + ".zip"); } catch (Exception e) { ModMesaj("Kaydedilemedi: " + e.Message, true); }
        }
        public void ModMesaj(string s, bool hata) { if (mesajT == null) return; mesajT.text = s; mesajT.color = hata ? new Color(1, .45f, .35f) : new Color(.75f, .95f, .78f); if (indS != null && indS.gameObject.activeInHierarchy) { indM.text = s; indM.color = mesajT.color; IndirCiz(false); } ModYenile(); if (!MenuAcik) Bildir(s); }

        bool ilk = true;
        public void Menu(bool ac) { if (modS != null) { if (!ac) AyarKaydet(); modS.gameObject.SetActive(false); yapS.gameObject.SetActive(false); if (odaS != null) odaS.gameObject.SetActive(false); if (onS != null) { onS.gameObject.SetActive(false); kodKlavye = null; } if (koyS != null) koyS.gameObject.SetActive(false); if (indS != null) indS.gameObject.SetActive(false); if (gonS != null) { gonS.gameObject.SetActive(false); klavye = null; } ana.gameObject.SetActive(true); ModYenile(); } menu.gameObject.SetActive(ac); hud.gameObject.SetActive(!ac); o.duraklat = ac; foreach (Dugme d in dugmeler) d.basili = false; parmak.Clear(); gz = fr = dr = 0; if (!ac && ilk) { ilk = false; Bildir("Kamerayı çevirmek için boş alana dokunup sürükle"); } }
        public void Bildir(string s) { bilgi.Add(s); if (bilgi.Count > 3) bilgi.RemoveAt(0); bilgiT.text = string.Join("\n", bilgi.ToArray()); bilgiS = 2.6f; }

        Rect guv; int sw, sh;
        void GuvenliAlan()
        {
            Rect r = Screen.safeArea; if (r == guv && sw == Screen.width && sh == Screen.height) return; guv = r; sw = Screen.width; sh = Screen.height;
            kok.anchorMin = new Vector2(r.xMin / sw, r.yMin / sh); kok.anchorMax = new Vector2(r.xMax / sw, r.yMax / sh); kok.offsetMin = kok.offsetMax = Vector2.zero;
        }

        Dugme Bul(Vector2 p) { bool m = MenuAcik; for (int i = dugmeler.Count - 1; i >= 0; i--) { Dugme d = dugmeler[i]; if (d.menu == m && d.r.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(d.r, p, null)) return d; } return null; }
        /// <summary>Test robotu gercek dugme yolunu kullanir.</summary>
        public bool Bas(string ad) { foreach (Dugme d in dugmeler) if (d.ad == ad && d.menu == MenuAcik && d.bas != null && d.r.gameObject.activeInHierarchy) { d.bas(); return true; } return false; }

        Dugme tut; float tutS;   // basili tutulan +/- dugmesi
        void Nokta(int id, Vector2 p, Vector2 delta, bool basla)
        {
            Dugme d = Bul(p);
            if (basla) { parmak[id] = d != null ? 1 : 0; if (d != null && d.bas != null) { d.basili = true; tut = d.tekrar ? d : null; tutS = Time.unscaledTime + .4f; d.bas(); return; } }
            if (d != null && d == tut) { d.basili = true; if (Time.unscaledTime > tutS) { tutS = Time.unscaledTime + .07f; d.bas(); } return; }
            // surus dugmeleri: parmak ustundeyse basilidir; nerede/nasil basladigi onemsiz
            if (d != null && d.bas == null) { d.basili = true; if (!parmak.ContainsKey(id)) parmak[id] = 1; return; }
            int t; if (!parmak.TryGetValue(id, out t)) return; if (t == 1) { if (d != null && d.bas == null) d.basili = true; } else if (!MenuAcik) o.kam.Dondur(delta * (720f / Screen.height));
        }

        public void Oku()
        {
            KlavyeBak(); KodBak(); GuvenliAlan(); foreach (Dugme d in dugmeler) d.basili = false;
            for (int i = 0; i < Input.touchCount; i++) { Touch t = Input.GetTouch(i); if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) { parmak.Remove(t.fingerId); continue; } Nokta(t.fingerId, t.position, t.deltaPosition, t.phase == TouchPhase.Began); }
            if (Input.touchCount == 0) { Vector2 m = Input.mousePosition; if (Input.GetMouseButton(0)) Nokta(-1, m, m - fare, Input.GetMouseButtonDown(0)); else parmak.Remove(-1); fare = m; }
            // bos alanda iki parmak: yakinlastir
            int n = 0; Vector2 a = Vector2.zero, b = Vector2.zero; for (int i = 0; i < Input.touchCount; i++) { Touch t = Input.GetTouch(i); int k; if (parmak.TryGetValue(t.fingerId, out k) && k == 0) { if (n == 0) a = t.position; else b = t.position; n++; } }
            if (n == 2) { float u = (a - b).magnitude; if (ikiUzak > 1 && u > 1) o.kam.Yakinlas(ikiUzak / u); ikiUzak = u; } else ikiUzak = 0;
            if (Input.GetKeyDown(KeyCode.Escape)) Menu(!MenuAcik);
            float dt = Mathf.Min(Time.unscaledDeltaTime, .05f); if (MenuAcik) { girdi = default(Girdi); }
            else
            {
                float g = gaz.basili || Input.GetKey(KeyCode.W) ? 1 : 0, f = fren.basili || Input.GetKey(KeyCode.S) ? 1 : 0, d = (sag.basili || Input.GetKey(KeyCode.D) ? 1 : 0) - (sol.basili || Input.GetKey(KeyCode.A) ? 1 : 0);
                if (Ayar.Egim && d == 0) d = Mathf.Clamp(Mathf.Abs(Input.acceleration.x) < .03f ? 0 : Input.acceleration.x * 2.3f, -1, 1);   // oklar egim acikken de calisir
                gz = Mathf.MoveTowards(gz, g, dt * (g > gz ? 5 : 9)); fr = Mathf.MoveTowards(fr, f, dt * (f > fr ? 6 : 10)); dr = Mathf.MoveTowards(dr, d, dt * 7);
                girdi = new Girdi { gaz = gz, fren = fr, direksiyon = dr, elFreni = el.basili || Input.GetKey(KeyCode.Space) ? 1 : 0 };
                if (Input.GetKeyDown(KeyCode.R)) o.Sifirla(); if (Input.GetKeyDown(KeyCode.C)) Bas("kamera");
            }
            if (Input.GetMouseButtonDown(0) || Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began) dokunma++;
            foreach (Dugme d in dugmeler) { Color c = d.secili != null && d.secili() ? VUR : d.c; if (d.basili) c = Color.Lerp(c, Color.white, .45f); if (d.im.color != c) d.im.color = c; }
        }

        readonly bool sanal = Application.platform == RuntimePlatform.Android && SystemInfo.processorType.ToLowerInvariant().Contains("x86"); int dokunma, gunlukN; int sHiz = -1, sHasar = -1, sV = -9;
        public void Guncelle(Arac a, float dt)
        {
            bool uc = o.kam.mod == Kamera.UCAN; if (ucI.r.gameObject.activeSelf != uc) foreach (Dugme q in new[] { ucI, ucG, ucA }) { q.r.gameObject.SetActive(uc); q.basili = false; } o.kam.ucGaz = uc ? (ucI.basili ? 1 : 0) - (ucG.basili ? 1 : 0) : 0;
            int h = Mathf.RoundToInt((float)Math.Abs(a.hizIleri) * 3.6f); if (h != sHiz) { sHiz = h; hizT.text = h.ToString(); }
            int v = a.vites; if (v != sV) { sV = v; vitesT.text = v == 0 ? "R" : v == 1 ? "N" : "D" + (v - 1); }
            dirG.rectTransform.anchoredPosition = new Vector2((float)girdi.direksiyon * 90, 0); dirG.color = Math.Abs(girdi.direksiyon) > .05 ? VUR : Color.white;
            rpm.rectTransform.sizeDelta = new Vector2(234 * Mathf.Clamp01((float)a.devir / 7400), 12); rpm.color = a.devir > 6600 ? new Color(1, .12f, .08f) : VUR;
            int y = Time.frameCount % 10 == 0 ? Mathf.RoundToInt((float)a.HasarYuzde()) : sHasar; if (y != sHasar && y >= 0) { sHasar = y; hasarT.text = "HASAR  %" + y; hasarT.color = Color.Lerp(Color.white, new Color(1, .3f, .2f), y / 60f); }
            if (Time.frameCount % 10 == 0) { SemaGuncelle(a); MotorCiz(a); }
            if (bilgiS > 0) { bilgiS -= dt; bilgiT.color = new Color(1, 1, 1, Mathf.Clamp01(bilgiS * 2)); if (bilgiS <= 0) { bilgi.Clear(); bilgiT.text = ""; } }
            if (sanal && Time.unscaledTime > gunlukN * 3) { gunlukN++; if (gunlukN < 400) Debug.Log("CEYOBEAM durum menu=" + MenuAcik + " hiz=" + h + " hasar=" + sHasar + " kamera=" + o.kam.mod + " gazB=" + girdi.gaz.ToString("0.0") + " dir=" + girdi.direksiyon.ToString("0.0") + " sapma=" + a.sapma.ToString("0.00") + " parmak=" + Input.touchCount + " dokunma=" + dokunma + " fizik=" + o.fizikMs.ToString("0.0") + "ms"); }
            fpsS += Time.unscaledDeltaTime; fpsN++; if (fpsS > .5f) { fpsT.text = Ayar.Fps ? Mathf.RoundToInt(fpsN / fpsS) + " FPS   fizik " + o.fizikMs.ToString("0.0") + " ms" : ""; fpsS = 0; fpsN = 0; }
        }
    }
}
