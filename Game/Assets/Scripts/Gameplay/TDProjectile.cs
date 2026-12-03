using TowerDefense.VerticalSlice;
using UnityEngine;

namespace TowerDefense.Gameplay
{
    public class TDProjectile : MonoBehaviour
    {
        private TDEnemy target;
        private Vector3 lastTargetPos;
        private int damage;
        private float speed;
        private Sprite[] impactFrames;
        private Sprite[] secondaryImpactFrames;
        private float impactScale = 1.4f;
        private Color? impactTint;

        private float splashRadius;
        private int dotDamage;
        private float dotDuration;
        private float slowFactor;
        private float slowDuration;

        public static void Spawn(
            Vector3 startPos,
            TDEnemy target,
            int damage,
            float speed,
            Sprite[] flyFrames,
            Sprite[] impactFrames,
            float splashRadius = 0f,
            int dotDamage = 0,
            float dotDuration = 0f,
            float slowFactor = 1f,
            float slowDuration = 0f,
            Color? tint = null,
            float projScale = 1.25f,
            float impactScale = 1.45f,
            Sprite[] secondaryImpactFrames = null,
            Color? impactTint = null)
        {
            if (target == null || flyFrames == null || flyFrames.Length == 0) return;

            GameObject go = new GameObject("TD_Projectile");
            go.transform.position = startPos;
            go.transform.localScale = new Vector3(projScale, projScale, 1f);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = flyFrames[0];
            sr.sortingOrder = 24;
            if (tint.HasValue) sr.color = tint.Value;

            VfxPlayerDemo anim = go.AddComponent<VfxPlayerDemo>();
            anim.frames = flyFrames;
            anim.fps = 20f;
            anim.loop = true;

            TDProjectile proj = go.AddComponent<TDProjectile>();
            proj.target = target;
            proj.lastTargetPos = target.transform.position + new Vector3(0f, 0.45f, 0f);
            proj.damage = damage;
            proj.speed = speed;
            proj.impactFrames = impactFrames;
            proj.secondaryImpactFrames = secondaryImpactFrames;
            proj.impactScale = impactScale;
            proj.impactTint = impactTint;
            proj.splashRadius = splashRadius;
            proj.dotDamage = dotDamage;
            proj.dotDuration = dotDuration;
            proj.slowFactor = slowFactor;
            proj.slowDuration = slowDuration;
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

            if (dist <= step + 0.14f)
            {
                ApplyImpact();
                Destroy(gameObject);
                return;
            }

            transform.position += toTarget.normalized * step;
        }

        private void ApplyImpact()
        {
            if (splashRadius > 0.1f)
            {
                float rSq = splashRadius * splashRadius;
                foreach (TDEnemy e in FindObjectsByType<TDEnemy>())
                {
                    if (e == null || !e.IsAlive) continue;
                    if ((e.transform.position - lastTargetPos).sqrMagnitude <= rSq)
                    {
                        HitSingle(e);
                    }
                }
                VfxPlayerDemo.Spawn("TD_SplashHit", lastTargetPos, impactFrames, 18f, false, 26, impactScale * 1.35f, impactTint);
                if (secondaryImpactFrames != null && secondaryImpactFrames.Length > 0)
                    VfxPlayerDemo.Spawn("TD_SplashLayer2", lastTargetPos, secondaryImpactFrames, 17f, false, 27, impactScale * 1.25f, impactTint);
                TDPixelBurst.SpawnSatelliteRing(lastTargetPos, impactFrames, 3, 0.85f, impactScale * 0.82f, 20f, 25, impactTint);
                Color pCol = impactTint ?? new Color(1f, 0.55f, 0.18f, 1f);
                TDPixelBurst.Spawn(lastTargetPos, pCol, Color.white, 20, 4.2f, 1.45f, 0.48f, 3.0f);
            }
            else
            {
                if (target != null && target.IsAlive) HitSingle(target);
                VfxPlayerDemo.Spawn("TD_HitSpark", lastTargetPos, impactFrames, 18f, false, 26, impactScale * 1.15f, impactTint);
                if (secondaryImpactFrames != null && secondaryImpactFrames.Length > 0)
                    VfxPlayerDemo.Spawn("TD_HitLayer2", lastTargetPos, secondaryImpactFrames, 17f, false, 27, impactScale * 1.05f, impactTint);
                TDPixelBurst.SpawnSatelliteRing(lastTargetPos, impactFrames, 2, 0.52f, impactScale * 0.72f, 20f, 25, impactTint);
                Color pCol = impactTint ?? new Color(1f, 0.78f, 0.30f, 1f);
                TDPixelBurst.Spawn(lastTargetPos, pCol, Color.white, 14, 3.4f, 1.3f, 0.40f, 2.6f);
            }
        }

        private void HitSingle(TDEnemy e)
        {
            e.TakeDamage(damage);
            if (dotDamage > 0 && dotDuration > 0f) e.ApplyDot(dotDamage, dotDuration);
            if (slowFactor < 0.99f && slowDuration > 0f) e.ApplySlow(slowFactor, slowDuration);
        }
    }
}
