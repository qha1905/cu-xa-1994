# Issue tracker: Local Markdown

Issues và specs cho repo này được lưu dưới dạng các file markdown trong `.scratch/`.

## Quy ước

- Mỗi feature một thư mục: `.scratch/<feature-slug>/`
- File spec đặt tại `.scratch/<feature-slug>/spec.md`
- Các issue triển khai tách riêng mỗi ticket một file tại `.scratch/<feature-slug>/issues/<NN>-<slug>.md`, đánh số từ `01`, tuyệt đối không gộp chung vào một file tickets duy nhất
- Trạng thái triage được ghi bằng dòng `Status:` gần đầu mỗi file issue (xem `triage-labels.md` để lấy đúng chuỗi nhãn)
- Bình luận và lịch sử trao đổi nối thêm vào cuối file dưới heading `## Comments`

## Khi một skill yêu cầu "publish to the issue tracker"

Tạo file mới dưới `.scratch/<feature-slug>/` (tự tạo thư mục nếu chưa có).

## Khi một skill yêu cầu "fetch the relevant ticket"

Đọc file tại đường dẫn được tham chiếu. Người dùng thường sẽ truyền trực tiếp đường dẫn hoặc số thứ tự issue.

## Thao tác Wayfinding

Dùng bởi `/wayfinder`. **Map** là một file chính, đi kèm mỗi **child ticket** là một file riêng.

- **Map**: `.scratch/<effort>/map.md` (chứa Notes / Decisions-so-far / Fog).
- **Child ticket**: `.scratch/<effort>/issues/NN-<slug>.md`, đánh số từ `01`, phần body ghi câu hỏi cần giải quyết. Dòng `Type:` ghi loại ticket (`research`/`prototype`/`grilling`/`task`); dòng `Status:` ghi `claimed`/`resolved`.
- **Blocking**: dòng `Blocked by: NN, NN` gần đầu file. Một ticket được coi là unblocked khi mọi file liệt kê ở đây đều đã có `Status: resolved`.
- **Frontier**: quét `.scratch/<effort>/issues/` tìm các file đang mở, unblocked và chưa được claim; ưu tiên số nhỏ nhất trước.
- **Claim**: đặt `Status: claimed` và lưu lại trước khi bắt đầu làm việc.
- **Resolve**: nối câu trả lời dưới heading `## Answer`, đặt `Status: resolved`, sau đó thêm một context pointer (tóm tắt ngắn + link) dưới heading `## Decisions so far` trong `map.md`.
