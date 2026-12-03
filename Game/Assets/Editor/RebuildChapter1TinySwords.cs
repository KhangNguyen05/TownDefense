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
    public static class RebuildChapter1TinySwords
    {
        private const string ChapterArtDir = "Assets/Art/Tilesets/Chapters";
        private const string ChapterTileDir = "Assets/Tiles/Chapters";

        [MenuItem("TowerDefense/Rebuild Chapter 1 with Tiny Swords")]
        public static void Run()
        {
            ConfigureCh1Textures();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            if (!AssetDatabase.IsValidFolder("Assets/Tiles"))
                AssetDatabase.CreateFolder("Assets", "Tiles");
            if (!AssetDatabase.IsValidFolder(ChapterTileDir))
                AssetDatabase.CreateFolder("Assets/Tiles", "Chapters");

            MakeTile("Ch1_Tile_Grass1");
            MakeTile("Ch1_Tile_Grass2");
            MakeTile("Ch1_Tile_Road");
            AssetDatabase.SaveAssets();

            for (int stage = 1; stage <= 3; stage++)
            {
                string scenePath = $"Assets/Scenes/Stage_{stage:D2}.unity";
                var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

                // Always load TileBase & Sprites AFTER OpenScene(Single) in Unity 6!
                TileBase ch1Grass1 = AssetDatabase.LoadAssetAtPath<TileBase>($"{ChapterTileDir}/Ch1_Tile_Grass1.asset");
                TileBase ch1Grass2 = AssetDatabase.LoadAssetAtPath<TileBase>($"{ChapterTileDir}/Ch1_Tile_Grass2.asset");
                TileBase ch1Road   = AssetDatabase.LoadAssetAtPath<TileBase>($"{ChapterTileDir}/Ch1_Tile_Road.asset");

                if (ch1Grass1 == null || ch1Grass2 == null || ch1Road == null)
                {
                    Debug.LogError("[RebuildChapter1TinySwords] Missing Ch1 tile assets!");
                    return;
                }

                Sprite[] houses = LoadSprites("Ch1_Prop_House1", "Ch1_Prop_House2");
                Sprite[] trees  = LoadSprites("Ch1_Prop_Tree1", "Ch1_Prop_Tree2", "Ch1_Prop_Tree3");
                Sprite[] smalls = LoadSprites("Ch1_Prop_Bush1", "Ch1_Prop_Bush2", "Ch1_Prop_Rock1", "Ch1_Prop_Rock2", "Ch1_Prop_Wood", "Ch1_Prop_GoldRock");

                Tilemap tmGround = FindTilemap("Tilemap_Ground");
                Tilemap tmWater  = FindTilemap("Tilemap_Water");
                Tilemap tmBridge = FindTilemap("Tilemap_BridgeAndSpots");
                Tilemap tmDecor  = FindTilemap("Tilemap_Decor");
                Tilemap tmTrees  = FindTilemap("Tilemap_Trees");
                Tilemap tmTreesB = FindTilemap("Tilemap_TreesAndBuildings");

                if (tmGround == null) continue;

                var blocked = new HashSet<Vector2Int>();
                var roadCells = new HashSet<Vector2Int>();

                // 1. Preserve exact existing road cells from Tilemap_Ground (check wide range)
                for (int x = -19; x <= 18; x++)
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

                // Fallback: also mark cells along TDGameManager waypoints using tmGround.WorldToCell
                TDGameManager gm = UnityEngine.Object.FindAnyObjectByType<TDGameManager>();
                if (gm != null && gm.waypoints != null && gm.waypoints.Length >= 2)
                {
                    for (int i = 0; i < gm.waypoints.Length - 1; i++)
                    {
                        Vector3 a = gm.waypoints[i];
                        Vector3 b = gm.waypoints[i + 1];
                        float dist = Vector3.Distance(a, b);
                        int steps = Mathf.Max(1, Mathf.CeilToInt(dist * 4f));
                        for (int s = 0; s <= steps; s++)
                        {
                            Vector3 p = Vector3.Lerp(a, b, (float)s / steps);
                            Vector3Int c = tmGround.WorldToCell(p);
                            var v = new Vector2Int(c.x, c.y);
                            roadCells.Add(v);
                            blocked.Add(v);
                        }
                    }
                }

                // 2. Protect all Build Spots (+ 1 tile above so tall canopies never cover heroes)
                var spotCells = new HashSet<Vector2Int>();
                foreach (var spot in UnityEngine.Object.FindObjectsByType<TDBuildSpot>())
                {
                    if (spot == null) continue;
                    Vector3Int c = tmGround.WorldToCell(spot.transform.position);
                    spotCells.Add(new Vector2Int(c.x, c.y));
                    blocked.Add(new Vector2Int(c.x, c.y));
                    blocked.Add(new Vector2Int(c.x, c.y + 1));
                }

                // 2b. Fill ONLY exact 1-2 tile grass notches left behind by removed bridges (single pass, never fills 3-tile U-turn pockets!)
                var toFill = new List<Vector2Int>();
                for (int x = -18; x <= 17; x++)
                {
                    for (int y = -9; y <= 8; y++)
                    {
                        var c = new Vector2Int(x, y);
                        if (roadCells.Contains(c) || spotCells.Contains(c)) continue;
                        bool adjY = roadCells.Contains(new Vector2Int(x, y - 1)) || roadCells.Contains(new Vector2Int(x, y + 1));
                        if (!adjY) continue;

                        // Case 1: 1-tile notch (road on x-1 AND x+1)
                        if (roadCells.Contains(new Vector2Int(x - 1, y)) && roadCells.Contains(new Vector2Int(x + 1, y)))
                        {
                            toFill.Add(c);
                        }
                        // Case 2: 2-tile notch starting at x (road on x-1 AND x+2, and x+1 is also grass with road above/below)
                        else if (roadCells.Contains(new Vector2Int(x - 1, y)) &&
                                 !roadCells.Contains(new Vector2Int(x + 1, y)) &&
                                 roadCells.Contains(new Vector2Int(x + 2, y)) &&
                                 (roadCells.Contains(new Vector2Int(x + 1, y - 1)) || roadCells.Contains(new Vector2Int(x + 1, y + 1))))
                        {
                            toFill.Add(c);
                            toFill.Add(new Vector2Int(x + 1, y));
                        }
                    }
                }
                foreach (var c in toFill) { roadCells.Add(c); blocked.Add(c); }

                // 3. Clear ALL old Pipoya decor, trees, and buildings completely!
                foreach (Tilemap tm in UnityEngine.Object.FindObjectsByType<Tilemap>())
                {
                    if (tm == null) continue;
                    if (tm == tmGround || tm == tmWater || tm == tmBridge) continue;
                    tm.ClearAllTiles();
                    tm.CompressBounds();
                }

                // 3b. Remove Bridges & old Farm Soil plots from Tilemap_BridgeAndSpots (keep ONLY BuildSpot pedestals, with 0 refCount holes!)
                if (tmBridge != null)
                {
                    var keepCells = new List<(Vector3Int pos, TileBase tile)>();
                    foreach (var pos in tmBridge.cellBounds.allPositionsWithin)
                    {
                        TileBase t = tmBridge.GetTile(pos);
                        if (t != null && !t.name.Contains("Bridge") && !t.name.Contains("Soil"))
                            keepCells.Add((pos, t));
                    }
                    tmBridge.ClearAllTiles();
                    foreach (var item in keepCells)
                        tmBridge.SetTile(item.pos, item.tile);
                    tmBridge.CompressBounds();
                }

                // 4. Repaint Tilemap_Ground cleanly (x = -19..18, y = -10..9 -> 760 tiles, zero right-edge gap!)
                var rng = new System.Random(stage * 7331 + 101);
                tmGround.ClearAllTiles();
                tmGround.color = Color.white;
                int painted = 0;
                for (int x = -19; x <= 18; x++)
                {
                    for (int y = -10; y <= 9; y++)
                    {
                        var cell = new Vector3Int(x, y, 0);
                        TileBase t = roadCells.Contains(new Vector2Int(x, y))
                            ? ch1Road
                            : (rng.NextDouble() < 0.65 ? ch1Grass1 : ch1Grass2);
                        tmGround.SetTile(cell, t);
                        painted++;
                    }
                }
                tmGround.CompressBounds();

                // 5. Recreate BiomeProps container cleanly (use tmGround.CellToWorld so props NEVER offset onto roads!)
                GameObject oldProps = GameObject.Find("BiomeProps");
                if (oldProps != null) UnityEngine.Object.DestroyImmediate(oldProps);
                GameObject propRoot = new GameObject("BiomeProps");

                // Pass A: Place 3 scattered Village Houses with wide spacing (>= 8 tiles apart, strict 3x3 footprint!)
                var placedHouses = new List<Vector2Int>();
                int maxHouses = 3;
                for (int y = 5; y >= -6 && placedHouses.Count < maxHouses; y--)
                {
                    for (int x = -13; x <= 11 && placedHouses.Count < maxHouses; x++)
                    {
                        var p = new Vector2Int(x, y);
                        // Ensure well-spaced scattered cottages
                        bool tooClose = false;
                        foreach (var h in placedHouses)
                        {
                            if (Vector2Int.Distance(h, p) < 9.0f) { tooClose = true; break; }
                        }
                        if (tooClose) continue;

                        if (IsFootprintFree(p, blocked, -1, 1, -1, 2) && rng.NextDouble() < 0.28)
                        {
                            Vector3 wp = tmGround.CellToWorld(new Vector3Int(x, y, 0));
                            SpawnProp(propRoot.transform, Pick(houses, rng), wp.x + 0.5f, wp.y + 0.35f, 1.0f);
                            MarkFootprint(p, blocked, -1, 1, 0, 2);
                            placedHouses.Add(p);
                        }
                    }
                }
                int houseCount = placedHouses.Count;

                // Pass B: Perimeter Forest Groves — trees form neat surrounding clusters around the outer edges!
                int treeCount = 0;
                for (int y = 8; y >= -8; y--)
                {
                    for (int x = -17; x <= 15; x++)
                    {
                        bool isOuterRing = (y >= 6 || y <= -7 || x <= -13 || x >= 11);
                        if (!isOuterRing) continue; // Keep interior clean for rocks, bushes & cottages!

                        var p = new Vector2Int(x, y);
                        if (IsFootprintFree(p, blocked, 0, 1, 0, 1) && rng.NextDouble() < 0.78)
                        {
                            Vector3 wp = tmGround.CellToWorld(new Vector3Int(x, y, 0));
                            SpawnProp(propRoot.transform, Pick(trees, rng), wp.x + 1.0f, wp.y + 0.38f, 1.0f);
                            MarkFootprint(p, blocked, 0, 1, 0, 1);
                            treeCount++;
                        }
                    }
                }

                // Pass C: Clean inner meadow props (rocks, bushes, wood logs, gold stones) inside the map!
                int smallCount = 0;
                for (int y = 8; y >= -9; y--)
                {
                    for (int x = -17; x <= 16; x++)
                    {
                        var p = new Vector2Int(x, y);
                        if (blocked.Contains(p)) continue;
                        bool isOuterRing = (y >= 6 || y <= -7 || x <= -13 || x >= 11);
                        double chance = isOuterRing ? 0.28 : 0.36;
                        if (rng.NextDouble() < chance)
                        {
                            Vector3 wp = tmGround.CellToWorld(new Vector3Int(x, y, 0));
                            SpawnProp(propRoot.transform, Pick(smalls, rng), wp.x + 0.5f, wp.y + 0.32f, 0.84f);
                            blocked.Add(p);
                            smallCount++;
                        }
                    }
                }

                // Match camera background to Tiny Swords grass green so no dark border ever appears
                Camera cam = UnityEngine.Object.FindAnyObjectByType<Camera>();
                if (cam != null)
                {
                    cam.backgroundColor = new Color(0.45f, 0.62f, 0.26f, 1f);
                }

                EditorSceneManager.SaveScene(scene);
                Debug.Log($"[RebuildChapter1TinySwords] Stage_{stage:D2}: painted={painted} tiles, houses={houseCount}, trees={treeCount}, small={smallCount}");
            }

            EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity", OpenSceneMode.Single);
            AssetDatabase.SaveAssets();
        }

        private static bool IsFootprintFree(Vector2Int p, HashSet<Vector2Int> blocked, int dx0, int dx1, int dy0, int dy1)
        {
            for (int dx = dx0; dx <= dx1; dx++)
            {
                for (int dy = dy0; dy <= dy1; dy++)
                {
                    int nx = p.x + dx;
                    int ny = p.y + dy;
                    if (nx < -17 || nx > 16 || ny < -9 || ny > 9) return false;
                    if (blocked.Contains(new Vector2Int(nx, ny))) return false;
                }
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

        private static void SpawnProp(Transform parent, Sprite sp, float x, float y, float scale)
        {
            if (sp == null) return;
            GameObject go = new GameObject(sp.name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(x, y, 0f);
            go.transform.localScale = new Vector3(scale, scale, 1f);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.color = Color.white;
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

        private static void ConfigureCh1Textures()
        {
            string[] guids = AssetDatabase.FindAssets("Ch1_ t:Texture2D", new[] { ChapterArtDir });
            foreach (string g in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(g);
                TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
                if (ti == null) continue;

                string file = Path.GetFileNameWithoutExtension(path);
                bool isTile = file.Contains("_Tile_");

                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.spritePixelsPerUnit = 32f;
                ti.filterMode = FilterMode.Point;
                ti.textureCompression = TextureImporterCompression.Uncompressed;
                ti.mipmapEnabled = false;
                ti.alphaIsTransparency = true;
                ti.spritePivot = isTile ? new Vector2(0.5f, 0.5f) : new Vector2(0.5f, 0.08f);
                ti.SaveAndReimport();
            }
        }
    }
}
