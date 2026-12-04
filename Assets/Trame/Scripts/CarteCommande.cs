using UnityEngine;
using Vuforia;

// Une carte de commande : un marqueur qui ne porte rien, mais dont l'apparition devant la caméra déclenche un réglage.
// On peut ainsi changer la simulation sans toucher à l'ordinateur, par exemple quand on tient le téléphone qui sert de caméra :
// on montre la carte, le réglage passe au suivant ; on la cache puis on la remontre pour passer encore au suivant.
[RequireComponent(typeof(ObserverBehaviour))]
public class CarteCommande : MonoBehaviour
{
    public enum Action { SourceSuivante, MatiereSuivante }
    public Action action;
    public Simulation sim;
    public GameObject apercu;
    public float repos = 1.2f;         // s : temps minimal entre deux déclenchements, pour qu'un tremblement du suivi ne compte pas double

    ObserverBehaviour observateur; bool vue; float dernier = -10f;

    void Awake()
    {
        if (apercu != null) Destroy(apercu);
        observateur = GetComponent<ObserverBehaviour>();
        observateur.OnTargetStatusChanged += Change;
    }
    void OnDestroy() { if (observateur != null) observateur.OnTargetStatusChanged -= Change; }

    void Change(ObserverBehaviour o, TargetStatus etat)
    {
        // seulement « vue pour de bon » (TRACKED). Une carte que l'on vient de cacher reste un moment « EXTENDED_TRACKED » : Vuforia devine encore
        // où elle est. Si on comptait cet état comme « vue », la carte ne redeviendrait jamais « cachée » et ne servirait qu'une fois.
        bool maintenant = etat.Status == Status.TRACKED;
        Debug.Log("[RA] carte " + name + " : " + etat.Status);
        if (maintenant && !vue && Time.time - dernier > repos) { dernier = Time.time; Declencher(); }
        vue = maintenant;
    }

    public void Declencher()
    {
        if (action == Action.SourceSuivante) sim.SourceSuivante(); else sim.MatiereSuivante();
    }
}
