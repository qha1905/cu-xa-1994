# Ticket E1: Cửa sắt xếp, Dây chỉ đỏ & Đạo cụ động (`Interaction`)

Status: ready-for-agent

## Mục tiêu
Triển khai các tương tác môi trường mới đậm chất cư xá miền Tây: cửa sắt xếp trượt ngang, mạng dây chỉ đỏ chắn ngõ cần kéo cắt, mở rộng quạt trần cho `ScareTrigger`, và bộ đạo cụ động (nến bập bùng, xuồng ba lá lắc nhẹ, TV CRT nhiễu tuyết, vòi nước nhỏ giọt).

## Deliverable
- `Assets/_Project/Scripts/Interaction/Core/SlidingIronGateLogic.cs` (`ISaveable`)
- `Assets/_Project/Scripts/Interaction/Unity/SlidingIronGateInteractable.cs` (`IInteractable`)
- `Assets/_Project/Scripts/Interaction/Core/RedThreadBarrierLogic.cs` (`ISaveable`)
- `Assets/_Project/Scripts/Interaction/Unity/RedThreadBarrierInteractable.cs` (`IInteractable`)
- Cập nhật `Assets/_Project/Scripts/Interaction/Unity/CeilingFanSpinner.cs` (`SetSpeedMultiplier`, `StopAbruptly`)
- `Assets/_Project/Scripts/Interaction/Unity/CandleFlickerLight.cs`
- `Assets/_Project/Scripts/Interaction/Unity/BoatGentleRock.cs`
- `Assets/_Project/Scripts/Interaction/Unity/CrtTvScareProp.cs` (`ISaveable`)
- `Assets/_Project/Scripts/Interaction/Unity/DripWaterAudio.cs`
- `Tests.Core/Interaction/SlidingIronGateLogicTests.cs` & `Tests.Core/Interaction/RedThreadBarrierLogicTests.cs`

## Acceptance Criteria
- Toàn bộ logic khóa/mở/trượt cửa sắt xếp và cắt dây chỉ đỏ thuần C#, hỗ trợ `ISaveable` không soft-lock.
- `dotnet test Tests.Core/Tests.Core.csproj` xanh 100%, 0 warnings.
