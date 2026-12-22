using UnityEngine;
using UnityEngine.UI;

namespace AD
{
    /// The on-screen stuff: money (with coin icon and combo meter), postcards, power-ups,
    /// place-name banner, speech toasts, the big story/postcard cards and the star tally.
    /// All built in code so there's nothing to wire up.
    public class UIManager : MonoBehaviour
    {
        Text _extra, _money, _postcards, _chapter, _zone, _toast, _cardTitle, _cardBody, _cardHint, _combo;
        GameObject _toastPanel, _card, _hud, _starsRow;
        Image _cardStripe, _fade, _comboBar, _moneyIcon;
        Image[] _stars;
        RectTransform _moneyRt, _toastRt, _zoneRt, _comboRt;
        CanvasGroup _zoneGroup, _comboGroup;
        GameObject[] _powerSlots;
        Text[] _powerText;
        Image[] _powerFill;
        float _toastT, _zoneT, _comboT, _comboMax, _moneyPop, _toastPop, _starDelay;
        int _shownMoney, _targetMoney;
        ChapterData _ch;

        public static readonly Color Ink = new(0.13f, 0.11f, 0.10f);
        public static readonly Color Paper = new(0.98f, 0.95f, 0.88f);
        static readonly Color PanelDark = new(0.09f, 0.08f, 0.12f, 0.78f);
        static readonly Color Gold = new(1f, 0.83f, 0.25f);

