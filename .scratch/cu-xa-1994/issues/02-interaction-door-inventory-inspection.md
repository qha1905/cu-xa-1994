# 02: Hệ thống Tương tác Raycast, Cửa khóa, Inventory, Note & Soi 3D (Phase 2)

**What to build:** Cho phép người chơi tương tác trọn vẹn với thế giới trong phòng khi đang ở **PlayerMode** `Exploring`: trỏ tâm ngắm vào bất kỳ **Interactable** nào để nhận gợi ý tiếng Việt, nhặt **Item** vào **Inventory** (bao gồm dùng `Battery` nạp đèn pin bằng phím `R`), mở/đóng cửa xoay bản lề mượt với cơ chế tự động dùng chìa khóa hoặc khóa bởi **Puzzle**, đọc **Note** kèm tự động lưu vào **CollectedNotes**, và xoay/zoom **Inspectable** 3D chống xuyên tường cho cả vật ngoài cảnh lẫn vật phẩm trong **Inventory**.

**Blocked by:** 01: Nền tảng Core, Điều khiển Người chơi & Đèn pin (Phase 1)

**Status:** ready-for-agent

- [ ] Định nghĩa hợp đồng `IInteractable` (`GetInteractionPrompt()`, `Interact(FirstPersonController player)`) và kết nối getter tiện ích (`InventoryManager`, `InspectionSystem`, `FlashlightController`) trên `FirstPersonController`.
- [ ] `InteractionDetector` bắn Raycast từ tâm Camera theo LayerMask & tầm với khi ở `Exploring`, phát sự kiện cập nhật Crosshair/prompt lên `EventBus` khi mục tiêu thay đổi và kích hoạt tương tác khi nhấn `E`.
- [ ] Cung cấp ScriptableObject `ItemData` (`ItemId`, `DisplayName`, `Icon`, `Prefab3D`, `Description`, `IsInspectable`) và `NoteData` (`NoteId`, `Title`, `Content`, `OpenSfx`).
- [ ] `InventoryManager` tách biệt rõ **Inventory** (thêm, đếm, kiểm tra, tiêu hao **Item** theo `ItemId`) với **CollectedNotes** (lưu **Note** không trùng lặp theo `NoteId`), tích hợp `ISaveable` và nối hành động phím `R` nạp `Battery` (`+50%`, tiêu hao 1 viên, báo Toast khi hết pin hoặc pin đã đầy).
- [ ] `ItemPickup` cho phép nhặt **Item** vào **Inventory**, phát âm thanh/Toast thông báo, ẩn khỏi Scene và giữ trạng thái đã nhặt sau khi Save/Load.
- [ ] `DoorInteractable` hỗ trợ xoay bản lề mượt bằng Coroutine (không giật góc khi bấm liên tục), tự động kiểm tra và tiêu hao chìa khóa (`consumeOnUse`) từ **Inventory** khi nhấn `E`, hỗ trợ khóa ngoài bởi **Puzzle** (`Unlock()`), cùng các lệnh cho kịch bản kinh dị (`SlamShut()`, `ForceLock()`), và tích hợp `ISaveable`.
- [ ] `NoteInteractable` mở **Note** ở **PlayerMode** `ReadingNote` và tự động lưu bản sao vào **CollectedNotes**.
- [ ] `InspectableInteractable` và `InspectionSystem` dựng sân khấu soi 3D bằng URP Overlay Camera (Layer `Inspection`) + đèn chiếu riêng chống xuyên tường, hỗ trợ kéo chuột trái xoay 360 độ, con lăn chuột zoom có giới hạn, thoát bằng `ESC`/`E` về đúng **PlayerMode** trước đó, dùng chung cho cả vật ngoài cảnh lẫn **Item** trong **Inventory**.
- [ ] Toàn bộ logic thuần C# (`InventoryModel`, `CollectedNotes`, nạp `Battery`, `DoorStateLogic`, lưu/khôi phục cửa và đồ đã nhặt) có bài test hành vi chạy xanh qua `dotnet test`.
