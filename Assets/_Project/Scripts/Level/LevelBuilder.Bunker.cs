using UnityEngine;

namespace ZombieEscape
{
    public partial class LevelBuilder
    {
        void BuildBunker()
        {
            var bk = B.Group("Bunker", root);
            float sx0 = LevelLayout.StairX0, sx1 = LevelLayout.StairX1, cx = LevelLayout.StairCenterX;
            float by = LevelLayout.BunkerY, bc = LevelLayout.BunkerCeiling;
            float bx0 = LevelLayout.BunkerX0, bx1 = LevelLayout.BunkerX1, bz0 = LevelLayout.BunkerZ0, bz1 = LevelLayout.BunkerZ1;
            float topZ = LevelLayout.StairTopZ, botZ = LevelLayout.StairBottomZ;
            float z1 = LevelLayout.BookZ1 + WT;

            // ---------------- stairwell
            Floor("StairLanding", sx0, sx1, z1, topZ, 0, Pal.ConcreteFloor);
            Vector3 a = new Vector3(cx, 0, topZ), b = new Vector3(cx, by, botZ);
            Vector3 dir = (b - a).normalized;
            Vector3 normal = Vector3.Cross(dir, Vector3.right);
            var ramp = B.Box("StairRamp", (a + b) / 2 - normal * 0.1f, new Vector3(sx1 - sx0, 0.2f, (b - a).magnitude + 0.1f),
                Pal.ConcreteFloor, bk, true, true, 1f, false, Quaternion.LookRotation(dir, normal));
            ramp.GetComponent<MeshRenderer>().enabled = false;
            int steps = 12;
            float stepD = (botZ - topZ) / steps, stepH = -by / steps;
            for (int i = 0; i < steps; i++)
            {
                float top = -(i + 0.5f) * stepH;
                B.Box("Step", new Vector3(cx, top - stepH / 2, topZ + i * stepD + stepD / 2), new Vector3(sx1 - sx0, stepH, stepD),
                    Pal.Concrete, bk, false, false, 1f, true);
                B.Box("StepNose", new Vector3(cx, top + 0.005f, topZ + i * stepD + 0.04f), new Vector3(sx1 - sx0, 0.01f, 0.06f),
                    Pal.Hazard, bk, false, false, 4f, false);
            }
            Floor("StairBottom", sx0, sx1, botZ, bz0, by, Pal.ConcreteFloor);
            WallZ("StairWallW", sx0 - WT / 2, z1, bz0, by - 0.2f, H + 0.2f, Pal.Concrete);
            WallZ("StairWallE", sx1 + WT / 2, z1, bz0, by - 0.2f, H + 0.2f, Pal.Concrete);
            // slanted ceiling parallel to the stairs, then flat over the bottom landing
            Vector3 c0 = new Vector3(cx, 3.3f, z1), c1 = new Vector3(cx, -1.2f, botZ);
            Vector3 cd = (c1 - c0).normalized;
            Vector3 cn = Vector3.Cross(cd, Vector3.right);
            B.Box("StairCeiling", (c0 + c1) / 2 + cn * 0.1f, new Vector3(sx1 - sx0 + 0.5f, 0.2f, (c1 - c0).magnitude + 0.2f), Pal.Concrete, bk, true, false, 0.5f, true, Quaternion.LookRotation(cd, cn));
            CeilingSlab("StairBottomCeiling", sx0 - WT, sx1 + WT, botZ, bz0 + WT, -1.2f, Pal.Concrete);
            var stairLight = B.PointLight("StairBulb", new Vector3(sx1 - 0.15f, 0.2f, 29.8f), new Color(1f, 0.75f, 0.5f), 0.8f, 4.5f, false, bk);
            stairLight.gameObject.AddComponent<FlickerLight>().ExtraChance = 0.15f;
            B.Prim(PrimitiveType.Sphere, bk, "StairBulbMesh", new Vector3(sx1 - 0.08f, 0.2f, 29.8f), Vector3.one * 0.1f, Mats.Emissive(Color.white, new Color(1f, 0.7f, 0.4f) * 2f), null, false);

            // ---------------- bunker room
            Floor("BunkerFloor", bx0 - WT, bx1 + WT, bz0, bz1, by, Pal.ConcreteFloor);
            CeilingSlab("BunkerCeiling", bx0 - WT, bx1 + WT, bz0, bz1 + WT, bc, Pal.Concrete);
            WallX("BunkerSouth", bz0 + WT / 2, bx0 - WT, bx1 + WT, by, bc, Pal.Concrete, WT, true, new Op(cx, sx1 - sx0, by, -1.3f));
            WallX("BunkerNorth", bz1 + WT / 2, bx0 - WT, bx1 + WT, by, bc, Pal.Concrete, WT, true, new Op(cx, 2.2f, by, by + 2.6f));
            WallZ("BunkerWest", bx0 - WT / 2, bz0, bz1 + WT, by, bc, Pal.Concrete, WT, true, new Op(38f, 1.2f, by, by + 2.1f));
            WallZ("BunkerEast", bx1 + WT / 2, bz0, bz1 + WT, by, bc, Pal.Concrete, WT, true);
            for (int i = 0; i < 6; i++) // concrete wall ribs
            {
                float ribZ = 35f + i * 2.2f;
                if (Mathf.Abs(ribZ - 40f) < 1.4f) continue; // keep the power panel (z 38.85..41.15) unobstructed
                B.Box("RibE", new Vector3(bx1 - 0.08f, (by + bc) / 2, ribZ), new Vector3(0.16f, bc - by, 0.3f), Pal.Concrete, bk, false, false);
            }

            // breach in the west wall (zombie spawn once the passage is open)
            Alcove("Breach", new Vector3(bx0, by, 38f), Vector3.left, 1.2f, 1.6f, 2.1f);
            var rubble = Mats.Lit(new Color(0.45f, 0.44f, 0.42f), 0.1f);
            B.Box("RubbleA", new Vector3(bx0 + 0.35f, by + 0.15f, 37.2f), new Vector3(0.5f, 0.3f, 0.4f), rubble, bk, false, false, 1f, true, Quaternion.Euler(10, 30, 5));
            B.Box("RubbleB", new Vector3(bx0 + 0.3f, by + 0.1f, 38.9f), new Vector3(0.4f, 0.2f, 0.5f), rubble, bk, false, false, 1f, true, Quaternion.Euler(-8, 60, 12));
            B.Box("CrackedEdge", new Vector3(bx0 + 0.02f, by + 2.2f, 38f), new Vector3(0.1f, 0.25f, 1.5f), rubble, bk, false, false, 1f, true, Quaternion.Euler(0, 0, 15));
            AddSpawn("A breach in the bunker wall", new Vector3(bx0 - 1.0f, by, 38f), 90f, Flag.ShelfOpened);

            var rz = new GameObject("BunkerReverb").AddComponent<AudioReverbZone>();
            rz.transform.SetParent(bk, false);
            rz.transform.position = new Vector3(16f, -2.5f, 40f);
            rz.reverbPreset = AudioReverbPreset.StoneCorridor;
            rz.minDistance = 7f;
            rz.maxDistance = 14f;

            // ---------------- lighting: red emergency now, white mains after the power puzzle
            var red = new Color(1f, 0.12f, 0.08f);
            foreach (var p in new[] { new Vector3(11.5f, bc, 36.5f), new Vector3(20.5f, bc, 36.5f), new Vector3(11.5f, bc, 43.5f), new Vector3(20.5f, bc, 43.5f) })
            {
                var l = Props.CeilingLight(p, red, 1.5f, 8f, false, bk);
                l.GetComponent<FlickerLight>().ExtraChance = 0.05f;
                refs.BunkerEmergency.Add(l);
            }
            var cold = new Color(0.85f, 0.93f, 1f);
            foreach (var p in new[] { new Vector3(12.5f, bc, 40f), new Vector3(19.5f, bc, 40f), new Vector3(16f, bc, 36f), new Vector3(16f, bc, 44.2f) })
            {
                var l = Props.CeilingLight(p, cold, 2.0f, 9f, p.z == 40f && p.x < 15f, bk, true);
                refs.BunkerMain.Add(l.GetComponent<FlickerLight>());
            }
            // pipes along the ceiling
            B.Prim(PrimitiveType.Cylinder, bk, "PipeA", new Vector3(16f, bc - 0.25f, bz0 + 0.5f), new Vector3(0.14f, 7f, 0.14f), Pal.Metal, Quaternion.Euler(0, 0, 90));
            B.Prim(PrimitiveType.Cylinder, bk, "PipeB", new Vector3(16f, bc - 0.35f, bz1 - 0.4f), new Vector3(0.1f, 7f, 0.1f), Pal.DarkMetal, Quaternion.Euler(0, 0, 90));
            B.Prim(PrimitiveType.Cylinder, bk, "PipeC", new Vector3(bx1 - 0.3f, bc - 0.3f, 40f), new Vector3(0.1f, 6f, 0.1f), Pal.Metal, Quaternion.Euler(90, 0, 0));

            BuildPowerPanel(bk);
            BuildBunkerProps(bk);
            BuildBunkerRadio(bk);
            BuildBunkerCollectibles(bk);
            BuildExit(bk);
            BuildMemoryRoom();
            refs.SecondCoatPos = new Vector3(11.8f, by + 0.6f, 44.35f);
        }

