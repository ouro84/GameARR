# Inventaire du renommage Sonarr → GameARR

Base : Sonarr `v5.0.0.3119`. Comptage au moment de l'import : **40 220 lignes** dans **1 559 fichiers** contiennent `series`, `season` ou `episode` (insensible à la casse). Le chiffre à jour se lit avec `scripts/legacy-terms.sh` (`--total` pour le seul total). Cible : 0 avant la sortie de la v1 (ADR 0001).

La colonne « Nature » est une proposition. Certains modules ne se renomment pas : ils se réécrivent (la logique est propre à la TV) ou disparaissent.

## Backend (code + tests)

| Lot | Dossiers | Lignes (code + tests) | Nature |
|---|---|---|---|
| B1 Modèle | `Core/Tv`, `Core.Test/TvTests` | 1 231 + 1 301 | Restructurer : Series/Season/Episode → Game/Port/Content, profil et dossier racine portés par le Port |
| B2 Base de données | `Core/Datastore` (233 migrations), `Core.Test/Datastore` | 588 + 451 | Remplacer les 233 migrations par une migration initiale au schéma GameARR (ADR 0004) |
| B3 Métadonnées | `Core/MetadataSource` (SkyHook/TVDB) | 150 + 72 | Réécrire : fournisseur IGDB (ADR 0003) |
| B4 Parser | `Core/Parser` | 866 + 2 300 | Réécrire : noms de releases de jeux (plateforme, région, format) |
| B5 Scene/XEM | `Core/DataAugmentation` (Scene, Xem, DailySeries) | 170 + 165 | Supprimer : propre à la TV |
| B6 Fichiers | `Core/MediaFiles` | 1 441 + 1 915 | Renommer et adapter (fichiers multiples PC) |
| B7 Nommage | `Core/Organizer` | 434 + 1 161 | Réécrire les tokens : convention ES-DE (ADR 0002) |
| B8 Décision | `Core/DecisionEngine`, `Core/CustomFormats`, `Core/Profiles` | 525 + 1 572 | Adapter : Profil de préférences |
| B9 Téléchargement | `Core/Download`, `Core/Queue` | 720 + 1 151 | Renommer |
| B10 Recherche | `Core/IndexerSearch`, `Core/Indexers` | 681 + 587 | Adapter : catégories Newznab jeux (1000 Console, 4000 PC) au lieu de 5000 TV |
| B11 Listes d'import | `Core/ImportLists` | 253 + 234 | Trier : supprimer AniList, MyAnimeList, Simkl, Trakt, Tmdb, Plex, Sonarr ; garder Custom et Rss |
| B12 Notifications | `Core/Notifications` | 977 + 119 | Renommer les messages ; supprimer Plex, Xbmc, MediaBrowser, Trakt |
| B13 Extras | `Core/Extras` (sous-titres, NFO Kodi) | 799 + 266 | Supprimer ou réduire aux jaquettes |
| B14 Traductions | `Core/Localization` (29 langues ; `en.json` : 479 lignes) | 8 177 | Renommer `en.json`, créer `fr.json`, supprimer les 27 autres langues (ADR 0004) |
| B15 Annexes | `Statistics`, `SeriesStats`, `History`, `Blocklisting`, `Housekeeping`, `HealthCheck`, `MediaCover`, `AutoTagging`, `RootFolders`, `Configuration`, `Validation`, divers | ≈ 1 000 + ≈ 900 | Renommer |
| B16 API v5 | `Sonarr.Api.V5` | 1 675 | Renommer routes et ressources |
| B17 API v3 | `Sonarr.Api.V3` | 1 466 | Supprimer (ADR 0004) |
| B18 Autres tests | `Integration.Test`, `Api.Test`, `Common.Test`, `Automation.Test`, `Host*`, `Http*` | ≈ 370 | Renommer avec le lot testé |

## Frontend (`frontend/src`)

| Lot | Dossiers | Lignes | Nature |
|---|---|---|---|
| F1 Bibliothèque | `Series`, `AddSeries`, `Season` | 2 433 + 616 + 17 | Restructurer : vue Jeu avec ses Portages |
| F2 Contenus | `Episode`, `EpisodeFile` | 583 + 80 | Renommer : Contenu |
| F3 Import et recherche | `InteractiveImport`, `InteractiveSearch` | 539 + 241 | Renommer |
| F4 Suivi | `Activity`, `Calendar`, `Wanted` | 338 + 297 + 249 | Renommer |
| F5 Réglages | `Settings` | 447 | Renommer ; Profil de préférences |
| F6 Communs | `Components`, `Utilities`, `Helpers`, `Statistics`, `Parse`, `Commands`, `Organize`, `typings`, `Styles`, `App`, `System`, `Tags`, `RootFolder`, `Diag` | ≈ 700 | Renommer |

## Hors comptage

Le script ne compte pas la marque héritée : namespaces `NzbDrone.*` et `Sonarr.*`, noms de projets, `Sonarr.sln`, `README.md`, workflows `.github/` qui ciblent l'organisation Sonarr (`deploy.yml`, `no_autopilot.yml`, labelers…). Ce chantier est distinct.
