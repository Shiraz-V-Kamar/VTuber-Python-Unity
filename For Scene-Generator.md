# Using the blocky character in Scene-Generator

Written 27 December 2026, for whoever adds him there (you, or an AI working in that project).

## Decision: keep two projects, bring him in as video clips

| | Export him as clips | Merge the code |
|---|---|---|
| Work | One small change in Scene-Generator (done) | A rewrite of large parts of about 5,700 lines |
| Risk | Low: neither project can break the other | High: both change at once |
| Later changes to him | Record the clip again | Keep two copies in step |
| He walks behind 3D objects, gets the scene's light | No, he lies on top of the 3D picture | Yes |

Why merging is expensive:

1. **Time works differently.** Scene-Generator draws any moment in any order (`Director.Evaluate(t)` depends only on `t`). He carries movement over from frame to frame: springs, blinking, sparks. Jumping to second 12 would give a different picture each time.
2. **Drawing works differently.** He is drawn in flat screen pixels by his own `Pen.cs` and `Pen.shader`. Scene-Generator's characters are 3D cut-outs made by `Ink.cs`, in the URP render pipeline.
3. **He needs parts it does not have:** the MediaPipe camera package, lip sync, and his own timeline.

Both projects use Unity 6000.3.6f1.

## What to change in Scene-Generator

**Clips with a background work today.** Import the MP4, put the effect `Clip Full Screen` or `Clip Card` on the shot and choose the clip.

**Clips with a see-through background work too**, since 27 December 2026. Only `Assets/ComicStudio/Runtime/ClipStore.cs` changed: it now keeps the transparency. The change is not committed there yet.

1. Record him with **See-through**, with **Save a WebM too** ticked. You get a `.mov` for video editors and a small `.webm`.
2. In Scene-Generator, add the `.webm` as a clip and pick **Full screen**. He then stands over the 3D scene and under the words.

Older recordings have only the `.mov`. Convert one like this:

```powershell
ffmpeg -i 'in.mov' -c:v libvpx -pix_fmt yuva420p -auto-alt-ref 0 -b:v 12M -crf 8 -c:a libvorbis 'out.webm'
```

Do not add the `.mov` in that window: it becomes a normal MP4 and the see-through part is lost. `Clip Card` draws a white card behind the picture, so it does not suit see-through clips.

## How to make a clip of him

1. Open `Avatar.exe` and choose the blocky character.
2. Under **Background**, pick **See-through** for a cut-out clip (`.mov`, about 20 MB per second), or a scene for a full picture (`.mp4`).
3. Pick the format, wide or tall. Tall needs its own recording.
4. Choose the voice file for that shot and set up the timeline, or paste one written by an AI.
5. Press **Record it**. The clip starts and ends with the voice, so one voice file per shot is easiest to line up.

Checked: a see-through recording keeps his fire, glow and cat. Scenes are hidden in it, because the place comes from Scene-Generator.

## What he can do

The full list with every name is in `unity/Assets/Studio/Resources/AI Guide.md`. Give that file to the AI that writes the script.

| Group | What there is |
|---|---|
| Moods | calm, joy, smug, rage, sad, shock, love, void, inferno (burning skull and leather jacket), zapped (skeleton in lightning) |
| Things to do | overthink, code, draw (also your own pictures), read, watch, gloomy, desk, typing, peek and hide behind a door |
| Gestures | wave, point, cheer, laugh, cry, shrug, facepalm, coffee, phone, heart hands, bow and more |
| Ninja | hand signs, kunai, shuriken, fireball, lightning hand, wind ball, water wave, clones, log swap, earth wall, shadow bind, ice spikes |
| To wear | hood, horns, halo, headset, headband with one of six village signs, ninja, fox and oni mask |
| Anime moments | focus lines, impact, cut in, eye glint, a shouted word, village sign |
| Company | his black cat: walks in, sits beside him, leaves |
| Other effects | confetti, stars, hearts, snow, rain, fire, smoke, lightning and more; popups, speech bubbles, sounds |
| Places | room, bedroom, studio, and nine anime backgrounds: speed lines, power up, dark aura, sparkle dream, sun rays, comic dots, waves, red moon, thunder |

## How he is designed, if you ever draw him as a real 3D character there

- Flat shapes with slightly rounded corners, one lit side and one dark side. No outlines.
- Big head, small body. Big dark hair with red tips, full beard, white square glasses, dark jacket, red cords, black trousers, black and white shoes.
- Colours: hair `#1c1220` to deep red, jacket `#2d2c3b`, red `#ff2b40`, skin `#bd7d55`, glasses `#ece6f2`.
- `CharacterRecipe` has no blocky head, glasses or such hair yet. A simple version could use its **Your own art (SVG paths)** list. It would not have his moves.
