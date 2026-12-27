using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Ceyobeam.Cekirdek
{
    /// <summary>Oyuncuya aynen gosterilen, anlasilir mod hatasi.</summary>
    public class ModHata : Exception { public ModHata(string s) : base(s) { } }

    /// <summary>Kucuk JSON okuyucu: Dictionary / List / double / string / bool / null.</summary>
    public class Json
    {
        readonly string s; int i;
        Json(string t) { s = t; }
        public static object Oku(string t) { Json j = new Json(t); object o = j.Deger(0); return o; }

        void Bos() { while (i < s.Length && (s[i] <= ' ' || s[i] == '\uFEFF')) i++; }
        Exception H() { return new FormatException("json " + i); }
        object Deger(int d)
        {
            Bos(); if (i >= s.Length || d > 200) throw H(); char c = s[i];
            if (c == '{')
            {
                Dictionary<string, object> o = new Dictionary<string, object>(); i++; Bos(); if (s[i] == '}') { i++; return o; }
                while (true) { Bos(); if (s[i] != '"') throw H(); string k = Metin(); Bos(); if (s[i++] != ':') throw H(); o[k] = Deger(d + 1); Bos(); if (s[i] == ',') { i++; continue; } if (s[i] == '}') { i++; return o; } throw H(); }
            }
            if (c == '[')
            {
                List<object> l = new List<object>(); i++; Bos(); if (s[i] == ']') { i++; return l; }
                while (true) { l.Add(Deger(d + 1)); Bos(); if (s[i] == ',') { i++; continue; } if (s[i] == ']') { i++; return l; } throw H(); }
            }
            if (c == '"') return Metin();
            if (string.CompareOrdinal(s, i, "true", 0, 4) == 0) { i += 4; return true; }
            if (string.CompareOrdinal(s, i, "false", 0, 5) == 0) { i += 5; return false; }
            if (string.CompareOrdinal(s, i, "null", 0, 4) == 0) { i += 4; return null; }
            int b = i; while (i < s.Length && "+-.0123456789eE".IndexOf(s[i]) >= 0) i++; if (b == i) throw H();
            return double.Parse(s.Substring(b, i - b), NumberStyles.Float, CultureInfo.InvariantCulture);
        }
        string Metin()
        {
            StringBuilder b = new StringBuilder(); i++;
            while (s[i] != '"')
            {
                char c = s[i++]; if (c != '\\') { b.Append(c); continue; }
                c = s[i++]; if (c == 'u') { b.Append((char)int.Parse(s.Substring(i, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture)); i += 4; } else b.Append(c == 'n' ? '\n' : c == 't' ? '\t' : c == 'r' ? '\r' : c == 'b' ? '\b' : c == 'f' ? '\f' : c);
            }
            i++; return b.ToString();
        }

        // ---- guvenli erisim
        public static Dictionary<string, object> Nesne(object o, string k = null) { if (k != null) { Dictionary<string, object> d = o as Dictionary<string, object>; object v; if (d == null || !d.TryGetValue(k, out v)) return null; o = v; } return o as Dictionary<string, object>; }
        static readonly List<object> bosL = new List<object>();
        public static List<object> Liste(object o, string k) { Dictionary<string, object> d = o as Dictionary<string, object>; object v; if (d == null || !d.TryGetValue(k, out v)) return bosL; return v as List<object> ?? bosL; }
        public static double Sayi(object o, string k, double y) { Dictionary<string, object> d = o as Dictionary<string, object>; object v; return d != null && d.TryGetValue(k, out v) && v is double ? (double)v : y; }
        public static int Tam(object o, string k, int y) { return (int)Sayi(o, k, y); }
        public static string Yazi(object o, string k) { Dictionary<string, object> d = o as Dictionary<string, object>; object v; return d != null && d.TryGetValue(k, out v) ? v as string : null; }
        public static double[] Dizi(object o, string k, int n) { List<object> l = Liste(o, k); if (l.Count < n) return null; double[] a = new double[n]; for (int i = 0; i < n; i++) { if (!(l[i] is double)) return null; a[i] = (double)l[i]; } return a; }
    }

    /// <summary>Parca isimlerini tanir ve kucuk yazim farklarini (buyuk harf, Turkce harf, bosluk, kelime sirasi, .001 eki) kendisi duzeltir.</summary>
    public static class Isim
    {
        // ayna 9-10 ... teker 13-16, fren (donmeyen) 17-20: Arac parca numaralari. durum: cam 1-6, far 7-8, stop 9-10. tur: 0 dis, 6 cam, 7 far, 10 ic, 11 motor, 12 stop
        public struct Parca { public int id, durum, tur; public string ad; }
        static readonly string[][] Es = {
            new[] { "ayna", "aynasi", "mirror" }, new[] { "icmekan", "interior" }, new[] { "far", "fari", "headlight" }, new[] { "stop", "stopu", "taillight" }, new[] { "cam", "cami", "glass", "window", "windshield" },
            new[] { "kaput", "kaputu", "hood", "bonnet" }, new[] { "bagaj", "bagaji", "trunk" }, new[] { "tampon", "tamponu", "bumper" }, new[] { "kapi", "kapisi", "door" }, new[] { "camurluk", "camurlugu", "fender" },
            new[] { "teker", "tekerlek", "tekeri", "wheel", "lastik", "tire", "tyre", "jant" }, new[] { "fren", "freni", "kaliper", "brake", "caliper" }, new[] { "motor", "motoru", "engine" }, new[] { "govde", "govdesi", "body", "kasa", "sasi", "chassis" } };

        public static string Sade(string s)
        {
            StringBuilder b = new StringBuilder(); char o = ' ';
            foreach (char c0 in s ?? "")
            {
                char c = c0; if (c == '\u0307') continue;
                if (char.IsUpper(c) && (char.IsLower(o) || char.IsDigit(o))) b.Append('_'); o = c0;
                switch (c) { case 'İ': case 'I': case 'ı': case 'î': c = 'i'; break; case 'ş': case 'Ş': c = 's'; break; case 'ç': case 'Ç': c = 'c'; break; case 'ğ': case 'Ğ': c = 'g'; break; case 'ü': case 'Ü': case 'û': c = 'u'; break; case 'ö': case 'Ö': c = 'o'; break; case 'â': c = 'a'; break; }
                if (c >= 'A' && c <= 'Z') c = (char)(c + 32);
                b.Append(c >= 'a' && c <= 'z' || c >= '0' && c <= '9' ? c : '_');
            }
            string[] p = b.ToString().Split(new[] { '_' }, StringSplitOptions.RemoveEmptyEntries); return string.Join("_", p);
        }

        public static bool Coz(string ad, out Parca p)
        {
            p = new Parca(); string sade = Sade(ad).Replace("ic_mekan", "icmekan"); int tur = 99, yan = 0, yer = 0;   // yan -1 sol 1 sag; yer 1 on 2 arka
            foreach (string t0 in sade.Split('_'))
            {
                string t = t0.TrimEnd('0', '1', '2', '3', '4', '5', '6', '7', '8', '9'); if (t == "") continue;
                if (t == "sol" || t == "left") yan = -1; else if (t == "sag" || t == "right") yan = 1; else if (t == "on" || t == "front") yer = 1; else if (t == "arka" || t == "rear" || t == "back") yer = 2;
                else for (int i = 0; i < Es.Length; i++) if (Array.IndexOf(Es[i], t) >= 0) { if (i < tur) tur = i; if (t == "windshield" && yer == 0) yer = 1; }
            }
            int s = yan > 0 ? 1 : 0, a = yer == 2 ? 1 : 0;
            switch (tur)
            {
                case 0: p.id = 9 + s; p.ad = "ayna" + Y(yan); return yan != 0;
                case 1: p.tur = 10; p.ad = "ic_mekan"; return true;
                case 2: p.tur = 7; p.durum = 7 + s; p.ad = "far" + Y(yan); if (yan == 0) p.durum = 0; return true;
                case 3: p.tur = 12; p.durum = 9 + s; p.ad = "stop" + Y(yan); if (yan == 0) p.durum = 0; return true;
                case 4: p.tur = 6; if (yan == 0) { if (yer == 0) { p.ad = "cam"; return true; } p.durum = 1 + a; p.ad = a == 0 ? "cam_on" : "cam_arka"; } else { p.id = 5 + a * 2 + s; p.durum = 3 + a * 2 + s; p.ad = "cam" + Y(yan) + O(a); } return true;
                case 5: p.id = 1; p.ad = "kaput"; return true;
                case 6: p.id = 4; p.ad = "bagaj"; return true;
                case 7: p.id = 2 + a; p.ad = "tampon" + O(a); return yer != 0;
                case 8: p.id = 5 + a * 2 + s; p.ad = "kapi" + Y(yan) + O(a); return yan != 0;
                case 9: if (yer == 2) { p.ad = "govde"; return true; } p.id = 11 + s; p.ad = "camurluk" + Y(yan); return yan != 0;
                case 10: p.id = 13 + a * 2 + s; p.ad = "teker" + Y(yan) + O(a); return yan != 0 && yer != 0;
                case 11: p.id = 17 + a * 2 + s; p.ad = "fren" + Y(yan) + O(a); return yan != 0 && yer != 0;
                case 12: p.tur = 11; p.ad = "motor"; return true;
                case 13: p.ad = "govde"; return true;
            }
            return false;
        }
        static string Y(int yan) { return yan < 0 ? "_sol" : yan > 0 ? "_sag" : ""; }
        static string O(int a) { return a == 0 ? "_on" : "_arka"; }
        /// <summary>Sol/sag karistirilmissa parca ve durum numarasini aynalar.</summary>
        public static void Ayna(ref int id, ref int durum) { if (id >= 5 && id < 40) id = ((id - 5) ^ 1) + 5; if (durum >= 3) durum = ((durum - 3) ^ 1) + 3; }
    }
}
