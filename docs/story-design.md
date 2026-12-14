# Thiết kế Cốt truyện — **Cư Xá 1994** (Bản Mở Rộng Toàn Diện)

> Tài liệu cốt truyện chuẩn (Narrative Design Document) cho **Cư Xá 1994**, đồng bộ trực tiếp với bản đồ mở rộng **DongThap1994_Full.unity** (Zone 1 → Zone 6 + Vườn Sau + Zone 2B Phòng 301 + Zone 6B Chốt Bảo Vệ), hệ thống **Note** / **Item** / **Inspectable** / **Puzzle**, **Điện thoại bàn 1994**, **Độc thoại nội tâm**, **Oán linh tuần tra** và **3 Kết thúc**.

---

## 1. Bối cảnh & Tiền đề

- **Thời gian**: Một đêm mưa phùn cuối năm **1999**, lần ngược lại thảm kịch xảy ra đúng **02:15 sáng đêm rằm tháng 7 năm 1994**.
- **Địa điểm**: **Khu Cư Xá Thủy Lợi cũ** (người dân quanh vùng gọi là **Cư Xá Bến Sen**), nằm khuất sau một con rạch nhỏ thuộc vùng quê ven sông **Đồng Tháp**. Công trình là khu tập thể cũ xây ghép liền kề với một gian nhà cổ ba gian, bếp quê, sân gạch tàu, bến nước xuồng ba lá, khu vườn sau (vườn chuối, chuồng gà, chòi kho, ao bèo) và chốt bảo vệ cạnh bãi giữ xe.
- **Bầu không khí**: Ẩm thấp đặc trưng miền Tây mùa nước nổi, mùi nhang trầm hòa quyện mùi bùn non sông nước, sương mù dày trên sân gạch tàu và ao bèo, tiếng dế/ếch nhái đan xen tiếng radio AM 1994 rè và tiếng chuông điện thoại bàn réo vang giữa hành lang vắng.

---

## 2. Tuyến Nhân vật & Quan hệ

| Nhân vật | Vai trò & Không gian gắn liền | Bí mật & Động cơ |
| :--- | :--- | :--- |
| **Hải** *(Nhân vật người chơi — 26 tuổi)* | Cựu cư dân **Phòng 302 (Zone 1)**. Quay lại sau 5 năm vì lá thư nặc danh kèm chìa khóa cũ. | Không chỉ vô tình cãi nhau đuổi em ra ngoài — Hải đã *tận mắt thấy* ông Bảy dắt bé Út về phía ngõ chỉ đỏ lúc **02:15**, nhưng vì hoảng sợ đã tự tay gài chốt cửa phòng 302 chui vào trong mùng trốn. Ký ức tội lỗi này bị Hải tự khóa chặt trong tiềm thức. |
| **Bé Út (Linh — 10 tuổi)** | Em gái của Hải. Mất tích đêm rằm tháng 7/1994; gắn liền **Bến Nước (Zone 4A)** & **Con Búp Bê Vải Áo Bà Ba (`item_ut_doll`)**. | Bị ông Bảy chọn làm vật "tráo vía" vì sinh cùng năm với con gái ông. Linh hồn em bị xé giữ qua **3 Chứng Nhân Rối Gỗ** và trận đồ Tứ Tượng tại Phòng 304 suốt 5 năm. |
| **Ông Bảy Thầy** | Chủ đất cũ ở **Phòng Thờ Cấm 304 (Zone 5)** & **Gian Bếp (Zone 3A)**. Nghệ nhân tạc rối gỗ kiêm thầy bùa dân gian. | Sau khi con gái ruột mất năm 1993 vì bạo bệnh, ông sa vào mê tín cực đoan, dựng nghi thức mượn vía giữ hồn. Khi nghi lễ phản tác dụng, chính ông chết ngay hành lang nhưng chấp niệm biến ông thành **Oán Linh Tuần Tra** canh giữ cư xá. |
| **Bà Tư** | Hàng xóm **Phòng 301 (Zone 2B)**. Người đã gửi lá thư nặc danh cho Hải trước lúc lâm chung. | Chứng kiến toàn bộ đêm 1994 qua lỗ nhìn trộm cửa phòng 301. Bà lén cất giữ **Con Búp Bê Vải của Bé Út** trong hộc đồng hồ quả lắc (khóa ở mốc **02:15**), giấu manh mối rải khắp cư xá và chuồng gà trước khi bị buộc phải rời đi. |
| **Chú Sáu Bảo Vệ** | Người trực **Chốt Bảo Vệ Bãi Giữ Xe (Zone 6B)**. | Ghi lại toàn bộ diễn biến cúp điện và tiếng kéo chiếu cói lúc **02:15** vào **Sổ Trực Đêm 1994 (`Note_Z6B_GuardLog`)**, đồng thời cất giữ **Chìa khóa Phòng 301** và **Đèn Hoa Đăng giấy** mà bà Tư nhờ giữ hộ. |

