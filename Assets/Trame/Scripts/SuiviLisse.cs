using System.Collections.Generic;
using UnityEngine;

// Suit un marqueur sans trembler. La pose que Vuforia donne à un petit marqueur bouge à chaque image, surtout son inclinaison : une erreur
// d'un ou deux degrés suffit à faire osciller de plusieurs centimètres le haut d'une paroi posée dessus. Ce qui est attaché au marqueur
// ne lui est donc pas accroché directement, mais à ce support, qui le suit en trois temps :
//  1. l'inclinaison (la direction « vers le haut ») : c'est la plus bruitée et, sur une table, elle ne change presque jamais. Elle est
//     filtrée très lentement, et mise en commun entre les marqueurs posés à plat sur la même table (leurs erreurs se compensent) ;
//  2. l'orientation autour de cette verticale, et 3. la position : filtrées avec un amortissement adaptatif. Un petit écart est du bruit,
//     on le suit lentement ; un grand écart est un vrai déplacement (du marqueur ou de la caméra), on le suit presque sans retard.
// Quand le marqueur n'est plus vu, le support garde sa dernière pose (voir CibleRA).
public class SuiviLisse : MonoBehaviour
{
    public Transform cible;
    public float lent = 0.4f, rapide = 0.04f;                  // constantes de temps (s) pour un petit et pour un grand écart
    public Vector2 ecartPosition = new Vector2(0.004f, 0.05f);  // m : en dessous du premier, « lent » ; au-dessus du second, « rapide »
    public Vector2 ecartAngle = new Vector2(3f, 20f);           // degrés, autour de la verticale
    public float lentHaut = 0.7f;                               // s, pour l'inclinaison
    public Vector2 ecartHaut = new Vector2(5f, 18f);            // degrés
    public float memePlan = 12f;                                // degrés : en dessous, deux marqueurs sont considérés posés sur la même table
    public bool actif = true;                                   // faux : le support reste figé

    static readonly List<SuiviLisse> tous = new List<SuiviLisse>();
    bool pret; Vector3 haut;

    void OnEnable() { tous.Add(this); }
    void OnDisable() { tous.Remove(this); }

    // se place directement sur le marqueur, sans amortissement (première image, ou retour après une perte)
    public void Recaler() { pret = false; }

    void LateUpdate()
    {
        if (cible == null || !actif) return;
        if (!pret) { haut = cible.up; transform.SetPositionAndRotation(cible.position, cible.rotation); pret = true; return; }
        float dt = Time.deltaTime;

        // 1. l'inclinaison : la moyenne des marqueurs vus qui sont à peu près dans le même plan que celui-ci
        Vector3 commun = cible.up;
        foreach (var s in tous) if (s != this && s.actif && s.pret && s.cible != null && Vector3.Angle(s.cible.up, cible.up) < memePlan) commun += s.cible.up;
        commun.Normalize();
        float eh = Vector3.Angle(haut, commun);
        haut = Vector3.Slerp(haut, commun, 1f - Mathf.Exp(-dt / Mathf.Lerp(lentHaut, rapide, Mathf.InverseLerp(ecartHaut.x, ecartHaut.y, eh)))).normalized;

        // 2. l'orientation autour de cette verticale
        Vector3 avant = Vector3.ProjectOnPlane(cible.forward, haut);
        if (avant.sqrMagnitude < 1e-6f) avant = Vector3.ProjectOnPlane(cible.right, haut);
        Quaternion visee = Quaternion.LookRotation(avant.normalized, haut);
        float a = Quaternion.Angle(transform.rotation, visee);
        transform.rotation = Quaternion.Slerp(transform.rotation, visee, 1f - Mathf.Exp(-dt / Mathf.Lerp(lent, rapide, Mathf.InverseLerp(ecartAngle.x, ecartAngle.y, a))));

        // 3. la position
        float d = Vector3.Distance(transform.position, cible.position);
        transform.position = Vector3.Lerp(transform.position, cible.position, 1f - Mathf.Exp(-dt / Mathf.Lerp(lent, rapide, Mathf.InverseLerp(ecartPosition.x, ecartPosition.y, d))));
    }
}
