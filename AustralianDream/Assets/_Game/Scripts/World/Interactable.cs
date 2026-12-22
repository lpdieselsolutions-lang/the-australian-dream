using UnityEngine;

namespace AD
{
    /// A shop, house or the chapter goal. Walk up to it and press E (or Enter / gamepad X) to use it.
    public class Interactable : MonoBehaviour
    {
        public ObjectData obj;   // set for normal objects
        public GoalData goal;    // set for the chapter goal
        public bool used;
        public int visits;
        public int order;        // nth object with this key, so identical shops say different things

        GameObject _prompt;
        GameObject _label;
        bool _inside;

        public void Init(Sprite sprite, string label, bool isGoal)
        {
            // stand on whatever is below (shops in the map are sometimes drawn a row above the street)
            foreach (var h in Physics2D.RaycastAll(transform.position + Vector3.up * 0.4f, Vector2.down, 6f))
                if (!h.collider.isTrigger && h.collider.attachedRigidbody == null && !h.collider.usedByEffector)
                { transform.position = new Vector3(transform.position.x, h.point.y, 0); break; }
            var sr = gameObject.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = isGoal ? 6 : 5;
            var col = gameObject.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            var size = sprite.bounds.size;
            col.size = new Vector2(Mathf.Max(1.5f, size.x * 0.7f), Mathf.Max(2f, size.y * 0.6f));
            col.offset = new Vector2(0, col.size.y * 0.5f);

            _label = MakeSign(label, new Vector3(0, size.y + 0.7f, 0), isGoal ? new Color(0.11f, 0.21f, 0.34f, 0.92f) : new Color(0.15f, 0.1f, 0.08f, 0.85f));
            _prompt = MakeSign("Press E", new Vector3(0, size.y + 0.7f + 1.5f, 0), new Color(0.98f, 0.75f, 0.2f, 0.95f), Color.black);
            _prompt.SetActive(false);
        }

        GameObject MakeSign(string text, Vector3 pos, Color bg, Color? fg = null)
        {
            var root = new GameObject("sign");
            root.transform.SetParent(transform, false);
            root.transform.localPosition = pos;
            var tmGo = new GameObject("text");
            tmGo.transform.SetParent(root.transform, false);
            var tm = tmGo.AddComponent<TextMesh>();
            tm.text = text;
            tm.font = Fx.Font;
            tmGo.GetComponent<MeshRenderer>().sharedMaterial = Fx.Font.material;
            tmGo.GetComponent<MeshRenderer>().sortingOrder = 9;
            tm.fontSize = 64;
            tm.characterSize = 0.065f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = fg ?? Color.white;
            // background plate sized to the text
            var bounds = tmGo.GetComponent<MeshRenderer>().bounds;
            var plate = new GameObject("plate");
            plate.transform.SetParent(root.transform, false);
            var sr = plate.AddComponent<SpriteRenderer>();
            sr.sprite = TilePainter.Solid(Color.white, "white");
            sr.color = bg;
            sr.sortingOrder = 8;
            plate.transform.localScale = new Vector3(bounds.size.x + 0.5f, bounds.size.y + 0.3f, 1);
            return root;
        }

        void OnTriggerEnter2D(Collider2D o) { if (o.GetComponent<PlayerController2D>()) { _inside = true; } }
        void OnTriggerExit2D(Collider2D o) { if (o.GetComponent<PlayerController2D>()) { _inside = false; } }

        void Update()
        {
            bool show = _inside && !(obj != null && obj.once && used) && GameManager.I != null && GameManager.I.Playing;
            if (_prompt.activeSelf != show) _prompt.SetActive(show);
            if (show)
            {
                _prompt.transform.localScale = Vector3.one * (1 + Mathf.Sin(Time.time * 6) * 0.05f);
                if (Controls.InteractPressed) Use();
            }
        }

        void Use()
        {
            var gm = GameManager.I;
            if (goal != null) { gm.TryGoal(this); return; }
            bool ok = ActionRunner.Run(obj.actions, this);
            if (ok)
            {
                visits++;
                if (obj.once) { used = true; _label.SetActive(false); }
            }
        }
    }

    /// Runs the little "action lists" from the chapter JSON (pay money, show a line, set a flag...).
    public static class ActionRunner
    {
        static string Fill(string text, ActionData a)
        {
            if (string.IsNullOrEmpty(text)) return text;
            var gm = GameManager.I;
            return text.Replace("{money}", gm.Chapter.Money(gm.State.money)).Replace("{count}", gm.State.GetCount(a.name).ToString());
        }

        static void Deny(ActionData a, string color = "#ffb4a2")
        {
            GameManager.I.Say(Fill(a.text, a), color);
            Sfx.Play("deny", 0.3f);
        }

        /// Returns false if a requirement failed (the rest of the list is skipped).
        public static bool Run(ActionData[] actions, Interactable source)
        {
            if (actions == null) return true;
            var gm = GameManager.I;
            var st = gm.State;
            Vector3 at = source != null ? source.transform.position + Vector3.up * 2f : gm.PlayerPos;
            foreach (var a in actions)
            {
                switch (a.op)
                {
                    case "money": gm.AddMoney(a.amount, at); break;
                    case "loseUpTo": gm.AddMoney(-Mathf.Min(st.money, a.amount), at); break;
                    case "say": gm.Say(Fill(a.text, a), a.color); Sfx.Play("talk", 0.3f); break;
                    case "sayOne":
                        if (a.texts != null && a.texts.Length > 0)
                        {
                            int k = source != null ? source.visits + source.order : 0;
                            gm.Say(Fill(a.texts[k % a.texts.Length], a), a.color);
                            Sfx.Play("talk", 0.3f);
                        }
                        break;
                    case "flag": st.SetFlag(a.name); gm.RefreshHud(); break;
                    case "count": st.AddCount(a.name, a.amount); gm.RefreshHud(); break;
                    case "follower": gm.AddFollower(a.name); break;
                    case "power": gm.GivePower(string.IsNullOrEmpty(a.name) ? "random" : a.name, a.amount, source != null ? source.transform.position : gm.PlayerPos); break;
                    case "hide": if (source != null) source.GetComponent<SpriteRenderer>().enabled = false; break;
                    case "requireMoney": if (st.money < a.amount) { Deny(a); return false; } break;
                    case "requireFlag": if (!st.HasFlag(a.name)) { Deny(a); return false; } break;
                    case "requireNoFlag": if (st.HasFlag(a.name)) { gm.Say(Fill(a.text, a), "#ffe8a3"); return false; } break;
                    case "requireCount": if (st.GetCount(a.name) < a.amount) { Deny(a); return false; } break;
                    default: Debug.LogWarning($"Unknown action op '{a.op}'"); break;
                }
            }
            return true;
        }
    }
}
