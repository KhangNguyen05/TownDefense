using System.Collections;
using UnityEngine;

namespace TowerDefense.VerticalSlice
{
    public class EnemyWalkerDemo : MonoBehaviour
    {
        [Header("Path & Movement")]
        public Vector3[] waypoints;
        public float moveSpeed = 1.6f;

        [Header("Health & Hit Feedback")]
        public int maxHp = 3;
        public float respawnDelay = 1.0f;
        public float startDelay = 0f;

        private int currentHp;
        private int waypointIndex;
        private bool isDead;
        private bool hasStarted;
        private float delayTimer;

        private Animator animator;
        private SpriteRenderer spriteRenderer;
        private Color baseColor = Color.white;
        private Coroutine flashRoutine;

        public bool IsAlive => hasStarted && !isDead;

        private void Awake()
        {
            animator = GetComponent<Animator>();
            spriteRenderer = GetComponent<SpriteRenderer>();
            if (spriteRenderer != null)
            {
                baseColor = spriteRenderer.color;
            }
        }

        private void Start()
        {
            if (startDelay > 0f)
            {
                hasStarted = false;
                delayTimer = startDelay;
                if (spriteRenderer != null) spriteRenderer.enabled = false;
            }
            else
            {
                hasStarted = true;
                ResetEnemy();
            }
        }

        private void Update()
        {
            if (!hasStarted)
            {
                delayTimer -= Time.deltaTime;
                if (delayTimer <= 0f)
                {
                    hasStarted = true;
                    if (spriteRenderer != null) spriteRenderer.enabled = true;
                    ResetEnemy();
                }
                return;
            }

            if (isDead || waypoints == null || waypoints.Length == 0)
            {
                return;
            }

            Vector3 target = waypoints[waypointIndex];
            Vector3 toTarget = target - transform.position;
            float dist = toTarget.magnitude;

            if (dist <= 0.05f)
            {
                waypointIndex++;
                if (waypointIndex >= waypoints.Length)
                {
                    waypointIndex = 0;
                    transform.position = waypoints[0];
                    return;
                }
                target = waypoints[waypointIndex];
                toTarget = target - transform.position;
            }

            Vector3 dir = toTarget.normalized;
            transform.position += dir * (moveSpeed * Time.deltaTime);

            if (animator != null)
            {
                animator.SetFloat("MoveX", dir.x);
                animator.SetFloat("MoveY", dir.y);
            }
        }

        public void TakeDamage(int amount)
        {
            if (isDead) return;

            currentHp -= amount;

            if (flashRoutine != null) StopCoroutine(flashRoutine);
            flashRoutine = StartCoroutine(HitFlashRoutine());

            if (currentHp <= 0)
            {
                StartCoroutine(DeathAndRespawnRoutine());
            }
        }

        private IEnumerator HitFlashRoutine()
        {
            if (spriteRenderer != null)
            {
                spriteRenderer.color = new Color(1f, 0.35f, 0.35f, 1f);
                yield return new WaitForSeconds(0.12f);
                spriteRenderer.color = baseColor;
            }
            flashRoutine = null;
        }

        private IEnumerator DeathAndRespawnRoutine()
        {
            isDead = true;
            if (animator != null)
            {
                animator.SetBool("IsDead", true);
            }

            yield return new WaitForSeconds(respawnDelay);
            ResetEnemy();
        }

        private void ResetEnemy()
        {
            isDead = false;
            currentHp = maxHp;
            waypointIndex = waypoints != null && waypoints.Length > 1 ? 1 : 0;

            if (waypoints != null && waypoints.Length > 0)
            {
                transform.position = waypoints[0];
            }

            if (spriteRenderer != null)
            {
                spriteRenderer.color = baseColor;
            }

            if (animator != null)
            {
                animator.SetBool("IsDead", false);
                animator.SetFloat("MoveX", 1f);
                animator.SetFloat("MoveY", 0f);
                animator.Play("Walk_East", 0, 0f);
            }
        }
    }
}
