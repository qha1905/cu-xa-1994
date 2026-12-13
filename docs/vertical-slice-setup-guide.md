# Hướng dẫn Lắp ráp Vertical Slice — Cư Xá 1994 (Unity URP)

Tài liệu này hướng dẫn từng bước lắp ráp một không gian chơi mẫu **Vertical Slice** (gồm **Phòng ngủ** và **Hành lang**) trong **Unity 2022.3 LTS** hoặc **Unity 6 LTS (URP)** để chạy thử trọn vẹn toàn bộ hệ thống cốt lõi của **Cư Xá 1994**: di chuyển góc nhìn thứ nhất, bước chân 3D theo **FootstepSurface**, đèn pin & thay pin, đọc **Note**, soi **Inspectable** 3D chống xuyên tường, mở `PadlockPuzzle`, cửa khóa bằng **Puzzle** & chìa khóa, `FuseBoxPuzzle`, chuỗi hù dọa **ScareTrigger** + `FlickeringLight` + **GhostEvent**, giao diện tiếng Việt (`TMPro`) và Lưu/Tải trạng thái JSON.

---

## Bước 1: Chuẩn bị dự án Unity URP & Gói phụ thuộc

1. Tạo dự án mới bằng template **3D (URP)** trên Unity 2022.3 LTS hoặc Unity 6 LTS.
2. Sao chép toàn bộ thư mục `Assets/_Project/` từ repo này vào thư mục `Assets/` của dự án Unity.
3. Mở **Window → Package Manager** và đảm bảo đã cài đặt:
   - **Universal RP** (`com.unity.render-pipelines.universal`)
   - **Input System** (`com.unity.inputsystem`)
   - **TextMeshPro** (`com.unity.textmeshpro` — trên Unity 6 được tích hợp sẵn trong `com.unity.ugui`)
4. Mở **Edit → Project Settings → Player → Other Settings → Active Input Handling** và chọn **Input System Package (New)** (hoặc **Both**), sau đó khởi động lại Editor nếu được yêu cầu.
5. **Font tiếng Việt có dấu cho `TMPro`**:
   - Nhập một font hỗ trợ đầy đủ Unicode tiếng Việt (gợi ý: `Be Vietnam Pro`, `Noto Serif`, hoặc `Roboto`).
   - Mở **Window → TextMeshPro → Font Asset Creator**, chọn Character Set `Unicode Range (Hex)` gồm `0020-007E,00C0-024F,1E00-1EFF` (bao phủ trọn vẹn chữ Latin + dấu tiếng Việt) và nhấn **Generate Font Atlas → Save**.
   - Dùng Font Asset này cho mọi thành phần `TMP_Text` ở Bước 8.

---

## Bước 2: Thiết lập Layer, Tag & URP Camera Stack

### 2.1. Tạo Layer và Tag
Mở **Edit → Project Settings → Tags and Layers**:
- **Tags**: đảm bảo có tag `Player` (có sẵn mặc định).
- **Layers**: tạo các User Layer sau:
  - `Player` (ví dụ Layer 6)
  - `Interactable` (ví dụ Layer 7)
  - `Inspection` (ví dụ Layer 8 — **bắt buộc đúng chính tả** `Inspection`)
  - `Ground` (ví dụ Layer 9)

### 2.2. Cấu hình URP Camera Stack (Chống xuyên tường khi soi 3D)
1. **Main Camera** (đặt trong `Player`):
   - **Render Type**: `Base`
   - **Culling Mask**: bật tất cả trừ `Inspection` (**bỏ tick `Inspection`** để vật thể soi 3D không bị render hai lần).
   - Đặt Tag là `MainCamera`.
