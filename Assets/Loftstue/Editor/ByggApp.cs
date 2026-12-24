using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>Lager spillet som en vanlig Mac-app i Build/Hyttespill.app, så det kan spilles uten Unity.</summary>
public static class ByggApp
{
    [MenuItem("Hytte/Lag spillet som Mac-app")]
    public static void Mac()
    {
        if (!File.Exists("Assets/Resources/firebase.json"))
        {
            Debug.LogError("Assets/Resources/firebase.json mangler. Uten den kan ingen logge inn i appen.");
            return;
        }
        string sti = Path.GetFullPath("Build/Hyttespill.app");
        BuildReport r = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/Loftstue.unity" },
            locationPathName = sti,
            target = BuildTarget.StandaloneOSX
        });
        if (r.summary.result != BuildResult.Succeeded) Debug.LogError("Appen ble ikke laget. Se feilene over.");
        else
        {
            Debug.Log("Appen er klar: " + sti);
            if (!Application.isBatchMode) EditorUtility.RevealInFinder(sti);
        }
    }
}
