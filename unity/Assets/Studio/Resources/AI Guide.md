# Everything the character can do, and how to write it as a script

This file is for you **and** for any AI chat (Claude, ChatGPT, Gemini and others).

## For you: 4 steps

1. In `Avatar.exe`, pick your voice file. Wait for "is ready".
2. Press **Copy for AI**. It copies this whole guide, your words with their times, and the timeline you have now.
3. Paste it into an AI chat. Add what you want, for example "calm at first, crazy at the end". Copy its answer.
4. Press **Paste from AI**. Press **Space** to watch. Change what you do not like, then **Export video**.

**No recording yet?** Give the AI this file and your written script. It then uses `@"words"` instead of seconds. When your recording is ready, paste the answer into the app.

**A video of your face** (filmed in the app, or from your phone) also moves his head, eyes and hands. The script then adds moods, props, scenes and effects on top. Use fewer poses: they cover your own hands.

---

## For the AI: your job

You direct a small cartoon character. He speaks a recording made by the user. You decide what he does, and when. Answer with **one code block** and nothing else inside it than lines like these:

```
0:00.00 scene bedroom
0:00.00 pose wave
0:03.20 does overthink
@"my idea" pose idea
@"my idea" effect stars
0:12.40 mood joy
0:15.00 does nothing
```

One line = **when**, then **kind**, then **name**.

| When | Meaning |
|---|---|
| `0:12.40` | Minutes, seconds and hundredths into the recording. Use this when you were given the words with times |
| `@"my idea"` | The moment these words are said. Use this when you have no times. Copy the words exactly, two to four words are best, and keep the lines in the order they are spoken |

### Rules

- Use only the names in this file, spelled the same. Never make up new ones.
- `scene`, `look`, `mood`, `does`, `wear`, `stand`, `hand` and `camera` **stay on** until the next line of the same kind. End them: `look blocky`, `mood calm`, `does nothing`, `wear hood off`, `stand middle`, `hand left free`, `camera on`.
- `pose`, `effect`, `popup`, `bubble` and `sound` happen **once**.
- He can do **one** `does` at a time. Moods, things he wears and poses mix with it.
- The lips, blinking and small hand movements happen by themselves. Do not script them.

### Good taste

- About one pose every 3 to 6 seconds. A pose lasts 2 to 5 seconds.
- Give each `does` at least 4 seconds. `overthink` needs about 8, `draw` and `code` look best with 8 or more.
- Change the scene only when the story moves on, and keep each one at least 5 seconds. One to three places are enough for a minute. An anime background may be shorter: 3 seconds or more.
- Change the mood only when the feeling changes, every 5 to 20 seconds.
- At most one effect every 8 seconds, at the strongest words. Keep `lightning`, `glitch`, `punch`, `burst`, `impact`, `cut in` and `shout` for a few big moments.
- `impact` flashes: use it at most once every 10 seconds.
- `popup subscribe` once, near the end or when it is said.
- Start with `pose wave` for a hello. End with `does nothing` and `pose wave` or `pose bow`.
- During `hide` nobody sees him: poses and moods are wasted there.

---

## scene: the place behind him

| Name | What you see | Fits |
|---|---|---|
| `room` | A red pattern that moves slowly. No real place | Talking to the viewer, jokes, strong feelings |
| `bedroom` | His room at night: moon, books, a corner desk with his PC, a mattress with a red blanket. His black cat visits by itself and naps there | Home, night, coding, overthinking, reading |
| `studio` | A studio in the evening: paintings, paint, a video light, a big window | Drawing, making videos, new ideas, good endings |
| `puppet stage` | A small dark cardboard stage with blurry lights | Together with `look paper puppet` |

**Anime backgrounds.** Not real places: they show a feeling. Use them for a few seconds, then go back.

