# Ticket E3: Hình nhân Rối gỗ Tự Dịch chuyển, Chuyển Khí quyển Vùng & Kiểm thử E2E 6 Zone (`Horror`)

Status: ready-for-agent

## Mục tiêu
1. Triển khai `StatueShiftLogic` (Pure C# + `ISaveable`) và `StatueShiftController` cho hình nhân rối gỗ tự đổi tư thế/xoay đầu khi người chơi quay lưng đi.
2. Triển khai `ZoneAtmosphereTrigger` nội suy mượt Fog + crossfade Ambient Audio giữa khu vực trong nhà và ngoài trời sân gạch tàu/bến nước Đồng Tháp.
3. Viết `DongThapEndToEndTests` kiểm chứng toàn hành trình 6 Zone cùng nhiều chu kỳ Save → Reset → Load không soft-lock.

## Deliverable
- `Assets/_Project/Scripts/Horror/Core/StatueShiftLogic.cs`
- `Assets/_Project/Scripts/Horror/Unity/StatueShiftController.cs`
- `Assets/_Project/Scripts/Horror/Unity/ZoneAtmosphereTrigger.cs`
- `Tests.Core/Horror/StatueShiftLogicTests.cs`
- `Tests.Core/Integration/DongThapEndToEndTests.cs`

## Acceptance Criteria
- `StatueShiftLogic` đảm bảo chỉ đổi pose khi `!isPlayerLooking && isPlayerInRange` sau khi hết cooldown và lưu `CurrentPoseIndex`.
- `dotnet test Tests.Core/Tests.Core.csproj` xanh 100%.
