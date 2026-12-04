using System;
using UnityEngine;

// Le coeur de la simulation : il connaît les Échos, la paroi et l'auditeur, et offre à l'interface (Reglage.cs) tout ce qu'elle peut régler.
// Il retient aussi l'état de départ, pour le bouton « Tout réinitialiser ».
public class Simulation : MonoBehaviour
{
    public Echo[] echos;
    public Occultant occultant;
    public Transform auditeur;
    public AudioClip[] sons;
    public string[] nomsDesSons;

    [Header("Réel et virtuel (scène avec RA)")]
    public GameObject objetReel;          // le volume d'un vrai objet posé près du marqueur : il cache le virtuel et porte une ombre dessus
    public Renderer objetReelRendu;
    public Material reelInvisible, reelVisible;
    public Light soleil;
    bool objetVisible;
    public const float BordObjet = 0.1f;     // m : le bord gauche de l'objet réel, mesuré depuis le centre du marqueur de la paroi

    public bool ObjetReel { get => objetReel != null && objetReel.activeSelf; set { if (objetReel != null) objetReel.SetActive(value); } }
    public bool ObjetReelVisible
    {
        get => objetVisible;
        set { objetVisible = value; if (objetReelRendu != null) objetReelRendu.sharedMaterial = value ? reelVisible : reelInvisible; }
    }
    public bool Ombres { get => soleil != null && soleil.shadows != LightShadows.None; set { if (soleil != null) soleil.shadows = value ? LightShadows.Soft : LightShadows.None; } }
    // dimensions de l'objet réel (m) ; il reste posé sur la table
    public Vector3 TailleObjet
    {
        get => objetReel != null ? objetReel.transform.localScale : Vector3.zero;
        set { if (objetReel == null) return; objetReel.transform.localScale = value; var p = objetReel.transform.localPosition; p.y = value.y * 0.5f; p.x = BordObjet + value.x * 0.5f; objetReel.transform.localPosition = p; }
    }

    public event Action Change;                       // l'état a changé hors de l'interface : les réglages se relisent

    SteamAudio.SteamAudioSource[] steam;

    struct EtatEcho
    {
        public Echo.Mode mode; public Vector3 decalage; public float vitesse, rayon, volume, hauteur, doppler, melange, min, max;
        public AudioRolloffMode attenuation; public AudioClip son;
    }
    EtatEcho[] departEchos; Vector3 departParoi; Quaternion rotationParoi; int matiereDepart; bool visibleDepart;
    bool steamDepart, occultationDepart, transmissionDepart, reflexionsDepart;

    void Awake()
    {
        steam = new SteamAudio.SteamAudioSource[echos.Length];
        departEchos = new EtatEcho[echos.Length];
        for (int i = 0; i < echos.Length; i++)
        {
            var e = echos[i]; var s = e.GetComponent<AudioSource>();
            steam[i] = e.GetComponent<SteamAudio.SteamAudioSource>();
            departEchos[i] = new EtatEcho { mode = e.mode, decalage = e.decalage, vitesse = e.vitesse, rayon = e.rayon, volume = s.volume, hauteur = s.pitch,
                                            doppler = s.dopplerLevel, melange = s.spatialBlend, min = s.minDistance, max = s.maxDistance, attenuation = s.rolloffMode, son = s.clip };
        }
        departParoi = occultant.transform.localPosition; rotationParoi = occultant.transform.localRotation; matiereDepart = occultant.indice; visibleDepart = occultant.visible;
        steamDepart = SteamAudioActif; occultationDepart = Occultation; transmissionDepart = Transmission; reflexionsDepart = Reflexions;
    }

    // ---- réglages « au suivant », pour les cartes de commande et les raccourcis du clavier (scène avec RA)
    public event Action<string> Annonce;              // un court message à afficher : ce qui vient de changer

    // Écho 1 seul, puis Écho 2 seul, puis les deux
    public void SourceSuivante()
    {
        bool a = echos[0].Allume, b = echos[1].Allume;
        if (a && !b) { echos[0].Allumer(false); echos[1].Allumer(true); Annonce?.Invoke("Écho 2 seul"); }
        else if (!a && b) { echos[0].Allumer(true); Annonce?.Invoke("Les deux Échos"); }
        else { echos[0].Allumer(true); echos[1].Allumer(false); Annonce?.Invoke("Écho 1 seul"); }
        Change?.Invoke();
    }

