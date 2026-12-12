# Nouveautés

Ce que chaque version d'AggioCad apporte à ceux qui dessinent avec lui, la plus
récente d'abord : la copie française de CHANGELOG.md (son format y est décrit), montrée
par la fenêtre What's New quand AggioCad est en français (Dyl-Settings > Environment >
Language). Mêmes versions, mêmes changements, mêmes images ; une version qui
n'y est pas encore est montrée en anglais. Le type de chaque changement est en
français : `### Nouveau : <titre>`, `### Modification : <titre>` ou
`### Correction : <titre>`, dans cet ordre. En UTF-8.

## Next

### Nouveau : Les épaisseurs de ligne à leur largeur imprimée
Les lignes peuvent maintenant s'afficher à l'écran aussi larges qu'à l'impression, à l'échelle du dessin, au lieu des lignes minces d'AutoCAD qui ne suivent pas le zoom. Choisissez l'épaisseur de chaque objet, ou la plume du style de tracé de la présentation : une plume épaisse paraît épaisse avant d'imprimer. Dans l'onglet Objet, l'échelle d'annotation donne la largeur ; dans une présentation, chaque fenêtre montre sa propre échelle. Activez-le dans Agl-Settings > Display > Scaled lineweights ; l'Assistant peut dire pourquoi une ligne paraît trop épaisse.

### Modification : Les petits programmes ont leur propre onglet DynALisp
L'onglet AggioCad garde les outils d'AggioCad : dessin, normes de calques, sortie, configuration et diagnostics. Les petits programmes du module DynALisp (listes de calques, texte, nettoyage, utilitaires, échelles de dessin) sont maintenant dans un onglet DynALisp à côté.

### Modification : Les commandes d'AggioCad commencent par Agl-
Les outils d'AggioCad lui-même s'appellent maintenant Agl- : Agl-Settings, Agl-Gallery, Agl-Manager, Agl-QuickDraw, Agl-Diagnostics et les autres. Tapez Agl dans la ligne de commande pour les voir. Vos noms courts (QD, DIAG...) fonctionnent toujours, et les petits programmes du module DynALisp gardent leurs noms Dyl-. Les messages et les rapports de diagnostic d'AggioCad le nomment aussi AggioCad (Pst-DiagnosticsAggioCad, toujours DIAG-INSTALL).

### Modification : AggioCad nomme ses fichiers et réglages AggioCad
L'apparence de l'interface que vous aviez garde ses couleurs et s'appelle maintenant AggioCad Dark. Les réglages sauvegardés sont un dossier AggioCad Settings (vos DynALisp Settings s'importent toujours), le profil des préférences de fichiers devient AggioCad la prochaine fois que vous lancez Agl-SetFilePrefs, les styles de tracé sont Agl Standard, Black, HalfColor et Thinner, et les gabarits Agl Detail et Agl Architectural Detail. Les matériaux, la phase et l'ordre de tracé de vos dessins sont toujours lus.

## 2.2 - 2026-12-10

### Nouveau : Votre temps et vos modifications sur la page Start
Choisissez ce que montre le graphe de la page Start : Active, le temps où vos mains sont sur la souris ou le clavier ; Working, le temps passé sur un dessin, sa lecture comprise ; Active editing et Editing, ce temps entre une modification et son enregistrement ; Edits et Plugin edits, le nombre de commandes, et de modifications faites par un plug-in comme l'Assistant, qui ont changé vos dessins ; ou Added et Erased, le nombre d'objets dessinés et effacés. Ces nombres sont gardés à l'enregistrement, en tout et pour cette session. Les dessins d'un jeu de feuilles ou d'un projet sont listés sous celui-ci, avec son total. Comparez le temps qu'un projet a vraiment pris à la part passée à dessiner.


### Nouveau : L'aire et la longueur dans l'unité qu'il vous faut
Fini les conversions à la main : sélectionnez un objet et la palette Propriétés donne aussi son aire et sa longueur dans l'unité de votre choix, mètres carrés, hectares, pieds carrés, acres, mètres ou pieds, quelles que soient les unités du dessin. Cliquez sur une valeur pour la copier dans un rapport ou un courriel. À activer dans Dyl-Settings > Overrides > Converted units.
![](Contents/Resources/Docs/Plugins/images/ConvertedUnits-window.png)


