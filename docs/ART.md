# Art demo trong trận

Thư mục `Assets/_Project/Resources/Models/` chứa 26 prefab quân chibi 3D. Bộ cờ vua có sáu loại quân cho mỗi bên trắng và đen. Bộ cờ tướng có bảy loại cho mỗi bên đỏ và đen.

`BoardSceneRenderer` tải prefab theo tên quân và phe, dựng bàn và chiếu cảnh 3D vào màn hình trận. Lưới và giao điểm được dựng theo tọa độ luật chơi. Hai ảnh nền bàn nằm trong `Resources/Art/`.

Mesh và vật liệu có thể chỉnh sửa trong `Assets/_Project/ArtSource/`. Dùng menu **Chibi Realms → Bake chibi models** để tạo lại prefab từ mã `Editor/ChibiModelBaker.cs`. Ảnh 2D ban đầu được giữ ở `ArtSource/Concept2D/` để tham khảo. Quân 3D hiện là bản demo tạo từ hình khối, chưa có rig. Hiệu ứng giao chiến demo dùng chuyển động lập trình trên sân khấu 3D với hai prefab hiện có.

## Hoạt ảnh bắt quân

Trong menu hoặc trong trận, chọn nút **Capture effects** để chuyển Full, Reduced và Off. Full hiển thị hai quân giao chiến trên sân khấu 3D trong 1,15 giây, có nút **Skip**. Reduced hiển thị nhãn trong 0,20 giây. Off tắt hiệu ứng.

Hiệu ứng phát sau khi nước được xác nhận. Khi khôi phục ván online hoặc đồng bộ nhiều nước, client bỏ qua cinematic. Bản demo chưa có animation riêng cho tướng gacha hay clip dựng sẵn.
