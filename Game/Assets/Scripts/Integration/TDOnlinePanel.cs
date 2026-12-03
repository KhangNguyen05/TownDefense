using UnityEngine;

namespace TowerDefense.Gameplay
{
    /// <summary>"Online & AR" screen of the main menu: login, cloud save, leaderboard, AI + AR toggles.</summary>
    public static class TDOnlinePanel
    {
        static string url, user = "", pass = "", status = "";
        static bool busy, showBoard;
        static TDLeaderRow[] board;

        /// <returns>true when the player pressed Back.</returns>
        public static bool Draw(float uiW, float uiH)
        {
            url ??= TDCloud.BaseUrl;
            float w = Mathf.Min(720f, uiW - 40f), h = Mathf.Min(520f, uiH - 30f);
            float x = (uiW - w) * 0.5f, y = (uiH - h) * 0.5f;
            GUI.Box(new Rect(x, y, w, h), "", TDUiTheme.PanelBox);
            GUI.Box(new Rect(x + 20, y + 14, 330, 38), TDLoc.T("ONLINE • AI • AR", "ONLINE • AI • AR"), TDUiTheme.RibbonBanner);
            if (GUI.Button(new Rect(x + w - 110, y + 16, 90, 34), TDLoc.T("Quay lại", "Back"), TDUiTheme.Button)) return true;

            var label = new GUIStyle(TDUiTheme.Label) { fontSize = 14 };
            var field = new GUIStyle(GUI.skin.textField) { fontSize = 15 };
            float cx = x + 24, cw = w - 48, cy = y + 66;
            GUI.enabled = !busy;

            if (showBoard)
            {
                GUI.Label(new Rect(cx, cy, cw, 24), TDLoc.T("BẢNG XẾP HẠNG VÔ TẬN (đợt cao nhất)", "ENDLESS LEADERBOARD (best wave)"), label);
                cy += 30;
                if (board == null) GUI.Label(new Rect(cx, cy, cw, 24), TDLoc.T("Đang tải...", "Loading..."), label);
                else if (board.Length == 0) GUI.Label(new Rect(cx, cy, cw, 24), TDLoc.T("Chưa có dữ liệu", "No data yet"), label);
                else for (int i = 0; i < board.Length; i++, cy += 26)
                    GUI.Label(new Rect(cx, cy, cw, 24), $"{i + 1}. {board[i].username}  —  {TDLoc.T("đợt", "wave")} {board[i].best_wave}  ({board[i].runs} {TDLoc.T("lượt", "runs")})", label);
                if (GUI.Button(new Rect(x + w / 2 - 80, y + h - 56, 160, 40), TDLoc.T("Đóng", "Close"), TDUiTheme.Button)) showBoard = false;
                GUI.enabled = true;
                return false;
            }

            // --- server + account ---
            GUI.Label(new Rect(cx, cy, 120, 26), "Server API", label);
            url = GUI.TextField(new Rect(cx + 130, cy, cw - 130, 28), url, field); cy += 36;
            if (!TDCloud.LoggedIn)
            {
                GUI.Label(new Rect(cx, cy, 120, 26), TDLoc.T("Tài khoản", "Username"), label);
                user = GUI.TextField(new Rect(cx + 130, cy, cw - 130, 28), user, 32, field); cy += 36;
                GUI.Label(new Rect(cx, cy, 120, 26), TDLoc.T("Mật khẩu", "Password"), label);
                pass = GUI.PasswordField(new Rect(cx + 130, cy, cw - 130, 28), pass, '*', field); cy += 40;
                float bw = (cw - 20) / 3f;
                if (GUI.Button(new Rect(cx, cy, bw, 42), TDLoc.T("Đăng nhập", "Log in"), TDUiTheme.Button)) Login(false);
                if (GUI.Button(new Rect(cx + bw + 10, cy, bw, 42), TDLoc.T("Đăng ký", "Register"), TDUiTheme.Button)) Login(true);
                if (GUI.Button(new Rect(cx + 2 * (bw + 10), cy, bw, 42), TDLoc.T("Bảng xếp hạng", "Leaderboard"), TDUiTheme.Button)) ShowBoard();
                cy += 54;
            }
            else
            {
                GUI.Label(new Rect(cx, cy, cw, 26), TDLoc.T($"Đã đăng nhập: {TDCloud.Username}  (ô lưu {TDProgressManager.ActiveSlot})",
                    $"Logged in as {TDCloud.Username}  (slot {TDProgressManager.ActiveSlot})"), label); cy += 34;
                float bw = (cw - 30) / 4f;
                if (GUI.Button(new Rect(cx, cy, bw, 42), TDLoc.T("Lưu lên cloud", "Upload save"), TDUiTheme.Button)) Upload();
                if (GUI.Button(new Rect(cx + (bw + 10), cy, bw, 42), TDLoc.T("Tải từ cloud", "Download save"), TDUiTheme.Button)) Download();
                if (GUI.Button(new Rect(cx + 2 * (bw + 10), cy, bw, 42), TDLoc.T("Bảng xếp hạng", "Leaderboard"), TDUiTheme.Button)) ShowBoard();
                if (GUI.Button(new Rect(cx + 3 * (bw + 10), cy, bw, 42), TDLoc.T("Đăng xuất", "Log out"), TDUiTheme.Button)) { TDCloud.Logout(); status = ""; }
                cy += 54;
            }

            // --- feature toggles ---
            float tw = (cw - 10) / 2f;
            TDLaneDirector.UserEnabled = GUI.Toggle(new Rect(cx, cy, tw, 46), TDLaneDirector.UserEnabled,
                TDLaneDirector.UserEnabled ? TDLoc.T("  AI Chỉ Huy đợt quái: BẬT", "  AI Wave Director: ON") : TDLoc.T("  AI Chỉ Huy đợt quái: TẮT", "  AI Wave Director: OFF"), TDUiTheme.Button);
            bool ar = GUI.Toggle(new Rect(cx + tw + 10, cy, tw, 46), TDArMode.Enabled,
                TDArMode.Enabled ? TDLoc.T("  Chế độ AR mặt bàn: BẬT", "  AR table mode: ON") : TDLoc.T("  Chế độ AR mặt bàn: TẮT", "  AR table mode: OFF"), TDUiTheme.Button);
            if (ar != TDArMode.Enabled) TDArMode.Enabled = ar;
            cy += 56;

            var small = new GUIStyle(label) { fontSize = 12, wordWrap = true };
            GUI.Label(new Rect(cx, cy, cw, 60), TDLoc.T(
                "AI Chỉ Huy: mạng nơ-ron dự đoán đường nào dễ bị thủng và tung quái vào đó (chỉ có tác dụng ở ải nhiều đường). AR: bản đồ được đặt lên mặt bàn thật qua camera (cần máy hỗ trợ ARCore).",
                "AI Director: a neural network predicts which lane is weakest and sends enemies there (multi-lane stages). AR: the map is placed on a real table through the camera (needs ARCore)."), small);
            cy += 64;
            GUI.Label(new Rect(cx, cy, cw, 48), status, small);
            GUI.enabled = true;
            return false;
        }

