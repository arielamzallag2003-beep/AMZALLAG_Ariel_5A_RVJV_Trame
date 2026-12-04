// Vérification automatique : ouvre la scène sans RA, la joue 28 s, enregistre ce que l'auditeur entend et note l'état des Échos.
// Unity.exe -projectPath ... -executeMethod TrameCheck.SansRA   (sans -batchmode : le mode Play a besoin de la boucle de l'éditeur)
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class TrameCheck
{
    static double t0; static int etape, erreurs; static double prochain; static ListenerRecorder rec; static bool capture1, capture2;
    public static bool quitterALaFin = true;      // faux pour laisser l'éditeur ouvert à la fin
    public static bool terminee;

    public static void SansRA()
    {
        t0 = 0; etape = 0; erreurs = 0; prochain = 0; essai = 0; capture1 = capture2 = false; terminee = false;
        PlayerSettings.runInBackground = true;
        EditorSceneManager.OpenScene(TrameBuilder.SCENE_SANS_RA);
        Application.logMessageReceived -= CompterErreurs; Application.logMessageReceived += CompterErreurs;
        EditorSettings.enterPlayModeOptionsEnabled = true; EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload;
        EditorApplication.update += Tick; EditorApplication.EnterPlaymode();
    }

    // essai de l'interface : on manipule les vrais éléments (curseur, case, liste, bouton) et on vérifie que la simulation suit
    static int essai;
    static Reglage Trouver(Reglage.Parametre p, int echo = 0)
    {
        foreach (var r in Object.FindObjectsByType<Reglage>()) if (r.parametre == p && r.echo == echo) return r;
        return null;
    }
    static void TesterInterface(double t, Echo[] echos, Occultant occ)
    {
        var pan = Object.FindAnyObjectByType<Panneau>(); if (pan == null) return;
        if (essai == 0 && t > 3.0) { pan.Montrer(2); essai = 1; }
        else if (essai == 1 && t > 3.3)
        {
            Trouver(Reglage.Parametre.ParoiVisible).bascule.isOn = false; bool cache = !occ.visible;
            Trouver(Reglage.Parametre.ParoiVisible).bascule.isOn = true;
            Trouver(Reglage.Parametre.Matiere).liste.value = 3; Trouver(Reglage.Parametre.ParoiX).curseur.value = 2f;
            Debug.Log($"[Check] interface paroi : masquer={cache}, matière='{occ.Nom}', x={occ.transform.position.x:0.0}");
            pan.Montrer(0); essai = 2;
        }
        else if (essai == 2 && t > 3.6)
        {
            Trouver(Reglage.Parametre.Vitesse).curseur.value = 9f; Trouver(Reglage.Parametre.Hauteur).curseur.value = 1.5f; Trouver(Reglage.Parametre.PositionY).curseur.value = 3f;
            Debug.Log($"[Check] interface écho 1 : vitesse={echos[0].vitesse:0.0}, hauteur du son={echos[0].Source.pitch:0.00}, y={echos[0].decalage.y:0.0}");
            pan.Montrer(3); essai = 3;
        }
        else if (essai == 3 && t > 3.9)
        {
            Trouver(Reglage.Parametre.Occultation).bascule.isOn = false; bool sansOccultation = !Object.FindAnyObjectByType<Simulation>().Occultation;
            Trouver(Reglage.Parametre.Reinitialiser).bouton.onClick.Invoke();
            Debug.Log($"[Check] interface rendu : occultation coupée={sansOccultation} ; après réinitialisation : vitesse={echos[0].vitesse:0.0}, hauteur={echos[0].Source.pitch:0.00}, matière='{occ.Nom}', x={occ.transform.position.x:0.0}, occultation={Object.FindAnyObjectByType<Simulation>().Occultation}");
            echos[1].Allumer(false);              // la réinitialisation rallume l'Écho 2 ; le reste de la vérification le veut éteint jusqu'à t = 18 s
            pan.Montrer(0); essai = 4;
        }
    }

    static void CompterErreurs(string msg, string pile, LogType type)
    {
        if (type == LogType.Exception || type == LogType.Error) { erreurs++; Debug.Log("[Check] ERREUR : " + msg.Split('\n')[0]); }
    }

    static void Tick()
    {
        if (!EditorApplication.isPlaying)
        {
            if (etape == 9)
            {
                EditorApplication.update -= Tick; Application.logMessageReceived -= CompterErreurs; EditorSettings.enterPlayModeOptionsEnabled = false;
                etape = 10; terminee = true;
                if (quitterALaFin) EditorApplication.Exit(erreurs == 0 ? 0 : 1);
            }
            return;
        }
        if (t0 == 0) t0 = EditorApplication.timeSinceStartup;
        double t = EditorApplication.timeSinceStartup - t0;
        var echos = Object.FindObjectsByType<Echo>(); System.Array.Sort(echos, (a, b) => string.CompareOrdinal(a.name, b.name));
        var occ = Object.FindAnyObjectByType<Occultant>();
        if (etape == 0 && t > 2)
        {
            rec = Camera.main.gameObject.AddComponent<ListenerRecorder>(); rec.Clear(); rec.recording = true;
            Debug.Log($"[Check] interface : {Object.FindObjectsByType<Reglage>().Length} réglages, {Object.FindObjectsByType<UnityEngine.UI.Slider>().Length} curseurs");
            Debug.Log($"[Check] spatialiseur '{AudioSettings.GetSpatializerPluginName()}', {echos.Length} Échos, occultant '{occ.Nom}', sortie {AudioSettings.outputSampleRate} Hz");
            echos[1].Allumer(false);
            etape = 1; prochain = t;
        }
        if (false && t >= prochain)
        {
            prochain += 1.0;
            foreach (var e in echos)
                Debug.Log($"[Check] t={t:0.0} {e.name} mode={e.mode} pos={e.transform.position} v={e.VitesseMesuree:0.0} m/s joue={e.Source.isPlaying} spatialise={e.Source.spatialize} allume={e.Allume}");
        }
        TesterInterface(t, echos, occ);
        if (etape == 2 && !capture1 && t > 16.5) { capture1 = true; ScreenCapture.CaptureScreenshot("Logs/jeu_1.png"); }
        if (etape == 3 && !capture2 && t > 22.0) { capture2 = true; ScreenCapture.CaptureScreenshot("Logs/jeu_2.png"); }
        // 5-10 s : Écho 1 immobile derrière la paroi en béton ; 10-15 s : paroi masquée ; 15-18 s : l'orbite reprend ; 18-28 s : Écho 2 seul (Doppler)
        if (etape == 1 && t > 5) { echos[0].mode = Echo.Mode.Fixe; echos[0].decalage = new Vector3(0f, 1.6f, 3f); Debug.Log("[Check] t=5 Écho 1 immobile derrière la paroi"); etape = 11; }
        if (etape == 11 && t > 10) { occ.Afficher(false); Debug.Log("[Check] t=10 paroi masquée"); etape = 12; }
        if (etape == 12 && t > 15) { occ.Afficher(true); echos[0].mode = Echo.Mode.Orbite; etape = 2; }
        if (etape == 2 && t > 18) { occ.Choisir(4); echos[0].Allumer(false); echos[1].Allumer(true); Debug.Log($"[Check] t=18 paroi '{occ.Nom}', {echos[0].name} éteint, {echos[1].name} allumé"); etape = 3; }
        if (etape == 3 && t > 28)
        {
            rec.recording = false; rec.Save("Logs/ecoute_sans_ra.wav");
            Debug.Log($"[Check] FIN erreurs={erreurs}");
            etape = 9; EditorApplication.ExitPlaymode();
        }
    }
}
