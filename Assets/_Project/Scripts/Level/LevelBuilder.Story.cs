using System.Collections.Generic;
using UnityEngine;

namespace ZombieEscape
{
    /// <summary>
    /// The expansion's puzzles, clues, collectibles and rooms: café register and staff cupboard, the
    /// long-case clock, the hallway fuse box, the wooden casement window, bookstore clues, the bunker radio,
    /// the memory room and the white corridor.
    /// </summary>
    public partial class LevelBuilder
    {
        static readonly Color PaperC = new Color(0.93f, 0.91f, 0.84f);
        static readonly Color InkC = new Color(0.1f, 0.1f, 0.12f);

        /// <summary>Symbols printed side by side on paper (receipts, notes).</summary>
        public static Texture2D SymbolStrip(Symbol[] syms, Color ink)
        {
            const int S = 64;
            var tex = new Texture2D(S * syms.Length, S, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp };
            for (int i = 0; i < syms.Length; i++)
            {
                var st = Tex.SymbolTex(syms[i], ink, PaperC, S);
                tex.SetPixels(i * S, 0, S, S, st.GetPixels(0));
            }
            tex.Apply(true);
            return tex;
        }

        /// <summary>A sheet of paper lying flat (or pinned) with a collider, optionally showing a symbol.</summary>
        GameObject Paper(Transform parent, string name, Vector3 pos, float yaw, Vector2 size, Symbol mark = Symbol.None, bool flat = true, Color? tint = null)
        {
            var g = B.Group(name, parent, pos, yaw);
            g.position = pos;
            if (!flat) g.rotation = Quaternion.Euler(0, yaw, 0);
            var m = tint.HasValue ? Mats.Lit(tint.Value, 0.1f) : Pal.Paper;
            if (flat)
            {
                B.LBox(g, "Sheet", Vector3.zero, new Vector3(size.x, 0.003f, size.y), m);
                B.Collider(g, Vector3.zero, new Vector3(size.x + 0.08f, 0.06f, size.y + 0.08f), false);
                if (mark != Symbol.None)
                    B.Quad(g, "Mark", new Vector3(0, 0.0025f, -size.y * 0.25f), size.x * 0.4f, size.x * 0.4f,
                        Mats.Lit(Color.white, 0.1f, 0, Tex.SymbolTex(mark, InkC, PaperC, 64)), Quaternion.Euler(90, 0, 0));
                for (int i = 0; i < 4; i++)
                    B.LBox(g, "Line", new Vector3(0, 0.002f, size.y * 0.3f - i * size.y * 0.1f), new Vector3(size.x * 0.7f, 0.001f, 0.004f), Pal.Black, false, null, 1f, false);
            }
            else
            {
                // pinned to a wall: front faces local -Z
                B.LBox(g, "Sheet", Vector3.zero, new Vector3(size.x, size.y, 0.004f), m);
                B.Collider(g, Vector3.zero, new Vector3(size.x + 0.06f, size.y + 0.06f, 0.06f), false);
                if (mark != Symbol.None)
                    B.Quad(g, "Mark", new Vector3(0, -size.y * 0.22f, -0.003f), size.x * 0.4f, size.x * 0.4f,
                        Mats.Lit(Color.white, 0.1f, 0, Tex.SymbolTex(mark, InkC, PaperC, 64)));
                for (int i = 0; i < 4; i++)
                    B.LBox(g, "Line", new Vector3(0, size.y * 0.32f - i * size.y * 0.09f, -0.003f), new Vector3(size.x * 0.7f, 0.004f, 0.001f), Pal.Black, false, null, 1f, false);
                B.Prim(PrimitiveType.Sphere, g, "Pin", new Vector3(0, size.y * 0.44f, -0.006f), Vector3.one * 0.014f, Mats.Lit(new Color(0.75f, 0.1f, 0.1f), 0.6f));
            }
            return g.gameObject;
        }

        /// <summary>A wall-facing rotation whose front (local -Z) points along 'facing'.</summary>
        static Quaternion Facing(Vector3 facing) => Quaternion.LookRotation(-facing);

        // ====================================================================== café: register

        void BuildRegister(Transform counter)
        {
            var reg = B.Group("Register", counter, new Vector3(7.3f, 1.06f, 9.62f));
            var body = Mats.Lit(new Color(0.62f, 0.55f, 0.45f), 0.45f, 0.3f);
            B.LBox(reg, "Base", new Vector3(0, 0.05f, 0.02f), new Vector3(0.46f, 0.1f, 0.38f), body, true);
            B.LBox(reg, "Upper", new Vector3(0, 0.15f, 0.08f), new Vector3(0.46f, 0.1f, 0.26f), body, true);
            B.LBox(reg, "KeyBed", new Vector3(0, 0.125f, -0.08f), new Vector3(0.44f, 0.05f, 0.16f), Mats.Lit(new Color(0.2f, 0.19f, 0.18f), 0.4f), true, Quaternion.Euler(-12, 0, 0));
            B.LBox(reg, "Trim", new Vector3(0, 0.205f, 0.08f), new Vector3(0.48f, 0.012f, 0.28f), Pal.Brass);
            // display housing, tilted toward the customer
            var disp = B.Group("Display", reg, new Vector3(0, 0.28f, 0.13f));
            disp.localRotation = Quaternion.Euler(-14, 0, 0);
            B.LBox(disp, "Housing", new Vector3(0, 0, 0.02f), new Vector3(0.38f, 0.13f, 0.06f), body, true);
            B.LBox(disp, "Bezel", new Vector3(0, 0, -0.012f), new Vector3(0.33f, 0.1f, 0.004f), Pal.Black);
            var colon = B.Quad(disp, "Colon", new Vector3(0, 0.005f, -0.015f), 0.018f, 0.075f,
                Mats.Emissive(Color.white, Color.white * 0.9f, Tex.SevenSeg(":", new Color(0.35f, 1f, 0.55f), new Color(0.02f, 0.04f, 0.03f), 32, 56)));
            _ = colon;
            var status = B.Quad(disp, "Status", new Vector3(0, -0.04f, -0.0145f), 0.11f, 0.018f,
                Mats.Emissive(Color.white, Color.white * 0.8f, Tex.SevenSeg("    ", new Color(0.35f, 1f, 0.55f), new Color(0.02f, 0.04f, 0.03f), 32, 56)));

            var lockC = reg.gameObject.AddComponent<RegisterLock>();
            lockC.Display = status.GetComponent<Renderer>();
            float[] dx = { -0.115f, -0.055f, 0.055f, 0.115f };
            for (int i = 0; i < 4; i++)
            {
                var dial = B.Group("Dial" + i, reg, Vector3.zero);
                var digit = B.Quad(disp, "Digit" + i, new Vector3(dx[i], 0.005f, -0.015f), 0.046f, 0.075f,
                    Mats.Emissive(Color.white, Color.white * 0.9f, Tex.SevenSeg("0", new Color(0.35f, 1f, 0.55f), new Color(0.02f, 0.04f, 0.03f), 32, 56)));
                // the digit window is clickable too (its collider belongs to the dial)
                var dcol = new GameObject("DigitHit");
                dcol.transform.SetParent(dial, false);
                dcol.transform.SetPositionAndRotation(digit.transform.position, digit.transform.rotation);
                dcol.AddComponent<BoxCollider>().size = new Vector3(0.055f, 0.09f, 0.03f);
                var cap = B.LBox(dial, "KeyCap", new Vector3(dx[i], 0.16f, -0.09f), new Vector3(0.045f, 0.022f, 0.045f), Pal.Paper, true, Quaternion.Euler(-12, 0, 0));
                B.LBox(cap.transform, "Arrow", new Vector3(0, 0.012f, 0), new Vector3(0.012f, 0.002f, 0.025f), Pal.Black);
                var d = dial.gameObject.AddComponent<RegisterDial>();
                d.Lock = lockC;
                d.Digit = digit.GetComponent<Renderer>();
                d.KeyCap = cap.transform;
                lockC.Dials.Add(d);
            }
            // TOTAL: a big, lit red key with a brass collar, so it reads as "the button" next to the digit keys
            var total = B.Group("TotalKey", reg, Vector3.zero);
            B.LBox(total, "Collar", new Vector3(0.19f, 0.152f, -0.1f), new Vector3(0.082f, 0.014f, 0.072f), Pal.Brass, false, Quaternion.Euler(-12, 0, 0));
            var tcap = B.LBox(total, "Cap", new Vector3(0.19f, 0.168f, -0.1f), new Vector3(0.068f, 0.03f, 0.06f),
                Mats.Emissive(new Color(0.75f, 0.12f, 0.08f), new Color(1f, 0.22f, 0.1f) * 0.9f), true, Quaternion.Euler(-12, 0, 0));
            var te = total.gameObject.AddComponent<RegisterEnter>();
            te.Lock = lockC;
            te.KeyCap = tcap.transform;
            var lbl = B.LBox(total, "Label", new Vector3(0.19f, 0.185f, -0.1f), new Vector3(0.044f, 0.002f, 0.012f), Pal.Paper, false, Quaternion.Euler(-12, 0, 0));
            _ = lbl;
            var thit = new GameObject("TotalHit");
            thit.transform.SetParent(total, false);
            thit.transform.localPosition = new Vector3(0.19f, 0.17f, -0.1f);
            thit.transform.localRotation = Quaternion.Euler(-12, 0, 0);
            thit.AddComponent<BoxCollider>().size = new Vector3(0.09f, 0.06f, 0.08f);

            // the cash drawer: slides out toward the customer when the right time is entered
            var slide = B.Group("CashDrawer", reg, new Vector3(0, 0.045f, 0.02f));
            B.LBox(slide, "Front", new Vector3(0, 0, -0.19f), new Vector3(0.42f, 0.075f, 0.012f), body, true);
            B.LBox(slide, "Pull", new Vector3(0, 0, -0.2f), new Vector3(0.1f, 0.015f, 0.012f), Pal.Brass);
            B.LBox(slide, "Tray", new Vector3(0, -0.032f, -0.02f), new Vector3(0.4f, 0.008f, 0.34f), Pal.ShelfWood);
            for (int i = 0; i < 3; i++) B.LBox(slide, "Divider", new Vector3(-0.1f + i * 0.1f, -0.015f, 0.05f), new Vector3(0.006f, 0.03f, 0.18f), Pal.ShelfWood);
            lockC.DrawerSlide = slide;
            lockC.DrawerOpenOffset = new Vector3(0, 0, -0.27f);

            var key = B.Group("SmallKey", slide, new Vector3(-0.1f, -0.02f, -0.1f), 35f);
            B.Prim(PrimitiveType.Cylinder, key, "Bow", new Vector3(-0.03f, 0, 0), new Vector3(0.03f, 0.003f, 0.03f), Pal.Handle);
            B.LBox(key, "Shank", new Vector3(0.01f, 0, 0), new Vector3(0.05f, 0.004f, 0.007f), Pal.Handle);
            B.LBox(key, "Bit", new Vector3(0.03f, 0, 0.006f), new Vector3(0.008f, 0.004f, 0.012f), Pal.Handle);
            B.Collider(key, Vector3.zero, new Vector3(0.12f, 0.06f, 0.08f), false);
            var kp = key.gameObject.AddComponent<KeyItemPickup>();
            kp.Item = KeyItem.SmallKey;
            kp.Message = "A small brass key. Too small for a door. \"STAFF\" is stamped on the bow.";
            lockC.KeyInside = kp;

            var scrap = B.Group("TornPaper", slide, new Vector3(0.09f, -0.025f, -0.08f), -12f);
            B.LBox(scrap, "Paper", Vector3.zero, new Vector3(0.1f, 0.003f, 0.08f), Pal.Paper);
            B.LBox(scrap, "Ink", new Vector3(0, 0.002f, 0.01f), new Vector3(0.07f, 0.001f, 0.004f), Mats.Lit(new Color(0.12f, 0.14f, 0.3f)));
            B.Collider(scrap, Vector3.zero, new Vector3(0.13f, 0.06f, 0.11f), false);
            var tr = Readable.Attach(scrap.gameObject, "Torn Paper", "the torn paper",
                "Torn from the corner of a notebook page. Your handwriting, hurried:\n\n" +
                "\"...came in and put my keys down first, like always. Ordered. Sat down with the coffee. " +
                "Opened the notebook to write it all down before I forget again. Then\"\n\nThe rest is torn away.",
                Flag.TornPageRead);
            lockC.PaperInside = tr;

            // the old register's note
            var sticker = B.Group("RegisterSticker", reg, new Vector3(0.0f, 0.08f, -0.172f));
            B.LBox(sticker, "Tape", Vector3.zero, new Vector3(0.16f, 0.05f, 0.003f), Mats.Lit(new Color(0.95f, 0.92f, 0.7f), 0.2f));
            Inspectable.Attach(reg.gameObject, "the register",
                "An old register. A strip of tape on the front: \"DRAWER - key in the time of the last receipt (HH:MM), then TOTAL.\"");
            NavBaker.AddBox(reg.TransformPoint(new Vector3(0, 0.1f, 0)), reg.rotation, new Vector3(0.5f, 0.2f, 0.4f));
        }

