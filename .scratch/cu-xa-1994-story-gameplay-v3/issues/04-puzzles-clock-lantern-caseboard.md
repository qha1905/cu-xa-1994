# Ticket V3-04: Đồng hồ quả lắc (`02:15`), Thả Đèn Hoa Đăng Bến Nước, 3 Kết Thúc & Tab `HỒ SƠ`

Status: ready-for-agent
Blocked by: 01

## Mục tiêu
Hoàn thiện mạch cốt truyện sự thật & Kết thúc Ẩn: câu đố **Đồng hồ quả lắc Phòng 301 (`02:15`)**, **Nghi lễ Thả Đèn Hoa Đăng tại Bến Nước (Zone 4A)**, nâng cấp `EndingEvaluationLogic` & `ObjectiveTrackerLogic` hỗ trợ **3 Kết thúc** (`NormalEnding`, `TrueEnding`, `SecretEnding`), và thêm tab **`HỒ SƠ`** (`CaseBoard`) vào Túi đồ phím `Tab`.

Tham chiếu cốt truyện: [docs/story-design.md](../../../docs/story-design.md) (Mục 4 & 5).

## Deliverable
- `Assets/_Project/Scripts/Puzzles/Core/ClockPuzzleLogic.cs`: Pure C# quản lý kim giờ (`0..11`) và kim phút (`0..55` bước `5` phút), kiểm tra đáp án cấu hình (`02:15`), hỗ trợ lưu/khôi phục JSON.
- `Assets/_Project/Scripts/Puzzles/Unity/ClockPuzzle.cs` (kế thừa `BasePuzzle`): Lerp camera cận cảnh mặt đồng hồ ở `SolvingPuzzle`, xoay kim giờ/phút bằng phím `A/D` (chọn kim) + `W/S` hoặc click/scroll chuột kèm tiếng tích tắc cơ học 3D; giải xong mở hộc bí mật chứa `item_ut_doll` & `Note_Z2B_MrsTuLetter`.
- `Assets/_Project/Scripts/Interaction/Core/LanternReleaseLogic.cs` (`ISaveable`): kiểm tra đủ 3 vật phẩm (`item_ut_doll`, `item_paper_lantern`, `item_matches`), tiêu hao `item_ut_doll` & `item_paper_lantern`, đánh dấu `IsReleased = true`, phát `LanternReleasedEvent`.
- `Assets/_Project/Scripts/Interaction/Unity/LanternReleaseInteractable.cs` (`IInteractable`): đặt tại đầu cầu gỗ Bến Nước (Zone 4A); khi kích hoạt sẽ thả mô hình đèn hoa đăng phát sáng trôi dần ra giữa đầm sen, phát độc thoại cuối của Hải và gọi `Stalker.Pacify()` + dịu ánh sáng sương mù.
- Cập nhật `Assets/_Project/Scripts/Core/Core/EndingEvaluationLogic.cs` & `EndingTrigger.cs`:
  - Thêm `EndingType.SecretEnding` (**KẾT THÚC ẨN — BẾN SEN ĐÓN EM VỀ**) khi `WitnessCount >= 3 && IsLanternReleased`.
  - Giữ nguyên `TrueEnding` (`WitnessCount >= 3 && !IsLanternReleased`) và `NormalEnding` (`WitnessCount < 3`).
- Cập nhật `Assets/_Project/Scripts/Core/Core/ObjectiveTrackerLogic.cs`: theo dõi thêm `item_room301_key`, `dt_clock_z2b`, `item_ut_doll`, `LanternReleasedEvent` để cập nhật gợi ý nhánh Kết thúc Ẩn mượt mà.
- `Assets/_Project/Scripts/UI/Core/CaseBoardLogic.cs` & cập nhật `QuickInventoryLogic.cs` / `QuickInventoryUI.cs`: bổ sung tab thứ 3 **`HỒ SƠ`** hiển thị hồ sơ 5 nhân vật (Hải, Bé Út, Ông Bảy, Bà Tư, Chú Sáu — tự mở khóa chi tiết khi đọc `Note` tương ứng), danh sách mật mã đã khám phá (`1994`, `7429`, `02:15`) và tiến độ 3 Chứng Nhân + Đèn Hoa Đăng.
- `Tests.Core/Puzzles/ClockPuzzleLogicTests.cs`, `Tests.Core/Interaction/LanternReleaseLogicTests.cs`, `Tests.Core/UI/CaseBoardLogicTests.cs`, và cập nhật `Tests.Core/Integration/Phase5ProgressionTests.cs`.

## Acceptance Criteria
- `ClockPuzzle` giải chính xác ở `02:15`, lưu trạng thái dở dang khi bấm `ESC` và qua Save/Load.
- `LanternRelease` không thể kích hoạt khi thiếu 1 trong 3 vật phẩm (báo Toast tiếng Việt rõ ràng đang thiếu món nào), chỉ thả 1 lần duy nhất và mở khóa đúng `SecretEnding`.
- Tab `HỒ SƠ` trong `QuickInventoryUI` hiển thị gọn gàng không tràn chữ, cập nhật tự động theo `EventBus`.
- `dotnet test Tests.Core/Tests.Core.csproj` xanh 100%, 0 warnings.
