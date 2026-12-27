using System;
using System.Collections.Generic;
using System.Text;

namespace Ceyobeam.Cekirdek
{
    public class ModMalzeme
    {
        public int tur;                                   // 0 dis yuzey, 6 cam, 7 far, 8 teker, 10 ic mekan, 11 motor, 12 stop
        public double[] renk = { 1, 1, 1, 1 }, isima = { 0, 0, 0 };
        public double metal = 0, puruz = .5, kesik = 0; public int resim = -1, mrResim = -1;
        public List<int> ucgen = new List<int>();
    }

    /// <summary>.cybem (uzantisi degistirilmis GLB / glTF 2.0) okur; parcalari tanir, yonunu, birimini ve yerini duzeltir.</summary>
    public partial class ModOku
    {
        public const int ENCOK_BAYT = 100 * 1024 * 1024, ENCOK_UCGEN = 400000;
        public readonly List<float> P = new List<float>(), N = new List<float>(), U = new List<float>();
        public readonly List<int> parca = new List<int>(), durum = new List<int>();     // kose basina
        public readonly List<ModMalzeme> malzeme = new List<ModMalzeme>();
        public readonly List<byte[]> resim = new List<byte[]>();
        public readonly List<string> uyari = new List<string>();
        public readonly V3[] tekerYer = new V3[4]; public readonly double[] tekerR = new double[4], tekerG = new double[4];
        public MotorModel motor; readonly List<string> motorAd = new List<string>(); readonly List<int> motorKok = new List<int>(); const int MOTOR0 = 60;      // m_ parcalari: parca numarasi 60'tan baslar
        public object ayarJson; public string yapan; public Ses ses;
        object kok; byte[] bin; readonly Dictionary<long, int> malNo = new Dictionary<long, int>(); readonly HashSet<string> bilinmeyen = new HashSet<string>();

        static readonly string[] TekerAd = { "teker_sol_on", "teker_sag_on", "teker_sol_arka", "teker_sag_arka" };

        readonly byte[] yedek; readonly bool ham;
        /// <summary>yedekTeker: Bavara tekerinin GLB'si; modun tekeri onarilamayacak kadar bozuksa yerine takilir.</summary>
        public ModOku(byte[] d, byte[] yedekTeker = null, bool hamOku = false)
        {
            yedek = yedekTeker; ham = hamOku;
            if (d == null || d.Length < 20) throw new ModHata("Dosya boş ya da yarım inmiş.");
            if (d.Length > ENCOK_BAYT) throw new ModHata("Dosya çok büyük (" + d.Length / 1048576 + " MB). En çok 100 MB olabilir.");
            if (d[0] == 'P' && d[1] == 'K') throw new ModHata("Bu bir zip dosyası. İçindeki .cybem dosyasını seç.");
            if (d[0] != 'g' || d[1] != 'l' || d[2] != 'T' || d[3] != 'F') throw new ModHata("Bu gerçek bir .cybem değil: içi GLB olmalı. Yapay zekâya \"GLB olarak kaydet, uzantısını .cybem yap\" de.");
            if (BitConverter.ToInt32(d, 4) != 2) throw new ModHata("GLB sürümü eski. glTF 2.0 olmalı.");
            try
            {
                int o = 12; string js = null;
                while (o + 8 <= d.Length)
                {
                    int n = BitConverter.ToInt32(d, o), t = BitConverter.ToInt32(d, o + 4); o += 8; if (n < 0 || o + n > d.Length) throw new ModHata("Dosya yarım inmiş. Tekrar indir.");
                    if (t == 0x4E4F534A && js == null) js = Encoding.UTF8.GetString(d, o, n); else if (t == 0x004E4942 && bin == null) { bin = new byte[n]; Buffer.BlockCopy(d, o, bin, 0, n); }
                    o += n;
                }
                if (js == null || bin == null) throw new ModHata("Dosyanın içi boş: model verisi yok.");
                kok = Json.Oku(js); Cevir(); SesOku();
            }
            catch (ModHata) { throw; }
            catch (Exception e) { throw new ModHata("Dosya bozuk, okunamadı (" + e.GetType().Name + "). Yapay zekâya kontrol.py çalıştırmasını söyle."); }
            if (ham) return; Duzenle(); Bol();
        }

        /// <summary>asset.extras.ceyobeam_ses = { bufferView, devir }. Ses bozuksa araba yine acilir, oyunun kendi motor sesi calar.</summary>
        void SesOku()
        {
            object s = Json.Nesne(Json.Nesne(Json.Nesne(kok, "asset"), "extras"), "ceyobeam_ses"); if (s == null) return;
            try { object v = Json.Liste(kok, "bufferViews")[Json.Tam(s, "bufferView", -1)]; byte[] w = new byte[Json.Tam(v, "byteLength", 0)]; Buffer.BlockCopy(bin, Json.Tam(v, "byteOffset", 0), w, 0, w.Length); ses = Ses.Oku(w, Json.Sayi(s, "devir", 3000)); }
            catch (ModHata e) { uyari.Add(e.Message + " Oyunun kendi sesi kullanılıyor."); }
            catch (Exception) { uyari.Add("Motor sesi okunamadı, oyunun kendi sesi kullanılıyor."); }
        }

