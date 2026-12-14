# Ticket E5: Editor Tool `DongThapMapBuilder` & Dựng Scene `DongThap1994_Full.unity`

Status: ready-for-agent

## Mục tiêu
Xây dựng công cụ Editor `Assets/_Project/Scripts/Editor/DongThapMapBuilder.cs` (menu `CuXa1994/Build Dong Thap 1994 Map`) tự động sinh đầy đủ bản đồ 6 Zone liên thông, ScriptableObjects, Materials URP, Modular Props (tách node `Visual`), ánh sáng/Fog/Post-Processing và nối toàn bộ Puzzle/Door/Gate/ScareTrigger/GhostEvent/StatueShift/UI vào scene mới `Assets/_Project/Scenes/DongThap1994_Full.unity` (giữ nguyên `SampleScene.unity`).

## Deliverable
- `Assets/_Project/Scripts/Editor/DongThapMapBuilder.cs` (đồng bộ sang Unity project)
- Scene hoàn chỉnh `Assets/_Project/Scenes/DongThap1994_Full.unity` trong `D:\CuXa1994\CuXa1994-Unity`
- Ảnh chụp kiểm chứng các Zone qua Unity MCP + kiểm thử Play Mode.

## Acceptance Criteria
- Unity biên dịch 0 errors, chạy `DongThapMapBuilder` tạo scene sạch, không chồng lấn/lơ lửng, chơi thông suốt 6 Zone.
