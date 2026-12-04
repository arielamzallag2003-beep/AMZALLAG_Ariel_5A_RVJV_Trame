// Construit les scènes du projet « Trame » à partir de zéro (matériaux, objets, export de la géométrie Steam Audio).
// Menu Trame > Construire la scène sans RA, ou en ligne de commande :
// Unity.exe -batchmode -projectPath ... -executeMethod TrameBuilder.ConstruireSansRA -quit
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static partial class TrameBuilder
{
    const string ROOT = "Assets/Trame";
    const string MAT = ROOT + "/Materials", TEX = ROOT + "/Textures", AUD = ROOT + "/Audio", SA = ROOT + "/SteamAudio", SCENES = ROOT + "/Scenes", RENDU = ROOT + "/Rendu";
    public const string SCENE_SANS_RA = SCENES + "/Trame_SansRA.unity", SCENE_RA = SCENES + "/Trame_RA.unity";

    // matières Steam Audio de l'occultant (noms des assets du plug-in) et leur nom affiché
    static readonly string[] Matieres = { "Concrete", "Brick", "Wood", "Glass", "Metal" };
    static readonly string[] MatieresFr = { "Béton", "Brique", "Bois", "Verre", "Métal" };
    static readonly Color[] MatiereCouleurs = { new Color(0.40f, 0.40f, 0.43f), new Color(0.44f, 0.22f, 0.16f), new Color(0.36f, 0.24f, 0.13f),
                                                new Color(0.55f, 0.78f, 0.88f), new Color(0.30f, 0.32f, 0.37f) };
    static readonly Color Cyan = new Color(0.25f, 0.9f, 1f), Ambre = new Color(1f, 0.62f, 0.18f), Pale = new Color(0.72f, 0.78f, 1f);

    [MenuItem("Trame/Construire la scène sans RA")]
    public static void ConstruireSansRA()
    {
        ShaderUtil.allowAsyncCompilation = false;
        PlayerSettings.runInBackground = true;        // la simulation continue (et s'entend) quand une autre fenêtre a le focus
        foreach (var d in new[] { MAT, SA, SCENES, RENDU }) Directory.CreateDirectory(d);
        AssetDatabase.Refresh();
        ReglerURP();

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        // le noir complet : pas de ciel, presque pas de lumière ambiante. Ce sont les Échos qui éclairent la scène.
        RenderSettings.skybox = null; RenderSettings.fog = false;
        RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.05f, 0.055f, 0.075f);
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom; RenderSettings.reflectionIntensity = 0f;

        var lune = new GameObject("Lumiere").AddComponent<Light>();       // un filet de lumière froide, pour deviner les volumes éteints
        lune.type = LightType.Directional; lune.intensity = 0.8f; lune.color = new Color(0.62f, 0.7f, 1f); lune.shadows = LightShadows.None;
        lune.transform.rotation = Quaternion.Euler(1f, 24f, 0f);   // rasante : elle touche les faces verticales, pas le socle

        var zenith = new GameObject("Lumiere_Haut").AddComponent<Light>();  // à peine de quoi deviner l'île et les ruines loin des Échos
        zenith.type = LightType.Directional; zenith.intensity = 1.1f; zenith.color = new Color(0.7f, 0.76f, 1f); zenith.shadows = LightShadows.None;
        zenith.transform.rotation = Quaternion.Euler(88f, 0f, 0f);

        ConstruireRuines();

        // l'auditeur
        var camGo = new GameObject("Auditeur"); camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>(); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black;
        cam.fieldOfView = 62f; cam.nearClipPlane = 0.05f; cam.farClipPlane = 250f; cam.allowHDR = true;
        camGo.transform.position = new Vector3(0f, 1.7f, -11f);
        var camData = cam.GetUniversalAdditionalCameraData(); camData.renderShadows = true; camData.renderPostProcessing = true;
        camData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; camData.antialiasingQuality = AntialiasingQuality.High; camData.stopNaN = true;
        camGo.AddComponent<AudioListener>();
        camGo.AddComponent<SteamAudio.SteamAudioListener>();
        camGo.AddComponent<FlyController>();

        CreerRendu();

        // l'occultant, entre l'auditeur et l'orbite de l'Écho 1
        var occultant = CreerOccultant(new Vector3(5f, 3.5f, 0.35f));
        occultant.transform.position = new Vector3(0f, 0f, -1.6f);

        // les deux Échos. Leur lumière porte des ombres : l'occultant découpe la lumière sur le socle.
        var trainee = MateriauTrainee();
        var echo1 = CreerEcho("Echo_1", Clip("echo_inacheve_mono_loop"), Cyan, trainee, true);
        echo1.mode = Echo.Mode.Orbite; echo1.decalage = new Vector3(0f, 1.6f, 3f); echo1.rayon = 6f; echo1.vitesse = 4.5f;   // l'orbite passe devant puis derrière l'occultant
        echo1.transform.position = new Vector3(-3.4f, 1.9f, -1.9f);
        var echo2 = CreerEcho("Echo_2", Clip("echo_trace_mono_loop"), Ambre, trainee, true);
        echo2.mode = Echo.Mode.Passage; echo2.decalage = new Vector3(4f, 1.7f, 0f); echo2.axe = Vector3.forward; echo2.longueur = 50f; echo2.vitesse = 15f;
        echo2.GetComponent<AudioSource>().volume = 0.55f;
        echo2.transform.position = new Vector3(4f, 1.7f, 1f);

        // la simulation (ce que l'interface peut régler) et l'interface elle-même
        var sim = new GameObject("Simulation").AddComponent<Simulation>();
        sim.echos = new[] { echo1, echo2 }; sim.occultant = occultant; sim.auditeur = camGo.transform;
        string[] fichiers = { "echo_inacheve_mono_loop", "echo_trace_mono_loop", "bell_mono_loop", "drone_synth_mono_loop", "neon_buzz_mono_loop", "fire_mono_loop", "creek_mono_loop", "gutter_mono_loop" };
        sim.nomsDesSons = new[] { "Écho inachevé", "Trace (son tenu)", "Cloche", "Nappe synthétique", "Bourdonnement", "Feu", "Ruisseau", "Gouttière" };
        sim.sons = fichiers.Select(Clip).ToArray();
        InterfaceBuilder.Construire(sim, new[] { Cyan, Ambre }, MatieresFr);

        EditorSceneManager.SaveScene(scene, SCENE_SANS_RA);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(SCENE_SANS_RA, true), new EditorBuildSettingsScene(SCENE_RA, true) };

        // export de la géométrie Steam Audio : le socle (statique) et chaque variante de l'occultant (objet dynamique)
        var variantes = occultant.variantes;
        foreach (var v in variantes) v.SetActive(true);
        var sm = new GameObject("Steam Audio Static Mesh").AddComponent<SteamAudio.SteamAudioStaticMesh>();
        var sdata = NouvelleDonnee($"{SA}/SansRA_statique.asset");
        sm.asset = sdata; sm.sceneNameWhenExported = scene.name;
        SteamAudio.SteamAudioManager.ExportScene(scene, false);
        foreach (var v in variantes) SteamAudio.SteamAudioManager.ExportDynamicObject(v.GetComponent<SteamAudio.SteamAudioDynamicObject>(), false);
        for (int i = 0; i < variantes.Length; i++) variantes[i].SetActive(i == 0);
        Debug.Log($"[Trame] géométrie Steam Audio : statique {(sdata.data != null ? sdata.data.Length : 0)} octets, variantes " +
                  string.Join(",", variantes.Select(v => { var d = v.GetComponent<SteamAudio.SteamAudioDynamicObject>().asset; return d != null && d.data != null ? d.data.Length : 0; })));
        EditorUtility.SetDirty(sdata); foreach (var v in variantes) EditorUtility.SetDirty(v.GetComponent<SteamAudio.SteamAudioDynamicObject>().asset);
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene, SCENE_SANS_RA); AssetDatabase.SaveAssets();

        Directory.CreateDirectory("Logs");
        Capture(cam, "Logs/capture_sans_ra.png");
        var haut = new GameObject("CameraCapture").AddComponent<Camera>(); haut.CopyFrom(cam);
        haut.GetUniversalAdditionalCameraData().renderPostProcessing = true;
        haut.transform.position = new Vector3(-15f, 10f, -19f); haut.transform.LookAt(new Vector3(0f, 2f, 5f));
        Capture(haut, "Logs/capture_sans_ra_haut.png");
        Object.DestroyImmediate(haut.gameObject);
        Debug.Log("[Trame] SCENE SANS RA CONSTRUITE");
    }

    // ---------------------------------------------------------------- le décor de la scène sans RA
    // Une île de matière au milieu du noir, et des ruines autour de la paroi : colonnes brisées, arche, marches, dalles en suspens.
    // Tout est fait des mêmes fils (Matiere.shader) : créé au coeur, tissé plus loin, effiloché au bord, et des fils y arrivent du Void.
    // Tout fait aussi obstacle au son : ces objets sont exportés dans la géométrie statique de Steam Audio.
    static void ConstruireRuines()
    {
        var pierre = new Color(0.46f, 0.45f, 0.48f);
        Material Matiere(string nom, float demi, float cylindre, float bas, float hautDefait, float debut, float bordDefait = 0f, float debutBord = 0.6f)
        {
            var m = Mat(nom, "Trame/Matiere"); m.SetColor("_Couleur", pierre); m.SetColor("_CouleurFil", new Color(0.38f, 0.39f, 0.44f));
            m.SetFloat("_DemiHauteur", demi); m.SetFloat("_Cylindre", cylindre); m.SetFloat("_Rayon", 0.45f); m.SetFloat("_Base", bas);
            m.SetFloat("_HautDefait", hautDefait); m.SetFloat("_DebutDefait", debut); m.SetFloat("_BordDefait", bordDefait); m.SetFloat("_DebutBord", debutBord);
            m.SetFloat("_Bruit", 0.45f); m.SetFloat("_Echelle", 0.45f); m.SetFloat("_Souffle", 0.06f); m.SetFloat("_Pas", 0.031f); m.SetFloat("_Lisse", 0.25f); m.SetFloat("_Lueur", 0.1f);
            // la pierre est entièrement faite : pas de tissage, pas de bord effiloché
            m.SetFloat("_Base", 1.6f); m.SetFloat("_HautDefait", 0f); m.SetFloat("_BordDefait", 0f); m.SetFloat("_Bruit", 0f); m.SetFloat("_Souffle", 0f);
            EditorUtility.SetDirty(m); return m;
        }
        var matIle = Matiere("Matiere_Ile", 1f, 0f, 1.0f, 0f, 0.5f, 1.15f, 0.62f);          // créée au centre, défaite vers le bord
        var matColonne = Matiere("Matiere_Colonne", 1f, 1f, 0.95f, 1.0f, 0.4f);            // créée en bas, défaite vers le haut
        var matMur = Matiere("Matiere_Mur", 0.5f, 0f, 0.95f, 1.0f, 0.4f);
        var matBloc = Matiere("Matiere_Bloc", 0.5f, 0f, 0.78f, 0.15f, 0.5f);               // créée par endroits, au gré du bruit
        var matDalle = Matiere("Matiere_Dalle", 0.5f, 0f, 0.62f, 0f, 0.5f);                // surtout du tissage : des fragments qui ne tiennent à rien

        var racine = new GameObject("Ruines");
        GameObject Forme(PrimitiveType type, string nom, Vector3 pos, Vector3 ech, Quaternion rot, Material m)
        {
            var g = GameObject.CreatePrimitive(type); g.name = nom; g.transform.SetParent(racine.transform, false);
            Object.DestroyImmediate(g.GetComponent<Collider>());
            g.transform.position = pos; g.transform.rotation = rot; g.transform.localScale = ech;
            var rd = g.GetComponent<Renderer>(); rd.sharedMaterial = m; rd.shadowCastingMode = ShadowCastingMode.TwoSided;
            // immobile, mais surtout pas fusionné avec les autres (static batching) : Matiere.shader lit la position dans le repère de l'objet,
            // et la fusion remplace ce repère par celui du monde ; en jeu, la matière se « défaisait » alors n'importe où
            GameObjectUtility.SetStaticEditorFlags(g, (StaticEditorFlags)~0 & ~StaticEditorFlags.BatchingStatic);
            return g;
        }

        // l'île : le seul sol. Au-delà de son bord, il n'y a rien.
        var ile = Forme(PrimitiveType.Cylinder, "Ile", new Vector3(0f, -0.05f, 2f), new Vector3(30f, 0.05f, 30f), Quaternion.identity, matIle);
        ile.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

        // des colonnes brisées, à des hauteurs différentes
        var colonnes = new[] { new Vector3(-7.6f, 5.6f, 6.2f), new Vector3(-6.3f, 3.1f, 10.8f), new Vector3(7.8f, 6.6f, 9.2f), new Vector3(6.6f, 2.6f, -3.6f), new Vector3(-6.9f, 4.6f, -2.8f) };
        for (int i = 0; i < colonnes.Length; i++)
        {
            var c = colonnes[i];
            var col = Forme(PrimitiveType.Cylinder, "Colonne_" + (i + 1), new Vector3(c.x, c.y * 0.5f, c.z), new Vector3(0.9f, c.y * 0.5f, 0.9f), Quaternion.identity, matColonne);
            Forme(PrimitiveType.Cube, "Base_" + (i + 1), new Vector3(c.x, 0.12f, c.z), new Vector3(1.3f, 0.24f, 1.3f), Quaternion.identity, matBloc);
        }

        // une arche au fond : deux piliers et des claveaux, dont certains manquent
        Vector3 centreArche = new Vector3(0f, 7f, 13.5f);
        for (int cote = -1; cote <= 1; cote += 2)
        {
            var pilier = Forme(PrimitiveType.Cube, cote < 0 ? "Pilier_G" : "Pilier_D", new Vector3(cote * 7f, 3.5f, 13.5f), new Vector3(1.5f, 7f, 1.5f), Quaternion.identity, matBloc);
        }
        for (int k = 0; k <= 8; k++)
        {
            float a = k * 22.5f * Mathf.Deg2Rad;
            var claveau = Forme(PrimitiveType.Cube, "Claveau_" + (k + 1), centreArche + new Vector3(Mathf.Cos(a) * 7f, Mathf.Sin(a) * 7f, 0f), new Vector3(2.75f, 1.5f, 1.5f),
                                Quaternion.Euler(0f, 0f, k * 22.5f - 90f), matBloc);
        }

        // quelques marches, sur la gauche
        for (int i = 0; i < 5; i++)
            Forme(PrimitiveType.Cube, "Marche_" + (i + 1), new Vector3(-6.2f - 0.6f * i, 0.15f * (i + 1), -6.5f), new Vector3(0.6f, 0.3f * (i + 1), 2.6f), Quaternion.identity, matBloc);

        // un pan de mur bas, sur la droite
        var mur = Forme(PrimitiveType.Cube, "Mur_Bas", new Vector3(9.6f, 0.9f, 4.2f), new Vector3(0.5f, 1.8f, 4.2f), Quaternion.Euler(0f, 12f, 0f), matMur);

        // des dalles en suspens, au-delà de l'île : des morceaux de monde pas encore reliés au reste
        var dalles = new[] { (new Vector3(6.5f, 3.6f, 15.5f), new Vector3(3f, 0.3f, 2f), new Vector3(8f, 20f, -12f)), (new Vector3(-11f, 5.2f, 11f), new Vector3(2.4f, 0.25f, 2.4f), new Vector3(-10f, 40f, 6f)),
                             (new Vector3(12.5f, 2.2f, 1.5f), new Vector3(2f, 0.3f, 3f), new Vector3(5f, -15f, 14f)), (new Vector3(-3f, 7.5f, 18f), new Vector3(4f, 0.35f, 2.2f), new Vector3(12f, 5f, -6f)),
                             (new Vector3(-14f, 1.4f, -5f), new Vector3(2.6f, 0.3f, 1.8f), new Vector3(-6f, 70f, 9f)) };
        for (int i = 0; i < dalles.Length; i++)
        {
            var dalle = Forme(PrimitiveType.Cube, "Dalle_" + (i + 1), dalles[i].Item1, dalles[i].Item2, Quaternion.Euler(dalles[i].Item3), matDalle);
        }

        racine.isStatic = true;
        var geo = racine.AddComponent<SteamAudio.SteamAudioGeometry>(); geo.material = MatiereSteam("Rock"); geo.exportAllChildren = true;
    }

    // ---------------------------------------------------------------- éléments communs aux deux scènes
    // ombresPortees : la lumière de l'Écho projette des ombres (scène sans RA). Le coeur ne doit alors pas faire d'ombre, la lumière est en son centre.
    public static Echo CreerEcho(string nom, AudioClip clip, Color couleur, Material trainee, bool ombresPortees)
    {
        var go = new GameObject(nom);
        var visuel = new GameObject("Visuel"); visuel.transform.SetParent(go.transform, false);
        var coeur = GameObject.CreatePrimitive(PrimitiveType.Sphere); coeur.name = "Coeur"; coeur.transform.SetParent(visuel.transform, false);
        coeur.transform.localScale = Vector3.one * 0.2f; Object.DestroyImmediate(coeur.GetComponent<Collider>());
        // matériau non éclairé : la lumière de l'Écho est au centre de cette sphère, un matériau éclairé y serait infiniment brillant
        var coeurMat = Mat(nom + "_Coeur", "Universal Render Pipeline/Unlit"); coeurMat.SetColor("_BaseColor", couleur * 2.2f); EditorUtility.SetDirty(coeurMat);
        coeur.GetComponent<Renderer>().sharedMaterial = coeurMat; coeur.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        if (ombresPortees) coeur.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        var pulsants = new System.Collections.Generic.List<Renderer>();

        // la brume : un grand halo très faible. C'est sur cette lumière que les fils du Void se découpent.
        var brume = GameObject.CreatePrimitive(PrimitiveType.Quad); brume.name = "Brume"; brume.transform.SetParent(visuel.transform, false);
        Object.DestroyImmediate(brume.GetComponent<Collider>()); brume.transform.localScale = Vector3.one * 9f;
        var brumeMat = Mat(nom + "_Brume", "Trame/Lueur"); brumeMat.SetColor("_Couleur", couleur); brumeMat.SetFloat("_Intensite", 0.17f); EditorUtility.SetDirty(brumeMat);
        brume.GetComponent<Renderer>().sharedMaterial = brumeMat; pulsants.Add(brume.GetComponent<Renderer>());
        // l'aura : une lumière douce autour de l'Écho
        var aura = GameObject.CreatePrimitive(PrimitiveType.Quad); aura.name = "Aura"; aura.transform.SetParent(visuel.transform, false);
        Object.DestroyImmediate(aura.GetComponent<Collider>()); aura.transform.localScale = Vector3.one * 2.6f;
        var auraMat = Mat(nom + "_Aura", "Trame/Lueur"); auraMat.SetColor("_Couleur", couleur); auraMat.SetFloat("_Intensite", 0.32f); EditorUtility.SetDirty(auraMat);
        aura.GetComponent<Renderer>().sharedMaterial = auraMat; pulsants.Add(aura.GetComponent<Renderer>());
        foreach (var r in pulsants) { r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; }

        var lueur = go.AddComponent<Light>(); lueur.type = LightType.Point; lueur.color = couleur; lueur.intensity = 10f; lueur.range = 18f;
        lueur.shadows = ombresPortees ? LightShadows.Soft : LightShadows.None; lueur.shadowStrength = 1f; lueur.shadowNearPlane = 0.4f;

        var tr = go.AddComponent<TrailRenderer>(); tr.time = 0.9f; tr.startWidth = 0.05f; tr.endWidth = 0f; tr.numCapVertices = 4; tr.minVertexDistance = 0.05f; tr.sharedMaterial = trainee;
        tr.startColor = couleur; tr.endColor = new Color(couleur.r, couleur.g, couleur.b, 0f);
        tr.shadowCastingMode = ShadowCastingMode.Off; tr.receiveShadows = false;

        var src = go.AddComponent<AudioSource>(); src.clip = clip;
        src.loop = true; src.playOnAwake = true; src.spatialize = true; src.spatialBlend = 1f; src.panStereo = 0f; src.dopplerLevel = 1f;
        src.rolloffMode = AudioRolloffMode.Logarithmic; src.minDistance = 1.5f; src.maxDistance = 60f; src.volume = 0.9f;

        var sas = go.AddComponent<SteamAudio.SteamAudioSource>();
        sas.directBinaural = true; sas.interpolation = SteamAudio.HRTFInterpolation.Bilinear;
        // atténuation avec la distance : pilotée par la courbe de l'AudioSource (Rolloff, Min / Max Distance), pour que l'interface puisse la régler
        sas.distanceAttenuation = true; sas.distanceAttenuationInput = SteamAudio.DistanceAttenuationInput.CurveDriven;
        sas.airAbsorption = false;
        sas.occlusion = true; sas.occlusionType = SteamAudio.OcclusionType.Volumetric; sas.occlusionRadius = 0.4f; sas.occlusionSamples = 16;
        sas.transmission = true; sas.transmissionType = SteamAudio.TransmissionType.FrequencyDependent;
        sas.reflections = false;

        var echo = go.AddComponent<Echo>(); echo.visuel = visuel; echo.pulsants = pulsants.ToArray(); echo.lueur = lueur; echo.trainee = tr;
        return echo;
    }

    // La paroi : un bloc plein. Cinq variantes du même volume, une par matière (béton, brique, bois, verre, métal), avec la texture
    // et la matière acoustique Steam Audio correspondantes. Ce sont des objets dynamiques : on peut les déplacer pendant la simulation.
    public static Occultant CreerOccultant(Vector3 taille)
    {
        var racine = new GameObject("Occultant");
        var occ = racine.AddComponent<Occultant>(); occ.noms = MatieresFr;
        occ.variantes = new GameObject[Matieres.Length];
        for (int i = 0; i < Matieres.Length; i++)
        {
            var v = GameObject.CreatePrimitive(PrimitiveType.Cube); v.name = "Paroi_" + Matieres[i]; v.transform.SetParent(racine.transform, false);
            Object.DestroyImmediate(v.GetComponent<Collider>());
            v.transform.localPosition = new Vector3(0f, taille.y * 0.5f, 0f); v.transform.localScale = taille;
            v.GetComponent<Renderer>().sharedMaterial = MatiereParoi(Matieres[i]);
            v.GetComponent<Renderer>().shadowCastingMode = Matieres[i] == "Glass" ? ShadowCastingMode.Off : ShadowCastingMode.On;
            v.AddComponent<SteamAudio.SteamAudioGeometry>().material = MatiereSteam(Matieres[i]);
            v.AddComponent<SteamAudio.SteamAudioDynamicObject>().asset = NouvelleDonnee($"{SA}/Paroi_{Matieres[i]}.asset");
            occ.variantes[i] = v;
        }
        return occ;
    }

    // le matériau visuel d'une matière de paroi : sa texture et son relief ; le verre est translucide
    static Material MatiereParoi(string matiere)
    {
        string cle = matiere.ToLowerInvariant();
        var m = Lit("Bloc_" + matiere, Color.white, matiere == "Metal" ? 0.62f : matiere == "Glass" ? 0.85f : 0.3f, matiere == "Metal" ? 0.7f : 0f);
        Relief(m, Texture("matiere_" + cle), Normale("matiere_" + cle + "_n"), Vector2.one, 1.2f);
        if (matiere == "Glass") Transparent(m, 0.45f);
        return m;
    }

    // ---------------------------------------------------------------- réglages du rendu
    // les lumières des deux Échos portent des ombres : il leur faut un atlas d'ombres assez grand
    static void ReglerURP()
    {
        var rp = GraphicsSettings.defaultRenderPipeline as UniversalRenderPipelineAsset;
        if (rp == null) { Debug.LogError("[Trame] pas de pipeline URP actif"); return; }
        var so = new SerializedObject(rp);
        var res = so.FindProperty("m_AdditionalLightsShadowmapResolution");
        if (res != null && res.intValue != 4096) { res.intValue = 4096; so.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(rp); }
    }

    // le rendu final de la scène sans RA : halo des lumières, vignette, tons de film, grain léger
    static void CreerRendu()
    {
        string chemin = RENDU + "/Trame_Post.asset";
        var profil = AssetDatabase.LoadAssetAtPath<VolumeProfile>(chemin);
        if (profil == null)
        {
            profil = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(profil, chemin);
            var bloom = profil.Add<Bloom>(true); bloom.threshold.Override(0.9f); bloom.intensity.Override(1.05f); bloom.scatter.Override(0.78f); bloom.highQualityFiltering.Override(true);
            var vignette = profil.Add<Vignette>(true); vignette.intensity.Override(0.36f); vignette.smoothness.Override(0.45f);
            var tons = profil.Add<Tonemapping>(true); tons.mode.Override(TonemappingMode.ACES);
            var couleurs = profil.Add<ColorAdjustments>(true); couleurs.contrast.Override(10f); couleurs.saturation.Override(8f);
            var grain = profil.Add<FilmGrain>(true); grain.type.Override(FilmGrainLookup.Thin1); grain.intensity.Override(0.22f); grain.response.Override(0.8f);
            var frange = profil.Add<ChromaticAberration>(true); frange.intensity.Override(0.07f);
            foreach (var c in profil.components) AssetDatabase.AddObjectToAsset(c, profil);
            EditorUtility.SetDirty(profil); AssetDatabase.SaveAssets();
        }
        var volume = new GameObject("Rendu").AddComponent<Volume>(); volume.isGlobal = true; volume.sharedProfile = profil;
    }

    // ---------------------------------------------------------------- ressources
    static AudioClip Clip(string nom)
    {
        var c = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AUD}/{nom}.wav");
        if (c == null) Debug.LogError("[Trame] clip introuvable : " + nom);
        return c;
    }

    static SteamAudio.SteamAudioMaterial MatiereSteam(string nom) =>
        AssetDatabase.LoadAssetAtPath<SteamAudio.SteamAudioMaterial>($"Assets/Plugins/SteamAudio/Resources/Materials/{nom}.asset");

    static SteamAudio.SerializedData NouvelleDonnee(string chemin)
    {
        if (AssetDatabase.LoadAssetAtPath<Object>(chemin) != null) AssetDatabase.DeleteAsset(chemin);
        var d = ScriptableObject.CreateInstance<SteamAudio.SerializedData>(); AssetDatabase.CreateAsset(d, chemin);
        return d;
    }

    // un matériau URP/Lit uni et opaque ; on repart toujours d'un matériau nu, pour qu'aucun réglage d'une construction précédente ne reste
    static Material Lit(string nom, Color c, float lisse, float metal, Color emission = default, float intensite = 0f)
    {
        var m = Mat(nom, "Universal Render Pipeline/Lit");
        m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", lisse); m.SetFloat("_Metallic", metal);
        m.SetTexture("_BaseMap", null); m.SetTexture("_BumpMap", null); m.DisableKeyword("_NORMALMAP"); m.SetTextureScale("_BaseMap", Vector2.one);
        m.SetFloat("_Surface", 0f); m.SetFloat("_AlphaClip", 0f); m.SetFloat("_Cull", 2f); m.SetFloat("_ZWrite", 1f);
        m.SetFloat("_SrcBlend", (float)BlendMode.One); m.SetFloat("_DstBlend", (float)BlendMode.Zero);
        m.DisableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.DisableKeyword("_ALPHATEST_ON"); m.SetOverrideTag("RenderType", "Opaque"); m.renderQueue = -1;
        if (intensite > 0f) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", emission * intensite); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive; }
        else { m.DisableKeyword("_EMISSION"); m.SetColor("_EmissionColor", Color.black); }
        EditorUtility.SetDirty(m);
        return m;
    }

    static Texture2D Texture(string nom) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{TEX}/{nom}.png");

    static Texture2D Normale(string nom)
    {
        string chemin = $"{TEX}/{nom}.png";
        var imp = AssetImporter.GetAtPath(chemin) as TextureImporter;
        if (imp == null) { Debug.LogError("[Trame] texture introuvable : " + chemin); return null; }
        if (imp.textureType != TextureImporterType.NormalMap) { imp.textureType = TextureImporterType.NormalMap; imp.SaveAndReimport(); }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(chemin);
    }

    // ajoute une texture de couleur et une carte de normales à un matériau Lit
    static void Relief(Material m, Texture2D couleur, Texture2D normale, Vector2 repetition, float force)
    {
        if (couleur != null) { m.SetTexture("_BaseMap", couleur); m.SetTextureScale("_BaseMap", repetition); }
        if (normale != null) { m.SetTexture("_BumpMap", normale); m.SetTextureScale("_BumpMap", repetition); m.SetFloat("_BumpScale", force); m.EnableKeyword("_NORMALMAP"); }
        m.SetTextureScale("_BaseMap", repetition);          // dans URP Lit, la répétition de _BaseMap s'applique à toutes les cartes
        EditorUtility.SetDirty(m);
    }

    static void Transparent(Material m, float alpha)
    {
        var c = m.GetColor("_BaseColor"); c.a = alpha; m.SetColor("_BaseColor", c);
        m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f);
        m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha); m.SetFloat("_ZWrite", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.SetOverrideTag("RenderType", "Transparent"); m.renderQueue = (int)RenderQueue.Transparent;
        EditorUtility.SetDirty(m);
    }

    static Material Mat(string nom, string shader)
    {
        string chemin = $"{MAT}/{nom}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(chemin);
        var sh = Shader.Find(shader); if (sh == null) Debug.LogError("[Trame] shader introuvable : " + shader);
        if (m == null) { m = new Material(sh) { name = nom }; AssetDatabase.CreateAsset(m, chemin); } else m.shader = sh;
        return m;
    }

    static Material MateriauTrainee()
    {
        string chemin = $"{MAT}/Trainee.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(chemin);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")) { name = "Trainee" }; AssetDatabase.CreateAsset(m, chemin); }
        m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 2f);                       // transparent, additif
        m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha); m.SetInt("_DstBlend", (int)BlendMode.One); m.SetInt("_ZWrite", 0);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue = (int)RenderQueue.Transparent;
        EditorUtility.SetDirty(m);
        return m;
    }

    static void Capture(Camera cam, string chemin)
    {
        var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 1 };
        var req = new RenderPipeline.StandardRequest { destination = rt };
        if (RenderPipeline.SupportsRenderRequest(cam, req)) RenderPipeline.SubmitRenderRequest(cam, req);
        else { cam.targetTexture = rt; cam.Render(); cam.targetTexture = null; }
        var prev = RenderTexture.active; RenderTexture.active = rt;
        var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); tex.Apply();
        RenderTexture.active = prev; File.WriteAllBytes(chemin, tex.EncodeToPNG()); rt.Release();
        Debug.Log("[Trame] capture " + chemin);
    }
}
