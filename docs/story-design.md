# Thiết kế Cốt truyện — **Cư Xá 1994**

> Tài liệu cốt truyện chuẩn (Narrative Design Document) cho **Cư Xá 1994**, đồng bộ trực tiếp với bản đồ 6 Zone + Vườn Sau Đồng Tháp (`DongThap1994_Full.unity`), hệ thống **Note** / **Item** / **Inspectable** / **Puzzle** và 2 kết thúc (`EndingEvaluationLogic`).

---

## 1. Bối cảnh & Tiền đề

- **Thời gian**: Một đêm mưa phùn cuối năm **1999**, lần ngược lại thảm kịch xảy ra vào **đêm rằm tháng 7 năm 1994**.
- **Địa điểm**: **Khu Cư Xá Thủy Lợi cũ** (người dân địa phương gọi là **Cư Xá Bến Sen**), nằm khuất sau một con rạch nhỏ thuộc vùng quê ven sông **Đồng Tháp**. Công trình là khu tập thể cũ xây ghép liền kề với một gian nhà cổ ba gian, bếp quê, sân gạch tàu, bến nước xuồng ba lá và khu vườn sau (vườn chuối, chuồng gà, chòi kho, ao bèo).
- **Bầu không khí**: Ẩm thấp đặc trưng miền Tây mùa nước nổi, mùi nhang trầm hòa quyện mùi bùn non sông nước, sương mù dày trên sân gạch tàu và ao bèo, tiếng dế/ếch nhái đan xen tiếng radio AM 1994 rè lẫn lời kể chuyện ma đêm khuya.

---

## 2. Nhân vật chính & Các nhân vật liên quan

- **Hải (Nhân vật người chơi — 26 tuổi)**: Từng sống tại **Phòng 302 (Zone 1)** cùng gia đình. Sau đêm rằm tháng 7 năm 1994, gia đình đột ngột rời Đồng Tháp lên Sài Gòn; Hải bị sang chấn tâm lý và quên mất một mảng ký ức đêm hôm ấy. Năm năm sau, Hải nhận được lá thư nặc danh gửi kèm chiếc chìa khóa cũ: *"Con Út vẫn đợi anh ngoài bến nước. Về mở khóa phòng 304 đi."*
- **Bé Út (Linh — em gái 10 tuổi của Hải)**: Biến mất không dấu vết vào đêm rằm tháng 7 năm 1994. Người lớn truyền tai nhau rằng em trượt chân xuống bến nước sau cư xá, nhưng không bao giờ tìm thấy thi thể.
- **Ông Bảy Thầy (Chủ đất cũ ở gian thờ Phòng 304 — Zone 5)**: Nghệ nhân tạc **hình nhân rối gỗ sơn mài** kiêm thầy bùa dân gian. Sau khi con gái ruột qua đời năm 1993 vì bạo bệnh, ông sa vào mê tín cực đoan và dựng nghi thức **"mượn vía — trấn hồn bằng Tứ Tượng & Ba Chứng Nhân Rối Gỗ"**.
- **Bà Tư (Hàng xóm Phòng 301)**: Người duy nhất chứng kiến một phần sự thật đêm 1994, đã để lại manh mối rải rác trong căn hộ, trang thờ hành lang và khu vườn sau trước khi mất tích.

---

## 3. Quá khứ ẩn giấu (Biến cố rằm tháng 7 năm 1994)

Năm 1993, con gái ông Bảy mất sớm. Quá đau đớn, ông Bảy lập **Phòng Thờ Cấm (Phòng 304)** nối với gian bếp quê, tạc bốn **Tượng Rối Gỗ lớn** (Tứ Tượng) đặt quanh mâm đồng nghi lễ và giăng **mạng dây chỉ đỏ** dọc ngõ sau để dẫn hồn. Để giữ vía không thoát ra sông rạch, ông còn tạc **3 Chứng Nhân Rối Gỗ nhỏ** chứa tên tuổi và di vật, giấu ở ba nơi quanh khu cư xá (Gian bếp cũ, Chuồng gà, và trong hộp thiếc dìm xuống đáy Ao bèo sau vườn).

Đêm rằm tháng 7 năm 1994, giữa lúc khu cư xá cúp điện, **Hải** (21 tuổi) vì bực bội chuyện riêng đã đuổi bé Út ra ngoài hành lang. Bé Út chạy ra sân sau tìm món đồ chơi bị rơi và bị ông Bảy dụ vào ngõ chỉ đỏ để làm vật "tráo vía".

