using System;
using System.Collections.Generic;

namespace Ceyobeam.Cekirdek
{
    /// <summary>Buyuk araclar: dortten fazla teker ve d_ ile baslayan dorse parcalari.</summary>
    public partial class ModOku
    {
        const int EK0 = 21, EKN = 18, DORSE = 50, DTEKER = 51, DPIM = 52;
        public readonly List<EkTeker> ekTeker = new List<EkTeker>(); public ModOku dorse; public V3 pim; public double dorseZ;
        int pimKose = -1; readonly List<int> ekUst = new List<int>();

        ModOku() { }

        /// <summary>d_ ile baslayan adlar dorseye aittir. -1: degil.</summary>
        static int DorseAdi(string ad)
        {
            string s = Isim.Sade(ad); if (!s.StartsWith("d_")) return -1; foreach (string t in s.Substring(2).Split('_')) { string q = t.TrimEnd('0', '1', '2', '3', '4', '5', '6', '7', '8', '9'); if (q == "pim") return DPIM; if (q == "teker" || q == "tekerlek" || q == "wheel" || q == "lastik" || q == "jant" || q == "tire" || q == "tyre") return DTEKER; } return DORSE;
        }

        class Ada { public V3 a = new V3(1e9, 1e9, 1e9), b = new V3(-1e9, -1e9, -1e9); public V3 Orta { get { return (a + b) * .5; } } public V3 Yari { get { return (b - a) * .5; } } }
        /// <summary>Birbirine degen ucgenleri ayni adaya toplar.</summary>
        Dictionary<int, Ada> Adalar(Func<int, bool> sec, out int[] kok)
        {
            int n = parca.Count; int[] ust = new int[n]; for (int i = 0; i < n; i++) ust[i] = i; Func<int, int> bul = i => { while (ust[i] != i) { ust[i] = ust[ust[i]]; i = ust[i]; } return i; };
            double en = 1e-9; for (int i = 0; i < P.Count; i++) en = Math.Max(en, Math.Abs(P[i])); double iz = 200000 / en; Dictionary<long, int> yer = new Dictionary<long, int>();
            for (int i = 0; i < n; i++) if (parca[i] < MOTOR0 && sec(i)) { long k = ((long)Math.Round(P[i * 3] * iz) & 0x1FFFFF) << 42 | ((long)Math.Round(P[i * 3 + 1] * iz) & 0x1FFFFF) << 21 | ((long)Math.Round(P[i * 3 + 2] * iz) & 0x1FFFFF); int j; if (yer.TryGetValue(k, out j)) ust[bul(i)] = bul(j); else yer[k] = i; }
            foreach (ModMalzeme m in malzeme) for (int i = 0; i < m.ucgen.Count; i += 3) { int x = m.ucgen[i], y = m.ucgen[i + 1], z = m.ucgen[i + 2]; if (sec(x) && sec(y) && sec(z)) { ust[bul(x)] = bul(y); ust[bul(y)] = bul(z); } }
            Dictionary<int, Ada> l = new Dictionary<int, Ada>(); foreach (ModMalzeme m in malzeme) foreach (int i in m.ucgen) if (sec(i)) { int k = bul(i); Ada a; if (!l.TryGetValue(k, out a)) l[k] = a = new Ada(); V3 q = Q(i); a.a = new V3(Math.Min(a.a.x, q.x), Math.Min(a.a.y, q.y), Math.Min(a.a.z, q.z)); a.b = new V3(Math.Max(a.b.x, q.x), Math.Max(a.b.y, q.y), Math.Max(a.b.z, q.z)); }
            for (int i = 0; i < n; i++) ust[i] = bul(i); kok = ust; return l;
        }
        /// <summary>Parca numarasi degisen ucgenleri teker malzemesine ayirir (boya parlakligi, cizik tekerde olmaz).</summary>
        void MalzemeAyir()
        {
            for (int k = malzeme.Count - 1; k >= 0; k--)
            {
                ModMalzeme o = malzeme[k]; if (o.tur == 8) continue; List<int> kal = new List<int>(), git = new List<int>(); for (int i = 0; i < o.ucgen.Count; i += 3) { int id = parca[o.ucgen[i]]; List<int> l = id >= EK0 && id < EK0 + EKN ? git : kal; l.Add(o.ucgen[i]); l.Add(o.ucgen[i + 1]); l.Add(o.ucgen[i + 2]); }
                if (git.Count > 0) { o.ucgen = kal; malzeme.Add(new ModMalzeme { tur = 8, renk = o.renk, isima = o.isima, metal = o.metal, puruz = o.puruz, kesik = o.kesik, resim = o.resim, mrResim = o.mrResim, ucgen = git }); }
            }
        }
        class Dingil { public V3 c; public double r; public int id, ust; }

