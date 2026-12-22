using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Ceyobeam.Cekirdek
{
    /// <summary>Zip yazar. sik: sikistirmayi dene; olmazsa ya da kuculmezse oldugu gibi koyar.</summary>
    public static class Paket
    {
        static uint[] tab;
        static uint Crc(byte[] d)
        {
            if (tab == null) { uint[] t = new uint[256]; for (uint i = 0; i < 256; i++) { uint c = i; for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1; t[i] = c; } tab = t; }
            uint r = 0xFFFFFFFF; for (int i = 0; i < d.Length; i++) r = tab[(r ^ d[i]) & 255] ^ (r >> 8); return ~r;
        }
        public static byte[] Zip(IList<KeyValuePair<string, byte[]>> dosya, DateTime z, bool sik = false)
        {
            MemoryStream m = new MemoryStream(), dz = new MemoryStream(); BinaryWriter w = new BinaryWriter(m), c = new BinaryWriter(dz); ushort sa = (ushort)(z.Hour << 11 | z.Minute << 5 | z.Second / 2), ta = (ushort)(Math.Max(0, z.Year - 1980) << 9 | z.Month << 5 | z.Day);
            foreach (KeyValuePair<string, byte[]> f in dosya)
            {
                byte[] ad = Encoding.UTF8.GetBytes(f.Key); uint crc = Crc(f.Value), n = (uint)f.Value.Length, yer = (uint)m.Position; byte[] v = f.Value; ushort y8 = 0;
                if (sik) try { MemoryStream q = new MemoryStream(); using (System.IO.Compression.DeflateStream s = new System.IO.Compression.DeflateStream(q, System.IO.Compression.CompressionMode.Compress, true)) s.Write(v, 0, v.Length); if (q.Length > 0 && q.Length < v.Length) { v = q.ToArray(); y8 = 8; } } catch (Exception) { }
                uint kn = (uint)v.Length;
                w.Write(0x04034b50u); w.Write((ushort)20); w.Write((ushort)0x800); w.Write(y8); w.Write(sa); w.Write(ta); w.Write(crc); w.Write(kn); w.Write(n); w.Write((ushort)ad.Length); w.Write((ushort)0); w.Write(ad); w.Write(v);
                c.Write(0x02014b50u); c.Write((ushort)20); c.Write((ushort)20); c.Write((ushort)0x800); c.Write(y8); c.Write(sa); c.Write(ta); c.Write(crc); c.Write(kn); c.Write(n); c.Write((ushort)ad.Length); c.Write((ushort)0); c.Write((ushort)0); c.Write((ushort)0); c.Write((ushort)0); c.Write(0u); c.Write(yer); c.Write(ad);
            }
            uint bas = (uint)m.Position; w.Write(dz.ToArray()); w.Write(0x06054b50u); w.Write((ushort)0); w.Write((ushort)0); w.Write((ushort)dosya.Count); w.Write((ushort)dosya.Count); w.Write((uint)dz.Length); w.Write(bas); w.Write((ushort)0); w.Flush(); return m.ToArray();
        }
    }
}
