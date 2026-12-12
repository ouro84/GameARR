# IGDB avec les clés de l'utilisateur, sans proxy hébergé

Les métadonnées viennent d'IGDB, interrogé directement avec le Client ID et le Client Secret Twitch de l'utilisateur. Sonarr et Radarr passent par un proxy hébergé par le projet (Servarr). Nous n'en faisons pas en v1 : un proxy partagé limite tout le monde à 4 req/s et oblige à héberger et maintenir un serveur. Aucune source sans compte n'égale IGDB, en particulier pour les jaquettes. L'accès passe par une couche « fournisseur de métadonnées », pour pouvoir brancher plus tard un proxy maison ou Hasheous.

## Considered Options

- **Proxy IGDB maison** (modèle Servarr) : aucune clé côté utilisateur, mais il faut un serveur, un cache, et respecter la limite de 4 req/s partagée.
- **Hasheous** : proxy IGDB public, sans clé, mais on dépend d'un tiers orienté ROMs.
- **Wikidata / LaunchBox `Metadata.zip`** : aucun compte, mais quasiment pas de jaquettes, et la licence LaunchBox est floue.
