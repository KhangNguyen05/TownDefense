using System;
using System.Collections.Generic;
using UnityEngine;

namespace TowerDefense.Gameplay
{
    public enum StarUpgradeType
    {
        StartGold,
        KillGold,
        DefenderDamage,
        AttackSpeed,
        AttackRange,
        BaseHealth,
        SellRefund
    }

    public static class TDProgressManager
    {
        public const int ImplementedStages = 30;
        public const int MaxUpgradeLevel = 3;
        public const int SaveSlotCount = 3;
        public const string EndlessSceneName = "Stage_Endless";
        private const int CurrentSaveVersion = 3;
        private const string SaveVersionKey = "TD_SaveVersion";

        private const string ActiveSlotKey = "TD_ActiveSlot";
        private static readonly string[] AllEnemyIds =
        {
            "Goblin", "Skeleton", "Zombie", "MiniBat", "Bat", "Mosquito", "Eyeball", "LizardDemon", "Orc",
            "FlyingDemon", "MechaGolem", "Minotaur", "UndeadExecutioner", "SoulWisp"
        };

        static TDProgressManager()
        {
            if (PlayerPrefs.GetInt(SaveVersionKey, 0) < CurrentSaveVersion)
            {
                DeleteAllSlots();
                PlayerPrefs.SetInt(SaveVersionKey, CurrentSaveVersion);
                PlayerPrefs.Save();
            }
        }

        public static void DeleteAllSlots()
        {
            for (int slot = 1; slot <= SaveSlotCount; slot++) DeleteSlot(slot);
            PlayerPrefs.DeleteKey(ActiveSlotKey);
            PlayerPrefs.Save();
        }