        public void Build()
        {
            var canvasGo = new GameObject("UI");
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            var root = canvasGo.transform;

            // ---- HUD ----
            _hud = new GameObject("HUD", typeof(RectTransform));
            _hud.transform.SetParent(root, false);
            Stretch(_hud.GetComponent<RectTransform>());

            var moneyPanel = Panel(_hud.transform, PanelDark, new Vector2(0, 1), new Vector2(28, -28), new Vector2(360, 96));
            Border(moneyPanel, Gold);
            _moneyIcon = Icon(moneyPanel, Art.Get("coin"), new Vector2(0, 0.5f), new Vector2(22, 0), 64);
            _money = Label(moneyPanel, "", 58, TextAnchor.MiddleLeft, new Vector2(100, 0), new Vector2(250, 90), Color.white, new Vector2(0, 0.5f), true);
            Outline(_money, 3);
            _moneyRt = moneyPanel.GetComponent<RectTransform>();

            // combo meter, right under the money
            var comboGo = new GameObject("Combo", typeof(RectTransform));
            comboGo.transform.SetParent(_hud.transform, false);
            _comboRt = comboGo.GetComponent<RectTransform>();
            _comboRt.anchorMin = _comboRt.anchorMax = _comboRt.pivot = new Vector2(0, 1);
            _comboRt.anchoredPosition = new Vector2(40, -132);
            _comboRt.sizeDelta = new Vector2(330, 60);
            _comboGroup = comboGo.AddComponent<CanvasGroup>();
            _combo = Label(comboGo.transform, "", 40, TextAnchor.MiddleLeft, Vector2.zero, new Vector2(330, 46), Gold, new Vector2(0, 1), true);
            Outline(_combo, 3);
            var barBg = Panel(comboGo.transform, new Color(0, 0, 0, 0.5f), new Vector2(0, 0), new Vector2(0, 0), new Vector2(200, 10));
            _comboBar = Panel(barBg, Gold, new Vector2(0, 0.5f), Vector2.zero, new Vector2(200, 10)).GetComponent<Image>();
            _comboGroup.alpha = 0;

            var cardsPanel = Panel(_hud.transform, PanelDark, new Vector2(0, 1), new Vector2(396, -28), new Vector2(190, 96));
            Border(cardsPanel, new Color(1f, 0.6f, 0.7f));
            Icon(cardsPanel, Art.Get("postcard"), new Vector2(0, 0.5f), new Vector2(16, 0), 58);
            _postcards = Label(cardsPanel, "", 40, TextAnchor.MiddleLeft, new Vector2(88, 0), new Vector2(110, 80), Color.white, new Vector2(0, 0.5f), true);
            Outline(_postcards, 3);

            _extra = Label(_hud.transform, "", 30, TextAnchor.UpperLeft, new Vector2(40, -200), new Vector2(520, 260), new Color(0.85f, 0.97f, 1f), new Vector2(0, 1), true);
            Outline(_extra, 2);

            // power-up slots (top right, under the chapter name)
            _powerSlots = new GameObject[3];
            _powerText = new Text[3];
            _powerFill = new Image[3];
            string[] names = { "Speed", "Magnet", "Shield" };
            string[] icons = { "power_speed", "power_magnet", "power_shield" };
            Color[] cols = { new(1f, 0.75f, 0.3f), new(1f, 0.45f, 0.45f), new(0.45f, 0.8f, 1f) };
            for (int i = 0; i < 3; i++)
            {
                var slot = Panel(_hud.transform, PanelDark, new Vector2(1, 1), new Vector2(-28 - i * 150, -90), new Vector2(138, 110));
                Border(slot, cols[i]);
                var ic = Art.TryGet(icons[i]);
                if (ic != null) Icon(slot, ic, new Vector2(0.5f, 1), new Vector2(0, -8), 56);
                _powerText[i] = Label(slot, names[i], 24, TextAnchor.LowerCenter, new Vector2(0, 14), new Vector2(130, 36), Color.white, new Vector2(0.5f, 0), true);
                Outline(_powerText[i], 2);
                var bar = Panel(slot, cols[i], new Vector2(0, 0), new Vector2(12, 8), new Vector2(114, 7));
                _powerFill[i] = bar.GetComponent<Image>();
                _powerSlots[i] = slot.gameObject;
                slot.gameObject.SetActive(false);
            }

            _chapter = Label(_hud.transform, "", 30, TextAnchor.UpperRight, new Vector2(-32, -30), new Vector2(900, 50), Color.white, new Vector2(1, 1), true);
            Outline(_chapter, 2);

            // place-name banner
            var zoneGo = Panel(_hud.transform, new Color(0.1f, 0.08f, 0.12f, 0.72f), new Vector2(0.5f, 0), new Vector2(0, 70), new Vector2(1000, 84));
            _zoneRt = zoneGo.GetComponent<RectTransform>();
            Border(zoneGo, new Color(1f, 0.9f, 0.6f));
            _zoneGroup = zoneGo.gameObject.AddComponent<CanvasGroup>();
            _zone = Label(zoneGo, "", 40, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(960, 80), new Color(1f, 0.95f, 0.8f), new Vector2(0.5f, 0.5f), true);
            Outline(_zone, 2);
            _zoneGroup.alpha = 0;

            // ---- toast (someone says something) ----
            var toast = Panel(root, new Color(0.07f, 0.06f, 0.1f, 0.88f), new Vector2(0.5f, 1), new Vector2(0, -26), new Vector2(1000, 120));
            Border(toast, new Color(1f, 1f, 1f, 0.25f));
            _toastPanel = toast.gameObject;
            _toastRt = toast.GetComponent<RectTransform>();
            _toast = Label(toast, "", 34, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(940, 110), Color.white, new Vector2(0.5f, 0.5f), false);
            _toastPanel.SetActive(false);

            // ---- big card (story pages, postcards, title, pause, tally) ----
            _card = new GameObject("Card", typeof(RectTransform));
            _card.transform.SetParent(root, false);
            Stretch(_card.GetComponent<RectTransform>());
            var dim = _card.AddComponent<Image>();
            dim.color = new Color(0.03f, 0.03f, 0.06f, 0.78f);
            var shadow = Panel(_card.transform, new Color(0, 0, 0, 0.45f), new Vector2(0.5f, 0.5f), new Vector2(10, -14), new Vector2(1240, 700));
            shadow.name = "Card shadow";
            var paper = Panel(_card.transform, Paper, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1240, 700));
            var stripe = Panel(paper, new Color(0.9f, 0.45f, 0.3f), new Vector2(0.5f, 1), new Vector2(0, -16), new Vector2(1180, 14));
            _cardStripe = stripe.GetComponent<Image>();
            _cardTitle = Label(paper, "", 44, TextAnchor.UpperCenter, new Vector2(0, -58), new Vector2(1120, 70), new Color(0.75f, 0.32f, 0.2f), new Vector2(0.5f, 1), true);
            _cardBody = Label(paper, "", 44, TextAnchor.MiddleCenter, new Vector2(0, 0), new Vector2(1080, 460), Ink, new Vector2(0.5f, 0.5f), false);
            _cardBody.lineSpacing = 1.15f;
            _cardHint = Label(paper, "", 28, TextAnchor.LowerCenter, new Vector2(0, 36), new Vector2(1120, 50), new Color(0.5f, 0.44f, 0.38f), new Vector2(0.5f, 0), true);

