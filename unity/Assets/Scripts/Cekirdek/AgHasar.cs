using System;
using System.IO;
using System.IO.Compression;

namespace Ceyobeam.Cekirdek
{
    /// <summary>
    /// Arabanin hasar resmi: ezik govde, kirik baglar, kopan parcalar, tekerler, camlar.
    /// Arabanin sahibi gonderir, karsidaki kopya aynen uygular.
    /// </summary>
    public sealed partial class Arac
    {
        double bolZ;
        const double ADIM = .004, ORAN = 16000;

        /// <summary>Hasar degisti mi diye bakmak icin kisa ozet.</summary>
        public long HasarImza()
        {
            long q = 17; double ez = 0; for (int i = 0; i < nn; i++) ez += hasar[i];
            int kirik = 0; for (int i = 0; i < nb; i++) if (!bOk[i]) kirik++;
            q = q * 1000003 + (long)(ez * 10); q = q * 1000003 + kirik; q = q * 31 + (bolundu ? 1 : 0); q = q * 31 + (motorOldu ? 1 : 0); q = q * 31 + (saftKopuk ? 1 : 0) + (kilitli ? 2 : 0) + (zincirOn ? 4 : 0) + (zincirArka ? 8 : 0); for (int i = 0; i < SIL; i++) q = q * 7 + (int)silHal[i]; q = q * 31 + (int)(isi / 15) + (int)(radyator * 5) * 20;
            for (int w = 0; w < 4; w++) q = q * 31 + (tekerKopuk[w] ? 1 : 0) + 2 * (int)(lastikHava[w] * 4) + 16 * (int)(egrilik[w] * 20);
            for (int p = 0; p < 13; p++) q = q * 131 + durum[p] + (kopuk[p] ? 4 : 0) + (kilitAcik[p] ? 8 : 0) + (sarkan[p] ? 16 : 0) + 32 * (int)(camDok[p] * 8);
            return q;
        }

        public byte[] HasarYaz()
        {
            Eksen();
            MemoryStream ham = new MemoryStream();
            using (BinaryWriter y = new BinaryWriter(ham))
            {
                y.Write(nn); y.Write(nb); y.Write(bolundu); y.Write((float)bolZ); y.Write(motorOldu); y.Write((float)gucKat); y.Write((float)radyator); y.Write((float)isi); y.Write((float)ortaEzik);
                y.Write((float)yag); y.Write((float)saftEgri); y.Write(kilitli); y.Write(zincirOn); y.Write(zincirArka); y.Write(saftKopuk); for (int i = 0; i < SIL; i++) { y.Write((byte)silHal[i]); y.Write((float)silCan[i]); } for (int w = 0; w < 4; w++) y.Write(aksKopuk[w]); y.Write(ezikVar); for (int i = 0; i < ezik.Length; i++) y.Write((sbyte)M.Clamp(Math.Round(ezik[i] * 250), -127, 127));
                for (int w = 0; w < 4; w++) { y.Write(tekerKopuk[w]); y.Write((float)lastikHava[w]); y.Write((float)egrilik[w]); }
                for (int p = 0; p < 13; p++) { y.Write((byte)durum[p]); y.Write(kopuk[p]); y.Write(kilitAcik[p]); y.Write(sarkan[p]); y.Write(sarkYay[p]); y.Write((float)sarkOmr[p]); y.Write((float)camDok[p]); y.Write((float)camHedef[p]); y.Write(mentN[p]); y.Write(kilitN[p]); }
                for (int i = 0; i < nb; i++) y.Write(bOk[i]);
                for (int i = 0; i < nb; i++) { double t = bL0[i] * bar[i]; y.Write((ushort)M.Clamp(t > 1e-9 ? Math.Round(bRest[i] / t * ORAN) : ORAN, 0, 65535)); }
                for (int i = 0; i < nn; i++)
                {
                    V3 d = Pn(i) - merkez;
                    y.Write(Kisa(V3.Dot(d, sag))); y.Write(Kisa(V3.Dot(d, yukari))); y.Write(Kisa(V3.Dot(d, ileri)));
                    y.Write((byte)M.Clamp(hasar[i] * 100, 0, 255)); y.Write((byte)M.Clamp(cizik[i] * 255, 0, 255));
                }
            }
            MemoryStream sik = new MemoryStream(); byte[] h = ham.ToArray();
            using (DeflateStream z = new DeflateStream(sik, CompressionLevel.Fastest, true)) z.Write(h, 0, h.Length);
            return sik.ToArray();
        }
        static short Kisa(double v) { return (short)M.Clamp(Math.Round(v / ADIM), -32000, 32000); }

