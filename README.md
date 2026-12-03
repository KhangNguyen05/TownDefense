# Tower Defense Pixel: tích hợp AR, Deep Learning, Cloud, Docker

Game thủ thành 2D pixel art (30 ải, chế độ vô tận), Unity 6000.5.8f1.

| Tiêu chí | Thành phần | File chính |
|---|---|---|
| Unity 2D | Game gốc | `Game/` |
| AR | **Chế độ AR mặt bàn**: bản đồ được đặt lên mặt bàn thật (AR Foundation 6.7 + ARCore). Camera game render vào texture, dán lên tấm phẳng trên bàn; chạm lên bàn được quy đổi thành thao tác trong game. | `Game/Assets/Scripts/Integration/TDArMode.cs` |
| Deep learning | **AI Chỉ Huy đợt quái**: mạng nơ-ron dự đoán xác suất quái lọt qua từng đường, tung quái vào đường yếu nhất. PyTorch → ONNX → Unity Inference Engine 2.6. | `ml/train_director.py`, `Game/Assets/Scripts/Integration/TDLaneDirector.cs` |
| Di động | Build Android (đã có sẵn), cảm ứng | `Game/Assets/Editor/BuildAndroidApk.cs` |
| Cloud | Backend Node.js + PostgreSQL: tài khoản, **cloud save đồng bộ giữa các máy**, lịch sử ải, bảng xếp hạng vô tận, cấu hình độ khó chung. Adafruit IO nhận chỉ số trận theo thời gian thực. | `backend/`, `Game/Assets/Scripts/Integration/TDCloud*.cs` |
| Docker | `Dockerfile` + `docker-compose.yml` (api + db) | `backend/` |

Trong game: **Menu chính → "Online • AI • AR"** để đăng nhập, lưu/tải tiến trình từ cloud, xem bảng xếp hạng, bật/tắt AI Chỉ Huy và chế độ AR.

---

## 1. Backend
```powershell
cd backend
copy .env.example .env        # điền JWT_SECRET, AIO_USERNAME, AIO_KEY
docker compose up --build     # API: http://localhost:3000/health
```
Không có Docker: `npm install`, rồi `$env:DATABASE_URL="memory"; npm start`. Test: `npm test`.

**Deploy Render:** đẩy repo lên GitHub → Render **New → Blueprint** → chọn repo. File `render.yaml` tạo sẵn Postgres `towerdefense-db` và web service `towerdefense-api` (Docker, thư mục `backend`, `JWT_SECRET` tự sinh). Chỉ cần nhập `AIO_USERNAME`, `AIO_KEY`.

| Method | Path | Auth | Mô tả |
|---|---|---|---|
| GET | `/health` | | Kiểm tra server |
| POST | `/api/register`, `/api/login` | | → JWT token |
| GET / PUT | `/api/config`, `/api/config/:key` | PUT ✓ | `ai_director_enabled`, `ai_explore`, `enemy_hp_mult`, `bonus_start_gold`: áp dụng cho mọi máy |
| GET / PUT | `/api/save` | ✓ | Cloud save (tiến trình ô lưu đang chọn) |
| POST | `/api/runs` | ✓ | Kết quả 1 ải / lượt vô tận (game tự gửi khi kết thúc) |
| GET | `/api/runs/me` | ✓ | 20 lượt gần nhất |
| GET | `/api/leaderboard` | | Top 10 đợt vô tận cao nhất |
| POST | `/api/telemetry` | ✓ | `wave, base_hp, gold, enemies_alive` → Adafruit IO |

## 2. Adafruit IO
Tạo group `towerdefense` với các feed `wave`, `base_hp`, `gold`, `enemies_alive`, `stage_result`, rồi làm dashboard (line chart cho base_hp/gold, gauge cho enemies_alive). Key được giữ trên server; backend gửi tối đa 1 lần/10 giây do giới hạn 30 điểm/phút của gói free.

## 3. Mô hình AI Chỉ Huy
```powershell
cd ml
pip install torch numpy onnx
python train_director.py      # ~2 phút
```
Lệnh này ghi `Game/Assets/Resources/AI/lane_director.onnx` và `ml/report_director.json`.

## 4. Unity
1. Mở `Game/` bằng Unity 6000.5.8f1.
2. Menu **Tower Defense → Setup AR + AI** (đã chạy sẵn): thêm ARCore loader, renderer Universal cho camera AR (game vẫn dùng 2D Renderer), tài nguyên AR, thiết lập Android.
3. Thử AI: mở ải nhiều đường (vd `Stage_20`) → Play. Góc dưới trái hiện **"AI Director → Lane x  L1: ..% L2: ..%"**.
4. Thử AR trong Editor: bật AR ở menu Online → vào ải → bấm **"Đặt trước camera"**.
5. Build APK: menu build có sẵn trong `BuildAndroidApk.cs`, hoặc File → Build Profiles → Android. Mở Project Settings → XR Plug-in Management → Project Validation → *Fix All* nếu có mục đỏ.

Điện thoại và backend chạy trên laptop: cùng Wi-Fi, nhập `http://<IP-laptop>:3000` ở ô Server API.
