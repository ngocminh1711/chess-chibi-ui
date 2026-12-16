# Art demo trong trận

Thư mục `Assets/_Project/Resources/Models/` chứa 26 prefab quân chibi 3D. Bộ cờ vua có sáu loại quân cho mỗi bên trắng và đen. Bộ cờ tướng có bảy loại cho mỗi bên đỏ và đen.

`BoardSceneRenderer` tải prefab theo tên quân và phe, dựng bàn và chiếu cảnh 3D vào màn hình trận. Lưới và giao điểm được dựng theo tọa độ luật chơi. Hai ảnh nền bàn nằm trong `Resources/Art/`.

Mesh và vật liệu dự phòng có thể chỉnh sửa trong `Assets/_Project/ArtSource/`. Dùng menu **Chibi Realms → Bake chibi models** để tạo lại prefab hình khối từ mã `Editor/ChibiModelBaker.cs`. Ảnh 2D ban đầu được giữ ở `ArtSource/Concept2D/` để tham khảo.

## Vua cờ vua

Vua hai phe dùng chung rig. Vua trắng dùng màu gốc trong `Resources/Models/Tripo/chess-white-king/`. Vua đen dùng `Tripo/black-king-color.jpg`. Khi thiếu rig, dùng `king.fbx` tĩnh. Bản TripoSR gốc được lưu tại `ArtSource/TripoSR` để tham khảo.

## Pháo đen cờ tướng

Pháo đen dùng prefab nhẹ tại `Resources/Models/xiangqi-black-cannon.prefab` trong bản demo. Các texture Tripo vẫn được giữ làm nguồn tham khảo cho lần tối ưu asset sau. `ChibiModels` có fallback an toàn khi chưa có FBX runtime.

## Mã, Tốt, Hậu, Xe và Tượng cờ vua

Trong `Resources/Models/Tripo/`, quân trắng dùng `<role>-color.jpg`. Tốt có rig dùng hệ số 1,16 trước khi áp dụng tỷ lệ bàn để hạn chế che hàng sau.

## Bộ quân đen cờ vua

Sáu ảnh `black-<role>-color.jpg` 1024 × 1024 lấy từ bộ Tripo `chess dark`. Tên nguồn `princess` ứng với `queen`, `cook castle` ứng với `rook`. Các mẫu có cùng bố trí UV và bản đồ pháp tuyến với bộ trắng nên dùng chung mesh đã gắn xương, clip, normal, metallic và roughness theo loại quân. Chỉ khi thiếu ảnh màu đen, trình nạp mới phủ xanh lên ảnh trắng. Khi thay bộ có UV khác cần nhập mesh và rig tương ứng.

## Camera và xem quân cờ vua

Trên khung ngang chuẩn 1280 × 720, vùng render cờ vua ở giữa rộng 921,6 và cao 720. Nhãn lượt nằm trên cùng, bản đồ 160 × 160 nằm ở góc phải trên. Các nút hiệu ứng và thoát nằm dưới trái, cụm zoom nằm dưới phải. Nhấn nút hiệu ứng để đổi lần lượt Đầy đủ, Giảm và Tắt.

Camera nghiêng khoảng 47°. Quân cờ vua dùng hệ số 0,98 trên cả ba trục, kể cả khi giao chiến. Cờ tướng giữ 0,74. Dùng con lăn hoặc chụm/mở hai ngón trên bàn để đổi mức phóng đại từ 1× đến 2,2×. Nút 1× trả về toàn bàn. Chọn quân để xem góc chính diện trong bảng bên trái. Ảnh cận cảnh dùng chính model của ván và chỉ render lại khi đổi loại quân hoặc phe.

Vật liệu Royal dùng màu, normal, metallic và roughness của sáu loại quân. Camera giữ nguyên vị trí, góc nhìn và mức zoom thủ công trong toàn bộ hoạt ảnh bắt quân. Khi bắt tốt qua đường, tâm va chạm nằm gần quân bị bắt, sau đó Tốt đến đúng ô đích. Chế độ Giảm và Tắt giữ camera ổn định.

## Hoạt ảnh trên bàn

FEAT-002 T002 và FEAT-006 US1–2 dùng 6 FBX tại `Resources/Models/Tripo/Rigged/` cho cả hai phe cờ vua. Mỗi file có bộ xương riêng, tối đa 4 ảnh hưởng mỗi đỉnh và 4 clip ở 30 fps. Unity dùng Animation Legacy để đọc trực tiếp đường cong xương theo tỉ lệ chibi. Giữ `com.unity.modules.animation` trong manifest. Nếu thiếu FBX có rig, dùng model tĩnh và chuyển động của đối tượng cha.

