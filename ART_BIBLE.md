# Quy Chuẩn Đồ Họa & Kỹ Thuật (ART_BIBLE.md)

Tài liệu chốt chuẩn hình ảnh cho game **Tower Defense 2D Pixel Art** trên **Unity 6 (`6000.5.8f1`, 2D URP)**. Mọi bản đồ, nhân vật, quái và hiệu ứng cho Chương 1–5 đều tuân theo bộ quy chuẩn này để giữ đồng nhất.

---

## 1. Thông số lưới, Camera & Pixel Perfect
- **Kích thước ô bản đồ (Tile):** `32×32 px` (`Pixels Per Unit = 32` → 1 ô = `1.0` Unity unit).
- **Kích thước bản đồ chuẩn:** `36×20` ô (`1152×640 px`, đúng bội số của 32).
- **Camera:** URP `UnityEngine.Rendering.Universal.PixelPerfectCamera`
  - `assetsPPU = 32`
  - `refResolution = 1152 × 640`
  - `gridSnapping = PixelSnapping`
  - `allowMSAA = false`, URP Antialiasing = `None`.
- **Import Sprite bắt buộc:**
  - `Filter Mode = Point (no filter)`
  - `Compression = None (Uncompressed)`
  - `Mip Maps = Off`
  - `Alpha Is Transparency = On`

---

## 2. Phong cách nghệ thuật (16-bit JRPG Pixel Art)
- **Góc nhìn:** `Low top-down` (góc 3/4 nhìn từ trên xuống).
- **Độ dày viền:**
  - **Nhân vật phòng thủ & Quái:** Viền đen/tối `1px` sắc nét (`#000004` / `#000000`) để tách khỏi nền ngay lập tức.
  - **Nền bản đồ (Pipoya):** Không viền đen đậm, độ tương phản dịu hơn nhân vật/quái để không gây rối mắt khi đông quái.
- **Hướng ánh sáng & Bóng đổ:**
  - Ánh sáng chiếu từ **trên-trái** (highlight ở đỉnh tóc, vai, tán cây).
  - Mọi đơn vị đều có **bóng oval bán trong suốt dưới chân** (quái LPC có sẵn; nhân vật PixelLab gắn sprite `UnitShadow.png` ở `sortingOrder = 9`).
- **Điểm xoay (Pivot):**
  - Luôn đặt ở **chân nhân vật/quái**, đồng nhất trên mọi khung của cùng một đơn vị để tránh bị "nhảy" khi chuyển clip:
    - Nhân vật PixelLab (`68×68` / `56×56`): `(0.5, 0.22)` *(Oru: `0.5, 0.20`)*.
    - Quái LPC (`64×64`): `(0.5, 0.14)`.
    - Tilemap (`32×32`) & VFX: `(0.5, 0.5)`.

---

## 3. Tỷ lệ kích thước & Danh sách đơn vị Chương 1

### Nhân vật phòng thủ (PixelLab — `PPU = 32`)
| Tên | Vai trò | Kích thước khung | Hoạt ảnh | Đòn đánh & VFX (`pixelfx`, `PPU = 64`) |
| :--- | :--- | :--- | :--- | :--- |
| **Ren** | Kiếm sĩ tầm trung | `68×68` | Idle + Attack (7f) | Bắn vệt kiếm khí `VFX_SwordSlash` + nổ `VFX_HitSpark` |
| **Bram** | Hiệp sĩ AOE | `68×68` | Idle (7f) + Attack (7f) | Đập khiên gây sát thương **AOE xung quanh** + `VFX_GroundSlam` |
| **Mira** | Pháp sư tầm xa | `68×68` | Idle (7f) + Attack (7f) | Bắn cầu lửa `VFX_Fireball` + nổ `VFX_HitSpark` |
| **Oru** | Linh miêu đánh nhanh | `56×56` | Idle (7f) + Attack (7f) | Cào cận chiến `VFX_ClawSwipe` |

- **Quy tắc Animation Event:** Đặt `OnAttackHitFrame` tại **khung F4 (index 3 / 12 FPS)** — đúng khung ra đòn mạnh nhất.

### Quái Chương 1 (Universal LPC — `64×64`, `PPU = 32`)
| Tên | Tỷ lệ (`localScale`) | Hoạt ảnh | Đặc trưng |
| :--- | :---: | :--- | :--- |
| **Goblin** | `0.55×` (~50% Zombie) | Walk 4 hướng (8f) + Death (6f) | Nhanh, máu thấp |
| **Skeleton** | `1.00×` | Walk 4 hướng (8f) + Death (6f) | Trung bình, nổi bật màu trắng |
| **Zombie** | `1.00×` *(chuẩn)* | Walk 4 hướng (8f) + Death (6f) | Chậm, máu khá |
| **Lizard Demon** | `1.50×` (150% Zombie) | Walk 4 hướng (8f) + Death (6f) | Tinh anh / Boss nhẹ |
| **Orc** | `2.00×` (200% Zombie) | Walk 4 hướng (8f) + Death (6f) | Quái khổng lồ / Boss Chương 1 |

- **Hiệu ứng trúng đòn:** Không vẽ thêm sprite — đổi màu `SpriteRenderer.color` sang đỏ nhạt trong `0.12s`.

---

## 4. Quy tắc thứ tự lớp vẽ (`Sorting Order`)
| Lớp | `sortingOrder` | Nội dung |
| :--- | :---: | :--- |
| `Tilemap_Ground` | `-10` | Cỏ nền, đường đất bo viền, suối nước |
| `Tilemap_BridgeAndSpots` | `-7` | Cầu gỗ, ruộng đất, bệ đá điểm xây |
| `Tilemap_Decor` | `-5` | Hàng rào, hoa, bụi cỏ, đá, biển chỉ đường, giếng |
| `Tilemap_TreesAndBuildings` | `-3` | Rừng cây, cổng đá, trạm gác |
| Bóng chân & Vòng AOE | `8–9` | `VFX_GroundSlam` (`8`), `UnitShadow` (`9`) |
| Nhân vật phòng thủ | `10` | Ren, Bram, Mira, Oru |
| Quái | `11–15` | Goblin → Orc |
| Đạn & VFX trúng đòn | `24–26` | `VFX_Fireball`, `VFX_SwordSlash`, `VFX_HitSpark`, `VFX_ClawSwipe` |