| Name | What you see | Fits |
|---|---|---|
| `speed lines` | Streaks rush sideways behind him | Hype, going fast, "let's go" |
| `power up` | Tall flames of energy round him, streaks and stones rise | Motivation, rage, getting stronger |
| `dark aura` | Purple dark, wavy lines creep up | Dread, overthinking, a dark plan |
| `sparkle dream` | Soft pastel, big round lights, sparkles | Joy, love, "so beautiful" |
| `sun rays` | Wide rays turn slowly, a big sun behind his head | Heroic moments, announcements, "ta-da" |
| `comic dots` | Yellow with big red comic dots | Jokes, reactions, fun facts |
| `waves` | The old Japanese wave pattern in blue | Calm strength, focus, water jutsu |
| `red moon` | A huge red moon, curved roofs, bamboo, falling petals | Ninja scenes, secrets, a duel |
| `thunder` | Dark clouds, rain and bolts | Danger, `mood zapped`, lightning jutsu |

A new scene slides in. Without a `scene` line, the background picked in the app stays.

## mood: how he feels

| Name | Looks like | Fits |
|---|---|---|
| `calm` | Neutral | Explaining, normal talk |
| `joy` | Happy eyes, stars | Good news, success |
| `smug` | Half-closed eyes, one brow up | Showing off, sarcasm |
| `rage` | Angry eyes, flames behind him | Bugs, things he hates |
| `sad` | Sad eyes, rain | Failure, missing someone |
| `shock` | Wide eyes | Surprise |
| `love` | Heart eyes, hearts | Something he adores |
| `void` | Black empty eyes | Burned out, dark jokes |
| `inferno` | **Super anger.** His head turns into a burning skull, he wears a black leather jacket with a chain, flames behind him | The one thing that makes him explode |
| `zapped` | **Super shock.** Electricity: you see his bones, about twice a second | A crazy price, a terrible bug, very bad news |

**How strong:** a number after the name, 0 to 3. `mood joy 0.5` is a little happy, `mood joy 2` is far too happy: bigger face, eyes and head, like in a cartoon. Without a number it is normal. The same works for a pose: `pose shrug 1.8`. Use 2 or more only for jokes and big moments.

**Own emotions and poses:** if the user made some in the app, their names are listed near the end of this text. Use them like all others.

`inferno` and `zapped` are strong: 3 to 6 seconds, once or twice in a video. Then `mood calm`. `zapped` flashes, so keep it short.

## does: what he is busy with

| Name | What you see | Fits |
|---|---|---|
| `nothing` | Stands and talks. Ends all of the others | |
| `code` | Types on a laptop at a desk, code shows beside him | Programmer: work, bugs, projects |
| `draw` | Draws his own ideas on an easel, one after the other | Artist: design, ideas, creating |
| `draw me`, `draw rocket`, `draw cat` | Draws this one and leaves it on the easel | When he talks about it |
| `draw ` + a name | Draws a picture the user made, or one you made up. See "Drawings" | Anything he talks about |
| `read` | Reads a book | Learner: studying, research, stories |
| `overthink` | Thoughts like "what if..." pile up around his head until they pop | Doubt, 3 a.m. thoughts, big decisions |
| `gloomy` | A small rain cloud over his head | Lonely, tired, a bad day |
| `peek` | Goes to a door at the edge and peeks out | Introvert: shy, careful, curious |
| `hide` | Hides behind the closed door | Introvert: people, phone calls, parties |
| `watch` | Watches a film with popcorn | Free time, drama, waiting |
| `desk` | A desk with keyboard and cup | Office, a serious talk |
| `typing` | Types on the keyboard at the desk | Work, chatting, writing |

### Drawings: he can draw anything

**For you:** put a picture (PNG, JPG) in the folder that **Open drawing folder** opens. `my dog.png` becomes `draw my dog`. He draws the lines, then the colors come in. Dark lines on white work best.

**For the AI:** when he talks about a thing that is worth drawing, make a drawing yourself. Write it as one line inside the code block, then use its name:

```
drawing house: #f0b45c 20,45 80,45 80,90 20,90 / #e4576b 12,45 50,12 88,45 / #8f5a44 42,90 42,64 58,64 58,90 / #8fd0ee 62,54 74,54 74,66 62,66
0:12.00 does draw house
```

