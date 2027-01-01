# GameARR

Fork de Sonarr qui gère une bibliothèque de jeux vidéo au lieu de séries.
Mêmes mécaniques et même DA ; les séries deviennent des Jeux, les saisons
des Portages, les épisodes des Contenus.

## Vocabulaire

Le glossaire fait loi : lis `GLOSSARY.md` avant de nommer quoi que ce
soit (classe, issue, test, libellé d'UI) et emploie ses termes tels quels.
Pour un concept absent du glossaire, propose un terme à l'utilisateur.

## Nom de l'application

GameARR s'écrit à un seul endroit de chaque côté : `BuildInfo.AppName`
pour le serveur, `APP_NAME` (`frontend/src/Utilities/appName.ts`) pour
l'interface. Dans les textes traduits, écris `{appName}`.
`ContractNameFixture` échoue si un texte de `en.json` ou `fr.json` nomme
Sonarr hors des crédits et des liens.

Le logo a une seule source, `Logo/GameARR.svg` : `scripts/render-logo.py`
en tire toutes les icônes. La couleur de GameARR est le violet `#8b5cf6`
(teinte 293 dans `themes.css`, `--accent`) ; le bleu y reste la couleur des
informations, `--infoColor`. Les notifications envoient l'adresse publique du
logo (`NotificationLogo`), lue sur la branche `main` (décidé le 2027-01-01
sur #135).

## Code hérité de Sonarr

GameARR ne lit ni ne touche rien qui appartient à Sonarr, qui peut tourner sur
la même machine : dossier de données, base, sauvegardes, programme, service
Windows, ports (6464 et 4646 ici), catégorie des clients de téléchargement
(`gamearr`), cookies. Un nouveau nom visible hors de l'application (fichier,
processus, clé partagée) s'écrit en clair avec `GameARR` ou `gamearr`, sans
passer par `BuildInfo.AppName`, et une sauvegarde de Sonarr est refusée (décidé
le 2027-01-01 sur #142).

Le code parle encore `Series`/`Season`/`Episode`. Quand tu modifies un
module, renomme ses identifiants selon la table de
`docs/adr/0001-fork-de-sonarr.md`. Le compteur `scripts/legacy-terms.sh`
doit atteindre zéro avant la sortie de la v1 ; le découpage en lots est
dans `docs/inventaire-renommage.md`. Le remote `upstream` pointe vers
Sonarr : sers-t'en pour piocher un correctif, jamais pour fusionner une
branche.

L'ordre des lots vit dans GitHub, en dépendances `blocked_by` : un lot
est prêt quand tous ses bloqueurs sont fermés. Une arête de politique
(signalée par un commentaire sur l'issue) se lève seulement avec
l'accord de l'utilisateur.

Un renommage sémantique Roslyn (`Renamer.RenameSymbolAsync` sur un
`MSBuildWorkspace`) renomme les types partout, mais a laissé 166
références de méthodes dans les projets de test, surtout des lambdas
Moq. Le compilateur les signale toutes en CS1061 : builde
`src/Sonarr.sln` après chaque renommage et corrige aux positions
données. Quand un ancien nom se scinde (`GetSeries` → `GetGame` et
`GetGames`), choisis d'après le type des arguments. Roslyn ne
renomme pas non plus l'usage d'un membre de type anonyme créé par
projection (`group.Key.SeasonNumber`) : même remède (mesuré le
2026-12-15 sur `Core/Tv`).

Autre voie, sans ces oublis : lier chaque identifiant de la solution à
son symbole d'origine en une seule passe (`SemanticModel.GetSymbolInfo`),
puis remplacer les jetons d'après une table. Le build suivant n'a donné
aucune erreur, lambdas Moq comprises (mesuré le
2026-12-22 sur #4, 292 fichiers).

Renommer une variable projetée dans un objet anonyme (`new { seriesId }`)
renomme aussi le membre. Si ce membre est un paramètre Dapper
(`@seriesId` dans le SQL en chaîne), la requête casse sans erreur de
compilation : après un renommage de variables ou de paramètres,
cherche les projections `new { x }` dans le diff et accorde le SQL
(mesuré le 2026-12-16 sur `ContentRepository`).

L'outil de renommage (les deux programmes Roslyn, les preuves par
jetons, l'attribution du reste d'un lot, les tables du lot B1) vit dans
le dépôt privé `ouro84/gamearr-rename-tool`, hors de ce dépôt : ses
tables contiennent les anciens noms et feraient monter le compteur.
Pars de son dossier `lots/b1/` pour outiller un nouveau lot.

Les clés i18n suivent leur code : un lot qui renomme un module renomme
aussi ses clés dans `en.json` et `fr.json` ; un lot qui supprime du code
retire les clés devenues orphelines, après un `git grep` sans appelant.
Une clé construite dynamiquement (préfixe de fournisseur) se vérifie à
la main.
`ContractNameFixture` (`Host.Test`) compare les deux fichiers (clés et
variables) et refuse une clé qui n'apparaît pas entre guillemets dans le
code : une clé construite par morceaux entre dans sa liste d'exceptions,
avec sa raison (décidé le 2027-01-01 sur #37).

Le préfixe d'API du frontend vient aussi du backend :
`window.GameARR.apiRoot`, servi par
`src/Sonarr.Http/Frontend/InitializeJsonController.cs`. Un grep sur
`frontend/` ne le trouve pas.

## Décisions

Les ADR (`docs/adr/`) et le PRD (`docs/prd/`) fixent le périmètre : lis
ceux qui touchent ta tâche avant de coder. Ils changent seulement avec
l'accord de l'utilisateur. Si ta tâche contredit un ADR, arrête-toi et
signale le conflit. Une option écartée dans un ADR revient seulement
avec un élément nouveau.

## Faits

Mesure plutôt que deviner (comportement d'IGDB, d'un indexeur, de
Prowlarr). Consigne le fait mesuré avec sa source et sa date ; un fait
non vérifié s'écrit « À CONFIRMER ».

## Flux de travail

- Une issue, une branche `<type>/<n°issue>-<slug>`
  (ex. `refactor/12-notifications`), une PR vers `main`. `main` ne reçoit
  que des merges de PR.
- Commits conventionnels en anglais : `feat`, `fix`, `refactor`, `test`,
  `docs`, `chore`.
- PR courtes : un lot de l'inventaire peut se livrer en plusieurs PR.
- Ouvre la PR en brouillon : la CI ignore les brouillons. Lance
  `scripts/check.sh`, qui rejoue la CI en local (build, tests et lint,
  backend et frontend), puis passe la PR en « prête » seulement s'il est
  vert. Merge seulement sur CI verte (check `ci-ok`, seul check
  obligatoire) ; si elle échoue, remonte le check, le log et la cause
  probable, et laisse l'utilisateur trancher.
- La CI (`.github/workflows/ci.yml`) filtre par chemin : une PR de doc
  ne lance que `ci-ok`. Un nouveau job obligatoire s'ajoute aux `needs`
  de `ci-ok`, jamais comme check obligatoire séparé : un job sauté par
  le filtre resterait « en attente » et bloquerait la PR.
- Les jobs `docker` et `docker-arm64` construisent l'image et la vérifient
  par `scripts/check-docker.sh` ; aucun ne publie. Docker n'est pas installé
  sur le poste et ne doit pas l'être : seule la CI les joue, `check.sh` ne
  les remplace pas. Leur filtre vise ce qui compose l'image et le démarrage
  de l'application, pas chaque fichier de `src/` : une PR qui peut casser
  l'image par un autre chemin ajoute ce chemin au filtre (décidé le
  2027-01-01 sur #150).
- Ne passe pas une PR en « prête » dans la même seconde qu'un push :
  laisse GitHub enregistrer le commit avant de déclencher la CI.
- `main` exige une branche à jour (protection `strict: true`) : une PR
  en retard sur `main` est refusée par `gh pr merge`
  (`mergeStateStatus` vaut `BEHIND`). Rebase sur `origin/main`,
  repousse en `--force-with-lease`, attends `ci-ok` (mesuré le
  2026-12-20 sur #67).
- Rien ne réveille une session à la fin d'un run GitHub : après le
  passage en « prête », attends dans une boucle que
  `gh pr view <n> --json mergeStateStatus` rende `CLEAN`, puis merge
  dans le même tour. Juste après le passage en « prête », `CLEAN` peut
  encore refléter le run sauté du brouillon : attends aussi que
  `gh pr checks <n> --json name,state` donne `ci-ok` à `SUCCESS`, un
  job sauté y vaut `SKIPPED` (mesuré le 2026-12-22 sur #72). Supprime
  la branche distante seulement une fois
  la PR à l'état `MERGED` : supprimer la branche d'une PR ouverte la
  ferme (mesuré le 2026-12-20 sur #67).
- Deux lots au plus en parallèle : l'un en direct, l'autre par un
  sous-agent dans un worktree. Le sous-agent commite en local sur
  `<type>/<n°issue>-<slug>`, ne pousse pas et ne lance pas
  `scripts/check.sh` ; la session principale pousse, rebase et merge.
  Deux lots en parallèle ne partagent aucun fichier, sauf un fichier
  généré, qui se régénère par son script au rebase.
- Une pile de PR sur une même issue compte pour un lot : la PR
  suivante part de la branche de la précédente, dans un autre worktree,
  pendant que la session principale vérifie et merge la précédente
  (mesuré le 2026-12-20 sur #55).
- Un piège ou une convention découverte met à jour ce fichier dans la
  même PR.
- Un problème trouvé en cours de lot se règle dans la PR du lot s'il
  vient du lot, ou s'il tient en un commit dans des fichiers déjà
  touchés (clé orpheline, code devenu mort). Une petite suite d'une
  issue fermée passe par une branche rattachée à cette issue, sans
  nouvelle issue. On ouvre une issue seulement pour du travail à faire
  avant la v1, et on lui donne aussitôt sa place dans les `blocked_by`.
  Une idée hors v1 va dans la section « Idées » du PRD (accord de
  l'utilisateur requis), pas dans une issue.
- Pas de changelog avant la v1 : `CHANGELOG.md` (format Keep a Changelog)
  démarre à la première release.

## Code

- Toute erreur est loggée ou remontée ; chaque `catch` traite ou relance.
- Les fichiers générés se régénèrent par leur script.
- `src/Sonarr.Api.V5/openapi.json` est généré : une PR qui change
  l'API v5 (route, ressource, valeur d'énumération) commite le fichier
  régénéré par `scripts/check-openapi.sh`. Le job CI `openapi` et
  `scripts/check.sh backend` échouent si le fichier commité diffère ;
  quand le job échoue, il publie l'artefact `openapi`, la version
  générée sous Linux.
- Un type C# exposé par une ressource v5 (énumération, objet imbriqué)
  donne son nom à un schéma d'`openapi.json` : le renommer change
  l'API, même si le JSON échangé reste le même. `GameStatusType` et
  `AddGameOptions` (`Core/Tv`) sont dans ce cas (mesuré le
  2026-12-15).
- Renommer un champ de l'API v5 casse le frontend à des endroits que
  `yarn typecheck` laisse passer (mesuré le 2026-12-22 sur #16). À
  chercher par `git grep` : la prop facultative d'une ligne de tableau
  remplie par `{...item}` (`gameId?: number` dans `QueueRow`), le nom
  d'un filtre (`name: 'gameIds'`, qui devient un paramètre d'URL et que
  `toWantedSearchCommandBody.ts` relit), la clé de tri, la clé de
  requête (`['/game']`), le test `'gameId' in params`,
  `Diag/ConsoleApi.js`, l'objet `queryParams` d'un `useApiQuery`
  (`useContents.ts`, `useGameHistory.ts`) et l'objet rangé dans une
  constante sans type avant d'être passé à un `Partial<…>` (`updates`
  dans `InteractiveImportModalContent.tsx`).
- Retirer la clé d'un filtre (`FILTER_PREDICATES`, `FILTER_BUILDER`) laisse
  les filtres personnalisés déjà enregistrés avec cette clé. Aucune erreur :
  `clientSideFilterAndSort` refuse alors tous les éléments (bibliothèque,
  recherche interactive), tandis que l'API ignore le paramètre inconnu et
  rend tout (file d'attente, historique). Avant la v1, on l'accepte ; après,
  il faut une migration des filtres (relevé dans le code le 2026-12-31
  sur #8).
- Dans l'interface, une `Platform` a un champ `key` :
  `<X key={platform.id} {...platform} />` remplace la clé React
  (TS2783). Passe l'objet entier, `platform={platform}` (relevé le
  2026-12-31 sur #7).
- Le `PUT` d'une Plateforme laisse le dossier tel quel quand `path` manque
  et le retire quand il est vide. `usePlatforms.ts` renvoie la Plateforme
  entière depuis le cache : il omet `path` tant que l'utilisateur ne l'a
  pas changé, sinon une page ouverte depuis longtemps remettrait un ancien
  dossier (`sentOnlyIfChanged` dans `useProviderSettings.ts`).
  `PathInput` appelle `onChange` à chaque perte du focus, même sans saisie :
  compare la valeur avant de l'enregistrer (relevé le 2026-12-31 sur #7).
- Le nom d'une commande est un contrat : c'est le nom de la classe sans
  `Command`, et les noms des propriétés font le corps JSON. Renommer
  l'une ou l'autre touche `CommandNames.ts`, `Command.ts`, chaque
  `executeCommand`, les filtres `findCommand` et `useCommandExecuting`
  (`isSameCommand` compare clé par clé), `toWantedSearchCommandBody.ts`,
  les icônes de `Message.tsx` et `QueuedTaskRowNameCell.tsx`. Une clé
  oubliée dans un corps de commande est ignorée sans erreur (relevé le
  2026-12-24 sur #10).
  Un objet imbriqué dans une commande suit la même règle : les
  propriétés de `ManualImportFile` (`gameId`, `contentIds`,
  `contentFileId`) sont les clés écrites par
  `InteractiveImportModalContent.tsx` (relevé le 2026-12-24 sur #6).
- `RefreshContentService` donne son `ContentNumber` à un Contenu au
  premier enregistrement : 1 pour le jeu de base
  (`Content.BaseGameNumber`), puis 2, 3… par Portage pour les DLC. Le
  numéro ne change plus ensuite et n'entre dans aucun nom de fichier
  (décidé le 2026-12-30 sur #7). IGDB ne numérote
  pas les DLC, le fournisseur les rend donc avec le numéro 0 ; un DLC se
  retrouve par (`PlatformId`, `IgdbId`), jamais par ce 0 (décidé le
  2026-12-30 sur #3).
- Un Portage est surveillé si et seulement si son jeu de base l'est.
  `Content.Monitored` du jeu de base fait foi (le flux RSS et les recherches
  lisent ce champ et `Game.Monitored`) ; `GameService` recopie sa valeur dans
  `Port.Monitored` à chaque écriture d'un Jeu et sur
  `GameContentsMonitoredChangedEvent` et `ContentInfoRefreshedEvent`. Un code
  qui change `Content.Monitored` sans passer par `GameService` publie donc le
  premier événement. Changer le jeu de base seul ne touche pas les DLC ;
  changer le Portage (`UpdateGame`, `PUT /game/{id}/port`) s'applique à ses
  Contenus. Un Portage sans jeu de base garde son propre état, que le jeu de
  base reprend à son ajout. `UpdateGame` prend un `Port.Monitored` différent
  de la base pour un choix de l'utilisateur : avec un Jeu lu plus tôt, passe
  `updateContentsToMatchPort: false`, comme le rafraîchissement, sinon un
  changement fait entre-temps est annulé (décidé le 2027-01-01 sur #19).
- Un `.Returns<T1, T2, …>(…)` de Moq qui liste les types des paramètres
  compile encore quand la méthode simulée perd un paramètre, et échoue à
  l'exécution (« Invalid callback. Setup on method with 5 parameter(s) »).
  Après un changement de signature, cherche `Returns<` et `Callback<`
  dans les tests (mesuré le 2026-12-30 sur `IParsingService.Map`).
- Une clé de tri inconnue ne produit pas d'erreur : l'API répond 200 et
  trie par la clé par défaut (`/queue?sortKey=episodes.title` trie par
  `timeleft`). Une ancienne route répond 404 en `GET` mais 405 en
  `PUT`, comme toute route inconnue : compare le `sortKey` renvoyé, pas
  le seul code HTTP (mesuré le 2026-12-22 sur #16).
- `SettingsController` enregistre un réglage par le nom de la propriété
  de sa ressource, et `ConfigService.SaveConfigDictionary` ignore sans
  erreur un nom inconnu : renomme ensemble la propriété de la
  ressource, celle de `ConfigService`, sa clé en chaîne et ses
  appelants. `SettingsResourceConfigKeyFixture` le vérifie. Le
  `PropertyName` d'une `ValidationFailure` écrite dans `Core` suit le
  nom du champ de la ressource, sinon l'erreur ne s'affiche sous aucun
  champ (mesuré le 2026-12-22 sur #16).
- Les noms partagés avec ce qui n'est pas compilé ensemble (variables
  d'environnement et de script, en-tête `X-GameARR-Client`,
  `window.GameARR`, adresse du calendrier) n'ont aucun repli sur les
  anciens noms ; `ContractNameFixture` (`Host.Test`) échoue quand un seul
  côté est renommé. Une `StringDictionary` met ses clés en minuscules :
  un script reçoit `gamearr_eventtype`, que Windows lit sans égard à la
  casse, et un test qui filtre les noms les cherche en minuscules (mesuré
  le 2027-01-01 sur #135).
- Le nom d'un fichier `*.module.css` sort du frontend : Vite en tire le
  nom de la classe (`[name]_[local]_[hash]`), que `MainPagesTest.cs`
  (`Automation.Test`) cherche par `div[class*='GameIndex']`. Une classe
  peut aussi porter le nom d'une colonne enregistrée (`styles[name]` dans
  `GameIndexRow.tsx` et `GameIndexTableHeader.tsx`) : renomme-la avec la
  colonne, car ni le typecheck ni le lint ne signalent l'écart (relevé le
  2026-12-24 sur #19).
- `frontend/static/` est la source des fichiers servis sous `/Content/`
  (polices, images, `manifest.json`) : `vite.config.ts` les copie dans
  `_output/UI/Content`. `frontend/src/Content` contient les écrans de
  Contenus, sans rapport avec cette URL.
- Le nom d'une classe `*Resource` diffusée par SignalR est un contrat :
  `RestResource.ResourceName` en tire le nom du message, que
  `SignalRListener.tsx` compare à une chaîne. Renommer la classe sans
  cette chaîne coupe la mise à jour en direct sans aucune erreur
  (mesuré le 2026-12-22 sur `GameResource`).
- Une clé de `ContentHistory.Data` s'écrit en PascalCase dans
  `HistoryService` (`GameMatchType`) et se relit en camelCase
  (`gameMatchType` : constantes de `ContentHistory`, frontend), car la
  sérialisation change la casse. Renommer un seul côté ne produit aucune
  erreur : cherche les deux graphies (mesuré le 2026-12-22 sur #4).
- Le schéma de la base vit dans une seule migration,
  `Datastore/Migration/1000_initial_schema.cs` (ADR 0004).
  `.Unique()` sur une colonne FluentMigrator crée déjà, sous SQLite,
  la contrainte `UNIQUE` et l'index `IX_<Table>_<Colonne>` : un
  `Create.Index` du même nom en plus fait échouer la migration
  (« index … already exists », mesuré le 2026-12-15).
- Tests unitaires sans réseau, sur des fixtures de vraies réponses
  (IGDB, indexeurs).
- Les tests d'intégration (`src/NzbDrone.Integration.Test`) lancent
  l'application du dernier build et parlent à l'API v5. Après le build de
  `check.sh`, depuis `_tests/net10.0/<runtime>/publish` :
  `bash <dépôt>/scripts/test-lock.sh dotnet test
  ./Sonarr.Integration.Test.dll --filter "TestCategory=IntegrationTest"`.
  `FakeServices` répond à la place de Twitch, d'IGDB (`IGDB_TOKEN_URL`,
  `IGDB_GAMES_URL`) et d'un indexeur Torznab. Il est aussi le proxy de
  l'application : une requête vers un autre hôte n'atteint pas Internet et
  fait échouer le test avec son URL, sauf vers `images.igdb.com`, que
  l'application appelle d'elle-même et qui est refusé sans bruit (mesuré le
  2026-12-31 sur #28).
- `HttpClient` lève une exception sur un statut 4xx ou 5xx, sauf avec
  `SuppressHttpError` : un test du statut après `Execute` sans lui est
  du code mort. En HTTPS, le refus d'un proxy est aussi une exception
  (« The proxy tunnel request … failed with status code '400' ») : une
  réponse reçue vient donc toujours du service visé (mesuré le
  2026-12-31 sur #116).
- Une action v5 qui rend `TypedResults` ignore l'en-tête `Accept` :
  `system/status` répond 200 en JSON à `Accept: text/html`, jamais 406
  (mesuré le 2026-12-31 sur #28).
- Un secret peut fuir dans les logs par quatre chemins hérités :
  `HttpRequestBuilder` recopie le formulaire envoyé dans
  `ContentSummary`, que `HttpClient` écrit en Trace ; `Json.Deserialize`
  cite la réponse dans son exception ; `ConfigService.SetValue` écrit la
  valeur du réglage en Trace ; `LogSql` écrit les paramètres. Un nouveau
  réglage secret reçoit sa règle dans `CleanseLogMessage` (relevé le
  2026-12-30 sur #3).
- Un secret peut aussi sortir par une réponse 400 : `SonarrErrorPipeline`
  sérialise les `ValidationFailure`, dont `AttemptedValue`, la valeur
  refusée. Ne pose pas de `RuleFor` sur un champ secret ; écris l'erreur
  avec `new NzbDroneValidationFailure(propriété, message)`, sans valeur
  (relevé dans le code le 2026-12-30 sur #3).
- La console, donc `docker logs`, ne masque les secrets que dans un build de
  production : `RuntimeInfo.IsProduction`, faux dès que la version majeure
  vaut 10 ou plus, comme le `10.0.0.*` par défaut. L'image fixe donc
  `AssemblyVersion` (`VERSION` dans `docker/Dockerfile`) ; un autre paquet
  doit faire de même (relevé dans le code le 2027-01-01 sur #150).
- SIGTERM (`docker stop`) arrête l'hôte ASP.NET sans publier
  `ApplicationShutdownRequested` : une commande en cours est coupée, pas
  terminée. SQLite est en WAL et les déplacements de jeux se reprennent au
  démarrage ; un nouveau travail long doit supporter cette coupure (relevé
  dans le code le 2027-01-01 sur #150).
- Dans l'image, `docker/entrypoint.sh` est le seul code qui change un
  propriétaire, et seulement dans `/config`, sans entrer dans un dossier
  monté dedans. Le contexte de build est une liste d'autorisations
  (`.dockerignore`) : un nouveau fichier nécessaire au build s'y ajoute, et
  à la liste attendue de `check-docker.sh` (décidé le 2027-01-01 sur #150).
- Publier un seul `.csproj`, comme le fait `docker/Dockerfile`, demande
  `SolutionDir`, `--framework` et le `.editorconfig` de la racine : sans ce
  fichier, SYSLIB0006 devient une erreur. `Sonarr.Mono` se publie à part :
  il est chargé par son nom, aucun projet ne le référence (mesuré le
  2027-01-01 sur #150).
- `GameReleaseParser` est le seul lecteur de noms de releases. Un titre
  PC n'a souvent aucun label de Plateforme (`Supraland-PLAZA`) : elle
  vient alors de la catégorie Newznab donnée par l'indexeur
  (`ReleaseInfo.Categories`). Un nom relu après la récupération (dossier,
  historique, client de téléchargement) n'a plus cette catégorie : prends
  la Plateforme ou les Contenus de la release récupérée, sans la deviner
  (relevé le 2026-12-30 sur #4).
- Une release Mac ou Linux se reconnaît à son nom : l'indexeur mesuré range
  ces jeux en 4000, comme ceux pour Windows (`[macOS Multi]`,
  `[Linux MULTI PORTABLE]`, `Titre.Linux-GROUPE`). La catégorie 4030 sans
  label donne Mac ; aucune ne désigne Linux. Un nom qui cite Windows avec un
  autre système donne PC, un nom qui cite Mac et Linux sans Windows ne donne
  aucune Plateforme (mesuré le 2027-01-01 sur 525 titres, #148).
- Mac et Linux n'ont aucun format, comme PC (`AcceptsAnyFormat`). Un `.exe` y
  est accepté parmi d'autres fichiers, jamais seul. Le dossier d'une
  application Mac garde son suffixe `.app`, sans lequel macOS ne l'ouvre plus
  (décidé le 2027-01-01 sur #148).
- `EsDeFolder` vaut `null` pour Mac et Linux : aucun système d'ES-DE ne leur
  correspond, `macintosh` désigne les anciens Macintosh (lu le 2027-01-01 dans
  `es_systems.xml` pour Windows, Linux et macOS).
- `DiskElementService` est le seul endroit qui décide si un chemin est un
  jeu, et s'il s'agit d'un fichier ou d'un dossier (ADR 0007). Les
  extensions viennent des formats de `PlatformCatalog`, par
  `GameFileExtensions` : n'écris pas d'autre liste. Quand le jeu se
  réduit à un fichier, contrôle quand même les extensions refusées de tout
  le dossier téléchargé : un `.lnk` à côté de l'`.iso` passait sinon
  inaperçu (mesuré le 2026-12-31 sur #88).
- Un chemin de la bibliothèque peut être un dossier
  (`ContentFile.IsFolder`) : utilise `ElementExists` et `GetElementSize`
  (`DiskElementExtensions`), pas `FileExists` ni `GetFileSize` (relevé le
  2026-12-31 sur #88). Aucun code n'efface les dossiers vides de la
  bibliothèque : un jeu peut avoir besoin des siens (décidé le 2026-12-31
  sur #7).
- `ContentFile.RelativePath` est le nom d'un élément posé directement dans
  le dossier de sa Plateforme, sans séparateur (`ElementName`). Ce dossier
  est partagé entre tous les Jeux : aucune opération ne le vise, et aucune
  ne le parcourt pour décider quoi effacer. Un index unique (`PlatformId`,
  `RelativePath`) empêche deux lignes de désigner le même élément
  (décidé le 2026-12-31 sur #7).
- Un dossier de Plateforme peut être non réglé, absent ou débranché (vide
  alors que des éléments y sont liés) : `PlatformFolderState`. Avant de
  détacher, importer, remplacer, effacer ou retélécharger, demande
  `IPlatformPathService.FindUnusableReason` ou `EnsureUsable`, et
  n'interprète jamais un élément introuvable sans cette réponse. Aucun code
  ne crée le dossier d'une Plateforme (décidé le 2026-12-31 sur #7).
- `LibraryElementService` décide si un élément est libre :
  `EnsureFree` avant d'écrire sous un nom, `FindLinkRefusal` avant de lier
  un élément déjà rangé. Un même nom sous une autre extension ou une autre
  casse, un fichier face à un dossier, un élément inconnu : tout refuse,
  avant le transfert et avant le script d'import (décidé le 2026-12-31
  sur #7).
- ES-DE affiche un dossier comme un seul jeu s'il s'appelle `X.m3u` et
  contient `X.m3u`, ou s'il s'appelle `X.ps3`. `ElementLayoutService` est
  le seul endroit qui choisit ce suffixe ; il ne fait que lire. Dans le
  doute (ordre des disques incertain, plusieurs `.m3u`, `.m3u` qui ne liste
  pas les disques, image non comptée), le dossier garde un nom simple et
  rien n'y change. `DiskElementTransferService` crée ou renomme le `.m3u`
  dans le dossier temporaire, avant la mise en place, et le défait si la
  suite échoue. Un `.m3u` créé s'écrit à part puis prend sa place d'un seul
  renommage : une coupure n'en laisse pas un morceau dans le jeu (décidé
  le 2027-01-01 sur #7). Un fichier du jeu n'est jamais ouvert en
  écriture : il peut être un lien physique vers le téléchargement (décidé
  le 2026-12-31 sur #7).
- `PlatformDefinition.ReadsPlaylists` suit la liste des extensions
  d'ES-DE, `resources/systems/{windows,linux}/es_systems.xml` du dépôt
  `es-de/emulationstation-de`, branche `master` : `.m3u` pour `psx`,
  `ps2`, `gc`, `wii`, `saturn`, `dreamcast`, `mastersystem` et
  `megadrive` (lu le 2026-12-31). ES-DE ne liste pas `.cue` pour `ps2` :
  un jeu PS2 en `.cue` ne reçoit pas de `.m3u`.
- À CONFIRMER, aucun émulateur n'a été essayé : la lecture d'un `.m3u` en
  UTF-8 avec des accents, des chemins `CD1/disc.cue` avec `/` sous
  Windows, et des disques `.pbp`, `.gdi` ou PS2 listés dans un `.m3u`.
- Rien ne quitte la bibliothèque sans l'accord de
  `DiskElementService.CanRemove(ContentFile)` : la suppression d'un Jeu
  efface ses éléments un par un, jamais un dossier de Plateforme. Un élément égal à
  celui d'un autre `ContentFile`, dedans ou autour, est refusé avec sa
  raison (décidé le 2026-12-31 sur #7).
- Les abonnés `IHandleAsync` d'un même événement partent en même temps :
  l'un efface les lignes de la base pendant que l'autre les lit. Ce dont
  un abonné a besoin après une suppression voyage dans l'événement, comme
  `GameDeletedEvent.ContentFiles`, lu avant l'effacement en base (relevé
  dans le code le 2026-12-31 sur #7).
- `GameStatistics.ContentFileCount` compte les Contenus qui ont un
  fichier, pas les fichiers : un élément lié à deux Contenus compte pour
  deux (relevé dans le code le 2026-12-31 sur #7).
- L'import d'une bibliothèque (`LibraryImportService`, commande
  `LibraryImport`) lie des éléments là où ils sont et ne touche jamais au
  disque. Il ajoute un Jeu par `AddGameService.AddGameWithContents`, qui crée
  les Contenus avant de rendre la main. `AddGame` laisse ce travail à une
  commande en file : l'attendre depuis une autre commande peut bloquer (trois
  fils, et une commande exclusive arrête la file), et le scan qui la suit
  lierait lui-même des éléments. Le Jeu ajouté n'est surveillé qu'une fois son
  élément lié, sinon il serait téléchargé (décidé le 2027-01-01 sur #7).
- Délier un fichier de son Jeu (`UserUnlinkedElementService`,
  `POST /contentfile/unlink`) ne change que la base. L'élément entre dans la
  table `UserUnlinkedElements`, par (`PlatformId`, nom) : l'analyse du disque
  ne le relie jamais, car son nom désigne le même Jeu. Seul un lien choisi par
  l'utilisateur l'en retire (`ContentFileAddedEvent`), ou son absence d'un
  dossier utilisable et non vide. `ILibraryElementService.FindUnlinked` rend
  tous les éléments sans lien, ceux-là compris : un code qui lie sans demander
  à l'utilisateur vérifie aussi `IsUnlinked` (décidé le 2027-01-01 sur #7).
- `PlatformFolderState` vaut `Usable` pour un dossier vide quand aucun
  `ContentFile` ne désigne sa Plateforme : un disque débranché n'est alors pas
  reconnu. Avant d'oublier quelque chose d'après une absence, vérifie aussi que
  le dossier n'est pas vide (relevé dans le code le 2027-01-01 sur #7).
- `DeleteMediaFileReason.Unlinked` passe par `ContentFileDeletedEvent` sans
  que rien soit supprimé. Un nouvel abonné qui touche au disque ou qui
  annonce une suppression l'écarte, comme `NotificationService` (décidé le
  2027-01-01 sur #7).
- La table `Contents` n'a pas d'index unique sur (`GameId`, `PlatformId`,
  `ContentNumber`) : deux rafraîchissements du même Jeu en même temps créent
  ses Contenus en double, sans erreur (relevé dans le code le 2027-01-01
  sur #7).
- Une commande rend un résultat détaillé dans son propre corps
  (`LibraryImportElement.Result` et `Reason`), lu par `GET /command/{id}` et
  SignalR. La base ne garde que le corps envoyé : le résultat se perd avec la
  file, cinq minutes au moins après la fin. Laisse ces champs hors de
  l'égalité, sinon la même commande envoyée deux fois s'exécute deux fois
  (relevé dans le code le 2027-01-01 sur #7).
- À l'écran d'import, rien n'est coché sans l'utilisateur, même quand un Jeu
  est proposé. La file des recherches IGDB (`useProcessLookupQueue`) tourne
  pour toute la liste, une recherche à la fois : une carte d'une liste
  virtuelle (`react-window`) n'existe que près de la partie visible, un
  travail placé dedans s'arrête donc aux premières cartes (relevé dans le
  code le 2027-01-01 sur #7).
- `GetFolderSize` lit chaque fichier : 24 s à froid, 12 s à chaud pour
  30 729 fichiers sur le SSD du poste (mesuré le 2027-01-01). Une liste ne
  donne la taille d'un dossier que sur demande.
- `DiskElementTransferService` est le seul endroit qui déplace ou copie un
  jeu, et `RecycleBinProvider` le seul qui retire un jeu de la
  bibliothèque. Un jeu attend sous son propre nom dans un dossier
  temporaire à côté de sa destination :
  `.copying-` (copie, la source est intacte), `.importing-` (nouveau jeu
  déplacé), `.replaced-` (ancien jeu mis de côté, ou jeu en cours de
  renommage, sous le nom que porte sa ligne en base), `.deleting-`
  (suppression commencée, ou `.m3u` en cours d'écriture). Après une
  coupure, le scan du dossier remet en place un `.replaced-` encore
  lié en base, finit un `.deleting-`, et signale les autres sans y
  toucher : ils peuvent être la seule copie du jeu
  (`AbandonedElementService`, décidé le 2026-12-31 sur #88).
- `DownloadRemovalService` est le seul endroit qui demande à un client de
  téléchargement de supprimer un téléchargement avec ses données : il
  refuse un chemin qui est égal au dossier d'une Plateforme, dedans ou
  autour. `IsInLibrary` donne la même réponse avant tout effacement d'un
  dossier de téléchargement. La plupart des clients suppriment eux-mêmes les données,
  un contrôle dans `DownloadClientBase.DeleteItemData` ne suffirait pas
  (relevé le 2026-12-31 sur #88).
- GameARR n'a pas de dossier racine commun : seuls les dossiers des
  Plateformes délimitent la bibliothèque. Un réglage qui reçoit ou vide des
  fichiers (corbeille, dossier de rTorrent) passe par
  `PlatformFolderOverlapValidator`, et `DownloadClientPlatformFolderCheck`
  signale un client qui télécharge dans le dossier d'une Plateforme ou autour.
  `OutputRootFolders` est une autre notion : les dossiers où un client de
  téléchargement écrit (décidé le 2027-01-01 sur #7).
- `PlatformPathService` est le seul endroit qui calcule le chemin complet
  de l'élément d'un Contenu : n'écris pas
  `Path.Combine(platform.Path, file.RelativePath)`. Il lève une exception
  sur un nom vide, absolu, avec un séparateur ou qui remonte (`..`), au
  lieu de rendre le dossier de la Plateforme ; `TryGetPath` rend `false`
  dans ces cas et quand aucun dossier n'est réglé. `CoreTest` fournit la
  vraie classe à tous les tests (décidé le 2026-12-31 sur #7).
- `PlatformFolderService` compare un chemin aux dossiers des Plateformes
  avec `OsPath.Contains`, vrai aussi pour deux chemins égaux.
  `IsParentPath` est strict : seul, il laisse passer l'égalité (relevé le
  2026-12-31 sur #7). `DiskElementService.HoldsLibrary` refuse seulement un
  dossier égal ou autour, car il sert aussi au scan et à la suppression
  des éléments rangés dans le dossier d'une Plateforme.
- Windows refuse de supprimer un dossier qui porte l'attribut lecture
  seule (mesuré le 2026-12-31 sur #88) : `DiskProviderBase.DeleteFolder`
  le retire d'abord. Il supprime aussi un lien de dossier sans toucher aux
  fichiers visés.
- Un test qui fait échouer chaque étape tour à tour compte les étapes sur
  un passage réussi : un passage qui échoue s'arrête plus tôt, et la
  boucle s'arrêtait à la première. Retire une protection du code pour voir
  le test échouer (mesuré le 2026-12-31 sur `GameReplacementFixture`).
- `Mocker.Resolve<T>()` d'une classe concrète rend toujours la même
  instance : après un `SetConstant` qui change une de ses dépendances,
  construis-la avec `new` (mesuré le 2026-12-31 sur `DiskTransferService`).
  Dans un `SetUp`, appelle `GivenPlatformFolders()` (`CoreTest`) avant de
  résoudre un service qui dépend des dossiers des Plateformes : sinon il
  garde un `IPlatformFolderService` simulé, qui ne refuse rien.
- Un test qui déplace ou supprime des fichiers appelle `UseRealDisk()`
  (`CoreTest`) et travaille dans `TempFolder` : un `IDiskProvider` simulé
  ne montre pas ce qui reste sur le disque (décidé le 2026-12-31 sur #88).
  Pour la bibliothèque, pars de `LibraryTest` : une vraie base, un vrai
  dossier par Plateforme, deux Jeux, et des éléments inconnus que le test
  retrouve intacts à la fin.
- Une instance de validateur FluentValidation partagée par deux règles
  cumule leurs `.When` : avec deux conditions contraires, elle ne
  s'exécute jamais, sans erreur. Donne à chaque condition son propre
  validateur (mesuré le 2026-12-31 sur `PlatformController`).
- IGDB donne parfois à un Jeu le titre d'une autre œuvre dans
  `alternative_names`, vu sur deux copies non officielles : « Final
  Fantasy VII: Advent Children », un film, pour l'entrée 2406 (copie
  Famicom de Final Fantasy VII) ; « Chrono Trigger » pour la 281408.
  Compare donc `Game.AlternativeTitles` seulement quand aucun titre
  principal ne correspond, comme `ParsingService.FindGame` (mesuré le
  2026-12-31 sur #4).
- `resultat.Game?.Title.Should().Be(…)` ne vérifie rien quand `Game` est
  nul : le `?.` saute l'assertion et le test passe. Vérifie d'abord
  `Should().NotBeNull()` (mesuré le 2026-12-30 sur `FindGameFixture`).
- `ReleaseCriteria` nul et `ReleaseCriteria` vide disent deux choses. Nul :
  la release du fichier est inconnue (fichier trouvé par le scan du
  disque), GameARR ne le remplace jamais seul. Vide : la release est
  connue et son nom ne dit rien, elle se classe après toutes les autres.
  Ne remplace jamais l'un par l'autre avec un `?? new()` (décidé le
  2026-12-30 sur #8).
- NBuilder remplit les champs numériques d'un objet de test avec des
  valeurs de séquence (1 pour `CreateNew`) : un test qui dépend d'une
  valeur la fixe lui-même (mesuré le 2026-12-21).
- Retirer un champ d'une déstructuration ou d'un type union sur
  plusieurs lignes fait échouer `corepack yarn lint` (prettier veut
  une seule ligne) : `corepack yarn eslint --fix <fichiers>` (mesuré
  le 2026-12-21).

## Langue

Réponds à l'utilisateur en français. Docs projet (PRD, ADR, glossaire)
en français. Code, commentaires, commits et API en anglais.

## Secrets

Les clés IGDB (Client ID, Client Secret Twitch) vivent dans `.env`,
ignoré par git ; `.env.example` liste les variables sans valeurs. Une
clé manquante produit une erreur explicite au démarrage.

## Poste de travail

Windows avec Avast, qui intercepte le TLS : une erreur de certificat
(restore NuGet, yarn) vient d'abord de là. Écris les fichiers en UTF-8
sans BOM avec des fins de ligne LF ; PowerShell `>` et `Set-Content`
produisent un autre encodage.

- Le SDK .NET (version de `global.json`) est installé dans
  `~/.dotnet`, hors du `PATH` : `export PATH="$HOME/.dotnet:$PATH"`.
- `yarn` n'est pas installé : passe par `corepack yarn`. Un
  `yarn install` qui échoue sur « trouble with your network
  connection » passe avec `--network-timeout 600000`.
- Un worktree sous `.claude/worktrees/` n'a pas de `node_modules`, mais
  Node remonte jusqu'à celui du dépôt principal : si les deux
  `yarn.lock` sont identiques, mets
  `<dépôt principal>/node_modules/.bin` dans le `PATH` au lieu de
  réinstaller ; `corepack yarn lint` passe (mesuré le 2026-12-22).
  Pour `scripts/check.sh frontend`, qui installe, copie d'abord ce
  dossier avec `robocopy <source> <cible> /E /MT:8` : 28 s, contre
  7 min 30 pour l'installation (mesuré le 2026-12-22).
- `CleanseLogMessageFixture` peut échouer sur « cleansing the log
  message timed out » quand le poste est chargé : chaque expression a
  un délai de 1 s. Relance `Sonarr.Common.Test.dll` en entier, au
  calme (mesuré le 2026-12-22).
- Un build peut échouer sur MSB3491 « Access to the path is denied » en
  écrivant un `*.txt` sous `_temp/obj` (`PublishOutputs`,
  `FileListAbsolute`), sur des projets différents à chaque passage,
  alors que le code compile. Cause À CONFIRMER (antivirus probable) :
  relance le build, qui finit par passer (mesuré le 2026-12-24 sur
  #10).
- `jq` n'est pas installé : filtre le JSON de `gh` avec son option
  `--jq`.
- Builde toujours `src/Sonarr.sln`. Un `.csproj` seul produit environ
  540 fausses erreurs StyleCop SA1200.
- Le poste a 8 Go de RAM. Quand la mémoire manque, Claude Code tue
  les commandes lancées en arrière-plan : lance au premier plan
  `scripts/check.sh backend` puis `scripts/check.sh frontend`, sur
  le même commit, plutôt que `check.sh` entier en arrière-plan
  (mesuré le 2026-12-15 : passage complet tué pendant le lint, les
  deux moitiés passent).
- Ne lance jamais deux suites de tests en même temps sur le poste :
  les tests vérifient les logs (« 0 Warn(s) were expected ») et
  partagent des ressources. Mesuré le 2026-12-13 : 35 échecs en
  parallèle, 0 en série. Passe donc chaque `dotnet test` par
  `scripts/test-lock.sh dotnet test …`, dans la session principale
  comme dans un sous-agent : le script attend le verrou du poste et
  reprend celui d'un processus tué. `scripts/check.sh` le prend déjà
  pour ses tests : ne l'enveloppe pas dans `test-lock.sh`, il
  s'attendrait lui-même. Un build, le lint et le typecheck n'en ont
  pas besoin.
- `core.autocrlf=true` : les fichiers de l'arbre de travail sont en
  CRLF, sauf les `.sh`. Un remplacement par script qui cherche un
  texte en LF ne trouve rien : normalise avant de chercher, restaure
  à l'écriture (mesuré le 2026-12-20). `sed -i` sous Git Bash réécrit
  un fichier CRLF en LF : remets les fins de ligne après coup (mesuré
  le 2026-12-21 sur 11 fichiers de test).
- `scripts/check-openapi.sh` compare `openapi.json` à `HEAD` : après
  une régénération voulue, il échoue (« out of date ») tant que le
  fichier régénéré n'est pas commité. Après un passage vert,
  `git status` peut lister `openapi.json` modifié alors que
  `git diff` est vide (fins de ligne) : `git checkout --
  src/Sonarr.Api.V5/openapi.json` (mesuré le 2026-12-20).
- Le premier test d'un processus `dotnet test` ne capte pas les logs :
  un test qui attend une erreur loggée (`ExpectedErrors(1)`) échoue
  s'il tourne en premier, par exemple seul derrière un `--filter`.
  Élargis le filtre à une fixture qui le précède (mesuré le
  2026-12-14 sur `LocalizationServiceFixture`).
- `dotnet build` et `dotnet test` répondent en français : le bilan
  s'écrit « 0 Erreur(s) », « Réussi! - échec : 0 ». Un `grep` sur
  `error` ou `Build succeeded` ne trouve pas le bilan ; lis le code
  de sortie ou cherche `Erreur(s)` (mesuré le 2026-12-15).
- `scripts/docs.sh` ne démarre pas l'application : le CLI Swashbuckle
  construit l'hôte par `SwaggerHostFactory` (`src/NzbDrone.Console`),
  dans un dossier de données jetable passé par
  `GAMEARR_OPENAPI_DATA_FOLDER` et supprimé en fin de script. Sans
  cette classe, le CLI lançait l'app entière (migrations, navigateur)
  dans `C:\ProgramData\Sonarr` (mesuré le 2026-12-15).
- Pour lancer l'app depuis Git Bash avec `/data=` : préfixe
  `MSYS_NO_PATHCONV=1`, sinon Git Bash réécrit l'argument et l'app
  retombe sur `C:\ProgramData\GameARR` ; passe un chemin de
  `cygpath -w`, car l'app refuse `C:/…` au démarrage (mesuré le
  2026-12-15).
- `scripts/docs.sh` sans `--no-build` laisse un build Debug dans
  `_output` et `_tests`. Le build Release de `check.sh` ne régénère
  pas tous les `*.runtimeconfig.json` : `Sonarr.Test.Dummy.exe` échoue
  alors sur « You must install or update .NET », et
  `ProcessProviderFixture` affiche « Failed to start process within
  2 sec », sans rapport avec la charge du poste. Supprime `_output` et
  `_tests` avant `check.sh` (mesuré le 2026-12-22 sur #75).
- Une file d'attente de test s'obtient sans client de téléchargement :
  insère des lignes dans `PendingReleases` par SQL, app arrêtée :
  l'app les garde en mémoire et les lit au démarrage (mesuré le
  2026-12-22 sur #16).
- L'application fraîchement compilée peut se figer quelques secondes après
  son lancement, `/ping` compris, tous ses fils en attente `Suspended` :
  un programme extérieur l'a suspendue, ce n'est pas un blocage du code.
  Avec Avast actif, deux lancements sur deux se sont figés ; Avast
  désactivé, aucun. Demande à l'utilisateur une exception sur le dossier
  du worktree (mesuré le 2026-12-30 sur #3).
- Un build Release cherche l'interface dans `UI/`, à côté de
  l'exécutable, et non dans `_output/UI` : copie-la à cet endroit pour
  essayer l'application (mesuré le 2026-12-24 sur #19).
- `openapi.json` ne dépend pas de la configuration de build : sous
  Windows, le build Release de `check.sh` et le build Debug de
  `docs.sh` donnent le même fichier octet pour octet, comme deux
  générations successives. Le fichier généré sous Windows ne diffère
  de la dernière version générée sous Linux que par les changements
  d'API (mesuré le 2026-12-15).

## graphify

Le graphe de connaissances du code vit dans `graphify-out/`, généré
localement et hors de git.

- Pour une question sur le code, lance d'abord
  `graphify query "<question>"` si `graphify-out/graph.json` existe ;
  `graphify path "<A>" "<B>"` pour un lien entre deux notions,
  `graphify explain "<notion>"` pour une notion précise.
- Lis `graphify-out/GRAPH_REPORT.md` seulement pour une revue
  d'architecture large.
- Après une modification de code, lance `graphify update .` (AST seul,
  sans coût d'API) ; après un renommage qui supprime du code, ajoute
  `--force`.

## Agent skills

### Issue tracker

Issues suivies dans GitHub Issues (CLI `gh`), projet n°14.
See `docs/agents/issue-tracker.md`.

### Domain docs

Single-context : un `GLOSSARY.md` + `docs/adr/` à la racine.
See `docs/agents/domain.md`.