        /// <summary>Yuvarlak ada mi: teker kesiti kare kutu verir.</summary>
        static bool Yuvarlak(Ada q, bool xU, out double r, out double g) { V3 y = q.Yari; double u = xU ? y.x : y.z; r = Math.Max(y.y, u); g = xU ? y.z : y.x; return Math.Min(y.y, u) > .84 * r && r > 1e-9; }

        /// <summary>Ayni ada konmus arka arkaya tekerleri ve govdede unutulmus tekerleri ayri dingillere boler.</summary>
        void DingilBol()
        {
            V3[] c = new V3[4]; for (int w = 0; w < 4; w++) { V3 a, b; Kutu(13 + w, out a, out b); if (a.x > 1e8) return; c[w] = (a + b) * .5; }
            V3 d = (c[0] + c[1] - c[2] - c[3]) * .5; bool xU = Math.Abs(d.x) > Math.Abs(d.z); Func<V3, double> uz = q => xU ? q.x : q.z, en = q => xU ? q.z : q.x; List<Dingil> D = new List<Dingil>(); double R0 = 0, yer = 1e9; int say = 0;
            for (int w = 0; w < 4; w++)
            {
                int no = 13 + w; int[] kok; Dictionary<int, Ada> ad = Adalar(i => parca[i] == no, out kok); double rm = 0, r, g; foreach (Ada q in ad.Values) if (Yuvarlak(q, xU, out r, out g)) rm = Math.Max(rm, r); if (rm == 0) return;
                List<Dingil> gr = new List<Dingil>(); foreach (Ada q in ad.Values) if (Yuvarlak(q, xU, out r, out g) && r > .85 * rm && !gr.Exists(k => Math.Abs(uz(k.c) - uz(q.Orta)) < .9 * rm)) gr.Add(new Dingil { c = q.Orta, r = r, ust = w }); if (gr.Count == 0) return;
                gr.Sort((p, q) => Math.Abs(uz(p.c)).CompareTo(Math.Abs(uz(q.c)))); gr[0].id = no; for (int k = 1; k < gr.Count && say < EKN - 4; k++) { gr[k].id = EK0 + say++; ekUst.Add(w); }
                if (gr.Count > 1) for (int i = 0; i < parca.Count; i++) if (parca[i] == no) { V3 q = Q(i); Ada a; if (ad.TryGetValue(kok[i], out a)) q = a.Orta; Dingil s = gr[0]; foreach (Dingil k in gr) if (Math.Abs(uz(k.c) - uz(q)) < Math.Abs(uz(s.c) - uz(q))) s = k; parca[i] = s.id > 0 ? s.id : no; }
                D.AddRange(gr); R0 = Math.Max(R0, rm); foreach (Dingil k in gr) yer = Math.Min(yer, k.c.y - k.r);
            }
            // govdede kalmis tekerler: ayni boyda, yere basan, kenarda duran yuvarlak adalar
            double kenar = (Math.Abs(en(c[0]) - en(c[1])) + Math.Abs(en(c[2]) - en(c[3]))) * .25, orta = (en(c[0]) + en(c[1]) + en(c[2]) + en(c[3])) * .25; { int[] kok; Dictionary<int, Ada> ad = Adalar(i => parca[i] < 13, out kok); List<Dingil> yeni = new List<Dingil>(); Dictionary<int, int> ver = new Dictionary<int, int>();
                foreach (Ada q in ad.Values)
                {
                    double r, g; if (!Yuvarlak(q, xU, out r, out g) || r < .82 * R0 || r > 1.2 * R0 || g > .95 * r) continue; V3 o = q.Orta; double e = en(o) - orta; if (Math.Abs(e) < .5 * kenar || Math.Abs(e) > 1.6 * kenar || Math.Abs(o.y - r - yer) > .28 * R0 || D.Exists(k => Math.Abs(uz(k.c) - uz(o)) < .9 * R0 && (en(k.c) - orta) * e > 0) || yeni.Exists(k => Math.Abs(uz(k.c) - uz(o)) < .9 * R0 && (en(k.c) - orta) * e > 0)) continue;
                    if (say >= EKN - 4) break; int u = 0; double en_ = 1e18; for (int w = 0; w < 4; w++) { double m = Math.Abs(uz(c[w]) - uz(o)) + ((en(c[w]) - orta) * e > 0 ? 0 : 1e9); if (m < en_) { en_ = m; u = w; } } yeni.Add(new Dingil { c = o, r = r, id = EK0 + say++, ust = u }); ekUst.Add(u);
                }
                if (yeni.Count > 0)
                {
                    foreach (KeyValuePair<int, Ada> q in ad) foreach (Dingil k in yeni) { V3 o = q.Value.Orta - k.c, y = q.Value.Yari; if (Math.Sqrt(o.y * o.y + uz(o) * uz(o)) + Math.Max(y.y, uz(y)) < 1.08 * k.r && Math.Abs(en(o)) < .9 * k.r && en(y) < .95 * k.r) { ver[q.Key] = k.id; break; } }
                    for (int i = 0; i < parca.Count; i++) { int id; if (parca[i] < 13 && ver.TryGetValue(kok[i], out id)) { parca[i] = id; durum[i] = 0; } } uyari.Add((yeni.Count + 4) + " tekerin hepsi dönecek şekilde ayrıldı.");
                }
            }
            if (say > 0) MalzemeAyir();
        }