        // ------------------------------------------------------------ glTF
        void Cevir()
        {
            foreach (object e in Json.Liste(kok, "extensionsRequired"))
            {
                string s = e as string ?? ""; if (s.Contains("draco") || s.Contains("meshopt")) throw new ModHata("Model sıkıştırılmış (" + s + "). Yapay zekâya \"sıkıştırmasız kaydet\" de.");
                if (s.Contains("basisu") || s.Contains("webp") || s.Contains("avif")) throw new ModHata("Dokular " + s + " biçiminde. Yapay zekâya \"dokuları PNG ya da JPG yap\" de.");
            }
            ayarJson = Json.Nesne(Json.Nesne(Json.Nesne(kok, "asset"), "extras"), "ceyobeam"); yapan = Json.Yazi(Json.Nesne(kok, "asset"), "copyright");
            foreach (object im in Json.Liste(kok, "images"))
            {
                byte[] r = null; int bv = Json.Tam(im, "bufferView", -1); string uri = Json.Yazi(im, "uri");
                if (bv >= 0) { object v = Json.Liste(kok, "bufferViews")[bv]; r = new byte[Json.Tam(v, "byteLength", 0)]; Buffer.BlockCopy(bin, Json.Tam(v, "byteOffset", 0), r, 0, r.Length); }
                else if (uri != null && uri.StartsWith("data:")) r = Convert.FromBase64String(uri.Substring(uri.IndexOf(',') + 1)); else uyari.Add("Bir doku dosyanın içinde değil, düz renk kullanıldı.");
                resim.Add(r);
            }
            List<object> nodes = Json.Liste(kok, "nodes"), sahneler = Json.Liste(kok, "scenes"); double[] bir = { 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1 };
            List<object> kokler = sahneler.Count > 0 ? Json.Liste(sahneler[Math.Min(Math.Max(0, Json.Tam(kok, "scene", 0)), sahneler.Count - 1)], "nodes") : null;
            if (kokler == null || kokler.Count == 0)
            {
                HashSet<int> cocuk = new HashSet<int>(); foreach (object n in nodes) foreach (object c in Json.Liste(n, "children")) cocuk.Add((int)(double)c);
                kokler = new List<object>(); for (int i = 0; i < nodes.Count; i++) if (!cocuk.Contains(i)) kokler.Add((double)i);
            }
            foreach (object k in kokler) Gez(nodes, (int)(double)k, bir, null, 0);
            if (P.Count == 0) throw new ModHata("Dosyada hiç model yok.");
            if (bilinmeyen.Count > 0) { List<string> l = new List<string>(bilinmeyen); uyari.Add("Tanınmayan " + l.Count + " parça gövdeye eklendi: " + string.Join(", ", l.GetRange(0, Math.Min(4, l.Count)).ToArray())); }
        }

        static double[] Carp(double[] a, double[] b) { double[] c = new double[16]; for (int s = 0; s < 4; s++) for (int r = 0; r < 4; r++) for (int k = 0; k < 4; k++) c[s * 4 + r] += a[k * 4 + r] * b[s * 4 + k]; return c; }

        void Gez(List<object> nodes, int i, double[] ust, Isim.Parca? ustP, int d)
        {
            if (d > 100) throw new ModHata("Modelin parça ağacı bozuk."); object n = nodes[i]; double[] m = Json.Dizi(n, "matrix", 16);
            if (m == null)
            {
                double[] t = Json.Dizi(n, "translation", 3) ?? new double[3], q = Json.Dizi(n, "rotation", 4) ?? new double[] { 0, 0, 0, 1 }, s = Json.Dizi(n, "scale", 3) ?? new double[] { 1, 1, 1 }; double x = q[0], y = q[1], z = q[2], w = q[3];
                m = new[] { (1 - 2 * (y * y + z * z)) * s[0], 2 * (x * y + z * w) * s[0], 2 * (x * z - y * w) * s[0], 0, 2 * (x * y - z * w) * s[1], (1 - 2 * (x * x + z * z)) * s[1], 2 * (y * z + x * w) * s[1], 0, 2 * (x * z + y * w) * s[2], 2 * (y * z - x * w) * s[2], (1 - 2 * (x * x + y * y)) * s[2], 0, t[0], t[1], t[2], 1 };
            }
            m = Carp(ust, m); string ad = Json.Yazi(n, "name"); Isim.Parca p; Isim.Parca? kendi = ustP;
            string ma = MotorModel.Coz(ad); bool motorMu = ustP.HasValue && ustP.Value.id >= MOTOR0;
            if (ma != null) { int no = motorAd.IndexOf(ma); if (no < 0) { no = motorAd.Count; motorAd.Add(ma); motorKok.Add(P.Count / 3); Kose(-m[12], m[13], m[14], MOTOR0 + no); } kendi = new Isim.Parca { id = MOTOR0 + no, ad = ma }; motorMu = true; }
            int da_ = motorMu ? -1 : DorseAdi(ad); if (da_ == DPIM) { pimKose = P.Count / 3; Kose(-m[12], m[13], m[14], DPIM); } if (da_ >= 0) { kendi = new Isim.Parca { id = da_ == DPIM ? DORSE : da_, ad = "dorse" }; motorMu = true; } else if (ustP.HasValue && ustP.Value.id >= DORSE) motorMu = true;
            // 'govde' altindaki kapi gibi alt parcalar kendi adini kullanir; taninmayan ad ust parcaya ait sayilir
            if (!motorMu && Isim.Coz(ad, out p) && !(ustP.HasValue && ustP.Value.id >= 13)) kendi = p;
            int me = Json.Tam(n, "mesh", -1);
            if (me >= 0)
            {
                object mesh = Json.Liste(kok, "meshes")[me]; string mad = Json.Yazi(mesh, "name");
                if (!kendi.HasValue && Isim.Coz(mad, out p)) kendi = p; if (!kendi.HasValue && !string.IsNullOrEmpty(ad ?? mad)) bilinmeyen.Add(ad ?? mad);
                foreach (object pr in Json.Liste(mesh, "primitives")) Ekle(pr, m, kendi ?? new Isim.Parca { ad = "govde" });
            }
            foreach (object c in Json.Liste(n, "children")) Gez(nodes, (int)(double)c, m, kendi, d + 1);
        }

        /// <summary>Hicbir ucgenin kullanmadigi kose: parcanin merkezi butun dondurme ve olceklemelerden birlikte gecer.</summary>
        void Kose(double x, double y, double z, int id) { P.Add((float)x); P.Add((float)y); P.Add((float)z); N.Add(0); N.Add(1); N.Add(0); U.Add(0); U.Add(0); parca.Add(id); durum.Add(0); }

