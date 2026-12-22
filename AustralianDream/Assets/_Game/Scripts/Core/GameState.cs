using System.Collections.Generic;
using UnityEngine;

namespace AD
{
    /// Everything that changes while you play one chapter: money, story flags and counters.
    public class GameState
    {
        public int money;
        readonly HashSet<string> _flags = new();
        readonly Dictionary<string, int> _counts = new();

        public bool HasFlag(string name) => !string.IsNullOrEmpty(name) && _flags.Contains(name);
        public void SetFlag(string name) { if (!string.IsNullOrEmpty(name)) _flags.Add(name); }
        public int GetCount(string name) => _counts.TryGetValue(name ?? "", out var v) ? v : 0;
        public void AddCount(string name, int delta) => _counts[name ?? ""] = GetCount(name) + delta;
    }

    /// Loads pictures from Resources/Sprites, wherever they live.
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public static partial class Art
    {
        static readonly Dictionary<string, Sprite> Cache = new();
        static readonly string[] Folders = { "buildings", "items", "enemies", "player", "ui" };

        public static Sprite Get(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            if (Cache.TryGetValue(name, out var s)) return s;
            foreach (var f in Folders)
            {
                s = Resources.Load<Sprite>($"Sprites/{f}/{name}");
                if (s != null) break;
            }
            if (s == null)
            {
                Debug.LogWarning($"Missing sprite '{name}', using a placeholder");
                s = Placeholder(name);
            }
            Cache[name] = s;
            return s;
        }

        /// Like Get, but returns null (no placeholder, no warning) when the picture doesn't exist.
        public static Sprite TryGet(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            if (Cache.TryGetValue(name, out var c)) return c;
            foreach (var f in Folders)
            {
                var s = Resources.Load<Sprite>($"Sprites/{f}/{name}");
                if (s != null) { Cache[name] = s; return s; }
            }
            return null;
        }

        /// A plain coloured block so a missing picture never breaks the level.
        static Sprite Placeholder(string name)
        {
            var tex = new Texture2D(24, 32) { filterMode = FilterMode.Point };
            var c = Color.HSVToRGB(Mathf.Abs(name.GetHashCode() % 100) / 100f, 0.5f, 0.9f);
            for (int y = 0; y < 32; y++) for (int x = 0; x < 24; x++)
                tex.SetPixel(x, y, x == 0 || y == 0 || x == 23 || y == 31 ? Color.black : c);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 24, 32), new Vector2(0.5f, 0), 16);
        }

        public static Sprite Background(string name) => Resources.Load<Sprite>($"Backgrounds/{name}");
    }

    /// Which chapters you've unlocked, saved between play sessions.
    public static class Save
    {
        public static int Unlocked
        {
            get => Mathf.Max(1, PlayerPrefs.GetInt("ad_unlocked", 1));
            set { if (value > Unlocked) { PlayerPrefs.SetInt("ad_unlocked", value); PlayerPrefs.Save(); } }
        }
    }
}
