// Camera picture -> face scores, head pose and hands. Runs beside the drawing, so a slow frame never stalls the video.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Mediapipe.Tasks.Core;
using Mediapipe.Tasks.Vision.Core;
using Mediapipe.Tasks.Vision.FaceLandmarker;
using Mediapipe.Tasks.Vision.HandLandmarker;
using Unity.Collections;
using UnityEngine;
using MpImage = Mediapipe.Image;

public class Reading
{
    public Scores scores;
    public double x, y, z, side; // head angles (radians) and sideways shift (metres)
    public List<FoundHand> hands; // null = did not look
}

public class Tracker : IDisposable
{
    const int CROP = 512;
    readonly FaceLandmarker face;
    readonly HandLandmarker hand;
    NativeArray<Color32> full, crop = new(CROP * CROP, Allocator.Persistent);
    readonly Color32[] cropped = new Color32[CROP * CROP];
    (double, double, double) view;
    int frame;
    long lastMs;
    Task<Reading> job;
    public double Ms; // how long one picture takes

    public Tracker(string folder)
    {
        BaseOptions Model(string name) => new(modelAssetBuffer: File.ReadAllBytes(Path.Combine(folder, name)));
        face = FaceLandmarker.CreateFromOptions(new FaceLandmarkerOptions(Model("face_landmarker.task"), RunningMode.VIDEO, outputFaceBlendshapes: true, outputFaceTransformationMatrixes: true));
        hand = HandLandmarker.CreateFromOptions(new HandLandmarkerOptions(Model("hand_landmarker.task"), RunningMode.VIDEO, 2, 0.4f, 0.4f, 0.4f));
    }

    public bool Busy => job != null;

    // The last finished reading, once. Null = still busy, or nothing new. scores == null = no face in the picture.
    public Reading Take()
    {
        if (job == null || !job.IsCompleted) return null;
        var j = job; job = null;
        if (j.IsFaulted) { Debug.LogException(j.Exception); return null; }
        return j.Result;
    }

    // pixels: bottom row first, as Unity gives them. Do not touch the array until Busy is false.
    public void Send(Color32[] pixels, int w, int h, double now, bool wantHands)
    {
        long ms = lastMs = Math.Max(lastMs + 1, (long)now);
        if (full.Length != w * h) { if (full.IsCreated) full.Dispose(); full = new NativeArray<Color32>(w * h, Allocator.Persistent, NativeArrayOptions.UninitializedMemory); view = default; }
        for (int y = 0; y < h; y++) NativeArray<Color32>.Copy(pixels, (h - 1 - y) * w, full, y * w, w);
        job = Task.Run(() => Read(pixels, w, h, ms, wantHands));
    }

    Reading Read(Color32[] pixels, int w, int h, long ms, bool wantHands)
    {
        var clock = System.Diagnostics.Stopwatch.StartNew();
        FaceLandmarkerResult res = default;
        using (var image = new MpImage(Mediapipe.ImageFormat.Types.Format.Srgba, w, h, w * 4, full.Reinterpret<byte>(4)))
            if (!face.TryDetectForVideo(image, ms, null, ref res)) return new Reading();
        var r = new Reading { scores = new Scores() };
        foreach (var c in res.faceBlendshapes[0].categories) r.scores[c.categoryName] = c.score;
        var m = res.facialTransformationMatrixes[0]; // the plugin flips z
        r.x = Math.Asin(Mapping.Clamp(m.m12, -1, 1)); // + = down
        r.y = Math.Atan2(-m.m02, m.m22);              // + = own left
        r.z = Math.Atan2(m.m10, m.m11);
        r.side = m.m03 / 100;                         // cm -> m

        // Hands on every second picture: smooth enough, and it halves the extra work.
        if (wantHands && frame++ % 2 == 0)
        {
            var marks = res.faceLandmarks[0].landmarks;
            var at = Hands.FaceFrame(i => (marks[i].x * w, marks[i].y * h));
            view = Hands.Window(view, at, w, h);
            Crop(pixels, w, h);
            HandLandmarkerResult found = default;
            r.hands = new List<FoundHand>();
            using var image = new MpImage(Mediapipe.ImageFormat.Types.Format.Srgba, CROP, CROP, CROP * 4, crop.Reinterpret<byte>(4));
            if (hand.TryDetectForVideo(image, ms, null, ref found))
                for (int i = 0; i < found.handLandmarks.Count; i++)
                {
                    var (vx, vy, side) = view; // back from the square to whole-picture pixels
                    r.hands.Add(new FoundHand
                    {
                        left = found.handedness[i].categories[0].categoryName == "Left",
                        points = Hands.Place(found.handLandmarks[i].landmarks.Select(p => new P3(vx + p.x * side, vy + p.y * side, p.z * side)).ToArray(), at),
                        sign = Hands.ReadSign(found.handWorldLandmarks[i].landmarks.Select(p => new P3(p.x, p.y, p.z)).ToArray()),
                    });
                }
        }
        Ms = Mapping.Mix(Ms, clock.Elapsed.TotalMilliseconds, 0.05);
        return r;
    }

    void Crop(Color32[] src, int w, int h)
    {
        var (vx, vy, side) = view;
        double step = side / CROP;
        Parallel.For(0, CROP, new ParallelOptions { MaxDegreeOfParallelism = 4 }, j =>
        {
            double sy = vy + (j + 0.5) * step - 0.5; int y = (int)Math.Floor(sy), fy = (int)((sy - y) * 256);
            for (int i = 0; i < CROP; i++)
            {
                double sx = vx + (i + 0.5) * step - 0.5; int x = (int)Math.Floor(sx), fx = (int)((sx - x) * 256);
                if (y < 0 || y >= h - 1 || x < 0 || x >= w - 1) { cropped[j * CROP + i] = new Color32(0, 0, 0, 255); continue; }
                int o = (h - 1 - y) * w + x, u = o - w; // next line down is one row earlier
                Color32 a = src[o], b = src[o + 1], c = src[u], d = src[u + 1];
                int k0 = (256 - fx) * (256 - fy), k1 = fx * (256 - fy), k2 = (256 - fx) * fy, k3 = fx * fy;
                cropped[j * CROP + i] = new Color32((byte)((a.r * k0 + b.r * k1 + c.r * k2 + d.r * k3) >> 16), (byte)((a.g * k0 + b.g * k1 + c.g * k2 + d.g * k3) >> 16), (byte)((a.b * k0 + b.b * k1 + c.b * k2 + d.b * k3) >> 16), 255);
            }
        });
        crop.CopyFrom(cropped);
    }

    public void Dispose()
    {
        try { job?.Wait(2000); } catch { /* already logged */ }
        face?.Close(); hand?.Close();
        if (full.IsCreated) full.Dispose();
        crop.Dispose();
    }
}
