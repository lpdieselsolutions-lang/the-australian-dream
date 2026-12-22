using UnityEngine;

namespace AD
{
    /// Smooth side-scroller camera with a little look-ahead, kept inside the level, plus screen shake.
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public partial class CameraFollow2D : MonoBehaviour
    {
        public Transform target;
        public float minX, maxX, groundY;
        public float smooth = 6f;
        Camera _cam;
        float _look;
        static float _shakeT, _shakeAmp;

        public static void Shake(float time, float amp) { _shakeT = time; _shakeAmp = amp; }

        void Awake() => _cam = GetComponent<Camera>();

        public void SnapTo()
        {
            if (target == null) return;
            transform.position = Desired();
        }

        Vector3 Desired()
        {
            float halfW = _cam.orthographicSize * _cam.aspect;
            float x = Mathf.Clamp(target.position.x + _look, minX + halfW, Mathf.Max(minX + halfW, maxX - halfW));
            // keep the ground near the bottom of the screen, follow upwards when the player climbs
            float baseY = groundY + _cam.orthographicSize - 1.6f;
            float y = Mathf.Max(baseY, target.position.y + 1.5f);
            return new Vector3(x, y, -10);
        }

        void LateUpdate()
        {
            if (target == null) return;
            var rb = target.GetComponent<Rigidbody2D>();
            float vx = rb != null ? rb.linearVelocity.x : 0;
            _look = Mathf.Lerp(_look, Mathf.Clamp(vx * 0.35f, -2.5f, 2.5f), Time.deltaTime * 2f);
            var pos = Vector3.Lerp(transform.position, Desired(), 1 - Mathf.Exp(-smooth * Time.deltaTime));
            if (_shakeT > 0)
            {
                _shakeT -= Time.deltaTime;
                pos += (Vector3)(Random.insideUnitCircle * _shakeAmp);
            }
            transform.position = pos;
        }
    }

    /// Background picture that scrolls slower than the world and repeats sideways.
    public class Parallax : MonoBehaviour
    {
        public Camera cam;
        public float follow = 0.75f;   // 1 = glued to the camera (far away), 0 = moves with the world
        public float camBaseY;         // camera height when standing on the main ground
        public float baseY;            // where the picture's bottom sits at that camera height
        SpriteRenderer[] _copies;
        float _width;

        public void Setup(Camera c, Sprite s, float groundY, float streetFraction, float cameraBaseY)
        {
            cam = c;
            camBaseY = cameraBaseY;
            if (_copies == null)
            {
                _copies = new SpriteRenderer[3];
                for (int i = 0; i < 3; i++)
                {
                    var go = new GameObject("bg" + i);
                    go.transform.SetParent(transform, false);
                    _copies[i] = go.AddComponent<SpriteRenderer>();
                    _copies[i].sortingOrder = -100;
                }
            }
            SetSprite(s, groundY, streetFraction);
        }

        public void SetSprite(Sprite s, float groundY, float streetFraction)
        {
            if (s == null) return;
            _width = s.bounds.size.x;
            baseY = groundY - streetFraction * s.bounds.size.y;
            for (int i = 0; i < 3; i++)
            {
                _copies[i].sprite = s;
                _copies[i].transform.localPosition = new Vector3((i - 1) * _width, 0, 0);
            }
        }

        void LateUpdate()
        {
            if (cam == null || _width <= 0) return;
            float camX = cam.transform.position.x;
            float bgX = camX * follow;
            float k = Mathf.Floor((camX - bgX) / _width + 0.5f);
            float y = baseY + (cam.transform.position.y - camBaseY) * 0.85f;
            transform.position = new Vector3(bgX + k * _width, y, 10);
            // mirror every other copy so the picture's left and right edges always meet cleanly
            for (int i = 0; i < 3; i++) _copies[i].flipX = (((int)k + i - 1) & 1) != 0;
        }
    }
}
