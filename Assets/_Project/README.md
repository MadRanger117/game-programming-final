# Zombie Puzzle Escape Room

*An ordinary café. An increasingly strange way out.*

## Running it
1. Open `Assets/Scenes/ZombieEscape.unity` (or use the menu **Zombie Escape → Open Game Scene**).
2. Press Play.

If the scene or the `Resources/ZE_*.mat` materials are missing, run **Zombie Escape → Setup Project**. It recreates them and puts the scene first in Build Settings.

The scene contains only a `GameBootstrap` object. The whole level, the NavMesh, the UI, the audio and the post-processing are built at runtime by code. That keeps the level identical for everyone on the team and avoids scene merge conflicts.

## Controls
| Key | Action |
|---|---|
| WASD / mouse | move / look |
| Shift | sprint (stamina) |
| E | interact / pick up / read; on dials, knobs and the radio: turn forward (hold the radio to sweep) |
| Right mouse | on dials, knobs and the radio: turn back |
| LMB | throw held item |
| Q | drop held item |
| F | flashlight |
| H | hint (3 levels per step: a nudge, where the clue is, then the answer; each deeper level unlocks 45 s after the last; never pauses the game) |
| Tab | journal (re-read clues, memories found) |
| Esc | pause |

## Presentation notes
- The title screen is silent; the café music fades in when you press Play.
- The menu is laid out on a 1920x1080 board that scales down to fit, so nothing overlaps on short or ultra-wide windows.
- Whatever is under the crosshair and can be used is tinted warm.
- Settings has a Brightness slider (exposure, default +0.3).
- An open door doesn't hide you: a zombie next to it reaches around the edge.

## Story
You keep waking in the same café, on the same morning, with the same order. The building comes apart a little
more with every puzzle; the staff repeat themselves, then stop pretending. The way out is to remember how that
morning actually went. The ending is a short, uninterruptible cinematic. It is deliberately left ambiguous.

## Route (spoilers)
1. **Café.**
   - **Register:** the receipt was printed at **08:24**. Key 0-8-2-4 into the register (E up / RMB down), then press the red TOTAL key. The drawer holds a small key and a torn page.
   - **Staff cupboard:** at the east end of the counter. The small key opens it. Inside are the **hall key** and a spare **fuse**.
   - **Hallway door:** the hall key unlocks the wooden door in the north-west corner.
   - **Long-case clock (needed for the radio):** three clues say which hand points at which symbol on the face.
     - The closing note behind the counter: the short hand to the eye (11).
     - The scratches on the café bookshelf: the long hand to the star (4).
     - The child's drawing in the hallway: the thin hand to the spiral (8).

     The hands and their winding keys are colour-coded (short = gold, long = blue, thin = red) and each key's prompt shows where its hand points. Setting the hands opens the case, which holds the radio card "10_._".
2. **Hallway.** The drawer at the far east end refills with throwables. Through the wooden window in the west arm you can see a brass bell-push on a pillar.
   - First throw: knocks the cork board off the bell-push.
   - Second throw: presses it, which unlocks the bookstore.
3. **Bookstore (dark).**
   - Clues:
     - The staff note: find the book with the crescent.
     - The wiring diagram: BOOK before GEAR.
     - The radio listings: "_ _ 4 . _".
     - The visitor's log.
   - The crescent book won't open the shelf without power.
   - **Fuse box** in the hallway: insert the fuse, then throw the breakers **BULB → BOOK → GEAR → BOLT**. The café maintenance note gives "lights first, main last", and the shop diagram gives the middle two. A wrong order trips the box and resets it.
   - With the lights back on, pull the crescent book. The shelf swings open onto the stairs.
4. **Bunker.**
   - The power panel shows LOCKOUT.
   - The scrawl above the radio gives "_ _ _ . 7". Tune the radio to **104.7** and hold it there; the transmission releases the panel.
   - Throw the panel switches in receipt order: **CUP → CRESCENT → KEY**. Then pull the exit lever.
5. **Memory room** (through the blast door).
   - Place the objects on the long table in the order that morning happened: **keys, receipt, cup, notebook, clock**. The photograph doesn't belong.
   - A wrong order resets the objects.
   - When it is right, everything goes silent and the far door opens onto white light. Walk into it.

**Memories.** There are 7 collectible documents: the faded receipt, the notebook page, the torn page, the research notes, the photograph, the maintenance log and tape 7. Finding all of them adds a line to the ending and the victory screen.

## Zombie waves (no ticking timer)
| Trigger | Stage |
|---|---|
| Cover knocked off | 1 |
| Hall power restored | 2 |
| Shelf opened (the staff turn) | 3 |
| Bunker power restored | 4 |
| Memory solved | silence (zombies stop) |

- Within each stage, the number of zombies and their speed slowly rise the longer you take.
- Zombies cannot be killed. A thrown object staggers and slows them.
- Puzzle progress is never undone. Every puzzle resets itself after a mistake, so nothing can softlock.

## Code map (`Scripts/`)
| Folder | Contents |
|---|---|
| `Core` | `GameManager` (states, pause, restart), `Progression` (flags/objectives), `GameBootstrap`, `GameSettings` |
| `Level` | `LevelLayout` (dimensions), `LevelBuilder*` (café / hallway + bookstore / bunker / story puzzles + memory room), `Props` |
| `Interaction` | `IInteractable`, `Throwable`, `Door`, `Drawer`, `Readable`, `Inspectable` |
| `Puzzles` | register + staff cupboard, fuse box, window/button, false book + secret shelf, radio, power panel + exit, memory table |
| `Characters` | `HumanoidRig` (procedural body + animation), `CafeNPC`, `ZombieAI` (NavMesh) |
| `Systems` | `WaveDirector`, `AtmosphereDirector`, `EnvironmentalEvents` (scripted story beats), `HintSystem`, `EndingSequence`, `PostFX`, `FlickerLight`, `WallClock` |
| `UI` | `UIManager` (menu, HUD, reader, journal, pause, settings, game over, victory) |
| `Audio` | `ProcAudio` (all sounds are synthesized) and `AudioManager` |
| `Testing` | `AutoTest`, a scripted full play-through (see below) |

## Automated play-test
```
Unity.exe -projectPath <project> -zeAutoTest
```
It plays the whole route through the real gameplay code, including the restart, then quits. It writes:
- `Logs/autotest_report.txt`
- screenshots in `Logs/AutoTestShots/`

## Placeholders to replace later
- **Humanoids** (NPCs and zombies) are made of primitive shapes with procedural animation. Replace them with a rigged model and an Animator. `ZombieAI` drives `HumanoidRig` fields (`MoveSpeed`, `AttackT`, `Stagger`), so those map directly to animator parameters.
- **Audio** is synthesized at runtime (`ProcAudio`). Swap in real clips by adding a lookup in `AudioManager` before the generator is called.
- **Textures** (wood, wallpaper, concrete, clue symbols) are generated by `Util/Tex.cs`. Real textures can be assigned via `Pal` in `Props.cs`.
- **Fonts**: the UI uses Unity's built-in `LegacyRuntime.ttf`.
