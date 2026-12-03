using System;
using System.Collections.Generic;
using System.Linq;
using TowerDefense.Gameplay;
using TowerDefense.VerticalSlice;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace TowerDefense.Editor
{
    public static class AllStagesBuilder
    {
        private const string BaseChipPath = "Assets/Art/Tilesets/Pipoya/BaseChip_pipo.png";
        private const string GrassPath = "Assets/Art/Tilesets/Pipoya/Grass_pipo.png";
        private const string WaterPath = "Assets/Art/Tilesets/Pipoya/Water_pipo.png";
        private const string ShadowPath = "Assets/Art/Defenders/UnitShadow.png";

        private struct ChapterTheme
        {
            public string bgmPath;
            public Color groundTint;
            public Color waterTint;
            public Color decorTint;
            public Color bgColor;
            public int[] treeColStarts;
        }

        private struct StageLayout
        {
            public Vector2Int[] pathCorners; // Grid centers; 2-tile-wide road connects consecutive corners!
            public int[] riverCols;
            public Vector3Int[] buildSpots;
        }

        [MenuItem("TowerDefense/Build Stages 04-15 (Chapters 2-5)")]
        public static void BuildRemaining12Stages()
        {
            var baseMap = LoadSpritesByName(BaseChipPath);
            var grassMap = LoadSpritesByName(GrassPath);
            var waterMap = LoadSpritesByName(WaterPath);

            // Load pre-built Defender & Enemy assets
            var defBlueprints = BuildDefenderCatalog();
            var enemyBlueprints = BuildEnemyCatalog();
            var npcAssets = LoadNpcAssets();
            Sprite shadowSprite = AssetDatabase.LoadAssetAtPath<Sprite>(ShadowPath);
            Sprite[] groundSlamFrames = LoadVfxFrames("Assets/Art/VFX/VFX_GroundSlam.png", 49);
            Sprite[] hitSparkFrames = LoadVfxFrames("Assets/Art/VFX/VFX_HitSpark.png", 9);

            for (int stage = 4; stage <= 15; stage++)
            {
                BuildSingleStage(stage, baseMap, grassMap, waterMap,
                    defBlueprints, enemyBlueprints, npcAssets, shadowSprite, groundSlamFrames, hitSparkFrames);
            }

            // Register MainMenu + ALL 15 Stages in Build Settings
            var scenes = new List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene("Assets/Scenes/MainMenu.unity", true)
            };
            for (int s = 1; s <= 15; s++)
            {
                scenes.Add(new EditorBuildSettingsScene($"Assets/Scenes/Stage_{s:D2}.unity", true));
            }
            EditorBuildSettings.scenes = scenes.ToArray();

            EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity");
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[AllStagesBuilder] Successfully generated Stages 04..15 (Total 15 playable maps + MainMenu)!");
        }

        private static ChapterTheme GetThemeForStage(int stage)
        {
            int chapter = (stage - 1) / 3 + 1;
            switch (chapter)
            {
                case 2: // Deep Mossy Forest
                    return new ChapterTheme
                    {
                        bgmPath = "Assets/Audio/BGM/Chapter2_BGM.ogg",
                        groundTint = new Color(0.68f, 0.84f, 0.68f, 1f),
                        waterTint = new Color(0.75f, 0.90f, 0.88f, 1f),
                        decorTint = new Color(0.74f, 0.86f, 0.72f, 1f),
                        bgColor = new Color(0.08f, 0.16f, 0.09f, 1f),
                        treeColStarts = new[] { 2, 2, 0 }
                    };
                case 3: // Murky Swamp (dead trees + dark teal)
                    return new ChapterTheme
                    {
                        bgmPath = "Assets/Audio/BGM/Chapter3_BGM.ogg",
                        groundTint = new Color(0.60f, 0.72f, 0.66f, 1f),
                        waterTint = new Color(0.45f, 0.78f, 0.62f, 1f),
                        decorTint = new Color(0.68f, 0.76f, 0.70f, 1f),
                        bgColor = new Color(0.09f, 0.14f, 0.13f, 1f),
                        treeColStarts = new[] { 6, 2, 6 }
                    };
                case 4: // Frosty Snow Mountain
                    return new ChapterTheme
                    {
                        bgmPath = "Assets/Audio/BGM/Chapter4_BGM.ogg",
                        groundTint = new Color(0.84f, 0.93f, 1.00f, 1f),
                        waterTint = new Color(0.65f, 0.90f, 1.00f, 1f),
                        decorTint = new Color(0.82f, 0.91f, 0.98f, 1f),
                        bgColor = new Color(0.14f, 0.20f, 0.26f, 1f),
                        treeColStarts = new[] { 2, 6, 2 }
                    };
                default: // Chapter 5: Volcanic Demon Citadel (crimson obsidian + lava rivers!)
                    return new ChapterTheme
                    {
                        bgmPath = "Assets/Audio/BGM/Chapter5_BGM.ogg",
                        groundTint = new Color(0.74f, 0.48f, 0.46f, 1f),
                        waterTint = new Color(1.00f, 0.36f, 0.16f, 1f), // Lava glow!
                        decorTint = new Color(0.72f, 0.50f, 0.48f, 1f),
                        bgColor = new Color(0.16f, 0.06f, 0.06f, 1f),
                        treeColStarts = new[] { 6, 4, 6 }
                    };
            }
        }

        private static StageLayout GetLayoutForStage(int stage)
        {
            switch (stage)
            {
                case 4: // Ch2-1: Deep woodland zigzag
                    return new StageLayout
                    {
                        pathCorners = new[] { new Vector2Int(-18, 0), new Vector2Int(-9, 0), new Vector2Int(-9, 5), new Vector2Int(2, 5), new Vector2Int(2, -5), new Vector2Int(17, -5) },
                        riverCols = new[] { -4 },
                        buildSpots = new[] { new Vector3Int(-12, 2, 0), new Vector3Int(-7, 2, 0), new Vector3Int(-1, 2, 0), new Vector3Int(4, 2, 0), new Vector3Int(4, -2, 0), new Vector3Int(0, -3, 0), new Vector3Int(8, -3, 0), new Vector3Int(12, -3, 0) }
                    };
                case 5: // Ch2-2: Twin loops in deep forest
                    return new StageLayout
                    {
                        pathCorners = new[] { new Vector2Int(-18, 5), new Vector2Int(-5, 5), new Vector2Int(-5, -1), new Vector2Int(-13, -1), new Vector2Int(-13, -6), new Vector2Int(7, -6), new Vector2Int(7, 3), new Vector2Int(17, 3) },
                        riverCols = new[] { 1 },
                        buildSpots = new[] { new Vector3Int(-10, 2, 0), new Vector3Int(-7, 2, 0), new Vector3Int(-10, -4, 0), new Vector3Int(-3, -4, 0), new Vector3Int(4, -3, 0), new Vector3Int(4, 1, 0), new Vector3Int(10, 0, 0), new Vector3Int(13, 0, 0) }
                    };
                case 6: // Ch2-3: Long serpentine across 2 woodland streams
                    return new StageLayout
                    {
                        pathCorners = new[] { new Vector2Int(-18, -5), new Vector2Int(-11, -5), new Vector2Int(-11, 5), new Vector2Int(-2, 5), new Vector2Int(-2, -5), new Vector2Int(8, -5), new Vector2Int(8, 4), new Vector2Int(17, 4) },
                        riverCols = new[] { -6, 3 },
                        buildSpots = new[] { new Vector3Int(-13, -1, 0), new Vector3Int(-9, 1, 0), new Vector3Int(-4, 1, 0), new Vector3Int(0, 1, 0), new Vector3Int(0, -2, 0), new Vector3Int(6, -2, 0), new Vector3Int(6, 2, 0), new Vector3Int(11, 1, 0), new Vector3Int(14, 1, 0) }
                    };
                case 7: // Ch3-1: Swamp crossing (2 wide marsh channels)
                    return new StageLayout
                    {
                        pathCorners = new[] { new Vector2Int(-18, 3), new Vector2Int(-10, 3), new Vector2Int(-10, -4), new Vector2Int(0, -4), new Vector2Int(0, 4), new Vector2Int(10, 4), new Vector2Int(10, -3), new Vector2Int(17, -3) },
                        riverCols = new[] { -5, 5 },
                        buildSpots = new[] { new Vector3Int(-13, 0, 0), new Vector3Int(-8, -1, 0), new Vector3Int(-2, -1, 0), new Vector3Int(-2, 2, 0), new Vector3Int(2, 1, 0), new Vector3Int(8, 1, 0), new Vector3Int(8, -2, 0), new Vector3Int(13, 0, 0) }
                    };
                case 8: // Ch3-2: Central swamp island spiral
                    return new StageLayout
                    {
                        pathCorners = new[] { new Vector2Int(-18, -6), new Vector2Int(11, -6), new Vector2Int(11, 5), new Vector2Int(-10, 5), new Vector2Int(-10, 0), new Vector2Int(4, 0), new Vector2Int(4, -2), new Vector2Int(17, -2) },
                        riverCols = new[] { -3 },
                        buildSpots = new[] { new Vector3Int(-13, -3, 0), new Vector3Int(-7, -3, 0), new Vector3Int(0, -3, 0), new Vector3Int(7, -3, 0), new Vector3Int(7, 2, 0), new Vector3Int(0, 2, 0), new Vector3Int(-7, 2, 0), new Vector3Int(13, 1, 0) }
                    };
                case 9: // Ch3-3: Marsh labyrinth
                    return new StageLayout
                    {
                        pathCorners = new[] { new Vector2Int(-18, 5), new Vector2Int(-12, 5), new Vector2Int(-12, -5), new Vector2Int(-4, -5), new Vector2Int(-4, 2), new Vector2Int(3, 2), new Vector2Int(3, -5), new Vector2Int(11, -5), new Vector2Int(11, 4), new Vector2Int(17, 4) },
                        riverCols = new[] { -8, 7 },
                        buildSpots = new[] { new Vector3Int(-14, 1, 0), new Vector3Int(-10, -2, 0), new Vector3Int(-6, -1, 0), new Vector3Int(-1, -1, 0), new Vector3Int(1, -2, 0), new Vector3Int(5, -2, 0), new Vector3Int(9, 1, 0), new Vector3Int(13, 1, 0), new Vector3Int(-1, 5, 0) }
                    };
                case 10: // Ch4-1: Alpine switchbacks
                    return new StageLayout
                    {
                        pathCorners = new[] { new Vector2Int(-18, 6), new Vector2Int(10, 6), new Vector2Int(10, 1), new Vector2Int(-11, 1), new Vector2Int(-11, -5), new Vector2Int(17, -5) },
                        riverCols = new[] { 0 },
                        buildSpots = new[] { new Vector3Int(-14, 3, 0), new Vector3Int(-7, 3, 0), new Vector3Int(-3, 3, 0), new Vector3Int(4, 3, 0), new Vector3Int(7, -2, 0), new Vector3Int(-3, -2, 0), new Vector3Int(-8, -2, 0), new Vector3Int(13, -2, 0) }
                    };
                case 11: // Ch4-2: Glacier valley double-bridge
                    return new StageLayout
                    {
                        pathCorners = new[] { new Vector2Int(-18, -2), new Vector2Int(-10, -2), new Vector2Int(-10, 5), new Vector2Int(-1, 5), new Vector2Int(-1, -5), new Vector2Int(9, -5), new Vector2Int(9, 4), new Vector2Int(17, 4) },
                        riverCols = new[] { -6, 4 },
                        buildSpots = new[] { new Vector3Int(-13, 1, 0), new Vector3Int(-8, 2, 0), new Vector3Int(-3, 2, 0), new Vector3Int(1, 2, 0), new Vector3Int(1, -2, 0), new Vector3Int(7, -2, 0), new Vector3Int(7, 2, 0), new Vector3Int(12, 1, 0), new Vector3Int(14, -2, 0) }
                    };
                case 12: // Ch4-3: Frozen fortress climb
                    return new StageLayout
                    {
                        pathCorners = new[] { new Vector2Int(-18, -6), new Vector2Int(-12, -6), new Vector2Int(-12, 4), new Vector2Int(-5, 4), new Vector2Int(-5, -2), new Vector2Int(2, -2), new Vector2Int(2, 5), new Vector2Int(10, 5), new Vector2Int(10, -4), new Vector2Int(17, -4) },
                        riverCols = new[] { -8, 6 },
                        buildSpots = new[] { new Vector3Int(-14, -2, 0), new Vector3Int(-10, 1, 0), new Vector3Int(-3, 1, 0), new Vector3Int(0, 1, 0), new Vector3Int(4, 2, 0), new Vector3Int(4, -3, 0), new Vector3Int(8, 2, 0), new Vector3Int(13, -1, 0), new Vector3Int(-3, -5, 0) }
                    };
                case 13: // Ch5-1: Lava moat approach
                    return new StageLayout
                    {
                        pathCorners = new[] { new Vector2Int(-18, 4), new Vector2Int(-10, 4), new Vector2Int(-10, -5), new Vector2Int(-1, -5), new Vector2Int(-1, 4), new Vector2Int(8, 4), new Vector2Int(8, -4), new Vector2Int(17, -4) },
                        riverCols = new[] { -5, 4, 12 },
                        buildSpots = new[] { new Vector3Int(-13, 1, 0), new Vector3Int(-8, 1, 0), new Vector3Int(-3, -2, 0), new Vector3Int(1, 1, 0), new Vector3Int(1, -2, 0), new Vector3Int(6, 1, 0), new Vector3Int(10, -1, 0), new Vector3Int(15, -1, 0), new Vector3Int(-8, -7, 0) }
                    };
                case 14: // Ch5-2: Obsidian citadel zig-zag
                    return new StageLayout
                    {
                        pathCorners = new[] { new Vector2Int(-18, -5), new Vector2Int(-13, -5), new Vector2Int(-13, 5), new Vector2Int(-6, 5), new Vector2Int(-6, -5), new Vector2Int(1, -5), new Vector2Int(1, 5), new Vector2Int(8, 5), new Vector2Int(8, -5), new Vector2Int(17, -5) },
                        riverCols = new[] { -9, 4 },
                        buildSpots = new[] { new Vector3Int(-15, 0, 0), new Vector3Int(-11, 2, 0), new Vector3Int(-4, 2, 0), new Vector3Int(-4, -2, 0), new Vector3Int(-1, 0, 0), new Vector3Int(3, 2, 0), new Vector3Int(6, -2, 0), new Vector3Int(11, -2, 0), new Vector3Int(14, -2, 0) }
                    };
                default: // Stage 15: Grand Final Demon Lord Citadel!
                    return new StageLayout
                    {
                        pathCorners = new[] { new Vector2Int(-18, 5), new Vector2Int(-11, 5), new Vector2Int(-11, -6), new Vector2Int(-3, -6), new Vector2Int(-3, 5), new Vector2Int(5, 5), new Vector2Int(5, -6), new Vector2Int(12, -6), new Vector2Int(12, 3), new Vector2Int(17, 3) },
                        riverCols = new[] { -7, 1, 9 },
                        buildSpots = new[] { new Vector3Int(-14, 1, 0), new Vector3Int(-9, 1, 0), new Vector3Int(-5, -2, 0), new Vector3Int(-1, 1, 0), new Vector3Int(3, 1, 0), new Vector3Int(3, -3, 0), new Vector3Int(7, -2, 0), new Vector3Int(11, 0, 0), new Vector3Int(14, 0, 0), new Vector3Int(-1, -3, 0) }
                    };
            }
        }

        private static void BuildSingleStage(
            int stageNum,
            Dictionary<string, Sprite> baseMap,
            Dictionary<string, Sprite> grassMap,
            Dictionary<string, Sprite> waterMap,
            DefenderBlueprint[] defBlueprints,
            EnemyBlueprint[] enemyBlueprints,
            NpcSupportAsset[] npcAssets,
            Sprite shadowSprite,
            Sprite[] groundSlamFrames,
            Sprite[] hitSparkFrames)
        {
            ChapterTheme theme = GetThemeForStage(stageNum);
            StageLayout layout = GetLayoutForStage(stageNum);
            string scenePath = $"Assets/Scenes/Stage_{stageNum:D2}.unity";

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Camera (1152x640 = 36x20 tiles @ 32 PPU)
            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            Camera cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 10f;
            cam.backgroundColor = theme.bgColor;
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

            GameObject lightGo = new GameObject("Global Light 2D");
            Light2D light2D = lightGo.AddComponent<Light2D>();
            light2D.lightType = Light2D.LightType.Global;
            light2D.intensity = 1f;

            // Load reusable tiles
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
            Tilemap tmWater  = MakeLayer("Tilemap_Water", -9, theme.waterTint);
            Tilemap tmBridge = MakeLayer("Tilemap_BridgeAndSpots", -7, Color.white);
            Tilemap tmDecor  = MakeLayer("Tilemap_Decor", -5, theme.decorTint);
            Tilemap tmCanopy = MakeLayer("Tilemap_Trees", -3, theme.decorTint);

            // 1) Base grass fill
            for (int x = -18; x <= 17; x++)
                for (int y = -10; y <= 9; y++)
                    tmGround.SetTile(new Vector3Int(x, y, 0), grassSolid);

            // 2) Carve 2-tile-wide road from pathCorners
            var roadCells = new HashSet<Vector2Int>();
            var waypoints = new Vector3[layout.pathCorners.Length];
            for (int i = 0; i < layout.pathCorners.Length; i++)
            {
                Vector2Int c = layout.pathCorners[i];
                waypoints[i] = new Vector3(c.x + 0.5f, c.y + 0.5f, 0f);
                if (i == 0) continue;

                Vector2Int a = layout.pathCorners[i - 1];
                Vector2Int b = c;
                int x0 = Mathf.Min(a.x, b.x), x1 = Mathf.Max(a.x, b.x);
                int y0 = Mathf.Min(a.y, b.y), y1 = Mathf.Max(a.y, b.y);
                for (int x = x0; x <= x1 + (a.x == b.x ? 1 : 0); x++)
                    for (int y = y0; y <= y1 + (a.y == b.y ? 1 : 0); y++)
                        if (x >= -18 && x <= 17 && y >= -10 && y <= 9)
                            roadCells.Add(new Vector2Int(x, y));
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

            // 3) Paint rivers & auto-place wooden rope bridges wherever a river intersects the road!
            var occupied = new HashSet<Vector2Int>(roadCells);
            foreach (int rx in layout.riverCols)
            {
                for (int y = -10; y <= 9; y++)
                {
                    tmWater.SetTile(new Vector3Int(rx, y, 0), waterLeft);
                    tmWater.SetTile(new Vector3Int(rx + 1, y, 0), waterRight);
                    occupied.Add(new Vector2Int(rx, y));
                    occupied.Add(new Vector2Int(rx + 1, y));
                }

                // Detect road crossings along this river and place bridges automatically
                for (int y = -8; y <= 7; y++)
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

            // 4) Build Spots (filter out any accidental overlap with road/river)
            var validSpots = new List<Vector3Int>();
            foreach (var spot in layout.buildSpots)
            {
                var p = new Vector2Int(spot.x, spot.y);
                if (!occupied.Contains(p))
                {
                    tmBridge.SetTile(spot, buildSpotTile);
                    occupied.Add(p);
                    validSpots.Add(spot);
                }
            }

            // 5) Dense Trees & Small Props fill (~12 open breathing grass tiles)
            bool CanPlaceTree(int x, int y)
            {
                if (x < -18 || x + 1 > 17 || y < -10 || y + 1 > 9) return false;
                for (int dx = 0; dx <= 1; dx++)
                    for (int dy = 0; dy <= 1; dy++)
                        if (occupied.Contains(new Vector2Int(x + dx, y + dy))) return false;
                return true;
            }

            void PlaceTree(int x, int y, int colStart)
            {
                tmCanopy.SetTile(new Vector3Int(x, y + 1, 0), TileOf(baseMap, $"BaseChip_r1_c{colStart}", $"Ch1_Tree_{colStart}_TL"));
                tmCanopy.SetTile(new Vector3Int(x + 1, y + 1, 0), TileOf(baseMap, $"BaseChip_r1_c{colStart + 1}", $"Ch1_Tree_{colStart}_TR"));
                tmCanopy.SetTile(new Vector3Int(x, y, 0), TileOf(baseMap, $"BaseChip_r2_c{colStart}", $"Ch1_Tree_{colStart}_BL"));
                tmCanopy.SetTile(new Vector3Int(x + 1, y, 0), TileOf(baseMap, $"BaseChip_r2_c{colStart + 1}", $"Ch1_Tree_{colStart}_BR"));
                occupied.Add(new Vector2Int(x, y)); occupied.Add(new Vector2Int(x + 1, y));
                occupied.Add(new Vector2Int(x, y + 1)); occupied.Add(new Vector2Int(x + 1, y + 1));
            }

            for (int y = 7; y >= -10; y -= 2)
                for (int x = -18; x <= 16; x += 2)
                    if (CanPlaceTree(x, y))
                        PlaceTree(x, y, theme.treeColStarts[Mathf.Abs(x * 3 + y * 5 + stageNum) % theme.treeColStarts.Length]);

            for (int y = 6; y >= -10; y--)
                for (int x = -18; x <= 16; x++)
                    if (CanPlaceTree(x, y))
                        PlaceTree(x, y, theme.treeColStarts[Mathf.Abs(x * 7 + y * 11 + stageNum) % theme.treeColStarts.Length]);

            Tile[] smallProps =
            {
                TileOf(baseMap, "BaseChip_r5_c0", "Ch1_Bush1"),
                TileOf(baseMap, "BaseChip_r5_c1", "Ch1_Bush2"),
                TileOf(baseMap, "BaseChip_r6_c0", "Ch1_Tuft1"),
                TileOf(baseMap, "BaseChip_r6_c4", "Ch1_Flower1"),
                TileOf(baseMap, "BaseChip_r6_c5", "Ch1_Flower2"),
                TileOf(baseMap, "BaseChip_r7_c0", "Ch1_Mush1"),
                TileOf(baseMap, "BaseChip_r8_c0", "Ch1_Rock1"),
                TileOf(baseMap, "BaseChip_r8_c1", "Ch1_Rock2"),
                TileOf(baseMap, "BaseChip_r5_c5", "Ch1_Stump")
            };

            var openGrass = new List<Vector2Int>();
            for (int x = -18; x <= 17; x++)
                for (int y = -10; y <= 9; y++)
                    if (!occupied.Contains(new Vector2Int(x, y))) openGrass.Add(new Vector2Int(x, y));

            int leaveEmpty = 12;
            int stepSkip = Mathf.Max(1, openGrass.Count / leaveEmpty);
            int left = 0;
            for (int i = 0; i < openGrass.Count; i++)
            {
                if (left < leaveEmpty && i % stepSkip == 0) { left++; continue; }
                Vector2Int p = openGrass[i];
                tmDecor.SetTile(new Vector3Int(p.x, p.y, 0), smallProps[Mathf.Abs(p.x * 13 + p.y * 29 + stageNum * 7) % smallProps.Length]);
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
                spotGo.AddComponent<BoxCollider2D>().size = new Vector2(1.1f, 1.1f);
                spotComponents[i] = spotGo.AddComponent<TDBuildSpot>();
            }

            // 8) TDGameManager
            GameObject gmGo = new GameObject("TDGameManager");
            TDGameManager gm = gmGo.AddComponent<TDGameManager>();
            gm.stageNumber = stageNum;
            gm.startingGold = 180;
            gm.startingBaseHp = 20;
            gm.waypoints = waypoints;
            gm.buildSpots = spotComponents;
            gm.defenders = defBlueprints;
            gm.enemies = enemyBlueprints;

            // 9) TDSupportManager
            GameObject supGo = new GameObject("TDSupportManager");
            TDSupportManager sup = supGo.AddComponent<TDSupportManager>();
            sup.shadowSprite = shadowSprite;
            sup.aoeVfxFrames = groundSlamFrames;
            sup.sparkVfxFrames = hitSparkFrames;
            sup.npcAssets = npcAssets;

            EditorSceneManager.SaveScene(scene, scenePath);
        }

        private static Dictionary<string, Sprite> LoadSpritesByName(string assetPath) =>
            AssetDatabase.LoadAllAssetsAtPath(assetPath).OfType<Sprite>().ToDictionary(s => s.name, s => s);

        private static Sprite[] LoadVfxFrames(string assetPath, int maxFrames) =>
            AssetDatabase.LoadAllAssetsAtPath(assetPath).OfType<Sprite>().OrderBy(s => s.name, StringComparer.Ordinal).Take(maxFrames).ToArray();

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

        private static DefenderBlueprint[] BuildDefenderCatalog()
        {
            Sprite shadow = AssetDatabase.LoadAssetAtPath<Sprite>(ShadowPath);
            Sprite[] fireball   = LoadVfxFrames("Assets/Art/VFX/VFX_Fireball.png", 18);
            Sprite[] hitSpark   = LoadVfxFrames("Assets/Art/VFX/VFX_HitSpark.png", 9);
            Sprite[] swordSlash = LoadVfxFrames("Assets/Art/VFX/VFX_SwordSlash.png", 12);
            Sprite[] clawSwipe  = LoadVfxFrames("Assets/Art/VFX/VFX_ClawSwipe.png", 15);
            Sprite[] groundSlam = LoadVfxFrames("Assets/Art/VFX/VFX_GroundSlam.png", 49);

            return new[]
            {
                new DefenderBlueprint
                {
                    id = "Ren", displayName = "Ren", roleDesc = "", cost = 60, attackStyle = AttackStyle.Projectile, canHitAir = true,
                    range = 4.2f, cooldown = 0.85f, damage = 4, projectileSpeed = 10.5f, hitVfxScale = 0.85f, hitVfxFps = 20f,
                    animatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Animations/Ren/Ren_Controller.controller"),
                    defaultSprite = LoadSpritesByName("Assets/Art/Defenders/Ren/Ren_Idle_4Dir.png")["Ren_Idle_East"],
                    shadowSprite = shadow, projectileFrames = swordSlash, hitVfxFrames = hitSpark
                },
                new DefenderBlueprint
                {
                    id = "Bram", displayName = "Bram", roleDesc = "", cost = 80, attackStyle = AttackStyle.AoeAroundSelf, canHitAir = false,
                    range = 3.2f, cooldown = 1.25f, damage = 3, hitVfxScale = 1.15f, hitVfxFps = 36f,
                    animatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Animations/Bram/Bram_Controller.controller"),
                    defaultSprite = LoadSpritesByName("Assets/Art/Defenders/Bram/Bram_Idle_East.png")["Bram_Idle_East_0"],
                    shadowSprite = shadow, hitVfxFrames = groundSlam
                },
                new DefenderBlueprint
                {
                    id = "Mira", displayName = "Mira", roleDesc = "", cost = 90, attackStyle = AttackStyle.Projectile, canHitAir = true,
                    range = 4.8f, cooldown = 1.10f, damage = 7, projectileSpeed = 8.0f, hitVfxScale = 0.9f, hitVfxFps = 20f,
                    animatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Animations/Mira/Mira_Controller.controller"),
                    defaultSprite = LoadSpritesByName("Assets/Art/Defenders/Mira/Mira_Idle_East.png")["Mira_Idle_East_0"],
                    shadowSprite = shadow, projectileFrames = fireball, hitVfxFrames = hitSpark
                },
                new DefenderBlueprint
                {
                    id = "Oru", displayName = "Oru", roleDesc = "", cost = 70, attackStyle = AttackStyle.MeleeHit, canHitAir = false,
                    range = 3.2f, cooldown = 0.50f, damage = 3, hitVfxScale = 0.85f, hitVfxFps = 22f,
                    animatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Animations/Oru/Oru_Controller.controller"),
                    defaultSprite = LoadSpritesByName("Assets/Art/Defenders/Oru/Oru_Idle_East.png")["Oru_Idle_East_0"],
                    shadowSprite = shadow, hitVfxFrames = clawSwipe
                }
            };
        }

        private static EnemyBlueprint[] BuildEnemyCatalog()
        {
            Sprite shadow = AssetDatabase.LoadAssetAtPath<Sprite>(ShadowPath);
            RuntimeAnimatorController Ctrl(string n) => AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>($"Assets/Animations/{n}/{n}_Controller.controller");
            Sprite Walk0(string n) => LoadSpritesByName($"Assets/Art/Enemies/{n}/{n}_Walk.png")[$"{n}_Walk_East_0"];
            Sprite Fly0(string n) => LoadSpritesByName($"Assets/Art/Enemies/Flying/{n}.png")[$"{n}_r0_c0"];

            return new[]
            {
                new EnemyBlueprint { id = "Goblin",      displayName = "Goblin",        maxHp = 10,  moveSpeed = 2.5f,  goldReward = 12, baseDamage = 1, scale = 0.55f, sortingOrder = 11, animatorController = Ctrl("Goblin"),      defaultSprite = Walk0("Goblin") },
                new EnemyBlueprint { id = "Skeleton",    displayName = "Skeleton",      maxHp = 18,  moveSpeed = 1.9f,  goldReward = 16, baseDamage = 1, scale = 1.00f, sortingOrder = 12, canStunDefenders = true, rangedRange = 3.2f, rangedCooldown = 4.5f, stunDuration = 1.2f, animatorController = Ctrl("Skeleton"),    defaultSprite = Walk0("Skeleton") },
                new EnemyBlueprint { id = "Zombie",      displayName = "Zombie",        maxHp = 32,  moveSpeed = 1.3f,  goldReward = 20, baseDamage = 2, scale = 1.00f, sortingOrder = 13, animatorController = Ctrl("Zombie"),      defaultSprite = Walk0("Zombie") },
                new EnemyBlueprint { id = "MiniBat",     displayName = "Dơi Con",       maxHp = 8,   moveSpeed = 3.0f,  goldReward = 8,  baseDamage = 1, scale = 0.90f, sortingOrder = 16, isFlying = true, shadowSprite = shadow, animatorController = Ctrl("MiniBat"),     defaultSprite = Fly0("MiniBat") },
                new EnemyBlueprint { id = "Bat",         displayName = "Dơi Quỷ",       maxHp = 20,  moveSpeed = 2.3f,  goldReward = 22, baseDamage = 2, scale = 1.00f, sortingOrder = 17, isFlying = true, shadowSprite = shadow, animatorController = Ctrl("Bat"),         defaultSprite = Fly0("Bat") },
                new EnemyBlueprint { id = "Mosquito",    displayName = "Muỗi Khổng Lồ", maxHp = 14,  moveSpeed = 2.6f,  goldReward = 15, baseDamage = 1, scale = 1.00f, sortingOrder = 17, isFlying = true, shadowSprite = shadow, animatorController = Ctrl("Mosquito"),    defaultSprite = Fly0("Mosquito") },
                new EnemyBlueprint { id = "Eyeball",     displayName = "Nhãn Cầu Bay",  maxHp = 42,  moveSpeed = 1.5f,  goldReward = 35, baseDamage = 2, scale = 1.15f, sortingOrder = 18, isFlying = true, shadowSprite = shadow, animatorController = Ctrl("Eyeball"),     defaultSprite = Fly0("Eyeball") },
                new EnemyBlueprint { id = "LizardDemon", displayName = "Lizard Demon",  maxHp = 55,  moveSpeed = 1.55f, goldReward = 38, baseDamage = 3, scale = 1.50f, sortingOrder = 14, isFlying = false, animatorController = Ctrl("LizardDemon"), defaultSprite = Walk0("LizardDemon") },
                new EnemyBlueprint { id = "Orc",         displayName = "Boss Orc",      maxHp = 110, moveSpeed = 1.1f,  goldReward = 70, baseDamage = 5, scale = 2.00f, sortingOrder = 15, animatorController = Ctrl("Orc"),         defaultSprite = Walk0("Orc") }
            };
        }

        private static NpcSupportAsset[] LoadNpcAssets()
        {
            string[] ids = { "BaDonThoi", "TiBanhMi", "CoLinhHoa", "OngCanCau", "LinhGacDung", "DuocSuFenn", "ThoRenHana", "TruongLang", "BaTamDen" };
            var list = new List<NpcSupportAsset>();
            foreach (string id in ids)
            {
                Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Art/NPCs/{id}.png");
                if (sp != null) list.Add(new NpcSupportAsset { id = id, portrait = sp });
            }
            return list.ToArray();
        }
    }
}
