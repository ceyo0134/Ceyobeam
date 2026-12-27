using System;

namespace Ceyobeam.Cekirdek
{
    /// <summary>Online oyunda bir arabanin karsiya giden durumu: yer, yon, hiz ve surucu girdisi.</summary>
    public struct AgDurum
    {
        public const int SAYI = 16;
        public V3 yer, ileri, yukari, hiz; public Girdi girdi; public int vites, tamir;

        public void Yaz(float[] d)
        {
            Koy(d, 0, yer); Koy(d, 3, ileri); Koy(d, 6, yukari); Koy(d, 9, hiz);
            d[12] = (float)girdi.gaz; d[13] = (float)girdi.fren; d[14] = (float)girdi.direksiyon; d[15] = (float)girdi.elFreni;
        }
        /// <summary>Bozuk ya da akil disi sayi iceren paket kabul edilmez.</summary>
        public bool Oku(float[] d)
        {
            for (int i = 0; i < SAYI; i++) if (float.IsNaN(d[i]) || float.IsInfinity(d[i]) || Math.Abs(d[i]) > 5000) return false;
            yer = Al(d, 0); ileri = Al(d, 3).Norm; yukari = Al(d, 6).Norm; hiz = Al(d, 9);
            if (ileri.Len < .5 || yukari.Len < .5 || hiz.Len > 200 || Math.Abs(yer.x) > 1000 || Math.Abs(yer.z) > 1000 || yer.y < -50 || yer.y > 500) return false;
            girdi = new Girdi { gaz = M.Clamp01(d[12]), fren = M.Clamp01(d[13]), direksiyon = M.Clamp(d[14], -1, 1), elFreni = M.Clamp01(d[15]) };
            return true;
        }
        static void Koy(float[] d, int i, V3 v) { d[i] = (float)v.x; d[i + 1] = (float)v.y; d[i + 2] = (float)v.z; }
        static V3 Al(float[] d, int i) { return new V3(d[i], d[i + 1], d[i + 2]); }
    }

    public sealed partial class Arac
    {
        public bool disVar; public Girdi dis;      // baska oyuncunun surdugu araba: girdisi agdan gelir

        /// <summary>Arabayi ezigini bozmadan, karsidan bildirilen yere dogru "oran" kadar kaydirir ve cevirir.</summary>
        public void AgDuzelt(AgDurum h, double oran)
        {
            Eksen(); if (oran >= 1 && DorseBagli) { V3 k_ = h.yer - merkez; for (int n = 0; n < dorse.nn; n++) { dorse.px[n] += k_.x; dorse.py[n] += k_.y; dorse.pz[n] += k_.z; } dorse.bagUzun = 0; }
            V3 o = merkez, kayma = (h.yer - o) * oran, ek = (h.hiz - hiz) * oran;
            V3 i = (ileri + (h.ileri - ileri) * oran).Norm, u = (yukari + (h.yukari - yukari) * oran).Norm, r = V3.Cross(u, i).Norm;
            if (i.Len < .5 || r.Len < .5) return;
            u = V3.Cross(i, r).Norm;
            V3 eh = hiz;
            for (int n = 0; n < nn; n++)
            {
                int p = part[n]; if (p > 0 && p < 13 && kopuk[p] || p >= 17 && p < 21 && tekerKopuk[p - 17]) continue;      // kopan parca yerinde kalir
                V3 d = Pn(n) - o, v = Vn(n) - eh;
                V3 yp = o + kayma + r * V3.Dot(d, sag) + u * V3.Dot(d, yukari) + i * V3.Dot(d, ileri);
                V3 yv = eh + ek + r * V3.Dot(v, sag) + u * V3.Dot(v, yukari) + i * V3.Dot(v, ileri);
                px[n] = yp.x; py[n] = yp.y; pz[n] = yp.z; vx[n] = yv.x; vy[n] = yv.y; vz[n] = yv.z;
            }
            Eksen();
        }
    }
}
