using System.Collections.Generic;
using UnityEngine;

namespace TowerDefense.Gameplay
{
    public class TDFloatingText : MonoBehaviour
    {
        private static TDFloatingText instance;

        private struct Entry
        {
            public string text;
            public Vector3 worldPos;
            public Color color;
            public int fontSize;
            public float elapsed;
            public float duration;
        }

        private readonly List<Entry> entries = new List<Entry>();

        public static void Spawn(Vector3 worldPos, string text, Color color, int fontSize = 15, float duration = 0.75f)
        {
            if (instance == null)
            {
                GameObject go = new GameObject("TDFloatingText");
                instance = go.AddComponent<TDFloatingText>();
            }

            Vector3 jitter = new Vector3(Random.Range(-0.22f, 0.22f), Random.Range(0.05f, 0.25f), 0f);
            instance.entries.Add(new Entry
            {
                text = text,
                worldPos = worldPos + jitter,
                color = color,
                fontSize = fontSize,
                elapsed = 0f,
                duration = duration
            });
        }

        private void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        private void Update()
        {
            for (int i = entries.Count - 1; i >= 0; i--)
            {
                Entry e = entries[i];
                e.elapsed += Time.deltaTime;
                e.worldPos += new Vector3(0f, 1.05f * Time.deltaTime, 0f);
                if (e.elapsed >= e.duration) entries.RemoveAt(i);
                else entries[i] = e;
            }
        }

        private void OnGUI()
        {
            Camera cam = Camera.main;
            if (cam == null || entries.Count == 0) return;

            GUIStyle style = new GUIStyle(GUI.skin.label)
            {
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = false,
                clipping = TextClipping.Overflow
            };

            foreach (var e in entries)
            {
                Vector3 sp = TDArBridge.WorldToScreen(cam, e.worldPos); // AR-aware
                if (sp.z < 0f) continue;

                float alpha = Mathf.Clamp01(1f - Mathf.Max(0f, (e.elapsed / e.duration) - 0.55f) / 0.45f);
                style.fontSize = e.fontSize;
                GUIContent content = new GUIContent(e.text);
                Vector2 sz = style.CalcSize(content);
                float w = Mathf.Max(140f, sz.x + 24f);
                float h = Mathf.Max(34f, sz.y + 10f);
                float gx = sp.x - w * 0.5f;
                float gy = (Screen.height - sp.y) - h * 0.5f;

                style.normal.textColor = new Color(0f, 0f, 0f, alpha * 0.9f);
                GUI.Label(new Rect(gx + 1.5f, gy + 1.5f, w, h), content, style);

                style.normal.textColor = new Color(e.color.r, e.color.g, e.color.b, alpha);
                GUI.Label(new Rect(gx, gy, w, h), content, style);
            }
        }
    }
}
