// Pure math: camera face scores -> controls of the character. Same numbers as studio/mapping.js.
using System;
using System.Collections.Generic;

public class Face { public double blinkL, blinkR, open, round, wide, smile, browUp, browDown, gx, gy, teeth, tongue; } // teeth, tongue: only from a voice file

public class Scores : Dictionary<string, float>
{
    public double Get(string k) => TryGetValue(k, out var v) ? v : 0;
    public double Avg(string k) => (Get(k + "Left") + Get(k + "Right")) / 2;
}

public static class Mapping
{
    public static double Clamp(double v, double lo = 0, double hi = 1) => Math.Min(hi, Math.Max(lo, v));
    public static double Mix(double a, double b, double t) => a + (b - a) * t;

    // Frame-rate independent smoothing. tau = seconds to cover ~63% of the gap.
    public static double Ease(double from, double to, double dt, double tau) => from + (to - from) * (1 - Math.Exp(-dt / tau));

    // The tracker's blink rests near 0.1 and rarely reaches 1 on a real closed eye.
    static double Blink(double v) => Clamp((v - 0.15) / 0.45);

    // Eye direction in degrees. +yaw = avatar's own left, +pitch = down.
    public static (double yaw, double pitch) Gaze(Scores s)
    {
        double left = (s.Get("eyeLookOutLeft") + s.Get("eyeLookInRight")) / 2, right = (s.Get("eyeLookInLeft") + s.Get("eyeLookOutRight")) / 2;
        return ((left - right) * 35, (s.Avg("eyeLookDown") - s.Avg("eyeLookUp")) * 25);
    }

    public static Face ToFace(Scores s, double strength = 1)
    {
        var (yaw, pitch) = Gaze(s);
        return new Face
        {
            blinkL = Blink(s.Get("eyeBlinkLeft")), blinkR = Blink(s.Get("eyeBlinkRight")),
            open = Clamp((s.Get("jawOpen") - 0.03) * 1.4 * strength),
            round = Clamp((Math.Max(s.Get("mouthPucker"), s.Get("mouthFunnel")) - 0.3) * 1.4 * strength),
            wide = Clamp((s.Avg("mouthStretch") + s.Avg("mouthSmile") * 0.5) * strength),
            smile = Clamp((s.Avg("mouthSmile") - s.Avg("mouthFrown")) * strength, -1, 1),
            browUp = Clamp(Math.Max(s.Get("browInnerUp"), s.Avg("browOuterUp")) * strength),
            browDown = Clamp(s.Avg("browDown") * strength),
            gx = Clamp(yaw / 20, -1, 1), gy = Clamp(pitch / 14, -1, 1),
        };
    }

    public static void Follow(Face f, Face to, double dt)
    {
        f.blinkL = Ease(f.blinkL, to.blinkL, dt, 0.02); f.blinkR = Ease(f.blinkR, to.blinkR, dt, 0.02);
        f.open = Ease(f.open, to.open, dt, 0.04); f.round = Ease(f.round, to.round, dt, 0.04);
        f.wide = Ease(f.wide, to.wide, dt, 0.04); f.smile = Ease(f.smile, to.smile, dt, 0.04);
        f.teeth = Ease(f.teeth, to.teeth, dt, 0.03); f.tongue = Ease(f.tongue, to.tongue, dt, 0.03);
        f.browUp = Ease(f.browUp, to.browUp, dt, 0.04); f.browDown = Ease(f.browDown, to.browDown, dt, 0.04);
        f.gx = Ease(f.gx, to.gx, dt, 0.04); f.gy = Ease(f.gy, to.gy, dt, 0.04);
    }

    // Which mood does the real face show? Only clear, big expressions count, measured from the
    // person's own resting face: some people have low brows or a turned-down mouth all the time.
    public static string ReadMood(Scores s, Scores rest)
    {
        double Get(string k) => Clamp((s.Get(k) - rest.Get(k)) / Math.Max(0.3, 1 - rest.Get(k)));
        double Avg(string k) => (Get(k + "Left") + Get(k + "Right")) / 2;
        if (Avg("mouthSmile") > 0.55) return "joy";
        if (Get("jawOpen") > 0.45 && Math.Max(Get("browInnerUp"), Avg("browOuterUp")) > 0.45) return "shock";
        if (Avg("browDown") > 0.5) return "rage";
        if (Avg("mouthFrown") > 0.4) return "sad";
        return "calm";
    }
}
