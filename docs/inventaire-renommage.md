# Inventaire du renommage Sonarr → GameARR

Base : Sonarr `v5.0.0.3119`. Comptage au moment de l'import : **40 220 lignes** dans **1 559 fichiers** contiennent `series`, `season` ou `episode` (insensible à la casse). Le chiffre à jour se lit avec `scripts/legacy-terms.sh` (`--total` pour le seul total). Cible : 0 avant la sortie de la v1 (ADR 0001).

L'ordre des lots vit dans GitHub, en dépendances natives `blocked_by` (voir `docs/agents/issue-tracker.md`, « Frontier query ») : un lot est prêt quand tous ses bloqueurs sont fermés. Principes (tour 2, 2026-12-14) : les suppressions d'abord, puis B2 et B1 seuls sous gel backend, puis les autres lots par paires.

La colonne « Nature » est une proposition. Certains modules ne se renomment pas : ils se réécrivent (la logique est propre à la TV) ou disparaissent.

## Backend (code + tests)

| Lot | Dossiers | Lignes (code + tests) | Nature |
|---|---|---|---|
| B1 Modèle | `Core/Tv`, `Core.Test/TvTests`, et le reste de `Core/Datastore` et `Core.Test/Datastore` laissé par B2 | 1 231 + 1 301 | Renommer : Series/Season/Episode → Game/Port/Content, un Portage identifié par sa Plateforme (`PlatformId`, ADR 0005). Modifier la migration initiale en place : tables et colonnes aux noms du glossaire |
| B2 Base de données | `Core/Datastore` (233 migrations), `Core.Test/Datastore` | 588 + 451 | Remplacer les 233 migrations par une migration initiale unique (ADR 0004). Tables et colonnes gardent les noms du modèle jusqu'à B1 |
| B2b PostgreSQL | `Core/Datastore`, branches par moteur | — | Supprimer : SQLite seul (#57), après B1 |
| B3 Métadonnées | `Core/MetadataSource` (SkyHook/TVDB) | 150 + 72 | Réécrire : fournisseur IGDB (ADR 0003) ; créer `Platform` et sa table (ADR 0005) |
| B4 Parser | `Core/Parser` | 866 + 2 300 | Réécrire : noms de releases de jeux (plateforme, région, format) |
| B5 Scene/XEM | `Core/DataAugmentation` (Scene, Xem, DailySeries) | 170 + 165 | Supprimer : propre à la TV |
| B5b Numérotation TV | `SeriesTypes`, numérotation absolue, date quotidienne, `SeasonType`, épisodes spéciaux (transverse) | — | Supprimer (#55), après B1 et avant B4, B6, B7, B10 |
| B5c Rang de saison | Pilote, première et dernière saisons, premières du calendrier, repli « pilote » du contrôle de taille (transverse) | — | Supprimer (#71), après B5b et avant B16, F1, F4 |
| B6 Fichiers | `Core/MediaFiles` | 1 441 + 1 915 | Renommer et adapter (fichiers multiples PC) |
| B7 Nommage | `Core/Organizer` | 434 + 1 161 | Réécrire les tokens : convention ES-DE (ADR 0002) ; dossier racine porté par la Plateforme (ADR 0005) |
| B8 Décision | `Core/DecisionEngine`, `Core/CustomFormats`, `Core/Profiles` | 525 + 1 572 | Adapter : Profil de préférences, porté par la Plateforme (ADR 0005) |
| B9 Téléchargement | `Core/Download`, `Core/Queue` | 720 + 1 151 | Renommer |
| B10 Recherche | `Core/IndexerSearch`, `Core/Indexers` | 681 + 587 | Adapter : catégories Newznab jeux (1000 Console, 4000 PC) au lieu de 5000 TV |
| B11 Listes d'import | `Core/ImportLists` | 253 + 234 | Trier : supprimer AniList, MyAnimeList, Simkl, Trakt, Tmdb, Plex, Sonarr et Rss (watchlist Plex seule) ; garder le socle et Custom |
| B11b Listes d'import | `Core/ImportLists` (socle conservé) | 147 | Renommer, après B1 |
| B12 Notifications | `Core/Notifications` | 977 + 119 | Supprimer Plex, Xbmc, MediaBrowser/Emby, Trakt, après B11 (`ImportLists/Plex` utilise `Notifications.Plex`) |
| B12b Notifications | `Core/Notifications` | — | Renommer les messages, après B1 |
| B13 Extras | `Core/Extras` (sous-titres, NFO Kodi) | 799 + 266 | Supprimer entièrement (jaquettes : idée hors v1) |
| B14 Traductions | `Core/Localization` (45 langues ; `en.json` : 479 lignes) | 8 177 | Supprimer les 43 autres langues (ADR 0004) ; langue d'UI limitée à English et Français |
| B14b Traductions | `en.json`, `fr.json` | 425 clés | Renommer les clés restantes, en dernier ; les autres clés se renomment avec le lot qui touche leur code |
| B15 Annexes | `Statistics`, `SeriesStats`, `History`, `Blocklisting`, `Housekeeping`, `HealthCheck`, `MediaCover`, `AutoTagging`, `RootFolders`, `Configuration`, `Validation`, divers | ≈ 1 000 + ≈ 900 | Renommer |
| B16 API v5 | `Sonarr.Api.V5` | 1 675 | Renommer routes et ressources ; renommer aussi les clés de tri de la file d'attente (`QueueController`, tri en mémoire) avec les noms de colonnes du frontend qui les portent, et retirer leurs alias au singulier |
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

Le script ne compte pas la marque héritée : namespaces `NzbDrone.*` et `Sonarr.*`, noms de projets, `Sonarr.sln`, logo, templates d'issue et de PR de `.github/`. Ce chantier est distinct.
