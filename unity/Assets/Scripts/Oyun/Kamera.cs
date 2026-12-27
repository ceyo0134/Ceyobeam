using Ceyobeam.Cekirdek;
using UnityEngine;

namespace Ceyobeam
{
    /// <summary>Takip, serbest, yakin, kaput, surucu ve sabit cekim kameralari. Bos alanda parmak surukleyince bakis doner.</summary>
    public class Kamera : MonoBehaviour
    {
        public static readonly string[] Ad = { "Takip", "Uzak", "Kaput", "Sürücü", "Serbest", "Yol Kenarı", "Uçan" }; public const int UCAN = 6;
        /// <summary>Ucan kamera: arabadan bagimsiz, istenen yere gider. arabayla: araba kadar yer degistirir ama donmez.</summary>
        public bool arabayla = true; public float ucGaz; Vector3 ucYer, ucAraba; float ucYaw, ucPitch;
        public int mod; public Camera cam; float yaw, pitch = 14, bakisT, uz = 6.2f, sarsinti; Vector3 yon = Vector3.forward, sabit, yer; bool ilk = true;

        Camera ustCam;
        /// <summary>0 kapali, 1 rontgen, 2 rontgen ve motora yakin.</summary>
        public int rontgen; public Vector3 motorYer;
        /// <summary>Motor katmani ikinci kamerayla, derinlik silinerek arabanin ustune cizilir.</summary>
        void Rontgen()
        {
            bool ac = rontgen > 0; int k = 1 << MotorGorsel.KATMAN; if (ustCam == null) { if (!ac) return; ustCam = new GameObject("rontgen").AddComponent<Camera>(); ustCam.transform.SetParent(transform, false); ustCam.clearFlags = CameraClearFlags.Depth; ustCam.cullingMask = k; ustCam.allowHDR = false; ustCam.useOcclusionCulling = false; }
            if (ustCam.enabled != ac) { ustCam.enabled = ac; cam.cullingMask = ac ? ~k : ~0; } if (!ac) return; ustCam.depth = cam.depth + 1; ustCam.fieldOfView = cam.fieldOfView; ustCam.nearClipPlane = .05f; ustCam.farClipPlane = 60;
        }
        void Awake() { cam = gameObject.AddComponent<Camera>(); gameObject.AddComponent<AudioListener>(); cam.nearClipPlane = .12f; cam.fieldOfView = 60; cam.allowHDR = false; }
        public void Degistir(int m) { mod = (m + Ad.Length) % Ad.Length; ilk = true; yaw = 0; pitch = mod == 4 ? 12 : 14; }
        public void Dondur(Vector2 d) { if (mod == UCAN) { ucYaw += d.x * .20f; ucPitch = Mathf.Clamp(ucPitch - d.y * .16f, -85, 85); return; } yaw += d.x * .22f; pitch = Mathf.Clamp(pitch - d.y * .16f, -8, 80); bakisT = 2.2f; }
        public void Yakinlas(float k) { if (mod == UCAN) { ucYer += transform.forward * (1 - k) * 9; return; } uz = Mathf.Clamp(uz * k, 3.6f, 16); }
        public void Sars(float g) { sarsinti = Mathf.Min(.5f, Mathf.Max(sarsinti, g)); }
        public void Ziplat() { ilk = true; }

