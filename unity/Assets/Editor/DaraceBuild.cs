using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>Adds a Darace menu to Unity: one click makes the web version in the repo's web folder.</summary>
public static class DaraceBuild
{
    const string Scene = "Assets/Scenes/Main.unity";

    [MenuItem("Darace/Build web game")]
    public static void Web()
    {
        if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL)) { EditorUtility.DisplayDialog("Web Build Support is missing", "In Unity Hub open Installs, choose Add modules for this Unity version, tick Web Build Support, then try again.", "OK"); return; }
        Settings();
        string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "../../web")); if (Directory.Exists(Path.Combine(folder, "Build"))) Directory.Delete(Path.Combine(folder, "Build"), true);
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { Scene }, locationPathName = folder, target = BuildTarget.WebGL, options = BuildOptions.None });
        if (report.summary.result == BuildResult.Succeeded) { Debug.Log("Web game ready in " + folder); EditorUtility.RevealInFinder(Path.Combine(folder, "index.html")); }
        else Debug.LogError("The web build failed. See the errors above.");
    }

    /// <summary>The settings of the web version. Unity Build Automation (Unity's own cloud) calls this before it builds: write DaraceBuild.Settings in the build target's Pre-Export Method.</summary>
    public static void Settings()
    {
        PlayerSettings.companyName = Darace.Config.Studio; PlayerSettings.productName = Darace.Config.GameName;
        PlayerSettings.WebGL.template = "PROJECT:Darace"; PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip; PlayerSettings.WebGL.decompressionFallback = false; PlayerSettings.WebGL.dataCaching = true;
        PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly; PlayerSettings.WebGL.nameFilesAsHashes = true; PlayerSettings.runInBackground = true; PlayerSettings.colorSpace = ColorSpace.Linear; PlayerSettings.SplashScreen.show = false;
        EditorUserBuildSettings.webGLBuildSubtarget = WebGLTextureSubtarget.ASTC; // the kind of picture phones can use directly
    }

    [MenuItem("Darace/Open main scene")]
    public static void Open() { if (UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) UnityEditor.SceneManagement.EditorSceneManager.OpenScene(Scene); }
}

/// <summary>Gives new pictures dropped into Resources/Sprites, Resources/Surfaces or Resources/Models the right settings.</summary>
public class SpriteDefaults : AssetPostprocessor
{
    public override uint GetVersion() => 4; // add 1 when the sizes below change, or Unity keeps the pictures it made before

    /// <summary>Keeps the web download small. This decides the size of every photo surface and model picture on the web: ordinary traffic, stations, stops, landmarks and the konda are never seen up close, so they get less (compared from the driving camera at 1080 x 1920: no difference to see; lorries get more, their load fills the screen when you pass one). peoplefar must stay sharp: phones draw everybody near with it. The bodaboda's and the bajaji's are twice as wide, because the driver has a picture of his own beside them.</summary>
    void ForPhones()
    {
        string file = Path.GetFileNameWithoutExtension(assetPath); string of = file.EndsWith("_m") ? file.Substring(0, file.Length - 2) : file; bool detail = file != of, traffic = file.StartsWith("traffic_") && !file.StartsWith("traffic_truck"), small = file.StartsWith("traffic_") || System.Array.IndexOf(new[] { "stops", "stationsfar", "oldstation", "sgr", "tazara", "magufuli", "mwenge", "konda", "askarimonument", "clocktower", "uhurumonument", "stjoseph", "azaniafront", "stpeter", "kariakoomarket", "stadium", "mkapatower", "pspftower", "tpatower", "jubileetowers", "airport", "millenniumtowers", "eaclc", "mlimanicity", "oceanroad", "agakhan", "seacliff", "slipway", "beachbar", "ferryboat", "ferryterminal", "fishmarket", "statehouse", "jnicc", "hyatt", "porttower", "petrolstation", "clinic", "hotel", "officetower", "villa", "oldboma", "cityhall", "oldpostoffice", "atimanhouse", "ritatower", "joharirotana", "harbourview", "zanzibarferry", "nbchouse", "newafrica" }, of) >= 0, wide = file == "boda" || file == "bajaji" || file == "boda_m" || file == "bajaji_m", fine = detail || file == "leaves" || file == "skydome" || file == "houses" || file == "stops"; var t = (TextureImporter)assetImporter; var s = t.GetPlatformTextureSettings("WebGL");
        s.overridden = true; s.format = fine ? TextureImporterFormat.ASTC_6x6 : TextureImporterFormat.ASTC_8x8; s.maxTextureSize = file == "skydome" ? 2048 : (detail ? 512 : 1024) / (traffic ? 4 : small ? 2 : 1) * (wide ? 2 : 1); t.SetPlatformTextureSettings(s);
    }
    void OnPreprocessTexture()
    {
        if (assetPath.StartsWith("Assets/Resources/Surfaces/") || assetPath.StartsWith("Assets/Resources/Models/")) ForPhones();
        if ((assetPath.StartsWith("Assets/Resources/Surfaces/") || assetPath.StartsWith("Assets/Resources/Models/")) && assetImporter.importSettingsMissing) { var p = (TextureImporter)assetImporter; bool detail = assetPath.EndsWith("_m.png"); p.sRGBTexture = !detail; p.wrapMode = TextureWrapMode.Repeat; p.anisoLevel = 4; p.maxTextureSize = detail ? 512 : 1024; return; }
        if (!assetPath.StartsWith("Assets/Resources/Sprites/") || !assetImporter.importSettingsMissing) return;
        var t = (TextureImporter)assetImporter; t.textureType = TextureImporterType.Sprite; t.spriteImportMode = SpriteImportMode.Single; t.spritePixelsPerUnit = 64; t.mipmapEnabled = true; t.alphaIsTransparency = true; t.textureCompression = TextureImporterCompression.Uncompressed;
    }
}
