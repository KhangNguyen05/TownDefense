using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TowerDefense.Gameplay;
using TowerDefense.VerticalSlice;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace TowerDefense.Editor
{
    public static class Chapter1MapBuilder
    {
        private const string BaseChipPath = "Assets/Art/Tilesets/Pipoya/BaseChip_pipo.png";
        private const string GrassPath = "Assets/Art/Tilesets/Pipoya/Grass_pipo.png";
        private const string WaterPath = "Assets/Art/Tilesets/Pipoya/Water_pipo.png";
        private const string ShadowPath = "Assets/Art/Defenders/UnitShadow.png";
        private const string ScenePath = "Assets/Scenes/Chapter1_Map.unity";

        private struct DefenderDef
        {
            public string name;
            public string idleSheet;
            public string attackSheet;
            public int cellSize;
            public int idleFrames;
            public Vector2 pivot;
            public Vector3 pos;
            public AttackStyle style;
            public float range;
            public float cooldown;
            public int damage;
        }

        private struct EnemyDef
        {
            public string name;
            public float speed;
            public int maxHp;
            public float startDelay;
            public float scale;
            public int sortingOrder;
        }

        [MenuItem("TowerDefense/Build Chapter 1 Map & All Units")]
        public static void BuildAll()
        {
            EnsureFolders();

            var defenders = new[]
            {
                new DefenderDef
                {
                    name = "Ren",
                    idleSheet = "Assets/Art/Defenders/Ren/Ren_Idle_4Dir.png",
                    attackSheet = "Assets/Art/Defenders/Ren/Ren_Attack_East.png",
                    cellSize = 68, idleFrames = 1, pivot = new Vector2(0.5f, 0.22f),
                    pos = new Vector3(-9.5f, 0.35f, 0f), style = AttackStyle.Projectile,
                    range = 4.2f, cooldown = 0.85f, damage = 1
                },
                new DefenderDef
                {
                    name = "Bram",
                    idleSheet = "Assets/Art/Defenders/Bram/Bram_Idle_East.png",
                    attackSheet = "Assets/Art/Defenders/Bram/Bram_Attack_East.png",
                    cellSize = 68, idleFrames = 7, pivot = new Vector2(0.5f, 0.22f),
                    pos = new Vector3(-2.5f, -2.65f, 0f), style = AttackStyle.AoeAroundSelf,
                    range = 3.2f, cooldown = 1.25f, damage = 2
                },
                new DefenderDef
                {
                    name = "Mira",
                    idleSheet = "Assets/Art/Defenders/Mira/Mira_Idle_East.png",
                    attackSheet = "Assets/Art/Defenders/Mira/Mira_Attack_East.png",
                    cellSize = 68, idleFrames = 7, pivot = new Vector2(0.5f, 0.22f),
                    pos = new Vector3(3.5f, 0.35f, 0f), style = AttackStyle.Projectile,
                    range = 4.8f, cooldown = 1.1f, damage = 2
                },
                new DefenderDef
                {
                    name = "Oru",
                    idleSheet = "Assets/Art/Defenders/Oru/Oru_Idle_East.png",
                    attackSheet = "Assets/Art/Defenders/Oru/Oru_Attack_East.png",
                    cellSize = 56, idleFrames = 7, pivot = new Vector2(0.5f, 0.20f),
                    pos = new Vector3(7.5f, 5.35f, 0f), style = AttackStyle.MeleeHit,
                    range = 3.2f, cooldown = 0.7f, damage = 1
                }
            };

            // Scales relative to Zombie (1.0): Goblin 0.55x (~50%), Skeleton 1.0x, Zombie 1.0x, LizardDemon 1.5x, Orc 2.0x
            var enemies = new[]
            {
                new EnemyDef { name = "Goblin",      speed = 2.6f, maxHp = 2,  startDelay = 0.0f,  scale = 0.55f, sortingOrder = 11 },
                new EnemyDef { name = "Skeleton",    speed = 2.0f, maxHp = 3,  startDelay = 2.0f,  scale = 1.00f, sortingOrder = 12 },
                new EnemyDef { name = "Zombie",      speed = 1.4f, maxHp = 4,  startDelay = 4.2f,  scale = 1.00f, sortingOrder = 13 },
                new EnemyDef { name = "LizardDemon", speed = 1.6f, maxHp = 8,  startDelay = 6.8f,  scale = 1.50f, sortingOrder = 14 },
                new EnemyDef { name = "Orc",         speed = 1.2f, maxHp = 10, startDelay = 9.8f,  scale = 2.00f, sortingOrder = 15 }
            };

            // 1. Slice Pipoya tilesets (top 8x48 of BaseChip covers trees, cliffs, farm, fences, props, bridges, brick walls, doors)
            SliceGrid(BaseChipPath, 32, 32, 8, 48, 32f, new Vector2(0.5f, 0.5f), (c, r) => $"BaseChip_r{r}_c{c}");
            SliceGrid(GrassPath, 32, 32, 8, 4, 32f, new Vector2(0.5f, 0.5f), (c, r) => $"Grass_r{r}_c{c}");
            SliceGrid(WaterPath, 32, 32, 8, 3, 32f, new Vector2(0.5f, 0.5f), (c, r) => $"Water_r{r}_c{c}");

            // 1b. Slice 6 pixelfx VFX sheets
            SliceVfx("Assets/Art/VFX/VFX_Fireball.png",   136, 56,  3, 6, 18, "Fireball");
            SliceVfx("Assets/Art/VFX/VFX_HitSpark.png",   136, 80,  3, 3, 9,  "HitSpark");
            SliceVfx("Assets/Art/VFX/VFX_SwordSlash.png", 136, 104, 4, 3, 12, "SwordSlash");
            SliceVfx("Assets/Art/VFX/VFX_ClawSwipe.png",  128, 96,  4, 4, 15, "ClawSwipe");
            SliceVfx("Assets/Art/VFX/VFX_BluntHit.png",   128, 88,  4, 4, 15, "BluntHit");
            SliceVfx("Assets/Art/VFX/VFX_GroundSlam.png", 288, 208, 6, 9, 49, "GroundSlam");

            // 2. Slice & animate all 4 Defenders
            var defenderControllers = new Dictionary<string, AnimatorController>();
            var defenderDefaultSprites = new Dictionary<string, Sprite>();
            foreach (var d in defenders)
            {
                if (d.name == "Ren")
                {
                    string[] dirs = { "South", "East", "North", "West" };
                    SliceGrid(d.idleSheet, d.cellSize, d.cellSize, 4, 1, 32f, d.pivot, (c, r) => $"Ren_Idle_{dirs[c]}");
                }
                else
                {
                    SliceGrid(d.idleSheet, d.cellSize, d.cellSize, d.idleFrames, 1, 32f, d.pivot, (c, r) => $"{d.name}_Idle_East_{c}");
                }

                SliceGrid(d.attackSheet, d.cellSize, d.cellSize, 7, 1, 32f, d.pivot, (c, r) => $"{d.name}_Attack_East_{c}");
                BuildDefenderController(d, out AnimatorController ctrl, out Sprite defaultSprite);
                defenderControllers[d.name] = ctrl;
                defenderDefaultSprites[d.name] = defaultSprite;
            }

            // 3. Slice & animate all 5 LPC Enemies (Lizard returns to Ground Walk; Skeleton includes Shoot!) + Flying Bat!
            var enemyControllers = new Dictionary<string, AnimatorController>();
            var enemyDefaultSprites = new Dictionary<string, Sprite>();
            foreach (var e in enemies)
            {
                string walkPath = $"Assets/Art/Enemies/{e.name}/{e.name}_Walk.png";
                string deathPath = $"Assets/Art/Enemies/{e.name}/{e.name}_Death.png";
                string[] lpcDirs = { "North", "West", "South", "East" };
                SliceGrid(walkPath, 64, 64, 9, 4, 32f, new Vector2(0.5f, 0.14f), (c, r) => $"{e.name}_Walk_{lpcDirs[r]}_{c}");
                SliceGrid(deathPath, 64, 64, 6, 1, 32f, new Vector2(0.5f, 0.14f), (c, r) => $"{e.name}_Death_{c}");

                string shootPath = null;
                if (e.name == "Skeleton")
                {
                    shootPath = "Assets/Art/Enemies/Skeleton/Skeleton_Shoot.png";
                    SliceGrid(shootPath, 64, 64, 8, 4, 32f, new Vector2(0.5f, 0.14f), (c, r) => $"Skeleton_Shoot_{lpcDirs[r]}_{c}");
                }

                BuildEnemyController(e.name, walkPath, deathPath, null, shootPath, out AnimatorController ctrl, out Sprite defaultSprite);
                enemyControllers[e.name] = ctrl;
                enemyDefaultSprites[e.name] = defaultSprite;
            }

            // 3b. Slice & animate ALL 4 Flying Enemies (Bat, MiniBat, Mosquito, Eyeball)
            BuildFlyingEnemy("Bat",      "Assets/Art/Enemies/Flying/Bat.png",      48, 48, 5, 4, 0, 5, 3, 5, out AnimatorController batCtrl, out Sprite batSp);
            BuildFlyingEnemy("MiniBat",  "Assets/Art/Enemies/Flying/MiniBat.png",  32, 32, 7, 4, 0, 4, 2, 5, out AnimatorController miniBatCtrl, out Sprite miniBatSp);
            BuildFlyingEnemy("Mosquito", "Assets/Art/Enemies/Flying/Mosquito.png", 48, 48, 5, 2, 0, 4, 1, 5, out AnimatorController mosqCtrl, out Sprite mosqSp);
            BuildFlyingEnemy("Eyeball",  "Assets/Art/Enemies/Flying/Eyeball.png",  48, 48, 6, 2, 0, 6, 1, 6, out AnimatorController eyeCtrl, out Sprite eyeSp);

            enemyControllers["Bat"] = batCtrl;           enemyDefaultSprites["Bat"] = batSp;
            enemyControllers["MiniBat"] = miniBatCtrl;   enemyDefaultSprites["MiniBat"] = miniBatSp;
            enemyControllers["Mosquito"] = mosqCtrl;     enemyDefaultSprites["Mosquito"] = mosqSp;
            enemyControllers["Eyeball"] = eyeCtrl;       enemyDefaultSprites["Eyeball"] = eyeSp;

            // 3c. Import all 9 NPC portraits as crisp single Pixel Art sprites
            var npcSprites = ImportNpcPortraits();

            // 4. Build all 3 distinct Chapter 1 Stage Maps + MainMenu!
            BuildStageScene(1, "Assets/Scenes/Stage_01.unity", defenders, defenderControllers, defenderDefaultSprites, enemies, enemyControllers, enemyDefaultSprites, npcSprites);
            BuildStageScene(2, "Assets/Scenes/Stage_02.unity", defenders, defenderControllers, defenderDefaultSprites, enemies, enemyControllers, enemyDefaultSprites, npcSprites);
            BuildStageScene(3, "Assets/Scenes/Stage_03.unity", defenders, defenderControllers, defenderDefaultSprites, enemies, enemyControllers, enemyDefaultSprites, npcSprites);
            BuildMainMenuScene(defenderDefaultSprites, enemyDefaultSprites, npcSprites);

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene("Assets/Scenes/MainMenu.unity", true),
                new EditorBuildSettingsScene("Assets/Scenes/Stage_01.unity", true),
                new EditorBuildSettingsScene("Assets/Scenes/Stage_02.unity", true),
                new EditorBuildSettingsScene("Assets/Scenes/Stage_03.unity", true)
            };

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Chapter1MapBuilder] Built MainMenu + 3 distinct Chapter 1 Maps (Stage_01..03)!");
        }

        private static void EnsureFolders()
        {
            string[] dirs =
            {
                "Assets/Animations/Ren", "Assets/Animations/Mira", "Assets/Animations/Bram", "Assets/Animations/Oru",
                "Assets/Animations/Goblin", "Assets/Animations/Skeleton", "Assets/Animations/Zombie",
                "Assets/Animations/Orc", "Assets/Animations/LizardDemon",
                "Assets/Animations/Bat", "Assets/Animations/MiniBat", "Assets/Animations/Mosquito", "Assets/Animations/Eyeball",
                "Assets/Tiles/Pipoya", "Assets/Scenes"
            };
            foreach (var d in dirs)
            {
                if (!Directory.Exists(d)) Directory.CreateDirectory(d);
            }
        }

        private static void SliceGrid(
            string assetPath, int cellWidth, int cellHeight, int cols, int rows,
            float ppu, Vector2 pivot, Func<int, int, string> nameFunc)
        {
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
            {
                Debug.LogError("[Chapter1MapBuilder] TextureImporter not found: " + assetPath);
                return;
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = ppu;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();

            var factory = new SpriteDataProviderFactories();
            factory.Init();
            ISpriteEditorDataProvider dataProvider = factory.GetSpriteEditorDataProviderFromObject(importer);
            dataProvider.InitSpriteEditorDataProvider();

            ITextureDataProvider texProvider = dataProvider.GetDataProvider<ITextureDataProvider>();
            texProvider.GetTextureActualWidthAndHeight(out int texWidth, out int texHeight);

            var rects = new List<SpriteRect>(cols * rows);
            var pairs = new List<SpriteNameFileIdPair>(cols * rows);

            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    float x = c * cellWidth;
                    float y = texHeight - (r + 1) * cellHeight;
                    if (x + cellWidth > texWidth || y < 0) continue;

                    string spriteName = nameFunc(c, r);
                    GUID guid = GUID.Generate();
                    rects.Add(new SpriteRect
                    {
                        name = spriteName,
                        spriteID = guid,
                        rect = new Rect(x, y, cellWidth, cellHeight),
                        alignment = SpriteAlignment.Custom,
                        pivot = pivot
                    });
                    pairs.Add(new SpriteNameFileIdPair(spriteName, guid));
                }
            }

            dataProvider.SetSpriteRects(rects.ToArray());
            var nameFileIdProvider = dataProvider.GetDataProvider<ISpriteNameFileIdDataProvider>();
            if (nameFileIdProvider != null) nameFileIdProvider.SetNameFileIdPairs(pairs);
            dataProvider.Apply();
            importer.SaveAndReimport();
        }

        private static void SliceVfx(string assetPath, int cellW, int cellH, int cols, int rows, int maxFrames, string prefix)
        {
            SliceGrid(assetPath, cellW, cellH, cols, rows, 64f, new Vector2(0.5f, 0.5f),
                (c, r) => $"{prefix}_{r * cols + c:D2}");
        }

        private static Sprite[] LoadVfxFrames(string assetPath, int maxFrames)
        {
            return AssetDatabase.LoadAllAssetsAtPath(assetPath)
                .OfType<Sprite>()
                .OrderBy(s => s.name, StringComparer.Ordinal)
                .Take(maxFrames)
                .ToArray();
        }

        private static Dictionary<string, Sprite> LoadSpritesByName(string assetPath)
        {
            return AssetDatabase.LoadAllAssetsAtPath(assetPath)
                .OfType<Sprite>()
                .ToDictionary(s => s.name, s => s);
        }

        private static AnimationClip CreateSpriteClip(
            string clipPath, Sprite[] frames, float fps, bool loop, AnimationEvent[] events = null)
        {
            AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
            if (clip == null)
            {
                clip = new AnimationClip();
                AssetDatabase.CreateAsset(clip, clipPath);
            }

            clip.frameRate = fps;
            EditorCurveBinding binding = new EditorCurveBinding
            {
                type = typeof(SpriteRenderer),
                path = "",
                propertyName = "m_Sprite"
            };

            ObjectReferenceKeyframe[] keys = new ObjectReferenceKeyframe[frames.Length];
            for (int i = 0; i < frames.Length; i++)
            {
                keys[i] = new ObjectReferenceKeyframe { time = i / fps, value = frames[i] };
            }

            AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);
            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            if (events != null && events.Length > 0)
            {
                AnimationUtility.SetAnimationEvents(clip, events);
            }

            EditorUtility.SetDirty(clip);
            return clip;
        }

        private static void BuildDefenderController(
            DefenderDef d, out AnimatorController ctrl, out Sprite defaultSprite)
        {
            var idleMap = LoadSpritesByName(d.idleSheet);
            var atkMap = LoadSpritesByName(d.attackSheet);

            Sprite[] idleFrames = d.name == "Ren"
                ? new[] { idleMap["Ren_Idle_East"] }
                : Enumerable.Range(0, d.idleFrames).Select(i => idleMap[$"{d.name}_Idle_East_{i}"]).ToArray();

            defaultSprite = idleFrames[0];

            AnimationClip idleClip = CreateSpriteClip(
                $"Assets/Animations/{d.name}/{d.name}_Idle_East.anim", idleFrames, 8f, true);

            Sprite[] atkFrames = Enumerable.Range(0, 7)
                .Select(i => atkMap[$"{d.name}_Attack_East_{i}"])
                .ToArray();

            AnimationEvent hitEvent = new AnimationEvent
            {
                functionName = "OnAttackHitFrame",
                time = 3f / 12f
            };

            AnimationClip atkClip = CreateSpriteClip(
                $"Assets/Animations/{d.name}/{d.name}_Attack_East.anim", atkFrames, 12f, false, new[] { hitEvent });

            string ctrlPath = $"Assets/Animations/{d.name}/{d.name}_Controller.controller";
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(ctrlPath) != null)
            {
                AssetDatabase.DeleteAsset(ctrlPath);
            }

            ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
            ctrl.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
            var sm = ctrl.layers[0].stateMachine;
            var stIdle = sm.AddState("Idle");
            stIdle.motion = idleClip;
            sm.defaultState = stIdle;

            var stAtk = sm.AddState("Attack");
            stAtk.motion = atkClip;

            var toAtk = stIdle.AddTransition(stAtk);
            toAtk.hasExitTime = false;
            toAtk.duration = 0f;
            toAtk.AddCondition(AnimatorConditionMode.If, 0f, "Attack");

            var toIdle = stAtk.AddTransition(stIdle);
            toIdle.hasExitTime = true;
            toIdle.exitTime = 0.95f;
            toIdle.duration = 0f;
        }

        private static void BuildEnemyController(
            string enemyName, string walkPath, string deathPath, string hoverIdlePath, string shootPath,
            out AnimatorController ctrl, out Sprite defaultSprite)
        {
            var walkMap = LoadSpritesByName(walkPath);
            var deathMap = LoadSpritesByName(deathPath);
            var idleMap = !string.IsNullOrEmpty(hoverIdlePath) ? LoadSpritesByName(hoverIdlePath) : null;
            var shootMap = !string.IsNullOrEmpty(shootPath) ? LoadSpritesByName(shootPath) : null;
            defaultSprite = idleMap != null ? idleMap[$"{enemyName}_Idle_East_0"] : walkMap[$"{enemyName}_Walk_East_0"];

            AnimationClip MakeMove(string dir)
            {
                if (idleMap != null)
                {
                    Sprite[] frames = Enumerable.Range(0, 2)
                        .Select(i => idleMap[$"{enemyName}_Idle_{dir}_{i}"])
                        .ToArray();
                    return CreateSpriteClip($"Assets/Animations/{enemyName}/{enemyName}_Hover_{dir}.anim", frames, 5f, true);
                }
                else
                {
                    Sprite[] frames = Enumerable.Range(1, 8)
                        .Select(i => walkMap[$"{enemyName}_Walk_{dir}_{i}"])
                        .ToArray();
                    return CreateSpriteClip($"Assets/Animations/{enemyName}/{enemyName}_Walk_{dir}.anim", frames, 10f, true);
                }
            }

            AnimationClip wN = MakeMove("North");
            AnimationClip wW = MakeMove("West");
            AnimationClip wS = MakeMove("South");
            AnimationClip wE = MakeMove("East");

            Sprite[] deathFrames = Enumerable.Range(0, 6)
                .Select(i => deathMap[$"{enemyName}_Death_{i}"])
                .ToArray();
            AnimationClip deathClip = CreateSpriteClip(
                $"Assets/Animations/{enemyName}/{enemyName}_Death.anim", deathFrames, 10f, false);

            string ctrlPath = $"Assets/Animations/{enemyName}/{enemyName}_Controller.controller";
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(ctrlPath) != null)
            {
                AssetDatabase.DeleteAsset(ctrlPath);
            }

            ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
            ctrl.AddParameter("MoveX", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("MoveY", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("IsDead", AnimatorControllerParameterType.Bool);
            if (shootMap != null) ctrl.AddParameter("Shoot", AnimatorControllerParameterType.Trigger);

            var sm = ctrl.layers[0].stateMachine;
            var stE = sm.AddState("Walk_East"); stE.motion = wE;
            var stW = sm.AddState("Walk_West"); stW.motion = wW;
            var stN = sm.AddState("Walk_North"); stN.motion = wN;
            var stS = sm.AddState("Walk_South"); stS.motion = wS;
            var stD = sm.AddState("Death"); stD.motion = deathClip;
            sm.defaultState = stE;

            void AddWalkTr(AnimatorState target, string p, AnimatorConditionMode mode, float th)
            {
                var tr = sm.AddAnyStateTransition(target);
                tr.hasExitTime = false;
                tr.duration = 0f;
                tr.canTransitionToSelf = false;
                tr.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsDead");
                tr.AddCondition(mode, th, p);
            }

            AddWalkTr(stE, "MoveX", AnimatorConditionMode.Greater, 0.5f);
            AddWalkTr(stW, "MoveX", AnimatorConditionMode.Less, -0.5f);
            AddWalkTr(stN, "MoveY", AnimatorConditionMode.Greater, 0.5f);
            AddWalkTr(stS, "MoveY", AnimatorConditionMode.Less, -0.5f);

            if (shootMap != null)
            {
                Sprite[] shFrames = Enumerable.Range(0, 8)
                    .Select(i => shootMap[$"{enemyName}_Shoot_South_{i}"])
                    .ToArray();
                AnimationClip shClip = CreateSpriteClip($"Assets/Animations/{enemyName}/{enemyName}_Shoot.anim", shFrames, 18f, false);
                var stShoot = sm.AddState("Shoot");
                stShoot.motion = shClip;

                var toShoot = sm.AddAnyStateTransition(stShoot);
                toShoot.hasExitTime = false;
                toShoot.duration = 0f;
                toShoot.canTransitionToSelf = false;
                toShoot.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsDead");
                toShoot.AddCondition(AnimatorConditionMode.If, 0f, "Shoot");

                var backWalk = stShoot.AddTransition(stE);
                backWalk.hasExitTime = true;
                backWalk.exitTime = 0.95f;
                backWalk.duration = 0f;
            }

            var toDead = sm.AddAnyStateTransition(stD);
            toDead.hasExitTime = false;
            toDead.duration = 0f;
            toDead.canTransitionToSelf = false;
            toDead.AddCondition(AnimatorConditionMode.If, 0f, "IsDead");
        }

        private static void BuildFlyingEnemy(
            string name, string path, int cellW, int cellH, int cols, int rows,
            int flyRow, int flyCount, int deathRow, int deathCount,
            out AnimatorController ctrl, out Sprite defaultSprite)
        {
            SliceGrid(path, cellW, cellH, cols, rows, 32f, new Vector2(0.5f, 0.25f), (c, r) => $"{name}_r{r}_c{c}");
            var map = LoadSpritesByName(path);
            defaultSprite = map[$"{name}_r{flyRow}_c0"];

            Sprite[] flyFrames = Enumerable.Range(0, flyCount).Select(c => map[$"{name}_r{flyRow}_c{c}"]).ToArray();
            Sprite[] deathFrames = Enumerable.Range(0, deathCount).Select(c => map[$"{name}_r{deathRow}_c{c}"]).ToArray();

            AnimationClip flyClip = CreateSpriteClip($"Assets/Animations/{name}/{name}_Fly.anim", flyFrames, 12f, true);
            AnimationClip deathClip = CreateSpriteClip($"Assets/Animations/{name}/{name}_Death.anim", deathFrames, 10f, false);

            string ctrlPath = $"Assets/Animations/{name}/{name}_Controller.controller";
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(ctrlPath) != null)
            {
                AssetDatabase.DeleteAsset(ctrlPath);
            }

            ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
            ctrl.AddParameter("MoveX", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("MoveY", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("IsDead", AnimatorControllerParameterType.Bool);

            var sm = ctrl.layers[0].stateMachine;
            var stFly = sm.AddState("Walk_East");
            stFly.motion = flyClip;
            var stDead = sm.AddState("Death");
            stDead.motion = deathClip;
            sm.defaultState = stFly;

            var toDead = sm.AddAnyStateTransition(stDead);
            toDead.hasExitTime = false;
            toDead.duration = 0f;
            toDead.canTransitionToSelf = false;
            toDead.AddCondition(AnimatorConditionMode.If, 0f, "IsDead");
        }

        private static Dictionary<string, Sprite> ImportNpcPortraits()
        {
            var result = new Dictionary<string, Sprite>();
            string[] ids =
            {
                "BaDonThoi", "TiBanhMi", "CoLinhHoa", "OngCanCau", "LinhGacDung",
                "DuocSuFenn", "ThoRenHana", "TruongLang", "BaTamDen"
            };
            foreach (string id in ids)
            {
                string path = $"Assets/Art/NPCs/{id}.png";
                TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (imp != null)
                {
                    imp.textureType = TextureImporterType.Sprite;
                    imp.spriteImportMode = SpriteImportMode.Single;
                    imp.spritePixelsPerUnit = 32f;
                    imp.filterMode = FilterMode.Point;
                    imp.textureCompression = TextureImporterCompression.Uncompressed;
                    imp.mipmapEnabled = false;
                    imp.alphaIsTransparency = true;
                    imp.SaveAndReimport();
                }
                Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sp != null) result[id] = sp;
            }
            return result;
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

        private static void BuildStageScene(
            int stageNum,
            string targetScenePath,
            DefenderDef[] defenders,
            Dictionary<string, AnimatorController> defCtrls,
            Dictionary<string, Sprite> defSprites,
            EnemyDef[] enemies,
            Dictionary<string, AnimatorController> enemyCtrls,
            Dictionary<string, Sprite> enemySprites,
            Dictionary<string, Sprite> npcSprites)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Wider Camera: 1152x640 = 36x20 tiles @ 32 PPU (exact multiple of 32!)
            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            Camera cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 640f / (2f * 32f); // 10 units
            cam.backgroundColor = new Color(0.14f, 0.24f, 0.11f, 1f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.allowMSAA = false;

            var urpCam = camGo.AddComponent<UniversalAdditionalCameraData>();
            urpCam.antialiasing = AntialiasingMode.None;

            PixelPerfectCamera ppc = camGo.AddComponent<PixelPerfectCamera>();
            ppc.assetsPPU = 32;
            ppc.refResolutionX = 1152;
            ppc.refResolutionY = 640;
            ppc.gridSnapping = PixelPerfectCamera.GridSnapping.PixelSnapping;
            camGo.AddComponent<AudioListener>();

            // Global Light 2D
            GameObject lightGo = new GameObject("Global Light 2D");
            Light2D light2D = lightGo.AddComponent<Light2D>();
            light2D.lightType = Light2D.LightType.Global;
            light2D.intensity = 1f;

            var baseMap = LoadSpritesByName(BaseChipPath);
            var grassMap = LoadSpritesByName(GrassPath);
            var waterMap = LoadSpritesByName(WaterPath);

            // Ground tiles
            Tile grassSolid = TileOf(baseMap, "BaseChip_r0_c0", "Ch1_GrassSolid");
            Tile dirtCenter = TileOf(grassMap, "Grass_r1_c5", "Ch1_DirtCenter");
            Tile dirtTop    = TileOf(grassMap, "Grass_r0_c5", "Ch1_DirtTop");
            Tile dirtBottom = TileOf(grassMap, "Grass_r2_c5", "Ch1_DirtBottom");
            Tile dirtLeft   = TileOf(grassMap, "Grass_r1_c4", "Ch1_DirtLeft");
            Tile dirtRight  = TileOf(grassMap, "Grass_r1_c7", "Ch1_DirtRight");
            Tile dirtTL     = TileOf(grassMap, "Grass_r0_c4", "Ch1_DirtTL");
            Tile dirtTR     = TileOf(grassMap, "Grass_r0_c7", "Ch1_DirtTR");
            Tile dirtBL     = TileOf(grassMap, "Grass_r2_c4", "Ch1_DirtBL");
            Tile dirtBR     = TileOf(grassMap, "Grass_r2_c7", "Ch1_DirtBR");
            Tile waterLeft  = TileOf(waterMap, "Water_r1_c5", "Ch1_WaterLeft");
            Tile waterRight = TileOf(waterMap, "Water_r1_c7", "Ch1_WaterRight");
            Tile buildSpotTile = TileOf(baseMap, "BaseChip_r36_c3", "Ch1_BuildSpotPedestal");

            GameObject gridGo = new GameObject("Grid");
            Grid grid = gridGo.AddComponent<Grid>();
            grid.cellSize = new Vector3(1f, 1f, 0f);

            Tilemap MakeLayer(string layerName, int order)
            {
                GameObject go = new GameObject(layerName);
                go.transform.SetParent(gridGo.transform, false);
                Tilemap tm = go.AddComponent<Tilemap>();
                TilemapRenderer r = go.AddComponent<TilemapRenderer>();
                r.sortingOrder = order;
                return tm;
            }

            Tilemap tmGround = MakeLayer("Tilemap_Ground", -10);
            Tilemap tmBridge = MakeLayer("Tilemap_BridgeAndSpots", -7);
            Tilemap tmDecor  = MakeLayer("Tilemap_Decor", -5);
            Tilemap tmCanopy = MakeLayer("Tilemap_TreesAndBuildings", -3);

            // 1) Continuous lush grass (-18..17, -10..9)
            for (int x = -18; x <= 17; x++)
                for (int y = -10; y <= 9; y++)
                    tmGround.SetTile(new Vector3Int(x, y, 0), grassSolid);

            // 2) Distinct Road, Rivers, Bridges, BuildSpots & Waypoints per Stage (1, 2, 3)!
            var roadCells = new HashSet<Vector2Int>();
            void MarkRoad(int x0, int x1, int y0, int y1)
            {
                for (int x = Mathf.Min(x0, x1); x <= Mathf.Max(x0, x1); x++)
                    for (int y = Mathf.Min(y0, y1); y <= Mathf.Max(y0, y1); y++)
                        roadCells.Add(new Vector2Int(x, y));
            }

            int[] riverCols;
            Vector2Int[] bridgeOrigins;
            Vector3Int[] buildSpots;
            Vector3[] waypoints;

            if (stageNum == 1)
            {
                // Stage 1: Classic W-curve across 1 river bridge
                MarkRoad(-18, -11, 3, 4);
                MarkRoad(-12, -11, -5, 4);
                MarkRoad(-12, -5, -5, -4);
                MarkRoad(-6, -5, -5, 3);
                MarkRoad(-6, 1, 2, 3);
                MarkRoad(0, 1, -6, 3);
                MarkRoad(0, 6, -6, -5);
                MarkRoad(5, 6, -6, 3);
                MarkRoad(5, 17, 2, 3);

                riverCols = new[] { 9 };
                bridgeOrigins = new[] { new Vector2Int(8, 3) };
                buildSpots = new[]
                {
                    new Vector3Int(-10, 0, 0), new Vector3Int(-3, -3, 0), new Vector3Int(3, 0, 0), new Vector3Int(7, 5, 0),
                    new Vector3Int(-9, -7, 0), new Vector3Int(-3, 5, 0), new Vector3Int(3, -8, 0), new Vector3Int(12, 0, 0)
                };
                waypoints = new[]
                {
                    new Vector3(-17.5f, 3.5f, 0f), new Vector3(-11.5f, 3.5f, 0f), new Vector3(-11.5f, -4.5f, 0f),
                    new Vector3(-5.5f, -4.5f, 0f), new Vector3(-5.5f, 2.5f, 0f),  new Vector3(0.5f, 2.5f, 0f),
                    new Vector3(0.5f, -5.5f, 0f),  new Vector3(5.5f, -5.5f, 0f),  new Vector3(5.5f, 2.5f, 0f),
                    new Vector3(16.0f, 2.5f, 0f)
                };
            }
            else if (stageNum == 2)
            {
                // Stage 2: Enter bottom-left, spiral up around central grove, cross central river bridge to top-right
                MarkRoad(-18, -8, -5, -4);
                MarkRoad(-9, -8, -5, 5);
                MarkRoad(-9, 3, 4, 5);
                MarkRoad(2, 3, -5, 5);
                MarkRoad(2, 12, -5, -4);
                MarkRoad(11, 12, -5, 4);
                MarkRoad(11, 17, 3, 4);

                riverCols = new[] { -2 };
                bridgeOrigins = new[] { new Vector2Int(-3, 5) };
                buildSpots = new[]
                {
                    new Vector3Int(-11, -2, 0), new Vector3Int(-6, 1, 0), new Vector3Int(0, 1, 0), new Vector3Int(5, 1, 0),
                    new Vector3Int(5, -2, 0),   new Vector3Int(8, -2, 0), new Vector3Int(9, 2, 0), new Vector3Int(14, 1, 0)
                };
                waypoints = new[]
                {
                    new Vector3(-17.5f, -4.5f, 0f), new Vector3(-8.5f, -4.5f, 0f), new Vector3(-8.5f, 4.5f, 0f),
                    new Vector3(2.5f, 4.5f, 0f),    new Vector3(2.5f, -4.5f, 0f),  new Vector3(11.5f, -4.5f, 0f),
                    new Vector3(11.5f, 3.5f, 0f),   new Vector3(16.0f, 3.5f, 0f)
                };
            }
            else
            {
                // Stage 3: Twin-River Grand Gauntlet (crosses TWO wooden bridges + 9 build spots!)
                MarkRoad(-18, -12, 4, 5);
                MarkRoad(-13, -12, -6, 5);
                MarkRoad(-13, -2, -6, -5);
                MarkRoad(-3, -2, -6, 4);
                MarkRoad(-3, 7, 3, 4);
                MarkRoad(6, 7, -6, 4);
                MarkRoad(6, 17, -6, -5);

                riverCols = new[] { -8, 10 };
                bridgeOrigins = new[] { new Vector2Int(-9, -4), new Vector2Int(9, -4) };
                buildSpots = new[]
                {
                    new Vector3Int(-15, 1, 0), new Vector3Int(-10, 1, 0), new Vector3Int(-5, -2, 0),
                    new Vector3Int(0, 0, 0),   new Vector3Int(3, 0, 0),   new Vector3Int(3, 6, 0),
                    new Vector3Int(4, -3, 0),  new Vector3Int(13, -3, 0), new Vector3Int(13, -8, 0)
                };
                waypoints = new[]
                {
                    new Vector3(-17.5f, 4.5f, 0f), new Vector3(-12.5f, 4.5f, 0f), new Vector3(-12.5f, -5.5f, 0f),
                    new Vector3(-2.5f, -5.5f, 0f), new Vector3(-2.5f, 3.5f, 0f),  new Vector3(6.5f, 3.5f, 0f),
                    new Vector3(6.5f, -5.5f, 0f),  new Vector3(16.0f, -5.5f, 0f)
                };
            }

            foreach (var p in roadCells)
            {
                bool n = roadCells.Contains(new Vector2Int(p.x, p.y + 1)) || p.y == 9;
                bool s = roadCells.Contains(new Vector2Int(p.x, p.y - 1)) || p.y == -10;
                bool w = roadCells.Contains(new Vector2Int(p.x - 1, p.y)) || p.x == -18;
                bool e = roadCells.Contains(new Vector2Int(p.x + 1, p.y)) || p.x == 17;

                Tile t = dirtCenter;
                if (!n && !w) t = dirtTL;
                else if (!n && !e) t = dirtTR;
                else if (!s && !w) t = dirtBL;
                else if (!s && !e) t = dirtBR;
                else if (!n) t = dirtTop;
                else if (!s) t = dirtBottom;
                else if (!w) t = dirtLeft;
                else if (!e) t = dirtRight;

                tmGround.SetTile(new Vector3Int(p.x, p.y, 0), t);
            }

            // 3) Paint rivers & wooden rope bridges
            var occupied = new HashSet<Vector2Int>(roadCells);
            foreach (int rx in riverCols)
            {
                for (int y = -10; y <= 9; y++)
                {
                    tmGround.SetTile(new Vector3Int(rx, y, 0), waterLeft);
                    tmGround.SetTile(new Vector3Int(rx + 1, y, 0), waterRight);
                    occupied.Add(new Vector2Int(rx, y));
                    occupied.Add(new Vector2Int(rx + 1, y));
                }
            }

            foreach (var bo in bridgeOrigins)
            {
                for (int dy = 0; dy < 3; dy++)
                {
                    for (int dx = 0; dx < 3; dx++)
                    {
                        Tile bt = TileOf(baseMap, $"BaseChip_r{33 + dy}_c{dx}", $"Ch1_Bridge_{dy}_{dx}");
                        tmBridge.SetTile(new Vector3Int(bo.x + dx, bo.y - dy, 0), bt);
                        occupied.Add(new Vector2Int(bo.x + dx, bo.y - dy));
                    }
                }
            }

            // 4) Paint fixed build spot stone pedestals
            foreach (var spot in buildSpots)
            {
                tmBridge.SetTile(spot, buildSpotTile);
                occupied.Add(new Vector2Int(spot.x, spot.y));
            }

            // Helper to stamp 2x2 trees safely
            void PlaceTree(int x, int y, int colStart)
            {
                tmCanopy.SetTile(new Vector3Int(x, y + 1, 0), TileOf(baseMap, $"BaseChip_r1_c{colStart}", $"Ch1_Tree_{colStart}_TL"));
                tmCanopy.SetTile(new Vector3Int(x + 1, y + 1, 0), TileOf(baseMap, $"BaseChip_r1_c{colStart + 1}", $"Ch1_Tree_{colStart}_TR"));
                tmCanopy.SetTile(new Vector3Int(x, y, 0), TileOf(baseMap, $"BaseChip_r2_c{colStart}", $"Ch1_Tree_{colStart}_BL"));
                tmCanopy.SetTile(new Vector3Int(x + 1, y, 0), TileOf(baseMap, $"BaseChip_r2_c{colStart + 1}", $"Ch1_Tree_{colStart}_BR"));
                occupied.Add(new Vector2Int(x, y));
                occupied.Add(new Vector2Int(x + 1, y));
                occupied.Add(new Vector2Int(x, y + 1));
                occupied.Add(new Vector2Int(x + 1, y + 1));
            }

            // 6) Curated Landmarks (only placed if cells are unoccupied so all 3 stage layouts stay clean!)
            if (stageNum == 1)
            {
                Tile fenceH = TileOf(baseMap, "BaseChip_r22_c5", "Ch1_FenceH");
                Tile fencePost = TileOf(baseMap, "BaseChip_r22_c4", "Ch1_FencePost");
                for (int x = -16; x <= -13; x++)
                {
                    tmDecor.SetTile(new Vector3Int(x, 5, 0), x == -16 || x == -13 ? fencePost : fenceH);
                    occupied.Add(new Vector2Int(x, 5));
                }
                for (int x = 11; x <= 16; x++)
                {
                    tmDecor.SetTile(new Vector3Int(x, 4, 0), x == 11 || x == 16 ? fencePost : fenceH);
                    occupied.Add(new Vector2Int(x, 4));
                    tmDecor.SetTile(new Vector3Int(x, 1, 0), x == 11 || x == 16 ? fencePost : fenceH);
                    occupied.Add(new Vector2Int(x, 1));
                }

                tmBridge.SetTile(new Vector3Int(-16, -3, 0), TileOf(baseMap, "BaseChip_r19_c0", "Ch1_SoilTL"));
                tmBridge.SetTile(new Vector3Int(-15, -3, 0), TileOf(baseMap, "BaseChip_r19_c1", "Ch1_SoilTM"));
                tmBridge.SetTile(new Vector3Int(-14, -3, 0), TileOf(baseMap, "BaseChip_r19_c2", "Ch1_SoilTR"));
                tmBridge.SetTile(new Vector3Int(-16, -4, 0), TileOf(baseMap, "BaseChip_r21_c0", "Ch1_SoilBL"));
                tmBridge.SetTile(new Vector3Int(-15, -4, 0), TileOf(baseMap, "BaseChip_r21_c1", "Ch1_SoilBM"));
                tmBridge.SetTile(new Vector3Int(-14, -4, 0), TileOf(baseMap, "BaseChip_r21_c2", "Ch1_SoilBR"));
                tmDecor.SetTile(new Vector3Int(-17, -2, 0), TileOf(baseMap, "BaseChip_r19_c3", "Ch1_ScarecrowT"));
                tmDecor.SetTile(new Vector3Int(-17, -3, 0), TileOf(baseMap, "BaseChip_r20_c3", "Ch1_ScarecrowB"));
                tmDecor.SetTile(new Vector3Int(-16, -4, 0), TileOf(baseMap, "BaseChip_r20_c6", "Ch1_Pumpkin"));
                tmDecor.SetTile(new Vector3Int(-15, -4, 0), TileOf(baseMap, "BaseChip_r20_c6", "Ch1_Pumpkin"));
                tmDecor.SetTile(new Vector3Int(-14, -3, 0), TileOf(baseMap, "BaseChip_r20_c5", "Ch1_Wheat"));
                tmDecor.SetTile(new Vector3Int(-15, -3, 0), TileOf(baseMap, "BaseChip_r20_c5", "Ch1_Wheat"));
                for (int x = -17; x <= -14; x++)
                    for (int y = -4; y <= -2; y++)
                        occupied.Add(new Vector2Int(x, y));

                tmDecor.SetTile(new Vector3Int(-10, 4, 0), TileOf(baseMap, "BaseChip_r29_c5", "Ch1_SignBot"));
                tmDecor.SetTile(new Vector3Int(-10, 5, 0), TileOf(baseMap, "BaseChip_r28_c5", "Ch1_SignTop"));
                occupied.Add(new Vector2Int(-10, 4)); occupied.Add(new Vector2Int(-10, 5));

                tmDecor.SetTile(new Vector3Int(12, -3, 0), TileOf(baseMap, "BaseChip_r28_c2", "Ch1_Well"));
                occupied.Add(new Vector2Int(12, -3));

                tmDecor.SetTile(new Vector3Int(12, 6, 0), TileOf(baseMap, "BaseChip_r28_c6", "Ch1_BoardTL"));
                tmDecor.SetTile(new Vector3Int(13, 6, 0), TileOf(baseMap, "BaseChip_r28_c7", "Ch1_BoardTR"));
                tmDecor.SetTile(new Vector3Int(12, 5, 0), TileOf(baseMap, "BaseChip_r29_c6", "Ch1_BoardBL"));
                tmDecor.SetTile(new Vector3Int(13, 5, 0), TileOf(baseMap, "BaseChip_r29_c7", "Ch1_BoardBR"));
                occupied.Add(new Vector2Int(12, 6)); occupied.Add(new Vector2Int(13, 6));
                occupied.Add(new Vector2Int(12, 5)); occupied.Add(new Vector2Int(13, 5));

                tmDecor.SetTile(new Vector3Int(-9, 5, 0), TileOf(baseMap, "BaseChip_r5_c6", "Ch1_LogL"));
                tmDecor.SetTile(new Vector3Int(-8, 5, 0), TileOf(baseMap, "BaseChip_r5_c7", "Ch1_LogR"));
                occupied.Add(new Vector2Int(-9, 5)); occupied.Add(new Vector2Int(-8, 5));
            }

            // 7) Dense Forest Fill: place 2x2 trees in every open 2x2 grass pocket (not directly overlapping build spots)
            bool CanPlaceTree(int x, int y)
            {
                if (x < -18 || x + 1 > 17 || y < -10 || y + 1 > 9) return false;
                for (int dx = 0; dx <= 1; dx++)
                    for (int dy = 0; dy <= 1; dy++)
                        if (occupied.Contains(new Vector2Int(x + dx, y + dy))) return false;
                return true;
            }

            int[] treeCols = { 0, 2, 4 };
            // First frame the top & bottom borders with lush trees
            for (int y = 7; y >= -10; y -= 2)
            {
                for (int x = -18; x <= 16; x += 2)
                {
                    if (CanPlaceTree(x, y))
                    {
                        int col = treeCols[Mathf.Abs(x * 3 + y * 5) % treeCols.Length];
                        PlaceTree(x, y, col);
                    }
                }
            }
            // Second pass shifted by 1 to catch any remaining 2x2 pockets
            for (int y = 6; y >= -10; y--)
            {
                for (int x = -18; x <= 16; x++)
                {
                    if (CanPlaceTree(x, y))
                    {
                        int col = treeCols[Mathf.Abs(x * 7 + y * 11) % treeCols.Length];
                        PlaceTree(x, y, col);
                    }
                }
            }

            // 8) Dense Small Props Fill: fill remaining open grass tiles with bushes, rocks, flowers, mushrooms, tufts
            // Leave only ~12 open breathing grass tiles across the whole 36x20 map!
            Tile[] smallProps =
            {
                TileOf(baseMap, "BaseChip_r5_c0", "Ch1_Bush1"),
                TileOf(baseMap, "BaseChip_r5_c1", "Ch1_Bush2"),
                TileOf(baseMap, "BaseChip_r5_c2", "Ch1_Bush3"),
                TileOf(baseMap, "BaseChip_r6_c0", "Ch1_Tuft1"),
                TileOf(baseMap, "BaseChip_r6_c1", "Ch1_Tuft2"),
                TileOf(baseMap, "BaseChip_r6_c4", "Ch1_Flower1"),
                TileOf(baseMap, "BaseChip_r6_c5", "Ch1_Flower2"),
                TileOf(baseMap, "BaseChip_r6_c6", "Ch1_Flower3"),
                TileOf(baseMap, "BaseChip_r6_c7", "Ch1_Flower4"),
                TileOf(baseMap, "BaseChip_r7_c0", "Ch1_Mush1"),
                TileOf(baseMap, "BaseChip_r7_c1", "Ch1_Mush2"),
                TileOf(baseMap, "BaseChip_r8_c0", "Ch1_Rock1"),
                TileOf(baseMap, "BaseChip_r8_c1", "Ch1_Rock2"),
                TileOf(baseMap, "BaseChip_r5_c5", "Ch1_Stump"),
                TileOf(baseMap, "BaseChip_r21_c7", "Ch1_Berry")
            };

            var openGrass = new List<Vector2Int>();
            for (int x = -18; x <= 17; x++)
                for (int y = -10; y <= 9; y++)
                {
                    var p = new Vector2Int(x, y);
                    if (!occupied.Contains(p)) openGrass.Add(p);
                }

            int leaveEmptyCount = 12;
            int stepSkip = Mathf.Max(1, openGrass.Count / Mathf.Max(1, leaveEmptyCount));
            int leftEmpty = 0;

            for (int i = 0; i < openGrass.Count; i++)
            {
                Vector2Int p = openGrass[i];
                if (leftEmpty < leaveEmptyCount && (i % stepSkip == 0))
                {
                    leftEmpty++;
                    continue;
                }
                int idx = Mathf.Abs(p.x * 13 + p.y * 29 + i * 7) % smallProps.Length;
                tmDecor.SetTile(new Vector3Int(p.x, p.y, 0), smallProps[idx]);
                occupied.Add(p);
            }

            // 9) Wire Audio Manager (CC0 BGM + 7 Retro SFX)
            GameObject audioGo = new GameObject("TDAudioManager");
            TDAudioManager audioMgr = audioGo.AddComponent<TDAudioManager>();
            audioMgr.bgmClip     = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/BGM/Chapter1_BGM.ogg");
            audioMgr.sfxSlash    = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/SFX_Slash.wav");
            audioMgr.sfxFireball = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/SFX_Fireball.wav");
            audioMgr.sfxSlam     = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/SFX_Slam.wav");
            audioMgr.sfxClaw     = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/SFX_Claw.wav");
            audioMgr.sfxDeath    = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/SFX_Death.wav");
            audioMgr.sfxBuild    = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/SFX_Build.wav");
            audioMgr.sfxVictory  = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/SFX_Victory.wav");

            // 10) Wire Playable TDGameManager + 8 Interactive BuildSpots + Balanced Defender/Enemy Catalogs
            Sprite[] fireballFrames   = LoadVfxFrames("Assets/Art/VFX/VFX_Fireball.png", 18);
            Sprite[] hitSparkFrames   = LoadVfxFrames("Assets/Art/VFX/VFX_HitSpark.png", 9);
            Sprite[] swordSlashFrames = LoadVfxFrames("Assets/Art/VFX/VFX_SwordSlash.png", 12);
            Sprite[] clawSwipeFrames  = LoadVfxFrames("Assets/Art/VFX/VFX_ClawSwipe.png", 15);
            Sprite[] groundSlamFrames = LoadVfxFrames("Assets/Art/VFX/VFX_GroundSlam.png", 49);
            Sprite shadowSprite       = AssetDatabase.LoadAssetAtPath<Sprite>(ShadowPath);

            GameObject spotsRoot = new GameObject("BuildSpots");
            TDBuildSpot[] spotComponents = new TDBuildSpot[buildSpots.Length];
            for (int i = 0; i < buildSpots.Length; i++)
            {
                GameObject spotGo = new GameObject($"BuildSpot_{i + 1}");
                spotGo.transform.SetParent(spotsRoot.transform, false);
                spotGo.transform.position = new Vector3(buildSpots[i].x + 0.5f, buildSpots[i].y + 0.5f, 0f);
                BoxCollider2D col = spotGo.AddComponent<BoxCollider2D>();
                col.size = new Vector2(1.1f, 1.1f);
                spotComponents[i] = spotGo.AddComponent<TDBuildSpot>();
            }

            GameObject gmGo = new GameObject("TDGameManager");
            TDGameManager gm = gmGo.AddComponent<TDGameManager>();
            gm.stageNumber = stageNum;
            gm.startingGold = 180;
            gm.startingBaseHp = 20;
            gm.waypoints = waypoints;
            gm.buildSpots = spotComponents;

            gm.defenders = new[]
            {
                new DefenderBlueprint
                {
                    id = "Ren", displayName = "Ren", roleDesc = "", cost = 60,
                    attackStyle = AttackStyle.Projectile, canHitAir = true, range = 4.2f, cooldown = 0.85f, damage = 4,
                    projectileSpeed = 10.5f, hitVfxScale = 0.85f, hitVfxFps = 20f,
                    animatorController = defCtrls["Ren"], defaultSprite = defSprites["Ren"],
                    shadowSprite = shadowSprite, projectileFrames = swordSlashFrames, hitVfxFrames = hitSparkFrames
                },
                new DefenderBlueprint
                {
                    id = "Bram", displayName = "Bram", roleDesc = "", cost = 80,
                    attackStyle = AttackStyle.AoeAroundSelf, canHitAir = false, range = 3.2f, cooldown = 1.25f, damage = 3,
                    hitVfxScale = 1.15f, hitVfxFps = 36f,
                    animatorController = defCtrls["Bram"], defaultSprite = defSprites["Bram"],
                    shadowSprite = shadowSprite, hitVfxFrames = groundSlamFrames
                },
                new DefenderBlueprint
                {
                    id = "Mira", displayName = "Mira", roleDesc = "", cost = 90,
                    attackStyle = AttackStyle.Projectile, canHitAir = true, range = 4.8f, cooldown = 1.10f, damage = 7,
                    projectileSpeed = 8.0f, hitVfxScale = 0.9f, hitVfxFps = 20f,
                    animatorController = defCtrls["Mira"], defaultSprite = defSprites["Mira"],
                    shadowSprite = shadowSprite, projectileFrames = fireballFrames, hitVfxFrames = hitSparkFrames
                },
                new DefenderBlueprint
                {
                    id = "Oru", displayName = "Oru", roleDesc = "", cost = 70,
                    attackStyle = AttackStyle.MeleeHit, canHitAir = false, range = 3.2f, cooldown = 0.50f, damage = 3,
                    hitVfxScale = 0.85f, hitVfxFps = 22f,
                    animatorController = defCtrls["Oru"], defaultSprite = defSprites["Oru"],
                    shadowSprite = shadowSprite, hitVfxFrames = clawSwipeFrames
                }
            };

            gm.enemies = new[]
            {
                new EnemyBlueprint { id = "Goblin",      displayName = "Goblin",        maxHp = 10,  moveSpeed = 2.5f,  goldReward = 12, baseDamage = 1, scale = 0.55f, sortingOrder = 11, animatorController = enemyCtrls["Goblin"],      defaultSprite = enemySprites["Goblin"] },
                new EnemyBlueprint { id = "Skeleton",    displayName = "Skeleton",      maxHp = 18,  moveSpeed = 1.9f,  goldReward = 16, baseDamage = 1, scale = 1.00f, sortingOrder = 12, canStunDefenders = true, rangedRange = 3.2f, rangedCooldown = 4.5f, stunDuration = 1.2f, animatorController = enemyCtrls["Skeleton"],    defaultSprite = enemySprites["Skeleton"] },
                new EnemyBlueprint { id = "Zombie",      displayName = "Zombie",        maxHp = 32,  moveSpeed = 1.3f,  goldReward = 20, baseDamage = 2, scale = 1.00f, sortingOrder = 13, animatorController = enemyCtrls["Zombie"],      defaultSprite = enemySprites["Zombie"] },
                new EnemyBlueprint { id = "MiniBat",     displayName = "Dơi Con",       maxHp = 8,   moveSpeed = 3.0f,  goldReward = 8,  baseDamage = 1, scale = 0.90f, sortingOrder = 16, isFlying = true, shadowSprite = shadowSprite, animatorController = enemyCtrls["MiniBat"],     defaultSprite = enemySprites["MiniBat"] },
                new EnemyBlueprint { id = "Bat",         displayName = "Dơi Quỷ",       maxHp = 20,  moveSpeed = 2.3f,  goldReward = 22, baseDamage = 2, scale = 1.00f, sortingOrder = 17, isFlying = true, shadowSprite = shadowSprite, animatorController = enemyCtrls["Bat"],         defaultSprite = enemySprites["Bat"] },
                new EnemyBlueprint { id = "Mosquito",    displayName = "Muỗi Khổng Lồ", maxHp = 14,  moveSpeed = 2.6f,  goldReward = 15, baseDamage = 1, scale = 1.00f, sortingOrder = 17, isFlying = true, shadowSprite = shadowSprite, animatorController = enemyCtrls["Mosquito"],    defaultSprite = enemySprites["Mosquito"] },
                new EnemyBlueprint { id = "Eyeball",     displayName = "Nhãn Cầu Bay",  maxHp = 42,  moveSpeed = 1.5f,  goldReward = 35, baseDamage = 2, scale = 1.15f, sortingOrder = 18, isFlying = true, shadowSprite = shadowSprite, animatorController = enemyCtrls["Eyeball"],     defaultSprite = enemySprites["Eyeball"] },
                new EnemyBlueprint { id = "LizardDemon", displayName = "Lizard Demon",  maxHp = 55,  moveSpeed = 1.55f, goldReward = 38, baseDamage = 3, scale = 1.50f, sortingOrder = 14, isFlying = false, animatorController = enemyCtrls["LizardDemon"], defaultSprite = enemySprites["LizardDemon"] },
                new EnemyBlueprint { id = "Orc",         displayName = "Boss Orc",      maxHp = 110, moveSpeed = 1.1f,  goldReward = 70, baseDamage = 5, scale = 2.00f, sortingOrder = 15, animatorController = enemyCtrls["Orc"],         defaultSprite = enemySprites["Orc"] }
            };

            // Wire 9 NPC Support Skills Manager
            GameObject supGo = new GameObject("TDSupportManager");
            TDSupportManager sup = supGo.AddComponent<TDSupportManager>();
            sup.shadowSprite = shadowSprite;
            sup.aoeVfxFrames = groundSlamFrames;
            sup.sparkVfxFrames = hitSparkFrames;
            var npcAssetList = new List<NpcSupportAsset>();
            foreach (var kv in npcSprites) npcAssetList.Add(new NpcSupportAsset { id = kv.Key, portrait = kv.Value });
            sup.npcAssets = npcAssetList.ToArray();

            EditorSceneManager.SaveScene(scene, targetScenePath);
        }

        private static void BuildMainMenuScene(
            Dictionary<string, Sprite> defenderSprites,
            Dictionary<string, Sprite> enemySprites,
            Dictionary<string, Sprite> npcSprites)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            Camera cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 10f;
            cam.backgroundColor = new Color(0.08f, 0.11f, 0.12f, 1f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.allowMSAA = false;
            var urpCam = camGo.AddComponent<UniversalAdditionalCameraData>();
            urpCam.antialiasing = AntialiasingMode.None;
            camGo.AddComponent<AudioListener>();

            string bgPath = "Assets/Art/UI/MainMenu_BG.png";
            TextureImporter bgImp = AssetImporter.GetAtPath(bgPath) as TextureImporter;
            if (bgImp != null)
            {
                bgImp.textureType = TextureImporterType.Default;
                bgImp.filterMode = FilterMode.Point;
                bgImp.textureCompression = TextureImporterCompression.Uncompressed;
                bgImp.mipmapEnabled = false;
                bgImp.npotScale = TextureImporterNPOTScale.None;
                bgImp.SaveAndReimport();
            }

            GameObject menuGo = new GameObject("MainMenuUI");
            MainMenuUI menuUI = menuGo.AddComponent<MainMenuUI>();
            menuUI.backgroundTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(bgPath);

            var codexList = new List<CodexSpriteEntry>();
            foreach (var kv in defenderSprites) codexList.Add(new CodexSpriteEntry { id = kv.Key, sprite = kv.Value });
            foreach (var kv in enemySprites) codexList.Add(new CodexSpriteEntry { id = kv.Key, sprite = kv.Value });
            foreach (var kv in npcSprites) codexList.Add(new CodexSpriteEntry { id = kv.Key, sprite = kv.Value });
            menuUI.codexSprites = codexList.ToArray();

            GameObject audioGo = new GameObject("MenuMusic");
            AudioSource src = audioGo.AddComponent<AudioSource>();
            src.clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/BGM/Chapter1_BGM.ogg");
            src.loop = true;
            src.volume = 0.25f;
            src.playOnAwake = true;

            EditorSceneManager.SaveScene(scene, "Assets/Scenes/MainMenu.unity");
        }
    }
}
