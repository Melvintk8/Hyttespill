using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>Lager spillet som Mac-app eller nettside i Build, så det kan spilles uten Unity.</summary>
public static class ByggApp
{
    [MenuItem("Hytte/Lag spillet som Mac-app")]
    public static void Mac()
    {
        Bygg("Build/Hyttespill.app", BuildTarget.StandaloneOSX);
    }

    [MenuItem("Hytte/Lag spillet som nettside")]
    public static void Nett()
    {
        PlayerSettings.WebGL.template = "PROJECT:Hytte";
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;  // Firebase Hosting komprimerer selv. Ferdig komprimerte filer blir pakket to ganger, og da starter ikke siden
        PlayerSettings.WebGL.decompressionFallback = false;
        PlayerSettings.WebGL.nameFilesAsHashes = true;                              // så ingen blir sittende med en gammel utgave
        PlayerSettings.WebGL.dataCaching = true;
        PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;       // LagringsFeil brukes i lagringen
        PlayerSettings.WebGL.initialMemorySize = 256;
        EditorUserBuildSettings.webGLBuildSubtarget = WebGLTextureSubtarget.ASTC;   // iPhone leser ikke formatet PC-er bruker, men PC-er klarer dette
        Bygg("Build/Nettside", BuildTarget.WebGL);
    }

    static void Bygg(string mappe, BuildTarget mal)
    {
        if (!File.Exists("Assets/Resources/firebase.json"))
        {
            Debug.LogError("Assets/Resources/firebase.json mangler. Uten den kan ingen logge inn.");
            return;
        }
        string sti = Path.GetFullPath(mappe);
        BuildReport r = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/Loftstue.unity" },
            locationPathName = sti,
            target = mal
        });
        if (r.summary.result != BuildResult.Succeeded) Debug.LogError("Spillet ble ikke laget. Se feilene over.");
        else
        {
            Debug.Log("Spillet er klart: " + sti);
            if (!Application.isBatchMode) EditorUtility.RevealInFinder(sti);
        }
    }
}