        // ====================================================================== café: staff cupboard

        void BuildStorageCupboard(Transform cafe)
        {
            // a small wooden cabinet fixed to the east end of the counter; front faces +X (local +Z)
            var g = B.Group("StaffCupboard", cafe, new Vector3(14.5f, 0, 10.9f), 90f);
            var wood = Pal.Counter;
            float w = 0.62f, d = 0.34f, y0 = 0.08f, y1 = 0.82f;
            B.LBox(g, "Back", new Vector3(0, (y0 + y1) / 2, 0.015f), new Vector3(w, y1 - y0, 0.03f), wood, true);
            B.LBox(g, "SideL", new Vector3(-w / 2 + 0.015f, (y0 + y1) / 2, d / 2), new Vector3(0.03f, y1 - y0, d), wood, true);
            B.LBox(g, "SideR", new Vector3(w / 2 - 0.015f, (y0 + y1) / 2, d / 2), new Vector3(0.03f, y1 - y0, d), wood, true);
            B.LBox(g, "Top", new Vector3(0, y1 - 0.015f, d / 2), new Vector3(w + 0.03f, 0.03f, d + 0.02f), Pal.CounterTop, true);
            B.LBox(g, "Bottom", new Vector3(0, y0 + 0.015f, d / 2), new Vector3(w, 0.03f, d), wood, true);
            B.LBox(g, "Plinth", new Vector3(0, y0 / 2, d / 2 - 0.02f), new Vector3(w, y0, d - 0.04f), Pal.Black);
            B.LBox(g, "Shelf", new Vector3(0, 0.45f, d / 2), new Vector3(w - 0.06f, 0.02f, d - 0.02f), Pal.ShelfWood, true);
            var nav = new GameObject("NavFootprint");
            nav.transform.SetParent(g, false);
            nav.transform.localPosition = new Vector3(0, 0.45f, d / 2);
            NavBaker.AddBox(nav.transform, new Vector3(w, 0.9f, d));

            var pivot = B.Group("DoorPivot", g, new Vector3(-w / 2, (y0 + y1) / 2, d + 0.012f));
            var door = B.LBox(pivot, "Door", new Vector3(w / 2, 0, 0), new Vector3(w, y1 - y0 - 0.01f, 0.022f), Pal.DoorWood, true);
            B.LBox(door.transform, "PanelInset", new Vector3(0, 0, 0.012f), new Vector3(w * 0.78f, (y1 - y0) * 0.7f, 0.006f), Pal.DoorPanel);
            B.LBox(door.transform, "Escutcheon", new Vector3(w * 0.38f, 0.02f, 0.016f), new Vector3(0.028f, 0.06f, 0.004f), Pal.Handle);
            B.LBox(door.transform, "Keyhole", new Vector3(w * 0.38f, 0.015f, 0.019f), new Vector3(0.006f, 0.018f, 0.002f), Pal.Black);
            B.LBox(door.transform, "Knob", new Vector3(w * 0.38f, -0.06f, 0.025f), new Vector3(0.025f, 0.025f, 0.02f), Pal.Handle);
            B.LBox(door.transform, "Plate", new Vector3(0, 0.25f, 0.015f), new Vector3(0.14f, 0.035f, 0.004f), Pal.Brass);
            foreach (float hy in new[] { -0.25f, 0.25f })
                B.LBox(pivot, "Hinge", new Vector3(0.01f, hy, 0.005f), new Vector3(0.02f, 0.06f, 0.02f), Pal.Hinge);

            var cup = g.gameObject.AddComponent<StorageCupboard>();
            cup.DoorPivot = pivot;
            cup.OpenYaw = -105f;

            // contents: the hallway door key (lower) and the spare fuse (shelf)
            var hk = B.Group("HallKey", g, new Vector3(-0.08f, y0 + 0.04f, d / 2 + 0.02f), 20f);
            B.Prim(PrimitiveType.Cylinder, hk, "Ring", new Vector3(-0.06f, 0, 0), new Vector3(0.05f, 0.004f, 0.05f), Pal.Metal);
            B.LBox(hk, "Bow", new Vector3(-0.02f, 0, 0), new Vector3(0.04f, 0.006f, 0.03f), Pal.Handle);
            B.LBox(hk, "Shank", new Vector3(0.04f, 0, 0), new Vector3(0.09f, 0.008f, 0.01f), Pal.Handle);
            B.LBox(hk, "Bit", new Vector3(0.075f, 0, 0.012f), new Vector3(0.014f, 0.008f, 0.024f), Pal.Handle);
            B.LBox(hk, "Tag", new Vector3(-0.09f, 0, 0.02f), new Vector3(0.04f, 0.003f, 0.025f), Mats.Lit(new Color(0.75f, 0.2f, 0.15f), 0.2f));
            B.Collider(hk, Vector3.zero, new Vector3(0.22f, 0.08f, 0.12f), false);
            var hkp = hk.gameObject.AddComponent<KeyItemPickup>();
            hkp.Item = KeyItem.HallKey;
            hkp.SetsFlag = Flag.HallKeyTaken;
            hkp.Message = "A heavy door key. The paper tag says HALL.";
            cup.Contents.Add(hkp);

            var fuse = B.Group("Fuse", g, new Vector3(0.1f, 0.47f, d / 2 + 0.03f), 75f);
            FuseMesh(fuse);
            B.Collider(fuse, new Vector3(0, 0.02f, 0), new Vector3(0.12f, 0.08f, 0.08f), false);
            var fp = fuse.gameObject.AddComponent<KeyItemPickup>();
            fp.Item = KeyItem.Fuse;
            fp.SetsFlag = Flag.FuseTaken;
            fp.Message = "A spare glass fuse. Someone has written HALL on it in marker.";
            cup.Contents.Add(fp);
            B.LBox(g, "Rag", new Vector3(0.15f, y0 + 0.04f, d / 2), new Vector3(0.14f, 0.02f, 0.12f), Mats.Lit(new Color(0.5f, 0.45f, 0.35f), 0.05f));
        }

