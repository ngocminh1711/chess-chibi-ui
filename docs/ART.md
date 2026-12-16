# Art demo trong trận

Thư mục `Assets/_Project/Resources/Models/` chứa 26 prefab quân chibi 3D. Bộ cờ vua có sáu loại quân cho mỗi bên trắng và đen. Bộ cờ tướng có bảy loại cho mỗi bên đỏ và đen.

`BoardSceneRenderer` tải prefab theo tên quân và phe, dựng bàn và chiếu cảnh 3D vào màn hình trận. Lưới và giao điểm được dựng theo tọa độ luật chơi. Hai ảnh nền bàn nằm trong `Resources/Art/`.

Mesh và vật liệu dự phòng có thể chỉnh sửa trong `Assets/_Project/ArtSource/`. Dùng menu **Chibi Realms → Bake chibi models** để tạo lại prefab hình khối từ mã `Editor/ChibiModelBaker.cs`. Ảnh 2D ban đầu được giữ ở `ArtSource/Concept2D/` để tham khảo.

## Vua cờ vua

Vua hai phe dùng chung rig và bộ texture trong `Resources/Models/Tripo/chess-white-king/`. Phe đen dùng vật liệu tông xanh đậm như các quân khác. Khi thiếu rig, dùng `king.fbx` tĩnh. Vua trắng còn có bản TripoSR dự phòng.

## Pháo đen cờ tướng

Model Tripo nằm tại `Resources/Models/Tripo/xiangqi-black-cannon/`. `ChibiModels` ưu tiên FBX này cho pháo đen, dùng base color và chuẩn hóa theo giới hạn rộng/sâu 0,82 và cao 1,5 trước khi áp dụng scale bàn. Các texture normal, metallic và roughness được lưu để làm vật liệu nâng cao sau. Nếu thiếu FBX, bộ nạp dùng prefab pháo đen mặc định.

## Mã, Tốt, Hậu, Xe và Tượng cờ vua

Trong `Resources/Models/Tripo/`, mỗi cặp `knight`, `pawn`, `queen`, `rook`, `bishop` gồm một FBX và ảnh `-color.jpg` 1024 × 1024. Hai bên dùng chung hình học. Phe đen dùng vật liệu xanh đậm. Tốt có giới hạn rộng/sâu 0,91 và cao 1,23 trước khi áp dụng tỷ lệ bàn. Thiếu model hoặc ảnh thì dùng prefab gốc.

## Camera và xem quân cờ vua

Camera nghiêng khoảng 48°. Quân cờ vua dùng hệ số 0,88 trên cả ba trục, kể cả khi giao chiến. Cờ tướng giữ 0,74. Dùng con lăn hoặc chụm/mở hai ngón trên bàn để đổi mức phóng đại từ 1× đến 2,2×. Nút 1× trả về toàn bàn. Chọn quân để xem góc chính diện trong bảng bên trái. Ảnh cận cảnh dùng chính model của ván và chỉ render lại khi đổi loại quân hoặc phe.

Vật liệu Royal dùng màu, normal, metallic và roughness của sáu loại quân. Ở mức Đầy đủ, camera lấy tâm giữa hai quân lúc tiếp xúc, hạ góc nhìn từ 48° xuống 34° và đạt 2,6× từ 52% đến 70% thời lượng rồi trả về vị trí và mức zoom trước đó. Khi bắt tốt qua đường, tâm va chạm nằm gần quân bị bắt, sau đó Tốt đến đúng ô đích. Chế độ Giảm và Tắt giữ camera ổn định.

## Hoạt ảnh trên bàn

FEAT-002 T002 và FEAT-006 US1–2 dùng 6 FBX tại `Resources/Models/Tripo/Rigged/` cho cả hai phe cờ vua. Mỗi file có bộ xương riêng, tối đa 4 ảnh hưởng mỗi đỉnh và 4 clip ở 30 fps. Unity dùng Animation Legacy để đọc trực tiếp đường cong xương theo tỉ lệ chibi. Giữ `com.unity.modules.animation` trong manifest. Nếu thiếu FBX có rig, dùng model tĩnh và chuyển động của đối tượng cha.

| Clip | Thời điểm phát ở chế độ Đầy đủ |
| --- | --- |
| Idle | Chu kỳ gốc 5,6 giây, tốc độ 91–109% và pha riêng từng quân. Nhân vật thở, chuyển trọng tâm, liếc nhìn và chỉnh tư thế cầm đồ. |
| Stride | Bước trong 0,39 giây, Mã nhảy 0,48 giây. Khi nhập thành cả Vua và Xe chuyển động. |
| Attack | Mặc định 1,15 giây. Lấy đà, áp sát, tiếp xúc ở 55% thời lượng rồi thu thế. Vua hạ trượng, Hậu mở rộng hai tay, Xe thúc khiên, Tượng nâng sách và vung trượng, Mã bật chéo, Tốt đánh chéo. |
| Defeat | Bắt đầu lúc tiếp xúc, giật lùi rồi khuỵu. Quân thu nhỏ từ 48% phản ứng. |

`ChessRig` điều khiển xương. `BoardSceneRenderer` và `BoardCaptureAnimation` giữ vị trí trên bàn theo nước đã xác nhận. Giảm tắt chuyển động xương và vòng sáng, rút ngắn di chuyển. Tắt hiển thị trực tiếp thế mới. Không phát cinematic. Không thay đổi kết quả ván hoặc đồng hồ.

### Hướng đứng và chuyển động phụ

Hai phe đối mặt nhau trên bàn cờ vua và cờ tướng. Hướng mặc định theo màu quân và chiều bàn, kể cả khi đã vượt qua giữa bàn. Quân cờ vua có thể lùi hoặc xoay theo hướng đi rồi trở lại hướng mặc định. Khi giao chiến, hai nhân vật hướng về nhau. Chân dung xem riêng vẫn dùng góc chính diện.

Trong sáu FBX cờ vua, `HemR`, `HemMiddle` và `HemL` điều khiển ba vùng của tà áo, riêng Hậu dùng phần đuôi váy và xương tóc `Locks`. Biên độ thay đổi theo chất liệu và hành động. Các chuyển động này được ghi sẵn trong clip để tránh chạy mô phỏng vải trên điện thoại. Khi thay mesh cần rà soát vùng vai, cổ và những điểm chân chạm áo.

Vua chỉnh trượng, Hậu nâng tay, Tượng nhìn xuống sách, Mã gật đầu, Xe đưa khiên lên và Tốt chỉnh thế cầm kiếm. Xương cổ tay điều khiển hướng của trang bị trong từng đòn. Hai phe dùng chung clip theo loại quân.

### Tạo lại rig

Chạy từ thư mục `chess-ui` với Python 3.11 và Blender Python 4.3. Lệnh ghi lại sáu FBX trong `Rigged/`. Giữ nguyên file .meta và các model nguồn.

```bash
uv run --no-project --python 3.11 --with bpy==4.3.0 --with 'numpy<2' --with scipy python Tools/Art/bake_chess_rigs.py
```

Điểm khớp trong `LANDMARKS` đo theo hình chiếu trước và bên với chiều cao 252 đơn vị. Khi thay mesh cần căn lại khớp và vùng giữ phụ kiện. Mã là nhân vật hai chân đầu ngựa. Váy Hậu che chân nên phần váy chuyển động theo hông. Kiểm tra góc nghiêng ở tư thế lấy đà, chạm đòn và khuỵu, đặc biệt tại cổ, tóc, sách, trượng và khiên.