2. **Inspection Camera** (sân khấu soi vật thể 3D):
   - Tạo GameObject `InspectionStage` ở vị trí tách biệt (hoặc làm con của `Player`).
   - Tạo con `InspectionCamera` gắn component `Camera`:
     - **Render Type**: `Overlay`
     - **Culling Mask**: chỉ tick duy nhất `Inspection` (`InspectionSystem` cũng tự ép `cullingMask` ở `Awake()`).
     - **Clipping Planes**: `Near = 0.05`, `Far = 10`.
   - Tạo con của `InspectionCamera` tên `ObjectAnchor` tại `Local Position = (0, 0, 0.95)`.
   - Tạo con của `InspectionCamera` tên `InspectionLight` gắn component `Light`: đặt **`Type = Directional`** (`Intensity = 1.5`, xoay nhẹ `(35, -30, 0)`, **Culling Mask** chỉ tick `Inspection`). *(Lưu ý URP: trong URP 2022.3/Unity 6, `Point Light` không lọc theo Layer `Culling Mask`, nên dùng `Directional Light` riêng cho Layer `Inspection` hoặc bật URP Rendering Layers).*
3. Quay lại **Main Camera → Stack** (trong Inspector của Universal Additional Camera Data), nhấn **`+`** và thêm `InspectionCamera` vào danh sách **Stack**.

---

## Bước 3: Dựng bộ Core Managers trong Scene

Tạo một GameObject trống tên `--- MANAGERS ---`, đặt 3 GameObject con:

1. **`GameManager`**:
   - Gắn script [`GameManager`](../Assets/_Project/Scripts/Core/Unity/GameManager.cs).
   - Tick `Dont Destroy On Load` (nếu dự án có nhiều scene).
2. **`AudioManager`**:
   - Gắn script [`AudioManager`](../Assets/_Project/Scripts/Core/Unity/AudioManager.cs).
   - Thiết lập `Initial 3D Pool Size = 12`, `Max 3D Pool Size = 32`.
   - Kéo clip âm thanh nền cư xá cũ (tiếng gió/đêm khuya) vào `Initial Ambient Clip` nếu có.
3. **`SaveManager`**:
   - Gắn script [`SaveManager`](../Assets/_Project/Scripts/Core/Unity/SaveManager.cs).
   - Giữ `Default Slot Name = default`.

---

## Bước 4: Lắp ráp Player (Góc nhìn thứ nhất, Đèn pin, Tương tác, Hành trang)

Tạo cấu trúc Hierarchy như sau (gán Tag `Player` và Layer `Player` cho root `Player`):

```text
Player (CharacterController, UnityInputSystemAdapter, FirstPersonController, InventoryManager, InteractionDetector)
├── CameraPivot (LocalPos = 0, 1.6, 0)
│   └── MainCamera (Camera [Base], AudioListener, HeadBob)
│       └── Flashlight (Light [Spot], FlashlightController)
└── InspectionStage (InspectionSystem)
    └── InspectionCamera (Camera [Overlay])
        ├── ObjectAnchor (LocalPos = 0, 0, 0.95)
        └── InspectionLight (Light)
```

Cấu hình từng component trên `Player`:

1. **`CharacterController`**: `Radius = 0.35`, `Height = 1.8`, `Center = (0, 0.9, 0)`.
2. **`UnityInputSystemAdapter`**:
   - Kéo file [`HorrorGameInputActions.inputactions`](../Assets/_Project/Input/HorrorGameInputActions.inputactions) vào trường `Input Actions`.
   - `Player Action Map Name = Player`.
3. **`FirstPersonController`**:
   - `Camera Pivot` → kéo `CameraPivot`.
   - `Player Camera` → kéo `MainCamera`.
   - `Input Adapter Behaviour` → kéo `UnityInputSystemAdapter`.
   - `Flashlight Controller` → kéo `Flashlight`.
   - `Inventory Manager` → kéo `InventoryManager`.
   - `Inspection System` → kéo `InspectionStage`.
   - `Ceiling Mask`: chọn tất cả **trừ** `Player` và `Inspection`.
   - `Crouch Mode`: `Toggle` (mặc định; có thể đổi sang `Hold`).
   - `Save Unique Id`: `player_pose`.
