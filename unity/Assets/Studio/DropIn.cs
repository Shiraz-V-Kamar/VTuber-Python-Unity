// Videos dragged from a Windows folder into the app. Over the timeline: they begin where you let go. With no recording open, he speaks the sound of the video.
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

public static class DropFiles
{
    public static readonly ConcurrentQueue<(string[] files, Vector2 at)> Got = new(); // at: pixels from the top left of the window
    const uint WM_DROPFILES = 0x233;
    delegate IntPtr Hook(int code, IntPtr w, IntPtr l);
    [StructLayout(LayoutKind.Sequential)] struct Point { public int x, y; }
    [StructLayout(LayoutKind.Sequential)] struct Msg { public IntPtr window; public uint message; public IntPtr w, l; public uint time; public Point at; }
    [DllImport("user32.dll")] static extern IntPtr SetWindowsHookEx(int kind, Hook call, IntPtr module, uint thread);
    [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr hook);
    [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr hook, int code, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] static extern bool ChangeWindowMessageFilterEx(IntPtr window, uint message, uint what, IntPtr nothing);
    [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
    delegate bool Each(IntPtr window, IntPtr l);
    [DllImport("user32.dll")] static extern bool EnumThreadWindows(uint thread, Each call, IntPtr l);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassNameW(IntPtr window, StringBuilder name, int most);
    [DllImport("shell32.dll")] static extern void DragAcceptFiles(IntPtr window, bool yes);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern uint DragQueryFileW(IntPtr drop, uint n, StringBuilder name, uint most);
    [DllImport("shell32.dll")] static extern bool DragQueryPoint(IntPtr drop, out Point at);
    [DllImport("shell32.dll")] static extern void DragFinish(IntPtr drop);
    static IntPtr hook, window; static readonly Hook kept = Heard; // kept: or it is thrown away while Windows still calls it

    public static void Start()
    {
        if (Application.isEditor || hook != IntPtr.Zero) return; uint me = GetCurrentThreadId();
        EnumThreadWindows(me, Look, IntPtr.Zero); if (window == IntPtr.Zero) return;
        foreach (uint m in new uint[] { WM_DROPFILES, 0x4A, 0x49 }) ChangeWindowMessageFilterEx(window, m, 1, IntPtr.Zero); // also when the app runs as administrator
        hook = SetWindowsHookEx(3, kept, IntPtr.Zero, me); DragAcceptFiles(window, true);
    }
    public static void Stop() { if (hook == IntPtr.Zero) return; DragAcceptFiles(window, false); UnhookWindowsHookEx(hook); hook = window = IntPtr.Zero; }

    [AOT.MonoPInvokeCallback(typeof(Each))] static bool Look(IntPtr w, IntPtr l) { var s = new StringBuilder(64); GetClassNameW(w, s, 64); if (s.ToString() != "UnityWndClass") return true; window = w; return false; }
    [AOT.MonoPInvokeCallback(typeof(Hook))]
    static IntPtr Heard(int code, IntPtr w, IntPtr l)
    {
        try
        {
            if (code == 0 && w == (IntPtr)1 && Marshal.PtrToStructure<Msg>(l) is { message: WM_DROPFILES } m) // 1: it is taken from the queue now, so it counts once
            {
                var files = new string[DragQueryFileW(m.w, uint.MaxValue, null, 0)];
                for (uint i = 0; i < files.Length; i++) { var s = new StringBuilder((int)DragQueryFileW(m.w, i, null, 0) + 1); DragQueryFileW(m.w, i, s, (uint)s.Capacity); files[i] = s.ToString(); }
                DragQueryPoint(m.w, out var at); DragFinish(m.w); if (files.Length > 0) Got.Enqueue((files, new Vector2(at.x, at.y)));
            }
        }
        catch (Exception e) { Debug.LogException(e); } // never into Windows
        return CallNextHookEx(hook, code, w, l);
    }
}

public partial class Studio
{
    Rect lanesAt; float guiScale = 1; // the timeline on screen
    class Coming { public Task<string> copy; public string name; public ClipFile file; public double at; public string voice; } // at: NaN = right after the one before; voice: null = there was no recording
    readonly List<Coming> coming = new(); // one after the other, in the order they were dropped
    string unread = ""; // which of the dropped files did not work, and why
    (string voice, List<Cue> cues) seed; // what a fresh recording begins with