        /// <summary>m_ parcalarini arabanin govdesinden ayirir. Motor eksik ya da yanlissa araba yine acilir, hazir motor takilir.</summary>
        void MotorAl()
        {
            if (motorAd.Count > 0)
            {
                MotorModel mo = new MotorModel(); for (int i = 0; i < motorAd.Count; i++) mo.parca[motorAd[i]] = new MotorParca { ad = motorAd[i], kok = Q(motorKok[i]) };
                for (int k = malzeme.Count - 1; k >= 0; k--)
                {
                    ModMalzeme m = malzeme[k]; List<int> kal = new List<int>(); Dictionary<int, MotorParca.Dilim> dl = new Dictionary<int, MotorParca.Dilim>(); Dictionary<int, int> yeni = new Dictionary<int, int>();
                    for (int i = 0; i < m.ucgen.Count; i += 3)
                    {
                        int id = parca[m.ucgen[i]]; if (id < MOTOR0) { kal.Add(m.ucgen[i]); kal.Add(m.ucgen[i + 1]); kal.Add(m.ucgen[i + 2]); continue; }
                        MotorParca.Dilim d; if (!dl.TryGetValue(id, out d)) { dl[id] = d = new MotorParca.Dilim { mal = m }; mo.parca[motorAd[id - MOTOR0]].dilim.Add(d); }
                        for (int j = 0; j < 3; j++) { int v = m.ucgen[i + j], y; if (!yeni.TryGetValue(v, out y)) { yeni[v] = y = d.p.Count / 3; for (int c = 0; c < 3; c++) { d.p.Add(P[v * 3 + c]); d.n.Add(N[v * 3 + c]); } } d.t.Add(y); }
                    }
                    m.ucgen = kal;
                }
                foreach (string s in motorAd) if (mo.parca[s].dilim.Count == 0) mo.parca.Remove(s);
                for (int i = 0; i < parca.Count; i++) if (parca[i] >= MOTOR0) { parca[i] = 0; durum[i] = 0; }
                string neden = mo.parca.Count == 0 ? "boş" : mo.Kur(); if (neden == null) { motor = mo; return; } uyari.Add("Modun motoru takılamadı (" + neden + "). Hazır motor kullanılıyor.");
            }
            // eski modlar: duran motor modeli arkadaysa hazir motor da oraya konur
            V3 a = new V3(1e9, 1e9, 1e9), b = -a; int say = 0; foreach (ModMalzeme m in malzeme) if (m.tur == 11) foreach (int i in m.ucgen) { V3 q = Q(i); say++; a = new V3(Math.Min(a.x, q.x), Math.Min(a.y, q.y), Math.Min(a.z, q.z)); b = new V3(Math.Max(b.x, q.x), Math.Max(b.y, q.y), Math.Max(b.z, q.z)); }
            V3 o = (a + b) * .5; if (say < 600 || o.z > -.3 || b.z - a.z > 1.6) return;
            double by = M.Clamp(Math.Min((b.z - a.z) / .80, (b.y - a.y) / .56), .55, 1.1); motor = new MotorModel { arkada = true, ters = true, boy = by, krank = new V3(0, a.y + .16 * by, o.z) };
        }

        float[] Oku(int no, int bek)
        {
            object a = Json.Liste(kok, "accessors")[no]; int n = Json.Tam(a, "count", 0), ct = Json.Tam(a, "componentType", 5126), bv = Json.Tam(a, "bufferView", -1); string t = Json.Yazi(a, "type"); int k = t == "SCALAR" ? 1 : t == "VEC2" ? 2 : t == "VEC3" ? 3 : 4;
            object nz; Dictionary<string, object> ad = Json.Nesne(a); bool norm = ad.TryGetValue("normalized", out nz) && nz is bool && (bool)nz; float[] r = new float[n * bek]; if (bv < 0) return r;
            object v = Json.Liste(kok, "bufferViews")[bv]; int o = Json.Tam(v, "byteOffset", 0) + Json.Tam(a, "byteOffset", 0), b = ct == 5120 || ct == 5121 ? 1 : ct == 5122 || ct == 5123 ? 2 : 4, adim = Json.Tam(v, "byteStride", 0); if (adim == 0) adim = b * k;
            if (Json.Tam(v, "buffer", 0) != 0 || (long)o + (long)adim * (n - 1) + b * k > bin.Length) throw new ModHata("Dosyanın verisi eksik. Bütün veriler tek GLB içinde olmalı.");
            for (int i = 0; i < n; i++) for (int j = 0; j < Math.Min(k, bek); j++)
                {
                    int q = o + i * adim + j * b; float f;
                    switch (ct) { case 5126: f = BitConverter.ToSingle(bin, q); break; case 5120: f = (sbyte)bin[q]; if (norm) f = Math.Max(f / 127f, -1); break; case 5121: f = bin[q]; if (norm) f /= 255f; break; case 5122: f = BitConverter.ToInt16(bin, q); if (norm) f = Math.Max(f / 32767f, -1); break; case 5123: f = BitConverter.ToUInt16(bin, q); if (norm) f /= 65535f; break; default: f = BitConverter.ToUInt32(bin, q); break; }
                    if (float.IsNaN(f) || float.IsInfinity(f)) f = 0; r[i * bek + j] = f;
                }
            return r;
        }
        int[] OkuTam(int no)
        {
            object a = Json.Liste(kok, "accessors")[no], v = Json.Liste(kok, "bufferViews")[Json.Tam(a, "bufferView", 0)]; int n = Json.Tam(a, "count", 0), ct = Json.Tam(a, "componentType", 5125), o = Json.Tam(v, "byteOffset", 0) + Json.Tam(a, "byteOffset", 0), b = ct == 5121 ? 1 : ct == 5123 ? 2 : 4; int[] r = new int[n];
            for (int i = 0; i < n; i++) r[i] = b == 1 ? bin[o + i] : b == 2 ? BitConverter.ToUInt16(bin, o + i * 2) : BitConverter.ToInt32(bin, o + i * 4); return r;
        }

