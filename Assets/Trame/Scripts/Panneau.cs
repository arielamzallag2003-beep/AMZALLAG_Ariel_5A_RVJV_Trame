using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Le panneau de réglages : des onglets (un par Écho, la paroi, le rendu sonore) dont un seul est affiché à la fois.
// La touche Tab masque ou affiche le panneau entier.
public class Panneau : MonoBehaviour
{
    public Button[] onglets;
    public GameObject[] pages;
    public GameObject contenu;                  // tout le panneau, masqué par Tab
    public Color couleurActif = Color.white, couleurInactif = new Color(1f, 1f, 1f, 0.45f);
    public int page = 0;

    void Start()
    {
        for (int i = 0; i < onglets.Length; i++) { int n = i; onglets[i].onClick.AddListener(() => Montrer(n)); }
        Montrer(page);
    }

    void Update() { if (KeyInput.Down(Key.Tab)) contenu.SetActive(!contenu.activeSelf); }

    public void Montrer(int n)
    {
        page = n;
        for (int i = 0; i < pages.Length; i++)
        {
            pages[i].SetActive(i == n);
            var t = onglets[i].GetComponentInChildren<Text>(); if (t != null) t.color = i == n ? couleurActif : couleurInactif;
        }
    }
}
