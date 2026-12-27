using System;
using System.Collections.Generic;

namespace Ceyobeam.Cekirdek
{
    /// <summary>Modun kendi motorundan bir parca: kok = parcanin merkezi (pivot), koseler araba ekseninde metre.</summary>
    public class MotorParca
    {
        public class Dilim { public ModMalzeme mal; public List<float> p = new List<float>(), n = new List<float>(); public List<int> t = new List<int>(); }
        public string ad; public V3 kok; public readonly List<Dilim> dilim = new List<Dilim>();
        public void Kutu(out V3 a, out V3 b) { a = new V3(1e9, 1e9, 1e9); b = -a; foreach (Dilim d in dilim) for (int i = 0; i < d.p.Count; i += 3) { a = new V3(Math.Min(a.x, d.p[i]), Math.Min(a.y, d.p[i + 1]), Math.Min(a.z, d.p[i + 2])); b = new V3(Math.Max(b.x, d.p[i]), Math.Max(b.y, d.p[i + 1]), Math.Max(b.z, d.p[i + 2])); } }
        public V3 Orta { get { V3 a, b; Kutu(out a, out b); return (a + b) * .5; } }
        public int Ucgen { get { int n = 0; foreach (Dilim d in dilim) n += d.t.Count / 3; return n; } }
    }

    /// <summary>
    /// Modun motoru. ozel: parcalari modun icinde (m_krank, m_piston_1 ...). Degilse yalniz hazir motorun arabada nereye konacagini soyler.
    /// Butun hareket parcalarin merkezlerinden cikar: krank ekseni m_krank'in, kol yaricapi biyelin, biyel boyu pistonun merkezinden.
    /// </summary>
    public class MotorModel
    {
        public const int ENCOK_UCGEN = 90000;
        public bool ozel, arkada, ters;      // ters: hazir motor arkaya konunca sanzimani one bakar
        public int sil = 6; public V3 krank; public double kol = .045, biyel = .148, boy = 1; public double[] z;      // z: pistonlarin krank ortasina gore yeri
        public readonly Dictionary<string, MotorParca> parca = new Dictionary<string, MotorParca>();
        public MotorParca Al(string ad) { MotorParca p; return parca.TryGetValue(ad, out p) ? p : null; }

        static readonly HashSet<string> TEK = new HashSet<string> { "m_krank", "m_eksantrik_emme", "m_eksantrik_egzoz", "m_fan", "m_saft", "m_aks_sol", "m_aks_sag", "m_blok", "m_kafa", "m_kapak", "m_karter", "m_manifold", "m_radyator", "m_sanziman", "m_dif" };
        /// <summary>m_ ile baslayan adi tanir. Bilinmeyen m_ parcasi motorla duran sus parcasi (m_ek) sayilir.</summary>
        public static string Coz(string ad)
        {
            string s = Isim.Sade(ad); if (!s.StartsWith("m_")) return null; int u = s.LastIndexOf('_'); if (s.Length - u == 4 && s[u + 1] == '0') s = s.Substring(0, u);      // Blender kopyasi: m_blok.001
            s = System.Text.RegularExpressions.Regex.Replace(s, "([a-z])([0-9])", "$1_$2"); if (TEK.Contains(s)) return s;
            foreach (string k in new[] { "m_piston_", "m_biyel_", "m_supap_emme_", "m_supap_egzoz_" }) { int n; if (s.StartsWith(k) && int.TryParse(s.Substring(k.Length), out n) && n >= 1 && n <= 24) return k + n; }
            return "m_ek";
        }

        /// <summary>Olculeri parcalarin merkezlerinden cikarir. Sorun varsa Turkce nedenini, yoksa null dondurur.</summary>
        public string Kur()
        {
            int top = 0; foreach (MotorParca p in parca.Values) top += p.Ucgen; if (top > ENCOK_UCGEN) return top + " üçgen, en çok " + ENCOK_UCGEN + " olabilir";
            foreach (string k in new[] { "m_blok", "m_krank" }) if (Al(k) == null) return k + " eksik";
            int n = 0; while (Al("m_piston_" + (n + 1)) != null) n++; if (n != 3 && n != 4 && n != 6) return "piston sayısı " + n + ", 3, 4 ya da 6 olmalı"; for (int i = 1; i <= n; i++) if (Al("m_biyel_" + i) == null) return "m_biyel_" + i + " eksik";
            V3 k0 = Al("m_krank").kok; double yk = 0, yb = 0, oz = 0; for (int i = 1; i <= n; i++) { V3 p = Al("m_piston_" + i).kok, b = Al("m_biyel_" + i).kok; yk += b.y / n; yb += p.y / n; oz += p.z / n; }
            kol = yk - k0.y; biyel = yb - yk; if (kol < .015 || kol > .09 || biyel < .06 || biyel > .3) return "parçaların merkezi (pivot) yanlış: krank kolu " + (kol * 1000).ToString("0") + " mm, biyel " + (biyel * 1000).ToString("0") + " mm çıkıyor";
            for (int i = 1; i <= n; i++)
            {
                V3 p = Al("m_piston_" + i).kok, b = Al("m_biyel_" + i).kok; if (Math.Abs(p.y - yb) > .006 || Math.Abs(b.y - yk) > .006) return "bütün pistonlar en üstte durmalı, " + i + ". silindir farklı yükseklikte";
                if (Math.Abs(p.x - k0.x) > .02 || Math.Abs(p.z - b.z) > .012) return i + ". piston krankın tam üstünde değil"; if (i > 1 && Al("m_piston_" + (i - 1)).kok.z - p.z < .04) return "1 numaralı piston arabanın önüne en yakın olmalı, sıra arkaya doğru gitmeli";
            }
            sil = n; krank = new V3(k0.x, k0.y, oz); double ust = k0.y + .3; foreach (string s in new[] { "m_blok", "m_kafa", "m_kapak" }) if (Al(s) != null) { V3 a, b; Al(s).Kutu(out a, out b); ust = Math.Max(ust, b.y); }
            boy = M.Clamp((ust - k0.y) / .46, .55, 1.5); boy = Math.Max(boy, (Al("m_piston_1").kok.z - Al("m_piston_" + n).kok.z) / .56); z = new double[n]; for (int i = 0; i < n; i++) z[i] = Al("m_piston_" + (i + 1)).kok.z - oz;
            arkada = krank.z < -.05; ozel = true; return null;
        }
    }
}
