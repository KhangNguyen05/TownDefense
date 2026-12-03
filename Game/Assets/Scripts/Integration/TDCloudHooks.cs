using UnityEngine;

namespace TowerDefense.Gameplay
{
    /// <summary>Added to every stage by TDGameManager: live telemetry to Adafruit (via backend) + run report at the end.</summary>
    public class TDCloudHooks : MonoBehaviour
    {
        TDGameManager gm;
        float timer, startTime;
        bool reported;

        void Start()
        {
            gm = GetComponent<TDGameManager>();
            startTime = Time.time;
            if (!TDCloud.LoggedIn) _ = TDCloud.LoadConfig(); // config is public, works offline-login too
        }

        void Update()
        {
            if (gm == null) return;
            if (gm.IsStageFinished)
            {
                if (!reported) { reported = true; Report(); }
                return;
            }
            timer -= Time.unscaledDeltaTime;
            if (timer > 0) return;
            timer = 2f; // backend throttles to Adafruit's 30 points/min
            _ = TDCloud.Telemetry(new TDTelemetry { wave = gm.CurrentWave, base_hp = gm.BaseHp, gold = gm.Gold, enemies_alive = gm.AliveEnemies });
        }

        async void Report()
        {
            var run = new TDRunData
            {
                stage = gm.IsEndless ? 0 : gm.StageNumber,
                endless = gm.IsEndless,
                won = gm.IsStageWon,
                stars = gm.EarnedStars,
                wave_reached = gm.CurrentWave,
                base_hp = gm.BaseHp,
                leaks = gm.Leaks,
                duration_sec = Time.time - startTime,
                ai_director = gm.Director != null && gm.Director.Active,
                ar_mode = TDArBridge.Active,
            };
            Debug.Log("[Cloud] run " + JsonUtility.ToJson(run));
            if (!TDCloud.LoggedIn) return;
            bool ok = await TDCloud.PostRun(run);
            if (ok) await TDCloud.PushSave(TDCloudSave.Export()); // auto cloud save after each stage
        }
    }
}
