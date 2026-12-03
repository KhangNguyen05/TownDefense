using System.Collections.Generic;
using System.Linq;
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
    public static class VerticalSliceSetup
    {
        private const string RenAttackPath = "Assets/Art/Defenders/Ren/Ren_Attack_East.png";
        private const string RenIdlePath = "Assets/Art/Defenders/Ren/Ren_Idle_4Dir.png";
        private const string ShadowPath = "Assets/Art/Defenders/UnitShadow.png";
        private const string LizardWalkPath = "Assets/Art/Enemies/LizardDemon/LizardDemon_Walk.png";
        private const string LizardDeathPath = "Assets/Art/Enemies/LizardDemon/LizardDemon_Death.png";
        private const string BaseChipPath = "Assets/Art/Tilesets/Pipoya/BaseChip_pipo.png";
        private const string ScenePath = "Assets/Scenes/VerticalSlice_Test.unity";

        [MenuItem("TowerDefense/Rebuild Vertical Slice")]
        public static void BuildAll()
        {
            ConfigureAndSliceSprites();
            BuildAnimationsAndControllers(out AnimatorController renCtrl, out AnimatorController lizardCtrl);
            BuildScene(renCtrl, lizardCtrl);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[VerticalSliceSetup] Vertical slice built successfully: " + ScenePath);
        }

        private static void ConfigureAndSliceSprites()
        {
            // Single sprite: shadow
            ConfigureSinglePixelSprite(ShadowPath, 32f, new Vector2(0.5f, 0.5f));

            // Ren Attack East: 7 frames of 68x68, foot pivot (0.5, 0.22)
            SliceGrid(RenAttackPath, 68, 68, 7, 1, 32f, new Vector2(0.5f, 0.22f),
                (col, row) => $"Ren_Attack_East_{col}");

            // Ren Idle 4Dir: 4 frames of 68x68 (South, East, North, West), foot pivot (0.5, 0.22)
            string[] renDirs = { "South", "East", "North", "West" };
            SliceGrid(RenIdlePath, 68, 68, 4, 1, 32f, new Vector2(0.5f, 0.22f),
                (col, row) => $"Ren_Idle_{renDirs[col]}");

            // Lizard Demon Walk: 832x256, 64x64 cells, top-to-bottom rows = North, West, South, East; 9 frames per row
            string[] lpcDirs = { "North", "West", "South", "East" };
            SliceGrid(LizardWalkPath, 64, 64, 9, 4, 32f, new Vector2(0.5f, 0.14f),
                (col, row) => $"LizardDemon_Walk_{lpcDirs[row]}_{col}");

            // Lizard Demon Death (hurt.png): 832x64, 64x64 cells, 6 frames
            SliceGrid(LizardDeathPath, 64, 64, 6, 1, 32f, new Vector2(0.5f, 0.14f),
                (col, row) => $"LizardDemon_Death_{col}");

            // Pipoya BaseChip: slice top 8x8 tiles (256x256) at 32x32, pivot center
            SliceGrid(BaseChipPath, 32, 32, 8, 8, 32f, new Vector2(0.5f, 0.5f),
                (col, row) => $"BaseChip_r{row}_c{col}");
        }

        private static void ConfigureSinglePixelSprite(string assetPath, float ppu, Vector2 pivot)
        {
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) return;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = ppu;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;

            TextureImporterSettings settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = pivot;
            importer.SetTextureSettings(settings);

            importer.SaveAndReimport();
        }

        private static void SliceGrid(
            string assetPath,
            int cellWidth,
            int cellHeight,
            int cols,
            int rows,
            float ppu,
            Vector2 pivot,
            System.Func<int, int, string> nameFunc)
        {
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
            {
                Debug.LogError("[VerticalSliceSetup] TextureImporter not found: " + assetPath);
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
            if (nameFileIdProvider != null)
            {
                nameFileIdProvider.SetNameFileIdPairs(pairs);
            }

            dataProvider.Apply();
            importer.SaveAndReimport();
        }

        private static Dictionary<string, Sprite> LoadSpritesByName(string assetPath)
        {
            return AssetDatabase.LoadAllAssetsAtPath(assetPath)
                .OfType<Sprite>()
                .ToDictionary(s => s.name, s => s);
        }

        private static AnimationClip CreateSpriteClip(
            string clipPath,
            Sprite[] frames,
            float fps,
            bool loop,
            AnimationEvent[] events = null)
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
                keys[i] = new ObjectReferenceKeyframe
                {
                    time = i / fps,
                    value = frames[i]
                };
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

        private static void BuildAnimationsAndControllers(
            out AnimatorController renCtrl,
            out AnimatorController lizardCtrl)
        {
            var renIdleSprites = LoadSpritesByName(RenIdlePath);
            var renAtkSprites = LoadSpritesByName(RenAttackPath);

            AnimationClip renIdleClip = CreateSpriteClip(
                "Assets/Animations/Ren/Ren_Idle_East.anim",
                new[] { renIdleSprites["Ren_Idle_East"] },
                6f,
                true);

            Sprite[] renAtkFrames = Enumerable.Range(0, 7)
                .Select(i => renAtkSprites[$"Ren_Attack_East_{i}"])
                .ToArray();

            // Place Animation Event on Frame 3 (0-indexed = F4, peak forward slash)
            AnimationEvent hitEvent = new AnimationEvent
            {
                functionName = "OnAttackHitFrame",
                time = 3f / 12f
            };

            AnimationClip renAtkClip = CreateSpriteClip(
                "Assets/Animations/Ren/Ren_Attack_East.anim",
                renAtkFrames,
                12f,
                false,
                new[] { hitEvent });

            string renCtrlPath = "Assets/Animations/Ren/Ren_Controller.controller";
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(renCtrlPath) != null)
            {
                AssetDatabase.DeleteAsset(renCtrlPath);
            }

            renCtrl = AnimatorController.CreateAnimatorControllerAtPath(renCtrlPath);
            renCtrl.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
            var renSm = renCtrl.layers[0].stateMachine;
            var renIdleState = renSm.AddState("Idle");
            renIdleState.motion = renIdleClip;
            renSm.defaultState = renIdleState;

            var renAtkState = renSm.AddState("Attack");
            renAtkState.motion = renAtkClip;

            var toAtk = renIdleState.AddTransition(renAtkState);
            toAtk.hasExitTime = false;
            toAtk.duration = 0f;
            toAtk.AddCondition(AnimatorConditionMode.If, 0f, "Attack");

            var backIdle = renAtkState.AddTransition(renIdleState);
            backIdle.hasExitTime = true;
            backIdle.exitTime = 0.95f;
            backIdle.duration = 0f;

            // Lizard Demon Animations
            var lizardWalkSprites = LoadSpritesByName(LizardWalkPath);
            var lizardDeathSprites = LoadSpritesByName(LizardDeathPath);

            AnimationClip MakeWalkClip(string dir)
            {
                Sprite[] frames = Enumerable.Range(1, 8)
                    .Select(i => lizardWalkSprites[$"LizardDemon_Walk_{dir}_{i}"])
                    .ToArray();
                return CreateSpriteClip($"Assets/Animations/LizardDemon/LizardDemon_Walk_{dir}.anim", frames, 10f, true);
            }

            AnimationClip walkNorth = MakeWalkClip("North");
            AnimationClip walkWest = MakeWalkClip("West");
            AnimationClip walkSouth = MakeWalkClip("South");
            AnimationClip walkEast = MakeWalkClip("East");

            Sprite[] deathFrames = Enumerable.Range(0, 6)
                .Select(i => lizardDeathSprites[$"LizardDemon_Death_{i}"])
                .ToArray();
            AnimationClip deathClip = CreateSpriteClip(
                "Assets/Animations/LizardDemon/LizardDemon_Death.anim",
                deathFrames,
                10f,
                false);

            string lizardCtrlPath = "Assets/Animations/LizardDemon/LizardDemon_Controller.controller";
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(lizardCtrlPath) != null)
            {
                AssetDatabase.DeleteAsset(lizardCtrlPath);
            }

            lizardCtrl = AnimatorController.CreateAnimatorControllerAtPath(lizardCtrlPath);
            lizardCtrl.AddParameter("MoveX", AnimatorControllerParameterType.Float);
            lizardCtrl.AddParameter("MoveY", AnimatorControllerParameterType.Float);
            lizardCtrl.AddParameter("IsDead", AnimatorControllerParameterType.Bool);

            var lizSm = lizardCtrl.layers[0].stateMachine;
            var stEast = lizSm.AddState("Walk_East");
            stEast.motion = walkEast;
            var stWest = lizSm.AddState("Walk_West");
            stWest.motion = walkWest;
            var stNorth = lizSm.AddState("Walk_North");
            stNorth.motion = walkNorth;
            var stSouth = lizSm.AddState("Walk_South");
            stSouth.motion = walkSouth;
            var stDead = lizSm.AddState("Death");
            stDead.motion = deathClip;
            lizSm.defaultState = stEast;

            void AddAnyWalk(AnimatorState target, string param, AnimatorConditionMode mode, float threshold)
            {
                var tr = lizSm.AddAnyStateTransition(target);
                tr.hasExitTime = false;
                tr.duration = 0f;
                tr.canTransitionToSelf = false;
                tr.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsDead");
                tr.AddCondition(mode, threshold, param);
            }

            AddAnyWalk(stEast, "MoveX", AnimatorConditionMode.Greater, 0.5f);
            AddAnyWalk(stWest, "MoveX", AnimatorConditionMode.Less, -0.5f);
            AddAnyWalk(stNorth, "MoveY", AnimatorConditionMode.Greater, 0.5f);
            AddAnyWalk(stSouth, "MoveY", AnimatorConditionMode.Less, -0.5f);

            var toDead = lizSm.AddAnyStateTransition(stDead);
            toDead.hasExitTime = false;
            toDead.duration = 0f;
            toDead.canTransitionToSelf = false;
            toDead.AddCondition(AnimatorConditionMode.If, 0f, "IsDead");
        }

        private static Tile CreateTileAsset(string name, Sprite sprite)
        {
            string path = $"Assets/Tiles/Pipoya/{name}.asset";
            Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
            if (tile == null)
            {
                tile = ScriptableObject.CreateInstance<Tile>();
                AssetDatabase.CreateAsset(tile, path);
            }

            tile.sprite = sprite;
            tile.color = Color.white;
            EditorUtility.SetDirty(tile);
            return tile;
        }

        private static void BuildScene(AnimatorController renCtrl, AnimatorController lizardCtrl)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 1. Main Camera with URP PixelPerfectCamera (960x544 = 30x17 tiles @ 32 PPU)
            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.position = new Vector3(0f, 0f, -10f);

            Camera cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 544f / (2f * 32f); // 8.5 units
            cam.backgroundColor = new Color(0.18f, 0.28f, 0.14f, 1f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.allowMSAA = false;

            var urpCamData = camGo.AddComponent<UniversalAdditionalCameraData>();
            urpCamData.antialiasing = AntialiasingMode.None;

            PixelPerfectCamera ppc = camGo.AddComponent<PixelPerfectCamera>();
            ppc.assetsPPU = 32;
            ppc.refResolutionX = 960;
            ppc.refResolutionY = 544;
            ppc.gridSnapping = PixelPerfectCamera.GridSnapping.PixelSnapping;

            camGo.AddComponent<AudioListener>();

            // 2. Global 2D Light (URP 2D renders black without a Light2D if Sprite-Lit is used; safe to include)
            GameObject lightGo = new GameObject("Global Light 2D");
            Light2D light2D = lightGo.AddComponent<Light2D>();
            light2D.lightType = Light2D.LightType.Global;
            light2D.intensity = 1f;

            // 3. Grid + Tilemaps (Pipoya 32x32)
            var baseSprites = LoadSpritesByName(BaseChipPath);
            Tile grassTile = CreateTileAsset("Tile_Grass", baseSprites["BaseChip_r0_c0"]);
            Tile grassAltTile = CreateTileAsset("Tile_GrassAlt", baseSprites["BaseChip_r0_c1"]);
            Tile dirtTile = CreateTileAsset("Tile_Dirt", baseSprites["BaseChip_r0_c5"]);
            Tile stoneSpotTile = CreateTileAsset("Tile_BuildSpot", baseSprites["BaseChip_r0_c7"]);
            Tile bushTile = CreateTileAsset("Tile_Bush", baseSprites["BaseChip_r5_c0"]);
            Tile flowerTile = CreateTileAsset("Tile_Flower", baseSprites["BaseChip_r6_c5"]);
            Tile treeTL = CreateTileAsset("Tile_TreeTL", baseSprites["BaseChip_r1_c0"]);
            Tile treeTR = CreateTileAsset("Tile_TreeTR", baseSprites["BaseChip_r1_c1"]);
            Tile treeBL = CreateTileAsset("Tile_TreeBL", baseSprites["BaseChip_r2_c0"]);
            Tile treeBR = CreateTileAsset("Tile_TreeBR", baseSprites["BaseChip_r2_c1"]);

            GameObject gridGo = new GameObject("Grid");
            Grid grid = gridGo.AddComponent<Grid>();
            grid.cellSize = new Vector3(1f, 1f, 0f);

            GameObject groundGo = new GameObject("Tilemap_Ground");
            groundGo.transform.SetParent(gridGo.transform, false);
            Tilemap groundMap = groundGo.AddComponent<Tilemap>();
            TilemapRenderer groundRend = groundGo.AddComponent<TilemapRenderer>();
            groundRend.sortingOrder = -10;

            GameObject decorGo = new GameObject("Tilemap_Decor");
            decorGo.transform.SetParent(gridGo.transform, false);
            Tilemap decorMap = decorGo.AddComponent<Tilemap>();
            TilemapRenderer decorRend = decorGo.AddComponent<TilemapRenderer>();
            decorRend.sortingOrder = -5;

            // Fill 30x17 map (-15..14, -8..8) with grass
            for (int x = -15; x <= 14; x++)
            {
                for (int y = -8; y <= 8; y++)
                {
                    bool alt = ((x * 7 + y * 13) & 3) == 0;
                    groundMap.SetTile(new Vector3Int(x, y, 0), alt ? grassAltTile : grassTile);
                }
            }

            // Paint S-shaped dirt path (2 tiles wide for readability)
            void PaintRoad(int x0, int x1, int y0, int y1)
            {
                for (int x = Mathf.Min(x0, x1); x <= Mathf.Max(x0, x1); x++)
                    for (int y = Mathf.Min(y0, y1); y <= Mathf.Max(y0, y1); y++)
                        groundMap.SetTile(new Vector3Int(x, y, 0), dirtTile);
            }

            PaintRoad(-15, -4, 1, 2);   // Enter from West
            PaintRoad(-5, -4, -4, 2);   // Turn South
            PaintRoad(-5, 5, -4, -3);   // Go East
            PaintRoad(4, 5, -4, 3);     // Turn North
            PaintRoad(4, 14, 2, 3);     // Exit East

            // Fixed Build Spots (stone tiles beside the road)
            Vector3Int[] spotCells =
            {
                new Vector3Int(-2, -1, 0),
                new Vector3Int(2, -1, 0),
                new Vector3Int(0, -6, 0)
            };
            foreach (var cell in spotCells)
            {
                groundMap.SetTile(cell, stoneSpotTile);
            }

            // Place a few Pipoya trees & bushes for environment readability
            void PlaceTree(int x, int y)
            {
                decorMap.SetTile(new Vector3Int(x, y + 1, 0), treeTL);
                decorMap.SetTile(new Vector3Int(x + 1, y + 1, 0), treeTR);
                decorMap.SetTile(new Vector3Int(x, y, 0), treeBL);
                decorMap.SetTile(new Vector3Int(x + 1, y, 0), treeBR);
            }

            PlaceTree(-12, 5);
            PlaceTree(-8, 5);
            PlaceTree(8, 5);
            PlaceTree(11, -6);
            PlaceTree(-12, -6);
            decorMap.SetTile(new Vector3Int(-6, 5, 0), bushTile);
            decorMap.SetTile(new Vector3Int(7, -6, 0), bushTile);
            decorMap.SetTile(new Vector3Int(-9, -2, 0), flowerTile);
            decorMap.SetTile(new Vector3Int(1, 5, 0), flowerTile);

            // 4. Defender: Ren on BuildSpot 1 (-2, -1) + ground shadow
            Sprite shadowSprite = AssetDatabase.LoadAssetAtPath<Sprite>(ShadowPath);
            var renIdleSprites = LoadSpritesByName(RenIdlePath);

            GameObject renGo = new GameObject("Defender_Ren");
            renGo.transform.position = new Vector3(-1.5f, -0.65f, 0f);

            SpriteRenderer renSr = renGo.AddComponent<SpriteRenderer>();
            renSr.sprite = renIdleSprites["Ren_Idle_East"];
            renSr.sortingOrder = 10;

            Animator renAnim = renGo.AddComponent<Animator>();
            renAnim.runtimeAnimatorController = renCtrl;

            DefenderDemo defenderDemo = renGo.AddComponent<DefenderDemo>();
            defenderDemo.attackRange = 3.2f;
            defenderDemo.attackCooldown = 0.85f;
            defenderDemo.attackDamage = 1;

            GameObject renShadow = new GameObject("Shadow");
            renShadow.transform.SetParent(renGo.transform, false);
            renShadow.transform.localPosition = new Vector3(0f, -0.05f, 0f);
            SpriteRenderer shadowSr = renShadow.AddComponent<SpriteRenderer>();
            shadowSr.sprite = shadowSprite;
            shadowSr.sortingOrder = 9;

            // 5. Enemy: Lizard Demon walking along the dirt path
            var lizSprites = LoadSpritesByName(LizardWalkPath);
            GameObject lizGo = new GameObject("Enemy_LizardDemon");
            lizGo.transform.position = new Vector3(-13.5f, 1.5f, 0f);

            SpriteRenderer lizSr = lizGo.AddComponent<SpriteRenderer>();
            lizSr.sprite = lizSprites["LizardDemon_Walk_East_0"];
            lizSr.sortingOrder = 12;

            Animator lizAnim = lizGo.AddComponent<Animator>();
            lizAnim.runtimeAnimatorController = lizardCtrl;

            EnemyWalkerDemo walker = lizGo.AddComponent<EnemyWalkerDemo>();
            walker.moveSpeed = 1.8f;
            walker.maxHp = 3;
            walker.respawnDelay = 1.0f;
            walker.waypoints = new[]
            {
                new Vector3(-13.5f, 1.5f, 0f),
                new Vector3(-4.5f, 1.5f, 0f),
                new Vector3(-4.5f, -3.5f, 0f),
                new Vector3(4.5f, -3.5f, 0f),
                new Vector3(4.5f, 2.5f, 0f),
                new Vector3(13.5f, 2.5f, 0f)
            };

            EditorSceneManager.SaveScene(scene, ScenePath);

            // Set as active scene in Build Settings
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true)
            };
        }
    }
}
