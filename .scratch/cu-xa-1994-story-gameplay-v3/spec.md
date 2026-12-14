# Spec: Cư Xá 1994 — Mở Rộng Cốt Truyện & Lối Chơi Đợt 3 (Bóng Đêm Phòng 301 & Oán Linh Tuần Tra)

Status: ready-for-agent

## Problem Statement

Hiện tại **Cư Xá 1994** đã hoàn thiện hệ thống nền tảng (`Phase 1 → 4b`), bản đồ 6 Zone Đồng Tháp (`Phase E1 → E5`) và Vườn Sau với 3 Chứng Nhân Rối Gỗ + 2 Kết thúc (`Expansion Phase 1 → 5`, `95/95` test `.NET` xanh). Tuy nhiên, trải nghiệm cốt truyện và lối chơi vẫn còn ba khoảng trống lớn để đạt chiều sâu như một tựa game kinh dị tâm lý Việt Nam hoàn chỉnh:

1. **Kể chuyện chủ yếu qua `Note` tĩnh**: Thiếu độc thoại nội tâm theo ngữ cảnh (`Subtitle`), thiếu các cuộc gọi ma mị từ **Điện thoại bàn 1994**, và chưa có hồ sơ tổng hợp manh mối/nhân vật khi bản đồ mở rộng.
2. **Chưa có áp lực sinh tồn động (Active Threat & Stealth)**: Các pha kinh dị hiện tại chủ yếu mang tính kịch bản một lần (`ScareTrigger`, `GhostEvent`, `StatueShift`). Người chơi chưa phải đối mặt với một thực thể **tuần tra / truy đuổi** có phản ứng với đèn pin và tiếng bước chân chạy, cũng chưa có cơ chế **lẩn trốn (Hiding)**, **nín thở (Hold Breath)**, **nhìn trộm qua lỗ khóa (Peephole)** hay **đèn dầu vùng an toàn**.
3. **Mạch bí mật & cao trào cuối chưa mở hết tiềm năng**: **Phòng 301 (Căn hộ Bà Tư)** và **Chốt Bảo Vệ Chú Sáu** chưa mở khóa vào được; cú twist **02:15** cùng **Kết thúc Ẩn (Secret Ending — Thả Đèn Hoa Đăng tại Bến Nước)** chưa có câu đố tương ứng (`ClockPuzzle`, `LanternRelease`).

## Solution

