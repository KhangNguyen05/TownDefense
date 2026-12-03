using System;
using System.Collections.Generic;
using System.IO;
using TowerDefense.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace TowerDefense.Editor
{
    public static class ChapterBiomeDecorator
    {
        private const string ChapterArtDir = "Assets/Art/Tilesets/Chapters";
        private const string ChapterTileDir = "Assets/Tiles/Chapters";

        [MenuItem("TowerDefense/Decorate All 15 Stages with Chapter Tilesets")]
        public static void Run()
        {
            ConfigureChapterTextures();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            if (!AssetDatabase.IsValidFolder("Assets/Tiles"))
                AssetDatabase.CreateFolder("Assets", "Tiles");
            if (!AssetDatabase.IsValidFolder(ChapterTileDir))
                AssetDatabase.CreateFolder("Assets/Tiles", "Chapters");

            // Build reusable chapter tiles
            Tile ch2Grass1  = MakeTile("Ch2_Tile_Grass1");
            Tile ch2Grass2  = MakeTile("Ch2_Tile_Grass2");
            Tile ch2Flower  = MakeTile("Ch2_Tile_Flower");
            Tile ch2Road    = MakeTile("Ch2_Tile_Road");

            Tile ch3Swamp1  = MakeTile("Ch3_Tile_Swamp1");
            Tile ch3Swamp2  = MakeTile("Ch3_Tile_Swamp2");
            Tile ch3Road    = MakeTile("Ch3_Tile_Road");

            Tile ch4Snow    = MakeTile("Ch4_Tile_Snow");
            Tile ch4Road    = MakeTile("Ch4_Tile_Road");

            Tile ch5Ground1 = MakeTile("Ch5_Tile_Ground1");
            Tile ch5Ground2 = MakeTile("Ch5_Tile_Ground2");
            Tile ch5Road    = MakeTile("Ch5_Tile_Road");

            AssetDatabase.SaveAssets();

            // Load prop palettes per chapter
            Sprite[] ch1ExtraSmall = LoadSprites("Ch2_Prop_Bush1", "Ch2_Prop_Bush2", "Ch2_Prop_Crate", "Ch2_Prop_Barrel", "Ch2_Prop_Rock");

            Sprite[] ch2Trees = LoadSprites("Ch2_Prop_Tree1", "Ch2_Prop_Tree2", "Ch2_Prop_Tree3");
            Sprite[] ch2Props = LoadSprites("Ch2_Prop_Bush1", "Ch2_Prop_Bush2", "Ch2_Prop_Bush3",
                                            "Ch2_Prop_Pillar", "Ch2_Prop_Ruin", "Ch2_Prop_Statue",
                                            "Ch2_Prop_Crate", "Ch2_Prop_Barrel", "Ch2_Prop_Rock");

            Sprite[] ch3Large = LoadSprites("Ch5_Prop_SpikeBig", "Ch5_Prop_SpikeMed", "Ch2_Prop_Ruin", "Ch2_Prop_Pillar");
            Sprite[] ch3Small = LoadSprites("Ch3_Prop_Mush1", "Ch3_Prop_Mush2", "Ch3_Prop_GreenCrystal",
                                            "Ch5_Prop_Rock1", "Ch5_Prop_Rock2", "Ch5_Prop_Rock3");

            Sprite[] ch4Houses = LoadSprites("Ch4_Prop_House1", "Ch4_Prop_House2");
            Sprite[] ch4Trees  = LoadSprites("Ch4_Prop_PineBig", "Ch4_Prop_PineSmall");
            Sprite[] ch4Small  = LoadSprites("Ch4_Prop_Snowman", "Ch4_Prop_Lamp", "Ch4_Prop_Sign", "Ch4_Prop_Present");

            Sprite[] ch5Large = LoadSprites("Ch5_Prop_SpikeBig", "Ch5_Prop_SpikeMed", "Ch5_Prop_Brazier", "Ch5_Prop_Cauldron");
            Sprite[] ch5Small = LoadSprites("Ch5_Prop_Rock1", "Ch5_Prop_Rock2", "Ch5_Prop_Rock3", "Ch5_Prop_Rock4",
                                            "Ch5_Prop_Torch", "Ch5_Prop_RedCrystal", "Ch5_Prop_Chest");

            for (int stage = 1; stage <= 15; stage++)
            {
                int chapter = (stage - 1) / 3 + 1;
                string scenePath = $"Assets/Scenes/Stage_{stage:D2}.unity";
                var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

                Tilemap tmGround = FindTilemap("Tilemap_Ground");
                Tilemap tmWater  = FindTilemap("Tilemap_Water");
                Tilemap tmBridge = FindTilemap("Tilemap_BridgeAndSpots");
                Tilemap tmDecor  = FindTilemap("Tilemap_Decor");
                Tilemap tmTrees  = FindTilemap("Tilemap_Trees");

                if (tmGround == null) continue;

                var blocked = new HashSet<Vector2Int>();
                var roadCells = new HashSet<Vector2Int>();

                // Detect road cells from existing Ground tilemap
                for (int x = -18; x <= 17; x++)
                {
                    for (int y = -10; y <= 9; y++)
                    {
                        var cell = new Vector3Int(x, y, 0);
                        TileBase g = tmGround.GetTile(cell);
                        bool isRoad = g != null && (g.name.Contains("Dirt") || g.name.Contains("_Road"));
                        if (isRoad)
                        {
                            roadCells.Add(new Vector2Int(x, y));
                            blocked.Add(new Vector2Int(x, y));
                        }
                        if (tmWater != null && tmWater.GetTile(cell) != null) blocked.Add(new Vector2Int(x, y));
                        if (tmBridge != null && tmBridge.GetTile(cell) != null) blocked.Add(new Vector2Int(x, y));
                    }
                }

                // Protect all Build Spots (+ tile above for hero visibility)
                foreach (var spot in UnityEngine.Object.FindObjectsByType<TDBuildSpot>())
                {
                    if (spot == null) continue;
                    int sx = Mathf.FloorToInt(spot.transform.position.x);
                    int sy = Mathf.FloorToInt(spot.transform.position.y);
                    blocked.Add(new Vector2Int(sx, sy));
                    blocked.Add(new Vector2Int(sx, sy + 1));
                }

                var rng = new System.Random(stage * 9137 + chapter * 541);

                // Swap ground & road tilesets for Chapters 2, 3, 4, and 5! (Chapter 1 keeps sunny Pipoya Village)
                if (chapter == 2)
                {
                    tmGround.color = Color.white;
                    if (tmDecor != null) tmDecor.ClearAllTiles();
                    if (tmTrees != null) tmTrees.ClearAllTiles();
                    for (int x = -18; x <= 17; x++)
                        for (int y = -10; y <= 9; y++)
                        {
                            var cell = new Vector3Int(x, y, 0);
                            if (roadCells.Contains(new Vector2Int(x, y))) tmGround.SetTile(cell, ch2Road);
                            else
                            {
                                double r = rng.NextDouble();
                                tmGround.SetTile(cell, r < 0.14 ? ch2Flower : (r < 0.55 ? ch2Grass1 : ch2Grass2));
                            }
                        }
                }
                else if (chapter == 3)
                {
                    // Distinct Dark Misty Swamp (NO Pipoya green meadow!)
                    tmGround.color = Color.white;
                    if (tmWater != null) tmWater.color = new Color(0.28f, 0.72f, 0.45f, 1f); // Glowing murky bog water!
                    if (tmDecor != null) tmDecor.ClearAllTiles();
                    if (tmTrees != null) tmTrees.ClearAllTiles();
                    for (int x = -18; x <= 17; x++)
                        for (int y = -10; y <= 9; y++)
                        {
                            var cell = new Vector3Int(x, y, 0);
                            if (roadCells.Contains(new Vector2Int(x, y))) tmGround.SetTile(cell, ch3Road);
                            else tmGround.SetTile(cell, rng.NextDouble() < 0.45 ? ch3Swamp1 : ch3Swamp2);
                        }
                }
                else if (chapter == 4)
                {
                    // Crisp White-Blue Snow Mountain
                    tmGround.color = Color.white;
                    if (tmWater != null) tmWater.color = new Color(0.55f, 0.88f, 1.0f, 1f);
                    if (tmDecor != null) tmDecor.ClearAllTiles();
                    if (tmTrees != null) tmTrees.ClearAllTiles();
                    for (int x = -18; x <= 17; x++)
                        for (int y = -10; y <= 9; y++)
                        {
                            var cell = new Vector3Int(x, y, 0);
                            tmGround.SetTile(cell, roadCells.Contains(new Vector2Int(x, y)) ? ch4Road : ch4Snow);
                        }
                }
                else if (chapter == 5)
                {
                    tmGround.color = new Color(0.84f, 0.72f, 0.75f, 1f);
                    if (tmWater != null) tmWater.color = new Color(1.00f, 0.34f, 0.12f, 1f);
                    if (tmDecor != null) tmDecor.ClearAllTiles();
                    if (tmTrees != null) tmTrees.ClearAllTiles();
                    for (int x = -18; x <= 17; x++)
                        for (int y = -10; y <= 9; y++)
                        {
                            var cell = new Vector3Int(x, y, 0);
                            if (roadCells.Contains(new Vector2Int(x, y))) tmGround.SetTile(cell, ch5Road);
                            else tmGround.SetTile(cell, rng.NextDouble() < 0.32 ? ch5Ground2 : ch5Ground1);
                        }
                }

                // Chapter 1 keeps Pipoya trees & decor: mark EVERY existing Pipoya tree/decor cell as blocked so ZERO props overlap them!
                if (chapter == 1)
                {
                    for (int x = -18; x <= 17; x++)
                        for (int y = -10; y <= 9; y++)
                        {
                            var cell = new Vector3Int(x, y, 0);
                            if ((tmTrees != null && tmTrees.GetTile(cell) != null) ||
                                (tmDecor != null && tmDecor.GetTile(cell) != null))
                            {
                                blocked.Add(new Vector2Int(x, y));
                            }
                        }
                }

                // Clear any previous BiomeProps container and recreate with ZERO overlaps!
                GameObject oldRoot = GameObject.Find("BiomeProps");
                if (oldRoot != null) UnityEngine.Object.DestroyImmediate(oldRoot);
                GameObject propRoot = new GameObject("BiomeProps");

                // Pass 1: Large props (houses, trees, giant stalagmites) — reserve FULL footprint so nothing overlaps!
                int housesPlaced = 0;
                for (int y = 7; y >= -9; y -= 2)
                {
                    for (int x = -16; x <= 15; x += 2)
                    {
                        var p = new Vector2Int(x, y);
                        if (blocked.Contains(p)) continue;

                        bool isBorder = (x <= -14 || x >= 13 || y >= 6 || y <= -8);
                        double roll = rng.NextDouble();

                        if (chapter == 2)
                        {
                            if (roll < (isBorder ? 0.80 : 0.52) && IsFootprintFree(p, blocked, -1, 1, 0, 1))
                            {
                                SpawnProp(propRoot.transform, Pick(ch2Trees, rng), x + 0.5f, y + 0.15f, 0.80f, Color.white);
                                MarkFootprint(p, blocked, -1, 1, 0, 1);
                            }
                        }
                        else if (chapter == 3)
                        {
                            if (roll < (isBorder ? 0.72 : 0.48) && IsFootprintFree(p, blocked, 0, 1, 0, 1))
                            {
                                SpawnProp(propRoot.transform, Pick(ch3Large, rng), x + 0.5f, y + 0.15f, 0.88f, new Color(0.65f, 0.88f, 0.72f, 1f));
                                MarkFootprint(p, blocked, 0, 1, 0, 1);
                            }
                        }
                        else if (chapter == 4)
                        {
                            // Keep cottages strictly inside frame (x in -14..12, y in -7..5) with generous footprint!
                            if (housesPlaced < 3 && x >= -14 && x <= 12 && y >= -7 && y <= 5 && isBorder && roll < 0.35 && IsFootprintFree(p, blocked, -1, 2, 0, 2))
                            {
                                SpawnProp(propRoot.transform, Pick(ch4Houses, rng), x + 0.5f, y + 0.1f, 0.72f, Color.white);
                                MarkFootprint(p, blocked, -1, 2, 0, 2);
                                housesPlaced++;
                            }
                            else if (roll < (isBorder ? 0.82 : 0.56) && IsFootprintFree(p, blocked, 0, 1, 0, 1))
                            {
                                SpawnProp(propRoot.transform, Pick(ch4Trees, rng), x + 0.5f, y + 0.15f, 0.88f, Color.white);
                                MarkFootprint(p, blocked, 0, 1, 0, 1);
                            }
                        }
                        else if (chapter == 5)
                        {
                            if (roll < (isBorder ? 0.75 : 0.50) && IsFootprintFree(p, blocked, 0, 1, 0, 1))
                            {
                                SpawnProp(propRoot.transform, Pick(ch5Large, rng), x + 0.5f, y + 0.15f, 0.88f, Color.white);
                                MarkFootprint(p, blocked, 0, 1, 0, 1);
                            }
                        }
                    }
                }

                // Pass 2: Small 1x1 props on strictly FREE single tiles (zero overlap with trees, roads, rivers, or other props!)
                Sprite[] filler = chapter == 1 ? ch1ExtraSmall
                                : chapter == 2 ? ch2Props
                                : chapter == 3 ? ch3Small
                                : chapter == 4 ? ch4Small
                                : ch5Small;

                double density = chapter == 1 ? 0.58 : 0.62;
                for (int y = 8; y >= -9; y--)
                {
                    for (int x = -17; x <= 16; x++)
                    {
                        var p = new Vector2Int(x, y);
                        if (blocked.Contains(p)) continue;
                        if (rng.NextDouble() < density)
                        {
                            SpawnProp(propRoot.transform, Pick(filler, rng), x + 0.5f, y + 0.28f, 0.78f, Color.white);
                            blocked.Add(p);
                        }
                    }
                }

                EditorSceneManager.SaveScene(scene);
            }

            EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity", OpenSceneMode.Single);
            AssetDatabase.SaveAssets();
            Debug.Log("[ChapterBiomeDecorator] Rebuilt all 15 stages with zero overlapping props & distinct 5-chapter biomes!");
        }

        private static bool IsFootprintFree(Vector2Int p, HashSet<Vector2Int> blocked, int dx0, int dx1, int dy0, int dy1)
        {
            for (int dx = dx0; dx <= dx1; dx++)
                for (int dy = dy0; dy <= dy1; dy++)
                {
                    int nx = p.x + dx, ny = p.y + dy;
                    if (nx < -17 || nx > 16 || ny < -9 || ny > 8) return false;
                    if (blocked.Contains(new Vector2Int(nx, ny))) return false;
                }
            return true;
        }

        private static void MarkFootprint(Vector2Int p, HashSet<Vector2Int> blocked, int dx0, int dx1, int dy0, int dy1)
        {
            for (int dx = dx0; dx <= dx1; dx++)
                for (int dy = dy0; dy <= dy1; dy++)
                    blocked.Add(new Vector2Int(p.x + dx, p.y + dy));
        }

        private static Sprite Pick(Sprite[] arr, System.Random rng)
        {
            if (arr == null || arr.Length == 0) return null;
            return arr[rng.Next(arr.Length)];
        }

        private static void SpawnProp(Transform parent, Sprite sp, float x, float y, float scale, Color tint)
        {
            if (sp == null) return;
            GameObject go = new GameObject(sp.name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(x, y, 0f);
            go.transform.localScale = new Vector3(scale, scale, 1f);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.color = tint;
            sr.sortingOrder = -4 + Mathf.Clamp(Mathf.RoundToInt((10f - y) * 0.1f), 0, 2);
        }

        private static Tilemap FindTilemap(string name)
        {
            GameObject go = GameObject.Find(name);
            return go != null ? go.GetComponent<Tilemap>() : null;
        }

        private static Sprite[] LoadSprites(params string[] names)
        {
            var list = new List<Sprite>();
            foreach (string n in names)
            {
                Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>($"{ChapterArtDir}/{n}.png");
                if (s != null) list.Add(s);
            }
            return list.ToArray();
        }

        private static Tile MakeTile(string spriteName)
        {
            string imgPath = $"{ChapterArtDir}/{spriteName}.png";
            AssetDatabase.ImportAsset(imgPath, ImportAssetOptions.ForceUpdate);
            Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(imgPath);

            string tilePath = $"{ChapterTileDir}/{spriteName}.asset";
            Tile existing = AssetDatabase.LoadAssetAtPath<Tile>(tilePath);
            if (existing != null)
            {
                existing.sprite = sp;
                EditorUtility.SetDirty(existing);
                return existing;
            }
            Tile t = ScriptableObject.CreateInstance<Tile>();
            t.sprite = sp;
            AssetDatabase.CreateAsset(t, tilePath);
            return t;
        }

        private static void ConfigureChapterTextures()
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { ChapterArtDir });
            foreach (string g in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(g);
                TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
                if (ti == null) continue;

                string file = Path.GetFileNameWithoutExtension(path);
                bool isTile = file.Contains("_Tile_");
                bool isBig  = file.Contains("Tree") || file.Contains("House") || file.Contains("SpikeBig");

                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.spritePixelsPerUnit = isTile ? 32f : (isBig ? 44f : 32f);
                ti.filterMode = FilterMode.Point;
                ti.textureCompression = TextureImporterCompression.Uncompressed;
                ti.mipmapEnabled = false;
                ti.alphaIsTransparency = true;
                ti.spritePivot = isTile ? new Vector2(0.5f, 0.5f) : new Vector2(0.5f, 0.15f);
                ti.SaveAndReimport();
            }
        }
    }
}
