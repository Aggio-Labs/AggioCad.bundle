# Nouveautés

Ce que chaque version d'AggioCad apporte à ceux qui dessinent avec lui, la plus
récente d'abord : la copie française de CHANGELOG.md (son format y est décrit),
montrée par la fenêtre What's New quand AggioCad est en français (Dyl-Settings >
Environment > Language). Mêmes versions, mêmes changements, mêmes images ; une
version qui n'y est pas encore est montrée en anglais. Le type de chaque
changement est en français : `### Nouveau : <titre>`,
`### Modification : <titre>` ou `### Correction : <titre>`, dans cet ordre. En
UTF-8.

## Next

### Nouveau : Les épaisseurs de ligne à leur largeur imprimée

Les lignes peuvent maintenant s'afficher à l'écran aussi larges qu'à
l'impression, à l'échelle du dessin, au lieu des lignes minces d'AutoCAD qui ne
suivent pas le zoom. Choisissez l'épaisseur de chaque objet, ou la plume du
style de tracé de la présentation : une plume épaisse paraît épaisse avant
d'imprimer. Dans l'onglet Objet, l'échelle d'annotation donne la largeur ; dans
une présentation, chaque fenêtre montre sa propre échelle. Activez-le dans
Agl-Settings > Display > Scaled lineweights ; l'Assistant peut dire pourquoi une
ligne paraît trop épaisse. Son bouton d'ouverture donne au calque 0 et aux
calques qui ne s'impriment pas, comme Defpoints, une épaisseur à eux.

### Nouveau : Le dessin dans les couleurs où il s'imprime, ou de ses disciplines

Affichez chaque objet à l'écran dans la couleur où il s'imprime (Plot style), ou
dans la couleur de sa discipline, de son groupe ou de sa phase, sans changer les
tracés. Activez-le dans Agl-Settings > Display > Display colors. En Plot style,
pour les couleurs et les épaisseurs, un onglet sans sa table de styles de tracé
s'affiche comme non réglé, et AggioCad vous dit pourquoi. Son bouton
d'ouverture règle les couleurs, aussi celle du calque 0 et des calques qui ne
s'impriment pas, par exemple un gris pour Defpoints.

### Nouveau : Une roue d'affichage au curseur

Une roue de choix s'ouvre autour du curseur, comme le menu radial d'une souris
3D : un clic change les couleurs d'affichage ou les épaisseurs à leur largeur
imprimée, rend une autre phase active ou active l'Auto-phase, sans ouvrir les
Paramètres. Ouvrez-la avec Ctrl+W, ou un bouton latéral de votre souris ou une
touche de votre choix, réglés avec ce que fait chaque segment dans
Agl-Settings > Display > Display wheel, ou tapez DW.

### Nouveau : Voir pourquoi une ligne s'affiche ainsi

Passez le curseur sur le dessin : une petite boîte le suit et montre le calque,
la couleur, le type de ligne et l'épaisseur de chaque objet tels que réglés et
tels que résolus, sa plume, et la largeur et la couleur dans lesquelles il est
affiché. Tapez LWM, ou cliquez sur Moniteur d'épaisseurs dans le groupe
Dépannage ; appuyez sur Échap pour l'éteindre.

### Nouveau : Deux fonds plus doux pour l'espace objet

Dark gray et Dark blue, le bleu marine des vieux plans, sont plus doux que le
noir sous des lignes blanches. Choisissez-en un dans Agl-Settings > Display >
Model space.

### Nouveau : Une palette d'outils à côté du dessin

Une palette qui reste ancrée à côté du dessin, avec les outils qui servent à
dessiner les détails : montants de bois, tubes d'acier, briques, blocs,
panneaux d'isolant et matériaux de Quick Draw. Chaque tuile montre ce qu'elle
dessine et le dessine d'un clic ; cliquez avec le bouton droit sur un montant
ou un panneau pour choisir une autre taille. Cherchez un outil par son nom, ou
choisissez une palette avec les pastilles. Cliquez sur Palette d'outils dans le
groupe Dessin, ou tapez TLP. Un montant, une brique ou un tube déjà dessiné garde
sa taille : choisissez-en une autre dans la palette Propriétés et il est
redessiné sur place.

### Nouveau : Des montants en rangée, à chaque bout, et des zones remplies

La palette d'outils place maintenant toute une rangée de montants à leur
espacement : cliquez le début du mur et bougez, les montants s'affichent au fur
et à mesure, puis cliquez la fin ou tapez une longueur. Jamb Studs met un
montant de chaque côté d'une ouverture, et Gravel Fill remplit les zones
cliquées. Une pièce à vous se place de la même façon, dans Components.

### Nouveau : Vos propres composants et leurs tailles