        void BuildPowerPanel(Transform bk)
        {
            float wallX = LevelLayout.BunkerX1 - 0.02f;
            var g = B.Group("PowerPanel", bk, new Vector3(wallX, -2.6f, 40f));
            g.rotation = Quaternion.LookRotation(Vector3.right); // local -Z faces into the room; local +X = world -Z
            B.LBox(g, "Backplate", new Vector3(0, 0, -0.04f), new Vector3(2.3f, 1.5f, 0.08f), Pal.DarkMetal, true);
            B.LBox(g, "StripeTop", new Vector3(0, 0.79f, -0.045f), new Vector3(2.3f, 0.08f, 0.09f), Pal.Hazard, false, null, 4f);
            B.LBox(g, "StripeBottom", new Vector3(0, -0.79f, -0.045f), new Vector3(2.3f, 0.08f, 0.09f), Pal.Hazard, false, null, 4f);
            B.LBox(g, "Conduit", new Vector3(0, 1.2f, -0.03f), new Vector3(0.08f, 0.9f, 0.06f), Pal.Metal);
            var mainLamp = B.Prim(PrimitiveType.Sphere, g, "MainLamp", new Vector3(0, 0.6f, -0.1f), Vector3.one * 0.11f,
                Mats.Emissive(new Color(0.2f, 0.05f, 0.05f), new Color(1f, 0.05f, 0.02f) * 2f), null, false);
            // amber LOCKOUT lamp: the panel ignores its switches until the radio signal releases it
            var lockLamp = B.Prim(PrimitiveType.Sphere, g, "LockoutLamp", new Vector3(0.45f, 0.6f, -0.1f), Vector3.one * 0.08f,
                Mats.Emissive(new Color(0.3f, 0.2f, 0.05f), new Color(1f, 0.55f, 0.1f) * 2.2f), null, false);
            B.Quad(g, "LockoutLabel", new Vector3(0.45f, 0.48f, -0.081f), 0.3f, 0.06f,
                Mats.Emissive(Color.white, Color.white * 0.3f, Tex.SevenSeg("L0C-0UT", new Color(1f, 0.6f, 0.15f), new Color(0.08f, 0.06f, 0.04f), 32, 56)));

            var panel = g.gameObject.AddComponent<PowerPanel>();
            panel.MainLamp = mainLamp.GetComponent<Renderer>();
            panel.LockoutLamp = lockLamp.GetComponent<Renderer>();
            panel.SparkPoint = g;

            // physical left-to-right order (from the player's view): key, cup, crescent - NOT the solution order
            var layout = new[] { (Symbol.Key, -0.62f), (Symbol.Cup, 0f), (Symbol.Crescent, 0.62f) };
            foreach (var (sym, lx) in layout)
            {
                var s = B.Group("Switch_" + sym, g, Vector3.zero);
                s.localPosition = new Vector3(lx, -0.15f, -0.08f);
                s.localRotation = Quaternion.identity;
                B.LBox(s, "Base", Vector3.zero, new Vector3(0.22f, 0.32f, 0.04f), Pal.Metal);
                var pivot = new GameObject("HandlePivot").transform;
                pivot.SetParent(s, false);
                pivot.localPosition = new Vector3(0, 0, -0.03f);
                B.LBox(pivot, "Handle", new Vector3(0, 0, -0.12f), new Vector3(0.045f, 0.045f, 0.24f), Pal.DarkMetal);
                B.Prim(PrimitiveType.Sphere, pivot, "Knob", new Vector3(0, 0, -0.25f), Vector3.one * 0.07f, Pal.Rubber);
                var plateTex = Tex.SymbolTex(sym, new Color(0.95f, 0.95f, 0.9f), new Color(0.1f, 0.1f, 0.11f), 128);
                B.Quad(s, "SymbolPlate", new Vector3(0, 0.36f, -0.03f), 0.26f, 0.26f, Mats.Emissive(Color.white, Color.white * 0.35f, plateTex));
                var lamp = B.Prim(PrimitiveType.Sphere, s, "Lamp", new Vector3(0, 0.56f, -0.04f), Vector3.one * 0.07f,
                    Mats.Emissive(new Color(0.15f, 0.15f, 0.15f), Color.black), null, false);
                var col = s.gameObject.AddComponent<BoxCollider>();
                col.center = new Vector3(0, 0.12f, -0.08f);
                col.size = new Vector3(0.42f, 0.75f, 0.2f);
                var ps = s.gameObject.AddComponent<PanelSwitch>();
                ps.Mark = sym;
                ps.Panel = panel;
                ps.Handle = pivot;
                ps.Lamp = lamp.GetComponent<Renderer>();
                panel.Switches.Add(ps);
            }
            refs.Panel = panel;
            B.PointLight("PanelLight", new Vector3(21.6f, -1.3f, 40f), new Color(1f, 0.92f, 0.75f), 1.1f, 4.5f, false, bk);

            var notice = B.Box("PowerNotice", new Vector3(wallX - 0.01f, -2.4f, 41.6f), new Vector3(0.01f, 0.32f, 0.24f), Pal.Paper, bk, true, false);
            refs.PowerNotice = Readable.Attach(notice, "Notice: Auxiliary Power", "the notice",
                "EXIT DOOR - AUXILIARY POWER\n\nThree breakers. Throw them in the correct order or the panel resets itself.\n\n" +
                "The order is the order it was served.\n(Keep your receipt.)\n\n" +
                "Someone has added, in shaky handwriting:\n\"cup first. it always starts with the cup.\"");
        }

