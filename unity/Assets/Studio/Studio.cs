// The whole app: camera -> tracking -> character -> screen and video file. Open Studio.unity and press Play.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Video;
using static Mapping;

public partial class Studio : MonoBehaviour
{
    // ---------- settings, kept after a restart ----------
    [Serializable]
    class Settings
    {
        public bool hands = true, signs = true, auto = false, mirror = true;
        public float amount = 1, zoom = 1, strength = 1.2f, delay = 80;
        public string draws = "", accent = "ff2b40", plain = "3a4a63", camera = "", mic = "", background = "room";
        public bool webm = true, foreign, tall, small = true, react = true, moves = true; // small: the blocky character
        public bool headset, headband;
        public float lasts = 60; // social battery, seconds of talking
        public Gear worn = new(), extra = new(); // extra: blocky's own hood, horns and halo
        public string name = "Your name", line = "What this video is about", shout = "BAM", mask = "", clan = "leaf", says = "Hello there!\nType your own words in the panel.";
        public int tab; public bool gestures = true, strip = true; public int lively = 1; // 0 calm, 1 normal, 2 lively
        public bool hear = true, noises = true; public float loud = 0.6f;
    }
    Settings set = new();
    void Keep() { if (clip == null) PlayerPrefs.SetString("studio", JsonUtility.ToJson(set)); }

    static readonly Dictionary<char, string> TOGGLES = new() { ['m'] = "mask", ['v'] = "goggles", ['h'] = "hood", ['n'] = "horns", ['o'] = "halo" };
    static readonly Dictionary<char, string> SHOTS = new() { ['q'] = "lightning", ['w'] = "glitch", ['e'] = "burst", ['r'] = "punch" };
    static readonly Dictionary<string, string[]> SIGNS = new() { ["fist"] = new[] { "burst", "punch" }, ["palm"] = new[] { "lightning" }, ["peace"] = new[] { "hearts" } }; // hand sign -> effects

    static readonly Dictionary<string, string> SMALL_SIGNS = new() { ["fist"] = "fire", ["palm"] = "confetti", ["peace"] = "stars" }; // hand sign -> particle effect
    static readonly Dictionary<string, string> REACTS = new() { ["joy"] = "cheer", ["shock"] = "shock", ["rage"] = "angry" }; // your face -> pose
    static readonly Dictionary<string, string> MOOD_PARTICLES = new() { ["joy"] = "stars", ["love"] = "hearts", ["sad"] = "rain" };

    readonly Blocky blocky = new();
    Particles particles;
    double reactedAt = double.NegativeInfinity, swingAt; bool swings, deskByCode; // mood swings: a new mood every few seconds
    Pen pen;
    RenderTexture canvas, shown, export, over, mixed, close; // close: his eyes, for the cut-in; over: the pop-ups; mixed: picture + pop-ups
    Material post;
    readonly Vector4[] strips = new Vector4[16];
    readonly Effects effects = new();
    readonly Hands hands = new();
    string mood = "calm", wanted = "calm";
    double wantedAt;
    Mood look = Character.MOODS["calm"]; // blended face, eases from mood to mood
    double horn, ring; // horns and halo grow in and out, 0..1
    readonly Face face = new();
    Reading raw = new(), rest = new(); // last camera reading; what "looking straight" is for this person
    double px, py, pz, pside; // smoothed head
    double swayX, swayY, swayVx, swayVy; // hair spring
    double lastSeen = double.NegativeInfinity;
    bool needRest = true;
    Scores scores = new();

    static double Now => Time.realtimeSinceStartupAsDouble * 1000;

    void Awake()
    {
        Application.runInBackground = true; // keep going when another window is in front
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = 60;
        ReadArgs();
        try { if (clip == null) JsonUtility.FromJsonOverwrite(PlayerPrefs.GetString("studio", "{}"), set); } catch (ArgumentException e) { Debug.LogException(e); set = new(); } // damaged settings: start fresh
        set.small |= clip == null; // only the blocky one is offered; the others are still drawn by Character.cs
        var g = set.worn; g.look = Math.Clamp(g.look, 0, 7); g.outfit = Math.Clamp(g.outfit, 0, 7); g.maskOf = Math.Clamp(g.maskOf, 0, 7);
        pen = new Pen();
        post = new Material(Resources.Load<Shader>("Post")); particles = new Particles();
        cards = new Cards(Play); beeper = gameObject.AddComponent<AudioSource>(); LoadSounds();
        try { tracker = new Tracker(Application.streamingAssetsPath); }
        catch (Exception e) { Debug.LogException(e); blocked = "Face tracker did not start: " + e.Message + " Run unity/setup.py first."; }
        OpenCamera(); OpenMic();
    }

    // ---------- drawing ----------
    int W => set.tall ? 1080 : 1920;
    int H => set.tall ? 1920 : 1080;