        int Malzeme(int no, int tur, out int uvSet, out double[] uvD)
        {
            uvSet = 0; uvD = null; List<object> ml = Json.Liste(kok, "materials"); object g = no >= 0 && no < ml.Count ? ml[no] : null, pbr = Json.Nesne(g, "pbrMetallicRoughness"), uz = Json.Nesne(g, "extensions"), sg = Json.Nesne(uz, "KHR_materials_pbrSpecularGlossiness"); object bt = Json.Nesne(pbr, "baseColorTexture"); double[] c = Json.Dizi(pbr, "baseColorFactor", 4);
            if (pbr == null && sg != null) { bt = Json.Nesne(sg, "diffuseTexture"); c = Json.Dizi(sg, "diffuseFactor", 4); }
            c = c ?? new double[] { 1, 1, 1, 1 }; string al = Json.Yazi(g, "alphaMode"); double gec = Json.Sayi(Json.Nesne(uz, "KHR_materials_transmission"), "transmissionFactor", 0);
            if (tur == 0 && (al == "BLEND" && c[3] < .92 || gec > .3)) tur = 6;       // adi konmamis cam
            if (bt != null) { uvSet = Json.Tam(bt, "texCoord", 0); object tt = Json.Nesne(Json.Nesne(bt, "extensions"), "KHR_texture_transform"); if (tt != null) { double[] of = Json.Dizi(tt, "offset", 2) ?? new double[2], sc = Json.Dizi(tt, "scale", 2) ?? new double[] { 1, 1 }; uvD = new[] { of[0], of[1], sc[0], sc[1], Json.Sayi(tt, "rotation", 0) }; uvSet = Json.Tam(tt, "texCoord", uvSet); } }
            long an = (long)(no + 1) * 100 + tur; int s; if (malNo.TryGetValue(an, out s)) return s;
            ModMalzeme m = new ModMalzeme { tur = tur, renk = c, metal = Json.Sayi(pbr, "metallicFactor", pbr == null ? 0 : 1), puruz = Json.Sayi(pbr, "roughnessFactor", pbr == null ? .5 : 1), isima = Json.Dizi(g, "emissiveFactor", 3) ?? new double[3], kesik = al == "MASK" ? Json.Sayi(g, "alphaCutoff", .5) : al == "BLEND" && tur != 6 ? .4 : 0 };
            m.resim = Resim(bt); m.mrResim = Resim(Json.Nesne(pbr, "metallicRoughnessTexture")); if (Json.Nesne(g, "emissiveTexture") != null) m.isima = new double[3];
            malzeme.Add(m); malNo[an] = malzeme.Count - 1; return malzeme.Count - 1;
        }
        int Resim(object t) { if (t == null) return -1; int i = Json.Tam(t, "index", -1); List<object> l = Json.Liste(kok, "textures"); if (i < 0 || i >= l.Count) return -1; int r = Json.Tam(l[i], "source", -1); return r >= 0 && r < resim.Count && resim[r] != null ? r : -1; }

        void Ekle(object pr, double[] m, Isim.Parca p)
        {
            int mod = Json.Tam(pr, "mode", 4); if (mod < 4) return; object at = Json.Nesne(pr, "attributes"); int ap = Json.Tam(at, "POSITION", -1); if (ap < 0) return;
            if (Json.Nesne(Json.Nesne(pr, "extensions"), "KHR_draco_mesh_compression") != null && Json.Tam(Json.Liste(kok, "accessors")[ap], "bufferView", -1) < 0) throw new ModHata("Model Draco ile sıkıştırılmış. Yapay zekâya \"sıkıştırmasız kaydet\" de.");
            int us; double[] ud; int mn = Malzeme(Json.Tam(pr, "material", -1), p.id == DORSE ? 0 : p.id >= 13 ? 8 : p.tur, out us, out ud); float[] v = Oku(ap, 3); int n = v.Length / 3, an = Json.Tam(at, "NORMAL", -1), au = Json.Tam(at, "TEXCOORD_" + us, -1), ai = Json.Tam(pr, "indices", -1);
            float[] nr = an >= 0 ? Oku(an, 3) : null, uv = au >= 0 ? Oku(au, 2) : new float[n * 2]; int[] ix; if (ai >= 0) ix = OkuTam(ai); else { ix = new int[n]; for (int i = 0; i < n; i++) ix[i] = i; }
            int bas = P.Count / 3; double[] a = m;
            double c00 = a[5] * a[10] - a[6] * a[9], c01 = a[6] * a[8] - a[4] * a[10], c02 = a[4] * a[9] - a[5] * a[8], c10 = a[2] * a[9] - a[1] * a[10], c11 = a[0] * a[10] - a[2] * a[8], c12 = a[1] * a[8] - a[0] * a[9], c20 = a[1] * a[6] - a[2] * a[5], c21 = a[2] * a[4] - a[0] * a[6], c22 = a[0] * a[5] - a[1] * a[4]; bool ters = a[0] * c00 + a[1] * c01 + a[2] * c02 < 0;
            for (int i = 0; i < n; i++)
            {   // glTF: +X sol. Oyun: +x sag.
                double x = v[i * 3], y = v[i * 3 + 1], z = v[i * 3 + 2]; P.Add((float)-(a[0] * x + a[4] * y + a[8] * z + a[12])); P.Add((float)(a[1] * x + a[5] * y + a[9] * z + a[13])); P.Add((float)(a[2] * x + a[6] * y + a[10] * z + a[14]));
                if (nr != null) { x = nr[i * 3]; y = nr[i * 3 + 1]; z = nr[i * 3 + 2]; V3 q = new V3(-(c00 * x + c10 * y + c20 * z), c01 * x + c11 * y + c21 * z, c02 * x + c12 * y + c22 * z).Norm * (ters ? -1 : 1); N.Add((float)q.x); N.Add((float)q.y); N.Add((float)q.z); } else { N.Add(0); N.Add(0); N.Add(0); }
                double s = uv[i * 2], t = uv[i * 2 + 1]; if (ud != null) { double cs = Math.Cos(ud[4]), sn = Math.Sin(ud[4]), s2 = s * ud[2], t2 = t * ud[3]; s = cs * s2 + sn * t2 + ud[0]; t = -sn * s2 + cs * t2 + ud[1]; }
                U.Add((float)s); U.Add((float)(1 - t)); parca.Add(p.id); durum.Add(p.durum);
            }
            List<int> cik = malzeme[mn].ucgen; int adet = mod == 4 ? ix.Length / 3 : ix.Length - 2;
            for (int k = 0; k < adet; k++)
            {
                int i0, i1, i2; if (mod == 4) { i0 = ix[k * 3]; i1 = ix[k * 3 + 1]; i2 = ix[k * 3 + 2]; } else if (mod == 5) { i0 = ix[k]; i1 = ix[k + 1 + (k & 1)]; i2 = ix[k + 2 - (k & 1)]; } else { i0 = ix[0]; i1 = ix[k + 1]; i2 = ix[k + 2]; }
                if (i0 < 0 || i1 < 0 || i2 < 0 || i0 >= n || i1 >= n || i2 >= n) throw new ModHata("Modelin üçgenleri bozuk."); if (i0 == i1 || i1 == i2 || i0 == i2) continue;
                // x aynalandigi icin sarim da ters cevrilir
                if (!ters) { int g = i1; i1 = i2; i2 = g; } cik.Add(bas + i0); cik.Add(bas + i1); cik.Add(bas + i2);
                if (nr == null) { V3 A = Q(bas + i0), f = V3.Cross(Q(bas + i1) - A, Q(bas + i2) - A); foreach (int j in new[] { bas + i0, bas + i1, bas + i2 }) { N[j * 3] += (float)f.x; N[j * 3 + 1] += (float)f.y; N[j * 3 + 2] += (float)f.z; } }
            }
            if (nr == null) for (int i = bas; i < bas + n; i++) { V3 q = new V3(N[i * 3], N[i * 3 + 1], N[i * 3 + 2]).Norm; N[i * 3] = (float)q.x; N[i * 3 + 1] = (float)q.y; N[i * 3 + 2] = (float)q.z; }
            long top = 0; foreach (ModMalzeme q in malzeme) top += q.ucgen.Count / 3; if (top > ENCOK_UCGEN) throw new ModHata("Model çok ağır (" + ENCOK_UCGEN / 1000 + " bin üçgenden fazla). Yapay zekâya \"150 bin üçgenin altına düşür\" de.");
        }
        public V3 Q(int i) { return new V3(P[i * 3], P[i * 3 + 1], P[i * 3 + 2]); }

