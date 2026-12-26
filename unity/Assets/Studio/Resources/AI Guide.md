# Everything the character can do, and how to write it as a script

This file is for you **and** for any AI chat (Claude, ChatGPT, Gemini and others).

## For you: 4 steps

1. In `Avatar.exe`, pick your voice file. Wait for "is ready".
2. Press **Copy for AI**. It copies this whole guide, your words with their times, and the timeline you have now.
3. Paste it into an AI chat. Add what you want, for example "calm at first, crazy at the end". Copy its answer.
4. Press **Paste from AI**. Press **Space** to watch. Change what you do not like, then **Record it**.

**No recording yet?** Give the AI this file and your written script. It then uses `@"words"` instead of seconds. When your recording is ready, paste the answer into the app.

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
- `scene`, `mood`, `does`, `wear` and `stand` **stay on** until the next line of the same kind. End them: `mood calm`, `does nothing`, `wear hood off`, `stand middle`.
- `pose`, `effect`, `popup`, `bubble` and `sound` happen **once**.
- He can do **one** `does` at a time. Moods, things he wears and poses mix with it.
- The lips, blinking and small hand movements happen by themselves. Do not script them.

### Good taste

- About one pose every 3 to 6 seconds. A pose lasts 2 to 5 seconds.
- Give each `does` at least 4 seconds. `overthink` needs about 8, `draw` and `code` look best with 8 or more.
- Change the scene only when the story moves on, and keep each one at least 5 seconds. One to three scenes are enough for a minute.
- Change the mood only when the feeling changes, every 5 to 20 seconds.
- At most one effect every 8 seconds, at the strongest words. Keep `lightning`, `glitch`, `punch` and `burst` for one or two big moments.
- `popup subscribe` once, near the end or when it is said.
- Start with `pose wave` for a hello. End with `does nothing` and `pose wave` or `pose bow`.
- During `hide` nobody sees him: poses and moods are wasted there.

---

## scene: the place behind him

| Name | What you see | Fits |
|---|---|---|
| `room` | A red pattern that moves slowly. No real place | Talking to the viewer, jokes, strong feelings |
| `bedroom` | His room at night: moon, books, bed, a screen with code, small lights | Home, night, coding, overthinking, reading |
| `street` | The city in the evening: houses with lit windows, lamps, clouds | Outside, people, going somewhere, being alone |
| `studio` | A bright studio: paintings, paint, a video light, a big window | Drawing, making videos, new ideas, good endings |

A new scene slides in. Without a `scene` line, the background picked in the app stays.

## mood: how he feels

| Name | Looks like | Fits |
|---|---|---|
| `calm` | Neutral | Explaining, normal talk |
| `joy` | Happy eyes, stars | Good news, success |
| `smug` | Half-closed eyes, one brow up | Showing off, sarcasm |
| `rage` | Angry eyes, fire | Bugs, things he hates |
| `sad` | Sad eyes, rain | Failure, missing someone |
| `shock` | Wide eyes | Surprise |
| `love` | Heart eyes, hearts | Something he adores |
| `void` | Black empty eyes | Burned out, dark jokes |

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

## wear: on or off

| Name | What it is |
|---|---|
| `hood on` / `hood off` | Hood up: cosy, closed off, mysterious |
| `horns on` / `horns off` | Small horns: naughty, his dark side |
| `halo on` / `halo off` | A broken halo: innocent, or pretending to be |
| `headset on` / `headset off` | Headphones: gaming, focus |
| `music on` / `music off` | Headphones, nodding and music notes. No song is played |
| `battery on` / `battery off` | A social battery beside him. Talking drains it. When it is empty his hood goes up. It fills while he hides |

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

## stand: where he is

`left`, `middle`, `right`

## effect: once

| Group | Names |
|---|---|
| Party | `confetti`, `stars`, `coins`, `bubbles` |
| Feeling | `hearts`, `petals`, `music`, `rain`, `snow` |
| Power | `fire`, `bolts`, `lightning`, `burst` (shadow burst) |
| Tricks | `poof` (smoke), `glitch`, `punch` (quick zoom) |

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

- Only the four scenes above, and no second character. With green screen or see-through picked in the app, scenes are not shown. For stories with more places and characters there is **Comic Studio** in the project `Unity-Video-Creator-Help`. It uses its own script sheet, `Scripts/My Script.txt`; the lines from here do not work there.
- Holding up or showing a picture, mood swings and the zoom are keys and buttons in the app, not lines in this script.
