using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Hytte.Kjeller;
using UnityEngine;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;

/// <summary>Bildene som er vist siden spillet startet.</summary>
public class Bildearkiv
{
    readonly Func<IBildelager> lager;
    readonly Dictionary<string, Task<Texture2D>> hentet = new Dictionary<string, Task<Texture2D>>();

    public Bildearkiv(Func<IBildelager> lager)
    {
        this.lager = lager;
    }

    /// <summary>Null når bildet mangler eller ikke kunne hentes. Et bilde som ikke kunne hentes, prøves på nytt neste gang.</summary>
    public Task<Texture2D> HentAsync(string id)
    {
        if (string.IsNullOrEmpty(id)) return Task.FromResult<Texture2D>(null);
        if (!hentet.TryGetValue(id, out Task<Texture2D> t)) hentet[id] = t = LesAsync(id);
        return t;
    }

    async Task<Texture2D> LesAsync(string id)
    {
        try
        {
            byte[] jpg = await lager().HentAsync(id);
            return jpg == null ? null : Bildefil.Tekstur(jpg);
        }
        catch (LagringsFeil e)
        {
            Debug.LogWarning(e.Message);
            await Task.Yield();         // så den ligger i hentet før den fjernes
            hentet.Remove(id);
            return null;
        }
    }

    public void Tom()
    {
        foreach (Task<Texture2D> t in hentet.Values)
            if (t.IsCompleted && !t.IsFaulted && t.Result != null) Object.Destroy(t.Result);
        hentet.Clear();
    }
}

/// <summary>Velger en bildefil på maskinen, og gjør den liten nok til databasen.</summary>
public static class Bildefil
{
    const int MaksBredde = 900, MaksHoyde = 1200;

    static bool Mac => Application.platform == RuntimePlatform.OSXPlayer || Application.platform == RuntimePlatform.OSXEditor;
    static bool Windows => Application.platform == RuntimePlatform.WindowsPlayer || Application.platform == RuntimePlatform.WindowsEditor;

    /// <summary>En egen app for iPhone ville trengt sin egen bildevelger. På nettsiden tar nettleseren seg av det.</summary>
    public static bool KanVelge => Mac || Windows || Nettleser.Aktiv;

#if UNITY_WEBGL && !UNITY_EDITOR
    public static Task<byte[]> VelgAsync() => Nettleser.VelgBildeAsync(MaksBredde, MaksHoyde, FirestoreBildelager.MaksStorrelse);
    public static Task<byte[]> VelgListeAsync() => Nettleser.VelgListeAsync();
    public static Task<byte[]> VelgBildepakkeAsync() => Nettleser.VelgBildepakkeAsync();
#else
    /// <summary>Null når brukeren avbryter. Kaster LagringsFeil når filen ikke kan brukes.</summary>
    public static async Task<byte[]> VelgAsync()
    {
        string sti = await VelgFilAsync("Velg et bilde av flasken", "\"public.image\"", "Bilder (JPG, PNG)\0*.jpg;*.jpeg;*.png\0");
        return string.IsNullOrEmpty(sti) ? null : await LesAsync(sti);
    }

    static async Task<string> VelgFilAsync(string tittel, string macTyper, string windowsFilter) =>
        Mac ? await Task.Run(() => VelgMac(tittel, macTyper)) : VelgWindows(tittel, windowsFilter);

    /// <summary>Kjellerlisten fra Vivino. Null når brukeren avbryter.</summary>
    public static async Task<byte[]> VelgListeAsync()
    {
        return Les(await VelgFilAsync("Velg listen fra Vivino", "\"org.openxmlformats.spreadsheetml.sheet\", \"public.comma-separated-values-text\"", "Liste fra Vivino (XLSX, CSV)\0*.xlsx;*.csv\0"), Nettleser.MaksListe);
    }

    /// <summary>Zip-filen med flaskebilder. Null når brukeren avbryter.</summary>
    public static async Task<byte[]> VelgBildepakkeAsync() =>
        Les(await VelgFilAsync("Velg filen med flaskebilder", "\"public.zip-archive\"", "Flaskebilder (ZIP)\0*.zip\0"), Nettleser.MaksBildepakke);

