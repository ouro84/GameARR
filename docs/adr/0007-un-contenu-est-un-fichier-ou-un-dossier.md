# Un Contenu occupe un seul élément du disque : un fichier ou un dossier, traité d'un bloc

Un Contenu récupéré est lié à un seul élément du disque, enregistré dans `ContentFile`. Cet élément est soit un fichier (`Jeu.nsp`), soit un dossier entier (un jeu PC, un jeu sur plusieurs disques, une image avec son fichier d'index). GameARR importe, remplace, renomme et supprime cet élément d'un bloc, sans suivre les fichiers qu'un dossier contient. Une release de jeu forme un tout : mélanger les fichiers de deux releases donnerait un jeu cassé, sans rien pour le signaler.

Le lien hérité de Sonarr (`Content.ContentFileId`) reste donc juste : un Contenu a un élément, et `HasFile` garde son sens. Seule change la nature de cet élément.

## Considered Options

- **Suivre chaque fichier** (plusieurs `ContentFile` par Contenu, ou une table de liaison) : plus de détail, mais un remplacement interrompu ou partiel laisserait un mélange de deux releases. Il faudrait aussi définir quand un jeu est complet, ce que le nom d'une release ne dit pas. Un jeu PC peut compter des milliers de fichiers que l'utilisateur ne gère jamais un par un.
- **Toujours un dossier, même pour un seul fichier** : un seul cas à traiter, mais une cartouche ou un fichier Switch se retrouverait dans un dossier inutile, contre la convention de l'ADR 0002 (`<racine>/<plateforme ES-DE>/<Jeu> (<année>) [<Variante>].<ext>`).

## Consequences

- `ContentFile` indique si son chemin désigne un fichier ou un dossier ; sa taille est celle de l'ensemble.
- **Import** : si la release se réduit à un fichier de jeu, GameARR range ce fichier. Sinon, il range le dossier entier. Les fichiers annexes connus (`.nfo`, échantillons) ne comptent pas.
- **Remplacement** : l'ancien élément part à la corbeille seulement une fois le nouveau en place, pour qu'un échec ne laisse jamais l'utilisateur sans jeu.
- **Archives** : GameARR n'extrait rien lui-même, comme Sonarr. Un dossier qui ne contient que des archives n'est pas importé, et la raison s'affiche.
- **Nommage des dossiers**, à fixer dans #7. ES-DE affiche un dossier comme un seul jeu quand son nom se termine par une extension que la Plateforme reconnaît, par exemple `Final Fantasy VII.m3u/` avec `Final Fantasy VII.m3u` dedans, ou `Gran Turismo 5.ps3/` (guide d'ES-DE, « Directories interpreted as files » et « Multiple game files installation », lu le 2026-12-30). Le cas d'un dossier de jeu Windows n'y est pas décrit : À CONFIRMER.
- **Mises à jour et DLC**, hors v1 : chacun reste un Contenu distinct, avec son propre élément. Un DLC livré à l'intérieur du dossier du jeu n'est pas suivi à part.
- **Modification à la main** d'un fichier dans le dossier : GameARR ne la voit pas, sauf si le dossier disparaît ou se vide.
- Décision de l'utilisateur du 2026-12-30 ; relevé du code hérité dans l'issue #88.