        static void FuseMesh(Transform t)
        {
            var glass = Mats.Glass(new Color(0.85f, 0.9f, 0.95f), 0.45f);
            B.Prim(PrimitiveType.Cylinder, t, "Glass", new Vector3(0, 0.015f, 0), new Vector3(0.022f, 0.03f, 0.022f), glass, Quaternion.Euler(0, 0, 90));
            B.Prim(PrimitiveType.Cylinder, t, "CapA", new Vector3(-0.035f, 0.015f, 0), new Vector3(0.025f, 0.008f, 0.025f), Pal.Metal, Quaternion.Euler(0, 0, 90));
            B.Prim(PrimitiveType.Cylinder, t, "CapB", new Vector3(0.035f, 0.015f, 0), new Vector3(0.025f, 0.008f, 0.025f), Pal.Metal, Quaternion.Euler(0, 0, 90));
            B.LBox(t, "Wire", new Vector3(0, 0.015f, 0), new Vector3(0.06f, 0.002f, 0.002f), Pal.Metal);
        }

        // ====================================================================== café: long-case clock

        void BuildLongcaseClock(Transform parent, Vector3 floorPos)
        {
            // local -Z faces into the room (+X world); +Z is the wall
            var t = B.Group("LongcaseClock", parent, floorPos);
            t.rotation = Quaternion.LookRotation(Vector3.left);
            var wood = Mats.Lit(new Color(0.32f, 0.17f, 0.09f), 0.55f, 0, Tex.Wood(21));
            var dark = Mats.Lit(new Color(0.18f, 0.1f, 0.06f), 0.5f, 0, Tex.Wood(22));
            float zc = -0.22f;
            B.LBox(t, "Plinth", new Vector3(0, 0.17f, zc), new Vector3(0.58f, 0.34f, 0.42f), wood, true);
            B.LBox(t, "PlinthCap", new Vector3(0, 0.35f, zc - 0.01f), new Vector3(0.6f, 0.03f, 0.44f), dark);
            // hollow trunk: back + sides (the door is the front)
            B.LBox(t, "TrunkBack", new Vector3(0, 0.88f, -0.03f), new Vector3(0.46f, 1.06f, 0.03f), wood, true);
            B.LBox(t, "TrunkL", new Vector3(-0.215f, 0.88f, zc), new Vector3(0.03f, 1.06f, 0.36f), wood, true);
            B.LBox(t, "TrunkR", new Vector3(0.215f, 0.88f, zc), new Vector3(0.03f, 1.06f, 0.36f), wood, true);
            B.LBox(t, "Hood", new Vector3(0, 1.74f, zc), new Vector3(0.58f, 0.62f, 0.42f), wood, true);
            B.LBox(t, "HoodBase", new Vector3(0, 1.42f, zc - 0.01f), new Vector3(0.6f, 0.04f, 0.44f), dark);
            B.LBox(t, "Crown", new Vector3(0, 2.08f, zc - 0.01f), new Vector3(0.64f, 0.07f, 0.46f), dark);
            B.LBox(t, "Finial", new Vector3(0, 2.16f, zc), new Vector3(0.08f, 0.1f, 0.08f), Pal.Brass);
            B.Prim(PrimitiveType.Cylinder, t, "Bezel", new Vector3(0, 1.76f, -0.432f), new Vector3(0.46f, 0.012f, 0.46f), Pal.Brass, Quaternion.Euler(90, 0, 0));
            var faceTex = Tex.ClockFaceMarked(new[] { Symbol.Eye, Symbol.Star, Symbol.Spiral }, new[] { 11, 4, 8 });
            B.Quad(t, "Face", new Vector3(0, 1.76f, -0.446f), 0.42f, 0.42f, Mats.Lit(Color.white, 0.35f, 0, faceTex));
            NavBaker.AddBox(t.TransformPoint(new Vector3(0, 1.1f, zc)), t.rotation, new Vector3(0.6f, 2.2f, 0.44f));

            Transform Hand(string name, float z, float len, float wdt, Material m, float tail)
            {
                var h = new GameObject(name).transform;
                h.SetParent(t, false);
                h.localPosition = new Vector3(0, 1.76f, z);
                B.LBox(h, "Hand", new Vector3(0, (len - tail) / 2, 0), new Vector3(wdt, len + tail, 0.004f), m, false, null, 1f, false);
                return h;
            }
            // Each hand has its own colour, and its winding key below the face is painted to match
            // (playtest: it was hard to tell which hand was where).
            var handMats = new[]
            {
                Mats.Emissive(new Color(0.85f, 0.62f, 0.22f), new Color(0.35f, 0.24f, 0.06f)),   // short: gold
                Mats.Emissive(new Color(0.12f, 0.22f, 0.55f), new Color(0.03f, 0.07f, 0.2f)),    // long: blue
                Mats.Emissive(new Color(0.75f, 0.1f, 0.07f), new Color(0.3f, 0.03f, 0.02f)),     // thin: red
            };
            var hour = Hand("HourHand", -0.452f, 0.1f, 0.026f, handMats[0], 0.02f);
            var min = Hand("MinuteHand", -0.457f, 0.165f, 0.016f, handMats[1], 0.03f);
            var sec = Hand("SecondHand", -0.462f, 0.175f, 0.007f, handMats[2], 0.05f);
            B.Prim(PrimitiveType.Cylinder, t, "Cap", new Vector3(0, 1.76f, -0.466f), new Vector3(0.025f, 0.006f, 0.025f), Pal.Brass, Quaternion.Euler(90, 0, 0));

            var clock = t.gameObject.AddComponent<WallClock>();
            clock.HourHand = hour; clock.MinuteHand = min; clock.SecondHand = sec;

            // three brass winding keys under the face, each with a tiny engraved hand beside it
            float[] kx = { -0.13f, 0f, 0.13f };
            float[] iconLen = { 0.03f, 0.05f, 0.055f }, iconW = { 0.012f, 0.008f, 0.003f };
            for (int i = 0; i < 3; i++)
            {
                var kg = B.Group("Knob" + i, t, Vector3.zero);
                kg.localPosition = new Vector3(kx[i], 1.5f, -0.44f);
                kg.localRotation = Quaternion.identity;
                var knob = new GameObject("KnobTurn").transform;
                knob.SetParent(kg, false);
                B.Prim(PrimitiveType.Cylinder, knob, "Shaft", new Vector3(0, 0, -0.015f), new Vector3(0.02f, 0.015f, 0.02f), Pal.Brass, Quaternion.Euler(90, 0, 0));
                B.LBox(knob, "Wing", new Vector3(0, 0, -0.032f), new Vector3(0.06f, 0.02f, 0.012f), handMats[i]);
                B.LBox(kg, "Icon", new Vector3(0, -0.055f, -0.002f), new Vector3(iconW[i] * 1.6f, iconLen[i], 0.003f), handMats[i]);
                var col = kg.gameObject.AddComponent<BoxCollider>();
                col.center = new Vector3(0, -0.02f, -0.02f);
                col.size = new Vector3(0.1f, 0.12f, 0.06f);
                var ck = kg.gameObject.AddComponent<ClockKnob>();
                ck.Clock = clock; ck.Hand = i; ck.Knob = knob;
            }

            // pendulum behind a glazed trunk door, and the hidden card
            var pend = new GameObject("Pendulum").transform;
            pend.SetParent(t, false);
            pend.localPosition = new Vector3(0, 1.36f, -0.12f);
            B.LBox(pend, "Rod", new Vector3(0, -0.3f, 0), new Vector3(0.01f, 0.6f, 0.004f), Pal.Brass);
            B.Prim(PrimitiveType.Cylinder, pend, "Bob", new Vector3(0, -0.6f, 0), new Vector3(0.12f, 0.006f, 0.12f), Pal.Brass, Quaternion.Euler(90, 0, 0));
            clock.Pendulum = pend;

            var card = B.Group("StationCard", t, Vector3.zero);
            card.localPosition = new Vector3(0.06f, 0.52f, -0.16f);
            card.localRotation = Quaternion.Euler(-8, 0, 4);
            B.LBox(card, "Card", Vector3.zero, new Vector3(0.12f, 0.08f, 0.003f), Mats.Lit(new Color(0.92f, 0.86f, 0.62f), 0.2f));
            B.Quad(card, "Digits", new Vector3(0, 0.005f, -0.002f), 0.09f, 0.03f,
                Mats.Lit(Color.white, 0.2f, 0, Tex.SevenSeg("10-.-", new Color(0.15f, 0.1f, 0.08f), new Color(0.92f, 0.86f, 0.62f), 32, 56)));
            var cc = card.gameObject.AddComponent<BoxCollider>();
            cc.size = new Vector3(0.16f, 0.12f, 0.05f);
            clock.Card = Readable.Attach(card.gameObject, "Radio Station Card", "the card",
                "A small printed card, the kind a radio station mails to listeners.\n\n" +
                "  THE QUIET HOUR  -  late nights\n  1 0 _ . _  FM\n\n" +
                "The last digits have been scratched off with a coin.\n\nOn the back, in pencil: \"it plays the song from the café. then it talks.\"",
                Flag.StationCardRead);

            var doorPivot = new GameObject("CaseDoorPivot").transform;
            doorPivot.SetParent(t, false);
            doorPivot.localPosition = new Vector3(-0.2f, 0.88f, -0.405f);
            var cdoor = B.LBox(doorPivot, "Door", new Vector3(0.2f, 0, 0), new Vector3(0.4f, 1.02f, 0.025f), wood, true);
            B.LBox(cdoor.transform, "FrameTop", new Vector3(0, 0.44f, -0.016f), new Vector3(0.4f, 0.12f, 0.01f), dark);
            B.LBox(cdoor.transform, "FrameBottom", new Vector3(0, -0.44f, -0.016f), new Vector3(0.4f, 0.12f, 0.01f), dark);
            B.Quad(cdoor.transform, "Glass", new Vector3(0, 0, -0.014f), 0.3f, 0.72f, Mats.Glass(new Color(0.22f, 0.2f, 0.18f), 0.22f));
            // with glass in front of a dark interior, keep the door's own panel dark behind the glass
            cdoor.GetComponent<MeshRenderer>().sharedMaterial = dark;
            B.LBox(cdoor.transform, "Keyhole", new Vector3(0.16f, 0, -0.016f), new Vector3(0.012f, 0.03f, 0.004f), Pal.Handle);
            clock.CaseDoorPivot = doorPivot;
            B.LBox(t, "TrunkFloor", new Vector3(0, 0.37f, zc), new Vector3(0.4f, 0.02f, 0.34f), dark);
        }

