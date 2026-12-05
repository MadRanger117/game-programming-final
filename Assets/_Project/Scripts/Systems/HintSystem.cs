using UnityEngine;
using UnityEngine.InputSystem;

namespace ZombieEscape
{
    /// <summary>
    /// Three-level hints for the current step (H). Level 1 nudges, level 2 points at the clue, level 3 gives
    /// the answer. Each deeper level unlocks 45 seconds after the previous one was shown. Hints never pause
    /// the game - the zombies keep coming. If the player makes no progress for a while, a gentle reminder.
    /// </summary>
    public class HintSystem : MonoBehaviour
    {
        public static HintSystem I { get; private set; }
        public const float LevelDelay = 45f;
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

        // Level 1 only says where to look or what kind of thing you need. Level 2 points at the clue but
        // leaves the deduction to the player. Level 3 is the answer. (Playtest: level 1 and 2 used to give
        // most of the solution away.)
        static Step Current()
        {
            var area = Progression.I != null ? Progression.I.CurrentArea : Area.Cafe;
            if (H(Flag.EndingStarted)) return new Step("end", "...");
            if (H(Flag.MemorySolved)) return new Step("light", "Something at the far end of the room has changed.", "The far door is open. Walk into the light.");
            if (H(Flag.MemoryRoomEntered))
                return new Step("memory",
                    "The long table wants that morning back, one object at a time.",
                    "You wrote that morning down on paper you found upstairs. Your journal (Tab) still has it.",
                    "Keys, receipt, cup, notebook, clock. The photograph doesn't belong.");
            if (H(Flag.ExitOpened)) return new Step("blast", "The way forward is open.", "Go through the blast door.");
            if (H(Flag.PowerRestored)) return new Step("lever", "Something by the blast door has power now.", "Pull the lever on the exit console beside the blast door.");
            if (H(Flag.RadioTuned))
                return new Step("panel",
                    "The power panel's switches are marked. Something you've already read lists those marks in order.",
                    "Think about what was served, and in what order. Your journal (Tab) keeps everything you've read.",
                    "Throw CUP, then CRESCENT, then KEY.");
            if (H(Flag.BunkerEntered))
                return new Step("radio",
                    "The radio on the desk is still picking something up.",
                    "You have seen pieces of a frequency in three places: one upstairs in the café, one in the bookstore and one down here.",
                    "Tune the radio to 104.7 and wait.");
            if (H(Flag.ShelfOpened)) return new Step("stairs", "Something in the bookstore has opened up.", "The shelf swung open. Take the stairs down.");
            if (H(Flag.HallPowerRestored))
                return H(Flag.ClueRead)
                    ? new Step("book",
                        "The staff note told you what to look for. Now that the lights are on, look at the spines.",
                        "One book doesn't match the ones around it. It's on the wall across from the door.",
                        "Pull \"Nocturne: Notes Under a Crescent Moon\" in the narrow shelf on the north wall.")
                    : new Step("desk",
                        "The bookstore staff left something behind.",
                        "Search the clerk's desk.",
                        "Read the staff note under the brass register on the desk: it tells you to find the book marked with a crescent.");
            if (H(Flag.BookstoreEntered) || H(Flag.ShelfNeedsPower))
            {
                if (!H(Flag.FuseTaken))
                    return new Step("fuse",
                        "The bookstore has no power. Somewhere there's a panel that's missing a part.",
                        "You may already have seen a spare part like that, back in the café.",
                        "Open the staff cupboard at the east end of the café counter with the small key from the register, and take the fuse.");
                if (!H(Flag.FuseInserted))
                    return new Step("insert",
                        "The fuse belongs in the hallway's electrical panel.",
                        "Look along the hallway's north wall, near the café end.",
                        "Insert the fuse into the holder at the top of the hallway panel.");
                return new Step("breakers",
                    "The breakers have to be thrown in the right order. A wrong order trips the box.",
                    "Two notes cover it between them: one in the café and a diagram in the bookstore.",
                    "Throw BULB, then BOOK, then GEAR, then BOLT.");
            }
            if (H(Flag.ButtonPressed))
                return new Step("enter", "You heard something unlock in the hallway.", "The bookstore door is in the middle of the hallway's north wall.");
            if (H(Flag.CoverKnocked))
                return new Step("button",
                    "Whatever the cork board was hiding is in plain sight now.",
                    "You can't reach it, but you can hit it.",
                    "Stand at the window in the hallway's west arm, aim at the brass button on the pillar, and throw (left click).");
            if (H(Flag.EnteredHallway))
            {
                if (!H(Flag.ItemPickedUp))
                    return new Step("drawer",
                        "Not everything can be reached by hand. You'll want something to throw.",
                        "Look at the far end of the hallway.",
                        "Take a cup, block or paperweight from the drawer at the far east end of the hallway. It always refills.");
                return new Step("window",
                    "Have a look through the window in the hallway.",
                    "Something on the pillar is covered up. It doesn't look very secure.",
                    "Stand at the window, aim at the cork board on the pillar and throw (left click). Then hit the button behind it.");
            }
            // café
            if (area == Area.Cafe && H(Flag.CafeDoorUnlocked) && H(Flag.ClockInspected) && !H(Flag.ClockSolved))
                return new Step("clock",
                    "Each hand belongs on one of the symbols painted on the clock face.",
                    "Three clues pair a hand with a symbol: one behind the counter, one on a café bookshelf and one in the hallway.",
                    "Short hand to the eye (11), long hand to the star (4), thin hand to the spiral (8).");
            if (H(Flag.HallKeyTaken))
                return new Step("door",
                    "A heavy key like that is made for a door.",
                    "Which door in the café wouldn't open?",
                    "Use the door in the north-west corner while carrying the hallway key.");
            if (H(Flag.StorageOpened)) return new Step("take", "Something in the staff cupboard might be useful.", "Take the door key and the fuse from the staff cupboard.");
            if (H(Flag.RegisterOpened))
                return new Step("cupboard",
                    "A key that small isn't for a door.",
                    "Look along the counter for something with a small lock.",
                    "Use the small key on the cupboard at the east end of the counter.");
            return new Step("register",
                "Behind the counter, the register is locked with a time.",
                "Something on the counter was printed at a very particular time.",
                "Enter 0-8-2-4 on the register (E raises a digit, right click lowers it), then press the big TOTAL key.");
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
