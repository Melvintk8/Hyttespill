using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Legger hendene på Spiller og kobler dem til Hand. Modellen kommer fra Blender/scripts/build_hender.py.
/// Kan kjøres flere ganger. Resten av scenen påvirkes ikke.
/// </summary>
public static class ByggHender
{
    const string Rot = "Assets/Loftstue/";

    [MenuItem("Hytte/Legg hendene i scenen")]
    public static void IScenen()
    {
        Bygg();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
    }

    public static void Bygg()
    {
        var modell = (ModelImporter)AssetImporter.GetAtPath(Rot + "Modeller/Hand.fbx");
        modell.bakeAxisConversion = true;
        modell.importAnimation = modell.importCameras = modell.importLights = false;
        modell.animationType = ModelImporterAnimationType.None;
        modell.importBlendShapes = modell.isReadable = true;
        modell.importNormals = modell.importBlendShapeNormals = ModelImporterNormals.Calculate;
        modell.normalSmoothingAngle = 180f;
        modell.materialImportMode = ModelImporterMaterialImportMode.None;
        modell.SaveAndReimport();

        // Rekkefølgen er den samme som i modellen
        Material[] materialer =
        {
            Materiale("M_Hud", new Color(0.88f, 0.86f, 0.85f), 0.34f, "hud_farge.png"),
            Materiale("M_Negl", new Color(0.72f, 0.54f, 0.47f), 0.5f),
            Materiale("M_Genser", new Color(0.17f, 0.20f, 0.25f), 0.05f)
        };

        GameObject spiller = GameObject.Find("Spiller");
        Transform kamera = spiller.GetComponentInChildren<Camera>(true).transform, gammel = kamera.Find("Hender");
        if (gammel != null) Object.DestroyImmediate(gammel.gameObject);
        Transform rot = Ny("Hender", kamera), hoyre = Ny("Hoyre", rot), venstre = Ny("Venstre", rot);
        venstre.localScale = new Vector3(-1f, 1f, 1f);
        Mesh mesh = Handmesh();
        SkinnedMeshRenderer flate = Hand(hoyre, mesh, materialer);
        Hand(venstre, mesh, materialer);

        // Flasken ligger mot håndflaten, med halsen ut på tommelsiden. Origo er bunnen av flasken.
        Transform grep = Ny("Flaskegrep", hoyre);
        grep.localPosition = new Vector3(0.10f, -0.054f, 0.073f);
        grep.localRotation = Quaternion.LookRotation(Vector3.right, Vector3.up);

        if (!spiller.TryGetComponent(out Hender hender)) hender = spiller.AddComponent<Hender>();
        var so = new SerializedObject(hender);
        so.FindProperty("kamera").objectReferenceValue = kamera;
        so.FindProperty("rot").objectReferenceValue = rot.gameObject;
        so.FindProperty("hoyre").objectReferenceValue = hoyre;
        so.FindProperty("venstre").objectReferenceValue = venstre;
        so.FindProperty("hoyreFlate").objectReferenceValue = flate;
        so.FindProperty("flaskegrep").objectReferenceValue = grep;
        so.ApplyModifiedPropertiesWithoutUndo();
        so = new SerializedObject(spiller.GetComponent<Hand>());
        so.FindProperty("hender").objectReferenceValue = hender;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static Transform Ny(string navn, Transform forelder)
    {
        Transform t = new GameObject(navn).transform;
        t.SetParent(forelder, false);
        return t;
    }

    /// <summary>
    /// Kopierer modellen til Hand.asset med normaler regnet ut på nytt for hver stilling.
    /// De Unity lager ved import, gir mørke flekker på huden når hånden griper.
    /// </summary>
    static Mesh Handmesh()
    {
        Mesh kilde = null;
        foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(Rot + "Modeller/Hand.fbx"))
            if (o is Mesh m) kilde = m;

        Vector3[] punkter = kilde.vertices;
        // Punkter på samme sted deles av flere flater langs skjøtene i teksturen, og må få samme normal
        var steder = new Dictionary<Vector3, int>();
        var sted = new int[punkter.Length];
        var trekanter = new List<int[]>();
        for (int i = 0; i < punkter.Length; i++)
        {
            if (!steder.TryGetValue(punkter[i], out int nr)) steder.Add(punkter[i], nr = steder.Count);
            sted[i] = nr;
        }
        for (int i = 0; i < kilde.subMeshCount; i++) trekanter.Add(kilde.GetTriangles(i));

        Vector3[] hvile = Normaler(punkter, sted, steder.Count, trekanter);
        string sti = Rot + "Modeller/Hand.asset";
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(sti);
        bool ny = mesh == null;
        if (ny) mesh = new Mesh();
        mesh.Clear();
        mesh.name = "Hand";
        mesh.vertices = punkter;
        mesh.uv = kilde.uv;
        mesh.normals = hvile;
        mesh.subMeshCount = trekanter.Count;
        for (int i = 0; i < trekanter.Count; i++) mesh.SetTriangles(trekanter[i], i);
        mesh.ClearBlendShapes();
        for (int s = 0; s < kilde.blendShapeCount; s++)
        {
            var flytt = new Vector3[punkter.Length];
            kilde.GetBlendShapeFrameVertices(s, 0, flytt, null, null);
            var stilt = new Vector3[punkter.Length];
            for (int i = 0; i < stilt.Length; i++) stilt[i] = punkter[i] + flytt[i];
            Vector3[] normaler = Normaler(stilt, sted, steder.Count, trekanter);
            for (int i = 0; i < normaler.Length; i++) normaler[i] -= hvile[i];
            mesh.AddBlendShapeFrame(kilde.GetBlendShapeName(s), 100f, flytt, normaler, null);
        }
        mesh.RecalculateBounds();
        if (ny) AssetDatabase.CreateAsset(mesh, sti);
        EditorUtility.SetDirty(mesh);
        AssetDatabase.SaveAssets();
        return mesh;
    }

