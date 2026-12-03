using UnityEngine;

namespace TowerDefense.VerticalSlice
{
    public class ProjectileDemo : MonoBehaviour
    {
        private EnemyWalkerDemo target;
        private Vector3 lastTargetPos;
        private int damage;
        private float speed;
        private Sprite[] impactFrames;

        public static void Spawn(
            Vector3 startPos,
            EnemyWalkerDemo target,
            int damage,
            float speed,
            Sprite[] flyFrames,
            Sprite[] impactFrames)
        {
            if (target == null || flyFrames == null || flyFrames.Length == 0) return;

            GameObject go = new GameObject("VFX_Projectile");
            go.transform.position = startPos;
            go.transform.localScale = new Vector3(0.85f, 0.85f, 1f);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = flyFrames[0];
            sr.sortingOrder = 24;

            VfxPlayerDemo anim = go.AddComponent<VfxPlayerDemo>();
            anim.frames = flyFrames;
            anim.fps = 20f;
            anim.loop = true;

            ProjectileDemo proj = go.AddComponent<ProjectileDemo>();
            proj.target = target;
            proj.lastTargetPos = target.transform.position + new Vector3(0f, 0.45f, 0f);
            proj.damage = damage;
            proj.speed = speed;
            proj.impactFrames = impactFrames;
        }

        private void Update()
        {
            if (target != null && target.IsAlive)
            {
                lastTargetPos = target.transform.position + new Vector3(0f, 0.45f, 0f);
            }

            Vector3 toTarget = lastTargetPos - transform.position;
            float dist = toTarget.magnitude;
            float step = speed * Time.deltaTime;

            if (dist > 0.001f)
            {
                float angle = Mathf.Atan2(toTarget.y, toTarget.x) * Mathf.Rad2Deg;
                transform.rotation = Quaternion.Euler(0f, 0f, angle);
            }

            if (dist <= step + 0.12f)
            {
                if (target != null && target.IsAlive)
                {
                    target.TakeDamage(damage);
                }

                VfxPlayerDemo.Spawn("VFX_MagicHit", lastTargetPos, impactFrames, 20f, false, 26, 0.9f);
                Destroy(gameObject);
                return;
            }

            transform.position += toTarget.normalized * step;
        }
    }
}
