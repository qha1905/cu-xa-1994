# Dùng Typed C# EventBus kết hợp UnityEvent cục bộ trong Scene

Để giữ kiến trúc Event-Driven nhưng tránh phình to số lượng asset và vẫn kiểm thử được ngoài Unity Editor, giao tiếp giữa các hệ thống cốt lõi (Player, Inventory, Puzzles, Horror, Audio, UI, GameManager) sẽ đi qua một `EventBus` thuần C# kiểu tĩnh (strongly-typed struct/class events). Các điểm cần designer kéo thả trực tiếp trong Unity Inspector như `ScareTrigger` và `BasePuzzle.OnPuzzleSolved` sẽ dùng `UnityEvent` cục bộ.

## Considered Options

- **ScriptableObject Event Channels toàn dự án**: hỗ trợ kéo thả hoàn toàn trong Inspector nhưng tạo nhiều asset boilerplate, khó theo dõi luồng gọi bằng IDE và phụ thuộc `UnityEngine.ScriptableObject` nên khó test bằng `dotnet test`.
- **Chỉ dùng C# `event Action` cục bộ trên từng component**: buộc các hệ thống phải giữ reference trực tiếp tới nhau, làm tăng coupling.

## Consequences

- Mọi sự kiện liên-hệ thống đều có kiểu dữ liệu rõ ràng, dễ tìm tất cả publisher/subscriber bằng IDE và test độc lập được.
- Designer vẫn có thể ghép chuỗi sự kiện kinh dị (đóng cửa, tắt đèn, phát âm thanh, hiện bóng ma) trực quan ngay trong Unity Scene thông qua `UnityEvent`.
