using UnityEngine;

namespace Ceyobeam
{
    /// <summary>Kalici ayarlar + grafik kademeleri. Varsayilan: Dusuk.</summary>
    public static class Ayar
    {
        public static readonly string[] GrafikAd = { "Düşük", "Orta", "Yüksek" };
        public static int Grafik { get { return PlayerPrefs.GetInt("grafik", 0); } set { PlayerPrefs.SetInt("grafik", value); PlayerPrefs.Save(); Uygula(); } }
        public static bool Destek { get { return PlayerPrefs.GetInt("destek", 1) == 1; } set { PlayerPrefs.SetInt("destek", value ? 1 : 0); PlayerPrefs.Save(); } }
        public static bool Ses { get { return PlayerPrefs.GetInt("ses", 1) == 1; } set { PlayerPrefs.SetInt("ses", value ? 1 : 0); PlayerPrefs.Save(); AudioListener.volume = value ? 1 : 0; } }
        public static bool Egim { get { return PlayerPrefs.GetInt("egim", 0) == 1; } set { PlayerPrefs.SetInt("egim", value ? 1 : 0); PlayerPrefs.Save(); } }
        public static bool Fps { get { return PlayerPrefs.GetInt("fps", 1) == 1; } set { PlayerPrefs.SetInt("fps", value ? 1 : 0); PlayerPrefs.Save(); } }

        static int ekranW, ekranH;
        public static float Uzak { get { return Grafik == 0 ? 420 : Grafik == 1 ? 750 : 1500; } }

        public static void Uygula()
        {
            int g = Mathf.Clamp(Grafik, 0, 2);
            if (ekranW == 0) { ekranW = Mathf.Max(Screen.width, Screen.height); ekranH = Mathf.Min(Screen.width, Screen.height); }
            QualitySettings.vSyncCount = 0; Application.targetFrameRate = g == 0 ? 60 : 60;
            QualitySettings.shadows = g == 0 ? ShadowQuality.Disable : g == 1 ? ShadowQuality.HardOnly : ShadowQuality.All;
            QualitySettings.shadowResolution = g == 2 ? ShadowResolution.VeryHigh : ShadowResolution.Medium;
            QualitySettings.shadowDistance = g == 2 ? 130 : 55; QualitySettings.shadowCascades = g == 2 ? 4 : 1; QualitySettings.shadowProjection = ShadowProjection.StableFit;
            QualitySettings.antiAliasing = g == 2 ? 4 : 0; QualitySettings.pixelLightCount = g == 2 ? 3 : 1;
            QualitySettings.anisotropicFiltering = g == 0 ? AnisotropicFiltering.Disable : AnisotropicFiltering.ForceEnable;
            QualitySettings.globalTextureMipmapLimit = 0; QualitySettings.realtimeReflectionProbes = g > 0;
            QualitySettings.lodBias = 1;
#if UNITY_ANDROID && !UNITY_EDITOR
            int hedef = g == 0 ? 720 : g == 1 ? 900 : 1440; float k = Mathf.Min(1f, hedef / (float)ekranH);
            Screen.SetResolution(Mathf.RoundToInt(ekranW * k), Mathf.RoundToInt(ekranH * k), true);
#endif
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogColor = new Color(.70f, .78f, .86f); RenderSettings.fogStartDistance = Uzak * .45f; RenderSettings.fogEndDistance = Uzak * .98f;
            if (Oyun.I != null) Oyun.I.GrafikDegisti(g);
        }
    }
}
