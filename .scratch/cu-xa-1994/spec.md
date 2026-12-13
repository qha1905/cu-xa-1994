# Spec: Cư Xá 1994 — Hệ thống Gameplay Cốt lõi & Vertical Slice

Status: ready-for-agent

## Problem Statement

Xây dựng một game kinh dị tâm lý giải đố góc nhìn thứ nhất trên Unity URP lấy bối cảnh chung cư cũ Việt Nam thập niên 1990–2000 đòi hỏi nhiều hệ thống liên kết chặt chẽ với nhau (di chuyển, đèn pin, tương tác raycast, cửa khóa, hành trang, đọc tài liệu, soi vật thể 3D, giải đố, dàn dựng hù dọa, âm thanh không gian, giao diện và lưu trạng thái). Nếu triển khai rời rạc trực tiếp trong các `MonoBehaviour` phụ thuộc chéo nhau, dự án dễ gặp xung đột điều khiển giữa các chế độ chơi, kẹt tiến trình (soft-lock) khi lưu/tải game, hù dọa bị lặp lại, xuyên tường khi soi vật phẩm 3D và không thể kiểm thử tự động các logic gameplay cốt lõi bên ngoài Unity Editor.

## Solution

Thiết kế và xây dựng bộ kiến trúc mô-đun hoàn chỉnh, chạy được ngay cho **Cư Xá 1994** trên Unity URP (tương thích Unity 2022.3 LTS và Unity 6 LTS), tách bạch phần Pure C# Core Logic có thể kiểm thử tự động khỏi lớp `MonoBehaviour` adapter mỏng, kết nối liên-hệ thống qua một `EventBus` kiểu tĩnh kết hợp `UnityEvent` cục bộ cho thiết kế trong Scene. Toàn bộ hệ thống được điều phối tập trung qua máy trạng thái **PlayerMode**, hỗ trợ lưu/tải trọn bộ trạng thái thế giới và đi kèm hướng dẫn lắp ráp từng bước để kiểm chứng ngay một **Vertical Slice** (căn hộ và hành lang mẫu) trong Unity Editor.

## User Stories

### Điều khiển, Chế độ chơi & Vòng đời phiên chơi

1. Là người chơi, tôi muốn di chuyển mượt mà theo góc nhìn thứ nhất bằng WASD và xoay góc nhìn bằng chuột, để có cảm giác nhập vai tự nhiên trong không gian chật hẹp của khu chung cư cũ.
2. Là người chơi, tôi muốn chạy nhanh bằng phím Shift tiêu hao Stamina có độ trễ hồi phục 1 giây và trạng thái kiệt sức (exhausted) yêu cầu hồi tối thiểu 20% trước khi chạy lại, để việc di chuyển có nhịp căng thẳng và không bị khai thác bằng cách nhấp giữ Shift liên tục.
3. Là người chơi, tôi muốn ngồi xuống/đứng lên mượt mà bằng phím Ctrl (mặc định dạng Toggle, có thể đổi sang Hold trong cấu hình) làm thay đổi êm ái chiều cao Collider và Camera, để chui qua không gian thấp hoặc quan sát gần mặt đất.
4. Là người chơi, tôi muốn hệ thống tự động chặn việc đứng lên nếu phía trên đầu đang có vật cản (ceiling check), để nhân vật không bao giờ bị xuyên đầu vào gầm bàn hay trần thấp.
5. Là người chơi, tôi muốn camera có hiệu ứng HeadBob nhịp nhàng thay đổi theo trạng thái đi bộ, chạy nhanh hay ngồi, để bước di chuyển chân thực hơn.
6. Là người chơi, tôi muốn mỗi nhịp chạm chân của HeadBob phát ra âm thanh bước chân 3D khớp với **FootstepSurface** bên dưới (`Wood`, `Tile`, `Concrete`, `Carpet`, `Metal`, hoặc bề mặt mặc định), để cảm nhận rõ không gian gạch hoa, sàn gỗ mục hay hành lang bê tông.
7. Là người chơi, tôi muốn tại mỗi thời điểm trò chơi chỉ ở đúng một **PlayerMode** duy nhất (`Exploring`, `ReadingNote`, `InspectingItem`, `SolvingPuzzle`, `Paused`), để không bao giờ xảy ra xung đột như vừa xoay ổ khóa vừa bật đèn pin hay xoay camera nhân vật.
8. Là người chơi, tôi muốn con trỏ chuột tự động khóa và ẩn khi ở `Exploring`, tự động mở khóa và hiện rõ khi ở `ReadingNote`, `InspectingItem`, `SolvingPuzzle` hoặc `Paused`, để thao tác UI và giải đố mượt mà.

