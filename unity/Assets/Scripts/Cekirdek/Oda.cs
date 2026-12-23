using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Ceyobeam.Cekirdek
{
    /// <summary>
    /// Online odanin mesaj duzeni. Kuran telefon ortadadir (oyuncu 0); herkesin mesajini digerlerine aktarir.
    /// Araba dosyasi odadan gecmez: yalniz adi, ayari ve ozeti gider; karsi telefon dosyayi mod sitesinden alir.
    /// </summary>
    public class Oda
    {
        public const int SURUM = 3, ENCOK = 6, PARCA = 1000, ARAC_EN = 8192;
        const byte MERHABA = 1, HOSGELDIN = 2, BLOK = 3, DURUM = 4, GITTI = 5;
        public const byte ARAC = 1, HASAR = 2;

        public class AracBilgi { public string ad = "", ayar = "", sha = ""; }      // sha bos: oyunun kendi arabasi

        /// <summary>(baglanti, mesaj, guvenli) -> gonderildiyse true; kuyruk doluysa false.</summary>
        public Func<int, byte[], bool, bool> Gonder;
        public Action<int> Kes;                                              // baglantiyi kapat
        public Action<int, int> Girdim;                                      // benim numaram, harita noktasi
        public Action<int, AracBilgi> AracGeldi;
        public Action<int, byte[]> HasarGeldi;
        public Action<int, AgDurum, bool> DurumGeldi;                        // oyuncu, durum, tamir edildi mi
        public Action<int> Gitti;
        public Action<int, string> OyuncuKimlik;                             // kuran icin: oyuncunun servis kimligi

        class Blok { public int oyuncu; public byte tur; public byte[] veri; public int gonderilen; }
        class Bag { public int no = -1; public string kimlik = ""; public readonly List<Blok> kuyruk = new List<Blok>(); public readonly Dictionary<int, Blok> gelen = new Dictionary<int, Blok>(); }

        public readonly bool kuran; public int ben = -1; public readonly int kisi; readonly int konum; AracBilgi benim; readonly string kimligim;
        readonly Dictionary<int, Bag> baglar = new Dictionary<int, Bag>();
        readonly AracBilgi[] araclar = new AracBilgi[ENCOK]; readonly byte[][] hasarlar = new byte[ENCOK][];
        readonly int[] sonTamir = new int[ENCOK]; readonly float[] f = new float[AgDurum.SAYI];
        public int Oyuncu { get { int n = 1; foreach (Bag b in baglar.Values) if (b.no >= 0) n++; return kuran ? n : Math.Max(n, digerleri.Count + 1); } }
        readonly HashSet<int> digerleri = new HashSet<int>();

        public Oda(bool kuran, int kisi, int konum, AracBilgi benim, string kimlik)
        {
            this.kuran = kuran; this.kisi = Math.Max(2, Math.Min(ENCOK, kisi)); this.konum = konum; this.benim = benim; kimligim = kimlik ?? "";
            if (kuran) { ben = 0; araclar[0] = benim; }
            for (int i = 0; i < ENCOK; i++) sonTamir[i] = -1;
        }

        public void Baglandi(int bag)
        {
            Bag b = new Bag(); baglar[bag] = b;
            if (!kuran) { b.no = 0; Yolla(bag, Mesaj(MERHABA, y => { y.Write((byte)SURUM); Metin(y, kimligim); }), true); }
        }

        public void Koptu(int bag)
        {
            Bag b; if (!baglar.TryGetValue(bag, out b)) return; baglar.Remove(bag);
            if (!kuran || b.no < 0) return;
            int no = b.no; araclar[no] = null; hasarlar[no] = null; sonTamir[no] = -1;
            foreach (var q in baglar) { q.Value.kuyruk.RemoveAll(k => k.oyuncu == no); Yolla(q.Key, Mesaj(GITTI, y => y.Write((byte)no)), true); }
            if (Gitti != null) Gitti(no);
        }

        // ---------------------------------------------------------------- gonderme
        public void DurumYolla(AgDurum h, int tamir)
        {
            if (ben < 0) return; byte[] m = DurumMesaji(ben, h, h.vites, tamir);
            foreach (var q in baglar) if (q.Value.no >= 0) Gonder(q.Key, m, false);
        }
        public void HasarYolla(byte[] veri)
        {
            if (ben < 0) return; if (kuran) hasarlar[0] = veri;
            foreach (Bag b in baglar.Values) if (b.no >= 0) Sirala(b, ben, HASAR, veri);
        }
        /// <summary>Odadayken araba degistirildi: herkese yeni bilgi gider, eski hasar silinir.</summary>
        public void AracDegisti(AracBilgi yeni)
        {
            benim = yeni; if (ben < 0) return; if (kuran) { araclar[0] = yeni; hasarlar[0] = null; }
            byte[] paket = AracPaket(yeni);
            foreach (Bag b in baglar.Values) if (b.no >= 0) Sirala(b, ben, ARAC, paket);
        }
        /// <summary>Her karede cagrilir: bekleyen parcalari kuyruk doluncaya kadar yollar.</summary>
        public void Adim()
        {
            foreach (var q in baglar)
            {
                List<Blok> l = q.Value.kuyruk;
                for (int n = 0; n < 64 && l.Count > 0; n++)
                {
                    int i = 0; for (int k = 0; k < l.Count; k++) if (l[k].tur == ARAC) { i = k; break; }      // once araba bilgisi: hasar yeni arabaya ait olabilir
                    Blok x = l[i]; int uz = Math.Min(PARCA, x.veri.Length - x.gonderilen);
                    byte[] m = Mesaj(BLOK, y => { y.Write((byte)x.oyuncu); y.Write(x.tur); y.Write(x.veri.Length); y.Write(x.gonderilen); y.Write(x.veri, x.gonderilen, uz); });
                    if (!Gonder(q.Key, m, true)) break;
                    x.gonderilen += uz; if (x.gonderilen >= x.veri.Length) l.RemoveAt(i);
                }
            }
        }
        /// <summary>Kalan gonderilecek bayt (ekranda yuzde icin).</summary>
        public long Bekleyen { get { long n = 0; foreach (Bag b in baglar.Values) foreach (Blok k in b.kuyruk) n += k.veri.Length - k.gonderilen; return n; } }

        void Sirala(Bag b, int oyuncu, byte tur, byte[] veri)
        {
            if (tur == ARAC) b.kuyruk.RemoveAll(k => k.oyuncu == oyuncu);      // eski araba ve hasari gecersiz
            else b.kuyruk.RemoveAll(k => k.oyuncu == oyuncu && k.tur == HASAR && k.gonderilen == 0);
            b.kuyruk.Add(new Blok { oyuncu = oyuncu, tur = tur, veri = veri });
        }
        void Yolla(int bag, byte[] m, bool guvenli)
        {
            if (!Gonder(bag, m, guvenli) && guvenli && Kes != null) Kes(bag);      // bu kucuk mesajlar kaybolamaz
        }

        // ---------------------------------------------------------------- alma
        public void Veri(int bag, byte[] m)
        {
            Bag b; if (!baglar.TryGetValue(bag, out b) || m.Length < 1) return;
            try
            {
                BinaryReader o = new BinaryReader(new MemoryStream(m)); byte tur = o.ReadByte();
                if (tur == MERHABA && kuran && b.no < 0) Merhaba(bag, b, o);
                else if (tur == HOSGELDIN && !kuran && ben < 0)
                {
                    int no = o.ReadByte(), k = o.ReadByte(); if (no < 1 || no >= ENCOK) return; ben = no;
                    if (Girdim != null) Girdim(no, k);
                    Sirala(b, no, ARAC, AracPaket(benim));
                }
                else if (tur == BLOK) BlokAl(bag, b, o, m.Length);
                else if (tur == DURUM) DurumAl(bag, b, o, m);
                else if (tur == GITTI && !kuran)
                {
                    int no = o.ReadByte(); if (no >= ENCOK) return; digerleri.Remove(no); sonTamir[no] = -1; b.gelen.Remove(no * 4 + ARAC); b.gelen.Remove(no * 4 + HASAR); if (Gitti != null) Gitti(no);
                }
            }
            catch (EndOfStreamException) { }
        }

        void Merhaba(int bag, Bag b, BinaryReader o)
        {
            if (o.ReadByte() != SURUM) { if (Kes != null) Kes(bag); return; }
            string kimlik = MetinOku(o, 80);
            int no = -1; for (int i = 1; i < kisi && no < 0; i++) { bool dolu = false; foreach (Bag x in baglar.Values) if (x.no == i) dolu = true; if (!dolu) no = i; }
            if (no < 0) { if (Kes != null) Kes(bag); return; }      // oda dolu
            b.no = no; b.kimlik = kimlik;
            Yolla(bag, Mesaj(HOSGELDIN, y => { y.Write((byte)no); y.Write((byte)konum); }), true);
            if (OyuncuKimlik != null) OyuncuKimlik(no, kimlik);
            for (int i = 0; i < ENCOK; i++) if (i != no && araclar[i] != null) { Sirala(b, i, ARAC, AracPaket(araclar[i])); if (hasarlar[i] != null) Sirala(b, i, HASAR, hasarlar[i]); }
        }

        void BlokAl(int bag, Bag b, BinaryReader o, int uzunluk)
        {
            int oyuncu = o.ReadByte(); byte tur = o.ReadByte(); int toplam = o.ReadInt32(), yer = o.ReadInt32(), uz = uzunluk - 11;
            if (kuran) { if (b.no < 0) return; oyuncu = b.no; }      // oyuncu baskasi adina yollayamaz
            else if (oyuncu >= ENCOK || oyuncu == ben) return;
            if (tur != ARAC && tur != HASAR || toplam <= 0 || toplam > (tur == ARAC ? ARAC_EN : 1 << 20) || uz <= 0) return;
            int an = oyuncu * 4 + tur; Blok x;
            if (yer == 0) b.gelen[an] = x = new Blok { oyuncu = oyuncu, tur = tur, veri = new byte[toplam] };
            else if (!b.gelen.TryGetValue(an, out x)) return;
            if (yer != x.gonderilen || x.veri.Length != toplam || yer + uz > toplam) { b.gelen.Remove(an); return; }
            o.Read(x.veri, yer, uz); x.gonderilen += uz;
            if (x.gonderilen < toplam) return;
            b.gelen.Remove(an);
            if (tur == ARAC)
            {
                AracBilgi a = AracAc(x.veri); if (a == null) return;
                if (kuran) { araclar[oyuncu] = a; hasarlar[oyuncu] = null; foreach (var q in baglar) if (q.Value != b && q.Value.no >= 0) Sirala(q.Value, oyuncu, ARAC, x.veri); }
                else digerleri.Add(oyuncu);
                if (AracGeldi != null) AracGeldi(oyuncu, a);
            }
            else
            {
                if (kuran) { hasarlar[oyuncu] = x.veri; foreach (var q in baglar) if (q.Value != b && q.Value.no >= 0) Sirala(q.Value, oyuncu, HASAR, x.veri); }
                if (HasarGeldi != null) HasarGeldi(oyuncu, x.veri);
            }
        }

        void DurumAl(int bag, Bag b, BinaryReader o, byte[] m)
        {
            if (m.Length != 4 + AgDurum.SAYI * 4) return;
            int oyuncu = o.ReadByte(), vites = o.ReadByte(), tamir = o.ReadByte();
            if (kuran) { if (b.no < 0) return; oyuncu = b.no; }
            else if (oyuncu >= ENCOK || oyuncu == ben) return;
            for (int i = 0; i < f.Length; i++) f[i] = o.ReadSingle();
            AgDurum h = new AgDurum(); if (!h.Oku(f)) return; h.vites = Math.Max(0, Math.Min(8, vites));
            if (kuran) { byte[] c = (byte[])m.Clone(); c[1] = (byte)oyuncu; foreach (var q in baglar) if (q.Value != b && q.Value.no >= 0) Gonder(q.Key, c, false); }
            bool onar = sonTamir[oyuncu] >= 0 && tamir != sonTamir[oyuncu]; sonTamir[oyuncu] = tamir; if (onar) hasarlar[oyuncu] = null;
            if (DurumGeldi != null) DurumGeldi(oyuncu, h, onar);
        }

        byte[] DurumMesaji(int oyuncu, AgDurum h, int vites, int tamir)
        {
            h.Yaz(f); return Mesaj(DURUM, y => { y.Write((byte)oyuncu); y.Write((byte)vites); y.Write((byte)tamir); for (int i = 0; i < f.Length; i++) y.Write(f[i]); });
        }
        static byte[] Mesaj(byte tur, Action<BinaryWriter> yaz) { MemoryStream s = new MemoryStream(); BinaryWriter y = new BinaryWriter(s); y.Write(tur); yaz(y); y.Flush(); return s.ToArray(); }
        static void Metin(BinaryWriter y, string s) { byte[] d = Encoding.UTF8.GetBytes(s ?? ""); y.Write(d.Length); y.Write(d); }
        static string MetinOku(BinaryReader o, int en) { int n = o.ReadInt32(); if (n < 0 || n > en * 4) throw new EndOfStreamException(); return Encoding.UTF8.GetString(o.ReadBytes(n)); }

        static byte[] AracPaket(AracBilgi a)
        {
            MemoryStream s = new MemoryStream(); BinaryWriter y = new BinaryWriter(s); Metin(y, a.ad); Metin(y, a.ayar); Metin(y, a.sha); y.Flush(); return s.ToArray();
        }
        static AracBilgi AracAc(byte[] d)
        {
            try
            {
                BinaryReader o = new BinaryReader(new MemoryStream(d)); AracBilgi a = new AracBilgi { ad = MetinOku(o, 40), ayar = MetinOku(o, 2000), sha = MetinOku(o, 64) };
                StringBuilder ad = new StringBuilder(); foreach (char c in a.ad) if (char.IsLetterOrDigit(c) || c == ' ' || c == '_' || c == '-' || c == '(' || c == ')') ad.Append(c);
                a.ad = ad.ToString().Trim(); foreach (char c in a.sha) if (!(c >= '0' && c <= '9' || c >= 'a' && c <= 'f')) return null;
                if (a.sha.Length != 0 && a.sha.Length != 64) return null; if (a.sha == "") a.ad = ""; else if (a.ad == "") a.ad = "mod";
                return a;
            }
            catch (EndOfStreamException) { return null; }
        }
    }
}
