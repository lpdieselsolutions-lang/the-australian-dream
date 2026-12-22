using UnityEngine;

namespace AD
{
    /// The backpacker. Tight platformer controls: acceleration, coyote time, jump buffering,
    /// variable jump height, faster falling, squash and stretch, and a hurt knockback.
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
    public class PlayerController2D : MonoBehaviour
    {
        [Header("Movement")]
        public float runSpeed = 7f;
        public float accel = 60f;
        public float decel = 70f;
        public float airControl = 0.75f;
        [Header("Jump")]
        public float jumpHeight = 4.3f;
        public float gravity = 42f;
        public float fallMultiplier = 1.6f;
        public float jumpCutMultiplier = 2.6f;
        public float coyoteTime = 0.1f;
        public float jumpBuffer = 0.12f;
        public float maxFall = 22f;
        [Header("Sprint and drop")]
        public float sprintMultiplier = 1.6f;
        public float doubleTapTime = 0.3f;
        public float dropTime = 0.35f;

        public float SpeedMultiplier { get; set; } = 1f;
        /// Power-up speed boost (1 = none).
        public float Boost { get; set; } = 1f;
        /// Shows the shield bubble.
        public bool ShieldOn { get; set; }
        SpriteRenderer _bubble;
        public bool Frozen { get; set; }
        public bool Grounded { get; private set; }
        public Vector2 Velocity => _rb.linearVelocity;
        public bool Sprinting { get; private set; }

        Rigidbody2D _rb;
        BoxCollider2D _col;
        SpriteRenderer _sr;
        Transform _visual;
        Sprite[] _walk;
        Sprite _idle, _jump;

        float _coyote, _buffer, _invuln, _animT, _hurtLock;
        bool _jumping;
        Vector3 _squash = Vector3.one;
        int _groundMask;
        Collider2D _groundCol;
        float _lastDown = -9, _lastLeft = -9, _lastRight = -9, _dustT;
        bool _tapSprint;

        public void Init(Sprite idle, Sprite[] walk, Sprite jump)
        {
            _idle = idle; _walk = walk; _jump = jump;
            _rb = GetComponent<Rigidbody2D>();
            _col = GetComponent<BoxCollider2D>();
            _rb.gravityScale = 0;
            _rb.freezeRotation = true;
            _rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            _rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            _col.size = new Vector2(0.9f, 1.55f);
            _col.offset = new Vector2(0, 0.78f);
            var mat = new PhysicsMaterial2D("player") { friction = 0, bounciness = 0 };
            _col.sharedMaterial = mat;

            _visual = new GameObject("Visual").transform;
            _visual.SetParent(transform, false);
            _sr = _visual.gameObject.AddComponent<SpriteRenderer>();
            _sr.sprite = idle;
            _sr.sortingOrder = 20;
            _groundMask = LayerMask.GetMask("Default");
            GroundShadow.Attach(transform, 1.1f);

            var bub = new GameObject("Shield bubble");
            bub.transform.SetParent(transform, false);
            bub.transform.localPosition = new Vector3(0, 0.85f, 0);
            _bubble = bub.AddComponent<SpriteRenderer>();
            _bubble.sprite = UiArt.Oval();
            _bubble.sortingOrder = 21;
            _bubble.enabled = false;
        }

        /// Swap the look (for example: hop on a motorbike). colliderWidth in tiles.
        public void SetLook(Sprite idle, Sprite[] walk, Sprite jump, float colliderWidth = 0.9f)
        {
            _idle = idle; _walk = walk; _jump = jump;
            _col.size = new Vector2(colliderWidth, 1.55f);
            _sr.sprite = idle;
        }

        public bool Invulnerable => _invuln > 0;

        void Update()
        {
            if (_rb == null) return;
            if (Frozen) { _rb.linearVelocity = Vector2.zero; Animate(0); return; }

            _invuln -= Time.deltaTime;
            _hurtLock -= Time.deltaTime;
            Grounded = CheckGround();
            _coyote = Grounded ? coyoteTime : _coyote - Time.deltaTime;
            _buffer = Controls.JumpPressed ? jumpBuffer : _buffer - Time.deltaTime;

            // double tap down on a floating platform: drop through it
            if (Controls.DownPressed)
            {
                if (Time.time - _lastDown < doubleTapTime && Grounded && _groundCol != null && _groundCol.usedByEffector)
                    StartCoroutine(DropThrough(_groundCol));
                _lastDown = Time.time;
            }

            var v = _rb.linearVelocity;
            float input = _hurtLock > 0 ? 0 : Controls.Horizontal;

            // sprint: hold Shift, or double tap a direction (lasts until you let go)
            if (Controls.LeftPressed) { if (Time.time - _lastLeft < doubleTapTime) _tapSprint = true; _lastLeft = Time.time; }
            if (Controls.RightPressed) { if (Time.time - _lastRight < doubleTapTime) _tapSprint = true; _lastRight = Time.time; }
            if (Mathf.Abs(input) < 0.01f) _tapSprint = false;
            Sprinting = Mathf.Abs(input) > 0.01f && (Controls.SprintHeld || _tapSprint);

            float target = input * runSpeed * SpeedMultiplier * Boost * (Sprinting ? sprintMultiplier : 1f);
            if (Boost > 1 && Mathf.Abs(v.x) > 1 && (_dustT -= Time.deltaTime) <= 0) { _dustT = 0.06f; Fx.Burst(transform.position + Vector3.up * 0.8f, new Color(1f, 0.85f, 0.4f, 0.7f), 1, 1f); }
            if (Sprinting && Grounded && (_dustT -= Time.deltaTime) <= 0) { _dustT = 0.12f; Fx.Dust(transform.position, 1); }
            float rate = (Mathf.Abs(target) > 0.01f ? accel : decel) * (Grounded ? 1 : airControl);
            v.x = Mathf.MoveTowards(v.x, target, rate * Time.deltaTime);

            if (_buffer > 0 && _coyote > 0)
            {
                v.y = Mathf.Sqrt(2 * gravity * jumpHeight * (Boost > 1 ? 1.15f : 1f));
                _buffer = 0; _coyote = 0; _jumping = true;
                _squash = new Vector3(0.75f, 1.3f, 1);
                Sfx.Play("jump", 0.35f);
                Fx.Dust(transform.position, 4);
            }

            float g = gravity;
            if (v.y < 0) g *= fallMultiplier;
            else if (_jumping && !Controls.JumpHeld) g *= jumpCutMultiplier;
            v.y = Mathf.Max(v.y - g * Time.deltaTime, -maxFall);
            if (v.y <= 0) _jumping = false;

            _rb.linearVelocity = v;
            if (Mathf.Abs(input) > 0.01f) _sr.flipX = input < 0;
            Animate(v.x);
        }

