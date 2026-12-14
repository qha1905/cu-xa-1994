# Cư Xá 1994

Ngữ cảnh cốt lõi cho game kinh dị tâm lý giải đố góc nhìn thứ nhất **Cư Xá 1994**, lấy bối cảnh khu chung cư cũ / nhà cổ Việt Nam những năm 1990–2000.

## Language

### Điều khiển & Tương tác

**PlayerMode**:
Trạng thái hoạt động hiện tại của người chơi (gồm `Exploring`, `ReadingNote`, `InspectingItem`, `SolvingPuzzle`, `Paused`), đảm bảo tại một thời điểm chỉ có một ngữ cảnh tương tác duy nhất hoạt động.
_Avoid_: PlayerState, ControlMode, InputMode

**Interactable**:
Bất kỳ vật thể nào trong bối cảnh trò chơi mà người chơi có thể trỏ tâm ngắm và tương tác trực tiếp khi đang ở **PlayerMode** `Exploring`.
_Avoid_: Usable, Clickable, Triggerable

**Inspectable**:
Vật thể 3D cho phép người chơi cầm và xoay tự do trước góc nhìn ở **PlayerMode** `InspectingItem` để quan sát manh mối ẩn, có thể đặt trực tiếp ngoài cảnh hoặc mở từ **Inventory**.
_Avoid_: Examinable, RotatableProp, ViewerObject

**FootstepSurface**:
Loại vật liệu bề mặt sàn (`Wood`, `Tile`, `Concrete`, `Carpet`, `Metal`) quyết định bộ âm thanh bước chân phát ra khi người chơi di chuyển.
_Avoid_: FloorTag, GroundMaterial, StepType

### Vật phẩm & Tài liệu

**Item**:
Vật phẩm hữu hình có thể thu thập vào **Inventory** để phục vụ cơ chế gameplay như mở khóa hoặc giải **Puzzle** (ví dụ: chìa khóa, cầu chì, pin đèn pin).
_Avoid_: Prop, Loot, Collectible, Object

**Inventory**:
Hành trang của người chơi chuyên lưu trữ các **Item** sử dụng được, tách biệt hoàn toàn với **CollectedNotes**.
_Avoid_: Bag, Backpack, ItemList

**Note**:
Tài liệu tường thuật trong thế giới game (nhật ký, tờ rơi, bùa chú) mà người chơi đọc ở **PlayerMode** `ReadingNote` và tự động lưu bản sao vào **CollectedNotes**.
_Avoid_: Document, LoreItem, InventoryItem, Paper

**CollectedNotes**:
Bộ sưu tập các **Note** mà người chơi đã từng đọc để có thể mở xem lại bất cứ lúc nào.
_Avoid_: Journal, NoteInventory, DiaryList

### Giải đố & Kinh dị

**Puzzle**:
Thử thách giải đố tương tác mà người chơi xử lý ở **PlayerMode** `SolvingPuzzle`, có hai trạng thái chưa giải hoặc đã giải và mở khóa tiến trình mới khi hoàn thành.
_Avoid_: MiniGame, Riddle, Challenge

**ScareTrigger**:
Vùng kích hoạt sự kiện kinh dị được đặt trong không gian trò chơi nhằm tạo ra phản ứng đột ngột (âm thanh, ánh sáng, cửa đóng sầm, **GhostEvent**), thường chỉ kích hoạt một lần duy nhất.
_Avoid_: JumpscareBox, HorrorZone, EventBox

**GhostEvent**:
Sự kiện xuất hiện bóng ma điều khiển bằng máy trạng thái (`Dormant`, `Appearing`, `Active`, `Vanishing`), hỗ trợ hai kịch bản `FlashAppear` (chớp nhoáng) và `PeekAndVanish` (biến mất khi người chơi quay lại nhìn thẳng).
_Avoid_: GhostAI, EnemyAgent, MonsterScript

**HidingSpot**:
Điểm lẩn trốn tương tác (`HidingSpotInteractable`) đưa người chơi vào **PlayerMode** `Hiding`, giới hạn góc nhìn hé qua khe tủ và kết hợp với `BreathModel` (nín thở bằng `Space`) để tránh **StalkerEntity**.
_Avoid_: Locker, HideBox, StealthZone

**StalkerEntity**:
Thực thể Oán Linh tuần tra chủ động (`StalkerEntityController` / `StalkerPatrolLogic`) với 5 trạng thái (`Dormant`, `Patrol`, `Investigate`, `Chase`, `Cooldown`), phản ứng theo ánh sáng đèn pin, tiếng chạy, nín thở và vùng đẩy lùi của **SafeOilLamp**.
_Avoid_: EnemyBoss, HunterAI, MonsterFollow

**SafeOilLamp**:
Đèn dầu an toàn thắp bằng diêm (`SafeOilLampInteractable`), tạo vùng sáng ấm đẩy lùi nhẹ **StalkerEntity** khỏi khu vực xung quanh và lưu trạng thái qua `ISaveable`.
_Avoid_: CheckpointLamp, Bonfire, TorchSpot

**RotaryPhone**:
Điện thoại bàn quay số 1994 (`RotaryPhoneInteractable`) đổ chuông 3D theo mốc cốt truyện và phát thoại kèm phụ đề `Subtitle`, lưu danh sách cuộc gọi đã nghe để không lặp lại sau Save/Load.
_Avoid_: TelephoneProp, RingingAudio

**LanternRelease**:
Nghi lễ thả Đèn Hoa Đăng tại Bến Nước (`LanternReleaseInteractable`) dùng Búp bê Bé Út, Đèn hoa đăng giấy và Diêm để hóa giải **StalkerEntity** và mở khóa Kết thúc Ẩn (`SecretEnding`).
_Avoid_: BoatRitual, WaterTrigger

**CaseBoard**:
Bảng Hồ Sơ điều tra (tab thứ 3 trong túi đồ `Tab`, `CaseBoardLogic`) tự động tổng hợp tiểu sử 5 nhân vật, mật mã đã tìm thấy và tiến độ 3 Chứng Nhân Rối Gỗ từ `EventBus`.
_Avoid_: QuestLog, Codex, Encyclopedia

### Phạm vi triển khai

**Vertical Slice**:
Một không gian chơi mẫu hoàn chỉnh (phòng và hành lang) kết nối đầy đủ toàn bộ hệ thống cốt lõi để kiểm chứng trọn vẹn trải nghiệm game từ đầu đến cuối.
_Avoid_: Demo, Prototype, Sandbox