        // ====================================================================== café: clues and collectibles

        void BuildCafeClues(Transform cafe)
        {
            // closing checklist behind the counter (eye - short hand)
            var close = Paper(cafe, "ClosingNote", new Vector3(6.95f, 0.945f, 11.5f), 12f, new Vector2(0.16f, 0.22f), Symbol.Eye);
            Readable.Attach(close, "Closing Note", "the closing note",
                "CLOSING - DON'T SKIP\n\n- chairs up\n- register drawer locked (code = the time on the last receipt)\n" +
                "- wind the big clock. it keeps stopping.\n   if it stops: the short hand watches. set it to the EYE.\n" +
                "- don't let the regulars stay after close\n- don't let them stay\n- why do I keep writing that",
                Flag.ClockClueHour, new[] { Symbol.Eye }, "Doodled beside the line about the clock:");

            // carving on the café bookshelf (star - long hand)
            var carve = B.Group("ShelfCarving", cafe, new Vector3(19.57f, 1.32f, 6.62f));
            carve.rotation = Facing(Vector3.left);
            var scratch = new Color(0.78f, 0.66f, 0.5f);
            B.Quad(carve, "Star", new Vector3(0.11f, 0, -0.002f), 0.09f, 0.09f, Mats.Lit(Color.white, 0.2f, 0, Tex.SymbolTex(Symbol.Star, scratch, new Color(0.36f, 0.22f, 0.13f), 64)));
            B.LBox(carve, "Line", new Vector3(-0.06f, 0, -0.001f), new Vector3(0.26f, 0.008f, 0.002f), Mats.Lit(scratch, 0.2f), false, null, 1f, false);
            var ccol = carve.gameObject.AddComponent<BoxCollider>();
            ccol.size = new Vector3(0.42f, 0.14f, 0.06f);
            Readable.Attach(carve.gameObject, "Scratches on the Shelf", "the scratches",
                "Carved into the edge of the shelf with a key: a long, straight line that ends in a star.\n\n" +
                "Underneath, smaller: \"the long one always reaches for the star.\"",
                Flag.ClockClueMinute, new[] { Symbol.Star }, "At the end of the long line:", "examine");

            // maintenance note on the east wall by the staff door
            var mn = Paper(cafe, "MaintenanceNote", new Vector3(19.86f, 1.5f, 4.4f), 0, new Vector2(0.21f, 0.28f), Symbol.None, false);
            mn.transform.rotation = Facing(Vector3.left);
            B.LBox(mn.transform, "Cork", new Vector3(0, 0, 0.01f), new Vector3(0.5f, 0.42f, 0.015f), Pal.CorkBoard);
            Readable.Attach(mn, "Maintenance Note", "the maintenance note",
                "MAINTENANCE - HALLWAY PANEL\n\nHall fuse blew AGAIN. Spare fuse is in the staff cupboard (end of the counter).\n\n" +
                "When you reset the breakers:\nLIGHTS FIRST. Always the bulb one first.\nMAIN (the bolt) goes LAST or the whole panel trips.\n\n" +
                "The two in the middle are the bookshop's - their wiring, their problem. Their diagram's on the shop desk.\n\n- R.",
                Flag.MaintenanceNoteRead, new[] { Symbol.Bulb, Symbol.Bolt }, "Sketched at the bottom - first ... last:");

            // collectible: the faded receipt on the window sill
            var fr = Paper(cafe, "FadedReceipt", new Vector3(16.3f, 0.915f, 0.12f), -8f, new Vector2(0.07f, 0.15f), Symbol.None, true, new Color(0.96f, 0.95f, 0.9f));
            var frr = Readable.Attach(fr, "Faded Receipt", "the faded receipt",
                "A receipt, bleached almost white by the sun.\n\nTHE STUDY CAFÉ   14 NOV   08:24\n2 x Coffee, black\n1 x Tea\n\n" +
                "The same order. The paper is years old.");
            frr.Collectible = true;
        }

        // ====================================================================== hallway

        void BuildFuseBox(Transform hall)
        {
            float wallZ = LevelLayout.HallZ1 - WT / 2 - 0.02f;
            var g = B.Group("FuseBox", hall, new Vector3(6.0f, 1.5f, wallZ));
            g.rotation = Quaternion.identity; // front faces -Z (south, into the hallway)
            var paint = Mats.Lit(new Color(0.55f, 0.56f, 0.5f), 0.35f, 0.4f);
            B.LBox(g, "Box", new Vector3(0, 0, -0.06f), new Vector3(0.62f, 0.86f, 0.12f), paint, true);
            B.LBox(g, "Inner", new Vector3(0, 0, -0.121f), new Vector3(0.56f, 0.8f, 0.004f), Mats.Lit(new Color(0.12f, 0.12f, 0.12f), 0.3f));
            // the box's door hangs open on its hinge
            var dp = B.Group("BoxDoorPivot", g, new Vector3(-0.31f, 0, -0.12f));
            dp.localRotation = Quaternion.Euler(0, 125f, 0);
            B.LBox(dp, "BoxDoor", new Vector3(0.31f, 0, -0.01f), new Vector3(0.62f, 0.86f, 0.02f), paint);
            B.LBox(g, "Conduit", new Vector3(0, 0.87f, -0.05f), new Vector3(0.04f, 0.88f, 0.04f), Pal.DarkMetal);

            var box = g.gameObject.AddComponent<FuseBox>();
            box.SparkPoint = g;

            // fuse holder at the top
            var holder = B.Group("FuseHolder", g, new Vector3(-0.08f, 0.29f, -0.13f));
            B.LBox(holder, "Base", Vector3.zero, new Vector3(0.16f, 0.07f, 0.02f), Pal.Black);
            B.LBox(holder, "ClipA", new Vector3(-0.045f, 0, -0.015f), new Vector3(0.012f, 0.04f, 0.02f), Pal.Metal);
            B.LBox(holder, "ClipB", new Vector3(0.045f, 0, -0.015f), new Vector3(0.012f, 0.04f, 0.02f), Pal.Metal);
            var fv = B.Group("FuseIn", holder, new Vector3(0, -0.015f, -0.02f));
            FuseMesh(fv);
            box.FuseVisual = fv.gameObject;
            var hc = holder.gameObject.AddComponent<BoxCollider>();
            hc.center = new Vector3(0, 0, -0.02f);
            hc.size = new Vector3(0.2f, 0.12f, 0.06f);
            var slot = holder.gameObject.AddComponent<FuseSlot>();
            slot.Box = box;
            var pilot = B.Prim(PrimitiveType.Sphere, g, "Pilot", new Vector3(0.18f, 0.29f, -0.13f), Vector3.one * 0.04f, Mats.Emissive(new Color(0.15f, 0.1f, 0.05f), Color.black), null, false);
            box.PilotLamp = pilot.GetComponent<Renderer>();

            // four breakers, physically ordered BOLT GEAR BULB BOOK (not the solution order)
            var order = new[] { Symbol.Bolt, Symbol.Gear, Symbol.Bulb, Symbol.Book };
            for (int i = 0; i < 4; i++)
            {
                float x = -0.21f + i * 0.14f;
                var b = B.Group("Breaker_" + order[i], g, new Vector3(x, -0.08f, -0.123f));
                B.LBox(b, "Base", new Vector3(0, 0, -0.005f), new Vector3(0.1f, 0.17f, 0.012f), Pal.Black);
                var hp = new GameObject("HandlePivot").transform;
                hp.SetParent(b, false);
                hp.localPosition = new Vector3(0, 0, -0.012f);
                B.LBox(hp, "Handle", new Vector3(0, 0, -0.045f), new Vector3(0.035f, 0.035f, 0.09f), Mats.Lit(new Color(0.85f, 0.82f, 0.75f), 0.4f));
                var plate = Tex.SymbolTex(order[i], new Color(0.95f, 0.93f, 0.85f), new Color(0.1f, 0.1f, 0.1f), 128);
                B.Quad(b, "Symbol", new Vector3(0, 0.15f, -0.008f), 0.09f, 0.09f, Mats.Emissive(Color.white, Color.white * 0.2f, plate));
                var lamp = B.Prim(PrimitiveType.Sphere, b, "Lamp", new Vector3(0, -0.12f, -0.01f), Vector3.one * 0.025f, Mats.Emissive(new Color(0.15f, 0.15f, 0.15f), Color.black), null, false);
                var col = b.gameObject.AddComponent<BoxCollider>();
                col.center = new Vector3(0, 0.02f, -0.04f);
                col.size = new Vector3(0.13f, 0.32f, 0.1f);
                var br = b.gameObject.AddComponent<Breaker>();
                br.Mark = order[i]; br.Box = box; br.Handle = hp; br.Lamp = lamp.GetComponent<Renderer>();
                box.Breakers.Add(br);
            }

            // sticker beside the panel: book symbol and an arrow pointing down the hall to the shop
            var st = B.Group("ShopSticker", g, new Vector3(0.48f, 0.12f, -0.004f));
            B.Quad(st, "Book", new Vector3(0, 0.04f, -0.002f), 0.1f, 0.1f, Mats.Lit(Color.white, 0.2f, 0, Tex.SymbolTex(Symbol.Book, InkC, new Color(0.95f, 0.85f, 0.35f), 64)));
            B.LBox(st, "ArrowShaft", new Vector3(0.0f, -0.05f, -0.003f), new Vector3(0.1f, 0.012f, 0.002f), Pal.Black);
            B.LBox(st, "ArrowHeadA", new Vector3(0.045f, -0.042f, -0.003f), new Vector3(0.035f, 0.01f, 0.002f), Pal.Black, false, Quaternion.Euler(0, 0, -35));
            B.LBox(st, "ArrowHeadB", new Vector3(0.045f, -0.058f, -0.003f), new Vector3(0.035f, 0.01f, 0.002f), Pal.Black, false, Quaternion.Euler(0, 0, 35));
            var stc = st.gameObject.AddComponent<BoxCollider>();
            stc.size = new Vector3(0.16f, 0.2f, 0.04f);
            Inspectable.Attach(st.gameObject, "the sticker",
                "A yellow sticker beside the panel: an open book and an arrow pointing down the hall, toward the bookshop. \"SHOP CIRCUIT - see wiring diagram in shop.\"");
            refs.FuseBox = box;
        }

