using System.Collections;
using System.Collections.Generic;
using Ceyobeam.Cekirdek;
using UnityEngine;
using UnityEngine.UI;

namespace Ceyobeam
{
    /// <summary>Tanitim filmi 2: araba karanlik, sonsuz bir yolda giderken parca parca toplanir.</summary>
    public partial class Film
    {
        // ------------------------------------------------------------ oyundaki FILM tusu: oyuncu ekran kaydini acar, film canli oynar
        public static bool acik; public static float hizli = 1; bool canli; float Adim { get { return canli ? Mathf.Min(Time.unscaledDeltaTime, .05f) * hizli : DT; } } Image perde; Text yazi; GameObject tuval; float motorZ;
        public static void Oynat() { Oyun o = Oyun.I; if (acik || o == null) return; if (o.online.bagli) { o.ui.Bildir("Film için önce odadan çık."); o.ui.Menu(false); return; } if (o.arabalar.Count > (o.arac.dorse != null ? 2 : 1)) { o.ui.Bildir("Film için önce koyduğun arabaları sil."); o.ui.Menu(false); return; } if (o.arac.dorse != null) { o.ui.Bildir("Film dorsesiz arabayla çekilir."); o.ui.Menu(false); return; } acik = true; Film f = new GameObject("Film").AddComponent<Film>(); f.canli = true; f.o = o; f.StartCoroutine(f.Canli()); }
        System.Action geriAl;
        void Update() { if (canli && (Input.touchCount >= 3 || Input.GetKeyDown(KeyCode.Escape))) { StopAllCoroutines(); Bitir(); } }
        void PerdeKur()
        {
            tuval = new GameObject("perde"); Canvas c = tuval.AddComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = 50; CanvasScaler s = tuval.AddComponent<CanvasScaler>(); s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; s.referenceResolution = new Vector2(1280, 720); s.matchWidthOrHeight = 1;
            RectTransform r = new GameObject("renk").AddComponent<RectTransform>(); r.SetParent(tuval.transform, false); r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; perde = r.gameObject.AddComponent<Image>(); perde.color = Color.black; perde.raycastTarget = false;
            r = new GameObject("yazi").AddComponent<RectTransform>(); r.SetParent(tuval.transform, false); r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; yazi = r.gameObject.AddComponent<Text>(); yazi.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); yazi.alignment = TextAnchor.MiddleCenter; yazi.color = Color.white; yazi.fontStyle = FontStyle.Bold; yazi.raycastTarget = false;
        }
        /// <summary>Govdenin sabit kismi malzemeye gore katman katman gelir: once iskelet ve ic, sonra kabuk.</summary>
        void FilmNo()
        {
            foreach (Material m in o.gorsel.govde.sharedMaterials) { int n; if (m.name.StartsWith("bavara_") && int.TryParse(m.name.Substring(7), out n)) m.SetFloat("_FilmNo", 24 + n); else if (m.name.StartsWith("mod_") && int.TryParse(m.name.Substring(4), out n) && o.su.model != null && n < o.su.model.malzeme.Count) { int u = o.su.model.malzeme[n].tur; m.SetFloat("_FilmNo", u == 0 ? 24 : u == 7 ? 31 : u == 12 ? 36 : 34); } }
            if (o.gorsel.camR != null) o.gorsel.camR.sharedMaterial.SetFloat("_FilmNo", 30);
        }
        IEnumerator Canli()
        {
            PerdeKur(); o.ui.Menu(false); Arayuz(false); o.zaman = 1; int kr = o.kam.rontgen; bool far = o.far; o.kam.rontgen = 0; g = new Girdi { elFreni = 1 }; o.bot = () => g; o.botDt = 0; yazi.fontSize = 44;
            for (float s = 5; s > 0; s -= Adim) { yazi.text = "EKRAN KAYDINI BAŞLAT\n\n" + Mathf.CeilToInt(s) + "\n\n<size=24>Filmden çıkmak için ekrana 3 parmakla dokun</size>"; yield return null; }
            Material gok = RenderSettings.skybox; Texture yt = RenderSettings.customReflectionTexture; Color a0 = RenderSettings.ambientSkyColor, a1 = RenderSettings.ambientEquatorColor, a2 = RenderSettings.ambientGroundColor, gr = o.gunes.color; float gs = o.gunes.intensity; Quaternion gd = o.gunes.transform.rotation; float yu = o.yansima.farClipPlane; var yd = o.yansima.timeSlicingMode; var yc = o.yansima.clearFlags; CameraClearFlags kc = o.kam.cam.clearFlags;
            geriAl = () =>
            {
                geriAl = null; toplan = false; GeriAl(); motorHep = false; Shader.DisableKeyword("FILM"); if (mp != null) foreach (MP m in mp) if (m.r != null) m.r.forceRenderingOff = false; foreach (Light l in serit) if (l != null) Destroy(l.gameObject); foreach (Light l in new[] { arka, on_, dolgu, fsol, fsag }) if (l != null) Destroy(l.gameObject); if (yol != null) Destroy(yol.gameObject);
                RenderSettings.skybox = gok; RenderSettings.customReflectionTexture = yt; RenderSettings.ambientSkyColor = a0; RenderSettings.ambientEquatorColor = a1; RenderSettings.ambientGroundColor = a2; o.gunes.color = gr; o.gunes.intensity = gs; o.gunes.transform.rotation = gd; o.yansima.farClipPlane = yu; o.yansima.timeSlicingMode = yd; o.yansima.clearFlags = yc; o.kam.cam.clearFlags = kc; Ayar.Uygula();
                o.Bekle(); o.arac.zemin = o.sehir; o.arac.cisimler = o.sehir.cisimler; o.sehirG.gameObject.SetActive(true); o.far = far; o.Isinla(o.konum);
            };
            yazi.text = ""; serit = new Light[0]; motorZ = (float)o.arac.motorKok.z - 1.3f; if (Mathf.Abs(motorZ) < .35f) motorZ = 0; yield return ToplanFilm(0, 22.3f);
            perde.color = Color.white; geriAl(); yield return null; StartCoroutine(PerdeAc(.35f)); yield return Yol(); o.zaman = 1; yield return Carp();
            o.zaman = 1; perde.color = new Color(.016f, .024f, .043f, 1); yazi.fontSize = 150; yazi.text = "CEYOBEAM"; for (float s = 0; s < 3; s += Adim) { yazi.color = new Color(1, 1, 1, Mathf.Clamp01(s * 2) * Mathf.Clamp01((3 - s) * 2)); yield return null; } Bitir();
        }
        IEnumerator PerdeSil(float s) { for (float q = 0; q < s; q += Adim) { perde.color = new Color(0, 0, 0, 1 - q / s); yield return null; } perde.color = Color.clear; }
        IEnumerator PerdeAc(float s) { for (float q = 0; q < s; q += Adim) { perde.color = new Color(1, 1, 1, 1 - q / s); yield return null; } perde.color = Color.clear; }
        void Bitir()
        {
            cek = null; if (geriAl != null) geriAl(); o.bot = null; o.zaman = 1; o.HaritaOnar(); o.Isinla(o.konum); Arayuz(true); o.ui.Menu(true); acik = false; Destroy(tuval); Destroy(gameObject);
        }

