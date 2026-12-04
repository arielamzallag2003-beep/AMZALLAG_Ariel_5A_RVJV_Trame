using UnityEngine;

// Les ondes dessinées sur la table sous un Écho (scène avec RA) : elles le suivent, et battent avec le son qu'il émet.
// On voit ainsi d'où vient le son, même quand l'Écho lui-même est caché par la paroi.
public class OndesSol : MonoBehaviour
{
    public Echo echo;
    public Transform support;          // le support du marqueur : son plan est la table
    public Renderer rendu;

    static readonly int IdPulse = Shader.PropertyToID("_Pulse");
    MaterialPropertyBlock bloc;

    void LateUpdate()
    {
        if (echo == null || support == null) return;
        if (bloc == null) bloc = new MaterialPropertyBlock();
        rendu.enabled = echo.Allume;
        Vector3 p = support.InverseTransformPoint(echo.transform.position); p.y = 0.0012f;
        transform.position = support.TransformPoint(p); transform.rotation = support.rotation * Quaternion.Euler(90f, 0f, 0f);
        rendu.GetPropertyBlock(bloc); bloc.SetFloat(IdPulse, 0.25f + 1.4f * echo.Niveau); rendu.SetPropertyBlock(bloc);
    }
}
