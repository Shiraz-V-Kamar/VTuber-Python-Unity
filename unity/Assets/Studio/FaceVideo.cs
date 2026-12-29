// A video of your face instead of the live camera: its sound moves his lips (Voice.cs), its picture moves his head, eyes, brows and hands.
// The whole video is read once, in the background. So playing, jumping and recording are exact, however slow the computer is.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

public class FaceVideo : IDisposable
{
    const int SIZE = 960, FPS = 15;
    public static readonly string[] KINDS = { ".mp4", ".mov", ".mkv", ".webm" };
    readonly List<Reading> list = new(); // FPS per second; without scores: no face there
    readonly CancellationTokenSource stop = new();
    readonly Task job;
    public Reading Rest { get; private set; } // how you look on average: straight ahead
    public bool Done => job.IsCompleted;
    public Exception Error => job.Exception?.InnerException;
    public double Read { get { lock (list) return (double)list.Count / FPS; } } // seconds
    public int Faces { get; private set; }
    public double Share { get { lock (list) return (double)Faces / Math.Max(1, list.Count); } }

    public string Speed = ""; // for tests
    public FaceVideo(string file, string assets)
    {
        // square with black borders: a phone video stands upright by itself, and every video has the same size. First row at the bottom, as Tracker wants it
        string args = $"-hide_banner -loglevel error -i \"{file}\" -map 0:v:0 -an -vf \"fps={FPS},scale={SIZE}:{SIZE}:force_original_aspect_ratio=decrease,pad={SIZE}:{SIZE}:(ow-iw)/2:(oh-ih)/2,vflip\" -f rawvideo -pix_fmt rgba -";
        var p = new Process { StartInfo = new ProcessStartInfo("ffmpeg", args) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true } };
        p.ErrorDataReceived += (_, _) => { };
        try { p.Start(); p.BeginErrorReadLine(); job = Task.Run(() => ReadAll(p, assets)); } // starts here, before the helpers of Voice.cs: a program that starts later would hold their pipes open, and the voice would wait for the whole video
        catch (System.ComponentModel.Win32Exception) { job = Task.FromException(new Voice.NoFfmpeg()); }
    }
    // Faces the app kept itself: from a live recording, or from acting along.
    public bool Own { get; }
    public FaceVideo(List<Reading> all, Reading rest) { list = all; Rest = rest; Faces = all.Count(r => r.scores != null); job = Task.CompletedTask; Own = true; }
    public List<Reading> All() { lock (list) return list.ToList(); }
    public static int Slot(double t) => (int)Math.Round(t * FPS);
    public static List<Reading> Grid(List<(double at, Reading r)> seen, double from, double to) // live pictures come when they come: the nearest one for each slot
    {
        var made = new List<Reading>(); int k = 0;
        for (int i = Slot(from); i < Slot(to); i++)
        {
            double t = (double)i / FPS; while (k + 1 < seen.Count && Math.Abs(seen[k + 1].at - t) <= Math.Abs(seen[k].at - t)) k++;
            made.Add(seen.Count > 0 && Math.Abs(seen[k].at - t) < 0.3 ? seen[k].r : new Reading());
        }
        return made;
    }

    const int KIND = 0x31434146; // "FAC1"
    public void Save(string file)
    {
        string half = file + ".part";
        using (var w = new BinaryWriter(File.Create(half)))
        {
            var all = All(); var names = all.Append(Rest).FirstOrDefault(r => r?.scores != null)?.scores.Keys.ToArray() ?? new string[0];
            w.Write(KIND); w.Write(names.Length); foreach (var n in names) w.Write(n);
            w.Write(all.Count);
            foreach (var r in all.Prepend(Rest ?? new Reading()))
            {
                w.Write((float)r.x); w.Write((float)r.y); w.Write((float)r.z); w.Write((float)r.side); w.Write(r.scores != null);
                if (r.scores != null) foreach (var n in names) w.Write((float)r.scores.Get(n));
                w.Write((sbyte)(r.hands?.Count ?? -1));
                foreach (var h in r.hands ?? new()) { w.Write(h.left); w.Write(h.sign ?? ""); w.Write((byte)h.points.Length); foreach (var p in h.points) { w.Write((float)p.x); w.Write((float)p.y); w.Write((float)p.z); } }
            }
        }
        File.Copy(half, file, true); File.Delete(half);
    }
    public static FaceVideo Open(string file)
    {
        using var r = new BinaryReader(File.OpenRead(file)); if (r.ReadInt32() != KIND) throw new IOException("not a face file");
        var names = new string[r.ReadInt32()]; for (int i = 0; i < names.Length; i++) names[i] = r.ReadString();
        int count = r.ReadInt32(); var all = new List<Reading>();
        for (int i = 0; i <= count; i++)
        {
            var one = new Reading { x = r.ReadSingle(), y = r.ReadSingle(), z = r.ReadSingle(), side = r.ReadSingle() };
            if (r.ReadBoolean()) { one.scores = new Scores(); foreach (var n in names) one.scores[n] = r.ReadSingle(); }
            int hands = r.ReadSByte(); if (hands >= 0) one.hands = new();
            for (int h = 0; h < hands; h++)
            {
                var hand = new FoundHand { left = r.ReadBoolean(), sign = r.ReadString() is { Length: > 0 } s ? s : null, points = new P3[r.ReadByte()] };
                for (int p = 0; p < hand.points.Length; p++) hand.points[p] = new P3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                one.hands.Add(hand);
            }
            all.Add(one);
        }
        return new FaceVideo(all.Skip(1).ToList(), all[0]);
    }

    public void Dispose() { stop.Cancel(); try { job.Wait(3000); } catch (AggregateException) { } }

    // The picture at t seconds, and its number.
    public (Reading r, int at) At(double t) { lock (list) { int i = (int)Math.Round(t * FPS); return i >= 0 && i < list.Count ? (list[i], i) : (null, -1); } }

    void ReadAll(Process p, string assets)
    {
        var all = Stopwatch.StartNew(); double look = 0, wait = 0;
        try
        {
            using var tracker = new Tracker(assets); var bytes = new byte[SIZE * SIZE * 4]; var pixels = new Color32[SIZE * SIZE]; var from = p.StandardOutput.BaseStream;
            for (int n = 0; !stop.IsCancellationRequested; n++)
            {
                int got = 0, k; var c = Stopwatch.StartNew(); while (got < bytes.Length && (k = from.Read(bytes, got, bytes.Length - got)) > 0) got += k;
                if (got < bytes.Length) break;
                wait += c.ElapsedMilliseconds;
                var pin = System.Runtime.InteropServices.GCHandle.Alloc(pixels, System.Runtime.InteropServices.GCHandleType.Pinned); System.Runtime.InteropServices.Marshal.Copy(bytes, 0, pin.AddrOfPinnedObject(), bytes.Length); pin.Free();
                tracker.Send(pixels, SIZE, SIZE, n * 1000.0 / FPS, true); Reading r; while ((r = tracker.Take()) == null && tracker.Busy) Thread.Sleep(1);
                look += tracker.Ms; Speed = $"{n + 1} pictures, {all.ElapsedMilliseconds / (n + 1)} ms each, face {look / (n + 1):0}, waiting {wait / (n + 1):0}";
                lock (list) { list.Add(r ?? new Reading()); if (r?.scores != null) { Faces++; Rest ??= r; } }
            }
        }
        finally { try { if (!p.HasExited) p.Kill(); } catch (InvalidOperationException) { } p.Dispose(); }
        lock (list) if (Faces > 0) Rest = Middle(list.Where(r => r.scores != null).ToList());
    }

    public static Reading Middle(List<Reading> all)
    {
        double Mid(Func<Reading, double> of) => all.Select(of).OrderBy(v => v).ElementAt(all.Count / 2);
        var s = new Scores(); foreach (var k in all[0].scores.Keys) s[k] = (float)Mid(r => r.scores.Get(k));
        return new Reading { scores = s, x = Mid(r => r.x), y = Mid(r => r.y), z = Mid(r => r.z), side = Mid(r => r.side) };
    }
}

