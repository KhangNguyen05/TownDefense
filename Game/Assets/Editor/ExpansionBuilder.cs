using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TowerDefense.Gameplay;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace TowerDefense.Editor
{
    public static class ExpansionBuilder
    {
        private const string BaseChipPath = "Assets/Art/Tilesets/Pipoya/BaseChip_pipo.png";
        private const string GrassPath = "Assets/Art/Tilesets/Pipoya/Grass_pipo.png";
        private const string WaterPath = "Assets/Art/Tilesets/Pipoya/Water_pipo.png";
        private const string ShadowPath = "Assets/Art/Defenders/UnitShadow.png";

        private struct BiomeTheme
        {
            public string bgmPath;
            public string groundTile1;
            public string groundTile2;
            public string roadTile;
            public Color groundTint;
            public Color roadTint;
            public Color waterTint;
            public Color propTint;
            public Color bgColor;
            public string[] largeProps;
            public string[] smallProps;
        }

        private struct WideStageLayout
        {
            public int halfW; // e.g. 22 => x in [-22..21] (44 tiles)
            public int halfH; // e.g. 12 => y in [-12..11] (24 tiles)
            public Vector2Int[][] lanes; // 1, 2, or 3 lanes!
            public int[] riverCols;
            public Vector3Int[] buildSpots;
        }

        [MenuItem("TowerDefense/Build Expansion (5 New Enemies + Stages 16-30 + Endless)")]
        public static void BuildAllExpansionContent()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            // 1) Slice sprites & build AnimatorControllers for the 5 new enemies
            var newEnemies = BuildFiveNewEnemies();

            // 2) Pull already-wired 7 heroes, 9 base enemies, and NPC assets from Stage_15.unity
            Scene refScene = EditorSceneManager.OpenScene("Assets/Scenes/Stage_15.unity", OpenSceneMode.Single);
            TDGameManager refGm = UnityEngine.Object.FindAnyObjectByType<TDGameManager>();
            TDSupportManager refSup = UnityEngine.Object.FindAnyObjectByType<TDSupportManager>();
            if (refGm == null || refSup == null)
            {
                Debug.LogError("[ExpansionBuilder] Could not find TDGameManager or TDSupportManager in Stage_15.unity!");
                return;
            }

            DefenderBlueprint[] allDefenders = refGm.defenders;
            var combinedEnemies = new List<EnemyBlueprint>();
            if (refGm.enemies != null)
            {
                foreach (var e in refGm.enemies)
                    if (e != null && !newEnemies.Any(n => n.id == e.id))
                        combinedEnemies.Add(e);
            }
            combinedEnemies.AddRange(newEnemies);
            EnemyBlueprint[] allEnemies = combinedEnemies.ToArray();

            NpcSupportAsset[] npcAssets = refSup.npcAssets;
            Sprite shadowSprite = refSup.shadowSprite != null ? refSup.shadowSprite : AssetDatabase.LoadAssetAtPath<Sprite>(ShadowPath);
            Sprite[] aoeVfx = refSup.aoeVfxFrames;
            Sprite[] sparkVfx = refSup.sparkVfxFrames;

            // Update Stage_01.unity with all 14 enemies so SandboxTestMode can spawn the 5 new enemies too
            UpdateSceneEnemies("Assets/Scenes/Stage_01.unity", allEnemies);

            // 3) Load Pipoya tile sprites
            var baseMap = LoadSpritesByName(BaseChipPath);
            var grassMap = LoadSpritesByName(GrassPath);
            var waterMap = LoadSpritesByName(WaterPath);

            // 4) Build Wide Stages 16..30 (Chapters 6-10)
            for (int stage = 16; stage <= 30; stage++)
            {
                BuildWideScene(
                    $"Assets/Scenes/Stage_{stage:D2}.unity",
                    stage,
                    false,
                    GetThemeForChapter((stage - 1) / 3 + 1),
                    GetLayoutForStage(stage),
                    baseMap, grassMap, waterMap,
                    allDefenders, allEnemies, npcAssets, shadowSprite, aoeVfx, sparkVfx);
            }

            // 5) Build Extra-Wide 3-Lane Endless Arena (Stage_Endless.unity)
            BuildWideScene(
                "Assets/Scenes/Stage_Endless.unity",
                16,
                true,
                GetEndlessTheme(),
                GetEndlessLayout(),
                baseMap, grassMap, waterMap,
                allDefenders, allEnemies, npcAssets, shadowSprite, aoeVfx, sparkVfx);

            // 6) Wire ALL hero portraits (including updated Oru) + 5 new enemy portraits into MainMenu.unity Codex
            WireCodexPortraits(allDefenders, newEnemies);

            // 7) Register MainMenu + Stages 01..30 + Stage_Endless in Build Settings
            var buildScenes = new List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene("Assets/Scenes/MainMenu.unity", true)
            };
            for (int s = 1; s <= 30; s++)
            {
                buildScenes.Add(new EditorBuildSettingsScene($"Assets/Scenes/Stage_{s:D2}.unity", true));
            }
            buildScenes.Add(new EditorBuildSettingsScene("Assets/Scenes/Stage_Endless.unity", true));
            EditorBuildSettings.scenes = buildScenes.ToArray();

            EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity", OpenSceneMode.Single);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[ExpansionBuilder] SUCCESS: Imported 5 new enemies, built Stages 16-30, built 3-lane Endless Arena, and updated MainMenu + BuildSettings!");
        }

        private static void UpdateSceneEnemies(string scenePath, EnemyBlueprint[] allEnemies)
        {
            Scene sc = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            TDGameManager gm = UnityEngine.Object.FindAnyObjectByType<TDGameManager>();
            if (gm != null)
            {
                gm.enemies = allEnemies;
                EditorUtility.SetDirty(gm);
                EditorSceneManager.SaveScene(sc, scenePath);
            }
        }

        [MenuItem("TowerDefense/Reset All Save Slots (Clear Progress)")]
        public static void ResetAllSaveSlotsMenu()
        {
            TDProgressManager.DeleteAllSlots();
            PlayerPrefs.Save();
            Debug.Log("[ExpansionBuilder] Cleared all 3 save slots cleanly!");
        }

        [MenuItem("TowerDefense/Sync Codex Portraits (Oru + All Heroes & Enemies)")]
        public static void SyncCodexPortraitsOnly()
        {
            Scene refScene = EditorSceneManager.OpenScene("Assets/Scenes/Stage_16.unity", OpenSceneMode.Single);
            TDGameManager refGm = UnityEngine.Object.FindAnyObjectByType<TDGameManager>();
            if (refGm == null)
            {
                Debug.LogError("[ExpansionBuilder] Could not find TDGameManager in Stage_16.unity!");
                return;
            }
            WireCodexPortraits(refGm.defenders, refGm.enemies != null ? refGm.enemies.ToList() : new List<EnemyBlueprint>());
            EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity", OpenSceneMode.Single);
            AssetDatabase.SaveAssets();
            Debug.Log("[ExpansionBuilder] Synced Oru & all hero/enemy Codex portraits in MainMenu.unity!");
        }

        private static void WireCodexPortraits(DefenderBlueprint[] allDefenders, List<EnemyBlueprint> enemiesToWire)
        {
            string menuPath = "Assets/Scenes/MainMenu.unity";
            Scene sc = EditorSceneManager.OpenScene(menuPath, OpenSceneMode.Single);
            MainMenuUI menu = UnityEngine.Object.FindAnyObjectByType<MainMenuUI>();
            if (menu == null) return;

            var entries = new List<CodexSpriteEntry>();
            if (menu.codexSprites != null) entries.AddRange(menu.codexSprites);

            if (allDefenders != null)
            {
                foreach (var d in allDefenders)
                {
                    if (d == null || string.IsNullOrEmpty(d.id) || d.defaultSprite == null) continue;
                    entries.RemoveAll(x => x != null && x.id == d.id);
                    entries.Add(new CodexSpriteEntry { id = d.id, sprite = d.defaultSprite });
                }
            }

            if (enemiesToWire != null)
            {
                foreach (var e in enemiesToWire)
                {
                    if (e == null || string.IsNullOrEmpty(e.id) || e.defaultSprite == null) continue;
                    entries.RemoveAll(x => x != null && x.id == e.id);
                    entries.Add(new CodexSpriteEntry { id = e.id, sprite = e.defaultSprite });
                }
            }

            menu.codexSprites = entries.ToArray();
            EditorUtility.SetDirty(menu);
            EditorSceneManager.SaveScene(sc, menuPath);
        }

        // =========================================================================
        // 1. NEW ENEMY SPRITE SLICING & ANIMATOR GENERATION
        // =========================================================================

        private static List<EnemyBlueprint> BuildFiveNewEnemies()
        {
            Sprite shadow = AssetDatabase.LoadAssetAtPath<Sprite>(ShadowPath);
            var list = new List<EnemyBlueprint>();

            // 1) FlyingDemon (81x71 frames: Walk 4f, Attack 8f, Death 7f)
            var fdWalk = SliceGrid("Assets/Art/Enemies/FlyingDemon/FlyingDemon_Walk.png", "FlyingDemon_Walk", 81, 71, 4, 1, 42f, new Vector2(0.5f, 0.25f));
            var fdAtk  = SliceGrid("Assets/Art/Enemies/FlyingDemon/FlyingDemon_Attack.png", "FlyingDemon_Atk", 81, 71, 8, 1, 42f, new Vector2(0.5f, 0.25f));
            var fdDead = SliceGrid("Assets/Art/Enemies/FlyingDemon/FlyingDemon_Death.png", "FlyingDemon_Dead", 81, 71, 7, 1, 42f, new Vector2(0.5f, 0.25f));
            var fdCtrl = BuildSideViewEnemyController("FlyingDemon", fdWalk, fdDead, fdAtk, 10f, 12f, 12f);
            list.Add(new EnemyBlueprint
            {
                id = "FlyingDemon", displayName = "Ác Quỷ Bay",
                maxHp = 72, moveSpeed = 2.0f, goldReward = 55, baseDamage = 3,
                scale = 1.15f, sortingOrder = 19,
                isFlying = true, shadowSprite = shadow,
                canStunDefenders = true, rangedRange = 3.6f, rangedCooldown = 4.2f, stunDuration = 1.1f,
                useFlipXForFacing = true, faceLeftByDefault = true,
                animatorController = fdCtrl, defaultSprite = fdWalk.FirstOrDefault()
            });

            // 2) MechaGolem (100x100 grid, 10x10: Row 1 = 8f move, Row 7 = 10f + Row 8 = 4f death)
            var mgAll = SliceGrid("Assets/Art/Enemies/MechaGolem/MechaGolem_Sheet.png", "MechaGolem", 100, 100, 10, 10, 44f, new Vector2(0.5f, 0.24f));
            var mgWalk = SliceRange(mgAll, 10, 1, 0, 8);
            var mgDead = SliceRange(mgAll, 10, 7, 0, 10).Concat(SliceRange(mgAll, 10, 8, 0, 4)).ToArray();
            var mgCtrl = BuildSideViewEnemyController("MechaGolem", mgWalk, mgDead, null, 9f, 12f, 10f);
            list.Add(new EnemyBlueprint
            {
                id = "MechaGolem", displayName = "Golem Đá Cơ Khí",
                maxHp = 135, moveSpeed = 0.95f, goldReward = 65, baseDamage = 4,
                scale = 1.25f, sortingOrder = 15,
                armorReduction = 0.40f,
                useFlipXForFacing = true, faceLeftByDefault = false,
                animatorController = mgCtrl, defaultSprite = mgWalk.FirstOrDefault()
            });

            // 3) Minotaur (288x160 grid, 16x3: Row 1 = 12f walk, Row 2 = 6f strike/collapse)
            var mnAll = SliceGrid("Assets/Art/Enemies/Minotaur/Minotaur_Sheet.png", "Minotaur", 288, 160, 16, 3, 84f, new Vector2(0.5f, 0.22f));
            var mnWalk = SliceRange(mnAll, 16, 1, 0, 12);
            var mnDead = SliceRange(mnAll, 16, 2, 0, 6);
            var mnCtrl = BuildSideViewEnemyController("Minotaur", mnWalk, mnDead, null, 12f, 10f, 10f);
            list.Add(new EnemyBlueprint
            {
                id = "Minotaur", displayName = "Ngưu Ma Vương",
                maxHp = 120, moveSpeed = 1.65f, goldReward = 68, baseDamage = 4,
                scale = 1.25f, sortingOrder = 15,
                berserkAtLowHp = true, immuneToSlow = true,
                useFlipXForFacing = true, faceLeftByDefault = false,
                animatorController = mnCtrl, defaultSprite = mnWalk.FirstOrDefault()
            });

            // 4) UndeadExecutioner (100x100: Walk 4x2=8f, Summon 4x2=5f, Death 10x2=18f)
            var exWalk = SliceGrid("Assets/Art/Enemies/UndeadExecutioner/Executioner_Walk.png", "Exec_Walk", 100, 100, 4, 2, 44f, new Vector2(0.5f, 0.24f)).Take(8).ToArray();
            var exSum  = SliceGrid("Assets/Art/Enemies/UndeadExecutioner/Executioner_Summon.png", "Exec_Sum", 100, 100, 4, 2, 44f, new Vector2(0.5f, 0.24f)).Take(5).ToArray();
            var exDead = SliceGrid("Assets/Art/Enemies/UndeadExecutioner/Executioner_Death.png", "Exec_Dead", 100, 100, 10, 2, 44f, new Vector2(0.5f, 0.24f)).Take(18).ToArray();
            var exCtrl = BuildSideViewEnemyController("UndeadExecutioner", exWalk, exDead, exSum, 9f, 14f, 10f);
            list.Add(new EnemyBlueprint
            {
                id = "UndeadExecutioner", displayName = "Tử Thần Đao Phủ",
                maxHp = 185, moveSpeed = 1.05f, goldReward = 95, baseDamage = 6,
                scale = 1.35f, sortingOrder = 16,
                summonEnemyId = "SoulWisp", summonCooldown = 6.5f, summonCount = 2,
                useFlipXForFacing = true, faceLeftByDefault = false,
                animatorController = exCtrl, defaultSprite = exWalk.FirstOrDefault()
            });

            // 5) SoulWisp (50x50: Walk 4x1=4f, Death 3x2=5f)
            var swWalk = SliceGrid("Assets/Art/Enemies/SoulWisp/SoulWisp_Walk.png", "SoulWisp_Walk", 50, 50, 4, 1, 32f, new Vector2(0.5f, 0.35f)).Take(4).ToArray();
            var swDead = SliceGrid("Assets/Art/Enemies/SoulWisp/SoulWisp_Death.png", "SoulWisp_Dead", 50, 50, 3, 2, 32f, new Vector2(0.5f, 0.35f)).Take(5).ToArray();
            var swCtrl = BuildSideViewEnemyController("SoulWisp", swWalk, swDead, null, 10f, 10f, 10f);
            list.Add(new EnemyBlueprint
            {
                id = "SoulWisp", displayName = "Hồn Ma Bay",
                maxHp = 22, moveSpeed = 2.45f, goldReward = 12, baseDamage = 1,
                scale = 0.95f, sortingOrder = 18,
                isFlying = true, shadowSprite = shadow,
                useFlipXForFacing = true, faceLeftByDefault = false,
                animatorController = swCtrl, defaultSprite = swWalk.FirstOrDefault()
            });

            return list;
        }

        private static Sprite[] SliceRange(Sprite[] grid, int cols, int row, int startCol, int count)
        {
            var res = new List<Sprite>();
            for (int c = startCol; c < startCol + count; c++)
            {
                int idx = row * cols + c;
                if (idx >= 0 && idx < grid.Length && grid[idx] != null) res.Add(grid[idx]);
            }
            return res.ToArray();
        }

        private static Sprite[] SliceGrid(string assetPath, string prefix, int cellW, int cellH, int cols, int rows, float ppu, Vector2 pivot)
        {
            TextureImporter ti = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (ti == null)
            {
                Debug.LogError($"[ExpansionBuilder] Missing texture at {assetPath}");
                return Array.Empty<Sprite>();
            }

            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Multiple;
            ti.spritePixelsPerUnit = ppu;
            ti.filterMode = FilterMode.Point;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;

            int texH = rows * cellH;
            var metas = new List<SpriteMetaData>();
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    int idx = r * cols + c;
                    metas.Add(new SpriteMetaData
                    {
                        name = $"{prefix}_{idx:D3}",
                        rect = new Rect(c * cellW, texH - (r + 1) * cellH, cellW, cellH),
                        alignment = (int)SpriteAlignment.Custom,
                        pivot = pivot
                    });
                }
            }
