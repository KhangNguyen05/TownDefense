using System.Collections.Generic;
using TowerDefense.VerticalSlice;
using UnityEngine;

namespace TowerDefense.Gameplay
{
    public enum EvolutionBranch
    {
        None = 0,
        BranchA = 1,
        BranchB = 2
    }

    public class TDDefender : MonoBehaviour
    {
        public string unitId;
        public string displayName;
        public int level = 1;
        public const int MaxLevel = 7;
        public EvolutionBranch branch = EvolutionBranch.None;
        public int totalInvestedGold;

        public AttackStyle attackStyle;
        public bool canHitAir;
        public float attackRange = 3.2f;
        public float attackCooldown = 0.85f;
        public int attackDamage = 1;
        public float projectileSpeed = 8.5f;
        public Sprite[] projectileFrames;
        public Sprite[] branchAProjectileFrames;
        public Sprite[] branchBProjectileFrames;
        public Sprite[] hitVfxFrames;
        public Sprite[] branchAImpactVfxFrames;
        public Sprite[] branchBImpactVfxFrames;
        public Sprite[] branchASlashVfxFrames;
        public Sprite[] branchBSlashVfxFrames;
        public Sprite[] ultimateVfxFrames;
        public Sprite[] ultimateBranchAVfxFrames;
        public Sprite[] ultimateBranchBVfxFrames;
        public Sprite[] branchAAuraFrames;
        public Sprite[] branchBAuraFrames;
        public RuntimeAnimatorController tier4Animator;
        public RuntimeAnimatorController tier7Animator;
        public float hitVfxScale = 0.85f;
        public float hitVfxFps = 20f;

        private float cooldownTimer;
        private float stunTimer;
        private float stunImmunityTimer;
        private float linaAuraTimer;
        private int vexSummonCounter;
        private TDGuardBlocker activeVexClone;
        private float dmgBuffTimer;
        private float dmgBuffMult = 1f;
        private float rangeBuffTimer;
        private float bonusRange;
        private bool tempAirBuff;

        private Vector3 restPosition;
        private float juiceTimer;
        private Vector3 juiceOffset;
        private float auraAnimTimer;
        private int auraFrameIndex;
        private int lv7AttackCounter;

        private TDEnemy currentTarget;
        private Animator animator;
        private SpriteRenderer sr;
        private LineRenderer rangeRing;
        private SpriteRenderer auraSr;
        private SpriteRenderer crownSr;

        private static Sprite auraSprite;
        private static Sprite starBadgeSprite;
        private static Sprite crownBadgeSprite;

        public int UpgradeCost => Mathf.RoundToInt(45 + level * 35);
        public int SellValue => Mathf.RoundToInt(totalInvestedGold * TDProgressManager.SellRefundRate);
        public bool CanUpgrade => level < MaxLevel;
        public bool NeedsBranchChoice => level == 3 && branch == EvolutionBranch.None;
        public bool IsStunned => stunTimer > 0f;
        public bool CanBeStunned => stunTimer <= 0f && stunImmunityTimer <= 0f;

        public string CurrentTitle
        {
            get
            {
                if (level < 4) return displayName;
                bool ultimate = level >= 7;
                switch (unitId)
                {
                    case "Ren":  return ultimate ? TDLoc.T("Thánh Kỵ Sĩ Ren", "Holy Knight Ren") : TDLoc.T("Kỵ Sĩ Diệt Quỷ Ren", "Demon Slayer Ren");
                    case "Bram": return ultimate ? TDLoc.T("Thánh Khiên Bram", "Holy Shield Bram") : TDLoc.T("Chiến Thần Khiên Bram", "Warlord Shield Bram");
                    case "Mira": return ultimate ? TDLoc.T("Thánh Pháp Sư Mira", "Celestial Archmage Mira") : TDLoc.T("Đại Pháp Sư Mira", "Archmage Mira");
                    case "Oru":  return ultimate ? TDLoc.T("Thánh Linh Miêu Oru", "Celestial Cat Oru") : TDLoc.T("Thần Miêu Hộ Vệ Oru", "Guardian Spirit Oru");
                    case "Kael": return ultimate ? TDLoc.T("Thần Tiễn Kael", "Celestial Sniper Kael") : TDLoc.T("Xạ Thủ Phong Ảnh Kael", "Wind Ranger Kael");
                    case "Lina": return ultimate ? TDLoc.T("Thánh Nhạc Sư Lina", "Golden Muse Lina") : TDLoc.T("Chiến Ca Sư Lina", "War Bard Lina");
                    case "Vex":  return ultimate ? TDLoc.T("Chúa Tể Linh Hồn Vex", "Soul Overlord Vex") : TDLoc.T("Kỵ Sĩ Triệu Hồi Vex", "Necro Knight Vex");
                    default:     return displayName;
                }
            }
        }

        public (string aTitle, string bTitle) GetBranchLabels()
        {
            switch (unitId)
            {
                case "Ren":  return (TDLoc.T("Nhánh A: Kiếm Lửa (DOT)", "Path A: Flame Blade (DOT)"), TDLoc.T("Nhánh B: Tam Kiếm Khí (3 Tia)", "Path B: Triple Wave (3x)"));
                case "Bram": return (TDLoc.T("Nhánh A: Khiên Địa Chấn (Làm chậm)", "Path A: Earth Slam (Slow)"), TDLoc.T("Nhánh B: Khiên Thần Quang (AOE rộng)", "Path B: Holy Light (Wide AOE)"));
                case "Mira": return (TDLoc.T("Nhánh A: Hỏa Cầu Nổ AOE", "Path A: Inferno AOE"), TDLoc.T("Nhánh B: Băng Hỏa Làm Chậm", "Path B: Glacial Slow"));
                case "Oru":  return (TDLoc.T("Nhánh A: Liên Hoàn Chí Mạng", "Path A: Thunder Crit"), TDLoc.T("Nhánh B: Vuốt Độc (DOT)", "Path B: Venom Claws (DOT)"));
                case "Kael": return (TDLoc.T("Nhánh A: Tên Xuyên Giáp (Boss Crit)", "Path A: Armor Piercer (Boss Crit)"), TDLoc.T("Nhánh B: Liên Xạ Phong Ảnh (3 Tên)", "Path B: Wind Barrage (3x Arrows)"));
                case "Lina": return (TDLoc.T("Nhánh A: Chiến Ca (+DMG Đồng Đội)", "Path A: War Anthem (+Ally DMG)"), TDLoc.T("Nhánh B: Giai Điệu Vàng (+Gold & Slow)", "Path B: Fortune Melody (+Gold & Slow)"));
                case "Vex":  return (TDLoc.T("Nhánh A: Golem Linh Hồn (Chặn Đường)", "Path A: Soul Golem (Path Blocker)"), TDLoc.T("Nhánh B: Bóng Ma Nổ AOE", "Path B: Shadow Wraiths (AOE Blast)"));
                default:     return (TDLoc.T("Nhánh A", "Path A"), TDLoc.T("Nhánh B", "Path B"));
            }
        }

