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

## Installation with Docker

Docker is the reference way to run GameARR, on `amd64` and `arm64`. No image is
published yet: Docker Compose builds it from the sources, with BuildKit.

1. Create your IGDB keys, which are free: register an application in the
   [Twitch developer console](https://dev.twitch.tv/console/apps), and note its
   Client ID and its Client Secret.
2. Copy [`docker/compose.example.yml`](docker/compose.example.yml) to an empty
   folder as `compose.yml`. Set `PUID`, `PGID`, `TZ` and your folders in it.
3. Write your keys in a file named `.env`, in the same folder:

   ```sh
   IGDB_CLIENT_ID=your-client-id
   IGDB_CLIENT_SECRET=your-client-secret
   ```

4. Run `docker compose up -d`, then open `http://<your server>:6464`.

The first start creates the account `gamearr` and writes its password in the
log. Read it, then change it in Settings > General:

```sh
docker logs gamearr 2>&1 | grep "with the password"
```

To choose the account yourself, set `GAMEARR__AUTH__INITIALUSERNAME` and
`GAMEARR__AUTH__INITIALPASSWORD` before the first start.

| Setting | Default | Role |
|---|---|---|
| `/config` | | Settings, database, logs and backups. Back up this folder. |
| `PUID`, `PGID` | `1000` | User and group that GameARR runs as. It takes ownership of `/config`, never of your games. |
| `UMASK` | `002` | Permissions removed from the files GameARR creates. |
| `TZ` | UTC | Time zone, such as `Europe/Paris`. |
| `IGDB_CLIENT_ID`, `IGDB_CLIENT_SECRET` | | Without them GameARR starts, but cannot find games. They can also be entered in Settings > Metadata Source. |

- Mount downloads and library as **one** volume, as the example does. Across two
  volumes, GameARR copies each game instead of making a hard link.
- GameARR does not update itself: build or pull a new image, and create the
  container again. `/config` keeps everything.
- With `docker run --user`, `PUID` and `PGID` are ignored, and that user must
  already be able to write to `/config`.
- If your server is too small to build the image, build it on another machine
  with `docker build --platform linux/arm64 -f docker/Dockerfile -t gamearr .`
  (or `linux/amd64`), then move it with `docker save` and `docker load`.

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
