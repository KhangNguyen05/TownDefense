using System;
using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace TowerDefense.Gameplay
{
    /// <summary>Shared settings, defaults below, overridden by GET /api/config so every device plays the same rules.</summary>
    public static class TDCloudConfig
    {
        public static bool AiDirectorEnabled = true;
        public static float AiExplore = 0.15f;
        public static float EnemyHpMult = 1f;
        public static int BonusStartGold;

        [Serializable]
        public class ServerConfig { public string ai_director_enabled, ai_explore, enemy_hp_mult, bonus_start_gold; }

        public static void Apply(ServerConfig c)
        {
            if (c == null) return;
            if (bool.TryParse(c.ai_director_enabled, out var b)) AiDirectorEnabled = b;
            AiExplore = F(c.ai_explore, AiExplore);
            EnemyHpMult = Mathf.Clamp(F(c.enemy_hp_mult, EnemyHpMult), 0.2f, 5f);
            BonusStartGold = (int)F(c.bonus_start_gold, BonusStartGold);
        }

        static float F(string s, float fallback) =>
            float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : fallback;
    }

    [Serializable] public class TDRunData
    {
        public int stage, stars, wave_reached, base_hp, leaks;
        public bool endless, won, ai_director, ar_mode;
        public float duration_sec;
    }

    [Serializable] public class TDTelemetry { public int wave, base_hp, gold, enemies_alive; }

    [Serializable] public class TDLeaderRow { public string username; public int best_wave, runs; }

    /// <summary>Client for the backend in /backend (Node.js + PostgreSQL, Docker).</summary>
    public static class TDCloud
    {
        public static string BaseUrl
        {
            get => PlayerPrefs.GetString("TD_ApiUrl", "https://towerdefense-api-1muu.onrender.com");
            set { PlayerPrefs.SetString("TD_ApiUrl", value.Trim().TrimEnd('/')); PlayerPrefs.Save(); }
        }
        public static string Token { get; private set; }
        public static string Username { get; private set; }
        public static bool LoggedIn => !string.IsNullOrEmpty(Token);

        [Serializable] class Cred { public string username, password; }
        [Serializable] class AuthResp { public string token, username, error; }
        [Serializable] class SaveBody { public string data, device, updated_at; }
        [Serializable] class Rows<T> { public T[] items; }

        public static void Logout() { Token = null; Username = null; }

        /// <returns>null on success, otherwise an error message.</returns>
        public static async Awaitable<string> Auth(bool register, string user, string pass)
        {
            var (ok, text) = await Send("POST", register ? "/api/register" : "/api/login", new Cred { username = user, password = pass });
            var r = Parse<AuthResp>(text);
            if (!ok) return r?.error ?? TDLoc.T("Không kết nối được server: ", "Cannot reach server: ") + text;
            Token = r.token; Username = r.username;
            return null;
        }

        public static async Awaitable<bool> LoadConfig()
        {
            var (ok, text) = await Send("GET", "/api/config", null);
            if (ok) TDCloudConfig.Apply(Parse<TDCloudConfig.ServerConfig>(text));
            return ok;
        }

        public static async Awaitable<bool> PushSave(string json) =>
            LoggedIn && (await Send("PUT", "/api/save", new SaveBody { data = json, device = SystemInfo.deviceModel })).ok;

        /// <returns>(save json or null, device name, time)</returns>
        public static async Awaitable<(string data, string device, string time)> PullSave()
        {
            if (!LoggedIn) return (null, null, null);
            var (ok, text) = await Send("GET", "/api/save", null);
            var s = ok ? Parse<SaveBody>(text) : null;
            return (s?.data, s?.device, s?.updated_at);
        }

        public static async Awaitable<bool> PostRun(TDRunData r) => LoggedIn && (await Send("POST", "/api/runs", r)).ok;

        public static async Awaitable Telemetry(TDTelemetry t)
        {
            if (LoggedIn) await Send("POST", "/api/telemetry", t);
        }

        public static async Awaitable<TDLeaderRow[]> Leaderboard()
        {
            var (ok, text) = await Send("GET", "/api/leaderboard", null);
            return ok ? Parse<Rows<TDLeaderRow>>("{\"items\":" + text + "}")?.items : null;
        }

        static T Parse<T>(string json) where T : class
        {
            try { return JsonUtility.FromJson<T>(json); } catch { return null; }
        }

        static async Awaitable<(bool ok, string text)> Send(string method, string path, object body)
        {
            using var req = new UnityWebRequest(BaseUrl + path, method) { downloadHandler = new DownloadHandlerBuffer(), timeout = 60 };
            if (body != null)
            {
                req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(body)));
                req.SetRequestHeader("Content-Type", "application/json");
            }
            if (LoggedIn) req.SetRequestHeader("Authorization", "Bearer " + Token);
            var op = req.SendWebRequest();
            while (!op.isDone) await Awaitable.NextFrameAsync();
            var text = req.downloadHandler?.text;
            if (string.IsNullOrEmpty(text)) text = req.error;
            return (req.result == UnityWebRequest.Result.Success, text);
        }
    }
}