        System.Collections.IEnumerator DropThrough(Collider2D platform)
        {
            Physics2D.IgnoreCollision(_col, platform, true);
            _rb.position += Vector2.down * 0.1f;
            _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, -3f);
            Grounded = false;
            yield return new WaitForSeconds(dropTime);
            if (platform != null) Physics2D.IgnoreCollision(_col, platform, false);
        }

        bool _wasGrounded;
        bool CheckGround()
        {
            if (_rb.linearVelocity.y > 0.1f) { _wasGrounded = false; return false; }
            var b = _col.bounds;
            bool g = false;
            _groundCol = null;
            var hits = Physics2D.BoxCastAll(new Vector2(b.center.x, b.min.y + 0.1f), new Vector2(b.size.x * 0.9f, 0.1f), 0, Vector2.down, 0.12f, _groundMask);
            foreach (var hit in hits)
            {
                if (hit.collider == null || hit.collider.isTrigger || hit.collider.attachedRigidbody == _rb) continue;
                if (hit.collider.GetComponent<Enemy2D>() != null) continue;
                // one-way platforms only count when we are above them
                if (hit.collider.usedByEffector && b.min.y < hit.collider.bounds.max.y - 0.15f) continue;
                if (Physics2D.GetIgnoreCollision(_col, hit.collider)) continue;
                g = true; _groundCol = hit.collider; break;
            }
            if (g && !_wasGrounded)
            {
                _squash = new Vector3(1.3f, 0.75f, 1);
                Fx.Dust(transform.position, 3);
                GameManager.I?.OnLanded();
            }
            _wasGrounded = g;
            return g;
        }

        void Animate(float vx)
        {
            if (_sr == null) return;
            if (!Grounded) _sr.sprite = _jump;
            else if (Mathf.Abs(vx) > 0.3f)
            {
                _animT += Time.deltaTime * Mathf.Abs(vx) * 1.4f;
                _sr.sprite = _walk[(int)_animT % _walk.Length];
            }
            else { _sr.sprite = _idle; _animT = 0; }

            _squash = Vector3.Lerp(_squash, Vector3.one, Time.deltaTime * 12f);
            float breathe = Grounded && Mathf.Abs(vx) < 0.3f ? 1 + Mathf.Sin(Time.time * 3f) * 0.02f : 1;
            _visual.localScale = new Vector3(_squash.x, _squash.y * breathe, 1);
            if (_bubble != null)
            {
                _bubble.enabled = ShieldOn;
                if (ShieldOn)
                {
                    float pulse = 1 + Mathf.Sin(Time.time * 5) * 0.05f;
                    _bubble.transform.localScale = new Vector3(2.1f, 2.3f, 1) * pulse;
                    _bubble.color = new Color(0.5f, 0.85f, 1f, 0.28f);
                }
            }
            _sr.color = _invuln > 0 && Mathf.Repeat(Time.time * 12, 1) < 0.5f ? new Color(1, 1, 1, 0.35f) : Color.white;
        }

        public void Bounce(float height = 2.5f)
        {
            var v = _rb.linearVelocity;
            v.y = Mathf.Sqrt(2 * gravity * height) * (Controls.JumpHeld ? 1.25f : 1f);
            _rb.linearVelocity = v;
            _jumping = true;
            _squash = new Vector3(0.8f, 1.25f, 1);
        }

        public void Hurt(Vector2 from, bool painful = true)
        {
            _invuln = 1.4f;
            _hurtLock = 0.3f;
            float dir = Mathf.Sign(transform.position.x - from.x);
            if (dir == 0) dir = -1;
            _rb.linearVelocity = new Vector2(dir * 8f, 9f);
            _squash = new Vector3(1.2f, 0.8f, 1);
            if (painful)
            {
                Sfx.Play("hurt", 0.4f);
                CameraFollow2D.Shake(0.3f, 0.25f);
                Fx.Burst(transform.position + Vector3.up, new Color(1f, 0.4f, 0.35f), 10, 5f);
            }
        }

        public void Teleport(Vector2 pos)
        {
            transform.position = pos;
            _rb.position = pos;
            _rb.linearVelocity = Vector2.zero;
        }
    }
}