        public static int ActiveSlot
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt(ActiveSlotKey, 1), 1, SaveSlotCount);
            set
            {
                PlayerPrefs.SetInt(ActiveSlotKey, Mathf.Clamp(value, 1, SaveSlotCount));
                PlayerPrefs.Save();
            }
        }

        private static string K(int slot, string key) => $"S{slot}_{key}";
        private static string K(string key) => K(ActiveSlot, key);

        public static bool SlotHasSave(int slot) => PlayerPrefs.GetInt(K(slot, "Exists"), 0) == 1;

        public static void SelectOrCreateSlot(int slot)
        {
            ActiveSlot = slot;
            if (!SlotHasSave(slot))
            {
                PlayerPrefs.SetInt(K(slot, "Exists"), 1);
                PlayerPrefs.SetInt(K(slot, "UnlockedStage"), 1);
                PlayerPrefs.Save();
            }
        }

        public static void DeleteSlot(int slot)
        {
            PlayerPrefs.DeleteKey(K(slot, "Exists"));
            PlayerPrefs.DeleteKey(K(slot, "UnlockedStage"));
            PlayerPrefs.DeleteKey(K(slot, "BonusTestStars"));
            PlayerPrefs.DeleteKey(K(slot, "EquippedSupports"));
            PlayerPrefs.DeleteKey(K(slot, "TestSupportCh1"));

            for (int s = 1; s <= ImplementedStages; s++) PlayerPrefs.DeleteKey(K(slot, $"Stars_{s}"));
            PlayerPrefs.DeleteKey(K(slot, "EndlessBestWave"));
            foreach (StarUpgradeType t in Enum.GetValues(typeof(StarUpgradeType)))
                PlayerPrefs.DeleteKey(K(slot, $"Upg_{t}"));
            foreach (string id in AllEnemyIds)
            {
                PlayerPrefs.DeleteKey(K(slot, $"Seen_{id}"));
                PlayerPrefs.DeleteKey(K(slot, $"TipEnemy_{id}"));
            }
            foreach (string hid in AllHeroIds)
            {
                PlayerPrefs.DeleteKey(K(slot, $"TipHero_{hid}"));
            }

            PlayerPrefs.Save();
        }

        public static string GetSlotSummary(int slot)
        {
            if (!SlotHasSave(slot)) return "Ô Trống — Bấm để chơi mới (0★)";
            int unlocked = Mathf.Clamp(PlayerPrefs.GetInt(K(slot, "UnlockedStage"), 1), 1, ImplementedStages);
            int stars = GetTotalEarnedStars(slot);
            int bestEndless = GetEndlessBestWave(slot);
            string endlessTag = bestEndless > 0 ? $"  •  Endless: W{bestEndless}" : "";
            return $"Tiếp tục • Đã mở tới Ải {unlocked}  •  Tổng: {stars} ★{endlessTag}";
        }

        public static int HighestUnlockedStage
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt(K("UnlockedStage"), 1), 1, ImplementedStages);
            set
            {
                PlayerPrefs.SetInt(K("Exists"), 1);
                PlayerPrefs.SetInt(K("UnlockedStage"), Mathf.Clamp(value, 1, ImplementedStages));
                PlayerPrefs.Save();
            }
        }

        public static bool IsEndlessUnlocked => HighestUnlockedStage >= 16 || GetStageStars(15) > 0;

        public static int GetEndlessBestWave(int slot = -1)
        {
            int s = slot > 0 ? slot : ActiveSlot;
            return Mathf.Max(0, PlayerPrefs.GetInt(K(s, "EndlessBestWave"), 0));
        }

        public static bool RecordEndlessWave(int waveReached)
        {
            PlayerPrefs.SetInt(K("Exists"), 1);
            int prev = GetEndlessBestWave();
            if (waveReached > prev)
            {
                PlayerPrefs.SetInt(K("EndlessBestWave"), waveReached);
                PlayerPrefs.Save();
                return true;
            }
            return false;
        }

        public static void UnlockNextStage(int clearedStage)
        {
            if (clearedStage >= HighestUnlockedStage)
            {
                HighestUnlockedStage = Mathf.Min(ImplementedStages, clearedStage + 1);
            }
        }

        public static void UnlockChapter1ForTesting()
        {
            if (HighestUnlockedStage < ImplementedStages)
            {
                HighestUnlockedStage = ImplementedStages;
            }
        }

        public static string GetSceneNameForStage(int stageNumber) => $"Stage_{stageNumber:D2}";

        public static int CalculateStars(int remainingHp, int maxHp)
        {
            if (remainingHp >= maxHp) return 3;
            if (remainingHp >= 15) return 2;
            if (remainingHp >= 10) return 1;
            return 0;
        }

        public static int GetStageStars(int stageNumber, int slot = -1)
        {
            int s = slot > 0 ? slot : ActiveSlot;
            return Mathf.Clamp(PlayerPrefs.GetInt(K(s, $"Stars_{stageNumber}"), 0), 0, 3);
        }

        public static int RecordStageClear(int stageNumber, int remainingHp, int maxHp)
        {
            PlayerPrefs.SetInt(K("Exists"), 1);
            int earned = CalculateStars(remainingHp, maxHp);
            int prev = GetStageStars(stageNumber);
            if (earned > prev)
            {
                PlayerPrefs.SetInt(K($"Stars_{stageNumber}"), earned);
                PlayerPrefs.Save();
            }
            UnlockNextStage(stageNumber);
            return earned;
        }

        public static int GetTotalEarnedStars(int slot)
        {
            int sum = PlayerPrefs.GetInt(K(slot, "BonusTestStars"), 0);
            for (int s = 1; s <= ImplementedStages; s++) sum += GetStageStars(s, slot);
            return sum;
        }

        public static int TotalEarnedStars => GetTotalEarnedStars(ActiveSlot);

        public static void AddTestStars(int count)
        {
            PlayerPrefs.SetInt(K("Exists"), 1);
            int cur = PlayerPrefs.GetInt(K("BonusTestStars"), 0);
            PlayerPrefs.SetInt(K("BonusTestStars"), cur + count);
            PlayerPrefs.Save();
        }

        public static int GetUpgradeLevel(StarUpgradeType type)
        {
            return Mathf.Clamp(PlayerPrefs.GetInt(K($"Upg_{type}"), 0), 0, MaxUpgradeLevel);
        }

        public static int GetNextUpgradeCost(StarUpgradeType type)
        {
            int lv = GetUpgradeLevel(type);
            return lv >= MaxUpgradeLevel ? 0 : (lv + 1);
        }

        public static int SpentStars
        {
            get
            {
                int spent = 0;
                foreach (StarUpgradeType t in Enum.GetValues(typeof(StarUpgradeType)))
                {
                    int lv = GetUpgradeLevel(t);
                    spent += lv * (lv + 1) / 2;
                }
                return spent;
            }
        }

        public static int AvailableStars => Mathf.Max(0, TotalEarnedStars - SpentStars);

        public static bool TryBuyUpgrade(StarUpgradeType type)
        {
            int lv = GetUpgradeLevel(type);
            if (lv >= MaxUpgradeLevel) return false;
            int cost = GetNextUpgradeCost(type);
            if (AvailableStars < cost) return false;

            PlayerPrefs.SetInt(K("Exists"), 1);
            PlayerPrefs.SetInt(K($"Upg_{type}"), lv + 1);
            PlayerPrefs.Save();
            return true;
        }

        public static void ResetUpgrades()
        {
            foreach (StarUpgradeType t in Enum.GetValues(typeof(StarUpgradeType)))
                PlayerPrefs.SetInt(K($"Upg_{t}"), 0);
            PlayerPrefs.Save();
        }

        public static int BonusStartGold => GetUpgradeLevel(StarUpgradeType.StartGold) * 20;
        public static float KillGoldMultiplier => 1f + GetUpgradeLevel(StarUpgradeType.KillGold) * 0.10f;
        public static float DamageMultiplier => 1f + GetUpgradeLevel(StarUpgradeType.DefenderDamage) * 0.10f;
        public static float AttackSpeedMultiplier => 1f + GetUpgradeLevel(StarUpgradeType.AttackSpeed) * 0.10f;
        public static float AttackRangeMultiplier => 1f + GetUpgradeLevel(StarUpgradeType.AttackRange) * 0.10f;
        public static int BonusBaseHp => GetUpgradeLevel(StarUpgradeType.BaseHealth) * 3;
        public static float SellRefundRate => 0.70f + GetUpgradeLevel(StarUpgradeType.SellRefund) * 0.10f;

        // Bestiary unlocks per Save Slot
        public static void UnlockEnemy(string enemyId)
        {
            if (string.IsNullOrEmpty(enemyId)) return;
            PlayerPrefs.SetInt(K($"Seen_{enemyId}"), 1);
            PlayerPrefs.Save();
        }

        public static bool IsEnemyUnlocked(string enemyId) => PlayerPrefs.GetInt(K($"Seen_{enemyId}"), 0) == 1;

        public static void UnlockAllBestiary()
        {
            foreach (string id in AllEnemyIds) PlayerPrefs.SetInt(K($"Seen_{id}"), 1);
            PlayerPrefs.Save();
        }

        // NPC Support Loadout per Save Slot (up to 3 NPCs)
        public static bool TestSupportInChapter1
        {
#if UNITY_WEBGL
            get => false;
            set { }
#else
            get => PlayerPrefs.GetInt(K("TestSupportCh1"), 1) == 1; // Enabled by default so user can test 9 NPCs immediately!
            set
            {
                PlayerPrefs.SetInt(K("TestSupportCh1"), value ? 1 : 0);
                PlayerPrefs.Save();
            }
#endif
        }

        public static int GetAllowedSupportSlotsForStage(int stageNumber)
        {
            if (stageNumber >= 13) return 3;
            if (stageNumber >= 10) return 2;
            if (stageNumber >= 7) return 1;
            return TestSupportInChapter1 ? 3 : 0;
        }

        public static List<string> GetEquippedSupports()
        {
            string raw = PlayerPrefs.GetString(K("EquippedSupports"), "BaDonThoi,TiBanhMi,LinhGacDung");
            var list = new List<string>();
            if (string.IsNullOrEmpty(raw)) return list;
            foreach (string s in raw.Split(','))
            {
                string trimmed = s.Trim();
                if (!string.IsNullOrEmpty(trimmed) && !list.Contains(trimmed)) list.Add(trimmed);
            }
            return list;
        }

        public static void SetEquippedSupports(List<string> ids)
        {
            PlayerPrefs.SetInt(K("Exists"), 1);
            PlayerPrefs.SetString(K("EquippedSupports"), string.Join(",", ids));
            PlayerPrefs.Save();
        }

        // Hero Deck / Loadout per Save Slot (pick up to 4 of the 7 main heroes!)
        public static readonly string[] AllHeroIds = { "Ren", "Bram", "Mira", "Oru", "Kael", "Lina", "Vex" };

        public static int GetHeroUnlockStage(string heroId)
        {
            switch (heroId)
            {
                case "Kael": return 4;  // Chapter 2
                case "Lina": return 7;  // Chapter 3
                case "Vex":  return 10; // Chapter 4
                default:     return 1;  // Ren, Bram, Mira, Oru
            }
        }

        public static bool IsHeroUnlocked(string heroId) => HighestUnlockedStage >= GetHeroUnlockStage(heroId);

        public static bool HasSeenHeroTip(string heroId) => PlayerPrefs.GetInt(K($"TipHero_{heroId}"), 0) == 1;
        public static void MarkHeroTipSeen(string heroId)
        {
            PlayerPrefs.SetInt(K($"TipHero_{heroId}"), 1);
            PlayerPrefs.Save();
        }

        public static bool HasSeenEnemyTip(string enemyId) => PlayerPrefs.GetInt(K($"TipEnemy_{enemyId}"), 0) == 1;
        public static void MarkEnemyTipSeen(string enemyId)
        {
            PlayerPrefs.SetInt(K($"TipEnemy_{enemyId}"), 1);
            PlayerPrefs.Save();
        }

        public static List<string> GetEquippedHeroes()
        {
            string raw = PlayerPrefs.GetString(K("EquippedHeroes"), "Ren,Bram,Mira,Oru");
            var list = new List<string>();
            if (!string.IsNullOrEmpty(raw))
            {
                foreach (string s in raw.Split(','))
                {
                    string trimmed = s.Trim();
                    if (!string.IsNullOrEmpty(trimmed) && !list.Contains(trimmed) && IsHeroUnlocked(trimmed))
                        list.Add(trimmed);
                }
            }
            if (list.Count == 0) { list.Add("Ren"); list.Add("Bram"); list.Add("Mira"); list.Add("Oru"); }
            return list;
        }

        public static void SetEquippedHeroes(List<string> ids)
        {
            if (ids == null || ids.Count == 0) return;
            PlayerPrefs.SetInt(K("Exists"), 1);
            PlayerPrefs.SetString(K("EquippedHeroes"), string.Join(",", ids));
            PlayerPrefs.Save();
        }
    }
}