public partial class Studio
{
    FaceVideo film; int filmAt = -1; bool filmTold; // filmAt: the last picture that was used
    bool Following => film != null && (Talking || Frozen) && faces == null && CameraOn; // the video leads, not the live camera
    Reading Straight => Following && film.Rest != null ? film.Rest : rest;

    void OpenFilm(string file) // for a sound file: nothing
    {
        film?.Dispose(); film = null; filmTold = false; filmAt = -1;
        if (set.follow && File.Exists(FaceFile))
            try { film = FaceVideo.Open(FaceFile); return; }
            catch (Exception e) { // damaged in any way: the voice still opens
                Say("face file broken: " + e.Message); Note("The saved face could not be read, so it is left out."); }
        if (set.follow && FaceVideo.KINDS.Contains(Path.GetExtension(file).ToLowerInvariant())) film = new FaceVideo(file, Application.streamingAssetsPath);
    }

    void FilmReady()
    {
        if (film == null || filmTold || !film.Done || voice == null) return;
        filmTold = true; if (film.Error != null) UnityEngine.Debug.LogException(film.Error);
        Say($"face video read: {film.Read:0.0} s, faces {film.Share:P0}, {film.Speed}");
        if (film.Share < 0.05) { Note("There is no face in this video, so only the voice is used."); film.Dispose(); film = null; if (!File.Exists(TimelineFile) && cues.list.Count == 0) { double at = cursor; LoadCues(); cursor = at; Replan(); } }
        else Note(film.Share < 0.7 ? $"Your face was seen in {film.Share:P0} of the video. More light in front of you helps." : "Your face is ready: he moves like you in the video.");
    }

    void CopyFilm(double now) // one picture of the video, at the time of the voice
    {
        var (r, at) = film.At(Talking ? (now - voiceAt) / 1000 + 0.05 : cursor); // a touch early: his head needs a moment to get there
        if (r?.scores == null) return;
        raw = r; scores = r.scores; lastSeen = now;
        if ((at != filmAt || Frozen) && r.hands != null && set.hands) hands.See(r.hands, now);
        filmAt = at;
    }

    // ---------- film yourself: camera + microphone -> a video in the voice folder ----------
    bool filming, filmed; // filmed: the video that is being saved is one of you

    void Film()
    {
        if (filming) { ToggleRecord(); return; }
        if (!set.track) { Note("The camera is off. Turn it on in Setup."); return; }
        if (webcam == null || Dark || webcam.width < 64) { Note("The camera gives no picture. Pick it in Setup."); return; }
        if (recorder != null || saving != null) return;
        Hush(); Curtain(); filming = true; ToggleRecord(); if (recorder == null) filming = false;
        else if (mic == null) Note("No microphone: this take has no sound, so his lips cannot follow it.");
    }
}
