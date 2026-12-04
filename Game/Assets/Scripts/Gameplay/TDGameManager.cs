using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace TowerDefense.Gameplay
{
    [System.Serializable]
    public class PathLane
    {
        public Vector3[] waypoints;
    }

    public class TDGameManager : MonoBehaviour
    {
        [Header("Stage Identity")]
        public int stageNumber = 1;
        public bool isEndlessMode;

        [Header("Catalogs & Map Data")]
        public DefenderBlueprint[] defenders;
        public EnemyBlueprint[] enemies;
        public Vector3[] waypoints;
        public PathLane[] extraLanes;
        public TDBuildSpot[] buildSpots;

        [Header("Starting Stats")]
        public int startingGold = 180;
        public int startingBaseHp = 20;
        public float autoNextWaveSeconds = 35f;

        public static bool SandboxTestMode;
        public static float RunDamageMult = 1f;
        public static float RunAttackSpeedMult = 1f;
        public static float RunRangeMult = 1f;

        private bool sandboxSpawning = true;
        private readonly float[] sandboxHpOptions = { 1f, 4f, 10f, 25f };
        private int sandboxHpIndex = 1;

        private int currentStage = 1;
        private int nextWaveToCall;
        private int endlessClearedWave;
        private bool endlessNewRecord;
        private int activeSpawners;
        private float autoWaveTimer;
        private bool autoTimerRunning;

        private int gold;
        private int baseHp;
        private int currentMaxBaseHp;
        private int aliveEnemies;
        private bool stageFinished;
        private bool stageWon;
        private int lastEarnedStars;
        private float runGoldMult = 1f;

        private TDBuildSpot selectedSpot;
        private TDBuildSpot hoveredSpot;
        private TDSupportManager supportManager;

        // ---- Barem integration (AI director, cloud, AR) ----
        public TDLaneDirector Director { get; private set; }
        public int Leaks { get; private set; }
        public int StageNumber => currentStage;
        public bool IsEndless => isEndlessMode;
        public bool IsStageFinished => stageFinished;
        public bool IsStageWon => stageWon;
        public int EarnedStars => lastEarnedStars;
        public int CurrentWave => nextWaveToCall;
        public IReadOnlyList<Vector3[]> Lanes => allLanes;
        public TDSupportManager SupportManager => supportManager != null ? supportManager : (supportManager = FindAnyObjectByType<TDSupportManager>());
        public bool ShowsAiChip => !SandboxTestMode && Director != null && allLanes.Count >= 2;
        public int BaseHp => baseHp;
        public int Gold => gold;
        public int AliveEnemies => aliveEnemies;
        private readonly List<TDPathPreview> pathPreviews = new List<TDPathPreview>();
        private readonly List<Vector3[]> allLanes = new List<Vector3[]>();
        private int nextLaneRobin;
        private bool isPaused;

        // Endless 5-wave buff system
        private enum EndlessBuffKind { RecruitHero, DamageUp, AttackSpeedUp, RangeUp, GoldBoost, HealBase, GoldStash }
        private struct EndlessBuffOption
        {
            public EndlessBuffKind kind;
            public string titleVi;
            public string titleEn;
            public string descVi;
            public string descEn;
            public string recruitHeroId;
        }
        private bool awaitingEndlessBuff;
        private int lastBuffWaveTriggered;
        private readonly List<EndlessBuffOption> currentBuffChoices = new List<EndlessBuffOption>();
        private readonly List<string> endlessUnlockedHeroes = new List<string>();
        private int endlessBuffsPickedCount;

        // In-Game Discovery / Intel Popup queue (Hero unlocks & first-time Enemy sightings)
        private struct IntelCard
        {
            public bool isHero;
            public Sprite portrait;
            public string badgeVi;
            public string badgeEn;
            public string titleVi;
            public string titleEn;
            public string bodyVi;
            public string bodyEn;
        }
        private readonly Queue<IntelCard> intelQueue = new Queue<IntelCard>();
        private IntelCard? activeIntelCard;

        public TDDefender SelectedDefender => selectedSpot != null ? selectedSpot.currentDefender : null;

        private readonly float[] speedOptions = { 1f, 2f, 3f };
        private int speedIndex;

        private Dictionary<string, EnemyBlueprint> enemyMap;
        private List<WaveDef> stageWaves;

        private struct SpawnGroup
        {
            public string enemyId;
            public int count;
            public float interval;
            public float hpMult;
            public float speedMult;
            public int laneIndex; // -1 = alternate across all lanes

            public SpawnGroup(string id, int c, float iv, float hp = 1f, float spd = 1f, int lane = -1)
            {
                enemyId = id;
                count = c;
                interval = iv;
                hpMult = hp;
                speedMult = spd;
                laneIndex = lane;
            }
        }

        private class WaveDef
        {
            public SpawnGroup[] groups;
        }

        private void Awake()
        {
            supportManager = FindAnyObjectByType<TDSupportManager>();
            enemyMap = new Dictionary<string, EnemyBlueprint>();
            if (enemies != null)
            {
                foreach (var e in enemies)
                {
                    if (e != null && !string.IsNullOrEmpty(e.id)) enemyMap[e.id] = e;
                }
            }

            allLanes.Clear();
            if (waypoints != null && waypoints.Length >= 2) allLanes.Add(waypoints);
            if (extraLanes != null)
            {
                foreach (var lane in extraLanes)
                {
                    if (lane != null && lane.waypoints != null && lane.waypoints.Length >= 2)
                        allLanes.Add(lane.waypoints);
                }
            }

            for (int i = 0; i < allLanes.Count; i++)
            {
                GameObject previewGo = new GameObject($"PathPreview_{i}");
                TDPathPreview preview = previewGo.AddComponent<TDPathPreview>();
                preview.Initialize(allLanes[i]);
                pathPreviews.Add(preview);
            }

            // Ensure ALL stages (including Stages 01-15) auto-fit 100% full map below the top HUD bar at any resolution!
            Camera mainCam = Camera.main;
            if (mainCam != null && mainCam.GetComponent<TDCameraController>() == null)
            {
                var ppc = mainCam.GetComponent<UnityEngine.Rendering.Universal.PixelPerfectCamera>();
                if (ppc != null) ppc.enabled = false;
                var ctrl = mainCam.gameObject.AddComponent<TDCameraController>();
            }
            TDHudLayout.ResetForNewStage();
            TDHudLayout.TopLeftWidth = SandboxTestMode ? 450f : (isEndlessMode ? 722f : 540f);
            TDHudLayout.TopRightWidth = SandboxTestMode ? 568f : 416f;

            Director = new TDLaneDirector();
            if (GetComponent<TDCloudHooks>() == null) gameObject.AddComponent<TDCloudHooks>();
            if (!SandboxTestMode) TDArMode.EnsureForStage(mainCam);
        }

        private void Start()
        {
            StartStage(stageNumber);
        }

        private void OnDisable()
        {
            Time.timeScale = 1f;
            ResetRunModifiers();
        }

        private void OnDestroy()
        {
            Director?.Dispose();
            Time.timeScale = 1f;
            ResetRunModifiers();
        }

        private static void ResetRunModifiers()
        {
            RunDamageMult = 1f;
            RunAttackSpeedMult = 1f;
            RunRangeMult = 1f;
        }

        private void SetPathPreviewsVisible(bool visible)
        {
            foreach (var p in pathPreviews)
            {
                if (p != null) p.SetVisible(visible);
            }
        }

        public void StartStage(int stageNumber)
        {
            StopAllCoroutines();

            foreach (var e in FindObjectsByType<TDEnemy>()) Destroy(e.gameObject);
            foreach (var p in FindObjectsByType<TDProjectile>()) Destroy(p.gameObject);

            if (buildSpots != null)
            {
                foreach (var spot in buildSpots)
                {
                    if (spot != null) spot.ClearDefenderImmediate();
                }
            }

            SelectSpot(null);
            ResetRunModifiers();
            runGoldMult = 1f;
            nextLaneRobin = 0;
            Leaks = 0;

            currentStage = Mathf.Clamp(stageNumber, 1, TDProgressManager.ImplementedStages);
            stageWaves = isEndlessMode ? new List<WaveDef>() : BuildStageWaves(currentStage);
            nextWaveToCall = 0;
            endlessClearedWave = 0;
            endlessNewRecord = false;
            activeSpawners = 0;
            autoWaveTimer = autoNextWaveSeconds;
            autoTimerRunning = false;

            awaitingEndlessBuff = false;
            lastBuffWaveTriggered = 0;
            currentBuffChoices.Clear();
            endlessBuffsPickedCount = 0;
            endlessUnlockedHeroes.Clear();
            endlessUnlockedHeroes.AddRange(TDProgressManager.GetEquippedHeroes());

            if (SandboxTestMode)
            {
                gold = 99999;
                currentMaxBaseHp = 999;
                baseHp = 999;
            }
            else if (isEndlessMode)
            {
                gold = Mathf.Max(520, startingGold) + TDProgressManager.BonusStartGold + TDCloudConfig.BonusStartGold;
                currentMaxBaseHp = Mathf.Max(25, startingBaseHp) + TDProgressManager.BonusBaseHp;
                baseHp = currentMaxBaseHp;
            }
            else
            {
                gold = Mathf.Max(260, startingGold) + Mathf.Min(currentStage - 1, 16) * 35 + TDProgressManager.BonusStartGold + TDCloudConfig.BonusStartGold;
                currentMaxBaseHp = startingBaseHp + TDProgressManager.BonusBaseHp;
                baseHp = currentMaxBaseHp;
            }

            aliveEnemies = 0;
            stageFinished = false;
            stageWon = false;
            lastEarnedStars = 0;
            isPaused = false;
            SetPathPreviewsVisible(!SandboxTestMode);

            speedIndex = 0;
            Time.timeScale = 1f;
            intelQueue.Clear();
            activeIntelCard = null;

            if (SandboxTestMode)
            {
                sandboxSpawning = true;
                StartCoroutine(SandboxEndlessSpawner());
            }
            else if (!isEndlessMode)
            {
                QueueHeroSpotlightsForStage(currentStage);
            }
        }

        private IEnumerator SandboxEndlessSpawner()
        {
            string[] order = { "Goblin", "Orc", "Skeleton", "MiniBat", "Zombie", "Bat", "LizardDemon", "Mosquito", "Eyeball", "MechaGolem", "Minotaur", "FlyingDemon", "UndeadExecutioner", "SoulWisp" };
            int idx = 0;
            yield return new WaitForSeconds(0.6f);
            while (SandboxTestMode)
            {
                if (sandboxSpawning && !isPaused && aliveEnemies < 28)
                {
                    string eid = order[idx % order.Length];
                    idx++;
                    if (enemyMap != null && enemyMap.TryGetValue(eid, out EnemyBlueprint bp))
                    {
                        SpawnEnemy(bp, sandboxHpOptions[sandboxHpIndex]);
                    }
                }
                yield return new WaitForSeconds(1.05f);
            }
        }

        private List<WaveDef> BuildStageWaves(int stage)
        {
            if (stage == 1)
            {
                return new List<WaveDef>
                {
                    new WaveDef { groups = new[] { new SpawnGroup("Goblin", 6, 1.05f, 0.85f) } },
                    new WaveDef { groups = new[] { new SpawnGroup("Goblin", 6, 0.90f, 0.90f), new SpawnGroup("Skeleton", 3, 1.45f, 0.85f) } },
                    new WaveDef { groups = new[] { new SpawnGroup("Skeleton", 3, 1.35f, 0.95f), new SpawnGroup("Zombie", 4, 1.35f, 0.95f) } }
                };
            }
            if (stage == 2)
            {
                return new List<WaveDef>
                {
                    new WaveDef { groups = new[] { new SpawnGroup("Goblin", 7, 0.85f, 0.95f), new SpawnGroup("MiniBat", 4, 0.95f, 0.80f) } },
                    new WaveDef { groups = new[] { new SpawnGroup("Skeleton", 4, 1.25f, 0.95f), new SpawnGroup("Mosquito", 4, 1.05f, 0.85f) } },
                    new WaveDef { groups = new[] { new SpawnGroup("Zombie", 4, 1.15f, 1.0f), new SpawnGroup("Bat", 3, 1.25f, 0.85f), new SpawnGroup("LizardDemon", 2, 2.2f, 1.0f) } },
                    new WaveDef { groups = new[] { new SpawnGroup("MiniBat", 5, 0.85f, 0.90f), new SpawnGroup("Eyeball", 2, 2.2f, 0.90f), new SpawnGroup("LizardDemon", 2, 2.1f, 1.05f) } }
                };
            }
            // Stages 16..30 (Chapters 6-10): wider multi-lane maps, harder waves, and 5 new elite/boss enemies!
            if (stage >= 16)
            {
                float lateScale = 2.65f + (stage - 15) * 0.34f;
                float spdScale = 1f + Mathf.Min(0.28f, (stage - 15) * 0.018f);
                int lateWaves = stage <= 21 ? 6 : (stage <= 27 ? 7 : 8);
                var result = new List<WaveDef>();

                for (int w = 0; w < lateWaves; w++)
                {
                    float wScale = lateScale * (1f + w * 0.13f);
                    var groups = new List<SpawnGroup>();
                    bool isBossWave = w == lateWaves - 1;
                    bool isMidBoss = w == lateWaves / 2;

                    if (w == 0)
                    {
                        groups.Add(new SpawnGroup("Goblin", 12 + (stage - 15), 0.48f, wScale * 0.95f, spdScale));
                        groups.Add(new SpawnGroup("SoulWisp", 6 + (stage - 15) / 2, 0.72f, wScale * 0.80f, spdScale));
                        groups.Add(new SpawnGroup("Skeleton", 5 + (stage - 15) / 3, 1.05f, wScale * 0.92f, spdScale));
                    }
                    else if (isBossWave)
                    {
                        groups.Add(new SpawnGroup("SoulWisp", 6 + (stage - 15) / 2, 0.65f, wScale * 0.85f, spdScale));
                        if (stage >= 16) groups.Add(new SpawnGroup("MechaGolem", 2 + (stage - 16) / 5, 2.3f, wScale * 1.05f, spdScale));
                        if (stage >= 19) groups.Add(new SpawnGroup("Minotaur", 2 + (stage - 19) / 4, 2.1f, wScale * 1.08f, spdScale));
                        if (stage >= 19) groups.Add(new SpawnGroup("FlyingDemon", 2 + (stage - 19) / 4, 1.9f, wScale * 0.95f, spdScale));
                        if (stage >= 22) groups.Add(new SpawnGroup("UndeadExecutioner", 1 + (stage - 22) / 4, 2.8f, wScale * 1.18f, spdScale));
                        else groups.Add(new SpawnGroup("Orc", 3 + (stage - 15) / 3, 1.85f, wScale * 1.15f, spdScale));
                    }
                    else if (isMidBoss)
                    {
                        groups.Add(new SpawnGroup("MechaGolem", 2 + (stage - 15) / 4, 2.2f, wScale, spdScale));
                        if (stage >= 19) groups.Add(new SpawnGroup("FlyingDemon", 2 + (stage - 18) / 4, 1.8f, wScale * 0.90f, spdScale));
                        else groups.Add(new SpawnGroup("Eyeball", 4 + (stage - 15) / 3, 1.35f, wScale * 0.90f, spdScale));
                        groups.Add(new SpawnGroup("LizardDemon", 4 + (stage - 15) / 3, 1.35f, wScale, spdScale));
                    }
                    else if (w % 2 == 1)
                    {
                        groups.Add(new SpawnGroup("Zombie", 8 + (stage - 15) / 2, 0.82f, wScale, spdScale));
                        groups.Add(new SpawnGroup("Bat", 6 + (stage - 15) / 2, 0.78f, wScale * 0.85f, spdScale));
                        if (stage >= 19) groups.Add(new SpawnGroup("Minotaur", 1 + (stage - 18) / 3, 2.1f, wScale * 0.98f, spdScale));
                        else groups.Add(new SpawnGroup("MechaGolem", 1 + (stage - 15) / 4, 2.3f, wScale * 0.95f, spdScale));
                    }
                    else
                    {
                        groups.Add(new SpawnGroup("Skeleton", 6 + (stage - 15) / 2, 0.95f, wScale * 0.92f, spdScale));
                        groups.Add(new SpawnGroup("SoulWisp", 7 + (stage - 15) / 2, 0.65f, wScale * 0.82f, spdScale));
                        if (stage >= 22) groups.Add(new SpawnGroup("UndeadExecutioner", 1 + (stage - 22) / 5, 2.6f, wScale * 0.95f, spdScale));
                        if (stage >= 19) groups.Add(new SpawnGroup("FlyingDemon", 2 + (stage - 19) / 4, 1.65f, wScale * 0.90f, spdScale));
                    }

                    result.Add(new WaveDef { groups = groups.ToArray() });
                }
                return result;
            }

            // Stages 3..15: smoother progression for 0-star starters while scaling into Ch4-Ch5!
            float scale = 0.85f + (stage - 1) * 0.18f;
            int waveCount = stage <= 6 ? 4 : (stage <= 12 ? 5 : 6);
            var waves = new List<WaveDef>();

            for (int w = 0; w < waveCount; w++)
            {
                float wScale = scale * (1f + w * 0.10f);
                var groups = new List<SpawnGroup>();

                if (w == 0)
                {
                    groups.Add(new SpawnGroup("Goblin", 7 + stage / 2, Mathf.Max(0.60f, 0.90f - stage * 0.02f), wScale));
                    groups.Add(new SpawnGroup("MiniBat", 4 + stage / 3, 0.90f, wScale * 0.82f));
                }
                else if (w == 1)
                {
                    groups.Add(new SpawnGroup("Skeleton", 3 + stage / 3, 1.25f, wScale * 0.88f));
                    groups.Add(new SpawnGroup("Mosquito", 3 + stage / 3, 0.95f, wScale * 0.85f));
                    groups.Add(new SpawnGroup("Zombie", 4 + stage / 3, 1.10f, wScale));
                }
                else if (w == 2)
                {
                    groups.Add(new SpawnGroup("Bat", 3 + stage / 3, 1.05f, wScale * 0.85f));
                    groups.Add(new SpawnGroup("LizardDemon", 2 + stage / 3, 1.65f, wScale));
                    if (stage >= 7) groups.Add(new SpawnGroup("Eyeball", 2 + stage / 4, 1.95f, wScale * 0.88f));
                }
                else if (w < waveCount - 1)
                {
                    groups.Add(new SpawnGroup("Skeleton", 4 + stage / 3, 1.15f, wScale * 0.90f));
                    groups.Add(new SpawnGroup("Eyeball", 2 + stage / 4, 1.75f, wScale * 0.88f));
                    groups.Add(new SpawnGroup("Orc", 1 + stage / 4, 2.5f, wScale));
                }
                else
                {
                    // Final Boss wave of the stage!
                    groups.Add(new SpawnGroup("Eyeball", 2 + stage / 4, 1.65f, wScale * 0.95f));
                    groups.Add(new SpawnGroup("LizardDemon", 2 + stage / 3, 1.50f, wScale * 1.05f));
                    groups.Add(new SpawnGroup("Orc", 2 + stage / 3, 2.2f, wScale * 1.15f));
                }

                waves.Add(new WaveDef { groups = groups.ToArray() });
            }

            return waves;
        }

        private WaveDef GenerateEndlessWave(int waveNum)
        {
            float hpScale = 1.0f + (waveNum - 1) * 0.25f + Mathf.Pow(Mathf.Max(0, waveNum - 8), 1.38f) * 0.085f;
            float spdScale = 1f + Mathf.Min(0.55f, Mathf.Max(0, waveNum - 10) * 0.016f);
            float ivMult = Mathf.Max(0.32f, 1f - waveNum * 0.015f);
            var groups = new List<SpawnGroup>();

            bool isBossWave = waveNum % 5 == 0;
            int swarmCount = 8 + waveNum * 2;

            if (isBossWave)
            {
                int tier = waveNum / 5;
                groups.Add(new SpawnGroup("SoulWisp", 5 + tier * 2, 0.55f * ivMult, hpScale * 0.80f, spdScale));
                groups.Add(new SpawnGroup("MechaGolem", 1 + tier, 1.9f * ivMult, hpScale * 1.05f, spdScale));
                if (waveNum >= 10) groups.Add(new SpawnGroup("Minotaur", 1 + tier, 1.75f * ivMult, hpScale * 1.08f, spdScale));
                if (waveNum >= 10) groups.Add(new SpawnGroup("FlyingDemon", 1 + tier, 1.65f * ivMult, hpScale * 0.95f, spdScale));
                if (waveNum >= 15) groups.Add(new SpawnGroup("UndeadExecutioner", 1 + (tier - 2) / 2, 2.4f * ivMult, hpScale * 1.22f, spdScale));
                else groups.Add(new SpawnGroup("Orc", 2 + tier, 1.7f * ivMult, hpScale * 1.15f, spdScale));
            }
            else
            {
                int pattern = waveNum % 4;
                if (pattern == 1)
                {
                    groups.Add(new SpawnGroup("Goblin", swarmCount, 0.42f * ivMult, hpScale * 0.90f, spdScale));
                    groups.Add(new SpawnGroup("MiniBat", 6 + waveNum, 0.55f * ivMult, hpScale * 0.80f, spdScale));
                    if (waveNum >= 6) groups.Add(new SpawnGroup("Minotaur", 1 + waveNum / 7, 1.85f * ivMult, hpScale, spdScale));
                }
                else if (pattern == 2)
                {
                    groups.Add(new SpawnGroup("Skeleton", 5 + waveNum, 0.85f * ivMult, hpScale * 0.92f, spdScale));
                    groups.Add(new SpawnGroup("Zombie", 6 + waveNum, 0.78f * ivMult, hpScale, spdScale));
                    groups.Add(new SpawnGroup("SoulWisp", 4 + waveNum / 2, 0.62f * ivMult, hpScale * 0.82f, spdScale));
                    if (waveNum >= 7) groups.Add(new SpawnGroup("MechaGolem", 1 + waveNum / 8, 2.0f * ivMult, hpScale * 0.95f, spdScale));
                }
                else if (pattern == 3)
                {
                    groups.Add(new SpawnGroup("Bat", 6 + waveNum, 0.68f * ivMult, hpScale * 0.85f, spdScale));
                    groups.Add(new SpawnGroup("Mosquito", 6 + waveNum, 0.60f * ivMult, hpScale * 0.82f, spdScale));
                    groups.Add(new SpawnGroup("Eyeball", 2 + waveNum / 3, 1.35f * ivMult, hpScale * 0.90f, spdScale));
                    if (waveNum >= 8) groups.Add(new SpawnGroup("FlyingDemon", 1 + waveNum / 6, 1.65f * ivMult, hpScale * 0.95f, spdScale));
                }
                else
                {
                    groups.Add(new SpawnGroup("LizardDemon", 3 + waveNum / 2, 1.15f * ivMult, hpScale, spdScale));
                    groups.Add(new SpawnGroup("Orc", 2 + waveNum / 4, 1.75f * ivMult, hpScale * 1.05f, spdScale));
                    if (waveNum >= 9) groups.Add(new SpawnGroup("MechaGolem", 1 + waveNum / 7, 1.9f * ivMult, hpScale, spdScale));
                    if (waveNum >= 12) groups.Add(new SpawnGroup("UndeadExecutioner", 1 + waveNum / 12, 2.4f * ivMult, hpScale, spdScale));
                }
            }

            return new WaveDef { groups = groups.ToArray() };
        }

        private void TriggerEndlessBuffModal(int clearedWave)
        {
            awaitingEndlessBuff = true;
            lastBuffWaveTriggered = clearedWave;
            currentBuffChoices.Clear();
            Time.timeScale = 0f;

            // Guarantee 1 hero recruitment option if player hasn't unlocked all 7/7 main heroes yet!
            var unowned = new List<DefenderBlueprint>();
            if (defenders != null)
            {
                foreach (var bp in defenders)
                {
                    if (bp != null && !endlessUnlockedHeroes.Contains(bp.id)) unowned.Add(bp);
                }
            }
            if (unowned.Count > 0)
            {
                DefenderBlueprint pick = unowned[UnityEngine.Random.Range(0, unowned.Count)];
                currentBuffChoices.Add(new EndlessBuffOption
                {
                    kind = EndlessBuffKind.RecruitHero,
                    recruitHeroId = pick.id,
                    titleVi = $"Chiêu Mộ: {pick.displayName}",
                    titleEn = $"Recruit: {pick.displayName}",
                    descVi = $"Thêm {pick.displayName} vào đội hình ({endlessUnlockedHeroes.Count + 1}/{defenders.Length}) + tặng 100 Vàng!",
                    descEn = $"Add {pick.displayName} to your roster ({endlessUnlockedHeroes.Count + 1}/{defenders.Length}) + 100 Gold!"
                });
            }

            var pool = new List<EndlessBuffOption>
            {
                new EndlessBuffOption { kind = EndlessBuffKind.DamageUp, titleVi = "Cường Hóa Sát Thương", titleEn = "Power Surge", descVi = "+20% Sát thương cho toàn bộ nhân vật.", descEn = "+20% Damage for all defenders." },
                new EndlessBuffOption { kind = EndlessBuffKind.AttackSpeedUp, titleVi = "Nhịp Đánh Thần Tốc", titleEn = "Frenzy Haste", descVi = "+15% Tốc độ đánh cho toàn bộ nhân vật.", descEn = "+15% Attack Speed for all defenders." },
                new EndlessBuffOption { kind = EndlessBuffKind.RangeUp, titleVi = "Thiên Nhãn Viễn Xạ", titleEn = "Eagle Vision", descVi = "+12% Tầm bắn cho toàn bộ nhân vật.", descEn = "+12% Range for all defenders." },
                new EndlessBuffOption { kind = EndlessBuffKind.GoldBoost, titleVi = "Thương Nhân Chiến Địa", titleEn = "War Profiteer", descVi = "+25% Vàng diệt quái & nhận ngay +250 Vàng.", descEn = "+25% Kill Gold & instant +250 Gold." },
                new EndlessBuffOption { kind = EndlessBuffKind.HealBase, titleVi = "Gia Cố Thành Lũy", titleEn = "Fortify Citadel", descVi = "Tăng +4 Máu tối đa & hồi +8 Máu Làng.", descEn = "+4 Max Base HP & heal +8 Village HP." },
                new EndlessBuffOption { kind = EndlessBuffKind.GoldStash, titleVi = "Kho Báu Chiến Trường", titleEn = "Royal Treasury", descVi = "Nhận ngay +450 Vàng để nâng cấp trụ.", descEn = "Instant +450 Gold to upgrade your towers." }
            };

            while (currentBuffChoices.Count < 3 && pool.Count > 0)
            {
                int r = UnityEngine.Random.Range(0, pool.Count);
                currentBuffChoices.Add(pool[r]);
                pool.RemoveAt(r);
            }
        }

        private void ApplyEndlessBuff(EndlessBuffOption opt)
        {
            endlessBuffsPickedCount++;
            switch (opt.kind)
            {
                case EndlessBuffKind.RecruitHero:
                    if (!string.IsNullOrEmpty(opt.recruitHeroId) && !endlessUnlockedHeroes.Contains(opt.recruitHeroId))
                        endlessUnlockedHeroes.Add(opt.recruitHeroId);
                    gold += 100;
                    break;
                case EndlessBuffKind.DamageUp:
                    RunDamageMult += 0.20f;
                    break;
                case EndlessBuffKind.AttackSpeedUp:
                    RunAttackSpeedMult += 0.15f;
                    break;
                case EndlessBuffKind.RangeUp:
                    RunRangeMult += 0.12f;
                    break;
                case EndlessBuffKind.GoldBoost:
                    runGoldMult += 0.25f;
                    gold += 250;
                    break;
                case EndlessBuffKind.HealBase:
                    currentMaxBaseHp += 4;
                    baseHp = Mathf.Min(currentMaxBaseHp, baseHp + 8);
                    break;
                case EndlessBuffKind.GoldStash:
                    gold += 450;
                    break;
            }

            if (TDAudioManager.Instance != null)
            {
                TDAudioManager.Instance.PlaySfx(TDAudioManager.Instance.sfxVictory, 0.75f);
            }

            awaitingEndlessBuff = false;
            currentBuffChoices.Clear();
            autoTimerRunning = true;
            autoWaveTimer = 18f;
            if (!isPaused) Time.timeScale = speedOptions[speedIndex];
        }

        private void Update()
        {
            if (activeIntelCard.HasValue)
            {
                if (Keyboard.current != null && (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.escapeKey.wasPressedThisFrame))
                {
                    DismissIntelCard();
                }
                return;
            }

            if (!stageFinished && !awaitingEndlessBuff && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                TogglePause();
            }

            if (isPaused || awaitingEndlessBuff) return;
            if (SandboxTestMode)
            {
                gold = 99999;
                baseHp = 999;
            }
            HandleMouseInput();
            if (!SandboxTestMode) UpdateWaveTimer();
        }

        private void TogglePause()
        {
            if (awaitingEndlessBuff || activeIntelCard.HasValue) return;
            isPaused = !isPaused;
            Time.timeScale = isPaused ? 0f : speedOptions[speedIndex];
        }

        private void EnqueueIntelCard(IntelCard card)
        {
            if (SandboxTestMode || stageFinished) return;
            if (!activeIntelCard.HasValue)
            {
                activeIntelCard = card;
                Time.timeScale = 0f;
            }
            else
            {
                intelQueue.Enqueue(card);
            }
        }

        private void DismissIntelCard()
        {
            if (intelQueue.Count > 0)
            {
                activeIntelCard = intelQueue.Dequeue();
                Time.timeScale = 0f;
            }
            else
            {
                activeIntelCard = null;
                if (!isPaused && !awaitingEndlessBuff && !stageFinished)
                    Time.timeScale = speedOptions[speedIndex];
            }
        }

        private Sprite FindDefenderSprite(string id)
        {
            if (defenders == null) return null;
            foreach (var d in defenders)
                if (d != null && d.id == id) return d.defaultSprite;
            return null;
        }

        private void QueueHeroSpotlightsForStage(int stage)
        {
            switch (stage)
            {
                case 1:
                    TryQueueHeroTip("Ren", "Ren — Kiếm Sĩ Khăn Đỏ", "Ren — Red-Scarf Swordsman",
                        "• Vai trò: Sát thương đơn tầm trung (Đánh được cả ĐẤT + KHÔNG).\n• Lv 4: Chọn Nhánh A (Kiếm Lửa đốt DOT) hoặc Nhánh B (Tam Kiếm Khí 3 tia).\n• Lv 7: Tiến hóa Thánh Kỵ Sĩ — kỹ năng tối thượng càn quét cực mạnh!",
                        "• Role: Mid-range single target (Hits GROUND + AIR).\n• Lv 4: Choose Path A (Flame DOT) or Path B (Triple Sword Wave).\n• Lv 7: Evolves into Holy Knight with devastating ultimate strikes!");
                    TryQueueHeroTip("Bram", "Bram — Hiệp Sĩ Khiên Sắt", "Bram — Iron Shield Knight",
                        "• Vai trò: Sát thương AOE mặt đất (chuyên dọn đàn Goblin/Zombie).\n• Lv 4: Nhánh A (Khiên Địa Chấn làm chậm) hoặc Nhánh B (Khiên Thần Quang AOE cực rộng).\n• Lv 7: Tiến hóa Thánh Khiên với sóng chấn động khổng lồ!",
                        "• Role: Ground AOE slammer (crushes Goblin/Zombie swarms).\n• Lv 4: Path A (Earth Slow) or Path B (Wide Holy AOE).\n• Lv 7: Evolves into Holy Shield with massive shockwaves!");
                    TryQueueHeroTip("Mira", "Mira — Pháp Sư Nguyên Tố", "Mira — Elemental Mage",
                        "• Vai trò: Sát thương phép tầm xa cực cao (Đánh ĐẤT + KHÔNG).\n• Lv 4: Nhánh A (Hỏa Cầu Nổ AOE) hoặc Nhánh B (Băng Hỏa làm chậm).\n• Lv 7: Đại Pháp Sư Tối Thượng — khắc tinh của Boss và quái bay!",
                        "• Role: High-damage long-range mage (GROUND + AIR).\n• Lv 4: Path A (Inferno AOE) or Path B (Glacial Slow).\n• Lv 7: Celestial Archmage — melts Bosses and air waves!");
                    TryQueueHeroTip("Oru", "Oru — Linh Miêu Hộ Vệ", "Oru — Guardian Spirit Cat",
                        "• Vai trò: Tốc độ cào cực nhanh, sát thương đơn mặt đất (chi phí rẻ).\n• Lv 4: Nhánh A (Liên Hoàn Chí Mạng) hoặc Nhánh B (Vuốt Độc DOT xuyên giáp).\n• Lv 7: Thánh Linh Miêu — xé nát quái giáp dày bằng tốc độ!",
                        "• Role: Ultra-fast melee single target (Ground, low cost).\n• Lv 4: Path A (Thunder Crit) or Path B (Venom DOT pierces armor).\n• Lv 7: Celestial Cat — shreds armored elites with rapid slashes!");
                    break;
                case 4:
                    TryQueueHeroTip("Kael", "MỞ KHÓA TƯỚNG MỚI: Kael — Cung Thủ", "NEW HERO UNLOCKED: Kael — Wind Archer",
                        "• Đã mở khóa Kael! Bạn có thể đổi vào đội hình ở Sảnh Chính (Đội Hình Tướng).\n• Vai trò: Tầm bắn XA NHẤT đội (6.2), chuyên bắn tỉa quái bay & Skeleton.\n• Lv 4: Tên Xuyên Giáp (Boss Crit) hoặc Liên Xạ 3 Tên • Lv 7: Thần Tiễn Kael!",
                        "• Kael is now unlocked! Equip him in the Hub's Hero Squad menu.\n• Role: Longest sniper range (6.2), shreds flyers & Skeletons.\n• Lv 4: Armor Piercer or 3x Wind Barrage • Lv 7: Celestial Sniper!");
                    break;
                case 7:
                    TryQueueHeroTip("Lina", "MỞ KHÓA TƯỚNG MỚI: Lina — Nhạc Sư", "NEW HERO UNLOCKED: Lina — Support Bard",
                        "• Đã mở khóa Lina! Đổi vào đội hình ở Sảnh Chính (Đội Hình Tướng).\n• Vai trò: Buff +DMG cho toàn bộ tướng đứng xung quanh & tạo thêm vàng.\n• Lv 4: Chiến Ca (+DMG lớn) hoặc Giai Điệu Vàng (+Gold & Slow) • Lv 7: Thánh Nhạc Sư!",
                        "• Lina is now unlocked! Equip her in the Hub's Hero Squad menu.\n• Role: Passively buffs nearby allies' DMG & generates bonus gold.\n• Lv 4: War Anthem or Fortune Melody • Lv 7: Golden Muse!");
                    break;
                case 10:
                    TryQueueHeroTip("Vex", "MỞ KHÓA TƯỚNG MỚI: Vex — Triệu Hồi Sư", "NEW HERO UNLOCKED: Vex — Dark Summoner",
                        "• Đã mở khóa Vex! Đổi vào đội hình ở Sảnh Chính (Đội Hình Tướng).\n• Vai trò: Triệu hồi Linh Hồn chặn đứng quái ngay trên đường đi mỗi 3 đòn.\n• Lv 4: Golem Linh Hồn (Chặn siêu trâu) hoặc Bóng Ma Nổ AOE • Lv 7: Chúa Tể Linh Hồn!",
                        "• Vex is now unlocked! Equip him in the Hub's Hero Squad menu.\n• Role: Summons spectral path blockers every 3rd attack.\n• Lv 4: Soul Golem Blocker or Shadow AOE Blast • Lv 7: Soul Overlord!");
                    break;
            }
        }

        private void TryQueueHeroTip(string heroId, string titleVi, string titleEn, string bodyVi, string bodyEn)
        {
            if (TDProgressManager.HasSeenHeroTip(heroId)) return;
            TDProgressManager.MarkHeroTipSeen(heroId);
            EnqueueIntelCard(new IntelCard
            {
                isHero = true,
                portrait = FindDefenderSprite(heroId),
                badgeVi = "THÔNG TIN NHÂN VẬT",
                badgeEn = "HERO SPOTLIGHT",
                titleVi = titleVi,
                titleEn = titleEn,
                bodyVi = bodyVi.Replace("• ", "- ").Replace("\n", "\n\n"),
                bodyEn = bodyEn.Replace("• ", "- ").Replace("\n", "\n\n")
            });
        }

        private void TryQueueEnemyIntel(EnemyBlueprint bp)
        {
            if (SandboxTestMode || bp == null || TDProgressManager.HasSeenEnemyTip(bp.id)) return;
            TDProgressManager.MarkEnemyTipSeen(bp.id);

            string titleVi = bp.displayName, titleEn = bp.id;
            string bodyVi, bodyEn;
            switch (bp.id)
            {
                case "Goblin":
                    titleVi = "Goblin Đạo Tặc"; titleEn = "Goblin Raider";
                    bodyVi = "• Mặt đất • Rất nhanh, máu thấp, đi thành đàn.\n• Mẹo: Đặt Bram ở khúc cua để đập khiên AOE dọn sạch cả đàn!";
                    bodyEn = "• Ground • Very fast, low HP swarm.\n• Tip: Place Bram at corners to wipe whole packs with AOE slams!";
                    break;
                case "Skeleton":
                    titleVi = "Xương Xạ Thủ"; titleEn = "Skeleton Crossbowman";
                    bodyVi = "• Mặt đất • Có thể bắn nỏ làm CHOÁNG tướng trong 1.2s!\n• Mẹo: Dùng tướng tầm xa như Mira hoặc Kael hạ từ xa.";
                    bodyEn = "• Ground • Fires bolts that STUN your defenders for 1.2s!\n• Tip: Snipe from afar with Mira or Kael.";
                    break;
                case "Zombie":
                    titleVi = "Zombie Lờ Đờ"; titleEn = "Shambling Zombie";
                    bodyVi = "• Mặt đất • Đi chậm nhưng máu dày (lọt làng mất 2 Máu).\n• Mẹo: Kết hợp làm chậm hoặc dồn sát thương đơn từ Oru/Ren.";
                    bodyEn = "• Ground • Slow but tanky (deals 2 Base HP damage).\n• Tip: Focus single-target DPS from Oru or Ren.";
                    break;
                case "MiniBat":
                case "Bat":
                case "Mosquito":
                case "Eyeball":
                    titleVi = $"{bp.displayName} (Quái Bay)"; titleEn = $"{bp.id} (Flying)";
                    bodyVi = "• BAY TRÊN KHÔNG — Bram & Oru không thể đánh trúng!\n• Mẹo: Bắt buộc bố trí Ren, Mira hoặc Kael để phòng không.";
                    bodyEn = "• FLYING — Ground-only heroes (Bram, Oru) cannot hit it!\n• Tip: Deploy Ren, Mira, or Kael for anti-air coverage.";
                    break;
                case "LizardDemon":
                    titleVi = "Thằn Lằn Quỷ Tinh Anh"; titleEn = "Lizard Demon (Elite)";
                    bodyVi = "• Tinh anh mặt đất • Máu cao, gây 3 sát thương nếu lọt làng.\n• Mẹo: Nâng cấp tướng lên Lv4 để chọn nhánh sát thương mạnh!";
                    bodyEn = "• Heavy ground elite • High HP, deals 3 Base HP damage.\n• Tip: Evolve your heroes to Lv4 to break through its HP!";
                    break;
                case "Orc":
                    titleVi = "BOSS: Orc Khổng Lồ"; titleEn = "BOSS: Giant Orc";
                    bodyVi = "• BOSS • Máu cực trâu, lọt làng mất 5 Máu!\n• Mẹo: Dồn hỏa lực Mira/Kael nâng cấp + kỹ năng NPC hỗ trợ.";
                    bodyEn = "• BOSS • Massive HP, deals 5 Base HP damage!\n• Tip: Focus upgraded Mira/Kael firepower + Support NPC skills.";
                    break;
                case "MechaGolem":
                    titleVi = "QUÁI MỚI: Golem Đá Cơ Khí"; titleEn = "NEW ENEMY: Mecha-Stone Golem";
                    bodyVi = "• GIÁP CỨNG: Giảm 40% mọi sát thương trực tiếp!\n• Mẹo: Sát thương đốt/độc (DOT) của Ren Nhánh A & Oru Nhánh B XUYÊN GIÁP 100%!";
                    bodyEn = "• ARMORED: Reduces direct hit damage by 40%!\n• Tip: Burn/Poison DOT (Ren Path A, Oru Path B) PIERCES armor!";
                    break;
                case "Minotaur":
                    titleVi = "QUÁI MỚI: Ngưu Ma Vương"; titleEn = "NEW ENEMY: Berserker Minotaur";
                    bodyVi = "• CUỒNG NỘ: Dưới 50% máu sẽ tăng +55% tốc chạy & KHÁNG LÀM CHẬM!\n• Mẹo: Dồn sát thương bùng nổ kết liễu nhanh khi nó vừa hóa đỏ.";
                    bodyEn = "• BERSERK: Below 50% HP gains +55% speed & resists slows!\n• Tip: Burst it down quickly once it enters RAGE mode.";
                    break;
                case "FlyingDemon":
                    titleVi = "QUÁI MỚI: Ác Quỷ Bay"; titleEn = "NEW ENEMY: Infernal Flying Demon";
                    bodyVi = "• BAY TRÊN KHÔNG + Phun cầu lửa làm CHOÁNG tướng!\n• Mẹo: Đặt nhiều tướng đánh không (Kael, Mira, Ren) cách nhau để tránh bị choáng cùng lúc.";
                    bodyEn = "• FLYING + Hurls fireballs that STUN your heroes!\n• Tip: Spread out Kael, Mira, and Ren so they cover each other.";
                    break;
                case "UndeadExecutioner":
                    titleVi = "BOSS MỚI: Tử Thần Đao Phủ"; titleEn = "NEW BOSS: Undead Executioner";
                    bodyVi = "• BOSS TRIỆU HỒI: Liên tục gọi thêm Hồn Ma Bay dọc đường đi!\n• Mẹo: Dồn toàn lực hạ Đao Phủ càng sớm càng tốt và luôn có tướng phòng không.";
                    bodyEn = "• SUMMONER BOSS: Periodically conjures flying Soul Wisps!\n• Tip: Focus-fire the Executioner immediately and keep anti-air ready.";
                    break;
                case "SoulWisp":
                    titleVi = "QUÁI MỚI: Hồn Ma Bay"; titleEn = "NEW ENEMY: Soul Wisp";
                    bodyVi = "• BAY TRÊN KHÔNG tốc độ cao, thường đi theo bầy từ Tử Thần Đao Phủ.\n• Mẹo: Mira AOE hoặc Kael Liên Xạ 3 tên dọn cực nhanh!";
                    bodyEn = "• Swift FLYING spirits summoned by the Undead Executioner.\n• Tip: Mira Inferno AOE or Kael 3x Wind Barrage clears them fast!";
                    break;
                default:
                    bodyVi = $"• HP: {bp.maxHp} | Tốc độ: {bp.moveSpeed:0.0} | Thưởng: {bp.goldReward}g";
                    bodyEn = $"• HP: {bp.maxHp} | Speed: {bp.moveSpeed:0.0} | Bounty: {bp.goldReward}g";
                    break;
            }

            EnqueueIntelCard(new IntelCard
            {
                isHero = false,
                portrait = bp.defaultSprite,
                badgeVi = "PHÁT HIỆN QUÁI MỚI",
                badgeEn = "NEW ENEMY INTEL",
                titleVi = titleVi,
                titleEn = titleEn,
                bodyVi = bodyVi.Replace("• ", "- ").Replace("\n", "\n\n"),
                bodyEn = bodyEn.Replace("• ", "- ").Replace("\n", "\n\n")
            });
        }

        private void UpdateWaveTimer()
        {
            if (stageFinished) return;

            if (isEndlessMode)
            {
                // Detect when a wave is fully cleared in Endless Mode
                if (nextWaveToCall > endlessClearedWave && activeSpawners == 0 && aliveEnemies == 0)
                {
                    endlessClearedWave = nextWaveToCall;
                    if (TDProgressManager.RecordEndlessWave(endlessClearedWave)) endlessNewRecord = true;

                    // Trigger 3-choice buff modal every 5 waves (Wave 5, 10, 15, ...)
                    if (endlessClearedWave % 5 == 0 && endlessClearedWave > lastBuffWaveTriggered)
                    {
                        TriggerEndlessBuffModal(endlessClearedWave);
                        return;
                    }
                }

                if (autoTimerRunning)
                {
                    autoWaveTimer -= Time.deltaTime;
                    if (autoWaveTimer <= 0f)
                    {
                        CallNextWave(false);
                    }
                }
                return;
            }

            if (autoTimerRunning && nextWaveToCall < stageWaves.Count)
            {
                autoWaveTimer -= Time.deltaTime;
                if (autoWaveTimer <= 0f)
                {
                    CallNextWave(false);
                }
            }

            // Check victory once all waves have been called, finished spawning, and all enemies are cleared
            if (nextWaveToCall >= stageWaves.Count && activeSpawners == 0 && aliveEnemies == 0 && nextWaveToCall > 0)
            {
                stageFinished = true;
                stageWon = true;
                Time.timeScale = 1f;
                lastEarnedStars = TDProgressManager.RecordStageClear(currentStage, baseHp, currentMaxBaseHp);
                if (TDAudioManager.Instance != null)
                {
                    TDAudioManager.Instance.PlaySfx(TDAudioManager.Instance.sfxVictory, 0.9f);
                }
            }
        }

        private void CallNextWave(bool calledEarlyByPlayer)
        {
            if (stageFinished || awaitingEndlessBuff) return;
            if (!isEndlessMode && nextWaveToCall >= stageWaves.Count) return;

            // Bonus gold if player calls next wave early while countdown is still running
            if (calledEarlyByPlayer && autoTimerRunning && autoWaveTimer > 1f)
            {
                gold += isEndlessMode ? 25 : 15;
            }

            WaveDef wave;
            if (isEndlessMode)
            {
                nextWaveToCall++;
                wave = GenerateEndlessWave(nextWaveToCall);
                autoTimerRunning = true;
                autoWaveTimer = Mathf.Max(22f, autoNextWaveSeconds - Mathf.Min(10f, nextWaveToCall * 0.35f));
            }
            else
            {
                wave = stageWaves[nextWaveToCall];
                nextWaveToCall++;
                if (nextWaveToCall < stageWaves.Count)
                {
                    autoTimerRunning = true;
                    autoWaveTimer = autoNextWaveSeconds;
                }
                else
                {
                    autoTimerRunning = false;
                }
            }

            SetPathPreviewsVisible(false);
            StartCoroutine(RunWaveRoutine(wave));
        }

        private IEnumerator RunWaveRoutine(WaveDef wave)
        {
            activeSpawners++;
            foreach (var group in wave.groups)
            {
                if (!enemyMap.TryGetValue(group.enemyId, out EnemyBlueprint bp)) continue;

                for (int i = 0; i < group.count; i++)
                {
                    if (stageFinished)
                    {
                        activeSpawners = Mathf.Max(0, activeSpawners - 1);
                        yield break;
                    }
                    SpawnEnemy(bp, group.hpMult, group.speedMult, group.laneIndex);
                    yield return new WaitForSeconds(group.interval);
                }
                yield return new WaitForSeconds(0.55f);
            }
            activeSpawners = Mathf.Max(0, activeSpawners - 1);
        }

        private void SpawnEnemy(EnemyBlueprint bp, float hpMult, float speedMult = 1f, int laneIndex = -1, Vector3[] overridePath = null, int startWpIdx = 1, Vector3? startPos = null)
        {
            TDProgressManager.UnlockEnemy(bp.id);
            TryQueueEnemyIntel(bp);
            hpMult *= TDCloudConfig.EnemyHpMult;
            Vector3[] chosenPath = overridePath;
            int laneUsed = overridePath != null ? allLanes.IndexOf(overridePath) : -1;
            if (chosenPath == null)
            {
                if (allLanes.Count > 0)
                {
                    int aiLane = (laneIndex < 0 && !SandboxTestMode && Director != null) ? Director.ChooseLane(allLanes, bp, hpMult, speedMult) : -1;
                    int idx = aiLane >= 0 ? aiLane : laneIndex >= 0 ? (laneIndex % allLanes.Count) : (nextLaneRobin++ % allLanes.Count);
                    chosenPath = allLanes[idx];
                    laneUsed = idx;
                }
                else
                {
                    chosenPath = waypoints;
                }
            }

            GameObject go = new GameObject($"Enemy_{bp.id}");
            TDEnemy enemy = go.AddComponent<TDEnemy>();
            enemy.Initialize(bp, chosenPath, hpMult, speedMult, startWpIdx, startPos);
            enemy.OnRemoved += HandleEnemyRemoved;
            enemy.OnSummonRequested += HandleEnemySummonRequested;
            Director?.Track(enemy, laneUsed);
            aliveEnemies++;
        }

        private void HandleEnemySummonRequested(TDEnemy summoner, string summonId, int count, Vector3[] lanePath, int wpIdx)
        {
            if (stageFinished || summoner == null || enemyMap == null) return;
            if (!enemyMap.TryGetValue(summonId, out EnemyBlueprint bp)) return;

            float hpMult = isEndlessMode
                ? (1.0f + nextWaveToCall * 0.18f)
                : (1.0f + Mathf.Max(0, currentStage - 15) * 0.22f);

            for (int i = 0; i < count; i++)
            {
                Vector3 jitter = new Vector3(UnityEngine.Random.Range(-0.45f, 0.45f), UnityEngine.Random.Range(-0.45f, 0.45f), 0f);
                SpawnEnemy(bp, hpMult, 1f, -1, lanePath, wpIdx, summoner.transform.position + jitter);
            }
        }

        private void HandleEnemyRemoved(TDEnemy enemy, bool killedByPlayer)
        {
            aliveEnemies = Mathf.Max(0, aliveEnemies - 1);
            Director?.Untrack(enemy);
            if (stageFinished) return;
            if (!killedByPlayer) Leaks++;

            if (killedByPlayer)
            {
                int earned = Mathf.RoundToInt(enemy.goldReward * TDProgressManager.KillGoldMultiplier * runGoldMult);
                gold += earned;
                TDFloatingText.Spawn(enemy.transform.position + new Vector3(0f, 0.7f, 0f), $"+{earned}g", new Color(1f, 0.85f, 0.25f, 1f), 14, 0.75f);
            }
            else
            {
                if (SandboxTestMode) return;
                baseHp = Mathf.Max(0, baseHp - enemy.baseDamage);
                if (baseHp <= 0)
                {
                    stageFinished = true;
                    stageWon = false;
                    Time.timeScale = 1f;
                    if (isEndlessMode)
                    {
                        if (TDProgressManager.RecordEndlessWave(Mathf.Max(endlessClearedWave, nextWaveToCall - 1)))
                            endlessNewRecord = true;
                    }
                }
            }
        }

        private void HandleMouseInput()
        {
            if (stageFinished) return;
            if (supportManager != null && supportManager.IsTargetingGround) return;
            Camera cam = Camera.main;
            if (cam == null) return;

            bool isTouchTap = false;
            bool isClick = false;
            bool isRightClick = false;
            Vector2 screenPos = Vector2.zero;
            bool hasPointer = false;

            Touchscreen touch = Touchscreen.current;
            if (touch != null && touch.primaryTouch.press.wasPressedThisFrame)
            {
                // Ignore multi-finger pinch gestures when selecting build spots
                int activeTouches = 0;
                foreach (var t in touch.touches)
                    if (t.press.isPressed) activeTouches++;
                if (activeTouches <= 1)
                {
                    screenPos = touch.primaryTouch.position.ReadValue();
                    isTouchTap = true;
                    isClick = true;
                    hasPointer = true;
                }
            }
            else if (Mouse.current != null)
            {
                Mouse mouse = Mouse.current;
                screenPos = mouse.position.ReadValue();
                isClick = mouse.leftButton.wasPressedThisFrame;
                isRightClick = mouse.rightButton.wasPressedThisFrame;
                hasPointer = true;
            }

            if (!hasPointer) return;

            float hudScale = TDLoc.GetHudScale();
            float buildPanelHitW = isEndlessMode ? 740f : 650f;
            bool overHud = TDHudLayout.Blocks(screenPos)
                || (selectedSpot != null && screenPos.y < 146f * hudScale && screenPos.x < buildPanelHitW * hudScale);

            bool onBoard = TDArBridge.ScreenToWorld(cam, screenPos, out Vector3 worldPos); // AR: tap on the table board

            TDBuildSpot hitSpot = null;
            if (!overHud && onBoard)
            {
                Collider2D col = isTouchTap
                    ? Physics2D.OverlapCircle(worldPos, 0.45f)
                    : Physics2D.OverlapPoint(worldPos);
                if (col != null) hitSpot = col.GetComponent<TDBuildSpot>();
            }

            if (!isTouchTap && hoveredSpot != hitSpot)
            {
                if (hoveredSpot != null) hoveredSpot.SetHovered(false);
                hoveredSpot = hitSpot;
                if (hoveredSpot != null) hoveredSpot.SetHovered(true);
            }

            if (isClick && !overHud)
            {
                SelectSpot(hitSpot);
            }
            else if (isRightClick)
            {
                SelectSpot(null);
            }
        }

        private void SelectSpot(TDBuildSpot spot)
        {
            if (selectedSpot == spot) return;
            if (selectedSpot != null) selectedSpot.SetSelected(false);
            selectedSpot = spot;
            if (selectedSpot != null) selectedSpot.SetSelected(true);
        }

        private float hudW = 1152f;
        private float hudH = 640f;

        public void AddGold(int amount)
        {
            gold += amount;
        }

        private void OnGUI()
        {
            TDUiTheme.EnsureInit();
            float scale = TDLoc.GetHudScale();
            hudW = Screen.width / scale;
            hudH = Screen.height / scale;
            Matrix4x4 prevMatrix = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scale, scale, 1f));

            DrawTopBar();
            if (!stageFinished && !SandboxTestMode && Director != null) Director.DrawHud(hudW, hudH, allLanes.Count);
            if (!stageFinished && !isPaused && !awaitingEndlessBuff && !activeIntelCard.HasValue && selectedSpot != null)
            {
                DrawBottomBuildPanel();
            }
            if (activeIntelCard.HasValue && !stageFinished)
            {
                DrawIntelOverlay(activeIntelCard.Value);
            }
            if (awaitingEndlessBuff && !stageFinished && !activeIntelCard.HasValue)
            {
                DrawEndlessBuffOverlay();
            }
            if (isPaused && !stageFinished && !awaitingEndlessBuff && !activeIntelCard.HasValue)
            {
                DrawPauseOverlay();
            }
            if (stageFinished)
            {
                DrawEndOverlay();
            }

            GUI.matrix = prevMatrix;
        }

        private void DrawIntelOverlay(IntelCard card)
        {
            float w = Mathf.Min(740f, hudW - 40f);
            float h = 330f;
            float x = (hudW - w) * 0.5f;
            float y = (hudH - h) * 0.5f;

            GUI.Box(new Rect(x, y, w, h), "", TDUiTheme.PanelBox);

            GUIStyle badgeStyle = new GUIStyle(TDUiTheme.CenterLabel) { fontSize = 15, fontStyle = FontStyle.Bold };
            badgeStyle.normal.textColor = card.isHero ? new Color(1f, 0.88f, 0.35f, 1f) : new Color(1f, 0.45f, 0.35f, 1f);
            GUI.Label(new Rect(x + 20, y + 16, w - 40, 24), TDLoc.T(card.badgeVi, card.badgeEn), badgeStyle);

            GUIStyle titleStyle = new GUIStyle(TDUiTheme.Title) { fontSize = 22 };
            GUI.Label(new Rect(x + 20, y + 42, w - 40, 32), TDLoc.T(card.titleVi, card.titleEn), titleStyle);

            // Portrait on left
            Rect pRect = new Rect(x + 28, y + 92, 120, 120);
            GUI.Box(pRect, "");
            if (card.portrait != null && card.portrait.texture != null)
            {
                Texture2D tex = card.portrait.texture;
                Rect tr = card.portrait.textureRect;
                Rect uv = new Rect(tr.x / tex.width, tr.y / tex.height, tr.width / tex.width, tr.height / tex.height);
                GUI.DrawTextureWithTexCoords(new Rect(pRect.x + 8, pRect.y + 8, 104, 104), tex, uv, true);
            }

            GUIStyle bodyStyle = new GUIStyle(TDUiTheme.Label)
            {
                fontSize = 16,
                fontStyle = FontStyle.Normal,
                wordWrap = true,
                alignment = TextAnchor.UpperLeft
            };
            GUI.Label(new Rect(x + 166, y + 90, w - 190, 162), TDLoc.T(card.bodyVi, card.bodyEn), bodyStyle);

            string btnLbl = intelQueue.Count > 0
                ? TDLoc.T($"Tiếp theo ({intelQueue.Count} thẻ nữa) ▶", $"Next ({intelQueue.Count} more) >")
                : TDLoc.T("Đã hiểu! (Space)", "Got it! (Space)");
            if (GUI.Button(new Rect(x + (w - 240f) * 0.5f, y + h - 60f, 240f, 44f), btnLbl, TDUiTheme.Button))
            {
                DismissIntelCard();
            }
        }

        private void DrawTopBar()
        {
            // Two floating clusters instead of a full-width bar, so the map can use the whole screen.
            GUI.Box(TDHudLayout.TopLeft, "", TDUiTheme.PanelBox);
            GUI.Box(TDHudLayout.TopRight, "", TDUiTheme.PanelBox);

            GUIStyle labelStyle = new GUIStyle(TDUiTheme.Label) { fontSize = 16 };
            GUIStyle btnStyle = TDUiTheme.Button;

            if (SandboxTestMode)
            {
                if (GUI.Button(new Rect(10, 11, 118, 42), TDLoc.T("◀ Sảnh Chính", "◀ Hub"), btnStyle))
                {
                    SandboxTestMode = false;
                    Time.timeScale = 1f;
                    MainMenuUI.RequestedScreenOnLoad = MainMenuUI.MenuScreen.SlotHub;
                    SceneManager.LoadScene("MainMenu");
                    return;
                }

                GUI.Label(new Rect(136, 11, 310, 42), TDLoc.T("PHÒNG TEST  •  Vàng: ∞  •  Máu: ∞", "SANDBOX  •  Gold: ∞  •  HP: ∞"), labelStyle);

                if (GUI.Button(new Rect(hudW - 568, 11, 140, 42), sandboxSpawning ? TDLoc.T("Tạm dừng quái", "Pause Spawn") : TDLoc.T("▶ Thả quái tiếp", "▶ Resume Spawn"), TDUiTheme.SmallButton))
                {
                    sandboxSpawning = !sandboxSpawning;
                }
                if (GUI.Button(new Rect(hudW - 422, 11, 112, 42), TDLoc.T($"HP Quái: {sandboxHpOptions[sandboxHpIndex]:0}x", $"Mob HP: {sandboxHpOptions[sandboxHpIndex]:0}x"), TDUiTheme.SmallButton))
                {
                    sandboxHpIndex = (sandboxHpIndex + 1) % sandboxHpOptions.Length;
                }
                if (GUI.Button(new Rect(hudW - 304, 11, 88, 42), TDLoc.T("Dọn quái", "Clear"), TDUiTheme.SmallButton))
                {
                    foreach (var e in FindObjectsByType<TDEnemy>()) Destroy(e.gameObject);
                    aliveEnemies = 0;
                }
            }
            else if (isEndlessMode)
            {
                if (GUI.Button(new Rect(10, 11, 96, 42), TDLoc.T("◀ Sảnh", "◀ Hub"), btnStyle))
                {
                    Time.timeScale = 1f;
                    MainMenuUI.RequestedScreenOnLoad = MainMenuUI.MenuScreen.SlotHub;
                    SceneManager.LoadScene("MainMenu");
                    return;
                }

                int totalHeroCount = defenders != null ? defenders.Length : 7;
                GUI.Label(new Rect(112, 11, 162, 42), TDLoc.T($"VÔ TẬN • Đợt {nextWaveToCall}", $"ENDLESS • W{nextWaveToCall}"), labelStyle);
                GUI.Label(new Rect(276, 11, 122, 42), TDLoc.T($"Vàng: {gold}", $"Gold: {gold}"), labelStyle);
                GUI.Label(new Rect(400, 11, 140, 42), TDLoc.T($"Máu: {baseHp}/{currentMaxBaseHp}", $"HP: {baseHp}/{currentMaxBaseHp}"), labelStyle);
                GUI.Label(new Rect(542, 11, 175, 42), TDLoc.T($"Đội: {endlessUnlockedHeroes.Count}/{totalHeroCount} • Buff:{endlessBuffsPickedCount}", $"Heroes:{endlessUnlockedHeroes.Count}/{totalHeroCount} • B:{endlessBuffsPickedCount}"), labelStyle);

                bool canCall = !stageFinished && !isPaused && !awaitingEndlessBuff;
                GUI.enabled = canCall;
                string callText = !canCall
                    ? TDLoc.T("Tạm dừng", "Paused")
                    : (autoTimerRunning ? TDLoc.T($"Đợt {nextWaveToCall + 1} ({Mathf.CeilToInt(autoWaveTimer)}s)", $"Wave {nextWaveToCall + 1} ({Mathf.CeilToInt(autoWaveTimer)}s)") : TDLoc.T($"Bắt đầu Đợt {nextWaveToCall + 1}", $"Start Wave {nextWaveToCall + 1}"));

                if (GUI.Button(new Rect(hudW - 416, 11, 192, 42), callText, btnStyle))
                {
                    CallNextWave(true);
                }
                GUI.enabled = true;
            }
            else
            {
                if (GUI.Button(new Rect(10, 11, 96, 42), TDLoc.T("Chọn Ải", "Stages"), btnStyle))
                {
                    Time.timeScale = 1f;
                    MainMenuUI.RequestedScreenOnLoad = MainMenuUI.MenuScreen.StageSelect;
                    SceneManager.LoadScene("MainMenu");
                    return;
                }

                GUI.Label(new Rect(116, 11, 116, 42), TDLoc.T($"Ải {currentStage}/{TDProgressManager.ImplementedStages}", $"Stage {currentStage}/{TDProgressManager.ImplementedStages}"), labelStyle);
                GUI.Label(new Rect(234, 11, 94, 42), TDLoc.T($"Đợt {nextWaveToCall}/{stageWaves.Count}", $"Wave {nextWaveToCall}/{stageWaves.Count}"), labelStyle);
                GUI.Label(new Rect(330, 11, 100, 42), TDLoc.T($"Vàng {gold}", $"Gold {gold}"), labelStyle);
                GUI.Label(new Rect(432, 11, 108, 42), TDLoc.T($"Máu {baseHp}/{currentMaxBaseHp}", $"HP {baseHp}/{currentMaxBaseHp}"), labelStyle);

                bool canCall = !stageFinished && !isPaused && nextWaveToCall < stageWaves.Count;
                GUI.enabled = canCall;
                string callText = !canCall
                    ? (nextWaveToCall >= stageWaves.Count ? TDLoc.T("Đã gọi hết đợt", "All Waves Out") : TDLoc.T("Tạm dừng", "Paused"))
                    : (autoTimerRunning ? TDLoc.T($"Gọi Đợt {nextWaveToCall + 1} ({Mathf.CeilToInt(autoWaveTimer)}s)", $"Wave {nextWaveToCall + 1} ({Mathf.CeilToInt(autoWaveTimer)}s)") : TDLoc.T($"Gọi Đợt {nextWaveToCall + 1}", $"Call Wave {nextWaveToCall + 1}"));

                if (GUI.Button(new Rect(hudW - 416, 11, 192, 42), callText, btnStyle))
                {
                    CallNextWave(true);
                }
                GUI.enabled = true;
            }

            if (GUI.Button(new Rect(hudW - 216, 11, 110, 42), TDLoc.T($"Tốc độ: {speedOptions[speedIndex]:0}x", $"Speed: {speedOptions[speedIndex]:0}x"), btnStyle))
            {
                speedIndex = (speedIndex + 1) % speedOptions.Length;
                if (!isPaused) Time.timeScale = speedOptions[speedIndex];
            }

            if (GUI.Button(new Rect(hudW - 100, 11, 90, 42), isPaused ? TDLoc.T("▶ Chơi", "▶ Play") : TDLoc.T("|| Dừng", "|| Pause"), btnStyle))
            {
                TogglePause();
            }
        }

        private void DrawPauseOverlay()
        {
            float w = 440f;
            float h = 295f;
            float x = (hudW - w) * 0.5f;
            float y = (hudH - h) * 0.5f;

            GUI.Box(new Rect(x, y, w, h), "", TDUiTheme.PanelBox);
            GUI.Label(new Rect(x + 16, y + 16, w - 32, 36), TDLoc.T("TẠM DỪNG (ESC)", "PAUSED (ESC)"), TDUiTheme.Title);

            if (TDAudioManager.Instance != null)
            {
                GUI.Label(new Rect(x + 28, y + 66, 155, 26), TDLoc.T($"Nhạc nền: {Mathf.RoundToInt(TDAudioManager.Instance.bgmVolume * 100)}%", $"Music: {Mathf.RoundToInt(TDAudioManager.Instance.bgmVolume * 100)}%"), TDUiTheme.Label);
                float newBgm = GUI.HorizontalSlider(new Rect(x + 190, y + 73, 210, 20), TDAudioManager.Instance.bgmVolume, 0f, 1f);
                if (Mathf.Abs(newBgm - TDAudioManager.Instance.bgmVolume) > 0.005f) TDAudioManager.Instance.SetBgmVolume(newBgm);

                GUI.Label(new Rect(x + 28, y + 104, 155, 26), TDLoc.T($"Hiệu ứng: {Mathf.RoundToInt(TDAudioManager.Instance.sfxVolume * 100)}%", $"SFX: {Mathf.RoundToInt(TDAudioManager.Instance.sfxVolume * 100)}%"), TDUiTheme.Label);
                float newSfx = GUI.HorizontalSlider(new Rect(x + 190, y + 111, 210, 20), TDAudioManager.Instance.sfxVolume, 0f, 1f);
                if (Mathf.Abs(newSfx - TDAudioManager.Instance.sfxVolume) > 0.005f) TDAudioManager.Instance.SetSfxVolume(newSfx);
            }

            if (GUI.Button(new Rect(x + 60, y + 156, w - 120, 44), TDLoc.T("Tiếp Tục Chơi", "Resume"), TDUiTheme.Button))
            {
                TogglePause();
            }
            if (GUI.Button(new Rect(x + 60, y + 212, 152, 44), TDLoc.T("Chơi Lại Ải", "Restart"), TDUiTheme.Button))
            {
                StartStage(currentStage);
            }
            if (GUI.Button(new Rect(x + w - 212, y + 212, 152, 44), TDLoc.T("Về Chọn Ải", "Stage Select"), TDUiTheme.Button))
            {
                Time.timeScale = 1f;
                MainMenuUI.RequestedScreenOnLoad = MainMenuUI.MenuScreen.StageSelect;
                SceneManager.LoadScene("MainMenu");
            }
        }

        private void DrawEndlessBuffOverlay()
        {
            float w = Mathf.Min(780f, hudW - 40f);
            float h = 330f;
            float x = (hudW - w) * 0.5f;
            float y = (hudH - h) * 0.5f;

            GUI.Box(new Rect(x, y, w, h), "", TDUiTheme.PanelBox);
            GUI.Label(new Rect(x + 16, y + 14, w - 32, 34),
                TDLoc.T($"VƯỢT QUA ĐỢT {endlessClearedWave} — CHỌN 1 BUFF NÂNG CẤP!", $"WAVE {endlessClearedWave} CLEARED — CHOOSE 1 BUFF!"),
                TDUiTheme.Title);

            GUIStyle sub = new GUIStyle(TDUiTheme.CenterLabel) { fontSize = 13, fontStyle = FontStyle.Normal };
            GUI.Label(new Rect(x + 16, y + 50, w - 32, 22),
                TDLoc.T($"Chỉ số hiện tại: DMG x{RunDamageMult:0.00}  •  Tốc đánh x{RunAttackSpeedMult:0.00}  •  Tầm x{RunRangeMult:0.00}  •  Vàng x{runGoldMult:0.00}",
                        $"Current Run: DMG x{RunDamageMult:0.00}  •  ASPD x{RunAttackSpeedMult:0.00}  •  Range x{RunRangeMult:0.00}  •  Gold x{runGoldMult:0.00}"), sub);

            int count = currentBuffChoices.Count;
            if (count == 0) return;

            float gap = 14f;
            float cardW = (w - 36f - gap * (count - 1)) / count;
            float cardH = 216f;
            float cy = y + 86f;

            GUIStyle cardTitle = new GUIStyle(TDUiTheme.CenterLabel) { fontSize = 15, fontStyle = FontStyle.Bold, wordWrap = true };
            GUIStyle cardDesc = new GUIStyle(TDUiTheme.CenterLabel) { fontSize = 13, fontStyle = FontStyle.Normal, wordWrap = true };

            for (int i = 0; i < count; i++)
            {
                var opt = currentBuffChoices[i];
                Rect r = new Rect(x + 18f + i * (cardW + gap), cy, cardW, cardH);

                Color prevBg = GUI.backgroundColor;
                if (opt.kind == EndlessBuffKind.RecruitHero)
                    GUI.backgroundColor = new Color(1f, 0.88f, 0.45f, 1f);
                GUI.Box(r, "", TDUiTheme.PanelBox);
                GUI.backgroundColor = prevBg;

                string badge = opt.kind == EndlessBuffKind.RecruitHero
                    ? TDLoc.T("★ CHIÊU MỘ ĐẶC BIỆT ★", "★ HERO RECRUIT ★")
                    : TDLoc.T("NÂNG CẤP TOÀN ĐỘI", "TEAM BUFF");
                GUI.Label(new Rect(r.x + 8, r.y + 10, r.width - 16, 22), badge, sub);
                GUI.Label(new Rect(r.x + 10, r.y + 38, r.width - 20, 44), TDLoc.T(opt.titleVi, opt.titleEn), cardTitle);
                GUI.Label(new Rect(r.x + 10, r.y + 88, r.width - 20, 64), TDLoc.T(opt.descVi, opt.descEn), cardDesc);

                if (GUI.Button(new Rect(r.x + 16, r.y + r.height - 50, r.width - 32, 38), TDLoc.T("CHỌN BUFF NÀY", "SELECT BUFF"), TDUiTheme.Button))
                {
                    ApplyEndlessBuff(opt);
                    return;
                }
            }
        }

        private void DrawBottomBuildPanel()
        {
            var activeIds = isEndlessMode ? endlessUnlockedHeroes : TDProgressManager.GetEquippedHeroes();
            int expectedCount = SandboxTestMode ? (defenders != null ? defenders.Length : 4) : Mathf.Max(4, activeIds.Count);
            float maxPanelW = expectedCount > 4 ? Mathf.Min(720f, hudW - 440f) : Mathf.Min(620f, hudW - 490f);
            float panelW = maxPanelW;
            if (panelW < 460f) panelW = Mathf.Min(640f, hudW - 24f);
            float panelH = 132f;
            float x = 12f;
            float y = hudH - panelH - 10f;

            GUI.Box(new Rect(x, y, panelW, panelH), "", TDUiTheme.PanelBox);

            GUIStyle titleStyle = TDUiTheme.Label;
            GUIStyle cardLabel = TDUiTheme.CenterLabel;
            GUIStyle btnStyle = TDUiTheme.Button;

            if (!selectedSpot.IsOccupied)
            {
                GUI.Label(new Rect(x + 14, y + 6, panelW - 100, 24), TDLoc.T("Chọn nhân vật đặt lên bệ đá:", "Select a defender to deploy:"), titleStyle);
                if (GUI.Button(new Rect(x + panelW - 76, y + 6, 64, 24), TDLoc.T("Đóng", "Close")))
                {
                    SelectSpot(null);
                    return;
                }

                if (defenders != null && defenders.Length > 0)
                {
                    var visibleDefs = new System.Collections.Generic.List<DefenderBlueprint>();
                    if (SandboxTestMode)
                    {
                        visibleDefs.AddRange(defenders);
                    }
                    else
                    {
                        foreach (var bp in defenders)
                            if (bp != null && activeIds.Contains(bp.id)) visibleDefs.Add(bp);
                        if (visibleDefs.Count == 0)
                            for (int k = 0; k < Mathf.Min(4, defenders.Length); k++) visibleDefs.Add(defenders[k]);
                    }

                    float gap = visibleDefs.Count > 5 ? 6f : 12f;
                    float cardW = (panelW - 28f - gap * (visibleDefs.Count - 1)) / visibleDefs.Count;
                    float cardH = 84f;

                    for (int i = 0; i < visibleDefs.Count; i++)
                    {
                        DefenderBlueprint bp = visibleDefs[i];
                        Rect cardRect = new Rect(x + 14 + i * (cardW + gap), y + 34, cardW, cardH);

                        GUI.enabled = gold >= bp.cost;
                        if (GUI.Button(cardRect, ""))
                        {
                            gold -= bp.cost;
                            selectedSpot.BuildDefender(bp);
                            if (TDAudioManager.Instance != null)
                            {
                                TDAudioManager.Instance.PlaySfx(TDAudioManager.Instance.sfxBuild, 0.85f);
                            }
                        }

                        // Draw character portrait inside card
                        if (bp.defaultSprite != null && bp.defaultSprite.texture != null)
                        {
                            Texture2D tex = bp.defaultSprite.texture;
                            Rect tr = bp.defaultSprite.textureRect;
                            Rect uv = new Rect(tr.x / tex.width, tr.y / tex.height, tr.width / tex.width, tr.height / tex.height);
                            float iconSize = visibleDefs.Count > 5 ? 44f : 54f;
                            Rect iconRect = new Rect(cardRect.x + (cardW - iconSize) * 0.5f, cardRect.y + 4f, iconSize, iconSize);
                            GUI.DrawTextureWithTexCoords(iconRect, tex, uv, true);
                        }

                        // Name + Price cleanly at bottom of card
                        GUI.Label(new Rect(cardRect.x, cardRect.y + 58f, cardW, 22f), $"{bp.displayName} | {bp.cost}g", cardLabel);
                    }
                    GUI.enabled = true;
                }
            }
            else
            {
                TDDefender def = selectedSpot.currentDefender;
                string airTag = def.canHitAir ? TDLoc.T("Đất + Không", "Ground + Air") : TDLoc.T("Mặt đất", "Ground");
                GUI.Label(new Rect(x + 14, y + 8, panelW - 100, 26),
                    $"{def.CurrentTitle} ({TDLoc.T("Cấp", "Lv")} {def.level}/{TDDefender.MaxLevel})  |  DMG: {def.attackDamage}  |  {TDLoc.T("Tầm", "Rng")}: {def.attackRange:0.0}  |  {airTag}", titleStyle);

                if (GUI.Button(new Rect(x + panelW - 76, y + 8, 64, 24), TDLoc.T("Đóng", "Close")))
                {
                    SelectSpot(null);
                    return;
                }

                int upCost = def.UpgradeCost;
                if (def.NeedsBranchChoice)
                {
                    var labels = def.GetBranchLabels();
                    float bW = Mathf.Floor((panelW - 140f) * 0.5f);
                    GUI.enabled = gold >= upCost;
                    if (GUI.Button(new Rect(x + 14, y + 44, bW, 68), $"{labels.aTitle}\n({upCost}g)", btnStyle))
                    {
                        gold -= upCost;
                        def.ApplyUpgrade(upCost, EvolutionBranch.BranchA);
                        if (TDAudioManager.Instance != null) TDAudioManager.Instance.PlaySfx(TDAudioManager.Instance.sfxVictory, 0.7f);
                    }
                    if (GUI.Button(new Rect(x + 22 + bW, y + 44, bW, 68), $"{labels.bTitle}\n({upCost}g)", btnStyle))
                    {
                        gold -= upCost;
                        def.ApplyUpgrade(upCost, EvolutionBranch.BranchB);
                        if (TDAudioManager.Instance != null) TDAudioManager.Instance.PlaySfx(TDAudioManager.Instance.sfxVictory, 0.7f);
                    }
                    GUI.enabled = true;

                    if (GUI.Button(new Rect(x + 30 + bW * 2f, y + 44, panelW - (44 + bW * 2f), 68), $"{TDLoc.T("Bán", "Sell")}\n(+{def.SellValue}g)", btnStyle))
                    {
                        gold += selectedSpot.SellDefender();
                        if (TDAudioManager.Instance != null) TDAudioManager.Instance.PlaySfx(TDAudioManager.Instance.sfxBuild, 0.7f);
                    }
                }
                else
                {
                    GUI.enabled = def.CanUpgrade && gold >= upCost;
                    string upText = !def.CanUpgrade
                        ? TDLoc.T("ĐÃ ĐẠT CẤP TỐI THƯỢNG", "MAX ULTIMATE LEVEL")
                        : (def.level == 6
                            ? TDLoc.T($"TIẾN HÓA TỐI THƯỢNG CẤP 7 ({upCost}g)", $"ULTIMATE EVOLUTION LV 7 ({upCost}g)")
                            : TDLoc.T($"Nâng cấp lên Cấp {def.level + 1} ({upCost}g)", $"Upgrade to Lv {def.level + 1} ({upCost}g)"));
                    float upW = panelW - 210f;
                    if (GUI.Button(new Rect(x + 14, y + 48, upW, 60), upText, btnStyle))
                    {
                        gold -= upCost;
                        def.ApplyUpgrade(upCost, def.branch);
                        if (TDAudioManager.Instance != null)
                        {
                            TDAudioManager.Instance.PlaySfx(def.level == 7 ? TDAudioManager.Instance.sfxVictory : TDAudioManager.Instance.sfxBuild, 0.9f);
                        }
                    }
                    GUI.enabled = true;

                    if (GUI.Button(new Rect(x + 24 + upW, y + 48, 172, 60), $"{TDLoc.T("Bán", "Sell")} (+{def.SellValue}g)", btnStyle))
                    {
                        gold += selectedSpot.SellDefender();
                        if (TDAudioManager.Instance != null) TDAudioManager.Instance.PlaySfx(TDAudioManager.Instance.sfxBuild, 0.7f);
                    }
                }
            }
        }

        private void DrawEndOverlay()
        {
            float w = 440f;
            float h = 235f;
            float x = (hudW - w) * 0.5f;
            float y = (hudH - h) * 0.5f;

            GUI.Box(new Rect(x, y, w, h), "", TDUiTheme.PanelBox);

            GUIStyle header = new GUIStyle(TDUiTheme.Title) { fontSize = 24 };
            GUIStyle starStyle = new GUIStyle(TDUiTheme.CenterLabel) { fontSize = 30 };
            starStyle.normal.textColor = new Color(1f, 0.85f, 0.2f, 1f);
            GUIStyle sub = new GUIStyle(TDUiTheme.CenterLabel) { fontSize = 14, fontStyle = FontStyle.Normal };
            GUIStyle btnStyle = TDUiTheme.Button;

            if (isEndlessMode)
            {
                int reached = Mathf.Max(endlessClearedWave, nextWaveToCall - 1);
                int best = TDProgressManager.GetEndlessBestWave();
                GUI.Label(new Rect(x + 16, y + 16, w - 32, 36), TDLoc.T("KẾT THÚC CHẾ ĐỘ VÔ TẬN", "ENDLESS RUN OVER"), header);
                GUI.Label(new Rect(x + 16, y + 60, w - 32, 30),
                    TDLoc.T($"Đạt Đợt: {reached}  |  Kỷ lục: Đợt {best}" + (endlessNewRecord ? "  ★ MỚI!" : ""),
                            $"Reached Wave: {reached}  |  Best: Wave {best}" + (endlessNewRecord ? "  ★ NEW!" : "")), sub);
                GUI.Label(new Rect(x + 16, y + 96, w - 32, 34),
                    TDLoc.T($"Đội hình: {endlessUnlockedHeroes.Count}/{(defenders != null ? defenders.Length : 7)} Anh hùng  •  Buff đã nhận: {endlessBuffsPickedCount}",
                            $"Roster: {endlessUnlockedHeroes.Count}/{(defenders != null ? defenders.Length : 7)} Heroes  •  Buffs: {endlessBuffsPickedCount}"), sub);

                if (GUI.Button(new Rect(x + 28, y + 150, 178, 50), TDLoc.T("Về Sảnh Chính", "Back to Hub"), btnStyle))
                {
                    MainMenuUI.RequestedScreenOnLoad = MainMenuUI.MenuScreen.SlotHub;
                    SceneManager.LoadScene("MainMenu");
                }
                if (GUI.Button(new Rect(x + 234, y + 150, 178, 50), TDLoc.T("Chơi Lại Endless", "Retry Endless"), btnStyle))
                {
                    StartStage(currentStage);
                }
                return;
            }

            string title = stageWon
                ? TDLoc.T($"CHIẾN THẮNG ẢI {currentStage}!", $"STAGE {currentStage} VICTORY!")
                : TDLoc.T($"THẤT BẠI Ở ẢI {currentStage}", $"STAGE {currentStage} DEFEAT");
            GUI.Label(new Rect(x + 16, y + 16, w - 32, 36), title, header);

            if (stageWon)
            {
                float starSize = 44f;
                float starGap = 14f;
                float totalW = 3f * starSize + 2f * starGap;
                float sx = x + (w - totalW) * 0.5f;
                for (int i = 0; i < 3; i++)
                {
                    Texture2D st = i < lastEarnedStars ? TDUiTheme.IconStarGold : TDUiTheme.IconStarEmpty;
                    if (st != null) GUI.DrawTexture(new Rect(sx + i * (starSize + starGap), y + 54f, starSize, starSize), st, ScaleMode.ScaleToFit);
                }
                GUI.Label(new Rect(x + 16, y + 106, w - 32, 26),
                    TDLoc.T($"Máu làng còn lại: {baseHp}/{currentMaxBaseHp} | Đạt {lastEarnedStars} Sao!", $"Village HP: {baseHp}/{currentMaxBaseHp}  |  Earned {lastEarnedStars} Stars!"), sub);
            }
            else
            {
                GUI.Label(new Rect(x + 16, y + 72, w - 32, 36),
                    TDLoc.T("Quái đã tràn qua cổng làng. Hãy thử bố trí lại đội hình!", "Enemies breached the village. Try a new formation!"), sub);
            }

            if (stageWon && currentStage < TDProgressManager.ImplementedStages)
            {
                if (GUI.Button(new Rect(x + 28, y + 150, 178, 50), TDLoc.T("Về Sảnh / Nâng Sao", "Hub / Upgrades"), btnStyle))
                {
                    MainMenuUI.RequestedScreenOnLoad = MainMenuUI.MenuScreen.SlotHub;
                    SceneManager.LoadScene("MainMenu");
                }
                if (GUI.Button(new Rect(x + 234, y + 150, 178, 50), TDLoc.T($"Qua Ải {currentStage + 1} ▶", $"Stage {currentStage + 1} ▶"), btnStyle))
                {
                    SceneManager.LoadScene(TDProgressManager.GetSceneNameForStage(currentStage + 1));
                }
            }
            else
            {
                if (GUI.Button(new Rect(x + 28, y + 150, 178, 50), TDLoc.T("Về Chọn Ải", "Stage Select"), btnStyle))
                {
                    MainMenuUI.RequestedScreenOnLoad = MainMenuUI.MenuScreen.StageSelect;
                    SceneManager.LoadScene("MainMenu");
                }
                if (GUI.Button(new Rect(x + 234, y + 150, 178, 50), TDLoc.T("Chơi lại Ải", "Retry Stage"), btnStyle))
                {
                    StartStage(currentStage);
                }
            }
        }
    }
}