Les pièces de la palette d'outils, avec leurs tailles, sont maintenant à vous :
un montant de bois en 2x4, 2x6 et 2x8, un panneau isolant de 25 à 100 mm.
Donnez à une pièce un autre préréglage ou matériau, ajoutez une taille ou créez
votre propre pièce, et la palette d'outils la dessine. Vos changements sont
gardés à part : une mise à jour ne les écrase jamais. Tapez Agl-Components, ou
choisissez l'onglet Components du Manager.

### Modification : Les paramètres en pages, avec une barre latérale et une recherche

Agl-Settings montre maintenant tous ses réglages, page après page, ou une seule
page choisie dans une barre latérale, et une recherche trouve tout réglage par
son nom ou par ce qu'il fait. Les réglages qui
avaient leur propre fenêtre sont des sections de ces pages, chacune activée par
l'interrupteur à côté de son titre.
Tout se règle maintenant à partir de là : vos fichiers, la taille des
fenêtres, les commandes et alias, les clés de calque, le préréglage d'ordre
d'affichage. La fenêtre s'ouvre sur tous les réglages, prête pour une
recherche. Les fenêtres de préréglages s'ouvrent sur tous les groupes, ou sur
le dernier groupe montré si vous préférez : un seul choix dans Settings pour
toutes.

![La fenêtre des paramètres et sa barre latérale](Contents/Resources/Docs/Core/images/Agl-Settings-window.png)

### Modification : Open Docs devient un petit lien

Dans chaque fenêtre, Open Docs est maintenant un petit lien en bas à gauche,
loin des boutons qui ferment la fenêtre.

### Correction : Les nouveaux alias n'arrivaient pas dans les vôtres

Dès que vous aviez changé un alias, les nouveaux alias d'AggioCad, comme TLP,
n'arrivaient jamais ; ils arrivent maintenant, et un alias retiré le reste.

### Correction : Quick Draw s'arrêtait sur un préréglage à bande personnalisée

Rigid Insulation, et tout préréglage dont les extrémités ou les coins sont les
siens, s'arrêtait sur une erreur avant le premier point.

### Correction : System Variables s'ouvre sur un profil vide

Agl-SysVars s'arrêtait sur une erreur quand son profil n'avait encore aucune
variable.

### Correction : L'enregistrement chronomètre tout AggioCad

DIAG-RECORD chronomètre aussi Display colors, Scaled lineweights et les
réacteurs : un moment lent nomme la partie d'AggioCad qui tournait.

### Correction : Draw Order, calques NCS et préréglages de calques de plan

Agl-DrawOrder s'ouvre de nouveau, les calques NCS de niveau 2 et 3 du génie
civil sont créés, et les onze préréglages de calques de plan (A-FLOR, E-FLOR...)
ont maintenant leur fichier : les calques du plan dans leurs couleurs, les
autres en gris.

## 2.3 - 2026-12-14

### Nouveau : Le mode développeur et son onglet AggioDevs

Pour ceux qui modifient AggioCad lui-même : activez Developer mode dans
Agl-Settings pour avoir l'onglet AggioDevs, avec les diagnostics et les outils
du code, et AutoCAD ne demande plus avant de charger les fichiers d'AggioCad.

### Modification : AggioCad a son propre onglet et ses commandes

Les outils d'AggioCad s'appellent maintenant Agl- (Agl-Settings,
Agl-Gallery...), et les petits programmes du module DynALisp passent dans un
onglet à eux. Vos noms courts, réglages, apparences et dessins suivent tels
quels.

### Correction : Make Layers demande la pile, la discipline et le groupe

Une liste de calques qui les laisse ouverts vous les demande avant de créer les
calques.

## 2.2 - 2026-12-10

### Nouveau : Votre temps et vos modifications sur la page Start

Le graphe de la page Start peut maintenant montrer votre temps actif, votre
temps de modification, vos modifications ou les objets dessinés et effacés, pour
chaque dessin et chaque projet. Voyez le temps qu'un projet a vraiment pris.

### Nouveau : L'aire et la longueur dans l'unité qu'il vous faut

La palette Propriétés donne aussi l'aire et la longueur d'un objet en mètres
carrés, hectares, pieds carrés, acres, mètres ou pieds, quelles que soient les
unités du dessin ; cliquez sur une valeur pour la copier. À activer dans
Settings > Overrides > Converted units.
![Unités converties dans la palette Propriétés](Contents/Resources/Docs/Plugins/images/ConvertedUnits-window.png)

### Nouveau : Cinq nouvelles apparences pour AutoCAD

Blueprint, Forest, Ember, Plum et Midnight colorent le ruban, les palettes, les
onglets de fichiers et les fenêtres d'AggioCad. À choisir dans Settings >
Display > Interface.

### Modification : Une galerie pour dessiner, un gestionnaire pour régler

