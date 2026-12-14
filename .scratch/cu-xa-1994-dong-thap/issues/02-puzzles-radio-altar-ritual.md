# Ticket E2: Giải đố Dò sóng Radio & Nghi lễ Phòng Thờ Cấm (`Puzzles`)

Status: ready-for-agent

## Mục tiêu
Bổ sung 2 cơ chế **Puzzle** kế thừa `BasePuzzle` theo `ADR-0001` & `ADR-0002`:
1. `RadioTunerPuzzle`: lắp băng cassette (tùy chọn) và dò đúng tần số đài radio cũ để nghe manh mối cải lương/mật mã.
2. `AltarRitualPuzzle`: kết hợp đặt đủ lễ vật lên mâm đồng (Nhang, Chén nước, Lá bùa) và xoay 4 tượng rối gỗ về đúng hướng để giải phong ấn Phòng Thờ Cấm.

## Deliverable
- `Assets/_Project/Scripts/Puzzles/Core/RadioTunerLogic.cs` (`ISaveable`)
- `Assets/_Project/Scripts/Puzzles/Unity/RadioTunerPuzzle.cs` (`BasePuzzle`)
- `Assets/_Project/Scripts/Puzzles/Core/AltarRitualLogic.cs` (`ISaveable`)
- `Assets/_Project/Scripts/Puzzles/Unity/AltarRitualPuzzle.cs` (`BasePuzzle`)
- `Tests.Core/Puzzles/RadioTunerLogicTests.cs` & `Tests.Core/Puzzles/AltarRitualLogicTests.cs`

## Acceptance Criteria
- Cả hai puzzle phát `PuzzleSolvedEvent` kích hoạt auto-save, giữ nguyên tiến độ dang dở khi thoát hoặc Save/Load.
- `dotnet test Tests.Core/Tests.Core.csproj` xanh 100%.
