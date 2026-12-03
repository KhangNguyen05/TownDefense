# 1. Kế hoạch: tích hợp AR, Deep Learning, Cloud, Docker vào Tower Defense Pixel

## Mục tiêu
Nâng cấp game thủ thành 2D sẵn có thành ứng dụng di động có:
- chế độ chơi AR trên mặt bàn thật,
- đối thủ AI dùng mạng nơ-ron điều khiển hướng tấn công,
- tài khoản + lưu tiến trình trên cloud (đồng bộ giữa các máy),
- giám sát trận đấu theo thời gian thực (Adafruit IO),
- backend đóng gói bằng Docker.

## Kiến trúc
```
 Điện thoại / PC (Unity 6, 2D URP)
   ├─ TDLaneDirector  ── Unity Inference Engine ── lane_director.onnx (train bằng PyTorch)
   ├─ TDArMode        ── AR Foundation + ARCore (camera game → RenderTexture → tấm phẳng trên bàn)
   └─ TDCloud         ── HTTPS + JWT ──►  Backend Node.js/Express ── PostgreSQL   (docker-compose)
                                              └─► Adafruit IO (feeds + dashboard)
```

## Phạm vi
| Có | Không |
|---|---|
| AI chọn đường cho mỗi con quái ở ải nhiều đường + chế độ vô tận | AI xây tháp thay người chơi |
| AR: đặt bản đồ lên mặt bàn, chạm để xây tháp / dùng kỹ năng | Nhận diện cử chỉ tay |
| Cloud save ô lưu đang chọn, lịch sử, bảng xếp hạng, cấu hình chung | Multiplayer thời gian thực |

## Các bước
| # | Công việc | Kết quả |
|---|---|---|
| 1 | Tạo git repo + nhánh `feature/barem-integration` (giữ bản gốc trên `master`) | Có điểm khôi phục |
| 2 | Backend: schema `players, runs, saves, config`, API, test, Docker | `npm test` pass |
| 3 | Bộ mô phỏng + train mạng nơ-ron AI Chỉ Huy, xuất ONNX | Độ chính xác 92% |
| 4 | Tích hợp AI vào `TDGameManager.SpawnEnemy` + HUD | Quái dồn vào đường yếu |
| 5 | Cloud client, cloud save, gửi kết quả ải, telemetry | E2E game ↔ server pass |
| 6 | Chế độ AR mặt bàn + quy đổi thao tác chạm | Chạy trong Editor |
| 7 | Deploy Render, Adafruit dashboard, build APK, test máy thật | (làm tiếp) |
| 8 | Tài liệu, slide, video demo | (làm tiếp) |

## Rủi ro
| Rủi ro | Xử lý |
|---|---|
| AI làm game quá khó | `ai_explore` (tỉ lệ chọn đường ngẫu nhiên) và `enemy_hp_mult` chỉnh từ server; người chơi tắt được AI trong menu |
| Máy không hỗ trợ ARCore | ARCore để *Optional*; chế độ AR tắt mặc định; nút "Tắt AR, chơi thường" |
| Render free ngủ | Timeout 60 giây, đánh thức `/health` trước demo; game vẫn chơi offline |
| Giới hạn Adafruit 30 điểm/phút | Backend throttle 10 giây/lần |