        void BuildBunkerProps(Transform bk)
        {
            float by = LevelLayout.BunkerY;
            // desk with monitors showing the café
            var desk = Props.RectTable(new Vector3(11.8f, by, 45.3f), new Vector3(2.4f, 0.78f, 0.8f), Pal.Metal, bk);
            Props.Chair(new Vector3(11.8f, by, 44.5f), 10f, bk, Pal.DarkMetal);
            var feed = refs.SecurityCam != null ? refs.SecurityCam.targetTexture : null;
            var feedMat = Mats.Emissive(Color.white, Color.white * 0.9f, feed);
            var staticMat = Mats.Emissive(Color.black, new Color(0.1f, 0.45f, 0.2f));
            float top = by + 0.78f;
            for (int i = 0; i < 2; i++)
            {
                var crt = B.Group("CRT", bk, new Vector3(11.2f + i * 1.1f, top, 45.45f), i == 0 ? 10f : -10f);
                B.LBox(crt, "Body", new Vector3(0, 0.22f, 0.02f), new Vector3(0.5f, 0.42f, 0.45f), Mats.Lit(new Color(0.55f, 0.52f, 0.45f), 0.3f));
                B.Quad(crt, "Screen", new Vector3(0, 0.23f, -0.205f), 0.4f, 0.3f, i == 0 ? feedMat : staticMat);
            }
            var mon = B.Group("WallMonitor", bk, new Vector3(13.8f, by + 1.9f, LevelLayout.BunkerZ1 - 0.05f));
            B.LBox(mon, "Frame", new Vector3(0, 0, 0.02f), new Vector3(1.3f, 0.85f, 0.08f), Pal.DarkMetal);
            B.Quad(mon, "Screen", new Vector3(0, 0, -0.025f), 1.2f, 0.75f, feedMat);
            B.PointLight("MonitorGlow", new Vector3(12.5f, by + 1.6f, 44.6f), new Color(0.6f, 0.8f, 1f), 0.5f, 3f, false, bk);

            var log = B.Group("MaintenanceLog", bk, new Vector3(10.95f, top + 0.005f, 45.1f), -12f);
            B.LBox(log, "Paper", Vector3.zero, new Vector3(0.22f, 0.01f, 0.3f), Pal.Paper);
            B.Collider(log, Vector3.zero, new Vector3(0.3f, 0.08f, 0.36f), false);
            Readable.Attach(log.gameObject, "Maintenance Log", "the maintenance log",
                "MAINTENANCE LOG - LOWER LEVEL\n\nDAY 1 - Power down here is unstable. Café upstairs still serving.\n" +
                "DAY 4 - Same customers every morning. Same seats. Same orders.\n" +
                "DAY 9 - They don't leave at closing. They don't sit down, either.\n" +
                "DAY 11 - I've stopped going up. The exit door runs on auxiliary power. If the breakers go in wrong, the panel resets.\n" +
                "DAY ?? - I keep finding my own handwriting on pages I don't remember writing.");

            var tape = B.Group("TapeRecorder", bk, new Vector3(12.9f, top + 0.04f, 45.15f), 8f);
            B.LBox(tape, "Body", Vector3.zero, new Vector3(0.3f, 0.08f, 0.2f), Pal.Black, true);
            B.LBox(tape, "Reel", new Vector3(0, 0.041f, 0), new Vector3(0.16f, 0.005f, 0.09f), Pal.DarkMetal);
            log.GetComponent<Readable>().Collectible = true;
            var tr = Readable.Attach(tape.gameObject, "Tape 7 (transcript)", "tape 7",
                "[static]\n\n\"...if you're hearing this, you've been here before. You don't remember. None of us do.\"\n\n" +
                "\"The people upstairs aren't people. They were, once. They kept coming back until there was nothing left in them that wanted to leave.\"\n\n" +
                "\"The building changes when you're not looking. Don't trust it. Trust what you wrote down.\"\n\n[static]",
                null, null, null, "play");
            tr.Sound = Sfx.Static;
            tr.Collectible = true;

            // shelves, crates, generator, cot
            Props.MetalShelf(new Vector3(9.5f, by, 41.5f), 90f, 2.0f, bk, 1);
            Props.MetalShelf(new Vector3(9.5f, by, 43.7f), 90f, 2.0f, bk, 2);
            Props.Crate(new Vector3(12.2f, by, 35.0f), 0.8f, 10f, bk);
            Props.Crate(new Vector3(13.1f, by, 35.1f), 0.6f, -15f, bk);
            Props.Crate(new Vector3(21.8f, by, 45.0f), 0.8f, 5f, bk);
            Props.Crate(new Vector3(20.85f, by, 45.3f), 0.55f, 30f, bk);
            var ledger = B.Group("Ledger", bk, new Vector3(12.2f, by + 0.83f, 35.0f), 25f);
            B.LBox(ledger, "Book", Vector3.zero, new Vector3(0.25f, 0.05f, 0.32f), Mats.Lit(new Color(0.3f, 0.1f, 0.08f), 0.3f));
            B.Collider(ledger, Vector3.zero, new Vector3(0.32f, 0.1f, 0.4f), false);
            Readable.Attach(ledger.gameObject, "Customer Ledger", "the ledger",
                "CUSTOMER LEDGER\n\nTable 1 - returned (x31)\nTable 2 - returned (x31)\nTable 3 - returned (x30)\nTable 4 - returned (x31)\n" +
                "Counter - staff (do not serve)\n\nTable: YOU - returned (x   )\n\nThe last number has been scratched out so many times the paper has torn through.");

            var gen = B.Group("Generator", bk, new Vector3(21.3f, by, 36.0f), 90f);
            B.LBox(gen, "Body", new Vector3(0, 0.5f, 0), new Vector3(1.3f, 1.0f, 0.8f), Pal.DarkMetal);
            B.LBox(gen, "Stripe", new Vector3(0, 0.85f, -0.41f), new Vector3(1.3f, 0.12f, 0.02f), Pal.Hazard, false, null, 4f);
            B.Prim(PrimitiveType.Cylinder, gen, "Exhaust", new Vector3(0.4f, 1.3f, 0.1f), new Vector3(0.1f, 0.3f, 0.1f), Pal.Metal);
            B.Collider(gen, new Vector3(0, 0.5f, 0), new Vector3(1.3f, 1.0f, 0.8f));
            refs.BunkerHum = AudioManager.MakeLoop(gen, Sfx.Hum, 0.15f, 14f);

            var cot = B.Group("Cot", bk, new Vector3(10.5f, by, 35.3f));
            B.LBox(cot, "Frame", new Vector3(0, 0.22f, 0), new Vector3(1.9f, 0.08f, 0.75f), Pal.Metal);
            B.LBox(cot, "Mattress", new Vector3(0, 0.3f, 0), new Vector3(1.8f, 0.1f, 0.7f), Mats.Lit(new Color(0.45f, 0.45f, 0.35f), 0.05f));
            B.Collider(cot, new Vector3(0, 0.2f, 0), new Vector3(1.9f, 0.4f, 0.75f));

            var cab = B.Group("FilingCabinets", bk, new Vector3(22.55f, by, 43.6f), -90f);
            for (int i = 0; i < 2; i++)
            {
                B.LBox(cab, "Cabinet", new Vector3(-0.25f + i * 0.5f, 0.65f, 0), new Vector3(0.48f, 1.3f, 0.6f), Mats.Lit(new Color(0.35f, 0.4f, 0.35f), 0.4f, 0.5f));
                for (int d = 0; d < 3; d++) B.LBox(cab, "Handle", new Vector3(-0.25f + i * 0.5f, 0.3f + d * 0.4f, -0.31f), new Vector3(0.15f, 0.03f, 0.02f), Pal.Metal);
            }
            B.Collider(cab, new Vector3(0, 0.65f, 0), new Vector3(1.0f, 1.3f, 0.6f));

            // markings on the walls: eyes, tallies
            var paint = new Color(0.55f, 0.05f, 0.04f);
            var wallC = new Color(0.4f, 0.4f, 0.39f);
            var eyeMat = Mats.Lit(Color.white, 0.1f, 0, Tex.SymbolTex(Symbol.Eye, paint, wallC, 128));
            var spiralMat = Mats.Lit(Color.white, 0.1f, 0, Tex.SymbolTex(Symbol.Spiral, paint, wallC, 128));
            var wallN = B.Group("Markings", bk, new Vector3(0, 0, LevelLayout.BunkerZ1 - 0.01f));
            B.Quad(wallN, "Eye1", new Vector3(18.6f, by + 2.4f, 0), 0.6f, 0.6f, eyeMat);
            B.Quad(wallN, "Eye2", new Vector3(19.4f, by + 2.1f, 0), 0.45f, 0.45f, eyeMat);
            B.Quad(wallN, "Eye3", new Vector3(20.2f, by + 2.5f, 0), 0.55f, 0.55f, eyeMat);
            var wallW = B.Group("MarkingsW", bk, new Vector3(LevelLayout.BunkerX0 + 0.01f, 0, 0));
            wallW.rotation = Quaternion.LookRotation(Vector3.left);
            B.Quad(wallW, "Spiral", wallW.InverseTransformPoint(new Vector3(9.01f, by + 1.7f, 35.8f)), 0.9f, 0.9f, spiralMat);
            var tallyMat = Mats.Lit(paint, 0.1f);
            for (int i = 0; i < 23; i++)
            {
                float tz = 43.9f - (i % 12) * 0.08f - (i / 12) * 1.1f;
                float ty = by + 1.6f - (i / 12) * 0.4f;
                bool cross = i % 5 == 4;
                B.Box("Tally", new Vector3(LevelLayout.BunkerX1 - 0.01f, ty, tz + (cross ? 0.16f : 0f)), new Vector3(0.005f, cross ? 0.04f : 0.3f, cross ? 0.4f : 0.025f),
                    tallyMat, bk, false, false, 1f, false, cross ? Quaternion.Euler(30, 0, 0) : (Quaternion?)null);
            }
        }

