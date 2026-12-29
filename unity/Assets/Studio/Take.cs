// Everything you do in a recording stays editable. Record keeps your voice, your face and your keys as well, and opens them on the timeline.
// "Act along" plays the voice while you act on top of it. "Record my voice only" and the microphone test are here too.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

public partial class Studio
{
    Timeline take; string takeFile, savedAs; // what you do in a live recording; the voice that belongs to it
    bool acting, cueing; double actFrom; // acting: along with the voice; cueing: the timeline does it, not you
    List<(double at, Reading r)> faces; // what the camera saw. null = not kept
    Dictionary<string, string> state; // how he was a moment ago: a change is a new line
    string FaceFile => Path.ChangeExtension(voiceFile, ".face");
    double TakeTime => (Now - (acting ? voiceAt : startedAt)) / 1000;
    bool Live => set.track && tracker != null && blocked == "" && !Dark && (webcam != null || player != null);
    bool Idle => recorder == null && saving == null && reading == null && spoken == null && !saying;

    // ---------- what you do becomes lines ----------
    Dictionary<string, string> Doings()
    {
        static string On(bool on) => on ? "on" : "off";
        var d = new Dictionary<string, string>
        {
            ["scene"] = Scenes.NAMES.Contains(set.background) ? set.background : null, ["look"] = Look, ["mood"] = swings || !set.auto ? mood : null, ["stand"] = Timeline.STAND[stand + 1],
            ["does"] = blocky.Place == Blocky.Spot.Peek ? "peek" : blocky.Place == Blocky.Spot.Hide ? "hide" : blocky.Doing ?? (blocky.Typing ? "typing" : blocky.Desk ? "desk" : "nothing"),
            ["wear costume"] = cuedCostume ?? set.costume, ["wear hood"] = On(set.extra.hood), ["wear horns"] = On(set.extra.horns), ["wear halo"] = On(set.extra.halo), ["wear headset"] = On(set.headset),
            ["wear headband"] = On(set.headband), ["wear hokage hat"] = On(set.hat), ["wear music"] = On(blocky.Music), ["wear battery"] = On(blocky.Social),
        };
        foreach (var m in Blocky.MASKS) d["wear " + m] = On(set.mask == m);
        return d;
    }

    void Watch() // each picture, before the timeline has its turn
    {
        if (take == null && !acting) return; if (!Inside) { state = Doings(); return; }
        var now = Doings(); var list = (acting ? cues : take).list; double t = TakeTime;
        foreach (var (key, val) in now)
        {
            string was = state[key]; if (val == null || val == was) continue;
            var k = key.Split(' ', 2); string rest = k.Length > 1 ? k[1] + " " : "";
            if (was != null && !list.Any(c => c.kind == k[0] && c.what.StartsWith(rest))) Put(0, k[0], rest + was); // so the beginning stays as it was
            Put(t, k[0], rest + val); if (acting) Happen(k[0], rest + val);
        }
        state = now;
    }

    void Jot(string kind, string what) // happens once: a pose, an effect, a sound
    {
        if (take == null && !acting || cueing || !Inside) return;
        if ((acting ? cues : take).list.Any(c => c.kind == kind && c.what == what && Math.Abs(c.at - TakeTime) < 0.15)) return; // one press, not two
        if (kind == "bubble" || Choices(kind).Contains(what) || kind == "effect" && Moments.Known(what)) Put(TakeTime, kind, what);
    }

    void Put(double t, string kind, string what)
    {
        var c = new Cue { at = Math.Max(0, t), kind = kind, what = what }; var list = (acting ? cues : take).list; int i = t <= 0 ? 0 : acting ? planned : list.Count;
        if (acting && i > 0 && i < list.Count) c.at = Math.Min(c.at, list[i].at);
        list.Insert(i, c); if (acting) planned++; // it has happened already
        Say($"kept {Timeline.Clock(c.at)} {kind} {what}");
    }

    void Hear(string sound) { Jot("sound", sound); Play(sound); }
    void SawFace(Reading r) { if (faces != null) faces.Add((TakeTime - tracker.Ms / 1000, r)); }

