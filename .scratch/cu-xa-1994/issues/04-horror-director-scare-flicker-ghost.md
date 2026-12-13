# 04: Hệ thống Kinh dị & Không khí — ScareTrigger, FlickeringLight & GhostEvent (Phase 4a)

**What to build:** Trang bị bộ công cụ dàn dựng bầu không khí kinh dị tâm lý cho nhà thiết kế màn chơi: đèn huỳnh quang nhấp nháy kèm tiếng rè điện có thể bật/tắt nguồn từ xa, vùng **ScareTrigger** chạy chuỗi sự kiện kinh dị theo từng nhịp trễ (chống kích hoạt lặp sau khi Save/Load), và **GhostEvent** điều khiển bóng ma bằng máy trạng thái 4 bước hỗ trợ cả kịch bản chớp nhoáng lẫn biến mất khi người chơi quay lại nhìn thẳng.

**Blocked by:** 01: Nền tảng Core, Điều khiển Người chơi & Đèn pin (Phase 1)

**Status:** ready-for-agent

- [ ] `FlickeringLight` tạo hiệu ứng nhấp nháy ngẫu nhiên đồng bộ giữa URP `Light`, thuộc tính Emissive Material của thân đèn (dùng `MaterialPropertyBlock`) và âm thanh rè điện 3D; cung cấp `SetPowerState(bool isPowered)` để cúp điện đột ngột hoặc bật sáng lại từ `FuseBoxPuzzle` / **ScareTrigger**.
- [ ] `GhostEventController` chạy máy trạng thái 4 trạng thái (`Dormant` → `Appearing` → `Active` → `Vanishing`) hỗ trợ 2 kịch bản dựng sẵn: `FlashAppear` (hiện trong thời lượng cấu hình, tùy chọn lướt theo hướng định sẵn rồi biến mất) và `PeekAndVanish` (tích lũy thời gian khi người chơi nhìn thẳng vào bóng ma bằng góc nhìn camera + raycast tầm nhìn, đủ ngưỡng hoặc hết timeout thì biến mất đột ngột).
- [ ] `ScareTrigger` yêu cầu `BoxCollider` dạng `IsTrigger`, hỗ trợ `triggerOnce`, tích hợp `ISaveable` (`uniqueId`) và thực thi danh sách `TimedScareStep` (mỗi bước có độ trễ giây + `UnityEvent`) để ghép nối chuỗi đóng sầm cửa, tắt đèn, phát âm thanh 3D sau lưng và kích hoạt **GhostEvent**.
- [ ] Khi tải lại game sau khi một **ScareTrigger** (`triggerOnce = true`) đã chạy, vùng kích hoạt đó không chạy lại nữa.
- [ ] Toàn bộ logic thuần C# (`FlickerLogic`, `GhostEventStateMachine`, `ScareSequenceLogic` và lưu/khôi phục trạng thái trigger) có bài test hành vi chạy xanh qua `dotnet test`.
