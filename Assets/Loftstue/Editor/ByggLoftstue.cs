using System;
using System.IO;
using Hytte.Kjeller;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>
/// Bygger materialer, prefabs og scenen Loftstue fra filene som eksporter_unity.py lager.
/// Meny: Hytte > Bygg loftstua på nytt, og Hytte > Bak lyset i loftstua.
/// Scenen Loftstue overskrives når den bygges på nytt.
/// </summary>
public static class ByggLoftstue
{
    const string Rot = "Assets/Loftstue";
    const string Modeller = Rot + "/Modeller";
    const string Teksturer = Rot + "/Teksturer";
    const string Materialer = Rot + "/Materialer";
    const string Prefabs = Rot + "/Prefabs";
    const string Scene = "Assets/Scenes/Loftstue.unity";

    [Serializable] class MatData
    {
        public string navn;
        public float[] farge;
        public float alfa, ruhet, metall, lys;
        public string farge_tekstur, normal_tekstur;
    }
    [Serializable] class MatListe { public MatData[] materialer; }

    [MenuItem("Hytte/Bygg loftstua på nytt")]
    public static void Alt()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        LagMaterialer();
        SettOppModeller();
        LagPrefabs();
        LagScene();
    }

    // --- Materialer ----------------------------------------------------------------------

    static void LagMaterialer()
    {
        Mappe(Materialer);
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Teksturer }))
        {
            var ti = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid));
            bool normal = ti.assetPath.Contains("_normal");
            ti.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            ti.sRGBTexture = !normal;
            ti.maxTextureSize = 4096;
            ti.anisoLevel = 8;
            ti.wrapMode = TextureWrapMode.Repeat;
            ti.SaveAndReimport();
        }

        var liste = JsonUtility.FromJson<MatListe>(File.ReadAllText(Rot + "/materialer.json"));
        Shader lit = Shader.Find("Universal Render Pipeline/Lit");
        foreach (MatData d in liste.materialer)
        {
            string sti = $"{Materialer}/{d.navn}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(sti);
            if (m == null)
            {
                m = new Material(lit);
                AssetDatabase.CreateAsset(m, sti);
            }
            m.shader = lit;
            bool tekstur = !string.IsNullOrEmpty(d.farge_tekstur);
            var farge = new Color(d.farge[0], d.farge[1], d.farge[2], d.alfa);
            m.SetColor("_BaseColor", tekstur ? Color.white : farge);
            m.SetTexture("_BaseMap", tekstur ? Tekstur(d.farge_tekstur) : null);
            m.SetFloat("_Smoothness", 1f - d.ruhet);
            m.SetFloat("_Metallic", d.metall);
            if (!string.IsNullOrEmpty(d.normal_tekstur))
            {
                m.SetTexture("_BumpMap", Tekstur(d.normal_tekstur));
                m.EnableKeyword("_NORMALMAP");
            }
            if (d.lys > 0f)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", farge.linear * Mathf.Min(d.lys, 4f));
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeDirectEmission;
            }
            if (d.alfa < 1f) GjorGjennomsiktig(m);
            EditorUtility.SetDirty(m);
        }

        Material rosa = Eget("M_Kapsel_rosa", lit);
        rosa.SetColor("_BaseColor", new Color(0.85f, 0.50f, 0.52f));
        rosa.SetFloat("_Smoothness", 0.65f);
        Material forslag = Eget("M_Flaske_forslag", lit);
        forslag.SetColor("_BaseColor", new Color(1f, 0.82f, 0.45f, 0.45f));
        forslag.SetFloat("_Smoothness", 0.2f);
        GjorGjennomsiktig(forslag);
        AssetDatabase.SaveAssets();
    }

    static Material Eget(string navn, Shader shader)
    {
        string sti = $"{Materialer}/{navn}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(sti);
        if (m == null)
        {
            m = new Material(shader);
            AssetDatabase.CreateAsset(m, sti);
        }
        EditorUtility.SetDirty(m);
        return m;
    }

    static void GjorGjennomsiktig(Material m)
    {
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", 0f);
        m.SetFloat("_SrcBlend", (float)BlendMode.One);
        m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
        m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_ZWrite", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.EnableKeyword("_ALPHAPREMULTIPLY_ON");
        m.SetOverrideTag("RenderType", "Transparent");
        m.SetShaderPassEnabled("ShadowCaster", false);
        m.renderQueue = (int)RenderQueue.Transparent;
    }

    static Texture2D Tekstur(string fil) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{Teksturer}/{fil}");

    // --- Modeller ------------------------------------------------------------------------

    static void SettOppModeller()
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { Modeller }))
        {
            var mi = (ModelImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid));
            mi.bakeAxisConversion = true;
            mi.importAnimation = false;
            mi.animationType = ModelImporterAnimationType.None;
            mi.importCameras = false;
            mi.importLights = false;
            mi.generateSecondaryUV = !mi.assetPath.Contains("Flaske");
            mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            foreach (string mg in AssetDatabase.FindAssets("t:Material", new[] { Materialer }))
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(mg));
                mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), m.name), m);
            }
            mi.SaveAndReimport();
        }
    }

    static GameObject Modell(string navn) => AssetDatabase.LoadAssetAtPath<GameObject>($"{Modeller}/{navn}.fbx");

    // --- Prefabs -------------------------------------------------------------------------

    static void LagPrefabs()
    {
        Mappe(Prefabs);
        var flaske = (GameObject)PrefabUtility.InstantiatePrefab(Modell("Flaske_bordeaux"));
        flaske.transform.rotation = Quaternion.identity;
        var flate = flaske.GetComponentInChildren<MeshRenderer>();
        var vis = new SerializedObject(flaske.AddComponent<Flaskevisning>());
        vis.FindProperty("flate").objectReferenceValue = flate;
        vis.FindProperty("kapselNr").intValue = Array.FindIndex(flate.sharedMaterials, m => m.name.StartsWith("M_Kapsel"));
        foreach (string farge in new[] { "rod", "hvit", "rosa", "gull", "sort" }) vis.FindProperty(farge).objectReferenceValue = Materiale("M_Kapsel_" + farge);
        vis.FindProperty("forslag").objectReferenceValue = Materiale("M_Flaske_forslag");
        vis.ApplyModifiedPropertiesWithoutUndo();
        PrefabUtility.SaveAsPrefabAsset(flaske, $"{Prefabs}/Flaske_bordeaux.prefab");
        Object.DestroyImmediate(flaske);

        LagSkap("Vinskap_svart", "Svart_dor", "Svart_kropp", "Svart_dorblad", -150f);
    }

    static Material Materiale(string navn) => AssetDatabase.LoadAssetAtPath<Material>($"{Materialer}/{navn}.mat");

    static Flaskevisning Flaskeprefab() => AssetDatabase.LoadAssetAtPath<Flaskevisning>($"{Prefabs}/Flaske_bordeaux.prefab");

    static void LagSkap(string navn, string hengsel, string kropp, string dorblad, float vinkel)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(Modell(navn));
        Transform h = Finn(go.transform, hengsel);
        var dor = go.AddComponent<Skapdor>();
        var so = new SerializedObject(dor);
        so.FindProperty("hengsel").objectReferenceValue = h;
        so.FindProperty("apenVinkel").floatValue = vinkel;
        so.ApplyModifiedPropertiesWithoutUndo();

        var visning = new SerializedObject(go.AddComponent<Vinskap>());
        visning.FindProperty("flaskePrefab").objectReferenceValue = Flaskeprefab();
        visning.ApplyModifiedPropertiesWithoutUndo();

        GameObject k = Finn(go.transform, kropp).gameObject;
        k.AddComponent<MeshCollider>();
        Statisk(k);
        Finn(go.transform, dorblad).gameObject.AddComponent<BoxCollider>();
        PrefabUtility.SaveAsPrefabAsset(go, $"{Prefabs}/{navn}.prefab");
        Object.DestroyImmediate(go);
    }

    // --- Scene ---------------------------------------------------------------------------

    static void LagScene()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var rom = (GameObject)PrefabUtility.InstantiatePrefab(Modell("Loftstue_rom"));
        rom.name = "Loftstue";
        foreach (MeshRenderer r in rom.GetComponentsInChildren<MeshRenderer>())
        {
            if (r.name != "Stolunderlag") r.gameObject.AddComponent<MeshCollider>();
            // Småting og stol lyses av lysprober, resten får eget lyskart
            if (r.name.StartsWith("Pynt") || r.name.StartsWith("Stol")) r.receiveGI = ReceiveGI.LightProbes;
            Statisk(r.gameObject);
        }

        var kjeller = new GameObject("Vinkjeller").AddComponent<Vinkjeller>();
        // Skapene er like. Døra på rødvinsskapet er hengslet ved veggen, og kan ikke åpnes like langt.
        foreach ((string navn, string id, float dorvinkel) in new[] { ("Vinskap_rodvin", Plassregister.Rodvinsskap, -82f), ("Vinskap_svart", Plassregister.Hvitvinsskap, -150f) })
        {
            Transform anker = Finn(rom.transform, "Anker_" + navn);
            var skap = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{Prefabs}/Vinskap_svart.prefab"));
            skap.name = navn;
            skap.transform.SetPositionAndRotation(anker.position, anker.rotation);
            var vs = new SerializedObject(skap.GetComponent<Vinskap>());
            vs.FindProperty("kjeller").objectReferenceValue = kjeller;
            vs.FindProperty("skap").stringValue = id;
            var dor = new SerializedObject(skap.GetComponent<Skapdor>());
            dor.FindProperty("apenVinkel").floatValue = dorvinkel;
            dor.ApplyModifiedPropertiesWithoutUndo();
            vs.ApplyModifiedPropertiesWithoutUndo();
        }

        LagSperre();
        LagLys(rom.transform);
        LagSpiller(Finn(rom.transform, "Anker_spiller").position, kjeller);

        Mappe("Assets/Scenes");
        EditorSceneManager.SaveScene(scene, Scene);
        var bygg = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (!bygg.Exists(s => s.path == Scene))
        {
            bygg.Insert(0, new EditorBuildSettingsScene(Scene, true));
            EditorBuildSettings.scenes = bygg.ToArray();
        }
    }

    /// <summary>Usynlig vegg foran trappeåpningen til gangen og trappa er bygget.</summary>
    static void LagSperre()
    {
        var go = new GameObject("Sperre_trapp_midlertidig");
        var c = go.AddComponent<BoxCollider>();
        // Blender (x, y, z) blir (x, z, y) i Unity
        go.transform.position = new Vector3(-0.80f, 1f, -2.38f);
        c.size = new Vector3(1.50f, 2.6f, 1.04f);
    }

    static void LagLys(Transform rom)
    {
        RenderSettings.skybox = null;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.035f, 0.033f, 0.031f);
        RenderSettings.fog = false;
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;    // ellers speiles standardhimmelen
        RenderSettings.customReflectionTexture = null;

        var gruppe = new GameObject("Lys");
        for (int i = 1; i <= 3; i++)
        {
            var go = new GameObject($"Takspot_{i}");
            go.transform.SetParent(gruppe.transform);
            go.transform.SetPositionAndRotation(Finn(rom, $"Anker_lys_{i}").position, Quaternion.LookRotation(Vector3.down, Vector3.forward));
            var l = go.AddComponent<Light>();
            l.type = LightType.Spot;
            l.spotAngle = 150f;
            l.innerSpotAngle = 30f;
            l.range = 7f;
            l.intensity = 5f;
            l.useColorTemperature = true;
            l.colorTemperature = 6000f;
            l.shadows = LightShadows.Soft;
            l.shadowNearPlane = 0.1f;
            l.lightmapBakeType = LightmapBakeType.Mixed;
            l.bounceIntensity = 0.95f;
        }

        var sonde = new GameObject("Refleksjonssonde").AddComponent<ReflectionProbe>();
        sonde.transform.SetParent(gruppe.transform);
        sonde.transform.position = new Vector3(0.3f, 1.1f, -2.25f);
        sonde.size = new Vector3(3.6f, 2.4f, 4.8f);
        sonde.center = new Vector3(-0.3f, -0.1f, 0f);
        sonde.boxProjection = true;
        sonde.blendDistance = 0f;
        sonde.resolution = 256;
        sonde.mode = ReflectionProbeMode.Baked;

        var prober = new GameObject("Lysprober").AddComponent<LightProbeGroup>();
        prober.transform.SetParent(gruppe.transform);
        var p = new System.Collections.Generic.List<Vector3>();
        foreach (float x in new[] { -1.35f, -0.7f, 0f, 0.7f, 1.35f })
            foreach (float z in new[] { 0.15f, 0.9f, 1.65f, 2.4f, 3.15f, 3.9f, 4.35f })
                foreach (float y in new[] { 0.15f, 0.6f, 1.05f, 1.7f })
                    if (y < 1.5f || Mathf.Abs(x) < 0.5f) p.Add(new Vector3(x, y, -z));
        prober.probePositions = p.ToArray();

        string profilsti = Rot + "/Loftstue_etterbehandling.asset";
        AssetDatabase.DeleteAsset(profilsti);
        var profil = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profil, profilsti);
        var tone = profil.Add<Tonemapping>();
        tone.mode.Override(TonemappingMode.Neutral);
        var farge = profil.Add<ColorAdjustments>();
        // Avstemt mot bildene fra hytta: gulv, tak, vegger og dører målt i fem vinkler
        farge.postExposure.Override(-0.3f);
        farge.contrast.Override(8f);
        foreach (VolumeComponent c in profil.components) AssetDatabase.AddObjectToAsset(c, profil);
        AssetDatabase.SaveAssets();
        var volum = new GameObject("Etterbehandling").AddComponent<Volume>();
        volum.isGlobal = true;
        volum.sharedProfile = profil;

        string lyssti = Rot + "/Loftstue_lysinnstillinger.lighting";
        var ls = AssetDatabase.LoadAssetAtPath<LightingSettings>(lyssti);
        if (ls == null)
        {
            ls = new LightingSettings();
            AssetDatabase.CreateAsset(ls, lyssti);
        }
        ls.bakedGI = true;
        ls.realtimeGI = false;
        ls.lightmapper = LightingSettings.Lightmapper.ProgressiveGPU;
        ls.mixedBakeMode = MixedLightingMode.IndirectOnly;
        ls.lightmapResolution = 70f;
        ls.lightmapMaxSize = 2048;
        ls.lightmapPadding = 3;
        ls.directSampleCount = 32;
        ls.indirectSampleCount = 512;
        ls.maxBounces = 4;
        ls.ao = false;
        EditorUtility.SetDirty(ls);
        Lightmapping.lightingSettings = ls;
    }

    static void LagSpiller(Vector3 start, Vinkjeller kjeller)
    {
        var spiller = new GameObject("Spiller") { tag = "Player" };
        spiller.transform.position = start + Vector3.up * 0.02f;
        spiller.transform.rotation = Quaternion.LookRotation(Vector3.forward);   // mot vinskapene
        var cc = spiller.AddComponent<CharacterController>();
        cc.height = 1.72f;
        cc.radius = 0.18f;
        cc.center = new Vector3(0f, 0.88f, 0f);
        cc.stepOffset = 0.12f;
        cc.skinWidth = 0.02f;

        var kamGo = new GameObject("Kamera") { tag = "MainCamera" };
        kamGo.transform.SetParent(spiller.transform, false);
        kamGo.transform.localPosition = new Vector3(0f, 1.62f, 0f);
        var kam = kamGo.AddComponent<Camera>();
        kam.fieldOfView = 65f;
        kam.nearClipPlane = 0.03f;
        kam.farClipPlane = 30f;
        kam.clearFlags = CameraClearFlags.SolidColor;
        kam.backgroundColor = Color.black;
        kamGo.AddComponent<AudioListener>();
        var data = kam.GetUniversalAdditionalCameraData();
        data.renderPostProcessing = true;
        data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;

        var lerret = new GameObject("Skjerm").AddComponent<Canvas>();
        lerret.renderMode = RenderMode.ScreenSpaceOverlay;
        var skala = lerret.gameObject.AddComponent<CanvasScaler>();
        skala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        skala.referenceResolution = new Vector2(1920f, 1080f);
        var prikk = new GameObject("Sikte").AddComponent<Image>();
        prikk.transform.SetParent(lerret.transform, false);
        prikk.rectTransform.sizeDelta = new Vector2(5f, 5f);
        prikk.color = new Color(1f, 1f, 1f, 0.6f);
        prikk.raycastTarget = false;
        var hint = new GameObject("Hint").AddComponent<Text>();
        var plate = new GameObject("Hintplate").AddComponent<Image>();
        plate.transform.SetParent(lerret.transform, false);
        plate.rectTransform.anchorMin = plate.rectTransform.anchorMax = plate.rectTransform.pivot = new Vector2(0.5f, 0f);
        plate.rectTransform.anchoredPosition = new Vector2(0f, 60f);
        plate.color = new Color(0.10f, 0.06f, 0.05f, 0.92f);
        plate.raycastTarget = false;
        var luft = plate.gameObject.AddComponent<HorizontalLayoutGroup>();
        luft.padding = new RectOffset(32, 32, 18, 18);
        luft.childControlWidth = luft.childControlHeight = true;
        var tilpass = plate.gameObject.AddComponent<ContentSizeFitter>();
        tilpass.horizontalFit = tilpass.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        hint.transform.SetParent(plate.transform, false);
        hint.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        hint.fontSize = 28;
        hint.horizontalOverflow = HorizontalWrapMode.Overflow;
        hint.verticalOverflow = VerticalWrapMode.Overflow;
        hint.alignment = TextAnchor.MiddleCenter;
        hint.color = new Color(1f, 0.96f, 0.88f);
        hint.raycastTarget = false;
        hint.text = "";

        var fp = spiller.AddComponent<Forsteperson>();
        var so = new SerializedObject(fp);
        so.FindProperty("kamera").objectReferenceValue = kamGo.transform;
        so.ApplyModifiedPropertiesWithoutUndo();

        var hand = new SerializedObject(spiller.AddComponent<Hand>());
        hand.FindProperty("kamera").objectReferenceValue = kamGo.transform;
        hand.FindProperty("hint").objectReferenceValue = hint;
        hand.FindProperty("kjeller").objectReferenceValue = kjeller;
        hand.FindProperty("flaskePrefab").objectReferenceValue = Flaskeprefab();
        hand.ApplyModifiedPropertiesWithoutUndo();

        ByggInnlogging.Bygg();
        ByggHender.Bygg();
    }

    [MenuItem("Hytte/Bak lyset i loftstua")]
    public static void BakLys()
    {
        if (!Lightmapping.Bake()) Debug.LogError("Lysbakingen i loftstua feilet.");
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
    }

    // --- Hjelpere ------------------------------------------------------------------------

    static void Statisk(GameObject go) => GameObjectUtility.SetStaticEditorFlags(go,
        StaticEditorFlags.ContributeGI | StaticEditorFlags.ReflectionProbeStatic | StaticEditorFlags.BatchingStatic);

    static Transform Finn(Transform rot, string navn)
    {
        foreach (Transform t in rot.GetComponentsInChildren<Transform>(true))
            if (t.name == navn) return t;
        throw new Exception($"Fant ikke {navn} under {rot.name}");
    }

    static void Mappe(string sti)
    {
        if (AssetDatabase.IsValidFolder(sti)) return;
        AssetDatabase.CreateFolder(Path.GetDirectoryName(sti).Replace('\\', '/'), Path.GetFileName(sti));
    }
}