            // star row for the chapter tally
            _starsRow = new GameObject("Stars", typeof(RectTransform));
            _starsRow.transform.SetParent(paper, false);
            var srt = _starsRow.GetComponent<RectTransform>();
            srt.anchorMin = srt.anchorMax = srt.pivot = new Vector2(0.5f, 1);
            srt.anchoredPosition = new Vector2(0, -190);
            _stars = new Image[3];
            for (int i = 0; i < 3; i++)
                _stars[i] = Icon(_starsRow.transform, Art.TryGet("star"), new Vector2(0.5f, 0.5f), new Vector2((i - 1) * 150, 0), 120);
            _starsRow.SetActive(false);
            _card.SetActive(false);

            // ---- fade to black ----
            var fadeGo = new GameObject("Fade", typeof(RectTransform));
            fadeGo.transform.SetParent(root, false);
            Stretch(fadeGo.GetComponent<RectTransform>());
            _fade = fadeGo.AddComponent<Image>();
            _fade.color = new Color(0, 0, 0, 0);
            _fade.raycastTarget = false;
        }

        // ------------------------------------------------------------------ public API

        public void SetChapter(ChapterData ch, int money, int postcardsFound, int postcardsTotal)
        {
            _ch = ch;
            _chapter.text = $"Chapter {ch.number}: {ch.title}";
            _shownMoney = _targetMoney = money;
            RefreshMoney();
            SetPostcards(postcardsFound, postcardsTotal);
        }

        public void SetHud(bool on) => _hud.SetActive(on);
        public void SetMoney(int money)
        {
            if (money != _targetMoney) _moneyPop = 1;
            _targetMoney = money;
        }
        public void SetExtra(string text) => _extra.text = text ?? "";
        public void SetPostcards(int found, int total) => _postcards.text = total > 0 ? $"{found}/{total}" : "-";

        public void SetCombo(int n, float window)
        {
            if (n <= 1) { _comboT = 0; return; }
            _combo.text = $"x{n} COMBO";
            _comboT = _comboMax = window;
            _comboRt.localScale = Vector3.one * 1.35f;
        }

        public void SetPowers(float speedT, float magnetT, bool shield)
        {
            float[] t = { speedT, magnetT, shield ? 1 : 0 };
            for (int i = 0; i < 3; i++)
            {
                bool on = t[i] > 0;
                if (_powerSlots[i].activeSelf != on) _powerSlots[i].SetActive(on);
                if (!on) continue;
                if (i < 2)
                {
                    _powerText[i].text = $"{Mathf.CeilToInt(t[i])}s";
                    _powerFill[i].rectTransform.sizeDelta = new Vector2(114 * Mathf.Clamp01(t[i] / 12f), 7);
                }
                else _powerText[i].text = "Shield";
            }
        }

        public void ShowZone(string name)
        {
            if (string.IsNullOrEmpty(name)) return;
            _zone.text = name;
            _zoneT = 3.5f;
        }