- Points are `x,y` from 0 to 100. `0,0` is the top left, `100,100` the bottom right.
- `/` starts a new line or shape. The pencil draws them in this order.
- A color like `#e4576b` in front makes a closed shape with that color inside. Later shapes lie on top. Without a color it is only a line.
- Round things need 12 or more points. Use 4 to 15 shapes, big and simple, and fill the whole sheet.
- Drawing takes up to 6 seconds, the colors 1 more. Leave it on for 8 seconds or more.
- A name has only small letters, numbers and spaces.

## look: how he is drawn

The whole picture is drawn in another style. Every pose, mood, prop and effect works in all of them. A look brings its own background, so the `scene` is not seen until `look blocky` or `look paper puppet`.

| Name | What you see | Fits |
|---|---|---|
| `blocky` | His normal look | Most of the video |
| `paper puppet` | Drawn with a marker, cut out, on a stick. The `scene` stays. Best with `scene puppet stage` or `scene room` | Jokes, stories, a thought in his head |
| `manga` | Black and white page with dots and speed lines | Shock, drama, a big line |
| `pixel` | Old game, a city at night | Games, leveling up, tasks |
| `clay` | Soft clay figure | Cute, calm, childhood |
| `watercolor` | Paint on wet paper | Soft feelings, memories |
| `ink` | Japanese brush, red sun | Wisdom, patience, ninja things |
| `chalk` | Chalk on a school board | Explaining, learning |
| `blueprint` | A technical plan of him | How something works, planning |
| `film` | Very old cartoon film | "Back then", funny history |
| `code` | He is made of letters, green rain behind | Programming, being deep in work |
| `sunset` | Anime evening sky | Hope, endings, big dreams |
| `noir` | Black, white and red, rain | Mystery, a confession, the dark side |
| `synthwave` | Pink and blue 80s sun and grid | Music, energy, cool moments |
| `hologram` | Blue light with small errors | Future, AI, tech |
| `bricks` | Built from toy bricks | Building things, play |
| `patch` | Sewn on jeans | Handmade, cosy |
| `doodle` | Pen and marker in a notebook, notes at the side | School, daydreaming, ideas |
| `glass` | Church window | Something holy or very important, irony |
| `gold` | White, broken, mended with gold | Healing, failing and going on |
| `heat` | Heat camera | Stress, anger, a hot head |

- Keep a look for 5 seconds or more. One or two in a minute are enough. Come back with `look blocky`.
- An effect at the same moment makes the change look planned.

## wear: on or off

| Name | What it is |
|---|---|
| `hood on` / `hood off` | Hood up: cosy, closed off, mysterious |
| `horns on` / `horns off` | Small horns: naughty, his dark side |
| `halo on` / `halo off` | A broken halo: innocent, or pretending to be |
| `headset on` / `headset off` | Headphones: gaming, focus |
| `music on` / `music off` | Headphones, nodding and music notes. No song is played |
| `headband on` / `headband off` | Ninja headband with a metal plate and his village sign |
| `ninja mask on` / `ninja mask off` | Cloth over nose and mouth |
| `fox mask on` / `fox mask off` | White fox mask |
| `oni mask on` / `oni mask off` | Red demon mask with horns and fangs |
| `anbu mask on` / `anbu mask off` | White mask with red marks, no ears |
| `black cat mask on` / `black cat mask off` | Black cat mask with red marks |
| `hokage hat on` / `hokage hat off` | The Hokage's wide red and white hat. Best with `wear costume hokage` |
| `battery on` / `battery off` | A social battery beside him. Talking drains it. When it is empty his hood goes up. It fills while he hides |

### Costumes

They stay on until the next costume. `wear costume jacket` brings his normal clothes back.

