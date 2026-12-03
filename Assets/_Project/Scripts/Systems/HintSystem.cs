using UnityEngine;
using UnityEngine.InputSystem;

namespace ZombieEscape
{
    /// <summary>
    /// Three-level hints for the current step (H). Level 1 nudges, level 2 points at the clue, level 3 gives
    /// the answer. Each deeper level unlocks 20 seconds after the previous one was shown. Hints never pause
    /// the game - the zombies keep coming. If the player makes no progress for a while, a gentle reminder.
    /// </summary>
    public class HintSystem : MonoBehaviour
    {
        public static HintSystem I { get; private set; }
        public const float LevelDelay = 20f;
        public const float NudgeAfter = 150f;

        string stepId;
        int level;                 // levels already shown for this step
        float lastShown = -999f;
        float lastNudge = -999f;
        public int HintsUsed { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { I = null; }

        void Awake() { I = this; }
        void OnDestroy() { if (I == this) I = null; }

        struct Step
        {
            public string Id;
            public string[] Hints;
            public Step(string id, params string[] h) { Id = id; Hints = h; }
        }

        static bool H(Flag f) => Progression.Has(f);

        static Step Current()
        {
            var area = Progression.I != null ? Progression.I.CurrentArea : Area.Cafe;
            if (H(Flag.EndingStarted)) return new Step("end", "...");
            if (H(Flag.MemorySolved)) return new Step("light", "The door at the far end of the room is open. Walk into the light.");
            if (H(Flag.MemoryRoomEntered))
                return new Step("memory",
                    "Put the objects on the long table in the order that morning happened.",
                    "You came in, you ordered, you sat down with your coffee, you opened your notebook... and then you fell asleep.",
                    "Keys, receipt, cup, notebook, clock. The photograph doesn't belong.");
            if (H(Flag.ExitOpened)) return new Step("blast", "The blast door is open. Go through it.");
            if (H(Flag.PowerRestored)) return new Step("lever", "The exit console beside the blast door has power now. Pull its lever.");
            if (H(Flag.RadioTuned))
                return new Step("panel",
                    "The power panel wants the order it was served.",
                    "Read the café receipt again - press Tab to open your journal.",
                    "Throw CUP, then CRESCENT, then KEY.");
            if (H(Flag.BunkerEntered))
                return new Step("radio",
                    "The radio on the desk is still picking something up. You need a frequency.",
                    "The frequency is in three pieces: the card hidden in the café clock (10_._), the radio listing in the bookstore (__4._) and something scrawled down here (___.7).",
                    "Tune the radio to 104.7 and wait.");
            if (H(Flag.ShelfOpened)) return new Step("stairs", "The shelf swung open. Take the stairs down.");
            if (H(Flag.HallPowerRestored))
                return H(Flag.ClueRead)
                    ? new Step("book",
                        "Find the book with a crescent on its spine, on the wall across from the door.",
                        "It's darker than the books around it and sticks out a little - north wall, right of the middle.",
                        "Pull \"Nocturne: Notes Under a Crescent Moon\" in the narrow shelf on the north wall.")
                    : new Step("desk",
                        "Search the clerk's desk in the bookstore.",
                        "There's a staff note under the old brass register on the desk.",
                        "Read the note: it tells you to find the book marked with a crescent.");
            if (H(Flag.BookstoreEntered) || H(Flag.ShelfNeedsPower))
            {
                if (!H(Flag.FuseTaken))
                    return new Step("fuse",
                        "The bookstore has no power. You'll need a fuse for the hallway panel.",
                        "The staff cupboard in the café had a spare fuse in it.",
                        "Open the staff cupboard at the east end of the café counter with the small key from the register, and take the fuse.");
                if (!H(Flag.FuseInserted))
                    return new Step("insert",
                        "The hallway's electrical panel is on its north wall, near the café end.",
                        "The fuse holder at the top of the panel is empty.",
                        "Insert the fuse into the holder at the top of the hallway panel.");
                return new Step("breakers",
                    "Two notes describe the breaker order: the maintenance note in the café and the wiring diagram on the bookstore desk.",
                    "Lights go first. MAIN (the bolt) always goes last. The shop circuit (book) must be live before the motor (gear).",
                    "Throw BULB, then BOOK, then GEAR, then BOLT.");
            }
            if (H(Flag.ButtonPressed))
                return new Step("enter", "The bookstore door is unlocked. It's in the middle of the hallway's north wall.");
            if (H(Flag.CoverKnocked))
                return new Step("button",
                    "The button on the pillar is uncovered now.",
                    "Throw something through the open window at the brass button.",
                    "Stand at the window in the hallway's west arm, aim at the brass button on the pillar, and throw (LMB).");
            if (H(Flag.EnteredHallway))
            {
                if (!H(Flag.ItemPickedUp))
                    return new Step("drawer",
                        "The hallway ends in a small cabinet.",
                        "Open the drawer at the east end of the hallway and take something you can throw.",
                        "Take a cup, block or paperweight from the drawer at the far east end of the hallway. It always refills.");
                return new Step("window",
                    "Look through the window in the hallway's west arm.",
                    "Inside, a cork board hangs over a button on the pillar. Knock it off by throwing something through the open window.",
                    "Stand at the window, aim at the cork board on the pillar and throw (LMB). Then hit the button behind it.");
            }
            // café
            if (area == Area.Cafe && H(Flag.CafeDoorUnlocked) && H(Flag.ClockInspected) && !H(Flag.ClockSolved))
                return new Step("clock",
                    "Three clues tell you which hand points at which symbol on the clock face.",
                    "The closing note behind the counter, a carving on a café bookshelf, and a child's drawing in the hallway.",
                    "Short hand to the eye (11), long hand to the star (4), thin hand to the spiral (8).");
            if (H(Flag.HallKeyTaken))
                return new Step("door",
                    "The heavy key must open the way out of the café.",
                    "The door to the hallway is in the north-west corner of the café.",
                    "Use the door in the north-west corner while carrying the hallway key.");
            if (H(Flag.StorageOpened)) return new Step("take", "Take what's in the staff cupboard: the door key and the fuse.");
            if (H(Flag.RegisterOpened))
                return new Step("cupboard",
                    "The small brass key fits something low, at the end of the counter.",
                    "There's a staff cupboard on the end of the counter, facing the bookshelves.",
                    "Use the small key on the cupboard at the east end of the counter.");
            return new Step("register",
                "The café door is locked. Behind the counter, the register is locked with a time.",
                "The receipt on the counter beside the register was printed at a very particular time.",
                "Enter 0-8-2-4 on the register (E raises a digit, right mouse lowers it), then press TOTAL.");
        }

        /// <summary>Current hint text for the given level (0-based), for tests and the UI.</summary>
        public static string Peek(int lvl)
        {
            var s = Current();
            return s.Hints[Mathf.Clamp(lvl, 0, s.Hints.Length - 1)];
        }

        public void RequestHint()
        {
            var s = Current();
            if (s.Id != stepId) { stepId = s.Id; level = 0; lastShown = -999f; }
            int maxLevel = s.Hints.Length;
            int show;
            if (level == 0) show = 0;
            else if (level >= maxLevel) show = maxLevel - 1;
            else if (Time.time - lastShown >= LevelDelay) show = level;
            else show = level - 1;

            string tag;
            if (show == level - 1 && level < maxLevel && level > 0)
            {
                int wait = Mathf.CeilToInt(LevelDelay - (Time.time - lastShown));
                tag = $"<size=20><color=#9A948A>  (a clearer hint in {wait}s)</color></size>";
            }
            else tag = maxLevel > 1 ? $"<size=20><color=#9A948A>  (hint {show + 1}/{maxLevel})</color></size>" : "";

            if (show == level) { level++; lastShown = Time.time; HintsUsed++; }
            UIManager.I?.Toast("<color=#F2B86B>Hint:</color> " + s.Hints[show] + tag, 7f);
            AudioManager.Play2D(Sfx.UiClick, 0.4f);
            lastNudge = Time.time;
        }

        void Update()
        {
            var gm = GameManager.I;
            if (gm == null || gm.State != GameState.Playing || gm.CinematicLock) return;
            var kb = Keyboard.current;
            if (kb != null && kb.hKey.wasPressedThisFrame && gm.LastStateChangeFrame != Time.frameCount) RequestHint();

            var p = Progression.I;
            if (p != null && Time.time - p.LastProgressTime > NudgeAfter && Time.time - lastNudge > NudgeAfter)
            {
                lastNudge = Time.time;
                UIManager.I?.Toast("Stuck? Press <color=#F2B86B>H</color> for a hint.", 4f);
            }
        }
    }
}
