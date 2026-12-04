using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using Vuforia;

// Démarre Vuforia pour la scène avec RA. Dans ce projet, Vuforia ne démarre pas tout seul (« Delayed Initialization » est coché dans
// sa configuration), pour que la scène sans RA n'ouvre pas la caméra. Règle aussi les ombres à l'échelle d'une maquette posée sur une table.
public class DemarrageRA : MonoBehaviour
{
    public CibleRA[] cibles;
    public string[] nomsDesCibles;
    public Text etat;                  // rappel affiché tant que les marqueurs ne sont pas tous vus
    public Text annonce;               // ce qui vient de changer (carte de commande ou raccourci), affiché en grand un instant
    public Simulation sim;
    float annonceA = -10f;
    public float distanceDesOmbres = 2f;

    public static bool sansCamera;     // vérifications automatiques : ne pas ouvrir la caméra
    float distanceAvant; bool regle;

    void Start()
    {
        var urp = UniversalRenderPipeline.asset;
        if (urp != null) { distanceAvant = urp.shadowDistance; urp.shadowDistance = distanceDesOmbres; regle = true; }
        if (sim != null) sim.Annonce += Annoncer;
        // deux marqueurs doivent être suivis en même temps (le réglage par défaut de Vuforia n'en suit qu'un)
        VuforiaApplication.Instance.OnVuforiaStarted += PlusieursMarqueurs;
        if (!sansCamera && !VuforiaApplication.Instance.IsInitialized) VuforiaApplication.Instance.Initialize();
    }

    void Annoncer(string s) { if (annonce != null) { annonce.text = s; annonceA = Time.time; } }

    void PlusieursMarqueurs() { if (VuforiaBehaviour.Instance != null) VuforiaBehaviour.Instance.SetMaximumSimultaneousTrackedImages(4); }

    void OnDestroy()
    {
        VuforiaApplication.Instance.OnVuforiaStarted -= PlusieursMarqueurs;
        if (regle && UniversalRenderPipeline.asset != null) UniversalRenderPipeline.asset.shadowDistance = distanceAvant;      // le réglage ne doit pas rester dans le projet
    }

    void Update()
    {
        // raccourcis, pour qui est au clavier : rangée des chiffres
        if (sim != null)
        {
            if (KeyInput.Down(Key.Digit1)) sim.SourceSuivante();
            if (KeyInput.Down(Key.Digit2)) sim.MatiereSuivante();
            if (KeyInput.Down(Key.Digit3)) sim.Basculer("objet");
            if (KeyInput.Down(Key.Digit4)) sim.Basculer("ombres");
        }
        if (annonce != null) { var c = annonce.color; c.a = Mathf.Clamp01(2.5f - (Time.time - annonceA)); annonce.color = c; }
        if (etat == null) return;
        if (sansCamera) { etat.text = ""; return; }
        if (!VuforiaApplication.Instance.IsRunning) { etat.text = "Démarrage de la caméra…"; return; }
        string manque = "";
        for (int i = 0; i < cibles.Length; i++) if (!cibles[i].Presente) manque += (manque == "" ? "" : " et ") + nomsDesCibles[i];
        etat.text = manque == "" ? "" : "Montrez à la caméra : " + manque;
    }
}
