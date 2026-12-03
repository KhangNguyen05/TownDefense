using System.Collections.Generic;
using System.IO;
using TowerDefense.Gameplay;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace TowerDefense.Editor
{
    public static class BalanceAndBuildWindows
    {
        private static Tile LoadOrBuildChapterTile(string name)
        {
            const string artDir  = "Assets/Art/Tilesets/Chapters";
            const string tileDir = "Assets/Tiles/Chapters";
            string imgPath  = $"{artDir}/{name}.png";
            string tilePath = $"{tileDir}/{name}.asset";

            TextureImporter ti = AssetImporter.GetAtPath(imgPath) as TextureImporter;
            if (ti != null)
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.spritePixelsPerUnit = 32f;
                ti.filterMode = FilterMode.Point;
                ti.textureCompression = TextureImporterCompression.Uncompressed;
                ti.mipmapEnabled = false;
                ti.alphaIsTransparency = true;
                ti.SaveAndReimport();
            }

            Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(imgPath);
            if (sp == null)
            {
                Debug.LogError($"[RepairMaps] Sprite NULL at {imgPath}");
                return null;
            }

            if (File.Exists(tilePath)) AssetDatabase.DeleteAsset(tilePath);
            Tile t = ScriptableObject.CreateInstance<Tile>();
            t.sprite = sp;
            t.color = Color.white;
            t.colliderType = Tile.ColliderType.None;
            AssetDatabase.CreateAsset(t, tilePath);
            return t;
        }

        [MenuItem("TowerDefense/Repair Ground Tilemaps & Fullscreen Camera (All 15 Stages)")]
        public static void RepairMapsAndFullscreenCamera()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Tiles")) AssetDatabase.CreateFolder("Assets", "Tiles");
            if (!AssetDatabase.IsValidFolder("Assets/Tiles/Chapters")) AssetDatabase.CreateFolder("Assets/Tiles", "Chapters");

            Tile ch2Grass1  = LoadOrBuildChapterTile("Ch2_Tile_Grass1");
            Tile ch2Grass2  = LoadOrBuildChapterTile("Ch2_Tile_Grass2");
            Tile ch2Flower  = LoadOrBuildChapterTile("Ch2_Tile_Flower");
            Tile ch2Road    = LoadOrBuildChapterTile("Ch2_Tile_Road");
            Tile ch3Swamp1  = LoadOrBuildChapterTile("Ch3_Tile_Swamp1");
            Tile ch3Swamp2  = LoadOrBuildChapterTile("Ch3_Tile_Swamp2");
            Tile ch3Road    = LoadOrBuildChapterTile("Ch3_Tile_Road");
            Tile ch4Snow    = LoadOrBuildChapterTile("Ch4_Tile_Snow");
            Tile ch4Road    = LoadOrBuildChapterTile("Ch4_Tile_Road");
            Tile ch5Ground1 = LoadOrBuildChapterTile("Ch5_Tile_Ground1");
            Tile ch5Ground2 = LoadOrBuildChapterTile("Ch5_Tile_Ground2");
            Tile ch5Road    = LoadOrBuildChapterTile("Ch5_Tile_Road");
            AssetDatabase.SaveAssets();

            for (int s = 1; s <= 15; s++)
            {
                string path = $"Assets/Scenes/Stage_{s:D2}.unity";
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                int chapter = (s - 1) / 3 + 1;

                // 1. Fix Fullscreen Camera Fill (disable integer-only PixelPerfectCamera crop so 36x20 map fills 100% of any window!)
                var ppc = UnityEngine.Object.FindAnyObjectByType<UnityEngine.Rendering.Universal.PixelPerfectCamera>();
                if (ppc != null)
                {
                    ppc.enabled = false;
                    EditorUtility.SetDirty(ppc);
                }
                Camera cam = Camera.main;
                if (cam != null)
                {
                    cam.orthographic = true;
                    cam.orthographicSize = 10f;
                    EditorUtility.SetDirty(cam);
                }

                // 2. Repaint Tilemap_Ground cleanly on Chapters 2..5 directly from TDGameManager.waypoints!
                if (chapter >= 2)
                {
                    var gm = UnityEngine.Object.FindAnyObjectByType<TDGameManager>();
                    var groundGo = GameObject.Find("Tilemap_Ground");
                    if (gm != null && gm.waypoints != null && gm.waypoints.Length >= 2 && groundGo != null)
                    {
                        var roadCells = new HashSet<Vector2Int>();
                        for (int i = 1; i < gm.waypoints.Length; i++)
                        {
                            Vector2Int a = new Vector2Int(Mathf.FloorToInt(gm.waypoints[i - 1].x), Mathf.FloorToInt(gm.waypoints[i - 1].y));
                            Vector2Int b = new Vector2Int(Mathf.FloorToInt(gm.waypoints[i].x), Mathf.FloorToInt(gm.waypoints[i].y));
                            int x0 = Mathf.Min(a.x, b.x), x1 = Mathf.Max(a.x, b.x);
                            int y0 = Mathf.Min(a.y, b.y), y1 = Mathf.Max(a.y, b.y);
                            for (int x = x0; x <= x1 + (a.x == b.x ? 1 : 0); x++)
                                for (int y = y0; y <= y1 + (a.y == b.y ? 1 : 0); y++)
                                    if (x >= -18 && x <= 17 && y >= -10 && y <= 9)
                                        roadCells.Add(new Vector2Int(x, y));
                        }

                        var oldTm = groundGo.GetComponent<Tilemap>();
                        var oldTmr = groundGo.GetComponent<TilemapRenderer>();
                        if (oldTmr != null) UnityEngine.Object.DestroyImmediate(oldTmr);
                        if (oldTm != null) UnityEngine.Object.DestroyImmediate(oldTm);

                        Tilemap fresh = groundGo.AddComponent<Tilemap>();
                        fresh.color = chapter == 5 ? new Color(0.84f, 0.72f, 0.75f, 1f) : Color.white;
                        TilemapRenderer freshR = groundGo.AddComponent<TilemapRenderer>();
                        freshR.sortingOrder = -10;

                        var rng = new System.Random(s * 9137 + chapter * 541);
                        for (int x = -18; x <= 17; x++)
                        {
                            for (int y = -10; y <= 9; y++)
                            {
                                var cell = new Vector3Int(x, y, 0);
                                bool isRoad = roadCells.Contains(new Vector2Int(x, y));
                                Tile t = null;
                                if (chapter == 2) t = isRoad ? ch2Road : (rng.NextDouble() < 0.14 ? ch2Flower : (rng.NextDouble() < 0.55 ? ch2Grass1 : ch2Grass2));
                                else if (chapter == 3) t = isRoad ? ch3Road : (rng.NextDouble() < 0.45 ? ch3Swamp1 : ch3Swamp2);
                                else if (chapter == 4) t = isRoad ? ch4Road : ch4Snow;
                                else t = isRoad ? ch5Road : (rng.NextDouble() < 0.32 ? ch5Ground2 : ch5Ground1);
                                if (t != null) fresh.SetTile(cell, t);
                            }
                        }
                        fresh.CompressBounds();
                        fresh.RefreshAllTiles();
                        EditorUtility.SetDirty(fresh);

                        // Remove any BiomeProp accidentally sitting on the road!
                        GameObject propRoot = GameObject.Find("BiomeProps");
                        if (propRoot != null)
                        {
                            var toDestroy = new List<GameObject>();
                            foreach (Transform child in propRoot.transform)
                            {
                                var cp = new Vector2Int(Mathf.FloorToInt(child.position.x), Mathf.FloorToInt(child.position.y));
                                if (roadCells.Contains(cp)) toDestroy.Add(child.gameObject);
                            }
                            foreach (var d in toDestroy) UnityEngine.Object.DestroyImmediate(d);
                        }
                    }
                }

                EditorSceneManager.SaveScene(scene);
            }

            EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity", OpenSceneMode.Single);
            AssetDatabase.SaveAssets();
            Debug.Log("[BalanceAndBuildWindows] Repaired Tilemap_Ground on Ch2-5 & enabled 100% fullscreen camera fill on all 15 stages!");
        }

        [MenuItem("TowerDefense/Fix Tilemap & SupportManager (All 15 Stages)")]
        public static void FixAllTilemaps()
        {
            for (int s = 1; s <= 15; s++)
            {
                string path = $"Assets/Scenes/Stage_{s:D2}.unity";
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);

                // Re-save TDSupportManager so it references TDSupportManager.cs (no inline MonoScript!)
                var oldSup = UnityEngine.Object.FindAnyObjectByType<TDSupportManager>();
                if (oldSup != null)
                {
                    EditorUtility.SetDirty(oldSup);
                }

                foreach (var tm in UnityEngine.Object.FindObjectsByType<Tilemap>())
                {
                    if (tm == null) continue;
                    // Snapshot all live tiles, destroy & re-add a fresh Tilemap component so m_TileAssetArray has ZERO m_RefCount:0 holes!
                    var cells = new List<Vector3Int>();
                    var tiles = new List<TileBase>();
                    BoundsInt bounds = tm.cellBounds;
                    foreach (var pos in bounds.allPositionsWithin)
                    {
                        TileBase t = tm.GetTile(pos);
                        if (t != null)
                        {
                            cells.Add(pos);
                            tiles.Add(t);
                        }
                    }

                    Color savedColor = tm.color;
                    GameObject go = tm.gameObject;
                    TilemapRenderer tmr = go.GetComponent<TilemapRenderer>();
                    int sortOrder = tmr != null ? tmr.sortingOrder : 0;

                    if (tmr != null) UnityEngine.Object.DestroyImmediate(tmr);
                    UnityEngine.Object.DestroyImmediate(tm);

                    Tilemap fresh = go.AddComponent<Tilemap>();
                    fresh.color = savedColor;
                    TilemapRenderer freshR = go.AddComponent<TilemapRenderer>();
                    freshR.sortingOrder = sortOrder;

                    for (int i = 0; i < cells.Count; i++)
                    {
                        fresh.SetTile(cells[i], tiles[i]);
                    }
                    fresh.CompressBounds();
                    fresh.RefreshAllTiles();
                    EditorUtility.SetDirty(fresh);
                }

                EditorSceneManager.SaveScene(scene);
            }

            EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity", OpenSceneMode.Single);
            AssetDatabase.SaveAssets();
            Debug.Log("[BalanceAndBuildWindows] Rebuilt all Tilemaps cleanly with 0 stale refcount holes across all 15 stages!");
        }
        [MenuItem("TowerDefense/1. Apply Balance Updates (All 15 Stages)")]
        public static void ApplyBalanceToAllStages()
        {
            for (int s = 1; s <= 15; s++)
            {
                string path = $"Assets/Scenes/Stage_{s:D2}.unity";
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                var gm = UnityEngine.Object.FindAnyObjectByType<TDGameManager>();
                if (gm != null)
                {
                    gm.startingGold = 260;

                    if (gm.defenders != null)
                    {
                        foreach (var d in gm.defenders)
                        {
                            if (d == null) continue;
                            if (d.id == "Bram")
                            {
                                d.damage = 8;
                                d.range = 3.4f;
                                d.cooldown = 1.05f;
                            }
                        }
                    }

                    if (gm.enemies != null)
                    {
                        foreach (var e in gm.enemies)
                        {
                            if (e == null) continue;
                            if (e.id == "Skeleton")
                            {
                                e.maxHp = 18;
                                e.rangedCooldown = 7.5f;
                                e.stunDuration = 0.75f;
                            }
                            else if (e.id == "MiniBat")  e.maxHp = 8;
                            else if (e.id == "Mosquito") e.maxHp = 11;
                            else if (e.id == "Bat")      e.maxHp = 15;
                            else if (e.id == "Eyeball")  e.maxHp = 28;
                        }
                    }

                    EditorUtility.SetDirty(gm);
                }
                EditorSceneManager.SaveScene(scene);
            }

            EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity", OpenSceneMode.Single);
            AssetDatabase.SaveAssets();
            Debug.Log("[BalanceAndBuildWindows] Applied balance updates (Gold=260, Bram DMG=8, fairer Skeleton & Flying HP) to all 15 stages!");
        }

        [MenuItem("TowerDefense/2. Build Windows 64-bit (.exe)")]
        public static void BuildWindowsRelease()
        {
            const string buildDir = @"C:\Nam4\CNMTPTUD\TowerDefenseUnity\Builds\Windows";
            string exePath = Path.Combine(buildDir, "TowerDefensePixel.exe");
            Directory.CreateDirectory(buildDir);

            PlayerSettings.productName = "Tower Defense Pixel";
            PlayerSettings.companyName = "KhangStudio";
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;

            var scenes = new List<string> { "Assets/Scenes/MainMenu.unity" };
            for (int s = 1; s <= 30; s++)
            {
                scenes.Add($"Assets/Scenes/Stage_{s:D2}.unity");
            }
            scenes.Add("Assets/Scenes/Stage_Endless.unity");

            BuildPlayerOptions opts = new BuildPlayerOptions
            {
                scenes = scenes.ToArray(),
                locationPathName = exePath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.CleanBuildCache
            };

            BuildReport report = BuildPipeline.BuildPlayer(opts);
            BuildSummary summary = report.summary;
            if (summary.result == BuildResult.Succeeded)
            {
                string zipPath = @"C:\Nam4\CNMTPTUD\TowerDefenseUnity\Builds\TowerDefensePixel_Win64.zip";
                if (File.Exists(zipPath)) File.Delete(zipPath);
                System.IO.Compression.ZipFile.CreateFromDirectory(buildDir, zipPath, System.IO.Compression.CompressionLevel.Optimal, false);
                Debug.Log($"[BalanceAndBuildWindows] BUILD SUCCEEDED! Path={exePath} Zip={zipPath} Size={summary.totalSize / (1024f * 1024f):0.0} MB Time={summary.totalTime.TotalSeconds:0.0}s");
            }
            else
            {
                Debug.LogError($"[BalanceAndBuildWindows] BUILD FAILED: {summary.result} ({summary.totalErrors} errors)");
            }
        }
    }
}
