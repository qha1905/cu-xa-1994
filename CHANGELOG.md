# Lịch sử chỉnh sửa — Cư Xá 1994

Tài liệu này ghi lại toàn bộ các mốc xây dựng, chỉnh sửa sau code review và tiến độ kiểm thử của dự án **Cư Xá 1994**.

---

## Khởi tạo & Đặc tả kiến trúc (`2026-12-13`)

### `1a39082` — `chore: thiết lập agent skills, GLOSSARY và các tài liệu ADR kiến trúc`
- Khởi tạo `.gitignore` chuẩn Unity + giữ theo dõi `Tests.Core/*.csproj`.
- Thiết lập tài liệu ngôn ngữ miền [GLOSSARY.md](GLOSSARY.md) và cấu hình issue tracker cục bộ trong `docs/agents/`.
- Chốt 2 quyết định kiến trúc cốt lõi:
  - `ADR-0001`: Tách Pure C# Core Logic khỏi `MonoBehaviour` adapter mỏng.
  - `ADR-0002`: Dùng Typed C# `EventBus` cho giao tiếp liên-module kết hợp `UnityEvent` cục bộ trong Scene.

### `bcb3227` — `chore: đặt tên dự án và cấu hình GitHub remote cho Cư Xá 1994`
- Chốt tên dự án **Cư Xá 1994** trong `GLOSSARY.md` và cấu hình GitHub remote `https://github.com/qha1905/cu-xa-1994.git` trong `AGENTS.md`.

### `424773a` — `docs: xuất bản tài liệu spec cho Vertical Slice Cư Xá 1994`
- Xuất bản bản đặc tả tổng thể `.scratch/cu-xa-1994/spec.md` gồm 43 User Stories, kiến trúc chi tiết 7 module và chiến lược kiểm thử TDD theo 2 boundary seam (`IPlayerInput`, `ISaveStorage`).

### `81e6079` — `docs: tách spec Cư Xá 1994 thành 5 ticket triển khai theo vertical slice`
- Chia nhỏ spec thành 5 ticket độc lập trong `.scratch/cu-xa-1994/issues/` (`01` → `05`) tương ứng với các Phase 1, 2, 3, 4a và 4b.

---

## Phase 1: Nền tảng Core, Điều khiển Người chơi & Đèn pin (`2026-12-13`)

