using TowerDefense.VerticalSlice;
using UnityEngine;

namespace TowerDefense.Gameplay
{
    /// <summary>
    /// Crisp pixel-art particle burst & multi-burst ring helper so every attack and NPC skill
    /// feels explosive, colorful, and layered without breaking 16-bit pixel sharpness.
    /// </summary>
    public class TDPixelBurst : MonoBehaviour
    {
        private static Sprite squareSprite;

        private Vector3 velocity;
        private float gravity;
        private float life;
        private float maxLife;
        private float startScale;
        private SpriteRenderer sr;

        private static Sprite GetSquare()
        {
            if (squareSprite != null) return squareSprite;
            Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            for (int y = 0; y < 4; y++)
                for (int x = 0; x < 4; x++)
                    tex.SetPixel(x, y, Color.white);
            tex.Apply();
            squareSprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 32f);
            return squareSprite;
        }

        public static void Spawn(
            Vector3 center,
            Color primaryColor,
            Color secondaryColor,
            int count = 14,
            float speed = 3.2f,
            float pixelScale = 1.25f,
            float duration = 0.42f,
            float gravity = 2.5f)
        {
            Sprite sp = GetSquare();
            for (int i = 0; i < count; i++)
            {
                GameObject go = new GameObject("PxSpark");
                float ang = (i / (float)count) * Mathf.PI * 2f + Random.Range(-0.28f, 0.28f);
                float spd = speed * Random.Range(0.45f, 1.25f);
                go.transform.position = center + new Vector3(Random.Range(-0.15f, 0.15f), Random.Range(-0.1f, 0.15f), 0f);

                float sc = pixelScale * Random.Range(0.75f, 1.5f);
                go.transform.localScale = new Vector3(sc, sc, 1f);

                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sp;
                sr.color = (i % 3 == 0) ? secondaryColor : primaryColor;
                sr.sortingOrder = 29;

                TDPixelBurst p = go.AddComponent<TDPixelBurst>();
                p.sr = sr;
                p.velocity = new Vector3(Mathf.Cos(ang) * spd, Mathf.Sin(ang) * spd + Random.Range(0.4f, 1.4f), 0f);
                p.gravity = gravity;
                p.life = duration * Random.Range(0.75f, 1.2f);
                p.maxLife = p.life;
                p.startScale = sc;
            }
        }

        public static void SpawnSatelliteRing(
            Vector3 center,
            Sprite[] frames,
            int count,
            float radius,
            float scale,
            float fps = 18f,
            int sortingOrder = 25,
            Color? tint = null)
        {
            if (frames == null || frames.Length == 0 || count <= 0) return;
            float baseAngle = Random.Range(0f, Mathf.PI * 2f);
            for (int i = 0; i < count; i++)
            {
                float a = baseAngle + (i / (float)count) * Mathf.PI * 2f;
                Vector3 pos = center + new Vector3(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius * 0.72f, 0f);
                VfxPlayerDemo.Spawn("TD_SatBurst", pos, frames, fps, (i % 2 == 1), sortingOrder, scale, tint);
            }
        }

        private void Update()
        {
            life -= Time.deltaTime;
            if (life <= 0f)
            {
                Destroy(gameObject);
                return;
            }

            velocity.y -= gravity * Time.deltaTime;
            transform.position += velocity * Time.deltaTime;
            float t = Mathf.Clamp01(life / maxLife);
            float sc = startScale * (0.35f + 0.65f * t);
            transform.localScale = new Vector3(sc, sc, 1f);
            if (sr != null)
            {
                Color c = sr.color;
                c.a = t;
                sr.color = c;
            }
        }
    }
}