### Đèn pin & Quản lý pin

9. Là người chơi, tôi muốn bật/tắt đèn pin bằng phím F kèm âm thanh công tắc cơ học, để chủ động soi sáng hành lang tối.
10. Là người chơi, tôi muốn đèn pin hao pin dần khi đang bật trong **PlayerMode** `Exploring` và nhấp nháy bất ổn khi lượng pin xuống dưới 20%, để tạo áp lực tâm lý khi khám phá bóng tối.
11. Là người chơi, tôi muốn đèn pin tự động tắt hẳn khi pin chạm 0% và không thể bật lại cho tới khi thay pin mới, để tài nguyên pin thực sự có ý nghĩa.
12. Là người chơi, tôi muốn nhặt **Item** pin (`Battery`) vào **Inventory** và nhấn phím R để nạp thêm 50% pin (tối đa 100%, tiêu hao 1 viên pin), kèm thông báo khi không còn pin hoặc khi pin đã đầy, để chủ động kiểm soát thời điểm thay pin.
13. Là người chơi, tôi muốn đèn pin tạm dừng hao pin và khóa phím F mỗi khi tôi rời khỏi `Exploring` (đang đọc **Note**, soi 3D, giải **Puzzle** hoặc tạm dừng), để không bị mất pin oan lúc đang đọc chữ hay suy nghĩ giải đố.

### Tương tác Raycast & Cửa

14. Là người chơi, tôi muốn khi trỏ tâm ngắm vào một **Interactable** trong tầm với, biểu tượng Crosshair tự động đổi trạng thái và hiển thị gợi ý hành động bằng tiếng Việt (như `[E] Mở cửa`, `[E] Đọc nhật ký`), để nhận biết rõ mọi vật thể có thể tương tác.
15. Là người chơi, tôi muốn nhấn phím E để kích hoạt **Interactable** đang được trỏ tới, chỉ khi đang ở **PlayerMode** `Exploring`.
16. Là người chơi, tôi muốn tương tác với cửa để mở/đóng xoay mượt quanh trục bản lề kèm âm thanh cọt kẹt đặc trưng, và không bị giật góc nếu bấm E liên tục khi cửa đang chuyển động.
17. Là người chơi, tôi muốn khi thử mở một cánh cửa đang khóa bằng chìa mà chưa có đúng **Item** trong **Inventory**, cửa phát âm thanh khóa kẹt và HUD hiện thông báo cho biết cần vật phẩm gì.
18. Là người chơi, tôi muốn khi đã có đúng **Item** chìa khóa trong **Inventory** và nhấn E vào cửa khóa, cửa tự động mở khóa kèm thông báo HUD (và tiêu hao chìa nếu cửa bật tùy chọn tiêu hao), để không phải mở menu chọn vật phẩm thủ công rườm rà.
19. Là người chơi, tôi muốn một số cánh cửa có thể bị khóa bởi **Puzzle** bên ngoài (như ổ khóa số) và chỉ mở khóa khi **Puzzle** tương ứng được giải, để tạo chuỗi tiến trình khám phá mạch lạc.
20. Là nhà thiết kế màn chơi, tôi muốn có thể ra lệnh đóng sầm cửa hoặc khóa cửa từ xa thông qua **ScareTrigger**, để dàn dựng những pha hù dọa kinh điển.

### Inventory, Note & Soi vật thể 3D (Inspectable)

21. Là người chơi, tôi muốn nhặt các **Item** trong phòng vào **Inventory** kèm thông báo ngắn trên HUD và âm thanh nhặt đồ, đồng thời vật thể biến mất khỏi thế giới game.
22. Là người chơi, tôi muốn đọc các **Note** (nhật ký, tờ rơi, bùa chú) đặt trong phòng bằng phím E, tạm khóa di chuyển nhân vật ở **PlayerMode** `ReadingNote` và xem nội dung tiếng Việt có dấu rõ ràng, cuộn được, rồi nhấn E hoặc ESC để đóng.
23. Là người chơi, tôi muốn mỗi **Note** sau khi đọc sẽ tự động được lưu một bản sao vào **CollectedNotes** (tách biệt với **Inventory**), để tôi có thể mở đọc lại bất cứ lúc nào từ giao diện tạm dừng mà không làm rối danh sách vật phẩm giải đố.
24. Là người chơi, tôi muốn soi trực tiếp một **Inspectable** đặt trong phòng (như bức tượng, khung ảnh cũ) bằng phím E để xoay 360 độ bằng kéo chuột trái, phóng to/thu nhỏ bằng con lăn chuột nhằm tìm mật mã hay manh mối ẩn, rồi nhấn E hoặc ESC để thoát.
25. Là người chơi, tôi muốn có thể mở **Inventory** trong `PauseMenu` để chọn một **Item** có hỗ trợ **Inspectable** và soi 3D ngay cả khi đã nhặt nó mang theo người.
26. Là người chơi, tôi muốn vật thể đang soi 3D luôn được chiếu sáng đủ rõ để đọc chi tiết nhỏ và không bao giờ bị cắt xuyên vào tường dù tôi đứng sát vách phòng tối.

