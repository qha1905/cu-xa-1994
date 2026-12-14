using System;
using System.Collections.Generic;
using HorrorGame.Core;
using HorrorGame.Inventory;

namespace HorrorGame.UI
{
    public readonly struct CaseBoardEntry
    {
        public readonly string Title;
        public readonly string Detail;

        public CaseBoardEntry(string title, string detail)
        {
            Title = title ?? string.Empty;
            Detail = detail ?? string.Empty;
        }
    }

    /// <summary>
    /// Pure C# investigation board aggregating character dossiers, discovered passcodes,
    /// and witness/lantern progress from EventBus milestones.
    /// </summary>
    public sealed class CaseBoardLogic : IDisposable
    {
        private readonly EventBus _eventBus;
        private readonly HashSet<string> _readNotes = new HashSet<string>();
        private readonly HashSet<string> _ownedItems = new HashSet<string>();
        private readonly HashSet<string> _solvedPuzzles = new HashSet<string>();
        private bool _lanternReleased;

        public CaseBoardLogic(EventBus eventBus = null)
        {
            _eventBus = eventBus;
            if (_eventBus != null)
            {
                _eventBus.Subscribe<NoteCollectedEvent>(OnNoteCollected);
                _eventBus.Subscribe<InventoryChangedEvent>(OnInventoryChanged);
                _eventBus.Subscribe<PuzzleSolvedEvent>(OnPuzzleSolved);
                _eventBus.Subscribe<LanternReleasedEvent>(OnLanternReleased);
            }
        }

        public void Dispose()
        {
            if (_eventBus != null)
            {
                _eventBus.Unsubscribe<NoteCollectedEvent>(OnNoteCollected);
                _eventBus.Unsubscribe<InventoryChangedEvent>(OnInventoryChanged);
                _eventBus.Unsubscribe<PuzzleSolvedEvent>(OnPuzzleSolved);
                _eventBus.Unsubscribe<LanternReleasedEvent>(OnLanternReleased);
            }
        }

        public IReadOnlyList<CaseBoardEntry> BuildEntries()
        {
            List<CaseBoardEntry> list = new List<CaseBoardEntry>();

            int witnesses = (_ownedItems.Contains("item_witness_1") ? 1 : 0)
                          + (_ownedItems.Contains("item_witness_2") ? 1 : 0)
                          + (_ownedItems.Contains("item_pond_box") ? 1 : 0);

            list.Add(new CaseBoardEntry(
                "Tiến độ Giải Oan",
                $"• Chứng nhân rối gỗ đã thu thập: {witnesses}/3\n"
                + $"• Nghi lễ Đèn Hoa Đăng Bến Nước: {(_lanternReleased ? "Đã thả (Mở Kết thúc Ẩn)" : "Chưa thực hiện")}\n"
                + "• Cần đủ 3 Chứng Nhân để giải oan (True Ending), hoặc kèm Đèn Hoa Đăng để mở Kết thúc Ẩn."));

            list.Add(new CaseBoardEntry(
                "Hải (Phòng 302 — Nhân vật chính)",
                "Quay lại Cư Xá Bến Sen năm 1999 sau lá thư nặc danh nhắc đến Bé Út. Ký ức đêm rằm tháng 7/1994 vẫn còn bị đứt đoạn."));

            list.Add(new CaseBoardEntry(
                "Bé Út / Linh (Em gái 10 tuổi)",
                _readNotes.Contains("note_dt_mrs_tu_letter") || _ownedItems.Contains("item_ut_doll")
                    ? "Chết oan lúc 02:15 rạng sáng 15/07/1994 trong nghi thức tráo vía của Ông Bảy. Thi thể bị giấu xuống bến nước."
                    : "Mất tích đêm rằm tháng 7/1994 tại bến nước sau cư xá. Có tin đồn em bị dụ vào ngõ chỉ đỏ."));

            list.Add(new CaseBoardEntry(
                "Ông Bảy Thầy (Phòng 304)",
                _readNotes.Contains("note_dt_kitchen") || _readNotes.Contains("note_dt_ritual")
                    ? "Nghệ nhân rối gỗ lập Phòng Thờ Cấm 304 để tráo vía hồi sinh con gái, giấu 3 Chứng Nhân quanh Bếp, Chuồng gà, Ao bèo."
                    : "Chủ đất cũ tạc rối gỗ sơn mài ở Phòng 304, tử vong bí ẩn ngay tại hành lang năm 1994."));

            list.Add(new CaseBoardEntry(
                "Bà Tư (Phòng 301)",
                _readNotes.Contains("note_dt_mrs_tu_letter")
                    ? "Để lại bức thư cuối cùng giấu trong hộc đồng hồ quả lắc (02:15) cùng búp bê của Bé Út để mong có người giải oan."
                    : "Hàng xóm Phòng 301 từng chứng kiến sự thật đêm 1994 và rải lại nhiều mảnh giấy manh mối quanh cư xá."));

            list.Add(new CaseBoardEntry(
                "Chú Sáu Bảo Vệ (Chốt 6B)",
                _readNotes.Contains("note_dt_guard_log")
                    ? "Người trực đêm 15/07/1994 ghi lại tiếng đập cửa lúc 02:15, giữ chìa Phòng 301 và Đèn hoa đăng giấy tại Chốt Bảo Vệ."
                    : "Bảo vệ cũ của khu cư xá Thủy Lợi. Chốt trực ở Bãi Giữ Xe vẫn còn khóa kín."));

            string codes = "• Mật mã cửa Phòng 302: " + (_solvedPuzzles.Contains("dt_padlock_z1") ? "1994 (Đã mở)" : "Khắc dưới đáy tượng gỗ") + "\n"
                         + "• Mật mã hòm Chòi Kho: " + (_solvedPuzzles.Contains("dt_padlock_z4c_shed") ? "7429 (Đã mở)" : (_readNotes.Contains("note_dt_calendar_clue") ? "74__" : "??") + " + " + (_readNotes.Contains("note_dt_coop_clue") ? "__29" : "??")) + "\n"
                         + "• Giờ Đồng hồ Phòng 301: " + (_solvedPuzzles.Contains("dt_clock_z2b") ? "02:15 (Đã mở)" : (_readNotes.Contains("note_dt_guard_log") ? "02:15" : "Chưa rõ"));
            list.Add(new CaseBoardEntry("Mật mã & Mốc thời gian", codes));

            return list;
        }

        private void OnNoteCollected(NoteCollectedEvent evt)
        {
            if (!string.IsNullOrEmpty(evt.NoteId))
            {
                _readNotes.Add(evt.NoteId);
            }
        }

        private void OnInventoryChanged(InventoryChangedEvent evt)
        {
            if (!string.IsNullOrEmpty(evt.ItemId) && evt.NewCount > 0)
            {
                _ownedItems.Add(evt.ItemId);
            }
        }

        private void OnPuzzleSolved(PuzzleSolvedEvent evt)
        {
            if (!string.IsNullOrEmpty(evt.PuzzleId))
            {
                _solvedPuzzles.Add(evt.PuzzleId);
            }
        }

        private void OnLanternReleased(LanternReleasedEvent evt)
        {
            _lanternReleased = true;
        }
    }
}
