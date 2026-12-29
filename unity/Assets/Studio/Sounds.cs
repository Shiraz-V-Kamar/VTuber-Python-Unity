// Sounds on keys. The app makes its own; files in Videos/Avatar/Sounds are added: "boing.mp3" is a button, "( boing.mp3" also gets that key. A capital letter means Shift.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

public static class Sounds
{
    const int RATE = Recorder.RATE;
    public static readonly (char key, string name)[] KEYS = { (',', "pop"), ('.', "whoosh"), ('/', "ding"), (';', "boom"), ('\'', "wrong"), ('[', "correct"), (']', "drums"), ('-', "sparkle"), ('=', "coin"), ('\\', "sad") };
    // Pose or effect -> its sound. Not in the list: silent.
    public static readonly Dictionary<string, string> FOR = new()
    {
        ["wave"] = "whoosh", ["point"] = "pop", ["cheer"] = "correct", ["shock"] = "boom", ["angry"] = "boom", ["peace"] = "sparkle", ["dance"] = "drums",
        ["clap"] = "clap", ["shrug"] = "whoosh", ["laugh"] = "pop", ["idea"] = "ding", ["blown"] = "boom", ["cry"] = "sad", ["thumbs"] = "pop", ["cool"] = "whoosh", ["facepalm"] = "wrong",
        ["wink"] = "sparkle", ["cringe"] = "wrong", ["blush"] = "pop", ["scared"] = "boom", ["bored"] = "sad", ["proud"] = "correct", ["confused"] = "whoosh",
        ["point left"] = "pop", ["point right"] = "pop", ["point up"] = "pop", ["point down"] = "pop", ["one"] = "ding", ["two"] = "ding", ["three"] = "ding",
        ["desk"] = "pop", ["coffee"] = "pop", ["phone"] = "ding", ["stop"] = "boom", ["shush"] = "shh", ["heart hands"] = "sparkle", ["bow"] = "whoosh", // nervous is silent
        ["confetti"] = "pop", ["stars"] = "sparkle", ["hearts"] = "pop", ["fire"] = "whoosh", ["poof"] = "whoosh", ["snow"] = "sparkle", ["coins"] = "coin", ["bubbles"] = "pop", ["bolts"] = "boom",
        ["lightning"] = "boom", ["glitch"] = "wrong", ["burst"] = "boom", ["punch"] = "whoosh",
        ["focus lines"] = "whoosh", ["impact"] = "boom", ["cut in"] = "whoosh", ["eye glint"] = "sparkle", ["shout"] = "boom", ["clan"] = "boom", ["cat"] = "sparkle",
        ["kunai"] = "whoosh", ["shuriken"] = "whoosh", ["fireball"] = "whoosh", ["lightning hand"] = "boom", ["wind ball"] = "whoosh", ["water wave"] = "whoosh", ["clones"] = "pop", ["log swap"] = "pop", ["earth wall"] = "boom", ["shadow bind"] = "whoosh", ["ice spikes"] = "sparkle",
    };

    static float[] Make(double sec, Func<double, double> f)
    {
        var s = new float[(int)(sec * RATE)]; float peak = 0;
        for (int i = 0; i < s.Length; i++) { s[i] = (float)(f((double)i / RATE) * Math.Min(1, (s.Length - i) / (0.02 * RATE))); peak = Math.Max(peak, Math.Abs(s[i])); }
        for (int i = 0; i < s.Length; i++) s[i] *= 0.8f / peak;
        return s;
    }
    static Func<double, double> Tone(Func<double, double> hz) { double at = 0; return t => Math.Sin(at += hz(t) * 2 * Math.PI / RATE); }
    static Func<double, double> Hiss(Func<double, double> hz) { var r = new System.Random(7); double low = 0; return t => low += (r.NextDouble() * 2 - 1 - low) * Math.Min(1, hz(t) * 6.28 / RATE); } // noise, darker for a lower hz
    static double Fall(double t, double speed) => t < 0 ? 0 : Math.Exp(-t * speed);
    static double Sin(double hz, double t) => Math.Sin(hz * t * 2 * Math.PI);