---

## 3. Quá khứ ẩn giấu (Sự thật đêm rằm tháng 7 năm 1994 — 02:15)

1. **Năm 1993**: Con gái duy nhất của ông Bảy Thầy mất vì bạo bệnh. Quá quẫn trí, ông Bảy cải tạo gian thờ Phòng 304 thành **Phòng Thờ Cấm**, tạc **4 Tượng Rối Gỗ lớn (Tứ Tượng)** và **3 Chứng Nhân Rối Gỗ nhỏ** để giữ vía, rồi giăng **mạng dây chỉ đỏ** dọc ngõ bếp nhằm khóa đường ra sông rạch.
2. **Đêm rằm tháng 7/1994 — 01:50**: Mưa lớn làm nhảy cầu dao tổng khu cư xá. Hải (21 tuổi) bực dọc vì công việc và cúp điện đã nặng lời đuổi bé Út ra khỏi phòng 302. Bé Út ôm **con búp bê vải áo bà ba** chạy ra hành lang rồi rơi xuống phía ngõ sau.
3. **Đúng 02:15**: Ông Bảy dụ bé Út vào ngõ chỉ đỏ. Hải mở hé cửa phòng 302 nhìn thấy bóng đèn đỏ hắt ra cùng tiếng khóc nhỏ của em, nhưng nỗi sợ mơ hồ khiến Hải **kéo sập chốt cửa chui vào mùng bịt tai**. Từ bên kia hành lang, **Bà Tư (Phòng 301)** nhìn qua lỗ khóa thấy hết nhưng không kịp ngăn cản; dưới tầng trệt, **Chú Sáu** nghe tiếng kéo lê nặng nề và ghi vội vào sổ trực.
4. **Kết cục đêm 1994**: Nghi lễ phản phệ dữ dội. Bé Út chết oan trong gian thờ; ông Bảy cuống cuồng quấn em trong **chiếu cói hoa đỏ** kéo ra hành lang định đem xuống xuồng ba lá phi tang thì gục chết vì đột quỵ/oán khí. Ban quản lý sợ tai tiếng "đất dữ" đã bưng bít thành vụ tai nạn đuối nước, niêm phong Phòng 304, ngắt cầu dao tổng và bỏ hoang cư xá.
5. **Năm 1999 (Hiện tại)**: Trước khi qua đời vì tuổi già, Bà Tư gửi cho Hải lá thư nặc danh cùng chìa khóa cổng phụ — cho Hải cơ hội duy nhất để **nhìn thẳng vào tội lỗi của mình, tìm đủ 3 Chứng Nhân Rối Gỗ, lấy lại con búp bê vải trong Phòng 301 và thả đèn hoa đăng ngoài bến nước để đón bé Út siêu thoát**.

---

## 4. Diễn biến Cốt truyện theo từng Khu vực (8 Phân khu)