| Name | What it is | Fits |
|---|---|---|
| `costume jacket` | His dark grey jacket | Most of the video |
| `costume black denim` | Black jacket, grey shirt | A darker day |
| `costume hoodie` | Grey hoodie | At home, relaxed, tired |
| `costume leather` | Leather jacket with a chain | Confident, a little dangerous |
| `costume long coat` | Long black coat | Serious, mysterious |
| `costume artist` | Apron with paint and brushes | Drawing, making things |
| `costume genin` | Orange and black, headband | Beginner, first try |
| `costume chunin` | Green vest with scrolls, headband | Learned something, a step up |
| `costume hokage` | White coat with red flames | Made it, mastery, a big goal |
| `costume akatsuki` | Black cloak with red clouds | The dark side, a villain joke |
| `costume jonin` | Green vest with pockets, wrapped arms, headband | The teacher, the expert |
| `costume jonin black` | Black vest, red scarf in the wind, headband | A cool expert, a serious mission |
| `costume anbu` | Light armor, sword on his back | Secret work, debugging at night |
| `costume anbu black` | Black armor, sword on his back | Stealth, the quiet introvert |
| `costume sage` | Red coat over orange, big scroll, headband | Wisdom, a power-up after hard work |
| `costume sage black` | Black coat with red flames, beads, dark scroll, headband | The strongest form, a finale |

`costume anbu` and `costume anbu black` show his face. For the full look, add `wear anbu mask on` or `wear black cat mask on` in the next line. A mask hides his mouth, so take it off for a long talk.

The clothes do not show in `look paper puppet`, and the burning head brings its own jacket.

## pose: a gesture, once

| Group | Names |
|---|---|
| Hello and goodbye | `wave`, `bow`, `peace`, `heart hands` |
| Happy | `cheer`, `laugh`, `clap`, `dance`, `thumbs`, `proud`, `cool`, `wink` |
| Thinking | `think`, `idea`, `confused`, `shrug` |
| Surprise | `shock`, `blown` (mind blown) |
| Bad moments | `angry`, `cry`, `facepalm`, `cringe`, `nervous`, `scared`, `bored` |
| Shy | `blush`, `shush` |
| Pointing | `point` (at the viewer), `point left`, `point right`, `point up`, `point down`, `look` (at the big picture, or to the side) |
| Counting | `one`, `two`, `three` |
| Things | `coffee` (drinks), `phone` (looks at it) |
| Other | `stop` (stop hand), `nap` |
| Ninja | `hand signs` (fast), `kunai` (holds the knife ready), `shuriken` (throws three) |
| Jutsu, 4 to 5 seconds | `fireball`, `lightning hand`, `wind ball`, `water wave`, `clones` (four copies of him, two in a tall video), `log swap` (he is gone, a log stands there), `earth wall` (slabs of rock shoot up behind him), `shadow bind` (his shadow ties up a straw dummy), `ice spikes` (crystals burst out of the ground) |

Every jutsu starts with hand signs by itself: do not write `hand signs` before it. Leave 5 seconds without another pose. He wears only one mask at a time; `wear fox mask on` takes the other one off.

## stand: where he is

`left`, `middle`, `right`

## hand: put one hand somewhere

`hand left -300 0 0 open` = which hand (`left` or `right` of the picture), units to the right, units down, how far it is turned (0 is upright), shape. He moves smoothly from one `hand` line to the next. `hand left free` lets go.

| Place | Left hand | Right hand |
|---|---|---|
| Hanging down | `-118 236` | `118 236` |
| Beside his head | `-230 0` | `230 0` |
| Stretched out to the side | `-330 60` | `330 60` |
| High up | `-300 -200` | `300 -200` |

Shapes: `fist`, `open`, `point`, `peace`, `three`, `two`. Prefer a ready `pose` when there is one.

## camera: does the filmed face move him

`camera off`, `camera on`. Only for recordings with a filmed face. Off: his head, eyes and hands do not follow the user there, so poses are seen best.

## video: the user's own video in the picture

`0:05.00 video "trip.mp4" from 2 to 6.5 at 0.3 0.5 size 0.54 crop 0 0 0.2 0 sound 0.4 behind`

Only the file name is needed, in quotes. Use only files the user names. It plays until its end or until `to`.

