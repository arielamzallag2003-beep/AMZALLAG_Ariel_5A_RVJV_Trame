// La scène avec RA : la même simulation, en maquette (1 m devient 3 cm), posée sur deux marqueurs Vuforia.
//   marqueur « Astronaut » : les deux Échos (les sources sonores) ;
//   marqueur « Oxygen »    : la paroi (l'occultant), et l'emplacement d'un objet réel.
// Tout est volontairement simple ici (sphères, paroi unie) : on doit lire d'un coup d'oeil ce qui est réel, ce qui est virtuel, qui cache qui.
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using Vuforia;

public static partial class TrameBuilder
{
    const float K = 0.03f;                                    // échelle de la maquette
    const string BASE = "Vuforia/VuforiaMars_Images.xml";
    static readonly Vector2 TailleMarqueur = new Vector2(0.06985f, 0.12065f);     // m, d'après la base de données

    [MenuItem("Trame/Construire la scène avec RA")]
    public static void ConstruireRA()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        RenderSettings.skybox = null; RenderSettings.fog = false;
        RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.45f, 0.45f, 0.48f);
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom; RenderSettings.reflectionIntensity = 0f;

        // la caméra : c'est elle l'auditeur
        var camGo = new GameObject("ARCamera"); camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>(); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black; cam.nearClipPlane = 0.02f; cam.farClipPlane = 20f;
        camGo.transform.position = new Vector3(0f, 0.4f, -0.45f); camGo.transform.rotation = Quaternion.Euler(45f, 0f, 0f);
        var camData = cam.GetUniversalAdditionalCameraData(); camData.renderShadows = true; camData.renderPostProcessing = false;
        camGo.AddComponent<AudioListener>(); camGo.AddComponent<SteamAudio.SteamAudioListener>();
        camGo.AddComponent<VuforiaBehaviour>(); camGo.AddComponent<DefaultInitializationErrorHandler>();

        // une lumière de plafond : c'est elle qui porte les ombres, du virtuel sur le réel et du réel sur le virtuel
        var soleilGo = new GameObject("Lumiere"); var soleil = soleilGo.AddComponent<Light>();
        soleil.type = LightType.Directional; soleil.intensity = 1.1f; soleil.color = new Color(1f, 0.97f, 0.93f);
        soleil.shadows = LightShadows.Soft; soleil.shadowStrength = 1f; soleil.shadowBias = 0.02f; soleil.shadowNormalBias = 0.1f; soleil.shadowNearPlane = 0.02f;
        soleilGo.transform.rotation = Quaternion.Euler(55f, -30f, 0f);

        var reel = Mat("Reel", "Trame/Reel"); reel.SetFloat("_Force", 0.55f); reel.SetFloat("_Bord", 0f); reel.SetFloat("_Profondeur", 1f); EditorUtility.SetDirty(reel);
        var table = Mat("Reel_Table", "Trame/Reel"); table.SetFloat("_Force", 0.55f); table.SetFloat("_Bord", 0.12f);
        // la table reçoit les ombres mais ne cache rien : chaque marqueur a la sienne, et la moindre erreur d'inclinaison de l'une la ferait passer
        // au-dessus de ce que porte l'autre marqueur, qui disparaîtrait alors derrière un plan invisible
        table.SetFloat("_Profondeur", 0f); EditorUtility.SetDirty(table);
        var reelVisible = Lit("Reel_Visible", new Color(1f, 0.35f, 0.75f), 0.2f, 0f); Transparent(reelVisible, 0.45f);

        // --- les deux marqueurs
        var mSource = Marqueur("Astronaut", new Vector3(-0.13f, 0f, 0f), table);
        var mParoi = Marqueur("Oxygen", new Vector3(0.13f, 0f, 0f), table);

        // --- les Échos, ancrés au marqueur Astronaut
        string[] fichiers = { "echo_inacheve_mono_loop", "echo_trace_mono_loop", "bell_mono_loop", "drone_synth_mono_loop", "neon_buzz_mono_loop", "fire_mono_loop", "creek_mono_loop", "gutter_mono_loop" };
        var trainee = MateriauTrainee();
        var echo1 = EchoSimple("Echo_1", Clip(fichiers[0]), Cyan, trainee);
        echo1.ancre = mSource.support.transform; echo1.mode = Echo.Mode.Orbite; echo1.decalage = new Vector3(0f, 0.05f, 0f); echo1.rayon = 0.06f; echo1.vitesse = 0.12f; echo1.ondulation = 0.01f;      // une petite orbite, au-dessus de son marqueur
        var echo2 = EchoSimple("Echo_2", Clip(fichiers[1]), Ambre, trainee);
        echo2.ancre = mSource.support.transform; echo2.mode = Echo.Mode.Passage; echo2.decalage = new Vector3(0f, 0.08f, 0f); echo2.axe = Vector3.forward; echo2.longueur = 0.3f; echo2.vitesse = 0.3f;      // le long de son marqueur : son aller-retour ne traverse pas la paroi posée à côté
        echo2.GetComponent<AudioSource>().volume = 0.55f; echo2.eteintAuDepart = true;
        foreach (var e in new[] { echo1, echo2 }) e.transform.position = mSource.support.transform.position + e.decalage;
        mSource.echos = new[] { echo1, echo2 };

        // --- la paroi, attachée au marqueur Oxygen : cinq matières, comme dans la scène sans RA
        var racine = new GameObject("Occultant"); racine.transform.SetParent(mParoi.support.transform, false);
        var occ = racine.AddComponent<Occultant>(); occ.noms = MatieresFr; occ.variantes = new GameObject[Matieres.Length];
        // La paroi est montée comme une porte : son montant est au centre du marqueur, et elle s'étend d'un seul côté, loin de lui.
        // On pose donc le marqueur à côté de la ligne qui va de la caméra à la source, et on le tourne pour fermer ou ouvrir la porte :
        // les deux marqueurs n'ont jamais besoin de se toucher ni de se recouvrir (ce qui ferait perdre leur suivi).
        Vector3 taille = new Vector3(0.2f, 0.12f, 0.012f);
        const float ecart = 0.035f;                                 // m, entre le centre du marqueur et le début de la porte
        racine.transform.localPosition = new Vector3(-(ecart + taille.x * 0.5f), 0f, 0f);
        for (int i = 0; i < Matieres.Length; i++)
        {
            var v = GameObject.CreatePrimitive(PrimitiveType.Cube); v.name = "Paroi_" + Matieres[i]; v.transform.SetParent(racine.transform, false);
            Object.DestroyImmediate(v.GetComponent<Collider>());
            v.transform.localPosition = new Vector3(0f, taille.y * 0.5f, 0f); v.transform.localScale = taille;
            v.GetComponent<Renderer>().sharedMaterial = MatiereParoi(Matieres[i]);        // les mêmes matières que dans la scène sans RA
            v.GetComponent<Renderer>().shadowCastingMode = Matieres[i] == "Glass" ? ShadowCastingMode.Off : ShadowCastingMode.On;
            v.AddComponent<SteamAudio.SteamAudioGeometry>().material = MatiereSteam(Matieres[i]);
            v.AddComponent<SteamAudio.SteamAudioDynamicObject>().asset = NouvelleDonnee($"{SA}/RA_Paroi_{Matieres[i]}.asset");
            occ.variantes[i] = v;
        }

        // un socle sombre sous la paroi : il disparaît avec elle
        var socle = GameObject.CreatePrimitive(PrimitiveType.Cube); socle.name = "Socle"; socle.transform.SetParent(racine.transform, false);
        Object.DestroyImmediate(socle.GetComponent<Collider>());
        socle.transform.localScale = new Vector3(taille.x + 0.014f, 0.006f, taille.z + 0.022f); socle.transform.localPosition = new Vector3(0f, 0.003f, 0f);
        var sombre = Lit("Socle", new Color(0.07f, 0.075f, 0.1f), 0.55f, 0.2f);
        socle.GetComponent<Renderer>().sharedMaterial = sombre;
        occ.cadre = socle;
        // le montant de la porte, planté au centre du marqueur, et la traverse qui le relie à la porte
        var montant = GameObject.CreatePrimitive(PrimitiveType.Cylinder); montant.name = "Montant"; montant.transform.SetParent(mParoi.support.transform, false);
        Object.DestroyImmediate(montant.GetComponent<Collider>());
        montant.transform.localScale = new Vector3(0.014f, (taille.y + 0.012f) * 0.5f, 0.014f); montant.transform.localPosition = new Vector3(0f, (taille.y + 0.012f) * 0.5f, 0f);
        montant.GetComponent<Renderer>().sharedMaterial = sombre;
        var traverse = GameObject.CreatePrimitive(PrimitiveType.Cube); traverse.name = "Traverse"; traverse.transform.SetParent(mParoi.support.transform, false);
        Object.DestroyImmediate(traverse.GetComponent<Collider>());
        traverse.transform.localScale = new Vector3(ecart + 0.01f, 0.008f, 0.008f); traverse.transform.localPosition = new Vector3(-(ecart + 0.01f) * 0.5f, taille.y + 0.004f, 0f);
        traverse.GetComponent<Renderer>().sharedMaterial = sombre;

        // les signes lumineux : un cadre autour de chaque marqueur suivi, et des ondes sur la table sous chaque Écho
        Signe("Cadre", mSource.support.transform, Cyan, 0f, new Vector2(TailleMarqueur.x + 0.02f, TailleMarqueur.y + 0.02f), 0.9f);
        Signe("Cadre", mParoi.support.transform, Pale, 0f, new Vector2(TailleMarqueur.x + 0.02f, TailleMarqueur.y + 0.02f), 0.9f);
        foreach (var e in new[] { echo1, echo2 })
        {
            var ondes = Signe("Ondes_" + e.name, mSource.support.transform, e == echo1 ? Cyan : Ambre, 1f, Vector2.one * 0.2f, 0.8f);
            var os = ondes.AddComponent<OndesSol>(); os.echo = e; os.support = mSource.support.transform; os.rendu = ondes.GetComponent<Renderer>();
        }

        // --- l'objet réel : le volume d'une vraie boîte posée à droite du marqueur de la paroi
        // (dans un support à part : le marqueur affiche ou masque le support, l'interface affiche ou masque la boîte)
        var support = new GameObject("Reel"); support.transform.SetParent(mParoi.support.transform, false);
        var boite = GameObject.CreatePrimitive(PrimitiveType.Cube); boite.name = "Objet_Reel"; boite.transform.SetParent(support.transform, false);
        Object.DestroyImmediate(boite.GetComponent<Collider>());
        Vector3 tb = new Vector3(0.08f, 0.12f, 0.08f);
        boite.transform.localScale = tb; boite.transform.localPosition = new Vector3(Simulation.BordObjet + tb.x * 0.5f, tb.y * 0.5f, 0f);
        boite.GetComponent<Renderer>().sharedMaterial = reel; boite.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.On;
        boite.SetActive(false);                 // à activer depuis l'onglet « Réel » une fois la vraie boîte posée

        // --- la simulation et son interface (les mêmes que dans la scène sans RA, en centimètres)
        var sim = new GameObject("Simulation").AddComponent<Simulation>();
        sim.echos = new[] { echo1, echo2 }; sim.occultant = occ; sim.auditeur = camGo.transform;
        sim.nomsDesSons = new[] { "Écho inachevé", "Trace (son tenu)", "Cloche", "Nappe synthétique", "Bourdonnement", "Feu", "Ruisseau", "Gouttière" };
        sim.sons = fichiers.Select(Clip).ToArray();
        sim.objetReel = boite; sim.objetReelRendu = boite.GetComponent<Renderer>(); sim.reelInvisible = reel; sim.reelVisible = reelVisible; sim.soleil = soleil;
        InterfaceBuilder.Construire(sim, new[] { Cyan, Ambre }, MatieresFr, K, true);

        // --- le démarrage de Vuforia, et un rappel à l'écran tant que les marqueurs ne sont pas vus
        var canvas = GameObject.Find("Interface");
        var rappel = new GameObject("Rappel"); rappel.transform.SetParent(canvas.transform, false);
        var texte = rappel.AddComponent<Text>(); texte.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); texte.fontSize = 26; texte.alignment = TextAnchor.UpperCenter; texte.color = Color.white; texte.raycastTarget = false;
        var ombre = rappel.AddComponent<Shadow>(); ombre.effectColor = new Color(0f, 0f, 0f, 0.85f); ombre.effectDistance = new Vector2(2f, -2f);
        var rt = texte.rectTransform; rt.anchorMin = new Vector2(0.3f, 1f); rt.anchorMax = new Vector2(1f, 1f); rt.pivot = new Vector2(0.5f, 1f); rt.anchoredPosition = new Vector2(0f, -24f); rt.sizeDelta = new Vector2(0f, 40f);
        var dem = new GameObject("Demarrage RA").AddComponent<DemarrageRA>();
        var grand = new GameObject("Annonce"); grand.transform.SetParent(canvas.transform, false);
        var annonce = grand.AddComponent<Text>(); annonce.font = texte.font; annonce.fontSize = 54; annonce.fontStyle = FontStyle.Bold; annonce.alignment = TextAnchor.MiddleCenter; annonce.color = new Color(1f, 1f, 1f, 0f); annonce.raycastTarget = false;
        var ombre2 = grand.AddComponent<Shadow>(); ombre2.effectColor = new Color(0f, 0f, 0f, 0.85f); ombre2.effectDistance = new Vector2(3f, -3f);
        var ra = annonce.rectTransform; ra.anchorMin = new Vector2(0.3f, 0.75f); ra.anchorMax = new Vector2(1f, 0.75f); ra.pivot = new Vector2(0.5f, 0.5f); ra.anchoredPosition = Vector2.zero; ra.sizeDelta = new Vector2(0f, 80f);
        dem.sim = sim; dem.annonce = annonce;
        // deux cartes de commande : on les montre à la caméra pour changer un réglage sans toucher à l'ordinateur
        Carte("Drone", new Vector3(-0.13f, 0f, -0.2f), CarteCommande.Action.SourceSuivante, sim);
        Carte("Fissure", new Vector3(0.13f, 0f, -0.2f), CarteCommande.Action.MatiereSuivante, sim);
        dem.cibles = new[] { mSource, mParoi }; dem.nomsDesCibles = new[] { "le marqueur Astronaut (les Échos)", "le marqueur Oxygen (la paroi)" }; dem.etat = texte;

        EditorSceneManager.SaveScene(scene, SCENE_RA);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(SCENE_SANS_RA, true), new EditorBuildSettingsScene(SCENE_RA, true) };

        // la géométrie Steam Audio de chaque variante de la paroi (objets dynamiques : ils suivent le marqueur)
        echo1.eviter = occ; echo2.eviter = occ;      // les Échos contournent la paroi au lieu de la traverser
        foreach (var v in occ.variantes) v.SetActive(true);
        foreach (var v in occ.variantes) SteamAudio.SteamAudioManager.ExportDynamicObject(v.GetComponent<SteamAudio.SteamAudioDynamicObject>(), false);
        Debug.Log("[Trame] RA, géométrie Steam Audio des variantes : " + string.Join(",", occ.variantes.Select(v => { var d = v.GetComponent<SteamAudio.SteamAudioDynamicObject>().asset; return d != null && d.data != null ? d.data.Length : 0; })));
        foreach (var v in occ.variantes) EditorUtility.SetDirty(v.GetComponent<SteamAudio.SteamAudioDynamicObject>().asset);
        for (int i = 0; i < occ.variantes.Length; i++) occ.variantes[i].SetActive(i == 0);
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene, SCENE_RA); AssetDatabase.SaveAssets();

        System.IO.Directory.CreateDirectory("Logs");
        Capture(cam, "Logs/capture_ra.png");
        Debug.Log("[Trame] SCENE AVEC RA CONSTRUITE");
    }

    // ouvre simplement la scène avec RA dans l'éditeur (lancement en ligne de commande)
    public static void OuvrirRA() { EditorSceneManager.OpenScene(SCENE_RA); }

    [MenuItem("Trame/Construire les deux scènes")]
    public static void ConstruireTout() { ConstruireSansRA(); ConstruireRA(); }

    // un marqueur image de la base Vuforia « Mars », avec la table autour (qui reçoit les ombres) et son image pour s'y retrouver dans l'éditeur
    static CibleRA Marqueur(string nom, Vector3 position, Material table)
    {
        var go = CibleImage(nom, position, out var image);
        // ce que porte le marqueur ne lui est pas accroché directement, mais à un support qui le suit sans trembler (SuiviLisse)
        var porte = new GameObject("Contenu_" + nom); porte.transform.position = position;
        var suivi = porte.AddComponent<SuiviLisse>(); suivi.cible = go.transform;

        // la table : un plan invisible qui cache ce qui passerait dessous et reçoit les ombres des objets virtuels
        var plan = GameObject.CreatePrimitive(PrimitiveType.Quad); plan.name = "Table"; plan.transform.SetParent(porte.transform, false);
        Object.DestroyImmediate(plan.GetComponent<Collider>());
        plan.transform.localRotation = Quaternion.Euler(90f, 0f, 0f); plan.transform.localScale = Vector3.one * 0.6f; plan.transform.localPosition = new Vector3(0f, 0.0005f, 0f);
        plan.GetComponent<Renderer>().sharedMaterial = table; plan.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

        var c = go.AddComponent<CibleRA>(); c.support = suivi; c.apercu = image;
        return c;
    }

    // un carré posé à plat sur la table, qui porte un signe lumineux (Signe.shader)
    static GameObject Signe(string nom, Transform parent, Color couleur, float forme, Vector2 taille, float intensite)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Quad); g.name = nom; g.transform.SetParent(parent, false);
        Object.DestroyImmediate(g.GetComponent<Collider>());
        g.transform.localRotation = Quaternion.Euler(90f, 0f, 0f); g.transform.localScale = new Vector3(taille.x, taille.y, 1f); g.transform.localPosition = new Vector3(0f, 0.001f, 0f);
        var m = Mat("Signe_" + nom + "_" + parent.name, "Trame/Signe"); m.SetColor("_Couleur", couleur); m.SetFloat("_Forme", forme); m.SetFloat("_Intensite", intensite); m.SetFloat("_Pulse", 1f); EditorUtility.SetDirty(m);
        var r = g.GetComponent<Renderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
        return g;
    }

    static void Carte(string nom, Vector3 position, CarteCommande.Action action, Simulation sim)
    {
        var go = CibleImage(nom, position, out var image); go.name = "Carte_" + nom;
        var c = go.AddComponent<CarteCommande>(); c.action = action; c.sim = sim; c.apercu = image;
    }

    // un marqueur image de la base Vuforia « Mars », avec son image pour s'y retrouver dans l'éditeur
    static GameObject CibleImage(string nom, Vector3 position, out GameObject image)
    {
        var go = new GameObject("Marqueur_" + nom); go.transform.position = position;
        var cible = go.AddComponent<ImageTargetBehaviour>();
        var so = new SerializedObject(cible);
        so.FindProperty("mTrackableName").stringValue = nom; so.FindProperty("mDataSetPath").stringValue = BASE; so.FindProperty("mInitializedInEditor").boolValue = true;
        so.FindProperty("mImageTargetType").intValue = 0; so.FindProperty("mWidth").floatValue = TailleMarqueur.x; so.FindProperty("mHeight").floatValue = TailleMarqueur.y;
        so.FindProperty("mAspectRatio").floatValue = TailleMarqueur.y / TailleMarqueur.x;
        var pv = so.FindProperty("PreviewVisible"); if (pv != null) pv.boolValue = false;
        so.ApplyModifiedPropertiesWithoutUndo();

        // l'image du marqueur, dans l'éditeur seulement (détruite au lancement)
        image = GameObject.CreatePrimitive(PrimitiveType.Quad); image.name = "Apercu (editeur)"; image.transform.SetParent(go.transform, false);
        Object.DestroyImmediate(image.GetComponent<Collider>());
        image.transform.localRotation = Quaternion.Euler(90f, 0f, 0f); image.transform.localScale = new Vector3(TailleMarqueur.x, TailleMarqueur.y, 1f); image.transform.localPosition = new Vector3(0f, 0.001f, 0f);
        var mat = Mat("Apercu_" + nom, "Universal Render Pipeline/Unlit");
        mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Editor/Vuforia/ImageTargetTextures/VuforiaMars_Images/{nom}_scaled.jpg")); mat.SetColor("_BaseColor", Color.white); EditorUtility.SetDirty(mat);
        image.GetComponent<Renderer>().sharedMaterial = mat; image.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

        return go;
    }

    // un Écho de maquette : une petite sphère lumineuse et sa traînée, sans rien d'autre
    static Echo EchoSimple(string nom, AudioClip clip, Color couleur, Material trainee)
    {
        var go = new GameObject(nom);
        var visuel = new GameObject("Visuel"); visuel.transform.SetParent(go.transform, false);
        var coeur = GameObject.CreatePrimitive(PrimitiveType.Sphere); coeur.name = "Coeur"; coeur.transform.SetParent(visuel.transform, false);
        coeur.transform.localScale = Vector3.one * 0.02f; Object.DestroyImmediate(coeur.GetComponent<Collider>());
        var coeurMat = Mat(nom + "_Coeur", "Universal Render Pipeline/Unlit"); coeurMat.SetColor("_BaseColor", couleur * 2.2f); EditorUtility.SetDirty(coeurMat);
        coeur.GetComponent<Renderer>().sharedMaterial = coeurMat; coeur.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.On;

        // un halo qui bat avec le son
        var aura = GameObject.CreatePrimitive(PrimitiveType.Quad); aura.name = "Aura"; aura.transform.SetParent(visuel.transform, false);
        Object.DestroyImmediate(aura.GetComponent<Collider>()); aura.transform.localScale = Vector3.one * 0.075f;
        var auraMat = Mat(nom + "_Aura_RA", "Trame/Lueur"); auraMat.SetColor("_Couleur", couleur); auraMat.SetFloat("_Intensite", 0.55f); EditorUtility.SetDirty(auraMat);
        aura.GetComponent<Renderer>().sharedMaterial = auraMat; aura.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off; aura.GetComponent<Renderer>().receiveShadows = false;

        var lueur = go.AddComponent<Light>(); lueur.type = LightType.Point; lueur.color = couleur; lueur.intensity = 0.015f; lueur.range = 0.5f; lueur.shadows = LightShadows.None;

        var tr = go.AddComponent<TrailRenderer>(); tr.time = 0.7f; tr.startWidth = 0.005f; tr.endWidth = 0f; tr.numCapVertices = 4; tr.minVertexDistance = 0.003f; tr.sharedMaterial = trainee;
        tr.startColor = couleur; tr.endColor = new Color(couleur.r, couleur.g, couleur.b, 0f); tr.shadowCastingMode = ShadowCastingMode.Off; tr.receiveShadows = false;

        var src = go.AddComponent<AudioSource>(); src.clip = clip;
        src.loop = true; src.playOnAwake = true; src.spatialize = true; src.spatialBlend = 1f; src.panStereo = 0f; src.dopplerLevel = 1f;
        src.rolloffMode = AudioRolloffMode.Logarithmic; src.minDistance = 0.15f; src.maxDistance = 3f; src.volume = 0.9f;

        var sas = go.AddComponent<SteamAudio.SteamAudioSource>();
        sas.directBinaural = true; sas.interpolation = SteamAudio.HRTFInterpolation.Bilinear;
        sas.distanceAttenuation = true; sas.distanceAttenuationInput = SteamAudio.DistanceAttenuationInput.CurveDriven;
        sas.airAbsorption = false;
        sas.occlusion = true; sas.occlusionType = SteamAudio.OcclusionType.Volumetric; sas.occlusionRadius = 0.4f * K; sas.occlusionSamples = 16;
        sas.transmission = true; sas.transmissionType = SteamAudio.TransmissionType.FrequencyDependent;
        sas.reflections = false;

        var echo = go.AddComponent<Echo>(); echo.visuel = visuel; echo.pulsants = new[] { aura.GetComponent<Renderer>() }; echo.lueur = lueur; echo.trainee = tr; echo.lissage = 0.06f; echo.marge = 0.015f;
        return echo;
    }
}
