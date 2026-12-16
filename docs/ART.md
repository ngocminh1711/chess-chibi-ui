# Art demo trong trận

Thư mục `Assets/_Project/Resources/Models/` chứa 26 prefab quân chibi 3D. Bộ cờ vua có sáu loại quân cho mỗi bên trắng và đen. Bộ cờ tướng có bảy loại cho mỗi bên đỏ và đen.

`BoardSceneRenderer` tải prefab theo tên quân và phe, dựng bàn và chiếu cảnh 3D vào màn hình trận. Lưới và giao điểm được dựng theo tọa độ luật chơi. Hai ảnh nền bàn nằm trong `Resources/Art/`.

Mesh và vật liệu có thể chỉnh sửa trong `Assets/_Project/ArtSource/`. Dùng menu **Chibi Realms → Bake chibi models** để tạo lại prefab từ mã `Editor/ChibiModelBaker.cs`. Ảnh 2D ban đầu được giữ ở `ArtSource/Concept2D/` để tham khảo. Quân 3D hiện là bản demo tạo từ hình khối, chưa có rig. Mô hình bàn dùng tỉ lệ thu nhỏ để dễ đọc các hàng quân.

## Vua trắng cờ vua

Ưu tiên `Resources/Models/Tripo/chess-white-king/king.fbx` và texture base color từ Tripo. Bộ nạp chuẩn hóa đế theo giới hạn 0,82 và chiều cao 1,5 trước khi áp dụng scale bàn. Nếu thiếu FBX, bộ nạp dùng model TripoSR cũ hoặc prefab mặc định. Các map PBR bổ sung được lưu cùng FBX.

## Pháo đen cờ tướng

Model Tripo nằm tại `Resources/Models/Tripo/xiangqi-black-cannon/`. `ChibiModels` ưu tiên FBX này cho pháo đen, dùng base color và chuẩn hóa theo giới hạn rộng/sâu 0,82 và cao 1,5 trước khi áp dụng scale bàn. Các texture normal, metallic và roughness được lưu để làm vật liệu nâng cao sau. Nếu thiếu FBX, bộ nạp dùng prefab pháo đen mặc định.

## Hoạt ảnh bắt quân

Tạm hoãn cinematic. Màn chơi hiện không tự phát cinematic và không có nút chọn hiệu ứng. Mã thử nghiệm trong `Presentation/Combat/CaptureCinematic.cs` và `CaptureMoment.cs` được giữ để tham khảo khi cập nhật sau.