### `f6623e8` — `feat(phase1): triển khai nền tảng Core, FirstPersonController, HeadBob, đèn pin và bộ test Tests.Core`
- **Test suite `.NET`**: khởi tạo `Tests.Core/Tests.Core.csproj` (`LangVersion 9.0`, xUnit) cùng 2 boundary fake `FakePlayerInput` và `InMemorySaveStorage`.
- **Module `HorrorGame.Core`**:
  - `EventBus` & `CoreEvents`: Pub/Sub kiểu tĩnh an toàn khi `Subscribe`/`Unsubscribe` ngay trong lúc `Publish`.
  - `PlayerMode`, `PlayerModeStateMachine` & `GameManager`: điều phối 5 **PlayerMode** loại trừ nhau (`Exploring`, `ReadingNote`, `InspectingItem`, `SolvingPuzzle`, `Paused`), tự đồng bộ khóa/hiện con trỏ chuột và `Time.timeScale`.
  - `AudioVolumeSettings` & `AudioManager`: 3 kênh (`Master`, `SFX`, `Ambient`), phát 2D SFX, Object Pool cho 3D Spatial SFX và crossfade mượt cho Ambient Loop.
  - `ISaveable`, `ISaveStorage`, `SimpleJson` (thuần C# dùng `InvariantCulture`), `SaveSystem`, `FileSaveStorage` & `SaveManager`.
- **Module `HorrorGame.Player`**:
  - `IPlayerInput`, `UnityInputSystemAdapter` và asset New Unity Input System `HorrorGameInputActions.inputactions`.
  - `StaminaModel`, `PlayerLocomotionLogic`, `PlayerPoseSaveable` & `FirstPersonController`: WASD chuẩn hóa đi chéo, xoay chuột clamp pitch, Shift tiêu hao Stamina (delay hồi `1.0s`, *exhausted* mở lại ở `20%`), ngồi Toggle/Hold nội suy mượt kèm kiểm tra vướng trần.
  - `FootstepSurface`, `HeadBobLogic`, `FootstepSurfaceMarker` & `HeadBob`: nhấp nhô camera theo trạng thái và phát bước chân 3D theo vật liệu sàn (`Wood`, `Tile`, `Concrete`, `Carpet`, `Metal`, fallback `Default`).
  - `FlashlightModel` & `FlashlightController`: bật/tắt `F`, hao pin ở `Exploring`, nhấp nháy dưới `20%`, tắt hẳn ở `0%`, nạp pin `+50%` (tối đa `100%`), đóng băng hao pin và khóa phím `F` ngoài `Exploring`.

### `80c497a` — `fix(phase1): khắc phục các phát hiện code review cho HeadBob, ceiling check, Stamina events và AudioManager`
- Sửa lỗi giật ngang camera ở `HeadBobLogic` bằng chu kỳ wrap `4π` cho `Cos(phase * 0.5)`, đưa `actualPlanarSpeed` vào tính toán để đâm vào tường không phát bước chân, và đổi `HeadBob` sang áp dụng delta offset ở `LateUpdate()` tránh xung đột với nội suy chiều cao ngồi.
- Cải thiện ceiling check trên `PlayerLocomotionLogic` & `FirstPersonController`: kiểm tra liên tục kể cả khi đang đứng dậy nửa chừng và chuyển sang `OverlapCapsuleNonAlloc` có lọc bỏ hierarchy của Player.
- Chuyển việc phát `StaminaChangedEvent` vào lớp Pure C# `StaminaModel` đúng `ADR-0001`.
- Thêm pool 2D SFX trên `AudioManager` tránh ảnh hưởng pitch âm phát chồng, lưu trọng số thực tế 2 nguồn Ambient để ngắt ngang crossfade không nhảy âm lượng, thay `?.` bằng kiểm tra `!= null` trên các `MonoBehaviour` Singleton và gộp helper vào `CoreMath`.
- **Kiểm thử**: `34/34` bài test xanh.

---

## Phase 2: Tương tác Raycast, Cửa khóa, Inventory, Note & Soi 3D (`2026-12-13`)

### `a1907be` — `feat(phase2): triển khai hệ thống tương tác, cửa khóa, Inventory, CollectedNotes, Note và soi 3D`
- **Module `HorrorGame.Inventory`**:
  - ScriptableObject `ItemData` & `NoteData`.
  - `InventoryModel` & `InventoryEvents`: tách biệt **Inventory** (thêm/đếm/kiểm tra/tiêu hao theo `ItemId`) với **CollectedNotes** (chống trùng theo `NoteId`, giữ thứ tự thu thập), tích hợp `ISaveable`.
  - `BatteryReloadLogic` & `InventoryManager`: nối phím `R` ở `Exploring` nạp `+50%` pin đèn pin, tiêu hao 1 viên `Battery`, báo Toast khi đầy hoặc hết pin dự phòng.
- **Module `HorrorGame.Interaction`**:
  - Hợp đồng `IInteractable` và kết nối getter `InventoryManager`, `InspectionSystem`, `FlashlightController` trên `FirstPersonController`.
  - `InteractionTargetTracker` & `InteractionDetector`: Raycast tâm Camera ở `Exploring`, phát `InteractionPromptChangedEvent` và gọi `Interact` khi nhấn `E`.
  - `PickupStateLogic` & `ItemPickup`: nhặt **Item**, SFX/Toast, ẩn khỏi Scene và lưu trạng thái không hồi sinh sau Save/Load.
  - `DoorStateLogic` & `DoorInteractable`: xoay bản lề mượt chống giật góc khi bấm liên tục, tự dùng/tiêu hao chìa khóa (`consumeKeyOnUse`), hỗ trợ khóa bởi **Puzzle** (`Unlock()`) và lệnh kinh dị (`SlamShut()`, `ForceLock()`), tích hợp `ISaveable`.
  - `NoteReadLogic` & `NoteInteractable`: mở **Note** ở `ReadingNote`, tự lưu bản sao vào **CollectedNotes** và phát `NoteOpenRequestedEvent`.
  - `InspectionLogic`, `InspectableInteractable` & `InspectionSystem`: sân khấu soi 3D dùng URP Overlay Camera + đèn chiếu riêng trên Layer `Inspection`, xoay 360°, zoom min/max, thoát `ESC`/`E` về đúng **PlayerMode** trước đó.

### `a3f2ea8` — `fix(phase2): khắc phục các phát hiện code review cho ForceLock, InspectionSystem, InteractionDetector và vòng đời Save`
- Thêm cờ `IsForceLocked` (có lưu/khôi phục qua `ISaveable`) trong `DoorStateLogic` để cửa bị cưỡng bức khóa bởi **ScareTrigger** không thể bị mở lại bằng chìa khóa.
- Chuyển toàn bộ input của `InspectionSystem` (`InspectRotate`, `InspectZoom`, `Interact`, `Pause`) qua seam `IPlayerInput` và `HorrorGameInputActions.inputactions`; ép `cullingMask` của `inspectionCamera`/`inspectionLight` đúng Layer `Inspection`; subscribe `PlayerModeChangedEvent` chống kẹt sân khấu khi `LoadGame()` reset mode; chống tự đóng/mở lại cùng frame bằng `Time.frameCount`.
- Thêm fallback lấy camera ở `Start()` trên `InteractionDetector` và mặc định `QueryTriggerInteraction.Ignore` để không bị **ScareTrigger** chắn raycast.
- Chuyển `SaveManager.Register()` lên `Awake()` trên `InventoryManager`/`ItemPickup`/`DoorInteractable`, thêm `OnDisable()` reset `_swingCoroutine` trên `DoorInteractable`, và loại bỏ trùng lặp cấu hình/SFX nạp pin giữa `InventoryManager` và `FlashlightController`.
- **Kiểm thử**: `50/50` bài test xanh.

---

## Phase 3: Khung Giải đố Modular — PadlockPuzzle & FuseBoxPuzzle (`2026-12-13`)

### `95f577d` — `feat(phase3): triển khai BasePuzzle, PadlockPuzzle, FuseBoxPuzzle và tự động lưu khi giải Puzzle`
- **Auto-Save**: thêm `PuzzleSolvedEvent` trong `CoreEvents`, kết nối `SaveSystem` (`IDisposable`) tự động lưu game mỗi khi có **Puzzle** được giải.
- **Module `HorrorGame.Puzzles`**:
  - `BasePuzzle`: lớp trừu tượng triển khai `IInteractable` & `ISaveable`, gắn `UnityEvent OnPuzzleSolved` và phát `PuzzleSolvedEvent` sau khi các phản ứng cục bộ trong Scene hoàn tất (chống soft-lock).
  - `PadlockLogic` & `PadlockPuzzle`: ổ khóa 4 vòng số `0..9` wrap-around, Lerp camera mượt vào cận cảnh ở `SolvingPuzzle`, xoay bằng cả chuột (click/scroll từng bánh) lẫn bàn phím (`A/D`, `W/S`, `ESC`), bảo toàn dãy số khi thoát và lưu/khôi phục qua `SaveSystem`.
  - `FuseBoxLogic` & `FuseBoxPuzzle`: hỗ trợ `N` khe cầu chì (dùng chung hoặc phân biệt theo khe), tự lắp từ **Inventory**, Toast tiến độ tiếng Việt (`Đã lắp X/N cầu chì.`), gạt cần cầu dao và bảo toàn tiến độ lắp dở qua Save/Load.

### `d132123` — `fix(phase3): khắc phục các phát hiện code review cho BasePuzzle, camera/input seam PadlockPuzzle, FuseBox và SaveSystem`
- Giải quyết xung đột camera `PadlockPuzzle` ↔ `HeadBob` bằng `HeadBob.ResetBobImmediate()` và tạm nhường camera khi ở `SolvingPuzzle`; bổ sung `ExitPuzzle()` trong `PadlockPuzzle.OnDisable()`, null-check trong coroutine Lerp & `wheelTransforms`.
- Bổ sung `PointerX`/`PointerY` (`PointerPosition`) vào seam `IPlayerInput` và `HorrorGameInputActions.inputactions` để `PadlockPuzzle` không gọi trực tiếp `Mouse.current`.
- Chuẩn hóa `BasePuzzle` trực tiếp sở hữu `IsSolved`, đúng tên hook `EnterPuzzle()`/`ExitPuzzle()`/`MarkSolved()`, tự tắt collider khi đã giải và cung cấp `Play3D()` dùng chung; `InteractionDetector` bỏ qua target có prompt rỗng.
- Sửa `FuseBoxLogic.RestoreStateJson` tự đánh dấu `IsSolved = true` nếu toàn bộ khe đã đầy (chống soft-lock); khôi phục `SaveSystem.DeleteSave` và `using` dispose sạch trong test.
- **Kiểm thử**: `58/58` bài test xanh.

---

## Phase 4a: Horror Director — FlickeringLight, ScareTrigger & GhostEvent (`2026-12-13`)

### `58cebef` — `feat(phase4a): triển khai FlickeringLight, ScareTrigger và GhostEventController`
- `FlickerLogic` & `FlickeringLight`: nhấp nháy ngẫu nhiên trong biên độ cấu hình với seed xác định, đồng bộ URP `Light`, Emissive Material qua `MaterialPropertyBlock` (0 cấp phát material thừa), âm thanh rè điện 3D, hỗ trợ `SetPowerState(bool)` và `ISaveable`.
- `ScareSequenceLogic` & `ScareTrigger`: yêu cầu `BoxCollider` dạng `IsTrigger`, chạy tuần tự mảng `TimedScareStep`, hỗ trợ `triggerOnce` và `ISaveable` chống hù lặp sau Save/Load.
- `GhostEventStateMachine` & `GhostEventController`: máy trạng thái 4 bước (`Dormant` → `Appearing` → `Active` → `Vanishing`) hỗ trợ 2 kịch bản `FlashAppear` (có tùy chọn lướt) và `PeekAndVanish` (kiểm tra góc nhìn camera + raycast tầm nhìn, tích lũy `lookDetectTime`, reset khi quay mặt đi, và có timeout).

### `c3d085b` — `fix(phase4a): khắc phục các phát hiện code review cho FlickeringLight, âm thanh 3D ScareTrigger và tầm nhìn/timeout GhostEvent`
- Sửa vòng đời `FlickeringLight` (`OnEnable`/`OnDisable` dừng `buzzAudioSource`, hỗ trợ `SetPowerState()` trước `Awake()`, bỏ qua cập nhật `MaterialPropertyBlock` thừa khi không đổi).
- Bổ sung `sfx3DClip` & `sfx3DPoint` vào `ScareTrigger.TimedScareStep` để phát âm thanh 3D sau lưng trực tiếp qua Object Pool của `AudioManager`.
- Tách `peekTimeoutSeconds` (`12s`) khỏi `flashActiveDuration` (`1.2s`) trên `GhostEventController`, dùng `Physics.RaycastNonAlloc` lọc bỏ collider của chính Player, phát `onGhostVanished` khi biến mất hẳn và dọn dẹp `GhostEventStateMachine`.
- **Kiểm thử**: `66/66` bài test xanh.

---

## Phase 4b: Giao diện HUD/Note/PauseMenu, Kiểm thử Save Toàn cảnh & Hướng dẫn Vertical Slice (`2026-12-13`)

### `51c8d53` — `feat(phase4b): triển khai HUDController, NoteUI, PauseMenu, bài test E2E Vertical Slice và hướng dẫn lắp ráp Unity URP`
- **Module `HorrorGame.UI`**:
  - `HUDStateLogic` & `HUDController`: lắng nghe `EventBus` cập nhật Crosshair + gợi ý `[E] ...`, hàng đợi Toast tự mờ, thanh Stamina ẩn ở `100%` và chỉ báo pin đèn pin chớp đỏ khi `<20%` bằng `TMPro`.
  - `NoteUI`: hiển thị **Note** tiếng Việt có dấu cuộn được, đóng bằng nút UI hoặc `E`/`ESC` qua seam `IPlayerInput` và quay về đúng **PlayerMode** trước đó (`Exploring` hoặc `Paused`).
  - `PauseMenu`: kích hoạt bằng `ESC` ở `Exploring`, cung cấp Resume, Save/Load, danh sách **CollectedNotes** mở lại `NoteUI`, danh sách **Inventory** mở soi 3D qua `InspectionSystem`, thanh trượt 3 kênh âm lượng (`Master`/`SFX`/`Ambient`) & độ nhạy chuột (lưu qua `PlayerPrefs`), và Quit.
- **Kiểm thử E2E & Tài liệu**:
  - Thêm bài test tích hợp toàn cảnh `VerticalSliceEndToEndTests` nối toàn bộ 14 hệ thống cốt lõi (nhặt đồ → nạp pin → đọc **Note** → soi 3D → giải `PadlockPuzzle` auto-save → mở cửa khóa → giải `FuseBoxPuzzle` auto-save → `FlickeringLight` & `ScareTrigger` & `GhostEvent` → Save → Reset → Load).
  - Xuất bản tài liệu hướng dẫn lắp ráp từng bước trong Unity Editor [docs/vertical-slice-setup-guide.md](docs/vertical-slice-setup-guide.md).

### `fix(phase4b)` — Khắc phục các phát hiện code review cho UI, chống mở lại cùng frame và tài liệu URP
- Chống mở lại `NoteUI`/`Inspectable` trong cùng frame khi đóng bằng phím `E` ngay tại `InteractionDetector` (`_returnedToExploringFrame`).
- Bổ sung điều hướng quay lại `MainPanel` trong `PauseMenu` (`backToMainButtons` + nhấn `ESC` từ panel con), dùng `Slider.SetValueWithoutNotify` và phòng thủ `panelRoot != gameObject` trên `PauseMenu`/`NoteUI`.
- Tắt `blocksRaycasts`/`interactable` trên `ToastPanel` & `StaminaBar` của `HUDController`, chuyển việc phát trạng thái pin ban đầu sang `FlashlightController.Start()`, đồng bộ cảnh báo đỏ từ `FlashlightChangedEvent.IsLowBattery` và cache chuỗi phần trăm pin tránh cấp phát GC mỗi frame.
- Mở rộng `VerticalSliceEndToEndTests` giữ lại **Item** tồn kho để xác minh khôi phục `Inventory` không rỗng sau Save/Load, và chuẩn hóa hướng dẫn `Directional Light` cho Layer `Inspection` trong URP.
- **Kiểm thử**: `71/71` bài test xanh (`0 Warning(s)`, `0 Error(s)`).

---

## Hoàn thiện Tương tác Môi trường & Dựng Vertical Slice Unity MCP (`2026-12-14`)

### `feat(interaction)` — Bổ sung quạt trần quay, công tắc tường tương tác và mở cửa đẩy 2 chiều
- **`DoorInteractable`**: Thêm `openAwayFromPlayer` để cửa luôn mở đẩy sang phía đối diện so với vị trí đứng của người chơi (đứng trong phòng ngủ mở sang hành lang và ngược lại).
- **`CeilingFanSpinner`**: Script quay cụm cánh quạt trần quanh trục Y với tăng/giảm tốc theo quán tính khi bật/tắt.
- **`ToggleSwitchInteractable`**: Triển khai `IInteractable` cho công tắc tường 1994 bật/tắt quạt trần và đèn, có nghiêng nút công tắc vật lý và phát âm thanh tách 3D.
- **Dựng bối cảnh & âm thanh trong Unity 6 URP (qua Unity MCP)**: Hoàn thiện kiến trúc phòng ngủ + hành lang Cư Xá 1994, 4 bộ Texture PBR + Normal Map (tường vôi bong tróc, gạch bông 1994, gỗ cũ, trần thấm nước), ánh sáng đêm + sương mù Fog + `Global Volume` Post-Processing, tượng gỗ cổ (kèm mã `1994` khắc dưới đáy khi soi 3D), ổ khóa 4 bánh xe số `0–9`, bóng ma Áo Dài, đồ trang trí 1994, làm nét UI `1920×1080` và 6 clip âm thanh kinh dị `.wav`.
- **Kiểm thử**: `71/71` bài test xanh (`0 Warning(s)`, `0 Error(s)`).

---

## Mở rộng Bản đồ & Lối chơi Đồng Tháp 1994 — Phase E1 (`2026-12-14`)

### `feat(phase-e1)` — Xuất bản spec 6 Zone Đồng Tháp, triển khai cửa sắt xếp, mạng dây chỉ đỏ và đạo cụ động
- **Spec & Tickets**: Xuất bản `.scratch/cu-xa-1994-dong-thap/spec.md` và 5 ticket triển khai cho bản đồ 6 Zone liên thông bối cảnh miền Tây — Đồng Tháp 1994.
- **`HorrorGame.Interaction`**:
  - `SlidingIronGateLogic` (`ISaveable`) & `SlidingIronGateInteractable`: cửa sắt xếp kéo trượt, hỗ trợ khóa chìa/Puzzle, `Rattle()`, `SlamShut()`, `ForceLock()` và lưu trạng thái.
  - `RedThreadBarrierLogic` (`ISaveable`) & `RedThreadBarrierInteractable`: mạng dây chỉ đỏ chắn ngõ hẹp, yêu cầu **Item** Kéo cắt trong **Inventory**, lưu trạng thái đã cắt.
  - Mở rộng `CeilingFanSpinner` với `SetSpeedMultiplier()` và `StopAbruptly()` cho `ScareTrigger`.
  - Bổ sung đạo cụ động: `CandleFlickerLight`, `BoatGentleRock`, `CrtTvScareProp` (`ISaveable`), `DripWaterAudio`.
- **Kiểm thử**: `78/78` bài test xanh (`SlidingIronGateLogicTests`, `RedThreadBarrierLogicTests`).

---

## Mở rộng Bản đồ & Lối chơi Đồng Tháp 1994 — Phase E2 (`2026-12-14`)

### `feat(phase-e2)` — Triển khai giải đố dò sóng Radio (`RadioTunerPuzzle`) và Nghi lễ Phòng Thờ Cấm (`AltarRitualPuzzle`)
- **`HorrorGame.Puzzles`**:
  - `RadioTunerLogic` (`ISaveable`) & `RadioTunerPuzzle` (`BasePuzzle`): hỗ trợ yêu cầu băng cassette từ **Inventory**, tính độ rõ tín hiệu `[0..1]`, trộn âm lượng nhiễu sóng với manh mối đờn ca tài tử, khóa sóng & tự động lưu qua `PuzzleSolvedEvent`.
  - `AltarRitualLogic` (`ISaveable`), `AltarRitualPuzzle` (`BasePuzzle`) & `AltarPuppetInteractable`: kết hợp đặt đủ lễ vật lên mâm đồng và xoay các tượng rối gỗ về đúng hướng bàn thờ để giải phong ấn.
- **Kiểm thử**: `82/82` bài test xanh (`RadioTunerLogicTests`, `AltarRitualLogicTests`).

---

## Mở rộng Bản đồ & Lối chơi Đồng Tháp 1994 — Phase E3 (`2026-12-14`)

### `feat(phase-e3)` — Triển khai hành vi tượng rối gỗ tự dịch chuyển (`StatueShift`), chuyển khí quyển vùng (`ZoneAtmosphereTrigger`) và bài test E2E 6 Zone
- **`HorrorGame.Horror`**:
  - `StatueShiftLogic` (`ISaveable`) & `StatueShiftController`: hình nhân rối gỗ tự xoay đầu/đổi tư thế khi người chơi quay mặt đi khỏi tầm nhìn (dùng `Vector3.Dot` + `RaycastNonAlloc` lọc Player), phát tiếng gỗ kẹt 3D và lưu `CurrentPoseIndex`.
  - `ZoneAtmosphereTrigger`: vùng kích hoạt nội suy mượt `RenderSettings.fogColor`/`fogDensity` và crossfade Ambient Audio qua `AudioManager` giữa khu vực trong nhà và sân gạch tàu/bến nước ven kênh Đồng Tháp.
- **Kiểm thử**: `85/85` bài test xanh (`StatueShiftLogicTests`, `DongThapEndToEndTests` toàn trình 6 Zone + Save/Load giữa chừng).

---

## Mở rộng Bản đồ & Lối chơi Đồng Tháp 1994 — Phase E4 & E5 (`2026-12-14`)

### `feat(phase-e5)` — Xây dựng `DongThapMapBuilder` (Editor Tool) và sinh trọn bộ bản đồ 6 Zone `DongThap1994_Full.unity`
- **Tài nguyên Mỹ thuật & Âm thanh Đồng Tháp (Phase E4 — trong Unity project)**:
  - 6 bộ Texture PBR + Normal Map (`Tex_Floor_Checkered90s`, `Tex_Floor_GachTauWet`, `Tex_Wall_TealMold`, `Tex_Wall_RawBrickOld`, `Tex_Wall_BambooWood`, `Tex_Altar_YellowCloth`).
  - 8 clip âm thanh `.wav` miền Tây đêm khuya (`Amb_Outdoor_DongThapNight`, `Sfx_IronGateSlide`, `Sfx_ScissorsSnip`, `Sfx_RadioStatic`, `Sfx_RadioClue`, `Sfx_StatueCreak`, `Sfx_CrtStatic`, `Sfx_WaterDrip`).
- **Công cụ Editor (`Assets/_Project/Scripts/Editor/DongThapMapBuilder.cs`)**:
  - Menu **`CuXa1994 → Build Dong Thap 1994 Map`** tự động tạo scene mới `Assets/_Project/Scenes/DongThap1994_Full.unity` (giữ nguyên `SampleScene.unity`), sinh 8 `ItemData`, 4 `NoteData`, 27 URP Materials, trọn bộ kiến trúc & props 6 Zone (tách node con `Visual` để dễ thay mesh `.fbx`), nối sẵn toàn bộ Puzzle (`Padlock`, `RadioTuner`, `AltarRitual`, `FuseBox`), `SlidingIronGate`, `RedThreadBarrier`, `StatueShift`, `ScareTrigger`, `GhostEvent`, `ZoneAtmosphereTrigger` và UI HUD/NoteUI/PauseMenu.
- **Kiểm thử**: `85/85` bài test `.NET` xanh (`0 Warning`, `0 Error`); Unity 6 URP biên dịch `0 Error`, kiểm chứng trực quan toàn bộ 6 Zone.

### `fix(phase-e5)` — Khắc phục phím ESC PauseMenu, tên tượng gỗ, vị trí ổ khóa cạnh cửa, bít kín khe hở tường và mùng ngủ bán trong suốt
- **Sửa lỗi `ESC` không mở PauseMenu / đóng NoteUI**: Tự động nối lại tham chiếu `playerController` trên `PauseMenu` và `NoteUI` tới `Player` mới tạo trong `DongThapMapBuilder.BuildUiCanvas()`.
- **Sửa lỗi tên tượng gỗ (`Old_Statue_Z1`)**: Gán đúng trường `displayNameOverride = "Tượng rối gỗ cổ"` trên `InspectableInteractable`.
- **Dời `Padlock_Z1_Main` ra ngay cạnh cửa chính (`X = 2.88, Y = 1.25, Z = 3.84`)** và dịch công tắc quạt sang `X = 3.55`.
- **Bít kín 2 khe hở tường**: Kéo dài `Wall_Z2_East_N` tới `Z = 16.1` (bít góc tây bắc Zone 6) và bổ sung `Fence_Z4_NorthL` (bít góc tây bắc Zone 4 cạnh Phòng Thờ Cấm).
- **Hoàn thiện thẩm mỹ**: Chuyển mùng ngủ sang URP Transparent (`Mat_DT_MosquitoNet`, alpha `0.24`), thêm 2 chân đỡ kệ bếp `Shelf_Z3A_Brick`, thêm phát sáng đỏ nhẹ (`Mat_DT_RedThreadGlow`) cho mạng dây chỉ đỏ trong ngõ hẹp.

### `fix(phase-e5)` — Bổ sung manh mối số đỏ trên tường cho 4 Tượng Rối Gỗ, tạo hình con ma chi tiết, đặt kéo trên nắp lu, giọng nói radio tiếng Việt, chặn rơi khỏi hồ nước và sửa hộp cầu dao thành 2 khe
- **Manh mối xoay 4 Tượng Rối Gỗ (`2, 1, 3, 2`)**:
  - Đặt 4 dòng chữ đỏ trên tường rải rác ở 4 khu vực (`Hint_Z1B_Puppet1`: `TƯỢNG I : 2`, `Hint_Z2_Puppet2`: `TƯỢNG II : 1`, `Hint_Z3A_Puppet3`: `TƯỢNG III : 3`, `Hint_Z4_Puppet4`: `TƯỢNG IV : 2`) kèm biển đánh số La Mã `I–IV` dưới chân 4 tượng trong Phòng Thờ Cấm (`Zone 5`) và cập nhật nội dung `Note_DT_Ritual`/`Note_DT_Kitchen`.
- **Nâng cấp tạo hình Bóng Ma (`BuildGhost`)**: Tạo hình chi tiết áo dài trắng rách vấy máu, cổ áo đứng, cánh tay và các ngón tay xương xẩu, mái tóc đen dài phủ lưng, đầu nghiêng 22°, hốc mắt đen sâu có đồng tử phát sáng lạnh, miệng há và vết lệ máu, kèm ánh sáng lạnh nhẹ `Ghost_EerieLight`.
- **Sửa cây kéo bay lơ lửng (`BuildScissorsPickup`)**: Thay khối hộp thành hình dáng 2 lưỡi kéo bắt chéo + 2 quai tròn đặt khít trên nắp lu nước mưa giữa gian bếp `(-9.2, 0.865, 8.55)`.
- **Giọng nói tiếng Việt khi dò đúng sóng Radio (`RadioTunerPuzzle.cs` & `Sfx_RadioVoice_Clue.wav`)**: Thêm `solvedVoiceClip` và đồng hồ hiển thị tần số 3D `FreqDisplay` trên mặt đài (`89.2 MHz` → `94.5 MHz`); khi dò đúng `94.5 MHz` sẽ phát giọng nói tiếng Việt xử lý hiệu ứng radio AM 1994 chỉ dẫn tìm cây kéo và manh mối xoay tượng.
- **Chặn lỗi rơi khỏi bản đồ ở bến nước/hồ kênh (`Zone 4`)**: Giữ Collider đặc trên `Canal_WaterSurface`, nối dài cầu gỗ `Dock_Z4_WoodPier` khít mép sân gạch tàu kèm 4 cọc gỗ và đặt 6 `CanalGuard_*` vô hình bao quanh mép nước và cầu gỗ.
- **Sửa hộp cầu dao thành 2 khe (`BuildFuseBox`)**: Sửa tên trường serialized từ `fuseSlots` thành `slots` (`arraySize = 2`), gắn đúng `requiredItem = Item_DT_Fuse`, 2 `InstalledFuse_*` hiển thị khi lắp và âm thanh `insertFuseSfx`/`powerRestoredSfx`.
- **Kiểm thử**: `85/85` bài test `.NET` xanh, Unity 6 URP biên dịch `0 Error`, `DongThap1994_Full.unity` tái tạo và xác minh tự động toàn bộ 6 hạng mục.

### `feat(phase-e5)` — Sửa lỗi quan sát tượng gỗ 3D, nâng cấp xoay 4 tượng rối gỗ lên 8 hướng và bổ sung tài liệu minh họa Pháp Đồ Tứ Tượng
- **Sửa lỗi không bấm quan sát được Tượng rối gỗ cổ (`Tuong_Go_Co`)**:
  - Sửa tên trường serialized trong `DongThapMapBuilder.BuildPlayer()` từ `inspectionStageRoot` thành đúng `objectAnchor`, đồng thời nối `playerController` trên `InspectionSystem` và nạp đầy đủ `itemCatalog` (8 vật phẩm) / `noteCatalog` (5 tài liệu) vào `InventoryManager`.
- **Nâng cấp giải đố xoay tượng lên 8 hướng (`45°/nấc`)**:
  - Cập nhật `AltarRitualLogic` (Pure C# Core) hỗ trợ `DirectionCount = 8` (mặc định), thêm `GetDirectionLabel()` hiển thị 8 phương hướng La Bàn tiếng Việt (`Bắc ▲`, `Đông Bắc ↗`, ..., `Tây Bắc ↖`) trên prompt tương tác và cập nhật `AltarRitualPuzzle` xoay theo `360° / DirectionCount`.
  - Bố trí 4 tượng trong Phòng Thờ Cấm (`Zone 5`) theo lưới 2×2 khớp mặt bằng sơ đồ (`I: 0→3`, `II: 1→5`, `III: 7→1`, `IV: 2→7`, khi hoàn thành cả 4 tượng đồng loạt quay chéo hướng vào Mâm Đồng), kèm vòng 8 chấm la bàn dưới sàn (`CompassRing_I..IV`) và mũi tên đỏ chỉ hướng trên đế tượng; gỡ bỏ 4 dòng chữ đỏ cũ trên tường.
- **Tài liệu minh họa Pháp Đồ Tứ Tượng (`NoteData`, `NoteUI`, `Tex_Note_PuppetDiagram.png`)**:
  - Thêm trường `Sprite illustration` vào `NoteData` và `Image illustrationImage` vào `NoteUI` để hiển thị tài liệu dạng hình vẽ toàn khung (tự động lưu vào `CollectedNotes` để xem lại bất cứ lúc nào).
  - Sinh tranh giấy dó cổ `Tex_Note_PuppetDiagram.png` (`1200×840`, 4 ô `Tượng I–IV` với vòng 8 chấm và mũi tên mực đen uốn cong từ chấm xanh sang chấm đỏ) đặt trên bục gỗ `Prop_RitualLectern_Z5` ngay lối vào Phòng Thờ Cấm, đồng thời cập nhật giọng nói radio tiếng Việt khớp chỉ dẫn mới.
- **Kiểm thử**: `86/86` bài test `.NET` xanh (thêm bài test 8 hướng & wrap modulo 8 trong `AltarRitualLogicTests`, cập nhật `DongThapEndToEndTests`), Unity 6 URP biên dịch `0 Error`.

### `fix(phase-e5)` — Tối giản Pháp Đồ Tứ Tượng theo mẫu 4 chấm 4 mũi tên đỏ, đổi giọng Radio kể truyền thuyết ma miền Tây (giọng nam trầm kiểu Nguyễn Ngọc Ngạn) và giới hạn bán kính nghe 5m
- **Tối giản tờ hướng dẫn `Tex_Note_PuppetDiagram.png` & hướng xoay 4 tượng**:
  - Thiết kế lại tranh giấy dó cổ trực quan đúng ảnh mẫu: chỉ gồm **4 chấm lớn (`I, II, III, IV`)** xếp vuông 2×2 và **4 mũi tên đỏ** chỉ trực tiếp hướng xoay (`I → II` Đông `2`, `II ↙ III` Tây Nam `5`, `III ↑ I` Bắc `0`, `IV ← III` Tây `6`), bỏ toàn bộ chi tiết rườm rà; đồng bộ `initialSteps = {0, 2, 5, 3}` và `targetSteps = {2, 5, 0, 6}` trong `DongThapMapBuilder.cs` và bộ test `.NET`.
  - Dời bục gỗ đặt tài liệu `Prop_RitualLectern_Z5` sang `(-5.1, 0, 36.1)` gọn gàng cạnh lối vào, không chạm vòng la bàn Tượng IV.
- **Giọng đọc truyền thuyết ma miền Tây & âm thanh 3D tắt ngoài 5m (`RadioTunerPuzzle.cs`, `Sfx_RadioVoice_Clue.wav`)**:
  - Thay nội dung giọng đọc thành **chuyện ma đêm khuya Đồng Tháp** về bóng áo dài trắng bên xuồng ba lá bến nước đêm rằm tháng Bảy (không tiết lộ vị trí kéo hay lời giải đố), dựng bằng giọng nam trầm chậm rãi (`vi-VN-NamMinhNeural` + xử lý trầm ấm & hiệu ứng radio AM 1994, `36.5s`).
  - Chuyển phát giọng radio từ 2D sang `AudioSource` **3D Spatial (`AudioRolloffMode.Linear`, `minDistance = 0.8m`, `maxDistance = 5.0m`)** cho cả `staticLoopSource`, `clueLoopSource` và `voiceAudioSource` để khi người chơi đi xa quá `5m` sẽ tắt tiếng hoàn toàn.
- **Kiểm thử**: `86/86` bài test `.NET` xanh, Unity 6 URP biên dịch `0 Error`.

### `fix(phase-e5)` — Xóa vòng 8 chấm, mũi tên chỉ hướng và số La Mã dưới chân 4 tượng gỗ trong Phòng Thờ Cấm
- Gỡ bỏ `CompassRing_*` (8 chấm la bàn), `DirectionPointer` (mũi tên đỏ trên đế) và `Label_*` (số La Mã dưới sàn) trong `DongThapMapBuilder.BuildAltarRitualPuzzle()` để không gian Phòng Thờ Cấm (`Zone 5`) sạch sẽ, tự nhiên hơn (người chơi quan sát trực tiếp hướng mặt tượng).

---

## Mở rộng Đợt 2 — Vườn Sau Đồng Tháp: Phase 1 (`2026-12-14`)

### `feat(expansion-phase1)` — Nút `Tab` mở Túi đồ 3D phong cách *Tai Ương*, Soi trước khi nhặt (`Inspect-Before-Pickup`) & Mô hình 3D thật cho 8 vật phẩm
- **Input & State Machine (`PlayerMode.ViewingInventory`)**:
  - Bổ sung action `ToggleInventory` (`<Keyboard>/tab`) vào `HorrorGameInputActions.inputactions`, `IPlayerInput`, `UnityInputSystemAdapter` và `FakePlayerInput`.
  - Thêm `PlayerMode.ViewingInventory` vào `PlayerMode` & `PlayerModeStateMachine` (hỗ trợ mở `NoteUI` từ danh sách tài liệu rồi quay lại túi đồ `Tab`, và chặn `PauseMenu` bật nhầm cùng frame khi nhấn `ESC`).
- **Túi đồ 3D phím `Tab` (`QuickInventoryLogic`, `QuickInventoryUI`, `InspectionSystem`)**:
  - `QuickInventoryLogic` (Pure C# Core) quản lý chuyển tab **`VẬT PHẨM`** / **`TÀI LIỆU`** và chọn mục; `QuickInventoryUI` dựng giao diện 2 cột nền tối mờ, tiêu đề đỏ, vệt chọn đỏ máu và xem trước mô hình 3D xoay trực tiếp bằng chuột trái qua `InspectionCamera` Overlay.
- **Soi 3D trước khi nhặt (`Inspect-Before-Pickup`)**:
  - Mở rộng `InspectionStateChangedEvent` (`CanPickUp`), `InspectionLogic`, `InspectionSystem`, `ItemPickup` (`inspectBeforePickup`) và thêm `InspectionOverlayUI` (góc trên trái tên vật phẩm đỏ + mô tả, góc dưới phải `[Chuột trái] Xoay · [E] Nhặt · [ESC] Bỏ xuống`); bật sẵn cho `Pickup_Z1B_Cassette` và `Pickup_Z5_Talisman`.
- **Mô hình 3D thật cho toàn bộ 8 vật phẩm (`DongThapMapBuilder.cs`)**:
  - Tạo 8 prefab 3D chi tiết trong `Assets/_Project/Prefabs/DongThap/Items/` (`Prefab_DT_Battery`, `Prefab_DT_Cassette`, `Prefab_DT_Scissors`, `Prefab_DT_AltarKey`, `Prefab_DT_Incense`, `Prefab_DT_WaterCup`, `Prefab_DT_Talisman`, `Prefab_DT_Fuse`), gán vào `ItemData.Prefab3D` (`IsInspectable = true`) và hiển thị trực tiếp trên các điểm nhặt ngoài scene.
- **Kiểm thử**: `88/88` bài test `.NET` xanh (`QuickInventoryLogicTests`), Unity 6 URP biên dịch `0 Error`, tái tạo `DongThap1994_Full.unity` thành công.

### `feat(expansion-phase2)` — Mở rộng bản đồ ngoài sân & Vườn sau Đồng Tháp (Vườn chuối, Chuồng gà, Chòi kho, Ao bèo & Hàng rào B40)
- **Tài nguyên PBR Vườn sau (trong Unity project)**:
  - 3 bộ Texture + Normal Map (`Tex_Floor_MudGarden`, `Tex_Roof_RustyMetal`, `Tex_Wall_WireMesh`) kèm 5 Material URP mới (`FloorMudGarden`, `RoofRustyMetal`, `WallWireMesh`, `FoliageBanana`, `StrawYellow`).
- **Kiến trúc 3 phân khu ngoài trời nối liền Sân gạch tàu (`Zone 4A` qua `Gate_Z4_ToGarden`)**:
  - **Zone 4B — Vườn chuối & Miếu nhỏ**: Nền đất ẩm (`Floor_Z4B_*`), lối mòn gạch vỡ, **14 bụi chuối** lá dài xòe tự nhiên, **bù nhìn áo bà ba nón lá** (`Prop_Z4B_Scarecrow`), **miếu Thổ Địa đèn đỏ** (`Prop_Z4B_GardenShrine`) và hệ thống **hàng rào tre + lưới B40** (`Fence_Z4B_*`) bao kín chu vi.
  - **Zone 4C — Khu Chuồng gà & Chòi kho nông cụ**: **Chuồng gà miền Tây** (`Prop_Z4C_ChickenCoop`) vách tre, mái tôn gỉ sét, cửa lưới mở được (`Door_Z4C_ChickenCoop`), 2 ổ rơm & máng ăn; **Chòi kho gỗ** (`Prop_Z4C_GardenShed`) có bàn thợ, xô thiếc, đèn dầu ấm và hòm gỗ cũ.
  - **Zone 4D — Ao bèo nhỏ sau vườn**: Mặt ao phủ **18 lá sen & bèo tấm** (`Pond_Z4D_WaterSurface`), **cầu khỉ ván gỗ mục** (`Dock_Z4D_PondPlank`) kèm tay vịn tre và **8 tường chắn vô hình `PondGuard_*`** bảo đảm không bao giờ rơi lọt map.
- **Kiểm thử**: Unity 6 URP biên dịch `0 Error`, dựng lại `DongThap1994_Full.unity` và chụp ảnh kiểm chứng trực quan từng khu vực.

### `fix(expansion-phase2)` — Tinh chỉnh UI túi đồ `Tab` (tránh tràn chữ tab Tài liệu), dời bụi chuối khỏi vách chòi kho và thêm đèn chuồng gà
- Chỉnh `QuickInventoryUI` chỉ hiện gợi ý ngắn gọn ở tab **`TÀI LIỆU`** và nâng vị trí `DetailTitleText` / `DetailDescriptionText` (`overflowMode = Ellipsis`) để không bao giờ đè lên dòng hướng dẫn phím bấm góc dưới phải.
- Dời bụi chuối `Prop_BananaClump_7` ra `(-28.6, 0, 26.2)` để tàu lá không xuyên vào vách Chòi kho, và bổ sung đèn vàng ấm `Light_Z4C_CoopWarm` chiếu rõ ổ rơm bên trong Chuồng gà.

### `feat(expansion-phase3)` — Chuỗi câu đố & manh mối liên hoàn Trong nhà ↔ Ngoài vườn (Ổ khóa chòi kho `7429`, Vớt hộp ao bèo & Thắp hương miếu)
- **Hệ thống gameplay mới chuẩn `ADR-0001` + `ISaveable`**:
  - `PondRetrievalLogic` & `PondRetrievalInteractable`: Cho phép dùng **`Cây móc sắt dài`** (`item_long_hook`) tại đầu cầu khỉ (`PondSpot_Z4D_TinBox`) để vớt **`Hộp thiếc dưới ao`** (`item_pond_box`), lưu trạng thái qua `SaveManager`.
  - `FlameRitualLogic` & `FlameRitualInteractable`: Cho phép dùng **`Hộp diêm cũ`** (`item_matches`) nhặt tại Bếp quê (Zone 3A) để thắp hương **Bàn thờ Ông Thiên** (`Flame_Z4A_OngThien`) và **Miếu Thổ Địa Vườn Chuối** (`Flame_Z4B_GardenShrine`, mở khóa pin ẩn `Pickup_Z4B_ShrineBattery`).
- **Kết nối manh mối Trong nhà ↔ Ngoài vườn trong `DongThapMapBuilder.cs`**:
  - Khóa cổng vườn sau `Gate_Z4_ToGarden` bằng **`Chìa khóa cổng vườn sau`** (`Pickup_Z2_GardenKey`) đặt tại trang thờ hành lang Zone 2.
  - Tách manh mối 2+2 cho ổ khóa chòi kho `Padlock_Z4C_ShedChest` (mã `7429`): nửa đầu (`74__`) trên tủ TV Phòng khách Zone 1B (`Note_Z1B_CalendarClue`), nửa sau (`__29`) giấu trong ổ rơm Chuồng gà Zone 4C (`Note_Z4C_CoopClue`); mở khóa hiện `Pickup_Z4C_LongHook`.
  - Bổ sung 4 prefab 3D chi tiết (`Prefab_DT_GardenKey`, `Prefab_DT_Matches`, `Prefab_DT_LongHook`, `Prefab_DT_PondBox`).
- **Kiểm thử**: `92/92` bài test `.NET` xanh (`GardenPuzzleTests`), Unity 6 URP biên dịch `0 Error`, tái tạo `DongThap1994_Full.unity` thành công.

### `feat(expansion-phase4)` — Sự kiện kinh dị ngoài vườn (Bù nhìn xoay đầu, Bóng ma rặng chuối, Chuồng gà hoảng loạn & Ảo giác mặt ao bèo)
- **Bù nhìn xoay đầu (`Prop_Z4B_Scarecrow`)**: Tách `HeadPivot` và gắn `StatueShiftController` (`dt_shift_z4b_scarecrow`), tự động xoay đầu nhìn theo người chơi mỗi khi rời khỏi góc nhìn camera.
- **Bóng ma Áo dài rặng chuối (`Ghost_Z4B_BananaStalker`)**: Kích hoạt qua `Scare_Z4B_BananaPath` (`dt_scare_z4b_banana`) khi đi qua lối mòn đá giữa vườn chuối Zone 4B.
- **Chuồng gà hoảng loạn (`Scare_Z4C_CoopPanic`)**: Khi bước vào bên trong Chuồng gà Zone 4C tìm manh mối, `ScareTrigger` (`dt_scare_z4c_coop`) phát âm thanh giật mình, đóng sập cửa lưới `Door_Z4C_ChickenCoop.SlamShut()` và tắt phụt đèn vàng `Light_Z4C_CoopWarm`.
- **Ảo giác mặt ao bèo (`Ghost_Z4D_PondReflection`)**: Gắn sự kiện `OnRetrieved` của `PondRetrievalInteractable` (`PondSpot_Z4D_TinBox`) để bóng ma thoắt hiện ngay trên mặt ao khi người chơi vớt hộp thiếc lên.
- **Kiểm thử**: `92/92` bài test `.NET` đạt, Unity 6 URP biên dịch `0 Error`, tái tạo `DongThap1994_Full.unity` và xác nhận đầy đủ 4 điểm kinh dị trong scene.

### `feat(expansion-phase5)` — Bảng mục tiêu `ObjectiveTracker`, 3 Chứng Nhân Rối Gỗ & 2 Kết Thúc (`Normal Ending / True Ending`)
- **Hệ thống Mục tiêu & Đánh giá Kết thúc chuẩn `ADR-0001` + `ISaveable`**:
  - `ObjectiveTrackerLogic` & `ObjectiveHUDView`: Lắng nghe `EventBus` (`InventoryChangedEvent`, `PuzzleSolvedEvent`) để cập nhật gợi ý tiến trình và bộ đếm `Chứng nhân rối gỗ: X/3` ở góc trên trái HUD (tự ẩn khi không ở chế độ `Exploring`, lưu trạng thái qua `SaveManager`).
  - `EndingEvaluationLogic`, `EndingTrigger` & `EndingScreenUI`: Đánh giá khi bước qua `Gate_Z6_ExitEscape` tại `Floor_Z6_ExitApron` — thu thập đủ 3 Chứng Nhân mở **`KẾT THÚC THẬT (GIẢI OAN CƯ XÁ 1994)`**, ngược lại mở **`KẾT THÚC THƯỜNG (CHẠY TRỐN TRONG ĐÊM)`**, kèm nút **`Chơi lại`** và **`Thoát`**.
- **Chuỗi 3 Chứng Nhân Rối Gỗ (`Inspect-Before-Pickup`)**:
  - `Pickup_Z3_Witness1` (`item_witness_1` — *Rối Bếp Cũ*) đặt trên kệ gỗ Gian Bếp Zone 3A.
  - `Pickup_Z4C_Witness2` (`item_witness_2` — *Rối Chuồng Gà*) giấu trong ổ rơm thứ hai Chuồng Gà Zone 4C.
  - `PondSpot_Z4D_TinBox` (`item_pond_box` — *Hộp thiếc / Chứng Nhân #3: Rối Đáy Ao*) vớt dưới Ao Bèo Zone 4D.
- **Kiểm thử**: `95/95` bài test `.NET` đạt (`Phase5ProgressionTests`), Unity 6 URP biên dịch `0 Error`, tái tạo `DongThap1994_Full.unity` thành công.

### `docs(story)` — Đồng bộ 100% lời thoại `NoteData`, mô tả 3 Chứng Nhân Rối Gỗ và 2 Kết thúc theo `docs/story-design.md`
- Cập nhật toàn bộ nội dung `NoteData` trong `DongThapMapBuilder.cs` (`Note_DT_Diary1994`, `Note_DT_Obituary`, `Note_DT_Kitchen`, `Note_DT_Ritual`, `Note_DT_CalendarClue`, `Note_DT_CoopClue`) và mô tả 3 Chứng Nhân (`Item_DT_Witness1`, `Item_DT_Witness2`, `Item_DT_PondBox`) gắn liền với các nhân vật **Hải**, **Bé Út**, **Ông Bảy Thầy**, **Bà Tư** và **Cư Xá Bến Sen (1994)**.
- Đồng bộ văn bản `TrueEnding` (*Giải Oan Cư Xá 1994*) và `NormalEnding` (*Chạy Trốn Trong Đêm*) trong `EndingEvaluationLogic.cs`.
- Chạy `95/95` test `.NET` đạt, biên dịch Unity `0 Error` và tái tạo `DongThap1994_Full.unity` để cập nhật toàn bộ `.asset`.


---

## Tài liệu Thiết kế Cốt truyện (`2026-12-14`)

### `docs: thêm tài liệu thiết kế cốt truyện Cư Xá 1994 (docs/story-design.md)`
- Xuất bản [docs/story-design.md](docs/story-design.md) đồng bộ đầy đủ với bản đồ 6 Zone + Vườn Sau Đồng Tháp (`DongThap1994_Full.unity`): bối cảnh Đồng Tháp 1994, tuyến nhân vật (Hải, bé Út, ông Bảy Thầy, bà Tư), bi kịch đêm rằm tháng 7 năm 1994, diễn biến chi tiết từ Zone 1 → Zone 6 (khớp `PadlockPuzzle`, `RadioTunerPuzzle`, `RedThreadBarrierInteractable`, `FlameRitualInteractable`, `PondRetrievalInteractable`, `AltarRitualPuzzle`, `FuseBoxPuzzle`), bảng ánh xạ `NoteData`, chuỗi 3 Chứng Nhân Rối Gỗ và 2 kết thúc (`True Ending` / `Normal Ending`).

### `docs: mở rộng cốt truyện & đặc tả lối chơi Đợt 3 (Phòng 301, Chốt Bảo Vệ, Lẩn Trốn & Oán Linh Tuần Tra)`
- Nâng cấp [docs/story-design.md](docs/story-design.md) bổ sung nhân vật **Chú Sáu Bảo Vệ**, **Phòng 301 (Căn hộ Bà Tư)**, **Chốt Bảo Vệ (Zone 6B)**, cú twist đêm **02:15**, kịch bản 3 cuộc gọi **Điện thoại bàn 1994**, 6 mốc **Độc thoại nội tâm**, toàn văn mẫu `NoteData` mới và **3 Kết thúc** (`SecretEnding` *Bến Sen Đón Em Về*, `TrueEnding`, `NormalEnding`).
- Xuất bản bộ đặc tả [.scratch/cu-xa-1994-story-gameplay-v3/spec.md](.scratch/cu-xa-1994-story-gameplay-v3/spec.md) cùng 6 ticket triển khai độc lập (`V3-01` → `V3-06`) sẵn sàng cho agent xây dựng (`Subtitle` + `RotaryPhone`, `Hiding` + `BreathModel` + `Peephole`, `StalkerEntity` + `SafeOilLamp`, `ClockPuzzle` + `LanternRelease` + `CaseBoard` + 3 Endings, mở rộng `DongThapMapBuilder.cs` và E2E tests).

---

## Mở Rộng Cốt Truyện & Lối Chơi Đợt 3 (`2026-12-14`)

### `feat(v3-01)` — Hệ thống Phụ đề Độc thoại (`Subtitle`) & Điện thoại bàn 1994 (`RotaryPhone`)
- **Events (`CoreEvents.cs`)**: Bổ sung `SubtitleRequestedEvent` và `RotaryPhoneRingingEvent`.
- **Phụ đề (`SubtitleLogic` + `SubtitleHUDView`)**: Hàng đợi phụ đề tiếng Việt tuần tự có ưu tiên `Interrupt`, tự xóa khi hết thời lượng và tự ẩn khi ở `Paused` / `ReadingNote` / `ViewingInventory`.
- **Kích hoạt độc thoại (`NarrativeTriggerLogic` + `NarrativeTrigger`)**: Vùng trigger 1 lần triển khai `ISaveable` chống lặp sau Save/Load.
- **Điện thoại bàn 1994 (`RotaryPhoneLogic` + `RotaryPhoneInteractable`)**: Máy trạng thái `Idle → Ringing → PlayingCall → Idle`, nhạc chuông 3D loop, nhấc máy `[E]` phát thoại + phụ đề tuần tự, lưu danh sách cuộc gọi đã nghe qua `ISaveable`.
- **Kiểm thử**: `100/100` bài test `.NET` xanh (`SubtitleLogicTests`, `RotaryPhoneLogicTests`), `0 Warning(s)`, `0 Error(s)`.

### `feat(v3-02)` — Cơ chế Lẩn trốn (`Hiding`), Nín thở (`BreathModel`) & Nhìn trộm (`Peephole`)
- **State Machine & Input**: Bổ sung `PlayerMode.Hiding` vào `PlayerMode` / `PlayerModeStateMachine`; thêm action `HoldBreath` (`<Keyboard>/space`) qua `IPlayerInput`, `HorrorGameInputActions.inputactions`, `UnityInputSystemAdapter` và `FakePlayerInput`.
- **Nín thở (`BreathModel` + `HUDController`)**: Giữ `Space` khi đang trốn để nín thở (tối đa ~5s); cạn `0%` kích hoạt `IsGasping` gây tiếng động cho tới khi hồi quá `35%`; hiển thị thanh hơi thở mảnh màu trắng-xanh trên `HUDController`.
- **Chỗ trốn (`HidingSpotLogic` + `HidingSpotInteractable`)**: Chui vào Tủ gỗ / góc Chòi kho, giới hạn góc nhìn hé (`±25°` ngang, `±15°` dọc), vẫn cho phép bật/tắt đèn pin `F`, tự đẩy ra khi `LoadGame()` để chống kẹt collider.
- **Nhìn trộm (`PeepholeLogic` + `PeepholeInteractable`)**: Nhìn qua lỗ khóa / khe cửa sắt xếp, kích hoạt `onPeekFirstTime` 1 lần và lưu trạng thái qua `ISaveable`.
- **Kiểm thử**: `105/105` bài test `.NET` xanh (`BreathModelTests`, `HidingAndPeepholeTests`), `0 Warning(s)`, `0 Error(s)`.

### `feat(v3-03)` — Oán Linh Tuần Tra (`StalkerEntity`), Checkpoint Hồi Sinh Mềm & Đèn Dầu An Toàn
- **Events (`CoreEvents.cs`)**: Thêm `StalkerState`, `StalkerStateChangedEvent` và `PlayerCaughtByStalkerEvent`.
- **Oán Linh Tuần Tra (`StalkerPatrolLogic` + `StalkerEntityController`)**: FSM 5 trạng thái (`Dormant → Patrol → Investigate → Chase → Cooldown`) phản ứng với đèn pin bật (`14.5m`), tiếng chạy `Shift`, trạng thái `Hiding` + `IsGasping`, và vùng đẩy lùi của Đèn dầu an toàn; khi bắt được người chơi sẽ hù dọa ngắn `1.2s` rồi hồi sinh mềm tại `RespawnCheckpoint` gần nhất (lưu trạng thái `IsActivated`, `IsFinalChase`, `IsPacified` qua `ISaveable`).
- **Đèn dầu an toàn (`SafeOilLampLogic` + `SafeOilLampInteractable`)**: Thắp bằng `item_matches`, tạo vùng đẩy lùi Stalker và lưu trạng thái qua `ISaveable`.
- **Kiểm thử**: `109/109` bài test `.NET` xanh (`StalkerPatrolLogicTests`, `SafeOilLampLogicTests`), `0 Warning(s)`, `0 Error(s)`.

### `feat(v3-04)` — Đồng hồ quả lắc (`02:15`), Thả Đèn Hoa Đăng Bến Nước, 3 Kết Thúc & Tab `HỒ SƠ`
- **Đồng hồ quả lắc (`ClockPuzzleLogic` + `ClockPuzzle`)**: Kế thừa `BasePuzzle`, chỉnh kim giờ/phút về **`02:15`** (lưu tiến độ dở dang & `IsSolved` qua `ISaveable`), mở hộc bí mật chứa Búp bê Bé Út (`item_ut_doll`) và Thư tuyệt mệnh Bà Tư.
- **Thả Đèn Hoa Đăng (`LanternReleaseLogic` + `LanternReleaseInteractable`)**: Nghi lễ tại Bến Nước Zone 4A yêu cầu đủ 3 vật phẩm (`item_ut_doll`, `item_paper_lantern`, `item_matches`), tiêu hao búp bê & đèn hoa đăng, phát `LanternReleasedEvent` và gọi `Stalker.Pacify()`.
- **3 Kết thúc & Mục tiêu (`EndingEvaluationLogic`, `EndingTrigger`, `ObjectiveTrackerLogic`)**: Bổ sung `EndingType.SecretEnding` (**BẾN SEN ĐÓN EM VỀ**) khi thu thập đủ 3 Chứng Nhân + Đã thả Đèn Hoa Đăng.
- **Tab `HỒ SƠ` (`CaseBoardLogic` + `QuickInventoryUI`)**: Bổ sung tab thứ 3 trong túi đồ `Tab` tổng hợp hồ sơ 5 nhân vật, mật mã đã khám phá và tiến độ giải oan.
- **Kiểm thử**: `115/115` bài test `.NET` xanh (`ClockPuzzleLogicTests`, `LanternReleaseLogicTests`, `CaseBoardLogicTests`, `Phase5ProgressionTests`), `0 Warning(s)`, `0 Error(s)`.

### `feat(v3-05)` — Mở rộng `DongThapMapBuilder.cs`: Phòng 301 (Zone 2B), Chốt Bảo Vệ (Zone 6B) & Tích hợp Hệ thống Đợt 3
- **Zone 2B — Phòng 301 (Căn hộ Bà Tư)**: Nối từ Hành lang Zone 2 qua cửa khóa `Door_Z2_ToRoom301` (`item_room301_key`), bổ sung lỗ nhìn trộm `Peephole_Z2_Room301` (thoáng hiện bóng Bà Tư), `HidingSpot_Z2B_Wardrobe` và Đồng hồ quả lắc `ClockPuzzle_Z2B` (`02:15`) mở hộc chứa `Pickup_Z2B_UtDoll` + `Note_Z2B_MrsTuLetter`.
- **Zone 6B — Chốt Bảo Vệ Chú Sáu**: Nối trực tiếp phía Nam Zone 6 (`Wall_Z6_South`), đặt bàn trực đèn vàng, `Note_Z6B_GuardLog`, `Pickup_Z6B_Room301Key` và `Pickup_Z6B_PaperLantern`.
- **Tích hợp toàn bản đồ**: 3 prefab 3D mới (`Prefab_DT_Room301Key`, `Prefab_DT_UtDoll`, `Prefab_DT_PaperLantern`), 2 Điện thoại bàn 1994 (`RotaryPhone_Z1B`, `RotaryPhone_Z2`), 3 Tủ/Góc trốn (`HidingSpot`), 3 Đèn dầu an toàn (`SafeOilLamp`), Điểm thả hoa đăng `LanternRelease_Z4A_Pier`, Oán Linh tuần tra `Stalker_OngBay` (nối `RedThreadBarrier → ActivatePatrol`, `AltarRitual → TriggerFinalChase`, `LanternRelease → Pacify`), 4 `RespawnCheckpoint`, 6 `NarrativeTrigger` và `SubtitleHUDView` trên Canvas.
- **Kiểm thử**: `115/115` bài test `.NET` xanh, Unity 6 URP biên dịch `0 Error`, tái tạo `DongThap1994_Full.unity` thành công.

### `feat(v3-06)` — Kiểm thử E2E 3 Kết thúc, Save/Load Không Soft-Lock & Cập nhật `GLOSSARY.md`
- **Kiểm thử tích hợp (`StoryGameplayV3EndToEndTests.cs`)**:
  - Kịch bản 1 (`SecretEnding` hoàn chỉnh): Điện thoại bàn → Cắt dây chỉ đỏ (`Stalker` tuần tra) → Nấp tủ & nín thở → Thắp đèn dầu đẩy lùi → Thu đủ 3 Chứng Nhân + Chìa 301 + Giải Đồng hồ `02:15` lấy Búp bê Bé Út → Giải Phòng 304 (`FinalChase`) → Thả Đèn Hoa Đăng (`Pacify`) → Cầu dao tổng → Đạt **`SecretEnding` (*Bến Sen Đón Em Về*)**.
  - Kịch bản 2: Phân nhánh chính xác `TrueEnding` vs `NormalEnding`.
  - Kịch bản 3 (Save/Load giữa chừng): Save khi đang `Hiding`, đã nghe cuộc gọi #1, đang giải `ClockPuzzle` dở (`02:00`), Stalker đang `Chase` → Load lại khôi phục an toàn về `Exploring`, không lặp cuộc gọi, giữ nguyên tiến độ đồng hồ và cờ Stalker.
- **Thuật ngữ miền (`GLOSSARY.md`)**: Bổ sung định nghĩa chính thức cho **HidingSpot**, **StalkerEntity**, **SafeOilLamp**, **RotaryPhone**, **LanternRelease** và **CaseBoard**.
- **Kiểm thử tổng thể**: `118/118` bài test `.NET` đạt (`0 Warning(s)`, `0 Error(s)`), Unity 6 URP biên dịch `0 Error`.

### `fix(map,puzzles)` — Sửa lỗi bố trí vật thể, Tủ trốn có khe nhìn, Đồng hồ quả lắc & Phụ đề Radio
- **Đặt bệ gỗ cho Đèn dầu an toàn & Điện thoại bàn (`DongThapMapBuilder.cs`)**: Thêm helper `BuildWoodenPedestal` tạo đôn/bàn gỗ đặt dưới toàn bộ 3 `SafeOilLamp` và 2 `RotaryPhone` (`Y = 0.83f` tựa trên mặt bàn `0.78f`), khắc phục hoàn toàn lỗi vật thể lơ lửng giữa không trung.
- **Tủ trốn có khe nhìn & chống kẹt (`DongThapMapBuilder.cs`)**:
  - Dựng lại `BuildHidingSpot` bằng tủ rỗng 5 mặt + 2 cánh cửa trước chừa khe nhìn dọc `16cm` ở chính giữa (`HideViewPoint`), loại bỏ lỗi Camera bị kẹt trong khối `Cube` đặc (backface culling làm mất hình khi chui vào).
  - Di dời `HidingSpot_Z1A_Wardrobe` ra `(-4.35f, 0f, -1.6f)` (quay `90°`) tránh đè bàn học `Table_Z1A`, và di dời `HidingSpot_Z4C_Shed` ra `(-25.45f, 0f, 23.0f)` (quay `-90°`) tránh xô thiếc để vào trốn bình thường.
- **Thông thoáng cửa Phòng 301 & hoàn thiện bàn/đồng hồ Phòng 301 (`DongThapMapBuilder.cs`)**:
  - Xóa bỏ hàng rào sắt trang trí `Gate_Z2_Apt301` chắn ngay trước `Door_Z2_ToRoom301`.
  - Bổ sung 4 chân bàn (`TableZ2B_Leg1..4`) cho `Table_Z2B_Tea` và 4 mốc số `12`, `3`, `6`, `9` bằng `TextMeshPro` lên mặt `ClockPuzzle_Z2B`.
- **Hướng dẫn chỉnh Đồng hồ quả lắc & Phụ đề Radio (`ClockPuzzle.cs`, `RadioTunerPuzzle.cs`)**:
  - `ClockPuzzle`: Hiện HUD phụ đề trực tiếp khi mở và khi xoay kim (`Đang chỉnh: KIM GIỜ / KIM PHÚT | Giờ: HH:MM | [A/D] Đổi kim · [W/S] Xoay · [ESC] Thoát`).
  - `RadioTunerPuzzle`: Phát `SubtitleRequestedEvent` tiếng Việt cho đoạn thoại radio `94.5 MHz` sau khi dò đúng tần số.
- **Kiểm thử**: `118/118` bài test `.NET` đạt (`0 Warning(s)`, `0 Error(s)`), đã đồng bộ toàn bộ `.cs` sang `D:\CuXa1994\CuXa1994-Unity`.

### `feat(ui,puzzles)` — Nâng cấp UI Túi/Tài liệu/Phụ đề & Bổ sung Giải đố + Hint phong cách Tai Ương
- **Phụ đề Radio & Thoại (`SubtitleHUDView.cs`)**: Chuyển sang chữ trắng sạch có viền đen (`outlineWidth = 0.22f`) và đổ bóng mềm ở giữa-dưới màn hình, loại bỏ khung nền đen nặng nề.
- **Hiển thị Vật Phẩm & Tài Liệu trong Túi (`QuickInventoryUI.cs`)**:
  - Thiết kế lại cột trái bán trong suốt tối mờ với tiêu đề trắng tinh gọn (`Vật Phẩm` / `Tài Liệu` / `Hồ Sơ`).
  - Tab **Vật Phẩm**: Mô hình 3D xoay được đi kèm dòng nhận xét trắng có viền đen nổi bật bên dưới vật phẩm.
  - Tab **Tài Liệu**: Chọn tài liệu bên trái sẽ hiển thị ngay trang giấy cổ (hoặc hình minh họa sơ đồ) ở nửa bên phải kèm lớp chữ đọc màu trắng đè lên giữa trang; bấm **`[E]`** để bật/tắt lớp chữ đọc trên trang giấy.
- **Giải đố & Environmental Hints phong cách Tai Ương (`CartonTilePuzzleLogic.cs`, `CartonTilePuzzle.cs`, `DongThapMapBuilder.cs`)**:
  - **Puzzle Xoay 9 Mảnh Bìa Carton 3x3 (`Puzzle_Z4C_CartonTiles`)**: Đặt tại Nhà Kho Zone 4C sau song sắt thưa; xoay 9 tấm bìa bằng chuột trái, `1..9`, hoặc `WASD + Space/E` để ghép nét sơn đỏ thành mốc giờ **`02:15`** (gợi ý cho Đồng hồ Phòng 301), hỗ trợ `ISaveable`.
  - **Chữ sơn trắng vỡ mảnh (`PerspectiveHint_Z4C_Crates`)**: Sơn các mảnh chữ trắng `7`, `4`, `2`, `9` lệch chiều sâu trên các thùng gỗ góc trái Nhà Kho (đứng từ cửa kho soi đèn pin sẽ ghép thành mật mã `7429` mở hòm dụng cụ).
  - **Bảng Tin Cư Xá (`NoticeBoard_Z2_Hallway`)**: Đặt ngay tại Hành lang Zone 2 cạnh cửa Phòng 301 với tờ giấy vàng **`← 301`** và thông báo cũ của Chú Sáu.
- **Kiểm thử**: `121/121` bài test `.NET` đạt (`CartonTilePuzzleLogicTests`), `0 Warning(s)`, `0 Error(s)`, đã đồng bộ toàn bộ `.cs` sang `D:\CuXa1994\CuXa1994-Unity`.

### `feat(story,ui)` — Màn hình Dẫn nhập Cốt truyện & Nhân vật khi mới vào game + Lá Thư Nặc Danh Phòng 302
- **Màn hình Prologue (`IntroPrologueLogic.cs`, `IntroPrologueView.cs`)**: Khi bắt đầu New Game, hiển thị 4 phân đoạn dẫn nhập ngắn gọn giới thiệu bối cảnh **Cư Xá Bến Sen (Đồng Tháp 1994 → 1999)**, nhân vật **Hải (26 tuổi)**, biến cố **Bé Út mất tích lúc 02:15**, và **Lá thư nặc danh từ Phòng 301**. Hỗ trợ `[Space / Chuột trái]` tiếp tục, `[ESC]` bỏ qua và lưu trạng thái qua `ISaveable` (`dt_intro_prologue`) để không lặp lại khi Load Save.
- **Lá Thư Nặc Danh (`Note_Z1_IntroLetter` trong `DongThapMapBuilder.cs`)**: Đặt ngay trên bàn học Phòng 302 cạnh `Note_Z1_Diary1994` cùng lời nhắc mở đầu của Hải để người chơi nắm ngay mục tiêu khám phá.
- **Kiểm thử**: `123/123` bài test `.NET` đạt (`IntroPrologueLogicTests`), `0 Warning(s)`, `0 Error(s)`, đã đồng bộ toàn bộ `.cs` sang `D:\CuXa1994\CuXa1994-Unity`.

### `fix(puzzles,interaction,map)` — Sửa lỗi thoát cùng frame ở Đồng hồ/Lỗ nhìn trộm/Bìa carton & Lỗi chữ bay Phòng Hải
- **Xóa chữ bay giữa sàn Phòng Hải (`DongThapMapBuilder.cs`)**: Thêm `MakeLocalSign` đặt theo `localPosition` thay cho `MakeWallSign` (dùng world position) cho `NoticeBoard_Z2_Hallway` và `PerspectiveHint_Z4C_Crates`.
- **Sửa Đồng hồ quả lắc (`ClockPuzzle.cs`, `DongThapMapBuilder.cs`)**: Thêm `_enteredFrame` tránh tự thoát ngay frame bấm `[E]`, chỉ thoát bằng `[ESC]`, và đảo lại đúng chiều số `3` (phải) / `9` (trái) trên mặt đồng hồ.
- **Sửa Lỗ nhìn trộm Phòng 301 (`PeepholeInteractable.cs`, `DongThapMapBuilder.cs`)**: Thêm `_enteredFrame`, mở rộng collider ra mặt tường `Z = 14.82f` và hạ `PeekView` xuống sàn `Y = 0f` để nhìn ngang tầm mắt vào Phòng 301.
- **Sửa Bảng bìa carton 3x3 (`CartonTilePuzzle.cs`, `DongThapMapBuilder.cs`)**: Thêm `_enteredFrame`, tạm tắt collider ngoài khi đang xếp để click chuột trúng thẳng 9 mảnh bìa, và hạ `CameraFocusPoint` xuống sàn kho `Y = -1.56f` (hết lỗi camera bay lên mái tôn).
- **Oán Linh Tuần Tra (`StalkerEntityController.cs`)**: Bật `visualRoot` và phát phụ đề cảnh báo ngay khi Ông Bảy thức tỉnh (sau khi cắt dây chỉ đỏ Zone 3B).
- **Kiểm thử**: `123/123` bài test `.NET` đạt, Unity 6 URP biên dịch & tái tạo `DongThap1994_Full.unity` với `0 Error`.
