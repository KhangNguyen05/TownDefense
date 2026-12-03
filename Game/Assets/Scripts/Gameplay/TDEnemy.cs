using System;
using System.Collections;
using UnityEngine;

namespace TowerDefense.Gameplay
{
    public class TDEnemy : MonoBehaviour
    {
        public int maxHp = 3;
        public float moveSpeed = 1.8f;
        public int goldReward = 15;
        public int baseDamage = 1;
        public bool isFlying;

        private bool canStunDefenders;
        private float rangedRange = 3.2f;
        private float rangedCooldown = 4.5f;
        private float stunDuration = 1.2f;
        private float rangedTimer;

        private float armorReduction;
        private bool berserkAtLowHp;
        private bool isBerserk;
        private bool immuneToSlow;
        private string summonEnemyId;
        private float summonCooldown = 6.5f;
        private int summonCount = 2;
        private float summonTimer;
        private bool useFlipXForFacing;
        private bool faceLeftByDefault;

        private int currentHp;
        public int CurrentHp => currentHp;
        private Vector3[] waypoints;
        private int waypointIndex;
        private bool isDead;

        private Transform visualTransform;
        private Animator animator;
        private SpriteRenderer sr;
        private Color baseColor = Color.white;
        private Coroutine flashRoutine;
        private float hoverPhase;
        private float shootPauseTimer;
        private float slowTimer;
        private float slowFactor = 1f;
        private float dotTimer;
        private float dotTickAccum;
        private int dotTickDamage;
        private TDGuardBlocker blockedBy;

        private Transform hpBarRoot;
        private Transform hpFillTransform;
        private SpriteRenderer hpFillRenderer;

        public event Action<TDEnemy, bool> OnRemoved;
        public event Action<TDEnemy, string, int, Vector3[], int> OnSummonRequested;
        public bool IsAlive => !isDead;

        private static Sprite whitePixelSprite;

        public void Initialize(EnemyBlueprint bp, Vector3[] path, float hpMultiplier = 1f, float speedMultiplier = 1f, int startWaypointIndex = 1, Vector3? startPosition = null)
        {
            maxHp = Mathf.Max(1, Mathf.RoundToInt(bp.maxHp * hpMultiplier));
            currentHp = maxHp;
            moveSpeed = bp.moveSpeed * Mathf.Max(0.25f, speedMultiplier);
            goldReward = bp.goldReward;
            baseDamage = bp.baseDamage;
            isFlying = bp.isFlying;
            canStunDefenders = bp.canStunDefenders;
            rangedRange = bp.rangedRange;
            rangedCooldown = bp.rangedCooldown;
            stunDuration = bp.stunDuration;
            rangedTimer = UnityEngine.Random.Range(1.2f, 2.4f);

            armorReduction = Mathf.Clamp(bp.armorReduction, 0f, 0.75f);
            berserkAtLowHp = bp.berserkAtLowHp;
            isBerserk = false;
            immuneToSlow = bp.immuneToSlow;
            summonEnemyId = bp.summonEnemyId;
            summonCooldown = Mathf.Max(2.5f, bp.summonCooldown);
            summonCount = Mathf.Max(1, bp.summonCount);
            summonTimer = UnityEngine.Random.Range(2.8f, 4.2f);
            useFlipXForFacing = bp.useFlipXForFacing;
            faceLeftByDefault = bp.faceLeftByDefault;

            waypoints = path;
            waypointIndex = path != null && path.Length > 1 ? Mathf.Clamp(startWaypointIndex, 1, path.Length - 1) : 0;
            isDead = false;
            hoverPhase = UnityEngine.Random.Range(0f, Mathf.PI * 2f);

            transform.position = startPosition.HasValue
                ? startPosition.Value
                : (path != null && path.Length > 0 ? path[0] : Vector3.zero);
            transform.localScale = new Vector3(bp.scale, bp.scale, 1f);

            // Visual child so flying units can hover above their ground shadow cleanly
            GameObject visualGo = new GameObject("Visual");
            visualGo.transform.SetParent(transform, false);
            visualTransform = visualGo.transform;

            sr = visualGo.AddComponent<SpriteRenderer>();
            sr.sprite = bp.defaultSprite;
            sr.sortingOrder = isFlying ? bp.sortingOrder + 4 : bp.sortingOrder;
            baseColor = Color.white;
            sr.color = baseColor;

            animator = visualGo.AddComponent<Animator>();
            animator.runtimeAnimatorController = bp.animatorController;
            animator.SetBool("IsDead", false);
            animator.SetFloat("MoveX", 1f);
            animator.SetFloat("MoveY", 0f);

            if (isFlying && bp.shadowSprite != null)
            {
                GameObject sh = new GameObject("FlyingShadow");
                sh.transform.SetParent(transform, false);
                sh.transform.localPosition = new Vector3(0f, -0.05f, 0f);
                sh.transform.localScale = new Vector3(0.75f, 0.75f, 1f);
                SpriteRenderer shSr = sh.AddComponent<SpriteRenderer>();
                shSr.sprite = bp.shadowSprite;
                shSr.sortingOrder = 8;
            }

            BuildHealthBar(bp.scale);
        }

