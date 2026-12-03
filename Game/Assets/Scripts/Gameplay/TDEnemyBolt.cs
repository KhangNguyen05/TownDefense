using UnityEngine;

namespace TowerDefense.Gameplay
{
    public class TDEnemyBolt : MonoBehaviour
    {
        private TDDefender target;
        private Vector3 lastPos;
        private float stunDuration;
        private float speed = 7.5f;

        private static Sprite boltSprite;

        public static void Spawn(Vector3 startPos, TDDefender target, float stunDuration)
        {
            if (target == null) return;

            if (boltSprite == null)
            {
                Texture2D tex = new Texture2D(10, 4, TextureFormat.RGBA32, false);
                tex.filterMode = FilterMode.Point;
                Color tip = new Color(1f, 0.92f, 0.4f, 1f);
                Color shaft = new Color(0.85f, 0.55f, 0.25f, 1f);
                Color outline = new Color(0.1f, 0.05f, 0.05f, 1f);
                for (int y = 0; y < 4; y++)
                    for (int x = 0; x < 10; x++)
                    {
                        bool border = y == 0 || y == 3 || x == 0 || x == 9;
                        tex.SetPixel(x, y, border ? outline : (x >= 6 ? tip : shaft));
                    }
                tex.Apply();
                boltSprite = Sprite.Create(tex, new Rect(0, 0, 10, 4), new Vector2(0.5f, 0.5f), 16f);
            }

            GameObject go = new GameObject("Skeleton_Bolt");
            go.transform.position = startPos;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = boltSprite;
            sr.sortingOrder = 25;

            TDEnemyBolt bolt = go.AddComponent<TDEnemyBolt>();
            bolt.target = target;
            bolt.lastPos = target.transform.position + new Vector3(0f, 0.45f, 0f);
            bolt.stunDuration = stunDuration;
        }

        private void Update()
        {
            if (target != null)
            {
                lastPos = target.transform.position + new Vector3(0f, 0.45f, 0f);
            }

            Vector3 toTarget = lastPos - transform.position;
            float dist = toTarget.magnitude;
            float step = speed * Time.deltaTime;

            if (dist > 0.001f)
            {
                float angle = Mathf.Atan2(toTarget.y, toTarget.x) * Mathf.Rad2Deg;
                transform.rotation = Quaternion.Euler(0f, 0f, angle);
            }

            if (dist <= step + 0.14f)
            {
                if (target != null)
                {
                    target.ApplyStun(stunDuration);
                }
                Destroy(gameObject);
                return;
            }

            transform.position += toTarget.normalized * step;
        }
    }
}
