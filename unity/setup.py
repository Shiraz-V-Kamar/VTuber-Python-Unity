"""
Run once before opening this folder in Unity: gets the tracking plugin, the two tracking models and the lip sync tool.

    python unity/setup.py

Standard library only. About 380 MB.
"""

import hashlib
import urllib.request
import zipfile
from pathlib import Path

HERE = Path(__file__).resolve().parent
MODELS = "https://storage.googleapis.com/mediapipe-models"
FILES = {
    # MediaPipeUnityPlugin by homuler, MIT license
    "Packages/com.github.homuler.mediapipe-0.16.3.tgz": (
        "https://github.com/homuler/MediaPipeUnityPlugin/releases/download/v0.16.3/com.github.homuler.mediapipe-0.16.3.tgz",
        "cc3e77a219e0b99618ae3be64c31a566197deedc69c1e136acf52d65d7cf2e79"),
    "Assets/StreamingAssets/face_landmarker.task": (f"{MODELS}/face_landmarker/face_landmarker/float16/1/face_landmarker.task", "64184e229b263107bc2b804c6625db1341ff2bb731874b0bcc2fe6544e0bc9ff"),
    "Assets/StreamingAssets/hand_landmarker.task": (f"{MODELS}/hand_landmarker/hand_landmarker/float16/1/hand_landmarker.task", "fbc2a30080c3c557093b5ddfc334698132eb341044ccee322ccf8bcf3607cde1"),
    # Rhubarb Lip Sync by Daniel Wolf, MIT license
    "Packages/rhubarb-1.14.0.zip": ("https://github.com/DanielSWolf/rhubarb-lip-sync/releases/download/v1.14.0/Rhubarb-Lip-Sync-1.14.0-Windows.zip", "62fa416a8d5e382a3828ee4bef358ce520d0b4cabdeaea75a7ac266d098d1fe3"),
}

for name, (url, want) in FILES.items():
    target = HERE / name
    if not target.exists():
        print("Downloading", name, "...", flush=True)
        target.parent.mkdir(parents=True, exist_ok=True)
        part = target.with_suffix(".part")  # a broken download never looks finished
        urllib.request.urlretrieve(url, part)
        part.replace(target)
    with target.open("rb") as f:
        got = hashlib.file_digest(f, "sha256").hexdigest()
    if got != want:
        raise SystemExit(f"{name} is damaged or changed (sha256 {got}). Delete it and run this again.")
    print("ok", name)

# Only the program, its speech data and its license go into the app
with zipfile.ZipFile(HERE / "Packages/rhubarb-1.14.0.zip") as z:
    for item in z.infolist():
        inner = item.filename.partition("/")[2]
        if not item.is_dir() and (inner in ("rhubarb.exe", "LICENSE.md") or inner.startswith("res/")):
            out = HERE / "Assets/StreamingAssets/rhubarb" / inner
            out.parent.mkdir(parents=True, exist_ok=True)
            out.write_bytes(z.read(item))
print("ok lip sync")
print("Ready. Open the 'unity' folder in Unity 6000.3, then open Assets/Studio/Studio.unity and press Play.")
