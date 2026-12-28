using Ceyobeam.Cekirdek;
using UnityEngine;

namespace Ceyobeam
{
    /// <summary>Yuksek grafikte yolun ustundeki goruntuyu ters kamerayla kucuk bir resme ceker; asfalt (Sehir.shader) onu yansitir.</summary>
    [DefaultExecutionOrder(500)]
    public class YolYansima : MonoBehaviour
    {
        Camera ana, ayna; RenderTexture rt; bool acik;
        void OnDestroy() { if (rt != null) rt.Release(); Shader.DisableKeyword("YANSIMA"); }
        void LateUpdate()
        {
            bool ac = Ayar.YansimaAcik; if (ac != acik) { acik = ac; if (ac) Shader.EnableKeyword("YANSIMA"); else { Shader.DisableKeyword("YANSIMA"); if (rt != null) { rt.Release(); Destroy(rt); rt = null; } } } if (!ac || Oyun.I == null || Oyun.I.arac == null) return;
            Arac a = Oyun.I.arac; if (ana == null) ana = GetComponent<Camera>(); if (!ana.enabled) return; if (ayna == null) { ayna = new GameObject("ayna").AddComponent<Camera>(); ayna.enabled = false; }
            int H = Mathf.Clamp(Screen.height * 2 / 5, 200, 480), W = Mathf.Max(H + 8, H * Screen.width / Mathf.Max(1, Screen.height)); if (rt == null || rt.width != W || rt.height != H) { if (rt != null) { rt.Release(); Destroy(rt); } rt = new RenderTexture(W, H, 16, RenderTextureFormat.ARGB32) { name = "yol yansimasi", useMipMap = true, autoGenerateMips = true, filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp }; rt.Create(); }
            double h; V3 n; int yz; a.zemin.Zemin(a.merkez.x, a.merkez.z, out h, out n, out yz); float y = (float)h; Vector3 k = ana.transform.position; Shader.SetGlobalFloat("_YansY", y); Shader.SetGlobalTexture("_YansTex", rt); if (k.y < y + .06f) return;
            ayna.CopyFrom(ana); ayna.enabled = false; ayna.targetTexture = rt; ayna.farClipPlane = Mathf.Min(ana.farClipPlane, 320); ayna.allowMSAA = false; ayna.cullingMask = ana.cullingMask; ayna.transform.position = new Vector3(k.x, 2 * y - k.y, k.z);
            Matrix4x4 R = Matrix4x4.identity; R.m11 = -1; R.m13 = 2 * y; ayna.worldToCameraMatrix = ana.worldToCameraMatrix * R; ayna.aspect = ana.aspect; ayna.ResetProjectionMatrix();
            // yolun altinda kalan hicbir sey yansimaya girmesin
            Vector3 p = ayna.worldToCameraMatrix.MultiplyPoint(new Vector3(k.x, y + .02f, k.z)), d = ayna.worldToCameraMatrix.MultiplyVector(Vector3.up).normalized; ayna.projectionMatrix = ayna.CalculateObliqueMatrix(new Vector4(d.x, d.y, d.z, -Vector3.Dot(p, d)));
            float g = QualitySettings.shadowDistance; int l = QualitySettings.pixelLightCount; QualitySettings.shadowDistance = 0; QualitySettings.pixelLightCount = 1; Shader.DisableKeyword("YANSIMA"); GL.invertCulling = true;
            try { ayna.Render(); } finally { GL.invertCulling = false; Shader.EnableKeyword("YANSIMA"); QualitySettings.shadowDistance = g; QualitySettings.pixelLightCount = l; }
        }
    }
}