### Nouveau : Cinq nouvelles apparences pour AutoCAD
Habillez AutoCAD des couleurs qui vous plaisent : Blueprint (bleu), Forest (vert), Ember (brun chaud) et Plum (violet) rejoignent DynALisp Dark, le gris neutre par défaut, et Midnight, l'ancien gris-bleu un peu plus profond. Chaque apparence colore à la fois le ruban, les palettes, les onglets de fichiers et les fenêtres d'AggioCad. À choisir dans Dyl-Settings > Display > Interface ; l'apparence que vous aviez garde ses couleurs.


### Modification : Un calque caché vous est signalé, jamais rallumé dans votre dos
Quand Quick Draw ou Quick Shape s'apprête à dessiner sur un calque éteint ou gelé, il demande s'il faut le rallumer, ou dessiner dessus tel quel. Avec Auto-phase activé, Phase vous laisse d'abord choisir la bonne phase, si vous aviez oublié de la changer.


### Modification : Tapez dans la galerie dès qu'elle s'ouvre
La recherche de la galerie est prête à son ouverture : tapez quelques lettres d'un préréglage pour le trouver, sans cliquer. Dans toutes les barres de recherche, le curseur commence maintenant là où va le texte, et le texte indicatif s'efface pour lui.


### Modification : Hachurer ce qui est dessiné sans seconde bordure
Pick, Select et Replace ne dessinent plus la bordure du préréglage par-dessus les lignes déjà là. Quand le préréglage a une bordure, Quick Draw demande si elle remplace la bordure existante : répondez Yes et les lignes autour de la zone sont effacées et la bordure du préréglage est dessinée à leur place, dans la phase active quand Auto-phase est activé.


### Modification : Une galerie pour dessiner, un gestionnaire pour régler
La galerie réunit maintenant Quick Draw et Quick Shape, dans deux onglets : un panneau léger et translucide, sans barre de titre ni boutons. Cliquez un préréglage de Quick Draw, puis une méthode, ou cliquez un préréglage de Quick Shape, chaque tuile montrant sa forme, et le dessin commence. Déplacez-la par n'importe quel espace vide, fermez-la avec la croix ou Échap. Les réglages restent dans le Manager : cliquez une tuile avec le bouton droit et choisissez Edit hatch preset pour ouvrir sa hachure dans Hatch Presets. Choisissez une échelle dans sa liste Scale pour voir les hachures à cette échelle ; elle s'ouvre à l'échelle du dessin. Sort classe les tuiles : les préréglages dessinés en dernier d'abord, par nom ou par type.
Le panneau Dessin du ruban suit : Galerie et Gestionnaire remplacent les boutons de Quick Draw, Quick Shape, Materials et Hatch Presets et leurs listes, à côté d'Attribuer, Copier et Afficher le matériau. Le panneau AggioCad, avec Paramètres et Info, passe tout à gauche de l'onglet.
![](Contents/Resources/Docs/Draw/images/Agl-Gallery-shapes.png)


### Modification : Layer Keys, Draw Order et quatre autres outils dans de nouvelles fenêtres
Layer Keys, Draw Order, Data Links, Layer Phase, Object Layer Keys et Quick Select Similar s'ouvrent dans des fenêtres comme le reste d'AggioCad : à vos couleurs, redimensionnables, et modifiées sur place, sans petite boîte de dialogue pour chaque ligne. Filtrez et triez les clés de calque, voyez leur couleur et ne remettez à zéro que celles que vous avez changées. Draw Order ajoute Select Unmatched, pour choisir les objets qu'aucune règle n'ordonne. Quick Select Similar parle maintenant anglais.