4. **`HeadBob`** (trên `MainCamera`):
   - `Player Controller` → kéo `Player`.
   - `Bob Target` → kéo `MainCamera` (lưu ý: `MainCamera` là con của `CameraPivot` nên không xung đột với chiều cao ngồi).
   - `Ground Mask`: tick `Default` và `Ground` (bỏ `Player`).
   - Gán `Default Footstep Clips` và cấu hình mảng `Surface Sound Sets` cho `Wood`, `Tile`, `Concrete`, `Carpet`, `Metal`.
5. **`FlashlightController`** (trên `Flashlight`):
   - `Player Controller` → kéo `Player`.
   - `Flashlight Light` → kéo Spot `Light` (`Range = 18`, `Spot Angle = 55`, `Intensity = 3.5`).
   - `Drain Per Second = 2.5`, `Low Battery Threshold = 20`, `Recharge Amount = 50`.
   - Gán `Toggle Sfx`, `Empty Click Sfx`, `Recharge Sfx`.
   - `Save Unique Id`: `player_flashlight`.
6. **`InventoryManager`** (trên `Player`):
   - `Player Controller` → kéo `Player`.
   - `Flashlight Controller` → kéo `Flashlight`.
   - `Battery Item Id`: `battery`.
   - Kéo toàn bộ asset `ItemData` vào `Item Catalog` và `NoteData` vào `Note Catalog` (tạo ở Bước 6) để sau khi Load game, `PauseMenu` luôn tra cứu được tên/mô tả/Prefab3D của vật phẩm.
7. **`InteractionDetector`** (trên `Player`):
   - `Player Controller` → kéo `Player`, `Raycast Camera` → kéo `MainCamera`.
   - `Interaction Distance = 2.8`, `Interactable Mask` → tick `Interactable` (và `Default` nếu cần), `Trigger Interaction = Ignore`.
8. **`InspectionSystem`** (trên `InspectionStage`):
   - `Player Controller` → kéo `Player`.
   - `Inspection Camera` → kéo `InspectionCamera`.
   - `Inspection Light` → kéo `InspectionLight`.
   - `Object Anchor` → kéo `ObjectAnchor`.
   - `Inspection Layer Name = Inspection`.

---

## Bước 5: Gắn `FootstepSurfaceMarker` lên sàn nhà

- Chọn mặt sàn phòng ngủ (gỗ cũ): đặt Layer `Ground`, gắn [`FootstepSurfaceMarker`](../Assets/_Project/Scripts/Player/Unity/FootstepSurfaceMarker.cs) và chọn `Surface = Wood`.
- Chọn mặt sàn hành lang (gạch bông cũ): đặt Layer `Ground`, gắn `FootstepSurfaceMarker` và chọn `Surface = Tile`.
- Chọn cầu thang/sân bê tông: `Surface = Concrete` (các sàn không gắn component sẽ tự fallback về `Default`).

---

## Bước 6: Tạo các ScriptableObject (`ItemData` & `NoteData`)

Chuột phải trong thư mục `Assets/_Project/Data/` → **Create → Cu Xa 1994 → Inventory**:

### 6.1. Các `ItemData` mẫu
| Asset Name | `ItemId` | `DisplayName` | `IsInspectable` | Ghi chú |
| :--- | :--- | :--- | :---: | :--- |
| `Item_Battery` | `battery` | `Pin Con Ó` | `false` | Dùng phím `R` nạp `+50%` pin đèn pin |
| `Item_HallwayKey` | `key_hall` | `Chìa khóa hành lang` | `true` | Mở cửa hành lang; gắn `Prefab3D` để soi từ Inventory |
| `Item_Fuse` | `fuse` | `Cầu chì sứ` | `false` | Lắp vào `FuseBoxPuzzle` |
| `Item_OldStatue` | `statue_clue` | `Tượng gỗ cũ` | `true` | Gắn `Prefab3D` có khắc mã `1994` dưới đế |

