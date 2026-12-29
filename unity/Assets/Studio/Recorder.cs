// Pictures + voice -> one video file. ffmpeg (a free program) does the packing.
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using Unity.Collections;

public class Recorder
{
    public const int FPS = 30, RATE = 48000;
    readonly Process ffmpeg;
    readonly BlockingCollection<(byte[] data, int times)> queue = new(60); // about 2 seconds; then drawing waits for the disk
    readonly ConcurrentBag<byte[]> spare = new();
    readonly Task writer;
    readonly BinaryWriter wav;
    readonly string part, voice, file;
    readonly bool clear, webm;
    readonly StringBuilder log = new();
    long samples;
    public bool Heard => samples > 0; public string Keep; public string Name => Path.GetFileNameWithoutExtension(file); // where the voice alone goes, if anywhere
    public int Asked, Sent; // frames asked for; frames handed over
    public string Error { get; private set; }

    static Process Run(string args, StringBuilder log)
    {
        var p = new Process { StartInfo = new ProcessStartInfo("ffmpeg", "-hide_banner -loglevel error -y " + args) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = true, RedirectStandardError = true } };
        p.ErrorDataReceived += (_, e) => { if (e.Data != null) lock (log) log.AppendLine(e.Data); };
        p.Start(); p.BeginErrorReadLine();
        return p;
    }

    // clear = see-through background: big .mov files that video editors read. Otherwise normal .mp4. webm = a small see-through .webm as well, which Unity can read.
    public Recorder(string folder, int w, int h, bool clear, bool webm = false, string start = "avatar_")
    {
        Directory.CreateDirectory(folder);
        this.clear = clear; this.webm = clear && webm;
        string stem = Path.Combine(folder, start + DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss", CultureInfo.InvariantCulture)), name = stem;
        for (int i = 2; Directory.GetFiles(folder, Path.GetFileName(name) + ".*").Length > 0; i++) name = stem + "_" + i; // two takes in one second: never replace the first
        file = name + (clear ? ".mov" : ".mp4"); part = name + ".part.mkv"; voice = name + ".part.wav";
        string codec = clear ? "-c:v prores_ks -profile:v 4444 -pix_fmt yuva444p10le -qscale:v 9"
            : "-vf scale=out_color_matrix=bt709:out_range=tv -c:v libx264 -preset veryfast -crf 16 -pix_fmt yuv420p -colorspace bt709 -color_primaries bt709 -color_trc bt709";
        wav = new BinaryWriter(File.Create(voice)); WavHead(wav, 0);
        try { ffmpeg = Run($"-f rawvideo -pix_fmt rgba -s {w}x{h} -r {FPS} -i - {codec} \"{part}\"", log); }
        catch { wav.Dispose(); File.Delete(voice); throw; }
        writer = Task.Run(() =>
        {
            var pipe = ffmpeg.StandardInput.BaseStream;
            foreach (var (data, times) in queue.GetConsumingEnumerable())
            {
                try { if (Error == null) for (int i = 0; i < times; i++) pipe.Write(data, 0, data.Length); }
                catch (Exception e) when (e is IOException or ObjectDisposedException) { Error = "ffmpeg stopped"; } // disk full, or a bad setup
                spare.Add(data);
            }
        });
    }

    // One picture, shown for `times` frames.
    public void Frame(NativeArray<byte> pixels, int times)
    {
        if (!spare.TryTake(out var data) || data.Length != pixels.Length) data = new byte[pixels.Length];
        pixels.CopyTo(data);
        queue.Add((data, times));
        Sent += times;
    }

    public void Sound(float[] mono, int count)
    {
        try { for (int i = 0; i < count; i++) wav.Write((short)(Math.Clamp(mono[i], -1f, 1f) * 32767)); samples += count; }
        catch (IOException e) { Error ??= e.Message; } // disk full
    }

    // The microphone fell behind (unplugged, or the app stood still): silence for the missing part, so what comes later stays with the lips.
    public void CatchUp(double sec) { long gap = (long)(sec * RATE) - samples; if (gap > RATE / 2) Sound(new float[gap], (int)gap); }

    // A sound effect, `at` seconds into the video. Mixed in at the end, so the voice delay does not move it.
    readonly List<(double at, float[] sound, float loud)> effects = new();
    public void Effect(double at, float[] sound, float loud) => effects.Add((at, sound, loud));

    void MixEffects(double delay)
    {
        wav.Flush();
        long need = (long)Sent * RATE / FPS;
        if (samples < need) { wav.BaseStream.SetLength(44 + need * 2); samples = need; } // no mic: silence
        foreach (var (at, sound, loud) in effects)
        {
            long from = (long)((at - delay) * RATE); int skip = (int)Math.Max(0, -from); from += skip;
            int n = (int)Math.Min(sound.Length - skip, samples - from);
            if (n <= 0) continue;
            var b = new byte[n * 2];
            wav.BaseStream.Position = 44 + from * 2;
            for (int got = 0, k; got < b.Length && (k = wav.BaseStream.Read(b, got, b.Length - got)) > 0;) got += k;
            for (int i = 0; i < n; i++) { int v = Math.Clamp(BitConverter.ToInt16(b, i * 2) + (int)(sound[skip + i] * loud * 32767), -32768, 32767); b[i * 2] = (byte)v; b[i * 2 + 1] = (byte)(v >> 8); }
            wav.BaseStream.Position = 44 + from * 2; wav.BaseStream.Write(b, 0, b.Length);
        }
    }

    public static void WavHead(BinaryWriter wav, long bytes)
    {
        wav.Seek(0, SeekOrigin.Begin);
        wav.Write(Encoding.ASCII.GetBytes("RIFF")); wav.Write((uint)(36 + bytes)); wav.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
        wav.Write(16); wav.Write((short)1); wav.Write((short)1); wav.Write(RATE); wav.Write(RATE * 2); wav.Write((short)2); wav.Write((short)16);
        wav.Write(Encoding.ASCII.GetBytes("data")); wav.Write((uint)bytes);
    }

    // Avatar trails the face a little; delayMs holds the voice back to match. Returns the finished file.
    public Task<string> Stop(double delayMs) => Task.Run(() =>
    {
        queue.CompleteAdding();
        writer.Wait();
        try { ffmpeg.StandardInput.Close(); } catch (IOException) { }
        ffmpeg.WaitForExit();
        if (Sent == 0) { wav.Dispose(); File.Delete(part); File.Delete(voice); throw new Exception("That take was too short. Nothing was saved."); }
        if (Keep != null) try { WavHead(wav, samples * 2); wav.Flush(); wav.BaseStream.Position = 0; using var copy = File.Create(Keep); wav.BaseStream.CopyTo(copy); } catch (IOException e) { lock (log) log.AppendLine(e.Message); } // your voice alone, before the sounds are mixed in
        MixEffects(delayMs / 1000); WavHead(wav, samples * 2); wav.Dispose();
        if (Error != null || ffmpeg.ExitCode != 0) throw new Exception($"The video broke off, is the disk full? What there is stays in {Path.GetFileName(part)} and {Path.GetFileName(voice)}. {log}");
        string sound = $"-itsoffset {(delayMs / 1000).ToString(CultureInfo.InvariantCulture)} -i \"{voice}\" -map 0:v -map 1:a {(clear ? "-c:a pcm_s16le" : "-c:a aac -b:a 192k")} -shortest";
        using var join = Run($"-i \"{part}\" {sound} -c:v copy {(clear ? "" : "-movflags +faststart")} \"{file}\"", log);
        join.WaitForExit();
        if (join.ExitCode != 0) throw new Exception($"Joining picture and voice failed. The raw take is kept: {part}. {log}");
        File.Delete(part); File.Delete(voice);
        if (!webm) return file;
        string small = Path.ChangeExtension(file, ".webm"), half = Path.ChangeExtension(file, ".part.webm");
        using var again = Run($"-i \"{file}\" -c:v libvpx -pix_fmt yuva420p -auto-alt-ref 0 -b:v 12M -crf 8 -deadline good -cpu-used 4 -threads 8 -c:a libvorbis \"{half}\"", log);
        again.WaitForExit();
        if (again.ExitCode != 0) throw new Exception($"Saved {Path.GetFileName(file)}, but the WebM did not work: {log}");
        File.Move(half, small);
        return file + " and .webm";
    });
}