Quick Draw et Quick Shape partagent maintenant une galerie légère, plus rapide
pour choisir et dessiner à la volée : tapez pour chercher dès qu'elle s'ouvre.
Un clic droit sur une tuile ouvre ses réglages dans le Manager.
![La galerie](Contents/Resources/Docs/Draw/images/Agl-Gallery-shapes.png)

### Modification : Quick Draw respecte ce qui est déjà dessiné

Hachurer une zone ne dessine plus une seconde bordure par-dessus les lignes déjà
là, et un calque caché vous est signalé au lieu d'être rallumé dans votre dos.

### Modification : De nouvelles fenêtres pour Layer Keys, Draw Order et 4 autres

Ils s'ouvrent dans des fenêtres comme le reste d'AggioCad : à vos couleurs,
redimensionnables, et modifiées sur place.

### Modification : Des hachures à la bonne taille

Les préréglages de hachures livrés ne sont plus beaucoup trop gros, et gardent
leur taille sur papier à toutes les échelles. Vos propres préréglages sont
gardés.

### Modification : Plus de pause après les grosses commandes

Auto layer keys, Auto-phase et Auto draw order traitent d'un seul coup des
milliers d'objets collés ou décomposés.

### Modification : Les paramètres s'ouvrent depuis la page Start

Plus besoin d'ouvrir d'abord un dessin vide.

### Modification : Les nouveautés et la documentation, plus faciles à lire

Les nouveautés montrent une version à la fois, classées en nouveautés,
modifications et corrections, et chaque outil a une page courte sur le site de
la documentation.

### Modification : L'Assistant a son propre programme d'installation

Installez l'Assistant Aggio Labs pour AutoCAD seulement si vous voulez Claude
dans vos dessins.

### Correction : Make Layers lit les listes modifiées dans Excel

Une virgule dans une description ne l'arrête plus.

### Correction : Pick hachure seulement la zone cliquée

Une seule hachure, comme HACHURES, sans rien qui déborde autour d'objets cachés.

### Correction : La page Start compte votre temps, chaque projet garde sa couleur

Le temps actif s'affiche de nouveau, deux projets ne partagent plus une couleur,
et la bande de l'onglet d'un dessin verrouillé est à sa place.

### Correction : Une ancienne version garde votre temps, vos tâches et couleurs

### Correction : Le ruban ne gèle plus dans un deuxième dessin

### Correction : Un calque choisi pour un objet ne va plus à tout le dessin

## 2.1 - 2026-11-27

### Nouveau : Une page Début faite pour votre travail

Ouvrez AutoCAD sur vos gabarits, vos dessins épinglés et récents, vos projets,
le temps passé sur chacun et leurs tâches. À activer dans Settings > Overrides >
Start page.
![La page Début](Contents/Resources/Docs/Core/images/Agl-StartPage-window.png)

### Nouveau : Un AutoCAD sombre de haut en bas

Le ruban, les palettes, les onglets et la barre de titre prennent les couleurs
sombres des fenêtres d'AggioCad, plus reposantes pour les yeux. À choisir dans
Settings > Display > Interface.

### Nouveau : Le projet de chaque dessin d'un coup d'œil

Une fine bande de couleur sur chaque onglet de fichier, la même pour tous les
dessins d'un projet. À activer dans Settings > Display > File tabs.

### Nouveau : Vos jeux de feuilles reviennent au démarrage

Avec Reopen sheet sets activé (Settings > Overrides), les jeux de feuilles que
vous aviez ouverts reviennent à chaque démarrage.

### Modification : Les assemblages du code, sans la longue liste

Chaque assemblage du code apparaît une seule fois, et vous choisissez sa
variante (B6a à B6e) dans une liste.

### Modification : Un Manager qui suit votre rythme

Chaque onglet s'ouvre en une demi-seconde environ, sans clignoter.

### Modification : Des nouveautés pour vous

Cette fenêtre raconte maintenant ce que chaque version vous apporte.

### Correction : Un zoom ou un panoramique qui gèle parfois peut être attrapé

Tapez DIAG-RECORD, cliquez Bug now quand il arrive, et envoyez l'enregistrement
avec votre rapport.

## 2.0 - 2026-11-25

### Modification : Prêt pour AutoCAD 2025, 2026 et 2027

AggioCad 2.0 est fait pour AutoCAD 2025 et plus récent. Encore sur AutoCAD 2015
à 2024 ? Gardez la version 1.2 : elle reçoit encore des correctifs, et son
programme d'installation est sur la page des versions.

## 1.2 - 2026-11-25

### Nouveau : Le Manager, tous vos préréglages dans une fenêtre

Quick Draw, Assembly Presets, Quick Shape, Materials et Hatch Presets deviennent
les onglets d'une seule fenêtre : passez d'un préréglage à son assemblage, à son
matériau et à sa hachure d'un clic, et gardez-la ouverte pendant que vous
dessinez.
![Le Manager](Contents/Resources/Docs/Draw/images/Agl-Manager-window.png)

