# Spec: Cư Xá 1994 — Mở rộng Bối cảnh Miền Tây Đồng Tháp (6 Zone)

Status: ready-for-agent

## Problem Statement

Bản **Vertical Slice** hiện tại chỉ gồm 2 không gian nhỏ (Phòng ngủ + Hành lang) với 2 cơ chế **Puzzle** (`PadlockPuzzle`, `FuseBoxPuzzle`). Để mang lại trải nghiệm kinh dị tâm lý Việt Nam trọn vẹn lấy bối cảnh **thị trấn ven sông miền Tây Nam Bộ — Đồng Tháp thập niên 1990–2000**, trò chơi cần mở rộng thành quần thể 6 khu vực liên thông (Phòng ngủ/Phòng khách 90s → Hành lang Cư xá & Cầu thang → Gian Bếp quê & Ngõ Dây Chỉ Đỏ → Sân Gạch Tàu & Bến Nước Ven Kênh → Phòng Thờ Cấm → Khu Cầu Dao Tổng & Bãi Giữ Xe — Cổng Thoát), kèm các tương tác mới, 2 cơ chế **Puzzle** mới, hành vi kinh dị tượng rối gỗ tự dịch chuyển, chuyển khí quyển trong nhà/ngoài trời và công cụ `DongThapMapBuilder` tự động dựng màn chơi `DongThap1994_Full.unity`.

## Solution

Mở rộng theo đúng `ADR-0001` (Pure C# Core tách khỏi `MonoBehaviour` adapter mỏng, biên dịch & test bằng `dotnet test` qua `Tests.Core.csproj`), `ADR-0002` (Typed C# `EventBus` + `UnityEvent` cục bộ), và ngôn ngữ miền trong `GLOSSARY.md`:
1. **Tương tác & Đạo cụ động (`HorrorGame.Interaction`)**: `SlidingIronGateLogic`/`SlidingIronGateInteractable`, `RedThreadBarrierLogic`/`RedThreadBarrierInteractable`, mở rộng `CeilingFanSpinner` (`SetSpeedMultiplier`, `StopAbruptly`), `CandleFlickerLight`, `BoatGentleRock`, `CrtTvScareProp`, `DripWaterAudio`.
2. **Giải đố mới (`HorrorGame.Puzzles`)**: `RadioTunerLogic`/`RadioTunerPuzzle` và `AltarRitualLogic`/`AltarRitualPuzzle` (kết hợp đặt lễ vật mâm đồng + xoay 4 tượng rối gỗ), kế thừa `BasePuzzle`, tự động lưu qua `PuzzleSolvedEvent`.
3. **Kinh dị & Khí quyển (`HorrorGame.Horror`)**: `StatueShiftLogic`/`StatueShiftController` (rối gỗ tự đổi góc nhìn/pose khi nằm ngoài góc nhìn camera) và `ZoneAtmosphereTrigger` (chuyển Fog + crossfade Ambient trong nhà ↔ ngoài trời ven kênh Đồng Tháp).
4. **Mỹ thuật & Âm thanh Đồng Tháp**: Bộ Texture PBR + Normal Map (gạch caro, gạch tàu rêu, tường xanh ngọc bong tróc, gạch trần bếp, vách tre/gỗ, vải bùa vàng/khăn thờ) và 8 file âm thanh `.wav` miền Tây đêm khuya.
5. **Editor Map Builder**: `Assets/_Project/Scripts/Editor/DongThapMapBuilder.cs` tạo đầy đủ 6 Zone trong `Assets/_Project/Scenes/DongThap1994_Full.unity` (giữ nguyên `SampleScene.unity`), mọi prop tách node con `Visual` để dễ thay mesh `.fbx` về sau.

## Tickets
- `issues/01-interaction-gate-barrier-ambient.md` — Phase E1
- `issues/02-puzzles-radio-altar-ritual.md` — Phase E2
- `issues/03-horror-statue-shift-zone-atmosphere.md` — Phase E3
- `issues/04-art-textures-materials-audio-dong-thap.md` — Phase E4
- `issues/05-editor-dong-thap-map-builder.md` — Phase E5