        // ------------------------------------------------------------ yon, birim, yer
        void Kutu(int id, out V3 a, out V3 b) { a = new V3(1e9, 1e9, 1e9); b = new V3(-1e9, -1e9, -1e9); foreach (ModMalzeme m in malzeme) foreach (int i in m.ucgen) if (parca[i] == id) { V3 q = Q(i); a = new V3(Math.Min(a.x, q.x), Math.Min(a.y, q.y), Math.Min(a.z, q.z)); b = new V3(Math.Max(b.x, q.x), Math.Max(b.y, q.y), Math.Max(b.z, q.z)); } }

        // ---- teker onarimi
        /// <summary>Baska parcada unutulmus lastik ya da janti bulup tekere verir; yoksa araba govdedeki lastigin ustune oturur ve gidemez.</summary>
        bool TekerTopla(V3[] c, V3[] a, V3[] b, bool[] var_)
        {
            V3 d = (c[0] + c[1] - c[2] - c[3]) * .5; bool xU = Math.Abs(d.x) > Math.Abs(d.z); double ding = d.Len; if (ding < 1e-6 || Math.Abs(d.y) > ding * .5) return false;
            Func<V3, double> uz = q => xU ? q.x : q.z, en = q => xU ? q.z : q.x; int n = parca.Count; int[] ust = new int[n]; for (int i = 0; i < n; i++) ust[i] = i;
            Func<int, int> bul = i => { while (ust[i] != i) { ust[i] = ust[ust[i]]; i = ust[i]; } return i; };
            bool[] ilgi = new bool[n]; double gen = ding * .17, iz = 20000 / ding; Dictionary<long, int> yer = new Dictionary<long, int>();
            for (int i = 0; i < n; i++) if (parca[i] < 13)
                {
                    V3 q = Q(i); for (int w = 0; w < 4 && !ilgi[i]; w++) ilgi[i] = Math.Abs(uz(q) - uz(c[w])) < gen && Math.Abs(q.y - c[w].y) < gen; if (!ilgi[i]) continue;
                    long k = ((long)Math.Round(q.x * iz) & 0x1FFFFF) << 42 | ((long)Math.Round(q.y * iz) & 0x1FFFFF) << 21 | ((long)Math.Round(q.z * iz) & 0x1FFFFF); int j; if (yer.TryGetValue(k, out j)) ust[bul(i)] = bul(j); else yer[k] = i;
                }
            List<int> dis = new List<int>(); foreach (ModMalzeme m in malzeme) for (int i = 0; i < m.ucgen.Count; i += 3) { int x = m.ucgen[i], y = m.ucgen[i + 1], z = m.ucgen[i + 2]; if (parca[x] >= 13) continue; if (ilgi[x] && ilgi[y] && ilgi[z]) { ust[bul(x)] = bul(y); ust[bul(y)] = bul(z); } else { if (ilgi[x]) dis.Add(x); if (ilgi[y]) dis.Add(y); if (ilgi[z]) dis.Add(z); } }
            HashSet<int> tasan = new HashSet<int>(); foreach (int i in dis) tasan.Add(bul(i)); Dictionary<int, V3[]> kt = new Dictionary<int, V3[]>();
            foreach (ModMalzeme m in malzeme) foreach (int i in m.ucgen) if (ilgi[i])
                    {
                        int k = bul(i); if (tasan.Contains(k)) continue; V3 q = Q(i); V3[] v; if (!kt.TryGetValue(k, out v)) kt[k] = v = new[] { q, q };
                        v[0] = new V3(Math.Min(v[0].x, q.x), Math.Min(v[0].y, q.y), Math.Min(v[0].z, q.z)); v[1] = new V3(Math.Max(v[1].x, q.x), Math.Max(v[1].y, q.y), Math.Max(v[1].z, q.z));
                    }
            Dictionary<int, int> ver = new Dictionary<int, int>();
            foreach (KeyValuePair<int, V3[]> e in kt)
            {
                V3 m = (e.Value[0] + e.Value[1]) * .5, h = (e.Value[1] - e.Value[0]) * .5; double r = Math.Max(h.y, uz(h)); if (r < ding * .025 || Math.Min(h.y, uz(h)) < .86 * r || en(h) > r * 1.1) continue;
                for (int w = 0; w < 4; w++) { V3 f = m - c[w]; double tw = en(b[w] - a[w]); if (Math.Abs(uz(f)) < .12 * r && Math.Abs(f.y) < .12 * r && Math.Abs(en(f)) < en(h) + tw * .5 + r * .1) { ver[e.Key] = w; break; } }
            }
            if (ver.Count == 0) return false; for (int i = 0; i < n; i++) if (ilgi[i]) { int w; if (ver.TryGetValue(bul(i), out w)) { parca[i] = 13 + w; durum[i] = 0; } }
            for (int k = malzeme.Count - 1; k >= 0; k--)
            {   // malzeme turu parcaya bagli
                ModMalzeme o = malzeme[k]; if (o.tur == 8) continue; List<int> kal = new List<int>(), git = new List<int>(); for (int i = 0; i < o.ucgen.Count; i += 3) { List<int> l = parca[o.ucgen[i]] >= 13 ? git : kal; l.Add(o.ucgen[i]); l.Add(o.ucgen[i + 1]); l.Add(o.ucgen[i + 2]); }
                if (git.Count > 0) { o.ucgen = kal; malzeme.Add(new ModMalzeme { tur = 8, renk = o.renk, isima = o.isima, metal = o.metal, puruz = o.puruz, kesik = o.kesik, resim = o.resim, mrResim = o.mrResim, ucgen = git }); }
            }
            return true;
        }