        public void Initialize(DefenderBlueprint bp)
        {
            unitId = bp.id;
            displayName = bp.displayName;
            level = 1;
            branch = EvolutionBranch.None;
            totalInvestedGold = bp.cost;
            attackStyle = bp.attackStyle;
            canHitAir = bp.canHitAir;
            attackRange = bp.range;
            attackCooldown = bp.cooldown;
            attackDamage = Mathf.Max(1, Mathf.RoundToInt(bp.damage * TDProgressManager.DamageMultiplier));
            projectileSpeed = bp.projectileSpeed;
            projectileFrames = bp.projectileFrames;
            branchAProjectileFrames = bp.branchAProjectileFrames;
            branchBProjectileFrames = bp.branchBProjectileFrames;
            hitVfxFrames = bp.hitVfxFrames;
            branchAImpactVfxFrames = bp.branchAImpactVfxFrames;
            branchBImpactVfxFrames = bp.branchBImpactVfxFrames;
            branchASlashVfxFrames = bp.branchASlashVfxFrames;
            branchBSlashVfxFrames = bp.branchBSlashVfxFrames;
            ultimateVfxFrames = bp.ultimateVfxFrames;
            ultimateBranchAVfxFrames = bp.ultimateBranchAVfxFrames;
            ultimateBranchBVfxFrames = bp.ultimateBranchBVfxFrames;
            branchAAuraFrames = bp.branchAAuraFrames;
            branchBAuraFrames = bp.branchBAuraFrames;
            tier4Animator = bp.tier4AnimatorController;
            tier7Animator = bp.tier7AnimatorController;
            hitVfxScale = bp.hitVfxScale;
            hitVfxFps = bp.hitVfxFps;
            restPosition = transform.position;

            sr = gameObject.AddComponent<SpriteRenderer>();
            sr.sprite = bp.defaultSprite;
            sr.sortingOrder = 10;

            animator = gameObject.AddComponent<Animator>();
            animator.runtimeAnimatorController = bp.animatorController;

            if (bp.shadowSprite != null)
            {
                GameObject sh = new GameObject("Shadow");
                sh.transform.SetParent(transform, false);
                sh.transform.localPosition = new Vector3(0f, -0.05f, 0f);
                SpriteRenderer shSr = sh.AddComponent<SpriteRenderer>();
                shSr.sprite = bp.shadowSprite;
                shSr.sortingOrder = 9;
            }

            CreateAuraVisual();
            CreateRangeRing();
            SetRangeVisible(false);
        }

        public void ApplyStun(float duration)
        {
            if (!CanBeStunned) return;
            stunTimer = duration;
            stunImmunityTimer = duration + 3.5f;
            if (sr != null) sr.color = new Color(0.68f, 0.58f, 1f, 1f);
            if (animator != null) animator.speed = 0f;
            TDFloatingText.Spawn(transform.position + new Vector3(0f, 1.1f, 0f), TDLoc.T("CHOÁNG!", "STUNNED!"), new Color(0.75f, 0.55f, 1f, 1f), 15, 0.9f);
        }

        public void CleanseAndGrantImmunity(float immunitySeconds)
        {
            stunTimer = 0f;
            stunImmunityTimer = Mathf.Max(stunImmunityTimer, immunitySeconds);
            if (sr != null) sr.color = Color.white;
            if (animator != null) animator.speed = 1f;
        }

        public void ApplyDamageBuff(float mult, float duration)
        {
            dmgBuffMult = Mathf.Max(dmgBuffMult, mult);
            dmgBuffTimer = Mathf.Max(dmgBuffTimer, duration);
        }

        public void ApplyRangeAirBuff(float extraRange, float duration)
        {
            bonusRange = Mathf.Max(bonusRange, extraRange);
            tempAirBuff = true;
            rangeBuffTimer = Mathf.Max(rangeBuffTimer, duration);
            UpdateRangeRing();
        }

        public void ApplyFreeUpgrade()
        {
            if (!CanUpgrade) return;
            if (NeedsBranchChoice) ApplyUpgrade(0, EvolutionBranch.BranchA);
            else ApplyUpgrade(0, branch);
        }

        public void ApplyUpgrade(int paidGold, EvolutionBranch chosenBranch = EvolutionBranch.None)
        {
            if (!CanUpgrade) return;
            level++;
            totalInvestedGold += paidGold;

            if (level == 4 && chosenBranch != EvolutionBranch.None)
            {
                branch = chosenBranch;
                attackDamage += 3;
                attackRange += 0.5f;
                if (unitId == "Bram" && branch == EvolutionBranch.BranchB) attackRange += 1.0f;
                transform.localScale = new Vector3(1.06f, 1.06f, 1f);
                if (tier4Animator != null && animator != null) animator.runtimeAnimatorController = tier4Animator;
                TDFloatingText.Spawn(transform.position + new Vector3(0f, 1.3f, 0f), TDLoc.T("TIẾN HÓA!", "EVOLVED!"), new Color(1f, 0.85f, 0.25f, 1f), 17, 1.1f);
                if (ultimateVfxFrames != null && ultimateVfxFrames.Length > 0)
                    VfxPlayerDemo.Spawn("VFX_Evolve4", transform.position + new Vector3(0f, 0.8f, 0f), ultimateVfxFrames, 26f, false, 26, 0.85f);
            }
            else if (level == 7)
            {
                attackDamage += 5;
                attackRange += 0.6f;
                attackCooldown = Mathf.Max(0.28f, attackCooldown * 0.82f);
                transform.localScale = new Vector3(1.13f, 1.13f, 1f);
                if (tier7Animator != null && animator != null) animator.runtimeAnimatorController = tier7Animator;
                TDFloatingText.Spawn(transform.position + new Vector3(0f, 1.45f, 0f), TDLoc.T("THÁNH TIẾN HÓA!", "ULTIMATE EVOLUTION!"), new Color(1f, 0.96f, 0.45f, 1f), 19, 1.35f);
                if (ultimateVfxFrames != null && ultimateVfxFrames.Length > 0)
                    VfxPlayerDemo.Spawn("VFX_Evolve7", transform.position + new Vector3(0f, 0.9f, 0f), ultimateVfxFrames, 24f, false, 26, 1.15f);
            }
            else
            {
                attackDamage += unitId == "Bram" ? 3 : ((unitId == "Mira" || attackStyle == AttackStyle.AoeAroundSelf) ? 2 : 1);
                attackRange += 0.25f;
                attackCooldown = Mathf.Max(0.32f, attackCooldown * 0.90f);
            }

            UpdateAuraVisual();
            UpdateRangeRing();
        }

        public void SetRangeVisible(bool visible)
        {
            if (rangeRing != null) rangeRing.enabled = visible;
        }

        private float EffectiveRange => (attackRange + bonusRange) * TDProgressManager.AttackRangeMultiplier * TDGameManager.RunRangeMult;
        private int EffectiveDamage => Mathf.Max(1, Mathf.RoundToInt(attackDamage * dmgBuffMult * TDGameManager.RunDamageMult));
        private bool EffectiveCanHitAir => canHitAir || tempAirBuff;