    // les cinq matières l'une après l'autre, puis sans paroi
    public void MatiereSuivante()
    {
        if (!occultant.visible) { occultant.Choisir(0); occultant.Afficher(true); }
        else if (occultant.indice + 1 < occultant.variantes.Length) occultant.Choisir(occultant.indice + 1);
        else occultant.Afficher(false);
        Annonce?.Invoke(occultant.visible ? "Paroi : " + occultant.Nom : "Sans paroi");
        Change?.Invoke();
    }

    public void Basculer(string quoi)
    {
        if (quoi == "objet") { ObjetReel = !ObjetReel; Annonce?.Invoke(ObjetReel ? "Objet réel pris en compte" : "Objet réel ignoré"); }
        else { Ombres = !Ombres; Annonce?.Invoke(Ombres ? "Ombres portées" : "Sans ombres"); }
        Change?.Invoke();
    }

    // ---- rendu sonore (réglages communs aux deux Échos)
    public bool SteamAudioActif
    {
        get => steam[0].enabled && echos[0].GetComponent<AudioSource>().spatialize;
        set { for (int i = 0; i < echos.Length; i++) { steam[i].enabled = value; echos[i].GetComponent<AudioSource>().spatialize = value; } }   // sans Steam Audio : simple panoramique d'Unity
    }
    public bool Occultation { get => steam[0].occlusion; set { foreach (var s in steam) s.occlusion = value; } }
    public bool Transmission { get => steam[0].transmission; set { foreach (var s in steam) s.transmission = value; } }
    public bool Reflexions { get => steam[0].reflections; set { foreach (var s in steam) s.reflections = value; } }

    public string[] ProfilsHRTF { get { var m = SteamAudio.SteamAudioManager.Singleton; return m != null && m.hrtfNames != null ? m.hrtfNames : new[] { "Default" }; } }
    public int ProfilHRTF
    {
        get { var m = SteamAudio.SteamAudioManager.Singleton; return m != null ? m.currentHRTF : 0; }
        set { var m = SteamAudio.SteamAudioManager.Singleton; if (m != null && m.hrtfNames != null && m.hrtfNames.Length > 0) m.currentHRTF = Mathf.Clamp(value, 0, m.hrtfNames.Length - 1); }
    }

    public void ChangerSon(int echo, int indice)
    {
        var s = echos[echo].Source; s.clip = sons[Mathf.Clamp(indice, 0, sons.Length - 1)];
        if (echos[echo].Allume) s.Play();
    }
    public int IndiceDuSon(int echo) => Mathf.Max(0, Array.IndexOf(sons, echos[echo].GetComponent<AudioSource>().clip));

    public void Reinitialiser()
    {
        for (int i = 0; i < echos.Length; i++)
        {
            var e = echos[i]; var s = e.Source; var d = departEchos[i];
            e.mode = d.mode; e.decalage = d.decalage; e.vitesse = d.vitesse; e.rayon = d.rayon;
            s.volume = d.volume; s.pitch = d.hauteur; s.dopplerLevel = d.doppler; s.spatialBlend = d.melange; s.minDistance = d.min; s.maxDistance = d.max; s.rolloffMode = d.attenuation;
            if (s.clip != d.son) { s.clip = d.son; s.Play(); }
            e.Allumer(true); e.Replacer();
        }
        occultant.transform.localPosition = departParoi; occultant.transform.localRotation = rotationParoi; occultant.Choisir(matiereDepart); occultant.Afficher(visibleDepart);
        SteamAudioActif = steamDepart; Occultation = occultationDepart; Transmission = transmissionDepart; Reflexions = reflexionsDepart; ProfilHRTF = 0;
        Change?.Invoke();
    }

    // la paroi est-elle sur la ligne droite entre l'auditeur et cet Écho ? (test segment / boîte, dans le repère de la paroi)
    public bool ParoiEntre(int echo)
    {
        if (!occultant.visible) return false;
        var boite = occultant.variantes[occultant.indice].transform;
        Vector3 a = boite.InverseTransformPoint(auditeur.position), b = boite.InverseTransformPoint(echos[echo].transform.position), d = b - a;
        float t0 = 0f, t1 = 1f;
        for (int k = 0; k < 3; k++)
        {
            if (Mathf.Abs(d[k]) < 1e-6f) { if (Mathf.Abs(a[k]) > 0.5f) return false; continue; }
            float u = (-0.5f - a[k]) / d[k], v = (0.5f - a[k]) / d[k];
            t0 = Mathf.Max(t0, Mathf.Min(u, v)); t1 = Mathf.Min(t1, Mathf.Max(u, v));
            if (t0 > t1) return false;
        }
        return true;
    }
}
