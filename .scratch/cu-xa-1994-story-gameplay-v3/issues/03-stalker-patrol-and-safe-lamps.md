# Ticket V3-03: Oán Linh Tuần Tra (`StalkerEntity`), Checkpoint Hồi Sinh Mềm & Đèn Dầu An Toàn

Status: ready-for-agent
Blocked by: 02

## Mục tiêu
Đưa mối đe dọa sinh tồn động vào nửa sau **Cư Xá 1994**: sau khi người chơi cắt mạng dây chỉ đỏ (Zone 3B), **Oán Linh Ông Bảy (`StalkerEntity`)** thức tỉnh đi tuần dọc Hành lang & Sân sau; sau khi phá trận đồ Phòng 304 (Zone 5), chuyển sang chế độ **Truy đuổi Cao trào (Final Chase)** cho đến khi người chơi thoát cổng hoặc thả đèn hoa đăng hóa giải. Bổ sung **Đèn dầu an toàn** có thể thắp bằng `item_matches` để đẩy lùi nhẹ Oán Linh.

## Deliverable
- `Assets/_Project/Scripts/Horror/Core/StalkerPatrolLogic.cs` (`ISaveable`): Pure C# FSM gồm 5 trạng thái (`Dormant`, `Patrol`, `Investigate`, `Chase`, `Cooldown`):
  - **Cảm biến thuần toán học**: phát hiện người chơi dựa trên tầm nhìn + khoảng cách (nhân hệ số xa hơn khi đèn pin bật, mở rộng vùng nghe khi người chơi chạy `Shift` hoặc bị `IsGasping`).
  - **Quy tắc khi người chơi đang `Hiding`**: nếu người chơi đã ở trong tủ trước khi bị nhìn thấy, đèn pin **tắt** và không bị `IsGasping` → Stalker đi qua sau thời gian điều tra ngắn; nếu bị thấy lúc chui vào tủ hoặc bật đèn pin trong tủ → phát hiện và bắt.
  - **Vùng an toàn Đèn dầu**: nếu điểm đến nằm trong bán kính của `SafeOilLamp` đang cháy (trừ khi đang `FinalChase` gần sát), Stalker chuyển sang `Cooldown` và đổi hướng waypoint khác.
  - **Chế độ `ActivatePatrol()`, `TriggerFinalChase()`, `Pacify()`**: nối trực tiếp từ `RedThreadBarrier`, `AltarRitualPuzzle` và `LanternRelease`.
- `Assets/_Project/Scripts/Horror/Unity/StalkerEntityController.cs`: di chuyển mượt giữa các điểm `Transform[] patrolWaypoints`, phát âm thanh gõ gậy gỗ & tiếng thở 3D theo khoảng cách, rung nhẹ camera / tim đập khi ở gần; khi bắt được người chơi sẽ phát `PlayerCaughtByStalkerEvent`, chạy hoạt ảnh hù dọa ngắn `1.2s` rồi dịch chuyển mềm về `RespawnCheckpoint` gần nhất (tắt Stalker sang `Cooldown` `8s` ở waypoint xa nhất, giữ nguyên toàn bộ `Inventory` & `Puzzle` đã giải).
- `Assets/_Project/Scripts/Horror/Unity/RespawnCheckpoint.cs`: vùng `Trigger` ghi nhận điểm hồi sinh an toàn gần nhất của người chơi.
- `Assets/_Project/Scripts/Interaction/Core/SafeOilLampLogic.cs` (`ISaveable`) & `Assets/_Project/Scripts/Interaction/Unity/SafeOilLampInteractable.cs` (`IInteractable`): dùng `item_matches` (không tiêu hao hết hoặc dùng chung hộp diêm) để thắp sáng đèn dầu cố định, bật nguồn sáng ấm + đăng ký bán kính vùng an toàn với `StalkerEntityController`.
- `Tests.Core/Horror/StalkerPatrolLogicTests.cs` & `Tests.Core/Interaction/SafeOilLampLogicTests.cs`.

## Acceptance Criteria
- Oán Linh phản ứng chính xác với đèn pin, tiếng chạy, trạng thái `Hiding` + `HoldBreath`, `IsGasping` và vùng an toàn Đèn dầu.
- Bị bắt không gây kẹt game hay mất đồ; sau `LoadGame()`, Stalker không bao giờ spawn ngay sát mặt người chơi.
- `Pacify()` đưa Stalker về `Dormant` vĩnh viễn và lưu qua `ISaveable`.
- `dotnet test Tests.Core/Tests.Core.csproj` xanh 100%, 0 warnings.
