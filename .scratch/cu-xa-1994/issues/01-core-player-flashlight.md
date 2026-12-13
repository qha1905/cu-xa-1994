# 01: Nền tảng Core, Điều khiển Người chơi & Đèn pin (Phase 1)

**What to build:** Thiết lập nền tảng kiến trúc sự kiện (`EventBus`), điều phối **PlayerMode** tập trung (`GameManager`), âm thanh không gian (`AudioManager`), khung lưu/tải JSON (`SaveSystem`) và mang lại trải nghiệm di chuyển góc nhìn thứ nhất hoàn chỉnh kèm đèn pin: người chơi đi bộ, chạy nhanh có Stamina, ngồi mượt chống xuyên trần, nghe bước chân theo **FootstepSurface**, bật/tắt đèn pin có hao pin và nhấp nháy khi pin yếu — toàn bộ logic cốt lõi đều chạy xanh dưới bộ test tự động `.NET` đầu tiên của dự án.

**Blocked by:** None (can start immediately)

**Status:** ready-for-agent

- [x] Khởi tạo cấu trúc thư mục mô-đun chuẩn Unity URP (namespace `HorrorGame.<Module>`, tương thích Unity 2022.3 LTS / Unity 6 LTS) và project test `.NET` độc lập chạy xanh lệnh `dotnet test`.
- [x] `EventBus` thuần C# hỗ trợ đăng ký, hủy đăng ký an toàn khi đang phát sự kiện và truyền sự kiện kiểu tĩnh giữa các hệ thống; được kiểm thử tự động.
- [x] `GameManager` quản lý máy trạng thái 5 **PlayerMode** loại trừ nhau (`Exploring`, `ReadingNote`, `InspectingItem`, `SolvingPuzzle`, `Paused`), tự động đồng bộ khóa/hiện con trỏ chuột, `Time.timeScale` khi `Paused` và phát sự kiện chuyển chế độ qua `EventBus`.
- [x] `AudioManager` hỗ trợ 3 kênh âm lượng (`Master`, `SFX`, `Ambient`), phát 2D SFX, Object Pool cho 3D Spatial SFX và crossfade mượt cho Ambient Loop.
- [x] `SaveSystem` định nghĩa hợp đồng `ISaveable` (`uniqueId`) và seam `ISaveStorage` (lưu JSON cục bộ ở production, `InMemorySaveStorage` trong test), lưu/khôi phục vị trí-góc nhìn người chơi và mức pin đèn pin.
- [x] Seam `IPlayerInput` + adapter New Unity Input System (kèm Input Actions asset dựng sẵn) cho phép chuyển đổi hoặc giả lập đầu vào sạch sẽ trong test.
- [x] `FirstPersonController` hỗ trợ WASD, xoay chuột, chạy nhanh (Shift) tiêu hao Stamina có độ trễ hồi `1.0s` và trạng thái *exhausted* yêu cầu hồi tối thiểu `20%`, ngồi (Ctrl mặc định Toggle, tùy chọn Hold) nội suy mượt chiều cao Collider/Camera kèm kiểm tra vướng trần (ceiling check).
- [x] `HeadBob` tạo chuyển động nhấp nhô theo trạng thái đi/chạy/ngồi và kích hoạt âm thanh bước chân 3D theo **FootstepSurface** (`Wood`, `Tile`, `Concrete`, `Carpet`, `Metal`, fallback bề mặt mặc định).
- [x] `FlashlightController` bật/tắt bằng `F` kèm âm thanh công tắc, hao pin khi bật ở `Exploring`, nhấp nháy bất ổn dưới `20%`, tắt hẳn ở `0%`, hỗ trợ nạp pin `+50%` (tối đa `100%`), và tự đóng băng hao pin cùng khóa phím `F` khi không ở `Exploring`.
- [x] Toàn bộ logic thuần C# (`EventBus`, `PlayerMode`, Stamina/Locomotion/Crouch, `Flashlight`, `SaveSystem`) được bao phủ bằng bài test hành vi qua `dotnet test` và chạy xanh 100%.
