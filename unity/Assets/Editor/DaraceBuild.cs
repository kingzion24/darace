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
        PlayerSettings.companyName = Darace.Config.Studio; PlayerSettings.productName = Darace.Config.GameName;
        PlayerSettings.WebGL.template = "PROJECT:Darace"; PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip; PlayerSettings.WebGL.decompressionFallback = false; PlayerSettings.WebGL.dataCaching = true;
        PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly; PlayerSettings.WebGL.nameFilesAsHashes = true; PlayerSettings.runInBackground = true; PlayerSettings.colorSpace = ColorSpace.Linear;
        EditorUserBuildSettings.webGLBuildSubtarget = WebGLTextureSubtarget.ASTC; // the kind of picture phones can use directly
        string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "../../web")); if (Directory.Exists(Path.Combine(folder, "Build"))) Directory.Delete(Path.Combine(folder, "Build"), true);
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { Scene }, locationPathName = folder, target = BuildTarget.WebGL, options = BuildOptions.None });
        if (report.summary.result == BuildResult.Succeeded) { Debug.Log("Web game ready in " + folder); EditorUtility.RevealInFinder(Path.Combine(folder, "index.html")); }
        else Debug.LogError("The web build failed. See the errors above.");
    }

    [MenuItem("Darace/Open main scene")]
    public static void Open() { if (UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) UnityEditor.SceneManagement.EditorSceneManager.OpenScene(Scene); }
}

/// <summary>Gives new pictures dropped into Resources/Sprites, Resources/Surfaces or Resources/Models the right settings.</summary>
public class SpriteDefaults : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if ((assetPath.StartsWith("Assets/Resources/Surfaces/") || assetPath.StartsWith("Assets/Resources/Models/")) && assetImporter.importSettingsMissing) { var p = (TextureImporter)assetImporter; bool detail = assetPath.EndsWith("_m.png"); p.sRGBTexture = !detail; p.wrapMode = TextureWrapMode.Repeat; p.anisoLevel = 4; p.maxTextureSize = detail ? 512 : 1024; return; }
        if (!assetPath.StartsWith("Assets/Resources/Sprites/") || !assetImporter.importSettingsMissing) return;
        var t = (TextureImporter)assetImporter; t.textureType = TextureImporterType.Sprite; t.spriteImportMode = SpriteImportMode.Single; t.spritePixelsPerUnit = 64; t.mipmapEnabled = true; t.alphaIsTransparency = true; t.textureCompression = TextureImporterCompression.Uncompressed;
    }
}