        static async void Login(bool register)
        {
            busy = true; status = TDLoc.T("Đang kết nối... (server miễn phí có thể mất ~50s để thức dậy)", "Connecting... (free server may take ~50s to wake up)");
            TDCloud.BaseUrl = url;
            var err = await TDCloud.Auth(register, user, pass);
            if (err == null) await TDCloud.LoadConfig();
            status = err ?? TDLoc.T("Đăng nhập thành công. Đã tải cấu hình từ server.", "Logged in. Server config loaded.");
            busy = false;
        }

        static async void Upload()
        {
            busy = true; status = TDLoc.T("Đang lưu...", "Uploading...");
            status = await TDCloud.PushSave(TDCloudSave.Export())
                ? TDLoc.T("Đã lưu tiến trình lên cloud ✓", "Progress uploaded ✓") : TDLoc.T("Lưu thất bại", "Upload failed");
            busy = false;
        }

        static async void Download()
        {
            busy = true; status = TDLoc.T("Đang tải...", "Downloading...");
            var (data, device, time) = await TDCloud.PullSave();
            if (data == null) status = TDLoc.T("Chưa có bản lưu trên cloud", "No cloud save yet");
            else
            {
                int n = TDCloudSave.Import(data);
                status = n < 0 ? TDLoc.T("Bản lưu lỗi", "Invalid save")
                    : TDLoc.T($"Đã khôi phục {n} mục từ máy \"{device}\" ({time}) ✓", $"Restored {n} values from \"{device}\" ({time}) ✓");
            }
            busy = false;
        }

        static async void ShowBoard()
        {
            showBoard = true; board = null;
            TDCloud.BaseUrl = url;
            board = await TDCloud.Leaderboard() ?? new TDLeaderRow[0];
        }
    }
}
