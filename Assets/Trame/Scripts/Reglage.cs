using UnityEngine;
using UnityEngine.UI;

// Un réglage de l'interface : il relie un élément (curseur, case à cocher, liste ou bouton) à un paramètre de la simulation.
// Chaque ligne du panneau porte un Reglage ; il suffit de regarder son champ « parametre » pour savoir ce qu'elle commande.
public class Reglage : MonoBehaviour
{
    public enum Parametre
    {
        // un Écho (champ « echo » : 0 ou 1)
        Allume, Son, Mouvement, Vitesse, Rayon, PositionX, PositionY, PositionZ, Volume, Hauteur, Doppler, Melange, Attenuation, DistanceMin, DistanceMax, Replacer,
        // la paroi
        ParoiVisible, Matiere, ParoiX, ParoiZ, ParoiRotation, ObjetReel, ObjetReelVisible, Ombres, BoiteL, BoiteH, BoiteP,
        // le rendu sonore
        SteamAudio, Occultation, Transmission, Reflexions, ProfilHRTF, Reinitialiser
    }

    public Parametre parametre;
    public int echo;
    public Slider curseur;
    public Toggle bascule;
    public Dropdown liste;
    public Button bouton;
    public Text valeur;                 // affiche la valeur courante à droite de la ligne
    public string format = "0.0";
    public string unite = "";
    public float facteur = 1f;          // pour l'affichage seulement (100 pour un pourcentage)

    Simulation sim;
    Echo E => sim.echos[echo];
    AudioSource S => sim.echos[echo].Source;

    void Start()
    {
        sim = FindAnyObjectByType<Simulation>();
        if (parametre == Parametre.ProfilHRTF && liste != null) { liste.ClearOptions(); liste.AddOptions(new System.Collections.Generic.List<string>(sim.ProfilsHRTF)); }
        Lire();
        if (curseur != null) curseur.onValueChanged.AddListener(v => { Ecrire(v); Afficher(v); });
        if (bascule != null) bascule.onValueChanged.AddListener(b => { Ecrire(b ? 1f : 0f); Afficher(b ? 1f : 0f); });
        if (liste != null) liste.onValueChanged.AddListener(i => Ecrire(i));
        if (bouton != null) bouton.onClick.AddListener(() => Ecrire(1f));
        sim.Change += Lire;
    }

    void OnDestroy() { if (sim != null) sim.Change -= Lire; }

    // met l'élément d'interface à la valeur actuelle de la simulation, sans déclencher de changement
    public void Lire()
    {
        float v = Valeur();
        if (curseur != null) curseur.SetValueWithoutNotify(v);
        if (bascule != null) bascule.SetIsOnWithoutNotify(v > 0.5f);
        if (liste != null) { liste.SetValueWithoutNotify(Mathf.RoundToInt(v)); liste.RefreshShownValue(); }
        Afficher(v);
    }

    void Afficher(float v)
    {
        if (valeur == null) return;
        valeur.text = bascule != null ? (v > 0.5f ? "oui" : "non") : (v * facteur).ToString(format) + unite;
    }

