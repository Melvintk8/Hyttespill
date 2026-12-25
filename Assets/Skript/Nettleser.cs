using System;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Hytte.Kjeller;
using UnityEngine;

/// <summary>Det spillet må be nettleseren om når det kjører som nettside. Javaskriptet ligger i Plugins/WebGL.</summary>
public class Nettleser : MonoBehaviour
{
    public static bool Aktiv => Application.platform == RuntimePlatform.WebGLPlayer;

    public const int MaksListe = 5000000, MaksBildepakke = 20000000;

    static Nettleser mottaker;
    static TaskCompletionSource<byte[]> venter;
    static string feilmelding;

#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")] static extern int HytteErBeroring();
    [DllImport("__Internal")] static extern void HytteVelgBilde(string objekt, int maksB, int maksH, int maksByte);
    [DllImport("__Internal")] static extern void HytteVelgFil(string objekt, string typer, int maksByte);
    [DllImport("__Internal")] static extern void HytteLastNed(string filnavn, string innhold, string type);
#else
    static int HytteErBeroring() => 0;
    static void HytteVelgBilde(string objekt, int maksB, int maksH, int maksByte) { }
    static void HytteVelgFil(string objekt, string typer, int maksByte) { }
    static void HytteLastNed(string filnavn, string innhold, string type) { }
#endif

    public static bool ErBeroring() => HytteErBeroring() == 1;

    public static void LastNed(string filnavn, string innhold, string type) => HytteLastNed(filnavn, innhold, type);

    /// <summary>Null når brukeren avbryter. Kaster LagringsFeil når filen ikke er et bilde nettleseren kan lese.</summary>
    public static Task<byte[]> VelgBildeAsync(int maksBredde, int maksHoyde, int maksByte)
    {
        Vent("Bildet kunne ikke leses. Prøv et JPG- eller PNG-bilde.");
        HytteVelgBilde(mottaker.name, maksBredde, maksHoyde, maksByte);
        return venter.Task;
    }

    /// <summary>Kjellerlisten fra Vivino. Null når brukeren avbryter.</summary>
    public static Task<byte[]> VelgListeAsync()
    {
        Vent("Filen kunne ikke leses. Velg listen du eksporterte fra Vivino.");
        HytteVelgFil(mottaker.name, ".xlsx,.csv", MaksListe);
        return venter.Task;
    }

    /// <summary>Zip-filen med flaskebilder. Null når brukeren avbryter.</summary>
    public static Task<byte[]> VelgBildepakkeAsync()
    {
        Vent("Filen kunne ikke leses. Velg filen med flaskebilder.");
        HytteVelgFil(mottaker.name, ".zip", MaksBildepakke);
        return venter.Task;
    }

    static void Vent(string vedFeil)
    {
        if (mottaker == null) mottaker = new GameObject("Nettleser").AddComponent<Nettleser>();
        venter?.TrySetResult(null);         // eldre nettlesere sier ikke fra når noen avbryter
        venter = new TaskCompletionSource<byte[]>();
        feilmelding = vedFeil;
    }

    /// <summary>Kalles fra javaskriptet.</summary>
    void BildeValgt(string svar)
    {
        TaskCompletionSource<byte[]> t = venter;
        venter = null;
        if (svar == "") t?.TrySetResult(null);
        else if (svar == "feil") t?.TrySetException(new LagringsFeil(feilmelding));
        else t?.TrySetResult(Convert.FromBase64String(svar));
    }
}
