using UnityEngine;

namespace AD
{
    /// Little bits of juice: dust puffs, sparkle bursts and floating "+A$5" text.
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public static partial class Fx
    {
        static Sprite _px;
        static Font _font;

        public static Font Font => _font != null ? _font : (_font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));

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
            tm.fontSize = 48;
            tm.characterSize = 0.06f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.color = c;
            tm.GetComponent<MeshRenderer>().sortingOrder = 40;
            var p = go.AddComponent<Particle>();
            p.vel = new Vector2(0, 1.5f);
            p.life = 1.1f;
            p.text = tm;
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