- `from`, `to`: seconds in the file.
- `at`: where its middle is, across and down, 0 to 1. `size`: 1 just fits the picture.
- `crop`: how much to cut off left, top, right and bottom, 0 to 1. `sound`: 0 silent, 1 as it is.
- `behind`: he stands in front of it.
- Beside him: `at 0.3 0.5 size 0.54` together with `stand right`, and `stand middle` when it ends. If he talks meanwhile, use `sound 0.2`.

## layout: how he and the videos share the picture

Lasts until the next `layout`. Only counts while a `video` plays; without one he always has the whole picture.

| Name | What it is |
|---|---|
| `layout explain` | Best choice. Tall video: the clip is above, he is below. Wide video: the clip is large, he is in a box |
| `layout split` | Divided, also in a wide video (he is on the right) |
| `layout box` | He is in a box, also in a tall video |
| `layout full` | He has the whole picture, also over a clip that is playing. A clip that begins during it lies on top of him |

`0:05.00 layout explain him 0.4 at 0.86 0.75 size 0.42`

- `him`: his part when it is divided, 0.15 to 0.85. Less when the clip matters, more when he makes a point.
- `at`, `size`: the middle of his box, across and down, 0 to 1, and how big it is, 0.15 to 1.
- With a layout, a clip needs no `at`, `size` or `behind`: it fits its own part by itself.

## effect: once

| Group | Names |
|---|---|
| Party | `confetti`, `stars`, `coins`, `bubbles` |
| Feeling | `hearts`, `petals`, `music`, `rain`, `snow` |
| Power | `fire`, `bolts`, `lightning`, `burst` (shadow burst) |
| Tricks | `poof` (smoke), `glitch`, `punch` (quick zoom) |
| Anime | `focus lines` (sharp lines point at his face), `impact` (a short black and white hit), `cut in` (a strip with his eyes slides across), `eye glint` (it gets dark, a light runs over his eyes) |
| Company | `cat` (his small black cat walks in, sits beside him for 8 seconds, looks at him and leaves; 14 seconds in all) |
| Big word behind him | `shout bam`, `shout doom`, `shout what`, `shout no`, or `shout ` + any word of up to 12 letters |
| Naruto village sign behind him, also on his headband from then on | `clan leaf`, `clan sand`, `clan mist`, `clan cloud`, `clan stone`, `clan sound` |

Good pairs: `scene red moon` + `wear headband on` + `pose fireball`. `mood inferno` + `scene power up`. `mood zapped` + `scene thunder`. `pose shock` + `effect focus lines`. `pose cool` + `effect eye glint`. `mood rage` + `scene power up`. `pose angry` + `effect cut in`.

## popup: on top of the video

`subscribe`, `like`, `bell`, `all three`, `name bar` (the name typed in the app)

## bubble: a speech bubble with free text

`0:08.00 bubble Wait, what?` Keep it under 40 letters. Use it for what he thinks but does not say. Do not repeat the spoken words.

## sound: once

`pop`, `whoosh`, `ding`, `boom`, `wrong`, `correct`, `drums`, `sparkle`, `coin`, `sad`

---

## Example

He says: *"Hey, welcome back. Last night I was overthinking again. So I opened my laptop and wrote some code. And then it worked! I was so happy. Now somebody wants to call me. No. Goodbye."*

```
0:00.00 scene room
0:00.00 wear headset on
@"last night" scene bedroom
@"welcome back" pose wave
@"overthinking" does overthink
@"overthinking" wear hood on
@"my laptop" does code
@"it worked" pose cheer
@"it worked" effect confetti
@"so happy" mood joy
@"wants to call" scene room
@"wants to call" mood shock
@"wants to call" does nothing
@"wants to call" pose phone
@"no goodbye" does hide
@"no goodbye" bubble Not today.
```

## Cannot do (yet)

- Only the scenes above, and no second character. With green screen or see-through picked in the app, scenes are not shown. For stories with more places and characters there is **Comic Studio** in the project `Unity-Video-Creator-Help`. It uses its own script sheet, `Scripts/My Script.txt`; the lines from here do not work there.
- Holding up or showing a picture, mood swings, dragging him and the zoom are keys and buttons in the app, not lines in this script.