### 6.2. `NoteData` mẫu
- Tạo `Note_Diary1994`:
  - `NoteId`: `note_diary_1994`
  - `Title`: `Nhật ký ngày 14/07/1994`
  - `Content`: nội dung tiếng Việt có dấu gợi ý người chơi soi đáy bức tượng gỗ để tìm mật mã ổ khóa cửa phòng và lắp cầu chì ngoài hành lang.
  - `OpenSfx`: âm thanh lật giấy.

> **Nhớ:** Kéo tất cả 4 `ItemData` vào `InventoryManager.Item Catalog` và `Note_Diary1994` vào `InventoryManager.Note Catalog`.

---

## Bước 7: Lắp ráp vòng chơi mẫu Vertical Slice (Phòng ngủ → Hành lang)

Đặt toàn bộ các vật thể tương tác dưới đây vào Layer `Interactable` và đảm bảo mỗi vật thể có `Collider` (không phải Trigger):

1. **Nhật ký đặt trên bàn (`NoteInteractable`)**:
   - Tạo Mesh tờ giấy có `BoxCollider`, gắn [`NoteInteractable`](../Assets/_Project/Scripts/Interaction/Unity/NoteInteractable.cs) → gán `Note Data = Note_Diary1994`.
2. **Bức tượng gỗ ẩn mã 4 số (`InspectableInteractable`)**:
   - Tạo Mesh bức tượng có `BoxCollider`, gắn [`InspectableInteractable`](../Assets/_Project/Scripts/Interaction/Unity/InspectableInteractable.cs) → gán `Item Data = Item_OldStatue`.
3. **Vật phẩm nhặt được (`ItemPickup`)**:
   - Đặt 1 viên pin trên kệ: gắn [`ItemPickup`](../Assets/_Project/Scripts/Interaction/Unity/ItemPickup.cs), `Item Data = Item_Battery`, `Save Unique Id = pickup_battery_01`.
   - Đặt chìa khóa hành lang trên bàn: `Item Data = Item_HallwayKey`, `Save Unique Id = pickup_key_hall`.
   - Đặt 2–3 cầu chì rải trong phòng: `Item Data = Item_Fuse`, `Save Unique Id = pickup_fuse_01`, `pickup_fuse_02`, ...
4. **Cửa phòng ngủ khóa bởi Ổ khóa số (`DoorInteractable` + `PadlockPuzzle`)**:
   - Dựng cửa theo phân cấp `DoorBedroom_Hinge` (đặt pivot ngay mép bản lề) → con `DoorMesh` (có `BoxCollider`).
   - Gắn [`DoorInteractable`](../Assets/_Project/Scripts/Interaction/Unity/DoorInteractable.cs) lên `DoorBedroom_Hinge`:
     - `Hinge Pivot` → `DoorBedroom_Hinge`, `Open Angle = 95`.
     - Tick `Locked By Puzzle = true`, `Save Unique Id = door_bedroom`.
   - Đặt ổ khóa số 4 vòng ngay tay nắm cửa, gắn [`PadlockPuzzle`](../Assets/_Project/Scripts/Puzzles/Unity/PadlockPuzzle.cs):
     - `Save Unique Id = padlock_bedroom`, `Target Code = 1994`.
     - Tạo Empty con `FocusPoint` đặt phía trước ổ khóa ~`0.45m` hướng thẳng vào mặt số → kéo vào `Camera Focus Point`.
     - Kéo 4 vòng số 3D (mỗi vòng có `BoxCollider` hoặc `MeshCollider`) theo thứ tự trái→phải vào `Wheel Transforms[0..3]`.
     - Trong **On Puzzle Solved ()**, nhấn **`+`** → kéo `DoorBedroom_Hinge` → chọn **`DoorInteractable.Unlock()`**.
