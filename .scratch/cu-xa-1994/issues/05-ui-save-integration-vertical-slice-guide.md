# 05: Giao diện HUD/Note/PauseMenu, Kiểm thử Save Toàn cảnh & Hướng dẫn lắp ráp Vertical Slice (Phase 4b)

**What to build:** Hoàn thiện toàn bộ giao diện người chơi bằng tiếng Việt có dấu (`TMPro`) kết nối qua `EventBus`, xác minh tính toàn vẹn của chu trình Save → Reset → Load xuyên suốt toàn bộ các hệ thống để đảm bảo không kẹt mềm (soft-lock) hay hù lặp, và cung cấp tài liệu hướng dẫn lắp ráp từng bước trong Unity Editor để chạy thử ngay một **Vertical Slice** hoàn chỉnh của **Cư Xá 1994**.

**Blocked by:** 02: Hệ thống Tương tác Raycast, Cửa khóa, Inventory, Note & Soi 3D (Phase 2), 03: Khung Giải đố Modular — Ổ khóa số 4 chữ số & Bảng cầu dao điện (Phase 3), 04: Hệ thống Kinh dị & Không khí — ScareTrigger, FlickeringLight & GhostEvent (Phase 4a)

**Status:** ready-for-agent

- [x] `HUDController` lắng nghe `EventBus` để đổi trạng thái Crosshair khi trỏ vào **Interactable**, hiển thị gợi ý hành động (`[E] ...`), Toast thông báo có tự ẩn, thanh Stamina chỉ hiện khi `<100%` rồi tự mờ đi, và chỉ báo pin đèn pin nhấp nháy đỏ khi `<20%`.
- [x] `NoteUI` hiển thị tiêu đề và nội dung cuộn được của **Note** bằng `TMPro`, hỗ trợ đóng bằng nút UI hoặc phím `E`/`ESC` và quay về đúng **PlayerMode** trước đó (`Exploring` hoặc `Paused`).
- [x] `PauseMenu` kích hoạt khi nhấn `ESC` ở `Exploring`, cung cấp đầy đủ: Resume, Save Game, Load Game, xem danh sách **CollectedNotes** (bấm để đọc lại qua `NoteUI`), xem danh sách **Inventory** (bấm để mở **Inspectable** 3D qua `InspectionSystem`), chỉnh âm lượng 3 kênh (`Master`, `SFX`, `Ambient`) & độ nhạy chuột (lưu qua `PlayerPrefs`), và Quit.
- [x] Viết bài test tích hợp đầu-cuối (end-to-end) mô phỏng một vòng chơi **Vertical Slice** đầy đủ: nhặt đồ → đọc **Note** → mở cửa khóa → giải `PadlockPuzzle` & `FuseBoxPuzzle` (kiểm tra auto-save) → kích hoạt **ScareTrigger** → Save → khởi tạo lại trạng thái thế giới → Load → xác minh toàn bộ trạng thái khôi phục chính xác, không soft-lock và không kích hoạt lặp.
- [x] Toàn bộ test suite chạy xanh 100% với `dotnet test`.
- [x] Viết tài liệu hướng dẫn lắp ráp từng bước trong Unity Editor (thiết lập URP Camera Stack cho Layer `Inspection`, tạo Layer/Tag, gắn Collider & `FootstepSurface`, nối Input Actions, và kéo-thả từng Reference trên Inspector để chơi thử ngay phòng mẫu **Vertical Slice**).