### Hệ thống Giải đố (Puzzle)

27. Là nhà thiết kế màn chơi, tôi muốn mọi câu đố đều kế thừa từ một nền tảng **Puzzle** thống nhất có sự kiện `OnPuzzleSolved` hỗ trợ kéo-thả `UnityEvent` trong Inspector, để dễ dàng nối kết quả giải đố tới cửa, đèn, âm thanh hay sự kiện kinh dị.
28. Là người chơi, tôi muốn tương tác với ổ khóa số 4 chữ số (`PadlockPuzzle`) để chuyển sang **PlayerMode** `SolvingPuzzle`, camera dịch mượt vào góc nhìn cận cảnh ổ khóa và mở con trỏ chuột.
29. Là người chơi, tôi muốn xoay từng vòng số trên `PadlockPuzzle` linh hoạt bằng cả chuột (click hoặc cuộn lên/xuống trên vòng số) lẫn bàn phím (`A/D` chọn vòng, `W/S` tăng/giảm số), có âm thanh lạch cạch theo từng nấc xoay.
30. Là người chơi, tôi muốn có thể nhấn ESC thoát khỏi `PadlockPuzzle` bất cứ lúc nào mà dãy số đang xoay dở vẫn được giữ nguyên khi quay lại.
31. Là người chơi, tôi muốn ngay khi xoay đúng mật mã 4 chữ số, ổ khóa phát âm thanh mở tách, chuyển sang trạng thái đã giải, kích hoạt `OnPuzzleSolved` (mở cửa/tủ liên kết) và tự trả tôi về **PlayerMode** `Exploring`.
32. Là người chơi, tôi muốn tương tác với bảng cầu dao điện (`FuseBoxPuzzle`) để tự động lắp các **Item** cầu chì phù hợp đang có trong **Inventory** vào các khe trống, kèm phản hồi tiến độ (ví dụ `Đã lắp 1/3 cầu chì`) hoặc báo thiếu cầu chì cần thiết.
33. Là người chơi, tôi muốn khi lắp đủ toàn bộ khe cầu chì trên `FuseBoxPuzzle`, cầu dao tự đóng điện, bật sáng các đèn hành lang liên kết và kích hoạt `OnPuzzleSolved` (kéo theo sự kiện kinh dị được dàn dựng).
34. Là người chơi, tôi muốn các **Puzzle** đã giải rồi sẽ không yêu cầu giải lại và cập nhật gợi ý tương tác (hoặc tắt tương tác) phù hợp.

### Kinh dị & Không khí (Horror Director)

35. Là nhà thiết kế màn chơi, tôi muốn đặt **ScareTrigger** dạng vùng trigger hỗ trợ `triggerOnce` và danh sách các bước sự kiện có độ trễ (`TimedScareStep` gồm thời gian trễ + `UnityEvent`), để dàn dựng mượt mà chuỗi sự kiện kinh dị nhiều nhịp (đóng cửa → cúp điện → tiếng động sau lưng → bóng ma hiện ra).
36. Là người chơi, tôi muốn đèn huỳnh quang (`FlickeringLight`) nhấp nháy ngẫu nhiên kèm tiếng rè điện 3D và đồng bộ giữa nguồn sáng URP với độ phát sáng Emissive của thân đèn, để tạo cảm giác bất an đặc trưng của khu cư xá cũ.
37. Là nhà thiết kế màn chơi, tôi muốn điều khiển bật/tắt nguồn điện của từng đèn `FlickeringLight` từ xa qua hàm `SetPowerState(bool)` để nối với `FuseBoxPuzzle` hoặc **ScareTrigger**.
38. Là nhà thiết kế màn chơi, tôi muốn kích hoạt **GhostEvent** hoạt động theo máy trạng thái 4 bước (`Dormant` → `Appearing` → `Active` → `Vanishing`) với 2 kịch bản dựng sẵn: `FlashAppear` (hiện chớp nhoáng/lướt qua rồi biến mất) và `PeekAndVanish` (đứng nhìn cho tới khi người chơi quay mặt nhìn thẳng vào đủ lâu thì biến mất đột ngột).

