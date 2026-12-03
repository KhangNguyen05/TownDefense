using UnityEngine;

namespace TowerDefense.VerticalSlice
{
    public class VfxPlayerDemo : MonoBehaviour
    {
        public Sprite[] frames;
        public float fps = 18f;
        public bool loop;

        private SpriteRenderer sr;
        private float timer;
        private int index;

        public static GameObject Spawn(
            string name,
            Vector3 position,
            Sprite[] frames,
            float fps = 18f,
            bool flipX = false,
            int sortingOrder = 25,
            float scale = 1f,
            Color? tint = null)
        {
            if (frames == null || frames.Length == 0) return null;

            GameObject go = new GameObject(name);
            go.transform.position = position;
            go.transform.localScale = new Vector3(scale, scale, 1f);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = frames[0];
            sr.flipX = flipX;
            sr.sortingOrder = sortingOrder;
            if (tint.HasValue) sr.color = tint.Value;

            VfxPlayerDemo player = go.AddComponent<VfxPlayerDemo>();
            player.frames = frames;
            player.fps = fps;
            player.loop = false;
            player.sr = sr;
            return go;
        }

        private void Awake()
        {
            sr = GetComponent<SpriteRenderer>();
        }

        private void Update()
        {
            if (frames == null || frames.Length == 0)
            {
                Destroy(gameObject);
                return;
            }

            timer += Time.deltaTime;
            float frameDuration = 1f / Mathf.Max(1f, fps);
            while (timer >= frameDuration)
            {
                timer -= frameDuration;
                index++;
                if (index >= frames.Length)
                {
                    if (loop)
                    {
                        index = 0;
                    }
                    else
                    {
                        Destroy(gameObject);
                        return;
                    }
                }
                if (sr != null) sr.sprite = frames[index];
            }
        }
    }
}
