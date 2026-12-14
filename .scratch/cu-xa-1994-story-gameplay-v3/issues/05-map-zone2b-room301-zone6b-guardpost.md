# Ticket V3-05: Mở rộng `DongThapMapBuilder.cs` — Phòng 301 (Zone 2B), Chốt Bảo Vệ (Zone 6B) & Tích hợp Scene

Status: ready-for-agent
Blocked by: 01, 02, 03, 04

## Mục tiêu
Mở rộng trực tiếp công cụ dựng bản đồ `Assets/_Project/Scripts/Editor/DongThapMapBuilder.cs` để tái tạo `DongThap1994_Full.unity` với **2 khu vực mới (Zone 2B & Zone 6B)** cùng toàn bộ hệ thống cốt truyện & lối chơi Đợt 3 đã hoàn thiện từ V3-01 → V3-04.

## Deliverable
- **Zone 2B — Phòng 301 (Căn hộ Bà Tư)** (nối từ phía đối diện Hành lang Zone 2 qua cửa khóa `Door_Z2_ToRoom301` yêu cầu `item_room301_key`):
  - Kiến trúc tường xanh rêu dán báo cũ, sàn gạch bông, ghế gỗ, bàn nhỏ, **Tủ quần áo trốn (`HidingSpot_Z2B_Wardrobe`)**, **Lỗ nhìn trộm từ hành lang (`Peephole_Z2_Room301`)** kèm cảnh bóng Bà Tư thoáng hiện lần đầu.
  - **Đồng hồ quả lắc (`ClockPuzzle_Z2B`)** đáp án `02:15`; giải xong bật hộc chứa `Pickup_Z2B_UtDoll` (`item_ut_doll`, bật `Inspect-Before-Pickup`) và `Note_Z2B_MrsTuLetter`.
- **Zone 6B — Chốt Bảo Vệ Chú Sáu** (nối liền sảnh Bãi Giữ Xe Zone 6):
  - Quầy trực gỗ, bảng treo chìa khóa, đèn bàn vàng ấm, **Sổ Trực Đêm 1994 (`Note_Z6B_GuardLog`)**, **Chìa khóa Phòng 301 (`Pickup_Z6B_Room301Key`)** và **Đèn Hoa Đăng giấy (`Pickup_Z6B_PaperLantern`, bật `Inspect-Before-Pickup`)**.
- **Tích hợp Đạo cụ & Hệ thống Đợt 3 trên toàn bản đồ**:
  - Tạo 3 prefab 3D mới trong `Assets/_Project/Prefabs/DongThap/Items/`: `Prefab_DT_Room301Key`, `Prefab_DT_UtDoll` (búp bê vải áo bà ba), `Prefab_DT_PaperLantern` (đèn hoa đăng hoa sen).
  - Đặt **Điện thoại bàn quay số 1994** (`RotaryPhone_Z1B` tại Phòng khách, `RotaryPhone_Z2` tại Hành lang) nối 3 cuộc gọi theo đúng mốc trong [docs/story-design.md](../../../docs/story-design.md).
  - Đặt **3 Tủ/Góc trốn (`HidingSpot`)**: Phòng ngủ 302 (`HidingSpot_Z1A_Wardrobe`), Phòng 301 (`HidingSpot_Z2B_Wardrobe`), Chòi kho (`HidingSpot_Z4C_Shed`).
  - Đặt **3 Đèn dầu vùng an toàn (`SafeOilLamp`)**: Hành lang Zone 2, Sân gạch tàu Zone 4A, Vườn chuối Zone 4B.
  - Đặt **Điểm Thả Đèn Hoa Đăng (`LanternRelease_Z4A_Pier`)** tại đầu cầu gỗ Bến Nước Zone 4A.
  - Đặt **Oán Linh Ông Bảy (`Stalker_OngBay`)** với mạng waypoint tuần tra liên thông Zone 2 ↔ Zone 3 ↔ Zone 4A ↔ Zone 6, nối `RedThreadBarrier.OnCut → ActivatePatrol()`, `AltarRitualPuzzle.OnPuzzleSolved → TriggerFinalChase()`, `LanternRelease.OnReleased → Pacify()`, cùng 4 `RespawnCheckpoint`.
  - Cập nhật toàn văn tiếng Việt các `NoteData` mới (`Note_Z6B_GuardLog`, `Note_Z2B_MrsTuLetter`, `Note_Z3A_RitualLedger`) và gắn `NarrativeTrigger` cho 6 mốc độc thoại nội tâm + `SubtitleHUDView` lên Canvas HUD.

## Acceptance Criteria
- Chạy menu dựng scene trong Unity Editor tạo `DongThap1994_Full.unity` với **0 Error, 0 Missing Reference**.
- Không có vật thể nào xuyên tường/kẹt cửa; người chơi có thể đi trọn 3 nhánh kết thúc (`Normal`, `True`, `Secret`) ngay trong Play Mode.
- Kiểm tra trực quan bằng ảnh chụp Unity MCP cho Zone 2B (Phòng 301), Zone 6B (Chốt Bảo Vệ), Bến Nước thả hoa đăng và giao diện Tab `HỒ SƠ`.
