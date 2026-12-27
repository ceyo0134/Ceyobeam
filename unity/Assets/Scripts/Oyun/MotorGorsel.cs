using System.Collections.Generic;
using System.IO;
using System.Text;
using Ceyobeam.Cekirdek;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ceyobeam
{
    /// <summary>
    /// Kaputun altindaki gercek motor: piston, biyel, krank, supap, zincir, sanziman, saft, diferansiyel ve akslar.
    /// Butun hareket fizikteki krank acisindan gelir. Rontgende govdenin ustune cizilir.
    /// </summary>
    public class MotorGorsel : MonoBehaviour
    {
        public const int KATMAN = 30; const float OL = .1f;      // model birimi 100 mm
        const float KX = .52333611f, KAMY = 3.54443486f, YUV = 2.42f, EG = .28f, KG = 1.2f;
        // hazir motorun olculeri; modun kendi motoru varsa Kur icinde onunkiler gelir (birim 100 mm x boy)
        float R = .45f, L = 1.48f, KAL = .095f, ZZ = 3.42f, ZA = -3.27f, PIT = .0805329818f; int NB = 130, say = 6; float[] ATES; readonly float[] pz = { 2.5f, 1.5f, .5f, -.5f, -1.5f, -2.5f }; readonly Vector3[] sYer = new Vector3[24], sYon = new Vector3[24]; bool ozel, saftOzel, difBlok, radAyri; int supapSay = 24; Vector3 difKay, cikis = new Vector3(0, 0, -8.7f);
        float[,] CARK = { { 0, 0, .23071f, -.21102819f, 0 }, { -KX, KAMY, .46142f, -2.93056446f, 4.20285035f }, { KX, KAMY, .46142f, 1.57079633f, 6.07169203f } };

        class Govde { public Mesh m; public int[] mal; public int ana; }
        static Dictionary<string, Govde> hazir; static Color[] hRenk; static Vector2[] hYuzey; Dictionary<string, Govde> govdeler; Color[] renk; Vector2[] yuzey; static Vector3[] zv, zn, dv, dn, mv, mn; static int[] zt, dt, mt; static int zm, dm, mm;
        Material[] mat, saydam; Material sicakM; readonly List<Object> cop = new List<Object>();
        Transform blok, krank, milE, milX, fan, rad, sanz, saft1, saft2, dif;  readonly Transform[] piston = new Transform[6], biyel = new Transform[6], aks = new Transform[4]; readonly Transform[] supap = new Transform[24], yay = new Transform[24]; readonly Material[] pisM = new Material[6];
        readonly List<Renderer> kabuk = new List<Renderer>(), hepsi = new List<Renderer>(); Mesh zincir; Vector3[] cv, cn; MeshRenderer zincirR, zincirA;
        float gor, saftG, saftArka; readonly Vector4[] ez = new Vector4[Arac.EN]; bool ezik; class Kirik { public Transform t; public Vector3 v, d; public bool dur; } readonly Kirik[][] kirik = new Kirik[6][]; bool rontgen, ilk = true, dolu; Vector3 yerlesim; float boy = 1; Arac a;

        // ------------------------------------------------------------ model dosyasi
        static void Yukle()
        {
            if (hazir != null) return; Dictionary<string, Govde> govdeler = new Dictionary<string, Govde>(); Color[] renk; Vector2[] yuzey;
            using (BinaryReader b = new BinaryReader(new MemoryStream(Resources.Load<TextAsset>("Arac/motor3d").bytes)))
            {
                b.ReadBytes(4); int n = b.ReadInt32(); renk = new Color[n]; yuzey = new Vector2[n];
                for (int i = 0; i < n; i++) { renk[i] = new Color(b.ReadSingle(), b.ReadSingle(), b.ReadSingle(), 1).gamma; yuzey[i] = new Vector2(b.ReadSingle(), b.ReadSingle()); }
                n = b.ReadInt32();
                for (int i = 0; i < n; i++)
                {
                    string ad = Encoding.ASCII.GetString(b.ReadBytes(b.ReadByte())); int s = b.ReadInt32(); List<Vector3> p = new List<Vector3>(), q = new List<Vector3>(); List<int[]> t = new List<int[]>(); int[] mal = new int[s];
                    for (int k = 0; k < s; k++)
                    {
                        mal[k] = b.ReadInt32(); int nv = b.ReadInt32(), ni = b.ReadInt32(), ilk = p.Count;
                        for (int j = 0; j < nv; j++) { p.Add(new Vector3(b.ReadSingle(), b.ReadSingle(), b.ReadSingle())); q.Add(new Vector3(b.ReadSByte() / 127f, b.ReadSByte() / 127f, b.ReadSByte() / 127f)); }
                        int[] x = new int[ni]; for (int j = 0; j < ni; j++) x[j] = ilk + b.ReadUInt16(); t.Add(x);
                    }
                    if (ad == "halkaIc") { zv = p.ToArray(); zn = q.ToArray(); zt = t[0]; zm = mal[0]; continue; }
                    if (ad == "halkaDis") { dv = p.ToArray(); dn = q.ToArray(); dt = t[0]; dm = mal[0]; continue; }
                    if (ad == "makara") { mv = p.ToArray(); mn = q.ToArray(); mt = t[0]; mm = mal[0]; continue; }
                    Mesh m = new Mesh { name = "motor_" + ad, indexFormat = p.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 }; m.SetVertices(p); m.SetNormals(q); m.subMeshCount = s; for (int k = 0; k < s; k++) m.SetTriangles(t[k], k); m.RecalculateBounds(); m.UploadMeshData(true);
                    int ana = 0; for (int k = 1; k < s; k++) if (t[k].Length > t[ana].Length) ana = k; govdeler[ad] = new Govde { m = m, mal = mal, ana = ana };
                }
                hRenk = renk; hYuzey = yuzey; hazir = govdeler;
            }
        }
        Material Yeni(Shader s, int k) { Material m = new Material(s) { color = renk[k] }; m.SetFloat("_Metal", Mathf.Min(.85f, yuzey[k].x)); m.SetFloat("_Puruz", 1 - yuzey[k].y); return m; }

        List<Material> radM; Vector3 fanYer;
        /// <summary>duz: motorun ezilme kafesine girmeyen parca (motoru arkada olan arabanin ondeki radyatoru).</summary>
        Transform P(string ad, Transform ust, bool kb = false, Material tek = null, bool duz = false)
        {
            Govde g = govdeler[ad]; GameObject o = new GameObject(ad) { layer = KATMAN }; o.transform.SetParent(ust, false); o.AddComponent<MeshFilter>().sharedMesh = g.m; MeshRenderer r = o.AddComponent<MeshRenderer>();
            Material[] ms = new Material[g.mal.Length]; for (int i = 0; i < ms.Length; i++) ms[i] = tek != null && i == g.ana ? tek : mat[g.mal[i]]; if (duz) for (int i = 0; i < ms.Length; i++) { ms[i] = new Material(ms[i]); cop.Add(ms[i]); } r.sharedMaterials = ms; r.shadowCastingMode = ShadowCastingMode.Off; hepsi.Add(r); if (kb) { kabuk.Add(r); r.name = ad; } return o.transform;
        }
        Transform Bos(string ad, Transform ust) { Transform t = new GameObject(ad) { layer = KATMAN }.transform; t.SetParent(ust, false); return t; }

        public void Kur(Arac arac)
        {
            a = arac; Yukle(); govdeler = hazir; renk = hRenk; yuzey = hYuzey; ozel = a.mot != null && a.mot.ozel; ATES = System.Array.ConvertAll(Arac.AtesDerece(a.sil), x => (float)x); boy = (float)a.motorBoy; if (ozel) OzelKur(a.mot); Shader s = Resources.Load<Shader>("Golge/Motor"), sy = Resources.Load<Shader>("Golge/MotorSaydam"); mat = new Material[renk.Length]; saydam = new Material[renk.Length];
            for (int i = 0; i < mat.Length; i++) { mat[i] = Yeni(s, i); Color c = Color.Lerp(renk[i], Color.white, .25f); c.a = .13f; saydam[i] = new Material(sy) { color = c }; cop.Add(mat[i]); cop.Add(saydam[i]); }
            // Bavara'da krank yerden 36 cm yukarida; baska arabada motor bolumunun olcusune gore buyur kuculur
            yerlesim = AracGorsel.U(a.motorKok);
            blok = Bos("motor", transform); blok.localScale = Vector3.one * OL * boy; foreach (string k in new[] { "blok", "kafa", "karter", "manifold", "ust" }) if (govdeler.ContainsKey(k)) P(k, blok, true); foreach (string k in new[] { "ray", "m_ek" }) if (govdeler.ContainsKey(k)) P(k, blok);
            krank = P("krank", blok); if (govdeler.ContainsKey("milE")) { milE = P("milE", blok); milX = P("milX", blok); milE.localPosition = new Vector3(CARK[1, 0], CARK[1, 1], 0); milX.localPosition = new Vector3(CARK[2, 0], CARK[2, 1], 0); } if (govdeler.ContainsKey("sanziman")) sanz = P("sanziman", blok, true);
            say = a.sil; for (int i = 0; i < 6; i++) { string pa = ozel ? "piston" + i : "piston"; if (i >= say) { pisM[i] = pisM[0]; continue; } pisM[i] = Yeni(s, govdeler[pa].mal[govdeler[pa].ana]); cop.Add(pisM[i]); piston[i] = P(pa, blok, false, pisM[i]); biyel[i] = P(ozel ? "biyel" + i : "biyel", blok); }
            if (ozel) { for (int i = 0; i < supapSay; i++) if (govdeler.ContainsKey("supap" + i)) supap[i] = P("supap" + i, blok); } else for (int i = 0; i < 24; i++) { bool e = i < 12; Transform t = Bos("supapYeri", blok); t.localPosition = new Vector3(e ? -.2f : .2f, YUV, 2.5f - i % 12 / 2 + (i % 2 == 0 ? -.2f : .2f)); t.localRotation = Quaternion.Euler(0, 0, (e ? EG : -EG) * Mathf.Rad2Deg); supap[i] = P(e ? "supapE" : "supapX", t); yay[i] = P("yay", t); yay[i].localPosition = new Vector3(0, .4f, 0); }
            radAyri = a.MotorArkada; rad = Bos("radyator", radAyri ? transform : blok); if (radAyri) { rad.localScale = Vector3.one * OL * boy; radM = new List<Material>(); }
            if (ozel) { if (govdeler.ContainsKey("rad")) P("rad", rad, !radAyri, null, radAyri); if (govdeler.ContainsKey("fan")) { fan = P("fan", rad, false, null, radAyri); fan.localPosition = fanYer; } }
            else { rad.localScale = Vector3.Scale(rad.localScale, new Vector3(1.7f, 1, 1)); P("rad", rad, !radAyri, null, radAyri); fan = P("fan", rad, false, null, radAyri); fan.localPosition = new Vector3(0, 1.6f, 4.75f); if (radAyri) { radIlk = AracGorsel.U(a.esle.Yer(0, .36, 1.27)) ; } }
            saft1 = P(saftOzel ? "saftA" : "saft", transform); saft2 = P(saftOzel ? "saftB" : "saft", transform); dif = P("dif", transform, true); for (int w = 0; w < 4; w++) aks[w] = P(govdeler.ContainsKey("aksO") ? "aksO" : "aks", transform); if (milE != null) ZincirKur();
            foreach (Renderer r in hepsi) r.enabled = false;
        }
        void OnDestroy() { foreach (Object o in cop) if (o != null) Destroy(o); }

        // ------------------------------------------------------------ modun kendi motoru
        bool ozelDif, ozelAks; float difUc, aksIc, kirikBoy = 1; Vector3 radIlk;
        /// <summary>m_ parcalarini hazir motorun duzenine cevirir: olculer parcalarin merkezlerinden cikar, hareketi ayni kod yapar.</summary>
        void OzelKur(MotorModel q)
        {
            ozel = true; float B = 1 / (OL * boy); Vector3 K = AracGorsel.U(q.krank); R = (float)q.kol * B; L = (float)q.biyel * B; KAL = .095f * L / 1.48f; for (int i = 0; i < q.sil; i++) pz[i] = (float)q.z[i] * B;
            List<Color> rl = new List<Color>(hRenk); List<Vector2> yl = new List<Vector2>(hYuzey); Dictionary<ModMalzeme, int> no = new Dictionary<ModMalzeme, int>(); Dictionary<string, Govde> g = new Dictionary<string, Govde>(); foreach (string s in new[] { "saft", "dif", "aks", "pisk0", "pisk1", "pisk2", "pisk3", "pisk4", "pisk5", "biyk0", "biyk1" }) g[s] = hazir[s];
            System.Action<string, string, System.Func<Vector3, Vector3>, System.Func<Vector3, Vector3>> ekle = (ad, kay, yer, yon) =>
            {
                MotorParca p = q.Al(kay); if (p == null) return; List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); List<int[]> t = new List<int[]>(); List<int> mal = new List<int>();
                foreach (MotorParca.Dilim d in p.dilim)
                {
                    int m_; if (!no.TryGetValue(d.mal, out m_)) { no[d.mal] = m_ = rl.Count; ModMalzeme x = d.mal; rl.Add(new Color(Mathf.Clamp01((float)x.renk[0]), Mathf.Clamp01((float)x.renk[1]), Mathf.Clamp01((float)x.renk[2]), 1).gamma); yl.Add(new Vector2((float)x.metal, (float)x.puruz)); }
                    int o = v.Count; for (int i = 0; i < d.p.Count; i += 3) { v.Add(yer(new Vector3(d.p[i], d.p[i + 1], d.p[i + 2]))); n.Add(yon == null ? new Vector3(d.n[i], d.n[i + 1], d.n[i + 2]) : yon(new Vector3(d.n[i], d.n[i + 1], d.n[i + 2]))); }
                    int[] u = d.t.ToArray(); for (int i = 0; i < u.Length; i++) u[i] += o; t.Add(u); mal.Add(m_);
                }
                g[ad] = Yap(ad, v, n, t, mal);
            };
            System.Action<string, string> merkezli = (ad, kay) => { MotorParca p = q.Al(kay); if (p == null) return; Vector3 k = AracGorsel.U(p.kok); ekle(ad, kay, v => (v - k) * B, null); };
            foreach (string[] s in new[] { new[] { "blok", "m_blok" }, new[] { "kafa", "m_kafa" }, new[] { "ust", "m_kapak" }, new[] { "karter", "m_karter" }, new[] { "manifold", "m_manifold" }, new[] { "sanziman", "m_sanziman" }, new[] { "krank", "m_krank" }, new[] { "m_ek", "m_ek" } }) ekle(s[0], s[1], v => (v - K) * B, null);
            for (int i = 0; i < q.sil; i++) { merkezli("piston" + i, "m_piston_" + (i + 1)); merkezli("biyel" + i, "m_biyel_" + (i + 1)); }
            { V3 pa, pb; q.Al("m_piston_1").Kutu(out pa, out pb); kirikBoy = Mathf.Clamp((float)(pb.x - pa.x) * B / .84f, .5f, 1.6f); }
            // supaplar: ekseni tablasindan sapina dogrudur
            supapSay = 2 * q.sil; for (int i = 0; i < supapSay; i++) { string k = (i < q.sil ? "m_supap_emme_" : "m_supap_egzoz_") + (i % q.sil + 1); MotorParca p = q.Al(k); if (p == null) continue; merkezli("supap" + i, k); sYer[i] = (AracGorsel.U(p.kok) - K) * B; sYon[i] = SupapYon(p); }
            // eksantrikler ve zincir: disli, milin en on ve en arka dilimindeki en genis yerdir
            MotorParca e = q.Al("m_eksantrik_emme"), x2 = q.Al("m_eksantrik_egzoz");
            if (e != null && x2 != null)
            {
                merkezli("milE", "m_eksantrik_emme"); merkezli("milX", "m_eksantrik_egzoz"); Vector3 ey = (AracGorsel.U(e.kok) - K) * B, xy = (AracGorsel.U(x2.kok) - K) * B; if (ey.x > xy.x) { Vector3 t = ey; ey = xy; xy = t; Govde gt = g["milE"]; g["milE"] = g["milX"]; g["milX"] = gt; }
                float r1, z1, r2, z2; Disli(e, 1, out r1, out z1); Disli(e, -1, out r2, out z2); float rr = Mathf.Clamp(r1, .015f, .09f) * B; ZZ = (z1 - K.z) * B; ZA = r2 > .8f * r1 ? (z2 - K.z) * B : 1; CARK = new float[,] { { 0, 0, rr * .5f }, { ey.x, ey.y, rr }, { xy.x, xy.y, rr } };
                if (xy.x - ey.x < .2f || Mathf.Min(ey.y, xy.y) < rr * 2) { g.Remove("milE"); g.Remove("milX"); }
            }
            MotorParca ra = q.Al("m_radyator"), fa = q.Al("m_fan"); if (ra != null) { if (q.arkada) { radIlk = AracGorsel.U(ra.Orta); ekle("rad", "m_radyator", v => (v - radIlk) * B, null); } else ekle("rad", "m_radyator", v => (v - K) * B, null); }
            if (fa != null) { merkezli("fan", "m_fan"); if (q.arkada && ra == null) radIlk = AracGorsel.U(fa.kok); fanYer = (AracGorsel.U(fa.kok) - (q.arkada ? radIlk : K)) * B; }
            // guc aktarma: gercek boyda, uclari fizikteki yerlerine baglanir
            MotorParca df = q.Al("m_dif"), sf = q.Al("m_saft"), sz = q.Al("m_sanziman"), ak = q.Al("m_aks_sag") ?? q.Al("m_aks_sol"); if (sz != null) { V3 sa, sb; sz.Kutu(out sa, out sb); cikis = new Vector3(0, 0, ((float)sa.z - K.z) * B); }
            Vector3 dk = AracGorsel.U(a.DiferansiyelIlk);
            if (df != null)
            {
                Vector3 k = AracGorsel.U(df.kok); V3 da, db; df.Kutu(out da, out db); difUc = (float)db.z - k.z; ozelDif = true; difBlok = q.arkada || k.z > 0; ekle("dif", "m_dif", v => v - k, null); difKay = difBlok ? (k - K) * B : k - dk; dk = k;
            }
            if (sf != null)
            {
                V3 sa, sb; sf.Kutu(out sa, out sb); float z0 = (float)sa.z, z1 = (float)sb.z, u = Mathf.Max(.05f, z1 - z0); float[] y0 = Uc(sf, z0, u), y1 = Uc(sf, z1, u); saftOzel = true; cikis = (new Vector3(y1[0], y1[1], z1) - K) * B; if (df != null && !difBlok) difUc = z0 - dk.z;
                // yarisindan kesilir: on yarisi sanzimana, arka yarisi diferansiyele bagli, ortasi egilebilir
                Vector3 e0 = new Vector3(y0[0], y0[1], z0), e1 = new Vector3(y1[0], y1[1], z1); System.Func<Vector3, Vector3> duz = v => { float s = (v.z - z0) / u; Vector3 m = Vector3.Lerp(e0, e1, s); return new Vector3(v.x - m.x, v.y - m.y, s); };
                ekle("saftT", "m_saft", duz, null); g["saftA"] = Yari(g["saftT"], true); g["saftB"] = Yari(g["saftT"], false); Destroy(g["saftT"].m); g.Remove("saftT");
            }
            if (ak != null)
            {
                V3 sa, sb; ak.Kutu(out sa, out sb); bool sg = ak.Orta.x > 0; float ic = (float)(sg ? sa.x : -sb.x), ds = (float)(sg ? sb.x : -sa.x), u = Mathf.Max(.05f, ds - ic), oy = (float)(sa.y + sb.y) * .5f, oz = (float)(sa.z + sb.z) * .5f; ozelAks = true; aksIc = Mathf.Max(.02f, ic);
                // aks x boyunca uzanir; oyunda boyu 1 olan ve z boyunca uzanan bir cubuk beklenir
                ekle("aksO", "m_aks_" + (q.Al("m_aks_sag") != null ? "sag" : "sol"), v => sg ? new Vector3(-(v.z - oz), v.y - oy, (v.x - ic) / u) : new Vector3(v.z - oz, v.y - oy, (-v.x - ic) / u), n => sg ? new Vector3(-n.z, n.y, n.x) : new Vector3(n.z, n.y, -n.x));
            }
            govdeler = g; renk = rl.ToArray(); yuzey = yl.ToArray();
        }
        Govde Yap(string ad, List<Vector3> v, List<Vector3> n, List<int[]> t, List<int> mal)
        {
            Mesh m = new Mesh { name = "mod_motor_" + ad, indexFormat = v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 }; m.SetVertices(v); m.SetNormals(n); m.subMeshCount = t.Count; int ana = 0; for (int k = 0; k < t.Count; k++) { m.SetTriangles(t[k], k); if (t[k].Length > t[ana].Length) ana = k; } m.RecalculateBounds(); cop.Add(m); return new Govde { m = m, mal = mal.ToArray(), ana = ana };
        }
        static Vector3 SupapYon(MotorParca p)
        {
            Vector3 k = AracGorsel.U(p.kok), en = Vector3.up; float u = 0; foreach (MotorParca.Dilim d in p.dilim) for (int i = 0; i < d.p.Count; i += 3) u = Mathf.Max(u, (new Vector3(d.p[i], d.p[i + 1], d.p[i + 2]) - k).magnitude);
            Vector3 t = Vector3.zero; foreach (MotorParca.Dilim d in p.dilim) for (int i = 0; i < d.p.Count; i += 3) { Vector3 f = new Vector3(d.p[i], d.p[i + 1], d.p[i + 2]) - k; if (f.magnitude > u * .96f) t += f; } if (t.sqrMagnitude > 1e-9f) en = t.normalized; return en.y > .3f ? en : Vector3.up;
        }
        static void Disli(MotorParca p, int yon, out float r, out float z)
        {
            V3 a, b; p.Kutu(out a, out b); float uc = (float)(yon > 0 ? b.z : a.z), boy = (float)(b.z - a.z); r = 0; float en = 0; Vector3 k = AracGorsel.U(p.kok);
            foreach (MotorParca.Dilim d in p.dilim) for (int i = 0; i < d.p.Count; i += 3) if (Mathf.Abs(d.p[i + 2] - uc) < boy * .12f) en = Mathf.Max(en, Mathf.Sqrt((d.p[i] - k.x) * (d.p[i] - k.x) + (d.p[i + 1] - k.y) * (d.p[i + 1] - k.y)));
            float t = 0; int n = 0; foreach (MotorParca.Dilim d in p.dilim) for (int i = 0; i < d.p.Count; i += 3) if (Mathf.Abs(d.p[i + 2] - uc) < boy * .12f && Mathf.Sqrt((d.p[i] - k.x) * (d.p[i] - k.x) + (d.p[i + 1] - k.y) * (d.p[i + 1] - k.y)) > en * .9f) { t += d.p[i + 2]; n++; }
            r = en; z = n > 0 ? t / n : uc;
        }
        /// <summary>Saftin bir ucunun ortasi (x, y).</summary>
        static float[] Uc(MotorParca p, float z, float boy)
        {
            float x0 = 1e9f, x1 = -1e9f, y0 = 1e9f, y1 = -1e9f; foreach (MotorParca.Dilim d in p.dilim) for (int i = 0; i < d.p.Count; i += 3) if (Mathf.Abs(d.p[i + 2] - z) < boy * .03f) { x0 = Mathf.Min(x0, d.p[i]); x1 = Mathf.Max(x1, d.p[i]); y0 = Mathf.Min(y0, d.p[i + 1]); y1 = Mathf.Max(y1, d.p[i + 1]); } return new[] { (x0 + x1) * .5f, (y0 + y1) * .5f };
        }
        /// <summary>Boyu 0..1 olan saftin yarisi. on: sanziman tarafi (z 1'den baslar). Sonuc yine 0 (bagli uc) .. 1 (orta) uzanir.</summary>
        Govde Yari(Govde g, bool on)
        {
            Vector3[] v = g.m.vertices, n = g.m.normals; List<Vector3> V = new List<Vector3>(), N = new List<Vector3>(); List<int[]> T = new List<int[]>(); float im = on ? 1 : -1;
            for (int s = 0; s < g.m.subMeshCount; s++)
            {
                int[] t = g.m.GetTriangles(s); List<int> cik = new List<int>(); Vector3[] pv = new Vector3[4], pn = new Vector3[4];
                for (int i = 0; i < t.Length; i += 3)
                {
                    int c = 0; for (int k = 0; k < 3; k++)
                    {
                        int a0 = t[i + k], b0 = t[i + (k + 1) % 3]; float fa = (v[a0].z - .5f) * im, fb = (v[b0].z - .5f) * im; if (fa >= 0) { pv[c] = v[a0]; pn[c++] = n[a0]; }
                        if (fa >= 0 != fb >= 0) { float h = fa / (fa - fb); pv[c] = Vector3.Lerp(v[a0], v[b0], h); pn[c++] = Vector3.Lerp(n[a0], n[b0], h).normalized; }
                    }
                    for (int k = 1; k < c - 1; k++) foreach (int j in on ? new[] { 0, k, k + 1 } : new[] { 0, k, k + 1 }) { Vector3 w = pv[j], m = pn[j]; if (on) { w = new Vector3(-w.x, w.y, (1 - w.z) * 2); m = new Vector3(-m.x, m.y, -m.z); } else w.z *= 2; cik.Add(V.Count); V.Add(w); N.Add(m); }
                }
                T.Add(cik.ToArray());
            }
            return Yap(on ? "saftA" : "saftB", V, N, T, new List<int>(g.mal));
        }

        // ------------------------------------------------------------ zincir: her bakla gercek yolunda
        readonly float[] yS = new float[6], yL = new float[6]; readonly Vector2[] yP = new Vector2[6], yU = new Vector2[6]; float yolBoy;
        void YolKur()
        {
            if (yolBoy > 0) return; Vector2[] n = new Vector2[3];
            for (int i = 0; i < 3; i++) { int j = (i + 1) % 3; Vector2 d = new Vector2(CARK[j, 0] - CARK[i, 0], CARK[j, 1] - CARK[i, 1]); float u = d.magnitude, s = (CARK[i, 2] - CARK[j, 2]) / u, k = Mathf.Sqrt(1 - s * s); n[i] = new Vector2(k * -d.y / u + s * d.x / u, k * d.x / u + s * d.y / u); }
            float t = 0; for (int i = 0; i < 3; i++)
            {
                int j = (i + 1) % 3; Vector2 o = n[(i + 2) % 3], q = n[i]; float A = Mathf.Atan2(o.y, o.x), w = Mathf.Repeat(A - Mathf.Atan2(q.y, q.x), 2 * Mathf.PI); yS[i * 2] = t; yL[i * 2] = w * CARK[i, 2]; yP[i * 2] = new Vector2(A, 0); t += yL[i * 2];
                Vector2 p = new Vector2(CARK[i, 0], CARK[i, 1]) + q * CARK[i, 2], e = new Vector2(CARK[j, 0], CARK[j, 1]) + q * CARK[j, 2]; yS[i * 2 + 1] = t; yL[i * 2 + 1] = (e - p).magnitude; yP[i * 2 + 1] = p; yU[i * 2 + 1] = (e - p).normalized; t += yL[i * 2 + 1];
            }
            yolBoy = t; if (ozel) { NB = Mathf.Max(20, Mathf.RoundToInt(t / PIT / 2) * 2); PIT = t / NB; }      // bakla sayisi cift olur
        }
        Vector2 Yol(float s)
        {
            s = Mathf.Repeat(s, yolBoy); int k = 5; while (k > 0 && s < yS[k]) k--; float d = s - yS[k];
            if (k % 2 == 0) { int c = k / 2; float t = yP[k].x - d / CARK[c, 2]; return new Vector2(CARK[c, 0] + CARK[c, 2] * Mathf.Cos(t), CARK[c, 1] + CARK[c, 2] * Mathf.Sin(t)); }
            return yP[k] + yU[k] * d;
        }
        void ZincirKur()
        {
            YolKur(); int h = NB / 2, n = h * (zv.Length + dv.Length) + NB * mv.Length; cv = new Vector3[n]; cn = new Vector3[n]; List<int> t0 = new List<int>(), t1 = new List<int>(), t2 = new List<int>(); int o = 0;
            for (int k = 0; k < NB; k++) { bool d = k % 2 == 1; foreach (int x in d ? dt : zt) (d ? t1 : t0).Add(o + x); o += d ? dv.Length : zv.Length; foreach (int x in mt) t2.Add(o + x); o += mv.Length; }
            zincir = new Mesh { name = "zincir", indexFormat = IndexFormat.UInt32 }; zincir.MarkDynamic(); zincir.vertices = cv; zincir.normals = cn; zincir.subMeshCount = 3; zincir.SetTriangles(t0, 0); zincir.SetTriangles(t1, 1); zincir.SetTriangles(t2, 2); zincir.bounds = new Bounds(new Vector3(0, 1.8f, ZZ), Vector3.one * 6); cop.Add(zincir);
            GameObject g = new GameObject("zincir") { layer = KATMAN }; g.transform.SetParent(blok, false); g.AddComponent<MeshFilter>().sharedMesh = zincir; zincirR = g.AddComponent<MeshRenderer>(); zincirR.sharedMaterials = new[] { mat[zm], mat[dm], mat[mm] }; zincirR.shadowCastingMode = ShadowCastingMode.Off; hepsi.Add(zincirR);
            g = new GameObject("zincirArka") { layer = KATMAN }; g.transform.SetParent(blok, false); g.transform.localPosition = new Vector3(0, 0, ZA - ZZ); g.AddComponent<MeshFilter>().sharedMesh = zincir; zincirA = g.AddComponent<MeshRenderer>(); zincirA.sharedMaterials = zincirR.sharedMaterials; zincirA.shadowCastingMode = ShadowCastingMode.Off; hepsi.Add(zincirA);
        }
        void ZincirYuru(float aci)
        {
            int o = 0; float s = aci * CARK[0, 2]; Vector2 p = Yol(s), bas = p;
            for (int k = 0; k < NB; k++)
            {
                Vector2 q = k == NB - 1 ? bas : Yol(s + (k + 1) * PIT), y = (p + q) * .5f, u = (q - p).normalized; Vector3[] v = k % 2 == 1 ? dv : zv, n = k % 2 == 1 ? dn : zn; float c = u.x, e = -u.y;      // model x ekseni aynalidir
                for (int i = 0; i < v.Length; i++, o++) { Vector3 a0 = v[i], b = n[i]; cv[o] = new Vector3(a0.x * c - a0.y * e - y.x, a0.x * e + a0.y * c + y.y, a0.z + ZZ); cn[o] = new Vector3(b.x * c - b.y * e, b.x * e + b.y * c, b.z); }
                for (int i = 0; i < mv.Length; i++, o++) { cv[o] = new Vector3(mv[i].x - p.x, mv[i].y + p.y, mv[i].z + ZZ); cn[o] = mn[i]; } p = q;
            }
            zincir.vertices = cv; zincir.normals = cn;
        }

        // ------------------------------------------------------------ her kare
        float Kalkis(float u) { u = Mathf.Abs(Mathf.Repeat(u + Mathf.PI, 2 * Mathf.PI) - Mathf.PI); if (u >= KG) return 0; float q = 1 - u * u / (KG * KG); return KAL * q * q; }
        static void Uzat(Transform t, Vector3 p, Vector3 q, float don, float kalin) { Vector3 d = q - p; float u = d.magnitude; t.position = p; if (u > .001f) t.rotation = Quaternion.LookRotation(d) * Quaternion.Euler(0, 0, don); t.localScale = new Vector3(kalin, kalin, u); }

        /// <summary>Fizik beklerken cagrilir. x: motor gorunsun mu, ron: govdenin ustune rontgen gibi cizilsin mi.</summary>
        public void Guncelle(bool x, bool ron, float dt, float zaman)
        {
            if (x != dolu || ilk) { dolu = x; foreach (Renderer r in hepsi) r.enabled = x; }
            if (ron != rontgen || ilk) { rontgen = ron; foreach (Renderer r in kabuk) { int[] ml = govdeler[r.name].mal; Material[] ms = new Material[ml.Length]; for (int i = 0; i < ml.Length; i++) ms[i] = ron ? saydam[ml[i]] : mat[ml[i]]; r.sharedMaterials = ms; } }
            ilk = false; if (!x && (a.uyku || !a.ezikVar)) return;      // kaput kapaliyken de carpmada parcalar kopabilsin
            // goz secebilsin diye goruntu gercek devrin 1/12'si hizla doner; dt agir cekimde kuculdugu icin motor da agirlasir
            float yv = dt / 12, hiz = (float)a.devir * 6 * yv; gor = Mathf.Repeat(gor + hiz, 720); saftG = Mathf.Repeat(saftG + (float)a.saftHiz * Mathf.Rad2Deg * yv, 360); saftArka = a.saftKopuk ? Mathf.Repeat(saftArka + (float)a.saftArkaHiz * Mathf.Rad2Deg * yv, 360) : saftG + (float)a.saftBurul * Mathf.Rad2Deg;
            V3 o, r_, u, f; a.MotorEksen(out o, out r_, out u, out f); Vector3 F = AracGorsel.U(f), U = AracGorsel.U(u), S = AracGorsel.U(r_); if (F.sqrMagnitude < .5f || U.sqrMagnitude < .5f) return; Quaternion q0 = Quaternion.LookRotation(F, U);
            blok.SetPositionAndRotation(AracGorsel.U(o) + q0 * yerlesim + (a.motorOldu ? Vector3.zero : U * Mathf.Sin(Time.time * 60) * .0012f * (1 + 2 * a.BozukSilindir)), q0);
            krank.localRotation = Quaternion.Euler(0, 0, gor); if (milE != null) milE.localRotation = milX.localRotation = Quaternion.Euler(0, 0, gor * .5f); if (fan != null) fan.localRotation = Quaternion.Euler(0, 0, gor * .6f);
            for (int i = 0; i < say; i++)
            {
                float t = (gor - ATES[i]) * Mathf.Deg2Rad, s = Mathf.Sin(t), c = Mathf.Cos(t), z = pz[i]; SilHal h = a.silHal[i]; bool yok = h == SilHal.Patlak || h == SilHal.Ezik; KirikYuru(i, h, dt); if (piston[i].gameObject.activeSelf == yok) { piston[i].gameObject.SetActive(!yok); biyel[i].gameObject.SetActive(!yok); }
                biyel[i].localPosition = new Vector3(-R * s, R * c, z); biyel[i].localRotation = Quaternion.Euler(0, 0, -Mathf.Asin(R * s / L) * Mathf.Rad2Deg);
                piston[i].localPosition = new Vector3(0, R * c + Mathf.Sqrt(L * L - R * R * s * s), z); piston[i].localScale = h == SilHal.Erimis ? new Vector3(1.02f, .62f, 1.02f) : Vector3.one;
                float sc = Mathf.Clamp01(((float)a.silIsi[i] - 255) / 90); if (h == SilHal.Erimis) sc = Mathf.Max(sc, Mathf.Clamp01(((float)a.isi - 60) / 100)); float yan = Mathf.Repeat(gor - ATES[i], 720); float al = !a.motorOldu && h == SilHal.Saglam && yan < 150 ? (1 - yan / 150) * .8f : 0;
                pisM[i].SetColor("_Isima", new Color(1.5f, .28f, .04f) * sc + new Color(1, .42f, .1f) * al);
            }
            float g = gor * Mathf.Deg2Rad; bool kop = a.zincirKopuk;
            if (ozel) for (int i = 0; i < supapSay; i++) { if (supap[i] == null) continue; bool e = i < say; int c = i % say; float k = kop ? KAL * (.3f + .7f * Mathf.Repeat(i * .37f, 1)) : Kalkis((g - (ATES[c] + (e ? 470 : 250)) * Mathf.Deg2Rad) * .5f); supap[i].localPosition = sYer[i] - sYon[i] * k; }
            else for (int i = 0; i < 24; i++) { bool e = i < 12; int c = i % 12 / 2; float k = kop ? KAL * (.3f + .7f * Mathf.Repeat(i * .37f, 1)) : Kalkis((g - (ATES[c] + (e ? 470 : 250)) * Mathf.Deg2Rad) * .5f); supap[i].localPosition = new Vector3(0, -k, 0); yay[i].localScale = new Vector3(1, .46f - k, 1); }
            if (zincirR != null) { if (zincirR.enabled == a.zincirOn) zincirR.enabled = !a.zincirOn; bool za = !a.zincirArka && ZA < 0; if (zincirA.enabled != za) zincirA.enabled = za; if (!kop) ZincirYuru(g); }
            EzikGonder(); Dagil(); Vector3 af = AracGorsel.U(a.ileri), au = AracGorsel.U(a.yukari), ar = AracGorsel.U(a.sag);
            // saft: sanziman cikisindan diferansiyele iki parca, ortasi egilir; koparsa on yarisi sarkar
            if (radAyri) { Vector3 kay = AracGorsel.U(a.OnTravers), it = AracGorsel.U(a.OnTraversIlk); Quaternion qa = Quaternion.LookRotation(af, au); rad.SetPositionAndRotation(kay + qa * (radIlk - it), qa); }
            Vector3 cik = blok.TransformPoint(cikis), D = difBlok ? blok.TransformPoint(difKay) : AracGorsel.U(a.Diferansiyel) + (af * difKay.z + au * difKay.y); bool arka = a.Cekis != 0, bol = a.bolundu, sv = arka && !bol && !a.MotorArkada; dif.gameObject.SetActive(arka || difBlok); saft1.gameObject.SetActive(sv); saft2.gameObject.SetActive(sv);
            dif.SetPositionAndRotation(D, Quaternion.LookRotation(af, au)); dif.localScale = Vector3.one * (ozelDif ? 1 : boy); Vector3 dg = D + af * (ozelDif ? difUc : .19f * boy), orta = (cik + dg) * .5f + ar * (float)a.ortaEzik * .8f - au * (float)a.saftEgri * .05f; float kl = saftOzel ? 1 : boy;
            if (a.saftKopuk) { Uzat(saft1, cik, orta - af * .06f - au * .17f, saftG, kl); Uzat(saft2, dg, orta - af * .25f - au * .13f, -saftArka, kl); } else { Uzat(saft1, cik, orta, saftG, kl); Uzat(saft2, dg, orta, -saftArka, kl); }
            for (int i = 0; i < 4; i++)
            {
                bool cek = i < 2 ? a.Cekis != 1 : a.Cekis != 0, v = cek && !bol && !a.tekerKopuk[i]; if (aks[i].gameObject.activeSelf != v) aks[i].gameObject.SetActive(v); if (!v) continue; float yn = i % 2 == 0 ? -1 : 1; bool dfe = difBlok && (i >= 2) == a.MotorArkada; Vector3 ic = (dfe ? D : i < 2 == !a.MotorArkada ? blok.TransformPoint(new Vector3(0, -.3f, -4.4f)) : i < 2 ? (AracGorsel.U(a.tekerC[0]) + AracGorsel.U(a.tekerC[1])) * .5f : D) + ar * yn * (ozelAks ? aksIc : .17f * boy), ds = AracGorsel.U(a.tekerC[i]) - ar * yn * .1f;
                if (a.aksKopuk[i]) ds = Vector3.Lerp(ic, ds, .55f) - au * .1f; Uzat(aks[i], ic, ds, (float)a.aci[i] * Mathf.Rad2Deg * yn, ozelAks ? 1 : boy);
            }
        }

        /// <summary>Fizikteki ezilme kafesini malzemelere yollar: blok, krank, radyator ayni kafesle bukulur.</summary>
        void EzikGonder()
        {
            if (!a.ezikVar && !ezik) return; ezik = a.ezikVar; for (int i = 0; i < Arac.EN; i++) ez[i] = new Vector4((float)a.ezik[i * 3], (float)a.ezik[i * 3 + 1], (float)a.ezik[i * 3 + 2], 0); Matrix4x4 m = Matrix4x4.TRS(blok.position, blok.rotation, Vector3.one * boy), t = m.inverse;
            foreach (Material[] l in new[] { mat, saydam, pisM }) foreach (Material q in l) { q.SetFloat("_EzVar", ezik ? 1 : 0); q.SetVectorArray("_Ez", ez); q.SetMatrix("_MT", t); q.SetMatrix("_MTi", m); }
        }
        static readonly string[] KIRIK = { "pisk0", "pisk1", "pisk2", "pisk3", "pisk4", "pisk5", "biyk0", "biyk1" };
        static readonly Vector3[] TOHUM = { new Vector3(.26f, .2f, .12f), new Vector3(-.2f, .24f, .22f), new Vector3(-.05f, .22f, -.3f), new Vector3(.3f, -.1f, -.1f), new Vector3(-.28f, -.1f, -.1f), new Vector3(.02f, -.08f, .32f), new Vector3(0, 1.3f, 0), new Vector3(0, .15f, 0) };
        /// <summary>Ezilen piston ve biyel parcalara ayrilir, silindirin icinden kartere dokulur.</summary>
        void KirikYuru(int i, SilHal h, float dt)
        {
            if (h != SilHal.Ezik) { if (kirik[i] != null) { foreach (Kirik k in kirik[i]) { hepsi.Remove(k.t.GetComponent<Renderer>()); Destroy(k.t.gameObject); } kirik[i] = null; } return; }
            if (kirik[i] == null)
            {
                kirik[i] = new Kirik[8]; for (int k = 0; k < 8; k++) { Transform t = P(KIRIK[k], blok); Transform ana = k < 6 ? piston[i] : biyel[i]; t.localPosition = ana.localPosition + ana.localRotation * (TOHUM[k] * kirikBoy); t.localScale = Vector3.one * kirikBoy; t.localRotation = ana.localRotation; t.GetComponent<Renderer>().enabled = true; kirik[i][k] = new Kirik { t = t, v = new Vector3(TOHUM[k].x * 5, Random.Range(0f, 4f), TOHUM[k].z * 4), d = Random.insideUnitSphere * 500 }; }
            }
            Vector3 g = blok.InverseTransformDirection(Vector3.down) * 98; if (dt <= 0) return;
            for (int k = 0; k < 8; k++)
            {
                Kirik q = kirik[i][k]; if (q.dur) continue; q.v += g * dt; Vector3 y = q.t.localPosition + q.v * dt; float en = y.y > .9f ? .3f : .7f, dip = -1.2f + k * .06f; if (Mathf.Abs(y.x) > en) { y.x = Mathf.Sign(y.x) * en; q.v.x *= -.3f; } y.z = Mathf.Clamp(y.z, pz[i] - .4f, pz[i] + .4f);
                if (y.y < dip) { y.y = dip; q.v = new Vector3(q.v.x * .5f, Mathf.Abs(q.v.y) > 3 ? -q.v.y * .25f : 0, q.v.z * .5f); q.d *= .4f; if (q.v.magnitude < .4f) q.dur = true; } q.t.localPosition = y; q.t.localRotation = Quaternion.Euler(q.d * dt) * q.t.localRotation;
            }
        }

        // ------------------------------------------------------------ motorun parcalanmasi: cok ezilen parca yerinden kopar
        static readonly string[] KOPAR = { "ust", "manifold", "rad", "kafa", "karter" }, KOPAR_AD = { "Motor kapağı koptu!", "Motorun boruları koptu!", "Radyatör koptu!", "Silindir kafası koptu!", "Karter koptu!" }; static readonly float[] KOPAR_ESIK = { .085f, .10f, .27f, .19f, .13f };
        readonly bool[] koptu = new bool[5];
        void Dagil()
        {
            int pat = 0; for (int i = 0; i < say; i++) if (a.silHal[i] == SilHal.Patlak) pat++;
            for (int k = 0; k < KOPAR.Length; k++)
            {
                if (!a.ezikVar && pat == 0) { if (koptu[k]) { koptu[k] = false; Transform g = Bul(KOPAR[k]); if (g != null) g.gameObject.SetActive(true); if (k == 2 && fan != null) fan.gameObject.SetActive(true); } continue; }
                if (koptu[k] || k == 2 && radAyri) continue; Transform t = Bul(KOPAR[k]); if (t == null) continue; Vector3 c = blok.InverseTransformPoint(t.TransformPoint(t.GetComponent<MeshFilter>().sharedMesh.bounds.center)) * OL; float e = (float)a.EzikAl(c.x, c.y, c.z).Len; if (k == 0) e += pat * .06f; if (k == 1) e += pat * .03f; if (e < KOPAR_ESIK[k]) continue;
                koptu[k] = true; Vector3 dis = (blok.right * (k == 1 ? 1 : Random.Range(-.6f, .6f)) + blok.up * (k == 4 ? -.2f : 1) + blok.forward * Random.Range(-.2f, .5f)).normalized; Kopar(KOPAR[k], t, dis * Random.Range(1.5f, 3.5f)); if (k == 2 && fan != null) { Kopar("fan", fan, dis * 2.5f); fan.gameObject.SetActive(false); } t.gameObject.SetActive(false); if (Oyun.I != null && Oyun.I.arac == a) Oyun.I.ui.Bildir(KOPAR_AD[k]);
            }
        }
        Transform Bul(string ad) { foreach (Renderer r in hepsi) if (r != null && r.name == ad) return r.transform; return null; }
        void Kopar(string ad, Transform yer, Vector3 hiz)
        {
            Transform t = P(ad, null); hepsi.RemoveAt(hepsi.Count - 1); t.gameObject.layer = 0; Material[] ms = t.GetComponent<Renderer>().sharedMaterials; for (int q = 0; q < ms.Length; q++) { ms[q] = new Material(ms[q]); ms[q].SetFloat("_EzVar", 0); } t.GetComponent<Renderer>().sharedMaterials = ms;
            // merkezi kendi ortasina alinir ki havada kendi etrafinda donsun
            Vector3 o = t.GetComponent<MeshFilter>().sharedMesh.bounds.center; Transform k = new GameObject("motor parcasi").transform; k.SetPositionAndRotation(yer.TransformPoint(o), yer.rotation); t.SetParent(k, false); t.localScale = yer.lossyScale; t.localPosition = -Vector3.Scale(o, yer.lossyScale); ucan.Add(new Parca { t = k, v = AracGorsel.U(a.hiz) + hiz, d = Random.insideUnitSphere * 260, s = 90 });
        }

        // ------------------------------------------------------------ firlayan piston ve biyel
        class Parca { public Transform t; public Vector3 v, d; public float s; } static readonly List<Parca> ucan = new List<Parca>();
        /// <summary>Bloktan cikan pistonu ve biyelini havaya firlatir.</summary>
        public void Firlat(int i, Vector3 hiz)
        {
            Vector3 u = blok.up, f = blok.forward, r = blok.right;
            for (int k = 0; k < 8; k++)
            {
                Transform t = P(KIRIK[k], null); hepsi.RemoveAt(hepsi.Count - 1); t.gameObject.layer = 0; Material[] ms = t.GetComponent<Renderer>().sharedMaterials; for (int q = 0; q < ms.Length; q++) { ms[q] = new Material(ms[q]); ms[q].SetFloat("_EzVar", 0); if (k < 6) ms[q].SetColor("_Isima", new Color(1.1f, .25f, .04f)); } t.GetComponent<Renderer>().sharedMaterials = ms;
                t.localScale = Vector3.one * OL * boy * kirikBoy; t.position = blok.TransformPoint(TOHUM[k] + new Vector3(0, k < 6 ? 3.2f : 2.4f, pz[i])); t.rotation = blok.rotation; ucan.Add(new Parca { t = t, v = hiz + u * Random.Range(9f, 14f) + f * Random.Range(3f, 8f) + r * Random.Range(-2.5f, 2.5f), d = Random.insideUnitSphere * 900, s = 9 });
            }
        }
        public static void UcanlariYuru(float dt, System.Func<float, float, float> zemin)
        {
            for (int i = ucan.Count - 1; i >= 0; i--)
            {
                Parca p = ucan[i]; p.s -= dt; if (p.s <= 0 || p.t == null) { if (p.t != null) { foreach (Material m in p.t.GetComponentInChildren<Renderer>().sharedMaterials) Destroy(m); Destroy(p.t.gameObject); } ucan.RemoveAt(i); continue; }
                p.v += Vector3.down * 9.81f * dt; Vector3 y = p.t.position + p.v * dt; float h = zemin(y.x, y.z) + .05f; if (y.y < h) { y.y = h; p.v = new Vector3(p.v.x * .55f, Mathf.Abs(p.v.y) > 1 ? -p.v.y * .32f : 0, p.v.z * .55f); p.d *= .45f; } p.t.position = y; p.t.Rotate(p.d * dt, Space.World);
            }
        }
        public static void UcanlariSil() { foreach (Parca p in ucan) if (p.t != null) Destroy(p.t.gameObject); ucan.Clear(); }
        public Vector3 Orta { get { return blok != null ? blok.TransformPoint(new Vector3(0, 1.6f, .3f)) : transform.position; } }
    }
}
