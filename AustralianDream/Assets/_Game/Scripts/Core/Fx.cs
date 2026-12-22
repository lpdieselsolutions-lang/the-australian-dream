using UnityEngine;

namespace AD
{
    /// Little bits of juice: dust puffs, sparkle bursts and floating "+A$5" text.
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public static partial class Fx
    {
        static Sprite _px;
        static Font _font, _fontBody;

        /// Rubik (bold for headings and numbers, regular for reading text). Falls back to Unity's built-in font.
        public static Font Font => _font != null ? _font : (_font = Resources.Load<Font>("Fonts/Rubik-Bold") ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));
        public static Font FontBody => _fontBody != null ? _fontBody : (_fontBody = Resources.Load<Font>("Fonts/Rubik-Regular") ?? Font);

        static Sprite Pixel()
        {
            if (_px != null) return _px;
            var t = new Texture2D(2, 2) { filterMode = FilterMode.Point };
            t.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
            t.Apply();
            return _px = Sprite.Create(t, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f), 16);
        }

        public static void Dust(Vector3 at, int n) => Burst(at + Vector3.up * 0.1f, new Color(0.9f, 0.85f, 0.75f, 0.8f), n, 2.5f, true);

        public static void Burst(Vector3 at, Color c, int n, float speed = 5f, bool ground = false)
        {
            for (int i = 0; i < n; i++)
            {
                var go = new GameObject("fx");
                go.transform.position = at;
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = Pixel();
                sr.color = c;
                sr.sortingOrder = 30;
                var p = go.AddComponent<Particle>();
                float a = ground ? Random.Range(0.1f, 0.9f) * Mathf.PI : Random.value * Mathf.PI * 2;
                p.vel = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * speed * Random.Range(0.4f, 1f);
                if (ground) p.vel.y *= 0.4f;
                p.life = Random.Range(0.3f, 0.6f);
                p.gravity = ground ? 0 : 12f;
            }
        }

        public static void FloatText(string text, Vector3 at, Color c)
        {
            if (string.IsNullOrEmpty(text)) return;
            var go = new GameObject("floatText");
            go.transform.position = at;
            var tm = go.AddComponent<TextMesh>();
            tm.text = text;
            tm.font = Font;
            tm.GetComponent<MeshRenderer>().sharedMaterial = Font.material;
            tm.fontSize = 64;
            tm.characterSize = 0.075f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.color = c;
            tm.GetComponent<MeshRenderer>().sortingOrder = 40;
            var p = go.AddComponent<Particle>();
            p.vel = new Vector2(0, 1.5f);
            p.life = 1.1f;
            p.text = tm;
        }

        /// Big punchy text that pops in with an overshoot, hangs, then floats away (combos, power-ups).
        public static void PopText(string text, Vector3 at, Color c, float seconds = 1f)
        {
            var go = new GameObject("popText");
            go.transform.position = at;
            var outline = MakeText(go.transform, text, new Color(0.05f, 0.04f, 0.08f, 0.9f), 39, new Vector3(0.05f, -0.05f, 0));
            var tm = MakeText(go.transform, text, c, 40, Vector3.zero);
            var p = go.AddComponent<Pop>();
            p.life = seconds;
            p.texts = new[] { tm, outline };
        }

        static TextMesh MakeText(Transform parent, string text, Color c, int order, Vector3 offset)
        {
            var go = new GameObject("t");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = offset;
            var tm = go.AddComponent<TextMesh>();
            tm.text = text;
            tm.font = Font;
            tm.GetComponent<MeshRenderer>().sharedMaterial = Font.material;
            tm.fontSize = 64;
            tm.characterSize = 0.06f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.color = c;
            tm.GetComponent<MeshRenderer>().sortingOrder = order + 2;
            return tm;
        }

        class Pop : MonoBehaviour
        {
            public float life;
            public TextMesh[] texts;
            float _t;
            Color[] _base;

            void Update()
            {
                if (_base == null) { _base = new Color[texts.Length]; for (int i = 0; i < texts.Length; i++) _base[i] = texts[i].color; }
                _t += Time.unscaledDeltaTime;
                float s = Ease.OutBack(Mathf.Clamp01(_t / 0.25f));
                transform.localScale = Vector3.one * s;
                if (_t > life * 0.6f) transform.position += Vector3.up * Time.unscaledDeltaTime * 1.5f;
                float a = Mathf.Clamp01((life - _t) / (life * 0.4f));
                for (int i = 0; i < texts.Length; i++) { var c = _base[i]; c.a *= a; texts[i].color = c; }
                if (_t >= life) Destroy(gameObject);
            }
        }

        class Particle : MonoBehaviour
        {
            public Vector2 vel;
            public float life, gravity;
            public TextMesh text;
            float _t;
            SpriteRenderer _sr;

            void Start() => _sr = GetComponent<SpriteRenderer>();

            void Update()
            {
                _t += Time.deltaTime;
                vel.y -= gravity * Time.deltaTime;
                transform.position += (Vector3)(vel * Time.deltaTime);
                float k = 1 - _t / life;
                if (_sr != null) { var c = _sr.color; c.a = k; _sr.color = c; }
                if (text != null) { var c = text.color; c.a = Mathf.Clamp01(k * 2); text.color = c; }
                if (_t >= life) Destroy(gameObject);
            }
        }
    }
}
