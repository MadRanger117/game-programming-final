using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ZombieEscape
{
    /// <summary>Shared material palette for the building (placeholder art).</summary>
    public static class Pal
    {
        public static Material WoodCafe, WoodHall, WoodBook, WallCafe, WallHall, WallBook, Wainscot, Ceiling, Trim,
            DoorWood, DoorPanel, DoorFrame, Handle, Hinge, WindowWood, Concrete, ConcreteFloor, Metal, DarkMetal, Counter, CounterTop,
            TableWood, ShelfWood, Leaf, Leaf2, Pot, Soil, Void, NightGlass, Paper, Brass, LampShade, Fabric, Rug,
            Hazard, Crate, ExitWhite, Black, CorkBoard, Rubber;
        public static Material[] Books;
        public static Material BookGold;

        public static void Init()
        {
            var wood = Tex.Wood(1);
            var wood2 = Tex.Wood(7);
            var conc = Tex.Concrete(3);
            var wp = Tex.Wallpaper();
            WoodCafe = Mats.Lit(new Color(0.62f, 0.4f, 0.24f), 0.35f, 0, wood);
            WoodHall = Mats.Lit(new Color(0.42f, 0.27f, 0.17f), 0.3f, 0, wood2);
            WoodBook = Mats.Lit(new Color(0.58f, 0.37f, 0.22f), 0.35f, 0, wood2);
            WallCafe = Mats.Lit(new Color(0.86f, 0.77f, 0.62f), 0.1f, 0, wp);
            WallHall = Mats.Lit(new Color(0.55f, 0.5f, 0.43f), 0.1f, 0, wp);
            WallBook = Mats.Lit(new Color(0.36f, 0.42f, 0.34f), 0.1f, 0, wp);
            Wainscot = Mats.Lit(new Color(0.3f, 0.19f, 0.12f), 0.35f, 0, wood);
            Ceiling = Mats.Lit(new Color(0.78f, 0.75f, 0.7f), 0.05f);
            Trim = Mats.Lit(new Color(0.88f, 0.85f, 0.8f), 0.3f);
            var doorTex = Tex.Wood(13);
            DoorWood = Mats.Lit(new Color(0.46f, 0.29f, 0.17f), 0.42f, 0, doorTex);     // oak door leaf
            DoorPanel = Mats.Lit(new Color(0.4f, 0.25f, 0.14f), 0.48f, 0, doorTex);     // raised panels, slightly darker
            DoorFrame = Mats.Lit(new Color(0.33f, 0.2f, 0.12f), 0.4f, 0, wood2);         // stained architrave
            Handle = Mats.Lit(new Color(0.78f, 0.6f, 0.32f), 0.78f, 1f);                 // brass
            Hinge = Mats.Lit(new Color(0.16f, 0.15f, 0.14f), 0.45f, 0.85f);              // blackened iron
            WindowWood = Mats.Lit(new Color(0.5f, 0.33f, 0.2f), 0.4f, 0, wood);          // window frame and sash
            Concrete = Mats.Lit(new Color(0.55f, 0.55f, 0.53f), 0.1f, 0, conc);
            ConcreteFloor = Mats.Lit(new Color(0.42f, 0.42f, 0.4f), 0.2f, 0, conc);
            Metal = Mats.Lit(new Color(0.45f, 0.47f, 0.5f), 0.5f, 0.8f);
            DarkMetal = Mats.Lit(new Color(0.2f, 0.21f, 0.23f), 0.4f, 0.7f);
            Counter = Mats.Lit(new Color(0.42f, 0.25f, 0.14f), 0.4f, 0, wood);
            CounterTop = Mats.Lit(new Color(0.25f, 0.16f, 0.1f), 0.6f, 0, wood2);
            TableWood = Mats.Lit(new Color(0.55f, 0.35f, 0.2f), 0.45f, 0, wood);
            ShelfWood = Mats.Lit(new Color(0.36f, 0.22f, 0.13f), 0.35f, 0, wood2);
            Leaf = Mats.Lit(new Color(0.16f, 0.4f, 0.15f), 0.3f);
            Leaf2 = Mats.Lit(new Color(0.22f, 0.5f, 0.2f), 0.3f);
            Pot = Mats.Lit(new Color(0.65f, 0.33f, 0.2f), 0.2f);
            Soil = Mats.Lit(new Color(0.15f, 0.1f, 0.07f), 0.05f);
            Void = Mats.Lit(new Color(0.005f, 0.005f, 0.006f), 0f);
            NightGlass = Mats.Emissive(new Color(0.01f, 0.012f, 0.02f), new Color(0.006f, 0.01f, 0.025f));
            NightGlass.SetFloat("_Smoothness", 0.95f);
            Paper = Mats.Lit(new Color(0.93f, 0.91f, 0.84f), 0.1f);
            Brass = Mats.Lit(new Color(0.75f, 0.58f, 0.3f), 0.7f, 1f);
            LampShade = Mats.Lit(new Color(0.12f, 0.25f, 0.18f), 0.5f, 0.2f);
            Fabric = Mats.Lit(new Color(0.45f, 0.12f, 0.1f), 0.1f);
            Rug = Mats.Lit(new Color(0.42f, 0.16f, 0.12f), 0.05f);
            Hazard = Mats.Lit(Color.white, 0.4f, 0.3f, Tex.HazardStripes());
            Crate = Mats.Lit(new Color(0.55f, 0.42f, 0.26f), 0.2f, 0, wood);
            ExitWhite = Mats.Emissive(Color.white, Color.white * 3.5f);
            Black = Mats.Lit(new Color(0.03f, 0.03f, 0.03f), 0.6f);
            CorkBoard = Mats.Lit(new Color(0.62f, 0.45f, 0.28f), 0.1f);
            Rubber = Mats.Lit(new Color(0.08f, 0.08f, 0.08f), 0.2f);

            Color[] bookCols =
            {
                new Color(0.55f, 0.1f, 0.1f), new Color(0.12f, 0.22f, 0.45f), new Color(0.15f, 0.38f, 0.2f),
                new Color(0.6f, 0.45f, 0.15f), new Color(0.35f, 0.18f, 0.4f), new Color(0.75f, 0.7f, 0.6f),
                new Color(0.2f, 0.2f, 0.22f), new Color(0.65f, 0.3f, 0.12f), new Color(0.1f, 0.4f, 0.42f),
            };
            Books = new Material[bookCols.Length];
            for (int i = 0; i < bookCols.Length; i++) Books[i] = Mats.Lit(bookCols[i], 0.3f);
            BookGold = Mats.Lit(new Color(0.85f, 0.65f, 0.25f), 0.7f, 0.8f);
        }
    }

    public class ShelfBuild
    {
        public Transform Root;
        public float Width, Height, Depth;
        public float[] RowY;        // y of each row's board top surface
        public float RowHeight;
    }

    public struct Reserve
    {
        public int Row;
        public float X0, X1;
        public Reserve(int row, float x0, float x1) { Row = row; X0 = x0; X1 = x1; }
    }

    public static class Props
    {
        static Mesh unitCube;
        static Mesh UnitCube => unitCube != null ? unitCube : (unitCube = MeshGen.Box(Vector3.one, 1f));

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { unitCube = null; }

        public static Transform RoundTable(Vector3 pos, Transform parent = null)
        {
            var t = B.Group("RoundTable", parent, pos);
            B.Prim(PrimitiveType.Cylinder, t, "Top", new Vector3(0, 0.76f, 0), new Vector3(1.15f, 0.025f, 1.15f), Pal.TableWood);
            B.Prim(PrimitiveType.Cylinder, t, "Stem", new Vector3(0, 0.38f, 0), new Vector3(0.1f, 0.37f, 0.1f), Pal.DarkMetal);
            B.Prim(PrimitiveType.Cylinder, t, "Base", new Vector3(0, 0.02f, 0), new Vector3(0.55f, 0.02f, 0.55f), Pal.DarkMetal);
            B.Collider(t, new Vector3(0, 0.4f, 0), new Vector3(0.95f, 0.8f, 0.95f));
            return t;
        }

        public static Transform RectTable(Vector3 pos, Vector3 size, Material top, Transform parent = null, float yaw = 0)
        {
            var t = B.Group("Table", parent, pos, yaw);
            float h = size.y;
            B.LBox(t, "Top", new Vector3(0, h - 0.025f, 0), new Vector3(size.x, 0.05f, size.z), top);
            float lx = size.x / 2 - 0.06f, lz = size.z / 2 - 0.06f;
            foreach (var sx in new[] { -1, 1 })
                foreach (var sz in new[] { -1, 1 })
                    B.LBox(t, "Leg", new Vector3(sx * lx, (h - 0.05f) / 2, sz * lz), new Vector3(0.06f, h - 0.05f, 0.06f), Pal.ShelfWood);
            B.Collider(t, new Vector3(0, h / 2, 0), new Vector3(size.x, h, size.z));
            return t;
        }

        public static Transform Chair(Vector3 pos, float yaw, Transform parent = null, Material m = null, bool nav = true)
        {
            m = m ?? Pal.TableWood;
            var t = B.Group("Chair", parent, pos, yaw);
            B.LBox(t, "Seat", new Vector3(0, 0.46f, 0), new Vector3(0.44f, 0.05f, 0.44f), m);
            B.LBox(t, "Back", new Vector3(0, 0.75f, -0.2f), new Vector3(0.44f, 0.5f, 0.04f), m);
            foreach (var sx in new[] { -1, 1 })
                foreach (var sz in new[] { -1, 1 })
                    B.LBox(t, "Leg", new Vector3(sx * 0.19f, 0.22f, sz * 0.19f), new Vector3(0.04f, 0.44f, 0.04f), Pal.ShelfWood);
            var c = new GameObject("Collider");
            c.transform.SetParent(t, false);
            c.transform.localPosition = new Vector3(0, 0.5f, 0);
            c.AddComponent<BoxCollider>().size = new Vector3(0.46f, 1.0f, 0.46f);
            if (nav) NavBaker.AddBox(c.transform, new Vector3(0.46f, 1.0f, 0.46f));
            return t;
        }

        public static Transform Plant(Vector3 pos, float scale = 1f, Transform parent = null)
        {
            var t = B.Group("Plant", parent, pos);
            t.localScale = Vector3.one * scale;
            B.Prim(PrimitiveType.Cylinder, t, "Pot", new Vector3(0, 0.22f, 0), new Vector3(0.42f, 0.22f, 0.42f), Pal.Pot);
            B.Prim(PrimitiveType.Cylinder, t, "Soil", new Vector3(0, 0.44f, 0), new Vector3(0.38f, 0.01f, 0.38f), Pal.Soil);
            var rnd = new System.Random((int)(pos.x * 100 + pos.z * 7));
            for (int i = 0; i < 11; i++)
            {
                float a = i * 137.5f + (float)rnd.NextDouble() * 20f;
                float tilt = 20f + (float)rnd.NextDouble() * 40f;
                var rot = Quaternion.Euler(0, a, 0) * Quaternion.Euler(tilt, 0, 0);
                var leaf = B.Prim(PrimitiveType.Sphere, t, "Leaf", new Vector3(0, 0.45f, 0) + rot * new Vector3(0, 0.32f, 0),
                    new Vector3(0.14f, 0.5f, 0.05f), i % 2 == 0 ? Pal.Leaf : Pal.Leaf2, rot);
                leaf.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
            B.Collider(t, new Vector3(0, 0.4f, 0), new Vector3(0.45f, 0.8f, 0.45f));
            return t;
        }

        /// <summary>Pendant lamp hanging from the ceiling with a warm point light. Returns the light.</summary>
        public static Light Pendant(Vector3 pos, float ceilingY, Color color, float intensity, float range, bool shadows, Material shade = null, Transform parent = null)
        {
            var t = B.Group("Pendant", parent, pos);
            float cord = ceilingY - pos.y;
            B.LBox(t, "Cord", new Vector3(0, cord / 2, 0), new Vector3(0.015f, cord, 0.015f), Pal.Black, false, null, 1f, false);
            B.Prim(PrimitiveType.Cylinder, t, "Shade", new Vector3(0, 0.05f, 0), new Vector3(0.4f, 0.08f, 0.4f), shade ?? Pal.LampShade);
            var bulb = B.Prim(PrimitiveType.Sphere, t, "Bulb", new Vector3(0, -0.04f, 0), Vector3.one * 0.12f,
                Mats.Emissive(Color.white, color * 3f), null, false);
            var l = B.PointLight("Light", pos + Vector3.down * 0.15f, color, intensity, range, shadows, t);
            var fl = l.gameObject.AddComponent<FlickerLight>();
            fl.SetBulb(bulb.GetComponent<Renderer>(), color * 3f);
            return l;
        }

        /// <summary>Flush ceiling fixture + light.</summary>
        public static Light CeilingLight(Vector3 pos, Color color, float intensity, float range, bool shadows, Transform parent = null, bool poweredOff = false)
        {
            var t = B.Group("CeilingLight", parent, pos);
            B.LBox(t, "Base", new Vector3(0, -0.03f, 0), new Vector3(0.5f, 0.06f, 0.5f), Pal.DarkMetal);
            var bulb = B.LBox(t, "Diffuser", new Vector3(0, -0.07f, 0), new Vector3(0.42f, 0.03f, 0.42f), Mats.Emissive(Color.white, color * 2.5f), false, null, 1f, false);
            var l = B.PointLight("Light", pos + Vector3.down * 0.3f, color, intensity, range, shadows, t);
            var fl = l.gameObject.AddComponent<FlickerLight>();
            fl.SetBulb(bulb.GetComponent<Renderer>(), color * 2.5f);
            fl.PoweredOff = poweredOff;
            return l;
        }

        public static void Frame(Transform parent, Vector3 pos, Quaternion facing, Vector2 size, Color art)
        {
            var t = B.Group("Picture", parent, pos);
            t.rotation = facing;
            B.LBox(t, "Frame", Vector3.zero, new Vector3(size.x + 0.08f, size.y + 0.08f, 0.04f), Pal.ShelfWood);
            B.LBox(t, "Art", new Vector3(0, 0, -0.022f), new Vector3(size.x, size.y, 0.01f), Mats.Lit(art, 0.2f));
            B.LBox(t, "Blot", new Vector3(size.x * 0.1f, size.y * 0.05f, -0.028f), new Vector3(size.x * 0.4f, size.y * 0.5f, 0.005f), Mats.Lit(art * 0.55f, 0.2f));
        }

        public static Transform Crate(Vector3 pos, float size, float yaw, Transform parent = null)
        {
            var t = B.Group("Crate", parent, pos, yaw);
            B.LBox(t, "Box", new Vector3(0, size / 2, 0), Vector3.one * size, Pal.Crate, false, null, 1f);
            B.LBox(t, "BandA", new Vector3(0, size / 2, 0), new Vector3(size + 0.01f, size * 0.12f, size + 0.01f), Pal.ShelfWood);
            B.LBox(t, "BandB", new Vector3(0, size / 2, 0), new Vector3(size * 0.12f, size + 0.01f, size + 0.01f), Pal.ShelfWood);
            B.Collider(t, new Vector3(0, size / 2, 0), Vector3.one * size);
            return t;
        }

        public static Transform MetalShelf(Vector3 pos, float yaw, float width, Transform parent = null, int seed = 0)
        {
            var t = B.Group("MetalShelf", parent, pos, yaw);
            float d = 0.5f, h = 2.0f;
            foreach (var sx in new[] { -1, 1 })
                foreach (var sz in new[] { -1, 1 })
                    B.LBox(t, "Post", new Vector3(sx * (width / 2 - 0.02f), h / 2, sz * (d / 2 - 0.02f)), new Vector3(0.04f, h, 0.04f), Pal.Metal);
            var rnd = new System.Random(seed);
            for (int i = 0; i < 4; i++)
            {
                float y = 0.15f + i * 0.6f;
                B.LBox(t, "Board", new Vector3(0, y, 0), new Vector3(width, 0.03f, d), Pal.Metal);
                float x = -width / 2 + 0.1f;
                while (x < width / 2 - 0.3f)
                {
                    float bw = 0.2f + (float)rnd.NextDouble() * 0.3f;
                    float bh = 0.15f + (float)rnd.NextDouble() * 0.3f;
                    if (rnd.NextDouble() < 0.75)
                        B.LBox(t, "Box", new Vector3(x + bw / 2, y + 0.015f + bh / 2, 0), new Vector3(bw, bh, d * 0.8f),
                            rnd.NextDouble() < 0.5 ? Pal.Crate : Pal.Paper);
                    x += bw + 0.05f;
                }
            }
            B.Collider(t, new Vector3(0, h / 2, 0), new Vector3(width, h, d));
            return t;
        }

        // ------------------------------------------------------------------ bookshelves

        /// <summary>
        /// Wooden bookshelf filled with books (combined into a few meshes per shelf). Front faces local -Z.
        /// Reserved row intervals are left empty so special (interactive) books can be inserted.
        /// </summary>
        public static ShelfBuild Bookshelf(Transform parent, Vector3 localPos, float yaw, float width, float height, int rows,
            int seed, bool nav, List<Reserve> reserved = null, float messy = 0.06f)
        {
            var t = new GameObject("Bookshelf").transform;
            t.SetParent(parent, false);
            t.localPosition = localPos;
            t.localRotation = Quaternion.Euler(0, yaw, 0);
            float d = 0.4f, side = 0.04f;
            var sb = new ShelfBuild { Root = t, Width = width, Height = height, Depth = d };

            // carcass (each part has its own collider so books in front of the back panel stay raycastable)
            B.LBox(t, "SideL", new Vector3(-width / 2 + side / 2, height / 2, 0), new Vector3(side, height, d), Pal.ShelfWood, true);
            B.LBox(t, "SideR", new Vector3(width / 2 - side / 2, height / 2, 0), new Vector3(side, height, d), Pal.ShelfWood, true);
            B.LBox(t, "Back", new Vector3(0, height / 2, d / 2 - 0.01f), new Vector3(width, height, 0.02f), Pal.ShelfWood, true);
            B.LBox(t, "Top", new Vector3(0, height - 0.02f, 0), new Vector3(width, 0.04f, d), Pal.ShelfWood, true);
            B.LBox(t, "Plinth", new Vector3(0, 0.05f, -0.01f), new Vector3(width - 0.02f, 0.1f, d - 0.02f), Pal.ShelfWood, true);
            B.LBox(t, "Crown", new Vector3(0, height + 0.03f, -0.02f), new Vector3(width + 0.06f, 0.06f, d + 0.04f), Pal.ShelfWood);

            float usable = height - 0.14f;
            float rowH = usable / rows;
            sb.RowHeight = rowH;
            sb.RowY = new float[rows];
            for (int r = 0; r < rows; r++)
            {
                float y = 0.1f + r * rowH;
                sb.RowY[r] = y;
                if (r > 0) B.LBox(t, "Board", new Vector3(0, y - 0.01f, 0), new Vector3(width - side * 2, 0.02f, d - 0.02f), Pal.ShelfWood, true);
            }

            // books
            var rnd = new System.Random(seed);
            var groups = new List<CombineInstance>[Pal.Books.Length + 1];
            for (int i = 0; i < groups.Length; i++) groups[i] = new List<CombineInstance>();
            float inner = width / 2 - side - 0.01f;
            for (int r = 0; r < rows; r++)
            {
                float x = -inner;
                float y = sb.RowY[r];
                float maxH = rowH - 0.05f;
                while (x < inner - 0.03f)
                {
                    if (rnd.NextDouble() < 0.04) { x += 0.08f + (float)rnd.NextDouble() * 0.15f; continue; } // gaps
                    float bw = 0.025f + (float)rnd.NextDouble() * 0.045f;
                    if (x + bw > inner) break;
                    bool skip = false;
                    if (reserved != null)
                        foreach (var rs in reserved)
                            if (rs.Row == r && x + bw > rs.X0 && x < rs.X1) { skip = true; x = rs.X1 + 0.002f; break; }
                    if (skip) continue;
                    float bh = Mathf.Min(maxH, 0.17f + (float)rnd.NextDouble() * 0.15f);
                    float bd = 0.15f + (float)rnd.NextDouble() * 0.08f;
                    float tilt = rnd.NextDouble() < messy ? (float)(rnd.NextDouble() * 18 - 9) : 0f;
                    float zFront = -d / 2 + 0.02f + (rnd.NextDouble() < messy ? -0.03f : 0f);
                    var pos = new Vector3(x + bw / 2, y + bh / 2, zFront + bd / 2);
                    var m = Matrix4x4.TRS(pos, Quaternion.Euler(0, 0, tilt), new Vector3(bw, bh, bd));
                    int ci = rnd.Next(Pal.Books.Length);
                    groups[ci].Add(new CombineInstance { mesh = UnitCube, transform = m });
                    if (rnd.NextDouble() < 0.22)
                    {
                        // gold band on the spine
                        var bm = Matrix4x4.TRS(pos + new Vector3(0, bh * 0.28f, -bd / 2 - 0.002f), Quaternion.Euler(0, 0, tilt), new Vector3(bw * 1.02f, 0.012f, 0.004f));
                        groups[Pal.Books.Length].Add(new CombineInstance { mesh = UnitCube, transform = bm });
                    }
                    x += bw + 0.002f;
                }
            }
            for (int i = 0; i < groups.Length; i++)
            {
                if (groups[i].Count == 0) continue;
                var mesh = new Mesh { indexFormat = IndexFormat.UInt32, name = "Books" };
                mesh.CombineMeshes(groups[i].ToArray(), true, true);
                var go = new GameObject("Books_" + i);
                go.transform.SetParent(t, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = i < Pal.Books.Length ? Pal.Books[i] : Pal.BookGold;
                mr.shadowCastingMode = ShadowCastingMode.Off;
            }

            if (nav)
            {
                var c = new GameObject("NavFootprint");
                c.transform.SetParent(t, false);
                c.transform.localPosition = new Vector3(0, height / 2, 0);
                NavBaker.AddBox(c.transform, new Vector3(width, height, d));
            }
            return sb;
        }

        /// <summary>An individual interactive book standing in a reserved slot of a shelf. Spine (front) faces local -Z.</summary>
        public static BookInteractable Book(ShelfBuild sb, int row, float xCenter, float w, float h, Material cover,
            Symbol mark, string title, bool correct, float protrude = 0f, Color? symbolColor = null)
        {
            float d = 0.2f;
            var go = new GameObject("Book_" + title);
            go.transform.SetParent(sb.Root, false);
            go.transform.localPosition = new Vector3(xCenter, sb.RowY[row] + h / 2, -sb.Depth / 2 + 0.02f + d / 2 - protrude);
            go.AddComponent<MeshFilter>().sharedMesh = MeshGen.Box(new Vector3(w, h, d), 1f);
            go.AddComponent<MeshRenderer>().sharedMaterial = cover;
            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(w + 0.02f, h, d);
            B.LBox(go.transform, "BandTop", new Vector3(0, h * 0.38f, -d / 2 - 0.002f), new Vector3(w * 1.02f, 0.014f, 0.004f), Pal.BookGold);
            B.LBox(go.transform, "BandBottom", new Vector3(0, -h * 0.38f, -d / 2 - 0.002f), new Vector3(w * 1.02f, 0.014f, 0.004f), Pal.BookGold);
            if (mark != Symbol.None)
            {
                var c = Mats.GetColor(cover);
                var tex = Tex.SymbolTex(mark, symbolColor ?? new Color(0.95f, 0.8f, 0.35f), c, 64);
                var sm = Mats.Lit(Color.white, 0.4f, 0, tex);
                float s = Mathf.Min(w * 0.92f, 0.08f);
                B.Quad(go.transform, "Symbol", new Vector3(0, h * 0.12f, -d / 2 - 0.004f), s, s, sm);
            }
            var b = go.AddComponent<BookInteractable>();
            b.Title = title;
            b.Mark = mark;
            b.IsCorrect = correct;
            return b;
        }
    }
}