        private void Update()
        {
            if (stunImmunityTimer > 0f) stunImmunityTimer -= Time.deltaTime;

            // Lina passive support aura: periodically boosts nearby allies' damage!
            if (unitId == "Lina")
            {
                linaAuraTimer -= Time.deltaTime;
                if (linaAuraTimer <= 0f)
                {
                    linaAuraTimer = 0.65f;
                    float mult = level >= 7 ? (branch == EvolutionBranch.BranchA ? 1.45f : 1.25f)
                               : level >= 4 ? (branch == EvolutionBranch.BranchA ? 1.30f : 1.20f)
                               : 1.15f;
                    float auraRange = EffectiveRange + 2.2f;
                    float rSq = auraRange * auraRange;
                    foreach (var ally in FindObjectsByType<TDDefender>())
                    {
                        if (ally != null && ally != this && (ally.transform.position - transform.position).sqrMagnitude <= rSq)
                            ally.ApplyDamageBuff(mult, 0.9f);
                    }
                }
            }
            if (auraSr != null && auraSr.enabled)
            {
                Sprite[] activeAura = GetActiveAuraFrames();
                if (activeAura != null && activeAura.Length > 0)
                {
                    auraAnimTimer += Time.deltaTime;
                    if (auraAnimTimer >= 0.09f)
                    {
                        auraAnimTimer = 0f;
                        auraFrameIndex = (auraFrameIndex + 1) % activeAura.Length;
                        auraSr.sprite = activeAura[auraFrameIndex];
                    }
                    float pulse = 1f + Mathf.Sin(Time.time * 4.5f) * 0.06f;
                    float baseS = level >= 7 ? 1.15f : 0.92f;
                    auraSr.transform.localScale = new Vector3(baseS * pulse, baseS * 0.62f * pulse, 1f);
                }
                else
                {
                    float pulse = 1f + Mathf.Sin(Time.time * 4.5f) * 0.08f;
                    float baseS = level >= 7 ? 1.25f : 1.0f;
                    auraSr.transform.localScale = new Vector3(baseS * pulse, baseS * pulse, 1f);
                }
            }

            if (juiceTimer > 0f)
            {
                juiceTimer -= Time.deltaTime;
                float t = Mathf.Clamp01(juiceTimer / 0.16f);
                float arc = Mathf.Sin(t * Mathf.PI);
                transform.position = restPosition + juiceOffset * arc;
                float baseScale = level >= 7 ? 1.13f : (level >= 4 ? 1.06f : 1f);
                transform.localScale = new Vector3(baseScale * (1f + 0.12f * arc), baseScale * (1f - 0.08f * arc), 1f);
                if (juiceTimer <= 0f)
                {
                    transform.position = restPosition;
                    transform.localScale = new Vector3(baseScale, baseScale, 1f);
                }
            }
            if (dmgBuffTimer > 0f)
            {
                dmgBuffTimer -= Time.deltaTime;
                if (dmgBuffTimer <= 0f) dmgBuffMult = 1f;
            }
            if (rangeBuffTimer > 0f)
            {
                rangeBuffTimer -= Time.deltaTime;
                if (rangeBuffTimer <= 0f)
                {
                    bonusRange = 0f;
                    tempAirBuff = false;
                    UpdateRangeRing();
                }
            }

            if (stunTimer > 0f)
            {
                stunTimer -= Time.deltaTime;
                if (stunTimer <= 0f)
                {
                    if (sr != null) sr.color = Color.white;
                    if (animator != null) animator.speed = 1f;
                }
                return;
            }

            if (cooldownTimer > 0f) cooldownTimer -= Time.deltaTime;

            currentTarget = FindNearestEnemy();
            if (currentTarget == null) return;

            if (sr != null)
            {
                float dx = currentTarget.transform.position.x - transform.position.x;
                if (Mathf.Abs(dx) > 0.05f) sr.flipX = dx < 0f;
            }

            if (cooldownTimer <= 0f)
            {
                float speedMult = Mathf.Max(0.25f, TDProgressManager.AttackSpeedMultiplier * TDGameManager.RunAttackSpeedMult);
                cooldownTimer = Mathf.Max(0.18f, attackCooldown / speedMult);
                if (animator != null) animator.SetTrigger("Attack");
            }
        }

        private void TriggerAttackJuice(Vector3 targetPos, bool isAoe, bool isRanged)
        {
            juiceTimer = 0.16f;
            Vector3 dir = targetPos - restPosition;
            dir.z = 0f;
            if (dir.sqrMagnitude > 0.001f) dir.Normalize();

            if (isAoe) juiceOffset = new Vector3(0f, 0.28f, 0f);
            else if (isRanged) juiceOffset = -dir * 0.14f + new Vector3(0f, 0.08f, 0f);
            else juiceOffset = dir * 0.24f + new Vector3(0f, 0.06f, 0f);

            if (level >= 7)
            {
                SpawnLv7Afterimage(restPosition + juiceOffset * 0.45f);
                SpawnLv7Afterimage(restPosition + juiceOffset * 0.85f);
            }
        }

        private void SpawnLv7Afterimage(Vector3 pos)
        {
            if (sr == null || sr.sprite == null) return;
            GameObject go = new GameObject("Lv7Afterimage");
            go.transform.position = pos;
            go.transform.localScale = transform.localScale;
            SpriteRenderer ghost = go.AddComponent<SpriteRenderer>();
            ghost.sprite = sr.sprite;
            ghost.flipX = sr.flipX;
            ghost.sortingOrder = sr.sortingOrder - 1;
            ghost.color = branch == EvolutionBranch.BranchA
                ? new Color(1f, 0.72f, 0.25f, 0.65f)
                : new Color(0.45f, 0.92f, 1f, 0.65f);
            go.AddComponent<AfterimageFade>();
        }

        private class AfterimageFade : MonoBehaviour
        {
            private SpriteRenderer r;
            private float life = 0.26f;
            private void Awake() { r = GetComponent<SpriteRenderer>(); }
            private void Update()
            {
                life -= Time.deltaTime;
                if (life <= 0f) { Destroy(gameObject); return; }
                if (r != null)
                {
                    Color c = r.color;
                    c.a = Mathf.Clamp01(life / 0.26f) * 0.65f;
                    r.color = c;
                }
            }
        }

