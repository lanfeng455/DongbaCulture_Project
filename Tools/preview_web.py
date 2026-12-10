"""Serve only the built web player on localhost. No Unity or third-party modules required."""
import argparse
import functools
import http.server
from pathlib import Path
import webbrowser
from urllib.request import urlopen


class Player(http.server.SimpleHTTPRequestHandler):
    def end_headers(self):
        # The fixed origin keeps browser saves across builds. Always check the current index.
        self.send_header("Cache-Control", "no-cache")
        super().end_headers()

    def guess_type(self, path):
        if path.endswith(".wasm"):
            return "application/wasm"
        return super().guess_type(path)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--port", type=int, default=8765)
    parser.add_argument("--no-open", action="store_true")
    args = parser.parse_args()
    root = Path(__file__).resolve().parents[1] / "Builds" / "Web"
    if not (root / "index.html").is_file():
        raise SystemExit("Build the Web player first.")
    url = f"http://127.0.0.1:{args.port}/"
    if not args.no_open:
        try:
            with urlopen(url, timeout=1) as existing:
                if b"Forest of Glyphs</title>" in existing.read(2048):
                    webbrowser.open(url)
                    raise SystemExit(0)
        except OSError:
            pass
    handler = functools.partial(Player, directory=str(root))
    with http.server.ThreadingHTTPServer(("127.0.0.1", args.port), handler) as server:
        url = f"http://127.0.0.1:{server.server_port}/"
        print(url, flush=True)
        if not args.no_open:
            webbrowser.open(url)
        try:
            server.serve_forever()
        except KeyboardInterrupt:
            pass