### Modification : Des hachures à la bonne taille
Les préréglages de hachures livrés s'affichent maintenant à une taille qui se lit bien sur papier : le béton, le contreplaqué, le bois, le gypse, le mortier, le gravier et les autres motifs d'AutoCAD Architecture ne sont plus beaucoup trop gros. Les motifs d'AutoCAD Architecture sont lus en métrique, comme AutoCAD Architecture les dessine : un béton à 2,5 est dessiné à 25 à 1:10. Aucun n'est plus annotatif : ils suivent l'échelle du dessin (Adaptive scaling) et gardent leur taille sur papier à toutes les échelles. Si vous avez modifié vos préréglages de hachures, les vôtres sont gardés : Reset Selected ou Reset All dans Dyl-HatchPresets vous donne les nouveaux.


### Modification : Auto layer keys, Auto-phase et Auto draw order suivent les grosses commandes
Collez ou décomposez des milliers d'objets : ils vont sur leur clé de calque, dans la phase active et à leur niveau d'ordre de tracé d'un seul coup, sans la pause d'avant, toujours dans cet ordre. Un réglage changé dans Dyl-Settings s'applique tout de suite à tous les dessins ouverts.


### Modification : Les paramètres s'ouvrent depuis la page Start, sans dessin
Cliquez Settings au pied de la page Start : la fenêtre des paramètres s'ouvre aussitôt, sans ouvrir d'abord un dessin vide. Le prochain dessin ouvert applique ce que vous avez enregistré.


### Modification : Des nouveautés plus faciles à parcourir
Vous les lisez : une version à la fois, avec la liste de ses changements en haut, classés en nouveautés, modifications et corrections. All releases montre toutes les versions.


### Modification : L'Assistant a son propre programme d'installation
Installez l'Assistant Aggio Labs pour AutoCAD seulement si vous voulez Claude dans vos dessins. Il connaît toujours vos matériaux et préréglages, et reprend votre dernière conversation.


### Modification : Un site de documentation où l'on se retrouve mieux
La documentation suit votre écran, clair ou foncé, liste chaque outil par groupe à gauche et montre d'un coup d'œil les commandes et alias de chaque outil.


### Modification : Allow Lisp, directement dans la palette de l'Assistant
Allow Lisp est maintenant dans le menu ... de la palette de l'Assistant, et reste activé si vous l'aviez activé.


### Modification : Une documentation qui se lit en une minute
Chaque page de la documentation dit ce que vous faites et ce que vous voyez, en quelques lignes, avec les fenêtres à leur taille réelle.


### Correction : Make Layers lit une liste de calques avec des virgules dans ses descriptions
Une liste modifiée dans Excel, dont les cellules avec une virgule sont entre guillemets, arrêtait Make Layers sur une erreur.

### Correction : Pick hachure seulement la zone cliquée
Pick de Quick Draw fait une seule hachure, comme HACHURES d'AutoCAD, au lieu de plusieurs morceaux qui pouvaient déborder autour d'objets cachés.


### Correction : Une version plus ancienne n'écrase plus votre temps, vos tâches et vos couleurs
Une version d'AggioCad plus ancienne que celle qui a enregistré votre temps actif, vos tâches, vos aperçus ou les couleurs de vos projets les laisse maintenant tels quels et le dit, au lieu de les réécrire sans ce qu'elle ne connaît pas.

### Correction : Chaque projet garde une couleur à lui
Deux projets ne partagent plus une couleur tant que d'autres sont libres, et la pastille d'un dessin sur la page Start a la couleur de ses onglets.


### Correction : La bande de projet d'un dessin verrouillé à sa place
La bande de couleur d'un dessin ouvert en lecture seule ou verrouillé par quelqu'un d'autre se place maintenant avant son cadenas, comme sur les autres onglets, et non entre le cadenas et le nom.


### Correction : La page Start compte maintenant votre temps actif
Elle restait à No active time : votre temps dans chaque dessin enregistré s'affiche chaque fois que vous revenez à la page Start.


### Correction : Le ruban ne gèle plus dans un deuxième dessin
Après avoir modifié un texte ou une cote dans un deuxième dessin, le ruban et les palettes pouvaient cesser de répondre pendant des minutes.


