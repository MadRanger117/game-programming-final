using System;
using System.Collections.Generic;
using UnityEngine;

namespace ZombieEscape
{
    public enum Flag
    {
        // café
        TalkedToNpc,
        ReceiptRead,
        RegisterOpened,
        TornPageRead,
        StorageOpened,
        HallKeyTaken,
        FuseTaken,
        CafeDoorUnlocked,
        MaintenanceNoteRead,
        ClockInspected,
        ClockClueHour,
        ClockClueMinute,
        ClockClueSecond,
        ClockSolved,
        StationCardRead,
        // hallway
        EnteredHallway,
        DrawerOpened,
        ItemPickedUp,
        WindowSeen,
        CoverKnocked,
        ButtonPressed,
        FuseInserted,
        HallPowerRestored,
        // bookstore
        BookstoreEntered,
        ClueRead,
        WiringRead,
        VisitorLogRead,
        RadioListingRead,
        ShelfNeedsPower,
        ShelfOpened,
        // bunker
        BunkerEntered,
        BunkerFreqRead,
        RadioTuned,
        PowerRestored,
        ExitOpened,
        MemoryRoomEntered,
        MemorySolved,
        EndingStarted,
        Escaped,
        NpcsRevealed,
        AllCollectibles,
    }

    public enum Area { None, Cafe, Hallway, Bookstore, Stairs, Bunker, Exit, Memory }

    /// <summary>
    /// Central puzzle/story progression for the current attempt. Systems listen to FlagSet (doors, waves,
    /// atmosphere, NPC dialogue, scripted events, hints) instead of referencing each other directly.
    /// Flags are never cleared during an attempt, so completed puzzles stay completed.
    /// </summary>
    public class Progression : MonoBehaviour
    {
        public static Progression I { get; private set; }

        readonly HashSet<Flag> flags = new HashSet<Flag>();
        public event Action<Flag> FlagSet;
        public event Action<Area> AreaChanged;
        public Area CurrentArea { get; private set; } = Area.None;
        /// <summary>Time.time of the most recent new flag (the hint system uses it to notice when you're stuck).</summary>
        public float LastProgressTime { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { I = null; }

        void Awake() { I = this; LastProgressTime = Time.time; }
        void OnDestroy() { if (I == this) I = null; }

        public static bool Has(Flag f) => I != null && I.flags.Contains(f);
        public static int Count => I != null ? I.flags.Count : 0;

        public static void Set(Flag f)
        {
            if (I == null || !I.flags.Add(f)) return;
            I.LastProgressTime = Time.time;
            I.FlagSet?.Invoke(f);
        }

        void Update()
        {
            var gm = GameManager.I;
            if (gm == null || gm.Player == null) return;
            var a = LevelLayout.AreaAt(gm.Player.transform.position);
            if (a == CurrentArea) return;
            CurrentArea = a;
            switch (a)
            {
                case Area.Hallway: Set(Flag.EnteredHallway); break;
                case Area.Bookstore: Set(Flag.BookstoreEntered); break;
                case Area.Bunker: Set(Flag.BunkerEntered); break;
                case Area.Memory: Set(Flag.MemoryRoomEntered); break;
            }
            AreaChanged?.Invoke(a);
        }

        /// <summary>The main objective. Follows the intended route but never contradicts what the player has done.</summary>
        public static string Objective
        {
            get
            {
                if (Has(Flag.Escaped)) return "You woke up.";
                if (Has(Flag.EndingStarted)) return "Wake up.";
                if (Has(Flag.MemorySolved)) return "Find a way to wake up.";
                if (Has(Flag.MemoryRoomEntered)) return "Put the memories back in the order they happened.";
                if (Has(Flag.ExitOpened)) return "Go through the blast door.";
                if (Has(Flag.PowerRestored)) return "The exit has power. Pull the lever.";
                if (Has(Flag.RadioTuned)) return "Restore power to the bunker. The order matters - remember the receipt.";
                if (Has(Flag.BunkerEntered)) return "Something down here is still broadcasting. Find the right frequency.";
                if (Has(Flag.ShelfOpened)) return "Discover what lies beneath the bookstore.";
                if (Has(Flag.HallPowerRestored))
                    return Has(Flag.ClueRead) ? "Find the book mentioned in the note." : "The bookstore has power now. Search it.";
                if (Has(Flag.BookstoreEntered))
                {
                    if (Has(Flag.ShelfNeedsPower) || Has(Flag.WiringRead))
                    {
                        if (!Has(Flag.FuseTaken)) return "Restore the power. You'll need a fuse.";
                        return Has(Flag.FuseInserted)
                            ? "Throw the hallway breakers in the right order."
                            : "Restore the power. The fuse box is in the hallway.";
                    }
                    return Has(Flag.ClueRead) ? "Find the book mentioned in the note." : "It's dark in here. Search the bookstore.";
                }
                if (Has(Flag.ButtonPressed)) return "The bookstore door unlocked. Get inside.";
                if (Has(Flag.CoverKnocked)) return "Hit the exposed button through the window.";
                if (Has(Flag.WindowSeen))
                    return Has(Flag.ItemPickedUp)
                        ? "Something covers a button beyond the window. Knock it away."
                        : "The bookstore door is locked. Find something that can reach the button.";
                if (Has(Flag.ItemPickedUp)) return "Find a use for what you took from the drawer.";
                if (Has(Flag.EnteredHallway)) return "Investigate the hallway.";
                if (Has(Flag.HallKeyTaken)) return "Find a way out of the café. You have a key.";
                if (Has(Flag.RegisterOpened)) return "The small key must fit something behind the counter.";
                if (Has(Flag.ReceiptRead)) return "The register is locked with a time. Compare it with the receipt.";
                return "Find a way out of the café.";
            }
        }

        /// <summary>A quieter side objective (shown smaller), for the optional-order café clock.</summary>
        public static string SubObjective
        {
            get
            {
                if (Has(Flag.EndingStarted) || Has(Flag.ClockSolved)) return "";
                if (Has(Flag.BunkerEntered) && !Has(Flag.StationCardRead)) return "The café clock is still hiding something.";
                if (Has(Flag.ClockInspected) || Has(Flag.ClockClueHour) || Has(Flag.ClockClueMinute) || Has(Flag.ClockClueSecond))
                {
                    int n = (Has(Flag.ClockClueHour) ? 1 : 0) + (Has(Flag.ClockClueMinute) ? 1 : 0) + (Has(Flag.ClockClueSecond) ? 1 : 0);
                    return $"The café clock has stopped. ({n}/3 clues about its hands)";
                }
                return "";
            }
        }
    }
}
