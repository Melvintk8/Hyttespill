using System;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Hytte.Kjeller;
using UnityEngine;

/// <summary>Det spillet må be nettleseren om når det kjører som nettside. Javaskriptet ligger i Plugins/WebGL.</summary>
public class Nettleser : MonoBehaviour
{
    public static bool Aktiv => Application.platform == RuntimePlatform.WebGLPlayer;

    static Nettleser mottaker;
    static TaskCompletionSource<byte[]> venter;

#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")] static extern int HytteErBeroring();
    [DllImport("__Internal")] static extern void HytteVelgBilde(string objekt, int maksB, int maksH, int maksByte);
    [DllImport("__Internal")] static extern void HytteLastNed(string filnavn, string innhold, string type);
#else
    static int HytteErBeroring() => 0;
    static void HytteVelgBilde(string objekt, int maksB, int maksH, int maksByte) { }
    static void HytteLastNed(string filnavn, string innhold, string type) { }
#endif

    public static bool ErBeroring() => HytteErBeroring() == 1;

    public static void LastNed(string filnavn, string innhold, string type) => HytteLastNed(filnavn, innhold, type);

    /// <summary>Null når brukeren avbryter. Kaster LagringsFeil når filen ikke er et bilde nettleseren kan lese.</summary>
    public static Task<byte[]> VelgBildeAsync(int maksBredde, int maksHoyde, int maksByte)
    {
        if (mottaker == null) mottaker = new GameObject("Nettleser").AddComponent<Nettleser>();
        venter?.TrySetResult(null);         // eldre nettlesere sier ikke fra når noen avbryter
        venter = new TaskCompletionSource<byte[]>();
        HytteVelgBilde(mottaker.name, maksBredde, maksHoyde, maksByte);
        return venter.Task;
    }

    /// <summary>Kalles fra javaskriptet.</summary>
    void BildeValgt(string svar)
    {
        TaskCompletionSource<byte[]> t = venter;
        venter = null;
        if (svar == "") t?.TrySetResult(null);
        else if (svar == "feil") t?.TrySetException(new LagringsFeil("Bildet kunne ikke leses. Prøv et JPG- eller PNG-bilde."));
        else t?.TrySetResult(Convert.FromBase64String(svar));
    }
}
