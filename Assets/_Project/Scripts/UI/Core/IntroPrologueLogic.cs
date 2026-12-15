using System.Collections.Generic;
using HorrorGame.Core;

namespace HorrorGame.UI
{
    public readonly struct IntroSlide
    {
        public string Header { get; }
        public string Body { get; }
        public float DurationSeconds { get; }

        public IntroSlide(string header, string body, float durationSeconds)
        {
            Header = header ?? string.Empty;
            Body = body ?? string.Empty;
            DurationSeconds = durationSeconds > 0.5f ? durationSeconds : 4.5f;
        }
    }

    /// <summary>
    /// Pure C# logic for the opening Prologue sequence introducing Hải, Bé Út,
    /// Cư Xá Bến Sen (Đồng Tháp), and the 1994 -> 1999 mystery.
    /// Runs once on a new game and persists completion via ISaveable.
    /// </summary>
    public sealed class IntroPrologueLogic : ISaveable
    {
        private readonly IReadOnlyList<IntroSlide> _slides;
        private float _elapsedInSlide;

        public string UniqueId { get; }
        public int CurrentIndex { get; private set; }
        public bool IsActive { get; private set; }
        public bool IsCompleted { get; private set; }

        public IntroSlide CurrentSlide =>
            _slides != null && CurrentIndex >= 0 && CurrentIndex < _slides.Count
                ? _slides[CurrentIndex]
                : default;

        public IntroPrologueLogic(string uniqueId = "dt_intro_prologue", IReadOnlyList<IntroSlide> slides = null)
        {
            UniqueId = string.IsNullOrWhiteSpace(uniqueId) ? "dt_intro_prologue" : uniqueId;
            _slides = slides ?? BuildDefaultSlides();
        }

        public static IReadOnlyList<IntroSlide> BuildDefaultSlides()
        {
            return new[]
            {
                new IntroSlide(
                    "ĐỒNG THÁP — CUỐI NĂM 1999",
                    "Khu Cư Xá Bến Sen đã bỏ hoang suốt năm năm sau một đêm mưa rằm tháng Bảy.",
                    4.5f),
                new IntroSlide(
                    "HỒ SƠ: HẢI (26 TUỔI) & BÉ ÚT",
                    "Đúng 02:15 sáng đêm rằm tháng 7 năm 1994, em gái tôi — bé Út — đã biến mất không dấu vết ngay ngoài hành lang Phòng 302.",
                    6.0f),
                new IntroSlide(
                    "LÁ THƯ NẶC DANH TỪ PHÒNG 301",
                    "Ba ngày trước, một lá thư gửi từ hàng xóm cũ kèm chiếc chìa khóa rỉ sét: \"Nếu muốn Út được siêu thoát, hãy quay lại trước nửa đêm.\"",
                    6.0f),
                new IntroSlide(
                    "PHÒNG 302 — ĐÊM NAY",
                    "Tôi trở lại căn phòng cũ này... để tìm xem đêm 1994 năm ấy rốt cuộc đã xảy ra chuyện gì.",
                    4.5f)
            };
        }

        public bool TryStart()
        {
            if (IsCompleted || IsActive || _slides == null || _slides.Count == 0)
            {
                return false;
            }

            IsActive = true;
            CurrentIndex = 0;
            _elapsedInSlide = 0f;
            return true;
        }

        public void Tick(float deltaTime)
        {
            if (!IsActive || IsCompleted || deltaTime <= 0f)
            {
                return;
            }

            _elapsedInSlide += deltaTime;
            if (_elapsedInSlide >= CurrentSlide.DurationSeconds)
            {
                Advance();
            }
        }

        public void Advance()
        {
            if (!IsActive || IsCompleted)
            {
                return;
            }

            _elapsedInSlide = 0f;
            if (CurrentIndex + 1 < _slides.Count)
            {
                CurrentIndex++;
            }
            else
            {
                Complete();
            }
        }

        public void Skip()
        {
            if (!IsCompleted)
            {
                Complete();
            }
        }

        private void Complete()
        {
            IsActive = false;
            IsCompleted = true;
        }

        public string CaptureStateJson()
        {
            return SimpleJson.Serialize(new Dictionary<string, object>
            {
                ["isCompleted"] = IsCompleted
            });
        }

        public void RestoreStateJson(string stateJson)
        {
            Dictionary<string, object> dict = SimpleJson.DeserializeObject(stateJson);
            if (dict == null)
            {
                return;
            }

            if (SimpleJson.GetBool(dict, "isCompleted", false))
            {
                Complete();
            }
        }
    }
}
