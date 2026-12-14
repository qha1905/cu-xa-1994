# Ticket V3-01: Hệ thống Phụ đề Độc thoại (`Subtitle`) & Điện thoại bàn 1994 (`RotaryPhone`)

Status: ready-for-agent

## Mục tiêu
Bổ sung chiều sâu tường thuật chủ động cho **Cư Xá 1994**: hàng đợi phụ đề tiếng Việt cho độc thoại nội tâm của Hải & giọng thoại 3D, vùng kích hoạt độc thoại 1 lần (`NarrativeTrigger`), và **Điện thoại bàn quay số 1994 (`RotaryPhone`)** tự động đổ chuông theo mốc tiến trình cốt truyện trên `EventBus`.

Tham chiếu cốt truyện: [docs/story-design.md](../../../docs/story-design.md) (Mục 6).

## Deliverable
- `Assets/_Project/Scripts/Core/Core/Events/CoreEvents.cs`: thêm `SubtitleRequestedEvent` và `RotaryPhoneRingingEvent`.
- `Assets/_Project/Scripts/UI/Core/SubtitleLogic.cs`: Pure C# quản lý hàng đợi phụ đề (enqueue, tick thời gian, ưu tiên/ghi đè thoại khẩn, auto-clear).
- `Assets/_Project/Scripts/UI/Unity/SubtitleHUDView.cs`: hiển thị phụ đề `TMPro` tiếng Việt có dấu ở đáy màn hình với nền mờ bán trong suốt, tự ẩn khi trống hoặc ở `Paused`.
- `Assets/_Project/Scripts/Interaction/Core/NarrativeTriggerLogic.cs` (`ISaveable`): theo dõi đã kích hoạt một lần.
- `Assets/_Project/Scripts/Interaction/Unity/NarrativeTrigger.cs`: `BoxCollider` (`IsTrigger`), phát `SubtitleRequestedEvent` khi người chơi bước vào (hoặc qua hàm `Trigger()` nối từ `UnityEvent`).
- `Assets/_Project/Scripts/Interaction/Core/RotaryPhoneLogic.cs` (`ISaveable`): máy trạng thái điện thoại (`Idle` → `Ringing` → `PlayingCall` → `Idle`), hỗ trợ danh sách cuộc gọi theo `callIndex` (mỗi cuộc gọi gồm chuỗi dòng phụ đề có độ trễ), chống lặp cuộc gọi đã nghe qua Save/Load.
- `Assets/_Project/Scripts/Interaction/Unity/RotaryPhoneInteractable.cs` (`IInteractable`): phát nhạc chuông điện thoại 3D loop khi `Ringing`, nhấc máy bằng `[E]` phát thoại + bắn `SubtitleRequestedEvent` tuần tự, hỗ trợ gọi `TriggerCall(int callIndex)` từ `ScareTrigger` / `Puzzle` / `EventBus`.
- `Tests.Core/UI/SubtitleLogicTests.cs` & `Tests.Core/Interaction/RotaryPhoneLogicTests.cs`.

## Acceptance Criteria
- Phụ đề chạy tuần tự đúng thời lượng, không rò rỉ hoặc kẹt chữ khi chuyển `PlayerMode`.
- Điện thoại bàn lưu/khôi phục đúng trạng thái cuộc gọi đã nghe qua `ISaveable`; load game không đổ chuông lại cuộc gọi đã nghe.
- `dotnet test Tests.Core/Tests.Core.csproj` xanh 100%, 0 warnings.
