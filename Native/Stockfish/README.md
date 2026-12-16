# Stockfish cho chế độ cờ vua

Mặc định dùng Stockfish 11 với bộ đánh giá cổ điển, không cần mạng NNUE. Nguồn ở `classic/` từ [tag sf_11](https://github.com/official-stockfish/Stockfish/tree/sf_11), commit `c3483fa9a7d7c0ffa9fcc32b467ca844cfb63790`. `classic-bridge.cpp` cung cấp hàm C cho Unity và giữ engine dùng lại giữa các lượt.

Bản Stockfish 17.1 có NNUE vẫn nằm ở `upstream/`, từ [tag sf_17.1](https://github.com/official-stockfish/Stockfish/tree/sf_17.1), commit `03e27488f3d21d8ff4dbf3065603afa21dbd0ef3`. Đặt `STOCKFISH_VARIANT=full` khi chạy script để build bản này. Hai mạng NNUE được nhúng khi biên dịch. Bản cổ điển có thể chơi yếu hơn bản 17.1.

## Build

Từ thư mục gốc dự án trên Linux

```sh
bash Native/Stockfish/build.sh linux
export ANDROID_NDK_HOME=/duong/dan/Unity/Editor/Data/PlaybackEngines/AndroidPlayer/NDK
bash Native/Stockfish/build.sh android
```

Trên macOS có Xcode, chạy `bash Native/Stockfish/build.sh ios` trước khi build iOS trong Unity. Lệnh tạo thư viện tĩnh ARM64 và metadata cho Unity. Thêm `CHIBI_STOCKFISH_IOS` vào Scripting Define Symbols của iOS sau khi tạo thư viện. Nhánh build này chưa được kiểm thử trên macOS hoặc thiết bị iOS.

Linux cần trình biên dịch C++17. Android cần NDK chạy trên Linux và tạo thư viện ARM64. Các thư viện đã build nằm trong `Assets/Plugins/`. Khi thay nguồn, build lại cả hai thư viện. Không di chuyển file `.meta` đi kèm.

Repo hiện chưa chứa binary iOS. Sau khi tạo thư viện trên macOS, kiểm tra việc liên kết trong Xcode và chạy thử trên thiết bị. Nếu thiếu thư viện, game chuyển sang bộ chọn ngẫu nhiên.

## Giấy phép

Stockfish và phần tích hợp native này theo GPL-3.0-or-later. Xem `upstream/Copying.txt` và `upstream/AUTHORS`. Khi phân phối binary, cần tuân thủ nghĩa vụ cung cấp mã nguồn tương ứng theo GPL, gồm thay đổi và hướng dẫn build. Trước khi phân phối ứng dụng, hãy rà soát tác động GPL đối với toàn bộ ứng dụng và điều kiện của các cửa hàng. Xem [hướng dẫn chính thức của Stockfish](https://stockfishchess.org/blog/2022/stockfish-15-1/).

## Phạm vi

Stockfish chỉ chơi cờ vua. Cờ tướng cần engine riêng. Game gọi engine trên luồng nền, giới hạn thời gian tìm kiếm 700 ms và xác nhận nước đi bằng luật của game.