### Âm thanh, Giao diện & Lưu/Tải trạng thái

39. Là người chơi, tôi muốn trải nghiệm âm thanh 3D định hướng rõ ràng (tiếng bước chân, tiếng thì thầm sau lưng, tiếng cửa đóng sầm, tiếng rè đèn) kết hợp nhạc nền/ambient có chuyển mượt crossfade, và không bị khựng khung hình nhờ tái sử dụng nguồn phát âm thanh 3D.
40. Là người chơi, tôi muốn một HUD tối giản chuẩn game kinh dị: Crosshair phản hồi tương tác, dòng gợi ý ngắn, Toast thông báo sự kiện, thanh Stamina tự ẩn khi đầy 100%, và biểu tượng pin đèn pin cảnh báo đỏ khi dưới 20%.
41. Là người chơi, tôi muốn nhấn ESC khi đang ở `Exploring` để mở `PauseMenu` (tạm dừng thời gian trò chơi), cho phép tiếp tục chơi, Lưu/Tải game, xem lại **CollectedNotes**, xem **Inventory** và mở soi 3D cho **Inspectable**, chỉnh âm lượng 3 kênh (`Master`, `SFX`, `Ambient`), chỉnh độ nhạy chuột và thoát game.
42. Là người chơi, tôi muốn trò chơi tự động lưu khi tôi giải xong một **Puzzle** và cho phép lưu/tải thủ công trong `PauseMenu`, khôi phục chính xác vị trí/góc nhìn nhân vật, mức pin đèn pin, danh sách **Item** trong **Inventory**, danh sách **CollectedNotes**, trạng thái khóa/mở của cửa, trạng thái đã giải của từng **Puzzle** và danh sách **ScareTrigger** đã chạy — để không bao giờ bị kẹt mềm hay bị hù lặp lại.
43. Là nhà phát triển sử dụng Unity Editor, tôi muốn có hướng dẫn lắp ráp từng bước rõ ràng (Layer, Tag, Collider, Camera Stack URP, Input Actions, kéo-thả Inspector) để dựng và chạy thử ngay một **Vertical Slice** gồm phòng ngủ, ổ khóa số, vật soi 3D ẩn mã, nhật ký, cửa khóa, bảng cầu dao hành lang và một chuỗi hù dọa hoàn chỉnh.

## Implementation Decisions