### Hồi 1 — Zone 1A & 1B: Căn hộ 302 (Ký ức bị khóa chặt)
- **Không gian**: Phòng ngủ gạch caro đen-trắng, giường giăng mùng trắng, võng dù, **tủ quần áo gỗ có thể chui trốn (`HidingSpot`)**; Phòng khách quạt trần (`CeilingFanSpinner`), rèm dây nhựa, TV CRT (`CrtTvScareProp`), **điện thoại bàn quay số 1994 (`RotaryPhone_Z1B`)**.
- **Diễn biến**: Cửa sắt xếp khóa sầm sau lưng. Hải đọc **Nhật ký Mẹ (`Note_Z1A_MotherDiary`)**, nhặt **Băng Cassette (`Pickup_Z1B_Cassette`)**, đọc **Tờ lịch 1994 (`Note_Z1B_CalendarClue` — mã `74__`)** và mở `PadlockPuzzle` (`1994`).
- **Sự kiện mới**: Ngay khi mở xong ổ khóa tủ, **Điện thoại bàn 1994 đổ chuông (Cuộc gọi #1)** — nhấc máy vang lên tiếng nhiễu cùng câu hỏi thì thầm: *"Anh Hai... sao hồi nãy anh khóa cửa bỏ Út ngoài hành lang?"*.

### Hồi 2 — Zone 2A: Hành lang Cư Xá & Hiện trường 1994
- **Không gian**: Tường xanh rêu bong tróc, cửa sắt xếp gỉ sét, gạch bông gió, chữ sơn *"BÃI GIỮ XE — đi lối này →"*, chiếu cói hiện trường, **Radio AM (`RadioTunerPuzzle`)**, trang thờ có `Chìa khóa cổng vườn sau (`Pickup_Z2_GardenKey`)`, **Lỗ nhìn trộm cửa Phòng 301 (`Peephole_Z2_Room301`)** và **Đèn dầu hành lang có thể thắp bằng diêm (`SafeOilLamp`)**.
- **Diễn biến**: Nhìn qua lỗ nhìn trộm Phòng 301, Hải thoáng thấy bóng bà Tư ngồi đung đưa trên chiếc ghế gỗ đối diện đồng hồ quả lắc đứng kim ở **02:15** rồi biến mất. Nghe Radio AM kể chuyện ma bóng áo dài trắng bên xuồng ba lá bến nước đêm rằm tháng 7.

### Hồi 3 — Zone 3A & 3B: Gian Bếp Quê & Ngõ Hẹp Dây Chỉ Đỏ
- **Không gian**: Bếp gạch mộc, vách tre, lu nước, chum vại, bàn ăn ánh nến; ngõ hẹp chăng **mạng dây chỉ đỏ (`RedThreadBarrierInteractable`)**.
- **Diễn biến**: Hải tìm **Hộp diêm (`item_matches`)**, **Kéo rỉ sét (`Pickup_Z3_Scissors`)**, **Chứng Nhân #1 — Rối Bếp Cũ (`item_witness_1`)** và **Sổ Nghi Lễ (`Note_Z3A_RitualLedger`)**.
- **Bước ngoặt gameplay**: Ngay sau khi cắt đứt mạng dây chỉ đỏ để mở đường, **Oán Linh Ông Bảy (`StalkerEntity`) bắt đầu thức tỉnh và tuần tra** giữa Hành lang Zone 2 và Sân sau Zone 4 — buộc người chơi tận dụng tắt đèn pin, thắp đèn dầu an toàn, và chui tủ / chòi kho nín thở khi nghe tiếng gõ gậy gỗ & tiếng thở khò khè tiến lại gần.

### Hồi 4 — Zone 4A, 4B, 4C & 4D: Sân Gạch Tàu, Bến Nước & Vườn Sau Đồng Tháp
- **Zone 4A (Sân Gạch Tàu & Bến Nước)**: Thắp hương **Bàn thờ Ông Thiên (`Flame_Z4A_OngThien`)**, đứng đầu cầu gỗ nhìn **xuồng ba lá (`BoatGentleRock`)** và kích hoạt điểm **Thả Đèn Hoa Đăng (`LanternRelease_Z4A_Pier`)** (dành cho Kết thúc Ẩn).
- **Zone 4B (Vườn Chuối & Miếu Thổ Địa)**: 14 bụi chuối, **Bù nhìn xoay đầu (`Prop_Z4B_Scarecrow`)**, **Miếu Thổ Địa (`Flame_Z4B_GardenShrine`)**, bóng ma rặng chuối (`Ghost_Z4B_BananaStalker`).
- **Zone 4C (Chuồng Gà & Chòi Kho)**: Chuồng gà chứa mảnh mã `__29` (`Note_Z4C_CoopClue`) và **Chứng Nhân #2 — Rối Chuồng Gà (`item_witness_2`)** (`Scare_Z4C_CoopPanic`). Chòi kho có **góc tủ trốn (`HidingSpot_Z4C_Shed`)** và hòm khóa `7429` (`Padlock_Z4C_ShedChest`) lấy **Cây móc sắt dài (`item_long_hook`)**.
- **Zone 4D (Ao Bèo)**: Dùng móc sắt tại đầu cầu khỉ vớt **Hộp thiếc dưới ao (`item_pond_box` — Chứng Nhân #3: Rối Đáy Ao)**, kích hoạt `Ghost_Z4D_PondReflection` và độc thoại của Hải: *"Đây là chiếc hộp thiếc đựng tóc và bùa tên của Út... ông ta đã dìm nó xuống đáy ao."*

### Hồi 5 — Zone 6B & Zone 2B *(Nhánh Sự Thật — Mở khóa Kết thúc Ẩn)*
- **Zone 6B (Chốt Bảo Vệ Chú Sáu — cạnh Bãi Giữ Xe Zone 6)**:
  - Hải đọc **Sổ Trực Đêm 1994 (`Note_Z6B_GuardLog`)**, xác nhận thời khắc chính xác **02:15** cùng sự thật Hải đã khóa cửa phòng 302 đêm đó.
  - Nhặt **Chìa khóa Phòng 301 (`item_room301_key`)** và **Đèn Hoa Đăng giấy (`item_paper_lantern`)** trên bàn trực.
- **Zone 2B (Phòng 301 — Căn hộ Bà Tư, mở từ Hành lang Zone 2)**:
  - Không gian dán đầy báo cũ, bản vẽ sơ đồ cư xá, tủ trốn (`HidingSpot_Z2B_Wardrobe`) và **Đồng hồ quả lắc cổ (`ClockPuzzle_Z2B`)**.
  - Hải giải `ClockPuzzle` bằng cách chỉnh kim đồng hồ về đúng **`02:15`** → hộc bí mật bật mở, chứa **Con Búp Bê Vải Áo Bà Ba của Bé Út (`item_ut_doll`)** và **Thư Tuyệt Mệnh của Bà Tư (`Note_Z2B_MrsTuLetter`)**.
  - Ngay khi nhặt búp bê, **Điện thoại bàn hành lang đổ chuông (Cuộc gọi #3)** — giọng bà Tư thì thầm: *"Đem con búp bê với đèn hoa đăng ra bến nước trước khi rời đi... đừng để con nhỏ chờ thêm một mùa nước nổi nào nữa."*

### Hồi 6 — Zone 5 & Zone 6: Phòng Thờ Cấm (Phòng 304) & Cuộc Truy Đuổi Cuối Cùng
- **Zone 5 (Phòng 304)**: Giải **Pháp Đồ Tứ Tượng (`AltarRitualPuzzle`)** bằng 4 hướng xoay (`I → II`, `II ↙ III`, `III ↑ I`, `IV ← III`) và 3 lễ vật (Nhang, Chén nước, Lá bùa).
- **Cao trào (Final Chase)**: Ngay khi trận đồ Phòng 304 bị phá vỡ, đèn toàn khu nhấp nháy đỏ, **Oán Linh Ông Bảy chuyển sang trạng thái Truy Đuổi tốc độ cao**. Hải phải vừa né/lẩn trốn vừa mang đủ **2 Cầu Chì (`item_fuse`)** lắp vào **Cầu Dao Tổng (`FuseBoxPuzzle`, Zone 6)** để mở khóa `Gate_Z6_ExitEscape`.
- **Lựa chọn cuối trước khi qua Cổng Thoát**:
  - Nếu đã có **Con Búp Bê Vải (`item_ut_doll`)** + **Đèn Hoa Đăng (`item_paper_lantern`)** + **Hộp Diêm (`item_matches`)**, Hải có thể quay lại **Bến Nước (Zone 4A)** thực hiện **Nghi lễ Thả Đèn Hoa Đăng (`LanternReleaseInteractable`)** — lập tức làm dịu oán khí toàn khu cư xá (Oán linh dừng truy đuổi, sương mù chuyển ánh bình minh nhẹ) rồi bước qua Cổng Thoát để đạt **Kết thúc Ẩn**.

---

## 5. Ba Kết thúc (Mở rộng `EndingEvaluationLogic`)

| Kết thúc | Điều kiện đánh giá | Diễn biến tường thuật |
| :--- | :--- | :--- |
| **KẾT THÚC ẨN — *Bến Sen Đón Em Về*** (`SecretEnding`) | Đủ **3/3 Chứng Nhân Rối Gỗ** **VÀ** đã hoàn thành **Nghi lễ Thả Đèn Hoa Đăng cùng Búp Bê Vải tại Bến Nước (`LanternReleased == true`)** trước khi qua `Gate_Z6_ExitEscape`. | Ánh bình minh đầu ngày rải vàng khắp con rạch Đồng Tháp. Chiếc đèn hoa đăng mang theo con búp bê vải trôi nhẹ cạnh xuồng ba lá giữa đầm sen nở rộ. Tiếng gọi *"Anh Hai"* vang lên thật êm — không còn oán giận. Ba con rối chứng nhân hóa tro bụi, bóng áo dài trắng mỉm cười tan vào sương sớm. Hải khép chặt cánh cổng cư xá sau lưng, lần đầu tiên sau 5 năm thực sự được tha thứ. |
| **KẾT THÚC THẬT — *Giải Oan Cư Xá 1994*** (`TrueEnding`) | Đủ **3/3 Chứng Nhân Rối Gỗ** nhưng **chưa** làm nghi lễ thả đèn hoa đăng tại bến nước. | Khi cổng sắt mở ra, trời vừa hửng sáng trên con rạch Đồng Tháp. Ba con rối gỗ giữ vía nứt vỡ, giải phóng linh hồn bé Út khỏi lời nguyền 5 năm. Ngoài bến nước, chiếc xuồng ba lá nhẹ trôi ra giữa đầm sen; bóng dáng em gái ngoái lại vẫy tay lần cuối rồi tan vào nắng sớm. Tuy nhiên đâu đó trong Phòng 301 bỏ trống, chiếc đồng hồ quả lắc vẫn dừng mãi ở **02:15**. |
| **KẾT THÚC THƯỜNG — *Chạy Trốn Trong Đêm*** (`NormalEnding`) | Thoát qua `Gate_Z6_ExitEscape` khi **chưa đủ 3 Chứng Nhân Rối Gỗ** (`< 3`). | Hải kéo mở cổng sắt lao ra khỏi khu cư xá trong cơn hoảng loạn mà bỏ lại những mảnh chứng nhân bị chôn giấu. Phía sau tiếng côn trùng đêm Đồng Tháp, ánh đèn thờ đỏ từ Phòng 304 vẫn lập lòe không tắt, và tiếng chuông điện thoại bàn trong phòng 302 lại réo vang giữa đêm đen — lời nguyền năm 1994 chưa bao giờ kết thúc. |

---

## 6. Kịch bản Độc thoại Nội tâm & Điện thoại bàn 1994

### 6.1. Các cuộc gọi Điện thoại bàn (`RotaryPhoneInteractable`)
1. **Cuộc gọi #1 (Phòng khách Zone 1B — kích hoạt sau khi mở `PadlockPuzzle` phòng 302)**:
   - *Tiếng rè kéo dài...* `"Anh Hai... đèn tắt hết rồi... sao anh lại gài chốt cửa không cho Út vô?"` *(tút... tút...)*
2. **Cuộc gọi #2 (Hành lang Zone 2 — kích hoạt sau khi cắt dây chỉ đỏ Zone 3B)**:
   - *Tiếng gõ gậy gỗ cộc cộc vang trong ống nghe...* `"Đừng cắt dây... cắt dây là nó đi tìm bây giờ... chui vô tủ, tắt đèn pin đi!"` *(giọng bà Tư hổn hển)*
3. **Cuộc gọi #3 (Hành lang Zone 2 — kích hoạt sau khi lấy `item_ut_doll` ở Phòng 301)**:
   - `"Con nhỏ còn giữ con búp bê đó suốt năm năm... Đem nó cùng cái đèn hoa đăng ra bến nước đi Hải, trước khi trời tối mịt trở lại."`

### 6.2. Các mốc Độc thoại Nội tâm (`NarrativeTrigger` → `SubtitleHUDView`)
- **Bước vào Phòng 302 (Bắt đầu game)**: *"Năm năm rồi... mùi vôi ẩm với nhang cũ ở cư xá Bến Sen này vẫn y như đêm đó."*
- **Nhặt Chứng Nhân #1 (Rối Bếp Cũ)**: *"Một con rối gỗ nhỏ ám khói... dưới đế có khắc chữ 'Linh'. Chẳng lẽ ông Bảy đã..."*
- **Nhặt Chứng Nhân #2 (Rối Chuồng Gà)**: *"Lại một con rối nữa giấu trong ổ rơm. Không thể nào là trùng hợp được."*
- **Vớt Hộp thiếc đáy Ao Bèo (Chứng Nhân #3)**: *"Con rối thứ ba... kèm lọn tóc của Út. Ông ta đã dìm vía em tao xuống đáy ao này."*
- **Đọc Sổ Trực Đêm của Chú Sáu (02:15)**: *"02:15... Tao nhớ ra rồi. Đêm đó tao không ngủ quên... tao đã nghe tiếng Út gọi nhưng tao quá hèn nhát nên khóa trái cửa lại."*
- **Thả Đèn Hoa Đăng tại Bến Nước**: *"Anh xin lỗi, Út ơi... Về nhà thôi em."*

---

## 7. Toàn văn Mẫu cho các `NoteData` Mới

### `Note_Z6B_GuardLog` — **Sổ Trực Đêm Chú Sáu (15/07/1994 Âm Lịch)** *(Zone 6B)*
> **Ca trực đêm 15/07/1994 — Trực: Sáu Hùng**
> - `01:45`: Mưa tạt ngập sân gạch tàu. Cầu dao tổng tầng 3 nhảy cái bụp, cả dãy phòng tối thui.
> - `02:05`: Thấy con Út phòng 302 ôm con búp bê chạy khóc ngoài hành lang. Nghe tiếng cửa phòng 302 gài chốt cái *cạch* từ bên trong — thằng Hải nhốt cửa luôn không chịu mở.
> - `02:15`: Đèn đỏ phòng 304 của ông Bảy chớp lóe lên. Có tiếng kéo vật nặng sột soạt dưới nền gạch hướng ra bến xuồng. Tôi cầm đèn pin chạy lên thì chỉ thấy tấm chiếu cói đỏ...
> - *(Ghi chú viết vội bằng bút chì ở góc trang)*: Bà Tư gửi tôi giữ **chìa khóa phòng 301** và **cái đèn hoa đăng giấy** trong hộc bàn này. Nếu thằng Hải có quay về, bảo nó chỉnh lại cái đồng hồ chết đứng của bà ấy.

### `Note_Z2B_MrsTuLetter` — **Thư Tuyệt Mệnh của Bà Tư** *(Zone 2B — trong hộc Đồng hồ quả lắc)*
> *Gửi Hải,*
>
> *Bác biết cháu quên hết chuyện đêm rằm tháng Bảy đó vì cháu không chịu nổi cảm giác mình đã đóng sập cánh cửa trước mặt em gái. Bác cũng hèn nhát y như cháu — đêm đó bác nhìn qua lỗ khóa phòng 301 lúc **02:15** thấy hết, mà chân tay cứng đờ không dám la lên.*
>
> *Ông Bảy dùng Tứ Tượng ở phòng 304 và **3 con rối chứng nhân** giấu quanh Bếp cũ, Chuồng gà và Ao bèo để giữ vía con Út lại đất này. Bác chỉ kịp nhặt lại **con búp bê vải áo bà ba** mà nó làm rơi ngoài ngõ chỉ đỏ, cất kỹ trong chiếc đồng hồ này.*
>
> *Nếu cháu tìm đủ 3 con rối, hãy mang con búp bê này cùng **đèn hoa đăng** và **diêm** ra đầu cầu bến nước, thả cho nó theo con nước rạch mà đi. Đừng để con nhỏ đứng chờ anh Hai thêm một đêm nào nữa.*
>
> *— Bà Tư phòng 301*

### `Note_Z3A_RitualLedger` — **Sổ Ghi Chép Nghi Lễ Trấn Yểm (Mở rộng)** *(Zone 3A)*
> *"...Muốn giữ vía không trôi theo mùa nước nổi, phải lập Tứ Tượng trong gian thờ, chăng chỉ đỏ khóa ngõ sau, và chia ba phần hồn ký vào **Tam Chứng Nhân**: một chịu lửa nơi Bếp cũ, một chịu gió nơi Chuồng gà, một chìm nước dưới đáy Ao bèo.*
>
> *Kẻ nào tự ý cắt đứt chỉ đỏ, hồn giữ đất sẽ tỉnh giấc mà đi tuần dọc hành lang và sân sau. Muốn thoát mắt nó, chỉ có cách tắt hết đèn đóm, ẩn mình trong tủ gỗ và giữ im hơi thở..."*
