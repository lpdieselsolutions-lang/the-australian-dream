using System.Collections.Generic;
using UnityEngine;

namespace AD
{
    /// Look of each place: background picture, sky colour and the colours used to paint
    /// the ground and platform tiles in pixel-art style.
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public partial class Theme
    {
        public string background;     // Resources/Backgrounds/<name>
        public string fallback;       // used while the background picture doesn't exist yet
        public float bgGround;        // how far up the picture (0..1) its street level sits
        public Color sky;
        public Color top, topLight, topDark;   // walking surface
        public Color body, bodyLight, bodyDark; // the ground underneath
        public Color plank, plankDark;          // floating platforms
        public bool bricks;                     // draw brick pattern in the body
        public string terrain;                  // Resources/Terrain/<name>: painted ground strip (3 tiles tall)

        static Dictionary<string, Theme> _all;

        public static Theme Get(string id)
        {
            if (_all == null) Build();
            return _all.TryGetValue(id ?? "", out var t) ? t : _all["nl"];
        }

        static Color C(string hex) { ColorUtility.TryParseHtmlString(hex, out var c); return c; }

        static void Build()
        {
            _all = new Dictionary<string, Theme>
            {
                ["nl"] = new Theme
                {
                    terrain = "cobble", background = "bg_nl", bgGround = 0.20f, sky = C("#8e9fa6"),
                    top = C("#8a8478"), topLight = C("#b0a998"), topDark = C("#5e584f"),
                    body = C("#6b3f2e"), bodyLight = C("#8a5440"), bodyDark = C("#3e2419"),
                    plank = C("#8d5a3b"), plankDark = C("#4a2d1c"), bricks = true
                },
                ["vietnam"] = new Theme
                {
                    terrain = "grass", background = "bg_vietnam", bgGround = 0.12f, sky = C("#e8b77d"),
                    top = C("#d9a066"), topLight = C("#f0c48a"), topDark = C("#a86b3c"),
                    body = C("#9c5a33"), bodyLight = C("#b8714a"), bodyDark = C("#5c321b"),
                    plank = C("#b5833f"), plankDark = C("#6b4520"), bricks = false
                },
                ["hcmc"] = new Theme
                {
                    terrain = "terracotta", background = "bg_hcmc", fallback = "bg_vietnam", bgGround = 0.12f, sky = C("#f2c58a"),
                    top = C("#8f8a80"), topLight = C("#b3ada0"), topDark = C("#5f5b54"),
                    body = C("#7a5a45"), bodyLight = C("#94705a"), bodyDark = C("#4a3426"),
                    plank = C("#b5833f"), plankDark = C("#6b4520"), bricks = true
                },
                ["muine"] = new Theme
                {
                    terrain = "redsand", background = "bg_muine", fallback = "bg_vietnam", bgGround = 0.18f, sky = C("#9fd8ee"),
                    top = C("#d9773f"), topLight = C("#f0965a"), topDark = C("#a3532a"),
                    body = C("#b8602f"), bodyLight = C("#cf7845"), bodyDark = C("#7a3d1c"),
                    plank = C("#c9a46a"), plankDark = C("#7a5a30"), bricks = false
                },
                ["north"] = new Theme
                {
                    terrain = "grass", background = "bg_north", fallback = "bg_vietnam", bgGround = 0.12f, sky = C("#a9bcc4"),
                    top = C("#5f9e4a"), topLight = C("#86c264"), topDark = C("#3b6b2c"),
                    body = C("#6b5546"), bodyLight = C("#86705e"), bodyDark = C("#3e3128"),
                    plank = C("#8d6a43"), plankDark = C("#4f3a22"), bricks = false
                },
                ["bondi"] = new Theme
                {
                    terrain = "beach", background = "bg_bondi", fallback = "bg_suburb", bgGround = 0.18f, sky = C("#8fd3f4"),
                    top = C("#e8cf8f"), topLight = C("#f7e3ad"), topDark = C("#b89c5c"),
                    body = C("#d4b46e"), bodyLight = C("#e6c987"), bodyDark = C("#9c8048"),
                    plank = C("#c98d52"), plankDark = C("#6b4520"), bricks = false
                },
                ["suburb"] = new Theme
                {
                    terrain = "grass", background = "bg_suburb", bgGround = 0.12f, sky = C("#8fd3f4"),
                    top = C("#6fbf4a"), topLight = C("#9be06a"), topDark = C("#3f7f2a"),
                    body = C("#8a5a3c"), bodyLight = C("#a8714c"), bodyDark = C("#4f3020"),
                    plank = C("#c98d52"), plankDark = C("#6b4520"), bricks = false
                },
                ["city"] = new Theme
                {
                    terrain = "concrete", background = "bg_city", bgGround = 0.12f, sky = C("#1d1b3a"),
                    top = C("#5c5f73"), topLight = C("#8589a3"), topDark = C("#2f3140"),
                    body = C("#3a3c4d"), bodyLight = C("#4d5066"), bodyDark = C("#1f2029"),
                    plank = C("#7a6a5a"), plankDark = C("#3a3029"), bricks = true
                },
            };
        }
    }

