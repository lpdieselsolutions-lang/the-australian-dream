using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace AD
{
    /// Turns a chapter's ASCII map blocks into a playable level.
    /// 1 character = 1 tile = 1 Unity unit. Blocks are glued left to right, bottom-aligned.
    ///   #  ground        =  floating platform (jump up through it)
    ///   c  coin          M  memory postcard     K  checkpoint flag
    ///   P  start         G  chapter goal
    ///   a-z  a hurdle from "enemies"     A-Z  a shop/thing from "objects"
    public class Level
    {
        public Transform root;
        public string[] rows;
        public int width, height;
        public Vector2 spawn;
        public float groundY;
        public Interactable goal;
        public int postcardCount;
        public int coinCount;   // loose coins in the level
        public int boxCoins;    // coins hidden in "?" boxes

        public char At(int col, int row) =>
            row < 0 || row >= height || col < 0 || col >= width ? '.' : rows[row][col];

        /// World y of the bottom edge of a map row (row 0 is the top line of the map).
        public float RowBottom(int row) => height - 1 - row;
    }

    public static class LevelBuilder
    {
        public static string[] Stitch(ChapterData ch)
        {
            int h = ch.blocks.Max(b => b.rows.Length);
            var lines = Enumerable.Range(0, h).Select(_ => new System.Text.StringBuilder()).ToArray();
            foreach (var b in ch.blocks)
            {
                int w = b.rows.Max(r => r.Length);
                int pad = h - b.rows.Length;
                for (int y = 0; y < h; y++)
                {
                    string src = y < pad ? "" : b.rows[y - pad];
                    lines[y].Append(src.PadRight(w, '.'));
                }
            }
            return lines.Select(l => l.ToString()).ToArray();
        }

        public static ZoneData ZoneAt(ChapterData ch, float col)
        {
            ZoneData z = ch.zones != null && ch.zones.Length > 0 ? ch.zones[0] : new ZoneData { theme = "nl" };
            if (ch.zones != null) foreach (var zz in ch.zones) if (col >= zz.from) z = zz;
            return z;
        }

        public static Level Build(ChapterData ch, Transform parent)
        {
            var lv = new Level();
            lv.root = new GameObject($"Level {ch.number}").transform;
            lv.root.SetParent(parent, false);
            lv.rows = Stitch(ch);
            lv.height = lv.rows.Length;
            lv.width = lv.rows[0].Length;

            var tiles = new GameObject("Tiles").transform;
            tiles.SetParent(lv.root, false);

            // Main ground height = top of the ground in the first column that has some.
            lv.groundY = 2;
            for (int c = 0; c < lv.width; c++)
            {
                int top = -1;
                for (int r = 0; r < lv.height; r++) if (lv.At(c, r) == '#') { top = r; break; }
                if (top >= 0) { lv.groundY = lv.RowBottom(top) + 1; break; }
            }

            // ---- tiles + merged colliders ----
            for (int r = 0; r < lv.height; r++)
            {
                int c = 0;
                while (c < lv.width)
                {
                    char ch0 = lv.At(c, r);
                    if (ch0 != '#' && ch0 != '=') { c++; continue; }
                    int start = c;
                    while (c < lv.width && lv.At(c, r) == ch0) c++;
                    MakeRun(lv, ch, tiles, ch0, r, start, c - start);
                }
            }
            // Fill a few rows under the map so pits look deep and the bottom never shows sky.
            for (int c = 0; c < lv.width; c++)
            {
                if (lv.At(c, lv.height - 1) != '#') continue;
                var theme = Theme.Get(ZoneAt(ch, c).theme);
                int above = 0;
                for (int r = lv.height - 1; r >= 0 && lv.At(c, r) == '#'; r--) above++;
                for (int d = 1; d <= 6; d++)
                    Tile(tiles, TilePainter.Terrain(theme, above + d - 1, c) ?? TilePainter.Ground(theme, false, (c * 7 + d) % 4), new Vector2(c + 0.5f, -d + 0.5f), above + d - 1);
            }
            // invisible walls so you can't walk off either end of the level
            foreach (float x in new[] { -0.5f, lv.width + 0.5f })
            {
                var wall = new GameObject("edge wall");
                wall.transform.SetParent(tiles, false);
                wall.transform.position = new Vector2(x, lv.height * 0.5f + 10);
                wall.AddComponent<BoxCollider2D>().size = new Vector2(1, lv.height + 40);
            }
            Physics2D.SyncTransforms();

            // ---- things ----
            var things = new GameObject("Things").transform;
            things.SetParent(lv.root, false);
            int postcardIdx = 0;
            var orders = new Dictionary<char, int>();
            bool spawnSet = false;
            lv.spawn = new Vector2(1.5f, lv.groundY);
            for (int r = 0; r < lv.height; r++)
            for (int c = 0; c < lv.width; c++)
            {
                char k = lv.At(c, r);
                var bottom = new Vector2(c + 0.5f, lv.RowBottom(r));
                switch (k)
                {
                    case '.': case '#': case '=': break;
                    case 'P':
                        if (!spawnSet) { lv.spawn = bottom; spawnSet = true; }
                        break;
                    case '?':
                    case '!':
                        Spawn<BumpBox>(things, "box", bottom).Init(k == '!', Art.TryGet(k == '!' ? "box_power" : "box_coin") ?? Art.TryGet("box_coin"), Art.TryGet("box_used"));
                        if (k == '?') lv.boxCoins += BumpBox.CoinsPerBox;
                        break;
                    case 'c':
                        lv.coinCount++;
                        Spawn<Pickup>(things, "coin", bottom + Vector2.up * 0.1f).Init(PickupKind.Coin, Art.Get("coin"));
                        break;
                    case 'M':
                        if (ch.postcards == null || postcardIdx >= ch.postcards.Length) break;
                        Spawn<Pickup>(things, "postcard", bottom + Vector2.up * 0.1f).Init(PickupKind.Postcard, Art.Get("postcard"), postcardIdx++);
                        break;
                    case 'K':
                        Spawn<Pickup>(things, "checkpoint", bottom).Init(PickupKind.Checkpoint, Art.Get("checkpoint"));
                        break;
                    case 'G':
                        if (ch.goal == null) break;
                        var g = Spawn<Interactable>(things, "goal", bottom);
                        g.goal = ch.goal;
                        g.Init(Art.Get(ch.goal.sprite), ch.goal.label, true);
                        lv.goal = g;
                        break;
                    default:
                        if (char.IsLower(k))
                        {
                            var ed = ch.enemies?.FirstOrDefault(e => e.key == k.ToString());
                            if (ed == null) break;
                            Spawn<Enemy2D>(things, ed.sprite, bottom).Init(ed, Art.Get(ed.sprite));
                        }
                        else if (char.IsUpper(k))
                        {
                            var od = ch.objects?.FirstOrDefault(o => o.key == k.ToString());
                            if (od == null) break;
                            var it = Spawn<Interactable>(things, od.sprite, bottom);
                            it.obj = od;
                            it.order = orders.TryGetValue(k, out var n) ? n : 0;
                            orders[k] = it.order + 1;
                            it.Init(Art.Get(od.sprite), od.label, false);
                        }
                        break;
                }
            }
            lv.postcardCount = postcardIdx;
            return lv;
        }

        static T Spawn<T>(Transform parent, string name, Vector2 pos) where T : Component
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            return go.AddComponent<T>();
        }

        static void Tile(Transform parent, Sprite s, Vector2 center, int depth = 0)
        {
            var go = new GameObject("t");
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = s;
            sr.sortingOrder = 2;
            // deeper ground gets darker, so the level reads as solid earth instead of flat blocks
            if (depth >= 3) { float k = Mathf.Max(0.55f, 1f - (depth - 2) * 0.09f); sr.color = new Color(k, k, k * 1.03f); }
        }

        static void MakeRun(Level lv, ChapterData ch, Transform parent, char kind, int row, int col, int len)
        {
            float bottom = lv.RowBottom(row);
            for (int i = 0; i < len; i++)
            {
                int c = col + i;
                var theme = Theme.Get(ZoneAt(ch, c).theme);
                if (kind == '#')
                {
                    bool surface = lv.At(c, row - 1) != '#';
                    int depth = 0;
                    for (int r = row - 1; r >= 0 && lv.At(c, r) == '#'; r--) depth++;
                    var sp = TilePainter.Terrain(theme, depth, c) ?? TilePainter.Ground(theme, surface, (c * 31 + row * 17) % 4);
                    Tile(parent, sp, new Vector2(c + 0.5f, bottom + 0.5f), depth);
                }
                else
                {
                    int part = len == 1 ? 0 : i == 0 ? -1 : i == len - 1 ? 1 : 0;
                    Tile(parent, TilePainter.PlankPart(part) ?? TilePainter.Plank(theme), new Vector2(c + 0.5f, bottom + 0.5f));
                }
            }

            var go = new GameObject(kind == '#' ? "ground" : "platform");
            go.transform.SetParent(parent, false);
            var box = go.AddComponent<BoxCollider2D>();
            if (kind == '#')
            {
                box.size = new Vector2(len, 1);
                go.transform.position = new Vector2(col + len * 0.5f, bottom + 0.5f);
            }
            else
            {
                // planks are drawn in the top half of the tile
                box.size = new Vector2(len, 0.45f);
                go.transform.position = new Vector2(col + len * 0.5f, bottom + 1 - 0.225f);
                box.usedByEffector = true;
                var eff = go.AddComponent<PlatformEffector2D>();
                eff.useOneWay = true;
                eff.surfaceArc = 170;
                eff.useSideFriction = false;
            }
        }
    }
}