        void BuildHallwayClues(Transform hall)
        {
            // child's drawing, taped low on the hallway's south wall (spiral - thin hand)
            float z = LevelLayout.CafeZ1 + WT / 2 + 0.045f;
            var dr = B.Group("ChildDrawing", hall, new Vector3(12.9f, 1.28f, z));
            dr.rotation = Facing(Vector3.forward);
            B.Quad(dr, "Drawing", Vector3.zero, 0.32f, 0.4f, Mats.Lit(Color.white, 0.1f, 0, Tex.ChildDrawing()));
            B.LBox(dr, "TapeA", new Vector3(-0.12f, 0.2f, -0.002f), new Vector3(0.07f, 0.025f, 0.002f), Mats.Lit(new Color(0.95f, 0.92f, 0.7f), 0.3f), false, Quaternion.Euler(0, 0, 20));
            B.LBox(dr, "TapeB", new Vector3(0.12f, 0.2f, -0.002f), new Vector3(0.07f, 0.025f, 0.002f), Mats.Lit(new Color(0.95f, 0.92f, 0.7f), 0.3f), false, Quaternion.Euler(0, 0, -20));
            var dc = dr.gameObject.AddComponent<BoxCollider>();
            dc.size = new Vector3(0.36f, 0.44f, 0.05f);
            Readable.Attach(dr.gameObject, "A Child's Drawing", "the drawing",
                "Crayon on paper, taped low on the wall where a child could reach. A big blue clock. One very thin red hand points at a spiral.\n\n" +
                "Underneath, in careful letters: \"the skinny hand goes to the swirly. then the clock goes again.\"",
                Flag.ClockClueSecond, new[] { Symbol.Spiral }, "Drawn at the tip of the thin hand:", "look at");

            // collectible: a notebook page on the floor of the west arm
            var np = Paper(hall, "NotebookPage", new Vector3(0.75f, 0.012f, 18.9f), 23f, new Vector2(0.15f, 0.21f), Symbol.None, true, new Color(0.95f, 0.94f, 0.88f));
            var npr = Readable.Attach(np, "Notebook Page", "the notebook page",
                "A page torn out of a notebook. Your handwriting.\n\n\"Came in at 8:24 again. Ordered the same thing again. " +
                "The barista said I was here yesterday. I don't remember yesterday. I don't remember leaving.\n\n" +
                "Writing it down this time so I can't pretend I didn't.\"");
            npr.Collectible = true;
        }

        // ====================================================================== the bookstore window

        void BuildWoodenWindow(Transform parent, Vector3 baseCenter)
        {
            var w = B.Group("ShopWindow", parent, baseCenter);
            float x = baseCenter.x, z = baseCenter.z;
            var wood = Pal.WindowWood;
            float jt = 0.06f, depth = WT + 0.04f;
            // frame inside the opening (clear opening stays 0.95..2.15 x 1.28 wide)
            B.Box("JambA", new Vector3(x, 1.725f, z - 0.7f + jt / 2), new Vector3(depth, 1.55f, jt), wood, w, false, false);
            B.Box("JambB", new Vector3(x, 1.725f, z + 0.7f - jt / 2), new Vector3(depth, 1.55f, jt), wood, w, false, false);
            B.Box("Head", new Vector3(x, 2.47f, z), new Vector3(depth, 0.06f, 1.4f), wood, w, false, false);
            B.Box("TransomBar", new Vector3(x, 2.185f, z), new Vector3(depth, 0.07f, 1.4f), wood, w, false, false);
            B.Box("TransomGlass", new Vector3(x, 2.33f, z), new Vector3(0.015f, 0.22f, 1.3f), Mats.Glass(new Color(0.7f, 0.75f, 0.8f), 0.22f), w, false, false, 1f, false);
            B.Box("Sill", new Vector3(x, 0.925f, z), new Vector3(depth + 0.2f, 0.05f, 1.56f), wood, w, true, false);
            B.Box("Apron", new Vector3(x - depth / 2 - 0.08f, 0.85f, z), new Vector3(0.02f, 0.1f, 1.4f), wood, w, false, false);
            // architraves on both faces
            foreach (float side in new[] { -1f, 1f })
            {
                float ax = x + side * (WT / 2 + 0.03f);
                B.Box("ArchA", new Vector3(ax, 1.72f, z - 0.75f), new Vector3(0.025f, 1.6f, 0.1f), wood, w, false, false);
                B.Box("ArchB", new Vector3(ax, 1.72f, z + 0.75f), new Vector3(0.025f, 1.6f, 0.1f), wood, w, false, false);
                B.Box("ArchTop", new Vector3(ax, 2.55f, z), new Vector3(0.025f, 0.1f, 1.6f), wood, w, false, false);
            }
            // two glazed casement leaves, swung open into the hallway
            var glass = Mats.Glass(new Color(0.72f, 0.78f, 0.82f), 0.2f);
            float hingeX = x - WT / 2 - 0.02f;
            for (int k = 0; k < 2; k++)
            {
                float sgn = k == 0 ? 1f : -1f;   // leaf A hinges at the south jamb and extends north when closed
                var pivot = B.Group("Casement" + k, w, Vector3.zero);
                pivot.position = new Vector3(hingeX, 0.97f, z - sgn * 0.64f);
                pivot.rotation = Quaternion.Euler(0, k == 0 ? -152f : 148f, 0);
                float lw = 0.62f, lh = 1.17f, ft = 0.045f;
                Vector3 C(float along, float up) => new Vector3(0, up, sgn * along);
                B.LBox(pivot, "Stile1", C(ft / 2, lh / 2), new Vector3(0.04f, lh, ft), wood, true);
                B.LBox(pivot, "Stile2", C(lw - ft / 2, lh / 2), new Vector3(0.04f, lh, ft), wood, true);
                B.LBox(pivot, "RailTop", C(lw / 2, lh - ft / 2), new Vector3(0.04f, ft, lw), wood, true);
                B.LBox(pivot, "RailBottom", C(lw / 2, ft / 2 + 0.02f), new Vector3(0.04f, ft + 0.04f, lw), wood, true);
                B.LBox(pivot, "MuntinH", C(lw / 2, lh * 0.52f), new Vector3(0.025f, 0.022f, lw - ft), wood);
                B.LBox(pivot, "MuntinV", C(lw / 2, lh / 2), new Vector3(0.025f, lh - ft, 0.022f), wood);
                B.LBox(pivot, "Glass", C(lw / 2, lh / 2), new Vector3(0.008f, lh - ft * 2, lw - ft * 2), glass, false, null, 1f, false);
                B.LBox(pivot, "Latch", C(lw - 0.02f, lh * 0.5f) + new Vector3(-0.03f, 0, 0), new Vector3(0.02f, 0.06f, 0.015f), Pal.Handle);
                foreach (float hy in new[] { 0.15f, lh - 0.15f })
                    B.LBox(pivot, "Hinge", C(0, hy), new Vector3(0.03f, 0.07f, 0.02f), Pal.Hinge);
            }
            refs.WindowCenter = new Vector3(x, 1.55f, z);

            var seen = new GameObject("WindowSeen");
            seen.transform.SetParent(w, false);
            seen.transform.position = refs.WindowCenter;
            var pf = seen.AddComponent<ProximityFlag>();
            pf.Flag = Flag.WindowSeen;
            pf.Radius = 4.5f;
            pf.Message = "The window is open. Inside the dark shop, a lantern lights a pillar - and a cork board hanging over something brass.";
        }

