using System;
using System.Collections;
using UnityEngine;

namespace AD
{
    /// Little non-playable scenes between chapters. Named in a chapter's "cutsceneAfter".
    public static class Cutscenes
    {
        public static IEnumerator Play(string id, Camera cam, UIManager ui, Action clearLevel)
        {
            switch (id)
            {
                case "flight-to-sydney": return FlightToSydney(cam, ui, clearLevel);
                default: Debug.LogWarning($"Unknown cutscene '{id}'"); return Empty();
            }
        }

        static IEnumerator Empty() { yield break; }

        static IEnumerator Fade(UIManager ui, float from, float to, float time)
        {
            for (float t = 0; t < time; t += Time.deltaTime) { ui.SetFade(Mathf.Lerp(from, to, t / time)); yield return null; }
            ui.SetFade(to);
        }

        static SpriteRenderer Make(string name, Sprite s, Vector3 pos, float scale, int order, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = s;
            sr.sortingOrder = order;
            return sr;
        }

        static IEnumerator FlightToSydney(Camera cam, UIManager ui, Action clearLevel)
        {
            yield return Fade(ui, 0, 1, 0.6f);
            clearLevel?.Invoke();
            ui.SetHud(false);
            ui.HideToast();

            var root = new GameObject("Cutscene").transform;
            var follow = cam.GetComponent<CameraFollow2D>();
            if (follow != null) follow.enabled = false;
            var bgPar = UnityEngine.Object.FindAnyObjectByType<Parallax>();
            if (bgPar != null) bgPar.gameObject.SetActive(false);
            cam.transform.position = new Vector3(0, 0, -10);
            float h = cam.orthographicSize * 2, w = h * cam.aspect;
            var plane = Art.Get("plane");

            // ---- part 1: above the clouds at night ----
            cam.backgroundColor = new Color(0.08f, 0.1f, 0.22f);
            var white = TilePainter.Solid(Color.white, "white");
            var rnd = new System.Random(4);
            for (int i = 0; i < 40; i++) // stars
            {
                var st = Make("star", white, new Vector3((float)(rnd.NextDouble() - 0.5) * w, (float)rnd.NextDouble() * h * 0.5f, 0), 0.12f, 1, root);
                st.color = new Color(1, 1, 1, 0.4f + (float)rnd.NextDouble() * 0.6f);
            }
            var clouds = new GameObject("clouds").transform;
            clouds.SetParent(root, false);
            for (int i = 0; i < 18; i++)
            {
                var c = Make("cloud", white, new Vector3(-w * 0.6f + i * w * 0.08f, -h * 0.32f + (float)rnd.NextDouble() * 1.2f, 0), 1, 2, clouds);
                c.transform.localScale = new Vector3(3f + (float)rnd.NextDouble() * 3f, 1.2f + (float)rnd.NextDouble(), 1);
                c.color = new Color(0.75f, 0.78f, 0.9f, 0.9f);
            }
            var p1 = Make("plane", plane, new Vector3(-w * 0.7f, 0.5f, 0), 3f, 10, root);

            yield return Fade(ui, 1, 0, 0.6f);
            ui.Toast("Ho Chi Minh City to Sydney. Not Bali. Definitely not Bali.", Color.white, 4f);
            for (float t = 0; t < 4.5f; t += Time.deltaTime)
            {
                p1.transform.position = new Vector3(Mathf.Lerp(-w * 0.7f, w * 0.15f, t / 4.5f), 0.5f + Mathf.Sin(t * 2) * 0.15f, 0);
                clouds.position += Vector3.left * Time.deltaTime * 2.5f;
                yield return null;
            }
            ui.Toast("Eight hours, one bad movie, zero sleep.", Color.white, 3f);
            for (float t = 0; t < 2.5f; t += Time.deltaTime)
            {
                p1.transform.position += Vector3.right * Time.deltaTime * 6f;
                clouds.position += Vector3.left * Time.deltaTime * 2.5f;
                yield return null;
            }
            yield return Fade(ui, 0, 1, 0.6f);
            UnityEngine.Object.Destroy(root.gameObject);

            // ---- part 2: sunrise over the harbour ----
            root = new GameObject("Cutscene").transform;
            var harbour = Art.Background("bg_sydney");
            cam.backgroundColor = new Color(0.98f, 0.72f, 0.5f);
            SpriteRenderer bg = null;
            float bgScale = 1;
            if (harbour != null)
            {
                bgScale = Mathf.Max(h / harbour.bounds.size.y, w / harbour.bounds.size.x) * 1.08f;
                bg = Make("harbour", harbour, new Vector3(0, -h / 2, 0), bgScale, 0, root); // pivot is bottom-centre
            }
            var p2 = Make("plane", plane, new Vector3(-w * 0.6f, h * 0.35f, 0), 1.3f, 10, root);
            yield return Fade(ui, 1, 0, 0.8f);
            ui.Toast("Then, out the window: the Harbour Bridge.", new Color(1f, 0.95f, 0.75f), 4f);
            for (float t = 0; t < 6f; t += Time.deltaTime)
            {
                float k = t / 6f;
                p2.transform.position = new Vector3(Mathf.Lerp(-w * 0.6f, w * 0.65f, k), Mathf.Lerp(h * 0.35f, h * 0.05f, k), 0);
                p2.transform.rotation = Quaternion.Euler(0, 0, -4);
                if (bg != null) bg.transform.localScale = Vector3.one * bgScale * (1 + k * 0.05f);
                if (t > 3.2f && t - Time.deltaTime <= 3.2f)
                    ui.Toast("Sydney. I'd made it. Now what?", new Color(1f, 0.95f, 0.75f), 3f);
                yield return null;
            }
            yield return Fade(ui, 0, 1, 0.8f);
            UnityEngine.Object.Destroy(root.gameObject);
            if (follow != null) follow.enabled = true;
            if (bgPar != null) bgPar.gameObject.SetActive(true);
            ui.HideToast();
        }
    }
}
