# Fork de Sonarr plutôt que de Radarr ou d'une réécriture

GameARR est un fork de Sonarr (C#/.NET, React, GPLv3), pas de Radarr ni une réécriture. Un Portage reçoit des Contenus (mises à jour, DLC) pendant toute sa vie, comme une série reçoit des épisodes. La hiérarchie Série → Saison → Épisode de Sonarr se transpose donc en Jeu → Plateforme (Portage) → Contenu, avec la surveillance par saison et des « futurs épisodes » déjà en place.

## Considered Options

- **Radarr** : modèle plus simple (un film = un fichier), suffisant pour une v1 limitée au jeu de base, mais toute la hiérarchie Contenu aurait été à inventer dès le jalon mises à jour/DLC.
- **Réécriture** : stack libre et pas de code « film/série » à démonter, mais on perd l'UI, les intégrations (Prowlarr, clients de téléchargement) et la DA, qui sont le cœur du projet.

## Correspondance des termes

L'UI est renommée dès le départ. Le code est renommé module par module : on renomme le module qu'on touche. Le renommage doit être complet (code, schéma de base, routes API, clés i18n) avant la sortie de la v1. Tant qu'il n'y a pas d'utilisateurs, renommer la base et l'API ne coûte rien ; après, chaque renommage exige une migration et casse les clients de l'API. Juste après l'import, un inventaire des modules concernés produit une issue par module dans le jalon v1. Un compteur des anciens termes tourne en CI et doit atteindre zéro pour publier la v1, hors exceptions listées dans `scripts/legacy-terms.sh` (licence, crédits amont). Base retenue : Sonarr `v5.0.0.3119` (.NET 10, front TypeScript), préférée à la dernière stable v4 qui tourne sur .NET 6, hors support.

| Sonarr (code) | Domaine (GLOSSARY.md) | Code GameARR |
|---|---|---|
| `Series` | Jeu | `Game` |
| `Season` | Portage (Jeu × Plateforme) | `Port` |
| — | Plateforme | `Platform` |
| `Episode` | Contenu | `Content` |
| — | Variante | `Variant` |
| `QualityProfile` | Profil de préférences | `PreferenceProfile` |

## Consequences

- Licence GPLv3 imposée.
- Chez Sonarr, le profil de qualité et le dossier racine sont portés par la série. Ici ils doivent l'être par la Plateforme (Portage) : écart structurel à combler.
- Les mises à jour ne s'additionnent pas toujours comme des épisodes : certaines remplacent les précédentes, d'autres s'empilent. La règle sera tranchée dans le jalon mises à jour/DLC.