        /// <summary>A lantern on a side table by the button pillar, so the dark bookstore stays readable through the window.</summary>
        void BuildPillarLantern(Transform parent, float wz)
        {
            var t = Props.RectTable(new Vector3(7.35f, 0, wz + 1.15f), new Vector3(0.55f, 0.7f, 0.55f), Pal.TableWood, parent);
            var lan = B.Group("Lantern", t, new Vector3(0, 0.7f, 0));
            B.LBox(lan, "Base", new Vector3(0, 0.02f, 0), new Vector3(0.14f, 0.04f, 0.14f), Pal.DarkMetal);
            B.LBox(lan, "Top", new Vector3(0, 0.27f, 0), new Vector3(0.15f, 0.03f, 0.15f), Pal.DarkMetal);
            B.LBox(lan, "Handle", new Vector3(0, 0.33f, 0), new Vector3(0.1f, 0.01f, 0.01f), Pal.DarkMetal);
            foreach (var c in new[] { new Vector2(-1, -1), new Vector2(1, -1), new Vector2(-1, 1), new Vector2(1, 1) })
                B.LBox(lan, "Post", new Vector3(c.x * 0.065f, 0.145f, c.y * 0.065f), new Vector3(0.012f, 0.23f, 0.012f), Pal.DarkMetal);
            B.LBox(lan, "Glass", new Vector3(0, 0.145f, 0), new Vector3(0.12f, 0.22f, 0.12f), Mats.Glass(new Color(1f, 0.9f, 0.7f), 0.25f), false, null, 1f, false);
            var flame = B.Prim(PrimitiveType.Sphere, lan, "Flame", new Vector3(0, 0.13f, 0), new Vector3(0.03f, 0.06f, 0.03f), Mats.Emissive(new Color(1f, 0.7f, 0.3f), new Color(1f, 0.6f, 0.2f) * 5f), null, false);
            var l = B.PointLight("LanternLight", lan.position + Vector3.up * 0.15f, new Color(1f, 0.72f, 0.42f), 1.4f, 5f, true, lan);
            var fl = l.gameObject.AddComponent<FlickerLight>();
            fl.SetBulb(flame.GetComponent<Renderer>(), new Color(1f, 0.6f, 0.2f) * 5f);
            fl.MinFactor = 0.75f;
            fl.ExtraChance = 0.1f;
            refs.WarmLights.Add(l);
        }

        // ====================================================================== bookstore clues and dressing

        void BuildBookstoreClues(Transform bs, Transform desk)
        {
            // wiring diagram on the clerk's desk
            var wd = B.Group("WiringDiagram", desk, new Vector3(-0.55f, 0.826f, 0.08f), -10f);
            B.LBox(wd, "Sheet", Vector3.zero, new Vector3(0.28f, 0.003f, 0.2f), Mats.Lit(new Color(0.78f, 0.85f, 0.95f), 0.15f));
            for (int i = 0; i < 5; i++) B.LBox(wd, "Trace", new Vector3(-0.1f + i * 0.05f, 0.002f, 0), new Vector3(0.003f, 0.001f, 0.15f), Mats.Lit(new Color(0.15f, 0.2f, 0.5f)));
            B.LBox(wd, "Bus", new Vector3(0, 0.002f, 0.06f), new Vector3(0.22f, 0.001f, 0.003f), Mats.Lit(new Color(0.15f, 0.2f, 0.5f)));
            B.Collider(wd, Vector3.zero, new Vector3(0.32f, 0.06f, 0.25f), false);
            Readable.Attach(wd.gameObject, "Shop Wiring Diagram", "the wiring diagram",
                "BOOKSHOP - WIRING (hand-drawn, blue ink)\n\nThe hidden-shelf mechanism runs off the lift motor - the GEAR breaker on the hall panel.\n" +
                "The motor will NOT start unless the SHOP circuit (the BOOK breaker) is already live.\n\n" +
                "Everything else on that panel belongs to the landlord.\n\n(In the margin: \"why does a bookshop need a hidden shelf. don't ask.\")",
                Flag.WiringRead, new[] { Symbol.Book, Symbol.Gear }, "Circled twice, with an arrow between them:");

            // the visitor's log by the armchair
            var st = Props.RectTable(new Vector3(5.75f, 0, 23.15f), new Vector3(0.5f, 0.6f, 0.5f), Pal.TableWood, bs);
            var log = B.Group("VisitorsLog", st, new Vector3(0, 0.6f, 0), 15f);
            B.LBox(log, "Cover", new Vector3(0, 0.015f, 0), new Vector3(0.24f, 0.03f, 0.32f), Mats.Lit(new Color(0.3f, 0.12f, 0.1f), 0.35f));
            B.LBox(log, "Pages", new Vector3(0.005f, 0.016f, 0), new Vector3(0.23f, 0.026f, 0.305f), Pal.Paper);
            B.LBox(log, "Ribbon", new Vector3(0.03f, 0.031f, 0.13f), new Vector3(0.012f, 0.002f, 0.1f), Mats.Lit(new Color(0.6f, 0.1f, 0.1f)));
            B.Collider(log, new Vector3(0, 0.02f, 0), new Vector3(0.3f, 0.08f, 0.38f), false);
            Readable.Attach(log.gameObject, "Visitor's Log", "the visitor's log",
                "VISITOR'S LOG\n\nPage after page of names and times. Every name is written in the same hand.\nYours.\n\n" +
                "14 NOV - 08:24\n14 NOV - 08:24\n14 NOV - 08:24\n14 NOV - 08:24\n\nOn the last page, in different ink:\n\n" +
                "You have been here before. You just don't remember.",
                Flag.VisitorLogRead);
            var lamp = B.Group("ReadingLamp", st, new Vector3(-0.16f, 0.6f, -0.14f));
            B.LBox(lamp, "Stem", new Vector3(0, 0.18f, 0), new Vector3(0.015f, 0.36f, 0.015f), Pal.Brass);
            B.Prim(PrimitiveType.Cylinder, lamp, "Shade", new Vector3(0, 0.38f, 0), new Vector3(0.18f, 0.07f, 0.18f), Mats.Emissive(new Color(0.9f, 0.8f, 0.6f), new Color(0.5f, 0.35f, 0.15f)));
            var rl = B.PointLight("ReadingLight", lamp.position + Vector3.up * 0.33f, new Color(1f, 0.78f, 0.5f), 0.55f, 2.6f, false, lamp);
            refs.WarmLights.Add(rl);

            // the radio listings flyer pinned inside, beside the door
            var fl = Paper(bs, "RadioListing", new Vector3(10.1f, 1.5f, LevelLayout.BookZ0 + WT / 2 + 0.012f), 0, new Vector2(0.21f, 0.3f), Symbol.None, false, new Color(0.95f, 0.9f, 0.75f));
            fl.transform.rotation = Facing(Vector3.forward);
            Readable.Attach(fl, "Radio Listings", "the radio listings",
                "LATE NIGHT RADIO - THIS WEEK\n\nNight Owl Requests ............ 9_._\nThe Quiet Hour ................ _ _ 4 . _\n" +
                "Shipping Forecast (repeat) .... 1__._\n\n(the rest of the frequencies are torn off)\n\n" +
                "Someone has circled The Quiet Hour and written beside it: \"this is the one that talks to you.\"",
                Flag.RadioListingRead);

            // collectible: a torn page from a novel, under the island shelf
            var tp = Paper(bs, "TornPage", new Vector3(13.95f, 0.012f, 21.65f), 50f, new Vector2(0.14f, 0.2f), Symbol.None, true, new Color(0.9f, 0.86f, 0.74f));
            var tpr = Readable.Attach(tp, "Torn Page", "the torn page",
                "A page torn from a paperback, the corner folded down:\n\n\"...and every morning the dreamer came back to the same table, set the cup down in the same pale ring, " +
                "and opened the same notebook to the same page, and every morning it felt like the first time...\"\n\nSomeone has underlined \"felt like\".");
            tpr.Collectible = true;

            // dressing: stacks of books on the floor, a library ladder, a globe on the desk
            var rnd = new System.Random(77);
            foreach (var p in new[] { new Vector3(10.4f, 0, 17.2f), new Vector3(18.9f, 0, 22.8f), new Vector3(5.1f, 0, 19.7f) })
            {
                float y = 0;
                for (int i = 0; i < 6; i++)
                {
                    float h = 0.03f + (float)rnd.NextDouble() * 0.03f;
                    B.Box("BookStack", p + new Vector3((float)rnd.NextDouble() * 0.04f, y + h / 2, 0), new Vector3(0.22f + (float)rnd.NextDouble() * 0.06f, h, 0.3f),
                        Pal.Books[rnd.Next(Pal.Books.Length)], bs, i == 0, false, 1f, true, Quaternion.Euler(0, (float)rnd.NextDouble() * 30f - 15f, 0));
                    y += h;
                }
            }
            var lad = B.Group("Ladder", bs, new Vector3(9.95f, 0, LevelLayout.BookZ1 - WT / 2 - 0.75f));
            lad.rotation = Quaternion.Euler(-14f, 0, 0);
            B.LBox(lad, "RailL", new Vector3(-0.2f, 1.2f, 0), new Vector3(0.04f, 2.4f, 0.04f), Pal.ShelfWood);
            B.LBox(lad, "RailR", new Vector3(0.2f, 1.2f, 0), new Vector3(0.04f, 2.4f, 0.04f), Pal.ShelfWood);
            for (int i = 0; i < 7; i++) B.LBox(lad, "Rung", new Vector3(0, 0.25f + i * 0.32f, 0), new Vector3(0.4f, 0.03f, 0.03f), Pal.ShelfWood);
            var globe = B.Group("Globe", desk, new Vector3(-0.75f, 0.82f, 0.22f));
            B.Prim(PrimitiveType.Cylinder, globe, "Stand", new Vector3(0, 0.02f, 0), new Vector3(0.1f, 0.02f, 0.1f), Pal.Brass);
            B.Prim(PrimitiveType.Sphere, globe, "Sphere", new Vector3(0, 0.15f, 0), Vector3.one * 0.2f, Mats.Lit(new Color(0.55f, 0.6f, 0.45f), 0.5f));
        }

        // ====================================================================== bunker: radio and clues