        /// <summary>Direksiyonu kirik ya da yana yatik cizilmis tekeri kendi merkezinde dik ve duz konuma cevirir (araba +Z'ye bakarken). Aciyi dondurur.</summary>
        double Dogrult(int w, V3 c)
        {
            V3 a, b; Kutu(13 + w, out a, out b); double R = Math.Max(b.y - a.y, b.z - a.z) * .5, W = 0; V3 o = new V3(); double[,] K = new double[3, 3];
            for (int tur = 0; tur < 2; tur++)
            {
                foreach (ModMalzeme m in malzeme) for (int i = 0; i < m.ucgen.Count; i += 3)
                    {
                        if (parca[m.ucgen[i]] != 13 + w) continue; V3 p = Q(m.ucgen[i]), q = Q(m.ucgen[i + 1]), r = Q(m.ucgen[i + 2]), t = (p + q + r) * (1 / 3.0); if ((t - c).Len < .8 * R) continue; double al = V3.Cross(q - p, r - p).Len;      // yalniz lastik: simetrik
                        if (tur == 0) { W += al; o = o + t * al; } else { double[] f = { t.x - o.x, t.y - o.y, t.z - o.z }; for (int x = 0; x < 3; x++) for (int y = 0; y < 3; y++) K[x, y] += f[x] * f[y] * al; }
                    }
                if (tur == 0) { if (W < 1e-12) return 0; o = o * (1 / W); }
            }
            // en kucuk yayilim ekseni = donme ekseni: (iz*I - K) ile kuvvet yinelemesi
            double tr = K[0, 0] + K[1, 1] + K[2, 2]; V3 e = new V3(1, .01, .02); for (int k = 0; k < 200; k++) e = new V3((tr - K[0, 0]) * e.x - K[0, 1] * e.y - K[0, 2] * e.z, -K[1, 0] * e.x + (tr - K[1, 1]) * e.y - K[1, 2] * e.z, -K[2, 0] * e.x - K[2, 1] * e.y + (tr - K[2, 2]) * e.z).Norm;
            if (e.x < 0) e = -e; double aci = Math.Acos(M.Clamp(e.x, -1, 1)) * 57.29578; if (aci < 1 || aci > 55) return 0;
            V3 v = V3.Cross(e, new V3(1, 0, 0)); double g = 1 / (1 + e.x); Func<V3, V3> don = q => q + V3.Cross(v, q) + V3.Cross(v, V3.Cross(v, q)) * g;
            for (int i = 0; i < parca.Count; i++) if (parca[i] == 13 + w || parca[i] == 17 + w)
                { V3 q = don(Q(i) - c) + c, n = don(new V3(N[i * 3], N[i * 3 + 1], N[i * 3 + 2])); P[i * 3] = (float)q.x; P[i * 3 + 1] = (float)q.y; P[i * 3 + 2] = (float)q.z; N[i * 3] = (float)n.x; N[i * 3 + 1] = (float)n.y; N[i * 3 + 2] = (float)n.z; }
            return aci;
        }

        void YedekTak(int w, V3 c, double R, double G)
        {
            foreach (ModMalzeme m in malzeme) { List<int> k = new List<int>(); for (int i = 0; i < m.ucgen.Count; i += 3) { int p = parca[m.ucgen[i]]; if (p != 13 + w && p != 17 + w) { k.Add(m.ucgen[i]); k.Add(m.ucgen[i + 1]); k.Add(m.ucgen[i + 2]); } } m.ucgen = k; }
            ModOku t = new ModOku(yedek, null, true); V3 h = new V3(); for (int i = 0; i < t.parca.Count; i++) { V3 q = t.Q(i); h = new V3(Math.Max(h.x, Math.Abs(q.x)), Math.Max(h.y, Math.Abs(q.y)), Math.Max(h.z, Math.Abs(q.z))); }
            bool sag = w % 2 == 1; double sx = G / h.x * (sag ? -1 : 1), sy = R / h.y, sz = R / h.z; int bas = parca.Count, r0 = resim.Count; resim.AddRange(t.resim);
            for (int i = 0; i < t.parca.Count; i++) { P.Add((float)(t.P[i * 3] * sx + c.x)); P.Add((float)(t.P[i * 3 + 1] * sy + c.y)); P.Add((float)(t.P[i * 3 + 2] * sz + c.z)); V3 n = new V3(t.N[i * 3] / sx, t.N[i * 3 + 1] / sy, t.N[i * 3 + 2] / sz).Norm; N.Add((float)n.x); N.Add((float)n.y); N.Add((float)n.z); U.Add(t.U[i * 2]); U.Add(t.U[i * 2 + 1]); parca.Add(13 + w); durum.Add(0); }
            foreach (ModMalzeme m in t.malzeme) { ModMalzeme y = new ModMalzeme { tur = 8, renk = m.renk, metal = m.metal, puruz = m.puruz, resim = m.resim >= 0 ? m.resim + r0 : -1 }; for (int i = 0; i < m.ucgen.Count; i += 3) { y.ucgen.Add(m.ucgen[i] + bas); y.ucgen.Add(m.ucgen[i + (sag ? 2 : 1)] + bas); y.ucgen.Add(m.ucgen[i + (sag ? 1 : 2)] + bas); } malzeme.Add(y); }
        }

