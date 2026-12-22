# SQLite est le seul moteur de base de données en v1

GameARR ne garde que SQLite ; le support de PostgreSQL hérité de Sonarr est supprimé. Depuis la migration initiale unique (ADR 0004), le schéma n'avait jamais tourné sous PostgreSQL : ni le poste de développement ni la CI ne le testaient. Un support que personne ne vérifie trompe l'utilisateur qui s'y fie. Le PRD v1 décrit un outil auto-hébergé pour un seul utilisateur, et SQLite y suffit. Le retirer avant la v1 ne casse aucune installation.

## Considered Options

- **Garder les deux moteurs et tester PostgreSQL en CI** : support réel, mais chaque changement de schéma ou de requête s'écrit et se vérifie deux fois, alors que les lots B3 à B10 réécrivent encore le modèle.
- **Garder le code PostgreSQL sans le tester** : aucun travail immédiat, mais chaque lot de renommage doit maintenir des branches SQL dont rien ne prouve qu'elles marchent.

## Consequences

- Le type `DatabaseType` disparaît, et avec lui toute branche par moteur : une requête s'écrit directement en SQL SQLite.
- Les réglages PostgreSQL (`Postgres*` dans `config.xml`, variables `Sonarr__Postgres__*`) ne sont plus reconnus. Une instance qui les utilisait démarre sans avertissement sur une base SQLite vide, et ses clés sont effacées de `config.xml` (mesuré le 2026-12-22). Ses données restent dans PostgreSQL, sans outil pour les reprendre.
- L'API v5 n'expose plus `databaseType` dans l'état du système.
- Rajouter un moteur reste possible après la v1, sous réserve d'un besoin réel d'utilisateur. Il faudrait :
  - un pilote ADO.NET, le paquet FluentMigrator du moteur et le choix du processeur dans `MigrationController` ;
  - un dialecte porté par `IDatabase`, `SqlBuilder` et `WhereBuilder` ;
  - une variante des requêtes propres à SQLite : JSON (`json_extract`, `json_each`), dates (`strftime`), agrégats (`GROUP_CONCAT`), identifiant inséré (`last_insert_rowid`), et des trois index JSON de la migration initiale ;
  - des options de connexion, avec le masquage du mot de passe dans les logs ;
  - une écriture des logs et une sauvegarde propres au moteur ;
  - un job de CI qui lance les tests de base et d'intégration sur ce moteur dès le premier jour.
- Décision de l'utilisateur du 2026-12-15 ; motifs et mesures dans l'issue #57.
