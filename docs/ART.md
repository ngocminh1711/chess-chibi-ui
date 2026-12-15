# Art demo trong trận

Thư mục `Assets/_Project/Resources/Models/` chứa 26 prefab quân chibi 3D. Bộ cờ vua có sáu loại quân cho mỗi bên trắng và đen. Bộ cờ tướng có bảy loại cho mỗi bên đỏ và đen.

`BoardSceneRenderer` tải prefab theo tên quân và phe, dựng bàn và chiếu cảnh 3D vào màn hình trận. Lưới và giao điểm được dựng theo tọa độ luật chơi. Hai ảnh nền bàn nằm trong `Resources/Art/`.

Mesh và vật liệu có thể chỉnh sửa trong `Assets/_Project/ArtSource/`. Dùng menu **Chibi Realms → Bake chibi models** để tạo lại prefab từ mã `Editor/ChibiModelBaker.cs`. Ảnh 2D ban đầu được giữ ở `ArtSource/Concept2D/` để tham khảo. Quân 3D hiện là bản demo tạo từ hình khối, chưa có rig. Mô hình bàn dùng tỉ lệ thu nhỏ để dễ đọc các hàng quân.

## Hoạt ảnh bắt quân

Tạm hoãn cinematic. Màn chơi hiện không tự phát cinematic và không có nút chọn hiệu ứng. Mã thử nghiệm trong `Presentation/Combat/CaptureCinematic.cs` và `CaptureMoment.cs` được giữ để tham khảo khi cập nhật sau.
