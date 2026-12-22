using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace AD
{
    /// The "finish" on the picture: colour grading, soft bloom and a vignette (URP post-processing),
    /// plus weather/dust drifting in front of the background and soft shadows under characters.
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public static partial class Look
    {
        static Volume _volume;
        static ColorAdjustments _grade;
        static Vignette _vignette;

        public static void Setup(Camera cam)
        {
            var data = cam.GetUniversalAdditionalCameraData();
            if (data != null) data.renderPostProcessing = true;
            if (_volume != null) return;

            var go = new GameObject("Post Processing");
            Object.DontDestroyOnLoad(go);
            _volume = go.AddComponent<Volume>();
            _volume.isGlobal = true;
            _volume.priority = 10;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            _volume.profile = profile;

            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(0.95f);
            bloom.intensity.Override(0.35f);
            bloom.scatter.Override(0.6f);

            _vignette = profile.Add<Vignette>(true);
            _vignette.intensity.Override(0.26f);
            _vignette.smoothness.Override(0.45f);

            _grade = profile.Add<ColorAdjustments>(true);
            _grade.contrast.Override(10f);
            _grade.saturation.Override(10f);
            _grade.postExposure.Override(0.05f);
        }

        /// Per-place mood: a slight colour tint (white = none).
        public static void Tint(Color c)
        {
            if (_grade != null) _grade.colorFilter.Override(c);
        }
    }

    /// Sky-coloured haze between the background picture and the level, so the playfield pops.
    public class Haze : MonoBehaviour
    {
        SpriteRenderer _sr, _bottom;
        Camera _cam;

        public static Haze Create(Camera cam)
        {
            var go = new GameObject("Haze");
            var h = go.AddComponent<Haze>();
            h._cam = cam;
            h._sr = go.AddComponent<SpriteRenderer>();
            h._sr.sprite = TilePainter.Solid(Color.white, "white");
            h._sr.sortingOrder = -50;
            var b = new GameObject("Haze bottom");
            b.transform.SetParent(go.transform, false);
            h._bottom = b.AddComponent<SpriteRenderer>();
            h._bottom.sprite = UiArt.VerticalGradient();
            h._bottom.sortingOrder = -49;
            return h;
        }

        public void SetColor(Color sky)
        {
            _sr.color = new Color(sky.r, sky.g, sky.b, 0.16f);
            var dark = Color.Lerp(sky, Color.black, 0.6f);
            _bottom.color = new Color(dark.r, dark.g, dark.b, 0.35f);
        }

        void LateUpdate()
        {
            if (_cam == null) return;
            float h = _cam.orthographicSize * 2, w = h * _cam.aspect;
            var p = _cam.transform.position;
            transform.position = new Vector3(p.x, p.y, 5);
            transform.localScale = new Vector3(w + 2, h + 2, 1);
            // darker band at the bottom of the screen (behind the ground) for depth
            _bottom.transform.localPosition = new Vector3(0, -0.25f, 0);
            _bottom.transform.localScale = new Vector3(1, 0.5f, 1);
        }
    }

    /// Ambient weather that drifts across the screen: rain, warm dust, sea sparkle, mist.
    public class Weather : MonoBehaviour
    {
        enum Kind { None, Rain, Dust, Sparkle, Storm }
        Camera _cam;
        Kind _kind;
        Transform[] _p;
        Vector2[] _v;
        SpriteRenderer[] _sr;
        const int N = 70;

        public static Weather Create(Camera cam)
        {
            var w = new GameObject("Weather").AddComponent<Weather>();
            w._cam = cam;
            w._p = new Transform[N];
            w._v = new Vector2[N];
            w._sr = new SpriteRenderer[N];
            var px = TilePainter.Solid(Color.white, "white");
            for (int i = 0; i < N; i++)
            {
                var go = new GameObject("w");
                go.transform.SetParent(w.transform, false);
                w._sr[i] = go.AddComponent<SpriteRenderer>();
                w._sr[i].sprite = px;
                w._sr[i].sortingOrder = 25;
                w._p[i] = go.transform;
            }
            w.Set("");
            return w;
        }

        public void Set(string theme)
        {
            _kind = theme switch
            {
                "nl" => Kind.Rain,
                "north" => Kind.Storm,
                "vietnam" or "hcmc" or "city" => Kind.Dust,
                "muine" or "bondi" or "suburb" => Kind.Sparkle,
                _ => Kind.None
            };
            for (int i = 0; i < N; i++) Respawn(i, true);
        }

        void Respawn(int i, bool anywhere)
        {
            if (_cam == null) return;
            float h = _cam.orthographicSize, w = h * _cam.aspect;
            var c = _cam.transform.position;
            bool on = _kind != Kind.None && (_kind != Kind.Sparkle || i < 30) && (_kind != Kind.Dust || i < 40);
            _sr[i].enabled = on;
            if (!on) return;
            float x = c.x + Random.Range(-w - 2, w + 2);
            float y = anywhere ? c.y + Random.Range(-h, h) : c.y + h + 1;
            _p[i].position = new Vector3(x, y, 0);
            switch (_kind)
            {
                case Kind.Rain:
                case Kind.Storm:
                    bool storm = _kind == Kind.Storm;
                    _v[i] = new Vector2(storm ? -6 : -3, storm ? -26 : -18);
                    _p[i].localScale = new Vector3(0.05f, storm ? 0.9f : 0.6f, 1);
                    _p[i].rotation = Quaternion.Euler(0, 0, storm ? -13 : -9);
                    _sr[i].color = new Color(0.8f, 0.88f, 1f, storm ? 0.4f : 0.3f);
                    break;
                case Kind.Dust:
                    _v[i] = new Vector2(Random.Range(0.2f, 0.8f), Random.Range(-0.2f, 0.3f));
                    float s = Random.Range(0.06f, 0.12f);
                    _p[i].localScale = new Vector3(s, s, 1);
                    _p[i].rotation = Quaternion.identity;
                    _sr[i].color = new Color(1f, 0.92f, 0.7f, Random.Range(0.25f, 0.5f));
                    break;
                case Kind.Sparkle:
                    _v[i] = new Vector2(Random.Range(-0.3f, 0.3f), Random.Range(0.1f, 0.4f));
                    float k = Random.Range(0.06f, 0.1f);
                    _p[i].localScale = new Vector3(k, k, 1);
                    _p[i].rotation = Quaternion.Euler(0, 0, 45);
                    _sr[i].color = new Color(1f, 1f, 0.9f, 0.5f);
                    break;
            }
        }

        void Update()
        {
            if (_cam == null || _kind == Kind.None) return;
            float h = _cam.orthographicSize, w = h * _cam.aspect;
            var c = _cam.transform.position;
            for (int i = 0; i < N; i++)
            {
                if (!_sr[i].enabled) continue;
                var p = _p[i].position + (Vector3)(_v[i] * Time.deltaTime);
                if (_kind == Kind.Sparkle)
                {
                    var col = _sr[i].color;
                    col.a = 0.25f + 0.3f * Mathf.Sin(Time.time * 4 + i);
                    _sr[i].color = col;
                }
                // wrap around the camera so the effect is always on screen
                if (p.y < c.y - h - 1) { Respawn(i, false); continue; }
                if (p.y > c.y + h + 1) p.y -= 2 * h + 2;
                if (p.x < c.x - w - 2) p.x += 2 * w + 4;
                if (p.x > c.x + w + 2) p.x -= 2 * w + 4;
                _p[i].position = p;
            }
        }
    }

    /// Soft oval shadow on the ground under a character.
    public class GroundShadow : MonoBehaviour
    {
        SpriteRenderer _sr;
        float _width;

        public static void Attach(Transform owner, float width)
        {
            var go = new GameObject("Shadow");
            go.transform.SetParent(owner, false);
            var s = go.AddComponent<GroundShadow>();
            s._width = width;
            s._sr = go.AddComponent<SpriteRenderer>();
            s._sr.sprite = UiArt.Oval();
            s._sr.sortingOrder = 4;
            s._sr.color = new Color(0, 0, 0, 0.32f);
        }

        void LateUpdate()
        {
            var from = transform.parent.position + Vector3.up * 0.3f;
            RaycastHit2D best = default;
            foreach (var h in Physics2D.RaycastAll(from, Vector2.down, 8f))
                if (!h.collider.isTrigger && h.collider.attachedRigidbody == null) { best = h; break; }
            if (best.collider == null) { _sr.enabled = false; return; }
            _sr.enabled = true;
            float d = from.y - 0.3f - best.point.y;
            float k = Mathf.Clamp01(1 - d / 5f);
            transform.position = new Vector3(transform.parent.position.x, best.point.y + 0.02f, 0);
            transform.localScale = new Vector3(_width * (0.5f + 0.5f * k), 0.28f * (0.5f + 0.5f * k), 1);
            _sr.color = new Color(0, 0, 0, 0.32f * k);
        }
    }

    /// Small generated UI shapes: rounded panels, ovals, gradients.
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public static partial class UiArt
    {
        static Sprite _rounded, _oval, _grad;

        /// White rounded rectangle, 9-sliced so it stretches cleanly.
        public static Sprite Rounded()
        {
            if (_rounded != null) return _rounded;
            const int S = 64, R = 18;
            var t = new Texture2D(S, S, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float dx = Mathf.Max(0, Mathf.Max(R - x - 0.5f, x + 0.5f - (S - R))), dy = Mathf.Max(0, Mathf.Max(R - y - 0.5f, y + 0.5f - (S - R)));
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                t.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(R - d + 0.5f)));
            }
            t.Apply();
            return _rounded = Sprite.Create(t, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect, new Vector4(R, R, R, R));
        }

        public static Sprite Oval()
        {
            if (_oval != null) return _oval;
            const int W = 32, H = 32;
            var t = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float dx = (x + 0.5f) / W * 2 - 1, dy = (y + 0.5f) / H * 2 - 1;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                t.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01((1 - d) * 2.5f)));
            }
            t.Apply();
            return _oval = Sprite.Create(t, new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f), W);
        }

        /// 1 unit square: opaque at the bottom, fading to clear at the top.
        public static Sprite VerticalGradient()
        {
            if (_grad != null) return _grad;
            var t = new Texture2D(64, 64, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++) t.SetPixel(x, y, new Color(1, 1, 1, Mathf.Pow(1 - y / 63f, 1.6f)));
            t.Apply();
            return _grad = Sprite.Create(t, new Rect(0, 0, 64, 64), new Vector2(0.5f, 0.5f), 64f, 0, SpriteMeshType.FullRect);
        }
    }
}
