# 3. Bằng chứng tích hợp

| Tiêu chí | Bằng chứng | File gợi ý | Có |
|---|---|---|---|
| Unity 2D | Ảnh gameplay | `ai_director_ingame.png` | ✅ |
| AR | Ảnh chế độ AR trong Editor | `ar_mode_editor.png` | ✅ |
| AR | Ảnh/video điện thoại: lưới mặt phẳng, bản đồ nằm trên bàn thật, chạm xây tháp | `ar_phone.jpg`, `ar_demo.mp4` | |
| AR | Project Settings → XR Plug-in Management (ARCore cho Android) | `xr_settings.png` | |
| Deep learning | Log train + `ml/report_director.json` | `train_log.png` | |
| Deep learning | Inspector `lane_director.onnx`: input `features` [1,7] → output `leak_prob` [1,1] | `onnx_inspector.png` | |
| Deep learning | HUD "AI Director → Lane x" + quái dồn về đường không có tháp | `ai_director_ingame.png` | ✅ |
| Di động | Ảnh chơi trên điện thoại | `mobile.jpg` | |
| Cloud | Render dashboard, `/health` | `render.png` | |
| Cloud | Bảng `runs`, `saves` có dữ liệu (`SELECT * FROM runs;`) | `db.png` | |
| Cloud | Cloud save: lưu ở máy A, tải ở máy B | `cloud_save.mp4` | |
| Adafruit | Dashboard biểu đồ wave/base_hp/gold khi đang chơi | `adafruit.png` | |
| Docker | `docker compose up` + `docker ps` | `docker_ps.png` | |
| Mã nguồn | `git log` nhánh `feature/barem-integration` | `git_log.png` | |
