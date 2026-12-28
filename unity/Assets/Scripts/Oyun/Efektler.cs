using Ceyobeam.Cekirdek;
using UnityEngine;

namespace Ceyobeam
{
    /// <summary>Lastik dumani, toz, kivilcim, cam kirigi, motor buhari ve lastik izleri.</summary>
    public class Efektler : MonoBehaviour
    {
        ParticleSystem duman, kivilcim, camP, buhar, parca; Material md, mk;
        Mesh iz; Vector3[] iv; Color32[] ic; int[] it; const int IZ = 1400; int izS; class SonIz { public readonly Vector3[] a = new Vector3[4], b = new Vector3[4]; public readonly bool[] var = new bool[4]; } readonly System.Collections.Generic.Dictionary<Arac, SonIz> sonlar = new System.Collections.Generic.Dictionary<Arac, SonIz>(); bool izDegisti;

        ParticleSystem Sis(string ad, Material m, int max, float omur, float g, AnimationCurve boy, bool mesh = false)
        {
            GameObject o = new GameObject(ad); o.transform.SetParent(transform, false); ParticleSystem p = o.AddComponent<ParticleSystem>(); p.Stop(); ParticleSystem.MainModule a = p.main; a.loop = false; a.playOnAwake = false; a.maxParticles = max; a.startLifetime = omur; a.gravityModifier = g; a.simulationSpace = ParticleSystemSimulationSpace.World; a.startSpeed = 0;
            ParticleSystem.EmissionModule e = p.emission; e.enabled = false; ParticleSystem.ShapeModule s = p.shape; s.enabled = false;
            ParticleSystem.ColorOverLifetimeModule c = p.colorOverLifetime; c.enabled = true; Gradient gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(.8f, .3f), new GradientAlphaKey(0, 1) }); c.color = gr;
            if (boy != null) { ParticleSystem.SizeOverLifetimeModule z = p.sizeOverLifetime; z.enabled = true; z.size = new ParticleSystem.MinMaxCurve(1, boy); }
            ParticleSystemRenderer r = o.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; if (mesh) { r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = .02f; r.lengthScale = 1.2f; } return p;
        }
        public void Kur()
        {
            Shader s = Resources.Load<Shader>("Golge/Parcacik"); md = new Material(s) { mainTexture = Dokular.Yumusak(64, 1.6f) }; mk = new Material(s) { mainTexture = Dokular.Yumusak(16, 5) }; mk.SetFloat("_Ek", 1); Material mc = new Material(s) { mainTexture = Texture2D.whiteTexture };
            AnimationCurve buyu = AnimationCurve.Linear(0, .35f, 1, 1);
            duman = Sis("duman", md, 260, 1.5f, -.02f, buyu); buhar = Sis("buhar", md, 160, 2.2f, -.09f, buyu); kivilcim = Sis("kivilcim", mk, 300, .55f, 1, null, true); camP = Sis("cam", mc, 420, 2.4f, 1, null); parca = Sis("parca", mc, 200, 2.2f, 1, null);
            foreach (ParticleSystem p in new[] { camP, parca }) { ParticleSystem.CollisionModule c = p.collision; c.enabled = true; c.type = ParticleSystemCollisionType.Planes; Transform t = new GameObject("yer").transform; t.SetParent(transform, false); t.position = Vector3.up * .01f; c.AddPlane(t); c.bounce = .25f; c.dampen = .35f; ParticleSystem.RotationOverLifetimeModule r = p.rotationOverLifetime; r.enabled = true; r.z = new ParticleSystem.MinMaxCurve(-9, 9); }
            iz = new Mesh { name = "iz" }; iz.MarkDynamic(); iv = new Vector3[IZ * 4]; ic = new Color32[IZ * 4]; it = new int[IZ * 6]; for (int i = 0; i < IZ; i++) { int a = i * 6, b = i * 4; it[a] = b; it[a + 1] = b + 1; it[a + 2] = b + 2; it[a + 3] = b; it[a + 4] = b + 2; it[a + 5] = b + 3; }
            iz.vertices = iv; iz.colors32 = ic; iz.triangles = it; iz.bounds = new Bounds(Vector3.zero, Vector3.one * 4000);
            GameObject g = new GameObject("izler"); g.transform.SetParent(transform, false); g.AddComponent<MeshFilter>().sharedMesh = iz; Material mi = new Material(s) { mainTexture = Texture2D.whiteTexture, renderQueue = 2460 }; g.AddComponent<MeshRenderer>().sharedMaterial = mi; BoyaKur(mi);
        }
        // duvarda ve direkte kalan boya izleri
        Mesh boyaM; Vector3[] bv; Color32[] bc; int bi; bool boyaDeg; const int BIZ = 260;
        void BoyaKur(Material mi)
        {
            boyaM = new Mesh { name = "boyaIzi" }; boyaM.MarkDynamic(); bv = new Vector3[BIZ * 4]; bc = new Color32[BIZ * 4]; int[] t = new int[BIZ * 12]; for (int i = 0; i < BIZ; i++) { int a = i * 12, b = i * 4; int[] s = { 0, 1, 2, 0, 2, 3, 0, 2, 1, 0, 3, 2 }; for (int k = 0; k < 12; k++) t[a + k] = b + s[k]; }
            boyaM.vertices = bv; boyaM.colors32 = bc; boyaM.triangles = t; boyaM.bounds = new Bounds(Vector3.zero, Vector3.one * 4000); GameObject g = new GameObject("boyaIzleri"); g.transform.SetParent(transform, false); g.AddComponent<MeshFilter>().sharedMesh = boyaM; g.AddComponent<MeshRenderer>().sharedMaterial = mi;
        }
        public void BoyaIzi(Vector3 y, Vector3 n, Vector3 yon, float boy, Color renk)
        {
            Vector3 e = Vector3.Cross(n, yon).normalized * Random.Range(.02f, .06f), u = yon * (boy * .5f + .03f); y += n * .015f + e * Random.Range(-2.5f, 2.5f); int b = bi * 4; bv[b] = y - u - e; bv[b + 1] = y + u - e * Random.Range(.3f, 1f); bv[b + 2] = y + u + e * Random.Range(.3f, 1f); bv[b + 3] = y - u + e; Color c = Color.Lerp(renk, Color.gray, Random.Range(0f, .3f)); c.a = Random.Range(.55f, .9f); for (int k = 0; k < 4; k++) bc[b + k] = c; bi = (bi + 1) % BIZ; boyaDeg = true;
        }
        static void At(ParticleSystem p, Vector3 y, Vector3 v, float boy, Color32 c, float omur) { ParticleSystem.EmitParams e = new ParticleSystem.EmitParams { position = y, velocity = v, startSize = boy, startColor = c, startLifetime = omur, rotation = Random.value * 360 }; p.Emit(e, 1); }

        public void Guncelle(Arac a, float dt, Color boyaRengi)
        {
            SonIz so; if (!sonlar.TryGetValue(a, out so)) { if (sonlar.Count > 12) sonlar.Clear(); sonlar[a] = so = new SonIz(); } Vector3[] sonA = so.a, sonB = so.b; bool[] vardi = so.var;
            Vector3 v = AracGorsel.U(a.hiz), r = AracGorsel.U(a.sag);
            for (int w = 0; w < 4; w++)
            {
                float k = (float)a.kayma[w]; Vector3 t = AracGorsel.U(a.temasYer[w]); int yz = a.tekerYuzey[w]; bool yerde = a.temas[w];
                if (yerde && yz != 1 && yz != 2 && k > 2.6f && Random.value < dt * 34) At(duman, t + Vector3.up * .15f, v * .12f + Random.insideUnitSphere * .8f + Vector3.up * .5f, Random.Range(1.2f, 2.4f), new Color(.82f, .82f, .84f, Mathf.Clamp01(k * .045f)), 1.6f);
                if (yerde && (yz == 1 || yz == 2) && v.magnitude > 5 && Random.value < dt * (8 + k * 5)) At(duman, t + Vector3.up * .1f, v * .1f + Random.insideUnitSphere + Vector3.up * .6f, Random.Range(1f, 2.6f), yz == 2 ? new Color(.52f, .38f, .24f, .30f) : new Color(.40f, .36f, .22f, .16f), 1.4f);
                bool ciz = yerde && k > 1.6f && yz != 1; Vector3 A = t - r * .12f + Vector3.up * .022f, B = t + r * .12f + Vector3.up * .022f;
                if (ciz && vardi[w] && (A - sonA[w]).sqrMagnitude < 9) { if ((A - sonA[w]).sqrMagnitude > .05f) { int b = izS * 4; iv[b] = sonA[w]; iv[b + 1] = A; iv[b + 2] = B; iv[b + 3] = sonB[w]; Color32 c = new Color(.02f, .02f, .02f, Mathf.Clamp(k * .09f, .15f, .62f)); ic[b] = ic[b + 1] = ic[b + 2] = ic[b + 3] = c; izS = (izS + 1) % IZ; izDegisti = true; sonA[w] = A; sonB[w] = B; } }
                else { sonA[w] = A; sonB[w] = B; }
                vardi[w] = ciz;
            }
            while (a.boyaIzleri.Count > 0) { Arac.BoyaIz z = a.boyaIzleri.Dequeue(); BoyaIzi(AracGorsel.U(z.yer), AracGorsel.U(z.n), AracGorsel.U(z.yon), (float)z.boy, boyaRengi); }
            if (boyaDeg) { boyaM.vertices = bv; boyaM.colors32 = bc; boyaDeg = false; }
            if (izDegisti && Time.frameCount % 2 == 0) { iz.vertices = iv; iz.colors32 = ic; izDegisti = false; }
            if (a.surtunme > 6000) { Vector3 y = AracGorsel.U(a.surtunmeYer); int n = Mathf.Min(6, (int)(a.surtunme / 22000) + 1); for (int i = 0; i < n; i++) At(kivilcim, y, v * .45f + Random.insideUnitSphere * 3.2f + Vector3.up * 1.6f, Random.Range(.03f, .07f), new Color(1, .72f, .28f, 1), Random.Range(.2f, .6f)); }
            MotorEfekt(a, dt, v);
            // motor: radyator buhari -> koyu duman
            if (a.radyator < .97 && a.radyator > 0 || a.motorOldu || a.isi > 112)
            {
                Vector3 m = AracGorsel.U(a.merkez) + AracGorsel.U(a.ileri) * (float)a.esle.Yer(0, .85, 1.45).z + AracGorsel.U(a.yukari) * (float)a.esle.Yer(0, .85, 1.45).y; if (a.MotorArkada && (a.motorOldu || a.radyator > .97)) m = AracGorsel.U(a.SilindirYer(a.sil / 2)) + AracGorsel.U(a.yukari) * .15f; float g = a.motorOldu ? .22f : .82f, al = a.motorOldu ? .42f : (float)M.Clamp(.10 + (1 - a.radyator) * .35, 0, .45);
                if (Random.value < dt * (a.motorOldu ? 15 : 11)) At(buhar, m + Random.insideUnitSphere * .28f, v * .15f + Vector3.up * 1.2f + Random.insideUnitSphere * .35f, Random.Range(1.1f, 2.1f), new Color(g, g, g, al), 2.4f);
            }
        }
        /// <summary>Filmde parca yerine otururken sacilan kivilcim.</summary>
        public void FilmKivilcim(Vector3 y, Vector3 v, int n) { for (int i = 0; i < n; i++) At(kivilcim, y + Random.insideUnitSphere * .12f, v * Random.Range(.72f, .96f) + Random.insideUnitSphere * 4.5f + Vector3.up * 1.5f, Random.Range(.012f, .035f), new Color(1, Random.Range(.55f, .85f), .35f, 1), Random.Range(.2f, .55f)); }
        /// <summary>Patlayan silindir: alev, duman ve metal parcalari.</summary>
        public void Patlama(Vector3 y, Vector3 v, Vector3 u)
        {
            for (int i = 0; i < 26; i++) At(kivilcim, y + Random.insideUnitSphere * .15f, v * .6f + u * Random.Range(4f, 13f) + Random.insideUnitSphere * 4, Random.Range(.05f, .16f), new Color(1, Random.Range(.35f, .75f), .15f, 1), Random.Range(.3f, .9f));
            for (int i = 0; i < 9; i++) { At(parca, y, v * .6f + u * Random.Range(4f, 10f) + Random.insideUnitSphere * 4, Random.Range(.03f, .09f), new Color32(60, 60, 64, 255), 2.4f); At(buhar, y + Random.insideUnitSphere * .2f, v * .3f + u * Random.Range(1f, 3f), Random.Range(1f, 2.4f), new Color(.1f, .1f, .1f, .5f), 2.2f); }
        }
        void MotorEfekt(Arac a, float dt, Vector3 v)
        {
            int bz = a.BozukSilindir; Vector3 u = AracGorsel.U(a.yukari), f = AracGorsel.U(a.ileri), m = AracGorsel.U(a.merkez) + f * (float)a.esle.Yer(0, .75, 1.3).z + u * (float)a.esle.Yer(0, .75, 1.3).y;
            int pat = 0; for (int i = 0; i < a.sil; i++) if (a.silHal[i] == SilHal.Patlak) pat++;
            if ((pat >= 2 || a.isi > 180) && Random.value < dt * 40) At(kivilcim, m + Random.insideUnitSphere * .22f, v * .5f + u * Random.Range(1.5f, 3.5f), Random.Range(.12f, .34f), new Color(1, Random.Range(.3f, .6f), .08f, .9f), Random.Range(.25f, .55f));      // alev
            // bozuk silindir yag yakar: egzozdan mavi-gri duman
            if (bz > 0 && !a.motorOldu && Random.value < dt * (5 + 4 * bz)) At(buhar, AracGorsel.U(a.merkez) + f * (float)a.esle.Yer(0, .3, -2.4).z + u * (float)a.esle.Yer(0, .3, -2.4).y + AracGorsel.U(a.sag) * Random.Range(-.45f, .45f), v * .3f - f * 1.5f, Random.Range(.6f, 1.3f), new Color(.42f, .45f, .52f, .34f), 1.6f);
        }
        public void Cam(Vector3 y, Vector3 v, int n, float yay) { for (int i = 0; i < n; i++) At(camP, y + Vector3.Scale(Random.insideUnitSphere, new Vector3(yay, .28f, .4f)), v * Random.Range(.5f, 1.05f) + Random.insideUnitSphere * 2.6f, Random.Range(.012f, .04f), new Color(.72f, .86f, .88f, .8f), Random.Range(1.4f, 2.6f)); }
        public void Carp(Vector3 y, Vector3 v, float g)
        {
            int n = (int)Mathf.Clamp(g / 9000, 2, 16); for (int i = 0; i < n; i++) { At(kivilcim, y, v * .3f + Random.insideUnitSphere * 5 + Vector3.up, Random.Range(.03f, .08f), new Color(1, .75f, .35f, 1), Random.Range(.2f, .5f)); if (i % 2 == 0) At(parca, y, v * .4f + Random.insideUnitSphere * 4 + Vector3.up * 1.5f, Random.Range(.03f, .09f), Random.value < .5f ? new Color32(18, 18, 20, 255) : new Color32(20, 60, 160, 255), 2.2f); }
            if (g > 40000) for (int i = 0; i < 5; i++) At(duman, y + Random.insideUnitSphere * .5f, v * .1f + Random.insideUnitSphere * 1.5f, Random.Range(1f, 2.4f), new Color(.6f, .58f, .55f, .28f), 1.3f);
        }
        public void Temizle() { MotorGorsel.UcanlariSil(); sonlar.Clear(); foreach (ParticleSystem p in new[] { duman, buhar, kivilcim, camP, parca }) p.Clear(); System.Array.Clear(iv, 0, iv.Length); iz.vertices = iv; System.Array.Clear(bv, 0, bv.Length); boyaM.vertices = bv; }
    }
}
