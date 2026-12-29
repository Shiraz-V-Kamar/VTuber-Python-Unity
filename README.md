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
| Talk | Voice or face video, film yourself, wide or tall, background |
| Act | Moods, standing, pointing, pictures, things he does, poses, ninja |
| Pose | Make your own poses, animations and emotions |
| Look | **21 ways to draw him (F10)**, hood, horns, halo, masks, headband, zoom, glow color |
| Extras | Pop-ups, sounds, anime moments, effects |
| Setup | Camera on or off, which camera, microphone and speakers, small camera picture, hands, hand signs, mirror, voice delay |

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

### Move him with the mouse

Point at him in the picture. Dots appear. It works any time, also while you record.

| Drag | What it does | When you let go |
|---|---|---|
| White dot, or his body | Moves him: up, down, left, right | He stays there |
| Blue dot | Turns his head | Goes back |
| Yellow dot | Tilts his head | Goes back |
| Green dots | Moves a hand | Goes back |
| Purple dot | Leans and bows | Goes back |

The mouse wheel brings him closer or farther. **Put him back** undoes the place and the size.

### How strong

In the **Act** tab, **How strong is...** sits under the moods. 0 is almost nothing, 1 is normal, 3 is far too much: bigger face, eyes and head. Each emotion remembers its own. **How big are his poses** does the same for poses.

In the timeline: click a mood or a pose, then use its **How strong** slider. In the text file it is a number: `0:12.40 mood joy 1.8`.

### Make your own poses, animations and emotions

1. Open the **Pose** tab. Press **New pose** or **New emotion**, or pick a ready one to start from.
2. Drag the dots on him. The sliders do the rest: face, eyes, size, stretch, turning over, what his hands hold.
3. For an animation press **+ Next posture** and drag him into the next one. Repeat. He moves from one to the next.
4. **Space** plays it. Drag a dot on the bar to change its time. **Length** makes all of it faster or slower.
5. Give it a name, press **Rename**, then **Done**.

It now has a button in the **Act** tab and a place in the timeline. A pose happens once (or as often as **Plays** says). An emotion goes on until the next one.

Everything is saved by itself in `Videos/Avatar/Moves`, one file each. **Ctrl Z** takes a change back.

A copy of a ready pose has how he stands, not how he moves.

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

### Record first, change it afterwards

Every recording opens on the timeline by itself, under the picture. Three ways to make one, all in the **Talk** tab:

| You want | Press |
|---|---|
| Voice and acting at once | The big **Record** button, then **Stop** |
| Voice first, acting later | **Only my voice, I act later**, then **Act along** on the timeline |
| A real video of you as well | **Film myself** |

1. Press **Test my microphone** first. It records 3 seconds and plays them back.
2. Record. Your voice, your face and the keys you press are all kept.
3. On the timeline: click a block to change it, drag it to move it, or add one with the **Add** buttons.
4. **Act along** plays your voice while you act on top, from the white line on. Your new face replaces the old one for that part; the keys you press are added. **Undo** takes both back.
5. Press **Export video** for the final video.

- Kept in the voice folder: `take_...wav` (voice), `.timeline.txt` (what he does) and `.face` (your face as numbers, no picture). An older one is in the list under **Change a recording**.
- Without a microphone, Record saves only the video: there is no voice to put on a timeline.
- Pictures you show while recording (hold up, big) are in the video, but not on the timeline.
- **Record** is always you, live. **Export video** is always the recording on the timeline.

**Do one part again**

1. Click the wave where the part begins. Press **Retake a part**. Drag the two yellow edges (or hold **Shift** and drag over the wave).
2. Pick one:

| Button | What happens |
|---|---|
| **Act it again** | Your voice stays. You hear 2 seconds before, then you act: new face, new keys, only in the part. It stops by itself |
| **Say it again** | You hear 2 seconds before, then you speak. **Space** when you are done. Longer or shorter is fine, the rest moves along |
| **Camera off here** | Your filmed face does not move him in this part. Press it again to switch it back on |

- **Keep the script** on: what was planned in the part stays, and your acting goes on top. Off: the part is emptied first.
- After the part, mood, scene and the rest go on as planned.
- **Say it again** makes a new recording, "retake 1", in the list. The old one stays as it was.
- The green line in the **Camera** row shows where your face was filmed.
- **See me live**, on the picture, goes from the paused timeline back to your camera.

**Your own videos in the picture**