        /// <summary>Karsidan gelen hasar resmini bu arabaya uygular. Baska arabaya aitse ya da bozuksa false.</summary>
        public bool HasarOku(byte[] veri)
        {
            try
            {
                MemoryStream ham = new MemoryStream();
                using (DeflateStream z = new DeflateStream(new MemoryStream(veri), CompressionMode.Decompress))
                {
                    byte[] tmp = new byte[8192]; int n; while ((n = z.Read(tmp, 0, tmp.Length)) > 0) { ham.Write(tmp, 0, n); if (ham.Length > 4 << 20) return false; }
                }
                int beklenen = 4 + 4 + 1 + 4 + 1 + 4 * 4 + 46 + 1 + EN * 3 + 4 * 9 + 13 * 28 + nb * 3 + nn * 8;
                if (ham.Length != beklenen) return false;
                ham.Position = 0; BinaryReader o = new BinaryReader(ham);
                if (o.ReadInt32() != nn || o.ReadInt32() != nb) return false;
                bool bol = o.ReadBoolean(); float bz = o.ReadSingle();
                Eksen(); V3 m = merkez, r = sag, u = yukari, f = ileri, v = hiz;
                if (!M.Sayi(m.x) || !M.Sayi(f.x)) return false;
                if (bol != bolundu)
                {
                    int vt = vites; Sifirla(new V3(m.x, m.y, m.z), Math.Atan2(f.x, f.z)); vites = vt;
                    if (bol) { if (!M.Sayi(bz)) return false; Bol(bz); }
                }
                bool motor = o.ReadBoolean(); gucKat = M.Clamp01(o.ReadSingle()); radyator = M.Clamp01(o.ReadSingle()); isi = M.Clamp(o.ReadSingle(), 0, 200); ortaEzik = M.Clamp(o.ReadSingle(), 0, 10); motorOldu = motor;
                yag = M.Clamp01(o.ReadSingle()); saftEgri = M.Clamp01(o.ReadSingle()); kilitli = o.ReadBoolean(); zincirOn = o.ReadBoolean(); zincirArka = o.ReadBoolean(); saftKopuk = o.ReadBoolean();
                for (int i = 0; i < SIL; i++) { SilHal h = (SilHal)Math.Min(3, (int)o.ReadByte()); double c = M.Clamp01(o.ReadSingle()); if (h == SilHal.Patlak && silHal[i] != h) olaylar.Enqueue(new Olay { tur = OlayTur.PistonPatladi, id = i, yer = SilindirYer(i), hiz = hiz }); silHal[i] = h; silCan[i] = c; }
                for (int w = 0; w < 4; w++) aksKopuk[w] = o.ReadBoolean(); ezikVar = o.ReadBoolean(); for (int i = 0; i < ezik.Length; i++) ezik[i] = o.ReadSByte() / 250.0;
                for (int w = 0; w < 4; w++) { tekerKopuk[w] = o.ReadBoolean(); lastikHava[w] = M.Clamp01(o.ReadSingle()); egrilik[w] = M.Clamp(o.ReadSingle(), 0, 2); }
                for (int p = 0; p < 13; p++)
                {
                    durum[p] = Math.Min(2, (int)o.ReadByte()); kopuk[p] = o.ReadBoolean(); kilitAcik[p] = o.ReadBoolean(); sarkan[p] = o.ReadBoolean(); int sy = o.ReadInt32(); sarkYay[p] = sy >= 0 && sy < nb ? sy : -1;
                    sarkOmr[p] = M.Clamp(o.ReadSingle(), -100, 100); camDok[p] = M.Clamp01(o.ReadSingle()); camHedef[p] = M.Clamp01(o.ReadSingle()); mentN[p] = o.ReadInt32(); kilitN[p] = o.ReadInt32();
                }
                for (int i = 0; i < nb; i++) bOk[i] = o.ReadBoolean();
                for (int i = 0; i < nb; i++) bRest[i] = bL0[i] * bar[i] * (o.ReadUInt16() / ORAN);
                for (int p = 0; p < 13; p++) if (sarkYay[p] >= 0) bY[sarkYay[p]] = 1e12;
                Array.Clear(bagS, 0, nn); for (int i = 0; i < nb; i++) if (bt[i] == 0 && bOk[i]) { bagS[ba[i]]++; bagS[bb[i]]++; }
                for (int i = 0; i < nn; i++)
                {
                    double x = o.ReadInt16() * ADIM, y = o.ReadInt16() * ADIM, z = o.ReadInt16() * ADIM; hasar[i] = o.ReadByte() / 100.0; cizik[i] = o.ReadByte() / 255.0;
                    V3 p = m + r * x + u * y + f * z; px[i] = p.x; py[i] = p.y; pz[i] = p.z;
                    bool uzak = x * x + y * y + z * z > Math.Max(36, Boy * Boy * .5); vx[i] = uzak ? 0 : v.x; vy[i] = uzak ? 0 : v.y; vz[i] = uzak ? 0 : v.z;
                }
                Eksen();
                return true;
            }
            catch (Exception) { return false; }
        }
    }
}