    void Surfaces()
    {
        if (canvas != null && canvas.width == W && canvas.height == H) return;
        foreach (var old in new[] { canvas, shown, export, over, mixed, close }) if (old != null) old.Release();
        canvas = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 8 };
        close = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
        shown = new RenderTexture(W, H, 0, RenderTextureFormat.ARGB32); export = new RenderTexture(W, H, 0, RenderTextureFormat.ARGB32);
        over = new RenderTexture(W, H, 0, RenderTextureFormat.ARGB32); mixed = new RenderTexture(W, H, 0, RenderTextureFormat.ARGB32);
    }

    static Color Hex(string s) => ColorUtility.TryParseHtmlString("#" + s, out var c) ? c : Color.gray;

    void Frame(double now, double dt)
    {
        bool seen = now - lastSeen < 500; // face lost: drift back to rest
        double t = now / 1000;
        var s = seen ? scores : new Scores();
        double bx = px, by = py, bz = pz, bs = pside, tau = seen ? 0.06 : 0.4;
        double nod = Talking && !seen ? voice.Loud((now - voiceAt) / 1000) : 0, sway = Talking && !seen ? 1 : 0; // only a voice, no actor: some life of its own
        px = Ease(px, seen ? raw.x - rest.x : nod * 0.22 - sway * 0.05, dt, nod > 0 ? 0.12 : tau); py = Ease(py, seen ? raw.y - rest.y : sway * (Math.Sin(t * 0.9) * 0.16 + Math.Sin(t * 2.1) * 0.07), dt, tau);
        pz = Ease(pz, seen ? raw.z - rest.z : sway * Math.Sin(t * 1.3 + 1) * 0.09, dt, tau); pside = Ease(pside, seen ? raw.side - rest.side : 0, dt, tau);
        var to = ToFace(s, set.strength);
        if (Talking) voice.Speak((now - voiceAt) / 1000 + 0.02, to); // a touch early: the mouth needs a moment to get there
        if (!seen) { double q = t % 3.7; to.blinkL = to.blinkR = Clamp(1 - Math.Abs(q - 0.12) / 0.1); } // nobody in view: blink by itself
        Follow(face, to, dt);
        if (Talking && to.open == 0) face.open = Ease(face.open, 0, dt, 0.02); // m, b, p are short: shut the lips fast

        bool led = staged && cues.Has("mood"); // the timeline picks the mood
        if (swings && !led)
        {
            if (now > swingAt) { mood = Character.MOOD_NAMES.Where(m => m != mood && m is not ("void" or "inferno" or "zapped")).OrderBy(_ => UnityEngine.Random.value).First(); swingAt = now + UnityEngine.Random.Range(1800f, 5500f); Say("swings to " + mood); }
        }
        else if (set.auto && !led) // a new mood must hold a moment, so talking does not flicker it
        {
            string m = ReadMood(s, rest.scores ?? new Scores());
            if (m != wanted) { wanted = m; wantedAt = now; }
            if (wanted != mood && now - wantedAt > (wanted == "calm" ? 900 : 300))
            {
                mood = wanted;
                if (set.small && set.react && !(Talking && set.gestures) && REACTS.TryGetValue(mood, out var act) && now - reactedAt > 5000) { blocky.Play(act); reactedAt = now; Say("face plays " + act); }
            }
        }
        Gesture(now, dt);
        look.Follow(Character.MOODS[mood], dt, 0.09);
        var gear = set.worn;
        horn = Ease(horn, gear.horns ? 1 : 0, dt, 0.15); ring = Ease(ring, gear.halo ? 1 : 0, dt, 0.15);

        // Hair lags behind the head, then swings back.
        double st = Math.Min(dt, 1 / 30.0);
        swayVx += -((py - by) * 420 + (pside - bs) * 500 - (pz - bz) * 260) * 9 - (swayX * 90 + swayVx * 9) * st; swayX = Clamp(swayX + swayVx * st, -60, 60);
        swayVy += -(px - bx) * 260 * 9 - (swayY * 90 + swayVy * 9) * st; swayY = Clamp(swayY + swayVy * st, -60, 60);

        if (set.small) { Small(dt, t, seen); return; }

        // Stage units: head centre = 0,0 and 900 units top to bottom at zoom 1.
        Surfaces();
        double punch = effects.Pulse("punch", 0.45), scale = H / 900.0 * set.zoom * (1 + 0.22 * punch * punch);
        double jolt = look.shake * 2.5 + punch * 16 + effects.Pulse("burst", 0.4) * 9, off = Step(dt), cx = W / 2.0 + off, cy = H * 0.42 + lower;
        var box = new Box { w = (W / 2.0 + Math.Abs(off)) / scale, top = -cy / scale, bottom = (H - cy) / scale };
        effects.Update(dt, mood, set.amount, box);
        Color rgb = Hex(set.accent);

        pen.Begin(W, H);
        Backdrop(rgb, t, py, dt, false);
        pen.SetTransform(scale, cx + (UnityEngine.Random.value - 0.5) * jolt * scale, cy + (UnityEngine.Random.value - 0.5) * jolt * scale);
        if (Place == "room" && slid >= 1) effects.Room(pen, box, rgb, t);
        if (mood == "shock") effects.Lines(pen, Clamp(look.wide / 0.3), box, t);
        effects.Draw(pen, false, rgb);
        var (head, body) = Character.Draw(pen, face, look, gear, horn, ring, Clamp(py * 1.1, -0.6, 0.6), Clamp(px, -0.45, 0.45), Clamp(-pz, -0.5, 0.5), Clamp(pside * 12, -2, 2), (swayX, swayY), t, rgb);
        hands.Update(now, dt);
        foreach (var (sign, at) in hands.NewSigns(now)) // read even when switched off, so an old sign cannot fire on switching on
            if (set.signs) { Say("sign " + sign); foreach (var name in SIGNS[sign]) effects.Fire(name, (at.x + head.x, at.y + head.y)); }
        hands.Draw(pen, head, body, Character.Looks[gear.outfit], Character.Looks[gear.look].s[0], rgb, t);
        effects.Draw(pen, true, rgb);
        pen.End(canvas, Clear);
        particles.Draw(canvas, true, scale, cx, cy);
        Finish(t, dt, cx, cy, 150 * scale, 190 * scale);
    }

    Color Clear => set.background == "green" ? Color.green : set.background == "plain" ? Hex(set.plain) : Color.clear;

    // ---------- the place behind him ----------
    string cuedScene, placeNow = "", placeWas; // cued: from the timeline
    double slid = 1; // a new place slides in from the right, 0..1
    string Place => set.background is "green" or "clear" ? null : cuedScene ?? (Scenes.NAMES.Contains(set.background) ? set.background : null); // null: no place; green and see-through always win, you will cut him out

    void Backdrop(Color rgb, double t, double yaw, double dt, bool room) // room false: the others draw their own dark room
    {
        if (Place != placeNow) { slid = placeNow is null or "" || Place == null ? 1 : 0; placeWas = placeNow; placeNow = Place; }
        if (slid < 1)
        {
            slid = Math.Min(1, slid + dt / 0.5);
            Scenes.Draw(pen, placeWas, W, H, rgb, t, yaw, 0);
            double off = W * Math.Pow(1 - slid, 3);
            pen.Save(); pen.SetTransform(1, off, 0); pen.Rect(0, 0, W, H); pen.Clip(); Scenes.Draw(pen, placeNow, W, H, rgb, t, yaw, off); pen.Restore();
        }
        else if (placeNow != null && (room || placeNow != "room")) Scenes.Draw(pen, placeNow, W, H, rgb, t, yaw, 0);
    }

    void Small(double dt, double t, bool seen)
    {
        Surfaces();
        double off = Step(dt);
        hands.Update(Now, dt);
        foreach (var (sign, _) in hands.NewSigns(Now)) if (set.signs) { Say("sign " + sign); Burst(SMALL_SIGNS[sign]); }
        if (set.amount > 0 && MOOD_PARTICLES.TryGetValue(mood, out var fx)) particles.Keep(fx);
        effects.Update(dt, "shock", 0, default); // only the one-shot effects; the soft mood ones do not suit flat art
        blocky.HoodUp = Has("hood", set.extra.hood) || blocky.Drained; blocky.Horned = Has("horns", set.extra.horns); blocky.Haloed = Has("halo", set.extra.halo); blocky.Headset = Has("headset", set.headset) || blocky.Music; blocky.Lasts = set.lasts;
        blocky.Mask = Array.Find(Blocky.MASKS, m => Has(m, set.mask == m && !Blocky.MASKS.Any(o => o != m && wears.TryGetValue(o, out var worn) && worn))); blocky.Headband = Has("headband", set.headband); blocky.Clan = clan ?? set.clan;
        blocky.LookX = cards.Big != null && !set.tall ? stand > 0 ? -1 : 1 : 0; blocky.LookY = cards.Big != null && set.tall ? -1 : 0;
        if (blocky.Travel(dt, stand < 0 ? -1 : 1) is { } door && set.noises) Play(door == "open" ? "whoosh" : "boom", 0.5f);
        if (blocky.OnStage && blocky.Away) blocky.Walk = blocky.DoorSide * (blocky.Place == Blocky.Spot.Stage ? -1 : 1);
        blocky.Update(dt, face, mood, Clamp(py * 1.1, -0.6, 0.6), Clamp(px, -0.45, 0.45), Clamp(-pz, -0.5, 0.5), Clamp(pside * 12, -2, 2), hands, seen, set.moves);
        if (blocky.Tap && set.noises) Play("key", 0.3f);
        room = Ease(room, blocky.Desk || blocky.Held != null || cards.Big != null ? Math.Max(520, blocky.Room4) : blocky.Room4 > 0 ? blocky.Room4 : blocky.Away ? 500 : 480, dt, 0.15); // tall video: closer, unless something wide is in the picture
        double punch = effects.Pulse("punch", 0.45), gate = blocky.Door, zoom = set.zoom * Mapping.Mix(blocky.Zoom, 1, blocky.Leaving), scale = Math.Min(H / Mapping.Mix(Mapping.Mix(675, 705, blocky.Headroom), 760, gate), W / room) * zoom * (1 + 0.22 * punch * punch), jolt = punch * 16 + effects.Pulse("burst", 0.4) * 9 + effects.Pulse("impact", 0.45) * 15 + effects.Pulse("shout", 0.25) * 6;
        double doorX = W / 2.0 + blocky.DoorSide * (W / 2.0 + (400 * (1 - gate) - Blocky.DOOR_W) * scale); // the inner post
        double place = blocky.OnStage ? Mapping.Mix(W / 2.0 + off + blocky.Shift * scale, W / 2.0 + blocky.DoorSide * (W / 2.0 + 260 * scale), blocky.Leaving) : doorX + blocky.DoorSide * Mapping.Mix(200, 95, blocky.Out) * scale;
        double cx = place + (UnityEngine.Random.value - 0.5) * jolt * scale, cy = H / 2.0 + lower - Mapping.Mix(Mapping.Mix(86, 6, Clamp((zoom - 1) / 0.45)) - (25 + 45 * Clamp((zoom - 1) / 0.45)) * blocky.Headroom, 52, gate) * scale + (UnityEngine.Random.value - 0.5) * jolt * scale; // closer: look at the head
        Color rgb = Hex(set.accent);
        pen.Begin(W, H);
        Scenes.Him = (cx * 1080 / H, cy * 1080 / H); Scenes.Unit = scale * 1080 / H;
        CatInRoom(dt); Backdrop(rgb, t, py, dt, true);
        if (shouted != null) { pen.SetTransform(1, 0, 0); Moments.Shout(pen, W, H, shouted, cx, scale, rgb, effects.Since("shout")); }
        if (clan != null) { pen.SetTransform(1, 0, 0); Moments.Seal(pen, W, H, clan, cx, scale, rgb, effects.Since("clan")); }
        pen.SetTransform(scale, cx, cy);
        effects.Draw(pen, false, rgb);
        pen.End(canvas, Clear);
        particles.Draw(canvas, false, scale, cx, cy);
        pen.Begin(W, H);
        void AtDoor() { pen.SetTransform(scale, doorX, cy); pen.Scale(blocky.DoorSide, 1); }
        if (gate > 0) { AtDoor(); blocky.DoorBack(pen); }
        double size = blocky.OnStage ? 1 : Mapping.Mix(0.86, 1, blocky.Out); // a bit smaller further in
        pen.SetTransform(scale * size, cx, cy + 372 * scale * (1 - size));
        if (blocky.Seen) { blocky.DrawBehind(pen, rgb, W / 2.0 / scale + Math.Abs(cx - W / 2.0) / scale); blocky.Draw(pen, rgb); }
        if (gate > 0) { pen.Save(); AtDoor(); blocky.DoorFront(pen, rgb); pen.Restore(); }
        double wide = W * 1080.0 / H, u = Math.Min(Scenes.Unit, Scenes.Unit / zoom * 1.1); pen.SetTransform(H / 1080.0, 0, 0); // the cat sits in front, at the side where he is not
        Cat.Visit(pen, effects.Since("cat"), Cat.SEC, wide / 2 + catSide * (wide / 2 + 100), wide / 2 + catSide * Math.Min(207 * u, wide / 2 - 66 * u), Scenes.Him.y + 380 * Scenes.Unit, 0.354 * u);
        pen.SetTransform(scale, cx, cy); blocky.DrawBattery(pen, rgb);
        effects.Draw(pen, true, rgb);
        pen.End(canvas, Clear, true);
        particles.Draw(canvas, true, scale, cx, cy);
        AnimeOnTop(rgb, cx, cy, scale * size, scale);
        Finish(t, dt, cx, cy, 165 * scale, (215 + 72 * blocky.Headroom) * scale);
    }

    // ---------- anime moments, see Anime.cs ----------
    string shouted, clan; // clan: the last emblem that was called, also on his headband
    int catSide = -1; double inRoom;
    void CatInRoom(double dt) // at night it comes by itself: first to him, then for a nap on the blanket
    {
        const double EVERY = 50; if (placeNow != "bedroom") { inRoom = 0; Scenes.Nap = -1; return; }
        double was = inRoom % EVERY; inRoom += dt; double now = inRoom % EVERY; bool here = effects.Since("cat") < Cat.SEC;
        if (was < 5 && now >= 5 && !here) { TurnCat(); effects.Fire("cat"); }
        Scenes.Nap = !here && now >= 24 && now < 24 + Scenes.NAP ? now - 24 : -1;
    }
    void TurnCat() => catSide = stand > 0 ? -1 : stand < 0 ? 1 : -catSide;
    void Moment(string name) // one of Moments.ALL, or "shout " and a word
    {
        if (name == "shout") name += " " + set.shout.Trim();
        if (!Moments.Known(name)) { Note("Type a word to shout first."); return; }
        if (name == "impact" && effects.Since(name) < 1) return; // never flicker: fast flashes can harm some viewers
        if (Moments.Word(name) is { } word) { shouted = word; name = "shout"; }
        if (name.StartsWith("clan ")) { clan = name.Substring(5); name = "clan"; }
        if (name == "cat") { if (effects.Since(name) < Cat.SEC) return; TurnCat(); }
        Shoot(name); Say("moment " + name);
    }

    void AnimeOnTop(Color rgb, double cx, double cy, double his, double scale)
    {
        bool On(string name) => effects.Since(name) < Array.Find(Moments.ALL, m => m.name == name).sec;
        bool cut = On("cut in") && blocky.Seen, glint = On("eye glint") && blocky.Seen, lines = On("focus lines");
        if (!cut && !glint && !lines) return;
        V face = (cx + blocky.Eyes.x * his, cy + 372 * (scale - his) + blocky.Eyes.y * his);
        if (cut)
        {
            double at = effects.Since("cut in"), big = H * (set.tall ? 0.17 : 0.3) / 135; var (_, _, y) = Moments.Strip(W, H, at);
            pen.Begin(W, H); Moments.Behind(pen, W, H, rgb, at);
            pen.SetTransform(big, W * (0.53 - at * 0.03) - blocky.Eyes.x * big, y - (blocky.Eyes.y - 8) * big); blocky.DrawAgain(pen, rgb);
            pen.End(close, Color.black);
        }
        pen.Begin(W, H);
        if (glint) Moments.Glint(pen, W, H, face, blocky.Tilt, his, effects.Since("eye glint"), set.background != "green");
        if (cut) Moments.CutIn(pen, W, H, close, effects.Since("cut in"));
        if (lines) Moments.FocusLines(pen, W, H, face, his, effects.Since("focus lines"));
        pen.End(canvas, Clear, true);
    }

    // ---------- presenter: where he stands, counting, pictures ----------
    public static readonly (char key, string name)[] PRESENT = { ('V', "hold up"), ('O', "show big"), ('X', "next"), ('C', "count") };
    int stand, counted, showing; // stand -1 left, 1 right; showing 1 = held, 2 = big
    double lower, room = 480, standAt, countedAt = -1e9, aimedAt = -1e9;
    bool steppedAside;
    Texture2D picture;
    string pictureFile = "", asked = ""; // shown; last one tried (it may be broken)
    string[] pictures = new string[0];
    double picturesAt = -1e9;
    Task<(string file, int w, int h, byte[] pixels)> fetching;
    readonly Drawings drawings = new();
    IEnumerable<string> Sheets => Blocky.IDEAS.Select(i => i.name).Concat(drawings.Names);
    string PictureFolder => Path.Combine(outFolder ?? Folder, "Pictures");
    bool Facing => (Place ?? "room") != "room" || blocky.Doing == "draw" || effects.Since("shout") < 2 || set.small && (blocky.Away || blocky.Words) || stand != 0 || showing != 0 || Now - aimedAt < 4000; // sides matter now: show the true video, not the mirror

    double Step(double dt) // his place, in picture pixels from the middle
    {
        double was = standAt; standAt = Ease(standAt, stand, dt, 0.17);
        blocky.Walk = dt > 0 ? Clamp((standAt - was) / dt * 0.6, -1, 1) : 0; blocky.Side = standAt;
        lower = Ease(lower, !set.tall ? 0 : cards.Big != null ? 180 + 20 * blocky.Headroom : set.small ? 70 * blocky.Headroom : 0, dt, 0.15);
        return standAt * W * (!set.tall ? 0.27 : blocky.Held != null ? 0.05 : set.small && blocky.Room4 > 0 ? 0 : 0.15);
    }

    void Stand(int to) { steppedAside = false; if (to == stand) return; stand = to; if (set.noises) Play("whoosh"); Say("stand " + to); }

    void Present(string name)
    {
        Say("present " + name);
        if (name == "count")
        {
            counted = Now - countedAt > 12000 ? 0 : (counted + 1) % 3; countedAt = Now; // a long pause starts again at one
            if (set.small) Act(Blocky.POSES.First(p => p.key == Blocky.COUNT[counted]).name); else Note("Only blocky you can count.");
            return;
        }
        if (picture == null) { Note(fetching != null ? "The picture is still loading." : "Put a picture in the folder first (Open picture folder)."); return; }
        if (name == "next") { if (pictures.Length > 1 && fetching == null) Fetch(pictures[(Array.IndexOf(pictures, asked) + 1) % pictures.Length]); return; }
        int want = name == "hold up" ? 1 : 2;
        if (want == 1 && !set.small) { want = 2; Note("Only blocky you can hold it, so it shows big."); }
        showing = showing == want ? 0 : want;
        if (set.noises) Play(showing == 0 ? "whoosh" : "pop");
        if (showing == 2 && stand == 0 && !set.tall) { Stand(-1); steppedAside = true; }
        else if (showing != 2 && steppedAside) Stand(0);
        if (showing == 2 && set.small) blocky.Play(set.tall ? "point up" : stand < 0 ? "point right" : "point left");
    }

    void Fetch(string file) { asked = file; fetching = Pictures.Load(file); }

    void PicturesReady()
    {
        if (Now - picturesAt > 2000)
        {
            picturesAt = Now; pictures = Directory.Exists(PictureFolder) ? Directory.GetFiles(PictureFolder).Where(f => Pictures.KINDS.Contains(Path.GetExtension(f).ToLowerInvariant())).OrderBy(f => f).ToArray() : new string[0];
            drawings.Folder = Path.Combine(outFolder ?? Folder, "Drawings");
            try { drawings.Update(); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { } // still being saved: next time
            if (drawings.Error != null) { Note(drawings.Error); drawings.Error = null; }
            if (pictureFile == "" && pictures.Length > 0 && fetching == null) Fetch(pictures[0]);
        }
        if (fetching is { IsCompleted: true })
        {
            if (fetching.IsFaulted) { Debug.LogException(fetching.Exception); Note(fetching.Exception.InnerException.Message); if (pictureFile == "") pictureFile = "none"; }
            else
            {
                var (file, w, h, pixels) = fetching.Result;
                if (picture != null) Destroy(picture);
                picture = new Texture2D(w, h, TextureFormat.RGBA32, true) { filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp };
                picture.SetPixelData(pixels, 0); picture.Apply(true); pictureFile = file; Say("picture " + Path.GetFileName(file));
            }
            fetching = null;
        }
        string sheet = cuedDraw ?? set.draws; blocky.Own = Array.Find(Blocky.IDEAS, i => i.name == sheet).it ?? drawings.Get(sheet);
        blocky.Held = showing == 1 && set.small && !blocky.Away ? picture : null; cards.Big = showing == 2 || showing == 1 && !set.small ? picture : null;
    }

    void PresentPanel()
    {
        GUILayout.Label("Stand (Shift + arrow keys)");
        int at = GUILayout.SelectionGrid(stand + 1, new[] { "Left  ←", "Middle  ↓", "Right  →" }, 3, GUILayout.Width(272)) - 1; if (at != stand) Stand(at);
        if (set.small)
        {
            GUILayout.Label("Point (arrow keys), count (Shift + C)");
            if (Keys(Blocky.POSES.Where(p => Blocky.ARROWS.Contains(p.key)).Select(p => (p.key, p.name)), 2) is { } a) Aim(a);
            if (Keys(Blocky.POSES.Where(p => Blocky.COUNT.Contains(p.key)).Select(p => ('\0', p.name)), 3) is { } n) { counted = Array.FindIndex(Blocky.COUNT.ToCharArray(), c => Blocky.POSES.First(p => p.name == n).key == c); countedAt = Now; Act(n); }
        }
        GUILayout.Label("Picture (hold Shift)");
        if (Keys(PRESENT.Take(3), 3) is { } b) Present(b);
        int now = Array.IndexOf(pictures, pictureFile), pick = GUILayout.SelectionGrid(now, pictures.Select(Path.GetFileName).ToArray(), 1, GUILayout.Width(272));
        if (pick != now && pick >= 0 && fetching == null) Fetch(pictures[pick]);
        if (GUILayout.Button("Open picture folder")) { Directory.CreateDirectory(PictureFolder); Application.OpenURL("file:///" + PictureFolder.Replace('\\', '/')); }
    }
    void Aim(string name) { if (!set.small) { Note("Only blocky you can point."); return; } aimedAt = Now; Act(name); }

    void Finish(double t, double dt, double cx, double cy, double side, double top) // cx..top: where his head is, for the speech bubble
    {
        // Void crackles by itself now and then.
        double crackle = !set.small && mood == "void" && Math.Sin(t * 2.3) + Math.Sin(t * 5.1) > 1.45 ? 0.5 * Math.Min(1, set.amount) : 0;
        post.SetInt("_Count", Effects.Glitch(strips, Math.Max(effects.Pulse("glitch", 0.6), crackle)));
        post.SetInt("_Impact", Moments.Impact(effects.Since("impact"))); post.SetInt("_Key", set.background == "green" ? 1 : 0);
        post.SetInt("_Solid", set.background == "clear" ? 0 : 1);
        post.SetVectorArray("_Strips", strips);
        Graphics.Blit(canvas, shown, post, 0);
        cards.Update(dt);
        if (!cards.Visible) return;
        cards.Draw(pen, W, H, Hex(set.accent), cx, cy, side, top);
        pen.End(canvas, Color.clear); Graphics.Blit(canvas, over);
        Graphics.Blit(shown, mixed); Graphics.Blit(over, mixed, post, 2);
    }

    // ---------- pop-ups and sounds ----------
    Cards cards;
    AudioSource beeper;
    int nextSay;
    Dictionary<string, float[]> sounds;
    readonly Dictionary<string, AudioClip> heardAs = new();
    List<(char key, string name)> own = new();
    Task<List<(char key, string name, float[] sound)>> loading;
    string SoundFolder => Path.Combine(outFolder ?? Folder, "Sounds");
    RenderTexture Picture => cards.Visible ? mixed : shown;

    void Play(string name) => Play(name, 1);
    void Play(string name, float level)
    {
        if (!sounds.TryGetValue(name, out var s)) return;
        recorder?.Effect((Now - startedAt) / 1000, s, set.loud * level);
        if (set.hear)
        {
            if (!heardAs.TryGetValue(name, out var c)) { heardAs[name] = c = AudioClip.Create(name, s.Length, 1, Recorder.RATE, false); c.SetData(s, 0); }
            beeper.PlayOneShot(c, set.loud * level);
        }
        Say("sound " + name);
    }
    void Noise(string of) { if (set.noises && Sounds.FOR.TryGetValue(of, out var s)) Play(s); }
    void Burst(string name) { if (name == "fire" && set.small) blocky.Flare(); else particles.Fire(name); } // blocky has flames of his own, in Forms.cs
    void Fx(string name) { Burst(name); Noise(name); }
    void Shoot(string name) { effects.Fire(name); Noise(name); }

    void LoadSounds() { sounds ??= Sounds.Built(); string at = SoundFolder; loading = Task.Run(() => Sounds.Own(at)); }
    void SoundsReady()
    {
        if (loading is not { IsCompleted: true }) return;
        var job = loading; loading = null; if (job.IsFaulted) { Debug.LogException(job.Exception); Note("The sound folder could not be read."); return; }
        var got = job.Result; // one bad file is skipped inside, so this does not throw for it
        sounds = Sounds.Built(); own.Clear(); heardAs.Clear();
        foreach (var (key, name, s) in got)
        {
            if (s == null || s.Length == 0) { Note("No sound could be read from " + name + "."); continue; }
            sounds[name] = s; // same name as a built-in one: yours is used
            if (!Sounds.KEYS.Any(k => k.name == name)) { bool taken = key != 0 && (own.Any(o => o.key == key) || Taken(key)); if (taken) Note($"Key {key} is in use, so {name} has only a button."); own.Add((taken ? '\0' : key, name)); }
        }
        if (got.Count > 0) Say("own sounds " + string.Join(", ", own.Select(o => o.name)));
    }

    bool Taken(char k) => "ctgfr".Contains(k) || k is >= '1' and <= '8' || TOGGLES.ContainsKey(k) || SHOTS.ContainsKey(k) || Blocky.POSES.Any(p => p.key == k) || PRESENT.Any(p => p.key == k) || Cards.KEYS.Any(p => p.key == k) || Sounds.KEYS.Any(p => p.key == k) || particles.Names.Any(p => p.key == k);

    void Card(string name)
    {
        if (name == "name bar") { if ((set.name + set.line).Trim() == "") Note("Type a name in the panel first."); else cards.Name(set.name, set.line); }
        else if (name == "bubble")
        {
            var all = set.says.Split('\n').Select(x => x.Trim()).Where(x => x != "").ToArray();
            if (all.Length == 0) Note("Type words for the bubble first."); else cards.Bubble(all[nextSay++ % all.Length]);
        }
        else cards.Ask(name);
        Say("card " + name);
    }

    void CardPanel()
    {
        GUILayout.Label("YouTube pop-ups (hold Shift)");
        if (Keys(Cards.KEYS, 3) is { } c) Card(c);
        GUILayout.Label("Name bar: name, then the line under it");
        set.name = GUILayout.TextField(set.name, 40, GUILayout.Width(272)); set.line = GUILayout.TextField(set.line, 60, GUILayout.Width(272));
        GUILayout.Label("Speech bubbles: one per line, in turn");
        string was = set.says; set.says = GUILayout.TextArea(set.says, GUILayout.Width(272)); if (set.says != was) nextSay = 0;
        GUILayout.Label("Sounds");
        if (Keys(Sounds.KEYS, 3) is { } s) Play(s);
        if (own.Count > 0 && Keys(own, 2) is { } o) Play(o);
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("Add my own sounds")) { Directory.CreateDirectory(SoundFolder); Application.OpenURL("file:///" + SoundFolder.Replace('\\', '/')); }
        if (GUILayout.Button("Load them") && loading == null) LoadSounds();
        GUILayout.EndHorizontal();
        set.noises = GUILayout.Toggle(set.noises, " Pose and effect keys make a sound");
        set.hear = GUILayout.Toggle(set.hear, " Hear them (use headphones)");
        set.loud = Slide("Sound volume", set.loud, 0, 1);
    }

    void Puff() { effects.Fire("glitch"); effects.Fire("burst"); } // hides the moment of change

    void Wear(string name)
    {
        if (set.small)
        {
            var x = set.extra;
            if (name == "hood") { x.hood = !x.hood; particles.Fire("poof"); } else if (name == "horns") x.horns = !x.horns; else if (name == "halo") x.halo = !x.halo; else if (name == "mask") { set.headset = !set.headset; name = "headset"; } else return; // M: mask for the others, headset for blocky
            if (set.noises) Play(name == "hood" ? "whoosh" : name == "halo" ? "sparkle" : "pop");
            Say($"{name} {(name == "headset" ? set.headset : Worn(name))}"); Keep(); return;
        }
        var w = set.worn;
        if (name == "horns") w.horns = !w.horns; else if (name == "halo") w.halo = !w.halo;
        else if (name == "goggles") { w.goggles = (w.goggles + 1) % 3; effects.Fire("glitch"); }
        else { Puff(); if (name == "hood") w.hood = !w.hood; else w.mask = !w.mask; }
        Keep();
    }


    // ---------- camera and mic ----------
    Tracker tracker;
    WebCamTexture webcam;
    AudioClip mic;
    string micName;
    int micRead;
    Color32[] pixels;
    string blocked = ""; // why he cannot follow your face. Keys, microphone and voice files still work
    const string NO_CAMERA = "No camera. Keys, microphone and voice files work. To use one, plug it in and pick it in Setup.";
    double cameraAt, micAt, devicesAt = -1e9; // last picture; last try
    string[] cams = new string[0], mics = new string[0];
    bool Dark => webcam != null && Now - cameraAt > 5000; // open, but it sends nothing

    void Devices() // asking Windows takes time: every two seconds is enough
    {
        if (Now - devicesAt < 2000 || clip != null) return;
        devicesAt = Now; cams = WebCamTexture.devices.Select(x => x.name).ToArray(); mics = Microphone.devices;
        if (Talking || saving != null) return;
        if (Dark && recorder == null && Now > retryAt) { retryAt = Now + 10000; double since = cameraAt; OpenCamera(); cameraAt = since; }
        if (micName != null && !Microphone.IsRecording(micName) && Now - micAt > 3000) OpenMic(); // it was pulled out
    }
    double retryAt;

    void OpenCamera()
    {
        cameraAt = Now;
        if (clip == "none") { beganAt = Now; blocked = NO_CAMERA; return; }
        if (clip != null) { OpenClip(); return; }
        if (webcam != null) { webcam.Stop(); Destroy(webcam); webcam = null; }
        var names = WebCamTexture.devices.Select(d => d.name).ToArray();
        if (names.Length == 0) { if (tracker != null) blocked = NO_CAMERA; return; }
        webcam = new WebCamTexture(names.Contains(set.camera) ? set.camera : names[0], 1280, 720, 30);
        webcam.Play();
        needRest = true;
    }

    void OpenMic()
    {
        if (clip != null) { if (beep) { mic = AudioClip.Create("beep", Recorder.RATE, 1, Recorder.RATE, false); mic.SetData(Enumerable.Range(0, Recorder.RATE).Select(i => i < 4800 ? Mathf.Sin(i * 0.13f) * 0.5f : 0).ToArray(), 0); } return; }
        if (micName != null) Microphone.End(micName);
        mic = null; micName = null; micAt = Now;
        if (Microphone.devices.Length == 0) return; // records without sound; the panel says so
        micName = Microphone.devices.Contains(set.mic) ? set.mic : Microphone.devices[0];
        mic = Microphone.Start(micName, true, 5, Recorder.RATE);
        micRead = 0;
    }

    int MicAt => clip != null ? (int)(Now / 1000 * Recorder.RATE % mic.samples) : Microphone.GetPosition(micName);

    float level;
    void Listen()
    {
        if (Talking) { VoiceSound(); return; }
        if (mic == null) return;
        int at = MicAt, n = (at - micRead + mic.samples) % mic.samples;
        if (n == 0) { recorder?.CatchUp((Now - startedAt) / 1000 - 0.1); return; }
        int wide = mic.channels; var buf = new float[n * wide];
        mic.GetData(buf, micRead); // wraps around by itself
        if (wide > 1) for (int i = 0; i < n; i++) { float sum = 0; for (int c = 0; c < wide; c++) sum += buf[i * wide + c]; buf[i] = sum / wide; } // stereo microphone
        micRead = at;
        level = Mathf.Max(level * 0.9f, buf.Max(v => Mathf.Abs(v)));
        recorder?.Sound(buf, n); recorder?.CatchUp((Now - startedAt) / 1000 - 0.1);
    }

    // ---------- a voice file speaks ----------
    Voice voice;
    Task<Voice> reading;
    AudioSource speaker;
    double voiceAt = double.NaN; // when it began; not a number = silent
    int voiceRead;
    bool Talking => !double.IsNaN(voiceAt);
    string VoiceFolder => Path.Combine(outFolder ?? Folder, "Voice");
    string[] voices = new string[0];
    double voicesAt = -1e9;

    void Read(string file) { Hush(); Curtain(); voice = null; noteUntil = 0; voiceFile = file; reading = Voice.Load(file, Application.streamingAssetsPath, !set.foreign); }

    void Talk(bool record, double from = 0)
    {
        if (voice == null || recorder != null || saving != null) return;
        Hush(); reactedAt = double.NegativeInfinity; voiceAt = Now;
        if (record) { ToggleRecord(); if (recorder == null) { Hush(); return; } }
        Stage(from); Sync(from); if (record) voiceAt = startedAt; // the video and the voice share one clock
        speaker.Play();
        Say("talks " + voice.name);
    }

    void Hush() { voiceAt = double.NaN; if (speaker != null) speaker.Stop(); if (mic != null) micRead = MicAt; }

    void VoiceSound() // the file itself goes into the video, on the same clock as the mouth
    {
        int due = (int)((Now - voiceAt) / 1000 * Recorder.RATE), n = due - voiceRead;
        if (n <= 0) return;
        var buf = new float[n];
        if (voiceRead < voice.samples.Length) Array.Copy(voice.samples, voiceRead, buf, 0, Math.Min(n, voice.samples.Length - voiceRead));
        voiceRead = due; level = Mathf.Max(level * 0.9f, buf.Max(v => Mathf.Abs(v)));
        recorder?.Sound(buf, n);
        if (due > voice.samples.Length + Recorder.RATE / 2) { if (recorder != null) ToggleRecord(); else { Hush(); Curtain(); } } // done: stops by itself
    }

    void VoiceReady()
    {
        if (reading is not { IsCompleted: true }) return;
        if (reading.IsFaulted) { Debug.LogException(reading.Exception); Note(reading.Exception.InnerException.Message); }
        else
        {
            voice = reading.Result;
            if (speaker == null) speaker = gameObject.AddComponent<AudioSource>();
            if (speaker.clip != null) Destroy(speaker.clip);
            speaker.clip = AudioClip.Create(voice.name, Math.Max(1, voice.samples.Length), 1, Recorder.RATE, false); speaker.clip.SetData(voice.samples, 0);
            LoadCues(); DrawWave(); Note($"{voice.name} is ready: {voice.Seconds:0} seconds, {cues.list.Count} things on the timeline."); Say("words " + string.Join(" ", voice.words.Select(w => w.word))); Say($"voice ready, {voice.cues.Count} mouth shapes");
        }
        reading = null;
    }

    // ---------- he gestures by himself ----------
    static readonly double[] GAPS = { 7, 2.5, 1.4 };

    void Gesture(double now, double dt)
    {
        if (Talking) RunCues((now - voiceAt) / 1000);
        bool on = Talking && set.gestures && set.small; double t = on ? (now - voiceAt) / 1000 : 0;
        blocky.Loud = Ease(blocky.Loud, on ? voice.Loud(t) : 0, dt, 0.07); blocky.TalkL = blocky.TalkR = false;
        if (!on) return;
        int at = voice.spans.FindIndex(s => t > s.from - 0.15 && t < s.to + 0.3);
        if (set.lively > 0 && at >= 0 && voice.spans[at].to - voice.spans[at].from > 0.6) // right, both, left, rest: changes with each phrase and inside long ones
        {
            int turn = (at + (int)((t - voice.spans[at].from + 0.15) / 2.4)) % (set.lively == 2 ? 3 : 4);
            blocky.TalkR = turn is 0 or 1; blocky.TalkL = turn is 1 or 2;
        }
    }

    void VoicePanel()
    {
        GUILayout.Label("Talk from a recording");
        if (GUILayout.Button("1. Open voice folder, put files in")) { Directory.CreateDirectory(VoiceFolder); Application.OpenURL("file:///" + VoiceFolder.Replace('\\', '/')); }
        if (Now - voicesAt > 2000) { voicesAt = Now; voices = Directory.Exists(VoiceFolder) ? Directory.GetFiles(VoiceFolder).Where(f => Voice.KINDS.Contains(Path.GetExtension(f).ToLowerInvariant())).OrderBy(f => f).ToArray() : new string[0]; }
        bool was = GUI.enabled; GUI.enabled = was && recorder == null && saving == null && reading == null;
        if (voices.Length > 0) GUILayout.Label("2. Pick one");
        int at = voice == null ? -1 : Array.FindIndex(voices, f => Path.GetFileName(f) == voice.name), pick = GUILayout.SelectionGrid(at, voices.Select(Path.GetFileName).ToArray(), 1);
        if (pick != at && pick >= 0) Read(voices[pick]);
        GUI.enabled = GUI.enabled && voice != null;
        GUILayout.BeginHorizontal();
        if (GUILayout.Button(Talking ? "Stop" : "3. Try it")) { if (Talking) { Hush(); Curtain(); } else Talk(false); }
        if (GUILayout.Button("4. Record it")) Talk(true);
        GUILayout.EndHorizontal();
        GUI.enabled = was;
        set.strip = GUILayout.Toggle(set.strip, " Show the timeline");
        bool alone = GUILayout.Toggle(set.gestures, " He gestures by himself (blocky you)"); if (alone != set.gestures) { set.gestures = alone; if (voice != null && !File.Exists(TimelineFile)) LoadCues(); }
        if (set.gestures) { int l = GUILayout.SelectionGrid(set.lively, new[] { "Calm", "Normal", "Lively" }, 3, GUILayout.Width(272)); if (l != set.lively) { set.lively = l; if (voice != null && !File.Exists(TimelineFile)) LoadCues(); } }
        bool other = GUILayout.Toggle(set.foreign, " The voice is not English"), idle = recorder == null && saving == null && reading == null && voiceFile != "";
        if (other != set.foreign) { set.foreign = other; if (idle) Read(voiceFile); }
        else if (idle && GUILayout.Button("Read the voice again")) Read(voiceFile);
    }

    void Track(double now)
    {
        if (tracker == null) return;
        var r = tracker.Take();
        if (r?.scores != null)
        {
            raw = r; scores = r.scores; lastSeen = now; seenCount++;
            if (r.hands != null) hands.See(r.hands, now);
            if (needRest) { rest = r; needRest = false; }
        }
        if (tracker.Busy) return;
        if (player != null) { ReadClip(now); return; }
        if (webcam != null && webcam.didUpdateThisFrame && webcam.width >= 64) cameraAt = now;
        if (webcam == null || !webcam.didUpdateThisFrame || webcam.width < 64) return;
        if (pixels == null || pixels.Length != webcam.width * webcam.height) pixels = new Color32[webcam.width * webcam.height];
        webcam.GetPixels32(pixels);
        tracker.Send(pixels, webcam.width, webcam.height, now, set.hands);
    }

    // ---------- recording ----------
    Recorder recorder;
    Task<string> saving;
    double startedAt;
    int owed; // frames lost on the way from the graphics card: the next picture stays longer
    static string Folder => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyVideos), "Avatar");

    void ToggleRecord()
    {
        if (saving != null) return;
        if (recorder != null)
        {
            AsyncGPUReadback.WaitAllRequests();
            bool talked = Talking; saving = recorder.Stop(talked ? 0 : set.delay); recorder = null; Hush(); if (talked) Curtain();
            return;
        }
        if (!Talking) Curtain(); // you act yourself now
        try { recorder = new Recorder(outFolder ?? Folder, W, H, set.background == "clear", set.webm); }
        catch (System.ComponentModel.Win32Exception) { Note(new Voice.NoFfmpeg().Message); return; }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Note($"Cannot save in {outFolder ?? Folder}: {e.Message}"); return; } // full, or guarded by Windows
        if (mic != null) micRead = MicAt;
        startedAt = Now; owed = 0;
    }

    void Capture(double now)
    {
        if (recorder == null) return;
        // Every file frame has its own time slot. A late picture fills the slots it missed, so voice and lips stay together.
        int due = (int)Math.Round((now - startedAt) / 1000 * Recorder.FPS) + 1, times = due - recorder.Asked;
        if (times <= 0) return;
        recorder.Asked = due;
        Graphics.Blit(Picture, export, post, 1);
        var to = recorder;
        AsyncGPUReadback.Request(export, 0, TextureFormat.RGBA32, r => { if (r.hasError) { owed += times; return; } int n = times + owed; owed = 0; to.Frame(r.GetData<byte>(), n); });
    }

    // ---------- main loop ----------
    double last, next, drawMs = 33;
    void Update()
    {
        double now = Now;
        Devices(); VoiceReady(); SoundsReady(); PicturesReady(); LookAtFile(); Track(now); Listen();
        if (recorder?.Error != null) ToggleRecord(); // broken: stop now, not after you talked for an hour
        if (saving is { IsCompleted: true })
        {
            if (saving.IsFaulted) { Debug.LogException(saving.Exception); Note(saving.Exception.InnerException.Message); } else { Note("Saved " + Path.GetFileName(saving.Result)); Say("saved " + saving.Result); }
            saving = null;
        }
        Script(now);
        if (now < next - 4) return; // draw 30 times a second: every drawn picture is one video frame
        next = Math.Max(next + 1000.0 / Recorder.FPS, now - 1000.0 / Recorder.FPS);
        double dt = Math.Min((now - last) / 1000, 0.1);
        if (last > 0) { drawMs = Ease(drawMs, now - last, dt, 2); if (recorder != null) worst = Math.Max(worst, now - last); }
        last = now;
        Frame(now, dt); Capture(now); drawn++;
    }

    void OnDestroy()
    {
        try { if (recorder != null) { AsyncGPUReadback.WaitAllRequests(); saving = recorder.Stop(Talking ? 0 : set.delay); } saving?.Wait(20000); } // closing mid-take still saves it
        catch (AggregateException e) { Debug.LogException(e); }
        tracker?.Dispose(); pen?.Dispose();
        if (webcam != null) webcam.Stop();
    }

    // ---------- panel ----------
    // ponytail: Unity's plain built-in controls. Move to UI Toolkit if the panel ever needs to be pretty.
    string note = "";
    double noteUntil;
    void Note(string text) { note = text; noteUntil = Now + 8000; }
    Vector2 scroll; int openTab = -1; // the next tab, from the next layout on
    static readonly string[] TABS = { "Talk", "Act", "Look", "Extras", "Setup" };
    static Texture2D dark;

    string Status()
    {
        double now = Now;
        if (saving != null) return "Saving the video...";
        if (now < noteUntil) return note;
        if (reading != null) return "Reading the voice... This takes about a sixth of its length.";
        bool seen = now - lastSeen < 500;
        string slow = drawMs > 40 ? $" Slow: {1000 / drawMs:0} fps. Close other apps." : "";
        if (recorder != null) { int t = (int)((now - startedAt) / 1000); return $"Recording {t / 60}:{t % 60:00}" + (seen || Talking || blocked != "" ? "" : ". No face in view.") + slow; }
        if (Talking) return "Talking." + slow;
        if (blocked != "") return voice == null ? blocked : "Ready. Press Play, or Record it.";
        if (Dark) return "The camera sends no picture. Close other apps that use it.";
        return (seen ? "Tracking your face. Ready." : "No face in view. Look at the camera.") + (mic == null ? " No mic: your voice is not recorded." : "") + slow;
    }

    readonly HashSet<KeyCode> down = new(); bool repeat; // a held key repeats; it should count once
    void OnApplicationFocus(bool on) => down.Clear();

    void OnGUI()
    {
        if (Event.current.type == EventType.KeyUp) down.Remove(Event.current.keyCode);
        if (Event.current.type == EventType.KeyDown)
        {
            if (Event.current.keyCode != KeyCode.None) repeat = !down.Add(Event.current.keyCode);
            if (repeat && GUIUtility.keyboardControl == 0) { Event.current.Use(); return; } // typing in a box may repeat
        }
        if (Event.current.type == EventType.MouseDown) GUIUtility.keyboardControl = 0; // a click outside a text box ends typing, so the keys work again
        if (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Escape) GUIUtility.keyboardControl = 0;
        if (GUIUtility.keyboardControl == 0 && Event.current.type == EventType.KeyDown && voice != null && set.strip)
        {
            var k1 = Event.current.keyCode;
            if (k1 == KeyCode.Space) { PlayPause(); Event.current.Use(); } else if (k1 == KeyCode.Delete) { Drop(); Event.current.Use(); } else if (k1 == KeyCode.Z && Event.current.control) { Undo(); Event.current.Use(); }
        }
        if (GUIUtility.keyboardControl == 0 && Event.current.type == EventType.KeyDown && Event.current.control && Event.current.shift && Event.current.keyCode is >= KeyCode.Alpha1 and <= KeyCode.Alpha9) { Act(Blocky.NINJA[Event.current.keyCode - KeyCode.Alpha1]); Event.current.Use(); }
        if (GUIUtility.keyboardControl == 0 && Event.current.type == EventType.KeyDown && Event.current.alt && !Event.current.control && Event.current.keyCode is KeyCode.Alpha9 or KeyCode.Alpha0) { Feel(Event.current.keyCode == KeyCode.Alpha9 ? 8 : 9); Event.current.Use(); }
        if (GUIUtility.keyboardControl == 0 && Event.current.type == EventType.KeyDown && Event.current.shift && Event.current.keyCode is >= KeyCode.Alpha1 and <= KeyCode.Alpha8) { Key(Blocky.FACES[Event.current.keyCode - KeyCode.Alpha1]); Event.current.Use(); }
        if (GUIUtility.keyboardControl == 0 && Event.current.type == EventType.KeyDown && Event.current.alt && !Event.current.control && Event.current.keyCode is >= KeyCode.Alpha1 and <= KeyCode.Alpha6) { Moment(Moments.ALL[Event.current.keyCode - KeyCode.Alpha1].name); Event.current.Use(); }
        if (GUIUtility.keyboardControl == 0 && Event.current.type == EventType.KeyDown && Event.current.control && Event.current.keyCode is >= KeyCode.Alpha1 and <= KeyCode.Alpha8) { Prop(Blocky.PROPS[Event.current.keyCode - KeyCode.Alpha1]); Event.current.Use(); }
        if (GUIUtility.keyboardControl == 0 && Event.current.type == EventType.KeyDown && Event.current.control && !Event.current.alt && Array.Find(Blocky.DOINGS.Concat(Blocky.SWITCHES).ToArray(), d => (KeyCode)char.ToLowerInvariant(d.key) == Event.current.keyCode).name is { } doing) { Do(doing); Event.current.Use(); }
        if (GUIUtility.keyboardControl == 0 && Event.current.type == EventType.KeyDown && Event.current.keyCode is KeyCode.LeftArrow or KeyCode.RightArrow or KeyCode.UpArrow or KeyCode.DownArrow)
        {
            var k0 = Event.current.keyCode; Event.current.Use();
            if (!Event.current.shift) Aim(k0 == KeyCode.LeftArrow ? "point left" : k0 == KeyCode.RightArrow ? "point right" : k0 == KeyCode.UpArrow ? "point up" : "point down");
            else if (k0 != KeyCode.UpArrow) Stand(k0 == KeyCode.LeftArrow ? -1 : k0 == KeyCode.RightArrow ? 1 : 0);
        } // by place on the keyboard: other countries type other signs there
        if (GUIUtility.keyboardControl == 0 && Event.current.type == EventType.KeyDown && Event.current.character > ' ' && !Blocky.FACES.Contains(Event.current.character) && !Event.current.control && !Event.current.alt) { Key(Event.current.shift ? char.ToUpperInvariant(Event.current.character) : char.ToLowerInvariant(Event.current.character)); Event.current.Use(); }
        float k = Math.Max(1, Screen.height / 900f), w = Screen.width / k, h = Screen.height / k;
        GUI.matrix = Matrix4x4.Scale(new Vector3(k, k, 1));
        if (dark == null) { dark = new Texture2D(1, 1); dark.SetPixel(0, 0, new Color(0.125f, 0.133f, 0.157f)); dark.Apply(); }
        GUI.DrawTexture(new Rect(0, 0, w, h), dark);
        const float PANEL = 310;
        if (shown != null)
        {
            float vw = w - PANEL - 32, vh = h - 32 - (voice != null && set.strip ? STRIP : 0), fit = Math.Min(vw / W, vh / H), dw = W * fit, dh = H * fit;
            var view = new Rect(16 + (vw - dw) / 2, 16 + (vh - dh) / 2, dw, dh);
            GUI.DrawTextureWithTexCoords(view, shown, set.mirror && !Facing ? new Rect(1, 0, -1, 1) : new Rect(0, 0, 1, 1), set.background == "clear");
            if (cards.Visible && Event.current.type == EventType.Repaint) Graphics.DrawTexture(view, over, post, 2); // words are never mirrored
        }
        if (voice != null && set.strip) TimelineStrip(new Rect(16, h - STRIP, w - PANEL - 32, STRIP - 8));
        GUILayout.BeginArea(new Rect(w - PANEL, 12, PANEL - 12, h - 24));
        bool busy = recorder != null || saving != null;
        GUI.enabled = saving == null;
        GUI.backgroundColor = new Color(1, 0.3f, 0.3f);
        if (GUILayout.Button(recorder != null ? "Stop" : "Record", GUILayout.Height(44))) ToggleRecord();
        GUI.backgroundColor = Color.white; GUI.enabled = true;
        GUILayout.Label(Status(), GUILayout.Height(54));
        if (GUILayout.Button("Open video folder")) { Directory.CreateDirectory(Folder); Application.OpenURL("file:///" + Folder.Replace('\\', '/')); }
        if (Event.current.type == EventType.Layout && openTab >= 0) { set.tab = openTab; openTab = -1; scroll = default; Keep(); }
        int tab = Math.Clamp(set.tab, 0, TABS.Length - 1), to = GUILayout.Toolbar(tab, TABS); if (to != tab) openTab = to;
        scroll = GUILayout.BeginScrollView(scroll);
        GUI.changed = false;
        var worn = set.worn;
        string[] glasses = { "off", "up", "down" };
        void Switch(char key, string name) { bool on = Worn(name); if (GUILayout.Toggle(on, $"{Cap(name)}{(name == "goggles" ? " " + glasses[worn.goggles] : "")} {char.ToUpper(key)}", "Button") != on) Wear(name); }
        if (tab == 0) // ----- Talk
        {
            VoicePanel();
            GUI.enabled = !busy;
            GUILayout.Label("Shape");
            set.tall = GUILayout.SelectionGrid(set.tall ? 1 : 0, new[] { "Wide 16:9", "Tall 9:16" }, 2) == 1;
            GUILayout.Label("Background");
            var kinds = Scenes.NAMES.Concat(new[] { "green", "plain", "clear" }).ToArray();
            set.background = kinds[GUILayout.SelectionGrid(Math.Max(0, Array.IndexOf(kinds, set.background)), Scenes.NAMES.Select(Cap).Concat(new[] { "Green screen", "Plain color", "See-through" }).ToArray(), 2)];
            if (set.background == "plain") set.plain = Swatch("Plain color", set.plain);
            if (set.background == "clear") set.webm = GUILayout.Toggle(set.webm, " Save a WebM too (for Unity, Scene-Generator)");
            GUI.enabled = true;
        }
        else if (tab == 1) // ----- Act
        {
            GUILayout.Label("Mood");
            int m = Array.IndexOf(Character.MOOD_NAMES, mood), pick = GUILayout.SelectionGrid(m, Character.MOOD_NAMES.Select((x, i) => $"{Cap(x)}  {(i < 8 ? (i + 1).ToString() : i == 8 ? "Alt 9" : "Alt 0")}").ToArray(), 2);
            if (pick != m) Feel(pick);
            PresentPanel();
            if (set.small)
            {
                GUILayout.Label("He keeps doing this (hold Ctrl)");
                GUILayout.BeginHorizontal(); foreach (var (key, name) in Blocky.DOINGS.Take(3)) Doing(key, name, blocky.Doing == name); GUILayout.EndHorizontal();
                GUILayout.BeginHorizontal(); foreach (var (key, name) in Blocky.DOINGS.Skip(3).Take(3)) Doing(key, name, blocky.Doing == name); GUILayout.EndHorizontal();
                GUILayout.Label("What he draws (Ctrl D)");
                var sheets = Sheets.Prepend("").ToArray(); int was = Math.Max(0, Array.IndexOf(sheets, set.draws)), take = GUILayout.SelectionGrid(was, sheets.Select(n => n == "" ? "His ideas" : Cap(n)).ToArray(), 3, GUILayout.Width(272)); if (take != was) { set.draws = sheets[take]; Keep(); }
                if (GUILayout.Button("Open drawing folder")) { Directory.CreateDirectory(drawings.Folder); Application.OpenURL("file:///" + drawings.Folder.Replace('\\', '/')); }
                GUILayout.Label("Goes with anything (hold Ctrl)");
                GUILayout.BeginHorizontal(); foreach (var (key, name) in Blocky.SWITCHES) Doing(key, name, On(name)); GUILayout.EndHorizontal();
                if (blocky.Social) { GUILayout.Label($"Battery lasts {set.lasts:0} seconds of talking"); set.lasts = GUILayout.HorizontalSlider(set.lasts, 15, 600); }
                GUILayout.Label("Door at the edge (hold Ctrl)");
                GUILayout.BeginHorizontal(); foreach (var (key, name) in Blocky.DOINGS.Skip(6)) Doing(key, name, blocky.Place.ToString().ToLowerInvariant() == name); GUILayout.EndHorizontal();
                void Doing(char key, string name, bool on) { if (GUILayout.Toggle(on, $"{Cap(name)}  {key}", "Button") != on) Do(name); }
                GUILayout.Label("Faces (hold Shift)");
                if (Keys(Blocky.POSES.Where(p => Blocky.FACES.Contains(p.key)).Select(p => (p.key, p.name)), 3) is { } f) Act(f);
                GUILayout.Label("Props and more (hold Ctrl)");
                if (Keys(Blocky.PROPS.Select((n, i) => ((char)('⑴' + i), n)), 2) is { } o) Prop(o);
                GUILayout.Label("Poses (press the key)");
                if (Keys(Blocky.POSES.Where(p => char.IsLower(p.key)).Select(p => (p.key, p.name)), 4) is { } a) Act(a);
                GUILayout.Label("Hold Shift for these");
                if (Keys(Blocky.POSES.Where(p => char.IsUpper(p.key)).Select(p => (p.key, p.name)), 3) is { } b) Act(b);
                GUILayout.Label("Ninja (Ctrl + Shift + 1 to 9)");
                if (Keys(Blocky.NINJA.Select(n => ('\0', n)), 2) is { } nin) Act(nin);
            }
        }
        else if (tab == 2) // ----- Look
        {
            if (set.small)
            {
                GUILayout.Label("Switch on and off");
                GUILayout.BeginHorizontal(); foreach (var (key, name) in TOGGLES.Skip(2)) Switch(key, name); if (GUILayout.Toggle(set.headset, "Headset M", "Button") != set.headset) Wear("mask"); GUILayout.EndHorizontal();
                var masks = Blocky.MASKS.Prepend("").ToArray(); int wm = Math.Max(0, Array.IndexOf(masks, set.mask)), tm = GUILayout.SelectionGrid(wm, masks.Select(n => n == "" ? "No mask" : Cap(n)).ToArray(), 2, GUILayout.Width(272)); if (tm != wm) set.mask = masks[tm];
                set.headband = GUILayout.Toggle(set.headband, " Headband with my village");
                GUILayout.Label("Village: click to stamp its sign behind him"); if (Keys(Blocky.CLANS.Select(n => ('\0', n)), 3) is { } cl) { set.clan = cl; Moment("clan " + cl); }
            }
            set.amount = Slide("Mood effects amount", set.amount, 0, 2);
            set.zoom = Slide("Zoom", set.zoom, 0.6f, 2);
            set.accent = Swatch("Glow color", set.accent);
        }
        else if (tab == 3) // ----- Extras
        {
            CardPanel();
            if (set.small)
            {
                GUILayout.Label("Anime moments (Alt + 1 to 6)");
                if (Keys(Moments.ALL.Select(m => ('\0', m.name)), 3) is { } am) Moment(am);
                GUILayout.BeginHorizontal(); GUILayout.Label("He shouts", GUILayout.Width(70)); set.shout = GUILayout.TextField(set.shout, 12); GUILayout.EndHorizontal();
            }
            GUILayout.Label("Effects");
            GUILayout.BeginHorizontal(); foreach (var (key, name) in SHOTS) if (GUILayout.Button($"{Cap(name)} {char.ToUpper(key)}")) Shoot(name); GUILayout.EndHorizontal();
            if (Keys(particles.Names.Where(p => !char.IsUpper(p.key)), 3) is { } fx) Fx(fx);
            GUILayout.Label("Hold Shift for these");
            if (Keys(particles.Names.Where(p => char.IsUpper(p.key)), 3) is { } fx2) Fx(fx2);
        }
        else // ----- Setup
        {
            Texture cam = webcam != null ? webcam : player != null ? player.targetTexture : null;
            if (cam != null) { var r = GUILayoutUtility.GetRect(100, 160); GUI.DrawTextureWithTexCoords(new Rect(r.x, r.y, Math.Min(r.width, 284), 160), cam, new Rect(1, 0, -1, 1)); }
            GUILayout.Label("How loud the voice is");
            GUILayout.HorizontalSlider(level, 0, 1);
            GUI.enabled = !busy;
            if (clip == null)
            {
                foreach (var d in Pick("Camera", cams, webcam != null ? webcam.deviceName : "")) { set.camera = d; Keep(); if (tracker != null) blocked = ""; OpenCamera(); }
                foreach (var d in Pick("Microphone", mics, micName ?? "")) { set.mic = d; Keep(); OpenMic(); }
            }
            GUI.enabled = true;
            if (set.small)
            {
                set.react = GUILayout.Toggle(set.react, " Big smile, shock or anger plays a pose");
                set.moves = GUILayout.Toggle(set.moves, " Camera moves in on poses");
            }
            set.hands = GUILayout.Toggle(set.hands, " Move hands and arms (G)");
            set.signs = GUILayout.Toggle(set.signs, " Hand signs set off effects (F)");
            GUILayout.Label("Hold your hand up: fist, open palm or peace sign");
            set.auto = GUILayout.Toggle(set.auto, " Pick mood from my face");
            if (GUILayout.Button("Set my resting pose (C)")) needRest = true;
            set.mirror = GUILayout.Toggle(set.mirror, " Mirror my view (not the video)");
            set.strength = Slide("Expression strength", set.strength, 0.5f, 2);
            set.delay = Slide("Voice delay, ms", set.delay, 0, 300, "0");
        }
        if (GUI.changed) Keep();
        GUILayout.EndScrollView();
        GUILayout.EndArea();
    }

    static string Keys(IEnumerable<(char key, string name)> list, int wide) // buttons with their key; the name that was clicked
    {
        var all = list.ToArray(); int hit = GUILayout.SelectionGrid(-1, all.Select(p => p.key == 0 ? Cap(p.name) : $"{Cap(p.name)}  {(Blocky.FACES.Contains(p.key) ? (char)('1' + Blocky.FACES.IndexOf(p.key)) : p.key is >= '⑴' and <= '⑻' ? (char)('1' + p.key - '⑴') : char.ToUpper(p.key))}").ToArray(), wide, GUILayout.Width(272));
        return hit >= 0 ? all[hit].name : null;
    }

    static readonly string[] Digits = Enumerable.Range(1, 8).Select(i => i.ToString()).ToArray();
    static string Cap(string s) => char.ToUpper(s[0]) + s.Substring(1);
    bool Worn(string n) => n == "hood" ? (set.small ? set.extra : set.worn).hood : n == "horns" ? (set.small ? set.extra : set.worn).horns : n == "halo" ? (set.small ? set.extra : set.worn).halo : n == "goggles" ? set.worn.goggles > 0 : set.worn.mask;
    static float Slide(string label, float v, float lo, float hi, string f = "0.00") { GUILayout.Label($"{label}: {v.ToString(f)}"); return GUILayout.HorizontalSlider(v, lo, hi); }
    static IEnumerable<string> Pick(string label, string[] names, string now)
    {
        GUILayout.Label(label);
        int at = Array.IndexOf(names, now), to = GUILayout.SelectionGrid(at, names, 1);
        if (to != at && to >= 0) yield return names[to];
    }
    static string Swatch(string label, string hex)
    {
        var c = Hex(hex);
        GUILayout.Label($"{label}: #{hex}");
        var r = GUILayoutUtility.GetRect(100, 8); var was = GUI.color; GUI.color = c; GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = was;
        c.r = GUILayout.HorizontalSlider(c.r, 0, 1); c.g = GUILayout.HorizontalSlider(c.g, 0, 1); c.b = GUILayout.HorizontalSlider(c.b, 0, 1);
        return ColorUtility.ToHtmlStringRGB(c).ToLowerInvariant();
    }

    void Act(string name) { blocky.Play(name); foreach (var fx in Array.Find(Blocky.POSES, p => p.name == name).pose.fx) particles.Fire(fx); reactedAt = Now; Say("pose " + name); Noise(name); } // asked for by hand: the face may not replace it for a while

    void Prop(string name) // Ctrl + 1 to 8
    {
        if (!set.small) { Note("Only blocky you has props."); return; }
        if (name is "desk" or "typing") { blocky.Place = Blocky.Spot.Stage; if (blocky.Doing == "code") blocky.Desk = blocky.Typing = false; blocky.Doing = null; deskByCode = false; }
        if (name == "typing") { blocky.Typing = !blocky.Typing; blocky.Desk |= blocky.Typing; Say("typing " + blocky.Typing); }
        else if (name == "desk") { blocky.Desk = !blocky.Desk; blocky.Typing = false; Say("desk " + blocky.Desk); Noise(name); }
        else Act(name);
    }

    void Do(string name) // Ctrl + letter
    {
        if (!set.small) { Note("Only blocky you can do this."); return; }
        if (Blocky.SWITCHES.Any(s => s.name == name))
        {
            bool on = !On(name);
            if (name == "music") blocky.Music = on; else if (name == "battery") blocky.Social = on; else { swings = on; swingAt = 0; if (!on) mood = "calm"; }
            if (set.noises) Play(on ? "pop" : "whoosh"); Say($"{name} {on}"); return;
        }
        if (deskByCode) blocky.Desk = deskByCode = false;
        if (name is "peek" or "hide")
        {
            var to = name == "peek" ? Blocky.Spot.Peek : Blocky.Spot.Hide;
            blocky.Place = blocky.Place == to ? Blocky.Spot.Stage : to; blocky.Doing = null; blocky.Desk = blocky.Typing = false;
            Say("place " + blocky.Place); return;
        }
        blocky.Doing = blocky.Doing == name ? null : name; blocky.Place = Blocky.Spot.Stage; blocky.Typing = false; if (name == "draw") blocky.Desk = false;
        if (blocky.Doing == "code") { deskByCode = !blocky.Desk; blocky.Desk = blocky.Typing = true; }
        if (set.noises) Play(blocky.Doing == null ? "whoosh" : "pop"); Say("doing " + blocky.Doing);
    }

    bool On(string name) => name == "music" ? blocky.Music : name == "battery" ? blocky.Social : swings;

    void Feel(int i) { set.auto = swings = false; mood = Character.MOOD_NAMES[i]; Keep(); } // by hand: stop following the face

    void Key(char key)
    {
        if (key == 'c') needRest = true;
        else if (key == 'g') { set.hands = !set.hands; Keep(); }
        else if (key == 'f') { set.signs = !set.signs; Keep(); }
        else if (TOGGLES.TryGetValue(key, out var thing)) Wear(thing);
        else if (SHOTS.TryGetValue(key, out var shot)) Shoot(shot);
        else if (Array.Find(PRESENT, c => c.key == key).name is { } show) Present(show);
        else if (Array.Find(Cards.KEYS, c => c.key == key).name is { } card) Card(card);
        else if (Array.Find(Sounds.KEYS, c => c.key == key).name is { } noise) Play(noise);
        else if (set.small && Array.Find(Blocky.POSES, p => p.key == key).name is { } act) Act(act);
        else if (particles.Names.Find(p => p.key == key).name is { } fx) Fx(fx);
        else if (own.Find(o => o.key == key).name is { } mine) Play(mine);
        else if (char.IsUpper(key)) Key(char.ToLowerInvariant(key)); // Shift with nothing on it: the plain key
        else if (key >= '1' && key <= '8') Feel(key - '1');
    }

    // ---------- test runs: Avatar.exe -clip face.mp4 -out folder -do "1:4 3:rec 8:rec 9:shot 10:quit" ----------
    // A clip stands in for the camera ("-clip none": as if there is none), no mic is opened and no settings are saved. -beep adds a test tone, -zoom/-bg/-look set the start.
    string clip, outFolder;
    bool beep;
    readonly Queue<(double at, string what)> todo = new();
    VideoPlayer player;
    Texture2D reader;
    long lastFrame = -1;
    double beganAt, worst;
    int seenCount, drawn;

    void ReadArgs()
    {
        var a = Environment.GetCommandLineArgs();
        string Arg(string n) { int i = Array.IndexOf(a, n); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
        clip = Arg("-clip"); outFolder = Arg("-out"); beep = a.Contains("-beep");
        if (clip == null) return;
        if (Arg("-zoom") is { } z) set.zoom = float.Parse(z, CultureInfo.InvariantCulture);
        if (Arg("-lasts") is { } la) set.lasts = float.Parse(la, CultureInfo.InvariantCulture);
        if (Arg("-bg") is { } b) set.background = b;
        if (Arg("-look") is { } o) { int i = int.Parse(o) - 1; set.small = i == 8; set.auto = set.small; i = Math.Min(i, 7); set.worn.look = set.worn.outfit = set.worn.maskOf = i; var l = Character.Looks[i]; set.worn.mask = l.mask > 0; set.worn.hood = l.hood > 0; set.worn.goggles = l.goggles; }
        set.name = Arg("-name") ?? set.name; set.line = Arg("-line") ?? set.line; set.says = Arg("-says")?.Replace('|', '\n') ?? set.says; set.hear = a.Contains("-hear");
        set.foreign = a.Contains("-foreign"); if (Arg("-lively") is { } lv) set.lively = int.Parse(lv);
        set.tall = a.Contains("-tall");
        if (Arg("-voice") is { } sound) Read(sound);
        foreach (var x in (Arg("-do") ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries)) { var p = x.Split(':'); todo.Enqueue((double.Parse(p[0], CultureInfo.InvariantCulture), p[1])); }
    }

    void Say(string text) { if (clip != null) Debug.Log($"[studio] {(Now - beganAt) / 1000:0.0}s {text}"); }

    void OpenClip()
    {
        player = gameObject.AddComponent<VideoPlayer>();
        player.source = VideoSource.Url; player.url = clip; player.isLooping = true; player.audioOutputMode = VideoAudioOutputMode.None;
        player.renderMode = VideoRenderMode.RenderTexture; player.targetTexture = new RenderTexture(1280, 720, 0); player.aspectRatio = VideoAspectRatio.FitInside;
        player.Play();
    }

    void ReadClip(double now)
    {
        if (player.frame < 1 || player.frame == lastFrame) return;
        lastFrame = player.frame;
        if (beganAt == 0) beganAt = now;
        var t = player.targetTexture;
        reader ??= new Texture2D(t.width, t.height, TextureFormat.RGBA32, false);
        RenderTexture.active = t; reader.ReadPixels(new Rect(0, 0, t.width, t.height), 0, 0); RenderTexture.active = null;
        pixels = reader.GetPixels32();
        tracker.Send(pixels, t.width, t.height, now, set.hands);
    }

    void Script(double now)
    {
        while (beganAt > 0 && todo.Count > 0 && (now - beganAt) / 1000 >= todo.Peek().at)
        {
            string what = todo.Dequeue().what;
            if (what == "rec") { if (recorder != null) Say($"stop: {recorder.Asked} frames, worst gap {worst:0} ms, {1000 / drawMs:0.0} fps, tracker {tracker?.Ms:0} ms"); worst = 0; ToggleRecord(); }
            else if (what == "talk") Talk(true);
            else if (what == "play") PlayPause();
            else if (what == "ask") File.WriteAllText(Path.Combine(outFolder, "ask.md"), ForAI());
            else if (what == "answer") FromAI(File.ReadAllText(Path.Combine(outFolder, "answer.txt")));
            else if (what.StartsWith("tab_")) openTab = what[4] - '0';
            else if (what == "status") Say("status: " + Status());
            else if (what == "reread") Read(voiceFile);
            else if (what == "undo") Undo();
            else if (what == "drop") Drop();
            else if (what.StartsWith("go_")) Go(double.Parse(what.Substring(3), CultureInfo.InvariantCulture));
            else if (what.StartsWith("add_")) Add(what.Substring(4));
            else if (what == "down") scroll.y += 700; // panel, for checks
            else if (what is "left" or "middle" or "right") Stand(what == "left" ? -1 : what == "right" ? 1 : 0);
            else if (Blocky.PROPS.Contains(what.Replace('_', ' '))) Prop(what.Replace('_', ' '));
            else if (Blocky.DOINGS.Concat(Blocky.SWITCHES).Any(d => d.name == what)) Do(what);
            else if (Moments.Known(what.Replace('_', ' '))) Moment(what.Replace('_', ' '));
            else if (what.StartsWith("mood_")) Feel(Array.IndexOf(Character.MOOD_NAMES, what.Substring(5)));
            else if (what.StartsWith("wear_")) { var x = what.Substring(5).Replace('_', ' '); if (x == "headband") set.headband = !set.headband; else set.mask = x == "none" ? "" : x; }
            else if (Blocky.POSES.Any(p => p.name == what.Replace('_', ' '))) Act(what.Replace('_', ' '));
            else if (what.StartsWith("bg_")) set.background = what.Substring(3).Replace('_', ' ');
            else if (what.StartsWith("point_")) Aim(what.Replace('_', ' '));
            else if (what == "shot") Shot($"shot_{drawn}");
            else if (what == "ui") ScreenCapture.CaptureScreenshot(Path.Combine(outFolder, $"ui_{drawn}.png"));
            else if (what == "quit") { Say($"faces read {seenCount}, drawn {drawn}"); Application.Quit(); }
            else Key(what[0]);
        }
    }

    void Shot(string name)
    {
        var tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
        RenderTexture.active = Picture; tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(outFolder, name + ".png"), tex.EncodeToPNG());
        Destroy(tex);
    }
}
