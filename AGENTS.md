## Agent skills

### Issue tracker

Issues và specs được lưu dạng Local Markdown trong `.scratch/<feature-slug>/`. Xem `docs/agents/issue-tracker.md`.

### Triage labels

Dùng 5 nhãn triage mặc định (`needs-triage`, `needs-info`, `ready-for-agent`, `ready-for-human`, `wontfix`). Xem `docs/agents/triage-labels.md`.

### Domain docs

Layout `single-context` (`GLOSSARY.md` và `docs/adr/` ở repo root). Xem `docs/agents/domain.md`.

## Git workflow

- Remote mặc định: `https://github.com/qha1905/cu-xa-1994.git` (nhánh `main`).
- Mọi commit message phải viết bằng **tiếng Việt** rõ ràng (giữ nguyên prefix chuẩn như `feat(...)`, `fix(...)`, `docs:`, `chore:` và các tên kỹ thuật/symbol).
- Sau mỗi lần hoàn thành một công việc (một phase, một ticket hoặc đợt cập nhật docs/spec hoàn chỉnh), cập nhật lịch sử vào `CHANGELOG.md`, `git commit` rõ ràng và `git push` lên GitHub.

