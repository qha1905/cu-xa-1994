using HorrorGame.Inventory;

namespace HorrorGame.Core
{
    public enum EndingType
    {
        NormalEnding = 0,
        TrueEnding = 1,
        SecretEnding = 2
    }

    public readonly struct EndingResult
    {
        public readonly EndingType Type;
        public readonly string BadgeText;
        public readonly string Title;
        public readonly string Description;
        public readonly int WitnessesFound;
        public readonly int WitnessesTotal;

        public EndingResult(
            EndingType type,
            string badgeText,
            string title,
            string description,
            int witnessesFound,
            int witnessesTotal)
        {
            Type = type;
            BadgeText = badgeText;
            Title = title;
            Description = description;
            WitnessesFound = witnessesFound;
            WitnessesTotal = witnessesTotal;
        }
    }

    /// <summary>
    /// Pure C# evaluator determining Normal Ending, True Ending (3/3 Witnesses),
    /// or Secret Ending (3/3 Witnesses + Canal Lantern Release).
    /// </summary>
    public static class EndingEvaluationLogic
    {
        public const int RequiredWitnesses = 3;

        public static EndingResult Evaluate(InventoryModel inventory, bool isLanternReleased = false)
        {
            int count = 0;
            if (inventory != null)
            {
                if (inventory.HasItem("item_witness_1", 1)) count++;
                if (inventory.HasItem("item_witness_2", 1)) count++;
                if (inventory.HasItem("item_pond_box", 1)) count++;
            }

            if (count >= RequiredWitnesses && isLanternReleased)
            {
                return new EndingResult(
                    EndingType.SecretEnding,
                    "KẾT THÚC ẨN (SECRET ENDING)",
                    "BẾN SEN ĐÓN EM VỀ",
                    "Đèn hoa đăng mang theo búp bê vải của Bé Út trôi êm ra giữa đầm sen Đồng Tháp. Cả 3 Chứng Nhân Rối Gỗ nứt vỡ trong ánh bình minh, hóa giải hoàn toàn oán khí của Ông Bảy.\n"
                    + "Ngoài bến nước, bóng dáng Bé Út mỉm cười vẫy tay chào Hải lần cuối rồi tan vào nắng sớm ấm áp — lời nguyền Cư Xá Bến Sen khép lại mãi mãi.",
                    count,
                    RequiredWitnesses);
            }

            if (count >= RequiredWitnesses)
            {
                return new EndingResult(
                    EndingType.TrueEnding,
                    "KẾT THÚC THẬT (TRUE ENDING)",
                    "GIẢI OAN CƯ XÁ 1994",
                    "Khi cổng sắt mở ra, trời vừa hửng sáng trên con rạch Đồng Tháp. Sương mù tan dần; ba con rối gỗ giữ vía nứt vỡ, giải phóng linh hồn bé Út khỏi lời nguyền 5 năm.\n"
                    + "Ngoài bến nước, chiếc xuồng ba lá nhẹ trôi ra giữa đầm sen; bóng dáng em gái ngoái lại vẫy tay lần cuối rồi tan vào nắng sớm. Hải đối diện được với lỗi lầm năm 1994 và rời khỏi khu cư xá trong thanh thản.",
                    count,
                    RequiredWitnesses);
            }

            return new EndingResult(
                EndingType.NormalEnding,
                "KẾT THÚC THƯỜNG (NORMAL ENDING)",
                "CHẠY TRỐN TRONG ĐÊM",
                "Hải kéo mở cổng sắt lao ra khỏi khu cư xá trong cơn hoảng loạn mà bỏ lại những mảnh chứng nhân bị chôn giấu.\n"
                + "Phía sau tiếng côn trùng đêm Đồng Tháp, ánh đèn thờ đỏ từ Phòng 304 vẫn lập lòe không tắt, và giọng radio rè vẫn vọng theo câu chuyện về bóng áo dài trắng ngoài bến nước — lời nguyền năm 1994 vẫn chưa bao giờ kết thúc.",
                count,
                RequiredWitnesses);
        }
    }
}
