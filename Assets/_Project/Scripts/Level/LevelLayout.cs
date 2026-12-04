using UnityEngine;

namespace ZombieEscape
{
    /// <summary>
    /// Shared dimensions of the building, in metres. +X = east, +Z = north.
    /// Study café (bottom) - T-shaped hallway - Bookstore (top) - Underground bunker (behind the bookstore's north wall).
    /// </summary>
    public static class LevelLayout
    {
        public const float WallHeight = 3.2f;
        public const float WallThickness = 0.25f;

        // Study café
        public const float CafeX0 = 0f, CafeX1 = 20f, CafeZ0 = 0f, CafeZ1 = 12f;
        // Hallway: horizontal arm + west arm running north beside the bookstore
        public const float HallZ0 = 12f, HallZ1 = 15.5f, HallWestX1 = 3.5f, HallNorthZ = 26f;
        // Bookstore
        public const float BookX0 = 3.5f, BookX1 = 20f, BookZ0 = 15.5f, BookZ1 = 26f;

        public const float CafeDoorX = 1.75f;      // door 2: café <-> left side of hallway (wall z = 12)
        public const float BookDoorX = 11.75f;     // door 1: hallway <-> bookstore (wall z = 15.5)
        public const float WindowZ = 21f;          // the bookstore window in its west wall (x = 3.5)
        public const float SecretX0 = 15.55f, SecretX1 = 16.95f; // secret bookshelf opening (north wall)

        // Stairwell and bunker
        public const float StairX0 = 15.45f, StairX1 = 17.05f, StairTopZ = 27f, StairBottomZ = 33f;
        public const float BunkerY = -4f, BunkerCeiling = -0.8f;
        public const float BunkerX0 = 9f, BunkerX1 = 23f, BunkerZ0 = 34f, BunkerZ1 = 46f;
        public const float ExitZ1 = 53f;
        // the memory room behind the blast-door corridor, then the white corridor to the ending
        public const float MemX0 = 12f, MemX1 = 20.5f, MemZ0 = 53f, MemZ1 = 60.5f, MemCeiling = -1.2f;
        public const float WhiteZ1 = 67f;

        public static float StairCenterX => (StairX0 + StairX1) * 0.5f;

        public static Area AreaAt(Vector3 p)
        {
            if (p.y < -1.5f)
            {
                if (p.z > MemZ0 + 0.3f) return Area.Memory;
                if (p.z > BunkerZ1 + 0.1f) return Area.Exit;
                if (p.z >= BunkerZ0) return Area.Bunker;
                return Area.Stairs;
            }
            if (p.z > BookZ1 + 0.1f)
                return (p.x > StairX0 - 0.5f && p.x < StairX1 + 0.5f) ? Area.Stairs : Area.Hallway;
            if (p.z < CafeZ1) return Area.Cafe;
            if (p.z < HallZ1) return Area.Hallway;
            if (p.x < HallWestX1) return Area.Hallway;
            return Area.Bookstore;
        }
    }
}
