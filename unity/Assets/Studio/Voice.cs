// A voice file -> mouth shapes over time (visemes). ffmpeg reads any audio or video file; Rhubarb Lip Sync hears which sound comes when.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;

public class Voice
{
    public string name;
    public float[] samples; // mono, Recorder.RATE per second
    public List<(double at, char shape)> cues;
    public List<(double at, string word)> words = new(); // English only
    public List<(double from, double to)> spans = new();
    public double Seconds => (double)samples.Length / Recorder.RATE;

    public static readonly string[] KINDS = { ".wav", ".mp3", ".m4a", ".ogg", ".flac", ".aac", ".wma", ".opus", ".mp4", ".mov", ".mkv", ".webm" };

    // Rhubarb's letters: how far open, how round, how wide, teeth shown, tongue up. All 0..1.
    public static readonly Dictionary<char, (double open, double round, double wide, double teeth, double tongue)> SHAPES = new()
    {
        ['X'] = (0, 0, 0, 0, 0), ['A'] = (0, 0, 0, 0, 0),    // rest; lips pressed: m b p
        ['B'] = (0.2, 0, 0.6, 1, 0),                         // teeth together: ee s t k
        ['C'] = (0.5, 0, 0.35, 0.1, 0),                      // eh, a as in bat
        ['D'] = (0.95, 0, 0.1, 0, 0),                        // ah
        ['E'] = (0.5, 0.55, 0, 0, 0),                        // off, bird
        ['F'] = (0.3, 1, 0, 0, 0),                           // oo, w
        ['G'] = (0.14, 0, 0.1, 1, 0),                        // f v: teeth on the lip
        ['H'] = (0.55, 0, 0.2, 0, 1),                        // l
    };

    public static List<(double, char)> Parse(string tsv)
    {
        var list = new List<(double, char)>();
        foreach (var line in tsv.Split('\n')) { var p = line.Trim().Split('\t'); if (p.Length == 2) list.Add((double.Parse(p[0], CultureInfo.InvariantCulture), p[1][0])); }
        return list;
    }

    public void Speak(double t, Face f)
    {
        int lo = 0, hi = cues.Count; // last cue that has begun
        while (lo < hi) { int m = (lo + hi) / 2; if (cues[m].at <= t) lo = m + 1; else hi = m; }
        (f.open, f.round, f.wide, f.teeth, f.tongue) = SHAPES[lo > 0 && t < Seconds ? cues[lo - 1].shape : 'X'];
    }

    public double Loud(double t) // 0..1
    {
        int a = (int)(t * Recorder.RATE), n = Recorder.RATE / 25; double sum = 0;
        for (int i = Math.Max(0, a - n); i < Math.Min(samples.Length, a + n); i++) sum += samples[i] * samples[i];
        return Math.Min(1, Math.Sqrt(sum / (2 * n)) * 5);
    }

    [StructLayout(LayoutKind.Sequential)] struct Power { public uint version, control, state; } // Windows: PROCESS_POWER_THROTTLING_STATE
    [DllImport("kernel32.dll")] static extern bool SetProcessInformation(IntPtr process, int kind, ref Power value, int size);

    public class NoFfmpeg : Exception { public NoFfmpeg() : base("ffmpeg is missing. Install it (winget install Gyan.FFmpeg), then restart.") { } }

    public static string Run(string exe, string args)
    {
        using var p = new Process { StartInfo = new ProcessStartInfo(exe, args) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardError = true } };
        try { p.Start(); } catch (System.ComponentModel.Win32Exception) when (exe == "ffmpeg") { throw new NoFfmpeg(); }
        var full = new Power { version = 1, control = 1 }; SetProcessInformation(p.Handle, 4, ref full, 12); // full speed: else Windows treats it as background work, 3 times slower. If this fails it is only slow
        string said = p.StandardError.ReadToEnd(); p.WaitForExit();
        if (p.ExitCode != 0) throw new Exception(said.Trim() == "" ? Path.GetFileName(exe) + " failed" : said.Trim());
        return said;
    }

    static float[] Wav(string file, string wav) // any sound or video file -> wav, and its samples
    {
        try { Run("ffmpeg", $"-hide_banner -loglevel error -y -i \"{file}\" -vn -ac 1 -ar {Recorder.RATE} -c:a pcm_s16le -map_metadata -1 -fflags +bitexact \"{wav}\""); }
        catch (Exception e) when (e is not NoFfmpeg) { throw new Exception("No sound could be read from " + Path.GetFileName(file) + ". Try another file.", e); }
        var bytes = File.ReadAllBytes(wav);
        int head = 12; while (Encoding.ASCII.GetString(bytes, head, 4) != "data") head += 8 + BitConverter.ToInt32(bytes, head + 4); // skip to the sound itself
        head += 8;
        var sound = new float[(bytes.Length - head) / 2];
        for (int i = 0; i < sound.Length; i++) sound[i] = BitConverter.ToInt16(bytes, head + i * 2) / 32768f;
        return sound;
    }
    public static float[] Sound(string file)
    {
        string wav = Path.Combine(Path.GetTempPath(), "avatar_sound_" + Guid.NewGuid().ToString("N") + ".wav");
        try { return Wav(file, wav); } finally { File.Delete(wav); }
    }

    public static void Sweep() => Task.Run(() => // left behind when the app was closed while reading
    {
        foreach (var d in Directory.GetDirectories(Path.GetTempPath(), "avatar_voice_*")) try { if (DateTime.UtcNow - Directory.GetLastWriteTimeUtc(d) > TimeSpan.FromDays(1)) Directory.Delete(d, true); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    });

    // A .txt with the same name and the spoken words makes the lips more exact.
    public static Task<Voice> Load(string file, string assets, bool english) => Task.Run(() =>
    {
        string rhubarb = Path.Combine(assets, "rhubarb", "rhubarb.exe"), temp = Path.Combine(Path.GetTempPath(), "avatar_voice_" + Guid.NewGuid().ToString("N"));
        if (!File.Exists(rhubarb)) throw new Exception("Lip sync is missing. Run unity/setup.py, then build again.");
        Directory.CreateDirectory(temp);
        try
        {
            string wav = Path.Combine(temp, "v.wav"), tsv = Path.Combine(temp, "v.tsv"), log = Path.Combine(temp, "v.log"), words = Path.ChangeExtension(file, ".txt"), hint = "";
            var sound = Wav(file, wav);
            if (File.Exists(words) && File.ReadAllText(words).Trim() is { Length: > 0 } said) { File.WriteAllText(Path.Combine(temp, "v.txt"), said); // as UTF-8: Rhubarb refuses anything else
                hint = $"-d \"{Path.Combine(temp, "v.txt")}\" "; }
            Run(rhubarb, $"-q -r {(english ? "pocketSphinx" : "phonetic")} -f tsv --extendedShapes GHX --logLevel debug --logFile \"{log}\" {hint}-o \"{tsv}\" \"{wav}\"");
            var cues = Parse(File.ReadAllText(tsv));
            return new Voice { name = Path.GetFileName(file), samples = sound, cues = cues, words = Gestures.Words(File.ReadAllText(log)), spans = Gestures.Spans(cues, (double)sound.Length / Recorder.RATE) };
        }
        finally { Directory.Delete(temp, true); }
    });
}
