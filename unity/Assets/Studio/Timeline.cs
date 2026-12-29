// What happens when in a voice file. Kept as plain text beside it ("talk.timeline.txt"), one line each: "0:12.40 mood joy".
// The time may also be words from the voice: @"my idea" pose idea. All names are explained in Resources/AI Guide.md.
// Filled in from the spoken words the first time. The editor on screen is TimelineView.cs.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

public class Cue { public double at; public string kind, what; }

public class Timeline
{
    // scene, look, mood, does, wear, stand, hand, camera and layout last until the next one of their kind; the others happen once.
    public static readonly string[] KINDS = { "scene", "look", "mood", "does", "pose", "hand", "wear", "stand", "effect", "popup", "bubble", "sound", "camera", "video", "layout" };
    public static readonly string[] ONCE = { "effect", "popup", "bubble", "sound" };
    public static readonly string[] DOES = { "nothing", "overthink", "code", "draw", "read", "watch", "gloomy", "desk", "typing", "peek", "hide" };
    public static readonly string[] WEAR = new[] { "hood on", "hood off", "horns on", "horns off", "halo on", "halo off", "headset on", "headset off", "music on", "music off", "battery on", "battery off", "headband on", "headband off", "hokage hat on", "hokage hat off" }.Concat(Blocky.MASKS.SelectMany(m => new[] { m + " on", m + " off" })).Concat(Blocky.COSTUMES.Select(c => "costume " + c)).ToArray();
    public static readonly string[] STAND = { "left", "middle", "right" };

    // Words that start something he keeps doing. Add your own; two or more words = said right after each other.
    static readonly (string does, string words)[] SCENES =
    {
        ("overthink", "overthink, overthinking, what if, can't sleep, too much, thoughts"),
        ("code", "code, coding, program, programming, programmer, developer, software, app, website"),
        ("draw", "draw, drawing, sketch, design, designing, paint, painting"),
        ("read", "read, reading, book, books, study, studying"),
        ("watch", "movie, movies, film, films"),
        ("gloomy", "lonely, alone, depressed, hopeless"),
    };
    // A gesture that also changes his mood for a while.
    static readonly Dictionary<string, string> FEELS = new()
    {
        ["cheer"] = "joy", ["laugh"] = "joy", ["dance"] = "joy", ["cry"] = "sad", ["angry"] = "rage", ["shock"] = "shock", ["blown"] = "shock",
        ["blush"] = "love", ["heart hands"] = "love", ["proud"] = "smug", ["cool"] = "smug",
    };

    public List<Cue> list = new();
    readonly List<string> odd = new(); // lines that make no sense are kept, so a typing mistake loses nothing
    public IReadOnlyList<string> Odd => odd;
    public void ForgetOdd() => odd.Clear();

    public bool Has(string kind) => list.Any(c => c.kind == kind);
    public string At(string kind, double t) => list.LastOrDefault(c => c.kind == kind && c.at <= t)?.what; // null = none yet
    public void Sort() => list = list.OrderBy(c => c.at).ToList();

    public static string Clock(double t) { long h = (long)Math.Round(t * 100); return string.Format(CultureInfo.InvariantCulture, "{0}:{1:00}.{2:00}", h / 6000, h / 100 % 60, h % 100); }
    static bool Time(string s, out double t)
    {
        t = 0; var p = s.Split(':'); double min = 0;
        if (p.Length > 2 || p.Length == 2 && !double.TryParse(p[0], NumberStyles.None, CultureInfo.InvariantCulture, out min)) return false;
        if (!double.TryParse(p[^1], NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var sec)) return false;
        t = min * 60 + sec; return true;
    }

    public string Write() => string.Join("\n", list.Select(c => $"{Clock(c.at)} {c.kind} {c.what}").Concat(odd)) + "\n";

    static readonly Regex LINE = new(@"^(?:(?<clock>[\d:.]+)|@?[""\u201c\u201d](?<say>[^""\u201c\u201d]+)[""\u201c\u201d])\s+(?<kind>[A-Za-z]+)\s+(?<what>.+)$");