        void BuildBunkerRadio(Transform bk)
        {
            float by = LevelLayout.BunkerY;
            // on top of the big crate by the east wall; faces the room (-Z)
            var g = B.Group("Radio", bk, new Vector3(21.8f, by + 0.8f, 44.95f), 5f);
            var cabinet = Mats.Lit(new Color(0.36f, 0.2f, 0.11f), 0.55f, 0, Tex.Wood(31));
            B.LBox(g, "Cabinet", new Vector3(0, 0.15f, 0), new Vector3(0.52f, 0.3f, 0.24f), cabinet, true);
            B.LBox(g, "Grille", new Vector3(-0.13f, 0.15f, -0.122f), new Vector3(0.2f, 0.2f, 0.004f), Mats.Lit(new Color(0.55f, 0.48f, 0.35f), 0.2f));
            for (int i = 0; i < 6; i++) B.LBox(g, "Slat", new Vector3(-0.13f, 0.07f + i * 0.032f, -0.125f), new Vector3(0.2f, 0.006f, 0.004f), cabinet);
            B.LBox(g, "DialWindow", new Vector3(0.12f, 0.2f, -0.121f), new Vector3(0.22f, 0.07f, 0.004f), Mats.Emissive(new Color(0.4f, 0.3f, 0.15f), new Color(0.6f, 0.4f, 0.12f)));
            var needle = B.LBox(g, "Needle", new Vector3(0.12f, 0.2f, -0.125f), new Vector3(0.004f, 0.06f, 0.002f), Mats.Lit(new Color(0.6f, 0.05f, 0.03f)));
            var disp = B.Quad(g, "Display", new Vector3(0.12f, 0.1f, -0.124f), 0.15f, 0.045f,
                Mats.Emissive(Color.white, Color.white * 1.1f, Tex.SevenSeg(" 96.2", new Color(1f, 0.62f, 0.2f), new Color(0.05f, 0.025f, 0.01f), 32, 56)));
            var knob = B.Group("TuneKnob", g, new Vector3(0.21f, 0.1f, -0.13f));
            B.Prim(PrimitiveType.Cylinder, knob, "Knob", Vector3.zero, new Vector3(0.05f, 0.015f, 0.05f), Pal.Black, Quaternion.Euler(90, 0, 0));
            B.LBox(knob, "Mark", new Vector3(0, 0.018f, -0.016f), new Vector3(0.005f, 0.015f, 0.003f), Pal.Paper);
            B.LBox(g, "Antenna", new Vector3(0.2f, 0.45f, 0.06f), new Vector3(0.008f, 0.32f, 0.008f), Pal.Metal, false, Quaternion.Euler(0, 0, -25));
            var tuner = g.gameObject.AddComponent<RadioTuner>();
            tuner.Display = disp.GetComponent<Renderer>();
            tuner.Needle = needle.transform;
            tuner.NeedleX0 = 0.02f; tuner.NeedleX1 = 0.22f;
            tuner.Knob = knob;
            refs.Radio = tuner;
            B.PointLight("RadioGlow", g.TransformPoint(new Vector3(0.1f, 0.25f, -0.4f)), new Color(1f, 0.65f, 0.3f), 0.35f, 1.8f, false, bk);

            // the scrawl above it: ___.7
            var sc = B.Group("FreqScrawl", bk, new Vector3(21.8f, by + 1.75f, LevelLayout.BunkerZ1 - 0.012f));
            sc.rotation = Facing(Vector3.back);
            var red = new Color(0.55f, 0.06f, 0.05f);
            B.Quad(sc, "Digits", Vector3.zero, 0.42f, 0.14f, Mats.Lit(Color.white, 0.1f, 0, Tex.SevenSeg("---.7", red, new Color(0.4f, 0.4f, 0.39f), 32, 56)));
            var scc = sc.gameObject.AddComponent<BoxCollider>();
            scc.size = new Vector3(0.5f, 0.22f, 0.06f);
            Readable.Attach(sc.gameObject, "Scrawl Above the Radio", "the scrawl",
                "Scratched into the paint above the radio:\n\n_ _ _ . 7\n\nUnderneath, smaller: \"the last number is the only one I could keep. the rest is upstairs.\"",
                Flag.BunkerFreqRead, null, null, "examine");
        }

        void BuildBunkerCollectibles(Transform bk)
        {
            float by = LevelLayout.BunkerY;
            var rn = Paper(bk, "ResearchNotes", new Vector3(22.55f, by + 1.305f, 43.55f), 80f, new Vector2(0.21f, 0.29f));
            var rnr = Readable.Attach(rn, "Research Notes", "the research notes",
                "NOTES - SUBJECT \"TABLE 4\"\n\nContinues to report the same morning. Arrives 08:24. Same order.\n" +
                "Responds strongly to familiar objects: keys, the cup, the receipt, a notebook.\n\n" +
                "Staff appear in the subject's accounts, but change as the account goes on.\n\n" +
                "Recommendation: do not wake abruptly. Let the subject put it back together themselves.\n\n(The last line is underlined twice.)");
            rnr.Collectible = true;

            var ph = B.Group("Photograph", bk, new Vector3(10.6f, by + 0.36f, 35.25f), -20f);
            B.LBox(ph, "Photo", Vector3.zero, new Vector3(0.13f, 0.003f, 0.09f), Mats.Lit(new Color(0.94f, 0.93f, 0.9f), 0.5f));
            B.LBox(ph, "Image", new Vector3(0, 0.002f, 0), new Vector3(0.11f, 0.001f, 0.07f), Mats.Lit(new Color(0.62f, 0.5f, 0.36f), 0.4f));
            B.Collider(ph, Vector3.zero, new Vector3(0.2f, 0.06f, 0.16f), false);
            var phr = Readable.Attach(ph.gameObject, "Photograph", "the photograph",
                "A photograph of the café, in daylight. Someone asleep at the study table, head on their arms, a notebook open beside a cup.\n\n" +
                "The photo has been folded and unfolded so many times the crease has gone white.");
            phr.Collectible = true;
        }

        // ====================================================================== memory room and white corridor