        private void TryTriggerLv7Ultimate(Vector3 impactPos)
        {
            if (level < 7) return;
            lv7AttackCounter++;
            if (lv7AttackCounter < 3) return;
            lv7AttackCounter = 0;

            bool isA = branch == EvolutionBranch.BranchA;
            Sprite[] ultFrames = isA ? ultimateBranchAVfxFrames : ultimateBranchBVfxFrames;
            if (ultFrames == null || ultFrames.Length == 0) ultFrames = ultimateVfxFrames;

            float radius = 2.4f;
            int ultDmg = Mathf.RoundToInt(EffectiveDamage * 2.2f);
            float slowFac = 1f, slowDur = 0f;
            int dotDmg = 0;
            float dotDur = 0f;
            string callout = "ULTIMATE!";
            Color calloutCol = new Color(1f, 0.92f, 0.35f, 1f);
            Vector3 vfxOffset = new Vector3(0f, 0.65f, 0f);
            float vfxScale = 1.15f;

            Color earthBrown = new Color(0.86f, 0.56f, 0.28f, 1f);
            Color holyLight  = new Color(1.00f, 0.98f, 0.80f, 1f);
            Color redFlame   = new Color(1.00f, 0.42f, 0.28f, 1f);
            Color deepBlue   = new Color(0.38f, 0.76f, 1.00f, 1f);

            if (unitId == "Ren")
            {
                callout = isA ? TDLoc.T("HỎA LONG QUYỂN!", "FLAME TORNADO!") : TDLoc.T("THÁNH KIẾM GIÁNG!", "HOLY BLADE!");
                calloutCol = isA ? new Color(1f, 0.35f, 0.15f, 1f) : new Color(0.35f, 0.82f, 1f, 1f);
                radius = 2.6f;
                if (isA) { dotDmg = 8; dotDur = 3.5f; }
                vfxScale = 1.65f;
                if (branchASlashVfxFrames != null && branchBSlashVfxFrames != null)
                    VfxPlayerDemo.Spawn("Lv7_RenRing", impactPos + new Vector3(0f, 0.35f, 0f),
                        isA ? branchASlashVfxFrames : branchBSlashVfxFrames, 16f, false, 27, 2.5f, isA ? redFlame : deepBlue);
                if (branchAAuraFrames != null && branchBAuraFrames != null)
                    VfxPlayerDemo.Spawn("Lv7_RenAuraBurst", impactPos + new Vector3(0f, 0.3f, 0f),
                        isA ? branchAAuraFrames : branchBAuraFrames, 16f, false, 26, 2.3f, isA ? redFlame : deepBlue);
            }
            else if (unitId == "Bram")
            {
                impactPos = transform.position;
                callout = isA ? TDLoc.T("ĐẠI ĐỊA CHẤN!", "EARTHQUAKE!") : TDLoc.T("THÁNH QUANG GIÁNG!", "HOLY SMITE!");
                calloutCol = isA ? earthBrown : holyLight;
                radius = isA ? 3.4f : 4.0f;
                if (isA) { slowFac = 0.30f; slowDur = 4.0f; }
                vfxScale = 1.85f;
                if (branchAImpactVfxFrames != null && branchBImpactVfxFrames != null)
                    VfxPlayerDemo.Spawn("Lv7_BramShock", impactPos + new Vector3(0f, 0.2f, 0f),
                        isA ? branchAImpactVfxFrames : branchBImpactVfxFrames, 14f, false, 26, 3.8f, isA ? earthBrown : holyLight);
            }
            else if (unitId == "Mira")
            {
                callout = isA ? TDLoc.T("THIÊN THẠCH LỬA!", "METEOR STRIKE!") : TDLoc.T("BÃO TUYẾT CỰC ĐẠI!", "BLIZZARD!");
                calloutCol = isA ? new Color(1f, 0.42f, 0.12f, 1f) : new Color(0.45f, 0.90f, 1f, 1f);
                radius = isA ? 3.2f : 3.0f;
                ultDmg = Mathf.RoundToInt(EffectiveDamage * (isA ? 2.6f : 2.0f));
                if (isA) { dotDmg = 6; dotDur = 3.0f; }
                else { slowFac = 0.25f; slowDur = 4.2f; }
                vfxScale = 1.75f;
            }
            else if (unitId == "Oru")
            {
                callout = isA ? TDLoc.T("THIÊN LÔI GIÁNG!", "THUNDERBOLT!") : TDLoc.T("ĐỘC VỤ LAN TỎA!", "VENOM NOVA!");
                calloutCol = isA ? new Color(1f, 0.90f, 0.25f, 1f) : new Color(0.35f, 1f, 0.40f, 1f);
                radius = 2.5f;
                ultDmg = Mathf.RoundToInt(EffectiveDamage * (isA ? 3.2f : 2.1f));
                if (!isA) { dotDmg = 10; dotDur = 4.0f; vfxOffset = new Vector3(0f, 0.35f, 0f); vfxScale = 3.1f; }
                else { vfxOffset = new Vector3(0f, 1.0f, 0f); vfxScale = 1.65f; }
            }
            else if (unitId == "Kael")
            {
                callout = isA ? "STARLIGHT PIERCE!" : "ARROW STORM!";
                calloutCol = new Color(0.35f, 1.0f, 0.85f, 1f);
                radius = isA ? 2.4f : 3.0f;
                ultDmg = Mathf.RoundToInt(EffectiveDamage * (isA ? 2.8f : 2.0f));
                vfxScale = 1.65f;
            }
            else if (unitId == "Lina")
            {
                callout = isA ? "WAR SYMPHONY!" : "GOLDEN FORTUNE!";
                calloutCol = new Color(1.0f, 0.90f, 0.32f, 1f);
                radius = 2.8f;
                ultDmg = Mathf.RoundToInt(EffectiveDamage * 1.8f);
                slowFac = 0.50f; slowDur = 3.0f;
                var gmRef = FindAnyObjectByType<TDGameManager>();
                if (gmRef != null) gmRef.AddGold(isA ? 5 : 10);
                vfxScale = 1.65f;
            }
            else if (unitId == "Vex")
            {
                callout = isA ? "SOUL HARVEST!" : "ABYSSAL NOVA!";
                calloutCol = new Color(0.80f, 0.38f, 1.0f, 1f);
                radius = isA ? 2.6f : 3.2f;
                ultDmg = Mathf.RoundToInt(EffectiveDamage * 2.4f);
                dotDmg = 6; dotDur = 3.0f;
                vfxScale = 1.75f;
            }

            if (ultFrames != null && ultFrames.Length > 0)
            {
                Color? ultTint = (unitId == "Bram") ? (Color?)(isA ? earthBrown : holyLight) : (unitId == "Ren" ? (Color?)(isA ? redFlame : deepBlue) : null);
                VfxPlayerDemo.Spawn($"Lv7_Ult_{unitId}", impactPos + vfxOffset, ultFrames, 18f, false, 28, vfxScale * 1.15f, ultTint);
                Sprite[] satFrames = isA ? branchAImpactVfxFrames : branchBImpactVfxFrames;
                TDPixelBurst.SpawnSatelliteRing(impactPos + new Vector3(0f, 0.35f, 0f), satFrames, 4, 1.35f, 1.85f, 18f, 27, ultTint);
                TDPixelBurst.Spawn(impactPos + new Vector3(0f, 0.45f, 0f), calloutCol, Color.white, 32, 5.2f, 1.65f, 0.58f, 2.8f);
            }
            TDFloatingText.Spawn(impactPos + new Vector3(0f, 1.35f, 0f), callout, calloutCol, 17, 1.15f);

            float rSq = radius * radius;
            foreach (TDEnemy e in FindObjectsByType<TDEnemy>())
            {
                if (e == null || !e.IsAlive) continue;
                if (e.isFlying && !EffectiveCanHitAir) continue;
                if ((e.transform.position - impactPos).sqrMagnitude <= rSq)
                {
                    e.TakeDamage(ultDmg, true, false);
                    if (dotDmg > 0) e.ApplyDot(dotDmg, dotDur);
                    if (slowDur > 0f) e.ApplySlow(slowFac, slowDur);
                }
            }
        }