        public void Guncelle(Arac a, Sehir s, float dt)
        {
            Vector3 c = AracGorsel.U(a.merkez), f = AracGorsel.U(a.ileri), u = AracGorsel.U(a.yukari), r = AracGorsel.U(a.sag), v = AracGorsel.U(a.hiz); float hiz = v.magnitude;
            bakisT -= dt; if (bakisT < 0 && mod != 4) { yaw = Mathf.Lerp(yaw, 0, dt * 2.5f); pitch = Mathf.Lerp(pitch, 14, dt * 2); }
            Vector3 hedef; Quaternion q; float fov = 60;
            if (mod == 2 || mod == 3)
            {
                Vector3 l = AracGorsel.U(mod == 2 ? a.esle.Yer(0, 1.02, .95) : a.esle.Yer(-.37, 1.08, -.12));
                hedef = c + r * l.x + u * l.y + f * l.z; q = Quaternion.LookRotation(f, u) * Quaternion.Euler(mod == 3 ? Mathf.Clamp(pitch - 12, -30, 40) : 3, yaw, 0); fov = mod == 3 ? 72 : 66;
                transform.SetPositionAndRotation(hedef, q); cam.nearClipPlane = .06f;
            }
            else if (mod == UCAN)
            {
                if (ilk || (ucYer - c).magnitude > 320) { if ((transform.position - c).magnitude > 40) { ucYer = c - f * 8 + Vector3.up * 3; transform.rotation = Quaternion.LookRotation(c + Vector3.up - ucYer); } else ucYer = transform.position; Vector3 e = transform.eulerAngles; ucYaw = e.y; ucPitch = e.x > 180 ? e.x - 360 : e.x; ucAraba = c; ilk = false; }
                if (arabayla) ucYer += c - ucAraba; ucAraba = c; q = Quaternion.Euler(ucPitch, ucYaw, 0); ucYer += q * Vector3.forward * ucGaz * 11 * dt; double h; V3 n; int yz; s.Zemin(ucYer.x, ucYer.z, out h, out n, out yz); if (ucYer.y < h + .25f) ucYer.y = (float)h + .25f; cam.nearClipPlane = .08f; transform.SetPositionAndRotation(ucYer, q);
            }
            else if (mod == 5)
            {
                if (ilk || (sabit - c).magnitude > 60) { Vector3 d = hiz > 3 ? v.normalized : f; d.y = 0; sabit = c + d * 26 + Vector3.Cross(Vector3.up, d) * 6.2f; double h; V3 n; int yz; s.Zemin(sabit.x, sabit.z, out h, out n, out yz); sabit.y = (float)h + 1.5f; ilk = false; }
                Vector3 b = c + u * .5f - sabit; transform.position = sabit; transform.rotation = Quaternion.LookRotation(b); fov = Mathf.Clamp(2 * Mathf.Atan2(3.6f, b.magnitude) * Mathf.Rad2Deg, 9, 70); cam.nearClipPlane = .12f;
            }
            else
            {
                cam.nearClipPlane = .12f; Vector3 d = f; d.y = 0; if (hiz > 4) { Vector3 vd = v; vd.y = 0; d = Vector3.Slerp(d.normalized, vd.normalized, a.hizIleri > 0 ? .45f : 0); }
                if (d.sqrMagnitude < .04f) d = yon; d.Normalize(); if (mod != 4) yon = ilk ? d : Vector3.Slerp(yon, d, 1 - Mathf.Exp(-dt * 4.2f)); else if (ilk) yon = Vector3.forward;
                float buyuk = Mathf.Clamp((float)a.TamBoy / 4.808f, .8f, 3); float m = buyuk * uz * (mod == 1 ? 1.75f : 1) + (mod == 4 ? 0 : hiz * .018f); Quaternion k = Quaternion.LookRotation(yon, Vector3.up) * Quaternion.Euler(pitch, yaw, 0);
                Vector3 bak = c + Vector3.up * (float)a.esle.Yer(0, .95, 0).y; if (rontgen == 2) { bak = motorYer; m *= .36f; } hedef = bak - k * Vector3.forward * m; double h; V3 n; int yz; s.Zemin(hedef.x, hedef.z, out h, out n, out yz); float pay = (float)s.cisimler.Engel(new V3(bak.x, bak.y, bak.z), new V3(hedef.x, hedef.y, hedef.z)); if (pay < 1) hedef = bak + (hedef - bak) * Mathf.Max(.22f, pay);
                if (hedef.y < h + .35f) hedef.y = (float)h + .35f;
                yer = hedef; transform.position = yer; transform.rotation = Quaternion.LookRotation(bak - yer); fov = 58 + Mathf.Clamp(hiz * .22f, 0, 14); ilk = false;
            }
            Rontgen(); cam.fieldOfView = mod == 5 ? fov : Mathf.Lerp(cam.fieldOfView, fov, dt * 4);
            if (sarsinti > .002f) { transform.position += Random.insideUnitSphere * sarsinti * .35f; transform.rotation *= Quaternion.Euler(Random.insideUnitSphere * sarsinti * 5); sarsinti *= Mathf.Exp(-dt * 6); }
        }
    }
}