    // Where these words are said, from a word on. A word may have been heard wrong: then the longest one that is there counts.
    static int Find(string say, List<(double at, string word)> words, int from)
    {
        var s = Regex.Replace(say.ToLowerInvariant().Replace('\u2019', '\''), @"[^a-z0-9' ]", " ").Split(' ', StringSplitOptions.RemoveEmptyEntries);
        int At(string[] w, int first) { for (int i = first; i + w.Length <= words.Count; i++) if (w.Select((x, k) => words[i + k].word == x).All(x => x)) return i; return -1; }
        if (s.Length == 0) return -1;
        int hit = At(s, from); if (hit < 0) hit = At(s, 0);
        foreach (var one in s.Where(x => x.Length > 3).OrderByDescending(x => x.Length)) if (hit < 0) hit = At(new[] { one }, from);
        return hit;
    }

    public static Timeline Parse(string text, List<(double at, string word)> words = null)
    {
        var line = new Timeline(); int near = 0; // the word we are at
        foreach (var raw in text.Split('\n').Select(x => x.Trim()).Where(x => x != ""))
        {
            if (raw.StartsWith("```")) continue; // an answer copied from a chat
            var m = LINE.Match(raw); string kind = m.Groups["kind"].Value.ToLowerInvariant(), what = m.Groups["what"].Value.Trim(); double at = 0; bool ok = m.Success && KINDS.Contains(kind);
            if (kind == "wear" && what.ToLowerInvariant() is "paper on" or "paper off") (kind, what) = ("look", what.EndsWith("n") ? Looks.PAPER : Looks.BLOCKY); // how it was written before there were more looks
            if (ok && m.Groups["clock"].Success) { ok = Time(m.Groups["clock"].Value, out at); if (ok && words != null) near = words.Count(w => w.at < at); }
            else if (ok) { int i = words == null ? -1 : Find(m.Groups["say"].Value, words, near); ok = i >= 0; if (ok) { near = i; at = Math.Max(0, words[i].at - 0.05); } }
            if (ok) line.list.Add(new Cue { at = at, kind = kind, what = kind == "bubble" ? what : what.ToLowerInvariant() }); else line.odd.Add(raw);
        }
        line.Sort();
        return line;
    }

    // A first version from the words: gestures, moods that fit them, and things to do.
    public static Timeline Fill(List<(double at, string word)> words, List<(double from, double to)> spans, double gap, double end)
    {
        var plan = Gestures.Plan(words, spans, gap); var doing = new List<(double, string)>();
        foreach (var (does, say) in SCENES) foreach (var s in say.Split(',').Select(x => x.Trim().Split(' ')))
            for (int i = 0; i + s.Length <= words.Count; i++) if (s.Select((w, k) => words[i + k].word == w).All(x => x)) doing.Add((words[i].at, does));
        var line = new Timeline();
        line.list.AddRange(plan.Select(p => new Cue { at = p.at, kind = "pose", what = p.pose }));
        line.list.AddRange(Hold("mood", plan.Where(p => FEELS.ContainsKey(p.pose)).Select(p => (p.at, FEELS[p.pose])), 5, "calm", end));
        line.list.AddRange(Hold("does", doing, 8, "nothing", end));
        line.Sort();
        return line;
    }

    // Each hit lasts some seconds, the same one again makes it longer, and then it stops.
    static IEnumerable<Cue> Hold(string kind, IEnumerable<(double at, string what)> hits, double sec, string none, double end)
    {
        string now = none; double until = 0, since = 0;
        foreach (var (at, what) in hits.OrderBy(h => h.at))
        {
            if (now != none && at > until) { yield return new Cue { at = until, kind = kind, what = none }; now = none; }
            if (what != now)
            {
                if (now != none && at - since < 2.5) continue; // too soon to change again
                yield return new Cue { at = at, kind = kind, what = what }; now = what; since = at;
            }
            until = at + sec;
        }
        if (now != none && until < end) yield return new Cue { at = until, kind = kind, what = none };
    }
}