Mở rộng trực tiếp trên kiến trúc hiện có (`ADR-0001` Pure C# Core + thin `MonoBehaviour` adapters, `ADR-0002` Typed `EventBus` + `UnityEvent`, `ISaveable` chống soft-lock, `DongThapMapBuilder.cs`) theo tài liệu cốt truyện [docs/story-design.md](../../docs/story-design.md), bổ sung 6 khối tính năng liên kết chặt chẽ:

1. **Hệ thống Tường thuật Động (`Narrative`)**: `SubtitleLogic` + `SubtitleHUDView` (phụ đề độc thoại & thoại 3D), `NarrativeTrigger` (`ISaveable`), và **Điện thoại bàn quay số 1994** (`RotaryPhoneLogic` + `RotaryPhoneInteractable`) tự đổ chuông theo milestone trên `EventBus`.
2. **Cơ chế Lẩn trốn, Nín thở & Nhìn trộm (`Stealth / Interaction`)**: Bổ sung `PlayerMode.Hiding`, `HidingSpotLogic` + `HidingSpotInteractable` (chui Tủ gỗ / góc Chòi kho, nhìn hé khe tủ), `BreathModel` (phím `Space` nín thở ngắn có hồi phục & trạng thái hụt hơi gây tiếng động), và `PeepholeLogic` + `PeepholeInteractable` (nhìn trộm vào Phòng 301 / Phòng 304).
3. **Oán Linh Tuần Tra & Đèn Dầu Vùng An Toàn (`Horror`)**: `StalkerPatrolLogic` (Pure C# FSM: `Dormant` → `Patrol` → `Investigate` → `Chase` → `Cooldown`) + `StalkerEntityController` phản ứng theo khoảng cách, trạng thái đèn pin bật, tiếng chạy `Shift` và trạng thái đang trốn/nín thở; bắt được người chơi sẽ chạy hù dọa ngắn và **hồi sinh mềm tại Checkpoint** gần nhất (không mất tiến trình). Bổ sung `SafeOilLampInteractable` (dùng `item_matches` thắp đèn dầu tạo vùng đẩy lùi nhẹ Stalker).
4. **Câu đố Mới, Hồ Sơ Điều Tra & 3 Kết Thúc (`Puzzles / Core / UI`)**:
   - `ClockPuzzleLogic` & `ClockPuzzle` (kế thừa `BasePuzzle`): Đồng hồ quả lắc Phòng 301 chỉnh kim giờ/phút về **`02:15`** mở hộc bí mật lấy `item_ut_doll`.
   - `LanternReleaseLogic` & `LanternReleaseInteractable` (`ISaveable`): Nghi lễ thả **Đèn Hoa Đăng** cùng **Búp Bê Vải (`item_ut_doll`)** và **Diêm (`item_matches`)** tại Bến Nước (Zone 4A), làm dịu oán linh (`StalkerPacified`) và mở khóa **Kết thúc Ẩn**.
   - Mở rộng `EndingEvaluationLogic` thành 3 kết thúc: `NormalEnding`, `TrueEnding`, `SecretEnding`.
   - Bổ sung tab **`HỒ SƠ`** (`CaseBoardLogic`) trong `QuickInventoryUI` (phím `Tab`) tổng hợp nhân vật, mật mã đã tìm thấy và tiến độ giải oan.
5. **Mở rộng Bản đồ `DongThapMapBuilder.cs` (Zone 2B & Zone 6B)**: Dựng thêm **Zone 2B — Phòng 301 (Căn hộ Bà Tư)** và **Zone 6B — Chốt Bảo Vệ Chú Sáu**, đặt toàn bộ tủ trốn, lỗ nhìn trộm, điện thoại bàn, đèn dầu an toàn, waypoint tuần tra của Oán Linh, 3 `ItemData` mới (`item_room301_key`, `item_ut_doll`, `item_paper_lantern`) và toàn văn các `NoteData` mới.
6. **Kiểm thử E2E & Lưu/Tải Không Soft-Lock (`Tests.Core`)**: Toàn bộ logic mới phủ unit test & E2E test cho đủ 3 Kết thúc và các kịch bản Save/Load giữa chừng.

---

## Kiến trúc & Ràng buộc Kỹ thuật

### 1. Tuân thủ `ADR-0001` & `ADR-0002`
- Mọi máy trạng thái và logic nghiệp vụ mới viết bằng **Pure C# (C# 9)** trong thư mục `Core/` của từng module (`HorrorGame.Core`, `HorrorGame.Player`, `HorrorGame.Interaction`, `HorrorGame.Horror`, `HorrorGame.Puzzles`, `HorrorGame.UI`), tuyệt đối không dùng `UnityEngine`.
- Mọi sự kiện liên-module mới khai báo dạng `readonly struct` trong `CoreEvents.cs` / `InteractionEvents.cs`:
  - `SubtitleRequestedEvent(string speaker, string text, float durationSeconds)`
  - `RotaryPhoneRingingEvent(string phoneId, int callIndex)`
  - `PlayerHidingChangedEvent(bool isHiding, string hidingSpotId)`
  - `PlayerBreathChangedEvent(float normalizedBreath, bool isHoldingBreath, bool isGasping)`
  - `StalkerStateChangedEvent(StalkerState previousState, StalkerState currentState)`
  - `PlayerCaughtByStalkerEvent(string stalkerId)`
  - `LanternReleasedEvent()`
- Đầu vào mới (`HoldBreath` — `<Keyboard>/space`) phải đi qua seam `IPlayerInput`, cập nhật `HorrorGameInputActions.inputactions`, `UnityInputSystemAdapter` và `FakePlayerInput`.

### 2. Quản lý `PlayerMode`
- Mở rộng enum `PlayerMode` thêm **`Hiding`** (và giữ tương thích ngược với `Exploring`, `ReadingNote`, `InspectingItem`, `SolvingPuzzle`, `Paused`, `ViewingInventory`):
  - Khi ở `Hiding`: khóa di chuyển WASD/Crouch, cho phép xoay nhẹ góc nhìn trong biên độ hẹp (`±25°` ngang, `±15°` dọc), vẫn cho phép **bật/tắt đèn pin `F`** (nhưng bật đèn pin khi Stalker gần sẽ bị lộ!), cho phép nhấn giữ `Space` để nín thở, nhấn `E` để bước ra khỏi chỗ trốn về `Exploring`, nhấn `ESC` để mở `PauseMenu`.
  - Khi `LoadGame()` được gọi, hệ thống tự đẩy người chơi ra khỏi trạng thái `Hiding` về `Exploring` an toàn (không bị kẹt trong collider tủ).

### 3. Quy tắc `ISaveable` chống Soft-Lock
- Các đối tượng mới triển khai `ISaveable` với `UniqueId` ổn định:
  - `RotaryPhoneLogic` (`dt_phone_z1b`, `dt_phone_z2`): lưu danh sách các cuộc gọi đã kích hoạt/đã nghe.
  - `NarrativeTrigger` (`dt_narr_*`): lưu cờ `HasTriggered` để không lặp độc thoại sau Load.
  - `SafeOilLampLogic` (`dt_oil_lamp_*`): lưu trạng thái đã thắp đèn dầu.
  - `ClockPuzzle` (`dt_clock_z2b`): lưu giờ/phút hiện tại + `IsSolved`.
  - `LanternReleaseLogic` (`dt_lantern_z4a`): lưu `IsReleased` (đồng thời nối với `EndingEvaluationLogic` và `ObjectiveTrackerLogic`).
  - `StalkerPatrolLogic` (`dt_stalker_ongbay`): lưu cờ `IsActivated` (sau khi cắt dây chỉ đỏ), `IsFinalChase` (sau khi giải Phòng 304) và `IsPacified` (sau khi thả đèn hoa đăng); khi Load luôn đặt Stalker về waypoint xa người chơi nhất để tránh spawn đè lên người chơi.

### 4. Quy ước ID Vật phẩm, Câu đố & Tài liệu Mới
- **Items mới**:
  - `item_room301_key` — *Chìa khóa Phòng 301* (đặt tại Chốt Bảo Vệ Zone 6B)
  - `item_ut_doll` — *Búp bê vải áo bà ba của Bé Út* (`IsInspectable = true`, trong hộc Đồng hồ quả lắc Zone 2B)
  - `item_paper_lantern` — *Đèn hoa đăng giấy* (`IsInspectable = true`, tại Chốt Bảo Vệ Zone 6B)
- **Notes mới**:
  - `Note_Z6B_GuardLog` — *Sổ Trực Đêm Chú Sáu (15/07/1994)*
  - `Note_Z2B_MrsTuLetter` — *Thư Tuyệt Mệnh của Bà Tư*
  - Cập nhật `Note_Z3A_RitualLedger` theo toàn văn mới trong `docs/story-design.md`.
- **Puzzles / Rituals mới**:
  - `dt_clock_z2b` (`ClockPuzzle`, đáp án `02:15`)
  - `dt_lantern_z4a` (`LanternReleaseInteractable`, yêu cầu `item_ut_doll` + `item_paper_lantern` + `item_matches`)

---

## Danh sách Ticket Triển khai (6 Phase độc lập)

1. [01-narrative-subtitle-rotary-phone.md](issues/01-narrative-subtitle-rotary-phone.md) — Phụ đề độc thoại, `NarrativeTrigger` & Điện thoại bàn 1994.
2. [02-stealth-hiding-hold-breath.md](issues/02-stealth-hiding-hold-breath.md) — `PlayerMode.Hiding`, Tủ trốn, Nín thở (`BreathModel`) & Lỗ nhìn trộm (`Peephole`).
3. [03-stalker-patrol-and-safe-lamps.md](issues/03-stalker-patrol-and-safe-lamps.md) — Oán Linh Tuần Tra (`StalkerPatrolLogic`), Hồi sinh mềm Checkpoint & Đèn dầu an toàn.
4. [04-puzzles-clock-lantern-caseboard.md](issues/04-puzzles-clock-lantern-caseboard.md) — `ClockPuzzle` (`02:15`), `LanternRelease` Bến Nước, 3 Kết thúc & Tab `HỒ SƠ` (`CaseBoard`).
5. [05-map-zone2b-room301-zone6b-guardpost.md](issues/05-map-zone2b-room301-zone6b-guardpost.md) — Mở rộng `DongThapMapBuilder.cs` (Zone 2B Phòng 301, Zone 6B Chốt Bảo Vệ, Props, Stalker waypoints, Notes & Items mới).
6. [06-e2e-tests-and-story-integration.md](issues/06-e2e-tests-and-story-integration.md) — Kiểm thử E2E 3 Kết thúc, Save/Load không soft-lock & cập nhật `GLOSSARY.md`.