        public void OnAttackHitFrame()
        {
            if (IsStunned) return;

            if (TDAudioManager.Instance != null)
            {
                TDAudioManager.Instance.PlayAttackForUnit(unitId);
            }

            bool facingLeft = sr != null && sr.flipX;
            bool isUltimate = level >= 7;
            Color earthBrown = new Color(0.86f, 0.56f, 0.28f, 1f);
            Color holyLight  = new Color(1.00f, 0.98f, 0.80f, 1f);
            Color redFlame   = new Color(1.00f, 0.42f, 0.28f, 1f);
            Color deepBlue   = new Color(0.38f, 0.76f, 1.00f, 1f);

            if (attackStyle == AttackStyle.AoeAroundSelf)
            {
                TriggerAttackJuice(restPosition, true, false);
                TDEnemy[] enemies = FindObjectsByType<TDEnemy>();
                float rSq = EffectiveRange * EffectiveRange;
                bool hitAny = false;
                foreach (TDEnemy e in enemies)
                {
                    if (e == null || !e.IsAlive) continue;
                    if (e.isFlying && !EffectiveCanHitAir) continue;
                    if ((e.transform.position - transform.position).sqrMagnitude <= rSq)
                    {
                        e.TakeDamage(EffectiveDamage);
                        if (unitId == "Bram" && level >= 4 && branch == EvolutionBranch.BranchA)
                        {
                            e.ApplySlow(isUltimate ? 0.40f : 0.55f, isUltimate ? 3.2f : 2.5f);
                        }
                        hitAny = true;
                    }
                }
                if (hitAny || currentTarget != null)
                {
                    if (level < 4)
                    {
                        // Lv1-3 Bram: Scaling multi-layer earth slam (grows noticeably from Lv1 -> Lv2 -> Lv3!)
                        float lvScale = 1.0f + (level - 1) * 0.16f;
                        VfxPlayerDemo.Spawn("TD_AoeSlam", transform.position + new Vector3(0f, 0.2f, 0f), hitVfxFrames, 20f, false, 18, 1.45f * lvScale, earthBrown);
                        if (branchAImpactVfxFrames != null && branchAImpactVfxFrames.Length > 0)
                            VfxPlayerDemo.Spawn("TD_BramLv1Ring", transform.position + new Vector3(0f, 0.2f, 0f), branchAImpactVfxFrames, 15f, false, 17, 2.25f * lvScale, earthBrown);
                        if (level >= 2 && branchASlashVfxFrames != null && branchASlashVfxFrames.Length > 0)
                            VfxPlayerDemo.Spawn("TD_BramLv2Dust", transform.position + new Vector3(0f, 0.22f, 0f), branchASlashVfxFrames, 16f, false, 19, 1.65f * lvScale, earthBrown);
                        TDPixelBurst.Spawn(transform.position + new Vector3(0f, 0.2f, 0f), earthBrown, new Color(0.55f, 0.35f, 0.16f, 1f), 14 + level * 3, 3.8f, 1.4f, 0.45f, 4.5f);
                    }
                    else if (branch == EvolutionBranch.BranchA)
                    {
                        // Bram Branch A (Earth / Brown): 5 layered Earth-Brown effects!
                        float mult = isUltimate ? 1.28f : 1.0f;
                        VfxPlayerDemo.Spawn("TD_BramEarthStomp", transform.position + new Vector3(0f, 0.2f, 0f), hitVfxFrames, 18f, false, 18, 1.75f * mult, earthBrown);
                        if (branchAImpactVfxFrames != null && branchAImpactVfxFrames.Length > 0)
                        {
                            VfxPlayerDemo.Spawn("TD_BramEarthShock1", transform.position + new Vector3(0f, 0.2f, 0f), branchAImpactVfxFrames, 14f, false, 19, 3.2f * mult, earthBrown);
                            VfxPlayerDemo.Spawn("TD_BramEarthShock2", transform.position + new Vector3(0f, 0.2f, 0f), branchAImpactVfxFrames, 18f, true, 20, 2.1f * mult, new Color(0.72f, 0.45f, 0.20f, 1f));
                        }
                        if (branchASlashVfxFrames != null && branchASlashVfxFrames.Length > 0)
                        {
                            VfxPlayerDemo.Spawn("TD_BramEarthSpiral", transform.position + new Vector3(0f, 0.25f, 0f), branchASlashVfxFrames, 14f, false, 22, 2.45f * mult, earthBrown);
                            TDPixelBurst.SpawnSatelliteRing(transform.position + new Vector3(0f, 0.2f, 0f), branchASlashVfxFrames, 3, 1.25f * mult, 1.35f * mult, 18f, 21, earthBrown);
                        }
                        TDPixelBurst.Spawn(transform.position + new Vector3(0f, 0.25f, 0f), earthBrown, new Color(1f, 0.80f, 0.42f, 1f), 26, 4.6f, 1.55f, 0.52f, 4.8f);
                    }
                    else
                    {
                        // Bram Branch B (Holy Light / White-Gold): 5 layered Light effects!
                        float mult = isUltimate ? 1.28f : 1.0f;
                        if (branchBImpactVfxFrames != null && branchBImpactVfxFrames.Length > 0)
                        {
                            VfxPlayerDemo.Spawn("TD_BramLightShock1", transform.position + new Vector3(0f, 0.2f, 0f), branchBImpactVfxFrames, 13f, false, 18, 3.5f * mult, holyLight);
                            VfxPlayerDemo.Spawn("TD_BramLightShock2", transform.position + new Vector3(0f, 0.2f, 0f), branchBImpactVfxFrames, 18f, true, 19, 2.3f * mult, Color.white);
                        }
                        if (branchBSlashVfxFrames != null && branchBSlashVfxFrames.Length > 0)
                            VfxPlayerDemo.Spawn("TD_BramLightSpiral", transform.position + new Vector3(0f, 0.25f, 0f), branchBSlashVfxFrames, 14f, false, 22, 2.65f * mult, holyLight);
                        if (ultimateVfxFrames != null && ultimateVfxFrames.Length > 0)
                        {
                            VfxPlayerDemo.Spawn("TD_BramLightBurst", transform.position + new Vector3(0f, 0.35f, 0f), ultimateVfxFrames, 15f, false, 26, 2.3f * mult, holyLight);
                            TDPixelBurst.SpawnSatelliteRing(transform.position + new Vector3(0f, 0.3f, 0f), ultimateVfxFrames, 3, 1.4f * mult, 1.45f * mult, 18f, 25, Color.white);
                        }
                        TDPixelBurst.Spawn(transform.position + new Vector3(0f, 0.35f, 0f), holyLight, Color.white, 28, 4.8f, 1.55f, 0.54f, 1.5f);
                    }

                    TryTriggerLv7Ultimate(transform.position);
                }
                return;
            }

            // Ren Branch B: Multi-Shot Blue Sword Waves (3 targets at Lv4-6, 4 targets at Lv7!)
            if (unitId == "Ren" && level >= 4 && branch == EvolutionBranch.BranchB)
            {
                int maxTargets = isUltimate ? 4 : 3;
                List<TDEnemy> targets = FindEnemiesInRange(maxTargets);
                if (targets.Count == 0) return;

                TriggerAttackJuice(targets[0].transform.position, false, false);
                if (branchBSlashVfxFrames != null && branchBSlashVfxFrames.Length > 0)
                {
                    VfxPlayerDemo.Spawn("TD_RenBSlash1", transform.position + new Vector3(0f, 0.45f, 0f), branchBSlashVfxFrames, 18f, facingLeft, 24, isUltimate ? 2.45f : 2.0f, deepBlue);
                    VfxPlayerDemo.Spawn("TD_RenBSlash2", transform.position + new Vector3(0f, 0.45f, 0f), branchBSlashVfxFrames, 22f, !facingLeft, 25, isUltimate ? 1.85f : 1.5f, Color.white);
                }
                TDPixelBurst.Spawn(transform.position + new Vector3(0f, 0.45f, 0f), deepBlue, Color.white, 14, 3.6f, 1.3f, 0.38f, 1.8f);

                Vector3 muzzle = transform.position + new Vector3(facingLeft ? -0.35f : 0.35f, 0.55f, 0f);
                Sprite[] waveFrames = (branchBProjectileFrames != null && branchBProjectileFrames.Length > 0) ? branchBProjectileFrames : projectileFrames;
                Sprite[] impactVfx = (branchBImpactVfxFrames != null && branchBImpactVfxFrames.Length > 0) ? branchBImpactVfxFrames : hitVfxFrames;
                foreach (var t in targets)
                {
                    TDProjectile.Spawn(muzzle, t, EffectiveDamage, projectileSpeed, waveFrames, impactVfx,
                        0f, 0, 0f, 1f, 0f, deepBlue, isUltimate ? 1.85f : 1.55f, isUltimate ? 2.2f : 1.8f, branchBAuraFrames, deepBlue);
                }
                TryTriggerLv7Ultimate(targets[0].transform.position);
                return;
            }

            TDEnemy target = currentTarget;
            if (target == null || !target.IsAlive || (target.isFlying && !EffectiveCanHitAir)) target = FindNearestEnemy();
            if (target == null || !target.IsAlive) return;

            if (attackStyle == AttackStyle.Projectile && projectileFrames != null && projectileFrames.Length > 0)
            {
                TriggerAttackJuice(target.transform.position, false, unitId == "Mira");
                Vector3 muzzle = transform.position + new Vector3(facingLeft ? -0.35f : 0.35f, 0.55f, 0f);
                float splash = 0f;
                int dotDmg = 0;
                float dotDur = 0f;
                float slowFac = 1f;
                float slowDur = 0f;
                Color? tint = null;
                Color? impTint = null;
                Sprite[] activeProj = projectileFrames;
                Sprite[] impactVfx = hitVfxFrames;
                Sprite[] secondImpact = null;
                float pScale = level >= 7 ? 1.95f : (level >= 4 ? 1.65f : (1.25f + (level - 1) * 0.14f));
                float iScale = level >= 7 ? 2.35f : (level >= 4 ? 1.95f : (1.35f + (level - 1) * 0.16f));

                if (level < 4)
                {
                    if (unitId == "Ren" && branchASlashVfxFrames != null && branchASlashVfxFrames.Length > 0)
                    {
                        Color steelGold = new Color(1f, 0.92f, 0.65f, 1f);
                        VfxPlayerDemo.Spawn("TD_RenLv1Slash", transform.position + new Vector3(0f, 0.45f, 0f), branchASlashVfxFrames, 20f, facingLeft, 24, 1.35f + (level - 1) * 0.18f, steelGold);
                        TDPixelBurst.Spawn(transform.position + new Vector3(0f, 0.45f, 0f), steelGold, Color.white, 8 + level * 2, 3.0f, 1.15f, 0.32f, 2.0f);
                        if (branchAImpactVfxFrames != null && branchAImpactVfxFrames.Length > 0) secondImpact = branchAImpactVfxFrames;
                        impTint = steelGold;
                    }
                    else if (unitId == "Mira")
                    {
                        Color arcaneWarm = new Color(1f, 0.68f, 0.25f, 1f);
                        if (branchAAuraFrames != null && branchAAuraFrames.Length > 0)
                            VfxPlayerDemo.Spawn("TD_MiraLv1Cast", muzzle, branchAAuraFrames, 22f, false, 24, 1.05f + (level - 1) * 0.15f, arcaneWarm);
                        if (branchAImpactVfxFrames != null && branchAImpactVfxFrames.Length > 0) secondImpact = branchAImpactVfxFrames;
                        impTint = arcaneWarm;
                    }
                }
                else if (unitId == "Ren" && level >= 4 && branch == EvolutionBranch.BranchA)
                {
                    dotDmg = isUltimate ? 6 : 3;
                    dotDur = 3.0f;
                    tint = redFlame;
                    impTint = redFlame;
                    if (branchAProjectileFrames != null && branchAProjectileFrames.Length > 0) activeProj = branchAProjectileFrames;
                    if (branchAImpactVfxFrames != null && branchAImpactVfxFrames.Length > 0) impactVfx = branchAImpactVfxFrames;
                    secondImpact = branchAAuraFrames;
                    if (branchASlashVfxFrames != null && branchASlashVfxFrames.Length > 0)
                    {
                        VfxPlayerDemo.Spawn("TD_RenASlash1", transform.position + new Vector3(0f, 0.45f, 0f), branchASlashVfxFrames, 18f, facingLeft, 24, isUltimate ? 2.45f : 2.0f, redFlame);
                        VfxPlayerDemo.Spawn("TD_RenASlash2", transform.position + new Vector3(0f, 0.45f, 0f), branchASlashVfxFrames, 22f, !facingLeft, 25, isUltimate ? 1.85f : 1.5f, new Color(1f, 0.85f, 0.35f, 1f));
                    }
                    TDPixelBurst.Spawn(transform.position + new Vector3(0f, 0.45f, 0f), redFlame, new Color(1f, 0.85f, 0.3f, 1f), 14, 3.6f, 1.3f, 0.38f, 2.0f);
                }
                else if (unitId == "Mira" && level >= 4 && branch == EvolutionBranch.BranchA)
                {
                    splash = isUltimate ? 2.8f : 2.0f;
                    if (isUltimate) { dotDmg = 4; dotDur = 2.5f; }
                    impTint = new Color(1f, 0.55f, 0.22f, 1f);
                    if (branchAProjectileFrames != null && branchAProjectileFrames.Length > 0) activeProj = branchAProjectileFrames;
                    if (branchAImpactVfxFrames != null && branchAImpactVfxFrames.Length > 0) impactVfx = branchAImpactVfxFrames;
                    secondImpact = branchAAuraFrames;
                    if (branchAAuraFrames != null && branchAAuraFrames.Length > 0)
                        VfxPlayerDemo.Spawn("TD_MiraACast", muzzle, branchAAuraFrames, 20f, false, 24, isUltimate ? 1.65f : 1.35f, impTint);
                }
                else if (unitId == "Mira" && level >= 4 && branch == EvolutionBranch.BranchB)
                {
                    slowFac = isUltimate ? 0.35f : 0.50f;
                    slowDur = isUltimate ? 3.8f : 3.0f;
                    impTint = new Color(0.45f, 0.90f, 1f, 1f);
                    if (branchBProjectileFrames != null && branchBProjectileFrames.Length > 0) activeProj = branchBProjectileFrames;
                    if (branchBImpactVfxFrames != null && branchBImpactVfxFrames.Length > 0) impactVfx = branchBImpactVfxFrames;
                    secondImpact = branchBAuraFrames;
                    if (branchBAuraFrames != null && branchBAuraFrames.Length > 0)
                        VfxPlayerDemo.Spawn("TD_MiraBCast", muzzle, branchBAuraFrames, 20f, false, 24, isUltimate ? 1.65f : 1.35f, impTint);
                }
                else if (unitId == "Kael")
                {
                    Color emeraldCyan = new Color(0.32f, 0.98f, 0.85f, 1f);
                    tint = emeraldCyan;
                    impTint = emeraldCyan;
                    if (level >= 4 && branch == EvolutionBranch.BranchB)
                    {
                        // Kael Path B: Wind Barrage — fire 3 rapid arrows!
                        var targets = FindEnemiesInRange(3);
                        int arrowDmg = Mathf.Max(1, Mathf.RoundToInt(EffectiveDamage * (isUltimate ? 0.95f : 0.80f)));
                        foreach (var t in targets)
                        {
                            TDProjectile.Spawn(muzzle, t, arrowDmg, projectileSpeed * 1.25f, activeProj, impactVfx,
                                0f, 0, 0f, 0f, 0f, emeraldCyan, pScale * 0.9f, iScale * 0.9f, branchBAuraFrames, emeraldCyan);
                        }
                        TDPixelBurst.Spawn(muzzle, emeraldCyan, Color.white, 12, 3.8f, 1.1f, 0.32f, 2.0f);
                        TryTriggerLv7Ultimate(target.transform.position);
                        return;
                    }
                    else if (level >= 4 && branch == EvolutionBranch.BranchA)
                    {
                        // Kael Path A: Armor Piercer — high single-target sniper crit!
                        int pierceDmg = Mathf.RoundToInt(EffectiveDamage * (isUltimate ? 2.0f : 1.5f));
                        Color goldCyan = new Color(0.75f, 1.0f, 0.45f, 1f);
                        TDProjectile.Spawn(muzzle, target, pierceDmg, projectileSpeed * 1.35f, activeProj, impactVfx,
                            isUltimate ? 1.6f : 0f, 0, 0f, 0f, 0f, goldCyan, pScale * 1.15f, iScale * 1.25f, branchAAuraFrames, goldCyan);
                        TDPixelBurst.Spawn(muzzle, goldCyan, Color.white, 16, 4.2f, 1.2f, 0.38f, 2.0f);
                        TryTriggerLv7Ultimate(target.transform.position);
                        return;
                    }
                }
                else if (unitId == "Lina")
                {
                    Color museGold = new Color(1.0f, 0.88f, 0.32f, 1f);
                    tint = museGold;
                    impTint = museGold;
                    if (level >= 4 && branch == EvolutionBranch.BranchB)
                    {
                        // Lina Path B: Fortune Melody — bonus gold + slow!
                        slowFac = 0.65f;
                        slowDur = 2.2f;
                        int bonusG = isUltimate ? 6 : 3;
                        var gmRef = FindAnyObjectByType<TDGameManager>();
                        if (gmRef != null) gmRef.AddGold(bonusG);
                        TDFloatingText.Spawn(transform.position + new Vector3(0f, 1.15f, 0f), $"+{bonusG}g", museGold, 13, 0.7f);
                    }
                    TDPixelBurst.Spawn(muzzle, museGold, Color.white, 10, 3.2f, 1.1f, 0.32f, 1.8f);
                }
                else if (unitId == "Vex")
                {
                    Color soulViolet = new Color(0.76f, 0.35f, 1.0f, 1f);
                    tint = soulViolet;
                    impTint = soulViolet;
                    vexSummonCounter++;
                    if (vexSummonCounter >= 6 && activeVexClone == null)
                    {
                        vexSummonCounter = 0;
                        int blockerHp = level >= 7 ? 170 : (level >= 4 && branch == EvolutionBranch.BranchA ? 110 : 65);
                        GameObject ghost = new GameObject("VexSoulBlocker");
                        ghost.transform.position = target.transform.position;
                        TDGuardBlocker blk = ghost.AddComponent<TDGuardBlocker>();
                        blk.maxHp = blockerHp;
                        blk.lifetime = 4.5f;
                        blk.counterDamage = Mathf.Max(3, EffectiveDamage / 2);
                        SpriteRenderer mySr = GetComponent<SpriteRenderer>();
                        blk.Initialize(mySr != null ? mySr.sprite : null, null, hitVfxFrames);
                        SpriteRenderer gSr = ghost.GetComponent<SpriteRenderer>();
                        if (gSr != null) gSr.color = new Color(0.72f, 0.35f, 1f, 0.82f);
                        activeVexClone = blk;
                        TDPixelBurst.Spawn(target.transform.position + new Vector3(0f, 0.35f, 0f), soulViolet, Color.white, 18, 3.8f, 1.4f, 0.45f, 2.2f);
                        TDFloatingText.Spawn(target.transform.position + new Vector3(0f, 1.1f, 0f), "SOUL SUMMON!", soulViolet, 14, 0.9f);
                    }
                    if (level >= 4 && branch == EvolutionBranch.BranchB)
                    {
                        splash = isUltimate ? 2.5f : 1.8f;
                        dotDmg = isUltimate ? 5 : 3;
                        dotDur = 2.5f;
                    }
                }

                TDProjectile.Spawn(muzzle, target, EffectiveDamage, projectileSpeed, activeProj, impactVfx,
                    splash, dotDmg, dotDur, slowFac, slowDur, tint, pScale, iScale, secondImpact, impTint);
                TryTriggerLv7Ultimate(target.transform.position);
            }
            else
            {
                TriggerAttackJuice(target.transform.position, false, false);
                int dmg = EffectiveDamage;
                bool isCrit = false;
                if (unitId == "Oru" && level >= 4 && branch == EvolutionBranch.BranchA)
                {
                    float critChance = isUltimate ? 0.55f : 0.35f;
                    if (Random.value <= critChance)
                    {
                        dmg = Mathf.RoundToInt(dmg * (isUltimate ? 3.0f : 2.5f));
                        isCrit = true;
                    }
                }

                target.TakeDamage(dmg, isCrit, false);

                if (unitId == "Oru" && level >= 4 && branch == EvolutionBranch.BranchB)
                {
                    // Oru Branch B (Emerald Green Poison): 5-layer emerald poison strike!
                    target.ApplyDot(isUltimate ? 7 : 4, 3.0f);
                    float m = isUltimate ? 1.28f : 1.0f;
                    Color poisonGreen = new Color(0.32f, 1.0f, 0.42f, 1f);
                    if (branchBSlashVfxFrames != null && branchBSlashVfxFrames.Length > 0)
                    {
                        VfxPlayerDemo.Spawn("TD_OruBSlash1", target.transform.position + new Vector3(0f, 0.35f, 0f), branchBSlashVfxFrames, 18f, facingLeft, 25, 2.05f * m, poisonGreen);
                        VfxPlayerDemo.Spawn("TD_OruBSlash2", target.transform.position + new Vector3(0f, 0.35f, 0f), branchBSlashVfxFrames, 22f, !facingLeft, 26, 1.55f * m, Color.white);
                    }
                    if (branchBImpactVfxFrames != null && branchBImpactVfxFrames.Length > 0)
                    {
                        VfxPlayerDemo.Spawn("TD_OruBPoison", target.transform.position + new Vector3(0f, 0.35f, 0f), branchBImpactVfxFrames, 15f, false, 24, 2.2f * m, poisonGreen);
                        TDPixelBurst.SpawnSatelliteRing(target.transform.position + new Vector3(0f, 0.35f, 0f), branchBImpactVfxFrames, 3, 0.85f * m, 1.2f * m, 18f, 23, poisonGreen);
                    }
                    TDPixelBurst.Spawn(target.transform.position + new Vector3(0f, 0.4f, 0f), poisonGreen, new Color(0.75f, 1f, 0.4f, 1f), 22, 4.0f, 1.45f, 0.48f, 2.2f);
                }
                else if (unitId == "Oru" && level >= 4 && branch == EvolutionBranch.BranchA)
                {
                    // Oru Branch A (Golden Lightning Crit): 5-layer golden lightning!
                    float m = isUltimate ? 1.28f : 1.0f;
                    Color goldVolt = new Color(1.0f, 0.92f, 0.28f, 1f);
                    if (branchASlashVfxFrames != null && branchASlashVfxFrames.Length > 0)
                    {
                        VfxPlayerDemo.Spawn("TD_OruASlash1", target.transform.position + new Vector3(0f, 0.35f, 0f), branchASlashVfxFrames, 19f, facingLeft, 25, 1.95f * m, goldVolt);
                        VfxPlayerDemo.Spawn("TD_OruASlash2", target.transform.position + new Vector3(0f, 0.35f, 0f), branchASlashVfxFrames, 23f, !facingLeft, 26, 1.45f * m, Color.white);
                    }
                    if (isCrit && branchAImpactVfxFrames != null && branchAImpactVfxFrames.Length > 0)
                    {
                        VfxPlayerDemo.Spawn("TD_OruCritOrb", target.transform.position + new Vector3(0f, 0.45f, 0f), branchAImpactVfxFrames, 16f, false, 26, 2.4f * m);
                        TDPixelBurst.SpawnSatelliteRing(target.transform.position + new Vector3(0f, 0.45f, 0f), branchAImpactVfxFrames, 2, 0.78f * m, 1.4f * m, 18f, 25, goldVolt);
                        if (ultimateVfxFrames != null && ultimateVfxFrames.Length > 0)
                            VfxPlayerDemo.Spawn("TD_OruCritBurst", target.transform.position + new Vector3(0f, 0.45f, 0f), ultimateVfxFrames, 18f, false, 27, 2.2f * m, holyLight);
                    }
                    TDPixelBurst.Spawn(target.transform.position + new Vector3(0f, 0.4f, 0f), goldVolt, Color.white, isCrit ? 24 : 14, 4.4f, 1.45f, 0.44f, 1.8f);
                }
                else
                {
                    // Lv1-3 Oru: Scaling claw swipe + 360 slash arc + bright sparks
                    float lvScale = 1.0f + (level - 1) * 0.16f;
                    Color catGold = new Color(1f, 0.90f, 0.50f, 1f);
                    VfxPlayerDemo.Spawn("TD_MeleeHit", target.transform.position + new Vector3(0f, 0.45f, 0f),
                        hitVfxFrames, hitVfxFps, facingLeft, 25, hitVfxScale * 1.65f * lvScale);
                    if (branchASlashVfxFrames != null && branchASlashVfxFrames.Length > 0)
                        VfxPlayerDemo.Spawn("TD_OruLv1Slash", target.transform.position + new Vector3(0f, 0.35f, 0f),
                            branchASlashVfxFrames, 22f, facingLeft, 26, 1.25f * lvScale, catGold);
                    TDPixelBurst.Spawn(target.transform.position + new Vector3(0f, 0.4f, 0f), catGold, Color.white, 10 + level * 3, 3.4f, 1.25f, 0.38f, 2.2f);
                }
                TryTriggerLv7Ultimate(target.transform.position);
            }
        }

