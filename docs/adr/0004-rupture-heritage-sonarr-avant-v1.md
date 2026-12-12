# Rupture avec l'héritage Sonarr avant la v1 : schéma neuf, API v5 seule, deux langues

Tant que GameARR n'a pas d'utilisateurs, on ne garde aucune compatibilité avec Sonarr. Les 233 migrations Sonarr sont remplacées par une migration initiale unique au schéma GameARR. L'API v3, conservée par Sonarr pour les outils tiers, est supprimée : seule la v5 reste. Les traductions se limitent à l'anglais et au français ; les 27 autres langues sont retirées et reviendront après la v1. Renommer tout cela pièce par pièce aurait coûté des milliers de lignes, pour une compatibilité que personne n'utilise.

## Consequences

- Les bases Sonarr existantes ne sont pas migrables vers GameARR, ce qui est voulu.
- Prowlarr synchronise ses applications via l'API v3 de Sonarr. Comment brancher Prowlarr à GameARR reste à établir (lot B10 de `docs/inventaire-renommage.md`).
- Après la v1, tout changement de schéma repasse par des migrations classiques.
