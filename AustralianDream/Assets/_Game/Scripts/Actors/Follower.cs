using System.Collections.Generic;
using UnityEngine;

namespace AD
{
    /// A friend who tags along behind you (Jack and Sam on their motorbikes).
    /// Replays your path a little later, so they jump where you jumped. Just for looks, no physics.
    public class Follower : MonoBehaviour
    {
        Transform _target;
        SpriteRenderer _sr;
        float _delay;
        readonly Queue<(float t, Vector3 p)> _trail = new();
        Vector3 _last;

        public void Init(Transform target, Sprite sprite, float delay)
        {
            _target = target;
            _delay = delay;
            _sr = gameObject.AddComponent<SpriteRenderer>();
            _sr.sprite = sprite;
            _sr.sortingOrder = 19;
            GroundShadow.Attach(transform, 1.1f);
            _last = transform.position = target.position + Vector3.left * (1.5f + delay * 3);
            Fx.Burst(transform.position + Vector3.up, new Color(1f, 0.85f, 0.3f), 10, 4f);
        }

        void Update()
        {
            if (_target == null) { Destroy(gameObject); return; }
            _trail.Enqueue((Time.time, _target.position));
            Vector3 goal = transform.position;
            while (_trail.Count > 0 && Time.time - _trail.Peek().t >= _delay) goal = _trail.Dequeue().p;
            // stay a little behind so we don't overlap the player
            goal.x -= 0.6f * Mathf.Sign(_target.position.x - goal.x == 0 ? 1 : _target.position.x - goal.x);
            transform.position = Vector3.Lerp(transform.position, goal, 1 - Mathf.Exp(-12f * Time.deltaTime));
            float dx = transform.position.x - _last.x;
            if (Mathf.Abs(dx) > 0.002f) _sr.flipX = dx < 0;
            _sr.transform.localScale = new Vector3(1, 1 + Mathf.Sin(Time.time * 14f) * (Mathf.Abs(dx) > 0.01f ? 0.03f : 0), 1);
            _last = transform.position;
        }
    }
}