Nghi lễ phản tác dụng: oán khí bùng phát dữ dội, bé Út chết oan ngay trong đêm. Ông Bảy hoảng loạn quấn thi thể em trong **chiếu cói hoa văn đỏ** định mang ra bến nước xuồng ba lá phi tang, nhưng chính ông cũng gục chết bí ẩn ngay tại hành lang. Ban quản lý sợ mang tiếng "đất dữ" đã bưng bít sự việc, niêm phong phòng 304, ngắt cầu dao tổng khu bãi giữ xe và bỏ hoang cả cư xá.

---

## 4. Diễn biến Cốt truyện theo từng Zone (Khớp `DongThap1994_Full.unity`)

### Zone 1A & 1B — Căn hộ 302 (Phòng ngủ & Phòng khách)
- **Bối cảnh**: Phòng ngủ sàn gạch caro đen-trắng, giường giăng mùng trắng, võng dù; Phòng khách có quạt trần (`CeilingFanSpinner`), rèm dây nhựa nhiều màu, tủ TV CRT (`CrtTvScareProp`).
- **Diễn biến**: Hải quay lại căn hộ cũ trú mưa thì cửa khóa chặt sau lưng. Tại đây, Hải tìm lại nhật ký cũ của gia đình, thu thập **Băng Cassette (`Pickup_Z1B_Cassette`)** và thấy tờ lịch xé góc trên tủ TV (**`Note_Z1B_CalendarClue`** ghi nửa đầu mật mã `74__`).
- **Gameplay liên kết**: Soi 3D trước khi nhặt (`Inspect-Before-Pickup`), mở khóa tủ / cửa bằng `PadlockPuzzle` (mã `1994` khắc dưới đáy tượng gỗ), trải nghiệm TV CRT tự bật nhiễu tuyết và quạt trần đổi tốc độ bất thường.

### Zone 2 — Hành lang Cư Xá & Hiện trường năm 1994
- **Bối cảnh**: Hành lang tường xanh rêu bong tróc, dãy cửa sắt xếp (`SlidingIronGateInteractable`), gạch bông gió hắt sương đêm, chữ sơn tường *"BÃI GIỮ XE — đi lối này →"*.
- **Diễn biến**: Giữa hành lang tối hiện ra ảo ảnh hiện trường năm 1994: tấm chiếu cói hoa đỏ phủ hình người, bát hương bốc khói và chiếc **đài Radio AM 1994 (`RadioTunerPuzzle`)**. Khi dò đúng tần số (trong bán kính nghe 3D `5m`), loa radio phát giọng nam trầm kể truyền thuyết ma miền Tây về **bóng áo dài trắng bên chiếc xuồng ba lá bến nước đêm rằm tháng Bảy**. Trên trang thờ nhỏ góc hành lang, Hải tìm thấy **Chìa khóa cổng vườn sau (`Pickup_Z2_GardenKey`)**.
- **Gameplay liên kết**: `RadioTunerPuzzle`, `GhostEvent` (`PeekAndVanish` sau khe cửa sắt xếp), `FlickeringLight`.

### Zone 3A & 3B — Gian Bếp Quê Miền Tây & Ngõ Hẹp Dây Chỉ Đỏ
- **Bối cảnh**: Bếp quê tường gạch mộc, vách tre nứa, lu nước mưa, chum vại, bàn ăn gỗ ánh nến (`CandleFlickerLight`); nối ra ngõ hẹp chăng kín **mạng dây chỉ đỏ (`RedThreadBarrierInteractable`)** treo ảnh và bùa chú.
- **Diễn biến**: Hải phát hiện gian bếp chính là nơi ông Bảy chuẩn bị đồ lễ. Trên kệ gỗ cũ có **Hộp diêm (`item_matches`)**, **Kéo rỉ sét (`Pickup_Z3_Scissors`)** để cắt mạng dây chỉ đỏ, và **Chứng Nhân #1 — Rối Bếp Cũ (`Pickup_Z3_Witness1` / `item_witness_1`)** bị ám khói bếp. Sổ ghi chép trên bàn hé lộ vai trò của 3 con rối nhỏ đang giam giữ oan hồn.

