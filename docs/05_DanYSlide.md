# 5. Dàn ý trình bày + kịch bản demo

## Slide (~10 phút)
1. Tower Defense Pixel: nhóm, thành viên.
2. Game gốc: 30 ải, 10 chương, 7 tướng tiến hóa, chế độ vô tận (ảnh gameplay).
3. Kiến trúc tổng thể (sơ đồ trong `01_KeHoach.md`).
4. **AI Chỉ Huy (1)**: bài toán "đường nào sẽ thủng?", 7 đặc trưng đầu vào, mạng 7-32-32-1.
5. **AI Chỉ Huy (2)**: dữ liệu từ bộ mô phỏng dùng chỉ số thật; độ chính xác 92% so với 77%; tỉ lệ lọt 38% → 77%; giải thích `ai_explore`.
6. **AR mặt bàn**: render-to-texture + plane detection; cách quy đổi chạm từ bàn về toạ độ game (tia → mặt phẳng → UV → toạ độ game).
7. **Cloud**: API, schema `players/runs/saves/config`, cloud save giữa các máy, cấu hình chung.
8. **Adafruit IO**: feeds + dashboard.
9. **Docker + Render**.
10. Kiểm thử (tóm tắt `02_KetQuaKiemThu.md`).
11. Hạn chế và hướng phát triển: train AI bằng dữ liệu người chơi thật (bảng `runs`), AI chọn cả loại quái, nhận diện cử chỉ tay.

## Kịch bản demo (3 phút)
1. Trình duyệt: `/health` của Render → ok.
2. Điện thoại: Online → đăng nhập → bật AI + AR.
3. Vào **Stage 20** → quét bàn, đặt bản đồ (AR).
4. Xây tháp dồn về đường 1 → gọi đợt → HUD hiện "AI → Lane 2", quái tràn sang đường 2.
5. Laptop: dashboard Adafruit thay đổi theo trận.
6. Kết thúc ải → mở máy thứ 2 (hoặc PC) → Tải từ cloud → tiến trình giống hệt.
7. Laptop: `docker ps` để cho thấy backend chạy trong container.