        void Duzenle()
        {
            DingilBol();
            V3[] a = new V3[4], b = new V3[4], c = new V3[4]; string eksik = ""; bool[] yok = new bool[4]; int ys = 0; Action olc = () => { for (int w = 0; w < 4; w++) if (!yok[w]) { Kutu(13 + w, out a[w], out b[w]); c[w] = (a[w] + b[w]) * .5; } };
            for (int w = 0; w < 4; w++) { Kutu(13 + w, out a[w], out b[w]); if (a[w].x > 1e8) { yok[w] = true; ys++; eksik += (eksik == "" ? "" : ", ") + TekerAd[w]; } c[w] = (a[w] + b[w]) * .5; }
            if (yok[0] && yok[1] || yok[2] && yok[3] || ys > 0 && yedek == null) throw new ModHata("Eksik parça: " + eksik + ". Yapay zekâya bu isimleri harfi harfine vermesini söyle.");
            // eksik tekerin yeri karsi tarafin aynasidir
            if (ys > 0) { V3 ga0, gb0; Kutu(0, out ga0, out gb0); V3 go = (ga0 + gb0) * .5, u = (yok[0] ? c[1] : c[0]) - (yok[2] ? c[3] : c[2]); bool xU = Math.Abs(u.x) > Math.Abs(u.z); for (int w = 0; w < 4; w++) if (yok[w]) { int o = w ^ 1; V3 q = c[o]; c[w] = xU ? new V3(q.x, q.y, 2 * go.z - q.z) : new V3(2 * go.x - q.x, q.y, q.z); V3 h = (b[o] - a[o]) * .5; a[w] = c[w] - h; b[w] = c[w] + h; } }
            if (TekerTopla(c, a, b, yok)) { uyari.Add("Tekerden ayrı kalmış jant/lastik tekere takıldı."); olc(); }
            V3 on = (c[0] + c[1]) * .5, ar = (c[2] + c[3]) * .5, d = on - ar; double ax = Math.Abs(d.x), ay = Math.Abs(d.y), az = Math.Abs(d.z);
            if (d.Len < 1e-6) throw new ModHata("Ön ve arka tekerler aynı yerde duruyor."); if (ay > ax && ay > az) throw new ModHata("Model dik duruyor. Yapay zekâya \"yukarısı +Y, önü +Z olsun\" de.");
            // on taraf +Z'ye
            double cs, sn; if (az >= ax) { cs = d.z > 0 ? 1 : -1; sn = 0; } else { cs = 0; sn = d.x > 0 ? -1 : 1; }
            if (cs != 1)
            {
                for (int i = 0; i < P.Count; i += 3) { double x = P[i], z = P[i + 2]; P[i] = (float)(x * cs + z * sn); P[i + 2] = (float)(-x * sn + z * cs); x = N[i]; z = N[i + 2]; N[i] = (float)(x * cs + z * sn); N[i + 2] = (float)(-x * sn + z * cs); }
                uyari.Add("Araba ters yöne bakıyordu, düzeltildi."); for (int w = 0; w < 4; w++) if (yok[w]) { V3 h = (b[w] - a[w]) * .5; if (cs == 0) h = new V3(h.z, h.y, h.x); c[w] = new V3(c[w].x * cs + c[w].z * sn, c[w].y, -c[w].x * sn + c[w].z * cs); a[w] = c[w] - h; b[w] = c[w] + h; } olc();
            }
            double t0 = c[1].x - c[0].x, t1 = c[3].x - c[2].x, ding = (c[0].z + c[1].z - c[2].z - c[3].z) * .5;
            if (t0 * t1 <= 0 || Math.Abs(t0) < ding * .2 || Math.Abs(t1) < ding * .2) throw new ModHata("Teker isimleri karışmış: sol ve sağ tekerler doğru yerde değil.");
            if (t0 < 0)
            {
                for (int i = 0; i < parca.Count; i++) { int p = parca[i], s = durum[i]; Isim.Ayna(ref p, ref s); parca[i] = p; durum[i] = s; }
                for (int k = 0; k < 4; k += 2) { V3 g = a[k]; a[k] = a[k + 1]; a[k + 1] = g; g = b[k]; b[k] = b[k + 1]; b[k + 1] = g; g = c[k]; c[k] = c[k + 1]; c[k + 1] = g; bool q = yok[k]; yok[k] = yok[k + 1]; yok[k + 1] = q; } uyari.Add("Sol ile sağ karışmıştı, düzeltildi."); olc();
            }
            double enA = 0; for (int w = 0; w < 4; w++) if (!yok[w]) enA = Math.Max(enA, Dogrult(w, c[w])); if (enA > 4) uyari.Add("Yamuk duran tekerler düzeltildi."); olc();
            // onarilamayan teker: Bavara tekeri
            Func<int, bool> bozuk = w => { V3 h = (b[w] - a[w]) * .5; return Math.Max(h.y, h.z) > Math.Min(h.y, h.z) * 1.30 || h.x > Math.Max(h.y, h.z) * 1.05; };
            bool[] bz = new bool[4]; bool deg = false; for (int w = 0; w < 4; w++) bz[w] = yok[w] || bozuk(w);
            for (int k = 0; k < 4; k += 2) if (!bz[k] && !bz[k + 1]) { double r0 = b[k].y - a[k].y, r1 = b[k + 1].y - a[k + 1].y; if (Math.Abs(r0 - r1) > .12 * Math.Max(r0, r1)) bz[r0 < r1 ? k : k + 1] = true; }
            double yerY = 1e9; for (int w = 0; w < 4; w++) if (!bz[w]) yerY = Math.Min(yerY, a[w].y);
            double[] tr = new double[4], tg = new double[4]; for (int w = 0; w < 4; w++) { V3 h = (b[w] - a[w]) * .5; tr[w] = Math.Min(h.y, h.z); tg[w] = M.Clamp(h.x, tr[w] * .25, tr[w] * .6); }
            for (int w = 0; w < 4; w++) if (bz[w])
                {
                    if (yedek == null) throw new ModHata(TekerAd[w] + " yuvarlak değil: içinde tekerden başka parça var ya da iki teker birleşik.");
                    int o = w ^ 1, u = (w + 2) % 4, z = u ^ 1; int kay = !bz[o] ? o : !bz[u] ? u : !bz[z] ? z : -1; if (kay >= 0) { tr[w] = tr[kay]; tg[w] = tg[kay]; } double y0 = yerY < 1e8 ? yerY : a[w].y;
                    V3 m = !bz[o] ? new V3(-c[o].x + (c[(o + 2) % 4].x + c[u].x), c[o].y, c[o].z) : new V3(c[w].x, y0 + tr[w], c[w].z); if (!bz[o] && Math.Sign(m.x - c[o].x) != (w % 2 == 0 ? -1 : 1)) m = new V3(c[w].x, c[o].y, c[o].z);
                    YedekTak(w, m, tr[w], tg[w]); yok[w] = false; deg = true;
                }
            if (deg) { uyari.Add("Bozuk teker yerine Bavara tekeri takıldı."); olc(); }
            t0 = c[1].x - c[0].x; t1 = c[3].x - c[2].x; ding = (c[0].z + c[1].z - c[2].z - c[3].z) * .5;
            // birim: gercek arabada sag-sol teker arasi 1.2-2.1 m, dingil arasi 1.7-6.6 m
            double izi = (t0 + t1) * .5, Rm = 0, k_ = 0; for (int w = 0; w < 4; w++) Rm = Math.Max(Rm, (b[w].y - a[w].y) * .5);
            foreach (double q in new[] { 1, .01, .001, .0254, .3048, 100 }) { bool ing = q == .0254 || q == .3048 || q == 100; if (izi * q > (ing ? 1.3 : 1.15) && izi * q < (ing ? 2.1 : 2.3) && ding * q > 1.7 && ding * q < 6.6 && Rm * q > .2 && Rm * q < .66) { k_ = q; break; } }
            double k0 = k_ == 0 ? 1.55 / izi : k_; if (k0 != 1) uyari.Add("Araba gerçek boyuna getirildi.");
            double yer = 1e9; for (int w = 0; w < 4; w++) yer = Math.Min(yer, a[w].y); double ox = (c[0].x + c[1].x + c[2].x + c[3].x) * .25, oz = (c[0].z + c[1].z + c[2].z + c[3].z) * .25;
            for (int i = 0; i < P.Count; i += 3) { P[i] = (float)((P[i] - ox) * k0); P[i + 1] = (float)((P[i + 1] - yer) * k0); P[i + 2] = (float)((P[i + 2] - oz) * k0); }
            for (int w = 0; w < 4; w++) { V3 h = (b[w] - a[w]) * (.5 * k0); tekerR[w] = M.Clamp(Math.Min(h.y, h.z), .12, 1.3); tekerG[w] = M.Clamp(h.x, .04, .5); tekerYer[w] = new V3((c[w].x - ox) * k0, (c[w].y - yer) * k0, (c[w].z - oz) * k0); }
            DingilKur(); MotorAl(); DorseAl(); V3 ga, gb; Kutu(0, out ga, out gb); if (ga.x > 1e8) throw new ModHata("Eksik parça: govde."); double hub = (tekerYer[0].y + tekerYer[2].y) * .5; if (gb.y < hub) throw new ModHata("Araba baş aşağı duruyor. Yukarısı +Y olmalı.");
            // camlar: kapisi yoksa govdeye ait
            bool[] var_ = new bool[64]; for (int i = 0; i < parca.Count; i++) if (!(durum[i] >= 3 && durum[i] <= 6)) var_[parca[i]] = true;
            for (int i = 0; i < parca.Count; i++) if (durum[i] >= 3 && durum[i] <= 6 && !var_[parca[i]]) parca[i] = 0;
        }

