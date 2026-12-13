# 03: Khung Giải đố Modular — Ổ khóa số 4 chữ số & Bảng cầu dao điện (Phase 3)

**What to build:** Cung cấp nền tảng **Puzzle** mở rộng được (`BasePuzzle`) tự động nối sự kiện hoàn thành sang cả `UnityEvent` trong Scene lẫn auto-save của `SaveSystem`, đồng thời hoàn thiện hai câu đố kinh điển của dòng game kinh dị Việt: ổ khóa 4 số (`PadlockPuzzle`) có góc nhìn cận cảnh điều khiển bằng chuột/bàn phím và bảng cầu dao điện (`FuseBoxPuzzle`) lắp cầu chì từ **Inventory** để bật sáng hành lang và kích hoạt sự kiện tiếp theo.

**Blocked by:** 02: Hệ thống Tương tác Raycast, Cửa khóa, Inventory, Note & Soi 3D (Phase 2)

**Status:** ready-for-agent

- [ ] `BasePuzzle` là lớp trừu tượng gắn `uniqueId` (`ISaveable`), quản lý trạng thái `IsSolved`, cung cấp các hook vào/thoát **PlayerMode** `SolvingPuzzle` và khi giải thành công sẽ phát đồng thời `UnityEvent OnPuzzleSolved` lẫn sự kiện giải **Puzzle** lên `EventBus` để kích hoạt auto-save.
- [ ] `PadlockPuzzle` hỗ trợ camera dịch mượt vào góc nhìn cận cảnh ổ khóa ở `SolvingPuzzle`, xoay 4 vòng số `0..9` wrap-around bằng cả chuột (click/scroll từng bánh) lẫn bàn phím (`A/D` chọn vòng, `W/S` tăng/giảm) kèm âm thanh lạch cạch.
- [ ] Khi nhấn `ESC` thoát khỏi `PadlockPuzzle`, dãy 4 số đang xoay dở được bảo toàn; khi xoay đúng mật mã, ổ khóa phát âm thanh mở tách, đánh dấu đã giải, kích hoạt `OnPuzzleSolved` (có thể mở khóa `DoorInteractable` liên kết) và tự trả về `Exploring`.
- [ ] `FuseBoxPuzzle` hỗ trợ danh sách `N` khe cầu chì cấu hình `requiredItem` (dùng chung 1 loại cầu chì hoặc phân biệt theo khe), tự động lắp cầu chì hợp lệ từ **Inventory** khi nhấn `E`, thông báo tiến độ (như `Đã lắp 1/3 cầu chì`) hoặc báo thiếu vật phẩm.
- [ ] Khi lắp đủ toàn bộ khe cầu chì trên `FuseBoxPuzzle`, bảng điện tự đóng cầu dao, kích hoạt `OnPuzzleSolved` (bật lại nguồn đèn hành lang và gọi chuỗi sự kiện kinh dị liên kết).
- [ ] Các **Puzzle** đã giải sẽ lưu/khôi phục chính xác trạng thái qua `SaveSystem` và không bắt người chơi giải lại.
- [ ] Toàn bộ logic thuần C# (`PadlockLogic`, `FuseBoxLogic`, cơ chế auto-save khi giải **Puzzle**) có bài test hành vi chạy xanh qua `dotnet test`.
