"""
Avatar recorder: webcam -> 3D avatar -> video file, all in the browser.

    python studio/studio.py          # opens http://localhost:8765

Standard library only. First run downloads the face and hand models. The 3D style also downloads a sample avatar.
Use your own 3D avatar: replace studio/avatar.vrm, or drop a .vrm on the page.
"""

import os
import subprocess
import urllib.request
import webbrowser
from argparse import ArgumentParser
from functools import partial
from http.server import SimpleHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path

HERE = Path(__file__).resolve().parent
MODEL = ("https://storage.googleapis.com/mediapipe-models/face_landmarker/"
         "face_landmarker/float16/1/face_landmarker.task")
HANDS = ("https://storage.googleapis.com/mediapipe-models/hand_landmarker/"
         "hand_landmarker/float16/1/hand_landmarker.task")
AVATAR = ("https://raw.githubusercontent.com/hinzka/52blendshapes-for-VRoid-face/"
          "48ba1f9fc7039b5f7df4ce3ce9e9c38f8ec5b93b/VRoid_V110_Female_v1.1.3.vrm")


class Handler(SimpleHTTPRequestHandler):
    # Windows can map .js to text/plain in the registry; browsers then refuse modules.
    extensions_map = {**SimpleHTTPRequestHandler.extensions_map, ".js": "text/javascript"}

    def do_GET(self):
        if self.path == "/avatar.vrm":  # only the 3D style needs this 23 MB file
            fetch("avatar.vrm", AVATAR)
        super().do_GET()

    def end_headers(self):
        self.send_header("Cache-Control", "no-cache")  # swapping avatar.vrm shows at once
        super().end_headers()

    def log_message(self, *args):
        pass


def fetch(name, url):
    target = HERE / name
    if target.exists():
        return
    print("Downloading", name, "...")
    part = target.with_suffix(".part")  # a broken download never looks finished
    urllib.request.urlretrieve(url, part)
    part.replace(target)


def app_command(url):
    """Edge/Chrome in its own window, forced onto the fast graphics chip.

    Laptops default to the weak built-in chip: 20 fps there, 30 fps on the fast one.
    The own profile folder is needed because a running browser ignores new flags.
    """
    roots = [os.environ.get(k, "") for k in ("ProgramFiles", "ProgramFiles(x86)", "LOCALAPPDATA")]
    for exe in ("Google/Chrome/Application/chrome.exe", "Microsoft/Edge/Application/msedge.exe"):
        for root in filter(None, roots):
            if (path := Path(root, exe)).exists():
                return [str(path), f"--app={url}", f"--user-data-dir={HERE / '.browser'}",
                        "--force_high_performance_gpu", "--no-first-run", "--window-size=1400,860"]
    return None


if __name__ == "__main__":
    p = ArgumentParser(description="Webcam avatar recorder")
    p.add_argument("--port", type=int, default=8765)
    p.add_argument("--no-open", action="store_true", help="do not open the browser")
    args = p.parse_args()

    fetch("face_landmarker.task", MODEL)
    fetch("hand_landmarker.task", HANDS)
    server = ThreadingHTTPServer(("127.0.0.1", args.port), partial(Handler, directory=str(HERE)))
    url = f"http://localhost:{args.port}"
    print(f"Avatar recorder: {url}  (Ctrl+C to stop)", flush=True)
    if not args.no_open:
        command = app_command(url)
        subprocess.Popen(command) if command else webbrowser.open(url)
    try:
        server.serve_forever()
    except KeyboardInterrupt:
        pass
