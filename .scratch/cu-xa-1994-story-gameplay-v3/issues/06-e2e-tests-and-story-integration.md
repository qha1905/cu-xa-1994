# Ticket V3-06: Kiểm thử E2E 3 Kết Thúc, Save/Load Không Soft-Lock & Cập nhật `GLOSSARY.md`

Status: ready-for-agent
Blocked by: 01, 02, 03, 04, 05

## Mục tiêu
Khóa chất lượng toàn bộ Đợt 3 bằng bộ bài test tích hợp E2E trong `Tests.Core` mô phỏng trọn vẹn 3 kết thúc (`NormalEnding`, `TrueEnding`, `SecretEnding`) cùng các kịch bản Save/Load hiểm hóc, và cập nhật thuật ngữ mới vào `GLOSSARY.md`.

## Deliverable
- `Tests.Core/Integration/StoryGameplayV3EndToEndTests.cs`:
  - **Kịch bản 1 (`SecretEnding` hoàn chỉnh)**: Mở `Padlock` → Cuộc gọi #1 → Cắt dây chỉ đỏ (kích hoạt Stalker) → Cuộc gọi #2 → Lẩn trốn + nín thở né Stalker → Thắp đèn dầu an toàn → Nhặt đủ 3 Chứng Nhân (`item_witness_1`, `item_witness_2`, `item_pond_box`) → Vào Chốt Bảo Vệ lấy `item_room301_key` + `item_paper_lantern` → Mở Phòng 301 giải `ClockPuzzle` (`02:15`) lấy `item_ut_doll` → Cuộc gọi #3 → Giải Phòng 304 (`FinalChase`) → Thả Đèn Hoa Đăng Bến Nước (`Pacify` Stalker) → Giải `FuseBox` → Thoát cổng đạt `SecretEnding`.
  - **Kịch bản 2 (`TrueEnding` vs `NormalEnding`)**: Xác minh chính xác điều kiện phân nhánh khi chưa thả đèn hoa đăng hoặc thiếu Chứng Nhân.
  - **Kịch bản 3 (Save/Load giữa chừng không soft-lock)**: Save khi đang ở trạng thái `Hiding`, đã nghe cuộc gọi #1, đã giải `ClockPuzzle` một nửa, Stalker đang ở `Chase` → Reset toàn bộ → Load → Xác minh người chơi trở về `Exploring` an toàn, không lặp cuộc gọi #1, Stalker không bị kẹt hoặc mất cờ `IsActivated`.
- Cập nhật `GLOSSARY.md` bổ sung các thuật ngữ mới chính thức (ví dụ: **HidingSpot**, **StalkerEntity**, **SafeOilLamp**, **CaseBoard**) nếu dùng xuyên suốt codebase.
- Cập nhật `CHANGELOG.md`, commit tiếng Việt rõ ràng và push lên `main`.

## Acceptance Criteria
- `dotnet test Tests.Core/Tests.Core.csproj` xanh 100% (tất cả test cũ + test mới), `0 Warning(s)`, `0 Error(s)`.
- Unity 6 URP biên dịch sạch không lỗi.
- `GLOSSARY.md` và `CHANGELOG.md` phản ánh chính xác trạng thái mới nhất của dự án.
