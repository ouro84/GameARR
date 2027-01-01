"""Adds a game to a running GameARR, then imports a downloaded file of it.

Called by scripts/check-docker.sh, which starts the container. This program
answers in place of Twitch and IGDB with an answer recorded from IGDB, so that
no request leaves the machine. Prints the path of the imported file, as the
container sees it.
"""

import argparse
import json
import re
import sys
import threading
import time
import urllib.error
import urllib.parse
import urllib.request
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path

GAME_ID = 5106  # Fatal Frame, on PS2
RECORDED_ANSWER = Path(__file__).parents[2] / "src/NzbDrone.Core.Test/Files/Igdb/game-5106.json"


class FakeIgdb(BaseHTTPRequestHandler):
    client_id = None
    client_secret = None

    def do_POST(self):
        body = self.rfile.read(int(self.headers.get("Content-Length", 0))).decode()

        if self.path == "/token":
            form = urllib.parse.parse_qs(body)
            known = form.get("client_id") == [self.client_id] and form.get("client_secret") == [self.client_secret]
            if known:
                self.answer(200, {"access_token": "accesstoken1", "expires_in": 5184000, "token_type": "bearer"})
            else:
                self.answer(403, {"status": 403, "message": "invalid client secret"})
        elif self.path == "/games":
            self.answer(200, self.find_games(body))
        else:
            self.answer(404, {})

    # The application uses this server as its proxy: nothing goes further
    def do_CONNECT(self):
        self.send_error(502)

    do_GET = do_CONNECT

    @staticmethod
    def find_games(query):
        games = json.loads(RECORDED_ANSWER.read_text(encoding="utf-8"))
        ids = re.search(r"(?:where|&) id = \(([\d,]+)\)", query)
        return games if ids and str(GAME_ID) in ids[1].split(",") else []

    def answer(self, status, content):
        data = json.dumps(content).encode()
        self.send_response(status)
        self.send_header("Content-Type", "application/json")
        self.send_header("Content-Length", str(len(data)))
        self.end_headers()
        self.wfile.write(data)

    def log_message(self, format, *args):
        pass


class Api:
    def __init__(self, url, key):
        self.url = url
        self.key = key

    def call(self, method, path, body=None):
        request = urllib.request.Request(
            f"{self.url}/api/v5/{path}",
            method=method,
            data=None if body is None else json.dumps(body).encode(),
            headers={"X-Api-Key": self.key, "Content-Type": "application/json"},
        )
        try:
            with urllib.request.urlopen(request, timeout=60) as response:
                return json.load(response)
        except urllib.error.HTTPError as error:
            sys.exit(f"{method} {path} answered {error.code}: {error.read().decode()}")

    def wait_for_commands(self):
        deadline = time.monotonic() + 60
        while any(c["status"] in ("queued", "started") for c in self.call("GET", "command")):
            if time.monotonic() > deadline:
                sys.exit("The commands are still running after 60 seconds")
            time.sleep(0.5)


def import_game(api, library, download):
    platform = next(p for p in api.call("GET", "platform") if p["key"] == "ps2")
    api.call("PUT", f"platform/{platform['id']}", {**platform, "path": library})

    game = api.call("GET", f"game/lookup?term=igdb:{GAME_ID}")[0]
    game["monitored"] = True
    game["addOptions"] = {"monitor": "skip"}
    for port in game["ports"]:
        port["monitored"] = port["platformId"] == platform["id"]
    game = api.call("POST", "game", game)
    api.wait_for_commands()  # They create the contents of the game

    contents = api.call("GET", f"content?gameId={game['id']}")
    content = next(c for c in contents if c["platformId"] == platform["id"])
    file = {"path": download, "gameId": game["id"], "contentIds": [content["id"]], "languages": []}
    api.call("POST", "command", {"name": "ManualImport", "importMode": "copy", "files": [file]})
    api.wait_for_commands()

    files = api.call("GET", f"contentfile?gameId={game['id']}")
    if len(files) != 1:
        sys.exit(f"Expected one imported file, got {files}")
    return files[0]["path"]


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--url", required=True)
    parser.add_argument("--api-key", required=True)
    parser.add_argument("--igdb-port", required=True, type=int)
    parser.add_argument("--client-id", required=True, help="the IGDB keys that the application must send")
    parser.add_argument("--client-secret", required=True)
    parser.add_argument("--library", required=True, help="folder of the PS2, as the application sees it")
    parser.add_argument("--download", required=True, help="downloaded file, as the application sees it")
    args = parser.parse_args()

    FakeIgdb.client_id = args.client_id
    FakeIgdb.client_secret = args.client_secret
    server = ThreadingHTTPServer(("", args.igdb_port), FakeIgdb)
    threading.Thread(target=server.serve_forever, daemon=True).start()

    print(import_game(Api(args.url, args.api_key), args.library, args.download))


if __name__ == "__main__":
    main()
