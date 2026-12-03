# Danh Sách Asset & Bản Quyền (ASSETS.md)

Mọi hình ảnh, tileset, nhân vật, quái và hiệu ứng đang dùng trong dự án **TowerDefenseUnity** đều được ghi rõ nguồn và giấy phép tại đây để đảm bảo hợp lệ khi phát hành (ví dụ: itch.io).

---

## 1. Bảng tổng hợp Asset Chương 1

| Nhóm | Tên Asset | Nguồn / Công cụ | Giấy phép | Lưu ý thương mại (itch.io) |
| :--- | :--- | :--- | :--- | :--- |
| **Tileset 32×32** | Pipoya RPG Tileset 32×32 | Pipoya (`pipoya.itch.io`) | Pipoya Free License | **Được dùng thương mại** và chỉnh sửa. Không bán lại nguyên gói tileset gốc; khuyến khích ghi credit *"Pipoya"*. |
| **Nhân vật phòng thủ (4)** | Ren, Mira, Bram, Oru v3 | PixelLab (`pixellab.ai`) | Điều khoản PixelLab *(xem mục 2 bên dưới)* | **Cần kiểm tra lại điều khoản gói Trial vs gói trả phí** trên trang `pixellab.ai/terms` trước khi bán thương mại. |
| **Quái Chương 1 (5)** | Goblin, Skeleton, Zombie, Orc, Lizard Demon | Universal LPC Spritesheet Generator (`liberatedpixelcup.github.io`) | `CC-BY-SA 3.0` / `OGA-BY 3.0` / `GPL 3.0` | **Được dùng thương mại**, **BẮT BUỘC ghi đầy đủ danh sách tác giả** kèm game (đã lưu từng file `credits.txt` trong thư mục mỗi quái) và chia sẻ lại sprite đã chỉnh sửa theo cùng giấy phép `CC-BY-SA 3.0` (chỉ áp dụng cho file sprite LPC, không bắt buộc mở mã nguồn game). |
| **Hiệu ứng VFX (6)** | `fireball`, `hit-spark`, `sword-slash`, `claw-swipe`, `blunt-hit`, `ground-slam` | `pixelfx` (`github.com/patch-gg/pixelfx`) | **MIT License** | **Tự do thương mại**, chỉ cần giữ thông báo bản quyền MIT trong file credits. |
| **Bóng chân** | `UnitShadow.png` | Tự tạo nội bộ dự án | Tự sở hữu (Original) | Toàn quyền sử dụng. |

---

## 2. Danh sách file Credits chi tiết của 5 Quái LPC
Mỗi quái đã được giữ nguyên file `credits.txt` gốc sinh ra từ Universal LPC Spritesheet Generator để đóng gói vào mục *Credits* trong game:
- `Game/Assets/Art/Enemies/Goblin/credits.txt`
- `Game/Assets/Art/Enemies/Skeleton/credits.txt`
- `Game/Assets/Art/Enemies/Zombie/credits.txt`
- `Game/Assets/Art/Enemies/Orc/credits.txt`
- `Game/Assets/Art/Enemies/LizardDemon/credits.txt`

---

## 3. Việc cần rà soát trước khi phát hành thương mại
1. **PixelLab (gói Trial):** Kiểm tra mục *Commercial Use* trong Terms of Service của PixelLab đối với tài sản tạo bằng gói Trial miễn phí; nếu gói Trial chỉ cho phi thương mại, cân nhắc nâng cấp 1 tháng trước khi bán game (hoặc chỉ đăng miễn phí/demo cho đồ án).
2. **LPC (`CC-BY-SA 3.0`):** Đưa nội dung 5 file `credits.txt` vào màn hình **Credits** hoặc file `CREDITS.txt` đi kèm bản build.
3. **Pipoya RPG Tileset:** Ghi dòng `"Tileset by Pipoya (pipoya.itch.io)"` trong Credits.
4. **pixelfx (`MIT`):** Ghi dòng `"VFX generated with pixelfx (MIT License)"` trong Credits.