    // ---------- a live recording ----------
    void BeginTake()
    {
        take = new Timeline(); takeFile = null; faces = !filming && Live ? new() : null; // a film of you is read again later, from the video
        state = Doings(); state["mood"] = null; if (state["does"] != "nothing") state["does"] = null; if (state["stand"] != "middle") state["stand"] = null; Watch(); // how you begin
    }

    void KeepTake() // just before the recorder stops
    {
        if (take == null) return;
        var (lines, seen) = (take, faces); take = null; faces = null;
        if (filming ? lines.list.Count == 0 : !recorder.Heard) return; // no voice: nothing to put on a timeline
        string stem = Path.Combine(VoiceFolder, recorder.Name.Replace("avatar_", "take_"));
        try
        {
            Directory.CreateDirectory(VoiceFolder); lines.Sort(); WriteSafe(stem + ".timeline.txt", lines.Write());
            if (filming) return;
            if (seen != null && seen.Count > 0) new FaceVideo(FaceVideo.Grid(seen, 0, (Now - startedAt) / 1000), rest).Save(stem + ".face");
            recorder.Keep = takeFile = stem + ".wav";
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Note("The video is saved, but not the part for the timeline: " + e.Message); }
    }

    // ---------- act on top of the voice ----------
    void ActAlong(bool inPart = false) // inPart: only the marked part
    {
        if (acting) { Hush(); return; } if (inPart && part == null) return;
        if (voice == null || !Idle) return;
        if (film is { Done: false }) { Note("Your face is still being read. Act along when it is ready."); return; }
        bool face = set.follow && Live; chosen = typed = null; Hush(); Remember(face);
        only = inPart ? part : null; planWas = cues.list.ToList(); if (only is { } o && !keepScript) cues.list.RemoveAll(c => c.at >= o.from && c.at < o.to && !Splice.Stays(c));
        Talk(false, only is { } q ? Math.Max(0, q.from - LEAD) : cursor > voice.Seconds - 0.1 ? 0 : cursor); actFrom = only?.from ?? cursor; acting = true; faces = face ? new() : null; state = Doings();
        Note(face ? "Act! Your face and your keys are kept." : "Your keys are kept. The camera is off, so his face stays as it was.");
    }

    void EndAct()
    {
        double to = Math.Min(TakeTime, only?.to ?? voice.Seconds); double end = only?.to ?? to; bool some = only != null; acting = false; only = null; var seen = faces; faces = null;
        if (to <= actFrom) { cues.list = planWas; if (undo.Count > 0) undo.Pop(); Replan(); if (some) Note("Stopped before the part. Nothing changed."); return; }
        cues.list.AddRange(planWas.Where(c => c.at >= to && c.at < end && !cues.list.Contains(c))); // stopped early: the rest of the part stays as planned
        if (seen != null && seen.Any(f => f.r.scores != null))
        {
            var all = film?.All() ?? new List<Reading>(); var calm = film?.Rest ?? rest; var part = FaceVideo.Grid(seen, actFrom, to); int at = FaceVideo.Slot(actFrom);
            while (all.Count < at + part.Count) all.Add(new Reading());
            for (int i = 0; i < part.Count; i++) if (part[i].scores != null) all[at + i] = Fit(part[i], calm); // not in view: what was there stays
            film = new FaceVideo(all, calm); filmTold = true; SaveFace();
        }
        else if (undo.Count > 0 && undo.Peek().text == cues.Write()) { undo.Pop(); return; } // nothing happened
        else if (undo.Count > 0) { var u = undo.Pop(); undo.Push((u.text, null, false)); }
        cues.Sort(); if (some) { Splice.Restore(cues.list, Splice.StateAt(planWas, to), to); cues.Sort(); }
        SaveCues(); Note("Kept. Play it to look, act along again from any point, or press Undo.");
    }

    void SaveFace() // after acting, or after Undo
    {
        try { if (film is { Own: true }) film.Save(FaceFile); else File.Delete(FaceFile); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Note("Your face could not be saved: " + e.Message); }
    }