    float Valeur()
    {
        switch (parametre)
        {
            case Parametre.Allume: return E.Allume ? 1f : 0f;
            case Parametre.Son: return sim.IndiceDuSon(echo);
            case Parametre.Mouvement: return (int)E.mode;
            case Parametre.Vitesse: return E.vitesse;
            case Parametre.Rayon: return E.rayon;
            case Parametre.PositionX: return E.decalage.x;
            case Parametre.PositionY: return E.decalage.y;
            case Parametre.PositionZ: return E.decalage.z;
            case Parametre.Volume: return E.GetComponent<AudioSource>().volume;
            case Parametre.Hauteur: return E.GetComponent<AudioSource>().pitch;
            case Parametre.Doppler: return E.GetComponent<AudioSource>().dopplerLevel;
            case Parametre.Melange: return E.GetComponent<AudioSource>().spatialBlend;
            case Parametre.Attenuation: return E.GetComponent<AudioSource>().rolloffMode == AudioRolloffMode.Linear ? 1f : 0f;
            case Parametre.DistanceMin: return E.GetComponent<AudioSource>().minDistance;
            case Parametre.DistanceMax: return E.GetComponent<AudioSource>().maxDistance;
            case Parametre.ParoiVisible: return sim.occultant.visible ? 1f : 0f;
            case Parametre.Matiere: return sim.occultant.indice;
            // position dans le repère du parent : le monde dans la scène sans RA, le marqueur de l'occultant dans la scène avec RA
            case Parametre.ParoiX: return sim.occultant.transform.localPosition.x;
            case Parametre.ParoiZ: return sim.occultant.transform.localPosition.z;
            case Parametre.ParoiRotation: { float a = sim.occultant.transform.localEulerAngles.y; return a > 180f ? a - 360f : a; }
            case Parametre.ObjetReel: return sim.ObjetReel ? 1f : 0f;
            case Parametre.ObjetReelVisible: return sim.ObjetReelVisible ? 1f : 0f;
            case Parametre.Ombres: return sim.Ombres ? 1f : 0f;
            case Parametre.BoiteL: return sim.TailleObjet.x;
            case Parametre.BoiteH: return sim.TailleObjet.y;
            case Parametre.BoiteP: return sim.TailleObjet.z;
            case Parametre.SteamAudio: return sim.SteamAudioActif ? 1f : 0f;
            case Parametre.Occultation: return sim.Occultation ? 1f : 0f;
            case Parametre.Transmission: return sim.Transmission ? 1f : 0f;
            case Parametre.Reflexions: return sim.Reflexions ? 1f : 0f;
            case Parametre.ProfilHRTF: return sim.ProfilHRTF;
            default: return 0f;
        }
    }

    void Ecrire(float v)
    {
        bool oui = v > 0.5f; int i = Mathf.RoundToInt(v); Vector3 p;
        switch (parametre)
        {
            case Parametre.Allume: E.Allumer(oui); break;
            case Parametre.Son: sim.ChangerSon(echo, i); break;
            case Parametre.Mouvement: E.mode = (Echo.Mode)i; break;
            case Parametre.Vitesse: E.vitesse = v; break;
            case Parametre.Rayon: E.rayon = v; break;
            case Parametre.PositionX: p = E.decalage; p.x = v; E.decalage = p; break;
            case Parametre.PositionY: p = E.decalage; p.y = v; E.decalage = p; break;
            case Parametre.PositionZ: p = E.decalage; p.z = v; E.decalage = p; break;
            case Parametre.Volume: S.volume = v; break;
            case Parametre.Hauteur: S.pitch = v; break;
            case Parametre.Doppler: S.dopplerLevel = v; break;
            case Parametre.Melange: S.spatialBlend = v; break;
            case Parametre.Attenuation: S.rolloffMode = i == 1 ? AudioRolloffMode.Linear : AudioRolloffMode.Logarithmic; break;
            case Parametre.DistanceMin: S.minDistance = v; break;
            case Parametre.DistanceMax: S.maxDistance = v; break;
            case Parametre.Replacer: E.Replacer(); break;
            case Parametre.ParoiVisible: sim.occultant.Afficher(oui); break;
            case Parametre.Matiere: sim.occultant.Choisir(i); break;
            case Parametre.ParoiX: p = sim.occultant.transform.localPosition; p.x = v; sim.occultant.transform.localPosition = p; break;
            case Parametre.ParoiZ: p = sim.occultant.transform.localPosition; p.z = v; sim.occultant.transform.localPosition = p; break;
            case Parametre.ParoiRotation: sim.occultant.transform.localRotation = Quaternion.Euler(0f, v, 0f); break;
            case Parametre.ObjetReel: sim.ObjetReel = oui; break;
            case Parametre.ObjetReelVisible: sim.ObjetReelVisible = oui; break;
            case Parametre.Ombres: sim.Ombres = oui; break;
            case Parametre.BoiteL: p = sim.TailleObjet; p.x = v; sim.TailleObjet = p; break;
            case Parametre.BoiteH: p = sim.TailleObjet; p.y = v; sim.TailleObjet = p; break;
            case Parametre.BoiteP: p = sim.TailleObjet; p.z = v; sim.TailleObjet = p; break;
            case Parametre.SteamAudio: sim.SteamAudioActif = oui; break;
            case Parametre.Occultation: sim.Occultation = oui; break;
            case Parametre.Transmission: sim.Transmission = oui; break;
            case Parametre.Reflexions: sim.Reflexions = oui; break;
            case Parametre.ProfilHRTF: sim.ProfilHRTF = i; break;
            case Parametre.Reinitialiser: sim.Reinitialiser(); break;
        }
    }
}
