# Tách Pure C# Core Logic khỏi MonoBehaviour Adapters

Vì repo được phát triển theo quy trình TDD trên môi trường có `.NET SDK` nhưng không phải lúc nào cũng mở Unity Editor, toàn bộ logic nghiệp vụ thuần (state machines, stamina, pin đèn pin, inventory, khóa cửa, logic giải đố, event bus, save serialization) sẽ được viết bằng Pure C# không phụ thuộc `UnityEngine`, đặt cùng cây `Assets/_Project/Scripts/` với các `MonoBehaviour` adapter mỏng. Một project test `Tests.Core/` đặt ngoài `Assets/` sẽ chạy `dotnet test` trực tiếp trên lớp Pure C# này mà không ảnh hưởng đến quá trình import của Unity.

## Considered Options

- **Viết toàn bộ logic trực tiếp trong `MonoBehaviour` + dùng Unity Test Framework**: quen thuộc với Unity, nhưng bắt buộc phải mở Unity Editor để chạy test và dễ trộn lẫn logic với physics/UI.
- **Đóng gói Core thành DLL biên dịch sẵn**: làm phức tạp quy trình chỉnh sửa script trong Unity và khó debug trực tiếp trong Editor.

## Consequences

- Mọi hệ thống cốt lõi đều phải thiết kế seam rõ ràng (như `IPlayerInput`, `IAudioService`, `ISaveStorage`) thay vì gọi static API của Unity trực tiếp bên trong logic.
- Khi sao chép `Assets/_Project/` vào dự án Unity URP (2022.3 LTS / Unity 6 LTS), code biên dịch sạch mà không cần phụ thuộc ngoài.
