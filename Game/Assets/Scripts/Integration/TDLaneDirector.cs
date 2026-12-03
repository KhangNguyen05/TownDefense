using System.Collections.Generic;
using Unity.InferenceEngine;
using UnityEngine;

namespace TowerDefense.Gameplay
{
    /// <summary>
    /// AI Wave Director (deep learning). For every enemy that is not pinned to a lane, the neural
    /// network trained in ml/train_director.py estimates the chance it leaks through each lane,
    /// and the enemy is sent to the weakest lane. Features must match ml/train_director.py exactly.
    /// </summary>
    public class TDLaneDirector : System.IDisposable
    {
        const int NFeat = 7;
        readonly Worker worker;
        readonly float[] input = new float[NFeat];
        readonly Dictionary<TDEnemy, int> enemyLane = new();

        public static bool UserEnabled = true;        // toggle in the Online menu
        public bool Ready => worker != null;
        public bool Active => Ready && UserEnabled && TDCloudConfig.AiDirectorEnabled;

        // For the HUD
        public float[] LastProbs { get; private set; } = new float[0];
        public int LastLane { get; private set; } = -1;
        public string LastEnemy { get; private set; } = "";
        public int Decisions { get; private set; }

        public TDLaneDirector()
        {
            var asset = Resources.Load<ModelAsset>("AI/lane_director");
            if (asset == null) { Debug.LogWarning("[AI] lane_director.onnx not found in Resources/AI"); return; }
            worker = new Worker(ModelLoader.Load(asset), BackendType.CPU);
        }

        public void Dispose() => worker?.Dispose();

        public void Track(TDEnemy e, int lane) { if (e != null && lane >= 0) enemyLane[e] = lane; }
        public void Untrack(TDEnemy e) => enemyLane.Remove(e);

        /// <summary>Pick a lane for a new enemy. Returns -1 to fall back to the game's round robin.</summary>
        public int ChooseLane(List<Vector3[]> lanes, EnemyBlueprint bp, float hpMult, float speedMult)
        {
            if (!Active || lanes.Count < 2) return -1;
            float hp = Mathf.Max(1f, bp.maxHp * hpMult);
            float speed = Mathf.Max(0.2f, bp.moveSpeed * Mathf.Max(0.25f, speedMult));
            var defenders = Object.FindObjectsByType<TDDefender>();

            var probs = new float[lanes.Count];
            int best = 0;
            for (int i = 0; i < lanes.Count; i++)
            {
                probs[i] = Predict(Features(lanes[i], i, hp, speed, bp.isFlying, defenders));
                if (probs[i] > probs[best]) best = i;
            }
            if (UnityEngine.Random.value < TDCloudConfig.AiExplore) best = UnityEngine.Random.Range(0, lanes.Count); // stay unpredictable
            LastProbs = probs; LastLane = best; LastEnemy = bp.displayName ?? bp.id; Decisions++;
            return best;
        }

        float[] Features(Vector3[] path, int laneIdx, float hp, float speed, bool flying, TDDefender[] defenders)
        {
            float length = 0f;
            for (int i = 1; i < path.Length; i++) length += Vector2.Distance(path[i - 1], path[i]);

            float expDmg = 0f; int covering = 0;
            float atkSpeed = Mathf.Max(0.25f, TDProgressManager.AttackSpeedMultiplier * TDGameManager.RunAttackSpeedMult);
            foreach (var d in defenders)
            {
                if (d == null || (flying && !d.EffectiveCanHitAir)) continue;
                float inRange = LengthInRange(path, d.transform.position, d.EffectiveRange);
                if (inRange <= 0f) continue;
                covering++;
                float cooldown = Mathf.Max(0.18f, d.attackCooldown / atkSpeed);
                expDmg += d.EffectiveDamage / cooldown * (inRange / speed);
            }

            int alive = 0; float aliveHp = 0f;
            foreach (var kv in enemyLane)
            {
                if (kv.Value != laneIdx || kv.Key == null || !kv.Key.IsAlive) continue;
                alive++; aliveHp += kv.Key.CurrentHp;
            }

            input[0] = Mathf.Log(1f + expDmg / hp);
            input[1] = covering / 8f;
            input[2] = (length / speed) / 40f;
            input[3] = alive / 20f;
            input[4] = Mathf.Log(1f + aliveHp / hp) / 4f;
            input[5] = flying ? 1f : 0f;
            input[6] = Mathf.Log(1f + hp) / 6f;
            return input;
        }

        static float LengthInRange(Vector3[] path, Vector2 center, float r)
        {
            float total = 0f, r2 = r * r;
            for (int i = 1; i < path.Length; i++)
            {
                Vector2 a = path[i - 1], b = path[i];
                float seg = Vector2.Distance(a, b);
                int steps = Mathf.Max(1, Mathf.CeilToInt(seg / 0.25f));
                for (int s = 0; s < steps; s++)
                {
                    var p = Vector2.Lerp(a, b, (s + 0.5f) / steps);
                    if ((p - center).sqrMagnitude <= r2) total += seg / steps;
                }
            }
            return total;
        }

        float Predict(float[] f)
        {
            using var t = new Tensor<float>(new TensorShape(1, NFeat), f);
            worker.Schedule(t);
            return (worker.PeekOutput() as Tensor<float>).DownloadToArray()[0];
        }

        /// <summary>Small HUD box (IMGUI, inside TDGameManager.OnGUI scaled space).</summary>
        public void DrawHud(float hudW, float hudH, int laneCount)
        {
            if (laneCount < 2) return;
            var style = new GUIStyle(TDUiTheme.Label) { fontSize = 13, fontStyle = FontStyle.Bold, wordWrap = false };
            string text;
            if (!Active) text = TDLoc.T("AI Chỉ Huy: TẮT", "AI Director: OFF");
            else if (LastLane < 0) text = TDLoc.T("AI Chỉ Huy: đang quan sát...", "AI Director: watching...");
            else
            {
                text = TDLoc.T($"AI Chỉ Huy → Đường {LastLane + 1}", $"AI Director → Lane {LastLane + 1}");
                for (int i = 0; i < LastProbs.Length; i++)
                    text += $"   {TDLoc.T("Đ", "L")}{i + 1}: {LastProbs[i] * 100f:0}%";
            }
            var size = style.CalcSize(new GUIContent(text));
            var rect = new Rect(10f, hudH - 40f, size.x + 24f, 30f);
            GUI.Box(rect, "", TDUiTheme.PanelBox);
            GUI.Label(new Rect(rect.x + 12f, rect.y + 5f, size.x, 22f), text, style);
        }
    }
}