    static byte[] Les(string sti, int maks)
    {
        if (string.IsNullOrEmpty(sti)) return null;
        try
        {
            if (new FileInfo(sti).Length > maks) throw new LagringsFeil("Filen er for stor.");
            return File.ReadAllBytes(sti);
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { throw new LagringsFeil("Fikk ikke åpnet filen.", e); }
    }

    public static async Task<byte[]> LesAsync(string sti)
    {
        string midlertidig = null;
        try
        {
            string type = Path.GetExtension(sti).ToLowerInvariant();
            if (type != ".jpg" && type != ".jpeg" && type != ".png")
            {
                if (!Mac) throw new LagringsFeil("Velg et bilde av typen JPG eller PNG.");
                // Bilder fra iPhone er ofte HEIC, som Unity ikke leser. macOS kan gjøre dem om.
                midlertidig = Path.Combine(Application.temporaryCachePath, Guid.NewGuid().ToString("N") + ".jpg");
                string ut = midlertidig;
                await Task.Run(() => Start("/usr/bin/sips", "-s", "format", "jpeg", sti, "--out", ut));
                if (!File.Exists(ut)) throw new LagringsFeil("Bildet kunne ikke leses.");
                sti = ut;
            }
            return Krymp(File.ReadAllBytes(sti));
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
        {
            throw new LagringsFeil("Fikk ikke åpnet bildet.", e);
        }
        finally
        {
            if (midlertidig != null) File.Delete(midlertidig);
        }
    }

#endif

    /// <summary>Null når innholdet ikke er et bilde.</summary>
    public static Texture2D Tekstur(byte[] fil)
    {
        var t = new Texture2D(2, 2, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
        if (t.LoadImage(fil)) return t;
        Object.Destroy(t);
        return null;
    }

    public static byte[] Krymp(byte[] fil)
    {
        Texture2D inn = Tekstur(fil);
        if (inn == null) throw new LagringsFeil("Filen er ikke et bilde som kan brukes.");
        int retning = Retning(fil);
        bool pasiden = retning >= 5;
        int b = pasiden ? inn.height : inn.width, h = pasiden ? inn.width : inn.height;
        float skala = Mathf.Min(1f, (float)MaksBredde / b, (float)MaksHoyde / h);
        int bredde = Mathf.Max(1, Mathf.RoundToInt((pasiden ? h : b) * skala)), hoyde = Mathf.Max(1, Mathf.RoundToInt((pasiden ? b : h) * skala));

        RenderTexture rt = RenderTexture.GetTemporary(bredde, hoyde, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB), for_ = RenderTexture.active;
        Graphics.Blit(inn, rt);
        RenderTexture.active = rt;
        var ut = new Texture2D(bredde, hoyde, TextureFormat.RGB24, false);
        ut.ReadPixels(new Rect(0, 0, bredde, hoyde), 0, 0);
        RenderTexture.active = for_;
        RenderTexture.ReleaseTemporary(rt);
        Object.Destroy(inn);

        ut = Snu(ut, retning);
        byte[] jpg = null;
        foreach (int kvalitet in new[] { 82, 65, 45 })
        {
            jpg = ut.EncodeToJPG(kvalitet);
            if (jpg.Length <= FirestoreBildelager.MaksStorrelse) break;
        }
        Object.Destroy(ut);
        return jpg;
    }

    /// <summary>Kameraet lagrer hvordan det ble holdt som et tall fra 1 til 8. Bildet snus så det står riktig vei.</summary>
    static Texture2D Snu(Texture2D t, int retning)
    {
        if (retning <= 1) return t;
        int b = t.width, h = t.height;
        bool pasiden = retning >= 5;
        int nb = pasiden ? h : b, nh = pasiden ? b : h;
        Color32[] fra = t.GetPixels32(), til = new Color32[fra.Length];
        for (int y = 0; y < nh; y++)
            for (int x = 0; x < nb; x++)
            {
                // Regnet med y nedover, slik standarden gjør
                int ny = nh - 1 - y, kx, ky;
                switch (retning)
                {
                    case 2: kx = b - 1 - x; ky = ny; break;
                    case 3: kx = b - 1 - x; ky = h - 1 - ny; break;
                    case 4: kx = x; ky = h - 1 - ny; break;
                    case 5: kx = ny; ky = x; break;
                    case 6: kx = ny; ky = h - 1 - x; break;
                    case 7: kx = b - 1 - ny; ky = h - 1 - x; break;
                    default: kx = b - 1 - ny; ky = x; break;
                }
                til[y * nb + x] = fra[(h - 1 - ky) * b + kx];
            }
        Object.Destroy(t);
        var ut = new Texture2D(nb, nh, TextureFormat.RGB24, false);
        ut.SetPixels32(til);
        ut.Apply();
        return ut;
    }

    /// <summary>Leser retningen (EXIF 0x0112) fra en JPEG. 1 når den mangler.</summary>
    static int Retning(byte[] d)
    {
        if (d.Length < 4 || d[0] != 0xFF || d[1] != 0xD8) return 1;
        int i = 2;
        while (i + 4 < d.Length && d[i] == 0xFF && d[i + 1] != 0xDA)
        {
            int lengde = d[i + 2] << 8 | d[i + 3], start = i + 10;
            if (d[i + 1] == 0xE1 && start + 8 < d.Length && d[i + 4] == 'E' && d[i + 5] == 'x' && d[i + 6] == 'i' && d[i + 7] == 'f')
            {
                bool liten = d[start] == 'I';
                int To(int p) => p + 1 >= d.Length ? 0 : liten ? d[p] | d[p + 1] << 8 : d[p] << 8 | d[p + 1];
                int ifd = start + (liten ? To(start + 4) : To(start + 6));
                for (int n = 0, antall = To(ifd); n < antall; n++)
                    if (To(ifd + 2 + n * 12) == 0x0112)
                    {
                        int r = To(ifd + 2 + n * 12 + 8);
                        return r >= 1 && r <= 8 ? r : 1;
                    }
                return 1;
            }
            i += 2 + lengde;
        }
        return 1;
    }

#if !UNITY_WEBGL || UNITY_EDITOR
    // --- Filvelgere ---------------------------------------------------------------------

    static string VelgMac(string tittel, string typer) => Start("/usr/bin/osascript", "-e", "activate", "-e",
        $"POSIX path of (choose file with prompt \"{tittel}\" of type {{{typer}}})").Trim();

    static string Start(string program, params string[] argumenter)
    {
        var info = new ProcessStartInfo(program) { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true };
        foreach (string a in argumenter) info.ArgumentList.Add(a);
        try
        {
            using (Process p = Process.Start(info))
            {
                p.ErrorDataReceived += (_, __) => { };
                p.BeginErrorReadLine();
                string ut = p.StandardOutput.ReadToEnd();
                p.WaitForExit();
                return p.ExitCode == 0 ? ut : "";
            }
        }
        catch (Exception e) when (e is System.ComponentModel.Win32Exception || e is InvalidOperationException) { return ""; }
    }

#if UNITY_IOS && !UNITY_EDITOR
    static string VelgWindows(string tittel, string filter) => "";
#else
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    class ApneFil
    {
        public int storrelse = Marshal.SizeOf(typeof(ApneFil));
        public IntPtr eier, instans;
        public string filter;
        public string egetFilter;
        public int maksEgetFilter, filterNr = 1;
        public IntPtr fil;
        public int maksFil = 1024;
        public string filtittel;
        public int maksFiltittel;
        public string mappe, tittel;
        public int flagg = 0x00080000 | 0x00001000 | 0x00000800 | 0x00000008;     // utforsker, filen må finnes, stien må finnes, ikke bytt mappe
        public short filstart, endelse;
        public string standardendelse;
        public IntPtr egne, krok;
        public string mal;
        public IntPtr reservert;
        public int reservert2, flagg2;
    }

    [DllImport("comdlg32.dll", CharSet = CharSet.Unicode)]
    static extern bool GetOpenFileNameW([In, Out] ApneFil valg);

    static string VelgWindows(string tittel, string filter)
    {
        var valg = new ApneFil { tittel = tittel, filter = filter };
        valg.fil = Marshal.AllocHGlobal(valg.maksFil * 2);
        try
        {
            Marshal.WriteInt16(valg.fil, 0);
            return GetOpenFileNameW(valg) ? Marshal.PtrToStringUni(valg.fil) : "";
        }
        finally { Marshal.FreeHGlobal(valg.fil); }
    }
#endif
#endif
}