5. **Cửa hành lang khóa bằng chìa (`DoorInteractable`)**:
   - Tạo `DoorHallway_Hinge` gắn `DoorInteractable`:
     - Tick `Starts Locked = true`, `Required Key = Item_HallwayKey`, `Consume Key On Use = true`, `Save Unique Id = door_hallway`.
6. **Đèn tuýp hành lang (`FlickeringLight`)**:
   - Tạo 2–3 bóng đèn dọc hành lang, mỗi bóng có URP `Point/Spot Light`, Mesh thân đèn dùng material URP Lit (bật Emission) và 1 `AudioSource` (gán clip rè điện).
   - Gắn [`FlickeringLight`](../Assets/_Project/Scripts/Horror/Unity/FlickeringLight.cs):
     - Bỏ tick `Starts Powered` (`false`) để hành lang ban đầu tối đen.
     - Kéo `Target Light`, `Emissive Renderers`, `Buzz Audio Source`.
     - Đặt `Save Unique Id = light_hallway_01`, `light_hallway_02`, ...
7. **Bóng ma hành lang (`GhostEventController`)**:
   - Tạo `Ghost_Hallway` ở cuối hành lang, đặt model/mesh bóng ma vào GameObject con `GhostVisual` (để không tự tắt script controller).
   - Gắn [`GhostEventController`](../Assets/_Project/Scripts/Horror/Unity/GhostEventController.cs):
     - `Ghost Visual Root` → kéo `GhostVisual`, `Look Target Point` → kéo điểm đầu/ngực bóng ma.
     - Chọn `Scenario = PeekAndVanish` (`Look Detect Time = 0.35`, `Peek Timeout Seconds = 12`) hoặc `FlashAppear` (`Flash Active Duration = 1.2`, `Glide Local Velocity = (2, 0, 0)`).
     - Gán `Appear Sfx`, `Vanish Sfx`, `Save Unique Id = ghost_hallway_01`.
8. **Chuỗi hù dọa hành lang (`ScareTrigger`)**:
   - Tạo GameObject `Scare_Hallway` gắn [`ScareTrigger`](../Assets/_Project/Scripts/Horror/Unity/ScareTrigger.cs) (tự tạo `BoxCollider` dạng `IsTrigger = true`, đặt Layer `Default`).
   - Đặt `Trigger Once = true`, `Save Unique Id = scare_hallway_01`.
   - Tạo 1 Empty `SoundPoint_BehindPlayer` đặt phía sau lưng hướng nhìn người chơi.
   - Cấu hình mảng `Steps` (`TimedScareStep`):
     - **Step 0**: `Delay Seconds = 0.0` → `On Step Triggered`: `DoorBedroom_Hinge → DoorInteractable.SlamShut()`.
     - **Step 1**: `Delay Seconds = 0.6` → `On Step Triggered`: tắt các đèn hành lang `FlickeringLight.SetPowerState(false)`.
     - **Step 2**: `Delay Seconds = 0.8`, gán `Sfx 3D Clip` (tiếng thì thầm/gõ cửa), `Sfx 3D Point = SoundPoint_BehindPlayer`.
     - **Step 3**: `Delay Seconds = 0.5` → `On Step Triggered`: `Ghost_Hallway → GhostEventController.TriggerGhost()`.
9. **Bảng cầu dao hành lang (`FuseBoxPuzzle`)**:
   - Tạo hộp cầu dao có `BoxCollider` trên Layer `Interactable`, gắn [`FuseBoxPuzzle`](../Assets/_Project/Scripts/Puzzles/Unity/FuseBoxPuzzle.cs):
     - `Save Unique Id = fusebox_hallway`.
     - Cấu hình `Slots` (ví dụ 2 hoặc 3 khe), mỗi khe gán `Required Item = Item_Fuse` và kéo Mesh cầu chì ẩn sẵn vào `Installed Visual`.
     - Trong **On Puzzle Solved ()**, nhấn **`+`** để nối:
       1. Từng đèn hành lang → `FlickeringLight.SetPowerState(true)`.
       2. `Scare_Hallway` → `ScareTrigger.TriggerScare()` (hoặc để người chơi tự bước vào `BoxCollider` của `Scare_Hallway`).