    /// Paints 16x16 tiles in code so every theme gets matching, crisp ground.
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public static partial class TilePainter
    {
        const int S = 16;
        static readonly Dictionary<string, Sprite> Cache = new();

        public static Sprite Ground(Theme t, bool surface, int variant)
        {
            string key = $"{t.background}_g_{surface}_{variant}";
            if (Cache.TryGetValue(key, out var s)) return s;
            var tex = NewTex();
            var rng = new System.Random(variant * 97 + (surface ? 7 : 3));
            for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                Color c = t.body;
                if (t.bricks)
                {
                    int row = y / 4; int off = (row % 2) * 4;
                    bool mortar = y % 4 == 0 || (x + off) % 8 == 0;
                    c = mortar ? t.bodyDark : ((x + off) % 8 == 1 || y % 4 == 3 ? t.bodyLight : t.body);
                }
                else
                {
                    double n = rng.NextDouble();
                    c = n < 0.12 ? t.bodyDark : n < 0.24 ? t.bodyLight : t.body;
                }
                if (surface)
                {
                    if (y >= S - 4) c = y == S - 1 ? t.topLight : (rng.NextDouble() < 0.2 ? t.topLight : t.top);
                    else if (y == S - 5) c = t.topDark;
                    if (y == S - 6 && rng.NextDouble() < 0.5) c = t.topDark;
                }
                tex.SetPixel(x, y, c);
            }
            return Finish(tex, key);
        }

        static readonly Dictionary<string, Texture2D> Strips = new();

        /// A tile cut from the theme's painted ground strip. depth 0 = walking surface,
        /// 1 = just under it, 2+ = deep ground. Returns null if the theme has no strip.
        public static Sprite Terrain(Theme t, int depth, int col)
        {
            if (string.IsNullOrEmpty(t.terrain)) return null;
            if (!Strips.TryGetValue(t.terrain, out var tex))
                Strips[t.terrain] = tex = Resources.Load<Texture2D>("Terrain/" + t.terrain);
            if (tex == null) return null;
            int band = Mathf.Min(depth, 2);
            int cols = tex.width / S;
            int c = ((col % cols) + cols) % cols;
            string key = $"{t.terrain}_{band}_{c}";
            if (Cache.TryGetValue(key, out var s)) return s;
            s = Sprite.Create(tex, new Rect(c * S, tex.height - (band + 1) * S, S, S), new Vector2(0.5f, 0.5f), S, 0, SpriteMeshType.FullRect);
            Cache[key] = s;
            return s;
        }

        /// Rope-tied wooden plank platforms: part -1 = left end, 0 = middle, 1 = right end.
        public static Sprite PlankPart(int part)
        {
            string name = part < 0 ? "plank_l" : part > 0 ? "plank_r" : "plank_m";
            if (Cache.TryGetValue(name, out var s)) return s;
            var sp = Resources.Load<Sprite>("Terrain/" + name);
            if (sp == null) return null;
            s = Sprite.Create(sp.texture, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), S, 0, SpriteMeshType.FullRect);
            Cache[name] = s;
            return s;
        }

        public static Sprite Plank(Theme t)
        {
            string key = $"{t.background}_plank";
            if (Cache.TryGetValue(key, out var s)) return s;
            var tex = NewTex();
            for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                Color c = Color.clear;
                if (y >= 9)
                {
                    c = t.plank;
                    if (y == 15) c = Color.Lerp(t.plank, Color.white, 0.3f);
                    if (y == 9 || x == 0 || x == 15) c = t.plankDark;
                    if ((x == 3 || x == 12) && y == 12) c = t.plankDark; // nails
                }
                tex.SetPixel(x, y, c);
            }
            return Finish(tex, key);
        }

        public static Sprite Solid(Color c, string key)
        {
            if (Cache.TryGetValue(key, out var s)) return s;
            var tex = NewTex();
            for (int y = 0; y < S; y++) for (int x = 0; x < S; x++) tex.SetPixel(x, y, c);
            return Finish(tex, key);
        }

        static Texture2D NewTex() => new Texture2D(S, S, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };

        static Sprite Finish(Texture2D tex, string key)
        {
            tex.Apply();
            var sp = Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), S);
            Cache[key] = sp;
            return sp;
        }
    }
}
