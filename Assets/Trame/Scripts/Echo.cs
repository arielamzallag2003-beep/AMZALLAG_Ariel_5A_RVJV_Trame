using UnityEngine;

// Un Écho : une source sonore mobile, spatialisée par Steam Audio (AudioSource + SteamAudioSource sur le même objet).
// Le mouvement est calculé dans le repère de l'ancre : le monde dans la scène sans RA, le marqueur dans la scène avec RA.
// L'effet Doppler vient du déplacement de l'objet (Doppler Level de l'AudioSource) : plus l'Écho va vite, plus il s'entend.
[RequireComponent(typeof(AudioSource))]
public class Echo : MonoBehaviour
{
    public enum Mode { Orbite, Passage, Fixe }

    [Header("Mouvement")]
    public Mode mode = Mode.Orbite;
    public Transform ancre;                                  // repère du mouvement ; vide = le monde
    public Vector3 decalage = new Vector3(0f, 1.6f, 4f);     // centre du mouvement dans le repère de l'ancre (curseurs X, Y, Z)
    public float vitesse = 3.5f;                             // m/s
    public float rayon = 4.5f;                               // m, rayon de l'orbite
    public float ondulation = 0.5f;                          // m, variation de hauteur pendant l'orbite
    public float longueur = 50f;                             // m, longueur du passage rectiligne
    public Vector3 axe = Vector3.forward;                    // direction du passage
    public float lissage = 0f;                               // s ; en RA, amortit les tremblements du suivi du marqueur
    public Occultant eviter;                                 // en RA : la paroi, que l'Écho contourne au lieu de la traverser
    public float marge = 0.012f;                             // m, distance gardée avec la paroi
    public bool eteintAuDepart;                              // la source existe mais attend qu'on l'allume depuis l'interface

    [Header("Apparence")]
    public GameObject visuel;                                // le coeur, le halo, les anneaux et l'aura
    public Renderer[] pulsants;                              // ce qui bat avec le son (propriété _Pulse des shaders)
    public Light lueur;
    public TrailRenderer trainee;

    AudioSource source;
    public AudioSource Source => source != null ? source : (source = GetComponent<AudioSource>());
    bool suivi = true;                                       // en RA : faux tant que le marqueur de la source n'est pas vu
    public bool Allume { get; private set; } = true;
    public float Niveau => niveau;                           // niveau sonore instantané, de 0 à 1
    public float VitesseMesuree { get; private set; }        // m/s, mesurée sur le déplacement réel

    float angle, abscisse, vitesseCourante;
    int sens = 1;
    Vector3 vitesseLissage, dernierePosition;

    // l'Écho bat au rythme du son qu'il émet
    static readonly float[] tampon = new float[128];
    static readonly int IdPulse = Shader.PropertyToID("_Pulse");
    MaterialPropertyBlock bloc;
    float niveau, lueurDeBase;

    void Awake()
    {
        bloc = new MaterialPropertyBlock();
        if (lueur != null) lueurDeBase = lueur.intensity;
    }

    void Start() { Replacer(); if (eteintAuDepart) Allumer(false); }

    void Update()
    {
        float dt = Time.deltaTime;
        if (Allume && suivi) Avancer(dt);
        Vector3 cible = Cible();
        transform.position = lissage > 0f ? Vector3.SmoothDamp(transform.position, cible, ref vitesseLissage, lissage) : cible;
        if (dt > 0f) VitesseMesuree = Mathf.Lerp(VitesseMesuree, (transform.position - dernierePosition).magnitude / dt, 0.2f);
        dernierePosition = transform.position;
        Battre();
    }

    void Battre()
    {
        float cible = 0f;
        if (Allume && Source.isPlaying)
        {
            Source.GetOutputData(tampon, 0);
            float somme = 0f; foreach (float v in tampon) somme += v * v;
            cible = Mathf.Clamp01(Mathf.Sqrt(somme / tampon.Length) * 5f);
        }
        niveau = Mathf.Lerp(niveau, cible, cible > niveau ? 0.5f : 0.12f);
        float pulse = 0.55f + 0.8f * niveau;
        if (lueur != null) lueur.intensity = lueurDeBase * pulse;
        if (pulsants != null) foreach (var r in pulsants) { r.GetPropertyBlock(bloc); bloc.SetFloat(IdPulse, pulse); r.SetPropertyBlock(bloc); }
    }