---

## Bước 8: Dựng Giao diện Canvas UI (`TMPro`)

Tạo một `Canvas` (`Render Mode = Screen Space - Overlay`, `Canvas Scaler = Scale With Screen Size 1920x1080`) và đảm bảo trong Scene có `EventSystem` dùng **InputSystemUIInputModule** (chọn nút *"Replace with InputSystemUIInputModule"* trên Inspector của `EventSystem`!).

1. **`HUD_Root`** — gắn [`HUDController`](../Assets/_Project/Scripts/UI/Unity/HUDController.cs):
   - Con `GameplayHUD`: chứa `Crosshair` (`Image` giữa màn hình), `PromptText` (`TMP_Text` ngay dưới tâm ngắm), `StaminaBar` (`CanvasGroup` + `Image` Fill Horizontal), `BatteryIndicator` (`Image` icon + fill + `TMP_Text` phần trăm pin).
   - Con `ToastPanel` (đặt **ngang cấp** với `GameplayHUD`, KHÔNG đặt bên trong `GameplayHUD` để vẫn hiện khi `Paused`): gắn `CanvasGroup` (tắt `Interactable` & `Blocks Raycasts` để không chắn nút trong `PauseMenu`; `HUDController` cũng tự ép ở `Awake()`) + `TMP_Text`.
2. **`NoteUI_Root`** — gắn [`NoteUI`](../Assets/_Project/Scripts/UI/Unity/NoteUI.cs):
   - `Player Controller` → kéo `Player`.
   - Con `NotePanel` (tắt mặc định): gồm `TitleText` (`TMP_Text`), `ScrollView` (`ScrollRect` chứa `ContentText` `TMP_Text` hỗ trợ cuộn), và nút `CloseButton` (`Đóng [E / ESC]`).
3. **`PauseMenu_Root`** — gắn [`PauseMenu`](../Assets/_Project/Scripts/UI/Unity/PauseMenu.cs):
   - `Player Controller` → kéo `Player`.
   - Con `PausePanel` (tắt mặc định) chứa 4 panel con:
     - `MainPanel`: các nút `Tiếp tục` (`Resume`), `Lưu trò chơi` (`Save`), `Tải bản lưu` (`Load`), `Tài liệu đã đọc` (`CollectedNotes`), `Hành trang` (`Inventory`), `Cài đặt` (`Settings`), `Thoát` (`Quit`).
     - `NotesPanel`: `ScrollView` với `Content` kéo vào `Notes List Container`, 1 nút mẫu kéo vào `Note Entry Prefab` (có `TMP_Text` con), `Notes Empty Text`, và 1 nút `Quay lại`.
     - `InventoryPanel`: `ScrollView` với `Inventory List Container`, `Inventory Entry Prefab`, `Inventory Empty Text`, `Item Description Text`, và 1 nút `Quay lại`.
     - `SettingsPanel`: 3 `Slider` (`Min = 0, Max = 1`) cho `Master`, `SFX`, `Ambient`, 1 `Slider` (`Min = 0.02, Max = 1.0`) cho `Độ nhạy chuột` kèm `TMP_Text` hiển thị giá trị, và 1 nút `Quay lại`.
   - Kéo tất cả các nút `Quay lại` trên 3 panel con vào mảng **`Back To Main Buttons`** của `PauseMenu` (ngoài ra nhấn `ESC` khi đang ở panel con cũng sẽ tự quay về `MainPanel`).

---

## Bước 9: Checklist Kiểm chứng Thủ công & Tự động

### 9.1. Kiểm thử tự động Pure C# Core
Chạy từ thư mục gốc repo bằng terminal:
```bash
dotnet test Tests.Core/Tests.Core.csproj
```
Kỳ vọng: toàn bộ test suite chạy xanh 100%, `0 Warning(s)`, `0 Error(s)`.

