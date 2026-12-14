# Ticket V3-02: Cơ chế Lẩn trốn (`Hiding`), Nín thở (`BreathModel`) & Nhìn trộm (`Peephole`)

Status: ready-for-agent
Blocked by: 01

## Mục tiêu
Bổ sung cơ chế sinh tồn lẩn trốn đặc trưng game kinh dị tâm lý: người chơi có thể chui vào **Tủ quần áo gỗ** hoặc **góc Chòi kho** để trốn Oán Linh, giữ phím **`Space`** để **nín thở** giảm tiếng động, và **nhìn trộm qua lỗ khóa / khe cửa** vào Phòng 301 hoặc Phòng 304 trước khi có chìa khóa.

## Deliverable
- `Assets/_Project/Scripts/Core/Core/PlayerMode.cs` & `PlayerModeStateMachine.cs`: thêm `PlayerMode.Hiding` (khóa con trỏ, `Time.timeScale = 1`, cho phép chuyển qua lại `Exploring ↔ Hiding` và `Hiding → Paused`).
- `Assets/_Project/Scripts/Player/Core/IPlayerInput.cs`, `UnityInputSystemAdapter.cs`, `Assets/_Project/Input/HorrorGameInputActions.inputactions`, `Tests.Core/Fakes/FakePlayerInput.cs`: thêm input `HoldBreath` (`<Keyboard>/space`).
- `Assets/_Project/Scripts/Player/Core/BreathModel.cs`: Pure C# quản lý lượng hơi thở `[0..1]`, tiêu hao khi giữ `Space` trong `PlayerMode.Hiding`, phát cờ `IsGasping` (thở hổn hển gây tiếng động mạnh) nếu cạn `0%`, tự hồi khi thả phím, phát `PlayerBreathChangedEvent`.
- `Assets/_Project/Scripts/Interaction/Core/HidingSpotLogic.cs`: Pure C# điều phối vào/ra chỗ trốn, giới hạn góc xoay nhìn hé (`±25°` yaw, `±15°` pitch), kiểm tra điều kiện an toàn và phát `PlayerHidingChangedEvent`.
- `Assets/_Project/Scripts/Interaction/Unity/HidingSpotInteractable.cs` (`IInteractable`): Lerp camera vào điểm nhìn khe tủ, tắt `CharacterController` tạm thời khi ở `Hiding`, cho phép vẫn bật/tắt đèn pin `F`, nhấn `E` để bước ra điểm `exitPoint` an toàn; lắng nghe `SaveSystem`/reset mode để không bao giờ kẹt trong tủ khi `LoadGame()`.
- `Assets/_Project/Scripts/Interaction/Core/PeepholeLogic.cs` & `Assets/_Project/Scripts/Interaction/Unity/PeepholeInteractable.cs` (`IInteractable`): áp sát góc nhìn qua lỗ khóa/khe cửa sắt xếp (`SolvingPuzzle` hoặc `InspectingItem` view tạm), hỗ trợ gắn `UnityEvent OnPeekFirstTime` để dàn dựng cảnh ma thoáng qua bên trong phòng; nhấn `E`/`ESC` để lùi ra.
- Cập nhật `FlashlightModel` & `FirstPersonController`: cho phép bật/tắt đèn pin `F` khi ở `Hiding` (nhưng vẫn khóa di chuyển WASD/Crouch).
- Cập nhật `HUDController`: hiển thị thanh hơi thở mảnh màu trắng-xanh chỉ khi đang ở `Hiding` và đang nín thở hoặc chưa đầy `100%`.
- `Tests.Core/Player/BreathModelTests.cs` & `Tests.Core/Interaction/HidingAndPeepholeTests.cs`.

## Acceptance Criteria
- Vào/ra chỗ trốn mượt mà, không xuyên tường/kẹt collider; `LoadGame()` khi đang trốn khôi phục sạch về `Exploring`.
- Nín thở cạn `0%` kích hoạt trạng thái `IsGasping` (gây tiếng động lớn báo cho Stalker ở Ticket V3-03).
- Nhìn trộm qua khe cửa Phòng 301 kích hoạt đúng sự kiện xem lần đầu và thoát mượt về `Exploring`.
- `dotnet test Tests.Core/Tests.Core.csproj` xanh 100%, 0 warnings.
