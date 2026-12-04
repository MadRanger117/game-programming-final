using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace ZombieEscape
{
    public partial class LevelBuilder
    {
        // ------------------------------------------------------------------ T-shaped hallway

        void BuildHallway()
        {
            var hall = B.Group("Hallway", root);
            float hz0 = LevelLayout.HallZ0, hz1 = LevelLayout.HallZ1, wx1 = LevelLayout.HallWestX1, nz = LevelLayout.HallNorthZ;

            Floor("HallFloorMain", -WT, 20f + WT, hz0, hz1, 0, Pal.WoodHall);
            Floor("HallFloorWest", -WT, wx1, hz1, nz + WT, 0, Pal.WoodHall);
            CeilingSlab("HallCeilingMain", -WT, 20f + WT, hz0, hz1, H, Pal.Ceiling);
            CeilingSlab("HallCeilingWest", -WT, wx1, hz1, nz + WT, H, Pal.Ceiling);

            WallZ("HallWestWall", -WT / 2, hz0, nz + WT, 0, H, Pal.WallHall);
            WallZ("HallWestWainscot", 0.015f, hz0 + WT / 2, nz, 0, 1.0f, Pal.Wainscot, 0.03f, false);
            WallZ("HallEastWall", 20f + WT / 2, hz0, hz1, 0, H, Pal.WallHall);
            WallZ("HallEastWainscot", 20f - 0.015f, hz0 + WT / 2, hz1 - WT / 2, 0, 1.0f, Pal.Wainscot, 0.03f, false);

            // end of the west arm: boarded doorway (zombie spawn)
            WallX("HallNorthWall", nz + WT / 2, -WT, wx1 - WT / 2, 0, H, Pal.WallHall, WT, true, new Op(1.75f, 1.2f, 0, 2.2f));
            Alcove("BoardedDoorway", new Vector3(1.75f, 0, nz), Vector3.forward, 1.2f, 1.6f, 2.2f);
            B.Box("BrokenBoardA", new Vector3(1.55f, 2.0f, nz + 0.02f), new Vector3(1.0f, 0.14f, 0.04f), Pal.ShelfWood, hall, false, false, 1f, true, Quaternion.Euler(0, 0, 12f));
            B.Box("BrokenBoardB", new Vector3(2.15f, 1.75f, nz + 0.05f), new Vector3(0.6f, 0.12f, 0.04f), Pal.ShelfWood, hall, false, false, 1f, true, Quaternion.Euler(0, 0, -35f));
            B.Box("BrokenBoardC", new Vector3(1.2f, 0.4f, nz - 0.2f), new Vector3(0.7f, 0.12f, 0.04f), Pal.ShelfWood, hall, false, false, 1f, true, Quaternion.Euler(80f, 20f, 0));
            AddSpawn("The boarded doorway at the end of the hallway", new Vector3(1.75f, 0, nz + 1.0f), 180f);

            B.Box("Runner", new Vector3(10.5f, 0.005f, 13.75f), new Vector3(16f, 0.01f, 1.2f), Pal.Rug, hall, false, false, 1f, false);
            B.Box("RunnerWest", new Vector3(1.75f, 0.005f, 20.5f), new Vector3(1.2f, 0.01f, 9f), Pal.Rug, hall, false, false, 1f, false);

            // lighting: dimmer than the café, one faulty light
            var hc = new Color(1f, 0.8f, 0.6f);
            // the hall fuse has blown: two lights are dead and the rest run dim until the panel is fixed
            var l1 = Props.CeilingLight(new Vector3(6f, H, 13.75f), hc, 0.6f, 5.5f, false, hall);
            l1.GetComponent<FlickerLight>().ExtraChance = 0.06f;
            refs.WarmLights.Add(l1);
            refs.DimUntilPower.Add(l1);
            var l2 = Props.CeilingLight(new Vector3(12.5f, H, 13.75f), hc, 1.0f, 5.5f, true, hall, true);
            refs.WarmLights.Add(l2);
            refs.HallPowered.Add(l2.GetComponent<FlickerLight>());
            var l3 = Props.CeilingLight(new Vector3(18.3f, H, 13.75f), hc, 0.65f, 5.5f, false, hall);
            refs.WarmLights.Add(l3);
            refs.DimUntilPower.Add(l3);
            refs.HallFigureLight = l3.GetComponent<FlickerLight>();
            var l4 = Props.CeilingLight(new Vector3(1.75f, H, 17.5f), hc, 0.55f, 5f, false, hall);
            refs.WarmLights.Add(l4);
            refs.DimUntilPower.Add(l4);
            refs.ShyLight = l4.GetComponent<FlickerLight>();
            var l5 = Props.CeilingLight(new Vector3(1.75f, H, 23f), hc, 1.0f, 5.5f, true, hall, true);
            refs.WarmLights.Add(l5);
            refs.HallPowered.Add(l5.GetComponent<FlickerLight>());

            Props.Frame(hall, new Vector3(-0.0f + 0.02f, 1.75f, 14.2f), Quaternion.LookRotation(Vector3.left), new Vector2(0.5f, 0.7f), new Color(0.35f, 0.3f, 0.45f));
            Props.Frame(hall, new Vector3(8f, 1.75f, hz1 - WT / 2 - 0.04f), Quaternion.LookRotation(Vector3.forward), new Vector2(0.9f, 0.6f), new Color(0.5f, 0.35f, 0.25f));
            Props.Frame(hall, new Vector3(15.5f, 1.75f, hz1 - WT / 2 - 0.04f), Quaternion.LookRotation(Vector3.forward), new Vector2(0.6f, 0.6f), new Color(0.25f, 0.4f, 0.35f));
            Props.Frame(hall, new Vector3(0.02f, 1.75f, 19.5f), Quaternion.LookRotation(Vector3.left), new Vector2(0.6f, 0.8f), new Color(0.45f, 0.2f, 0.2f));
            Props.Plant(new Vector3(0.45f, 0, 25.5f), 0.8f, hall);

            BuildDrawer(hall);
            BuildFuseBox(hall);
            BuildHallwayClues(hall);
            var rzGo = new GameObject("HallReverb");
            rzGo.transform.SetParent(hall, false);
            rzGo.transform.position = new Vector3(8f, 1.5f, 15f);
            var rz = rzGo.AddComponent<AudioReverbZone>();
            rz.reverbPreset = AudioReverbPreset.Hallway;
            rz.minDistance = 6f;
            rz.maxDistance = 12f;
        }

        void BuildDrawer(Transform hall)
        {
            // Small wooden cabinet at the far (east) end of the hallway; front faces west (local +Z = world -X).
            var cab = B.Group("HallwayDrawer", hall, new Vector3(19.72f, 0, 13.75f), -90f);
            var wood = Pal.Counter;
            B.LBox(cab, "Back", new Vector3(0, 0.45f, -0.23f), new Vector3(0.8f, 0.9f, 0.04f), wood, true);
            B.LBox(cab, "SideL", new Vector3(-0.38f, 0.45f, 0), new Vector3(0.04f, 0.9f, 0.5f), wood, true);
            B.LBox(cab, "SideR", new Vector3(0.38f, 0.45f, 0), new Vector3(0.04f, 0.9f, 0.5f), wood, true);
            B.LBox(cab, "Top", new Vector3(0, 0.89f, 0), new Vector3(0.86f, 0.04f, 0.54f), Pal.CounterTop, true);
            B.LBox(cab, "Lower", new Vector3(0, 0.3f, 0), new Vector3(0.76f, 0.6f, 0.46f), wood, true);
            B.LBox(cab, "LowerDoor", new Vector3(0, 0.31f, 0.235f), new Vector3(0.68f, 0.5f, 0.015f), Pal.ShelfWood);
            B.LBox(cab, "LowerKnob", new Vector3(0.25f, 0.31f, 0.25f), new Vector3(0.03f, 0.06f, 0.03f), Pal.Brass);
            var navC = new GameObject("NavFootprint");
            navC.transform.SetParent(cab, false);
            navC.transform.localPosition = new Vector3(0, 0.45f, 0);
            NavBaker.AddBox(navC.transform, new Vector3(0.86f, 0.9f, 0.6f));

            var slide = new GameObject("Slide").transform;
            slide.SetParent(cab, false);
            slide.localPosition = new Vector3(0, 0.62f, 0);
            B.LBox(slide, "Front", new Vector3(0, 0.11f, 0.235f), new Vector3(0.74f, 0.2f, 0.03f), wood, true);
            B.LBox(slide, "Knob", new Vector3(0, 0.11f, 0.262f), new Vector3(0.1f, 0.03f, 0.03f), Pal.Brass, true);
            B.LBox(slide, "Floor", new Vector3(0, 0.005f, 0), new Vector3(0.72f, 0.01f, 0.44f), Pal.ShelfWood, true);
            B.LBox(slide, "SideL", new Vector3(-0.355f, 0.06f, 0), new Vector3(0.01f, 0.11f, 0.44f), Pal.ShelfWood);
            B.LBox(slide, "SideR", new Vector3(0.355f, 0.06f, 0), new Vector3(0.01f, 0.11f, 0.44f), Pal.ShelfWood);
            B.LBox(slide, "BackPanel", new Vector3(0, 0.06f, -0.215f), new Vector3(0.7f, 0.11f, 0.01f), Pal.ShelfWood);

            var slots = new Transform[3];
            for (int i = 0; i < 3; i++)
            {
                slots[i] = new GameObject("Slot" + i).transform;
                slots[i].SetParent(slide, false);
                slots[i].localPosition = new Vector3(-0.22f + i * 0.22f, 0.065f, 0.07f);
            }
            var drawer = cab.gameObject.AddComponent<Drawer>();
            drawer.Slide = slide;
            drawer.Slots = slots;
            drawer.OpenDistance = 0.34f;
            drawer.AddInitial(ThrowKind.Cup);
            drawer.AddInitial(ThrowKind.Block);
            drawer.AddInitial(ThrowKind.Paperweight);
            refs.Drawer = drawer;

            // a little lamp on top so it reads as a destination
            B.Prim(PrimitiveType.Cylinder, cab, "LampBase", new Vector3(0.22f, 0.93f, -0.05f), new Vector3(0.1f, 0.02f, 0.1f), Pal.Brass);
            B.LBox(cab, "LampStem", new Vector3(0.22f, 1.05f, -0.05f), new Vector3(0.015f, 0.22f, 0.015f), Pal.Brass);
            B.Prim(PrimitiveType.Cylinder, cab, "LampShade", new Vector3(0.22f, 1.18f, -0.05f), new Vector3(0.2f, 0.07f, 0.2f), Mats.Emissive(new Color(0.9f, 0.8f, 0.6f), new Color(0.9f, 0.6f, 0.3f)));
            var ll = B.PointLight("DrawerLamp", cab.TransformPoint(new Vector3(0.22f, 1.15f, 0.05f)), new Color(1f, 0.75f, 0.45f), 0.7f, 2.5f, false, cab);
            refs.WarmLights.Add(ll);
        }

        // ------------------------------------------------------------------ bookstore

        void BuildBookstore()
        {
            var bs = B.Group("Bookstore", root);
            float x0 = LevelLayout.BookX0, x1 = LevelLayout.BookX1, z0 = LevelLayout.BookZ0, z1 = LevelLayout.BookZ1;
            float wz = LevelLayout.WindowZ;

            Floor("BookFloor", x0, x1 + WT, z0, z1 + WT, 0, Pal.WoodBook);
            CeilingSlab("BookCeiling", x0, x1 + WT, z0, z1 + WT, H, Pal.Ceiling);

            // south wall with gray door 1 (locked) + hallway-side skin
            var doorOp = new Op(LevelLayout.BookDoorX, 1.5f, 0, 2.2f);
            WallX("BookSouthWall", z0, x0 - WT / 2, x1 + WT, 0, H, Pal.WallBook, WT, true, doorOp);
            WallX("HallSkinN", z0 - WT / 2 - 0.01f, x0 - WT / 2, x1, 0, H, Pal.WallHall, 0.02f, false, doorOp);
            WallX("HallWainscotN", z0 - WT / 2 - 0.025f, x0 - WT / 2, x1, 0, 1.0f, Pal.Wainscot, 0.03f, false, new Op(LevelLayout.BookDoorX, 1.66f, 0, 2.2f));
            refs.BookstoreDoor = Door.Build(root, "BookstoreDoor", new Vector3(LevelLayout.BookDoorX, 0, z0), 0, 1.5f, 2.2f,
                Pal.DoorWood, Pal.DoorFrame, Pal.Handle, true, true);
            refs.BookstoreDoor.Label = "bookstore door";
            refs.BookstoreDoor.LockedMessage = "Locked tight. A wire runs from above the door into the bookstore.";

            // east wall with the back-room doorway (zombie spawn, only once the bookstore is open)
            WallZ("BookEastWall", x1 + WT / 2, z0, z1 + WT, 0, H, Pal.WallBook, WT, true, new Op(23f, 1.2f, 0, 2.2f));
            Alcove("BackRoom", new Vector3(x1, 0, 23f), Vector3.right, 1.2f, 1.6f, 2.2f);
            AddSpawn("The bookstore's back room", new Vector3(x1 + 1.0f, 0, 23f), -90f, Flag.ButtonPressed);

            // north wall with the secret opening (behind the false-book shelf)
            WallX("BookNorthWall", z1 + WT / 2, x0 - WT / 2, x1 + WT, 0, H + 0.2f, Pal.WallBook, WT, true,
                new Op((LevelLayout.SecretX0 + LevelLayout.SecretX1) / 2, LevelLayout.SecretX1 - LevelLayout.SecretX0, 0, 2.3f));

            // west wall with the wooden casement window (thrown through), hallway-side skin
            var winOp = new Op(wz, 1.4f, 0.95f, 2.5f);
            WallZ("BookWestWall", x0, z0, z1, 0, H, Pal.WallBook, WT, true, winOp);
            WallZ("HallSkinE", x0 - WT / 2 - 0.01f, z0 + WT / 2, z1, 0, H, Pal.WallHall, 0.02f, false, winOp);
            WallZ("HallWainscotE", x0 - WT / 2 - 0.025f, z0 + WT / 2, z1, 0, 1.0f, Pal.Wainscot, 0.03f, false, winOp);
            BuildWoodenWindow(bs, new Vector3(x0, 0, wz));

            BuildButtonPillar(bs, wz);
            BuildPillarLantern(bs, wz);
            BuildBookshelves(bs);

            // clerk desk with the false-book clue
            var desk = Props.RectTable(new Vector3(16.6f, 0, 17.6f), new Vector3(1.8f, 0.82f, 0.7f), Pal.CounterTop, bs);
            B.LBox(desk, "Front", new Vector3(0, 0.42f, -0.33f), new Vector3(1.8f, 0.8f, 0.04f), Pal.Counter);
            var reg = B.Group("OldRegister", desk, new Vector3(0.45f, 0.82f, 0.05f));
            B.LBox(reg, "Body", new Vector3(0, 0.12f, 0), new Vector3(0.38f, 0.24f, 0.32f), Pal.Brass);
            B.LBox(reg, "Keys", new Vector3(0, 0.22f, -0.12f), new Vector3(0.3f, 0.06f, 0.1f), Pal.DarkMetal, false, Quaternion.Euler(-25, 0, 0));
            var note = B.Group("ClueNote", desk, new Vector3(-0.15f, 0.825f, -0.1f), 8f);
            B.LBox(note, "Paper", Vector3.zero, new Vector3(0.2f, 0.004f, 0.27f), Pal.Paper, false);
            B.Collider(note, Vector3.zero, new Vector3(0.3f, 0.08f, 0.35f), false);
            B.Quad(note, "Crescent", new Vector3(0, 0.003f, -0.06f), 0.07f, 0.07f,
                Mats.Lit(Color.white, 0.1f, 0, Tex.SymbolTex(Symbol.Crescent, new Color(0.1f, 0.1f, 0.12f), new Color(0.93f, 0.91f, 0.84f), 64)), Quaternion.Euler(90, 0, 0));
            refs.BookClue = Readable.Attach(note.gameObject, "Staff Note", "the note under the register",
                "STAFF ONLY\n\nIf the customers start repeating themselves, go downstairs. Don't wait for closing.\n\n" +
                "The way down is shelved with the night.\nFind the book marked with a crescent.\n" +
                "It's on the wall across from the door you came in through.\n\n" +
                "Don't bother pulling the others. They're only books.\n\n- M.",
                Flag.ClueRead, new[] { Symbol.Crescent }, "Drawn at the bottom of the note:");
            var dl = B.PointLight("DeskLamp", new Vector3(17.2f, 1.25f, 17.75f), new Color(1f, 0.8f, 0.55f), 0.8f, 3f, false, bs);
            refs.DeskLamp = dl;
            B.Prim(PrimitiveType.Cylinder, desk, "LampShade", new Vector3(0.6f, 1.25f - 0.0f, 0.15f), new Vector3(0.24f, 0.08f, 0.24f), Pal.LampShade);
            B.LBox(desk, "LampStem", new Vector3(0.6f, 1.03f, 0.15f), new Vector3(0.02f, 0.42f, 0.02f), Pal.Brass);
            refs.WarmLights.Add(dl);
            Props.Chair(new Vector3(16.6f, 0, 18.35f), 180f, bs);
            BuildBookstoreClues(bs, desk);

            // reading corner
            var chair = B.Group("Armchair", bs, new Vector3(6.6f, 0, 24.1f), 150f);
            B.LBox(chair, "Seat", new Vector3(0, 0.25f, 0), new Vector3(0.85f, 0.5f, 0.8f), Pal.Fabric);
            B.LBox(chair, "Back", new Vector3(0, 0.75f, -0.32f), new Vector3(0.85f, 0.6f, 0.18f), Pal.Fabric);
            B.LBox(chair, "ArmL", new Vector3(-0.38f, 0.6f, 0), new Vector3(0.12f, 0.25f, 0.8f), Pal.Fabric);
            B.LBox(chair, "ArmR", new Vector3(0.38f, 0.6f, 0), new Vector3(0.12f, 0.25f, 0.8f), Pal.Fabric);
            B.Collider(chair, new Vector3(0, 0.5f, 0), new Vector3(0.9f, 1.0f, 0.85f));
            B.Box("ReadingRug", new Vector3(7.2f, 0.005f, 23.6f), new Vector3(2.6f, 0.01f, 2.0f), Pal.Rug, bs, false, false, 1f, false);

            Props.Plant(new Vector3(19.45f, 0, 15.95f), 0.9f, bs);
            Props.Plant(new Vector3(4.45f, 0, 15.98f), 0.8f, bs);
            Props.Plant(new Vector3(15.3f, 0, 18.2f), 0.7f, bs);

            // lighting
            var bc = new Color(1f, 0.82f, 0.6f);
            // the shop is on the dead hall circuit: dark (lantern, desk lamp, reading lamp) until the fuse box is fixed
            foreach (var lp in new[] { new Vector3(7f, H, 18.5f), new Vector3(15f, H, 18.5f), new Vector3(7f, H, 23.5f), new Vector3(15f, H, 23.5f) })
            {
                var bl = Props.CeilingLight(lp, bc, 1.4f, 7f, lp.x > 10f ^ lp.z > 20f, bs, true);
                refs.WarmLights.Add(bl);
                refs.HallPowered.Add(bl.GetComponent<FlickerLight>());
            }
        }

        void BuildButtonPillar(Transform parent, float wz)
        {
            float px = 8.5f;
            B.Box("Pillar", new Vector3(px, H / 2, wz), new Vector3(0.8f, H, 0.8f), Pal.WallBook, parent);
            float face = px - 0.4f;

            var g = B.Group("WallButton", parent, new Vector3(face, 1.35f, wz));
            g.rotation = Quaternion.LookRotation(Vector3.right); // local -Z faces the window
            // an old brass bell-push on a wooden mount
            B.LBox(g, "Mount", new Vector3(0, 0, -0.02f), new Vector3(0.38f, 0.38f, 0.04f), Pal.DoorPanel);
            B.LBox(g, "MountEdge", new Vector3(0, 0, -0.012f), new Vector3(0.42f, 0.42f, 0.02f), Pal.DoorFrame);
            B.Prim(PrimitiveType.Cylinder, g, "Rose", new Vector3(0, 0, -0.045f), new Vector3(0.24f, 0.012f, 0.24f), Pal.Handle, Quaternion.Euler(90, 0, 0));
            var cap = B.Prim(PrimitiveType.Cylinder, g, "ButtonCap", new Vector3(0, 0, -0.07f), new Vector3(0.14f, 0.03f, 0.14f),
                Mats.Lit(new Color(0.85f, 0.82f, 0.72f), 0.75f), Quaternion.Euler(90, 0, 0));
            var lamp = B.Prim(PrimitiveType.Sphere, g, "StatusLamp", new Vector3(0, 0.45f, -0.05f), Vector3.one * 0.07f,
                Mats.Emissive(new Color(0.35f, 0.22f, 0.1f), new Color(1f, 0.55f, 0.2f) * 0.6f), null, false);
            B.LBox(g, "LampCage", new Vector3(0, 0.45f, -0.03f), new Vector3(0.11f, 0.11f, 0.02f), Pal.Handle);
            var sl = B.PointLight("StatusLight", g.TransformPoint(new Vector3(0, 0.45f, -0.3f)), new Color(1f, 0.6f, 0.3f), 0.35f, 1.8f, false, g);

            var trig = g.gameObject.AddComponent<BoxCollider>();
            trig.isTrigger = true;
            trig.center = new Vector3(0, 0, -0.38f);
            trig.size = new Vector3(0.8f, 0.8f, 0.72f);

            // the covering board (a cork notice board hanging on a nail)
            var cover = new GameObject("CoverBoard");
            cover.transform.SetParent(parent, false);
            cover.transform.SetPositionAndRotation(g.TransformPoint(new Vector3(0, 0.02f, -0.11f)), g.rotation);
            cover.AddComponent<MeshFilter>().sharedMesh = MeshGen.Box(new Vector3(0.6f, 0.64f, 0.04f), 1f);
            cover.AddComponent<MeshRenderer>().sharedMaterial = Pal.CorkBoard;
            cover.AddComponent<BoxCollider>().size = new Vector3(0.6f, 0.64f, 0.04f);
            B.LBox(cover.transform, "FrameEdge", new Vector3(0, 0, 0.005f), new Vector3(0.66f, 0.7f, 0.035f), Pal.ShelfWood);
            B.LBox(cover.transform, "NoteA", new Vector3(-0.12f, 0.1f, -0.022f), new Vector3(0.16f, 0.2f, 0.004f), Pal.Paper);
            B.LBox(cover.transform, "NoteB", new Vector3(0.12f, -0.08f, -0.022f), new Vector3(0.18f, 0.14f, 0.004f), Mats.Lit(new Color(0.95f, 0.9f, 0.5f)));
            B.LBox(cover.transform, "String", new Vector3(0, 0.38f, 0), new Vector3(0.01f, 0.14f, 0.01f), Pal.Black);
            var rb = cover.AddComponent<Rigidbody>();
            rb.mass = 1.5f;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            var cb = cover.AddComponent<CoverBoard>();
            cb.KnockDirection = Vector3.left;

            var wb = g.gameObject.AddComponent<WallButton>();
            wb.Cover = cb;
            wb.DoorToUnlock = refs.BookstoreDoor;
            wb.ButtonCap = cap.transform;
            wb.CapRenderer = cap.GetComponent<Renderer>();
            wb.StatusLamp = lamp.GetComponent<Renderer>();
            wb.StatusLight = sl;
            refs.Cover = cb;
            refs.Button = wb;

            // wire conduit from the button to the bookstore door - a visual hint at the connection
            var wire = Pal.DarkMetal;
            float cy = H - 0.04f;
            B.Box("Conduit1", new Vector3(face - 0.02f, (1.85f + cy) / 2, wz), new Vector3(0.03f, cy - 1.85f, 0.03f), wire, parent, false, false);
            B.Box("Conduit2", new Vector3((face + LevelLayout.BookDoorX) / 2, cy, wz), new Vector3(LevelLayout.BookDoorX - face, 0.03f, 0.03f), wire, parent, false, false);
            float dz = LevelLayout.BookZ0 + WT / 2 + 0.03f;
            B.Box("Conduit3", new Vector3(LevelLayout.BookDoorX, cy, (wz + dz) / 2), new Vector3(0.03f, 0.03f, wz - dz), wire, parent, false, false);
            B.Box("Conduit4", new Vector3(LevelLayout.BookDoorX, (2.5f + cy) / 2, dz), new Vector3(0.03f, cy - 2.5f, 0.03f), wire, parent, false, false);
        }

        void BuildBookshelves(Transform bs)
        {
            float z1 = LevelLayout.BookZ1;
            float northZ = z1 - WT / 2 - 0.2f;     // shelf centre against the north wall
            float westX = LevelLayout.BookX0 + WT / 2 + 0.2f;
            float eastX = LevelLayout.BookX1 - WT / 2 - 0.2f;
            float southZ = LevelLayout.BookZ0 + WT / 2 + 0.2f;
            const float SH = 2.4f;
            const int ROWS = 6;
            int seed = 100;

            Material Cover(float r, float g, float b) => Mats.Lit(new Color(r, g, b), 0.35f);

            void Decoy(ShelfBuild sb, int row, float x, Symbol s, string title, Material m)
            {
                var b = Props.Book(sb, row, x, 0.065f, 0.29f, m, s, title, false, 0.01f);
                refs.WrongBooks.Add(b);
            }

            // north wall (regular units)
            float[] nx = { 5.05f, 7.0f, 8.95f, 10.9f, 12.85f };
            foreach (float x in nx)
            {
                var res = x == 10.9f ? new List<Reserve> { new Reserve(3, -0.05f, 0.05f) } : null;
                var sb = Props.Bookshelf(bs, new Vector3(x, 0, northZ), 0, 1.9f, SH, ROWS, seed++, true, res);
                if (x == 10.9f) Decoy(sb, 3, 0f, Symbol.Triangle, "The Third Angle", Cover(0.5f, 0.15f, 0.1f));
                refs.BookFallPoints.Add(new Vector3(x, 2.0f, northZ - 0.35f));
            }
            Props.Bookshelf(bs, new Vector3(14.4f, 0, northZ), 0, 1.1f, SH, ROWS, seed++, true);
            Props.Bookshelf(bs, new Vector3(17.95f, 0, northZ), 0, 1.9f, SH, ROWS, seed++, true);
            Props.Bookshelf(bs, new Vector3(19.45f, 0, northZ), 0, 1.0f, SH, ROWS, seed++, true);
            refs.BookFallPoints.Add(new Vector3(17.95f, 2.0f, northZ - 0.35f));

            // ---- the secret shelf: hinged at its back-left corner, swings into the room
            var pivot = B.Group("SecretShelfPivot", bs, new Vector3(LevelLayout.SecretX0, 0, z1 - WT / 2));
            var reserved = new List<Reserve> { new Reserve(3, -0.31f, -0.2f), new Reserve(3, 0.1f, 0.2f) };
            var secret = Props.Bookshelf(pivot, new Vector3(0.7f, 0, -0.2f), 0, 1.4f, SH, ROWS, 999, false, reserved);
            var obstacle = secret.Root.gameObject.AddComponent<NavMeshObstacle>();
            obstacle.shape = NavMeshObstacleShape.Box;
            obstacle.center = new Vector3(0, SH / 2, 0);
            obstacle.size = new Vector3(1.4f, SH, 0.45f);
            obstacle.carving = true;
            obstacle.carveOnlyStationary = false;
            var shelf = pivot.gameObject.AddComponent<SecretShelf>();
            shelf.Pivot = pivot;
            shelf.Obstacle = obstacle;
            refs.Shelf = shelf;
            // correct book: crescent symbol + title + taller, darker, sticking out slightly
            var correct = Props.Book(secret, 3, 0.15f, 0.08f, 0.32f, Cover(0.07f, 0.09f, 0.22f), Symbol.Crescent,
                "Nocturne: Notes Under a Crescent Moon", true, 0.035f, new Color(0.92f, 0.92f, 0.85f));
            correct.Shelf = shelf;
            refs.CorrectBook = correct;
            Decoy(secret, 3, -0.255f, Symbol.Sun, "Daybreak", Cover(0.6f, 0.4f, 0.1f));

            // west wall (beside the window)
            var w1 = Props.Bookshelf(bs, new Vector3(westX, 0, 16.5f), -90f, 1.7f, SH, ROWS, seed++, true);
            var w2 = Props.Bookshelf(bs, new Vector3(westX, 0, 18.5f), -90f, 1.9f, SH, ROWS, seed++, true, new List<Reserve> { new Reserve(3, -0.05f, 0.05f) });
            Decoy(w2, 3, 0f, Symbol.Star, "Starlight Index", Cover(0.15f, 0.2f, 0.4f));
            Props.Bookshelf(bs, new Vector3(westX, 0, 23.25f), -90f, 1.6f, SH, ROWS, seed++, true);
            Props.Bookshelf(bs, new Vector3(westX, 0, 24.85f), -90f, 1.5f, SH, ROWS, seed++, true);
            refs.BookFallPoints.Add(new Vector3(westX + 0.35f, 2.0f, 16.5f));

            // east wall
            var e2 = Props.Bookshelf(bs, new Vector3(eastX, 0, 19.2f), 90f, 1.8f, SH, ROWS, seed++, true, new List<Reserve> { new Reserve(2, -0.05f, 0.05f) });
            Decoy(e2, 2, 0f, Symbol.Eye, "The Watcher in the Stacks", Cover(0.3f, 0.3f, 0.3f));
            Props.Bookshelf(bs, new Vector3(eastX, 0, 17.3f), 90f, 1.8f, SH, ROWS, seed++, true);
            Props.Bookshelf(bs, new Vector3(eastX, 0, 21.1f), 90f, 1.8f, SH, ROWS, seed++, true);
            Props.Bookshelf(bs, new Vector3(eastX, 0, 24.6f), 90f, 1.7f, SH, ROWS, seed++, true);
            refs.BookFallPoints.Add(new Vector3(eastX - 0.35f, 2.0f, 21.1f));

            // south wall (either side of the door)
            Props.Bookshelf(bs, new Vector3(6.2f, 0, southZ), 180f, 1.9f, SH, ROWS, seed++, true);
            Props.Bookshelf(bs, new Vector3(8.2f, 0, southZ), 180f, 1.9f, SH, ROWS, seed++, true);
            Props.Bookshelf(bs, new Vector3(14.2f, 0, southZ), 180f, 1.9f, SH, ROWS, seed++, true);

            // island: the "unusual" double-sided shelf - messy, books out of place, odd symbols
            var i1 = Props.Bookshelf(bs, new Vector3(13.05f, 0, 20.3f), 0, 1.9f, 2.0f, 5, seed++, true, new List<Reserve> { new Reserve(3, -0.05f, 0.05f) }, 0.35f);
            Decoy(i1, 3, 0f, Symbol.Sun, "Sunrise Recipes", Cover(0.7f, 0.5f, 0.15f));
            Props.Bookshelf(bs, new Vector3(14.95f, 0, 20.3f), 0, 1.9f, 2.0f, 5, seed++, true, null, 0.35f);
            Props.Bookshelf(bs, new Vector3(13.05f, 0, 20.7f), 180f, 1.9f, 2.0f, 5, seed++, true, null, 0.35f);
            var i4 = Props.Bookshelf(bs, new Vector3(14.95f, 0, 20.7f), 180f, 1.9f, 2.0f, 5, seed++, true, new List<Reserve> { new Reserve(2, -0.05f, 0.05f) }, 0.35f);
            Decoy(i4, 2, 0f, Symbol.Spiral, "Spiral Stairs", Cover(0.35f, 0.15f, 0.35f));
            refs.BookFallPoints.Add(new Vector3(14f, 1.9f, 19.8f));
        }
    }
}
