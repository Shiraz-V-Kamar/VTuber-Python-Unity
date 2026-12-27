"""
Webcam face tracking -> VMC protocol (OSC over UDP).

Works with any VMC receiver: Warudo, VSeeFace, VNyan, VMagicMirror,
or Unity via EVMC4U. No Unity project needed.

    python vtuber.py                 # send to 127.0.0.1:39539
    python vtuber.py --port 39540 --debug
"""

import time
import urllib.request
from argparse import ArgumentParser
from pathlib import Path

import cv2
import mediapipe as mp
import numpy as np
from mediapipe.tasks.python import BaseOptions, vision
from pythonosc.udp_client import SimpleUDPClient

MODEL = Path(__file__).with_name("face_landmarker.task")
MODEL_URL = ("https://storage.googleapis.com/mediapipe-models/face_landmarker/"
             "face_landmarker/float16/1/face_landmarker.task")

# MediaPipe ARKit name -> plain VRM preset (for models without perfect sync)
VRM_PRESETS = {"eyeBlinkLeft": "Blink_L", "eyeBlinkRight": "Blink_R", "jawOpen": "A"}


def mat_to_quat(m):
    """3x3 rotation matrix -> (x, y, z, w)."""
    w = np.sqrt(max(0.0, 1 + m[0, 0] + m[1, 1] + m[2, 2])) / 2
    x = np.copysign(np.sqrt(max(0.0, 1 + m[0, 0] - m[1, 1] - m[2, 2])) / 2, m[2, 1] - m[1, 2])
    y = np.copysign(np.sqrt(max(0.0, 1 - m[0, 0] + m[1, 1] - m[2, 2])) / 2, m[0, 2] - m[2, 0])
    z = np.copysign(np.sqrt(max(0.0, 1 - m[0, 0] - m[1, 1] + m[2, 2])) / 2, m[1, 0] - m[0, 1])
    return x, y, z, w


def head_quat(transform, mirror):
    """MediaPipe face transform (right-handed, x = subject's left) -> Unity local quat."""
    r = transform[:3, :3] / np.linalg.norm(transform[:3, :3], axis=0)  # drop scale
    if not mirror:
        s = np.diag([-1.0, 1.0, 1.0])  # flip x: face frame -> avatar frame
        r = s @ r @ s
    # ponytail: mirror=True needs no change, the two x-flips cancel out.
    # If a model turns the wrong way on one axis, negate that quat component here.
    return mat_to_quat(r)


def blend_name(name, mirror):
    if mirror:  # swap sides so the avatar acts like a mirror
        name = name.replace("Left", "\0").replace("Right", "Left").replace("\0", "Right")
    return name


def main(args):
    if not MODEL.exists():
        print("Downloading face model ->", MODEL)
        urllib.request.urlretrieve(MODEL_URL, MODEL)

    landmarker = vision.FaceLandmarker.create_from_options(vision.FaceLandmarkerOptions(
        base_options=BaseOptions(model_asset_path=str(MODEL)),
        running_mode=vision.RunningMode.VIDEO,
        num_faces=1,
        output_face_blendshapes=True,
        output_facial_transformation_matrixes=True,
    ))
    osc = SimpleUDPClient(args.host, args.port)
    cap = cv2.VideoCapture(args.cam)
    if not cap.isOpened():
        raise SystemExit(f"Camera {args.cam} does not open. Close other apps that use it, or try --cam 1.")
    mirror = not args.no_mirror
    print(f"Sending VMC to {args.host}:{args.port}. Press q in the preview to quit.")

    missed = 0
    while missed < 100:  # about 5 seconds without a picture: the camera is gone
        ok, frame = cap.read()
        missed = 0 if ok else missed + 1
        if not ok:
            time.sleep(0.05)
            continue
        rgb = cv2.cvtColor(frame, cv2.COLOR_BGR2RGB)
        res = landmarker.detect_for_video(
            mp.Image(image_format=mp.ImageFormat.SRGB, data=rgb), int(time.monotonic() * 1000))

        if res.face_blendshapes:
            osc.send_message("/VMC/Ext/Bone/Pos",
                             ["Head", 0.0, 0.0, 0.0, *map(float, head_quat(res.facial_transformation_matrixes[0], mirror))])
            for c in res.face_blendshapes[0]:
                if c.category_name == "_neutral":
                    continue
                name = blend_name(c.category_name, mirror)
                # Perfect-sync models use ARKit names, capitalised (EyeBlinkLeft)
                osc.send_message("/VMC/Ext/Blend/Val", [name[0].upper() + name[1:], c.score])
                if name in VRM_PRESETS:
                    osc.send_message("/VMC/Ext/Blend/Val", [VRM_PRESETS[name], c.score])
            osc.send_message("/VMC/Ext/Blend/Apply", [])
            osc.send_message("/VMC/Ext/OK", [1])
            if args.debug:
                top = sorted(res.face_blendshapes[0], key=lambda c: -c.score)[:4]
                print(" ".join(f"{c.category_name}={c.score:.2f}" for c in top))

        if not args.no_preview:
            cv2.imshow("vtuber (q to quit)", cv2.flip(frame, 1))
            if cv2.waitKey(1) & 0xFF == ord("q"):
                break

    if missed:
        print("The camera stopped sending pictures.")
    cap.release()
    cv2.destroyAllWindows()


if __name__ == "__main__":
    p = ArgumentParser(description="Webcam face tracking -> VMC protocol")
    p.add_argument("--host", default="127.0.0.1", help="VMC receiver IP")
    p.add_argument("--port", type=int, default=39539, help="VMC receiver port (39539 = common default)")
    p.add_argument("--cam", type=int, default=0, help="camera index")
    p.add_argument("--no-mirror", action="store_true", help="avatar copies you instead of mirroring")
    p.add_argument("--no-preview", action="store_true", help="hide the camera window")
    p.add_argument("--debug", action="store_true", help="print top blendshapes each frame")
    main(p.parse_args())
