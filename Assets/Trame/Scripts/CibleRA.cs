using UnityEngine;
using Vuforia;

// Un marqueur de la scène avec RA, et ce qu'il porte.
//  - Ce qu'il porte est attaché à un support qui suit le marqueur sans trembler (SuiviLisse).
//  - Quand Vuforia perd le marqueur (une main passe devant, il sort du champ, la caméra bouge trop vite), rien ne disparaît tout de suite :
//    le support garde sa dernière pose sûre pendant « maintien » secondes. Un marqueur caché un instant ne fait donc pas clignoter la scène.
//    Passé ce délai, le contenu est masqué et les sources se taisent.
[RequireComponent(typeof(ObserverBehaviour))]
public class CibleRA : MonoBehaviour
{
    public SuiviLisse support;         // parent de tout ce que porte le marqueur
    public Echo[] echos;               // sources dont ce marqueur est l'ancre
    public GameObject apercu;          // image du marqueur, visible seulement dans l'éditeur pour s'y retrouver
    public float maintien = 4f;        // s

    public bool Suivie { get; private set; }       // vu en ce moment
    public bool Presente { get; private set; }     // vu, ou perdu depuis moins de « maintien » secondes
    public string Etat { get; private set; } = "pas encore vu";

    ObserverBehaviour observateur;
    float perduA;

    void Awake()
    {
        if (apercu != null) Destroy(apercu);
        observateur = GetComponent<ObserverBehaviour>();
        observateur.OnTargetStatusChanged += Change;
    }

    void Start() { Montrer(false); }
    void OnDestroy() { if (observateur != null) observateur.OnTargetStatusChanged -= Change; }

    void Change(ObserverBehaviour o, TargetStatus etat)
    {
        Etat = etat.Status + " / " + etat.StatusInfo;
        Debug.Log("[RA] " + name + " : " + Etat + "  (échelle du marqueur " + transform.lossyScale.x.ToString("0.000") + ", du support " + (support != null ? support.transform.lossyScale.x.ToString("0.000") : "-")
                  + ", distance à la caméra " + (Camera.main != null ? Vector3.Distance(Camera.main.transform.position, transform.position).ToString("0.00") : "-") + " m)");
        // Seule une vue directe compte (TRACKED). Quand le marqueur est caché, Vuforia continue un moment à deviner sa pose (EXTENDED_TRACKED),
        // mais avec une webcam, sans capteurs de mouvement, cette pose devinée tremble beaucoup : on préfère garder la dernière pose sûre.
        Voir(etat.Status == Status.TRACKED);
    }

    // pour les vérifications automatiques, sans caméra : fait comme si le marqueur était vu
    public void Forcer(bool suivie) { Voir(suivie); if (!suivie) Montrer(false); }

    void Voir(bool vue)
    {
        if (vue == Suivie) return;
        Suivie = vue;
        if (vue)
        {
            if (!Presente) { if (support != null) support.Recaler(); Montrer(true); }      // retour après une vraie absence : on se replace d'un coup
            if (support != null) support.actif = true;
        }
        else { perduA = Time.time; if (support != null) support.actif = false; }         // figé sur place, en attendant
    }

    void Update() { if (Presente && !Suivie && Time.time - perduA > maintien) Montrer(false); }

    void Montrer(bool oui)
    {
        Presente = oui;
        if (support != null) support.gameObject.SetActive(oui);
        if (echos != null) foreach (var e in echos) if (e != null) e.Suivre(oui);
    }
}