        private void Update()
        {
            if (isDead || waypoints == null || waypoints.Length == 0) return;

            // Higher hover + gentle wing-flap squash/stretch for flying enemies (no foot walking!)
            if (isFlying && visualTransform != null)
            {
                float hoverY = 0.85f + Mathf.Sin(Time.time * 5.8f + hoverPhase) * 0.13f;
                float flap = Mathf.Sin(Time.time * 13.5f + hoverPhase);
                visualTransform.localPosition = new Vector3(0f, hoverY, 0f);
                visualTransform.localScale = new Vector3(1f + flap * 0.08f, 1f - flap * 0.05f, 1f);
            }

            // Pause briefly while Skeleton plays its crossbow shoot animation
            if (shootPauseTimer > 0f)
            {
                shootPauseTimer -= Time.deltaTime;
                return;
            }

            if (slowTimer > 0f)
            {
                slowTimer -= Time.deltaTime;
                if (slowTimer <= 0f) slowFactor = 1f;
            }

            if (dotTimer > 0f)
            {
                dotTimer -= Time.deltaTime;
                dotTickAccum += Time.deltaTime;
                if (dotTickAccum >= 0.5f)
                {
                    dotTickAccum -= 0.5f;
                    TakeDamage(dotTickDamage, false, true);
                    if (isDead) return;
                }
            }

            // Blocked by Lính Gác Dũng
            if (blockedBy != null)
            {
                return;
            }

            // Ranged crossbow stunner behavior (Skeleton)
            if (canStunDefenders)
            {
                rangedTimer -= Time.deltaTime;
                if (rangedTimer <= 0f)
                {
                    TDDefender victim = FindStunnableDefender();
                    if (victim != null)
                    {
                        rangedTimer = rangedCooldown;
                        shootPauseTimer = 0.35f;
                        if (animator != null)
                        {
                            Vector3 aim = (victim.transform.position - transform.position).normalized;
                            animator.SetFloat("MoveX", aim.x);
                            animator.SetFloat("MoveY", aim.y);
                            animator.SetTrigger("Shoot");
                        }
                        Vector3 boltStart = transform.position + new Vector3(0f, 0.55f, 0f);
                        TDEnemyBolt.Spawn(boltStart, victim, stunDuration);
                        return;
                    }
                    else
                    {
                        rangedTimer = 0.4f;
                    }
                }
            }

            // Necromancer / Boss minion summoning (Undead Executioner)
            if (!string.IsNullOrEmpty(summonEnemyId))
            {
                summonTimer -= Time.deltaTime;
                if (summonTimer <= 0f)
                {
                    summonTimer = summonCooldown;
                    shootPauseTimer = 0.45f;
                    if (animator != null) animator.SetTrigger("Shoot");
                    TDFloatingText.Spawn(transform.position + new Vector3(0f, 1.35f, 0f), "SUMMON!", new Color(0.75f, 0.45f, 1f, 1f), 16, 0.85f);
                    OnSummonRequested?.Invoke(this, summonEnemyId, summonCount, waypoints, waypointIndex);
                    return;
                }
            }

            Vector3 target = waypoints[waypointIndex];
            Vector3 toTarget = target - transform.position;
            float dist = toTarget.magnitude;

            if (dist <= 0.08f)
            {
                waypointIndex++;
                if (waypointIndex >= waypoints.Length)
                {
                    isDead = true;
                    OnRemoved?.Invoke(this, false);
                    Destroy(gameObject);
                    return;
                }
                target = waypoints[waypointIndex];
                toTarget = target - transform.position;
            }

            Vector3 dir = toTarget.normalized;
            transform.position += dir * (moveSpeed * slowFactor * Time.deltaTime);

            if (useFlipXForFacing && sr != null && Mathf.Abs(dir.x) > 0.05f)
            {
                sr.flipX = faceLeftByDefault ? (dir.x > 0f) : (dir.x < 0f);
            }

            if (animator != null)
            {
                animator.SetFloat("MoveX", dir.x);
                animator.SetFloat("MoveY", dir.y);
            }
        }