        /// <summary>Olcek ve yon duzeldikten sonra: cok aksli kosede fizik tekeri dingillerin ortasina gecer, gorunen tekerler tek tek doner.</summary>
        void DingilKur()
        {
            if (ekUst.Count == 0) return; List<int> ust = new List<int>(); List<V3> yer = new List<V3>(); List<double> rl = new List<double>();
            for (int e = 0; e < ekUst.Count; e++) { V3 a, b; Kutu(EK0 + e, out a, out b); V3 h = (b - a) * .5; if (a.x > 1e8) { a = b = new V3(); h = new V3(.1, .3, .3); } V3 o = (a + b) * .5; int w = 0; double en = 1e9; for (int k = 0; k < 4; k++) { double m = Math.Abs(tekerYer[k].z - o.z) + (tekerYer[k].x * o.x > 0 ? 0 : 1e6); if (m < en) { en = m; w = k; } } ust.Add(w); yer.Add(o); rl.Add(Math.Max(.1, Math.Min(h.y, h.z))); }
            for (int w = 0; w < 4; w++)
            {
                if (!ust.Contains(w)) continue; double z = tekerYer[w].z; int n = 1; for (int e = 0; e < yer.Count; e++) if (ust[e] == w) { z += yer[e].z; n++; }
                int id = EK0 + ust.Count; ust.Add(w); yer.Add(tekerYer[w]); rl.Add(tekerR[w]); for (int i = 0; i < parca.Count; i++) if (parca[i] == 13 + w) parca[i] = id; tekerYer[w] = new V3(tekerYer[w].x, tekerYer[w].y, z / n);
            }
            for (int e = 0; e < ust.Count; e++) ekTeker.Add(new EkTeker { ust = ust[e], yer = yer[e], r = rl[e] });
            double oz = (tekerYer[0].z + tekerYer[1].z + tekerYer[2].z + tekerYer[3].z) * .25; for (int i = 0; i < P.Count; i += 3) P[i + 2] -= (float)oz; for (int w = 0; w < 4; w++) tekerYer[w] = tekerYer[w] - new V3(0, 0, oz); for (int e = 0; e < ekTeker.Count; e++) { EkTeker q = ekTeker[e]; q.yer = q.yer - new V3(0, 0, oz); ekTeker[e] = q; }
        }

