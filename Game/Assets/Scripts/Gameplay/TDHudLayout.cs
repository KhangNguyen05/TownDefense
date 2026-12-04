using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace TowerDefense.Gameplay
{
    /// <summary>
    /// Fixed-camera layout shared by every stage, Kingdom Rush style: the camera always shows the
    /// whole map (no zoom, no pan), the HUD floats over the map, and each floating block is put in a
    /// corner that covers neither an enemy path nor a build spot. If no corner is free the camera
    /// backs off a little and tries again, so the map shrinks into the (tiled) border.
    /// All rects are in HUD units (screen pixels / TDLoc.GetHudScale()), top-left origin, like IMGUI.
    /// </summary>
    public static class TDHudLayout
    {
        public const float Margin = 8f;
        public const float NpcSize = 76f, NpcGap = 10f;
        public const float AiChipW = 250f, AiChipH = 30f;

        public static Rect TopLeft, TopRight, Npc, AiChip;
        public static bool NpcVertical;
        public static float TopLeftWidth = 520f, TopRightWidth = 416f;
        public static int NpcCount;
        public static bool HasAiChip;
        public static int Version; // bumps when the layout changes
        public static int LastScore;  // overlaps left after the last solve (0 = nothing covered)
        public static float LastZoom = 1f; // how much the camera backed off to make room

        static readonly List<Rect> worldBlocks = new();
        static Rect mapWorld;
        static bool mapKnown;

        /// <summary>True when a screen position (pixels, bottom-left origin) is on a floating HUD block.</summary>
        public static bool Blocks(Vector2 screenPos)
        {
            float s = TDLoc.GetHudScale();
            var p = new Vector2(screenPos.x / s, (Screen.height - screenPos.y) / s);
            return TopLeft.Contains(p) || TopRight.Contains(p) || (NpcCount > 0 && Npc.Contains(p)) || (HasAiChip && AiChip.Contains(p));
        }

        // ---------------------------------------------------------------- map bounds + border

        /// <summary>Map area in world space, measured from the ground tilemap (before the border is added).</summary>
        public static Rect MapWorld(TDGameManager gm)
        {
            if (mapKnown) return mapWorld;
            var ground = FindTilemap("Tilemap_Ground");
            if (ground != null)
            {
                ground.CompressBounds();
                var b = ground.cellBounds;
                Vector3 min = ground.CellToWorld(new Vector3Int(b.xMin, b.yMin, 0));
                Vector3 max = ground.CellToWorld(new Vector3Int(b.xMax, b.yMax, 0));
                mapWorld = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
                ExtendBorder(ground, b, gm != null ? gm.Lanes : null);
            }
            else
            {
                mapWorld = new Rect(-22f, -12f, 44f, 24f);
            }
            mapKnown = true;
            return mapWorld;
        }

        public static void ResetForNewStage() { mapKnown = false; }

        static Tilemap FindTilemap(string name)
        {
            var go = GameObject.Find(name);
            return go != null ? go.GetComponent<Tilemap>() : null;
        }

        /// <summary>
        /// Tiles the area around the map so wide phones see ground instead of empty bars. Plain grass/sand
        /// is scattered from the map's most common tiles; anything else on the edge (a road, a river) is
        /// carried straight outward so it still leads off-screen.
        /// </summary>
        static void ExtendBorder(Tilemap ground, BoundsInt b, IReadOnlyList<Vector3[]> lanes)
        {
            const int padX = 24, padY = 10;
            var counts = new Dictionary<TileBase, int>();
            // Sample plain ground away from the paths: some maps paint their roads on this layer.
            foreach (var c in b.allPositionsWithin)
            {
                var t = ground.GetTile(c);
                if (t != null && !NearLane(ground.GetCellCenterWorld(c), lanes, 3f)) counts[t] = counts.TryGetValue(t, out int n) ? n + 1 : 1;
            }
            var common = new List<TileBase>(counts.Keys);
            common.Sort((a, c) => counts[c].CompareTo(counts[a]));
            if (common.Count > 3) common.RemoveRange(3, common.Count - 3);
            if (common.Count == 0) return;
            var commonSet = new HashSet<TileBase>(common);
            var rng = new System.Random(b.xMin * 73856093 ^ b.yMin * 19349663);

            var layers = new List<Tilemap> { ground };
            foreach (var n in new[] { "Tilemap_Road", "Tilemap_Water" }) { var tm = FindTilemap(n); if (tm != null) layers.Add(tm); }

            for (int x = b.xMin - padX; x < b.xMax + padX; x++)
                for (int y = b.yMin - padY; y < b.yMax + padY; y++)
                {
                    if (x >= b.xMin && x < b.xMax && y >= b.yMin && y < b.yMax) continue;
                    var src = new Vector3Int(Mathf.Clamp(x, b.xMin, b.xMax - 1), Mathf.Clamp(y, b.yMin, b.yMax - 1), 0);
                    var dst = new Vector3Int(x, y, 0);
                    foreach (var tm in layers)
                    {
                        var t = tm.GetTile(src);
                        if (tm == ground)
                        {
                            // Only a road that actually leaves the map is carried outward.
                            bool plain = t == null || commonSet.Contains(t) || !NearLane(ground.GetCellCenterWorld(src), lanes);
                            tm.SetTile(dst, plain ? common[rng.Next(common.Count)] : t);
                        }
                        else if (t != null)
                        {
                            tm.SetTile(dst, t);
                        }
                    }
                }
        }

        static bool NearLane(Vector3 p, IReadOnlyList<Vector3[]> lanes, float radius = 1.6f)
        {
            if (lanes == null) return false;
            foreach (var l in lanes)
                for (int i = 0; i + 1 < l.Length; i++)
                {
                    Vector2 a = l[i], c = l[i + 1], ab = c - a;
                    float t = ab.sqrMagnitude < 1e-6f ? 0f : Mathf.Clamp01(Vector2.Dot((Vector2)p - a, ab) / ab.sqrMagnitude);
                    if (Vector2.Distance(p, a + ab * t) < radius) return true;
                }
            return false;
        }

        // ---------------------------------------------------------------- obstacles

        static void CollectObstacles(TDGameManager gm, IReadOnlyList<Vector3[]> lanes)
        {
            worldBlocks.Clear();
            // Road is two tiles wide; keep a little extra clearance.
            const float half = 1.25f;
            foreach (var lane in lanes)
                for (int i = 0; i + 1 < lane.Length; i++)
                {
                    Vector2 a = lane[i], c = lane[i + 1];
                    int steps = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(a, c) / 0.5f));
                    for (int k = 0; k <= steps; k++)
                    {
                        Vector2 p = Vector2.Lerp(a, c, k / (float)steps);
                        worldBlocks.Add(new Rect(p.x - half, p.y - half, half * 2f, half * 2f));
                    }
                }
            if (gm.buildSpots != null)
                foreach (var s in gm.buildSpots)
                {
                    if (s == null) continue;
                    Vector2 p = s.transform.position;
                    // The pedestal plus the hero sprite standing on it.
                    worldBlocks.Add(new Rect(p.x - 0.7f, p.y - 0.7f, 1.4f, 2.4f));
                }
        }

        static Rect HudToWorld(Camera cam, Rect hud)
        {
            float s = TDLoc.GetHudScale();
            float z = -cam.transform.position.z;
            Vector3 a = cam.ScreenToWorldPoint(new Vector3(hud.xMin * s, Screen.height - hud.yMax * s, z));
            Vector3 b = cam.ScreenToWorldPoint(new Vector3(hud.xMax * s, Screen.height - hud.yMin * s, z));
            return Rect.MinMaxRect(a.x, a.y, b.x, b.y);
        }

        static int Hits(Camera cam, Rect hud)
        {
            Rect w = HudToWorld(cam, hud);
            int n = 0;
            foreach (var r in worldBlocks) if (r.Overlaps(w)) n++;
            return n;
        }

        // ---------------------------------------------------------------- solve

        /// <summary>Fits the camera to the map and places the floating HUD blocks. Returns the overlap count left.</summary>
        public static int Solve(Camera cam, TDGameManager gm, IReadOnlyList<Vector3[]> lanes, int npcCount, bool aiChip, bool arMode)
        {
            NpcCount = npcCount;
            HasAiChip = aiChip;
            Rect map = MapWorld(gm);
            float aspect = Mathf.Max(0.5f, cam.aspect);
            float baseSize = Mathf.Max(map.height * 0.5f + 0.2f, (map.width * 0.5f + 0.2f) / aspect);
            cam.transform.position = new Vector3(map.center.x, map.center.y, cam.transform.position.z);

            float s = TDLoc.GetHudScale();
            float hudW = Screen.width / s, hudH = Screen.height / s;
            TopLeft = new Rect(Margin, Margin, TopLeftWidth, 50f);
            TopRight = new Rect(hudW - Margin - TopRightWidth, Margin, TopRightWidth, 50f);

            float rowW = npcCount * NpcSize + Mathf.Max(0, npcCount - 1) * NpcGap + 16f, rowH = NpcSize + 16f;
            float colW = rowH, colH = rowW;
            var npcCandidates = new List<(Rect r, bool vertical)>
            {
                (new Rect(hudW - Margin - rowW, hudH - Margin - rowH, rowW, rowH), false), // bottom-right
                (new Rect(Margin, hudH - Margin - rowH, rowW, rowH), false),               // bottom-left
                (new Rect(hudW - Margin - colW, hudH - Margin - colH, colW, colH), true),  // right edge, low
                (new Rect(Margin, hudH - Margin - colH, colW, colH), true),                // left edge, low
                (new Rect(hudW - Margin - colW, (hudH - colH) * 0.5f + 30f, colW, colH), true),
                (new Rect(Margin, (hudH - colH) * 0.5f + 30f, colW, colH), true),
                (new Rect((hudW - rowW) * 0.5f, hudH - Margin - rowH, rowW, rowH), false), // bottom-centre
            };
            var aiCandidates = new List<Rect>
            {
                new Rect(Margin, hudH - Margin - AiChipH, AiChipW, AiChipH),
                new Rect(hudW - Margin - AiChipW, hudH - Margin - AiChipH, AiChipW, AiChipH),
                new Rect(Margin, Margin + 58f, AiChipW, AiChipH),
                new Rect(hudW - Margin - AiChipW, Margin + 58f, AiChipW, AiChipH),
                new Rect(Margin, hudH * 0.5f, AiChipW, AiChipH),
                new Rect(hudW - Margin - AiChipW, hudH * 0.5f, AiChipW, AiChipH),
            };

            // In AR the HUD sits on the phone screen, not on the table board: nothing to dodge.
            if (arMode)
            {
                cam.orthographicSize = baseSize;
                LastScore = 0; LastZoom = 1f;
                (Npc, NpcVertical) = npcCandidates[0];
                AiChip = aiCandidates[0];
                Version++;
                return 0;
            }

            CollectObstacles(gm, lanes);
            int bestScore = int.MaxValue; float bestSize = baseSize;
            Rect bestNpc = npcCandidates[0].r, bestAi = aiCandidates[0]; bool bestVert = false;
            for (int step = 0; step <= 8; step++)
            {
                cam.orthographicSize = baseSize * (1f + 0.045f * step);
                int score = Hits(cam, TopLeft) + Hits(cam, TopRight);

                Rect npc = npcCandidates[0].r; bool vert = false;
                if (npcCount > 0)
                {
                    int bestN = int.MaxValue;
                    foreach (var (r, v) in npcCandidates)
                    {
                        if (r.Overlaps(TopLeft) || r.Overlaps(TopRight)) continue;
                        int h = Hits(cam, r);
                        if (h < bestN) { bestN = h; npc = r; vert = v; if (h == 0) break; }
                    }
                    score += bestN == int.MaxValue ? 99 : bestN;
                }

                Rect ai = aiCandidates[0];
                if (aiChip)
                {
                    int bestA = int.MaxValue;
                    foreach (var r in aiCandidates)
                    {
                        if (r.Overlaps(TopLeft) || r.Overlaps(TopRight) || (npcCount > 0 && r.Overlaps(npc))) continue;
                        int h = Hits(cam, r);
                        if (h < bestA) { bestA = h; ai = r; if (h == 0) break; }
                    }
                    score += bestA == int.MaxValue ? 99 : bestA;
                }

                if (score < bestScore) { bestScore = score; bestSize = cam.orthographicSize; bestNpc = npc; bestVert = vert; bestAi = ai; }
                if (score == 0) break;
            }
            cam.orthographicSize = bestSize;
            Npc = bestNpc; NpcVertical = bestVert; AiChip = bestAi;
            LastScore = bestScore; LastZoom = bestSize / baseSize;
            Version++;
            return bestScore;
        }
    }
}
