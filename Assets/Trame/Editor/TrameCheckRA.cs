// Vérification automatique de la scène avec RA, sans caméra ni marqueur : on fait comme si les deux marqueurs étaient vus, à leur place dans l'éditeur.
// On contrôle ainsi tout ce qui ne dépend pas de Vuforia : affichage, occultation visuelle par l'objet réel, ombres, occultation sonore par la paroi.
// Unity.exe -projectPath ... -executeMethod TrameCheckRA.RA
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class TrameCheckRA
{
    // Avec caméra, on entre en mode Play comme le fait un utilisateur (avec rechargement du domaine) : l'état de la vérification
    // est donc gardé dans SessionState, et repris ici après chaque rechargement.
    static TrameCheckRA()
    {
        if (!SessionState.GetBool("trame.checkra", false)) return;
        DemarrageRA.sansCamera = false; Application.logMessageReceived += Compter; EditorApplication.update += Tick;
    }

    static double t0; static int etape, erreurs; static ListenerRecorder rec;

    // sans caméra : Vuforia n'est pas démarré, le fond reste noir. Avec caméra : on ne regarde pas l'image, on mesure seulement si le rendu n'est pas vide.
    public static void RA() { DemarrageRA.sansCamera = true; Lancer(); }
    public static void RAAvecCamera()
    {
        SessionState.SetBool("trame.checkra", true); SessionState.SetBool("trame.checkra.fin", false);
        PlayerSettings.runInBackground = true; EditorSettings.enterPlayModeOptionsEnabled = false;
        EditorSceneManager.OpenScene(TrameBuilder.SCENE_RA);
        EditorApplication.EnterPlaymode();
    }

    static void Mesurer(string nom)
    {
        var cam = Camera.main; var rt = new RenderTexture(640, 360, 24); var avant = cam.targetTexture; cam.targetTexture = rt; cam.Render(); cam.targetTexture = avant;
        RenderTexture.active = rt; var t = new Texture2D(640, 360, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 640, 360), 0, 0); t.Apply(); RenderTexture.active = null;
        var px = t.GetPixels32(); long somme = 0; int clairs = 0; foreach (var p in px) { int l = p.r + p.g + p.b; somme += l; if (l > 60) clairs++; }
        Debug.Log($"[CheckRA] rendu {nom} : luminosité moyenne {somme / (3.0 * px.Length):0.0}/255, {100.0 * clairs / px.Length:0.0} % de pixels non noirs");
        if (DemarrageRA.sansCamera) System.IO.File.WriteAllBytes("Logs/" + nom + ".png", t.EncodeToPNG());
        Object.Destroy(t); rt.Release();
    }

    static void Lancer()
    {
        t0 = 0; etape = 0; erreurs = 0;
        PlayerSettings.runInBackground = true;
        EditorSceneManager.OpenScene(TrameBuilder.SCENE_RA);
        Application.logMessageReceived += Compter;
        EditorSettings.enterPlayModeOptionsEnabled = true; EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload;
        EditorApplication.update += Tick; EditorApplication.EnterPlaymode();
    }

    static void Compter(string msg, string pile, LogType type)
    {
        if (type == LogType.Exception || type == LogType.Error) { erreurs++; Debug.Log("[CheckRA] ERREUR : " + msg.Split('\n')[0]); }
    }

    static void Tick()
    {
        if (!EditorApplication.isPlaying)
        {
            if (SessionState.GetBool("trame.checkra.fin", false)) { SessionState.SetBool("trame.checkra", false); EditorApplication.Exit(0); }
            if (etape == 9) { EditorApplication.update -= Tick; Application.logMessageReceived -= Compter; EditorSettings.enterPlayModeOptionsEnabled = false; etape = 10; EditorApplication.Exit(0); }
            return;
        }
        if (t0 == 0) t0 = EditorApplication.timeSinceStartup;
        double t = EditorApplication.timeSinceStartup - t0;
        var sim = Object.FindAnyObjectByType<Simulation>();
        if (etape == 0 && t > 3)
        {
            // la caméra reprend sa place de l'éditeur (Vuforia, sans marqueur, la laisse à l'origine)
            Camera.main.transform.SetPositionAndRotation(new Vector3(0f, 0.4f, -0.45f), Quaternion.Euler(45f, 0f, 0f));
            foreach (var c in Object.FindObjectsByType<CibleRA>()) c.Forcer(true);
            rec = Camera.main.gameObject.AddComponent<ListenerRecorder>(); rec.Clear(); rec.recording = true;
            Debug.Log($"[CheckRA] {Object.FindObjectsByType<Reglage>().Length} réglages, spatialiseur '{AudioSettings.GetSpatializerPluginName()}', Vuforia en marche={Vuforia.VuforiaApplication.Instance.IsRunning}");
            etape = 1;
        }
        if (etape >= 1 && etape < 9) Camera.main.transform.SetPositionAndRotation(new Vector3(0f, 0.4f, -0.45f), Quaternion.Euler(45f, 0f, 0f));
        if (etape == 1 && t > 5) { ScreenCapture.CaptureScreenshot("Logs/ra_ecran.png"); Mesurer("ra_1"); etape = 2; }
        // 5,5 s : Écho 1 immobile derrière la paroi (vue de la caméra) ; 9,5 s : paroi masquée ; 13,5 s : paroi revenue, objet réel montré
        if (etape == 2 && t > 5.5) { sim.echos[0].mode = Echo.Mode.Fixe; sim.echos[0].decalage = new Vector3(0.11f, 0.03f, 0.06f); etape = 3; }
        if (etape == 3 && t > 9.5) { Debug.Log($"[CheckRA] derrière la paroi : {sim.ParoiEntre(0)}"); sim.occultant.Afficher(false); etape = 4; }
        if (etape == 4 && t > 13.5)
        {
            sim.occultant.Afficher(true); sim.echos[0].mode = Echo.Mode.Orbite; sim.echos[0].decalage = new Vector3(0f, 0.05f, 0f); sim.echos[0].rayon = 0.06f;
            sim.ObjetReel = true; sim.ObjetReelVisible = true; sim.echos[1].Allumer(true); etape = 5;
        }
        if (etape == 5 && t > 15.5) { Mesurer("ra_2"); etape = 6; }
        if (etape == 6 && t > 16)
        {
            sim.ObjetReelVisible = false; etape = 7;
            sim.echos[0].mode = Echo.Mode.Fixe; sim.echos[0].decalage = new Vector3(0.125f, 0.05f, 0.002f);      // visé : le coeur de la paroi
        }
        if (etape == 7 && t > 17.2) { var w = sim.occultant.variantes[sim.occultant.indice].transform; Debug.Log($"[CheckRA] Écho visé dans la paroi : il se tient à {Mathf.Abs(w.InverseTransformPoint(sim.echos[0].transform.position).z) * w.lossyScale.z * 100f:0.0} cm de son plan médian (demi-épaisseur 0,6 cm)"); Mesurer("ra_3"); etape = 8; }
        if (etape == 8 && t > 18.5)
        {
            rec.recording = false; rec.Save("Logs/ecoute_ra.wav");
            Debug.Log($"[CheckRA] FIN erreurs={erreurs}");
            etape = 9; if (SessionState.GetBool("trame.checkra", false)) SessionState.SetBool("trame.checkra.fin", true);
            EditorApplication.ExitPlaymode();
        }
    }
}
