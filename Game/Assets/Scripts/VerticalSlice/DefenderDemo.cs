using UnityEngine;

namespace TowerDefense.VerticalSlice
{
    public enum AttackStyle
    {
        MeleeHit,
        Projectile,
        AoeAroundSelf
    }

    public class DefenderDemo : MonoBehaviour
    {
        [Header("Combat")]
        public AttackStyle attackStyle = AttackStyle.MeleeHit;
        public float attackRange = 2.8f;
        public float attackCooldown = 0.85f;
        public int attackDamage = 1;

        [Header("VFX & Projectiles")]
        public float projectileSpeed = 8.0f;
        public Sprite[] projectileFrames;
        public Sprite[] hitVfxFrames;
        public float hitVfxScale = 0.85f;
        public float hitVfxFps = 20f;

        private float cooldownTimer;
        private EnemyWalkerDemo currentTarget;
        private Animator animator;
        private SpriteRenderer spriteRenderer;

        private void Awake()
        {
            animator = GetComponent<Animator>();
            spriteRenderer = GetComponent<SpriteRenderer>();
        }

        private void Update()
        {
            if (cooldownTimer > 0f)
            {
                cooldownTimer -= Time.deltaTime;
            }

            currentTarget = FindNearestEnemyInRange();
            if (currentTarget == null) return;

            if (spriteRenderer != null)
            {
                float dx = currentTarget.transform.position.x - transform.position.x;
                if (Mathf.Abs(dx) > 0.05f)
                {
                    spriteRenderer.flipX = dx < 0f;
                }
            }

            if (cooldownTimer <= 0f)
            {
                cooldownTimer = attackCooldown;
                if (animator != null)
                {
                    animator.SetTrigger("Attack");
                }
            }
        }

        // Called by Animation Event on frame 4 (peak attack frame)
        public void OnAttackHitFrame()
        {
            bool facingLeft = spriteRenderer != null && spriteRenderer.flipX;

            if (attackStyle == AttackStyle.AoeAroundSelf)
            {
                // Damage ALL enemies in range around this defender
                EnemyWalkerDemo[] enemies = FindObjectsByType<EnemyWalkerDemo>();
                float rangeSq = attackRange * attackRange;
                bool hitAny = false;

                foreach (EnemyWalkerDemo e in enemies)
                {
                    if (e == null || !e.IsAlive) continue;
                    if ((e.transform.position - transform.position).sqrMagnitude <= rangeSq)
                    {
                        e.TakeDamage(attackDamage);
                        hitAny = true;
                    }
                }

                if (hitAny || currentTarget != null)
                {
                    Vector3 slamPos = transform.position + new Vector3(0f, 0.15f, 0f);
                    VfxPlayerDemo.Spawn("VFX_AoeSlam", slamPos, hitVfxFrames, hitVfxFps, false, 8, hitVfxScale);
                }
                return;
            }

            EnemyWalkerDemo target = currentTarget;
            if (target == null || !target.IsAlive)
            {
                target = FindNearestEnemyInRange();
            }

            if (target == null || !target.IsAlive) return;

            if (attackStyle == AttackStyle.Projectile && projectileFrames != null && projectileFrames.Length > 0)
            {
                Vector3 muzzleOffset = new Vector3(facingLeft ? -0.35f : 0.35f, 0.55f, 0f);
                ProjectileDemo.Spawn(
                    transform.position + muzzleOffset,
                    target,
                    attackDamage,
                    projectileSpeed,
                    projectileFrames,
                    hitVfxFrames);
            }
            else
            {
                target.TakeDamage(attackDamage);
                Vector3 hitPos = target.transform.position + new Vector3(0f, 0.45f, 0f);
                VfxPlayerDemo.Spawn("VFX_MeleeHit", hitPos, hitVfxFrames, hitVfxFps, facingLeft, 25, hitVfxScale);
            }
        }

        private EnemyWalkerDemo FindNearestEnemyInRange()
        {
            EnemyWalkerDemo[] enemies = FindObjectsByType<EnemyWalkerDemo>();
            EnemyWalkerDemo best = null;
            float bestDistSq = attackRange * attackRange;

            foreach (EnemyWalkerDemo e in enemies)
            {
                if (e == null || !e.IsAlive) continue;
                float dSq = (e.transform.position - transform.position).sqrMagnitude;
                if (dSq <= bestDistSq)
                {
                    bestDistSq = dSq;
                    best = e;
                }
            }

            return best;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = attackStyle == AttackStyle.AoeAroundSelf
                ? new Color(1f, 0.65f, 0.15f, 0.8f)
                : new Color(0.2f, 0.9f, 1f, 0.7f);
            Gizmos.DrawWireSphere(transform.position, attackRange);
        }
    }
}
