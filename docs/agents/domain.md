# Domain Docs

Hướng dẫn cách các engineering skill đọc và sử dụng tài liệu domain của repo khi khám phá codebase.

## Đọc các tài liệu này trước khi khám phá codebase

- **`GLOSSARY.md`** tại repo root, hoặc
- **`GLOSSARY-MAP.md`** tại repo root nếu tồn tại: file này trỏ tới từng `GLOSSARY.md` của mỗi bounded context. Hãy đọc các file liên quan tới chủ đề đang làm.
- **`docs/adr/`**: đọc các ADR liên quan tới khu vực sắp chỉnh sửa. Với repo `multi-context`, kiểm tra thêm `src/<context>/docs/adr/` cho các quyết định riêng từng context.

Nếu các file trên chưa tồn tại, hãy **tiếp tục trong im lặng**. Không báo thiếu; không đề xuất tạo trước. Skill `/domain-modeling` (được gọi qua `/grill-with-docs` và `/improve-codebase-architecture`) sẽ tự tạo dần (lazily) khi thuật ngữ hoặc quyết định kiến trúc thực sự được chốt.

## Cấu trúc thư mục

Repo `single-context` (hiện tại của repo này):

```
/
├── GLOSSARY.md
├── docs/adr/
│   ├── 0001-event-sourced-orders.md
│   └── 0002-postgres-for-write-model.md
└── src/
```

Repo `multi-context` (khi có `GLOSSARY-MAP.md` ở root):

```
/
├── GLOSSARY-MAP.md
├── docs/adr/                          ← quyết định toàn hệ thống
└── src/
    ├── ordering/
    │   ├── GLOSSARY.md
    │   └── docs/adr/                  ← quyết định riêng theo context
    └── billing/
        ├── GLOSSARY.md
        └── docs/adr/
```

## Dùng đúng từ vựng trong glossary

Khi đặt tên cho một khái niệm domain (trong tiêu đề issue, đề xuất refactor, giả thuyết, tên test), hãy dùng đúng thuật ngữ đã định nghĩa trong `GLOSSARY.md`. Không trôi sang các từ đồng nghĩa mà glossary đã tránh dùng.

Nếu khái niệm bạn cần chưa có trong glossary, đó là một tín hiệu: hoặc bạn đang tự nghĩ ra thuật ngữ dự án không dùng (cân nhắc lại), hoặc thực sự đang có khoảng trống trong domain model (ghi chú lại cho `/domain-modeling`).

## Cảnh báo xung đột ADR

Nếu đề xuất của bạn mâu thuẫn với một ADR hiện có, hãy nêu rõ thay vì âm thầm ghi đè:

> _Mâu thuẫn với ADR-0007 (event-sourced orders), nhưng đáng mở lại để xem xét vì…_