    void Dropped()
    {
        while (DropFiles.Got.TryDequeue(out var got)) Drop(got.files, got.at / guiScale);
        if (coming.Count == 0) return; void Off(Coming x, string why)
        {
            int i = coming.IndexOf(x); if (i + 1 < coming.Count && double.IsNaN(coming[i + 1].at)) coming[i + 1].at = x.at; // the next one takes its place
            coming.RemoveAt(i); unread += why + " "; Note(unread); if (coming.Count == 0) unread = "";
        }
        foreach (var x in coming.ToList())
        {
            if (!x.copy.IsCompleted) continue;
            if (x.copy.IsFaulted) { Off(x, "The video could not be copied: " + x.copy.Exception.InnerException.Message); continue; }
            if (x.file == null) { x.name = x.copy.Result; clipsAt = -1e9; x.file = FileOf(x.name); if (x.file == null) { Off(x, "The video could not be found again."); continue; } }
            if (x.file.Done && !x.file.Ok) Off(x, $"{x.name}: {x.file.error}");
        }
        var busy = coming.Find(x => x.file is not { Done: true }); if (busy != null) { if (Now > noteUntil - 1000) Note($"{busy.name ?? "Your video"} is being prepared..."); return; }
        if (coming.Count == 0 || recorder != null || saving != null || reading != null || spoken != null || acting || saying || Talking) return; // it waits until you are done
        var all = coming.ToList(); coming.Clear(); string bad = unread; unread = ""; if (all.All(x => x.voice == null) && voice == null) { FromFilms(all, bad); return; }
        if (voice == null || all.Any(x => x.voice != null && x.voice != voiceFile)) { Note("Another recording was opened meanwhile. Drop the video again."); return; }
        double at = all[0].at, end = at; foreach (var x in all) { if (!double.IsNaN(x.at)) end = x.at; if (end > voice.Seconds - 0.1) end = Math.Max(0, voice.Seconds - 0.1); PutClip(x.name, end); end += x.file.seconds; }
        Note(bad + (end > voice.Seconds + 0.55 ? "It is on the timeline. It is longer than your recording: the end is cut off there." : "It is on the timeline. Drag the block to move it, its ends to cut it.")); Say("dropped is on the timeline");
    }
    void Drop(string[] files, Vector2 at)
    {
        var films = files.Where(f => ClipFile.KINDS.Contains(Path.GetExtension(f).ToLowerInvariant())).ToArray(); Say($"dropped {files.Length} files, {films.Length} videos, at {at.x:0} {at.y:0}");
        if (films.Length == 0) { Note("That is not a video. Drop MP4, MOV, MKV, WebM or GIF files here."); return; }
        if (!set.small && voice == null) { Note("Open a recording first."); return; }
        double t = lanesAt.width > 0 && lanesAt.Contains(at) ? Mathf.Clamp((at.x - lanesAt.x + along.x) / wide, 0, voice == null ? 0 : (float)voice.Seconds) : cursor; bool fresh = voice == null && reading == null; string into = ClipFolder;
        for (int i = 0; i < films.Length; i++) { string f = films[i]; coming.Add(new Coming { copy = Task.Run(() => TakeIn(f, into)), at = i == 0 ? t : double.NaN, voice = fresh ? null : voiceFile }); }
        Note(films.Length == 1 ? "Your video is being copied..." : $"{films.Length} videos are being copied...");
    }
    static string TakeIn(string file, string into) // a copy in the clips folder; the same one is not copied twice
    {
        Directory.CreateDirectory(into); string stem = Path.GetFileNameWithoutExtension(file).Replace('"', ' '), kind = Path.GetExtension(file); long size = new FileInfo(file).Length;
        for (int n = 1; ; n++)
        {
            string to = Path.Combine(into, stem + (n > 1 ? $" {n}" : "") + kind); if (string.Equals(Path.GetFullPath(to), Path.GetFullPath(file), StringComparison.OrdinalIgnoreCase)) return Path.GetFileName(to).ToLowerInvariant();
            if (File.Exists(to)) { if (new FileInfo(to).Length == size && File.GetLastWriteTimeUtc(to) == File.GetLastWriteTimeUtc(file)) return Path.GetFileName(to).ToLowerInvariant(); continue; }
            string half = to + ".part"; File.Copy(file, half, true); File.Move(half, to); return Path.GetFileName(to).ToLowerInvariant();
        }
    }
    void PutClip(string name, double at) // he makes room for it, unless you already said how it should look
    {
        var made = new Cue { at = at, kind = "video", what = new ClipKey { file = name }.Write() };
        Change(() => { if (!cues.Has("layout") && !cues.Has("video")) cues.list.Add(new Cue { at = at, kind = "layout", what = "explain" }); cues.list.Add(made); }); chosen = made; typed = null; Go(at);
    }
    void FromFilms(List<Coming> all, string bad) // no recording yet: the sound of the videos becomes the voice
    {
        try
        {
            Directory.CreateDirectory(VoiceFolder); string stem = Path.Combine(VoiceFolder, Path.GetFileNameWithoutExtension(all[0].name)), to = stem; for (int n = 2; Voice.KINDS.Any(k => File.Exists(to + k)); n++) to = $"{stem} {n}"; to += ".wav";
            var made = new List<Cue> { new() { at = 0, kind = "layout", what = "explain" } }; double at = 0; string half = to + ".part";
            using (var w = new BinaryWriter(File.Create(half)))
            {
                Recorder.WavHead(w, all.Sum(x => (long)(x.file.seconds * Recorder.RATE)) * 2);
                foreach (var x in all) { made.Add(new Cue { at = at, kind = "video", what = new ClipKey { file = x.name, sound = 0 }.Write() }); long n = (long)(x.file.seconds * Recorder.RATE); at += n / (double)Recorder.RATE; for (long i = 0; i < n; i++) w.Write((short)(i < x.file.sound.Length ? Mathf.Clamp(x.file.sound[i], -1, 1) * 32767 : 0)); }
            }
            File.Move(half, to); seed = (to, made); voicesAt = -1e9; Read(to); Note(bad + "He will speak the sound of your video. One moment: his mouth is being matched to it.");
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Note("The sound could not be saved: " + e.Message); }
    }
}
