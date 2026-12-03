using System.Collections.Generic;
using UnityEngine;

namespace TowerDefense.Gameplay
{
    public class TDPathPreview : MonoBehaviour
    {
        private Vector3[] path;
        private readonly List<Transform> markers = new List<Transform>();
        private float totalLength;
        private float[] cumulativeDist;
        private bool active = true;

        private static Sprite chevronSprite;

        public void Initialize(Vector3[] waypoints)
        {
            path = waypoints;
            if (path == null || path.Length < 2) return;

            cumulativeDist = new float[path.Length];
            cumulativeDist[0] = 0f;
            for (int i = 1; i < path.Length; i++)
            {
                cumulativeDist[i] = cumulativeDist[i - 1] + Vector3.Distance(path[i - 1], path[i]);
            }
            totalLength = cumulativeDist[path.Length - 1];
            if (totalLength <= 0.1f) return;

            EnsureSprite();
            int count = Mathf.Clamp(Mathf.RoundToInt(totalLength / 2.6f), 10, 28);
            for (int i = 0; i < count; i++)
            {
                GameObject go = new GameObject($"PathArrow_{i}");
                go.transform.SetParent(transform, false);
                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = chevronSprite;
                sr.color = new Color(1f, 0.92f, 0.35f, 0.82f);
                sr.sortingOrder = 5;
                markers.Add(go.transform);
            }
        }

        public void SetVisible(bool visible)
        {
            active = visible;
            foreach (var m in markers)
            {
                if (m != null) m.gameObject.SetActive(visible);
            }
        }

        private void Update()
        {
            if (!active || markers.Count == 0 || totalLength <= 0.1f) return;

            float spacing = totalLength / markers.Count;
            float offset = (Time.unscaledTime * 2.2f) % spacing;

            for (int i = 0; i < markers.Count; i++)
            {
                float d = (i * spacing + offset) % totalLength;
                SamplePath(d, out Vector3 pos, out Vector3 dir);
                markers[i].position = pos;
                float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
                markers[i].rotation = Quaternion.Euler(0f, 0f, angle);
            }
        }

        private void SamplePath(float dist, out Vector3 pos, out Vector3 dir)
        {
            for (int i = 1; i < path.Length; i++)
            {
                if (dist <= cumulativeDist[i])
                {
                    float segLen = Mathf.Max(0.001f, cumulativeDist[i] - cumulativeDist[i - 1]);
                    float t = (dist - cumulativeDist[i - 1]) / segLen;
                    pos = Vector3.Lerp(path[i - 1], path[i], t);
                    dir = (path[i] - path[i - 1]).normalized;
                    return;
                }
            }
            pos = path[path.Length - 1];
            dir = Vector3.right;
        }

        private static void EnsureSprite()
        {
            if (chevronSprite != null) return;
            const int w = 12, h = 12;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    tex.SetPixel(x, y, Color.clear);

            // Crisp right-pointing pixel chevron '>'
            for (int i = 0; i < 6; i++)
            {
                int px = 3 + i;
                int pyTop = 10 - i;
                int pyBot = 1 + i;
                tex.SetPixel(px, pyTop, Color.white);
                tex.SetPixel(px - 1, pyTop, Color.white);
                tex.SetPixel(px, pyBot, Color.white);
                tex.SetPixel(px - 1, pyBot, Color.white);
            }
            tex.Apply();
            chevronSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 20f);
        }
    }
}
