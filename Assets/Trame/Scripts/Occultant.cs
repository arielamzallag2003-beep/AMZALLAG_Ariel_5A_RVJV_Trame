using UnityEngine;

// L'occultant : une paroi qui cache les Échos à la vue et à l'oreille.
// Chaque variante est le même volume avec une matière différente (béton, brique, bois, verre, métal), à l'oeil comme pour Steam Audio.
// Ce sont des SteamAudioDynamicObject : on peut les déplacer, les échanger et les faire disparaître pendant la simulation.
public class Occultant : MonoBehaviour
{
    public GameObject[] variantes;
    public string[] noms;
    public int indice = 0;
    public bool visible = true;
    public GameObject cadre;           // ce qui accompagne la paroi quelle que soit sa matière (son socle, dans la scène avec RA)

    public string Nom => noms != null && indice < noms.Length ? noms[indice] : "";

    void Start() { Appliquer(); }

    public void Choisir(int i) { indice = Mathf.Clamp(i, 0, variantes.Length - 1); Appliquer(); }
    public void Afficher(bool oui) { visible = oui; Appliquer(); }

    void Appliquer()
    {
        for (int i = 0; i < variantes.Length; i++) variantes[i].SetActive(visible && i == indice);
        if (cadre != null) cadre.SetActive(visible);
    }
}
