# Ticket E4: Bộ Texture PBR + Normal Map & Âm thanh Miền Tây Đồng Tháp

Status: ready-for-agent

## Mục tiêu
Tạo trọn bộ tài nguyên mỹ thuật (Albedo + Normal Map PBR) và âm thanh `.wav` đặc trưng vùng quê thị trấn miền Tây Đồng Tháp thập niên 1990–2000 cho Unity 6 URP.

## Deliverable (trong `D:\CuXa1994\CuXa1994-Unity\Assets\_Project\`)
- `Textures/DongThap/`: `Tex_Floor_Checkered90s`, `Tex_Floor_GachTauWet`, `Tex_Wall_TealMold`, `Tex_Wall_RawBrickOld`, `Tex_Wall_BambooWood`, `Tex_Altar_YellowCloth` (mỗi loại gồm Albedo + Normal Map).
- `Audio/DongThap/`: `Amb_Outdoor_DongThapNight.wav`, `Sfx_IronGateSlide.wav`, `Sfx_ScissorsSnip.wav`, `Sfx_RadioStatic.wav`, `Sfx_RadioClue.wav`, `Sfx_StatueCreak.wav`, `Sfx_CrtStatic.wav`, `Sfx_WaterDrip.wav`.

## Acceptance Criteria
- Toàn bộ Texture import đúng chuẩn URP (Repeat, Aniso 8, NormalMap Sobel) và AudioClip nạp sạch không lỗi trong Unity.
