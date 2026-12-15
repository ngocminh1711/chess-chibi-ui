# Chạy bản demo

Mở thư mục chess-ui trong Unity Hub bằng Editor 6000.3.25f1. Chọn Assets/_Project/Scenes/Casual.unity và nhấn Play. Menu hỗ trợ cờ vua, cờ tướng, đấu với máy hoặc hai người trên cùng thiết bị. Resume offline game khôi phục biên bản lưu trên thiết bị.

Để đấu thường, khởi động API và PostgreSQL theo README của chess-api. Trong Editor nhập origin của API, ví dụ http://127.0.0.1:3000. Trên hai điện thoại dùng cùng một origin HTTPS truy cập được từ cả hai máy. Chọn cùng môn, nhấn Find casual opponent. Tài khoản và ghế được xác định từ session guest. Dữ liệu demo được lưu theo origin.

## Build

Cài Android Build Support (SDK, NDK, OpenJDK) và iOS Build Support cho đúng Editor. Từ thư mục project chạy:

```sh
"$UNITY_EDITOR" -batchmode -nographics -quit -projectPath "$PWD" -buildTarget Android -executeMethod MobileBuild.Android -logFile /tmp/chibi-android.log
"$UNITY_EDITOR" -batchmode -nographics -quit -projectPath "$PWD" -buildTarget iOS -executeMethod MobileBuild.IOS -logFile /tmp/chibi-ios.log
```

Android xuất APK ARM64 vào Builds/Android. iOS xuất project vào Builds/iOS. Mở Unity-iPhone.xcodeproj trên macOS, chọn development team và thiết bị trong Xcode để ký và chạy.

Để chạy smoke test hai client trong Editor với một database thử nghiệm, đặt CHIBI_SMOKE_ORIGIN=http://127.0.0.1:3000 rồi chạy PlayMode test TC_FEAT_004_US2_TwoGuestsCommitAndFinish. Localhost và 127.0.0.1 cung cấp hai vùng lưu guest độc lập trong cùng Editor.

## Xem hiệu ứng bắt quân

Trong menu chọn **Capture effects: Full**, mở ván và thực hiện một nước bắt hợp lệ. Sân khấu 3D xuất hiện ngắn với hai quân. Nhấn **Skip** để đóng. Nút Capture effects trong trận chuyển qua Reduced và Off. Có thể chọn Two players để tự tạo tình huống bắt quân.

APK đã build trước ngày 2026-12-15 có quân 3D nhưng chưa chứa cinematic mới. Để cài phiên bản có hiệu ứng, build lại theo lệnh Android ở trên.