### Nouveau : Voir comment votre détail se comporte face à la chaleur et à l'humidité

Dyl-Simulation montre par où la chaleur s'échappe d'un détail 2D dessiné avec
des matériaux, où la vapeur risque de condenser et comment l'humidité s'accumule
mois par mois, selon les méthodes des normes ISO 10211, 6946 et 13788. Repérez
les points faibles d'un détail pendant qu'il est encore sur papier.
![Un détail simulé](Contents/Resources/Docs/Analysis/images/Agl-Simulation-window.png)

### Nouveau : Posez vos questions à Claude sur le dessin

Posez une question sur le dessin en mots simples, ou demandez une modification :
l'Assistant la fait une fois que vous l'approuvez. Text Fix corrige d'un coup
les textes d'un dessin. Désactivé tant que vous ne l'activez pas.

### Nouveau : Savoir de quoi chaque objet est fait

Donnez un matériau à ce que vous dessinez, copiez-le d'un objet à un autre et
voyez de quoi chaque objet est fait. Les assemblages du code du bâtiment
viennent avec leur résistance au feu et leur indice de transmission du son,
prêts à vérifier selon le code.
![Les matériaux d'un dessin](Contents/Resources/Docs/Draw/images/Agl-MaterialAssign-window.png)

### Modification : Des fenêtres à la taille de votre écran

Chaque fenêtre tient dans votre écran, se redimensionne et se rouvre là où vous
l'avez laissée. Les aperçus de hachures montrent les motifs Drafting à 1:1.

### Modification : Des dessins qui s'ouvrent plus vite

AggioCad n'ajoute plus qu'environ 0,4 s à l'ouverture d'un dessin.

### Correction : SAVE et SAVEAS ne répondent plus Commande inconnue

### Correction : Make Layers et Batch Insert fonctionnent de nouveau

## 1.1 - 2026-11-20

### Nouveau : La documentation sur le Web, en anglais et en français

Chaque bouton Open Docs ouvre la page de son outil sur le site de la
documentation, dans la langue choisie dans Dyl-Settings > Environment. Lisez-la
sur n'importe quel ordinateur, même sans AggioCad.

### Nouveau : Le ruban parle votre langue

Le ruban d'AggioCad est dans la langue de votre AutoCAD, ses groupes comme ses
boutons. Rien à régler : il suit l'AutoCAD que vous ouvrez.

### Nouveau : Des révisions partagées par toute l'équipe

Gardez les révisions d'un projet du Project Navigator et de ses feuilles au même
endroit, rangées avec le projet : tous ceux qui y travaillent voient la même
liste.
![La fenêtre des révisions](Contents/Resources/Docs/Output/images/Agl-Revisions-window.png)

### Nouveau : Préréglages de hachures et groupes

Enregistrez vos hachures comme préréglages, rangez tous les outils de
préréglages dans les mêmes groupes, et reconstruisez un motif manquant à partir
d'une hachure du dessin avec Pick hatch.
![Les préréglages de hachures](Contents/Resources/Docs/Draw/images/Agl-HatchPresets-window.png)

### Nouveau : Moins de clics, une ligne de commande plus propre

Choisissez Auto-phase, Phase et les niveaux de Layer Transfer directement dans
le ruban. Avec Clean startup (Dyl-Settings > Overrides), la ligne de commande ne
garde que les lignes utiles une fois AutoCAD démarré.

### Nouveau : Un rapport à envoyer quand quelque chose ne va pas

Dyl-Diagnostics écrit en un clic un rapport de votre installation, de vos
réglages et du dessin. Lisez-le, puis joignez-le à un signalement : rien n'est
envoyé sans vous.

### Modification : Plus de mots connus du dictionnaire français

Le dictionnaire orthographique français connaît plus de mots.

### Correction : Fonctionne dans AutoCAD en français et dans d'autres langues

### Correction : AutoCAD Architecture ne gèle plus avec auto-phase activé

Il pouvait geler au premier dessin ouvert.

### Correction : La galerie Quick Draw montre tous les groupes

Même les vides.

## 1.0 - 2026-11-09

### Nouveau : La première version

Une quarantaine d'outils AggioCad et plus de 100 outils de Lee Mac, chacun avec
sa page de documentation, dans un seul programme d'installation.

- Dyl-Suite : activez ou désactivez chaque commande, choisissez ses alias,
  ouvrez sa documentation.
- Dyl-Settings : tous les réglages au même endroit, des dessins à l'affichage.
- Dyl-UserFiles : vos modifications survivent à chaque mise à jour, et passent à
  un autre ordinateur avec Export et Import settings.
- Dyl-Info : vous dit quand une nouvelle version est sortie et l'installe à la
  fermeture d'AutoCAD.
