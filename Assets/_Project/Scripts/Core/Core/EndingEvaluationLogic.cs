using HorrorGame.Inventory;

namespace HorrorGame.Core
{
    public enum EndingType
    {
        NormalEnding = 0,
        TrueEnding = 1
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
    /// Pure C# evaluator determining whether the player achieved the Normal Ending
    /// or the True Ending (collecting all 3 Wooden Puppet Witnesses before escaping).
    /// </summary>
    public static class EndingEvaluationLogic
    {
        public const int RequiredWitnesses = 3;

        public static EndingResult Evaluate(InventoryModel inventory)
        {
            int count = 0;
            if (inventory != null)
            {
                if (inventory.HasItem("item_witness_1", 1)) count++;
                if (inventory.HasItem("item_witness_2", 1)) count++;
                if (inventory.HasItem("item_pond_box", 1)) count++;
            }

            if (count >= RequiredWitnesses)
            {
                return new EndingResult(
                    EndingType.TrueEnding,
                    "KẾT THÚC THẬT (TRUE ENDING)",
                    "GIẢI OAN CƯ XÁ 1994",
                    "Cả 3 Chứng Nhân Rối Gỗ đã được đưa ra ánh sáng trước khi rời khỏi khu cư xá.\n"
                    + "Tiếng đờn ca tài tử ma mị trong hành lang lặng bặt, màn sương Đồng Tháp tan dần nhường chỗ cho bình minh trên bến nước.",
                    count,
                    RequiredWitnesses);
            }

            return new EndingResult(
                EndingType.NormalEnding,
                "KẾT THÚC THƯỜNG (NORMAL ENDING)",
                "CHẠY TRỐN TRONG ĐÊM",
                "Bạn đã mở được cổng sắt thoát khỏi khu cư xá 1994 giữa đêm sương.\n"
                + "Thế nhưng những oan khuất dưới ao bèo và sau rặng chuối vẫn còn bị chôn vùi — tiếng gõ cửa sắt dường như vẫn vọng theo sau lưng.",
                count,
                RequiredWitnesses);
        }
    }
}
