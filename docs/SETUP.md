# Chạy bản demo

Mở thư mục `chess-ui` trong Unity Hub bằng Editor `6000.3.25f1`. Trong Unity chọn **Chibi Realms → Play Casual**, sau đó chuyển sang tab **Game**. Lệnh này tự mở `Assets/_Project/Scenes/Casual.unity` rồi chạy game.

Nếu Game đang hiển thị scene trống, nhấn **Stop** trước rồi chọn lại **Chibi Realms → Play Casual**. Khi phải mở thủ công, mở `Assets/_Project/Scenes/Casual.unity`, xác nhận Hierarchy có object `Match`, rồi nhấn **Play**.

## Menu chính

Khi vào game, bạn sẽ thấy các lựa chọn dưới tiêu đề **CHIBI REALMS / Chess & Xiangqi**.

| Điều khiển | Mặc định và tác dụng |
|---|---|
| `Chess` / `Xiangqi` | Mặc định là `Chess`. Chọn môn trước khi bắt đầu ván. |
| Đấu với máy / hai người chơi | Cờ vua dùng Stockfish 17.1 trên Linux Editor và Android ARM64. Chọn Dễ, Khó hoặc Siêu khó trước khi bắt đầu. Cờ tướng hiện dùng nước đi hợp lệ ngẫu nhiên. Hai người chơi có thể chơi trên cùng thiết bị. |
| `Start offline game` | **Ghi đè bản lưu offline hiện có** khi bắt đầu ván mới. Game tự lưu sau mỗi nước đi. |
| `Resume offline game` | Chỉ xuất hiện khi có bản lưu `casual.offline.v1`. Khôi phục môn, đối thủ và toàn bộ nước đi của ván offline gần nhất. |
| `Casual server` | Origin mặc định là `http://127.0.0.1:3000`. Nhập địa chỉ API khác trước khi tìm đối thủ. |
| `Find casual opponent` | Kết nối server và tìm trận casual online cho môn đã chọn. Trận online dùng session guest và cần API chạy được từ thiết bị. |

Tùy chọn môn và đối thủ được đọc tại thời điểm nhấn nút bắt đầu. Nút `Resume offline game` chỉ khôi phục ván trên thiết bị. Máy chủ đồng bộ ván online.

## Máy chơi cờ

Stockfish 11 bản đánh giá cổ điển tìm nước đi trong khoảng 700 ms ở luồng nền. Ba mức dùng Skill Level 3, 12 và 20. Game kiểm tra tính hợp lệ trước khi áp dụng. Khi thư viện không khả dụng hoặc không trả về nước hợp lệ, game báo trạng thái và chọn một nước hợp lệ ngẫu nhiên. Độ khó đã chọn được lưu cùng ván offline. Có thể build Stockfish 17.1 đầy đủ theo hướng dẫn trong `Native/Stockfish/README.md`.

Stockfish chỉ hỗ trợ cờ vua. Bản demo cờ tướng vẫn dùng bộ chọn ngẫu nhiên. Repo chưa chứa thư viện iOS đã build. Trên macOS chạy `bash Native/Stockfish/build.sh ios`, thêm `CHIBI_STOCKFISH_IOS` vào Scripting Define Symbols của iOS rồi kiểm thử liên kết trong Xcode. Khi thiếu thư viện, game dùng phương án dự phòng. Xem `Native/Stockfish/README.md` để biết cách build và điều kiện giấy phép.

## Điều khiển trong trận

Chạm vào quân của mình rồi chạm ô đích để đi. Các ô hợp lệ được đánh dấu. Trong cờ vua, khi Tốt đến hàng cuối, chọn `queen`, `rook`, `bishop` hoặc `knight`. HUD hiển thị lượt, trạng thái chiếu/kết quả và số nước. Trận online còn hiển thị hai đồng hồ.

- Trong ván offline, chọn `Back to menu` để về menu.
- Trong ván online, chọn `Resign` để đầu hàng.
- Khi đang chờ ghép trận hoặc sau khi trận kết thúc, chọn `Back to menu` để về menu.
- `Board effects` (mặc định), `Reduced`, `Off` điều chỉnh chuyển động bắt quân ngay trên bàn. Đổi tùy chọn sẽ hủy hiệu ứng đang chạy. Trạng thái ván vẫn giữ nguyên.

Để đấu thường, khởi động API và PostgreSQL theo README của `chess-api`. Trong Editor nhập origin của API, ví dụ `http://127.0.0.1:3000`. Trên hai điện thoại dùng cùng một origin HTTPS truy cập được từ cả hai máy. Chọn cùng môn, nhấn `Find casual opponent`. Tài khoản và ghế được xác định từ session guest. Dữ liệu demo được lưu theo origin.

## Build

Để tạo APK Release ARM64 từ thư mục dự án, dùng lệnh sau với đường dẫn Unity Editor đã cài

```sh
"$UNITY_EDITOR" -batchmode -nographics -quit -projectPath "$PWD" -buildTarget Android -executeMethod MobileBuild.AndroidRelease -logFile /tmp/chibi-release-build.log
```

APK nằm ở `Builds/Android/ChibiRealms-Release.apk`. Build áp dụng nén LZ4HC, stripping Medium, giới hạn texture nhân vật 1024 px với ASTC 6×6 và artwork 2048 px với ASTC 4×4. Menu **Chibi Realms → Apply mobile asset settings** cũng áp dụng các thiết lập import và ghi số tam giác của rig vào log. Mesh compression mức Low giúp giảm dữ liệu import, giữ nguyên số tam giác. Cần xem lại hình ảnh và hoạt ảnh trên thiết bị sau khi đổi thiết lập.

Cài Android Build Support (SDK, NDK, OpenJDK) và iOS Build Support cho đúng Editor. Chạy các lệnh sau từ thư mục dự án.

```sh
"$UNITY_EDITOR" -batchmode -nographics -quit -projectPath "$PWD" -buildTarget Android -executeMethod MobileBuild.Android -logFile /tmp/chibi-android.log
"$UNITY_EDITOR" -batchmode -nographics -quit -projectPath "$PWD" -buildTarget iOS -executeMethod MobileBuild.IOS -logFile /tmp/chibi-ios.log
```

Android xuất APK ARM64 vào Builds/Android. iOS xuất project vào Builds/iOS. Mở Unity-iPhone.xcodeproj trên macOS, chọn development team và thiết bị trong Xcode để ký và chạy.

Để chạy smoke test hai client trong Editor với một database thử nghiệm, đặt CHIBI_SMOKE_ORIGIN=http://127.0.0.1:3000 rồi chạy PlayMode test TC_FEAT_004_US2_TwoGuestsCommitAndFinish. Localhost và 127.0.0.1 cung cấp hai vùng lưu guest độc lập trong cùng Editor.

## Phạm vi demo hiện tại

Demo hiện hỗ trợ cờ vua/cờ tướng, ván offline với máy hoặc hai người trên cùng thiết bị, và trận casual online. Chưa có luồng ranked, matchmaking ranked, inventory/loadout skin hay chat trong menu này. `Find casual opponent` cần server. Các nút offline không cần API.

## Trạng thái cinematic

Cinematic tạm hoãn. Khi bắt quân, hoạt ảnh của hai quân chạy ngay trên bàn. Chọn Board effects, Reduced hoặc Off trong trận.
