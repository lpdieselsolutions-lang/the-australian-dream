using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AD
{
    /// Runs the whole 2D part: title screen, chapter select, story cards, playing a chapter,
    /// postcards, reaching the goal and moving on to the next chapter.
    /// Drop it on an empty GameObject in an empty scene and press Play (the Game2D scene already has it).
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public partial class GameManager : MonoBehaviour
    {
        public static GameManager I { get; private set; }

        [Tooltip("Orthographic camera size: half the screen height in tiles.")]
        public float cameraSize = 7.5f;
        [Tooltip("Skip the title screen and jump straight into this chapter number (0 = off). Handy while testing.")]
        public int debugStartChapter;

        public GameState State { get; private set; } = new();
        public ChapterData Chapter { get; private set; }
        public bool Playing => _mode == Mode.Play && !_ui.CardOpen;
        public Vector3 PlayerPos => _player != null ? _player.transform.position : Vector3.zero;

        enum Mode { Title, Story, Play, Busy, Paused }
        Mode _mode = Mode.Title;

        List<ChapterData> _chapters;
        EndingData _ending;
        int _chapterIndex;
        Level _level;
        PlayerController2D _player;
        Camera _cam;
        CameraFollow2D _follow;
        Parallax _bg;
        UIManager _ui;
        Vector2 _checkpoint;
        bool _hasCheckpoint;
        int _postcardsFound;
        ZoneData _zone;
        float _drainClock;
        int _drainIdx;
        Coroutine _flow;

        void Awake()
        {
            I = this;
            Application.targetFrameRate = 120;
            LoadChapters();
            SetupCamera();
            _ui = gameObject.AddComponent<UIManager>();
            _ui.Build();
        }

        void Start()
        {
            if (debugStartChapter > 0) StartChapter(Mathf.Clamp(debugStartChapter - 1, 0, _chapters.Count - 1));
            else Go(TitleScreen());
        }

        // ------------------------------------------------------------------ setup

        void LoadChapters()
        {
            _chapters = Resources.LoadAll<TextAsset>("Chapters")
                .Where(t => t.name != "ending")
                .OrderBy(t => t.name)
                .Select(t => JsonUtility.FromJson<ChapterData>(t.text))
                .ToList();
            var end = Resources.Load<TextAsset>("Chapters/ending");
            _ending = end != null ? JsonUtility.FromJson<EndingData>(end.text) : new EndingData { pages = new[] { "The end, for now." } };
        }

        void SetupCamera()
        {
            _cam = Camera.main;
            if (_cam == null)
            {
                var go = new GameObject("Main Camera") { tag = "MainCamera" };
                _cam = go.AddComponent<Camera>();
                go.AddComponent<AudioListener>();
            }
            _cam.orthographic = true;
            _cam.orthographicSize = cameraSize;
            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.backgroundColor = new Color(0.1f, 0.1f, 0.14f);
            _cam.transform.position = new Vector3(0, 0, -10);
            _follow = _cam.GetComponent<CameraFollow2D>();
            if (_follow == null) _follow = _cam.gameObject.AddComponent<CameraFollow2D>();
            _bg = new GameObject("Background").AddComponent<Parallax>();
            Look.Setup(_cam);
            _haze = Haze.Create(_cam);
            _weather = Weather.Create(_cam);
        }

        Haze _haze;
        Weather _weather;

        void Go(IEnumerator routine)
        {
            if (_flow != null) StopCoroutine(_flow);
            _flow = StartCoroutine(routine);
        }

        // ------------------------------------------------------------------ testing helpers

        /// Jump straight into a chapter (0-based) with no story cards. For testing.
        public void DebugPlay(int index)
        {
            if (_flow != null) StopCoroutine(_flow);
            _ui.HideCard();
            _ui.SetFade(0);
            Time.timeScale = 1;
            _chapterIndex = index;
            Chapter = _chapters[index];
            BuildChapter();
            _mode = Mode.Play;
            _player.Frozen = false;
        }

        public void DebugTeleport(float x)
        {
            _player.Teleport(new Vector2(x, _level.height + 1));
            _follow.SnapTo();
        }

        public void DebugCloseCard()
        {
            if (_flow != null) StopCoroutine(_flow);
            _ui.HideCard();
            _mode = Mode.Play;
            if (_player != null) _player.Frozen = false;
        }

        // ------------------------------------------------------------------ title + select

        IEnumerator TitleScreen()
        {
            _mode = Mode.Title;
            ClearLevel();
            _ui.SetHud(false);
            _ui.HideToast();
            _ui.SetFade(0);
            int unlocked = Mathf.Min(Save.Unlocked, _chapters.Count);
            string hint = "Press Space to start";
            if (unlocked > 1)
            {
                var list = string.Join("     ", _chapters.Take(unlocked).Select((c, i) => $"{i + 1}. {c.title}" + (BestStars(c.id) > 0 ? $" ({BestStars(c.id)}/3 stars)" : "")));
                hint = $"Space: continue     {list}";
            }
            _ui.ShowCard("A love letter to Australia", "The Australian Dream", hint, "title");
            yield return null;
            while (true)
            {
                int n = Controls.NumberPressed();
                if (n >= 1 && n <= unlocked) { Sfx.Play("checkpoint", 0.4f); StartChapter(n - 1); yield break; }
                if (Controls.ConfirmPressed) { Sfx.Play("checkpoint", 0.4f); StartChapter(unlocked - 1); yield break; }
                yield return null;
            }
        }

        // ------------------------------------------------------------------ chapter flow

        public void StartChapter(int index) => Go(ChapterFlow(index, true));

        IEnumerator ChapterFlow(int index, bool withIntro)
        {
            _mode = Mode.Busy;
            _ui.HideCard();
            yield return Fade(1, 0.35f);
            _chapterIndex = index;
            Chapter = _chapters[index];
            BuildChapter();
            yield return Fade(0, 0.5f);

            if (withIntro && Chapter.intro != null && Chapter.intro.Length > 0)
                yield return Pages($"Chapter {Chapter.number}: {Chapter.title}", Chapter.intro, "story");

            _mode = Mode.Play;
            _player.Frozen = false;
            if (_zone != null) Say(_zone.enterText, "#ffe8a3", 5f);
        }

        void BuildChapter()
        {
            ClearLevel();
            State = new GameState { money = Chapter.startMoney };
            _postcardsFound = 0;
            ResetFun();
            _hasCheckpoint = false;
            _drainClock = 0; _drainIdx = 0;
            _zone = null;

            _level = LevelBuilder.Build(Chapter, transform);

            // player
            var pgo = new GameObject("Player");
            pgo.transform.SetParent(_level.root, false);
            pgo.transform.position = _level.spawn;
            pgo.AddComponent<Rigidbody2D>();
            pgo.AddComponent<BoxCollider2D>();
            _player = pgo.AddComponent<PlayerController2D>();
            var walk = new[] { "walk1", "walk2", "walk3", "walk2" }.Select(n => Resources.Load<Sprite>($"Sprites/player/{n}")).ToArray();
            _player.Init(Resources.Load<Sprite>("Sprites/player/idle"), walk, Resources.Load<Sprite>("Sprites/player/jump"));
            if (Chapter.vehicle == "motorbike")
            {
                var ride = new[] { "bike1", "bike2", "bike3" }.Select(n => Resources.Load<Sprite>($"Sprites/player/{n}")).Where(s => s != null).ToArray();
                if (ride.Length > 0)
                {
                    _player.SetLook(ride[0], ride, Resources.Load<Sprite>("Sprites/player/bike_jump") ?? ride[0], 1.5f);
                    _player.runSpeed = 8.5f;
                }
            }
            _followers.Clear();
            _player.Frozen = true;

            // camera
            _follow.target = pgo.transform;
            _follow.minX = 0;
            _follow.maxX = _level.width;
            _follow.groundY = _level.groundY;
            _follow.SnapTo();

            // UI + zone look
            _ui.SetHud(true);
            _ui.SetChapter(Chapter, State.money, 0, _level.postcardCount);
            RefreshHud();
            UpdateZone(true);
            if (Chapter.followers != null) foreach (var f in Chapter.followers) AddFollower(f);
        }

        void ClearLevel()
        {
            if (_level != null && _level.root != null) Destroy(_level.root.gameObject);
            _level = null;
            _player = null;
            if (_weather != null) _weather.Set("");
            Time.timeScale = 1;
            if (_follow != null) _follow.target = null;
        }

        IEnumerator Pages(string title, string[] pages, string kind)
        {
            var prev = _mode;
            _mode = Mode.Story;
            for (int i = 0; i < pages.Length; i++)
            {
                string hint = i < pages.Length - 1 ? "Space / Enter: next" : "Space / Enter: continue";
                _ui.ShowCard(title, pages[i], hint, kind);
                yield return WaitConfirm();
                Sfx.Play("talk", 0.25f);
            }
            _ui.HideCard();
            _mode = prev == Mode.Story ? Mode.Busy : prev;
        }

        IEnumerator WaitConfirm()
        {
            yield return null;
            yield return new WaitForSecondsRealtime(0.25f); // no accidental double skips
            while (!Controls.ConfirmPressed) yield return null;
        }

        IEnumerator Fade(float to, float time)
        {
            float from = _ui.FadeAlpha;
            for (float t = 0; t < time; t += Time.unscaledDeltaTime)
            {
                _ui.SetFade(Mathf.Lerp(from, to, t / time));
                yield return null;
            }
            _ui.SetFade(to);
        }

        // ------------------------------------------------------------------ while playing

        void Update()
        {
            if (Controls.PausePressed)
            {
                if (_mode == Mode.Play && !_ui.CardOpen) Pause(true);
                else if (_mode == Mode.Paused) Pause(false);
            }
            if (_mode == Mode.Paused)
            {
                var kb = Keyboard.current;
                if (kb != null && kb.rKey.wasPressedThisFrame) { Pause(false); Go(ChapterFlow(_chapterIndex, false)); }
                if (kb != null && kb.qKey.wasPressedThisFrame) { Pause(false); Go(TitleScreen()); }
                return;
            }
            if (_mode != Mode.Play || _player == null) return;
            UpdateFun();

            // fell in a hole
            if (_player.transform.position.y < -4) Respawn();

            UpdateZone(false);

            // money slowly draining in some zones (rent, hostel nights...)
            if (_zone?.drain != null && _zone.drain.every > 0 && _zone.drain.items != null && _zone.drain.items.Length > 0 && Playing
                && (string.IsNullOrEmpty(_zone.drain.requireFlag) || State.HasFlag(_zone.drain.requireFlag)))
            {
                _drainClock += Time.deltaTime;
                if (_drainClock >= _zone.drain.every)
                {
                    _drainClock = 0;
                    var item = _zone.drain.items[_drainIdx++ % _zone.drain.items.Length];
                    Say(item.text, "#ffb4a2");
                    AddMoney(-item.amount, PlayerPos + Vector3.up * 2);
                }
            }
        }

        void Pause(bool on)
        {
            _mode = on ? Mode.Paused : Mode.Play;
            Time.timeScale = on ? 0 : 1;
            if (on) _ui.ShowCard("Paused", "Taking a breather.", "Esc: resume     R: restart chapter     Q: title screen", "story");
            else _ui.HideCard();
        }

        void UpdateZone(bool force)
        {
            if (_player == null) return;
            var z = LevelBuilder.ZoneAt(Chapter, _player.transform.position.x);
            if (z == _zone && !force) return;
            bool themeChanged = _zone == null || _zone.theme != z.theme || force;
            _zone = z;
            _drainClock = 0;
            _player.SpeedMultiplier = z.speed > 0 ? z.speed : 1f;
            if (themeChanged)
            {
                var theme = Theme.Get(z.theme);
                _cam.backgroundColor = theme.sky;
                float camBase = _level.groundY + _cam.orthographicSize - 1.6f;
                var pic = Art.Background(theme.background);
                if (pic == null && !string.IsNullOrEmpty(theme.fallback)) pic = Art.Background(theme.fallback);
                _bg.Setup(_cam, pic, _level.groundY, theme.bgGround, camBase);
                _haze.SetColor(theme.sky);
                _weather.Set(z.theme);
            }
            _ui.ShowZone(z.name);
            if (!force && _mode == Mode.Play) Say(z.enterText, "#ffe8a3", 5f);
        }

        void Respawn()
        {
            var to = _hasCheckpoint ? _checkpoint : _level.spawn;
            _player.Teleport(to + Vector2.up * 0.5f);
            _follow.SnapTo();
            Sfx.Play("hurt", 0.3f);
            Say("Oops. Watch your step, mate.", "#ffffff", 2f);
        }

        // ------------------------------------------------------------------ called by things in the level

        public void AddMoney(int delta, Vector3 at)
        {
            if (delta == 0) return;
            State.money = Mathf.Max(0, State.money + delta);
            _ui.SetMoney(State.money);
            string txt = (delta > 0 ? "+" : "-") + Chapter.Money(Mathf.Abs(delta));
            Fx.FloatText(txt, at + Vector3.up * 0.5f, delta > 0 ? new Color(0.62f, 0.94f, 0.1f) : new Color(1f, 0.42f, 0.42f));
            if (State.money <= 0 && delta < 0 && !string.IsNullOrEmpty(Chapter.brokeText) && _mode == Mode.Play)
                Go(Broke());
        }

        IEnumerator Broke()
        {
            _mode = Mode.Busy;
            _player.Frozen = true;
            Sfx.Play("deny", 0.4f);
            _ui.ShowCard("Broke!", Chapter.brokeText, "Space / Enter: try the chapter again", "bad");
            yield return WaitConfirm();
            _ui.HideCard();
            yield return ChapterFlow(_chapterIndex, false);
        }

        public void Say(string text, string colorHex, float seconds = 3.5f) =>
            _ui.Toast(text, ColorUtil.Parse(colorHex, Color.white), seconds);

        public bool SetCheckpoint(Vector2 pos)
        {
            if (_hasCheckpoint && Vector2.Distance(pos, _checkpoint) < 0.1f) return false;
            _hasCheckpoint = true;
            _checkpoint = pos;
            return true;
        }

        public void CollectPostcard(int index)
        {
            _postcardsFound++;
            _ui.SetPostcards(_postcardsFound, _level.postcardCount);
            var pc = Chapter.postcards[index];
            Go(PostcardRoutine(pc));
        }

        IEnumerator PostcardRoutine(PostcardData pc)
        {
            _mode = Mode.Busy;
            _player.Frozen = true;
            string title = pc.tag switch { "bad" => "Memory postcard: the bad", "ugly" => "Memory postcard: the ugly", _ => "Memory postcard: the good" };
            _ui.ShowCard(title, pc.text, "Space / Enter: keep walking", string.IsNullOrEmpty(pc.tag) ? "good" : pc.tag);
            yield return WaitConfirm();
            _ui.HideCard();
            _player.Frozen = false;
            _mode = Mode.Play;
        }

        public void RefreshHud()
        {
            if (Chapter?.hud == null || _ui == null) { _ui?.SetExtra(""); return; }
            var lines = Chapter.hud.Select(h =>
                !string.IsNullOrEmpty(h.flag) ? $"{h.label}  {(State.HasFlag(h.flag) ? "yes" : "not yet")}"
                : h.target > 0 ? $"{h.label}  {State.GetCount(h.count)} / {h.target}"
                : $"{h.label}  {State.GetCount(h.count)}");
            _ui.SetExtra(string.Join("\n", lines));
        }

        readonly List<Follower> _followers = new();

        public void AddFollower(string sprite)
        {
            if (_player == null || _followers.Any(f => f.name == sprite)) return;
            var go = new GameObject(sprite);
            go.transform.SetParent(_level.root, false);
            go.transform.position = _player.transform.position;
            var f = go.AddComponent<Follower>();
            f.Init(_player.transform, Art.Get(sprite), 0.35f * (_followers.Count + 1));
            _followers.Add(f);
        }

        public void TryGoal(Interactable it)
        {
            var g = it.goal;
            if (g.requires != null && !ActionRunner.Run(g.requires, it)) return;
            if (g.requireMoney > 0 && State.money < g.requireMoney)
            {
                Say((g.requireMoneyText ?? "Not enough money yet.").Replace("{money}", Chapter.Money(State.money)), "#ffb4a2");
                Sfx.Play("deny", 0.3f);
                return;
            }
            if (!string.IsNullOrEmpty(g.requireFlag) && !State.HasFlag(g.requireFlag))
            {
                Say(g.requireFlagText, "#ffb4a2");
                Sfx.Play("deny", 0.3f);
                return;
            }
            Go(Win(it));
        }

        IEnumerator Win(Interactable it)
        {
            _mode = Mode.Busy;
            _player.Frozen = true;
            _ui.HideToast();
            // pay up without triggering "broke"
            if (it.goal.onReach != null)
                foreach (var a in it.goal.onReach.Where(a => a.op == "money"))
                {
                    State.money = Mathf.Max(0, State.money + a.amount);
                    _ui.SetMoney(State.money);
                    Fx.FloatText((a.amount >= 0 ? "+" : "-") + Chapter.Money(Mathf.Abs(a.amount)), it.transform.position + Vector3.up * 3, Color.white);
                }
            if (it.goal.onReach != null)
                ActionRunner.Run(it.goal.onReach.Where(a => a.op != "money").ToArray(), it);
            Sfx.Play("win", 0.5f);
            Fx.Burst(it.transform.position + Vector3.up * 2, new Color(1f, 0.85f, 0.3f), 30, 7f);
            Fx.Burst(it.transform.position + Vector3.up * 2, new Color(0.4f, 0.9f, 1f), 20, 6f);
            CameraFollow2D.Shake(0.3f, 0.12f);
            Say(it.goal.successText, "#9ef01a", 3f);
            yield return new WaitForSeconds(2.2f);
            yield return Tally();

            Save.Unlocked = _chapterIndex + 2;
            if (Chapter.outro != null && Chapter.outro.Length > 0)
                yield return Pages($"Chapter {Chapter.number} complete", Chapter.outro, "story");

            if (!string.IsNullOrEmpty(Chapter.cutsceneAfter))
                yield return Cutscenes.Play(Chapter.cutsceneAfter, _cam, _ui, () => ClearLevel());

            if (_chapterIndex + 1 < _chapters.Count) { yield return ChapterFlow(_chapterIndex + 1, true); yield break; }

            // end of the 2D part
            yield return Fade(1, 0.6f);
            ClearLevel();
            _ui.SetHud(false);
            _cam.backgroundColor = new Color(0.1f, 0.1f, 0.14f);
            yield return Fade(0, 0.4f);
            yield return Pages("Sydney", _ending.pages, "good");
            Go(TitleScreen());
        }
    }
}
