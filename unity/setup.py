"""
Run once before opening this folder in Unity: gets the tracking plugin and the two tracking models.

    python unity/setup.py

Standard library only. About 290 MB.
"""

import hashlib
import urllib.request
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
print("Ready. Open the 'unity' folder in Unity 6000.3, then open Assets/Studio/Studio.unity and press Play.")