| Clip | Thời điểm phát ở chế độ Đầy đủ |
| --- | --- |
| Idle | Chu kỳ gốc 4,2 giây, tốc độ 91–109% và pha riêng từng quân. Nhân vật thở, chuyển trọng tâm, liếc nhìn và chỉnh tư thế cầm đồ. |
| Stride | Bước trong 0,39 giây, Mã nhảy 0,48 giây. Khi nhập thành cả Vua và Xe chuyển động. |
| Attack | Cận chiến mặc định 1,30 giây, tiếp xúc ở 55%. Vua hạ trượng, Xe thúc khiên, Mã bật chéo, Tốt đánh chéo. Hậu và Tượng dùng nhịp tung phép bên dưới. |
| Defeat | Bắt đầu lúc tiếp xúc, giật lùi rồi khuỵu. Quân thu nhỏ từ 48% phản ứng cận chiến hoặc 32% phản ứng trúng phép. |

`ChessRig` điều khiển xương. `BoardSceneRenderer` và `BoardCaptureAnimation` giữ vị trí trên bàn theo nước đã xác nhận. Giảm tắt chuyển động xương và vòng sáng, rút ngắn di chuyển. Tắt hiển thị trực tiếp thế mới. Không phát cinematic. Không thay đổi kết quả ván hoặc đồng hồ.

### Hậu và Tượng tung phép trên bàn cờ vua

Ở mức Đầy đủ, thời lượng bằng 1,60 giây cộng 0,035 giây mỗi đơn vị khoảng cách trên bàn. Ở 1×, toàn bộ đường phép nằm trên bàn. Khi zoom thủ công, quân ngoài vùng nhìn có thể bị khuất. Hai phe dùng chung trình tự.

| Tiến độ | Hình ảnh |
| --- | --- |
| 0–32% | Hậu gom ánh sáng từ hai tay hoặc Tượng vung trượng tại ô xuất phát. Mục tiêu xoay đón đòn tại chỗ. |
| 32–54% | Hậu phóng vệt tím theo đường cong. Tượng phóng tia xanh gần thẳng. |
| 54–72% | Đối thủ trúng phép, giật lùi, khuỵu và biến mất. Người tung phép vẫn giữ nguyên ô. |
| 74–100% | Người tung phép bước sang ô đích, quay về hướng đội mình mà không dịch chuyển camera. |

Mức Giảm giữ thứ tự biến mất rồi chiếm ô trong 0,2 giây. Bản đồ nhỏ góc phải cập nhật theo thế cờ đã xác nhận ngay cả khi hoạt ảnh còn chạy. Chạm bản đồ để kết thúc hiệu ứng và chơi trên bàn truyền thống, chọn **Về bàn Chibi** để trở lại. Hai chế độ dùng cùng hướng bàn, lựa chọn, nước hợp lệ, phong cấp và đồng hồ. Ký hiệu dùng DejaVu Sans kèm giấy phép trong `Resources/Art`.

Ở mức Đầy đủ, quân được chọn nghiêng người vào thế sẵn sàng. Các quân gần đó quay đầu tối đa 12° nếu ô chọn nằm phía trước hoặc ngang hàng. Bóng mềm dưới chân giữ trên mặt bàn khi quân nhảy. Vàng đánh dấu quân được chọn, chấm xanh chỉ ô trống hợp lệ và đỏ chỉ mục tiêu có thể bắt.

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
# Tối ưu tài nguyên mobile

Sáu quân cờ vua dùng lưới đã giảm từ khoảng 8.600–9.800 tam giác xuống 3.500 cho Tốt, 5.500 cho Mã, Tượng, Xe và 7.500 cho Vua, Hậu. Bộ xương và bốn nhóm hoạt ảnh được tạo lại sau khi giảm lưới để giữ trọng số biến dạng. Hai màu dùng chung mô hình và rig, với texture màu riêng.

Script `Tools/Art/bake_chess_rigs.py` hỗ trợ tái tạo bằng Blender 4.3 hoặc Python có `bpy`, NumPy và SciPy. Đặt `CHIBI_MOBILE_RIG=1` để giảm lưới và `CHIBI_RIG_OUTPUT` để xuất vào thư mục riêng trước khi thay asset. Giữ file `.meta` khi thay FBX để giữ GUID.

Unity dùng nén mesh Low và nén hoạt ảnh Optimal. Texture mobile của nhân vật giới hạn 1024 px với ASTC 6×6. Artwork dùng tối đa 2048 px với ASTC 4×4. Chạy **Chibi Realms → Apply mobile asset settings** để áp dụng và xem số tam giác trong log.

Bàn cờ tiếp tục dùng vật liệu và hình khối tái sử dụng cho phần trang trí. Ảnh nền bàn cờ vua giữ thiết kế chiến trường hiện có. Hoạt ảnh tấn công vẫn được tạo riêng theo vai trò. Cờ tướng chưa được giảm lưới theo quy trình này.
