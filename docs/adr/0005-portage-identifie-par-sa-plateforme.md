# Un Portage s'identifie par sa Plateforme, qui porte le profil et le dossier racine

Un Portage (`Port`) reste un document embarqué de son Jeu, comme la saison chez Sonarr, et sa clé est sa Plateforme : `SeasonNumber` devient `PlatformId`. Un Contenu se repère par (`GameId`, `PlatformId`, `ContentNumber`), la forme exacte de (série, numéro de saison, numéro d'épisode). La surveillance, la recherche et les statistiques par saison se transposent donc au Portage sans réécriture, ce qui était l'argument de l'ADR 0001. Le Profil de préférences et le dossier racine sont portés par la Plateforme, pas par chaque Portage : le glossaire définit le profil « pour une Plateforme », la user story 4 aussi, et l'arborescence ES-DE range par Plateforme.

`PlatformId` désigne l'identifiant local d'une `Platform` (table `Platforms`), qui garde l'identifiant IGDB dans une colonne : le modèle ne dépend pas du fournisseur de métadonnées (ADR 0003).

## Considered Options

- **Une table `Ports` avec son propre identifiant** : clé technique classique, mais (Jeu, Plateforme) est déjà une clé naturelle unique par définition du glossaire, et les Variantes vivent sous le Portage. Il aurait fallu réécrire les 155 fichiers qui lisent `SeasonNumber` (mesuré le 2026-12-15), sans gain.
- **`PlatformId` = identifiant IGDB** : une table de moins, mais le schéma dépendrait d'un fournisseur que l'utilisateur branche avec ses propres clés.
- **Profil et dossier racine sur chaque Portage** : plus souple, mais l'utilisateur devrait les choisir à chaque ajout, et le rangement ES-DE par Plateforme ne serait plus garanti. Une dérogation par Portage reste possible plus tard sans changer ce modèle.

## Consequences

- Les champs propres à la TV se renomment s'ils ont un équivalent (`AirDateUtc` → `ReleaseDate`, `EpisodeNumber` → `ContentNumber`) et se suppriment sinon : types de série, numérotation absolue, date de diffusion quotidienne, ordres alternatifs de saisons, épisodes spéciaux (lot B5b).
- L'entité `Platform` arrive avec le fournisseur IGDB (lot B3), à partir de réponses mesurées. Entre B1 et B3, `PlatformId` est un numéro sans table en face.
- Le profil passe du Jeu à la Plateforme dans B8, le dossier racine dans B7. B1 ne les déplace pas.
- Un nom exposé par l'API se renomme avec le lot qui déclare son type : B1 renomme les commandes et les types de `Core/Tv` vus par l'API, B16 garde les routes et les ressources.
- Décision prise le 2026-12-15 ; motifs détaillés et mesures dans l'issue #1.
