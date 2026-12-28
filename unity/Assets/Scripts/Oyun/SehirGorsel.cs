using System.Collections.Generic;
using Ceyobeam.Cekirdek;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ceyobeam
{
    /// <summary>Sehir verisini parca parca Mesh'e cevirir, uzak parcalari gizler, devrilen esyalari savurur.</summary>
    public class SehirGorsel : MonoBehaviour
    {
        class Parca { public Bounds b; public MeshRenderer r; public bool kucuk; }
        readonly List<Parca> parcalar = new List<Parca>(); GameObject[] esya; Sehir s; Material[] m; Mesh[] eMesh; Material eMat; int sira;
        readonly List<GameObject> dusen = new List<GameObject>();

        public void Kur(Sehir sehir)
        {
            s = sehir; Shader sh = Resources.Load<Shader>("Golge/Sehir"); m = new Material[(int)Yuz.SAYI];
            for (int i = 0; i < m.Length; i++)
            {
                m[i] = new Material(sh) { name = ((Yuz)i).ToString() }; m[i].mainTexture = Dokular.Yap((Yuz)i); bool cephe = i >= (int)Yuz.CepheA;
                m[i].SetFloat("_Cam", cephe ? 1 : 0); m[i].SetFloat("_Puruz", i == 0 ? .28f : i == (int)Yuz.Cim ? .05f : .16f); m[i].SetFloat("_Yans", i == (int)Yuz.Asfalt ? 1 : i == (int)Yuz.Renk ? .45f : i == (int)Yuz.Kaldirim ? .3f : 0); if (cephe) m[i].mainTextureScale = new Vector2(.25f, .25f);
            }
            foreach (KeyValuePair<long, Orgu> q in s.orguler)
            {
                Mesh me = Cevir(q.Value); GameObject g = new GameObject("parca_" + q.Key); g.transform.SetParent(transform, false); g.isStatic = true;
                g.AddComponent<MeshFilter>().sharedMesh = me; MeshRenderer r = g.AddComponent<MeshRenderer>(); int y = (int)(q.Key % 100); r.sharedMaterial = m[y];
                r.shadowCastingMode = y <= (int)Yuz.Cim ? ShadowCastingMode.Off : ShadowCastingMode.On; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = y == 0 || y >= (int)Yuz.CepheA ? ReflectionProbeUsage.Simple : ReflectionProbeUsage.Off;
                parcalar.Add(new Parca { b = me.bounds, r = r, kucuk = y == (int)Yuz.Renk });
            }
            // esyalar
            eMat = new Material(sh) { name = "esya", enableInstancing = true }; eMat.mainTexture = Texture2D.whiteTexture; eMat.SetFloat("_Puruz", .35f);
            eMesh = new Mesh[(int)Esya.SAYI]; for (int i = 0; i < eMesh.Length; i++) eMesh[i] = Cevir(Esyalar.Yap((Esya)i));
            esya = new GameObject[s.esyalar.Count];
            for (int i = 0; i < esya.Length; i++) { Sehir.EsyaYer e = s.esyalar[i]; GameObject g = new GameObject(e.tur.ToString()); g.transform.SetParent(transform, false); g.AddComponent<MeshFilter>().sharedMesh = eMesh[(int)e.tur]; g.AddComponent<MeshRenderer>().sharedMaterial = eMat; esya[i] = g; Yerlestir(i); }
            // Unity fizigi yalnizca savrulan esyalar icin: duz zemin
            BoxCollider z = new GameObject("zemin").AddComponent<BoxCollider>(); z.transform.SetParent(transform, false); z.size = new Vector3(4000, 2, 4000); z.center = new Vector3(0, -1, 0);
        }
        void Yerlestir(int i) { Sehir.EsyaYer e = s.esyalar[i]; esya[i].transform.SetPositionAndRotation(AracGorsel.U(e.yer), Quaternion.Euler(0, (float)e.yaw * Mathf.Rad2Deg, 0)); esya[i].SetActive(true); }

        public static Mesh Cevir(Orgu o)
        {
            int n = o.p.Count / 3; Vector3[] p = new Vector3[n], nr = new Vector3[n]; Vector2[] uv = new Vector2[n]; Color[] c = new Color[n];
            for (int i = 0; i < n; i++) { p[i] = new Vector3(o.p[i * 3], o.p[i * 3 + 1], o.p[i * 3 + 2]); nr[i] = new Vector3(o.n[i * 3], o.n[i * 3 + 1], o.n[i * 3 + 2]); uv[i] = new Vector2(o.uv[i * 2], o.uv[i * 2 + 1]); c[i] = new Color(o.c[i * 3], o.c[i * 3 + 1], o.c[i * 3 + 2], 1); }
            Mesh m = new Mesh { indexFormat = n > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 }; m.SetVertices(p); m.SetNormals(nr); m.SetUVs(0, uv); m.SetColors(c); m.SetTriangles(o.t, 0, true); m.UploadMeshData(true); return m;
        }

        public void Devir(int cisim, Vector3 v, Vector3 yer)
        {
            Cisim c = s.cisimler.hepsi[cisim]; if (c.gorsel < 0) return; GameObject g = esya[c.gorsel]; if (g == null || g.GetComponent<Rigidbody>() != null) return;
            Sehir.EsyaYer e = s.esyalar[c.gorsel]; Bounds b = eMesh[(int)e.tur].bounds; BoxCollider k = g.AddComponent<BoxCollider>(); k.center = b.center; k.size = Vector3.Max(b.size * .9f, Vector3.one * .12f);
            Rigidbody r = g.AddComponent<Rigidbody>(); r.mass = e.tur == Esya.Lamba || e.tur == Esya.Trafik ? 90 : 12; r.interpolation = RigidbodyInterpolation.Interpolate;
            bool uzun = b.size.y > 2.2f; float kat = uzun ? .35f : 1.1f; r.linearVelocity = Vector3.ClampMagnitude(v, 40) * kat + Vector3.up * (uzun ? .8f : 1 + v.magnitude * .16f);
            r.angularVelocity = Vector3.Cross(Vector3.up, v).normalized * Mathf.Min(v.magnitude * (uzun ? .05f : .5f), 9); dusen.Add(g);
        }

        /// <summary>Devrilen her seyi yerine koyar.</summary>
        public void Onar()
        {
            foreach (GameObject g in dusen) { DestroyImmediate(g.GetComponent<Rigidbody>()); DestroyImmediate(g.GetComponent<BoxCollider>()); }
            dusen.Clear(); foreach (Cisim c in s.cisimler.hepsi) c.yikildi = false; for (int i = 0; i < esya.Length; i++) Yerlestir(i);
        }

        public void Gizle(Vector3 k)
        {
            float u = Ayar.Uzak, uk = u * .6f; int n = Mathf.Max(1, parcalar.Count / 8);
            for (int q = 0; q < n; q++) { Parca p = parcalar[sira = (sira + 1) % parcalar.Count]; float d = Mathf.Sqrt(p.b.SqrDistance(k)); bool ac = d < (p.kucuk ? uk : u); if (p.r.enabled != ac) p.r.enabled = ac; }
            int ne = Mathf.Max(1, esya.Length / 12); float ue = Ayar.Grafik == 0 ? 130 : Ayar.Grafik == 1 ? 220 : 380;
            for (int q = 0; q < ne; q++) { eSira = (eSira + 1) % esya.Length; GameObject g = esya[eSira]; bool ac = (g.transform.position - k).sqrMagnitude < ue * ue; if (g.activeSelf != ac) g.SetActive(ac); }
        }
        int eSira;
        public void HepsiniGizle(Vector3 k) { for (int i = 0; i < 14; i++) Gizle(k); }
    }

    public static class Esyalar
    {
        static readonly V3 GRI = new V3(.32, .34, .36), KOYU = new V3(.12, .12, .13), KIR = new V3(.78, .10, .07), SAR = new V3(.95, .68, .08), BEY = new V3(.9, .9, .88), TUR = new V3(.98, .38, .06), YES = new V3(.10, .32, .18), AH = new V3(.42, .27, .15);
        static void K(Orgu o, double x, double y, double z, double hx, double hy, double hz, V3 c)
        {
            V3 a = new V3(x, y, z), X = new V3(hx, 0, 0), Y = new V3(0, hy, 0), Z = new V3(0, 0, hz);
            F(o, a, X, Y, Z, c); F(o, a, -X, Y, -Z, c); F(o, a, Z, Y, -X, c); F(o, a, -Z, Y, X, c); o.Dort(a - X + Y - Z, a - X + Y + Z, a + X + Y + Z, a + X + Y - Z, 1, 1, c); o.Dort(a - X - Y + Z, a - X - Y - Z, a + X - Y - Z, a + X - Y + Z, 1, 1, c);
        }
        static void F(Orgu o, V3 c, V3 X, V3 Y, V3 Z, V3 col) { o.Dort(c + X - Y + Z, c + X + Y + Z, c - X + Y + Z, c - X - Y + Z, 1, 1, col); }
        public static Orgu Yap(Esya e)
        {
            Orgu o = new Orgu(); V3 s = new V3();
            switch (e)
            {
                case Esya.Lamba: Sehir.Silindir(o, s, .16, .13, .5, 8, KOYU); Sehir.Silindir(o, s, .09, .06, 7.3, 7, GRI); K(o, 0, 7.3, .9, .05, .05, .95, GRI); K(o, 0, 7.24, 1.75, .14, .06, .36, BEY); break;
                case Esya.Trafik: Sehir.Silindir(o, s, .09, .08, 5.1, 7, GRI); K(o, 0, 4.4, .16, .19, .52, .13, KOYU); K(o, 0, 4.75, .30, .11, .11, .02, KIR); K(o, 0, 4.4, .30, .11, .11, .02, new V3(.4, .28, .05)); K(o, 0, 4.05, .30, .11, .11, .02, new V3(.05, .3, .1)); break;
                case Esya.Tabela: Sehir.Silindir(o, s, .035, .035, 2.5, 6, GRI); K(o, 0, 2.2, .04, .33, .33, .015, new V3(.08, .22, .55)); K(o, 0, 2.2, .06, .20, .06, .01, BEY); break;
                case Esya.Cop: Sehir.Silindir(o, s, .25, .30, .9, 10, YES); Sehir.Silindir(o, new V3(0, .9, 0), .32, .22, .1, 10, KOYU); break;
                case Esya.Musluk: Sehir.Silindir(o, s, .15, .12, .55, 9, KIR); Sehir.Silindir(o, new V3(0, .55, 0), .15, .05, .2, 9, KIR); K(o, 0, .42, 0, .22, .06, .06, SAR); break;
                case Esya.Koni: K(o, 0, .025, 0, .2, .025, .2, KOYU); Sehir.Silindir(o, new V3(0, .05, 0), .15, .10, .24, 10, TUR, false); Sehir.Silindir(o, new V3(0, .29, 0), .10, .07, .15, 10, BEY, false); Sehir.Silindir(o, new V3(0, .44, 0), .07, .025, .26, 10, TUR); break;
                case Esya.Varil: Sehir.Silindir(o, s, .29, .29, .3, 12, KIR, false); Sehir.Silindir(o, new V3(0, .3, 0), .31, .31, .04, 12, BEY); Sehir.Silindir(o, new V3(0, .34, 0), .29, .29, .26, 12, BEY, false); Sehir.Silindir(o, new V3(0, .6, 0), .29, .29, .3, 12, KIR); break;
                default: K(o, 0, .45, 0, .85, .035, .22, AH); K(o, 0, .78, -.22, .85, .16, .03, AH); K(o, -.7, .22, 0, .04, .22, .2, KOYU); K(o, .7, .22, 0, .04, .22, .2, KOYU); break;
            }
            return o;
        }
    }

    /// <summary>Tum sehir dokulari koddan uretilir. Alfa kanali = pencere maskesi.</summary>
    public static class Dokular
    {
        static float G(float x, float y, float s) { return Mathf.PerlinNoise(x * s + 13.7f, y * s + 5.1f); }
        static float Rn(int x, int y) { uint h = (uint)(x * 374761393 + y * 668265263); h = (h ^ (h >> 13)) * 1274126177; return ((h ^ (h >> 16)) & 1023) / 1023f; }
        // kenarlari birlesen gurultu
        static float T(int x, int y, int n, int hucre)
        {
            float fx = (float)x / hucre, fy = (float)y / hucre; int i = (int)fx, j = (int)fy, m = n / hucre; fx -= i; fy -= j; fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
            return Mathf.Lerp(Mathf.Lerp(Rn(i % m, j % m), Rn((i + 1) % m, j % m), fx), Mathf.Lerp(Rn(i % m, (j + 1) % m), Rn((i + 1) % m, (j + 1) % m), fx), fy);
        }
        public static Texture2D Yap(Yuz y)
        {
            if (y == Yuz.Renk) return Texture2D.whiteTexture;
            const int N = 256; Color[] c = new Color[N * N];
            for (int j = 0; j < N; j++) for (int i = 0; i < N; i++)
                {
                    float a = 0, g = Rn(i, j), t = T(i, j, N, 32), t2 = T(i, j, N, 8); Color k;
                    switch (y)
                    {
                        case Yuz.Asfalt: { float v = .235f + (g - .5f) * .07f + (t - .5f) * .05f + (t2 - .5f) * .03f; float ck = Mathf.Abs(T(i, j, N, 64) - .5f); if (ck < .006f) v *= .72f; k = new Color(v, v, v * 1.03f); break; }
                        case Yuz.Kaldirim: { float v = .56f + (g - .5f) * .05f + (t - .5f) * .09f; int q = 64; if (i % q < 2 || (j + (i / q % 2) * 32) % q < 2) v *= .74f; v *= .96f + .08f * Rn(i / q, (j + (i / q % 2) * 32) / q); k = new Color(v, v * .985f, v * .95f); break; }
                        case Yuz.Cim: { float v = .75f + (g - .5f) * .34f + (t - .5f) * .35f + (t2 - .5f) * .2f; k = new Color(.205f * v, .33f * v, .115f * v); break; }
                        case Yuz.Beton: { float v = .62f + (g - .5f) * .035f + (t - .5f) * .12f + (t2 - .5f) * .05f; if (j % 128 < 2 || i % 128 < 2) v *= .8f; k = new Color(v, v * .99f, v * .96f); break; }
                        case Yuz.Vitrin: { int bx = i % 128, by = j % 256; bool cm = bx > 8 && bx < 120 && by > 18 && by < 186; bool cr = bx < 13 || bx > 115 || Mathf.Abs(bx - 64) < 2 || by < 23 || by > 181; float v = .55f + (g - .5f) * .04f; k = new Color(v, v, v); if (by > 196 && by < 240) { float h = Rn(i / 128, 7); k = Color.HSVToRGB(h, .55f, .55f); } if (cm) { if (cr) k = new Color(.12f, .12f, .13f); else { a = 1; float w = .13f + .10f * T(i, j, N, 32) + (by < 80 ? .06f : 0); k = new Color(w * 1.1f, w, w * .85f); } } break; }
                        default:
                            {
                                int p = (int)y - (int)Yuz.CepheA, bx = i % 64, by = j % 64, hx = i / 64, hy = j / 64; float v = .80f + (g - .5f) * .05f + (t - .5f) * .08f; k = new Color(v, v, v); bool w = false, cr = false;
                                if (p == 0) { w = bx > 14 && bx < 50 && by > 16 && by < 50; cr = w && (bx < 17 || bx > 47 || by < 19 || by > 47 || Mathf.Abs(bx - 32) < 1); if (by > 11 && by <= 16 && bx > 11 && bx < 53) k *= .82f; }
                                else if (p == 1) { if (j % 8 < 1 || (i + (j / 8 % 2) * 8) % 16 < 1) k *= .80f; w = bx > 18 && bx < 46 && by > 12 && by < 52; cr = w && (bx < 21 || bx > 43 || by < 15 || by > 49 || Mathf.Abs(by - 34) < 1); }
                                else if (p == 2) { w = by > 5 && bx > 1; cr = !w; if (cr) k = new Color(.30f, .32f, .35f); }
                                else if (p == 3) { w = by > 18 && by < 48; cr = w && (bx < 2 || by < 20 || by > 46); if (by >= 48) k *= .92f; }
                                else { k *= bx % 8 < 2 ? .80f : 1; w = by > 40 && by < 54 && hy == 3; cr = w && bx % 32 < 3; }
                                if (w) { if (cr) k = new Color(.20f, .20f, .21f); else { a = 1; float r = Rn(hx + p * 7, hy + 3); float z = .10f + .12f * r + .06f * (by / 64f); k = r > .82f ? new Color(z * 1.9f, z * 1.75f, z * 1.4f) : new Color(z * .85f, z, z * 1.18f); } }
                                break;
                            }
                    }
                    k.a = a; c[j * N + i] = k;
                }
            Texture2D x = new Texture2D(N, N, TextureFormat.RGBA32, true, false) { name = y.ToString(), wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4 }; x.SetPixels(c); x.Apply(true, true); return x;
        }
        public static Texture2D Yumusak(int n, float sert)
        {
            Texture2D x = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; Color[] c = new Color[n * n];
            for (int j = 0; j < n; j++) for (int i = 0; i < n; i++) { float d = new Vector2(i + .5f - n / 2f, j + .5f - n / 2f).magnitude / (n / 2f); c[j * n + i] = new Color(1, 1, 1, Mathf.Clamp01((1 - d) * sert) * Mathf.Lerp(.75f, 1, G(i, j, .16f))); }
            x.SetPixels(c); x.Apply(false, true); return x;
        }
    }
}