### Correction : Un calque choisi pour un objet ne va plus à tout le dessin
Avec Auto draw order, choisir un calque dans la liste des calques du ruban pouvait y envoyer presque tout le dessin.

## 2.1 - 2026-11-27

### Nouveau : Une page Début faite pour votre travail
Ouvrez AutoCAD sur ce qui compte pour vous : vos gabarits, vos dessins, jeux de feuilles et projets épinglés, vos dessins récents avec leur image, le temps passé sur chaque dessin jour par jour et les tâches de chaque projet. Double-cliquez sur un dessin pour l'ouvrir. À activer dans Dyl-Settings > Overrides > Start page.
![](Contents/Resources/Docs/Core/images/Agl-StartPage-window.png)

### Nouveau : Un AutoCAD sombre de haut en bas
Le ruban, les palettes, Propriétés, la barre d'état, les onglets de fichiers, la barre de titre et l'onglet Début prennent les mêmes couleurs sombres que les fenêtres de DynALisp, et la zone de dessin peut suivre : plus reposant pour les yeux au long d'une journée de dessin. À choisir dans Dyl-Settings > Display > Interface. Une expérience qu'Autodesk ne prend pas en charge.

### Nouveau : Le projet de chaque dessin d'un coup d'œil
Une fine barre de couleur sur chaque onglet de fichier, la même pour tous les dessins d'un projet ou d'un jeu de feuilles : les dessins de chaque projet se repèrent parmi ceux qui sont ouverts. Pratique quand plusieurs projets sont ouverts à la fois. À activer dans Dyl-Settings > Display > File tabs.

### Nouveau : Vos jeux de feuilles reviennent au démarrage
AutoCAD oublie les jeux de feuilles du Gestionnaire du jeu de feuilles quand il se ferme. Avec Reopen sheet sets activé, ils se rouvrent à chaque démarrage, jusqu'à ce que vous les fermiez vous-même : fini de les rouvrir un à un chaque matin. À activer dans Dyl-Settings > Overrides.

### Modification : Les assemblages du code, sans la longue liste
Dans Assembly Presets, chaque assemblage du code apparaît une seule fois (B6), et vous choisissez sa variante (B6a à B6e) dans la liste Variant de la boîte Layers.

### Modification : Un Manager qui suit votre rythme
Chaque onglet du Manager s'ouvre en une demi-seconde environ, Assembly Presets compris, sans clignoter.

### Modification : Des nouveautés pour vous
Cette fenêtre raconte maintenant ce que chaque version vous apporte, avec des images.

### Correction : Un zoom ou un panoramique qui gèle de temps en temps peut être attrapé
Tapez DIAG-RECORD, cliquez Bug now quand il arrive, puis Stop, et envoyez l'enregistrement avec votre rapport.

## 2.0 - 2026-11-25

### Modification : Prêt pour AutoCAD 2025, 2026 et 2027
DynALisp 2.0 est fait pour AutoCAD 2025 et plus récent. Encore sur AutoCAD 2015 à 2024 ? Gardez DynALisp 1.2 : il reçoit encore des correctifs, et son programme d'installation est sur la page des versions.

## 1.2 - 2026-11-25

### Nouveau : Le Manager, tous vos préréglages dans une fenêtre
Quick Draw, Assembly Presets, Quick Shape, Materials et Hatch Presets deviennent les onglets d'une seule fenêtre : passez d'un préréglage à son assemblage, à son matériau et à sa hachure d'un clic, et gardez-la ouverte pendant que vous dessinez.
![](Contents/Resources/Docs/Draw/images/Agl-Manager-window.png)

### Nouveau : Voir comment votre détail se comporte face à la chaleur et à l'humidité
Dyl-Simulation montre par où la chaleur s'échappe d'un détail 2D dessiné avec des matériaux, où la vapeur risque de condenser et comment l'humidité s'accumule mois par mois, selon les méthodes des normes ISO 10211, 6946 et 13788. Repérez les points faibles d'un détail pendant qu'il est encore sur papier.
![](Contents/Resources/Docs/Analysis/images/Agl-Simulation-window.png)