### 1. Kiến trúc tổng thể & Phân tách ranh giới
- Áp dụng **ADR-0001**: toàn bộ logic nghiệp vụ thuần được thiết kế dưới dạng các class Pure C# không phụ thuộc `UnityEngine`, còn các `MonoBehaviour` và `ScriptableObject` đóng vai trò adapter mỏng chuyển đổi tín hiệu vật lý/hiển thị/âm thanh của Unity vào lớp Core và ngược lại.
- Áp dụng **ADR-0002**: mọi giao tiếp liên-hệ thống giữa các module (Core, Player, Interaction, Inventory, Puzzles, Horror, Audio, UI) đi qua một **Typed C# `EventBus`** tập trung với các kiểu sự kiện bất biến (strongly-typed event structs). Các phản ứng cục bộ trong Scene dành cho designer (chuỗi sự kiện của **ScareTrigger**, kết quả `OnPuzzleSolved` của **Puzzle**) sử dụng `UnityEvent` gắn trực tiếp trên adapter trong Scene.
- Toàn bộ mã nguồn tuân thủ chuẩn tương thích chung **Unity 2022.3 LTS và Unity 6 LTS (URP, C# 9)**, sử dụng cấu trúc root namespace theo module (`HorrorGame.Core`, `HorrorGame.Player`, `HorrorGame.Interaction`, `HorrorGame.Inventory`, `HorrorGame.Puzzles`, `HorrorGame.Horror`, `HorrorGame.UI`) và **TextMeshPro (`TMPro`)** cho mọi thành phần chữ tiếng Việt có dấu.
- Đầu vào người chơi sử dụng **New Unity Input System** bọc sau seam `IPlayerInput` (adapter production đọc từ Input Actions asset dựng sẵn) để tách rời logic điều khiển khỏi thư viện input cụ thể.

### 2. Điều phối tập trung (`Core`)
- **GameManager & PlayerModeStateMachine**: sở hữu máy trạng thái 5 chế độ loại trừ nhau (`Exploring`, `ReadingNote`, `InspectingItem`, `SolvingPuzzle`, `Paused`). Mọi chuyển đổi chế độ đi qua một điểm kiểm soát duy nhất để cập nhật trạng thái khóa/hiện con trỏ chuột, điều chỉnh `Time.timeScale` (chỉ bằng `0` khi `Paused`), và phát sự kiện thay đổi **PlayerMode** lên `EventBus`.
- **EventBus**: hỗ trợ đăng ký, hủy đăng ký an toàn (chống lỗi chỉnh sửa danh sách trong lúc đang duyệt sự kiện) và phát sự kiện theo kiểu generic không tạo garbage thừa cho các sự kiện tần suất cao.
- **AudioManager**: quản lý 3 kênh âm lượng (`Master`, `SFX`, `Ambient`), cung cấp API phát 2D SFX, **Object Pool cho 3D Spatial AudioSource** (tránh Instantiate/Destroy liên tục khi bước chân hay hù dọa) và 2 nguồn Ambient luân phiên để crossfade mượt mà.
- **SaveSystem**: lưu trữ định dạng JSON thông qua seam `ISaveStorage` (production ghi vào `Application.persistentDataPath`). Hệ thống đăng ký các đối tượng theo giao diện `ISaveable` gắn `uniqueId` ổn định; hỗ trợ lưu/tải thủ công từ `PauseMenu` và tự động lưu khi nhận sự kiện giải xong **Puzzle** từ `EventBus`. Dữ liệu lưu bao gồm tọa độ/góc quay Player, mức pin đèn pin, danh sách ID của **Item** trong **Inventory**, danh sách ID của **CollectedNotes**, trạng thái khóa/mở của từng cửa, trạng thái tiến độ/đã giải của từng **Puzzle**, trạng thái bật/tắt nguồn đèn liên kết và trạng thái đã chạy của từng **ScareTrigger**.

### 3. Hệ thống Người chơi & Đèn pin (`Player`)
- **FirstPersonController**: sử dụng `CharacterController` trên Unity adapter, ủy thác tính toán tốc độ di chuyển, Stamina và trạng thái Crouch cho lớp Pure C# Core (`PlayerLocomotionLogic` / `StaminaModel`).
  - Stamina có cấu hình mức tối đa, tốc độ tiêu hao khi chạy, tốc độ hồi, độ trễ hồi `1.0s` và cờ *exhausted* chỉ xóa khi hồi đạt ngưỡng `20%`.
  - Crouch mặc định chế độ Toggle (có tùy chọn chuyển sang Hold), truyền cờ `isCeilingBlocked` từ SphereCast của Unity adapter để ngăn đứng dậy khi vướng trần; adapter nội suy mượt chiều cao Collider và vị trí Camera.
- **HeadBob**: tính toán độ lệch theo hàm sin phụ thuộc tốc độ thực tế và trạng thái (đi/chạy/ngồi), phát sự kiện chạm bước tại đáy chu kỳ sóng kèm **FootstepSurface** đọc từ component gắn trên mặt sàn bên dưới (fallback bề mặt mặc định).
- **FlashlightController**: quản lý qua model thuần (`FlashlightModel`) gồm trạng thái bật/tắt, phần trăm pin `[0..100]`, cờ pin yếu (`<20%`) kích hoạt nhấp nháy xác định theo bước thời gian, và hành động nạp pin (`+50%`, giới hạn `100%`, tiêu hao 1 **Item** `Battery` từ **Inventory**). Khi **PlayerMode** khác `Exploring`, model tự bỏ qua hao pin và từ chối toggle phím F.
- **InteractionDetector**: bắn Raycast từ tâm Camera theo LayerMask và khoảng cách tối đa khi đang ở `Exploring`; khi đối tượng `IInteractable` thay đổi sẽ phát sự kiện cập nhật Crosshair và chuỗi gợi ý lên `EventBus`; khi nhận input `Interact` sẽ gọi `Interact(FirstPersonController)`.

### 4. Hệ thống Tương tác, Inventory, Note & 3D Inspection (`Interaction`, `Inventory`)
- **Hợp đồng `IInteractable`**: gồm đúng 2 phương thức `string GetInteractionPrompt()` và `void Interact(FirstPersonController player)`. `FirstPersonController` cung cấp các thuộc tính truy cập gọn tới `InventoryManager`, `InspectionSystem` và `FlashlightController` để vật thể tương tác không phải tìm kiếm toàn cảnh bằng `FindObjectOfType`.
- **DoorInteractable**: tách logic trạng thái cửa (`DoorStateLogic`: `IsLocked`, `IsOpen`, `RequiredKeyId`, `LockedByPuzzle`, `ConsumeKeyOnUse`) khỏi adapter Coroutine xoay mượt quanh điểm bản lề. Hỗ trợ 2 cơ chế mở khóa (auto-use **Item** chìa khóa từ **Inventory** khi nhấn E, hoặc gọi phương thức `Unlock()` từ **Puzzle**) và các hành động kịch bản từ **ScareTrigger** (`SlamShut()`, `ForceLock()`).
- **Dữ liệu ScriptableObject**:
  - `ItemData`: chứa `ItemId`, `DisplayName`, `Icon`, `Prefab3D`, `Description`, `IsInspectable`.
  - `NoteData`: chứa `NoteId`, `Title`, `Content`, `OpenSfx`.
- **InventoryManager**: quản lý tách biệt hai tập dữ liệu trong lớp Core (`InventoryModel`): danh sách **Item** (hỗ trợ đếm số lượng theo `ItemId`, thêm, kiểm tra, tiêu hao) và tập **CollectedNotes** (lưu theo thứ tự đã thu thập, chống trùng lặp theo `NoteId`). Mọi thay đổi đều phát sự kiện lên `EventBus`.
- **NoteInteractable & ItemPickup & InspectableInteractable**: các adapter `IInteractable` tương ứng cho tài liệu, vật phẩm nhặt được (tự ẩn và ghi trạng thái vào `SaveSystem` để load lại không hồi sinh) và vật thể **Inspectable** đặt trực tiếp ngoài cảnh.
- **InspectionSystem**: sử dụng kiến trúc **URP Camera Stack** với một Overlay Camera chỉ render Layer `Inspection` cùng một đèn chiếu riêng cho sân khấu soi vật phẩm (cách ly khỏi ánh sáng và tường trong phòng chính). Hỗ trợ khởi tạo bản sao 3D từ `Prefab3D` của cả **Inspectable** ngoài cảnh lẫn **Item** trong **Inventory**, xoay tự do bằng kéo chuột trái, zoom bằng con lăn chuột trong giới hạn min/max, và khôi phục đúng **PlayerMode** trước đó (`Exploring` hoặc `Paused`) khi đóng bằng `ESC`/`E`.

### 5. Modular Puzzle Framework (`Puzzles`)
- **`BasePuzzle`**: lớp trừu tượng gắn `uniqueId` (`ISaveable`), lưu trạng thái `IsSolved`, cung cấp các hook `EnterPuzzle()`, `ExitPuzzle()`, `MarkSolved()` tự động kích hoạt cả C# event (cho `EventBus` / auto-save) lẫn `UnityEvent OnPuzzleSolved` (cho designer kéo-thả trong Scene).
- **`PadlockPuzzle`**: tách lõi kiểm tra mật mã (`PadlockLogic`: 4 vòng số `0..9`, xoay vòng tròn wrap-around, kiểm tra khớp chuỗi 4 số, lưu/khôi phục trạng thái hiện tại). Adapter xử lý Lerp camera tới điểm Focus, mở con trỏ chuột ở `SolvingPuzzle`, nhận tương tác chuột (click/scroll trên từng bánh số) và bàn phím (`A/D`, `W/S`, `ESC`), đồng bộ góc xoay 3D của 4 vòng số và tự thoát khi giải thành công.
- **`FuseBoxPuzzle`**: tách lõi khe cầu chì (`FuseBoxLogic`: danh sách `N` khe với `RequiredItemId` cấu hình được, kiểm tra và lắp từng **Item** từ **Inventory**, theo dõi số khe đã lắp và trạng thái hoàn tất). Khi người chơi nhấn E sẽ tự động lắp các cầu chì hợp lệ hiện có; khi đủ khe sẽ đóng cầu dao, kích hoạt nhóm đèn liên kết (`SetPowerState(true)`) và phát `OnPuzzleSolved`.

### 6. Horror Director & Atmosphere (`Horror`)
- **`ScareTrigger`**: yêu cầu `BoxCollider` dạng `IsTrigger`, hỗ trợ `triggerOnce`, `uniqueId` (`ISaveable`), và danh sách tuần tự `TimedScareStep` (mỗi bước có độ trễ giây + `UnityEvent`). Lõi điều phối chuỗi thời gian (`ScareSequenceLogic`) tách riêng bằng Pure C# để dễ kiểm thử đúng thứ tự và chống kích hoạt lặp.
- **`FlickeringLight`**: kết hợp lõi tạo mẫu nhấp nháy (`FlickerLogic`) với adapter đồng bộ cường độ URP `Light`, thuộc tính màu phát sáng của Emissive Material (dùng `MaterialPropertyBlock` để không tạo instance material thừa) và âm thanh rè điện 3D. Hỗ trợ `SetPowerState(bool isPowered)` để tắt/bật nguồn từ `FuseBoxPuzzle` hoặc **ScareTrigger**.
- **`GhostEventController`**: cài đặt máy trạng thái 4 trạng thái thuần C# (`GhostEventStateMachine`: `Dormant` → `Appearing` → `Active` → `Vanishing`) hỗ trợ 2 chế độ `FlashAppear` (hết `activeDuration` sẽ biến mất, có tùy chọn di chuyển dọc theo vector định sẵn) và `PeekAndVanish` (đếm thời gian `isPlayerLookingAtGhost` từ kiểm tra góc nhìn camera + raycast tầm nhìn của adapter, đạt ngưỡng `lookDetectTime` hoặc hết timeout sẽ biến mất đột ngột).

### 7. Giao diện & Hướng dẫn lắp ráp (`UI`)
- **`HUDController`**: lắng nghe `EventBus` để cập nhật Crosshair (mặc định vs tương tác), text gợi ý, Toast thông báo có hàng đợi/fade-out, thanh Stamina tự mờ khi đầy 100%, và chỉ báo pin đèn pin chớp đỏ khi `<20%`.
- **`NoteUI`**: lắng nghe sự kiện mở **Note**, hiển thị tiêu đề và nội dung cuộn được bằng `TMPro`, xử lý đóng bằng nút bấm hoặc phím `E`/`ESC`.
- **`PauseMenu`**: lắng nghe thay đổi sang `PlayerMode.Paused`, quản lý điều hướng giữa các panel con (Resume, Save/Load, danh sách **CollectedNotes** mở lại `NoteUI`, danh sách **Inventory** kích hoạt `InspectionSystem`, thanh trượt âm lượng `Master`/`SFX`/`Ambient` và độ nhạy chuột lưu vào `PlayerPrefs`, Quit).
- **Hướng dẫn lắp ráp Vertical Slice**: tài liệu hướng dẫn chi tiết theo từng bước trong Unity Editor (cấu hình URP Camera Stack, tạo Layer `Interactable` & `Inspection`, gắn `FootstepSurface`, tạo Input Actions, lắp đặt 1 phòng chơi mẫu nối xuyên suốt từ đọc **Note** → soi **Inspectable** lấy mã → mở `PadlockPuzzle` → nhặt cầu chì/pin → mở cửa hành lang → giải `FuseBoxPuzzle` → kích hoạt **ScareTrigger** & **GhostEvent**).

## Testing Decisions

- **Nguyên tắc kiểm thử**: chỉ kiểm thử **hành vi bên ngoài (external behavior)** nhìn từ góc độ người chơi và hợp đồng sự kiện — không test chi tiết cài đặt nội bộ (private fields, thứ tự gọi hàm nội bộ).
- **Seam tích hợp chính (Pure C# Core + `EventBus` thật)**: một test suite `.NET` độc lập chạy qua `dotnet test` sẽ kiểm thử các kịch bản đầu-cuối trên toàn bộ lớp Pure C# Core nối thật với nhau qua `EventBus` in-memory.
- **2 Boundary Seam tối thiểu**:
  - `IPlayerInput` (dùng `FakePlayerInput` trong test để mô phỏng chuỗi nhấn phím, xoay chuột, giữ Shift/Ctrl).
  - `ISaveStorage` (dùng `InMemorySaveStorage` trong test để kiểm chứng chu trình Save → Reset thế giới → Load mà không chạm ổ đĩa).
  - Mọi dữ liệu cảm biến từ Unity (`deltaTime`, `isCeilingBlocked`, `isPlayerLookingAtGhost`, `FootstepSurface`) được truyền trực tiếp qua tham số thay vì tạo thêm mock interface thừa.
- **Phạm vi module được kiểm thử tự động**:
  - `EventBus` (pub/sub, unsubscribe an toàn khi đang dispatch).
  - `PlayerMode` state machine (chuyển trạng thái hợp lệ, khóa thao tác chéo chế độ).
  - `StaminaModel` & `PlayerLocomotionLogic` (hao hụt, delay 1s, exhausted 20%, crouch Toggle/Hold, ceiling check chặn đứng lên).
  - `FlashlightModel` (bật/tắt, hao pin, ngưỡng nhấp nháy `<20%`, cạn pin `0%`, nạp pin `Battery` +50% tối đa 100%, đóng băng hao pin ngoài `Exploring`).
  - `InventoryModel` (thêm/đếm/tiêu hao **Item**, chống trùng **CollectedNotes**, tách biệt hai tập dữ liệu).
  - `DoorStateLogic` (mở/đóng, khóa bằng chìa auto-use có/không tiêu hao, khóa bằng **Puzzle**, đóng sầm/khóa cưỡng bức).
  - `PadlockLogic` (xoay wrap-around 0↔9, giữ số khi thoát, giải đúng mã, không giải lại khi đã solved).
  - `FuseBoxLogic` (lắp từng phần, kiểm tra đúng `ItemId`, báo tiến độ, tự kích hoạt giải khi đủ khe).
  - `GhostEventStateMachine` (chuyển đủ 4 trạng thái cho cả `FlashAppear` và `PeekAndVanish`, kiểm tra tích lũy `lookDetectTime` và reset khi quay mặt đi).
  - `ScareSequenceLogic` (`triggerOnce`, thực thi đúng thứ tự các bước theo độ trễ thời gian).
  - `FlickerLogic` (tắt nguồn `SetPowerState(false)` luôn trả về mức sáng 0, bật nguồn tạo dao động trong biên độ cấu hình).
  - `SaveSystem` (kịch bản tích hợp đầy đủ: chơi → nhặt đồ → đọc **Note** → giải **Puzzle** kích hoạt auto-save → kích hoạt **ScareTrigger** → Save → tạo thế giới mới → Load → xác minh mọi trạng thái khôi phục chính xác, không soft-lock, không hù lặp).
- **Ranh giới kiểm chứng thủ công trong Unity Editor**: các lớp `MonoBehaviour` adapter mỏng (`CharacterController`, Physics raycast/SphereCast, URP Overlay Camera, `AudioSource` pool, Coroutine xoay cửa, `TMPro` UI) được kiểm chứng thông qua checklist lắp ráp **Vertical Slice** ở Phase 4.
- **Prior art**: đây là dự án greenfield, bộ test tự động đầu tiên được tạo ở Phase 1 sẽ thiết lập mẫu chuẩn cho toàn bộ các phase tiếp theo.

## Out of Scope

- Hệ thống chiến đấu, vũ khí, máu nhân vật hay cơ chế hồi máu.
- AI kẻ địch truy đuổi có điều hướng `NavMesh` phức tạp hoặc cơ chế ẩn nấp trong tủ (ngoài phạm vi 2 kịch bản của **GhostEvent**).
- Sản xuất tài nguyên nghệ thuật 3D, hoạt ảnh nhân vật, vật liệu PBR, hiệu ứng hạt hay thu âm/biên tập file âm thanh thực tế (chỉ cung cấp kiến trúc code và hướng dẫn gắn asset/placeholder trong Unity).
- Nhiều người chơi (Multiplayer/Co-op) hoặc lưu đám mây (Cloud Save).
- Hệ thống nạp đa màn chơi bất đồng bộ (multi-scene additive streaming) và chuỗi cắt cảnh điện ảnh (`Timeline`).
- Đa ngôn ngữ (hiện tập trung hoàn toàn vào tiếng Việt có dấu qua `TMPro`).

## Further Notes

- Dự án được chia thành 4 giai đoạn triển khai rõ ràng để kiểm duyệt sau mỗi giai đoạn:
  - **Phase 1**: Nền tảng Core (`EventBus`, `GameManager`, `AudioManager`, `SaveSystem`), `Player Controller` (`FirstPersonController`, `HeadBob`, `FlashlightController`, Input seam) và nền tảng test suite `dotnet test`.
  - **Phase 2**: Hệ thống Tương tác (`IInteractable`, `InteractionDetector`, `DoorInteractable`, `NoteInteractable`, `ItemPickup`, `InspectableInteractable`), `InventoryManager`, `ItemData`/`NoteData` và `InspectionSystem` (URP Overlay Camera).
  - **Phase 3**: Modular Puzzle Framework (`BasePuzzle`, `PadlockPuzzle`, `FuseBoxPuzzle`) tích hợp đầy đủ với `Inventory`, `Door`, `FlickeringLight` và auto-save.
  - **Phase 4**: Horror Director (`ScareTrigger`, `FlickeringLight`, `GhostEventController`), hệ thống UI (`HUDController`, `NoteUI`, `PauseMenu`) và tài liệu hướng dẫn lắp ráp từng bước **Vertical Slice** trong Unity Editor.
- Sau mỗi giai đoạn hoặc ticket hoàn chỉnh, tuân thủ quy ước tự động commit rõ ràng và `git push` lên `https://github.com/qha1905/cu-xa-1994.git`.
