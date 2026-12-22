using UnityEngine;
using UnityEngine.UI;

namespace AD
{
    /// The on-screen stuff: money and postcard counters, place names, speech toasts,
    /// and the big story/postcard cards. All built in code so there's nothing to wire up.
    public class UIManager : MonoBehaviour
    {
        Text _extra;
        Text _money, _postcards, _chapter, _zone, _toast, _cardTitle, _cardBody, _cardHint;
        GameObject _toastPanel, _card, _hud;
        Image _cardPanel, _cardStripe, _fade;
        CanvasGroup _zoneGroup;
        float _toastT, _zoneT;
        int _shownMoney, _targetMoney;
        ChapterData _ch;

        public static readonly Color Ink = new(0.13f, 0.11f, 0.10f);
        public static readonly Color Paper = new(0.98f, 0.95f, 0.88f);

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
            var hudPanel = Panel(_hud.transform, new Color(0, 0, 0, 0.45f), new Vector2(0, 1), new Vector2(30, -30), new Vector2(430, 150));
            _money = Label(hudPanel, "", 54, TextAnchor.MiddleLeft, new Vector2(24, -10), new Vector2(400, 70), Color.white);
            _postcards = Label(hudPanel, "", 30, TextAnchor.MiddleLeft, new Vector2(24, -80), new Vector2(400, 50), new Color(1f, 0.8f, 0.85f));
            _extra = Label(hudPanel, "", 28, TextAnchor.UpperLeft, new Vector2(24, -135), new Vector2(400, 200), new Color(0.75f, 0.95f, 1f));
            Shadow(_extra);
            _chapter = Label(_hud.transform, "", 30, TextAnchor.UpperRight, new Vector2(-30, -30), new Vector2(900, 50), Color.white, new Vector2(1, 1));
            Shadow(_chapter);

            var zoneGo = new GameObject("Zone", typeof(RectTransform));
            zoneGo.transform.SetParent(_hud.transform, false);
            _zoneGroup = zoneGo.AddComponent<CanvasGroup>();
            _zone = Label(zoneGo.transform, "", 46, TextAnchor.MiddleCenter, new Vector2(0, -200), new Vector2(1600, 80), Color.white, new Vector2(0.5f, 1));
            Shadow(_zone);
            _zoneGroup.alpha = 0;

            // ---- toast (someone says something) ----
            var toast = Panel(root, new Color(0.08f, 0.07f, 0.1f, 0.86f), new Vector2(0.5f, 1), new Vector2(0, -30), new Vector2(980, 130));
            _toastPanel = toast.gameObject;
            _toast = Label(toast, "", 34, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(930, 120), Color.white, new Vector2(0.5f, 0.5f));
            _toastPanel.SetActive(false);

            // ---- big card (story pages, postcards, title, pause) ----
            _card = new GameObject("Card", typeof(RectTransform));
            _card.transform.SetParent(root, false);
            Stretch(_card.GetComponent<RectTransform>());
            var dim = _card.AddComponent<Image>();
            dim.color = new Color(0.03f, 0.03f, 0.06f, 0.82f);
            var paper = Panel(_card.transform, Paper, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1240, 700));
            _cardPanel = paper.GetComponent<Image>();
            var stripe = Panel(paper, new Color(0.9f, 0.45f, 0.3f), new Vector2(0.5f, 1), new Vector2(0, 0), new Vector2(1240, 18));
            _cardStripe = stripe.GetComponent<Image>();
            _cardTitle = Label(paper, "", 40, TextAnchor.UpperCenter, new Vector2(0, -50), new Vector2(1120, 70), new Color(0.75f, 0.32f, 0.2f), new Vector2(0.5f, 1));
            _cardTitle.fontStyle = FontStyle.Bold;
            _cardBody = Label(paper, "", 46, TextAnchor.MiddleCenter, new Vector2(0, 10), new Vector2(1080, 480), Ink, new Vector2(0.5f, 0.5f));
            _cardBody.lineSpacing = 1.15f;
            _cardHint = Label(paper, "", 28, TextAnchor.LowerCenter, new Vector2(0, 40), new Vector2(1120, 50), new Color(0.45f, 0.4f, 0.35f), new Vector2(0.5f, 0));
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
        public void SetMoney(int money) => _targetMoney = money;
        public void SetExtra(string text) => _extra.text = text ?? "";
        public void SetPostcards(int found, int total) => _postcards.text = total > 0 ? $"Postcards  {found} / {total}" : "";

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
            _toastPanel.SetActive(true);
        }

        public void HideToast() { _toastT = 0; _toastPanel.SetActive(false); }

        /// kind: "story", "good", "bad", "ugly", "title", "pause"
        public void ShowCard(string title, string body, string hint, string kind = "story")
        {
            _card.SetActive(true);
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
            _cardBody.fontSize = kind == "title" ? 84 : body != null && body.Length > 160 ? 40 : 46;
            _cardBody.fontStyle = kind == "title" ? FontStyle.Bold : FontStyle.Normal;
            _cardBody.transform.localScale = Vector3.one * 0.96f;
        }

        public void HideCard() => _card.SetActive(false);
        public bool CardOpen => _card.activeSelf;

        public float FadeAlpha => _fade.color.a;
        public void SetFade(float a) => _fade.color = new Color(0, 0, 0, Mathf.Clamp01(a));

        // ------------------------------------------------------------------ update

        void Update()
        {
            if (_toastT > 0)
            {
                _toastT -= Time.unscaledDeltaTime;
                if (_toastT <= 0) _toastPanel.SetActive(false);
            }
            if (_zoneT > 0)
            {
                _zoneT -= Time.unscaledDeltaTime;
                _zoneGroup.alpha = Mathf.Clamp01(Mathf.Min(_zoneT, 3.5f - _zoneT) * 2.5f);
            }
            if (_shownMoney != _targetMoney)
            {
                int step = Mathf.Max(1, Mathf.Abs(_targetMoney - _shownMoney) / 8);
                _shownMoney += _targetMoney > _shownMoney ? step : -step;
                if (Mathf.Abs(_targetMoney - _shownMoney) < step) _shownMoney = _targetMoney;
                RefreshMoney();
            }
            if (_card.activeSelf)
                _cardBody.transform.localScale = Vector3.Lerp(_cardBody.transform.localScale, Vector3.one, Time.unscaledDeltaTime * 10);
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
            img.color = c;
            return go.transform;
        }

        static Text Label(Transform parent, string text, int size, TextAnchor align, Vector2 pos, Vector2 box, Color c, Vector2? anchor = null)
        {
            var go = new GameObject("Text", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            var a = anchor ?? new Vector2(0, 1);
            rt.anchorMin = rt.anchorMax = rt.pivot = a;
            rt.anchoredPosition = pos;
            rt.sizeDelta = box;
            var t = go.AddComponent<Text>();
            t.font = Fx.Font;
            t.text = text;
            t.fontSize = size;
            t.alignment = align;
            t.color = c;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        static void Shadow(Text t)
        {
            var s = t.gameObject.AddComponent<Shadow>();
            s.effectColor = new Color(0, 0, 0, 0.8f);
            s.effectDistance = new Vector2(3, -3);
        }
    }
}