        private TDEnemy FindNearestEnemy()
        {
            TDEnemy[] enemies = FindObjectsByType<TDEnemy>();
            TDEnemy best = null;
            float bestSq = EffectiveRange * EffectiveRange;
            foreach (TDEnemy e in enemies)
            {
                if (e == null || !e.IsAlive) continue;
                if (e.isFlying && !EffectiveCanHitAir) continue;
                float sq = (e.transform.position - transform.position).sqrMagnitude;
                if (sq <= bestSq)
                {
                    bestSq = sq;
                    best = e;
                }
            }
            return best;
        }

        private List<TDEnemy> FindEnemiesInRange(int maxCount)
        {
            var found = new List<TDEnemy>();
            float rSq = EffectiveRange * EffectiveRange;
            foreach (TDEnemy e in FindObjectsByType<TDEnemy>())
            {
                if (e == null || !e.IsAlive) continue;
                if (e.isFlying && !EffectiveCanHitAir) continue;
                if ((e.transform.position - transform.position).sqrMagnitude <= rSq)
                {
                    found.Add(e);
                    if (found.Count >= maxCount) break;
                }
            }
            return found;
        }

        private void CreateAuraVisual()
        {
            if (auraSprite == null)
            {
                const int sz = 40;
                Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
                tex.filterMode = FilterMode.Point;
                for (int y = 0; y < sz; y++)
                    for (int x = 0; x < sz; x++)
                    {
                        float dx = (x - sz * 0.5f) / (sz * 0.45f);
                        float dy = (y - sz * 0.5f) / (sz * 0.25f);
                        float d2 = dx * dx + dy * dy;
                        Color c = (d2 <= 1f && d2 >= 0.55f) ? new Color(1f, 1f, 1f, 0.85f) : Color.clear;
                        tex.SetPixel(x, y, c);
                    }
                tex.Apply();
                auraSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 32f);
            }