        public void Toast(string text, Color color, float seconds = 3.5f)
        {
            if (string.IsNullOrEmpty(text)) return;
            _toast.text = text;
            _toast.color = color;
            _toastT = seconds;
            _toastPop = 1;
            _toastPanel.SetActive(true);
        }

        public void HideToast() { _toastT = 0; _toastPanel.SetActive(false); }

        /// kind: "story", "good", "bad", "ugly", "title", "pause"
        public void ShowCard(string title, string body, string hint, string kind = "story")
        {
            _card.SetActive(true);
            _starsRow.SetActive(false);
            _cardTitle.text = title ?? "";
            _cardBody.text = body ?? "";
            _cardHint.text = hint ?? "";
            Color stripe = kind switch
            {
                "good" => new Color(0.3f, 0.68f, 0.4f),
                "bad" => new Color(0.85f, 0.35f, 0.3f),
                "ugly" => new Color(0.55f, 0.4f, 0.65f),
                "title" => new Color(0.95f, 0.65f, 0.15f),
                _ => new Color(0.9f, 0.45f, 0.3f)
            };
            _cardStripe.color = stripe;
            _cardTitle.color = Color.Lerp(stripe, Ink, 0.25f);
            _cardBody.font = kind == "title" ? Fx.Font : Fx.FontBody;
            _cardBody.fontSize = kind == "title" ? 96 : body != null && body.Length > 160 ? 38 : 44;
            _cardBody.rectTransform.anchoredPosition = Vector2.zero;
            _cardBody.transform.localScale = Vector3.one * 0.96f;
        }

        public void ShowTally(string title, string body, int stars)
        {
            ShowCard(title, body, "Space / Enter: continue", "good");
            _cardBody.fontSize = 36;
            _cardBody.rectTransform.anchoredPosition = new Vector2(0, -90);
            _starsRow.SetActive(true);
            var full = Art.TryGet("star");
            var empty = Art.TryGet("star_empty");
            for (int i = 0; i < 3; i++)
            {
                bool got = i < stars;
                _stars[i].sprite = got ? full : (empty != null ? empty : full);
                _stars[i].color = got || empty != null ? Color.white : new Color(0, 0, 0, 0.25f);
                _stars[i].transform.localScale = Vector3.zero;
            }
            _starDelay = 0;
        }

        public void HideCard() => _card.SetActive(false);
        public bool CardOpen => _card.activeSelf;

        public float FadeAlpha => _fade.color.a;
        public void SetFade(float a) => _fade.color = new Color(0, 0, 0, Mathf.Clamp01(a));

