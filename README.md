# Avatar recorder: act on camera, get a talking character video

A drawn character copies your face and hands, plays poses and effects on key presses, and is recorded as a video file. He can also talk from a voice file, with no camera. In the app, your camera picture and voice never leave your computer.

![The blocky character in a wide and a tall video](Images/blocky.jpg)

| Part of this repo | What it is |
|---|---|
| [`unity/`](#avatar-app-unity) | **The avatar app. Start here** |
| [`designs/`](designs) | Demo videos of the blocky character |
| [`studio/`](#avatar-recorder-in-the-browser-older-character) | Older browser version, still works |
| [`vtuber.py`](#send-tracking-to-another-app-vmc) | Sends face tracking to Warudo, VSeeFace and others |

| Branch | What is in it |
|---|---|
| `main` | The current app |
| `close-up` | The app with an extra chest-up close-up of the blocky character |

## Avatar app (Unity)

Webcam and mic in, talking character out, saved as a video file. He is a small blocky man with big springy poses. Flat drawn art with real depth, so it turns with your head.

Needs Unity 6000.3.6f1 and [ffmpeg](https://ffmpeg.org) on the PATH.

1. `python unity/setup.py` once. It downloads the tracker plugin, the face and hand models and the lip sync tool.
2. Open the `unity` folder in Unity and pick the menu **Studio > Build Avatar.exe**. The app lands in `unity/Builds`.
3. Start `Avatar.exe`.
   - **With a voice file, no camera needed:** see [Talk from a recording](#talk-from-a-recording).
   - **With a camera:** relax your face, look at the camera and press **C**. Then **Record**, act, **Stop**.
4. Press **Open video folder**. Your file is in `Videos/Avatar`.

| Tab | What is in it |
|---|---|
| Talk | Voice file, wide or tall, background |
| Act | Moods, standing, pointing, pictures, things he does, poses, ninja |
| Look | Hood, horns, halo, masks, headband, zoom, glow color |
| Extras | Pop-ups, sounds, anime moments, effects |
| Setup | Camera, microphone, hands, hand signs, mirror, voice delay |

### The blocky character

Your face, head and hands move it. Keys play a pose on top; your lips keep moving.

| Key | Pose | Key | Pose |
|---|---|---|---|
| A | Wave | K | Shock |
| S | Point | L | Angry |
| D | Cheer | P | Peace sign |
| J | Think | B | Dance (5 seconds) |
| Shift A | Clap | Shift L | Cry |
| Shift S | Shrug | Shift P | Thumbs up |
| Shift D | Laugh | Shift B | Cool: sunglasses |
| Shift J | Idea | Shift N | Nap |
| Shift K | Mind blown | Shift H | Facepalm |
| Shift 1 | Wink | Shift 5 | Scared |
| Shift 2 | Cringe | Shift 6 | Bored |
| Shift 3 | Nervous | Shift 7 | Proud |
| Shift 4 | Blush | Shift 8 | Confused |

| Key | Effect | Key | Effect | Hand sign |
|---|---|---|---|---|
| Y | Confetti | 9 | Fire | Open palm: confetti |
| U | Stars | 0 | Rain | Peace sign: stars |
| I | Hearts | Z | Poof | Fist: fire |
| Shift Y | Snow | Shift Z | Bolts | |
| Shift U | Coins | Shift M | Music notes | |
| Shift I | Bubbles | X | Petals | |

A big smile, a shocked face or an angry face changes the mood and plays its pose by itself. Switch that off with **Big smile, shock or anger plays a pose**. Picking a mood by hand (1 to 8) stops the app from reading moods off your face; **Pick mood from my face** turns it back on.

**Make your own effect in Unity:** copy a prefab in `unity/Assets/Studio/Resources/Effects`, change its Particle System, and name it key, space, name (`. leaves`). A capital letter means Shift. It gets a key and a button by itself. Order in Layer below 0 draws it behind the character. Then build again. These effects also work on the other characters.

Shapes, poses and moods are in `Blocky.cs`. Mask and goggles are for the characters below only.

### Hood, horns, halo and headset

| Key | Switch |
|---|---|
| H | Hood up or down |
| N | Horns on or off |
| O | Broken halo on or off |
| M | Headset on or off |

They mix freely, work while recording, and are remembered next time.

### Draw, read, watch, code, think, and the door (hold Ctrl)

| Key | What he does, until you press it again |
|---|---|
| Ctrl D | Draws on an easel: his own ideas, or your drawing |
| Ctrl R | Reads a book. Works at the desk too |
| Ctrl W | Watches a film with popcorn. With a big picture up, he looks at it |
| Ctrl C | Codes on a laptop at the desk. The code shows beside him |
| Ctrl T | Overthinks: thoughts pile up around his head until they pop |
| Ctrl G | Gloomy: a small rain cloud over him |
| Ctrl P | Goes to a door at the edge, opens it and peeks out |
| Ctrl H | Hides behind the closed door |

From Hide, Ctrl P opens the door. Press the key that is on once more and he comes back.
The door is on the side where he stands: right, or left after Shift + Left arrow.
While he is busy, his face still follows you, and your own hands win when the camera sees them.
At the door one hand holds the door; the other one is yours.

**Your own drawings:** press **Open drawing folder** and put a picture in (PNG, JPG, WebP and more). Pick it under **What he draws**. He draws its lines one by one, then the colors come in. Dark lines on white work best.
In a timeline, `my dog.png` is `does draw my dog`. An AI can also make up a drawing in its answer; **Paste from AI** puts it in the same folder.

His own ideas are in `Things.cs`. Finding the lines in a picture is in `Drawings.cs`. Code, thoughts and the cloud are in `Mind.cs`; change `PROGRAMS` and `THOUGHTS` there for your own words.

### Music, mood swings and the social battery (hold Ctrl)

These go together with anything above.

| Key | Switch |
|---|---|
| Ctrl L | Listens to music: headset, nodding, notes. It plays no song; add yours when you edit |
| Ctrl S | Mood swings: a new mood every 2 to 5 seconds. Keys 1 to 8 stop it |
| Ctrl B | Social battery. Talking drains it. When it is empty his hood goes up until it is half full |

The battery fills fast while he hides (Ctrl H), and slowly while he draws, reads, codes or has music on.
Set how long it lasts in the panel: 15 seconds to 10 minutes of talking.

### Scenes

Three places behind him: **Room**, **Bedroom** (night, a corner desk with his PC, a mattress on the floor) and **Studio** (paintings, a video light). Pick one under **Background**, or switch between them on the timeline. They work wide and tall.
Green screen and see-through hide the scenes. The drawings are in `Scenes.cs`.

### Anime looks

Nine more backgrounds that show a feeling, in the same list: **Speed lines**, **Power up**, **Dark aura**, **Sparkle dream**, **Sun rays**, **Comic dots**, **Waves**, **Red moon** and **Thunder**.
Five moments on top of any background. Hold Alt:

| Key | Moment | What you see | In a timeline |
|---|---|---|---|
| Alt 1 | Focus lines | Sharp lines point at his face | `effect focus lines` |
| Alt 2 | Impact | A short black and white hit | `effect impact` |
| Alt 3 | Cut in | A strip with his eyes slides across | `effect cut in` |
| Alt 4 | Eye glint | It gets dark, a light runs over his eyes | `effect eye glint` |
| Alt 5 | Shout | Your word, big behind him. Type it under **He shouts** | `effect shout bam` |
| Alt 6 | Cat | His small black cat walks in, sits beside him and leaves. In the bedroom it also comes by itself and naps on the blanket | `effect cat` |

Impact plays at most once a second, because fast flashes can harm some viewers. All of it is in `Anime.cs`.

### Transformations

| Mood | Key | What happens |
|---|---|---|
| Inferno | Alt 9 | Super anger: his head is a burning skull, his hands are bones |
| Zapped | Alt 0 | Super shock: electricity, and you see his skeleton twice a second |

Press 1 for calm again. They are in `Forms.cs`.

### Ninja

| Ctrl + Shift | What he does | Ctrl + Shift | What he does |
|---|---|---|---|
| 1 | Hand signs | 6 | Wind ball |
| 2 | Kunai | 7 | Water wave |
| 3 | Throws shuriken | 8 | Clones |
| 4 | Fireball | 9 | Log swap |
| 5 | Lightning hand | | |

Three more have a button but no key: earth wall, shadow bind and ice spikes. They are in `Jutsu.cs`.

A jutsu starts with hand signs by itself. In a timeline they are poses: `pose fireball`.
In the panel: three masks (ninja, fox, oni), a headband, and six village signs from Naruto: leaf, sand, mist, cloud, stone and sound. Clicking one stamps it behind him and puts it on the headband. In a timeline: `effect clan leaf`. They are redrawn as fan art in `Ninja.cs`; the designs belong to the makers of Naruto.

### Wide or tall

He works in both: **16:9** for YouTube, **9:16** for Shorts, Reels and TikTok. Pick the shape in the panel before you record.
In tall he comes closer to the camera and pop-ups move to the middle. A big picture sits above his head.

### Props and more gestures (hold Ctrl)

| Key | What he does |
|---|---|
| Ctrl 1 | Desk with keyboard and cup. Again: away |
| Ctrl 2 | Types until you press it again. Brings the desk |
| Ctrl 3 | Drinks coffee |
| Ctrl 4 | Looks at his phone |
| Ctrl 5 | Stop hand |
| Ctrl 6 | Shush |
| Ctrl 7 | Heart hands |
| Ctrl 8 | Bow |

These work with the blocky character. All other poses work at the desk too.

### He gestures by himself

While a voice file talks, the blocky character moves by himself. He listens for words and picks a fitting pose:

| You say | He does |
|---|---|
| hi, welcome, see you, bye | Waves |
| first, second, third | Counts |
| idea, mistake, crazy, love, funny, careful | Light bulb, facepalm, mind blown, blush, laugh, nervous |
| subscribe, below, description | Points down |
| love you all, thanks for watching | Heart hands, bow |
| stop, quiet, coffee, phone | Stop hand, shush, drinks, looks at his phone |
| look, picture, check this | Points at the big picture, or to the side |

Between those, his hands move along with the voice.

- **Calm, Normal, Lively** in the panel sets how often he does it. The switch above turns it off.
- Your own pose keys go first. He waits three seconds after you press one.
- Words work in English only. For another language, tick the "not English" box: then he moves with the pauses instead.
- To add words, edit the list at the top of `unity/Assets/Studio/Gestures.cs` and build again.

### Presenter

| Key | What he does |
|---|---|
| Arrow keys | Point left, right, up or down |
| Shift + left or right arrow | Stand on that side |
| Shift + down arrow | Back to the middle |
| Shift C | Count: one, two, three. After 12 seconds it starts again at one |
| Shift V | Hold up a picture. Again: put it away |
| Shift O | Show the picture big. He steps aside and points at it |
| Shift X | Next picture |

Press **Open picture folder** and put pictures in (PNG, JPG, WebP and more). They come in the order of their file names.
Left and right mean left and right in the video. The preview stops acting as a mirror while this matters.

### YouTube pop-ups and sounds

These work with every character and are part of the video. The words are never mirrored.

| Hold Shift | Pop-up | Key | Sound | Key | Sound |
|---|---|---|---|---|---|
| Q | Subscribe | , | Pop | [ | Correct |
| W | Like | . | Whoosh | ] | Drums |
| E | Bell | / | Ding | - | Sparkle |
| R | All three | ; | Boom | = | Coin |
| T | Name bar | ' | Wrong | \\ | Sad |
| G | Speech bubble | | | | |

Type your name and bubble texts in the panel. Each line is one bubble; every press shows the next line. Press Escape to leave a text box, so the keys work again.
Pose and effect keys also make a sound. You can switch that off.

**Your own sounds:** press **Add my own sounds**, put files in, press **Load them**. Each file gets a button. For a key too, start the file name with a free key and a space: `( boing.mp3`. A file named like a built-in sound (`pop.mp3`) replaces it.
Wear headphones, or the microphone records the sounds a second time.

### Talk from a recording

The mouth can follow a voice file instead of the camera. It uses nine mouth shapes and works with every character.

1. In the app, in the **Talk** tab, press **Open voice folder** and put your file in. Sound and video files both work.
2. Pick the file. Wait for "is ready".
3. Press **Try it**, or **Record it**. The recording stops by itself at the end.

Pose, mood and effect keys work while it talks. With a camera on, your head and hands still move the character.
For better lips, add a `.txt` with the same name and the spoken words. For other languages, tick **The voice is not English**.
Changed the voice file or its `.txt`? Press **Read the voice again**.

### Timeline: change what he does, and when

Pick a voice file and a timeline opens under the picture. It is already filled in: poses, moods and things to do that fit your words.

| To do this | Do that |
|---|---|
| Watch it | **Space** plays and pauses |
| Jump to a point | Click the wave |
| Change something | Click its block, then pick another one below |
| Move it | Drag the block |
| Remove it | Click it, then **Delete** |
| Add something | Jump to the point, then press **+ Mood**, **+ Does**, **+ Pose**... |
| Take a change back | **Ctrl Z**, or **Undo** |
| Make the video | **Record it** |
| Let an AI do it | **Copy for AI**, paste it into a chat, copy the answer, **Paste from AI** |

| Row | What goes in it | How long |
|---|---|---|
| Scene | Room, bedroom, studio, and the nine anime backgrounds | Until the next one |
| Mood | Calm, joy, smug, rage, sad, shock, love, void, inferno, zapped | Until the next one |
| Does | Overthink, code, draw, read, watch, gloomy, desk, typing, peek, hide | Until the next one. "Nothing" ends it |
| Wear | Hood, horns, halo, headset, music, social battery, headband, masks: on or off | Until the next one |
| Stand | Left, middle, right | Until the next one |
| Pose, effect, popup, sound | All of the app's own | Once |
| Bubble | A speech bubble with your own words | Once |

- **Saved by itself** after every change, beside your voice file: `talk.wav` gets `talk.timeline.txt`. You can edit that file by hand too, also while the app is open: one line each, like `0:12.40 mood joy`. The app reads it again by itself.
- **Everything he can do**, explained for you and for an AI: [AI Guide](unity/Assets/Studio/Resources/AI%20Guide.md). With only a written script and no recording yet, give the AI that file.
- Instead of a time you can write words from your voice: `@"my idea" pose idea`.
- **Fill in again** starts over from your words. **Undo** brings your version back.
- Words are found in English only. For other languages it fills in a few poses; add the rest yourself.
- Poses, things to do and things to wear are for the blocky character. The rest works with every character.
- To teach it more words for things to do, edit `SCENES` in `unity/Assets/Studio/Timeline.cs` and build again.

### Good to know

The app used to have eight gas-mask characters. They are switched off, but their drawings (`Looks.json`, `Character.cs`) are still in the project.

See-through background saves a ProRes 4444 `.mov` (about 5 to 20 MB per second) for video editors, and a small `.webm` for Unity and Scene-Generator. The others save MP4.

If the disk gets full or the video breaks off, the recording stops at once and what there is stays in the folder as `.part` files.

- **Check:** menu **Studio > Run checks**.
- **Tracker:** [MediaPipeUnityPlugin](https://github.com/homuler/MediaPipeUnityPlugin) (MIT).
- **Lip sync:** [Rhubarb Lip Sync](https://github.com/DanielSWolf/rhubarb-lip-sync) (MIT) finds the mouth shapes. It runs on your computer; no sound is uploaded.

---

## Avatar recorder in the browser (older character)

Webcam and mic in, talking character out, saved as a video file. The default character is an original dark 2.5D design: a creature in a bone mask with burning eyes and a toothed jaw that moves when you talk. It is flat drawn art with real depth, so it turns with your head. Nothing to install except Python and Chrome or Edge.

```
python studio/studio.py
```

First run downloads a face model (4 MB) and a hand model (8 MB). Internet is needed at start, because the face tracker loads from a CDN.

1. Allow camera and microphone.
2. Relax your face, look straight at the camera and press **C** to set your resting pose.
3. Press **Record**, act, press **Stop**. The file lands in Downloads.

| Key | Mood | Key | Effect |
|---|---|---|---|
| 1 | Calm: drifting embers | Q | Lightning |
| 2 | Joy: closed happy eyes, sparkles | W | Glitch |
| 3 | Smug: half-closed eyes, one brow up | E | Shadow burst |
| 4 | Rage: blazing eyes, fire, shaking | R | Punch zoom |
| 5 | Sad: tears, rain | | |
| 6 | Shock: tiny pupils, speed lines | | |
| 7 | Love: heart eyes, floating hearts | | |
| 8 | Void: black eyes, cracks, smoke, glitches | | |

| Key | Look | Key | Look |
|---|---|---|---|
| H | Hood up or down | T | Next outfit: street, cyber, gothic |
| N | Horns on or off | M | Mask on or off (a face is underneath) |
| O | Broken halo on or off | C | Set resting pose |
| G | Hand and arm tracking on or off | F | Hand signs on or off |

| Hand sign | Effect, from that hand |
|---|---|
| Fist | Shadow burst and punch zoom |
| Open palm to the camera | Lightning |
| Peace sign | Hearts and sparks |

Hold the hand upright and still for about a third of a second. A sign fires once; lower the hand to fire it again. If your normal talking sets one off, press **F**. To change which effect a sign sets off, edit `SIGNS` in `studio/index.html`.

Every key also works while recording. Hood, mask and outfit changes hide behind a glitch and a puff of shadow. The last look is remembered.

Your own lips, blinks, gaze and head keep moving in every mood. **Pick mood from my face** switches between calm, joy, rage, sad and shock by itself.

| Background | File | Use it when |
|---|---|---|
| Dark room | MP4 (H.264) | You want the finished dark look |
| See-through | WebM (VP8 with alpha) | You place the character over other video, effects included |
| Green screen | MP4 (H.264) | The editor cannot read WebM. Set **Mood effects amount** to 0, because glows do not key cleanly |
| Plain color | MP4 (H.264) | You want a flat backdrop |

- **Other colors:** the **Glow color** picker changes eyes, streaks, horns and effects together.
- **Change the design:** the drawing is `studio/character.js`; mood faces are the `MOODS` table at the top, the starting look is `GEAR`, particles are in `studio/effects.js`, gloves and sleeves in `studio/hands.js`.
- **3D instead:** set **Style** to 3D (downloads a 23 MB sample), or drop any `.vrm` file on the page.
- **Lips and voice do not line up:** move the **Voice delay** slider.
- **Keep the window visible while recording.** Browsers stop drawing hidden tabs.
- **Hands:** sit far enough back that the camera sees them, and set **Zoom** to about 0.8 so raised arms fit. An arm drops out of frame when its hand is hidden. Very fast or edge-on hands can be missed for a moment.
- **Limits:** elbows are estimated, not tracked. The 3D style has no arm tracking. A take is held in memory until you press Stop, so keep takes under about 20 minutes.

Check: `node studio/test_mapping.js` and `node studio/test_hands.js` print `ok`.

Built on [MediaPipe](https://github.com/google-ai-edge/mediapipe) (Apache-2.0). The 3D style adds [three-vrm](https://github.com/pixiv/three-vrm) and [three.js](https://github.com/mrdoob/three.js) (both MIT) and a sample avatar from [52blendshapes-for-VRoid-face](https://github.com/hinzka/52blendshapes-for-VRoid-face), free for personal and commercial use.

---

## Send tracking to another app (VMC)

One Python file. Webcam → MediaPipe Face Landmarker (52 ARKit blendshapes + head pose) → [VMC protocol](https://protocol.vmc.info/). Any VMC app drives your avatar. No Unity project, no TCP server, no hand-tuned eye/mouth math.

```
pip install -r requirements.txt
python vtuber.py
```

First run downloads `face_landmarker.task` (~4 MB). Press `q` in the preview window to quit.

**Pick a receiver** (all free, all take VMC input on port 39539 by default):

| Avatar type | App | Where to turn on VMC receive |
|---|---|---|
| 3D VRM (easiest) | [Warudo](https://store.steampowered.com/app/2079120/Warudo/) | Mocap setup → add VMC receiver |
| 3D VRM | [VSeeFace](https://www.vseeface.icu/) | General settings → OSC/VMC → receive |
| Own Unity scene | [EVMC4U](https://github.com/gpsnmeajp/EasyVirtualMotionCaptureForUnity) | Add `ExternalReceiver` prefab |

Live2D? Use [VTube Studio](https://denchisoft.com/) — it has a built-in MediaPipe webcam tracker, so you do not need this script at all. The same goes for Warudo and VSeeFace if you are happy with their built-in tracking: this script is for when you want to own or customise the tracking.

| Option | Meaning |
|---|---|
| `--host IP` / `--port N` | VMC receiver address (default `127.0.0.1:39539`) |
| `--cam N` | camera index |
| `--no-mirror` | avatar copies you instead of mirroring |
| `--no-preview` | hide camera window |
| `--debug` | print strongest blendshapes |

Sends ARKit names (`EyeBlinkLeft`, `JawOpen`, …) for perfect-sync models, plus `Blink_L`, `Blink_R`, `A` for plain VRM models. Head turns the wrong way on one axis? Negate that component in `head_quat()` in `vtuber.py`.

Check: `python test_vtuber.py` prints `ok`.

---

## Credits

This repo began in 2022 as [VTuber-Python-Unity](https://github.com/mmmmmm44/VTuber-Python-Unity) by mmmmmm44. That tutorial, with its Live2D and Unity-Chan models, is still there.

## License
MIT
