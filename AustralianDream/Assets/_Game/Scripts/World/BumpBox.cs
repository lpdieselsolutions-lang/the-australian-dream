using UnityEngine;

namespace AD
{
    /// A floating box you hit from below. "?" boxes spit out up to 5 coins, "!" boxes give a power-up.
    public class BumpBox : MonoBehaviour
    {
        public const int CoinsPerBox = 5;
        public bool power;
        int _left;
        SpriteRenderer _sr;
        Transform _visual;
        Sprite _used;
        BoxCollider2D _col;
        float _bumpT;

        public void Init(bool isPower, Sprite full, Sprite used)
        {
            power = isPower;
            _left = isPower ? 1 : CoinsPerBox;
            _used = used;
            _visual = new GameObject("Visual").transform;
            _visual.SetParent(transform, false);
            _sr = _visual.gameObject.AddComponent<SpriteRenderer>();
            _sr.sprite = full;
            _sr.sortingOrder = 6;
            if (full != null)
            {
                float s = 1f / Mathf.Max(full.bounds.size.x, full.bounds.size.y);
                _visual.localScale = Vector3.one * s;
            }
            _col = gameObject.AddComponent<BoxCollider2D>();
            _col.size = new Vector2(1, 1);
            _col.offset = new Vector2(0, 0.5f);
        }

        void OnCollisionEnter2D(Collision2D c)
        {
            if (_left <= 0 || c.collider.GetComponent<PlayerController2D>() == null) return;
            // only a hit from underneath counts
            if (c.collider.bounds.max.y > _col.bounds.min.y + 0.2f) return;
            Bump();
        }

        void Bump()
        {
            var gm = GameManager.I;
            if (gm == null || !gm.Playing) return;
            _left--;
            _bumpT = 0.18f;
            Sfx.Play("bump", 0.35f);
            var top = transform.position + Vector3.up * 1.2f;
            if (power) gm.GivePower("random", 0, top);
            else
            {
                gm.CollectCoin(top);
                CoinPop.Spawn(top);
            }
            if (_left <= 0 && _used != null)
            {
                _sr.sprite = _used;
                float s = 1f / Mathf.Max(_used.bounds.size.x, _used.bounds.size.y);
                _visual.localScale = Vector3.one * s;
            }
            // a hurdle standing on the box gets knocked off
            foreach (var h in Physics2D.OverlapBoxAll(transform.position + Vector3.up * 1.3f, new Vector2(0.9f, 0.5f), 0))
                h.GetComponent<Enemy2D>()?.KnockOut();
        }

        void Update()
        {
            if (_bumpT <= 0) { _visual.localPosition = Vector3.zero; return; }
            _bumpT -= Time.deltaTime;
            _visual.localPosition = Vector3.up * Mathf.Sin(_bumpT / 0.18f * Mathf.PI) * 0.3f;
        }
    }

    /// The little coin that pops out of a box and spins away.
    public class CoinPop : MonoBehaviour
    {
        float _t, _vy = 9f;

        public static void Spawn(Vector3 at)
        {
            var go = new GameObject("coin pop");
            go.transform.position = at;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Art.Get("coin");
            sr.sortingOrder = 13;
            go.AddComponent<CoinPop>();
        }

        void Update()
        {
            _t += Time.deltaTime;
            _vy -= 30 * Time.deltaTime;
            transform.position += Vector3.up * _vy * Time.deltaTime;
            transform.localScale = new Vector3(Mathf.Abs(Mathf.Cos(_t * 18)), 1, 1);
            if (_t > 0.55f)
            {
                Fx.Burst(transform.position, new Color(1f, 0.85f, 0.2f), 6, 3f);
                Destroy(gameObject);
            }
        }
    }
}
