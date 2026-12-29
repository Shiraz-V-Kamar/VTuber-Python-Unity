// Plays the app's sound on the speakers or headphones you picked. Unity itself can only use the Windows default, so this takes the finished mix and gives it to the other device.
using System;
using System.Runtime.InteropServices;
using UnityEngine;

public class SoundOut : MonoBehaviour // on the object with the AudioListener
{
    [StructLayout(LayoutKind.Sequential, Pack = 1)] struct Format { public ushort tag, channels; public uint rate, bytes; public ushort block, bits, extra; }
    [StructLayout(LayoutKind.Sequential)] struct Header { public IntPtr data; public uint length, recorded; public IntPtr user; public uint flags, loops; public IntPtr next, reserved; }
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode, Pack = 1)] struct Caps { public ushort maker, product; public uint version; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string name; public uint formats; public ushort channels, reserved; public uint support; }
    [DllImport("winmm.dll")] public static extern uint waveInGetNumDevs(); // how many microphones Windows has now
    [DllImport("winmm.dll")] static extern uint waveOutGetNumDevs();
    [DllImport("winmm.dll", CharSet = CharSet.Unicode)] static extern uint waveOutGetDevCapsW(UIntPtr id, out Caps caps, int size);
    [DllImport("winmm.dll")] static extern uint waveOutOpen(out IntPtr device, uint id, ref Format format, IntPtr call, IntPtr user, uint flags);
    [DllImport("winmm.dll")] static extern uint waveOutPrepareHeader(IntPtr device, IntPtr header, int size);
    [DllImport("winmm.dll")] static extern uint waveOutUnprepareHeader(IntPtr device, IntPtr header, int size);
    [DllImport("winmm.dll")] static extern uint waveOutWrite(IntPtr device, IntPtr header, int size);
    [DllImport("winmm.dll")] static extern uint waveOutReset(IntPtr device);
    [DllImport("winmm.dll")] static extern uint waveOutClose(IntPtr device);

    const int BLOCKS = 8, CUSHION = 2, QUEUED = 16; // cushion: silence first, so a late block makes no crack
    static readonly int SIZE = Marshal.SizeOf<Header>(), FLAGS = (int)Marshal.OffsetOf<Header>("flags");
    readonly object gate = new(); readonly IntPtr[] headers = new IntPtr[BLOCKS]; IntPtr device; short[] samples; int next, lost;

    public string Device { get; private set; } = ""; // "" = the Windows default, Unity plays it itself
    public bool Broken { get { lock (gate) return device != IntPtr.Zero && lost > 40; } } // it takes nothing any more: pulled out

    public static string[] Names() // Windows cuts them at 31 letters
    {
        var names = new string[waveOutGetNumDevs()]; for (uint i = 0; i < names.Length; i++) names[i] = waveOutGetDevCapsW((UIntPtr)i, out var c, Marshal.SizeOf<Caps>()) == 0 ? c.name : ""; return names;
    }

    // The one you picked, also when Windows calls it "2- Name" because it is in another USB port. null = not there.
    public static string Find(string[] names, string want)
    {
        if (string.IsNullOrEmpty(want)) return null; if (Array.IndexOf(names, want) >= 0) return want;
        static string Bare(string n) => System.Text.RegularExpressions.Regex.Replace(n, @"(^|\()\d+- ", "$1"); string bare = Bare(want);
        return Array.Find(names, n => Bare(n) is var b && b.Length > 8 && (b.StartsWith(bare) || bare.StartsWith(b)));
    }

    public bool Use(string name) // false: it is not there or did not open, the default plays
    {
        Close(); if (name == "") return true;
        int at = Array.IndexOf(Names(), name); if (at < 0) return false;
        AudioSettings.GetDSPBufferSize(out int frames, out _); int rate = AudioSettings.outputSampleRate;
        var f = new Format { tag = 1, channels = 2, rate = (uint)rate, bytes = (uint)rate * 4, block = 4, bits = 16 };
        if (waveOutOpen(out var d, (uint)at, ref f, IntPtr.Zero, IntPtr.Zero, 0) != 0) return false;
        for (int i = 0; i < BLOCKS; i++) { headers[i] = Marshal.AllocHGlobal(SIZE); Marshal.StructureToPtr(new Header { data = Marshal.AllocHGlobal(frames * 4), length = (uint)frames * 4 }, headers[i], false); waveOutPrepareHeader(d, headers[i], SIZE); }
        lock (gate) { samples = new short[frames * 2]; next = lost = 0; device = d; } Device = name; return true;
    }

    void Close()
    {
        IntPtr d; lock (gate) { d = device; device = IntPtr.Zero; } Device = ""; if (d == IntPtr.Zero) return;
        waveOutReset(d); foreach (var h in headers) { waveOutUnprepareHeader(d, h, SIZE); Marshal.FreeHGlobal(Marshal.ReadIntPtr(h)); Marshal.FreeHGlobal(h); } waveOutClose(d);
    }
    void OnDestroy() => Close();

    bool Free(int i) => (Marshal.ReadInt32(headers[i], FLAGS) & QUEUED) == 0;
    void Send() { if (waveOutWrite(device, headers[next], SIZE) == 0) lost = 0; else lost++; next = (next + 1) % BLOCKS; }

    void OnAudioFilterRead(float[] data, int channels) // Unity's sound thread, about 47 times a second
    {
        lock (gate)
        {
            if (device == IntPtr.Zero) return;
            int n = Math.Min(data.Length / channels, samples.Length / 2); bool idle = true; for (int i = 0; i < BLOCKS; i++) idle &= Free(i);
            if (idle) { Array.Clear(samples, 0, samples.Length); for (int i = 0; i < CUSHION; i++) { Marshal.Copy(samples, 0, Marshal.ReadIntPtr(headers[next]), samples.Length); Send(); } }
            if (Free(next))
            {
                for (int i = 0; i < n; i++) for (int c = 0; c < 2; c++) samples[i * 2 + c] = (short)(Mathf.Clamp(data[i * channels + Math.Min(c, channels - 1)], -1, 1) * 32767);
                Marshal.Copy(samples, 0, Marshal.ReadIntPtr(headers[next]), samples.Length); Send();
            }
            else lost++; // full: this device is a little slower, leave one block out
            Array.Clear(data, 0, data.Length); // silent on the default device
        }
    }
}