    public static Dictionary<string, float[]> Built()
    {
        var pop = Tone(t => 320 + 900 * Math.Min(1, t / 0.06)); var air = Hiss(t => 300 + 3200 * Math.Sin(Math.PI * t / 0.45));
        var low = Tone(t => 38 + 110 * Fall(t, 9)); var dirt = Hiss(_ => 500); var clap = Hiss(_ => 5000); var tss = Hiss(_ => 20000); var tick = Hiss(_ => 9000); var tock = Hiss(_ => 2600); var shh = Hiss(_ => 7000);
        double[] up = { 1568, 1760, 2093, 2349, 2637, 3136, 3520 }, down = { 311, 294, 277, 262 };
        double soft = 0;
        return new()
        {
            ["pop"] = Make(0.13, t => pop(t) * Fall(t, 26)),
            ["whoosh"] = Make(0.45, t => air(t) * Math.Pow(Math.Sin(Math.PI * t / 0.45), 2)),
            ["ding"] = Make(1.3, t => (Sin(1319, t) + 0.4 * Sin(2637, t) + 0.2 * Sin(3956, t)) * Fall(t, 4)),
            ["boom"] = Make(1.1, t => Math.Tanh(2.2 * low(t) * Fall(t, 3.5) + 2.5 * dirt(t) * Fall(t, 12))),
            ["wrong"] = Make(0.5, t => t is > 0.18 and < 0.24 ? 0 : Math.Tanh(4 * Sin(140, t)) + 0.5 * Math.Tanh(4 * Sin(147, t))),
            ["correct"] = Make(0.7, t => Sin(784, t) * Fall(t, 14) + (t < 0.12 ? 0 : (Sin(1175, t) + 0.3 * Sin(2350, t)) * Fall(t - 0.12, 6))),
            ["drums"] = Make(1.2, t => Sin(170, t) * Fall(t, 16) + Sin(120, t - 0.18) * Fall(t - 0.18, 13) + 0.45 * tss(t) * Fall(t - 0.42, 5) + 0.8 * Sin(75, t - 0.42) * Fall(t - 0.42, 14)),
            ["sparkle"] = Make(0.75, t => up.Select((hz, i) => Sin(hz, t) * Fall(t - i * 0.05, 11)).Sum()),
            ["coin"] = Make(0.55, t => Math.Tanh(2 * Sin(t < 0.08 ? 988 : 1319, t)) * (t < 0.08 ? 1 : Fall(t - 0.08, 7))),
            ["sad"] = Make(1.9, t => // four falling notes, the last one long and shaky
            {
                int i = Math.Min(3, (int)(t / 0.34)); double q = t - i * 0.34, hz = down[i] * (i == 3 ? 1 + 0.02 * Math.Sin(q * 34) : 1), saw = 2 * (hz * t % 1) - 1;
                soft += (saw - soft) * (0.05 + 0.1 * Math.Sin(Math.Min(1, q / 0.3) * Math.PI));
                return soft * Math.Min(1, q / 0.02) * (i < 3 ? Math.Min(1, (0.34 - q) / 0.04) : Fall(q - 0.4, 4));
            }),
            ["key"] = Make(0.06, t => tock(t) * Fall(t, 110) + 0.3 * Sin(420, t) * Fall(t, 90)),
            ["shh"] = Make(0.9, t => shh(t) * Math.Min(1, t / 0.08) * Fall(t - 0.45, 7)),
            ["click"] = Make(0.05, t => tick(t) * Fall(t, 120) + 0.6 * Sin(1900, t) * Fall(t, 150)),
            ["clap"] = Make(1.2, t => clap(t) * Enumerable.Range(0, 5).Sum(i => Fall(t - i * 0.23, 45) + 0.6 * Fall(t - i * 0.23 - 0.012, 45))),
        };
    }

    public static List<(char key, string name, float[] sound)> Own(string folder)
    {
        var list = new List<(char, string, float[])>();
        if (Directory.Exists(folder)) foreach (var file in Directory.GetFiles(folder).Where(f => Voice.KINDS.Contains(Path.GetExtension(f).ToLowerInvariant())).OrderBy(f => f))
        {
            string n = Path.GetFileNameWithoutExtension(file); bool key = n.Length > 2 && n[1] == ' ';
            try { list.Add((key ? n[0] : '\0', (key ? n.Substring(2) : n).ToLowerInvariant(), Voice.Sound(file))); }
            catch (Exception e) { Debug.LogWarning(e.Message); list.Add(('\0', n, null)); } // null = could not be read
        }
        return list;
    }
}
