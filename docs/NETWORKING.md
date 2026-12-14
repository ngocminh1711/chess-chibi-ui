# Casual networking

CasualClient sử dụng SocketIOUnity 1.1.5 tại commit 00e176cdc31b1cd06bdc556ac919f9bcd166d7ee. Package Manager lưu commit trong packages-lock.json. Client sử dụng Newtonsoft, namespace /game, Socket.IO auth.accessToken, Engine.IO 4 và hỗ trợ polling/WebSocket. Callback về UI chạy trên Unity main thread.

GuestVault dùng Android Keystore với AES-GCM hoặc iOS Keychain cho refresh token. Trong Editor, token nằm trong bộ nhớ của tiến trình. API xoay refresh token sau mỗi lần sử dụng. Client lưu token mới trước khi nối socket.

MatchScreen gửi nước đi theo tọa độ ADR-001, chờ snapshot từ server rồi mới cập nhật board. Khi reconnect, client tham gia lại match và dựng lại state từ biên bản theo thứ tự. Màn hình đồng hồ tính từ số mili giây và mốc thời gian của server. Chạy thử trên thiết bị theo docs/SETUP.md để kiểm tra lưu session, chạm, suspend/resume và mạng di động.
