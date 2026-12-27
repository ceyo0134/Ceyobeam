using System.Collections.Generic;
using Ceyobeam.Cekirdek;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ceyobeam
{
    /// <summary>Fizik iskeletini ekrana tasir. Kaplama ekran kartinda yapilir; islemci yalnizca nokta donusumlerini yollar.</summary>
    public class AracGorsel : MonoBehaviour
    {
        Texture2D cer; float[] tampon; Mesh orgu, camOrgu; Material[] mat; Material cam; readonly float[] durum = new float[16];
        public MeshRenderer govde, camR; Light farSol, farSag;
        int kDurum, kCer, kCerH; bool yarik; public Color boyaRengi = new Color(.05f, .20f, .74f);
        public static Vector3 U(V3 v) { return new Vector3((float)v.x, (float)v.y, (float)v.z); }

        readonly List<Object> cop = new List<Object>(); readonly List<Material> farM = new List<Material>(), stopM = new List<Material>();
        void OnDestroy() { foreach (Object o in cop) if (o != null) Destroy(o); }

        public void Kur(Arac a, ModOku mod = null)
        {
            kDurum = Shader.PropertyToID("_Durum"); kCer = Shader.PropertyToID("_Cer"); kCerH = Shader.PropertyToID("_CerH");
            int n = a.CerceveSayisi; tampon = new float[n * 16];
            cer = new Texture2D(4, n, TextureFormat.RGBAFloat, false, true) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "cerceve" }; cop.Add(cer);
            Vector3[] p = new Vector3[a.nv], nr = new Vector3[a.nv]; Vector4[] uv = new Vector4[a.nv], id = new Vector4[a.nv], w = new Vector4[a.nv];
            for (int i = 0; i < a.nv; i++)
            {
                p[i] = new Vector3(a.vPos[i * 3], a.vPos[i * 3 + 1], a.vPos[i * 3 + 2]); nr[i] = new Vector3(a.vNor[i * 3], a.vNor[i * 3 + 1], a.vNor[i * 3 + 2]);
                uv[i] = new Vector4(a.vUv[i * 2], a.vUv[i * 2 + 1], a.vMeta[i * 3 + 2], a.vMeta[i * 3 + 1]);
                id[i] = new Vector4(a.vIdx[i * 4], a.vIdx[i * 4 + 1], a.vIdx[i * 4 + 2], a.vIdx[i * 4 + 3]); w[i] = new Vector4(a.vW[i * 4], a.vW[i * 4 + 1], a.vW[i * 4 + 2], a.vW[i * 4 + 3]);
            }
            Shader s = Resources.Load<Shader>("Golge/Arac"), sc = Resources.Load<Shader>("Golge/AracCam");
            Texture2D far = Resources.Load<Texture2D>("Arac/far"), lastik = Resources.Load<Texture2D>("Arac/lastik"), fren = Resources.Load<Texture2D>("Arac/fren");
            // Kirvana City'deki Bavara M Sport renkleri: metalik mavi boya, parlak karbon siyahi tavan
            object[][] t = {
                new object[] { new Color(.05f, .20f, .74f), .30f, .86f, null, 1f }, new object[] { new Color(.018f, .018f, .02f), .2f, .82f, null, 1f }, new object[] { new Color(.02f, .02f, .022f), 0f, .14f, null, 0f },
                new object[] { new Color(.60f, .60f, .62f), .55f, .62f, null, 0f }, new object[] { new Color(.8f, .82f, .85f), .95f, .95f, null, 0f }, new object[] { new Color(.66f, .66f, .68f), .6f, .66f, null, 0f },
                null, new object[] { Color.white, .1f, .9f, far, 0f }, new object[] { Color.white, 0f, .18f, lastik, 0f }, new object[] { Color.white, .3f, .4f, fren, 0f },
                new object[] { new Color(.17f, .16f, .155f), 0f, .3f, null, 0f }, new object[] { new Color(.22f, .22f, .23f), .4f, .42f, null, 0f }, new object[] { Color.white, .1f, .9f, far, 0f } };
            if (mod != null) { ModKur(a, mod, p, nr, uv, id, w, s, sc, n); return; }
            mat = new Material[13]; List<int> sira = new List<int>();
            orgu = new Mesh { name = "bavara", indexFormat = IndexFormat.UInt32 }; Doldur(orgu, p, nr, uv, id, w);
            for (int k = 0; k < 13; k++) if (k != 6 && a.tris[k].Length > 0) sira.Add(k);
            orgu.subMeshCount = sira.Count; Material[] ms = new Material[sira.Count];
            for (int k = 0; k < sira.Count; k++)
            {
                object[] q = t[sira[k]]; Material m = new Material(s) { name = "bavara_" + sira[k] }; m.SetColor("_Color", (Color)q[0]); m.SetFloat("_Metal", (float)q[1]); m.SetFloat("_Puruz", (float)q[2]); if (q[3] != null) m.SetTexture("_MainTex", (Texture)q[3]); m.SetFloat("_Boya", (float)q[4]);
                m.SetTexture(kCer, cer); m.SetFloat(kCerH, n); mat[sira[k]] = ms[k] = m; orgu.SetTriangles(sira[k] == 11 ? MotorsuzBolum(a) : a.tris[sira[k]], k, false);
            }
            orgu.bounds = new Bounds(Vector3.zero, Vector3.one * 60); orgu.UploadMeshData(true);
            camOrgu = new Mesh { name = "bavara_cam", indexFormat = IndexFormat.UInt32 }; Doldur(camOrgu, p, nr, uv, id, w); camOrgu.SetTriangles(a.tris[6], 0, false); camOrgu.bounds = orgu.bounds; camOrgu.UploadMeshData(true);
            cam = new Material(sc) { name = "bavara_cam" }; cam.SetTexture(kCer, cer); cam.SetFloat(kCerH, n);
            govde = gameObject.AddComponent<MeshRenderer>(); gameObject.AddComponent<MeshFilter>().sharedMesh = orgu; govde.sharedMaterials = ms;
            GameObject g = new GameObject("camlar"); g.transform.SetParent(transform, false); g.AddComponent<MeshFilter>().sharedMesh = camOrgu; camR = g.AddComponent<MeshRenderer>(); camR.sharedMaterial = cam; camR.shadowCastingMode = ShadowCastingMode.Off;
            farM.Add(mat[7]); stopM.Add(mat[12]); foreach (Material q in ms) cop.Add(q); cop.Add(cam); cop.Add(orgu); cop.Add(camOrgu); farSol = Far("far_sol"); farSag = Far("far_sag");
        }
        /// <summary>Kaput altindaki duz motor kapagini cikarir: yerine gercek motor (MotorGorsel) girer.</summary>
        static int[] MotorsuzBolum(Arac a)
        {
            List<int> l = new List<int>(); int[] t = a.tris[11];
            for (int i = 0; i < t.Length; i += 3) { float x = 0, z = 0; for (int k = 0; k < 3; k++) { x += a.vPos[t[i + k] * 3] / 3; z += a.vPos[t[i + k] * 3 + 2] / 3; } if (x > -.36f && x < .36f && z > .9f && z < 1.9f) continue; l.Add(t[i]); l.Add(t[i + 1]); l.Add(t[i + 2]); }
            return l.ToArray();
        }
        Light Far(string ad)
        {
            Light l = new GameObject(ad).AddComponent<Light>(); l.transform.SetParent(transform, false); l.type = LightType.Spot; l.range = 45; l.spotAngle = 70; l.intensity = 1.6f; l.color = new Color(1, .96f, .88f); l.shadows = LightShadows.None; l.enabled = false; return l;
        }
        static void Doldur(Mesh m, Vector3[] p, Vector3[] n, Vector4[] uv, Vector4[] id, Vector4[] w) { m.SetVertices(p); m.SetNormals(n); m.SetUVs(0, uv); m.SetUVs(1, id); m.SetUVs(2, w); }

        /// <summary>Fizik beklerken cagrilir: durumu kopyalar.</summary>
        public void Guncelle(Arac a, float fren, bool geri, bool farAcik)
        {
            V3 k = a.merkez; a.Cerceve(tampon, k); cer.SetPixelData(tampon, 0); cer.Apply(false, false);
            transform.position = U(k);
            for (int i = 0; i < 13; i++) durum[i] = a.durum[i]; for (int i = 1; i <= 6; i++) if (a.durum[i] == 1) durum[i] = 1 + Mathf.Clamp((float)a.camDok[i], 0, .985f);
            if (a.bolundu != yarik) { yarik = a.bolundu; foreach (Material q in mat) if (q != null) { if (yarik) { if (!q.IsKeywordEnabled("KESIK")) { q.EnableKeyword("KESIK"); q.SetFloat("_Kes", -1); } } else if (q.GetFloat("_Kes") < 0) q.DisableKeyword("KESIK"); } }
            // tek parca global: shader dizisi malzeme basina
            for (int i = 0; i < mat.Length; i++) if (mat[i] != null) mat[i].SetFloatArray(kDurum, durum);
            cam.SetFloatArray(kDurum, durum);
            foreach (Material q in farM) q.SetColor("_Isima", Color.white * (farAcik ? 5f : .15f));
            Color st = new Color(1, .25f, .2f) * (fren > .05f ? 3.2f : farAcik ? .9f : .12f) + (geri ? new Color(.25f, .25f, .25f) : Color.clear); foreach (Material q in stopM) q.SetColor("_Isima", st);
            bool iyi = Ayar.Grafik == 2 && farAcik;
            Vector3 f = U(a.ileri), r = U(a.sag), u = U(a.yukari);
            farSol.enabled = iyi && a.durum[7] < 2; farSag.enabled = iyi && a.durum[8] < 2;
            if (iyi) { V3 fy = a.esle.Yer(.65, .65, 2.3); Quaternion q = Quaternion.LookRotation((f - u * .09f).normalized, u); farSol.transform.SetPositionAndRotation(U(k) - r * (float)fy.x + u * (float)fy.y + f * (float)fy.z, q); farSag.transform.SetPositionAndRotation(U(k) + r * (float)fy.x + u * (float)fy.y + f * (float)fy.z, q); }
        }
        public void CamKoyu(bool ic) { cam.SetColor("_Color", ic ? new Color(.02f, .03f, .04f, .10f) : new Color(.02f, .025f, .03f, .70f)); }

        // ------------------------------------------------------------ mod arabasi
        /// <summary>Duvarda kalan izin rengi: govdenin en genis yuzeyli dis malzemesi.</summary>
        void BoyaBul(ModOku mod, Texture2D[] dk)
        {
            int en = -1; double s = 0; for (int k = 0; k < mod.malzeme.Count; k++) { ModMalzeme m = mod.malzeme[k]; if (m.tur != 0) continue; double t = 0; for (int i = 0; i < m.ucgen.Count; i += 3) t += V3.Cross(mod.Q(m.ucgen[i + 1]) - mod.Q(m.ucgen[i]), mod.Q(m.ucgen[i + 2]) - mod.Q(m.ucgen[i])).Len; if (t > s) { s = t; en = k; } }
            if (en < 0) return; ModMalzeme b = mod.malzeme[en]; Color c = new Color((float)b.renk[0], (float)b.renk[1], (float)b.renk[2]).gamma; Color o; if (b.resim >= 0 && ortR.TryGetValue(b.resim, out o)) c *= o; c.a = 1; boyaRengi = c;
        }
        readonly Dictionary<int, Color> ortR = new Dictionary<int, Color>();
        void ModKur(Arac a, ModOku mod, Vector3[] p, Vector3[] nr, Vector4[] uv, Vector4[] id, Vector4[] w, Shader s, Shader sc, int n)
        {
            Texture2D[] dk = new Texture2D[mod.resim.Count]; Vector2[] mr = new Vector2[mod.resim.Count]; bool[] mrVar = new bool[mod.resim.Count];
            foreach (ModMalzeme m in mod.malzeme) { if (m.resim >= 0 && dk[m.resim] == null && m.tur != 6) dk[m.resim] = Doku(mod.resim[m.resim], m.resim); if (m.mrResim >= 0 && !mrVar[m.mrResim]) { mr[m.mrResim] = Ortalama(mod.resim[m.mrResim]); mrVar[m.mrResim] = true; } }
            mat = new Material[mod.malzeme.Count]; List<Material> ms = new List<Material>(); List<int[]> tr = new List<int[]>(); List<int> camT = new List<int>();
            for (int k = 0; k < mod.malzeme.Count; k++)
            {
                if (a.tris[k].Length == 0) continue; ModMalzeme q = mod.malzeme[k]; if (q.tur == 11) continue;      // duran motor modeli: yerine calisan motor (MotorGorsel) girer
                if (q.tur == 6) { camT.AddRange(a.tris[k]); continue; }
                float metal = (float)q.metal, puruz = (float)q.puruz; if (q.mrResim >= 0 && mrVar[q.mrResim]) { puruz *= mr[q.mrResim].x; metal *= mr[q.mrResim].y; }
                // glTF renkleri dogrusaldir; Unity malzeme rengini sRGB bekler
                Color c = new Color(Mathf.Clamp01((float)q.renk[0]), Mathf.Clamp01((float)q.renk[1]), Mathf.Clamp01((float)q.renk[2]), 1).gamma; c.a = (float)q.renk[3];
                Material m = new Material(s) { name = "mod_" + k }; m.SetColor("_Color", c); m.SetFloat("_Metal", Mathf.Clamp(metal, 0, .92f)); m.SetFloat("_Puruz", Mathf.Clamp(1 - puruz, .05f, .93f)); m.SetFloat("_Boya", q.tur == 0 ? 1 : 0); m.SetFloat("_Cift", 1);
                if (q.resim >= 0 && dk[q.resim] != null) m.SetTexture("_MainTex", dk[q.resim]); if (q.kesik > 0) { m.EnableKeyword("KESIK"); m.SetFloat("_Kes", (float)q.kesik); }
                m.SetColor("_Isima", new Color(Mathf.Min(2, (float)q.isima[0]), Mathf.Min(2, (float)q.isima[1]), Mathf.Min(2, (float)q.isima[2])));
                m.SetTexture(kCer, cer); m.SetFloat(kCerH, n); mat[k] = m; cop.Add(m); ms.Add(m); tr.Add(a.tris[k]); if (q.tur == 7) farM.Add(m); else if (q.tur == 12) stopM.Add(m);
            }
            Bounds hep = new Bounds(Vector3.zero, Vector3.one * 60); orgu = new Mesh { name = "mod", indexFormat = IndexFormat.UInt32 }; Doldur(orgu, p, nr, uv, id, w); orgu.subMeshCount = tr.Count; for (int k = 0; k < tr.Count; k++) orgu.SetTriangles(tr[k], k, false); orgu.bounds = hep; orgu.UploadMeshData(true); cop.Add(orgu);
            govde = gameObject.AddComponent<MeshRenderer>(); gameObject.AddComponent<MeshFilter>().sharedMesh = orgu; govde.sharedMaterials = ms.ToArray();
            cam = new Material(sc) { name = "mod_cam" }; cam.SetTexture(kCer, cer); cam.SetFloat(kCerH, n); cop.Add(cam);
            if (camT.Count > 0)
            {
                camOrgu = new Mesh { name = "mod_cam", indexFormat = IndexFormat.UInt32 }; Doldur(camOrgu, p, nr, uv, id, w); camOrgu.SetTriangles(camT, 0, false); camOrgu.bounds = hep; camOrgu.UploadMeshData(true); cop.Add(camOrgu);
                GameObject g = new GameObject("camlar"); g.transform.SetParent(transform, false); g.AddComponent<MeshFilter>().sharedMesh = camOrgu; camR = g.AddComponent<MeshRenderer>(); camR.sharedMaterial = cam; camR.shadowCastingMode = ShadowCastingMode.Off;
                // on cam catlaklari camin ortasina denk gelsin (AracCam.shader ile ayni izdusum)
                float x0 = 1e9f, x1 = -1e9f, y0 = 1e9f, y1 = -1e9f; for (int i = 0; i < a.nv; i++) if (uv[i].z > .5f && uv[i].z < 1.5f) { float y = p[i].y * 1.25f - p[i].z * .35f + .2f; x0 = Mathf.Min(x0, p[i].x); x1 = Mathf.Max(x1, p[i].x); y0 = Mathf.Min(y0, y); y1 = Mathf.Max(y1, y); }
                if (x1 > x0) cam.SetVector("_Cat", new Vector4(Mathf.Lerp(x0, x1, .3f), Mathf.Lerp(y0, y1, .58f), Mathf.Lerp(x0, x1, .76f), Mathf.Lerp(y0, y1, .42f)));
            }
            farSol = Far("far_sol"); farSag = Far("far_sag"); BoyaBul(mod, dk);
        }

        /// <summary>PNG/JPG'yi en cok 1024 piksele kucultur ve sikistirir; telefonun bellegi dolmasin.</summary>
        Texture2D Doku(byte[] d, int no)
        {
            if (d == null) return null; Texture2D t = new Texture2D(2, 2, TextureFormat.RGBA32, false); if (!t.LoadImage(d, false)) { Destroy(t); return null; }
            int W = Mathf.Clamp(Mathf.ClosestPowerOfTwo(t.width), 4, 1024), H = Mathf.Clamp(Mathf.ClosestPowerOfTwo(t.height), 4, 1024); t.filterMode = FilterMode.Bilinear;
            RenderTexture r = RenderTexture.GetTemporary(W, H, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB), once = RenderTexture.active; Graphics.Blit(t, r); RenderTexture.active = r;
            Texture2D k = new Texture2D(W, H, TextureFormat.RGBA32, true) { name = "mod_doku", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear, anisoLevel = 2 }; k.ReadPixels(new Rect(0, 0, W, H), 0, 0, true); RenderTexture.active = once; RenderTexture.ReleaseTemporary(r); Destroy(t);
            { Color32[] kc = k.GetPixels32(Mathf.Min(3, k.mipmapCount - 1)); long kr = 0, kg = 0, kb = 0; foreach (Color32 x in kc) { kr += x.r; kg += x.g; kb += x.b; } float kn = Mathf.Max(1, kc.Length) * 255f; ortR[no] = new Color(kr / kn, kg / kn, kb / kn); } k.Compress(true); k.Apply(false, true); cop.Add(k); return k;
        }
        /// <summary>Metal/puruz dokusunun ortalamasi (x puruz, y metal): yuzey basina tek deger yeter.</summary>
        static Vector2 Ortalama(byte[] d)
        {
            Texture2D t = new Texture2D(2, 2, TextureFormat.RGBA32, true, true); Vector2 v = new Vector2(.6f, 0); if (d != null && t.LoadImage(d, false)) { Color c = t.GetPixels(t.mipmapCount - 1)[0]; v = new Vector2(c.g, c.b); } Destroy(t); return v;
        }
    }
}