    void Avancer(float dt)
    {
        if (mode == Mode.Orbite) angle += vitesse / Mathf.Max(rayon, 0.05f) * dt;
        else if (mode == Mode.Passage)
        {
            // aller-retour à vitesse constante ; le demi-tour est progressif pour éviter un saut de hauteur du son
            vitesseCourante = Mathf.MoveTowards(vitesseCourante, sens * vitesse, Mathf.Max(vitesse, 1f) * 4f * dt);
            abscisse += vitesseCourante * dt;
            float demi = longueur * 0.5f;
            if (abscisse > demi) sens = -1; else if (abscisse < -demi) sens = 1;
        }
    }

    // position visée, dans le monde
    Vector3 Cible()
    {
        Vector3 local = decalage;
        if (mode == Mode.Orbite) local += new Vector3(rayon * Mathf.Sin(angle), ondulation * Mathf.Sin(2f * angle), rayon * Mathf.Cos(angle));
        else if (mode == Mode.Passage) local += axe.normalized * abscisse;
        Vector3 monde = ancre != null ? ancre.position + ancre.rotation * local : local;
        return eviter != null ? Contourner(monde) : monde;
    }

    // Si la position visée tombe dans la paroi (les deux marqueurs se placent librement, la trajectoire peut donc la croiser),
    // l'Écho glisse le long de la face la plus proche au lieu de passer au travers.
    Vector3 Contourner(Vector3 monde)
    {
        if (!eviter.visible || !eviter.gameObject.activeInHierarchy) return monde;
        Transform boite = eviter.variantes[eviter.indice].transform;        // un cube de côté 1, mis à l'échelle de la paroi
        Vector3 p = boite.InverseTransformPoint(monde), e = boite.lossyScale;
        Vector3 demi = new Vector3(0.5f + marge / e.x, 0.5f + marge / e.y, 0.5f + marge / e.z);
        if (Mathf.Abs(p.x) >= demi.x || Mathf.Abs(p.y) >= demi.y || Mathf.Abs(p.z) >= demi.z) return monde;
        // sortie par la face la plus proche, mesurée en mètres : une grande face (z), un côté (x) ou le dessus (y) ; jamais par le dessous, où se trouve la table
        float dz = (demi.z - Mathf.Abs(p.z)) * e.z, dx = (demi.x - Mathf.Abs(p.x)) * e.x, dy = (demi.y - p.y) * e.y;
        if (dz <= dx && dz <= dy) p.z = (p.z >= 0f ? 1f : -1f) * demi.z;
        else if (dx <= dy) p.x = (p.x >= 0f ? 1f : -1f) * demi.x;
        else p.y = demi.y;
        return boite.TransformPoint(p);
    }

    // remet l'Écho au début de son mouvement, sans traînée ni vitesse résiduelle
    public void Replacer()
    {
        angle = 0f; abscisse = -longueur * 0.5f; sens = 1; vitesseCourante = 0f; vitesseLissage = Vector3.zero;
        transform.position = Cible(); dernierePosition = transform.position; VitesseMesuree = 0f;
        if (trainee != null) trainee.Clear();
    }

    // allumage / extinction de la source : le son est mis en pause et l'objet disparaît
    public void Allumer(bool oui)
    {
        Allume = oui; Appliquer();
    }

    // en RA : la source se tait et disparaît quand son marqueur n'est plus suivi, et reprend quand il revient
    public void Suivre(bool oui) { suivi = oui; Appliquer(); if (oui) Replacer(); }

    void Appliquer()
    {
        bool oui = Allume && suivi;
        if (oui) { Source.UnPause(); if (!Source.isPlaying) Source.Play(); } else Source.Pause();
        if (visuel != null) visuel.SetActive(oui);
        if (lueur != null) lueur.enabled = oui;
        if (trainee != null) { trainee.Clear(); trainee.enabled = oui; }
    }
}
