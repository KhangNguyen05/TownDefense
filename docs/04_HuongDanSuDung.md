# 4. Hướng dẫn sử dụng (phần mới)

## Menu "Online • AI • AR"
Từ màn hình chính bấm **Online • AI • AR**:

| Mục | Cách dùng |
|---|---|
| Server API | Địa chỉ server, mặc định `https://towerdefense-api-1muu.onrender.com` (đổi thành `http://<IP-máy>:3000` nếu chạy Docker trong mạng LAN) |
| Đăng ký / Đăng nhập | Tạo tài khoản, mật khẩu ≥ 4 ký tự. Sau khi đăng nhập, game tải cấu hình độ khó từ server. |
| Lưu lên cloud | Gửi tiến trình **ô lưu đang chọn** (ải đã mở, sao, nâng cấp, đội hình) lên server |
| Tải từ cloud | Ghi đè ô lưu đang chọn bằng bản trên server. Dùng khi đổi sang máy khác. |
| Bảng xếp hạng | Top 10 người chơi theo đợt cao nhất ở chế độ Vô Tận |
| AI Chỉ Huy đợt quái | BẬT: quái được AI dồn vào đường phòng thủ yếu nhất (chỉ ở ải có nhiều đường) |
| Chế độ AR mặt bàn | BẬT: lần vào ải tiếp theo, bản đồ sẽ được đặt lên mặt bàn thật |

Khi đã đăng nhập, mỗi lần kết thúc ải game **tự gửi kết quả và tự lưu cloud**.

## Chơi ở chế độ AR
1. Bật **Chế độ AR mặt bàn** trong menu Online → vào ải bất kỳ.
2. Hướng camera xuống bàn, di chuyển chậm. Khi lưới trắng hiện ra, **chạm vào lưới** để đặt bản đồ. Game tạm dừng cho tới lúc đặt xong.
3. Chơi như bình thường: **chạm lên bản đồ trên bàn** để chọn ô xây tháp. Thanh trên cùng và bảng xây tháp vẫn nằm trên màn hình.
4. Đi vòng quanh bàn để nhìn từ góc khác. **"Đặt lại bàn"** để đổi vị trí.
5. Máy không hỗ trợ AR: chọn **"Đặt trước camera"** hoặc **"Tắt AR, chơi thường"**.

## Đọc HUD AI Chỉ Huy
Góc dưới trái: `AI Director → Lane 2   L1: 35%  L2: 88%`
- **Lane 2**: đường AI vừa chọn cho con quái mới nhất.
- **L1/L2 %**: xác suất mạng nơ-ron dự đoán quái lọt qua từng đường. Số càng cao, đường đó càng yếu. Hãy xây thêm tháp ở đường có % cao.