        void BuildMemoryRoom()
        {
            var mr = B.Group("MemoryRoom", root);
            float by = LevelLayout.BunkerY, mc = LevelLayout.MemCeiling;
            float x0 = LevelLayout.MemX0, x1 = LevelLayout.MemX1, z0 = LevelLayout.MemZ0, z1 = LevelLayout.MemZ1;
            float cx = LevelLayout.StairCenterX;

            Floor("MemFloor", x0 - WT, x1 + WT, z0, z1, by, Pal.WoodCafe);
            CeilingSlab("MemCeiling", x0 - WT, x1 + WT, z0, z1 + WT, mc, Pal.Ceiling);
            WallX("MemSouth", z0 + WT / 2, x0 - WT, x1 + WT, by, mc, Pal.WallCafe, WT, true, new Op(cx, 2.2f, by, by + 2.6f));
            WallX("MemNorth", z1 + WT / 2, x0 - WT, x1 + WT, by, mc, Pal.WallCafe, WT, true, new Op(cx, 1.1f, by, by + 2.2f));
            WallZ("MemWest", x0 - WT / 2, z0, z1 + WT, by, mc, Pal.WallCafe);
            WallZ("MemEast", x1 + WT / 2, z0, z1 + WT, by, mc, Pal.WallCafe);
            WallZ("MemWainW", x0 + 0.015f, z0 + WT / 2, z1, by, by + 1.0f, Pal.Wainscot, 0.03f, false);
            WallZ("MemWainE", x1 - 0.015f, z0 + WT / 2, z1, by, by + 1.0f, Pal.Wainscot, 0.03f, false);

            // the long table with five places, and the side table with the objects
            float top = by + 0.78f;
            Props.RectTable(new Vector3(cx, by, 57.0f), new Vector3(3.4f, 0.78f, 0.95f), Pal.TableWood, mr);
            var side = Props.RectTable(new Vector3(x0 + 0.75f, by, 57.0f), new Vector3(0.75f, 0.78f, 2.9f), Pal.CounterTop, mr);
            _ = side;
            var table = mr.gameObject.AddComponent<MemoryTable>();
            for (int i = 0; i < 5; i++)
            {
                float sx = cx - 1.3f + i * 0.65f;
                var slot = B.Group("Place" + (i + 1), mr, new Vector3(sx, top + 0.003f, 57.05f));
                B.LBox(slot, "Doily", Vector3.zero, new Vector3(0.42f, 0.003f, 0.42f), Mats.Lit(new Color(0.9f, 0.88f, 0.82f), 0.1f));
                B.Quad(slot, "Number", new Vector3(0, 0.003f, -0.32f), 0.05f, 0.08f,
                    Mats.Lit(Color.white, 0.2f, 0, Tex.SevenSeg((i + 1).ToString(), new Color(0.15f, 0.12f, 0.1f), new Color(0.9f, 0.88f, 0.82f), 32, 56)), Quaternion.Euler(90, 0, 0));
                var sc = slot.gameObject.AddComponent<BoxCollider>();
                sc.center = new Vector3(0, 0.03f, -0.05f);
                sc.size = new Vector3(0.55f, 0.06f, 0.75f);
                var ms = slot.gameObject.AddComponent<MemorySlot>();
                ms.Table = table; ms.Index = i;
                table.Slots.Add(ms);
            }

            MemoryObject Obj(string name, string noun, string desc, int order, int homeIdx)
            {
                var g = B.Group("Memory_" + name, mr, new Vector3(x0 + 0.75f, top + 0.003f, 55.8f + homeIdx * 0.48f));
                g.rotation = Quaternion.Euler(0, 90f + (homeIdx % 2 == 0 ? 8f : -6f), 0);
                var col = g.gameObject.AddComponent<BoxCollider>();
                col.center = new Vector3(0, 0.06f, 0);
                col.size = new Vector3(0.3f, 0.14f, 0.3f);
                var mo = g.gameObject.AddComponent<MemoryObject>();
                mo.Table = table; mo.Noun = noun; mo.Description = desc; mo.Order = order;
                table.Objects.Add(mo);
                return mo;
            }

            var keys = Obj("Keys", "keys", "Your keys. The café's paper tag is still on the ring.", 0, 3);
            B.Prim(PrimitiveType.Cylinder, keys.transform, "Ring", new Vector3(0, 0.005f, 0), new Vector3(0.06f, 0.004f, 0.06f), Pal.Metal);
            B.LBox(keys.transform, "KeyA", new Vector3(0.05f, 0.006f, 0.01f), new Vector3(0.08f, 0.006f, 0.018f), Pal.Handle, false, Quaternion.Euler(0, 20, 0));
            B.LBox(keys.transform, "KeyB", new Vector3(0.04f, 0.009f, -0.03f), new Vector3(0.07f, 0.006f, 0.016f), Pal.Metal, false, Quaternion.Euler(0, -25, 0));
            B.LBox(keys.transform, "Tag", new Vector3(-0.05f, 0.005f, 0.02f), new Vector3(0.04f, 0.003f, 0.025f), Mats.Lit(new Color(0.75f, 0.2f, 0.15f), 0.2f));

            var rec = Obj("Receipt", "receipt", "The receipt. 08:24. Two coffees, one tea.", 1, 0);
            B.LBox(rec.transform, "Paper", new Vector3(0, 0.003f, 0), new Vector3(0.09f, 0.003f, 0.18f), Pal.Paper);
            B.Quad(rec.transform, "Time", new Vector3(0, 0.0055f, 0.05f), 0.065f, 0.065f * 56f / 160f,
                Mats.Lit(Color.white, 0.1f, 0, Tex.SevenSeg("08:24", new Color(0.12f, 0.12f, 0.12f), PaperC, 32, 56)), Quaternion.Euler(90, 0, 0));
            B.Quad(rec.transform, "Symbols", new Vector3(0, 0.0055f, -0.04f), 0.075f, 0.025f, Mats.Lit(Color.white, 0.1f, 0, SymbolStrip(new[] { Symbol.Cup, Symbol.Crescent, Symbol.Key }, InkC)), Quaternion.Euler(90, 0, 0));

            var cup = Obj("Cup", "cup", "A coffee cup on its saucer. It's still warm.", 2, 5);
            var white = Mats.Lit(new Color(0.92f, 0.9f, 0.86f), 0.7f);
            B.Prim(PrimitiveType.Cylinder, cup.transform, "Saucer", new Vector3(0, 0.006f, 0), new Vector3(0.15f, 0.005f, 0.15f), white);
            B.Prim(PrimitiveType.Cylinder, cup.transform, "Cup", new Vector3(0, 0.055f, 0), new Vector3(0.08f, 0.045f, 0.08f), white);
            B.Prim(PrimitiveType.Cylinder, cup.transform, "Coffee", new Vector3(0, 0.098f, 0), new Vector3(0.07f, 0.002f, 0.07f), Mats.Lit(new Color(0.18f, 0.1f, 0.05f), 0.8f));

            var nb = Obj("Notebook", "notebook", "Your notebook. Open at the last page you wrote on.", 3, 1);
            B.LBox(nb.transform, "Cover", new Vector3(0, 0.01f, 0), new Vector3(0.17f, 0.02f, 0.23f), Mats.Lit(new Color(0.12f, 0.16f, 0.3f), 0.35f));
            B.Quad(nb.transform, "Crescent", new Vector3(0, 0.0205f, 0.03f), 0.06f, 0.06f, Mats.Lit(Color.white, 0.2f, 0, Tex.SymbolTex(Symbol.Crescent, new Color(0.85f, 0.75f, 0.4f), new Color(0.12f, 0.16f, 0.3f), 64)), Quaternion.Euler(90, 0, 0));

            var ck = Obj("Clock", "small clock", "A small travel clock. Stopped at 11:20.", 4, 4);
            B.LBox(ck.transform, "Body", new Vector3(0, 0.06f, 0), new Vector3(0.12f, 0.12f, 0.05f), Pal.Brass);
            var face = B.Quad(ck.transform, "Face", new Vector3(0, 0.065f, -0.026f), 0.09f, 0.09f, Mats.Lit(Color.white, 0.3f, 0, Tex.ClockFace()));
            _ = face;
            var hh = B.Group("Hour", ck.transform, new Vector3(0, 0.065f, -0.028f)); hh.localRotation = Quaternion.Euler(0, 0, 30f * 0.667f - 0f);
            hh.localRotation = Quaternion.Euler(0, 0, -(11f + 20f / 60f) * 30f);
            B.LBox(hh, "H", new Vector3(0, 0.012f, 0), new Vector3(0.006f, 0.024f, 0.002f), Pal.Black);
            var mh = B.Group("Minute", ck.transform, new Vector3(0, 0.065f, -0.029f));
            mh.localRotation = Quaternion.Euler(0, 0, -20f * 6f);
            B.LBox(mh, "M", new Vector3(0, 0.017f, 0), new Vector3(0.004f, 0.034f, 0.002f), Pal.Black);

            var photo = Obj("Photo", "photograph", "A photograph of the café in daylight, the study table empty. You don't remember it being taken. It hasn't happened yet.", -1, 2);
            B.LBox(photo.transform, "Photo", new Vector3(0, 0.003f, 0), new Vector3(0.14f, 0.003f, 0.1f), Mats.Lit(new Color(0.94f, 0.93f, 0.9f), 0.5f));
            B.LBox(photo.transform, "Image", new Vector3(0, 0.005f, 0), new Vector3(0.12f, 0.001f, 0.08f), Mats.Lit(new Color(0.75f, 0.62f, 0.45f), 0.4f));

            // the note on the wall
            var note = Paper(mr, "MemoryNote", new Vector3(13.9f, by + 1.6f, z1 - 0.012f), 0, new Vector2(0.3f, 0.22f), Symbol.None, false);
            note.transform.rotation = Facing(Vector3.back);
            Readable.Attach(note, "Note on the Wall", "the note",
                "PUT IT BACK THE WAY IT HAPPENED.\n\n(Smaller, in your handwriting:)\nfrom the moment you came in to the moment you stopped.");

            // dim, warm, one pendant over the long table; the rest is dark
            var pend = Props.Pendant(new Vector3(cx, mc - 0.7f, 57.0f), mc, new Color(1f, 0.8f, 0.58f), 2.2f, 7f, true, null, mr);
            table.RoomLights.Add(pend);
            var corner = B.PointLight("MemFill", new Vector3(x0 + 0.8f, by + 2.2f, 57f), new Color(1f, 0.75f, 0.5f), 0.95f, 4.5f, false, mr);
            corner.gameObject.AddComponent<FlickerLight>();
            table.RoomLights.Add(corner);
            Props.Chair(new Vector3(cx, by, 57.0f + 0.85f), 180f, mr);
            Props.Plant(new Vector3(x1 - 0.5f, by, z1 - 0.5f), 0.9f, mr);
            Props.Frame(mr, new Vector3(x1 - 0.02f, by + 1.7f, 56.0f), Quaternion.LookRotation(Vector3.right), new Vector2(0.6f, 0.45f), new Color(0.55f, 0.45f, 0.3f));

            // the final door: wooden, like the café's, opening onto white
            var fd = Door.Build(root, "FinalDoor", new Vector3(cx, by, z1 + WT / 2), 0, 1.1f, 2.2f, Pal.DoorWood, Pal.DoorFrame, Pal.Handle, true);
            fd.Label = "door";
            fd.LockedMessage = "It doesn't move. Light leaks under it - bright, white, daylight.";
            table.FinalDoor = fd;
            refs.MemoryTable = table;

            // white corridor
            float wx0 = cx - 1.0f, wx1 = cx + 1.0f, wz0 = z1 + WT, wz1 = LevelLayout.WhiteZ1;
            var white2 = Pal.ExitWhite;
            Floor("WhiteFloor", wx0 - WT, wx1 + WT, wz0 - 0.1f, wz1, by, Mats.Emissive(Color.white, Color.white * 1.6f));
            CeilingSlab("WhiteCeiling", wx0 - WT, wx1 + WT, wz0 - 0.1f, wz1 + WT, by + 2.6f, white2);
            WallZ("WhiteW", wx0 - WT / 2, wz0, wz1 + WT, by, by + 2.6f, white2);
            WallZ("WhiteE", wx1 + WT / 2, wz0, wz1 + WT, by, by + 2.6f, white2);
            WallX("WhiteEnd", wz1 + WT / 2, wx0 - WT, wx1 + WT, by, by + 2.6f, white2);
            B.PointLight("WhiteA", new Vector3(cx, by + 1.8f, 62.5f), Color.white, 3.5f, 8f, false, mr);
            B.PointLight("WhiteB", new Vector3(cx, by + 1.6f, 65.5f), Color.white, 4.5f, 8f, false, mr);
            var trig = new GameObject("EndingTrigger");
            trig.transform.SetParent(mr, false);
            trig.transform.position = new Vector3(cx, by + 1.2f, 63.2f);
            var tc = trig.AddComponent<BoxCollider>();
            tc.isTrigger = true;
            tc.size = new Vector3(2.0f, 2.4f, 2.2f);
            trig.AddComponent<EndingTrigger>();
            refs.ApparitionPos = new Vector3(cx, by, 61.9f);
        }
    }
}