        /// <summary>Buyuk ucgenleri boler; yoksa sac duz bir levha gibi kalir ve ezilme gorunmez. Ayni kenar iki tarafta da ayni yerden bolunur.</summary>
        void Bol()
        {
            const double EN = .24;
            for (int tur = 0; tur < 5; tur++)
            {
                bool oldu = false; long top = 0; foreach (ModMalzeme m in malzeme) top += m.ucgen.Count / 3; if (top > 220000) return;
                foreach (ModMalzeme m in malzeme)
                {
                    Dictionary<long, int> orta = new Dictionary<long, int>(); List<int> u = m.ucgen, y = new List<int>(u.Count); int[] v = new int[3], o = new int[3];
                    for (int i = 0; i < u.Count; i += 3)
                    {
                        if (parca[u[i]] >= 13) { y.Add(u[i]); y.Add(u[i + 1]); y.Add(u[i + 2]); continue; }
                        int say = 0; for (int k = 0; k < 3; k++) { v[k] = u[i + k]; o[k] = -1; } for (int k = 0; k < 3; k++) { int a = v[k], b = v[(k + 1) % 3]; if ((Q(a) - Q(b)).Len > EN) { o[k] = Orta(orta, a, b); say++; } }
                        if (say == 0) { y.Add(v[0]); y.Add(v[1]); y.Add(v[2]); continue; }
                        oldu = true;
                        if (say == 3) { E(y, v[0], o[0], o[2]); E(y, o[0], v[1], o[1]); E(y, o[2], o[1], v[2]); E(y, o[0], o[1], o[2]); }
                        else
                        {
                            int k = 0; if (say == 1) { while (o[k] < 0) k++; int A = v[k], B = v[(k + 1) % 3], C = v[(k + 2) % 3]; E(y, A, o[k], C); E(y, o[k], B, C); }
                            else { while (o[k] >= 0) k++; int A = v[k], B = v[(k + 1) % 3], C = v[(k + 2) % 3], bc = o[(k + 1) % 3], ca = o[(k + 2) % 3]; E(y, bc, C, ca); if ((Q(A) - Q(bc)).Len < (Q(B) - Q(ca)).Len) { E(y, A, B, bc); E(y, A, bc, ca); } else { E(y, A, B, ca); E(y, B, bc, ca); } }
                        }
                    }
                    m.ucgen = y;
                }
                if (!oldu) return;
            }
        }
        static void E(List<int> l, int a, int b, int c) { l.Add(a); l.Add(b); l.Add(c); }
        int Orta(Dictionary<long, int> s, int a, int b)
        {
            long k = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a; int r; if (s.TryGetValue(k, out r)) return r; r = P.Count / 3; if (a > b) { int g = a; a = b; b = g; }
            for (int j = 0; j < 3; j++) P.Add((P[a * 3 + j] + P[b * 3 + j]) * .5f); V3 n = new V3(N[a * 3] + N[b * 3], N[a * 3 + 1] + N[b * 3 + 1], N[a * 3 + 2] + N[b * 3 + 2]).Norm; N.Add((float)n.x); N.Add((float)n.y); N.Add((float)n.z);
            for (int j = 0; j < 2; j++) U.Add((U[a * 2 + j] + U[b * 2 + j]) * .5f); parca.Add(parca[a]); durum.Add(durum[a]); s[k] = r; return r;
        }
    }
}
