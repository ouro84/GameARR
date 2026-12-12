# GameARR

Fork de Sonarr qui gère une bibliothèque de jeux vidéo au lieu de séries.
Mêmes mécaniques et même DA ; les séries deviennent des Jeux, les saisons
des Portages, les épisodes des Contenus.

## Vocabulaire

Lis `GLOSSARY.md` avant de nommer quoi que ce soit (classe, issue, test,
libellé d'UI) et emploie ses termes.

## Code hérité de Sonarr

Le code parle encore `Series`/`Season`/`Episode`. Quand tu modifies un
module, renomme ses identifiants selon la table de
`docs/adr/0001-fork-de-sonarr.md`. Le compteur CI des anciens termes doit
atteindre zéro avant la sortie de la v1. Le remote `upstream` pointe vers
Sonarr : sers-t'en pour piocher un correctif, jamais pour fusionner une
branche.

## Décisions

Les ADR de `docs/adr/` fixent le périmètre (émulateurs, métadonnées,
fork). Avant de proposer un changement d'architecture, lis ceux qui le
concernent et signale tout conflit. Le PRD courant est dans `docs/prd/`.

## Langue

Docs projet (PRD, ADR, glossaire) en français. Code, commentaires,
commits et API en anglais.

## Secrets

Les clés IGDB (Client ID, Client Secret Twitch) vivent dans `.env`,
ignoré par git. Lis-les depuis l'environnement.

## Agent skills

### Issue tracker

Issues suivies dans GitHub Issues (CLI `gh`), projet n°14.
See `docs/agents/issue-tracker.md`.

### Domain docs

Single-context : un `GLOSSARY.md` + `docs/adr/` à la racine.
See `docs/agents/domain.md`.
