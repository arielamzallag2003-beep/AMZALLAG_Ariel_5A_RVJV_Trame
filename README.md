# Trame : échos sur le Void

Projet final du cours « Réalité virtuelle et augmentée » (ESGI, 5e année RVJV).
Auteur : Ariel AMZALLAG.

Le projet contient deux scènes Unity qui montrent la même simulation sonore :

- `Assets/Trame/Scenes/Trame_SansRA.unity` : la scène sans réalité augmentée ;
- `Assets/Trame/Scenes/Trame_RA.unity` : la scène avec réalité augmentée (Vuforia), où la simulation devient une maquette posée sur deux marqueurs.

Dans les deux scènes, deux sources sonores mobiles, appelées « Échos », sont spatialisées par Steam Audio. Une paroi les cache à la vue et à l'oreille.

## Ce qu'il faut pour lancer le projet

- Unity 6000.6.0f1 (Unity 6.6), avec le pipeline de rendu URP.
- Un casque audio : la spatialisation binaurale ne s'entend pas correctement sur des haut-parleurs.
- Pour la scène avec RA : une webcam (ou un téléphone utilisé comme webcam) et les deux marqueurs imprimés.

Les extensions nécessaires sont déjà dans le projet : Steam Audio 4.8.1 (`Assets/Plugins/SteamAudio`) et Vuforia Engine 11.4.4 (`Packages`).

## Récupérer le projet

Le paquet Vuforia (132 Mo) est stocké avec Git LFS. Il faut donc cloner le dépôt avec Git LFS installé, et non télécharger l'archive ZIP proposée par GitHub :

```
git lfs install
git clone https://github.com/arielamzallag2003-beep/AMZALLAG_Ariel_5A_RVJV_Trame.git
```

## Comment lancer

1. Ouvrir le dossier du projet avec Unity Hub.
2. Ouvrir l'une des deux scènes du dossier `Assets/Trame/Scenes`.
3. Appuyer sur Play.

Les deux scènes sont construites par des scripts d'éditeur. Le menu « Trame » d'Unity permet de les reconstruire entièrement (« Construire la scène sans RA », « Construire la scène avec RA »). Ce n'est pas nécessaire pour les utiliser.

## Scène sans RA : `Trame_SansRA`

### Contenu de la scène

Le décor est volontairement simple : une île de pierre au milieu du vide, quelques ruines (colonnes, arche, marches) et, au centre, une paroi. Les seules lumières vives sont celles des deux sources sonores.

- L'Écho 1 (bleu) est une sphère lumineuse qui tourne autour de la paroi. Il passe devant, puis derrière : son volume baisse alors nettement.
- L'Écho 2 (orange) fait des allers-retours rapides en ligne droite, à 15 m/s : c'est lui qui fait entendre l'effet Doppler.
- La paroi est l'occultant : un bloc plein, qui cache les Échos à la vue et arrête leur lumière. Elle existe en cinq matières (béton, brique, bois, verre, métal), chacune avec son aspect et sa façon de laisser passer le son.
- L'île et les ruines sont aussi des obstacles pour le son.

### Se déplacer

L'auditeur est la caméra.

- Z, Q, S, D : avancer, aller à gauche, reculer, aller à droite.
- A et E : descendre et monter.
- Maj : aller plus vite.
- Clic droit maintenu et souris : tourner la tête.
- Tab : masquer ou afficher le panneau de réglages.

### Le panneau de réglages

Le panneau se trouve à gauche de l'écran. Il comporte quatre onglets.

**Onglets « Écho 1 » et « Écho 2 »** (un onglet par source) :

- Allumé : allume ou éteint la source.
- Son : choisit le son émis parmi huit.
- Volume et hauteur du son.
- Trajectoire : orbite, aller-retour ou immobile.
- Vitesse, rayon de l'orbite.
- Position X, Y, Z : déplace le centre de la trajectoire.
- Replacer au départ de la trajectoire.
- Effet Doppler : force de l'effet (0 le supprime).
- Son 2D ↔ 3D : part de spatialisation.
- Atténuation (logarithmique ou linéaire), distance minimale et distance maximale.

**Onglet « Paroi »** :

- Présente : fait apparaître ou disparaître l'occultant, à la vue comme à l'oreille.
- Matière : béton, brique, bois, verre ou métal.
- Position X, position Z et rotation de la paroi.