1. Drag a video from a Windows folder onto the app.
   - With a recording open: it lands where you drop it on the timeline. Dropped on the picture, it lands at the white line.
   - With no recording open: he speaks the video's own sound, and the video plays with him.
2. The video is now a block in the **Video** row. Drag it to where it should begin. Near another video it snaps to it, without a gap.
3. Cut it: drag the block's ends. Or click the block in the middle and press **Cut here**, then delete the piece you do not want.
4. Share the picture between him and the video, see below.
5. **Export video**.

**Him and the video: the Layout row**

He makes room when a video begins and takes the whole picture back when it ends.

| Layout | What it looks like |
|---|---|
| **Explain** | Tall: the video above, he below. Wide: the video large, he in a box |
| **Split** | Divided by a line, also in wide |
| **Box** | He is in a box, also in tall |
| **Full** | He has the whole picture |

- Divided: drag the line in the picture. He or the video gets more room.
- In a box: drag the box to move it, a corner to size it.
- To change it over time: move the white line to a later moment, then drag. A new block appears there, and the picture glides from one to the other.
- To change it from the beginning: click the first Layout block, then drag.
- In the box he comes closer, so his face is easy to see. He steps back when he does or holds something.

**Edit one video**

Click its block. In the picture: drag the video to move it, a corner to size it, a side to crop it.

| Button | What it does |
|---|---|
| **Fit**, **Fill** | All of the video in the picture, or the whole picture covered |
| **Beside him** | He steps to the right, the video is on the left. In tall it is at the bottom |
| **Corner** | Small, in a corner |
| **Behind him** | He stands in front of the video |
| **Sound** | How loud the video is. 0 is silent |
| **Voice waits for it** | You are silent until the video is over. Makes a new recording, the old one stays |
| **No crop** | Takes your cropping back |

- Your own video files are never changed. The app makes a copy that it can jump around in quickly, in `Clips\ready`. A long video needs a while the first time.
- The export ends when your voice ends. A longer video is cut off there.
- Up to four videos can be in the picture at the same time.
- Close other heavy programs while you export, or the video can stutter.

**Move his hands and keep it**

1. Pause where the move begins. Drag his hand. It is kept there: a small block in the **Hand** row.
2. Click the wave somewhere later. Drag the hand again. He moves from the first place to the second.
3. Click the last block and pick **Free**, or add a **Hand** there and pick **Free**: the hand does what it always does.

In the **Hand** row, the upper half is the hand on the left of the video, the lower half the one on the right. The buttons also give it a shape: open, point, peace... Drag his hand while you record or act, and the whole move is kept.

- If you look away during **Act along**, the face that was there before stays for that moment.
- **Setup** lists every microphone, speaker and camera Windows has now. Plug one in and it shows up within about 2 seconds.
- The one you pick is remembered. Unplugged: another one takes over. Back again: yours is used again, also from another USB port.
- Microphone on **Automatic**: a silent one is skipped, and the app says so.
- A device is missing? Connect it in Windows first (Bluetooth), then press **My device is not in the list: look again**. "I hear nothing!" while you record means it is silent.

### Talk from a recording

The mouth can follow a voice file instead of the camera. It uses nine mouth shapes and works with every character.

1. In the app, in the **Talk** tab, press **Use a file: open the voice folder** and put your file in. Sound and video files both work.
2. Pick the file. Wait for "is ready".
3. Press **Play**, or **Export video**. The recording stops by itself at the end.

Pose, mood and effect keys work while it talks. With a camera on, your head and hands still move the character.
For better lips, add a `.txt` with the same name and the spoken words. For other languages, tick **The voice is not English**.
Changed the voice file or its `.txt`? Press **Read the voice again**.

### Your face from a video

A video of you does more than a voice file: your voice moves his lips, your picture moves his head, eyes, brows and hands.

1. In the **Talk** tab press **Film myself**. Talk and act. Press **Stop filming**.
   Or put a video from your phone in the voice folder and pick it. Upright videos work too.
2. Wait for "Your face is ready". This takes up to the length of the video.
3. Press **Play**. Change things on the timeline. Press **Export video**.

- Sit in front of a light and keep your hands in the picture.
- Your films are saved as `me_...mp4` in the voice folder, on this computer only.
- Only want the voice? Untick **My filmed face moves him too**.

### Looks: 21 ways to draw him

Pick one in the **Look** tab. **F10** switches between blocky and your last look. **Shift F10** goes to the next one.

