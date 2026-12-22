using UnityEngine;

namespace AD
{
    /// A "hurdle": walks back and forth on its ledge (or flies in a wave). Jump on it to beat it,
    /// bump into it and it costs you money.
    public class Enemy2D : MonoBehaviour
    {
        public EnemyData data;
        SpriteRenderer _sr;
        Vector3 _origin;
        float _dir = -1, _t, _speed;
        bool _dead;

        public void Init(EnemyData d, Sprite sprite)
        {
            data = d;
            _sr = gameObject.AddComponent<SpriteRenderer>();
            _sr.sprite = sprite;
            _sr.sortingOrder = 15;
            var rb = gameObject.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            var col = gameObject.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            var size = sprite.bounds.size;
            col.size = new Vector2(size.x * 0.8f, size.y * 0.8f);
            col.offset = new Vector2(0, size.y * 0.45f);
            _speed = d.speed / 32f;
            if (!d.fly) SnapToGround();
            _origin = transform.position;
            _t = Random.value * 10f;
            if (!d.fly) GroundShadow.Attach(transform, size.x * 0.7f);
        }

        static RaycastHit2D Solid(Vector2 from, Vector2 dir, float dist)
        {
            foreach (var h in Physics2D.RaycastAll(from, dir, dist))
                if (!h.collider.isTrigger && h.collider.attachedRigidbody == null) return h;
            return default;
        }

        void SnapToGround()
        {
            var hit = Solid(transform.position + Vector3.up * 0.5f, Vector2.down, 20f);
            if (hit.collider != null) transform.position = new Vector3(transform.position.x, hit.point.y, 0);
        }

        void Update()
        {
            if (_dead || GameManager.I == null || !GameManager.I.Playing) return;
            _t += Time.deltaTime;
            var p = transform.position;
            if (data.fly)
            {
                float range = Mathf.Max(1f, data.range / 32f);
                p.x = _origin.x + Mathf.Sin(_t * _speed / range) * range;
                p.y = _origin.y + Mathf.Sin(_t * 3f) * 0.3f;
                _sr.flipX = Mathf.Cos(_t * _speed / range) > 0;
            }
            else
            {
                float step = _dir * _speed * Time.deltaTime;
                Vector2 ahead = new Vector2(p.x + _dir * 0.6f, p.y + 0.3f);
                bool wall = Solid(ahead, new Vector2(_dir, 0), 0.2f).collider != null;
                bool floor = Solid(ahead, Vector2.down, 0.8f).collider != null;
                if (wall || !floor) _dir = -_dir;
                else p.x += step;
                _sr.flipX = _dir > 0;   // sprites face left
                p.y = _origin.y + Mathf.Abs(Mathf.Sin(_t * 10f)) * 0.06f; // little waddle
            }
            transform.position = p;
            bool friendly = !string.IsNullOrEmpty(data.harmlessIf) && GameManager.I.State.HasFlag(data.harmlessIf);
            _sr.color = friendly ? new Color(1f, 0.85f, 0.95f) : Color.white;
        }

        void OnTriggerStay2D(Collider2D other)
        {
            if (_dead) return;
            var player = other.GetComponent<PlayerController2D>();
            if (player == null || GameManager.I == null || !GameManager.I.Playing) return;

            bool falling = player.Velocity.y < 0.5f;
            bool above = other.bounds.min.y > transform.position.y + _sr.bounds.size.y * 0.45f;
            if (falling && above)
            {
                Stomp(player);
                return;
            }
            if (player.Invulnerable) return;

            if (!string.IsNullOrEmpty(data.harmlessIf) && GameManager.I.State.HasFlag(data.harmlessIf))
            {
                if (!string.IsNullOrEmpty(data.friendlyText)) GameManager.I.Say(data.friendlyText, "#ff9ecf");
                player.Hurt(transform.position); // still bumps you, no cost
                return;
            }
            if (GameManager.I.TryShield(transform.position)) { player.Hurt(transform.position, false); KnockOut(); return; }
            player.Hurt(transform.position);
            if (data.cost > 0) GameManager.I.AddMoney(-data.cost, transform.position);
            GameManager.I.Say(data.hitText, "#ffb4a2");
        }

        void Stomp(PlayerController2D player)
        {
            _dead = true;
            player.Bounce();
            Sfx.Play("stomp", 0.4f);
            Fx.Burst(transform.position + Vector3.up * 0.5f, new Color(1, 1, 1, 0.9f), 10);
            Fx.FloatText(data.stompText, transform.position + Vector3.up * 1.6f, new Color(0.62f, 0.94f, 0.1f));
            CameraFollow2D.Shake(0.12f, 0.12f);
            GameManager.I.OnStomp(transform.position);
            StartCoroutine(Squish());
        }

        /// Knocked away (by a box bump or a shield): spins off the screen, no reward.
        public void KnockOut()
        {
            if (_dead) return;
            _dead = true;
            GetComponent<Collider2D>().enabled = false;
            Sfx.Play("stomp", 0.3f);
            StartCoroutine(Fly());
        }

        System.Collections.IEnumerator Fly()
        {
            var v = new Vector2(Random.Range(-3f, 3f), 10f);
            for (float t = 0; t < 1.2f; t += Time.deltaTime)
            {
                v.y -= 30 * Time.deltaTime;
                transform.position += (Vector3)(v * Time.deltaTime);
                transform.Rotate(0, 0, 540 * Time.deltaTime);
                yield return null;
            }
            Destroy(gameObject);
        }

        System.Collections.IEnumerator Squish()
        {
            GetComponent<Collider2D>().enabled = false;
            float t = 0;
            var s = transform.localScale;
            while (t < 0.25f)
            {
                t += Time.deltaTime;
                transform.localScale = new Vector3(s.x * (1 + t * 2), s.y * (1 - t * 3.5f), 1);
                yield return null;
            }
            Destroy(gameObject);
        }
    }
}
