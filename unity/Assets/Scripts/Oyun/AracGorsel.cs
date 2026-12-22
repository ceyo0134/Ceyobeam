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
        int kDurum, kCer, kCerH;
        public static Vector3 U(V3 v) { return new Vector3((float)v.x, (float)v.y, (float)v.z); }

        public void Kur(Arac a)
        {
            kDurum = Shader.PropertyToID("_Durum"); kCer = Shader.PropertyToID("_Cer"); kCerH = Shader.PropertyToID("_CerH");
            int n = a.CerceveSayisi; tampon = new float[n * 16];
            cer = new Texture2D(4, n, TextureFormat.RGBAFloat, false, true) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "cerceve" };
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
            mat = new Material[13]; List<int> sira = new List<int>();
            orgu = new Mesh { name = "bavara", indexFormat = IndexFormat.UInt32 }; Doldur(orgu, p, nr, uv, id, w);
            for (int k = 0; k < 13; k++) if (k != 6 && a.tris[k].Length > 0) sira.Add(k);
            orgu.subMeshCount = sira.Count; Material[] ms = new Material[sira.Count];
            for (int k = 0; k < sira.Count; k++)
            {
                object[] q = t[sira[k]]; Material m = new Material(s) { name = "bavara_" + sira[k] }; m.SetColor("_Color", (Color)q[0]); m.SetFloat("_Metal", (float)q[1]); m.SetFloat("_Puruz", (float)q[2]); if (q[3] != null) m.SetTexture("_MainTex", (Texture)q[3]); m.SetFloat("_Boya", (float)q[4]);
                m.SetTexture(kCer, cer); m.SetFloat(kCerH, n); mat[sira[k]] = ms[k] = m; orgu.SetTriangles(a.tris[sira[k]], k, false);
            }
            orgu.bounds = new Bounds(Vector3.zero, Vector3.one * 60); orgu.UploadMeshData(true);
            camOrgu = new Mesh { name = "bavara_cam", indexFormat = IndexFormat.UInt32 }; Doldur(camOrgu, p, nr, uv, id, w); camOrgu.SetTriangles(a.tris[6], 0, false); camOrgu.bounds = orgu.bounds; camOrgu.UploadMeshData(true);
            cam = new Material(sc) { name = "bavara_cam" }; cam.SetTexture(kCer, cer); cam.SetFloat(kCerH, n);
            govde = gameObject.AddComponent<MeshRenderer>(); gameObject.AddComponent<MeshFilter>().sharedMesh = orgu; govde.sharedMaterials = ms;
            GameObject g = new GameObject("camlar"); g.transform.SetParent(transform, false); g.AddComponent<MeshFilter>().sharedMesh = camOrgu; camR = g.AddComponent<MeshRenderer>(); camR.sharedMaterial = cam; camR.shadowCastingMode = ShadowCastingMode.Off;
            farSol = Far("far_sol"); farSag = Far("far_sag");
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
            for (int i = 0; i < 13; i++) durum[i] = a.durum[i];
            // tek parca global: shader dizisi malzeme basina
            for (int i = 0; i < 13; i++) if (mat[i] != null) mat[i].SetFloatArray(kDurum, durum);
            cam.SetFloatArray(kDurum, durum);
            mat[7].SetColor("_Isima", Color.white * (farAcik ? 5f : .15f));
            mat[12].SetColor("_Isima", new Color(1, .25f, .2f) * (fren > .05f ? 3.2f : farAcik ? .9f : .12f) + (geri ? new Color(.25f, .25f, .25f) : Color.clear));
            bool iyi = Ayar.Grafik == 2 && farAcik;
            Vector3 f = U(a.ileri), r = U(a.sag), u = U(a.yukari);
            farSol.enabled = iyi && a.durum[7] < 2; farSag.enabled = iyi && a.durum[8] < 2;
            if (iyi) { Quaternion q = Quaternion.LookRotation((f - u * .09f).normalized, u); farSol.transform.SetPositionAndRotation(U(k) - r * .65f + u * .65f + f * 2.3f, q); farSag.transform.SetPositionAndRotation(U(k) + r * .65f + u * .65f + f * 2.3f, q); }
        }
        public void CamKoyu(bool ic) { cam.SetColor("_Color", ic ? new Color(.02f, .03f, .04f, .10f) : new Color(.02f, .025f, .03f, .70f)); }
        public void Boya(Color c) { mat[0].SetColor("_Color", c); }
    }
}
