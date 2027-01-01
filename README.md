# GameARR

GameARR manages a video game library the way Sonarr manages TV series. It
watches the games you want on the platforms you choose, finds their releases
through your indexers (Prowlarr), sends them to your download clients, then
imports, renames and files them in a layout that ES-DE and RetroArch can read.
Metadata comes from IGDB.

> **Status: pre-v1, under active development. Not usable yet.**

## Scope of v1

- PC, Mac, Linux and emulated platforms. Other platforms (PS5, Xbox Series) appear in the
  catalogue but cannot be downloaded in v1.
- Torrent and Usenet download clients, indexers through Prowlarr.
- English and French user interface.

The full scope lives in [`docs/prd/0001-v1.md`](docs/prd/0001-v1.md) and the
decisions in [`docs/adr/`](docs/adr/). Project documentation is written in
French.

## Origin

GameARR is a fork of [Sonarr](https://github.com/Sonarr/Sonarr) v5. It reuses
Sonarr's mechanics and UI conventions: series become Games, seasons become
Ports (a Game on a Platform) and episodes become Contents. GameARR is an
independent project, not affiliated with or endorsed by the Sonarr team.
Please do not report GameARR issues to Sonarr.

## Contributing

See [`CONTRIBUTING.md`](CONTRIBUTING.md).

## License

[GNU GPL v3](LICENSE.md). GameARR includes code from Sonarr, copyright
2010-2025 the Sonarr contributors, under the same license.
