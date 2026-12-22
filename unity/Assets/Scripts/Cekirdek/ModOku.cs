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
    public class ModOku
    {
        public const int ENCOK_BAYT = 100 * 1024 * 1024, ENCOK_UCGEN = 400000;
        public readonly List<float> P = new List<float>(), N = new List<float>(), U = new List<float>();
        public readonly List<int> parca = new List<int>(), durum = new List<int>();     // kose basina
        public readonly List<ModMalzeme> malzeme = new List<ModMalzeme>();
        public readonly List<byte[]> resim = new List<byte[]>();
        public readonly List<string> uyari = new List<string>();
        public readonly V3[] tekerYer = new V3[4]; public readonly double[] tekerR = new double[4], tekerG = new double[4];
        public object ayarJson; public string yapan; public Ses ses;
        object kok; byte[] bin; readonly Dictionary<long, int> malNo = new Dictionary<long, int>(); readonly HashSet<string> bilinmeyen = new HashSet<string>();

        static readonly string[] TekerAd = { "teker_sol_on", "teker_sag_on", "teker_sol_arka", "teker_sag_arka" };

        public ModOku(byte[] d)
        {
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
            Duzenle(); Bol();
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
            // 'govde' altindaki kapi gibi alt parcalar kendi adini kullanir; taninmayan ad ust parcaya ait sayilir
            if (Isim.Coz(ad, out p) && !(ustP.HasValue && ustP.Value.id >= 13)) kendi = p;
            int me = Json.Tam(n, "mesh", -1);
            if (me >= 0)
            {
                object mesh = Json.Liste(kok, "meshes")[me]; string mad = Json.Yazi(mesh, "name");
                if (!kendi.HasValue && Isim.Coz(mad, out p)) kendi = p; if (!kendi.HasValue && !string.IsNullOrEmpty(ad ?? mad)) bilinmeyen.Add(ad ?? mad);
                foreach (object pr in Json.Liste(mesh, "primitives")) Ekle(pr, m, kendi ?? new Isim.Parca { ad = "govde" });
            }
            foreach (object c in Json.Liste(n, "children")) Gez(nodes, (int)(double)c, m, kendi, d + 1);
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
            int us; double[] ud; int mn = Malzeme(Json.Tam(pr, "material", -1), p.id >= 13 ? 8 : p.tur, out us, out ud); float[] v = Oku(ap, 3); int n = v.Length / 3, an = Json.Tam(at, "NORMAL", -1), au = Json.Tam(at, "TEXCOORD_" + us, -1), ai = Json.Tam(pr, "indices", -1);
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

        void Duzenle()
        {
            V3[] a = new V3[4], b = new V3[4], c = new V3[4]; string eksik = "";
            for (int w = 0; w < 4; w++) { Kutu(13 + w, out a[w], out b[w]); if (a[w].x > 1e8) eksik += (eksik == "" ? "" : ", ") + TekerAd[w]; c[w] = (a[w] + b[w]) * .5; }
            if (eksik != "") throw new ModHata("Eksik parça: " + eksik + ". Yapay zekâya bu isimleri harfi harfine vermesini söyle.");
            V3 on = (c[0] + c[1]) * .5, ar = (c[2] + c[3]) * .5, d = on - ar; double ax = Math.Abs(d.x), ay = Math.Abs(d.y), az = Math.Abs(d.z);
            if (d.Len < 1e-6) throw new ModHata("Ön ve arka tekerler aynı yerde duruyor."); if (ay > ax && ay > az) throw new ModHata("Model dik duruyor. Yapay zekâya \"yukarısı +Y, önü +Z olsun\" de.");
            // on taraf +Z'ye
            double cs, sn; if (az >= ax) { cs = d.z > 0 ? 1 : -1; sn = 0; } else { cs = 0; sn = d.x > 0 ? -1 : 1; }
            if (cs != 1) { for (int i = 0; i < P.Count; i += 3) { double x = P[i], z = P[i + 2]; P[i] = (float)(x * cs + z * sn); P[i + 2] = (float)(-x * sn + z * cs); x = N[i]; z = N[i + 2]; N[i] = (float)(x * cs + z * sn); N[i + 2] = (float)(-x * sn + z * cs); } uyari.Add("Araba ters yöne bakıyordu, düzeltildi."); for (int w = 0; w < 4; w++) { Kutu(13 + w, out a[w], out b[w]); c[w] = (a[w] + b[w]) * .5; } }
            double t0 = c[1].x - c[0].x, t1 = c[3].x - c[2].x, ding = (c[0].z + c[1].z - c[2].z - c[3].z) * .5;
            if (t0 * t1 <= 0 || Math.Abs(t0) < ding * .2 || Math.Abs(t1) < ding * .2) throw new ModHata("Teker isimleri karışmış: sol ve sağ tekerler doğru yerde değil.");
            if (t0 < 0)
            {
                for (int i = 0; i < parca.Count; i++) { int p = parca[i], s = durum[i]; Isim.Ayna(ref p, ref s); parca[i] = p; durum[i] = s; }
                uyari.Add("Sol ile sağ karışmıştı, düzeltildi."); for (int w = 0; w < 4; w++) { Kutu(13 + w, out a[w], out b[w]); c[w] = (a[w] + b[w]) * .5; }
            }
            // birim: dingil acikligi 1.6-7 m olmali
            double k = 0; foreach (double q in new[] { 1, .01, .001, .0254, .3048, 10, 100, 1000 }) if (ding * q > 1.6 && ding * q < 7) { k = q; break; }
            if (k == 0) k = 2.7 / ding; if (k != 1) uyari.Add("Arabanın boyu metreye çevrildi.");
            double yer = 1e9; for (int w = 0; w < 4; w++) yer = Math.Min(yer, a[w].y); double ox = (c[0].x + c[1].x + c[2].x + c[3].x) * .25, oz = (c[0].z + c[1].z + c[2].z + c[3].z) * .25;
            for (int i = 0; i < P.Count; i += 3) { P[i] = (float)((P[i] - ox) * k); P[i + 1] = (float)((P[i + 1] - yer) * k); P[i + 2] = (float)((P[i + 2] - oz) * k); }
            for (int w = 0; w < 4; w++)
            {
                double hy = (b[w].y - a[w].y) * .5 * k, hz = (b[w].z - a[w].z) * .5 * k, hx = (b[w].x - a[w].x) * .5 * k;
                if (Math.Max(hy, hz) > Math.Min(hy, hz) * 1.45 || hx > Math.Max(hy, hz) * 1.6) throw new ModHata(TekerAd[w] + " yuvarlak değil: içinde tekerden başka parça var ya da iki teker birleşik.");
                tekerR[w] = M.Clamp(Math.Min(hy, hz), .12, 1.3); tekerG[w] = M.Clamp(hx, .04, .5); tekerYer[w] = new V3((c[w].x - ox) * k, (c[w].y - yer) * k, (c[w].z - oz) * k);
            }
            V3 ga, gb; Kutu(0, out ga, out gb); if (ga.x > 1e8) throw new ModHata("Eksik parça: govde."); double hub = (tekerYer[0].y + tekerYer[2].y) * .5; if (gb.y < hub) throw new ModHata("Araba baş aşağı duruyor. Yukarısı +Y olmalı.");
            // camlar: kapisi yoksa govdeye ait
            bool[] var_ = new bool[21]; for (int i = 0; i < parca.Count; i++) if (!(durum[i] >= 3 && durum[i] <= 6)) var_[parca[i]] = true;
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