        public void ApplySlow(float factor, float duration)
        {
            if (immuneToSlow)
            {
                factor = Mathf.Lerp(1f, factor, 0.25f);
            }
            slowFactor = Mathf.Min(slowFactor, factor);
            slowTimer = Mathf.Max(slowTimer, duration);
        }

        public void ApplyDot(int tickDmg, float duration)
        {
            dotTickDamage = Mathf.Max(dotTickDamage, tickDmg);
            dotTimer = Mathf.Max(dotTimer, duration);
        }

        public void PushBack(float distance)
        {
            if (isDead || waypoints == null || waypoints.Length < 2) return;
            int prevIdx = Mathf.Max(0, waypointIndex - 1);
            Vector3 backDir = (waypoints[prevIdx] - transform.position);
            if (backDir.sqrMagnitude > 0.01f)
            {
                transform.position += backDir.normalized * Mathf.Min(distance, backDir.magnitude);
            }
        }

        public void SetBlocked(TDGuardBlocker guard) => blockedBy = guard;

        public void ClearBlockedBy(TDGuardBlocker guard)
        {
            if (blockedBy == guard) blockedBy = null;
        }

        public float GetProgressScore()
        {
            if (waypoints == null || waypointIndex >= waypoints.Length) return 0f;
            float distToNext = Vector3.Distance(transform.position, waypoints[waypointIndex]);
            return waypointIndex * 100f - distToNext;
        }

        private TDDefender FindStunnableDefender()
        {
            TDDefender[] defenders = FindObjectsByType<TDDefender>();
            TDDefender best = null;
            float bestSq = rangedRange * rangedRange;
            foreach (TDDefender d in defenders)
            {
                if (d == null || !d.CanBeStunned) continue;
                float sq = (d.transform.position - transform.position).sqrMagnitude;
                if (sq <= bestSq)
                {
                    bestSq = sq;
                    best = d;
                }
            }
            return best;
        }

        public void TakeDamage(int amount, bool isCrit = false, bool isDot = false)
        {
            if (isDead) return;

            int finalAmount = armorReduction > 0f && !isDot
                ? Mathf.Max(1, Mathf.RoundToInt(amount * (1f - armorReduction)))
                : amount;

            currentHp = Mathf.Max(0, currentHp - finalAmount);
            UpdateHealthBar();

            Vector3 popPos = transform.position + new Vector3(0f, isFlying ? 1.55f : 0.95f, 0f);
            if (isCrit)
                TDFloatingText.Spawn(popPos, $"-{finalAmount}!", new Color(1f, 0.88f, 0.2f, 1f), 19, 0.85f);
            else if (isDot)
                TDFloatingText.Spawn(popPos, $"-{finalAmount}", new Color(1f, 0.55f, 0.2f, 1f), 13, 0.6f);
            else if (armorReduction > 0f && finalAmount < amount)
                TDFloatingText.Spawn(popPos, $"-{finalAmount}", new Color(0.72f, 0.85f, 1f, 1f), 14, 0.65f);
            else
                TDFloatingText.Spawn(popPos, $"-{finalAmount}", Color.white, 15, 0.65f);

            if (berserkAtLowHp && !isBerserk && currentHp > 0 && currentHp <= maxHp * 0.5f)
            {
                isBerserk = true;
                moveSpeed *= 1.55f;
                baseColor = new Color(1f, 0.58f, 0.55f, 1f);
                if (sr != null) sr.color = baseColor;
                TDFloatingText.Spawn(popPos + new Vector3(0f, 0.45f, 0f), "RAGE!", new Color(1f, 0.25f, 0.2f, 1f), 18, 0.95f);
            }

            if (flashRoutine != null) StopCoroutine(flashRoutine);
            flashRoutine = StartCoroutine(HitFlashRoutine());

            if (currentHp <= 0)
            {
                StartCoroutine(DeathRoutine());
            }
        }