        public static bool motorHep; bool toplan; float T; Transform yol; Light[] serit; Light arka, on_, dolgu, fsol, fsag; Material isik;
        class DuzYol : IZemin { public void Zemin(double x, double z, out double h, out V3 n, out int y) { h = 0; n = new V3(0, 1, 0); y = 0; } }
        /// <summary>Bir parcanin gelisi: ne zaman, ne kadar surede, nereden (sag, yukari, ileri; metre) ve hangi donuklukle.</summary>
        class Gelis { public float bas, sure; public Vector3 yer, don, orta; public bool vurdu; public Gelis(float b, float s, float r, float u, float f, float dx, float dy, float dz) { bas = b; sure = s; yer = new Vector3(r, u, f); don = new Vector3(dx, dy, dz); }
            public Gelis Orta(float x, float y, float z) { orta = new Vector3(x, y, z); return this; } }
        readonly Dictionary<int, Gelis> govdeG = new Dictionary<int, Gelis>();
        void GovdeKur()
        {
            // 13-16 lastik+jant, 17-20 kaliper; 24+malzeme: govdenin sabit kismi
            govdeG[13] = new Gelis(.15f, 1.9f, 0, 0, -26, 0, 0, 0); govdeG[14] = new Gelis(.65f, 1.8f, 0, 0, -26, 0, 0, 0); govdeG[15] = new Gelis(1.15f, 1.5f, 0, 0, -26, 0, 0, 0); govdeG[16] = new Gelis(1.5f, 1.4f, 0, 0, -26, 0, 0, 0);
            for (int w = 0; w < 4; w++) govdeG[17 + w] = new Gelis(3.35f + w * .16f, .45f, w % 2 == 0 ? .9f : -.9f, 1.6f, 0, 0, 0, 160).Orta(w % 2 == 0 ? -.82f : .82f, .33f, w < 2 ? 1.43f : -1.43f);
            govdeG[26] = new Gelis(13.3f, .8f, 0, 3.4f, 0, 10, 0, 0).Orta(0, .4f, 0); govdeG[29] = new Gelis(14.0f, .5f, 0, .2f, 4, 0, 0, 30).Orta(0, .45f, 0);
            govdeG[34] = new Gelis(14.35f, .75f, 0, 3.2f, 0, -14, 25, 0).Orta(0, .7f, -.3f); govdeG[35] = new Gelis(15.1f, .6f, 0, 1.6f, 3, 35, 0, 0).Orta(0, .6f, 1.4f);
            govdeG[25] = new Gelis(16.15f, .75f, 0, 3.2f, -.5f, -8, 0, 0).Orta(0, .8f, 0); govdeG[24] = new Gelis(16.45f, .75f, 0, 3.6f, -1.2f, 10, 0, 0).Orta(0, .8f, 0);
            govdeG[5] = new Gelis(17.2f, .5f, -3.4f, .4f, .3f, 0, 70, 15).Orta(-.8f, .7f, .15f); govdeG[6] = new Gelis(17.35f, .5f, 3.4f, .4f, .3f, 0, -70, -15).Orta(.8f, .7f, .15f); govdeG[7] = new Gelis(17.6f, .5f, -3.4f, .5f, -.4f, 0, -60, 20).Orta(-.85f, .7f, -.9f); govdeG[8] = new Gelis(17.75f, .5f, 3.4f, .5f, -.4f, 0, 60, -20).Orta(.85f, .7f, -.9f);
            govdeG[30] = new Gelis(18.15f, .5f, 0, 2.6f, 0, 20, 0, 0).Orta(0, 1.2f, -.4f); govdeG[36] = new Gelis(18.4f, .4f, 0, .3f, -3, 0, 0, 0); govdeG[3] = new Gelis(18.65f, .5f, 0, .3f, -3.4f, 40, 0, 12).Orta(0, .5f, -2.2f); govdeG[4] = new Gelis(18.95f, .5f, 0, 2.6f, -1, -70, 0, 0).Orta(0, .9f, -2.1f);
            govdeG[11] = new Gelis(19.65f, .45f, -2.6f, .5f, .8f, 0, 60, 0).Orta(-.85f, .6f, 1.2f); govdeG[12] = new Gelis(19.8f, .45f, 2.6f, .5f, .8f, 0, -60, 0).Orta(.85f, .6f, 1.2f); govdeG[31] = new Gelis(20.1f, .4f, 0, .5f, 2, 0, 0, 0); govdeG[2] = new Gelis(20.4f, .5f, 0, .2f, 2.9f, -35, 0, 10).Orta(0, .45f, 2.1f);
            govdeG[9] = new Gelis(20.2f, .4f, -2.2f, .6f, 0, 0, 120, 60).Orta(-.9f, 1, .4f); govdeG[10] = new Gelis(20.3f, .4f, 2.2f, .6f, 0, 0, -120, -60).Orta(.9f, 1, .4f); govdeG[1] = new Gelis(20.85f, .55f, 0, 2.2f, -.4f, -60, 0, 0).Orta(0, .85f, 1.4f);
        }
        Gelis MotorG(string a, int no)
        {
            if (a == "krank") return new Gelis(4.3f, .8f, 0, 3, 0, 40, 0, 0);
            if (a.StartsWith("piston")) return new Gelis(5.35f + no * .26f, .5f, no % 2 == 0 ? -1.2f : 1.2f, 1.7f, .4f, 90, 0, no % 2 == 0 ? 140 : -140); if (a.StartsWith("biyel")) return new Gelis(5.2f + no * .26f, .5f, no % 2 == 0 ? 1.2f : -1.2f, 1.5f, .4f, 60, 0, no % 2 == 0 ? -120 : 120);
            switch (a)
            {
                case "karter": return new Gelis(7.45f, .45f, 0, -.33f, 1.6f, 0, 0, 40); case "kafa": return new Gelis(7.8f, .5f, 0, 1.7f, 0, 0, 25, 0); case "milE": return new Gelis(8.25f, .45f, -1.5f, .7f, 0, 0, 40, 0); case "milX": return new Gelis(8.4f, .45f, 1.5f, .7f, 0, 0, -40, 0);
                case "zincir": return new Gelis(8.8f, .5f, 0, .15f, 1.5f, 0, 0, 70); case "zincirArka": return new Gelis(9.8f, .5f, 0, .15f, -1.6f, 0, 0, -70); case "ray": return new Gelis(9.15f, .35f, .5f, .3f, 1.2f, 0, 0, 40);
                case "ust": return new Gelis(10.55f, .5f, 0, 1.5f, 0, 0, 0, 50); case "manifold": return new Gelis(10.85f, .45f, 1.6f, .3f, 0, 0, 0, -50); case "rad": return new Gelis(11.1f, .45f, 0, .4f, 1.8f, 40, 0, 0); case "fan": return new Gelis(11.3f, .35f, 0, .4f, 1.6f, 0, 0, 0);
                case "sanziman": return new Gelis(11.45f, .45f, -.7f, .35f, -1.4f, 0, 60, 0); case "saft": return new Gelis(no == 0 ? 11.8f : 12.05f, .45f, no == 0 ? -1.4f : 1.4f, .5f, -.6f, 0, no == 0 ? 50 : -50, 0); case "dif": return new Gelis(12.35f, .4f, 0, .8f, -1.6f, 60, 0, 0); case "aks": return new Gelis(12.6f + no * .08f, .35f, no % 2 == 0 ? -1.4f : 1.4f, .7f, 0, 0, 0, 0);
            }
            return a.StartsWith("supap") || a.StartsWith("yay") ? new Gelis(8.05f, .4f, 0, 1.2f, 0, 0, 0, 0) : new Gelis(7, .55f, 0, 1.9f, .2f, 0, -30, 0);
        }
        static float Otur(float q) { return .3f * q + .7f * q * q * q; }
        float sarsin; readonly List<KeyValuePair<Transform, KeyValuePair<Vector3, Quaternion>>> geri = new List<KeyValuePair<Transform, KeyValuePair<Vector3, Quaternion>>>(); readonly Vector4[] fk = new Vector4[40], fd = new Vector4[40]; class MP { public Transform t; public Renderer r; public Gelis g; public Vector3 c; } List<MP> mp;
        void GeriAl() { foreach (var q in geri) if (q.Key != null) { q.Key.localPosition = q.Value.Key; q.Key.localRotation = q.Value.Value; } geri.Clear(); }
        void Vur(Gelis g, Vector3 y, float guc) { if (g.vurdu || T < g.bas + g.sure) return; g.vurdu = true; if (T - g.bas - g.sure > .1f) return; o.efekt.FilmKivilcim(y, AracGorsel.U(o.arac.hiz), (int)(22 * guc)); sarsin = Mathf.Max(sarsin, .022f * guc); }
        void Toplan()
        {
            Arac a = o.arac; Vector3 R = AracGorsel.U(a.sag), U = AracGorsel.U(a.yukari), F = AracGorsel.U(a.ileri);
            foreach (var kv in govdeG)
            {
                int i = kv.Key; Gelis g = kv.Value; float q = Mathf.Clamp01((T - g.bas) / g.sure); bool teker = i >= 13 && i < 17; float s = teker ? 1 - Mathf.Pow(1 - q, 2.2f) : Otur(q); Quaternion d = Quaternion.Slerp(Quaternion.Euler(g.don), Quaternion.identity, s); Vector3 k = g.yer * (1 - s);
                fd[i] = new Vector4(d.x, d.y, d.z, d.w); if (teker) fk[i] = R * k.x + U * k.y + F * k.z; else fk[i] = g.orta - d * g.orta + k; fk[i].w = T < g.bas ? 1 : 0; if (!teker) Vur(g, Yer(g.orta.x, g.orta.y, g.orta.z), i < 13 || i >= 24 ? 1 : .5f);
            }
            Shader.SetGlobalVectorArray("_FilmK", fk); Shader.SetGlobalVectorArray("_FilmD", fd);
            if (mp == null)
            {
                mp = new List<MP>(); Dictionary<string, int> say = new Dictionary<string, int>();
                foreach (Renderer r in o.su.mg.GetComponentsInChildren<Renderer>(true)) { string ad = r.name; int n; say.TryGetValue(ad, out n); say[ad] = n + 1; mp.Add(new MP { t = r.transform, r = r, g = MotorG(ad, n), c = r.GetComponent<MeshFilter>().sharedMesh.bounds.center }); }
                Debug.Log("FILM motor parcalari: " + string.Join(" ", new List<string>(say.Keys)));
            }
            geri.Clear(); foreach (MP m in mp)
            {
                float q = Mathf.Clamp01((T - m.g.bas) / m.g.sure); m.r.forceRenderingOff = T < m.g.bas; Vector3 c = m.t.TransformPoint(m.c); if (q >= 1) { Vur(m.g, c, .55f); continue; } if (q <= 0) continue;
                geri.Add(new KeyValuePair<Transform, KeyValuePair<Vector3, Quaternion>>(m.t, new KeyValuePair<Vector3, Quaternion>(m.t.localPosition, m.t.localRotation)));
                float s = Otur(q); Quaternion d = Quaternion.Slerp(Quaternion.Euler(m.g.don), Quaternion.identity, s); Quaternion ek = Quaternion.LookRotation(F, U); d = ek * d * Quaternion.Inverse(ek); Vector3 k = m.g.yer * (1 - s); m.t.position = c + d * (m.t.position - c) + R * k.x + U * k.y + F * k.z; m.t.rotation = d * m.t.rotation;
            }
            // yol ve isiklar arabayla gelir
            float z = (float)a.merkez.z; yol.position = new Vector3(0, 0, Mathf.Floor(z / 24) * 24); int b = Mathf.RoundToInt((z - 13) / 24); for (int i = 0; i < serit.Length; i++) serit[i].transform.position = new Vector3(0, 5.2f, (b + (serit.Length == 1 ? 0 : i - 1)) * 24 + 12);
            arka.transform.position = Yer(1.6f, 3.4f, -4.6f); on_.transform.position = Yer(-3.4f, 2.4f, 4.4f); dolgu.transform.position = Yer(3.4f, 1.2f, 3.0f); bool far = T > 21.45f; o.far = far; fsol.enabled = fsag.enabled = far; fsol.transform.SetPositionAndRotation(Yer(-.65f, .65f, 2.35f), Quaternion.LookRotation(F - U * .07f)); fsag.transform.SetPositionAndRotation(Yer(.65f, .65f, 2.35f), Quaternion.LookRotation(F - U * .07f));
            sarsin *= Mathf.Pow(.82f, Adim * 30); if (!canli) { o.yansima.transform.position = Yer(0, 1.1f, 0); o.yansima.RenderProbe(); }
        }
        Light Isik(LightType t, Color c, float g, float uzak) { Light l = new GameObject("film isigi").AddComponent<Light>(); l.type = t; l.color = c; l.intensity = g; l.range = uzak; l.renderMode = LightRenderMode.ForcePixel; l.shadows = LightShadows.None; return l; }
        void Kutu(Material m, float x, float y, float z, float bx, float by, float bz) { GameObject k = GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(k.GetComponent<Collider>()); k.transform.SetParent(yol, false); k.transform.localPosition = new Vector3(x, y, z); k.transform.localScale = new Vector3(bx, by, bz); MeshRenderer r = k.GetComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
        void YolKur()
        {
            yol = new GameObject("film yolu").transform; Shader s = Resources.Load<Shader>("Golge/Sehir"); Material asf = new Material(s) { mainTexture = Dokular.Yap(Yuz.Asfalt), color = new Color(.62f, .64f, .7f) }; asf.SetFloat("_Puruz", .62f); Material beyaz = new Material(s) { mainTexture = Texture2D.whiteTexture, color = new Color(.8f, .8f, .8f) }; beyaz.SetFloat("_Puruz", .4f); asf.SetFloat("_Yans", 1); beyaz.SetFloat("_Yans", .5f); Material beton = new Material(s) { mainTexture = Texture2D.whiteTexture, color = new Color(.16f, .17f, .19f) }; beton.SetFloat("_Puruz", .5f);
            isik = new Material(Resources.Load<Shader>("Golge/Parcacik")) { mainTexture = Texture2D.whiteTexture };
            Mesh m = new Mesh(); m.vertices = new[] { new Vector3(-9, 0, -192), new Vector3(-9, 0, 192), new Vector3(9, 0, 192), new Vector3(9, 0, -192) }; m.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up }; m.uv = new[] { new Vector2(-2.25f, -48), new Vector2(-2.25f, 48), new Vector2(2.25f, 48), new Vector2(2.25f, -48) }; m.colors = new[] { Color.white, Color.white, Color.white, Color.white }; m.triangles = new[] { 0, 1, 2, 0, 2, 3 }; m.RecalculateBounds();
            GameObject g = new GameObject("asfalt"); g.transform.SetParent(yol, false); g.AddComponent<MeshFilter>().sharedMesh = m; g.AddComponent<MeshRenderer>().sharedMaterial = asf;
            foreach (int y in new[] { -1, 1 }) { Kutu(beyaz, y * 6.2f, .004f, 0, .14f, .012f, 384); Kutu(beton, y * 8, .4f, 0, .35f, .8f, 384); }
            for (int i = -16; i < 16; i++) { Kutu(beyaz, -2.05f, .004f, i * 12, .13f, .012f, 4); Kutu(beyaz, 2.05f, .004f, i * 12 + 0, .13f, .012f, 4); }
            for (int i = -8; i < 8; i++) { float z = i * 24 + 12; Kutu(isik, 0, 6.3f, z, 9, .10f, .30f); Kutu(beton, 0, 6.48f, z, 16.4f, .24f, .45f); Kutu(beton, -8.1f, 3.2f, z, .28f, 6.4f, .35f); Kutu(beton, 8.1f, 3.2f, z, .28f, 6.4f, .35f); foreach (int y in new[] { -1, 1 }) { Kutu(isik, y * 7.8f, .84f, z, .06f, .05f, 1.6f); Kutu(isik, y * 7.8f, .84f, z + 12, .06f, .05f, 1.6f); } }
        }
        struct Plan { public float a, b, f0, f1; public Vector3 p0, p1, l0, l1; public Plan(float a, float b, Vector3 p0, Vector3 p1, Vector3 l0, Vector3 l1, float f0, float f1) { this.a = a; this.b = b; this.p0 = p0; this.p1 = p1; this.l0 = l0; this.l1 = l1; this.f0 = f0; this.f1 = f1; } }
        static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }
        static readonly Plan[] PLAN = {
            new Plan(0, 3.2f, V(-3.1f, .30f, 5.4f), V(-2.4f, .34f, 4.1f), V(0, .5f, .2f), V(.1f, .38f, -.3f), 42, 38),
            new Plan(3.2f, 5.1f, V(2.6f, 5.6f, -3.4f), V(1.2f, 4.0f, .2f), V(0, .3f, .2f), V(0, .4f, .9f), 44, 40),
            new Plan(5.1f, 7.3f, V(-1.5f, 1.65f, 2.9f), V(-.95f, 1.5f, 2.55f), V(0, .58f, 1.3f), V(0, .6f, 1.3f), 40, 36),
            new Plan(7.3f, 9.8f, V(1.35f, 1.55f, 3.1f), V(.35f, 1.15f, 3.0f), V(0, .66f, 1.3f), V(0, .64f, 1.4f), 42, 36),
            new Plan(9.8f, 10.5f, V(.9f, 1.35f, -.35f), V(.55f, 1.2f, -.15f), V(0, .64f, 1.1f), V(0, .64f, 1.1f), 42, 38),
            new Plan(10.5f, 11.55f, V(-1.5f, 1.75f, 3.3f), V(-1.1f, 1.6f, 3.1f), V(0, .62f, 1.4f), V(0, .6f, 1.45f), 42, 38),
            new Plan(11.55f, 13.2f, V(-2.7f, 1.15f, .9f), V(-2.5f, .85f, -1.1f), V(0, .38f, .55f), V(0, .36f, -.7f), 50, 48),
            new Plan(13.2f, 16, V(-4.4f, 2.3f, 4.8f), V(-3.5f, 1.45f, 4.7f), V(0, .7f, .1f), V(0, .62f, .2f), 44, 40),
            new Plan(16, 18.05f, V(-5.4f, 1.25f, 1.2f), V(-4.9f, .95f, -2.2f), V(0, .8f, .1f), V(0, .7f, -.1f), 46, 44),
            new Plan(18.05f, 19.55f, V(2.7f, 1.35f, -5.6f), V(3.5f, 1.05f, -4.8f), V(0, .75f, -.5f), V(0, .68f, -.6f), 44, 42),
            new Plan(19.55f, 22.3f, V(-2.3f, .75f, 5.9f), V(-.25f, .5f, 5.4f), V(0, .68f, .8f), V(0, .6f, 1f), 42, 36) };
        IEnumerator ToplanFilm(float t0, float t1)
        {
            GovdeKur(); o.Isinla(0); o.Bekle(); o.arac.zemin = new DuzYol(); o.arac.cisimler = new CisimIzgara(); o.arac.Sifirla(new V3(0, 0, 0), 0, 27); motorHep = true; Shader.EnableKeyword("FILM"); o.kam.rontgen = 0;
            FilmNo();
            o.sehirG.gameObject.SetActive(false); YolKur(); RenderSettings.skybox = null; RenderSettings.customReflectionTexture = null; RenderSettings.ambientSkyColor = new Color(.13f, .15f, .21f); RenderSettings.ambientEquatorColor = new Color(.07f, .08f, .11f); RenderSettings.ambientGroundColor = new Color(.03f, .03f, .035f); RenderSettings.fogColor = new Color(.012f, .015f, .024f); RenderSettings.fogStartDistance = 14; RenderSettings.fogEndDistance = 150; o.kam.cam.clearFlags = CameraClearFlags.SolidColor; o.kam.cam.backgroundColor = RenderSettings.fogColor; o.kam.cam.farClipPlane = 260;
            o.yansima.timeSlicingMode = UnityEngine.Rendering.ReflectionProbeTimeSlicingMode.NoTimeSlicing; o.yansima.clearFlags = UnityEngine.Rendering.ReflectionProbeClearFlags.SolidColor; o.yansima.backgroundColor = new Color(.02f, .025f, .04f); o.yansima.farClipPlane = 120;
            o.gunes.color = new Color(.55f, .68f, 1); o.gunes.intensity = .38f; o.gunes.transform.rotation = Quaternion.Euler(38, 200, 0); QualitySettings.pixelLightCount = !canli ? 9 : Ayar.Grafik == 0 ? 2 : Ayar.Grafik == 1 ? 4 : 6; QualitySettings.shadowDistance = 30;
            int ns = !canli ? 3 : Ayar.Grafik == 2 ? 3 : 1; serit = new Light[ns]; for (int i = 0; i < ns; i++) serit[i] = Isik(LightType.Point, new Color(.86f, .93f, 1), 2.6f, 13.5f); arka = Isik(LightType.Point, new Color(.55f, .75f, 1), 2.2f, 10); on_ = Isik(LightType.Point, new Color(1, .93f, .84f), 1.5f, 9); dolgu = Isik(LightType.Point, new Color(1, .55f, .28f), .8f, 7); if (canli && Ayar.Grafik < 2) { dolgu.enabled = false; if (Ayar.Grafik == 0) arka.enabled = false; }
            fsol = Isik(LightType.Spot, new Color(1, .97f, .9f), 3, 60); fsag = Isik(LightType.Spot, new Color(1, .97f, .9f), 3, 60); fsol.spotAngle = fsag.spotAngle = 60; fsol.enabled = fsag.enabled = false;
            foreach (Gelis g in govdeG.Values) if (g.bas + g.sure < t0) g.vurdu = true; T = t0; toplan = true;
            cek = s => { Plan p = PLAN[PLAN.Length - 1]; foreach (Plan q in PLAN) if (T >= q.a - .001f && T < q.b - .001f) p = q; if (p.a > 5 && p.a < 11.5f) { p.p0.z += motorZ; p.p1.z += motorZ; p.l0.z += motorZ; p.l1.z += motorZ; } float x = Mathf.Clamp01((T - p.a) / (p.b - p.a)), e = Mathf.Lerp(x, Yum(x), .5f); Vector3 b = Vector3.Lerp(p.l0, p.l1, e), y = Vector3.Lerp(p.p0, p.p1, e), n = new Vector3(Mathf.PerlinNoise(T * 1.7f, 3) - .5f, Mathf.PerlinNoise(7, T * 1.9f) - .5f, 0) * .05f + Random.insideUnitSphere * sarsin; return new Kare(Yer(y.x, y.y, y.z) + n, Yer(b.x, b.y, b.z) + n * .4f, Mathf.Lerp(p.f0, p.f1, e)); };
            System.Action sur = () => { double v = V3.Dot(o.arac.hiz, o.arac.ileri); g = new Girdi { gaz = M.Clamp01((29 - v) * .35 + .22), direksiyon = M.Clamp(-o.arac.merkez.x * .04 - o.arac.ileri.x * 1.2, -.3, .3) }; };
            for (int i = 0; i < 45; i++) { sur(); yield return new WaitForEndOfFrame(); GeriAl(); yield return null; } if (canli) StartCoroutine(PerdeSil(.6f));
            for (int i = 0; ; i++) { T = canli ? (i == 0 ? t0 : T + Adim) : t0 + i * DT; if (T >= t1 - .001f) break; if (canli && T > t1 - .16f) perde.color = new Color(1, 1, 1, Mathf.Clamp01((T - t1 + .16f) / .14f)); sur(); yield return Cek1(0); } toplan = false;
        }
        IEnumerator Yol()
        {   // gunduz: toplanan araba sehirde tam gaz
            g = new Girdi { gaz = 1 }; o.Isinla(0); V3 y0 = o.su.yer; double yw = o.su.yaw; o.arac.Sifirla(y0, yw, 27); cek = s => new Kare(Yer(-2.1f, .42f, 4.6f), Yer(0, .6f, .6f), 50); yield return Bekle(12);
            cek = s => { float q = Yum(s); return new Kare(Vector3.Lerp(Yer(-.6f, .42f, 5.2f), Yer(-2.5f, .5f, 3.9f), q) + Random.insideUnitSphere * .006f, Yer(0, .62f, .5f), Mathf.Lerp(40, 52, q)); }; yield return Cek(50);
            Vector3 c = AracGorsel.U(o.arac.merkez), f = AracGorsel.U(o.arac.ileri), r = AracGorsel.U(o.arac.sag); Vector3 yer = c + f * 24 + r * 3.4f + Vector3.up * .5f; cek = s => new Kare(yer, Yer(0, .6f, 0), 42); yield return Cek(48);
            cek = s => { float q = Yum(s); return new Kare(Vector3.Lerp(Yer(2.4f, .8f, -4.8f), Yer(1.2f, 1.5f, -6.4f), q) + Random.insideUnitSphere * .008f, Yer(0, .75f, 1.5f), 56); }; yield return Cek(45);
        }
        IEnumerator Carp()
        {   // toplanan parcalar tek tek geri dagilir
            Koy(0, -606, System.Math.PI, 158); g = new Girdi { gaz = 1 }; cek = s => new Kare(Yer(3.4f, .7f, 3.4f), Yer(0, .6f, .4f), 46); yield return Bekle(4);
            cek = s => { float q = Yum(s); return new Kare(Vector3.Lerp(Yer(4.6f, .55f, 5.4f), Yer(4.4f, .8f, 1.2f), q) + Random.insideUnitSphere * .01f, Yer(0, .6f, .3f), 46); }; float say = 0; while (say < 60 && o.arac.merkez.z > -672) { say += Adim * 30; yield return Cek1(say / 40f); }
            bool degdi = false; float son = 0; float gec = 0; Vector3 yan = new Vector3(5.0f, 1.0f, -684.6f), us = new Vector3(6.6f, 2.3f, -680.2f);
            cek = s => { float q = Yum(gec), w = Yum(Mathf.Clamp01((son - 40) / 190f)); Vector3 m = Yer(0, .65f, .9f); m.z = Mathf.Max(m.z, -687.6f); return new Kare(Vector3.Lerp(Vector3.Lerp(Yer(4.4f, .8f, 1.2f), yan, q), us, w) + Titre((int)son) * 1.6f, Vector3.Lerp(m, new Vector3(m.x, .75f, m.z + .5f), w), Mathf.Lerp(46, 50, w)); };
            for (float i = 0; i < 380 && son < 270; i += Adim * 30)
            {
                float d = (float)o.arac.merkez.z + 688.5f - 2.36f; if (d < .06f) degdi = true; if (degdi) son += Adim * 30; o.zaman = degdi ? (son < 150 ? .04f : son < 215 ? Mathf.Lerp(.04f, .25f, (son - 150) / 65f) : Mathf.Lerp(.25f, 1, (son - 215) / 40f)) : Mathf.Lerp(.05f, 1, Mathf.Clamp01((d - .3f) / 12)); if (d < 14) gec = Mathf.Min(1, gec + Adim * 30 / 40f); g = new Girdi { gaz = degdi ? 0 : 1 }; yield return Cek1(0);
            }
        }
    }
}