### Nouveau : Posez vos questions à Claude sur le dessin
Posez une question sur le dessin en mots simples, ou demandez une modification : l'Assistant la fait une fois que vous l'approuvez. Text Fix corrige d'un coup les textes d'un dessin. Désactivé tant que vous ne l'activez pas.

### Nouveau : Savoir de quoi chaque objet est fait
Donnez un matériau à ce que vous dessinez, copiez-le d'un objet à un autre et voyez de quoi chaque objet est fait. Les assemblages du code du bâtiment viennent avec leur résistance au feu et leur indice de transmission du son, prêts à vérifier selon le code.
![](Contents/Resources/Docs/Draw/images/Agl-MaterialAssign-window.png)

### Modification : Des fenêtres à la taille de votre écran
Chaque fenêtre tient dans votre écran, se redimensionne et se rouvre là où vous l'avez laissée. Les aperçus de hachures montrent les motifs Drafting à 1:1.

### Modification : Des dessins qui s'ouvrent plus vite
DynALisp n'ajoute plus qu'environ 0,4 s à l'ouverture d'un dessin.

### Correction : SAVE et SAVEAS ne répondent plus Commande inconnue

### Correction : Make Layers et Batch Insert fonctionnent de nouveau

## 1.1 - 2026-11-20

### Nouveau : La documentation sur le Web, en anglais et en français
Chaque bouton Open Docs ouvre la page de son outil sur le site de la documentation, dans la langue choisie dans Dyl-Settings > Environment. Lisez-la sur n'importe quel ordinateur, même sans DynALisp.

### Nouveau : Le ruban parle votre langue
Le ruban de DynALisp est dans la langue de votre AutoCAD, ses groupes comme ses boutons. Rien à régler : il suit l'AutoCAD que vous ouvrez.

### Nouveau : Des révisions partagées par toute l'équipe
Gardez les révisions d'un projet du Project Navigator et de ses feuilles au même endroit, rangées avec le projet : tous ceux qui y travaillent voient la même liste.
![](Contents/Resources/Docs/Output/images/Agl-Revisions-window.png)

### Nouveau : Préréglages de hachures et groupes
Enregistrez vos hachures comme préréglages, rangez tous les outils de préréglages dans les mêmes groupes, et reconstruisez un motif manquant à partir d'une hachure du dessin avec Pick hatch.
![](Contents/Resources/Docs/Draw/images/Agl-HatchPresets-window.png)

### Nouveau : Moins de clics, une ligne de commande plus propre
Choisissez Auto-phase, Phase et les niveaux de Layer Transfer directement dans le ruban. Avec Clean startup (Dyl-Settings > Overrides), la ligne de commande ne garde que les lignes utiles une fois AutoCAD démarré.

### Nouveau : Un rapport à envoyer quand quelque chose ne va pas
Dyl-Diagnostics écrit en un clic un rapport de votre installation, de vos réglages et du dessin. Lisez-le, puis joignez-le à un signalement : rien n'est envoyé sans vous.

### Modification : Plus de mots connus du dictionnaire français
Le dictionnaire orthographique français connaît plus de mots.

### Correction : Fonctionne dans AutoCAD en français et dans d'autres langues

### Correction : AutoCAD Architecture ne gèle plus avec auto-phase activé
Il pouvait geler au premier dessin ouvert.

### Correction : La galerie Quick Draw montre tous les groupes
Même les vides.

## 1.0 - 2026-11-09

### Nouveau : La première version
Une quarantaine d'outils DynALisp et plus de 100 outils de Lee Mac, chacun avec sa page de documentation, dans un seul programme d'installation.
- Dyl-Suite : activez ou désactivez chaque commande, choisissez ses alias, ouvrez sa documentation.
- Dyl-Settings : tous les réglages au même endroit, des dessins à l'affichage.
- Dyl-UserFiles : vos modifications survivent à chaque mise à jour, et passent à un autre ordinateur avec Export et Import settings.
- Dyl-Info : vous dit quand une nouvelle version est sortie et l'installe à la fermeture d'AutoCAD.
