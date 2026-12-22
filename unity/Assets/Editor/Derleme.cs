using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Komut satirindan derleme: Derleme.Android ve Derleme.Linux</summary>
public static class Derleme
{
    const string Sahne = "Assets/Ceyobeam.unity";

    static string Arg(string ad) { string[] a = Environment.GetCommandLineArgs(); for (int i = 0; i < a.Length - 1; i++) if (a[i] == ad) return a[i + 1]; return null; }

    static bool emulator;

    static void Hazirla()
    {
        AssetDatabase.Refresh();
        EditorSceneManager.SaveScene(EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single), Sahne);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Sahne, true) };
        PlayerSettings.companyName = "ceyo0134"; PlayerSettings.productName = "Ceyobeam"; PlayerSettings.colorSpace = ColorSpace.Linear;
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.ceyo.ceyobeam");
        string s = Arg("-ceyoSurum") ?? "1.0"; PlayerSettings.bundleVersion = s; int kod; string[] p = s.Split('.'); PlayerSettings.Android.bundleVersionCode = int.TryParse(p[p.Length - 1], out kod) ? Mathf.Max(1, kod) : 1;
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation; PlayerSettings.allowedAutorotateToPortrait = false; PlayerSettings.allowedAutorotateToPortraitUpsideDown = false; PlayerSettings.allowedAutorotateToLandscapeLeft = true; PlayerSettings.allowedAutorotateToLandscapeRight = true;
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP); PlayerSettings.SetIl2CppCompilerConfiguration(NamedBuildTarget.Android, Il2CppCompilerConfiguration.Master);
        PlayerSettings.Android.targetArchitectures = emulator ? AndroidArchitecture.X86_64 : AndroidArchitecture.ARMv7 | AndroidArchitecture.ARM64; PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)26;
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false); PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });
        PlayerSettings.SetMobileMTRendering(NamedBuildTarget.Android, true); PlayerSettings.Android.startInFullscreen = true; PlayerSettings.stripEngineCode = true;
        PlayerSettings.SplashScreen.backgroundColor = new Color(.03f, .04f, .06f); PlayerSettings.Android.useCustomKeystore = true; PlayerSettings.Android.keystoreName = Path.GetFullPath("Araclar/deneme.keystore"); PlayerSettings.Android.keystorePass = "android"; PlayerSettings.Android.keyaliasName = "androiddebugkey"; PlayerSettings.Android.keyaliasPass = "android";   // yalnizca elden dagitilan deneme surumleri; Play Store icin ayri, gizli anahtar kullanilmali PlayerSettings.accelerometerFrequency = 60;
        // calisirken degistirilen sis ve golge secenekleri derlemede kalsin
        SerializedObject gs = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset")[0]);
        Ata(gs, "m_FogStripping", 1); Ata(gs, "m_FogKeepLinear", 1); Ata(gs, "m_FogKeepExp", 0); Ata(gs, "m_FogKeepExp2", 0); gs.ApplyModifiedPropertiesWithoutUndo();
        foreach (string f in new[] { "far", "lastik", "fren", "ikon" })
        {
            TextureImporter t = AssetImporter.GetAtPath("Assets/Resources/Arac/" + f + ".png") as TextureImporter; if (t == null) continue; t.maxTextureSize = 1024; t.mipmapEnabled = f != "ikon"; t.textureCompression = f == "ikon" ? TextureImporterCompression.Uncompressed : TextureImporterCompression.CompressedHQ; t.SaveAndReimport();
        }
        Texture2D ik = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Arac/ikon.png"); if (ik != null) PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { ik }, IconKind.Any);
        AssetDatabase.SaveAssets();
    }
    static void Ata(SerializedObject o, string ad, int v) { SerializedProperty p = o.FindProperty(ad); if (p == null) { Debug.LogWarning("ayar yok: " + ad); return; } if (p.propertyType == SerializedPropertyType.Boolean) p.boolValue = v != 0; else p.intValue = v; }

    static void Yap(BuildTarget t, BuildTargetGroup g, string varsayilan)
    {
        try
        {
            Hazirla(); string yol = Arg("-customBuildPath"); if (string.IsNullOrEmpty(yol)) yol = varsayilan; Directory.CreateDirectory(Path.GetDirectoryName(yol));
            if (t == BuildTarget.StandaloneLinux64) { PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x); PlayerSettings.fullScreenMode = FullScreenMode.Windowed; PlayerSettings.SetUseDefaultGraphicsAPIs(t, false); PlayerSettings.SetGraphicsAPIs(t, new[] { GraphicsDeviceType.OpenGLCore }); }
            else EditorUserBuildSettings.buildAppBundle = yol.EndsWith(".aab");
            BuildReport r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { Sahne }, locationPathName = yol, target = t, targetGroup = g, options = BuildOptions.None });
            Debug.Log("[CEYOBEAM] derleme " + r.summary.result + " " + r.summary.totalSize / 1048576 + " MB, hata " + r.summary.totalErrors);
            if (r.summary.result != BuildResult.Succeeded) throw new Exception("Derleme basarisiz: " + r.summary.result);
        }
        catch (Exception e) { Debug.LogError("[CEYOBEAM] DERLEME HATASI: " + e); EditorApplication.Exit(1); }
    }
    public static void Android() { Yap(BuildTarget.Android, BuildTargetGroup.Android, "build/Android/Ceyobeam.apk"); }
    /// <summary>Yalnizca sanal telefonda (x86-64) deneme icin; kullaniciya verilmez.</summary>
    public static void AndroidEmulator() { emulator = true; Android(); }
    public static void Linux() { Yap(BuildTarget.StandaloneLinux64, BuildTargetGroup.Standalone, "build/StandaloneLinux64/Ceyobeam"); }
}