            GameObject auraGo = new GameObject("EvolutionAura");
            auraGo.transform.SetParent(transform, false);
            auraGo.transform.localPosition = new Vector3(0f, -0.02f, 0f);
            auraSr = auraGo.AddComponent<SpriteRenderer>();
            auraSr.sprite = auraSprite;
            auraSr.sortingOrder = 9;
            auraSr.enabled = false;

            if (starBadgeSprite == null) starBadgeSprite = MakeBadgeSprite(false);
            if (crownBadgeSprite == null) crownBadgeSprite = MakeBadgeSprite(true);

            GameObject crownGo = new GameObject("EvolutionBadge");
            crownGo.transform.SetParent(transform, false);
            crownGo.transform.localPosition = new Vector3(0f, 1.25f, 0f);
            crownSr = crownGo.AddComponent<SpriteRenderer>();
            crownSr.sortingOrder = 22;
            crownSr.enabled = false;
        }

        private static Sprite MakeBadgeSprite(bool crown)
        {
            const int w = 14, h = 10;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) tex.SetPixel(x, y, Color.clear);

            Color gold = crown ? new Color(1f, 0.88f, 0.2f, 1f) : new Color(0.85f, 0.92f, 1f, 1f);
            Color gem  = crown ? new Color(1f, 0.25f, 0.25f, 1f) : new Color(0.35f, 0.85f, 1f, 1f);