| Kind | Looks |
|---|---|
| Drawn by hand | `manga`, `watercolor`, `ink`, `chalk`, `doodle`, `paper puppet` |
| Built | `clay`, `bricks`, `patch`, `glass`, `gold` |
| Films and moods | `film`, `noir`, `sunset`, `synthwave` |
| Computers | `pixel`, `code`, `blueprint`, `hologram`, `heat` |
| Normal | `blocky` |

- Poses, moods, props and effects work in all of them, wide and tall.
- Each look has its own background. To keep your own scene, untick **With the background of this style**. Green, plain and see-through backgrounds always stay.
- On the timeline: `look manga`, later `look blocky`. Old lines with `wear paper on` still work.
- The paper puppet uses your scene. **Puppet stage** goes well with it.
- Add your own look: a line in `Looks.cs`, a part in `Looks.shader`, two pictures in `StreamingAssets/styles`.

**Camera, microphone and speakers.** All in the **Setup** tab.

- **Follow my face (camera on)** switches the camera off completely when you untick it. Voice files and keys still work.
- While it is on, a small picture of what the camera sees is in a corner of the preview. Green edge: it sees your face. Red: it does not. Click it to move it to the next corner. It is never in the video.
- **Microphone** and **Sound comes out of**: click the one you want. **Play a test sound** checks it. If your headphones are pulled out, the Windows default plays until they are back.

**Clothes, glasses and shoes.** All in the **Look** tab.

- Costumes: jacket, black denim, hoodie, leather, long coat, artist, genin, chunin, hokage, akatsuki, jonin, jonin black, anbu, anbu black, sage, sage black. Genin, chunin, jonin and sage bring the headband. Anbu shows his face; for the full look, also pick **Anbu mask** (white) or **Black cat mask**. A mask hides his mouth. **Hokage hat** is its own switch.
- Glasses: black, silver, white, gold, red or brown; square, round or thin.
- Shoes: **Match outfit** picks them for you, or choose white or black sneakers, red high tops, boots, ninja sandals or cat slippers.
- In a timeline: `0:05 wear costume hokage`, `0:05 wear hokage hat on`, `0:12 wear costume jacket`.
- The paper puppet keeps its own clothes and glasses.

**Write on the chalkboard, the blueprint and the notebook.** Pick `chalk`, `blueprint` or `doodle` in the **Look** tab. The list under the looks is what is written there.

| To do this | Do that |
|---|---|
| Change words | Type in the list |
| Move something | Drag it in the picture |
| Change the size | Mouse wheel over it, or click the box before it and use the slider |
| Second color | **Color** |
| Remove it | **X** |
| Add something | **+ Text** or **+ Drawing**. Your own files from the drawings folder are there too |
| Start over | **Put the original back** |

Everything is saved. Wide and tall videos have the same words, but their own places and sizes.

### Timeline: change what he does, and when

Pick a voice file and a timeline opens under the picture. It is already filled in: poses, moods and things to do that fit your words.

| To do this | Do that |
|---|---|
| Watch it | **Space** plays and pauses |
| Jump to a point | Click the wave |
| Change something | Click its block, then pick another one below |
| Move it | Drag the block |
| Remove it | Click it, then **Delete** |
| Add something | Jump to the point, then press **Mood**, **Does**, **Pose**... |
| Take a change back | **Ctrl Z**, or **Undo** |
| Export the video | **Export video** |
| Let an AI do it | **Copy for AI**, paste it into a chat, copy the answer, **Paste from AI** |

| Row | What goes in it | How long |
|---|---|---|
| Scene | Room, bedroom, studio, and the nine anime backgrounds | Until the next one |
| Look | How he is drawn: blocky, paper puppet, manga, doodle... | Until the next one |
| Mood | Calm, joy, smug, rage, sad, shock, love, void, inferno, zapped | Until the next one |
| Does | Overthink, code, draw, read, watch, gloomy, desk, typing, peek, hide | Until the next one. "Nothing" ends it |
| Wear | Hood, horns, halo, headset, music, social battery, headband, masks: on or off | Until the next one |
| Stand | Left, middle, right | Until the next one |
| Hand | Where his left and right hand are | Until the next one. "Free" ends it |
| Camera | Your filmed face moves him: on or off | Until the next one |
| Video | Your own video, see [above](#record-first-change-it-afterwards) | For as long as the block is |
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