        /// <summary>d_ parcalarini ayri bir modele alir: dorse kendi iskeleti olan ikinci arac olur.</summary>
        void DorseAl()
        {
            bool var_ = false; foreach (int p in parca) if (p == DORSE || p == DTEKER) { var_ = true; break; } if (!var_) return;
            string neden = null; ModOku t = new ModOku(); t.resim.AddRange(resim); t.ayarJson = ayarJson; Dictionary<int, int> yeni = new Dictionary<int, int>();
            foreach (ModMalzeme m in malzeme)
            {
                List<int> kal = new List<int>(), git = new List<int>(); for (int i = 0; i < m.ucgen.Count; i += 3)
                {
                    int id = parca[m.ucgen[i]]; if (id != DORSE && id != DTEKER) { kal.Add(m.ucgen[i]); kal.Add(m.ucgen[i + 1]); kal.Add(m.ucgen[i + 2]); continue; }
                    for (int j = 0; j < 3; j++) { int v = m.ucgen[i + j], y; if (!yeni.TryGetValue(v, out y)) { yeni[v] = y = t.parca.Count; for (int c = 0; c < 3; c++) { t.P.Add(P[v * 3 + c]); t.N.Add(N[v * 3 + c]); } t.U.Add(U[v * 2]); t.U.Add(U[v * 2 + 1]); t.parca.Add(parca[v] == DTEKER ? 13 : 0); t.durum.Add(0); } git.Add(y); }
                }
                if (git.Count > 0) { m.ucgen = kal; t.malzeme.Add(new ModMalzeme { tur = m.tur == 8 ? 0 : m.tur, renk = m.renk, isima = m.isima, metal = m.metal, puruz = m.puruz, kesik = m.kesik, resim = m.resim, mrResim = m.mrResim, ucgen = git }); }
            }
            // tekerler: yere basan yuvarlak adalar
            bool adli = t.parca.Contains(13); int[] kok; Dictionary<int, Ada> ad = t.Adalar(i => !adli || t.parca[i] == 13, out kok); double rm = 0, r, g; List<Dingil> D = new List<Dingil>();
            foreach (Ada q in ad.Values) if (Yuvarlak(q, false, out r, out g) && r > .22 && r < .85 && g < .95 * r && q.a.y < .16 && Math.Abs(q.Orta.x) > .35) rm = Math.Max(rm, r);
            foreach (Ada q in ad.Values) if (rm > 0 && Yuvarlak(q, false, out r, out g) && r > .85 * rm && r < .85 && g < .95 * r && q.a.y < .16 && Math.Abs(q.Orta.x) > .35 && D.Count < EKN && !D.Exists(k => k.c.x * q.Orta.x > 0 && Math.Abs(k.c.z - q.Orta.z) < .9 * rm)) D.Add(new Dingil { c = q.Orta, r = r, id = EK0 + D.Count, ust = q.Orta.x > 0 ? 3 : 2 });
            if (!D.Exists(k => k.ust == 2) || !D.Exists(k => k.ust == 3)) neden = "dorsenin iki yanında teker bulunamadı"; double z0 = 0, x0 = 0, y0 = 0; foreach (Dingil k in D) { z0 += k.c.z / D.Count; x0 += Math.Abs(k.c.x) / D.Count; y0 += k.c.y / D.Count; }
            V3 da = new V3(1e9, 1e9, 1e9), db = -da; for (int i = 0; i < t.parca.Count; i++) { V3 q = t.Q(i); da = new V3(Math.Min(da.x, q.x), Math.Min(da.y, q.y), Math.Min(da.z, q.z)); db = new V3(Math.Max(db.x, q.x), Math.Max(db.y, q.y), Math.Max(db.z, q.z)); }
            if (pimKose >= 0) pim = Q(pimKose); else
            {   // pim: cekicinin arka aksinin ustunde, dorsenin tabaninda
                double pz = Math.Min((tekerYer[2].z + tekerYer[3].z) * .5 + .1, db.z - .3), py = 1e9; for (int i = 0; i < t.parca.Count; i++) { V3 q = t.Q(i); if (t.parca[i] == 0 && Math.Abs(q.z - pz) < 1.2 && Math.Abs(q.x) < 1.3 && q.y > tekerYer[2].y) py = Math.Min(py, q.y); } pim = new V3(0, py < 3 ? py : tekerYer[2].y * 2 + .15, pz);
            }
            if (neden == null && pim.z - z0 < 1.8) neden = "bağlantı noktası (d_pim) dorsenin tekerlerine çok yakın";
            if (neden != null)
            {
                uyari.Add("Dorse ayrılamadı: " + neden + ". Çekiciye yapışık kaldı."); int bas = parca.Count; P.AddRange(t.P); N.AddRange(t.N); U.AddRange(t.U); foreach (int p in t.parca) { parca.Add(0); durum.Add(0); } int ro = 0;
                foreach (ModMalzeme m in t.malzeme) { m.ucgen = m.ucgen.ConvertAll(i => i + bas); malzeme.Add(m); ro++; } return;
            }
            Dictionary<int, int> ver = new Dictionary<int, int>(); foreach (KeyValuePair<int, Ada> q in ad) foreach (Dingil k in D) { V3 o = q.Value.Orta - k.c, y = q.Value.Yari; if (Math.Sqrt(o.y * o.y + o.z * o.z) + Math.Max(y.y, y.z) < 1.08 * k.r && Math.Abs(o.x) < 1.1 * k.r && y.x < 1.1 * k.r) { ver[q.Key] = k.id; break; } }
            for (int i = 0; i < t.parca.Count; i++) { int id; t.parca[i] = ver.TryGetValue(kok[i], out id) ? id : 0; } t.MalzemeAyir();
            dorseZ = (pim.z + z0) * .5; for (int i = 0; i < t.P.Count; i += 3) t.P[i + 2] -= (float)dorseZ;
            for (int w = 0; w < 4; w++) { t.tekerYer[w] = new V3(w % 2 == 0 ? -x0 : x0, y0, (w < 2 ? pim.z : z0) - dorseZ); t.tekerR[w] = rm; t.tekerG[w] = M.Clamp(rm * .5, .1, .4); }
            foreach (Dingil k in D) t.ekTeker.Add(new EkTeker { ust = k.ust, yer = k.c - new V3(0, 0, dorseZ), r = k.r }); t.Bol(); dorse = t;
        }
    }
}
