using System;
using TowerDefense.VerticalSlice;
using UnityEngine;

namespace TowerDefense.Gameplay
{
    [Serializable]
    public class DefenderBlueprint
    {
        public string id;
        public string displayName;
        public string roleDesc;
        public int cost;
        public AttackStyle attackStyle;
        public bool canHitAir;
        public float range;
        public float cooldown;
        public int damage;
        public float projectileSpeed = 8.5f;
        public float hitVfxScale = 0.85f;
        public float hitVfxFps = 20f;
        public RuntimeAnimatorController animatorController;
        public RuntimeAnimatorController tier4AnimatorController;
        public RuntimeAnimatorController tier7AnimatorController;
        public Sprite defaultSprite;
        public Sprite shadowSprite;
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
    }

    [Serializable]
    public class EnemyBlueprint
    {
        public string id;
        public string displayName;
        public int maxHp;
        public float moveSpeed;
        public int goldReward;
        public int baseDamage;
        public float scale = 1f;
        public int sortingOrder = 12;

        [Header("Special Traits")]
        public bool isFlying;
        public Sprite shadowSprite;
        public bool canStunDefenders;
        public float rangedRange = 3.2f;
        public float rangedCooldown = 4.5f;
        public float stunDuration = 1.2f;

        [Header("Advanced Traits (Chapters 6-10 & Endless)")]
        [Range(0f, 0.75f)] public float armorReduction;
        public bool berserkAtLowHp;
        public bool immuneToSlow;
        public string summonEnemyId;
        public float summonCooldown = 6.5f;
        public int summonCount = 2;
        public bool useFlipXForFacing;
        public bool faceLeftByDefault;

        public RuntimeAnimatorController animatorController;
        public Sprite defaultSprite;
    }
}