**Onglet « Rendu sonore »** :

- Spatialisation binaurale : active ou coupe Steam Audio. Coupée, il ne reste que le panoramique gauche-droite d'Unity, pour comparer.
- Occultation par la paroi, transmission à travers la paroi, réflexions sur l'île et les ruines.
- Profil d'écoute (HRTF) : choix entre plusieurs profils.
- Tout réinitialiser : remet la scène dans son état de départ.

En bas du panneau, un relevé indique pour chaque Écho sa distance, sa direction, sa vitesse, et si la paroi se trouve entre lui et l'auditeur.

## Scène avec RA : `Trame_RA`

### Les marqueurs

La scène utilise deux marqueurs image de la base de données « Vuforia Mars », fournie avec Vuforia :

- **Astronaut** : il porte les deux Échos (les sources sonores) ;
- **Oxygen** : il porte la paroi (l'occultant).

Les images à imprimer se trouvent dans le projet : `Assets/Editor/Vuforia/ForPrint/ImageTargets/target_images_USLetter.pdf`. Il faut les imprimer à leur taille d'origine, sans mise à l'échelle : chaque marqueur mesure environ 7 cm sur 12 cm.

### Mise en place

1. Poser les deux marqueurs à plat sur une table : Astronaut au fond, Oxygen plus près de la caméra et décalé d'une quinzaine de centimètres vers la droite.
2. Ouvrir la scène `Trame_RA` et appuyer sur Play. La caméra s'allume.
3. Montrer les deux marqueurs à la caméra. Un message en haut de l'écran indique quel marqueur n'est pas encore vu.

Si Unity n'utilise pas la bonne caméra, elle se choisit dans la configuration de Vuforia (`Assets/Resources/VuforiaConfiguration`, rubrique « Play Mode »).

Dans ce projet, Vuforia ne démarre pas automatiquement (« Delayed Initialization » est coché), pour que la scène sans RA n'ouvre pas la caméra. La scène avec RA le démarre elle-même.

### Contenu de la scène

La simulation est la même que dans la scène sans RA, réduite à l'échelle d'une maquette : 1 m devient 3 cm. Les objets sont volontairement simples, afin que le réel et le virtuel se distinguent au premier coup d'œil.

- Sur le marqueur Astronaut : deux petites sphères lumineuses, les Échos. L'Écho 1 (bleu) décrit une petite orbite au-dessus du marqueur. L'Écho 2 (orange) est éteint au départ ; il s'allume dans son onglet ou avec la carte Drone.
- Sous chaque Écho, des ondes lumineuses s'élargissent sur la table au rythme du son : elles montrent d'où vient le son, même quand l'Écho est caché.
- Un cadre lumineux entoure chaque marqueur reconnu.
- Sur le marqueur Oxygen : la paroi, dans les mêmes matières que dans la scène sans RA. Elle est montée comme une porte : son montant est planté au centre du marqueur, et la porte (20 cm de long, 12 cm de haut) s'étend d'un seul côté, vers la gauche de la carte.
- Les Échos ne traversent pas la paroi : si leur trajectoire la croise, parce que les marqueurs sont proches, ils glissent le long de sa face et la contournent.
- L'auditeur est la caméra. Pour cacher une source, il suffit de poser le marqueur Oxygen à côté de la ligne qui va de la caméra à la source, puis de tourner la carte : la porte se ferme devant la source, qui disparaît et dont le son est étouffé. Les deux marqueurs n'ont jamais besoin de se toucher ni de se recouvrir, ce qui ferait perdre leur suivi.

### Stabilité

- Ce que porte un marqueur le suit avec un amortissement : les petits tremblements du suivi sont filtrés, les vrais déplacements sont suivis presque sans retard. L'inclinaison, qui est la mesure la plus instable sur un petit marqueur, est filtrée plus fortement et mise en commun entre les marqueurs posés à plat sur la même table.
- Pour un suivi stable, il vaut mieux une caméra fixe, une bonne lumière et des marqueurs bien à plat, vus d'assez près pour être nets.
- Quand un marqueur est caché un instant (une main passe devant, il sort du champ), les objets qu'il porte restent affichés à leur dernière position pendant 4 secondes. Si le marqueur n'est toujours pas visible après ces 4 secondes, ces objets disparaissent et leur son s'arrête. Ils réapparaissent dès que la caméra voit de nouveau le marqueur.

### Régler sans toucher à l'ordinateur

La personne qui tient le téléphone servant de caméra ne peut pas manipuler le panneau en même temps. Deux autres marqueurs de la même base servent donc de cartes de commande. Montrer une carte à la caméra déclenche le réglage une fois. Pour le déclencher de nouveau, il faut cacher la carte, puis la montrer encore.

- Carte **Drone** : source suivante (Écho 1 seul, Écho 2 seul, puis les deux).
- Carte **Fissure** : matière suivante de la paroi (béton, brique, bois, verre, métal, puis sans paroi).

Le réglage choisi s'affiche en grand à l'écran pendant deux secondes.

Les mêmes réglages existent au clavier, sur la rangée des chiffres : 1 pour la source suivante, 2 pour la matière suivante, 3 pour l'objet réel, 4 pour les ombres.

### Le panneau de réglages

Le panneau est le même que dans la scène sans RA, avec des longueurs en centimètres. Les positions se règlent par rapport au marqueur qui porte l'objet. Un cinquième onglet, « Réel », s'ajoute.

**Onglet « Réel »** :

- Objet réel pris en compte : indique à la scène qu'une vraie boîte est posée à droite du marqueur Oxygen, son bord gauche à 10 cm du centre du marqueur.
- Montrer son volume : affiche en rose le volume que la scène attribue à la boîte, pour le faire coïncider avec la vraie.
- Largeur, hauteur, profondeur : dimensions de la boîte.
- Ombres portées : active ou coupe les ombres.

### Occultations entre le réel et le virtuel, et ombres

- **Le virtuel cache le réel** : les objets virtuels sont dessinés par-dessus l'image de la caméra.
- **Le virtuel cache le virtuel** : la paroi cache un Écho qui passe derrière elle.
- **Le réel cache le virtuel** : la boîte réelle est représentée par un volume invisible, qui écrit seulement dans le tampon de profondeur. Un Écho qui passe derrière la boîte n'est plus dessiné.
- **Le virtuel fait de l'ombre au réel** : ce volume et un plan invisible posé sur la table reçoivent les ombres. Là où la paroi ou un Écho leur fait de l'ombre, l'image de la caméra est assombrie.
- **Le réel fait de l'ombre au virtuel** : le volume de la boîte porte une ombre sur les objets virtuels.
- **Le virtuel fait de l'ombre au virtuel** : un Écho qui passe devant la paroi y projette son ombre.

Le matériau utilisé pour ces volumes est `Assets/Trame/Shaders/Reel.shader`.

Limites connues :

- La lumière virtuelle a une direction fixe : elle vient d'en haut, un peu de côté. Les ombres virtuelles ne suivent donc pas l'éclairage réel de la pièce.
- Quand la boîte réelle est prise en compte, son volume assombrit aussi la table à l'endroit où la vraie boîte fait déjà son ombre.
- À l'échelle de la maquette, les vitesses sont trop faibles pour que l'effet Doppler s'entende. Il s'écoute dans la scène sans RA.

## Organisation du projet

- `Assets/Trame/Scenes` : les deux scènes.
- `Assets/Trame/Scripts` : les scripts de la simulation (`Echo`, `Occultant`, `Simulation`), de l'interface (`Reglage`, `Panneau`, `Affichage`) et de la RA (`CibleRA`, `SuiviLisse`, `CarteCommande`, `DemarrageRA`, `OndesSol`).
- `Assets/Trame/Shaders` : la pierre des ruines (`Matiere`), les halos (`Lueur`), les signes lumineux de la RA (`Signe`) et le réel vu par le virtuel (`Reel`).
- `Assets/Trame/Editor` : les scripts qui construisent les deux scènes et l'interface (`TrameBuilder`, `TrameBuilderRA`, `InterfaceBuilder`) et les vérifications automatiques (`TrameCheck`, `TrameCheckRA`).
- `Assets/Trame/Audio`, `Textures`, `Materials`, `SteamAudio` : les sons, les textures et matériaux des cinq matières, et la géométrie acoustique exportée pour Steam Audio.
- `Outils` : les scripts Python qui ont produit les textures des matières et deux des sons.
- `Reconstruire_et_verifier.bat` : reconstruit les deux scènes puis lance les deux vérifications automatiques (Unity doit être fermé). Les résultats sont écrits dans le dossier `Logs`. Ce n'est pas nécessaire pour utiliser le projet.
