# GameARR

Outil auto-hébergé qui surveille une bibliothèque de jeux vidéo et récupère les fichiers via les indexeurs et clients de téléchargement fournis par l'utilisateur, sur le modèle de Radarr/Sonarr.

## Language

### Catalogue

**Jeu**:
Une œuvre vidéoludique, indépendamment du support sur lequel elle sort. Un remaster ou un remake est un Jeu distinct, lié à l'original.
_Avoid_: Titre, game, produit

**Plateforme**:
Un support matériel ou logiciel sur lequel un Jeu peut sortir (PC, PS2, GameCube, Switch, PS5…).
_Avoid_: Console, système, support

**Portage**:
Un Jeu sur une Plateforme donnée ; c'est l'unité que l'utilisateur surveille et récupère.
_Avoid_: Édition, version, sortie

**Variante**:
Une déclinaison commerciale ou régionale d'un même Portage (GOTY, Platinum, Complete, PAL, NTSC, JP).
_Avoid_: Édition, version

**Contenu**:
Un élément récupérable d'un Portage : le jeu de base, une mise à jour ou un DLC.
_Avoid_: Fichier, item, épisode

**Date de sortie**:
Le jour où un Contenu devient disponible sur sa Plateforme. Un Contenu est « sorti » une fois cette date passée, « non sorti » avant (`released` et `unreleased` dans le code). « Sortie » seul ne désigne jamais un Portage, et la Date de sortie n'est pas la date d'une release d'indexeur.
_Avoid_: Date de diffusion, air date, date de parution

**Recomp**:
Une version PC native d'un Jeu console, obtenue par recompilation et qui exige le Contenu d'origine pour fonctionner.
_Avoid_: Port PC, décompilation

### Préférences

**Profil de préférences**:
L'ensemble ordonné des critères (région, langue, format, dump vérifié) qui décide quelle release accepter pour une Plateforme et quand la remplacer par une meilleure.
_Avoid_: Profil de qualité, qualité
