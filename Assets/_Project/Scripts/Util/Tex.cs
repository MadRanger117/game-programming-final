using System.Collections.Generic;
using UnityEngine;

namespace ZombieEscape
{
    public enum Symbol { None, Cup, Crescent, Key, Star, Eye, Sun, Spiral, Triangle, Bulb, Book, Gear, Bolt }

    /// <summary>
    /// Procedural textures (temporary art until real textures are added): wood, concrete, wallpaper,
    /// tiles, clock face, and the puzzle symbols. Symbols are distinct shapes, not just colours,
    /// so they stay readable for players with colour-vision differences.
    /// </summary>
    public static class Tex
    {
        static readonly Dictionary<string, Texture2D> cache = new Dictionary<string, Texture2D>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { cache.Clear(); }

        static Texture2D New(int w, int h, bool repeat = true)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, true)
            {
                wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 4
            };
            return t;
        }

        static float Fbm(float x, float y, int oct)
        {
            float a = 0.5f, f = 1f, s = 0f, n = 0f;
            for (int i = 0; i < oct; i++) { s += a * Mathf.PerlinNoise(x * f, y * f); n += a; a *= 0.5f; f *= 2.03f; }
            return s / n;
        }

        /// <summary>Greyscale-ish plank texture; tinted by the material colour. 512px covers 2m with uvScale 0.5.</summary>
        public static Texture2D Wood(int seed = 1)
        {
            string key = "wood" + seed;
            if (cache.TryGetValue(key, out var c)) return c;
            const int S = 512;
            var t = New(S, S);
            var px = new Color[S * S];
            var rnd = new System.Random(seed);
            const int plankH = 64;
            int rows = S / plankH;
            var offsets = new int[rows];
            var tones = new float[rows * 4];
            for (int r = 0; r < rows; r++) offsets[r] = rnd.Next(0, S);
            for (int i = 0; i < tones.Length; i++) tones[i] = 0.78f + (float)rnd.NextDouble() * 0.22f;
            for (int y = 0; y < S; y++)
            {
                int row = y / plankH;
                int yIn = y % plankH;
                for (int x = 0; x < S; x++)
                {
                    int xs = (x + offsets[row]) % S;
                    int seg = xs / (S / 2);
                    int xIn = xs % (S / 2);
                    float tone = tones[row * 4 + seg];
                    float grain = Mathf.PerlinNoise(xs * 0.012f + row * 7.3f, yIn * 0.22f + seed);
                    float fine = Mathf.PerlinNoise(xs * 0.08f, y * 0.9f + seed * 3f);
                    float v = tone * (0.82f + 0.18f * grain) * (0.94f + 0.06f * fine);
                    if (yIn < 2 || xIn < 2) v *= 0.45f; // gaps between planks
                    px[y * S + x] = new Color(v, v * 0.97f, v * 0.94f, 1f);
                }
            }
            t.SetPixels(px); t.Apply(true);
            cache[key] = t;
            return t;
        }

        public static Texture2D Concrete(int seed = 3)
        {
            string key = "concrete" + seed;
            if (cache.TryGetValue(key, out var c)) return c;
            const int S = 256;
            var t = New(S, S);
            var px = new Color[S * S];
            var rnd = new System.Random(seed);
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float v = 0.72f + 0.28f * Fbm(x * 0.03f + seed, y * 0.03f, 5);
                    if (rnd.NextDouble() < 0.01) v *= 0.75f;
                    float stain = Mathf.PerlinNoise(x * 0.008f + 50, y * 0.008f);
                    if (stain > 0.62f) v *= 0.85f;
                    px[y * S + x] = new Color(v, v, v * 0.98f, 1);
                }
            t.SetPixels(px); t.Apply(true);
            cache[key] = t;
            return t;
        }

        public static Texture2D Wallpaper()
        {
            if (cache.TryGetValue("wallpaper", out var c)) return c;
            const int S = 128;
            var t = New(S, S);
            var px = new Color[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float stripe = (x % 32) < 3 ? 0.9f : 1f;
                    float dx = (x % 32) - 16, dy = (y % 32) - 16;
                    float dot = (dx * dx + dy * dy) < 9 ? 0.93f : 1f;
                    float n = 0.96f + 0.04f * Mathf.PerlinNoise(x * 0.1f, y * 0.1f);
                    float v = stripe * dot * n;
                    px[y * S + x] = new Color(v, v, v, 1);
                }
            t.SetPixels(px); t.Apply(true);
            cache["wallpaper"] = t;
            return t;
        }

        public static Texture2D Tiles()
        {
            if (cache.TryGetValue("tiles", out var c)) return c;
            const int S = 256;
            var t = New(S, S);
            var px = new Color[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    bool grout = (x % 64) < 3 || (y % 64) < 3;
                    float v = grout ? 0.45f : 0.8f + 0.2f * Fbm(x * 0.05f, y * 0.05f, 3);
                    px[y * S + x] = new Color(v, v, v, 1);
                }
            t.SetPixels(px); t.Apply(true);
            cache["tiles"] = t;
            return t;
        }

        public static Texture2D HazardStripes()
        {
            if (cache.TryGetValue("hazard", out var c)) return c;
            const int S = 64;
            var t = New(S, S);
            var px = new Color[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    bool yellow = ((x + y) / 16) % 2 == 0;
                    px[y * S + x] = yellow ? new Color(0.9f, 0.75f, 0.1f) : new Color(0.08f, 0.08f, 0.08f);
                }
            t.SetPixels(px); t.Apply(true);
            cache["hazard"] = t;
            return t;
        }

        public static Texture2D ClockFace()
        {
            if (cache.TryGetValue("clock", out var c)) return c;
            const int S = 256;
            var t = New(S, S, false);
            var px = new Color[S * S];
            var face = new Color(0.93f, 0.9f, 0.82f);
            var ink = new Color(0.1f, 0.08f, 0.07f);
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float u = (x + 0.5f) / S * 2 - 1, v = (y + 0.5f) / S * 2 - 1;
                    float r = Mathf.Sqrt(u * u + v * v);
                    Color col = face;
                    if (r > 0.92f) col = new Color(0.25f, 0.15f, 0.08f);
                    else
                    {
                        float a = Mathf.Atan2(u, v) / (Mathf.PI * 2f) * 12f;
                        float frac = Mathf.Abs(a - Mathf.Round(a));
                        if (r > 0.72f && r < 0.86f && frac < 0.06f) col = ink;
                        float a60 = Mathf.Atan2(u, v) / (Mathf.PI * 2f) * 60f;
                        if (r > 0.82f && r < 0.86f && Mathf.Abs(a60 - Mathf.Round(a60)) < 0.12f) col = ink;
                    }
                    px[y * S + x] = col;
                }
            t.SetPixels(px); t.Apply(true);
            cache["clock"] = t;
            return t;
        }

        /// <summary>The clock face with small symbols painted just inside the hour ring (hour 12 = top).</summary>
        public static Texture2D ClockFaceMarked(Symbol[] symbols, int[] hours)
        {
            string key = "clockm";
            for (int i = 0; i < symbols.Length; i++) key += "_" + symbols[i] + hours[i];
            if (cache.TryGetValue(key, out var c)) return c;
            var baseTex = ClockFace();
            const int S = 256;
            var t = New(S, S, false);
            var px = baseTex.GetPixels(0);
            var ink = new Color(0.32f, 0.08f, 0.06f);
            for (int k = 0; k < symbols.Length; k++)
            {
                float ang = hours[k] / 12f * Mathf.PI * 2f;
                float cx = 0.5f + Mathf.Sin(ang) * 0.29f, cy = 0.5f + Mathf.Cos(ang) * 0.29f;
                const float half = 0.085f;
                for (int y = 0; y < S; y++)
                    for (int x = 0; x < S; x++)
                    {
                        float u = ((x + 0.5f) / S - cx) / half, v = ((y + 0.5f) / S - cy) / half;
                        if (Mathf.Abs(u) > 1 || Mathf.Abs(v) > 1) continue;
                        if (Inside(symbols[k], u * 1.05f, v * 1.05f)) px[y * S + x] = ink;
                    }
            }
            t.SetPixels(px); t.Apply(true);
            cache[key] = t;
            return t;
        }

        /// <summary>A child's crayon drawing: a wobbly clock whose thin hand points at a spiral (8 o'clock).</summary>
        public static Texture2D ChildDrawing()
        {
            if (cache.TryGetValue("childdrawing", out var c)) return c;
            const int W = 192, Hh = 240;
            var t = New(W, Hh, false);
            var px = new Color[W * Hh];
            var paper = new Color(0.95f, 0.93f, 0.86f);
            var blue = new Color(0.18f, 0.3f, 0.75f);
            var red = new Color(0.8f, 0.15f, 0.12f);
            var green = new Color(0.2f, 0.55f, 0.25f);
            for (int i = 0; i < px.Length; i++) px[i] = paper;
            float cx = 96, cy = 132, R = 70;
            for (int y = 0; y < Hh; y++)
                for (int x = 0; x < W; x++)
                {
                    float dx = x - cx, dy = y - cy;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Atan2(dy, dx);
                    float wob = 3f * Mathf.Sin(a * 5f) + 2f * Mathf.Sin(a * 11f + 1f);
                    if (Mathf.Abs(r - (R + wob)) < 3.2f) px[y * W + x] = blue;            // the clock
                    // little ticks
                    float h12 = (Mathf.Atan2(dx, dy) / (Mathf.PI * 2f)) * 12f;
                    if (r > R - 14 && r < R - 6 && Mathf.Abs(h12 - Mathf.Round(h12)) < 0.05f) px[y * W + x] = blue;
                    // the thin hand towards 8 o'clock (240 degrees clockwise from 12)
                    float ang = 8f / 12f * Mathf.PI * 2f;
                    Vector2 dir = new Vector2(Mathf.Sin(ang), Mathf.Cos(ang));
                    float along = dx * dir.x + dy * dir.y, perp = Mathf.Abs(-dx * dir.y + dy * dir.x);
                    if (along > -4 && along < R - 24 && perp < 1.6f) px[y * W + x] = red;
                    // spiral at 8 o'clock, just outside the ring
                    float sx = cx + dir.x * (R + 2) , sy = cy + dir.y * (R + 2);
                    float u = (x - sx) / 22f, v = (y - sy) / 22f;
                    if (Mathf.Abs(u) < 1 && Mathf.Abs(v) < 1 && Inside(Symbol.Spiral, u, v)) px[y * W + x] = red;
                    // grass and a sun in the corner, as children draw
                    if (y < 22 && Mathf.Abs(Mathf.Sin(x * 0.6f)) * 14f > y - 6) px[y * W + x] = green;
                    if (Mathf.Sqrt((x - 165) * (x - 165) + (y - 215) * (y - 215)) < 13) px[y * W + x] = new Color(0.95f, 0.75f, 0.15f);
                }
            t.SetPixels(px); t.Apply(true);
            cache["childdrawing"] = t;
            return t;
        }

        // ---------------------------------------------------------------- seven-segment digits

        // segments a..g for 0-9
        static readonly int[] SegMask = { 0x3F, 0x06, 0x5B, 0x4F, 0x66, 0x6D, 0x7D, 0x07, 0x7F, 0x6F };

        /// <summary>Renders digits, '.', ':' and '-' as a seven-segment display (cached). ' ' is blank.</summary>
        public static Texture2D SevenSeg(string text, Color fg, Color bg, int cellW = 32, int h = 56)
        {
            string key = $"seg_{text}_{ColorUtility.ToHtmlStringRGBA(fg)}_{ColorUtility.ToHtmlStringRGBA(bg)}_{cellW}_{h}";
            if (cache.TryGetValue(key, out var c)) return c;
            int w = 0;
            foreach (char ch in text) w += (ch == '.' || ch == ':') ? cellW / 3 : cellW;
            w = Mathf.Max(w, 4);
            var t = New(w, h, false);
            var px = new Color[w * h];
            for (int i = 0; i < px.Length; i++) px[i] = bg;
            int ox = 0;
            float th = Mathf.Max(2f, cellW * 0.14f);
            foreach (char ch in text)
            {
                if (ch == '.' || ch == ':')
                {
                    int cw = cellW / 3;
                    float cx = ox + cw * 0.5f;
                    for (int y = 0; y < h; y++)
                        for (int x = ox; x < ox + cw; x++)
                        {
                            float dx = x + 0.5f - cx;
                            bool dot = ch == '.'
                                ? (dx * dx + (y + 0.5f - h * 0.12f) * (y + 0.5f - h * 0.12f) < th * th * 0.5f)
                                : (dx * dx + (y + 0.5f - h * 0.32f) * (y + 0.5f - h * 0.32f) < th * th * 0.5f) || (dx * dx + (y + 0.5f - h * 0.68f) * (y + 0.5f - h * 0.68f) < th * th * 0.5f);
                            if (dot) px[y * w + x] = fg;
                        }
                    ox += cw;
                    continue;
                }
                int mask = ch >= '0' && ch <= '9' ? SegMask[ch - '0'] : (ch == '-' ? 0x40 : 0);
                float l = ox + cellW * 0.18f, r = ox + cellW * 0.82f, top = h * 0.9f, mid = h * 0.5f, bot = h * 0.1f;
                for (int y = 0; y < h; y++)
                    for (int x = ox; x < ox + cellW; x++)
                    {
                        float fx = x + 0.5f, fy = y + 0.5f;
                        bool on = false;
                        bool H(float yy) => Mathf.Abs(fy - yy) < th * 0.5f && fx > l + th * 0.3f && fx < r - th * 0.3f;
                        bool V(float xx, float y0, float y1) => Mathf.Abs(fx - xx) < th * 0.5f && fy > y0 + th * 0.3f && fy < y1 - th * 0.3f;
                        if ((mask & 0x01) != 0 && H(top)) on = true;              // a
                        if ((mask & 0x02) != 0 && V(r, mid, top)) on = true;      // b
                        if ((mask & 0x04) != 0 && V(r, bot, mid)) on = true;      // c
                        if ((mask & 0x08) != 0 && H(bot)) on = true;              // d
                        if ((mask & 0x10) != 0 && V(l, bot, mid)) on = true;      // e
                        if ((mask & 0x20) != 0 && V(l, mid, top)) on = true;      // f
                        if ((mask & 0x40) != 0 && H(mid)) on = true;              // g
                        if (on) px[y * w + x] = fg;
                    }
                ox += cellW;
            }
            t.SetPixels(px); t.Apply(true);
            cache[key] = t;
            return t;
        }

        // ---------------------------------------------------------------- symbols

        public static string SymbolName(Symbol s)
        {
            switch (s)
            {
                case Symbol.Cup: return "coffee cup";
                case Symbol.Crescent: return "crescent moon";
                case Symbol.Key: return "key";
                case Symbol.Star: return "star";
                case Symbol.Eye: return "eye";
                case Symbol.Sun: return "sun";
                case Symbol.Spiral: return "spiral";
                case Symbol.Triangle: return "triangle";
                case Symbol.Bulb: return "lightbulb";
                case Symbol.Book: return "open book";
                case Symbol.Gear: return "gear";
                case Symbol.Bolt: return "lightning bolt";
                default: return "";
            }
        }

        public static Texture2D SymbolTex(Symbol s, Color fg, Color bg, int size = 128)
        {
            string key = $"sym_{s}_{ColorUtility.ToHtmlStringRGBA(fg)}_{ColorUtility.ToHtmlStringRGBA(bg)}_{size}";
            if (cache.TryGetValue(key, out var c)) return c;
            var t = New(size, size, false);
            var px = new Color[size * size];
            const int SS = 3;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    int hits = 0;
                    for (int sy = 0; sy < SS; sy++)
                        for (int sx = 0; sx < SS; sx++)
                        {
                            float u = (x + (sx + 0.5f) / SS) / size * 2f - 1f;
                            float v = (y + (sy + 0.5f) / SS) / size * 2f - 1f;
                            if (Inside(s, u * 1.08f, v * 1.08f)) hits++;
                        }
                    float a = hits / (float)(SS * SS);
                    px[y * size + x] = Color.Lerp(bg, fg, a);
                }
            t.SetPixels(px); t.Apply(true);
            cache[key] = t;
            return t;
        }

        static bool Circ(float x, float y, float cx, float cy, float r) { float dx = x - cx, dy = y - cy; return dx * dx + dy * dy < r * r; }
        static bool Ring(float x, float y, float cx, float cy, float r0, float r1) { float dx = x - cx, dy = y - cy; float d = dx * dx + dy * dy; return d < r1 * r1 && d > r0 * r0; }
        static bool Rect(float x, float y, float x0, float x1, float y0, float y1) => x > x0 && x < x1 && y > y0 && y < y1;

        static bool InPoly(float x, float y, Vector2[] p)
        {
            bool inside = false;
            for (int i = 0, j = p.Length - 1; i < p.Length; j = i++)
            {
                if (((p[i].y > y) != (p[j].y > y)) && (x < (p[j].x - p[i].x) * (y - p[i].y) / (p[j].y - p[i].y) + p[i].x))
                    inside = !inside;
            }
            return inside;
        }

        static Vector2[] starPoly, triPoly, boltPoly, bookL, bookR;

        static bool Inside(Symbol s, float x, float y)
        {
            switch (s)
            {
                case Symbol.Crescent:
                    return Circ(x, y, -0.05f, 0, 0.78f) && !Circ(x, y, 0.3f, 0.18f, 0.64f);
                case Symbol.Cup:
                {
                    bool body = Rect(x, y, -0.55f, 0.3f, -0.2f, 0.3f) || (y <= -0.2f && Circ((x + 0.125f) / 0.425f, (y + 0.2f) / 0.28f, 0, 0, 1f));
                    bool handle = x > 0.25f && Ring(x, y, 0.36f, 0.05f, 0.1f, 0.22f);
                    bool saucer = Circ((x + 0.12f) / 0.72f, (y + 0.56f) / 0.1f, 0, 0, 1f);
                    bool steam = (y > 0.42f && y < 0.88f) &&
                                 (Mathf.Abs(x - (-0.32f + 0.07f * Mathf.Sin(y * 14f))) < 0.045f ||
                                  Mathf.Abs(x - (0.0f + 0.07f * Mathf.Sin(y * 14f + 1.6f))) < 0.045f);
                    return body || handle || saucer || steam;
                }
                case Symbol.Key:
                    return Ring(x, y, -0.5f, 0, 0.12f, 0.3f) || Rect(x, y, -0.22f, 0.8f, -0.075f, 0.075f)
                           || Rect(x, y, 0.45f, 0.56f, -0.32f, 0f) || Rect(x, y, 0.65f, 0.76f, -0.25f, 0f);
                case Symbol.Star:
                    if (starPoly == null)
                    {
                        starPoly = new Vector2[10];
                        for (int i = 0; i < 10; i++)
                        {
                            float a = Mathf.PI / 2f + i * Mathf.PI / 5f;
                            float r = i % 2 == 0 ? 0.85f : 0.36f;
                            starPoly[i] = new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r - 0.05f);
                        }
                    }
                    return InPoly(x, y, starPoly);
                case Symbol.Eye:
                {
                    bool outer = Circ(x, y, 0, -0.62f, 1.0f) && Circ(x, y, 0, 0.62f, 1.0f);
                    bool inner = Circ(x, y, 0, -0.62f, 0.88f) && Circ(x, y, 0, 0.62f, 0.88f);
                    return (outer && !inner) || Circ(x, y, 0, 0, 0.22f);
                }
                case Symbol.Sun:
                {
                    if (Circ(x, y, 0, 0, 0.32f)) return true;
                    float r = Mathf.Sqrt(x * x + y * y);
                    if (r < 0.45f || r > 0.85f) return false;
                    float a = Mathf.Atan2(y, x) / (Mathf.PI * 2f) * 8f;
                    return Mathf.Abs(a - Mathf.Round(a)) * (Mathf.PI * 2f / 8f) * r < 0.07f;
                }
                case Symbol.Spiral:
                {
                    float r = Mathf.Sqrt(x * x + y * y);
                    if (r > 0.85f) return false;
                    float th = Mathf.Atan2(y, x) / (Mathf.PI * 2f);
                    const float spacing = 0.22f;
                    float k = r / spacing - th;
                    return Mathf.Abs(k - Mathf.Round(k)) * spacing < 0.045f;
                }
                case Symbol.Bulb:
                {
                    bool glass = Circ(x, y, 0, 0.18f, 0.5f) || (Rect(x, y, -0.26f, 0.26f, -0.38f, 0.05f) && Circ(x / 0.9f, y + 0.05f, 0, 0, 0.62f));
                    bool inner = Circ(x, y, 0, 0.18f, 0.36f);
                    bool filament = Mathf.Abs(y - (0.15f + 0.08f * Mathf.Sin(x * 22f))) < 0.04f && Mathf.Abs(x) < 0.2f;
                    bool cap = Rect(x, y, -0.22f, 0.22f, -0.72f, -0.42f) && !(Mathf.Abs(y + 0.52f) < 0.025f || Mathf.Abs(y + 0.62f) < 0.025f);
                    return (glass && !inner) || filament || cap;
                }
                case Symbol.Book:
                    if (bookL == null)
                    {
                        bookL = new[] { new Vector2(-0.82f, 0.48f), new Vector2(-0.05f, 0.38f), new Vector2(-0.05f, -0.52f), new Vector2(-0.82f, -0.42f) };
                        bookR = new[] { new Vector2(0.05f, 0.38f), new Vector2(0.82f, 0.48f), new Vector2(0.82f, -0.42f), new Vector2(0.05f, -0.52f) };
                    }
                    if (InPoly(x, y, bookL) || InPoly(x, y, bookR))
                    {
                        // ruled lines on the pages
                        float ly = y - (Mathf.Abs(x) * 0.13f);
                        bool line = Mathf.Abs(x) > 0.18f && Mathf.Abs(x) < 0.7f && ly > -0.3f && ly < 0.3f && Mathf.Abs(ly * 8f - Mathf.Round(ly * 8f)) < 0.14f;
                        return !line;
                    }
                    return false;
                case Symbol.Gear:
                {
                    float r = Mathf.Sqrt(x * x + y * y);
                    if (r < 0.2f) return false;
                    if (r < 0.6f) return true;
                    if (r > 0.82f) return false;
                    float a = Mathf.Atan2(y, x) / (Mathf.PI * 2f) * 8f;
                    return Mathf.Abs(a - Mathf.Round(a)) < 0.2f;
                }
                case Symbol.Bolt:
                    if (boltPoly == null)
                        boltPoly = new[] { new Vector2(0.18f, 0.88f), new Vector2(-0.5f, -0.05f), new Vector2(-0.02f, -0.05f), new Vector2(-0.22f, -0.88f), new Vector2(0.52f, 0.12f), new Vector2(0.06f, 0.12f), new Vector2(0.3f, 0.88f) };
                    return InPoly(x, y, boltPoly);
                case Symbol.Triangle:
                    if (triPoly == null) triPoly = new[] { new Vector2(0, 0.78f), new Vector2(0.75f, -0.6f), new Vector2(-0.75f, -0.6f) };
                    return InPoly(x, y, triPoly) && !(InPoly(x / 0.62f, (y + 0.1f) / 0.62f, triPoly));
                default:
                    return false;
            }
        }
    }
}
