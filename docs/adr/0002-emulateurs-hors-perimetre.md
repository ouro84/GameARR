# Les émulateurs sont hors périmètre

GameARR récupère et range les Contenus, mais n'installe, ne configure ni ne lance aucun émulateur. Les frontends existants (ES-DE, RetroArch, EmuDeck…) le font déjà bien. GameARR se contente donc de ranger les fichiers par Plateforme, selon une arborescence et un nommage que ces outils lisent directement : `<racine>/<plateforme ES-DE>/<Jeu> (<année>) [<Variante>].<ext>`, avec un dossier par Portage pour le PC. Les tokens de nommage restent configurables, comme dans Sonarr.
