// Which pose or face fits which spoken words, and when. To teach him more: add words to a line. Two or more words = said right after each other.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Globalization;

public static class Gestures
{
    // Pose, strong (may follow another gesture quickly), words. "look" is not a pose: he points at the big picture, or to the side.
    public static readonly (string pose, bool strong, string words)[] RULES =
    {
        ("shrug", true, "don't know, no idea, dunno, who cares, whatever, not sure, unfortunately, sorry, doesn't matter"),
        ("confused", true, "don't understand, makes no sense, confused, confusing, complicated, weird, strange"),
        ("wave", true, "hi, hello, hey, welcome, bye, goodbye, see you, good morning, good evening"),
        ("one", true, "first, number one, step one, firstly"), ("two", true, "second, number two, step two, secondly, two"), ("three", true, "third, number three, step three, thirdly, three"),
        ("point down", true, "below, description, subscribe, comments, down here"), ("point up", true, "above, up here, on top"),
        ("heart hands", true, "love you, love you all, love you guys, much love"), ("bow", true, "thank you for watching, thanks for watching, thank you so much"),
        ("stop", true, "stop, wait, hold on, do not"), ("shush", true, "quiet, silence, silent, be quiet"),
        ("coffee", true, "coffee, cup of tea, drink"), ("phone", true, "phone, text me, call me, notification"),
        ("facepalm", true, "mistake, mistakes, oops, forgot, failed, fail, stupid, my fault"),
        ("cringe", true, "embarrassing, embarrassed, awkward, cringe, ugly, disgusting"),
        ("idea", true, "idea, ideas, solution, trick, figured out, the answer, pro tip"),
        ("cheer", true, "amazing, awesome, fantastic, incredible, excited, exciting, finally, wonderful, won, yay"),
        ("blush", true, "love, thank you, thanks, beautiful, cute"),
        ("blown", true, "crazy, insane, unbelievable, mind blowing, mind blown, impossible"),
        ("shock", true, "wow, shocking, suddenly, surprise, surprised, surprising, what the, oh my"),
        ("laugh", true, "funny, joke, laugh, laughing, hilarious, ha ha"),
        ("angry", true, "angry, hate, annoying, terrible, worst, awful, furious"),
        ("cry", true, "sad, cry, crying, heartbreaking"),
        ("scared", true, "scary, scared, afraid, horror, terrifying, dangerous"),
        ("nervous", true, "nervous, worried, careful, risky, anxious"),
        ("bored", true, "boring, bored, tired, sleepy"),
        ("proud", true, "proud, perfect, expert, the best, professional"),
        ("cool", true, "cool, stylish"), ("wink", true, "secret, between us, trust me"),
        ("clap", true, "congratulations, bravo, well done"), ("dance", true, "dance, party, celebrate"),
        ("thumbs", false, "exactly, agree, correct, good job, recommend, easy, simple"),
        ("think", false, "think, wonder, maybe, why, how do, how does, question, guess, imagine, probably"),
        ("look", true, "look, picture, check out, check this, watch this, over here, for example, this one"),
        ("point", false, "you, important, remember, must, never, always, need"),
    };
    static readonly (string pose, bool strong, string[] say)[] LIST = RULES.SelectMany(r => r.words.Split(',').Select(w => (r.pose, r.strong, w.Trim().Split(' ')))).OrderByDescending(r => r.Item3.Length).ToArray(); // longer sayings first
    static readonly string[] PLAIN = { "look", "think", "point up", "thumbs" }; // no words known: these fit most talk
    static readonly string[] AGAIN = { "wave", "one", "two", "three", "look" }; // may repeat soon

    // Rhubarb writes what it heard into its log: "##word[1.30-1.66]: welcome"
    public static List<(double at, string word)> Words(string log) => Regex.Matches(log, @"##word\[([\d.]+)-[\d.]+\]: ([a-z'.]+)").Cast<Match>()
        .Select(m => (double.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture), m.Groups[2].Value)).OrderBy(w => w.Item1).ToList();

    // Stretches of speech between the pauses.
    public static List<(double from, double to)> Spans(List<(double at, char shape)> cues, double end)
    {
        var list = new List<(double, double)>(); double from = -1;
        foreach (var (at, shape) in cues.Append((end, 'X'))) if (shape == 'X') { if (from >= 0 && at > from) list.Add((from, at)); from = -1; } else if (from < 0) from = at;
        return list;
    }

    // gap = quiet seconds after a gesture before an everyday word may start the next one.
    public static List<(double at, string pose)> Plan(List<(double at, string word)> words, List<(double from, double to)> spans, double gap)
    {
        var hits = new List<(double at, string pose, bool strong)>();
        for (int i = 0; i < words.Count; i++)
            foreach (var (pose, strong, say) in LIST)
            {
                if (i + say.Length > words.Count || !say.Select((w, k) => words[i + k].word == w).All(x => x)) continue;
                hits.Add((words[i].at, pose, strong)); i += say.Length - 1; break;
            }
        var plan = new List<(double at, string pose)>(); var last = new Dictionary<string, double>(); double busy = -99;
        foreach (var (at, pose, strong) in hits.Concat(spans.Select(s => (s.from, "", false))).OrderBy(h => h.Item1))
        {
            string p = pose != "" ? pose : words.Count > 0 ? "look" : PLAIN[plan.Count % PLAIN.Length]; // start of a phrase after a long time without any gesture
            if (at - busy < (pose == "" ? gap * 3 + 1 : strong ? Math.Min(gap, 1.3) : gap)) continue;
            if (last.TryGetValue(p, out var t) && at - t < (AGAIN.Contains(p) ? 1.9 : 8)) continue;
            if (!strong && hits.Any(h => h.strong && h.at > at && h.at < at + 1.5)) continue; // a better one is coming
            plan.Add((Math.Max(0, at - 0.12), p)); last[p] = busy = at; // the hand starts just before the word
        }
        return plan;
    }
}