### 9.2. Checklist kiểm chứng Vertical Slice trong Unity Play Mode
- [ ] **Di chuyển & Stamina**: WASD mượt, Shift chạy nhanh tiêu hao Stamina (thanh Stamina tự hiện khi `<100%`, tự mờ khi đầy), dừng chạy chờ `1.0s` mới hồi, cạn `0%` bị kiệt sức và chỉ chạy lại được khi hồi `>= 20%`.
- [ ] **Ngồi & Chống xuyên trần**: nhấn `Ctrl` ngồi/đứng mượt; chui xuống gầm bàn rồi bấm đứng dậy phải bị chặn lại tới khi chui ra ngoài mới tự đứng lên.
- [ ] **HeadBob & FootstepSurface**: đi trên sàn gỗ/gạch hoa phát tiếng bước chân 3D khác nhau; đâm mặt vào tường không phát bước chân.
- [ ] **Đèn pin & Pin**: nhấn `F` bật/tắt kèm tiếng công tắc; dưới `20%` đèn nhấp nháy và icon pin HUD chớp đỏ; ở `0%` tắt hẳn; nhặt `Pin Con Ó` rồi nhấn `R` nạp `+50%`; khi mở Note/Pause/Padlock pin ngừng hao và khóa phím `F`.
- [ ] **Đọc Note & CollectedNotes**: nhấn `E` đọc `Nhật ký 1994` ở `ReadingNote`, cuộn mượt tiếng Việt có dấu, đóng bằng `E`/`ESC`; mở `PauseMenu → Tài liệu đã đọc` đọc lại được và đóng quay về đúng `PauseMenu`.
- [ ] **Soi 3D chống xuyên tường**: đứng sát góc tường tối nhấn `E` soi `Tượng gỗ cũ` — vật thể sáng rõ, không bị tường cắt, kéo chuột trái xoay 360° thấy mã `1994`, lăn chuột zoom có giới hạn, nhấn `E`/`ESC` thoát không bị tự mở lại. Thử soi `Chìa khóa hành lang` từ `PauseMenu → Hành trang` rồi đóng phải quay lại `PauseMenu`.
- [ ] **PadlockPuzzle & Cửa khóa**: nhấn `E` vào ổ khóa, camera dịch mượt vào cận cảnh; thử xoay dở bằng chuột và `A/D` + `W/S`, nhấn `ESC` thoát rồi vào lại số cũ vẫn còn; xoay đúng `1994` ổ khóa mở tách, mở khóa cửa phòng ngủ, tự trả về `Exploring` và tự động lưu game.
- [ ] **Cửa chìa khóa & FuseBoxPuzzle**: nhặt `Chìa khóa hành lang`, nhấn `E` vào cửa hành lang tự mở khóa và tiêu hao chìa; nhặt cầu chì và nhấn `E` vào bảng cầu dao thấy Toast `Đã lắp 1/2 cầu chì.`, lắp đủ bật đèn hành lang + kích hoạt chuỗi hù dọa.
- [ ] **ScareTrigger, FlickeringLight & GhostEvent**: cửa phòng đóng sầm, đèn hành lang cúp điện rồi tiếng động 3D vang sau lưng, quay lại nhìn thẳng bóng ma (`PeekAndVanish`) sau `0.35s` bóng ma biến mất đột ngột.
- [ ] **Save & Load toàn cảnh**: mở `PauseMenu` (`ESC`), chỉnh âm lượng & độ nhạy chuột, bấm `Lưu trò chơi`, di chuyển ra chỗ khác rồi bấm `Tải bản lưu` — nhân vật quay về đúng tọa độ/góc nhìn, vật phẩm đã nhặt không hồi sinh, cửa và puzzle giữ nguyên đã giải (không soft-lock), `ScareTrigger` không hù lặp lại.