        private IEnumerator HitFlashRoutine()
        {
            if (sr != null)
            {
                sr.color = new Color(1f, 0.35f, 0.35f, 1f);
                yield return new WaitForSeconds(0.11f);
                sr.color = baseColor;
            }
            flashRoutine = null;
        }

        private IEnumerator DeathRoutine()
        {
            isDead = true;
            if (TDAudioManager.Instance != null)
            {
                TDAudioManager.Instance.PlaySfx(TDAudioManager.Instance.sfxDeath, 0.65f);
            }
            if (hpBarRoot != null) hpBarRoot.gameObject.SetActive(false);
            if (visualTransform != null)
            {
                visualTransform.localPosition = Vector3.zero;
                visualTransform.localScale = Vector3.one;
            }
            if (animator != null) animator.SetBool("IsDead", true);

            OnRemoved?.Invoke(this, true);
            yield return new WaitForSeconds(0.65f);
            Destroy(gameObject);
        }

        private void BuildHealthBar(float unitScale)
        {
            if (whitePixelSprite == null)
            {
                Texture2D tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
                tex.filterMode = FilterMode.Point;
                tex.SetPixel(0, 0, Color.white);
                tex.Apply();
                whitePixelSprite = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
            }

            GameObject root = new GameObject("HealthBar");
            root.transform.SetParent(transform, false);
            float invScale = 1f / Mathf.Max(0.4f, unitScale);
            root.transform.localScale = new Vector3(invScale, invScale, 1f);
            root.transform.localPosition = new Vector3(0f, isFlying ? 2.35f : 1.55f, 0f);
            hpBarRoot = root.transform;

            GameObject bg = new GameObject("BG");
            bg.transform.SetParent(hpBarRoot, false);
            bg.transform.localScale = new Vector3(0.95f, 0.14f, 1f);
            SpriteRenderer bgSr = bg.AddComponent<SpriteRenderer>();
            bgSr.sprite = whitePixelSprite;
            bgSr.color = new Color(0.08f, 0.08f, 0.1f, 0.85f);
            bgSr.sortingOrder = 30;

            GameObject fill = new GameObject("Fill");
            fill.transform.SetParent(hpBarRoot, false);
            fill.transform.localScale = new Vector3(0.88f, 0.09f, 1f);
            hpFillRenderer = fill.AddComponent<SpriteRenderer>();
            hpFillRenderer.sprite = whitePixelSprite;
            hpFillRenderer.color = new Color(0.25f, 0.92f, 0.35f, 1f);
            hpFillRenderer.sortingOrder = 31;
            hpFillTransform = fill.transform;

            hpBarRoot.gameObject.SetActive(false);
        }

        private void UpdateHealthBar()
        {
            if (hpBarRoot == null || hpFillTransform == null) return;

            float ratio = Mathf.Clamp01((float)currentHp / Mathf.Max(1, maxHp));
            hpBarRoot.gameObject.SetActive(ratio < 1f && ratio > 0f);

            float fullWidth = 0.88f;
            float w = fullWidth * ratio;
            hpFillTransform.localScale = new Vector3(w, 0.09f, 1f);
            hpFillTransform.localPosition = new Vector3(-(fullWidth - w) * 0.5f, 0f, 0f);

            if (hpFillRenderer != null)
            {
                hpFillRenderer.color = ratio > 0.5f
                    ? new Color(0.25f, 0.92f, 0.35f, 1f)
                    : ratio > 0.25f
                        ? new Color(1f, 0.82f, 0.18f, 1f)
                        : new Color(0.95f, 0.25f, 0.22f, 1f);
            }
        }
    }
}