### Zone 4A — Sân Gạch Tàu & Bến Nước Ven Kênh Đồng Tháp
- **Bối cảnh**: Sân gạch tàu ẩm ướt phủ sương đêm, **Bàn thờ Ông Thiên (`Flame_Z4A_OngThien`)** lập lòe đèn đỏ, hàng lu nước mưa, cầu gỗ bến nước có chiếc **xuồng ba lá (`BoatGentleRock`)** dập dềnh giữa đầm sen tối.
- **Diễn biến**: Hải dùng **Hộp diêm cũ** thắp hương Bàn thờ Ông Thiên để trấn an oán khí ngoài sân. Ngoài đầu cầu bến nước, bóng áo dài trắng thoáng hiện trong màn sương rồi tan biến, đánh thức mảng ký ức tội lỗi đêm Hải đuổi bé Út ra khỏi phòng. Từ đây Hải dùng **Chìa khóa cổng vườn sau** mở `Gate_Z4_ToGarden` tiến vào khu Vườn Sau.

### Zone 4B, 4C & 4D — Vườn Sau Đồng Tháp (Vườn Chuối, Chuồng Gà, Chòi Kho & Ao Bèo)
- **Zone 4B (Vườn chuối & Miếu Thổ Địa)**: 14 bụi chuối rậm rạp, **Bù nhìn áo bà ba nón lá (`Prop_Z4B_Scarecrow`)** tự xoay đầu nhìn theo mỗi khi Hải quay lưng (`StatueShiftController`), và **Miếu Thổ Địa (`Flame_Z4B_GardenShrine`)** (thắp hương mở pin ẩn `Pickup_Z4B_ShrineBattery`). Trên lối mòn đá, bóng ma Áo dài rặng chuối (`Ghost_Z4B_BananaStalker`) bất ngờ chặn đường.
- **Zone 4C (Chuồng gà & Chòi kho nông cụ)**: Trong ổ rơm Chuồng gà, Hải tìm thấy mảnh giấy nửa sau mật mã (**`Note_Z4C_CoopClue`** ghi `__29`) và **Chứng Nhân #2 — Rối Chuồng Gà (`Pickup_Z4C_Witness2` / `item_witness_2`)** — ngay lúc đó cửa lưới đóng sập và đèn tắt phụt (`Scare_Z4C_CoopPanic`). Ghép 2 mảnh manh mối (`74__` + `__29` = **`7429`**), Hải mở ổ khóa chòi kho (`Padlock_Z4C_ShedChest`) lấy **Cây móc sắt dài (`item_long_hook`)**.
- **Zone 4D (Ao bèo sau vườn)**: Đi ra đầu cầu khỉ ván gỗ mục phủ lá sen và bèo tấm, Hải dùng **Cây móc sắt dài** vớt **Hộp thiếc dưới ao (`PondSpot_Z4D_TinBox` → `item_pond_box` / Chứng Nhân #3: Rối Đáy Ao)**. Ngay khoảnh khắc kéo hộp lên khỏi mặt nước, ảo giác gương mặt dưới đáy ao (`Ghost_Z4D_PondReflection`) vụt hiện lên.

### Zone 5 — Phòng Thờ Cấm (Phòng 304)
- **Bối cảnh**: Sàn gạch bông cổ trải chiếu cói viền đỏ, rèm đỏ sẫm, bàn thờ phủ khăn vàng chữ *"Khổ Tận Cam Lai"*, di ảnh khung vàng, mâm đồng nghi lễ và **4 Tượng Rối Gỗ lớn** (`AltarRitualPuzzle`).
- **Diễn biến**: Hải đọc **Pháp Đồ Tứ Tượng (`Tex_Note_PuppetDiagram.png`)** đặt trên bục gỗ lối vào: 4 chấm (`I, II, III, IV`) với 4 mũi tên đỏ chỉ hướng xoay (`I → II` Đông, `II ↙ III` Tây Nam, `III ↑ I` Bắc, `IV ← III` Tây). Kết hợp đặt đủ lễ vật (Nhang `item_incense`, Chén nước `item_water_cup`, Lá bùa `item_talisman`) và xoay đúng 4 tượng, trận đồ trấn yểm của ông Bảy bị phá vỡ, mở đường xuống Khu Cầu Dao Tổng.

### Zone 6 — Khu Cầu Dao Tổng / Bãi Giữ Xe & Cổng Thoát
- **Bối cảnh**: Hành lang tối hoàn toàn dẫn tới bảng cầu dao tổng (`FuseBoxPuzzle`) và **Cổng sắt thoát hiểm (`Gate_Z6_ExitEscape`)**.
- **Diễn biến**: Hải lắp đủ **Cầu chì (`item_fuse`)** để khôi phục nguồn điện cho cửa sắt xếp cổng thoát giữa tiếng gào rít và đèn nhấp nháy dồn dập, sau đó bước qua `Floor_Z6_ExitApron` (`EndingTrigger`) để chốt số phận của bản thân và linh hồn bé Út.

---

## 5. Hai Kết thúc (Khớp `EndingEvaluationLogic`)

| Kết thúc | Điều kiện (`EndingEvaluationLogic`) | Diễn biến tường thuật |
| :--- | :--- | :--- |
| **KẾT THÚC THẬT — *Giải Oan Cư Xá 1994*** (`True Ending`) | Thu thập đủ **3/3 Chứng Nhân Rối Gỗ** (`item_witness_1`, `item_witness_2`, `item_pond_box`) trước khi thoát qua `Gate_Z6_ExitEscape`. | Khi cổng sắt mở ra, trời vừa hửng sáng trên con rạch Đồng Tháp. Sương mù tan dần; ba con rối gỗ giữ vía nứt vỡ, giải phóng linh hồn bé Út khỏi lời nguyền 5 năm. Ngoài bến nước, chiếc xuồng ba lá nhẹ trôi ra giữa đầm sen; bóng dáng em gái ngoái lại vẫy tay lần cuối rồi tan vào nắng sớm. Hải đối diện được với lỗi lầm năm 1994 và rời khỏi khu cư xá trong thanh thản. |
| **KẾT THÚC THƯỜNG — *Chạy Trốn Trong Đêm*** (`Normal Ending`) | Thoát qua `Gate_Z6_ExitEscape` khi **chưa đủ 3 Chứng Nhân Rối Gỗ** (`< 3`). | Hải kéo mở cổng sắt lao ra khỏi khu cư xá trong cơn hoảng loạn mà bỏ lại những mảnh chứng nhân bị chôn giấu. Phía sau tiếng côn trùng đêm Đồng Tháp, ánh đèn thờ đỏ từ Phòng 304 vẫn lập lòe không tắt, và giọng radio rè vẫn vọng theo câu chuyện về bóng áo dài trắng ngoài bến nước — lời nguyền năm 1994 vẫn chưa bao giờ kết thúc. |

---

## 6. Bảng tổng hợp `NoteData` & Manh mối cốt truyện

| Mã tham chiếu | Vị trí (Zone) | Vai trò trong cốt truyện & Gameplay |
| :--- | :--- | :--- |
| `Note_Z1A_MotherDiary` | Phòng ngủ 302 (Zone 1A) | Mở đầu bối cảnh mùa nước nổi Đồng Tháp 1994, nhắc tới bé Út và lời dặn tránh xa ông Bảy. |
| `Note_Z1B_CalendarClue` | Tủ TV Phòng khách (Zone 1B) | Tờ lịch 1994 có ghi nửa đầu mật mã chòi kho (`74__`) và dấu khoanh đỏ ngày rằm tháng 7. |
| `Note_Z2_ManagementNotice` | Hành lang (Zone 2) | Thông báo niêm phong Phòng 304 và cắt cầu dao Bãi Giữ Xe sau vụ mất tích năm 1994. |
| `Sfx_RadioVoice_Clue.wav` | Đài Radio AM (Zone 2) | Truyền thuyết ma miền Tây về bóng áo dài trắng bên xuồng ba lá bến nước đêm rằm tháng 7. |
| `Note_Z3A_RitualLedger` | Bàn ăn Gian Bếp (Zone 3A) | Sổ ghi chép của ông Bảy giải thích về dây chỉ đỏ và 3 Chứng Nhân Rối Gỗ bị giấu quanh cư xá. |
| `Note_Z4C_CoopClue` | Ổ rơm Chuồng Gà (Zone 4C) | Mảnh giấy nhàu của bà Tư ghi nửa sau mật mã chòi kho (`__29`) và lời cảnh báo về hộp thiếc dưới ao bèo. |
| `Tex_Note_PuppetDiagram.png` | Bục gỗ Phòng Thờ (Zone 5) | Pháp Đồ Tứ Tượng (4 chấm `I–IV` + 4 mũi tên đỏ) hướng dẫn trực tiếp lời giải `AltarRitualPuzzle`. |