    static Vector3[] Normaler(Vector3[] p, int[] sted, int antall, List<int[]> trekanter)
    {
        var sum = new Vector3[antall];
        foreach (int[] t in trekanter)
            for (int i = 0; i < t.Length; i += 3)
            {
                Vector3 n = Vector3.Cross(p[t[i + 1]] - p[t[i]], p[t[i + 2]] - p[t[i]]) * 1e6f;     // trekantene er svært små
                sum[sted[t[i]]] += n;
                sum[sted[t[i + 1]]] += n;
                sum[sted[t[i + 2]]] += n;
            }
        var ut = new Vector3[p.Length];
        for (int i = 0; i < ut.Length; i++) ut[i] = sum[sted[i]].normalized;
        return ut;
    }

    static SkinnedMeshRenderer Hand(Transform forelder, Mesh mesh, Material[] materialer)
    {
        Transform t = Ny("Modell", forelder);
        t.localRotation = Quaternion.LookRotation(Vector3.down, Vector3.forward);   // fingrene ligger langs Y i modellen, og skal peke framover med håndflaten ned
        var r = t.gameObject.AddComponent<SkinnedMeshRenderer>();
        r.sharedMesh = mesh;
        r.sharedMaterials = materialer;
        r.updateWhenOffscreen = true;
        r.shadowCastingMode = ShadowCastingMode.Off;                // løse hender skal ikke kaste skygge i rommet
        return r;
    }

    static Material Materiale(string navn, Color farge, float glans, string bilde = null)
    {
        string sti = Rot + "Materialer/" + navn + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(sti);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(m, sti);
        }
        m.SetColor("_BaseColor", farge);
        m.SetFloat("_Smoothness", glans);
        m.SetFloat("_Metallic", 0f);
        if (bilde != null) m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Rot + "Teksturer/" + bilde));
        m.SetTexture("_BumpMap", null);
        m.DisableKeyword("_NORMALMAP");
        EditorUtility.SetDirty(m);
        return m;
    }
}
