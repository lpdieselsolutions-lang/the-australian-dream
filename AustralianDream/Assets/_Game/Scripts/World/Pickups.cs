using UnityEngine;

namespace AD
{
    public enum PickupKind { Coin, Postcard, Checkpoint }

    /// Coins, memory postcards and checkpoint flags.
    public class Pickup : MonoBehaviour
    {
        public PickupKind kind;
        public int postcardIndex;
        SpriteRenderer _sr;
        Vector3 _base;
        bool _taken;
        float _phase;

        public void Init(PickupKind k, Sprite s, int index = 0)
        {
            kind = k; postcardIndex = index;
            _sr = gameObject.AddComponent<SpriteRenderer>();
            _sr.sprite = s;
            _sr.sortingOrder = 12;
            var col = gameObject.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = k == PickupKind.Checkpoint ? 0.8f : 0.45f;
            col.offset = new Vector2(0, k == PickupKind.Checkpoint ? 1f : 0.4f);
            _base = transform.position;
            _phase = transform.position.x * 0.7f;
        }

        void Update()
        {
            if (_taken || kind == PickupKind.Checkpoint) return;
            var gm = GameManager.I;
            if (kind == PickupKind.Coin && gm != null && gm.MagnetOn)
            {
                var target = gm.PlayerPos + Vector3.up * 0.8f;
                if (Vector3.Distance(_base, target) < 5.5f)
                    _base = Vector3.MoveTowards(_base, target, Time.deltaTime * (8f + 10f / Mathf.Max(0.5f, Vector3.Distance(_base, target))));
            }
            float t = Time.time * 2.5f + _phase;
            transform.position = _base + Vector3.up * Mathf.Sin(t) * 0.12f;
            if (kind == PickupKind.Coin) transform.localScale = new Vector3(Mathf.Abs(Mathf.Cos(t * 0.8f)) * 0.8f + 0.2f, 1, 1);
            else transform.rotation = Quaternion.Euler(0, 0, Mathf.Sin(t) * 8f);
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (_taken || other.GetComponent<PlayerController2D>() == null) return;
            var gm = GameManager.I;
            switch (kind)
            {
                case PickupKind.Coin:
                    _taken = true;
                    gm.CollectCoin(transform.position);
                    Fx.Burst(transform.position + Vector3.up * 0.4f, new Color(1f, 0.85f, 0.2f), 10, 3.5f);
                    Fx.Burst(transform.position + Vector3.up * 0.4f, new Color(1f, 1f, 0.85f), 4, 5f);
                    Destroy(gameObject);
                    break;
                case PickupKind.Postcard:
                    _taken = true;
                    Sfx.Play("postcard", 0.4f);
                    Fx.Burst(transform.position + Vector3.up * 0.4f, new Color(1f, 0.5f, 0.6f), 14, 4f);
                    gm.CollectPostcard(postcardIndex);
                    Destroy(gameObject);
                    break;
                case PickupKind.Checkpoint:
                    if (gm.SetCheckpoint(transform.position))
                    {
                        Sfx.Play("checkpoint", 0.4f);
                        _sr.color = new Color(1f, 1f, 0.7f);
                        Fx.Burst(transform.position + Vector3.up * 1.5f, new Color(0.3f, 0.9f, 0.4f), 12, 4f);
                        Fx.FloatText("Checkpoint!", transform.position + Vector3.up * 2.6f, Color.white);
                    }
                    break;
            }
        }
    }
}