#pragma warning disable CS0618
            ti.spritesheet = metas.ToArray();
#pragma warning restore CS0618
            ti.SaveAndReimport();

            return AssetDatabase.LoadAllAssetsAtPath(assetPath)
                .OfType<Sprite>()
                .OrderBy(s => s.name, StringComparer.Ordinal)
                .ToArray();
        }

        private static RuntimeAnimatorController BuildSideViewEnemyController(
            string enemyName, Sprite[] walkFrames, Sprite[] deathFrames, Sprite[] actionFrames,
            float walkFps, float deathFps, float actionFps)
        {
            string dir = $"Assets/Animations/{enemyName}";
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);

            AnimationClip walkClip = CreateSpriteClip($"{dir}/{enemyName}_Walk.anim", walkFrames, walkFps, true);
            AnimationClip deathClip = CreateSpriteClip($"{dir}/{enemyName}_Death.anim", deathFrames.Length > 0 ? deathFrames : walkFrames, deathFps, false);
            AnimationClip actionClip = actionFrames != null && actionFrames.Length > 0
                ? CreateSpriteClip($"{dir}/{enemyName}_Action.anim", actionFrames, actionFps, false)
                : null;

            string ctrlPath = $"{dir}/{enemyName}_Controller.controller";
            if (File.Exists(ctrlPath)) AssetDatabase.DeleteAsset(ctrlPath);
            AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
            ctrl.AddParameter("MoveX", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("MoveY", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("IsDead", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("Shoot", AnimatorControllerParameterType.Trigger);

            AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
            AnimatorState walkState = sm.AddState("Walk");
            walkState.motion = walkClip;
            sm.defaultState = walkState;

            AnimatorState deathState = sm.AddState("Death");
            deathState.motion = deathClip;

            AnimatorStateTransition toDeath = sm.AddAnyStateTransition(deathState);
            toDeath.AddCondition(AnimatorConditionMode.If, 0f, "IsDead");
            toDeath.hasExitTime = false;
            toDeath.duration = 0f;
            toDeath.canTransitionToSelf = false;

            if (actionClip != null)
            {
                AnimatorState actState = sm.AddState("Action");
                actState.motion = actionClip;

                AnimatorStateTransition toAct = walkState.AddTransition(actState);
                toAct.AddCondition(AnimatorConditionMode.If, 0f, "Shoot");
                toAct.hasExitTime = false;
                toAct.duration = 0f;

                AnimatorStateTransition backWalk = actState.AddTransition(walkState);
                backWalk.hasExitTime = true;
                backWalk.exitTime = 0.95f;
                backWalk.duration = 0f;
            }

            EditorUtility.SetDirty(ctrl);
            return ctrl;
        }

        private static AnimationClip CreateSpriteClip(string path, Sprite[] frames, float fps, bool loop)
        {
            if (File.Exists(path)) AssetDatabase.DeleteAsset(path);
            AnimationClip clip = new AnimationClip { frameRate = fps };
            if (frames != null && frames.Length > 0)
            {
                var binding = new EditorCurveBinding
                {
                    type = typeof(SpriteRenderer),
                    path = "",
                    propertyName = "m_Sprite"
                };
                var keys = new ObjectReferenceKeyframe[frames.Length];
                for (int i = 0; i < frames.Length; i++)
                {
                    keys[i] = new ObjectReferenceKeyframe { time = i / fps, value = frames[i] };
                }
                AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);
            }
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            AssetDatabase.CreateAsset(clip, path);
            EditorUtility.SetDirty(clip);
            return clip;
        }

        // =========================================================================
        // 2. BIOME THEMES & WIDE MULTI-LANE STAGE LAYOUTS (STAGES 16-30 & ENDLESS)
        // =========================================================================

        private static BiomeTheme GetThemeForChapter(int chapter)
        {
            switch (chapter)
            {
                case 6: // Abyssal Caverns (Deep blue-slate stone + glowing green/cyan crystals + cavern spikes + torches)
                    return new BiomeTheme
                    {
                        bgmPath = "Assets/Audio/BGM/Chapter3_BGM.ogg",
                        groundTile1 = "Ch5_Tile_Ground1",
                        groundTile2 = "Ch5_Tile_Ground2",
                        roadTile = "Ch3_Tile_Road",
                        groundTint = new Color(0.56f, 0.68f, 0.92f, 1f),
                        roadTint = new Color(0.70f, 0.78f, 0.92f, 1f),
                        waterTint = new Color(0.22f, 0.86f, 1.00f, 1f),
                        propTint = new Color(0.84f, 0.92f, 1.00f, 1f),
                        bgColor = new Color(0.05f, 0.08f, 0.16f, 1f),
                        largeProps = new[] { "Ch5_Prop_SpikeBig", "Ch5_Prop_SpikeMed", "Ch2_Prop_Ruin" },
                        smallProps = new[] { "Ch3_Prop_GreenCrystal", "Ch5_Prop_Rock1", "Ch5_Prop_Rock2", "Ch5_Prop_Rock3", "Ch5_Prop_Torch", "Ch5_Prop_Chest", "Ch3_Prop_Mush1", "Ch3_Prop_Mush2" }
                    };
                case 7: // Ancient Desert (Golden sand + sandstone bricks + ruins, pillars, statues, gold rocks, braziers)
                    return new BiomeTheme
                    {
                        bgmPath = "Assets/Audio/BGM/Chapter2_BGM.ogg",
                        groundTile1 = "Ch4_Tile_Snow",
                        groundTile2 = "Ch4_Tile_Snow",
                        roadTile = "Ch4_Tile_Road",
                        groundTint = new Color(0.98f, 0.84f, 0.54f, 1f),
                        roadTint = new Color(0.92f, 0.74f, 0.45f, 1f),
                        waterTint = new Color(0.18f, 0.80f, 0.82f, 1f),
                        propTint = new Color(1.00f, 0.93f, 0.78f, 1f),
                        bgColor = new Color(0.24f, 0.17f, 0.08f, 1f),
                        largeProps = new[] { "Ch2_Prop_Ruin", "Ch2_Prop_Pillar", "Ch2_Prop_Statue", "Ch5_Prop_Brazier" },
                        smallProps = new[] { "Ch1_Prop_GoldRock", "Ch5_Prop_Chest", "Ch2_Prop_Barrel", "Ch2_Prop_Crate", "Ch5_Prop_Rock1", "Ch5_Prop_Rock4" }
                    };
                case 8: // Shadow Keep (Haunted purple gothic floor + obsidian road + pillars, cauldrons, braziers, lamps)
                    return new BiomeTheme
                    {
                        bgmPath = "Assets/Audio/BGM/Chapter5_BGM.ogg",
                        groundTile1 = "Ch3_Tile_Swamp1",
                        groundTile2 = "Ch3_Tile_Swamp2",
                        roadTile = "Ch5_Tile_Road",
                        groundTint = new Color(0.68f, 0.52f, 0.86f, 1f),
                        roadTint = new Color(0.72f, 0.64f, 0.86f, 1f),
                        waterTint = new Color(0.62f, 0.24f, 0.98f, 1f),
                        propTint = new Color(0.86f, 0.78f, 1.00f, 1f),
                        bgColor = new Color(0.10f, 0.05f, 0.16f, 1f),
                        largeProps = new[] { "Ch2_Prop_Pillar", "Ch2_Prop_Ruin", "Ch2_Prop_Statue", "Ch5_Prop_Cauldron", "Ch5_Prop_Brazier" },
                        smallProps = new[] { "Ch5_Prop_Torch", "Ch4_Prop_Lamp", "Ch5_Prop_SpikeMed", "Ch5_Prop_Rock2", "Ch5_Prop_Chest" }
                    };
                case 9: // Sky Citadel (Bright cloud-white marble + golden sky brick + pavilions, statues, sunlit trees)
                    return new BiomeTheme
                    {
                        bgmPath = "Assets/Audio/BGM/Chapter4_BGM.ogg",
                        groundTile1 = "Ch4_Tile_Snow",
                        groundTile2 = "Ch4_Tile_Snow",
                        roadTile = "Ch2_Tile_Road",
                        groundTint = new Color(0.90f, 0.96f, 1.00f, 1f),
                        roadTint = new Color(1.00f, 0.96f, 0.86f, 1f),
                        waterTint = new Color(0.32f, 0.76f, 1.00f, 1f),
                        propTint = Color.white,
                        bgColor = new Color(0.16f, 0.34f, 0.52f, 1f),
                        largeProps = new[] { "Ch4_Prop_House1", "Ch4_Prop_House2", "Ch2_Prop_Pillar", "Ch2_Prop_Statue", "Ch1_Prop_Tree1" },
                        smallProps = new[] { "Ch4_Prop_Lamp", "Ch1_Prop_GoldRock", "Ch2_Prop_Bush1", "Ch1_Prop_Rock1", "Ch4_Prop_Sign" }
                    };
                default: // Chapter 10: Void Sanctum (Dark crimson-violet obsidian + magma-void rivers + red crystals + spikes)
                    return new BiomeTheme
                    {
                        bgmPath = "Assets/Audio/BGM/Chapter5_BGM.ogg",
                        groundTile1 = "Ch5_Tile_Ground1",
                        groundTile2 = "Ch5_Tile_Ground2",
                        roadTile = "Ch5_Tile_Road",
                        groundTint = new Color(0.84f, 0.42f, 0.62f, 1f),
                        roadTint = new Color(0.68f, 0.44f, 0.62f, 1f),
                        waterTint = new Color(1.00f, 0.18f, 0.52f, 1f),
                        propTint = new Color(1.00f, 0.78f, 0.88f, 1f),
                        bgColor = new Color(0.12f, 0.03f, 0.10f, 1f),
                        largeProps = new[] { "Ch5_Prop_SpikeBig", "Ch5_Prop_SpikeMed", "Ch5_Prop_Brazier", "Ch5_Prop_Cauldron", "Ch2_Prop_Ruin" },
                        smallProps = new[] { "Ch5_Prop_RedCrystal", "Ch5_Prop_Torch", "Ch5_Prop_Rock1", "Ch5_Prop_Rock3", "Ch5_Prop_Rock4", "Ch5_Prop_Chest" }
                    };
            }
        }

        private static BiomeTheme GetEndlessTheme()
        {
            return new BiomeTheme
            {
                bgmPath = "Assets/Audio/BGM/Chapter5_BGM.ogg",
                groundTile1 = "Ch1_Tile_Grass1",
                groundTile2 = "Ch1_Tile_Grass2",
                roadTile = "Ch2_Tile_Road",
                groundTint = Color.white,
                roadTint = Color.white,
                waterTint = new Color(0.28f, 0.80f, 0.96f, 1f),
                propTint = Color.white,
                bgColor = new Color(0.08f, 0.14f, 0.12f, 1f),
                largeProps = new[] { "Ch1_Prop_House1", "Ch1_Prop_House2", "Ch2_Prop_Tree1", "Ch2_Prop_Tree2", "Ch2_Prop_Pillar", "Ch2_Prop_Statue", "Ch5_Prop_Brazier" },
                smallProps = new[] { "Ch2_Prop_Bush1", "Ch2_Prop_Bush2", "Ch1_Prop_GoldRock", "Ch2_Prop_Barrel", "Ch2_Prop_Crate", "Ch1_Prop_Rock1", "Ch5_Prop_Torch" }
            };
        }

        private static WideStageLayout GetLayoutForStage(int stage)
        {
            // All Stages 16..30 are WIDE 44x24 maps (halfW=22, halfH=12)
            // Diverse 1-lane, 2-lane, and 3-lane strategic layouts with 12-15 build spots!
            switch (stage)
            {
                case 16: // Ch6-1: Cavern Grand Switchback (Wide 1-lane)
                    return new WideStageLayout
                    {
                        halfW = 22, halfH = 12,
                        lanes = new[] {
                            new[] { new Vector2Int(-22, 6), new Vector2Int(-12, 6), new Vector2Int(-12, -7), new Vector2Int(-1, -7), new Vector2Int(-1, 6), new Vector2Int(11, 6), new Vector2Int(11, -5), new Vector2Int(21, -5) }
                        },
                        riverCols = new[] { -6, 6 },
                        buildSpots = new[] {
                            new Vector3Int(-16, 2, 0), new Vector3Int(-9, 2, 0), new Vector3Int(-9, -3, 0), new Vector3Int(-4, -3, 0),
                            new Vector3Int(2, -3, 0), new Vector3Int(2, 2, 0), new Vector3Int(9, 2, 0), new Vector3Int(9, -2, 0),
                            new Vector3Int(14, -1, 0), new Vector3Int(17, -1, 0), new Vector3Int(-4, 2, 0), new Vector3Int(14, 3, 0)
                        }
                    };
                case 17: // Ch6-2: Crystal Fork (2 converging lanes)
                    return new WideStageLayout
                    {
                        halfW = 22, halfH = 12,
                        lanes = new[] {
                            new[] { new Vector2Int(-22, 7), new Vector2Int(-6, 7), new Vector2Int(-6, 1), new Vector2Int(9, 1), new Vector2Int(9, 6), new Vector2Int(21, 6) },
                            new[] { new Vector2Int(-22, -7), new Vector2Int(-6, -7), new Vector2Int(-6, 1), new Vector2Int(9, 1), new Vector2Int(9, -5), new Vector2Int(21, -5) }
                        },
                        riverCols = new[] { 2 },
                        buildSpots = new[] {
                            new Vector3Int(-16, 4, 0), new Vector3Int(-10, 4, 0), new Vector3Int(-16, -4, 0), new Vector3Int(-10, -4, 0),
                            new Vector3Int(-9, 0, 0), new Vector3Int(-2, 4, 0), new Vector3Int(-2, -2, 0), new Vector3Int(6, 4, 0),
                            new Vector3Int(6, -2, 0), new Vector3Int(13, 3, 0), new Vector3Int(13, -2, 0), new Vector3Int(17, 1, 0)
                        }
                    };
                case 18: // Ch6-3: Deep Chasm Spiral (2 lanes)
                    return new WideStageLayout
                    {
                        halfW = 22, halfH = 12,
                        lanes = new[] {
                            new[] { new Vector2Int(-22, 8), new Vector2Int(13, 8), new Vector2Int(13, 2), new Vector2Int(-10, 2), new Vector2Int(-10, -4), new Vector2Int(21, -4) },
                            new[] { new Vector2Int(-22, -8), new Vector2Int(-10, -8), new Vector2Int(-10, -4), new Vector2Int(21, -4) }
                        },
                        riverCols = new[] { -4, 8 },
                        buildSpots = new[] {
                            new Vector3Int(-16, 5, 0), new Vector3Int(-8, 5, 0), new Vector3Int(0, 5, 0), new Vector3Int(6, 5, 0),
                            new Vector3Int(16, 5, 0), new Vector3Int(-14, -1, 0), new Vector3Int(-7, -1, 0), new Vector3Int(0, -1, 0),
                            new Vector3Int(6, -1, 0), new Vector3Int(13, -1, 0), new Vector3Int(17, -1, 0), new Vector3Int(-15, -6, 0), new Vector3Int(2, -7, 0)
                        }
                    };
                case 19: // Ch7-1: Twin Dune Roads (2 parallel desert lanes)
                    return new WideStageLayout
                    {
                        halfW = 22, halfH = 12,
                        lanes = new[] {
                            new[] { new Vector2Int(-22, 7), new Vector2Int(-10, 7), new Vector2Int(-10, 2), new Vector2Int(6, 2), new Vector2Int(6, 7), new Vector2Int(21, 7) },
                            new[] { new Vector2Int(-22, -7), new Vector2Int(-10, -7), new Vector2Int(-10, -2), new Vector2Int(6, -2), new Vector2Int(6, -7), new Vector2Int(21, -7) }
                        },
                        riverCols = new[] { -2 },
                        buildSpots = new[] {
                            new Vector3Int(-15, 4, 0), new Vector3Int(-15, -4, 0), new Vector3Int(-13, 0, 0), new Vector3Int(-6, 5, 0),
                            new Vector3Int(-6, -5, 0), new Vector3Int(2, 5, 0), new Vector3Int(2, 0, 0), new Vector3Int(2, -5, 0),
                            new Vector3Int(9, 4, 0), new Vector3Int(9, -4, 0), new Vector3Int(15, 4, 0), new Vector3Int(15, -4, 0), new Vector3Int(15, 0, 0)
                        }
                    };
                case 20: // Ch7-2: Oasis X-Crossroads (2 crossing lanes)
                    return new WideStageLayout
                    {
                        halfW = 22, halfH = 12,
                        lanes = new[] {
                            new[] { new Vector2Int(-22, 8), new Vector2Int(-4, 8), new Vector2Int(-4, -6), new Vector2Int(12, -6), new Vector2Int(12, 4), new Vector2Int(21, 4) },
                            new[] { new Vector2Int(-22, -8), new Vector2Int(4, -8), new Vector2Int(4, 6), new Vector2Int(12, 6), new Vector2Int(12, 4), new Vector2Int(21, 4) }
                        },
                        riverCols = new[] { -12, 8 },
                        buildSpots = new[] {
                            new Vector3Int(-16, 4, 0), new Vector3Int(-8, 4, 0), new Vector3Int(-16, -4, 0), new Vector3Int(-8, -4, 0),
                            new Vector3Int(0, 4, 0), new Vector3Int(0, 0, 0), new Vector3Int(0, -4, 0), new Vector3Int(7, 2, 0),
                            new Vector3Int(7, -3, 0), new Vector3Int(15, 1, 0), new Vector3Int(15, 7, 0), new Vector3Int(15, -4, 0)
                        }
                    };
                case 21: // Ch7-3: Pyramid Gauntlet (2 long serpentine lanes)
                    return new WideStageLayout
                    {
                        halfW = 22, halfH = 12,
                        lanes = new[] {
                            new[] { new Vector2Int(-22, 8), new Vector2Int(-13, 8), new Vector2Int(-13, 1), new Vector2Int(-2, 1), new Vector2Int(-2, 8), new Vector2Int(10, 8), new Vector2Int(10, 1), new Vector2Int(21, 1) },
                            new[] { new Vector2Int(-22, -8), new Vector2Int(-13, -8), new Vector2Int(-13, -3), new Vector2Int(10, -3), new Vector2Int(10, 1), new Vector2Int(21, 1) }
                        },
                        riverCols = new[] { -7, 4 },
                        buildSpots = new[] {
                            new Vector3Int(-17, 4, 0), new Vector3Int(-17, -5, 0), new Vector3Int(-10, 5, 0), new Vector3Int(-10, -1, 0),
                            new Vector3Int(-10, -6, 0), new Vector3Int(-4, 5, 0), new Vector3Int(1, 5, 0), new Vector3Int(1, -1, 0),
                            new Vector3Int(7, 5, 0), new Vector3Int(7, -1, 0), new Vector3Int(14, 4, 0), new Vector3Int(14, -2, 0), new Vector3Int(18, -2, 0)
                        }
                    };
                case 22: // Ch8-1: Shadow Keep Moat (2 lanes)
                    return new WideStageLayout
                    {
                        halfW = 22, halfH = 12,
                        lanes = new[] {
                            new[] { new Vector2Int(-22, 6), new Vector2Int(-8, 6), new Vector2Int(-8, -1), new Vector2Int(6, -1), new Vector2Int(6, 7), new Vector2Int(21, 7) },
                            new[] { new Vector2Int(-22, -7), new Vector2Int(6, -7), new Vector2Int(6, -1), new Vector2Int(14, -1), new Vector2Int(14, -6), new Vector2Int(21, -6) }
                        },
                        riverCols = new[] { -14, 0, 10 },
                        buildSpots = new[] {
                            new Vector3Int(-18, 2, 0), new Vector3Int(-11, 2, 0), new Vector3Int(-11, -4, 0), new Vector3Int(-4, 3, 0),
                            new Vector3Int(-4, -4, 0), new Vector3Int(3, 3, 0), new Vector3Int(3, -4, 0), new Vector3Int(9, 3, 0),
                            new Vector3Int(9, -4, 0), new Vector3Int(13, 3, 0), new Vector3Int(17, 3, 0), new Vector3Int(17, -3, 0)
                        }
                    };
                case 23: // Ch8-2: Reaper Courtyard (2 diamond lanes)
                    return new WideStageLayout
                    {
                        halfW = 22, halfH = 12,
                        lanes = new[] {
                            new[] { new Vector2Int(-22, 0), new Vector2Int(-12, 0), new Vector2Int(-12, 8), new Vector2Int(8, 8), new Vector2Int(8, 0), new Vector2Int(21, 0) },
                            new[] { new Vector2Int(-22, 0), new Vector2Int(-12, 0), new Vector2Int(-12, -8), new Vector2Int(8, -8), new Vector2Int(8, 0), new Vector2Int(21, 0) }
                        },
                        riverCols = new[] { -2 },
                        buildSpots = new[] {
                            new Vector3Int(-17, 3, 0), new Vector3Int(-17, -3, 0), new Vector3Int(-9, 5, 0), new Vector3Int(-9, 0, 0),
                            new Vector3Int(-9, -5, 0), new Vector3Int(-4, 5, 0), new Vector3Int(-4, -5, 0), new Vector3Int(3, 5, 0),
                            new Vector3Int(3, 0, 0), new Vector3Int(3, -5, 0), new Vector3Int(12, 3, 0), new Vector3Int(12, -3, 0), new Vector3Int(16, 3, 0)
                        }
                    };
                case 24: // Ch8-3: Obsidian Hallways (2 tight zigzags)
                    return new WideStageLayout
                    {
                        halfW = 22, halfH = 12,
                        lanes = new[] {
                            new[] { new Vector2Int(-22, 8), new Vector2Int(-14, 8), new Vector2Int(-14, 2), new Vector2Int(-4, 2), new Vector2Int(-4, 8), new Vector2Int(6, 8), new Vector2Int(6, 2), new Vector2Int(21, 2) },
                            new[] { new Vector2Int(-22, -8), new Vector2Int(-14, -8), new Vector2Int(-14, -2), new Vector2Int(-4, -2), new Vector2Int(-4, -8), new Vector2Int(6, -8), new Vector2Int(6, -2), new Vector2Int(21, -2) }
                        },
                        riverCols = new[] { -9, 1, 13 },
                        buildSpots = new[] {
                            new Vector3Int(-18, 5, 0), new Vector3Int(-18, -5, 0), new Vector3Int(-11, 5, 0), new Vector3Int(-11, 0, 0),
                            new Vector3Int(-11, -5, 0), new Vector3Int(-1, 5, 0), new Vector3Int(-1, 0, 0), new Vector3Int(-1, -5, 0),
                            new Vector3Int(9, 5, 0), new Vector3Int(9, 0, 0), new Vector3Int(9, -5, 0), new Vector3Int(17, 5, 0), new Vector3Int(17, -5, 0)
                        }
                    };
                case 25: // Ch9-1: Sky Bridges (2 high-altitude lanes)
                    return new WideStageLayout
                    {
                        halfW = 22, halfH = 12,
                        lanes = new[] {
                            new[] { new Vector2Int(-22, 7), new Vector2Int(2, 7), new Vector2Int(2, 1), new Vector2Int(14, 1), new Vector2Int(14, 7), new Vector2Int(21, 7) },
                            new[] { new Vector2Int(-22, -6), new Vector2Int(-6, -6), new Vector2Int(-6, 1), new Vector2Int(2, 1), new Vector2Int(2, -6), new Vector2Int(21, -6) }
                        },
                        riverCols = new[] { -12, -2, 8 },
                        buildSpots = new[] {
                            new Vector3Int(-17, 4, 0), new Vector3Int(-17, -3, 0), new Vector3Int(-9, 4, 0), new Vector3Int(-9, -3, 0),
                            new Vector3Int(-4, 4, 0), new Vector3Int(-4, -3, 0), new Vector3Int(5, 4, 0), new Vector3Int(5, -3, 0),
                            new Vector3Int(11, 4, 0), new Vector3Int(11, -3, 0), new Vector3Int(17, 4, 0), new Vector3Int(17, -3, 0)
                        }
                    };
                case 26: // Ch9-2: Cloud Archipelagos (2 sweeping lanes)
                    return new WideStageLayout
                    {
                        halfW = 22, halfH = 12,
                        lanes = new[] {
                            new[] { new Vector2Int(-22, 9), new Vector2Int(-8, 9), new Vector2Int(-8, -2), new Vector2Int(8, -2), new Vector2Int(8, 8), new Vector2Int(21, 8) },
                            new[] { new Vector2Int(-22, -9), new Vector2Int(0, -9), new Vector2Int(0, 4), new Vector2Int(14, 4), new Vector2Int(14, -7), new Vector2Int(21, -7) }
                        },
                        riverCols = new[] { -14, 4 },
                        buildSpots = new[] {
                            new Vector3Int(-18, 5, 0), new Vector3Int(-18, -5, 0), new Vector3Int(-11, 4, 0), new Vector3Int(-11, -5, 0),
                            new Vector3Int(-4, 5, 0), new Vector3Int(-4, 1, 0), new Vector3Int(-4, -5, 0), new Vector3Int(2, -5, 0),
                            new Vector3Int(11, 1, 0), new Vector3Int(11, -5, 0), new Vector3Int(17, 4, 0), new Vector3Int(17, -3, 0)
                        }
                    };
                case 27: // Ch9-3: Celestial Bastion (3 converging lanes!)
                    return new WideStageLayout
                    {
                        halfW = 22, halfH = 12,
                        lanes = new[] {
                            new[] { new Vector2Int(-22, 8), new Vector2Int(-6, 8), new Vector2Int(-6, 0), new Vector2Int(21, 0) },
                            new[] { new Vector2Int(-22, 0), new Vector2Int(21, 0) },
                            new[] { new Vector2Int(-22, -8), new Vector2Int(-6, -8), new Vector2Int(-6, 0), new Vector2Int(21, 0) }
                        },
                        riverCols = new[] { -14, 4, 14 },
                        buildSpots = new[] {
                            new Vector3Int(-18, 4, 0), new Vector3Int(-18, -4, 0), new Vector3Int(-10, 4, 0), new Vector3Int(-10, -4, 0),
                            new Vector3Int(-2, 4, 0), new Vector3Int(-2, -4, 0), new Vector3Int(1, 3, 0), new Vector3Int(1, -3, 0),
                            new Vector3Int(8, 3, 0), new Vector3Int(8, -3, 0), new Vector3Int(12, 3, 0), new Vector3Int(12, -3, 0),
                            new Vector3Int(17, 3, 0), new Vector3Int(17, -3, 0)
                        }
                    };
                case 28: // Ch10-1: Void Rift (2 intense weaving lanes)
                    return new WideStageLayout
                    {
                        halfW = 22, halfH = 12,
                        lanes = new[] {
                            new[] { new Vector2Int(-22, 8), new Vector2Int(-11, 8), new Vector2Int(-11, -1), new Vector2Int(1, -1), new Vector2Int(1, 8), new Vector2Int(12, 8), new Vector2Int(12, 0), new Vector2Int(21, 0) },
                            new[] { new Vector2Int(-22, -8), new Vector2Int(-3, -8), new Vector2Int(-3, 3), new Vector2Int(7, 3), new Vector2Int(7, -7), new Vector2Int(15, -7), new Vector2Int(15, 0), new Vector2Int(21, 0) }
                        },
                        riverCols = new[] { -7, 4 },
                        buildSpots = new[] {
                            new Vector3Int(-16, 4, 0), new Vector3Int(-16, -4, 0), new Vector3Int(-14, 0, 0), new Vector3Int(-9, 4, 0),
                            new Vector3Int(-9, -4, 0), new Vector3Int(-1, 5, 0), new Vector3Int(-1, -4, 0), new Vector3Int(3, 5, 0),
                            new Vector3Int(3, -4, 0), new Vector3Int(9, 5, 0), new Vector3Int(9, -3, 0), new Vector3Int(14, 4, 0), new Vector3Int(18, -4, 0)
                        }
                    };
                case 29: // Ch10-2: Abyssal Trident (3 lanes)
                    return new WideStageLayout
                    {
                        halfW = 22, halfH = 12,
                        lanes = new[] {
                            new[] { new Vector2Int(-22, 9), new Vector2Int(6, 9), new Vector2Int(6, 2), new Vector2Int(21, 2) },
                            new[] { new Vector2Int(-22, 0), new Vector2Int(-8, 0), new Vector2Int(-8, 4), new Vector2Int(6, 4), new Vector2Int(6, 2), new Vector2Int(21, 2) },
                            new[] { new Vector2Int(-22, -9), new Vector2Int(6, -9), new Vector2Int(6, -2), new Vector2Int(21, -2) }
                        },
                        riverCols = new[] { -14, 0, 12 },
                        buildSpots = new[] {
                            new Vector3Int(-18, 5, 0), new Vector3Int(-18, -5, 0), new Vector3Int(-11, 5, 0), new Vector3Int(-11, -5, 0),
                            new Vector3Int(-4, 6, 0), new Vector3Int(-4, 1, 0), new Vector3Int(-4, -5, 0), new Vector3Int(3, 6, 0),
                            new Vector3Int(3, -5, 0), new Vector3Int(9, 5, 0), new Vector3Int(9, -5, 0), new Vector3Int(16, 5, 0), new Vector3Int(16, -5, 0), new Vector3Int(16, 0, 0)
                        }
                    };
                default: // Stage 30: Grand Final Void Sanctum (3 epic lanes!)
                    return new WideStageLayout
                    {
                        halfW = 22, halfH = 12,
                        lanes = new[] {
                            new[] { new Vector2Int(-22, 9), new Vector2Int(-10, 9), new Vector2Int(-10, 4), new Vector2Int(4, 4), new Vector2Int(4, 9), new Vector2Int(14, 9), new Vector2Int(14, 0), new Vector2Int(21, 0) },
                            new[] { new Vector2Int(-22, 0), new Vector2Int(-2, 0), new Vector2Int(-2, -3), new Vector2Int(14, -3), new Vector2Int(14, 0), new Vector2Int(21, 0) },
                            new[] { new Vector2Int(-22, -9), new Vector2Int(-10, -9), new Vector2Int(-10, -5), new Vector2Int(6, -5), new Vector2Int(6, -9), new Vector2Int(14, -9), new Vector2Int(14, 0), new Vector2Int(21, 0) }
                        },
                        riverCols = new[] { -6, 9 },
                        buildSpots = new[] {
                            new Vector3Int(-16, 5, 0), new Vector3Int(-16, -4, 0), new Vector3Int(-13, 2, 0), new Vector3Int(-13, -3, 0),
                            new Vector3Int(-8, 6, 0), new Vector3Int(-8, -2, 0), new Vector3Int(-2, 6, 0), new Vector3Int(-2, 2, 0),
                            new Vector3Int(2, -1, 0), new Vector3Int(2, -7, 0), new Vector3Int(7, 6, 0), new Vector3Int(7, 0, 0),
                            new Vector3Int(11, 5, 0), new Vector3Int(11, -6, 0), new Vector3Int(17, 3, 0), new Vector3Int(17, -3, 0)
                        }
                    };
            }
        }

        private static WideStageLayout GetEndlessLayout()
        {
            // Extra-Wide 56x30 Epic Endless Arena (halfW=28, halfH=15), 3 distinct lanes, 24 build spots!
            return new WideStageLayout
            {
                halfW = 28,
                halfH = 15,
                lanes = new[]
                {
                    // Lane 0: Northern Fortress Winding Road
                    new[]
                    {
                        new Vector2Int(-28, 11), new Vector2Int(-16, 11), new Vector2Int(-16, 5),
                        new Vector2Int(-2, 5), new Vector2Int(-2, 11), new Vector2Int(14, 11),
                        new Vector2Int(14, 1), new Vector2Int(27, 1)
                    },
                    // Lane 1: Central Grand Bridge Highway
                    new[]
                    {
                        new Vector2Int(-28, 0), new Vector2Int(-10, 0), new Vector2Int(-10, -3),
                        new Vector2Int(6, -3), new Vector2Int(6, 1), new Vector2Int(27, 1)
                    },
                    // Lane 2: Southern Valley Canyon Path
                    new[]
                    {
                        new Vector2Int(-28, -11), new Vector2Int(-16, -11), new Vector2Int(-16, -6),
                        new Vector2Int(0, -6), new Vector2Int(0, -11), new Vector2Int(14, -11),
                        new Vector2Int(14, -2), new Vector2Int(27, -2)
                    }
                },
                riverCols = new[] { -21, -6, 10 },
                buildSpots = new[]
                {
                    // West Wing (near spawns)
                    new Vector3Int(-24, 7, 0), new Vector3Int(-24, 3, 0), new Vector3Int(-24, -4, 0), new Vector3Int(-24, -8, 0),
                    // Mid-West Chokepoints
                    new Vector3Int(-13, 8, 0), new Vector3Int(-13, 2, 0), new Vector3Int(-13, -3, 0), new Vector3Int(-13, -9, 0),
                    // Central Kill-Zone
                    new Vector3Int(-3, 8, 0), new Vector3Int(-3, 2, 0), new Vector3Int(-3, -3, 0), new Vector3Int(-3, -9, 0),
                    new Vector3Int(3, 8, 0), new Vector3Int(3, 2, 0), new Vector3Int(3, -6, 0), new Vector3Int(3, -9, 0),
                    // East-Mid Fortress Line
                    new Vector3Int(8, 8, 0), new Vector3Int(8, 4, 0), new Vector3Int(8, -5, 0), new Vector3Int(8, -9, 0),
                    // Citadel Last Stand (East Convergence)
                    new Vector3Int(17, 5, 0), new Vector3Int(17, -6, 0), new Vector3Int(22, 4, 0), new Vector3Int(22, -5, 0)
                }
            };
        }

        // =========================================================================
        // 3. WIDE & MULTI-LANE SCENE BUILDER
        // =========================================================================

        private static void BuildWideScene(
            string scenePath,
            int stageNum,
            bool isEndless,
            BiomeTheme theme,
            WideStageLayout layout,
            Dictionary<string, Sprite> baseMap,
            Dictionary<string, Sprite> grassMap,
            Dictionary<string, Sprite> waterMap,
            DefenderBlueprint[] defBlueprints,
            EnemyBlueprint[] enemyBlueprints,
            NpcSupportAsset[] npcAssets,
            Sprite shadowSprite,
            Sprite[] aoeVfxFrames,
            Sprite[] sparkVfxFrames)
        {
            int minX = -layout.halfW, maxX = layout.halfW - 1;
            int minY = -layout.halfH, maxY = layout.halfH - 1;

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Camera with auto-fit TDCameraController (ALWAYS shows 100% of map at ANY screen size, zero cropping!)
            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.position = new Vector3(0f, 0.35f, -10f);
            Camera cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = isEndless ? 15.8f : (layout.halfH + 0.8f);
            cam.backgroundColor = theme.bgColor;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.allowMSAA = false;
            var urpCam = camGo.AddComponent<UniversalAdditionalCameraData>();
            urpCam.antialiasing = AntialiasingMode.None;
            camGo.AddComponent<AudioListener>();

            TDCameraController camCtrl = camGo.AddComponent<TDCameraController>();
            camCtrl.autoFitFullMapOnStart = true;
            camCtrl.defaultOrthoSize = isEndless ? 15.8f : (layout.halfH + 0.8f);
            camCtrl.minOrthoSize = 7.5f;
            camCtrl.maxOrthoSize = isEndless ? 18f : 15f;
            camCtrl.mapHalfBounds = new Vector2(layout.halfW, layout.halfH);

            GameObject lightGo = new GameObject("Global Light 2D");
            Light2D light2D = lightGo.AddComponent<Light2D>();
            light2D.lightType = Light2D.LightType.Global;
            light2D.intensity = 1f;

            // Load chapter-specific ground & road tiles + reusable water/pedestal/bridge
            Tile ground1 = LoadChapterTile(theme.groundTile1);
            Tile ground2 = LoadChapterTile(theme.groundTile2);
            Tile roadTile = LoadChapterTile(theme.roadTile);
            Tile waterLeft  = TileOf(waterMap, "Water_r1_c5", "Ch1_WaterLeft");
            Tile waterRight = TileOf(waterMap, "Water_r1_c7", "Ch1_WaterRight");
            Tile buildSpotTile = TileOf(baseMap, "BaseChip_r36_c3", "Ch1_BuildSpotPedestal");

            GameObject gridGo = new GameObject("Grid");
            gridGo.AddComponent<Grid>().cellSize = new Vector3(1f, 1f, 0f);

            Tilemap MakeLayer(string layerName, int order, Color tint)
            {
                GameObject go = new GameObject(layerName);
                go.transform.SetParent(gridGo.transform, false);
                Tilemap tm = go.AddComponent<Tilemap>();
                tm.color = tint;
                go.AddComponent<TilemapRenderer>().sortingOrder = order;
                return tm;
            }

            Tilemap tmGround = MakeLayer("Tilemap_Ground", -10, theme.groundTint);
            Tilemap tmRoad   = MakeLayer("Tilemap_Road", -9, theme.roadTint);
            Tilemap tmWater  = MakeLayer("Tilemap_Water", -8, theme.waterTint);
            Tilemap tmBridge = MakeLayer("Tilemap_BridgeAndSpots", -7, Color.white);

            int seed = isEndless ? 99 : stageNum;
            var rng = new System.Random(seed * 9137 + layout.halfW * 541);

            // 1) Distinct chapter ground fill
            for (int x = minX; x <= maxX; x++)
                for (int y = minY; y <= maxY; y++)
                    tmGround.SetTile(new Vector3Int(x, y, 0), rng.NextDouble() < 0.55 ? ground1 : ground2);

            // 2) Carve 2-tile-wide roads for ALL lanes using the chapter's dedicated Road tile
            var roadCells = new HashSet<Vector2Int>();
            var allLaneWaypoints = new List<Vector3[]>();

            foreach (var laneCorners in layout.lanes)
            {
                var wps = new Vector3[laneCorners.Length];
                for (int i = 0; i < laneCorners.Length; i++)
                {
                    Vector2Int c = laneCorners[i];
                    wps[i] = new Vector3(c.x + 0.5f, c.y + 0.5f, 0f);
                    if (i == 0) continue;

                    Vector2Int a = laneCorners[i - 1];
                    Vector2Int b = c;
                    int x0 = Mathf.Min(a.x, b.x), x1 = Mathf.Max(a.x, b.x);
                    int y0 = Mathf.Min(a.y, b.y), y1 = Mathf.Max(a.y, b.y);
                    for (int x = x0; x <= x1 + (a.x == b.x ? 1 : 0); x++)
                        for (int y = y0; y <= y1 + (a.y == b.y ? 1 : 0); y++)
                            if (x >= minX && x <= maxX && y >= minY && y <= maxY)
                                roadCells.Add(new Vector2Int(x, y));
                }
                allLaneWaypoints.Add(wps);
            }

            foreach (var p in roadCells)
            {
                tmRoad.SetTile(new Vector3Int(p.x, p.y, 0), roadTile);
            }

            // 3) Paint rivers & auto-place bridges
            var occupied = new HashSet<Vector2Int>(roadCells);
            foreach (int rx in layout.riverCols)
            {
                for (int y = minY; y <= maxY; y++)
                {
                    tmWater.SetTile(new Vector3Int(rx, y, 0), waterLeft);
                    tmWater.SetTile(new Vector3Int(rx + 1, y, 0), waterRight);
                    occupied.Add(new Vector2Int(rx, y));
                    occupied.Add(new Vector2Int(rx + 1, y));
                }

                for (int y = minY + 1; y <= maxY - 2; y++)
                {
                    if (roadCells.Contains(new Vector2Int(rx, y)) && roadCells.Contains(new Vector2Int(rx + 1, y)) &&
                        roadCells.Contains(new Vector2Int(rx, y + 1)))
                    {
                        for (int dy = 0; dy < 3; dy++)
                            for (int dx = 0; dx < 3; dx++)
                            {
                                Tile bt = TileOf(baseMap, $"BaseChip_r{33 + dy}_c{dx}", $"Ch1_Bridge_{dy}_{dx}");
                                tmBridge.SetTile(new Vector3Int(rx - 1 + dx, y + 1 - dy, 0), bt);
                                occupied.Add(new Vector2Int(rx - 1 + dx, y + 1 - dy));
                            }
                        y += 2;
                    }
                }
            }

            // 4) Build Spots (auto-nudged if a coordinate slightly touches road/river so every spot is guaranteed valid!)
            var validSpots = new List<Vector3Int>();
            foreach (var rawSpot in layout.buildSpots)
            {
                Vector3Int? chosen = FindNearestFreeSpot(rawSpot, occupied, minX + 1, maxX - 1, minY + 1, maxY - 1);
                if (chosen.HasValue)
                {
                    Vector3Int s = chosen.Value;
                    tmBridge.SetTile(s, buildSpotTile);
                    occupied.Add(new Vector2Int(s.x, s.y));
                    occupied.Add(new Vector2Int(s.x, s.y + 1)); // keep tile above pedestal clear for hero sprite!
                    validSpots.Add(s);
                }
            }

            // 5) Place Distinct Chapter Biome Props (Ruins, Crystals, Pillars, Houses, Braziers, Spikes, etc.)
            GameObject propsRoot = new GameObject("BiomeProps");
            Sprite[] largeSprites = LoadChapterPropSprites(theme.largeProps);
            Sprite[] smallSprites = LoadChapterPropSprites(theme.smallProps);

            // Large landmark props (spaced nicely on 2x2 free areas)
            for (int y = maxY - 2; y >= minY + 1; y -= 2)
            {
                for (int x = minX + 1; x <= maxX - 2; x += 2)
                {
                    if (largeSprites.Length == 0) break;
                    bool free2x2 = !occupied.Contains(new Vector2Int(x, y))
                        && !occupied.Contains(new Vector2Int(x + 1, y))
                        && !occupied.Contains(new Vector2Int(x, y + 1))
                        && !occupied.Contains(new Vector2Int(x + 1, y + 1));
                    if (!free2x2 || rng.NextDouble() > 0.42) continue;

                    Sprite sp = largeSprites[rng.Next(largeSprites.Length)];
                    PlaceBiomeProp(propsRoot.transform, sp, new Vector3(x + 1.0f, y + 0.5f, 0f), theme.propTint, -4, 1.0f);
                    occupied.Add(new Vector2Int(x, y));
                    occupied.Add(new Vector2Int(x + 1, y));
                    occupied.Add(new Vector2Int(x, y + 1));
                    occupied.Add(new Vector2Int(x + 1, y + 1));
                }
            }

            // Small scatter props (crystals, torches, rocks, chests, bushes)
            for (int x = minX; x <= maxX; x++)
            {
                for (int y = minY; y <= maxY; y++)
                {
                    if (smallSprites.Length == 0) break;
                    if (occupied.Contains(new Vector2Int(x, y)) || rng.NextDouble() > 0.22) continue;
                    Sprite sp = smallSprites[rng.Next(smallSprites.Length)];
                    PlaceBiomeProp(propsRoot.transform, sp, new Vector3(x + 0.5f, y + 0.5f, 0f), theme.propTint, -5, 0.92f);
                    occupied.Add(new Vector2Int(x, y));
                }
            }

            // 6) Audio Manager
            GameObject audioGo = new GameObject("TDAudioManager");
            TDAudioManager audioMgr = audioGo.AddComponent<TDAudioManager>();
            audioMgr.bgmClip     = AssetDatabase.LoadAssetAtPath<AudioClip>(theme.bgmPath);
            audioMgr.sfxSlash    = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/SFX_Slash.wav");
            audioMgr.sfxFireball = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/SFX_Fireball.wav");
            audioMgr.sfxSlam     = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/SFX_Slam.wav");
            audioMgr.sfxClaw     = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/SFX_Claw.wav");
            audioMgr.sfxDeath    = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/SFX_Death.wav");
            audioMgr.sfxBuild    = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/SFX_Build.wav");
            audioMgr.sfxVictory  = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/SFX_Victory.wav");

            // 7) Interactive BuildSpots
            GameObject spotsRoot = new GameObject("BuildSpots");
            TDBuildSpot[] spotComponents = new TDBuildSpot[validSpots.Count];
            for (int i = 0; i < validSpots.Count; i++)
            {
                GameObject spotGo = new GameObject($"BuildSpot_{i + 1}");
                spotGo.transform.SetParent(spotsRoot.transform, false);
                spotGo.transform.position = new Vector3(validSpots[i].x + 0.5f, validSpots[i].y + 0.5f, 0f);
                spotGo.AddComponent<BoxCollider2D>().size = new Vector2(1.15f, 1.15f);
                spotComponents[i] = spotGo.AddComponent<TDBuildSpot>();
            }

            // 8) TDGameManager
            GameObject gmGo = new GameObject("TDGameManager");
            TDGameManager gm = gmGo.AddComponent<TDGameManager>();
            gm.stageNumber = stageNum;
            gm.isEndlessMode = isEndless;
            gm.startingGold = isEndless ? 520 : 240;
            gm.startingBaseHp = isEndless ? 25 : 20;
            gm.waypoints = allLaneWaypoints[0];
            if (allLaneWaypoints.Count > 1)
            {
                var extras = new PathLane[allLaneWaypoints.Count - 1];
                for (int i = 1; i < allLaneWaypoints.Count; i++)
                    extras[i - 1] = new PathLane { waypoints = allLaneWaypoints[i] };
                gm.extraLanes = extras;
            }
            gm.buildSpots = spotComponents;
            gm.defenders = defBlueprints;
            gm.enemies = enemyBlueprints;

            // 9) TDSupportManager
            GameObject supGo = new GameObject("TDSupportManager");
            TDSupportManager sup = supGo.AddComponent<TDSupportManager>();
            sup.shadowSprite = shadowSprite;
            sup.aoeVfxFrames = aoeVfxFrames;
            sup.sparkVfxFrames = sparkVfxFrames;
            sup.npcAssets = npcAssets;

            EditorSceneManager.SaveScene(scene, scenePath);
        }

        private static Vector3Int? FindNearestFreeSpot(Vector3Int origin, HashSet<Vector2Int> occupied, int minX, int maxX, int minY, int maxY)
        {
            for (int radius = 0; radius <= 3; radius++)
            {
                for (int dx = -radius; dx <= radius; dx++)
                {
                    for (int dy = -radius; dy <= radius; dy++)
                    {
                        int nx = origin.x + dx;
                        int ny = origin.y + dy;
                        if (nx < minX || nx > maxX || ny < minY || ny > maxY) continue;
                        if (!occupied.Contains(new Vector2Int(nx, ny)))
                            return new Vector3Int(nx, ny, 0);
                    }
                }
            }
            return null;
        }

        private static Dictionary<string, Sprite> LoadSpritesByName(string assetPath) =>
            AssetDatabase.LoadAllAssetsAtPath(assetPath).OfType<Sprite>().ToDictionary(s => s.name, s => s);

        private static Tile LoadChapterTile(string tileName)
        {
            string tilePath = $"Assets/Tiles/Chapters/{tileName}.asset";
            Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(tilePath);
            if (tile != null) return tile;

            Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Art/Tilesets/Chapters/{tileName}.png");
            if (sp == null)
            {
                Debug.LogWarning($"[ExpansionBuilder] Missing chapter tile sprite: {tileName}");
                return AssetDatabase.LoadAssetAtPath<Tile>("Assets/Tiles/Pipoya/Ch1_GrassSolid.asset");
            }

            tile = ScriptableObject.CreateInstance<Tile>();
            tile.sprite = sp;
            tile.color = Color.white;
            AssetDatabase.CreateAsset(tile, tilePath);
            EditorUtility.SetDirty(tile);
            return tile;
        }

        private static Sprite[] LoadChapterPropSprites(string[] names)
        {
            var list = new List<Sprite>();
            if (names == null) return list.ToArray();
            foreach (string n in names)
            {
                Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Art/Tilesets/Chapters/{n}.png");
                if (sp != null) list.Add(sp);
            }
            return list.ToArray();
        }

        private static void PlaceBiomeProp(Transform parent, Sprite sp, Vector3 pos, Color tint, int sortingOrder, float scale)
        {
            if (sp == null) return;
            GameObject go = new GameObject(sp.name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(scale, scale, 1f);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.color = tint;
            sr.sortingOrder = sortingOrder;
        }

        private static Tile TileOf(Dictionary<string, Sprite> map, string spriteName, string assetName)
        {
            string path = $"Assets/Tiles/Pipoya/{assetName}.asset";
            Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
            if (tile == null)
            {
                tile = ScriptableObject.CreateInstance<Tile>();
                AssetDatabase.CreateAsset(tile, path);
            }
            tile.sprite = map[spriteName];
            tile.color = Color.white;
            EditorUtility.SetDirty(tile);
            return tile;
        }
    }
}
