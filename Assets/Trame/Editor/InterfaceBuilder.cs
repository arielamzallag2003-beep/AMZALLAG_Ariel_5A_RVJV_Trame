// Construit l'interface de réglage (exigence e du sujet) : un panneau à onglets fait d'éléments UGUI classiques
// (boutons, curseurs, cases à cocher, listes déroulantes). Chaque ligne porte un composant Reglage qui dit ce qu'elle commande.
// La même interface sert aux deux scènes.
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public static class InterfaceBuilder
{
    static DefaultControls.Resources res;
    static Font police;
    static readonly Color Fond = new Color(0.03f, 0.03f, 0.055f, 0.86f), Clair = new Color(0.86f, 0.88f, 0.96f), Discret = new Color(0.86f, 0.88f, 0.96f, 0.55f),
                          Rail = new Color(1f, 1f, 1f, 0.13f), Case = new Color(0.13f, 0.13f, 0.18f, 1f), Pale = new Color(0.72f, 0.78f, 1f);
    const int Largeur = 480, HauteurLigne = 30;

    // k : échelle des longueurs. 1 pour la scène sans RA (en mètres) ; 0,03 pour la maquette en RA, dont les réglages s'affichent en centimètres.
    public static void Construire(Simulation sim, Color[] couleursEchos, string[] matieres, float k = 1f, bool ra = false)
    {
        void Longueur(Transform page, string nom, Reglage.Parametre parametre, int echo, float min, float max, Color accent, bool vitesse = false)
        {
            if (k == 1f) Curseur(page, nom, parametre, echo, min, max, "0.0", vitesse ? " m/s" : " m", accent);
            else Curseur(page, nom, parametre, echo, min * k, max * k, "0.0", vitesse ? " cm/s" : " cm", accent, 100f);
        }

        police = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        res = new DefaultControls.Resources
        {
            standard = Sprite("UI/Skin/UISprite.psd"), background = Sprite("UI/Skin/Background.psd"), knob = Sprite("UI/Skin/Knob.psd"),
            checkmark = Sprite("UI/Skin/Checkmark.psd"), dropdown = Sprite("UI/Skin/DropdownArrow.psd"), mask = Sprite("UI/Skin/UIMask.psd"),
            inputField = Sprite("UI/Skin/InputFieldBackground.psd")
        };

        var es = new GameObject("EventSystem"); es.AddComponent<EventSystem>().sendNavigationEvents = false;   // sinon ZQSD déplacerait aussi les curseurs
        es.AddComponent<InputSystemUIInputModule>();

        var canvasGo = new GameObject("Interface"); var canvas = canvasGo.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.AddComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = 1f;
        canvasGo.AddComponent<GraphicRaycaster>();

        // le panneau, collé au bord gauche
        var panneau = Rect("Panneau", canvasGo.transform);
        panneau.anchorMin = new Vector2(0, 0); panneau.anchorMax = new Vector2(0, 1); panneau.pivot = new Vector2(0, 0.5f);
        panneau.sizeDelta = new Vector2(Largeur, -32); panneau.anchoredPosition = new Vector2(16, 0);
        panneau.gameObject.AddComponent<Image>().color = Fond;
        var vl = panneau.gameObject.AddComponent<VerticalLayoutGroup>(); vl.padding = new RectOffset(18, 18, 14, 14); vl.spacing = 5;
        vl.childControlHeight = true; vl.childControlWidth = true; vl.childForceExpandHeight = false; vl.childForceExpandWidth = true;

        Hauteur(Texte(panneau, "TRAME", 30, Clair, TextAnchor.MiddleLeft, FontStyle.Bold), 36);
        Hauteur(Texte(panneau, ra ? "Maquette en réalité augmentée : deux marqueurs" : "Échos sur le Void : son 3D et occultation", 16, Discret, TextAnchor.MiddleLeft), 22);

        // les onglets
        var barre = Rect("Onglets", panneau); Hauteur(barre, 40);
        var hl = barre.gameObject.AddComponent<HorizontalLayoutGroup>(); hl.spacing = 4; hl.childControlHeight = true; hl.childControlWidth = true; hl.childForceExpandWidth = true; hl.childForceExpandHeight = true;
        string[] titres = ra ? new[] { "Écho 1", "Écho 2", "Paroi", "Son", "Réel" } : new[] { "Écho 1", "Écho 2", "Paroi", "Rendu sonore" };
        var onglets = new Button[titres.Length]; var pages = new GameObject[titres.Length];
        for (int i = 0; i < titres.Length; i++) onglets[i] = Bouton(barre, titres[i], 17);

        for (int i = 0; i < titres.Length; i++)
        {
            var page = Rect("Page_" + titres[i], panneau);
            var pv = page.gameObject.AddComponent<VerticalLayoutGroup>(); pv.spacing = 4; pv.childControlHeight = true; pv.childControlWidth = true; pv.childForceExpandHeight = false; pv.childForceExpandWidth = true;
            pages[i] = page.gameObject;
        }

        // --- un onglet par Écho
        for (int e = 0; e < 2; e++)
        {
            var p = pages[e].transform; var c = couleursEchos[e];
            Titre(p, "La source");
            Bascule(p, "Allumé", Reglage.Parametre.Allume, e, c);
            Liste(p, "Son", Reglage.Parametre.Son, e, sim.nomsDesSons);
            Curseur(p, "Volume", Reglage.Parametre.Volume, e, 0f, 1f, "0", " %", c, 100f);
            Curseur(p, "Hauteur du son", Reglage.Parametre.Hauteur, e, 0.5f, 2f, "0.00", " x", c);
            Titre(p, "Le mouvement");
            Liste(p, "Trajectoire", Reglage.Parametre.Mouvement, e, new[] { "Orbite", "Aller-retour", "Immobile" });
            Longueur(p, "Vitesse", Reglage.Parametre.Vitesse, e, 0f, 40f, c, true);
            Longueur(p, "Rayon de l'orbite", Reglage.Parametre.Rayon, e, 1f, 12f, c);
            Longueur(p, "Position X (gauche-droite)", Reglage.Parametre.PositionX, e, -12f, 12f, c);
            Longueur(p, "Position Y (hauteur)", Reglage.Parametre.PositionY, e, 0.3f, 6f, c);
            Longueur(p, "Position Z (près-loin)", Reglage.Parametre.PositionZ, e, -12f, 20f, c);
            ActionBouton(p, "Replacer au départ de la trajectoire", Reglage.Parametre.Replacer, e);
            Titre(p, "La spatialisation");
            Curseur(p, "Effet Doppler", Reglage.Parametre.Doppler, e, 0f, 5f, "0.0", " x", c);
            Curseur(p, "Son 2D ↔ 3D", Reglage.Parametre.Melange, e, 0f, 1f, "0", " %", c, 100f);
            Liste(p, "Atténuation", Reglage.Parametre.Attenuation, e, new[] { "Logarithmique", "Linéaire" });
            Longueur(p, "Distance minimale", Reglage.Parametre.DistanceMin, e, 0.5f, 10f, c);
            Longueur(p, "Distance maximale", Reglage.Parametre.DistanceMax, e, 5f, 100f, c);
        }

        // --- la paroi
        {
            var p = pages[2].transform;
            Titre(p, "L'occultant");
            Bascule(p, "Présente", Reglage.Parametre.ParoiVisible, 0, Pale);
            Liste(p, "Matière", Reglage.Parametre.Matiere, 0, matieres);
            Note(p, "Chaque matière laisse passer le son différemment : le béton presque rien, le métal et le verre davantage.");
            Titre(p, "Sa position");
            Longueur(p, "Position X (gauche-droite)", Reglage.Parametre.ParoiX, 0, -8f, 8f, Pale);
            Longueur(p, "Position Z (près-loin)", Reglage.Parametre.ParoiZ, 0, -8f, 12f, Pale);
            Curseur(p, "Rotation", Reglage.Parametre.ParoiRotation, 0, -90f, 90f, "0", " °", Pale);
        }

        // --- le rendu sonore
        {
            var p = pages[3].transform;
            Titre(p, "Steam Audio");
            Bascule(p, "Spatialisation binaurale", Reglage.Parametre.SteamAudio, 0, Pale);
            Note(p, "Décochée : simple panoramique gauche-droite d'Unity, pour comparer. À écouter au casque.");
            Bascule(p, "Occultation par la paroi", Reglage.Parametre.Occultation, 0, Pale);
            Bascule(p, "Transmission à travers la paroi", Reglage.Parametre.Transmission, 0, Pale);
            if (!ra) Bascule(p, "Réflexions sur l'île et les ruines", Reglage.Parametre.Reflexions, 0, Pale);
            Liste(p, "Profil d'écoute (HRTF)", Reglage.Parametre.ProfilHRTF, 0, new[] { "Default" });
            Titre(p, "Simulation");
            ActionBouton(p, "Tout réinitialiser", Reglage.Parametre.Reinitialiser, 0);
        }

        // --- le réel et le virtuel (scène avec RA)
        if (ra)
        {
            var p = pages[4].transform;
            Titre(p, "Un objet réel près du marqueur de la paroi");
            Bascule(p, "Objet réel pris en compte", Reglage.Parametre.ObjetReel, 0, Pale);
            Note(p, "Posez une vraie boîte à droite du marqueur de la paroi, son bord gauche à 10 cm du centre du marqueur. Les objets virtuels passent derrière elle, et elle leur fait de l'ombre.");
            Bascule(p, "Montrer son volume (pour le régler)", Reglage.Parametre.ObjetReelVisible, 0, Pale);
            Curseur(p, "Largeur", Reglage.Parametre.BoiteL, 0, 0.02f, 0.3f, "0.0", " cm", Pale, 100f);
            Curseur(p, "Hauteur", Reglage.Parametre.BoiteH, 0, 0.02f, 0.3f, "0.0", " cm", Pale, 100f);
            Curseur(p, "Profondeur", Reglage.Parametre.BoiteP, 0, 0.02f, 0.3f, "0.0", " cm", Pale, 100f);
            Titre(p, "Les ombres");
            Bascule(p, "Ombres portées", Reglage.Parametre.Ombres, 0, Pale);
            Note(p, "Les objets virtuels font de l'ombre sur la table, sur la boîte réelle et les uns sur les autres ; la boîte réelle leur en fait aussi.");
        }

        // --- pied du panneau : le relevé, puis l'aide
        var ressort = Rect("Ressort", panneau); ressort.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;
        var releve = Texte(panneau, "", 15, Clair, TextAnchor.UpperLeft); Hauteur(releve, 66);
        var aff = releve.gameObject.AddComponent<Affichage>(); aff.sim = sim; aff.texte = releve;
        Hauteur(Texte(panneau, ra ? "Astronaut : les Échos.  Oxygen : la paroi, montée en porte (tournez la carte).  Drone, Fissure : source, matière suivante.\nTouches 1 à 4 : source, matière, objet réel, ombres.  Tab : masquer ce panneau" : "ZQSD : se déplacer   A / E : descendre / monter   Maj : plus vite\nClic droit maintenu : tourner la tête   Tab : masquer ce panneau", 14, Discret, TextAnchor.UpperLeft), 38);

        var pan = canvasGo.AddComponent<Panneau>(); pan.onglets = onglets; pan.pages = pages; pan.contenu = panneau.gameObject;
        for (int i = 1; i < pages.Length; i++) pages[i].SetActive(false);
    }

    // ---------------------------------------------------------------- éléments
    static Sprite Sprite(string chemin) => AssetDatabase.GetBuiltinExtraResource<Sprite>(chemin);

    static RectTransform Rect(string nom, Transform parent)
    {
        var go = new GameObject(nom, typeof(RectTransform)); go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    static void Hauteur(Component c, float h, float largeur = -1f, float souple = -1f)
    {
        var le = c.GetComponent<LayoutElement>(); if (le == null) le = c.gameObject.AddComponent<LayoutElement>();
        le.preferredHeight = h; le.minHeight = h; le.flexibleHeight = 0f;
        if (largeur >= 0f) { le.preferredWidth = largeur; le.minWidth = largeur; }
        if (souple >= 0f) le.flexibleWidth = souple;
    }

    static Text Texte(Transform parent, string s, int taille, Color c, TextAnchor ancre, FontStyle style = FontStyle.Normal)
    {
        var t = Rect("Texte", parent).gameObject.AddComponent<Text>();
        t.font = police; t.text = s; t.fontSize = taille; t.color = c; t.alignment = ancre; t.fontStyle = style; t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
        return t;
    }

    static void Titre(Transform page, string s)
    {
        var t = Texte(page, s.ToUpperInvariant(), 13, Discret, TextAnchor.LowerLeft, FontStyle.Bold); t.name = "Titre_" + s; Hauteur(t, 24);
    }

    static void Note(Transform page, string s)
    {
        var t = Texte(page, s, 13, Discret, TextAnchor.UpperLeft, FontStyle.Italic); t.name = "Note"; Hauteur(t, 34);
    }

    // une ligne : le nom du réglage à gauche, l'élément au milieu, la valeur à droite
    static (RectTransform ligne, Reglage reglage) Ligne(Transform page, string nom, Reglage.Parametre parametre, int echo, float largeurNom = 196f)
    {
        var ligne = Rect("Ligne_" + nom, page); Hauteur(ligne, HauteurLigne);
        var hl = ligne.gameObject.AddComponent<HorizontalLayoutGroup>(); hl.spacing = 8; hl.childAlignment = TextAnchor.MiddleLeft;
        hl.childControlHeight = true; hl.childControlWidth = true; hl.childForceExpandWidth = false; hl.childForceExpandHeight = false;
        var t = Texte(ligne, nom, 16, Clair, TextAnchor.MiddleLeft); t.name = "Nom"; t.horizontalOverflow = HorizontalWrapMode.Overflow; Hauteur(t, HauteurLigne, largeurNom);
        var r = ligne.gameObject.AddComponent<Reglage>(); r.parametre = parametre; r.echo = echo;
        return (ligne, r);
    }

    static Text Valeur(Transform ligne, float largeur = 70f)
    {
        var v = Texte(ligne, "", 15, Clair, TextAnchor.MiddleRight); v.name = "Valeur"; v.horizontalOverflow = HorizontalWrapMode.Overflow; Hauteur(v, HauteurLigne, largeur);
        return v;
    }

    static void Curseur(Transform page, string nom, Reglage.Parametre parametre, int echo, float min, float max, string format, string unite, Color accent, float facteur = 1f)
    {
        var (ligne, r) = Ligne(page, nom, parametre, echo);
        var go = DefaultControls.CreateSlider(res); go.name = "Curseur"; go.transform.SetParent(ligne, false); Hauteur(go.transform, 18, -1f, 1f);
        var s = go.GetComponent<Slider>(); s.minValue = min; s.maxValue = max; s.value = min;
        go.transform.Find("Background").GetComponent<Image>().color = Rail;
        go.transform.Find("Fill Area/Fill").GetComponent<Image>().color = new Color(accent.r, accent.g, accent.b, 0.85f);
        go.transform.Find("Handle Slide Area/Handle").GetComponent<Image>().color = Color.white;
        r.curseur = s; r.valeur = Valeur(ligne); r.format = format; r.unite = unite; r.facteur = facteur;
    }

    static void Bascule(Transform page, string nom, Reglage.Parametre parametre, int echo, Color accent)
    {
        var (ligne, r) = Ligne(page, nom, parametre, echo, 290f);
        var go = DefaultControls.CreateToggle(res); go.name = "Case"; go.transform.SetParent(ligne, false); Hauteur(go.transform, 22, 22f);
        var label = go.transform.Find("Label"); if (label != null) Object.DestroyImmediate(label.gameObject);
        var fond = (RectTransform)go.transform.Find("Background"); fond.anchorMin = Vector2.zero; fond.anchorMax = Vector2.one; fond.sizeDelta = Vector2.zero; fond.anchoredPosition = Vector2.zero;
        fond.GetComponent<Image>().color = new Color(0.22f, 0.23f, 0.32f, 1f);
        var coche = (RectTransform)fond.Find("Checkmark"); coche.anchorMin = Vector2.zero; coche.anchorMax = Vector2.one; coche.sizeDelta = new Vector2(-4, -4); coche.GetComponent<Image>().color = accent;
        var ressort = Rect("Ressort", ligne); ressort.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        r.bascule = go.GetComponent<Toggle>(); r.valeur = Valeur(ligne, 50f);
    }

    static void Liste(Transform page, string nom, Reglage.Parametre parametre, int echo, string[] options)
    {
        var (ligne, r) = Ligne(page, nom, parametre, echo);
        var go = DefaultControls.CreateDropdown(res); go.name = "Liste"; go.transform.SetParent(ligne, false); Hauteur(go.transform, 26, -1f, 1f);
        go.GetComponent<Image>().color = Case;
        var d = go.GetComponent<Dropdown>(); d.ClearOptions(); d.AddOptions(new System.Collections.Generic.List<string>(options));
        foreach (var t in go.GetComponentsInChildren<Text>(true)) { t.color = Clair; t.fontSize = 15; t.font = police; t.alignment = TextAnchor.MiddleLeft; t.verticalOverflow = VerticalWrapMode.Overflow; t.horizontalOverflow = HorizontalWrapMode.Overflow; }
        go.transform.Find("Arrow").GetComponent<Image>().color = Clair;
        var modele = go.transform.Find("Template"); modele.GetComponent<Image>().color = new Color(0.07f, 0.07f, 0.1f, 0.98f);
        ((RectTransform)modele).sizeDelta = new Vector2(0, 230);
        var fondItem = modele.Find("Viewport/Content/Item/Item Background"); if (fondItem != null) fondItem.GetComponent<Image>().color = new Color(0.2f, 0.21f, 0.3f, 1f);
        var cocheItem = modele.Find("Viewport/Content/Item/Item Checkmark"); if (cocheItem != null) cocheItem.GetComponent<Image>().color = Clair;
        r.liste = d;
    }

    static Button Bouton(Transform parent, string texte, int taille)
    {
        var go = DefaultControls.CreateButton(res); go.name = "Bouton_" + texte; go.transform.SetParent(parent, false);
        go.GetComponent<Image>().color = Case;
        var t = go.GetComponentInChildren<Text>(); t.text = texte; t.font = police; t.fontSize = taille; t.color = Clair;
        return go.GetComponent<Button>();
    }

    static void ActionBouton(Transform page, string texte, Reglage.Parametre parametre, int echo)
    {
        var b = Bouton(page, texte, 16); Hauteur(b.transform, 32);
        var r = b.gameObject.AddComponent<Reglage>(); r.parametre = parametre; r.echo = echo; r.bouton = b;
    }
}