    // ---------- only the voice ----------
    BinaryWriter spoken; string spokenAs; long spokenLength;
    void Dictate()
    {
        if (spoken != null) { if (EndDictate() is { } file) { voicesAt = -1e9; Read(file); } return; }
        if (!Idle) return;
        if (mic == null) { Note("No microphone. Plug one in, or pick it in Setup."); return; }
        Hush(); Curtain(); spokenLength = 0; trying = null;
        try { Directory.CreateDirectory(VoiceFolder); spokenAs = Path.Combine(VoiceFolder, "voice_" + DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss", System.Globalization.CultureInfo.InvariantCulture)); spoken = new BinaryWriter(File.Create(spokenAs + ".part")); Recorder.WavHead(spoken, 0); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { spoken?.Dispose(); spoken = null; Note("Cannot save your voice: " + e.Message); return; }
        micRead = MicAt; startedAt = Now;
    }
    string EndDictate()
    {
        if (spokenLength == 0) { spoken.Dispose(); spoken = null; File.Delete(spokenAs + ".part"); Note("No sound came from the microphone, so nothing was saved."); return null; }
        try { using (spoken) try { Recorder.WavHead(spoken, spokenLength * 2); } catch (IOException) { } // full disk: ffmpeg reads it without the length too
            File.Move(spokenAs + ".part", spokenAs + ".wav"); Say("saved " + spokenAs + ".wav"); return spokenAs + ".wav"; }
        catch (IOException e) { Note($"Your voice is in {Path.GetFileName(spokenAs)}.part: {e.Message}"); return null; }
        finally { spoken = null; }
    }
    void Dictated(float[] buf, int n)
    {
        try { for (int i = 0; i < n; i++) spoken.Write((short)(Math.Clamp(buf[i], -1f, 1f) * 32767)); spokenLength += n; }
        catch (IOException) { EndDictate(); voicesAt = -1e9; Note("Recording stopped. Is the disk full? What you said so far is in the list."); }
    }

    // ---------- does the microphone work? ----------
    const float SILENCE = 0.0002f; // -74 dB: less than the hiss of a microphone that works
    double heardAt; string otherMic; int hops; // the last sound; tried because the first one is silent
    bool Silent => mic != null && Now - Math.Max(heardAt, micAt) > 2500;
    bool Dead => mic != null && Now - Math.Max(heardAt, micAt) > 6000; // some microphones send nothing at all while you are quiet: do not leave them too fast
    void FindMic() // you never picked one, and this one is dead: listen to the next
    {
        if (set.mic != "" || !Dead || !Idle || Talking || trying != null || hops >= mics.Length) return;
        hops++; otherMic = mics[(Array.IndexOf(mics, micName) + 1) % mics.Length]; OpenMic();
        if (hops < mics.Length) Note("That microphone was silent. Now listening to " + micName + "."); else Note("No microphone gives any sound. Is it muted?");
    }

    float[] trying; int tried;
    void TryMic() { if (mic == null || !Idle || Talking) return; trying = new float[Recorder.RATE * 3]; tried = 0; Note("Say something..."); }
    void Tried(float[] buf, int n)
    {
        n = Math.Min(n, trying.Length - tried); Array.Copy(buf, 0, trying, tried, n); tried += n; if (tried < trying.Length) return;
        float top = trying.Max(v => Math.Abs(v)); var c = AudioClip.Create("try", trying.Length, 1, Recorder.RATE, false); c.SetData(trying, 0); beeper.PlayOneShot(c); Destroy(c, 6); trying = null;
        Note(top < 0.003f ? "I hear nothing. Pick another microphone in Setup." : top < 0.05f ? "Playing it back. It is very quiet: go closer, or turn the microphone up in Windows." : top > 0.98f ? "Playing it back. It is too loud: go back a little." : "Playing it back. This is how you sound."); Say(FormattableString.Invariant($"mic test {top:0.000}"));
    }
}
