using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ZombieEscape
{
    /// <summary>References to everything gameplay systems need from the built level.</summary>
    public class LevelRefs
    {
        public Vector3 PlayerStart;
        public float PlayerYaw;
        public Door CafeDoor, BookstoreDoor;
        public Drawer Drawer;
        public CoverBoard Cover;
        public WallButton Button;
        public Vector3 WindowCenter;
        public SecretShelf Shelf;
        public BookInteractable CorrectBook;
        public List<BookInteractable> WrongBooks = new List<BookInteractable>();
        public Readable Receipt, BookClue, PowerNotice;
        public PowerPanel Panel;
        public ExitConsole ExitConsole;
        public BlastDoor BlastDoor;
        public Transform VictoryZone;
        public List<CafeNPC> Npcs = new List<CafeNPC>();
        public List<SpawnPoint> Spawns = new List<SpawnPoint>();

        // atmosphere hooks
        public List<Light> WarmLights = new List<Light>();
        public List<FlickerLight> BunkerMain = new List<FlickerLight>();
        public List<Light> BunkerEmergency = new List<Light>();
        public List<Transform> MovableChairs = new List<Transform>();
        public List<Vector3> BookFallPoints = new List<Vector3>();
        public Transform UpsideDownChair;
        public Vector3 UpsideDownTarget;
        public Camera SecurityCam;
        public AudioSource BunkerHum;

        // expansion: puzzles
        public FuseBox FuseBox;
        public RadioTuner Radio;
        public MemoryTable MemoryTable;
        public List<FlickerLight> HallPowered = new List<FlickerLight>();
        public List<Light> DimUntilPower = new List<Light>();

        // expansion: scripted events
        public FlickerLight ShyLight, HallFigureLight;
        public Vector3 HallFigurePos = new Vector3(18.9f, 0, 14.6f);
        public float HallFigureYaw = -90f;
        public Light DeskLamp;
        public Vector3 LampShadowPos = new Vector3(18.4f, 0, 18.5f);
        public float LampShadowYaw = -90f;
        public Vector3 SecondCoatPos, ApparitionPos;
        public float SecondCoatYaw = 190f;

        // expansion: the ending
        public HumanoidRig.Look BaristaLook, ServerLook;
        public Vector3 EndSeat = new Vector3(9.55f, 0.05f, 5.35f);
        public Vector3 EndBaristaStart = new Vector3(5.4f, 0, 10.6f), EndBaristaStop = new Vector3(8.6f, 0, 6.6f);
        public Vector3 ServerPost = new Vector3(11.9f, 0, 10.95f);
        public Vector3 EndTableCenter = new Vector3(9.55f, 0.76f, 6.0f);
        public Vector3 EndShadowFrom = new Vector3(0.5f, 0, 13.5f), EndShadowTo = new Vector3(3.4f, 0, 13.5f);
        public Vector3 UpsideDownHome;
        public Quaternion UpsideDownHomeRot;
        public List<GameObject> HideInMorning = new List<GameObject>();
    }

    /// <summary>
    /// Builds the whole building procedurally from the group's blueprint:
    /// study café (bottom), T-shaped hallway, bookstore (top), and the underground bunker behind the
    /// bookstore's north wall. All geometry is placeholder art built from boxes and primitives.
    /// </summary>
    public partial class LevelBuilder
    {
        const float H = LevelLayout.WallHeight;
        const float WT = LevelLayout.WallThickness;

        readonly LevelRefs refs = new LevelRefs();
        readonly Transform root;

        struct Op
        {
            public float C, W, Y0, Y1;
            public Op(float c, float w, float y0, float y1) { C = c; W = w; Y0 = y0; Y1 = y1; }
        }

        LevelBuilder(Transform root) { this.root = root; }

        public static LevelRefs Build(Transform root)
        {
            B.Root = root;
            Pal.Init();
            var b = new LevelBuilder(root);
            b.BuildCafe();
            b.BuildHallway();
            b.BuildBookstore();
            b.BuildBunker();
            return b.refs;
        }

        // ------------------------------------------------------------------ wall helpers

        /// <summary>Wall running along X at the given Z, split around openings.</summary>
        void WallX(string name, float z, float x0, float x1, float y0, float y1, Material m, float thick = WT,
            bool solid = true, params Op[] ops)
        {
            float cur = x0;
            foreach (var op in ops.OrderBy(o => o.C))
            {
                float a = op.C - op.W / 2, b = op.C + op.W / 2;
                if (a > cur + 0.001f) SegX(name, z, cur, a, y0, y1, m, thick, solid);
                if (op.Y0 > y0 + 0.001f) SegX(name, z, a, b, y0, Mathf.Min(op.Y0, y1), m, thick, solid);
                if (op.Y1 < y1 - 0.001f) SegX(name, z, a, b, Mathf.Max(op.Y1, y0), y1, m, thick, solid);
                cur = Mathf.Max(cur, b);
            }
            if (x1 > cur + 0.001f) SegX(name, z, cur, x1, y0, y1, m, thick, solid);
        }

        void SegX(string name, float z, float xa, float xb, float ya, float yb, Material m, float thick, bool solid)
        {
            if (yb - ya < 0.001f) return;
            B.Box(name, new Vector3((xa + xb) / 2, (ya + yb) / 2, z), new Vector3(xb - xa, yb - ya, thick), m, root, solid, solid, 0.5f);
        }

        /// <summary>Wall running along Z at the given X, split around openings.</summary>
        void WallZ(string name, float x, float z0, float z1, float y0, float y1, Material m, float thick = WT,
            bool solid = true, params Op[] ops)
        {
            float cur = z0;
            foreach (var op in ops.OrderBy(o => o.C))
            {
                float a = op.C - op.W / 2, b = op.C + op.W / 2;
                if (a > cur + 0.001f) SegZ(name, x, cur, a, y0, y1, m, thick, solid);
                if (op.Y0 > y0 + 0.001f) SegZ(name, x, a, b, y0, Mathf.Min(op.Y0, y1), m, thick, solid);
                if (op.Y1 < y1 - 0.001f) SegZ(name, x, a, b, Mathf.Max(op.Y1, y0), y1, m, thick, solid);
                cur = Mathf.Max(cur, b);
            }
            if (z1 > cur + 0.001f) SegZ(name, x, cur, z1, y0, y1, m, thick, solid);
        }

        void SegZ(string name, float x, float za, float zb, float ya, float yb, Material m, float thick, bool solid)
        {
            if (yb - ya < 0.001f) return;
            B.Box(name, new Vector3(x, (ya + yb) / 2, (za + zb) / 2), new Vector3(thick, yb - ya, zb - za), m, root, solid, solid, 0.5f);
        }

        void Floor(string name, float x0, float x1, float z0, float z1, float y, Material m)
        {
            B.Box(name, new Vector3((x0 + x1) / 2, y - 0.1f, (z0 + z1) / 2), new Vector3(x1 - x0, 0.2f, z1 - z0), m, root, true, true, 0.5f, false);
        }

        void CeilingSlab(string name, float x0, float x1, float z0, float z1, float y, Material m)
        {
            B.Box(name, new Vector3((x0 + x1) / 2, y + 0.1f, (z0 + z1) / 2), new Vector3(x1 - x0, 0.2f, z1 - z0), m, root, true, false, 0.5f);
        }

        /// <summary>Dark recess behind an opening where zombies emerge. dir = outward direction from the room.</summary>
        void Alcove(string name, Vector3 openingBottomCenter, Vector3 dir, float width, float depth, float height)
        {
            var g = B.Group(name, root, openingBottomCenter);
            g.rotation = Quaternion.LookRotation(dir);
            float startZ = WT - 0.02f;
            B.Box(name + "Floor", g.TransformPoint(new Vector3(0, -0.1f, startZ + depth / 2)), new Vector3(width + 0.4f, 0.2f, depth), Pal.Void, g, true, true, 1f, false, g.rotation);
            B.Box(name + "Back", g.TransformPoint(new Vector3(0, height / 2, startZ + depth + 0.1f)), new Vector3(width + 0.4f, height, 0.2f), Pal.Void, g, true, true, 1f, true, g.rotation);
            B.Box(name + "SideL", g.TransformPoint(new Vector3(-width / 2 - 0.1f, height / 2, startZ + depth / 2)), new Vector3(0.2f, height, depth), Pal.Void, g, true, true, 1f, true, g.rotation);
            B.Box(name + "SideR", g.TransformPoint(new Vector3(width / 2 + 0.1f, height / 2, startZ + depth / 2)), new Vector3(0.2f, height, depth), Pal.Void, g, true, true, 1f, true, g.rotation);
            B.Box(name + "Top", g.TransformPoint(new Vector3(0, height + 0.1f, startZ + depth / 2)), new Vector3(width + 0.4f, 0.2f, depth), Pal.Void, g, true, false, 1f, true, g.rotation);
        }

        void AddSpawn(string label, Vector3 pos, float yaw, Flag? requires = null)
        {
            var sp = new SpawnPoint { Name = label, Position = pos, Yaw = yaw };
            if (requires.HasValue) { sp.RequiresFlag = true; sp.Required = requires.Value; }
            refs.Spawns.Add(sp);
        }

        static Color Warm => new Color(1f, 0.78f, 0.55f);

        // ------------------------------------------------------------------ café

        void BuildCafe()
        {
            float x0 = LevelLayout.CafeX0, x1 = LevelLayout.CafeX1, z0 = LevelLayout.CafeZ0, z1 = LevelLayout.CafeZ1;
            var cafe = B.Group("StudyCafe", root);

            Floor("CafeFloor", x0 - WT, x1 + WT, z0 - WT, z1, 0, Pal.WoodCafe);
            CeilingSlab("CafeCeiling", x0 - WT, x1 + WT, z0 - WT, z1, H, Pal.Ceiling);
            for (int i = 0; i < 4; i++)
                B.Box("Beam", new Vector3(10, H - 0.1f, 1.5f + i * 3f), new Vector3(20f, 0.2f, 0.25f), Pal.Wainscot, cafe, false, false, 0.5f);

            // south wall with three night windows
            WallX("CafeSouthWall", z0 - WT / 2, x0 - WT, x1 + WT, 0, H, Pal.WallCafe, WT, true,
                new Op(4f, 1.6f, 0.9f, 2.3f), new Op(10f, 1.6f, 0.9f, 2.3f), new Op(16f, 1.6f, 0.9f, 2.3f));
            foreach (float wx in new[] { 4f, 10f, 16f })
            {
                B.Box("NightGlass", new Vector3(wx, 1.6f, z0 - WT / 2), new Vector3(1.6f, 1.4f, 0.04f), Pal.NightGlass, cafe, true, false);
                B.Box("Sill", new Vector3(wx, 0.88f, z0 + 0.02f), new Vector3(1.8f, 0.05f, 0.2f), Pal.Trim, cafe, true, false);
                B.Box("MullionV", new Vector3(wx, 1.6f, z0 - 0.04f), new Vector3(0.05f, 1.4f, 0.06f), Pal.Trim, cafe, false, false);
                B.Box("MullionH", new Vector3(wx, 1.6f, z0 - 0.04f), new Vector3(1.6f, 0.05f, 0.06f), Pal.Trim, cafe, false, false);
            }
            // west wall (café part)
            WallZ("CafeWestWall", x0 - WT / 2, z0 - WT, z1, 0, H, Pal.WallCafe);
            // east wall with the staff door (zombie spawn)
            WallZ("CafeEastWall", x1 + WT / 2, z0 - WT, z1, 0, H, Pal.WallCafe, WT, true, new Op(3f, 1.2f, 0f, 2.2f));
            Alcove("StaffDoorway", new Vector3(x1, 0, 3f), Vector3.right, 1.2f, 1.6f, 2.2f);
            // ajar staff door panel (decorative)
            B.Box("StaffDoorPanel", new Vector3(x1 + 0.55f, 1.1f, 2.45f), new Vector3(0.05f, 2.15f, 1.1f), Pal.DoorWood, cafe, false, false, 1f, true, Quaternion.Euler(0, -55f, 0));
            B.Box("StaffPlaque", new Vector3(x1 - 0.01f, 2.45f, 3f), new Vector3(0.02f, 0.14f, 0.5f), Pal.Brass, cafe, false, false);
            AddSpawn("The staff door in the café", new Vector3(x1 + 1.0f, 0, 3f), -90f);

            // north wall (café <-> hallway) with gray door 2 on the left side
            WallX("CafeNorthWall", z1, x0 - WT, x1 + WT, 0, H, Pal.WallCafe, WT, true, new Op(LevelLayout.CafeDoorX, 1.5f, 0f, 2.2f));
            // hallway-side skin
            WallX("HallSkinS", z1 + WT / 2 + 0.01f, x0, x1, 0, H, Pal.WallHall, 0.02f, false, new Op(LevelLayout.CafeDoorX, 1.5f, 0f, 2.2f));
            WallX("HallWainscotS", z1 + WT / 2 + 0.025f, x0, x1, 0, 1.0f, Pal.Wainscot, 0.03f, false, new Op(LevelLayout.CafeDoorX, 1.66f, 0f, 2.2f));
            refs.CafeDoor = Door.Build(root, "CafeDoor", new Vector3(LevelLayout.CafeDoorX, 0, z1), 0, 1.5f, 2.2f, Pal.DoorWood, Pal.DoorFrame, Pal.Handle, true, true);
            refs.CafeDoor.Label = "door to the hallway";
            refs.CafeDoor.RequiredKey = KeyItem.HallKey;
            refs.CafeDoor.UnlockFlag = Flag.CafeDoorUnlocked;
            refs.CafeDoor.LockedMessage = "Locked. The keyhole is big and old-fashioned - the staff must keep the key somewhere.";
            refs.CafeDoor.KeyUnlockMessage = "The heavy key turns with a clunk. The door to the hallway is unlocked.";

            // ---- L-shaped counter
            var counter = B.Group("Counter", cafe);
            B.Box("CounterLong", new Vector3(10.25f, 0.5f, 9.55f), new Vector3(8.5f, 1.0f, 0.7f), Pal.Counter, counter);
            B.Box("CounterLongTop", new Vector3(10.2f, 1.03f, 9.55f), new Vector3(8.7f, 0.06f, 0.86f), Pal.CounterTop, counter, true, false);
            B.Box("CounterLeg", new Vector3(14.15f, 0.5f, 10.9f), new Vector3(0.7f, 1.0f, 2.0f), Pal.Counter, counter);
            B.Box("CounterLegTop", new Vector3(14.15f, 1.03f, 10.85f), new Vector3(0.86f, 0.06f, 2.1f), Pal.CounterTop, counter, true, false);
            B.Box("KickPlate", new Vector3(10.25f, 0.06f, 9.18f), new Vector3(8.5f, 0.12f, 0.04f), Pal.Black, counter, false, false);
            // back bar shelves
            B.Box("BackBar", new Vector3(10f, 0.45f, 11.6f), new Vector3(7f, 0.9f, 0.5f), Pal.Counter, counter);
            B.Box("BackBarTop", new Vector3(10f, 0.92f, 11.6f), new Vector3(7.1f, 0.04f, 0.55f), Pal.CounterTop, counter, true, false);
            for (int i = 0; i < 2; i++)
                B.Box("WallShelf", new Vector3(10f, 1.55f + i * 0.45f, 11.75f), new Vector3(6f, 0.04f, 0.3f), Pal.ShelfWood, counter, true, false);
            var jarMat = Mats.Lit(new Color(0.8f, 0.85f, 0.85f), 0.9f);
            var rnd = new System.Random(5);
            for (int i = 0; i < 14; i++)
            {
                float jx = 7.3f + i * 0.4f;
                float jy = 1.57f + (i % 2) * 0.45f;
                B.Prim(PrimitiveType.Cylinder, counter, "Jar", new Vector3(jx, jy + 0.09f, 11.75f), new Vector3(0.12f, 0.09f, 0.12f),
                    rnd.NextDouble() < 0.5 ? jarMat : Pal.Books[rnd.Next(Pal.Books.Length)]);
            }
            // chalkboard menu (decorative, above back bar)
            B.Box("Chalkboard", new Vector3(10f, 2.55f, 11.86f), new Vector3(3.2f, 0.9f, 0.04f), Mats.Lit(new Color(0.08f, 0.1f, 0.09f), 0.1f), counter, false, false);
            B.Box("ChalkboardFrame", new Vector3(10f, 2.55f, 11.875f), new Vector3(3.35f, 1.05f, 0.02f), Pal.ShelfWood, counter, false, false);
            for (int i = 0; i < 5; i++)
                B.Box("ChalkLine", new Vector3(9.6f + (i % 2) * 0.3f, 2.85f - i * 0.15f, 11.835f), new Vector3(1.8f - (i % 3) * 0.4f, 0.03f, 0.005f), Mats.Lit(new Color(0.8f, 0.8f, 0.75f)), counter, false, false);

            // counter items
            var esp = B.Group("Espresso", counter, new Vector3(12.8f, 1.06f, 9.65f));
            B.LBox(esp, "Body", new Vector3(0, 0.22f, 0), new Vector3(0.62f, 0.44f, 0.45f), Pal.Metal);
            B.LBox(esp, "Top", new Vector3(0, 0.46f, 0), new Vector3(0.64f, 0.04f, 0.47f), Pal.DarkMetal);
            for (int i = -1; i <= 1; i += 2) B.Prim(PrimitiveType.Cylinder, esp, "Group", new Vector3(i * 0.15f, 0.2f, -0.25f), new Vector3(0.07f, 0.04f, 0.07f), Pal.DarkMetal);
            BuildRegister(counter);
            BuildStorageCupboard(cafe);
            for (int i = 0; i < 5; i++)
                B.Prim(PrimitiveType.Cylinder, counter, "PastryPlate", new Vector3(9.2f + i * 0.35f, 1.07f, 9.7f), new Vector3(0.25f, 0.005f, 0.25f), Pal.Paper);
            for (int i = 0; i < 5; i++)
                B.Prim(PrimitiveType.Sphere, counter, "Pastry", new Vector3(9.2f + i * 0.35f, 1.1f, 9.7f), new Vector3(0.14f, 0.06f, 0.1f), Mats.Lit(new Color(0.75f, 0.5f, 0.25f), 0.3f));

            // the last receipt: its time opens the register; its symbols are the bunker power order
            var receipt = B.Box("Receipt", new Vector3(7.85f, 1.065f, 9.3f), new Vector3(0.09f, 0.004f, 0.19f), Pal.Paper, counter, false, false, 1f, false, Quaternion.Euler(0, 18, 0));
            B.Collider(receipt.transform, Vector3.zero, new Vector3(0.25f, 0.08f, 0.3f), false);
            B.Quad(receipt.transform, "ReceiptTime", new Vector3(0, 0.003f, 0.055f), 0.07f, 0.07f * 56f / 160f,
                Mats.Lit(Color.white, 0.1f, 0, Tex.SevenSeg("08:24", new Color(0.12f, 0.12f, 0.12f), new Color(0.93f, 0.91f, 0.84f), 32, 56)), Quaternion.Euler(90, 0, 0));
            B.Quad(receipt.transform, "ReceiptSymbols", new Vector3(0, 0.003f, -0.05f), 0.08f, 0.08f / 3f,
                Mats.Lit(Color.white, 0.1f, 0, SymbolStrip(new[] { Symbol.Cup, Symbol.Crescent, Symbol.Key }, new Color(0.1f, 0.1f, 0.1f))), Quaternion.Euler(90, 0, 0));
            refs.Receipt = Readable.Attach(receipt, "Receipt", "the receipt",
                "THE STUDY CAFÉ\n14 NOV            08:24\nTable: 4 (by the window)\n--------------------------------\n" +
                "2 x  Coffee, black\n1 x  Tea\n--------------------------------\nServed in the order shown below.\n\n" +
                "Thank you for coming back.\nYou always come back.\n\nOn the back, in your handwriting: \"same time tomorrow. don't fall asleep this time.\"",
                Flag.ReceiptRead, new[] { Symbol.Cup, Symbol.Crescent, Symbol.Key }, "Printed along the bottom, in order:");

            // menu stand
            var menu = B.Group("MenuStand", counter, new Vector3(10.9f, 1.06f, 9.3f));
            B.LBox(menu, "Card", new Vector3(0, 0.13f, 0), new Vector3(0.22f, 0.28f, 0.01f), Pal.Paper, true, Quaternion.Euler(-12, 0, 0));
            B.LBox(menu, "Stand", new Vector3(0, 0.01f, 0.03f), new Vector3(0.2f, 0.02f, 0.1f), Pal.ShelfWood);
            Readable.Attach(menu.gameObject, "Menu", "the menu",
                "THE STUDY CAFÉ - MENU\n\nBlack Coffee .............. 2.50\nOat Latte .................. 4.00\n" +
                "Night Pastry ............... 3.25   (someone drew a small crescent beside it)\n" +
                "Locker Key Rental ...... 1.00 / hr\n\nBOOKSTORE NEXT DOOR - HOURS: Always.\n\n" +
                "Scrawled along the bottom in pencil:\n\"they don't blink. don't let them see you reading this.\"");

            // ---- NPCs behind the counter
            refs.BaristaLook = new HumanoidRig.Look { Skin = new Color(0.78f, 0.6f, 0.48f), Shirt = new Color(0.9f, 0.88f, 0.85f), Pants = new Color(0.15f, 0.15f, 0.18f), Hair = new Color(0.12f, 0.08f, 0.05f), Shoes = Color.black, Apron = true, ApronColor = new Color(0.2f, 0.3f, 0.22f), LongHair = true, Height = 0.97f };
            refs.ServerLook = new HumanoidRig.Look { Skin = new Color(0.55f, 0.4f, 0.3f), Shirt = new Color(0.2f, 0.22f, 0.3f), Pants = new Color(0.2f, 0.18f, 0.16f), Hair = new Color(0.05f, 0.04f, 0.04f), Shoes = Color.black, Apron = true, ApronColor = new Color(0.2f, 0.3f, 0.22f), Height = 1.03f };
            refs.Npcs.Add(MakeNpc("Barista", new Vector3(8.6f, 0, 10.95f), refs.BaristaLook,
                "Welcome in.",
                new[]
                {
                    new[] { "Same order as always. Two coffees, one tea. You remember, right?", "Would you like something to drink?", "We open at eight. You're always here by eight twenty-four.", "Feel free to take a seat." },
                    new[] { "Didn't you already ask me that?", "You sat down with your coffee. Then you opened that notebook...", "Why are you still here?", "You're going to miss it again." },
                    new[] { "You're not supposed to be awake.", "We've been waiting for you.", "None of this is happening.", "Look at the clock." },
                }));
            refs.Npcs.Add(MakeNpc("Server", new Vector3(11.9f, 0, 10.95f), refs.ServerLook,
                null,
                new[]
                {
                    new[] { "Morning. Your table's free. It's always free.", "The door to the hall sticks. Staff keep the key in the back.", "Don't mind the big clock. It stopped a while ago.", "The bookshop next door has been closed for years. The window never is." },
                    new[] { "Throwing things at them won't stop them. It slows them down, though.", "Did you hear something in the hallway? ...Did you hear something in the hallway?", "You were sitting right there a minute ago.", "Don't go down there." },
                    new[] { "Don't go down there.", "You keep coming back to this part.", "It's quieter if you stop fighting it.", "Wake up. Please." },
                }));

            // ---- tables & chairs
            var tables = B.Group("Tables", cafe);
            Vector3[] round = { new Vector3(4.5f, 0, 7f), new Vector3(7f, 0, 3.2f), new Vector3(13.5f, 0, 3.2f), new Vector3(16f, 0, 7f) };
            int chairSeed = 0;
            foreach (var p in round)
            {
                Props.RoundTable(p, tables);
                for (int k = 0; k < 4; k++)
                {
                    if ((chairSeed++ % 5) == 3) continue;
                    float a = 45f + k * 90f;
                    var dir = Quaternion.Euler(0, a, 0) * Vector3.forward;
                    var ch = Props.Chair(p + dir * 0.85f, a + 180f + Random.Range(-12f, 12f), tables);
                    refs.MovableChairs.Add(ch);
                }
            }
            // long study table with banker's lamps
            Props.RectTable(new Vector3(10.25f, 0, 6.1f), new Vector3(2.8f, 0.76f, 0.95f), Pal.TableWood, tables);
            for (int k = 0; k < 2; k++)
                for (int s = -1; s <= 1; s += 2)
                {
                    var ch = Props.Chair(new Vector3(9.55f + k * 1.4f, 0, 6.1f + s * 0.75f), s > 0 ? 180f : 0f, tables);
                    refs.MovableChairs.Add(ch);
                }
            for (int k = 0; k < 2; k++)
            {
                var lamp = B.Group("BankerLamp", tables, new Vector3(9.55f + k * 1.4f, 0.76f, 6.1f));
                B.LBox(lamp, "Stem", new Vector3(0, 0.15f, 0), new Vector3(0.02f, 0.3f, 0.02f), Pal.Brass);
                B.LBox(lamp, "Shade", new Vector3(0, 0.3f, 0), new Vector3(0.32f, 0.07f, 0.12f), Mats.Emissive(new Color(0.05f, 0.35f, 0.15f), new Color(0.02f, 0.15f, 0.05f)));
                var bl = B.PointLight("LampLight", lamp.position + new Vector3(0, 0.22f, 0), new Color(1f, 0.85f, 0.6f), 0.5f, 2.2f, false, lamp);
                refs.WarmLights.Add(bl);
            }
            B.Box("Rug", new Vector3(10.25f, 0.005f, 6.1f), new Vector3(4.2f, 0.01f, 2.6f), Pal.Rug, cafe, false, false, 1f, false);

            // the chair that will later be found upside-down on a table
            var odd = Props.Chair(new Vector3(17.2f, 0, 4.8f), 200f, tables, null, false);
            refs.UpsideDownChair = odd;
            refs.UpsideDownHome = odd.position;
            refs.UpsideDownHomeRot = odd.rotation;
            refs.UpsideDownTarget = new Vector3(13.5f, 1.44f, 3.2f);

            // café bookshelf on the east wall
            Props.Bookshelf(cafe, new Vector3(x1 - 0.22f, 0, 6.0f), 90f, 2.0f, 2.2f, 5, 11, true);
            Props.Bookshelf(cafe, new Vector3(x1 - 0.22f, 0, 8.05f), 90f, 2.0f, 2.2f, 5, 12, true);

            // plants
            Props.Plant(new Vector3(0.6f, 0, 0.6f), 1.1f, cafe);
            Props.Plant(new Vector3(19.4f, 0, 0.6f), 1.1f, cafe);
            Props.Plant(new Vector3(19.4f, 0, 11.4f), 1.0f, cafe);
            Props.Plant(new Vector3(5.5f, 0, 0.55f), 0.8f, cafe);

            // pictures
            Props.Frame(cafe, new Vector3(0.02f, 1.8f, 2.5f), Quaternion.LookRotation(Vector3.left), new Vector2(0.8f, 0.6f), new Color(0.6f, 0.4f, 0.3f));
            Props.Frame(cafe, new Vector3(0.02f, 1.8f, 9.5f), Quaternion.LookRotation(Vector3.left), new Vector2(0.6f, 0.8f), new Color(0.3f, 0.4f, 0.5f));

            // ---- lighting
            Light main = null;
            foreach (var p in round)
            {
                var l = Props.Pendant(p + Vector3.up * 2.3f, H, Warm, 1.7f, 6.5f, p.x < 10f, null, cafe);
                refs.WarmLights.Add(l);
                if (main == null) main = l;
            }
            refs.WarmLights.Add(Props.Pendant(new Vector3(8.6f, 2.45f, 9.7f), H, Warm, 1.5f, 5.5f, true, Pal.Brass, cafe));
            refs.WarmLights.Add(Props.Pendant(new Vector3(12.0f, 2.45f, 9.7f), H, Warm, 1.5f, 5.5f, false, Pal.Brass, cafe));
            refs.WarmLights.Add(Props.Pendant(new Vector3(10.25f, 2.5f, 6.1f), H, Warm, 1.2f, 5f, false, null, cafe));

            // ---- clues & oddities
            BuildLongcaseClock(cafe, new Vector3(0.0f, 0, 6.0f));
            BuildCafeClues(cafe);

            var paper = B.Group("Newspaper", cafe, new Vector3(4.4f, 0.775f, 6.9f), 20f);
            B.LBox(paper, "Sheet", Vector3.zero, new Vector3(0.42f, 0.006f, 0.3f), Mats.Lit(new Color(0.82f, 0.8f, 0.74f), 0.05f), true);
            B.LBox(paper, "Headline", new Vector3(0, 0.004f, 0.09f), new Vector3(0.36f, 0.002f, 0.05f), Pal.Black);
            for (int i = 0; i < 4; i++) B.LBox(paper, "Column", new Vector3(-0.15f + i * 0.1f, 0.004f, -0.04f), new Vector3(0.07f, 0.002f, 0.16f), Mats.Lit(new Color(0.4f, 0.4f, 0.4f)));
            Readable.Attach(paper.gameObject, "The Evening Ledger", "the newspaper",
                "THE EVENING LEDGER - Late Edition\n\nSTUDY CAFÉ 'OPEN AS USUAL' DESPITE REPORTS\n\n" +
                "Neighbours say the lights of the corner study café have not turned off in eleven days. " +
                "Regulars report that the staff 'remember every order' - even for customers who have never visited.\n\n" +
                "Asked for comment, the owner said only: \"Everyone comes back. You'll see.\"\n\n" +
                "The date at the top of the page has been smudged out.");

            var phone = B.Group("Phone", cafe, new Vector3(16.1f, 0.775f, 6.8f), -30f);
            B.LBox(phone, "Body", Vector3.zero, new Vector3(0.075f, 0.01f, 0.15f), Pal.Black, true);
            B.LBox(phone, "Screen", new Vector3(0, 0.0055f, 0), new Vector3(0.065f, 0.002f, 0.13f), Mats.Emissive(Color.black, new Color(0.25f, 0.35f, 0.5f)));
            Inspectable.Attach(phone.gameObject, "the phone",
                "A phone, face up. No signal. The lock screen reads 3:15. The big clock across the room says something else entirely.",
                "Twelve missed calls. All from a number you almost recognise.",
                "You try to call out. The screen just shows 3:15. It hasn't changed since you sat down.");

            refs.HideInMorning.Add(paper.gameObject);
            var coat = B.Group("Coat", cafe, new Vector3(6.4f, 0.6f, 3.75f), 30f);
            B.LBox(coat, "Coat", Vector3.zero, new Vector3(0.45f, 0.5f, 0.12f), Mats.Lit(new Color(0.3f, 0.25f, 0.2f), 0.1f), true, Quaternion.Euler(10, 0, 0));
            Inspectable.Attach(coat.gameObject, "the coat",
                "A coat draped over a chair. The pockets are stuffed with receipts - every one for the same order.",
                "It's your size. You don't remember owning it.");
            refs.HideInMorning.Add(coat.gameObject);

            // throwables lying around the café (extra supply for the window puzzle)
            Throwable.Create(ThrowKind.Cup, new Vector3(7.2f, 0.8f, 3.1f));
            Throwable.Create(ThrowKind.Cup, new Vector3(10.9f, 0.8f, 6.0f));
            var floorCup = Throwable.Create(ThrowKind.Cup, new Vector3(9.4f, 0.08f, 1.9f));
            floorCup.DisplayName = "coffee cup (still warm)";

            // security camera that feeds the bunker monitors
            var camGo = new GameObject("SecurityCamera");
            camGo.transform.SetParent(cafe, false);
            camGo.transform.position = new Vector3(19.5f, 2.9f, 0.5f);
            camGo.transform.LookAt(new Vector3(9f, 0.8f, 8.5f));
            B.LBox(camGo.transform, "Housing", new Vector3(0, 0, -0.1f), new Vector3(0.12f, 0.1f, 0.25f), Pal.DarkMetal);
            B.Prim(PrimitiveType.Sphere, camGo.transform, "RecLight", new Vector3(0.04f, 0.05f, 0.02f), Vector3.one * 0.025f, Mats.Emissive(Color.red, Color.red * 4f), null, false);
            var sc = camGo.AddComponent<Camera>();
            sc.fieldOfView = 70f;
            sc.nearClipPlane = 0.2f;
            sc.farClipPlane = 30f;
            sc.targetTexture = new RenderTexture(320, 200, 16) { name = "SecurityFeed" };
            sc.enabled = false;
            refs.SecurityCam = sc;

            refs.PlayerStart = new Vector3(3.2f, 0.05f, 4.4f);
            refs.PlayerYaw = 48f;
        }

        CafeNPC MakeNpc(string speaker, Vector3 pos, HumanoidRig.Look look, string repeat, string[][] lines)
        {
            var go = new GameObject("NPC_" + speaker);
            go.transform.SetParent(root, false);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, 180f, 0));
            var rig = HumanoidRig.Build(go.transform, look);
            var col = go.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0, 0.95f, 0);
            col.height = 1.9f;
            col.radius = 0.36f; // a little generous so "talk to" is easy to target across the counter
            var npc = go.AddComponent<CafeNPC>();
            npc.Speaker = speaker;
            npc.Rig = rig;
            npc.RepeatLine = repeat;
            npc.LinesByStage = lines;
            return npc;
        }
    }
}