        void BuildExit(Transform bk)
        {
            float by = LevelLayout.BunkerY, bz1 = LevelLayout.BunkerZ1, ez = LevelLayout.ExitZ1;
            float cx = LevelLayout.StairCenterX;
            float ex0 = cx - 1.1f, ex1 = cx + 1.1f, eTop = by + 2.6f;
            Floor("ExitFloor", ex0 - WT, ex1 + WT, bz1, ez + 0.2f, by, Pal.ConcreteFloor);
            CeilingSlab("ExitCeiling", ex0 - WT, ex1 + WT, bz1, ez + 0.2f, eTop, Pal.Concrete);
            WallZ("ExitWallW", ex0 - WT / 2, bz1 + WT, ez, by, eTop, Pal.Concrete);
            WallZ("ExitWallE", ex1 + WT / 2, bz1 + WT, ez, by, eTop, Pal.Concrete);
            var exitLights = new[]
            {
                B.PointLight("ExitLightA", new Vector3(cx, by + 2.1f, 49f), new Color(0.95f, 0.97f, 1f), 2.5f, 6f, false, bk),
                B.PointLight("ExitLightB", new Vector3(cx, by + 2.1f, 51.6f), new Color(1f, 0.9f, 0.75f), 1.4f, 5f, false, bk),
            };

            // blast door (sinks into the floor)
            var door = B.Box("BlastDoor", new Vector3(cx, by + 1.375f, bz1 + WT / 2), new Vector3(2.3f, 2.75f, 0.3f), Pal.DarkMetal, bk, true, false);
            B.LBox(door.transform, "Stripes", new Vector3(0, -0.9f, -0.16f), new Vector3(2.2f, 0.5f, 0.02f), Pal.Hazard, false, null, 4f);
            B.LBox(door.transform, "Wheel", new Vector3(0, 0.3f, -0.17f), new Vector3(0.5f, 0.5f, 0.04f), Pal.Metal, false, Quaternion.Euler(0, 0, 45));
            refs.BlastDoor = door.AddComponent<BlastDoor>();

            // exit console with lever
            var con = B.Group("ExitConsole", bk, new Vector3(cx + 2.4f, by, bz1 - 0.6f), 0);
            B.LBox(con, "Pedestal", new Vector3(0, 0.5f, 0), new Vector3(0.5f, 1.0f, 0.4f), Pal.DarkMetal, true);
            B.LBox(con, "Top", new Vector3(0, 1.0f, -0.02f), new Vector3(0.52f, 0.04f, 0.42f), Pal.Hazard, true, null, 4f);
            var pivot = new GameObject("LeverPivot").transform;
            pivot.SetParent(con, false);
            pivot.localPosition = new Vector3(-0.08f, 1.02f, -0.05f);
            pivot.localRotation = Quaternion.Euler(40, 0, 0);
            B.LBox(pivot, "Handle", new Vector3(0, 0.17f, 0), new Vector3(0.05f, 0.34f, 0.05f), Pal.Metal);
            B.Prim(PrimitiveType.Sphere, pivot, "Knob", new Vector3(0, 0.35f, 0), Vector3.one * 0.09f, Mats.Lit(new Color(0.7f, 0.05f, 0.05f), 0.5f));
            var lamp = B.Prim(PrimitiveType.Sphere, con, "Lamp", new Vector3(0.15f, 1.07f, -0.1f), Vector3.one * 0.07f,
                Mats.Emissive(new Color(0.2f, 0.05f, 0.05f), Color.red * 2.5f), null, false);
            var ec = con.gameObject.AddComponent<ExitConsole>();
            ec.Door = refs.BlastDoor;
            ec.Lamp = lamp.GetComponent<Renderer>();
            ec.Handle = pivot;
            refs.ExitConsole = ec;
            NavBaker.AddBox(con.TransformPoint(new Vector3(0, 0.5f, 0)), con.rotation, new Vector3(0.5f, 1.0f, 0.4f));

        }
    }
}