            if (crown)
            {
                for (int x = 2; x <= 11; x++) { tex.SetPixel(x, 1, gold); tex.SetPixel(x, 2, gold); tex.SetPixel(x, 3, gold); }
                for (int y = 4; y <= 7; y++) { tex.SetPixel(2, y, gold); tex.SetPixel(6, y + 1, gold); tex.SetPixel(7, y + 1, gold); tex.SetPixel(11, y, gold); }
                tex.SetPixel(6, 2, gem); tex.SetPixel(7, 2, gem);
            }
            else
            {
                for (int y = 1; y <= 8; y++) tex.SetPixel(6, y, gold);
                for (int x = 3; x <= 9; x++) tex.SetPixel(x, 4, gold);
                tex.SetPixel(6, 4, gem);
            }

            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 24f);
        }

        private Sprite[] GetActiveAuraFrames()
        {
            if (level < 4) return null;
            if (branch == EvolutionBranch.BranchA && branchAAuraFrames != null && branchAAuraFrames.Length > 0)
                return branchAAuraFrames;
            if (branch == EvolutionBranch.BranchB && branchBAuraFrames != null && branchBAuraFrames.Length > 0)
                return branchBAuraFrames;
            return null;
        }

        private void UpdateAuraVisual()
        {
            if (auraSr == null) return;
            if (level < 4)
            {
                auraSr.enabled = false;
                if (crownSr != null) crownSr.enabled = false;
                return;
            }

            auraSr.enabled = true;
            if (crownSr != null)
            {
                crownSr.enabled = true;
                crownSr.sprite = level >= 7 ? crownBadgeSprite : starBadgeSprite;
            }

            Sprite[] activeAura = GetActiveAuraFrames();
            if (activeAura != null && activeAura.Length > 0)
            {
                auraFrameIndex = 0;
                auraSr.sprite = activeAura[0];
                Color auraCol = Color.white;
                if (unitId == "Bram")
                    auraCol = branch == EvolutionBranch.BranchA ? new Color(0.86f, 0.56f, 0.28f, 1f) : new Color(1.00f, 0.98f, 0.78f, 1f);
                else if (unitId == "Ren")
                    auraCol = branch == EvolutionBranch.BranchA ? new Color(1.00f, 0.48f, 0.32f, 1f) : new Color(0.42f, 0.80f, 1.00f, 1f);
                auraCol.a = level >= 7 ? 0.96f : 0.84f;
                auraSr.color = auraCol;
                float baseS = level >= 7 ? 1.25f : 0.98f;
                auraSr.transform.localScale = new Vector3(baseS, baseS * 0.62f, 1f);
                return;
            }

            auraSr.sprite = auraSprite;
            if (level >= 7)
            {
                auraSr.color = new Color(1f, 0.92f, 0.35f, 0.95f);
                auraSr.transform.localScale = new Vector3(1.25f, 1.25f, 1f);
            }
            else if (branch == EvolutionBranch.BranchA)
            {
                auraSr.color = new Color(1f, 0.42f, 0.18f, 0.85f);
                auraSr.transform.localScale = Vector3.one;
            }
            else
            {
                auraSr.color = new Color(0.35f, 0.85f, 1f, 0.85f);
                auraSr.transform.localScale = Vector3.one;
            }
        }

        private void CreateRangeRing()
        {
            GameObject ringGo = new GameObject("RangeRing");
            ringGo.transform.SetParent(transform, false);
            rangeRing = ringGo.AddComponent<LineRenderer>();
            rangeRing.useWorldSpace = false;
            rangeRing.loop = true;
            rangeRing.startWidth = 0.06f;
            rangeRing.endWidth = 0.06f;
            rangeRing.sortingOrder = 20;
            rangeRing.material = new Material(Shader.Find("Sprites/Default"));
            Color c = attackStyle == AttackStyle.AoeAroundSelf
                ? new Color(1f, 0.72f, 0.2f, 0.75f)
                : new Color(0.25f, 0.92f, 1f, 0.75f);
            rangeRing.startColor = c;
            rangeRing.endColor = c;
            UpdateRangeRing();
        }

        private void UpdateRangeRing()
        {
            if (rangeRing == null) return;
            const int segments = 48;
            rangeRing.positionCount = segments;
            for (int i = 0; i < segments; i++)
            {
                float rad = (i / (float)segments) * Mathf.PI * 2f;
                rangeRing.SetPosition(i, new Vector3(Mathf.Cos(rad) * EffectiveRange, Mathf.Sin(rad) * EffectiveRange, 0f));
            }
        }
    }
}