        // ------------------------------------------------------------------ update

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (_toastT > 0)
            {
                _toastT -= dt;
                _toastPop = Mathf.MoveTowards(_toastPop, 0, dt * 6);
                _toastRt.localScale = Vector3.one * (1 + _toastPop * 0.06f);
                if (_toastT <= 0) _toastPanel.SetActive(false);
            }
            if (_zoneT > 0)
            {
                _zoneT -= dt;
                float k = Mathf.Clamp01(Mathf.Min(_zoneT, 3.5f - _zoneT) * 2.5f);
                _zoneGroup.alpha = k;
                _zoneRt.anchoredPosition = new Vector2(0, 40 + 30 * Ease.OutCubic(k));
            }
            if (_comboT > 0)
            {
                _comboT -= dt;
                _comboGroup.alpha = Mathf.Clamp01(_comboT * 4);
                _comboBar.rectTransform.sizeDelta = new Vector2(200 * Mathf.Clamp01(_comboT / Mathf.Max(0.01f, _comboMax)), 10);
                _comboRt.localScale = Vector3.Lerp(_comboRt.localScale, Vector3.one, dt * 12);
            }
            else _comboGroup.alpha = 0;
            if (_shownMoney != _targetMoney)
            {
                int step = Mathf.Max(1, Mathf.Abs(_targetMoney - _shownMoney) / 8);
                _shownMoney += _targetMoney > _shownMoney ? step : -step;
                if (Mathf.Abs(_targetMoney - _shownMoney) < step) _shownMoney = _targetMoney;
                RefreshMoney();
            }
            _moneyPop = Mathf.MoveTowards(_moneyPop, 0, dt * 5);
            _moneyRt.localScale = Vector3.one * (1 + _moneyPop * 0.08f);
            _moneyIcon.transform.localScale = new Vector3(Mathf.Cos(_moneyPop * Mathf.PI * 2), 1, 1);
            if (_card.activeSelf)
            {
                _cardBody.transform.localScale = Vector3.Lerp(_cardBody.transform.localScale, Vector3.one, dt * 10);
                if (_starsRow.activeSelf)
                {
                    _starDelay += dt;
                    for (int i = 0; i < 3; i++)
                    {
                        float t = Mathf.Clamp01((_starDelay - 0.25f - i * 0.3f) / 0.35f);
                        _stars[i].transform.localScale = Vector3.one * Ease.OutBack(t);
                    }
                }
            }
        }

        void RefreshMoney()
        {
            if (_ch == null) return;
            _money.text = _ch.Money(_shownMoney);
            _money.color = _shownMoney < _targetMoney ? new Color(0.7f, 1f, 0.45f) : _shownMoney > _targetMoney ? new Color(1f, 0.55f, 0.5f) : Color.white;
        }

        // ------------------------------------------------------------------ helpers

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        static Transform Panel(Transform parent, Color c, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var go = new GameObject("Panel", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var img = go.AddComponent<Image>();
            img.sprite = UiArt.Rounded();
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = size.y < 30 ? 4f : 1.4f;
            img.color = c;
            img.raycastTarget = false;
            return go.transform;
        }

        /// A thin coloured line along the bottom edge of a panel.
        static void Border(Transform panel, Color c)
        {
            var rt = panel.GetComponent<RectTransform>();
            var line = Panel(panel, c, new Vector2(0.5f, 0), Vector2.zero, new Vector2(rt.sizeDelta.x - 28, 5));
            line.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 4);
        }

        static Image Icon(Transform parent, Sprite s, Vector2 anchor, Vector2 pos, float size)
        {
            var go = new GameObject("Icon", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = anchor.y == 1 ? new Vector2(0.5f, 1) : new Vector2(anchor.x == 0 ? 0 : 0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(size, size);
            var img = go.AddComponent<Image>();
            img.sprite = s;
            img.preserveAspect = true;
            img.raycastTarget = false;
            if (s == null) img.color = Color.clear;
            return img;
        }

        static Text Label(Transform parent, string text, int size, TextAnchor align, Vector2 pos, Vector2 box, Color c, Vector2 anchor, bool bold)
        {
            var go = new GameObject("Text", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = box;
            var t = go.AddComponent<Text>();
            t.font = bold ? Fx.Font : Fx.FontBody;
            t.text = text;
            t.fontSize = size;
            t.alignment = align;
            t.color = c;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        static void Outline(Text t, float px)
        {
            var s = t.gameObject.AddComponent<Outline>();
            s.effectColor = new Color(0.05f, 0.04f, 0.08f, 0.9f);
            s.effectDistance = new Vector2(px, -px);
            var sh = t.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0, 0, 0, 0.5f);
            sh.effectDistance = new Vector2(0, -px * 1.6f);
        }
    }

    /// Easing curves for UI motion.
    public static class Ease
    {
        public static float OutCubic(float t) { t = Mathf.Clamp01(t); return 1 - Mathf.Pow(1 - t, 3); }
        public static float OutBack(float t)
        {
            t = Mathf.Clamp01(t);
            const float c1 = 1.70158f, c3 = c1 + 1;
            return 1 + c3 * Mathf.Pow(t - 1, 3) + c1 * Mathf.Pow(t - 1, 2);
        }
    }
}
