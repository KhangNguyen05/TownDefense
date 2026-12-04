# 2. Kết quả kiểm thử

> ✅ = đã chạy khi làm. Dòng *(điền)* cần chạy trên máy thật / server thật và chụp ảnh vào `docs/img/`.

## 2.1 Backend (`cd backend && npm test`)
| # | Test | Kết quả |
|---|---|---|
| B1 | `/health` ok | ✅ |
| B2 | Đăng ký mới 201, trùng tên 409, dữ liệu sai 400 | ✅ |
| B3 | Đăng nhập sai 401, đúng trả token | ✅ |
| B4 | GET config; PUT config không token 401, có token 200, key lạ 404 | ✅ |
| B5 | Cloud save: chưa có → 404; data rỗng → 400; lưu 2 lần → đọc lại bản mới nhất + tên máy | ✅ |
| B6 | Gửi kết quả ải không token 401; có token 201; `/runs/me` trả 2 lượt | ✅ |
| B7 | Bảng xếp hạng vô tận đúng người + đợt cao nhất | ✅ |
| B8 | Telemetry khi chưa cấu hình Adafruit: không lỗi | ✅ |

## 2.2 Mô hình AI Chỉ Huy (`python ml/train_director.py` → `ml/report_director.json`)
Dữ liệu: 4000 đợt quái mô phỏng (≈ 57.000 mẫu), dùng chỉ số thật của 7 tướng và 14 loại quái trong game. Tập test: 11.426 mẫu, 46% quái lọt.

| Phương pháp dự đoán "quái có lọt không" | Độ chính xác |
|---|---|
| Công thức: lọt nếu sát thương dự kiến < máu quái | 77,0% |
| **Mạng nơ-ron 7-32-32-1** | **92,1%** |

Mạng học được những thứ công thức bỏ qua: tháp chỉ bắn một mục tiêu mỗi lần, hồi chiêu, quái đi thành đàn làm tháp bị quá tải.

Mô phỏng 150 bản đồ 2–3 đường, phòng thủ không đều, cùng các đợt quái:

| Cách chia quái vào đường | % quái lọt |
|---|---|
| Lần lượt từng đường (game gốc) | 38,0% |
| AI Chỉ Huy (mạng nơ-ron) | **77,3%** |
| Chọn theo công thức | 77,3% |

**Nhận xét trung thực:** AI làm tỉ lệ quái lọt tăng khoảng 2 lần, tức là trận khó hơn hẳn. Trong mô phỏng này, chọn theo công thức cho kết quả ngang mạng nơ-ron, vì cả hai đều chọn đúng đường yếu nhất. Mạng nơ-ron hơn ở chỗ ước lượng *mức độ* nguy hiểm chính xác hơn (92% so với 77%), thể hiện ở phần trăm hiển thị trên HUD. Để game không quá khó, server có `ai_explore` (mặc định 15% chọn đường ngẫu nhiên).

## 2.3 Trong Unity Editor
| # | Test | Kết quả |
|---|---|---|
| U1 | Project biên dịch 0 lỗi sau khi thêm AR Foundation, ARCore, Inference Engine | ✅ |
| U2 | `lane_director.onnx` nhập thành ModelAsset, AI sẵn sàng | ✅ |
| U3 | Stage 20 (2 đường): xây 4 tháp Kael cạnh đường 1 → 2 đợt quái: **55 quái vào đường 2, 12 vào đường 1** | ✅ (`img/ai_director_ingame.png`) |
| U4 | HUD hiển thị quyết định AI và % lọt từng đường | ✅ |
| U5 | Chế độ AR (Editor, "Đặt trước camera"): bản đồ hiện trên tấm phẳng phối cảnh | ✅ (`img/ar_mode_editor.png`) |
| U6 | Chạm vào tâm tấm phẳng → quy đổi đúng tâm bản đồ game (0.00, 1.75) | ✅ |
| U7 | Game ↔ backend: đăng ký, tải config, lưu và tải lại cloud save (giống hệt), gửi kết quả, bảng xếp hạng, telemetry | ✅ |
| U8 | Chơi trọn một ải, xây/nâng cấp tháp khi bật AR | (điền) |
| U9 | Camera cố định + HUD nổi: 31 màn × 3 tỉ lệ (20:9, 16:9, 4:3) = 93 trường hợp, không nút nào che đường quái hay ô xây tháp (`docs/hud_layout_check.txt`) | ✅ (`img/hud_mobile_stage20.jpg`) |

## 2.4 Điện thoại (điền sau khi build)
| # | Test | Kết quả |
|---|---|---|
| M1 | Cài APK, chế độ thường chơi như cũ | |
| M2 | Bật AR → quét bàn → lưới hiện → chạm đặt bản đồ | |
| M3 | Bản đồ đứng yên trên bàn khi đi quanh | |
| M4 | Chạm lên bàn để xây tháp, dùng kỹ năng NPC | |
| M5 | Đăng nhập server Render, lưu cloud; cài trên máy thứ 2 → tải về đúng tiến trình | |
| M6 | Dashboard Adafruit cập nhật khi đang chơi | |

## 2.5 Docker / Cloud
| # | Test | Kết quả |
|---|---|---|
| D1 | `docker compose up --build` → 2 container (`backend-api-1`, `backend-db-1` healthy), `/health` ok | ✅ |
| D2 | Đăng ký + gửi kết quả ải → `docker compose restart` → bảng xếp hạng và bảng `runs` vẫn còn dữ liệu (volume `pgdata`) | ✅ |
| D3 | Render deploy (Blueprint `render.yaml`): `https://towerdefense-api-1muu.onrender.com/health` ok; đăng ký, config, lưu/tải cloud save, gửi kết quả ải, bảng xếp hạng, telemetry đều chạy qua HTTPS | ✅ |
