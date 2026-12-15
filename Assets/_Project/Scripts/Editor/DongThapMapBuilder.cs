#if UNITY_EDITOR
using System;
using System.IO;
using HorrorGame.Core;
using HorrorGame.Horror;
using HorrorGame.Interaction;
using HorrorGame.Inventory;
using HorrorGame.Player;
using HorrorGame.Puzzles;
using HorrorGame.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HorrorGame.EditorTools
{
    /// <summary>
    /// Automated Unity Editor Map Builder for Cư Xá 1994 — Mekong Delta (Đồng Tháp) 6-Zone Expansion.
    /// Generates Assets/_Project/Scenes/DongThap1994_Full.unity without modifying SampleScene.unity.
    /// Every prop separates its mesh under a "Visual" child so designers can swap Blender/FBX models
    /// without breaking colliders, interactables, puzzles, or saveUniqueIds.
    /// </summary>
    public static class DongThapMapBuilder
    {
        private const string ScenePath = "Assets/_Project/Scenes/DongThap1994_Full.unity";
        private const string MatRoot = "Assets/_Project/Materials/DongThap/";
        private const string TexRoot = "Assets/_Project/Textures/DongThap/";
        private const string SoRoot = "Assets/_Project/ScriptableObjects/DongThap/";
        private const string AudioRoot = "Assets/_Project/Audio/";
        private const string AudioDtRoot = "Assets/_Project/Audio/DongThap/";
        private const string UiPrefabPath = "Assets/_Project/Prefabs/UI/Prefab_CuXa_HUDCanvas.prefab";

        private static int _layerPlayer;
        private static int _layerInteractable;
        private static int _layerInspection;
        private static int _layerGround;

        private sealed class Palette
        {
            public Material FloorCheckered;
            public Material FloorGachBong;
            public Material FloorGachTauWet;
            public Material FloorConcrete;
            public Material FloorWood;
            public Material WallTealMold;
            public Material WallPlasterOld;
            public Material WallDadoGreen;
            public Material WallRawBrick;
            public Material WallBambooWood;
            public Material CeilingConcrete;
            public Material WoodDark;
            public Material IronGateWhite;
            public Material IronGateRusty;
            public Material IronDark;
            public Material AltarYellow;
            public Material FabricRed;
            public Material FabricWhiteSheer;
            public Material MosquitoNet;
            public Material RedThreadGlow;
            public Material WaterCanal;
            public Material FoliageDark;
            public Material LampEmissive;
            public Material CandleRed;
            public Material Brass;
            public Material Silver;
            public Material ClayPot;
            public Material PlasticRed;
            public Material ScreenOff;
            public Material FloorMudGarden;
            public Material RoofRustyMetal;
            public Material WallWireMesh;
            public Material FoliageBanana;
            public Material StrawYellow;
        }

        [MenuItem("CuXa1994/Build Dong Thap 1994 Map")]
        public static void BuildFullMapMenu()
        {
            string report = BuildFullMap();
            Debug.Log("[DongThapMapBuilder] " + report);
        }

        public static string BuildFullMap()
        {
            EnsureFolders();
            ImportDongThapTextures();
            CacheLayers();

            // 1. Capture reusable Canvas prefab from currently open SampleScene (if available)
            GameObject uiCanvasPrefab = CaptureOrLoadHudCanvasPrefab();

            // 2. Create fresh scene (leaving SampleScene.unity untouched!)
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Palette pal = BuildMaterials();

            // 3. Build 3D Item Prefabs & ScriptableObjects (Items & Notes)
            GameObject pfBattery   = BuildItemPrefab_Battery(pal);
            GameObject pfCassette  = BuildItemPrefab_Cassette(pal);
            GameObject pfScissors  = BuildItemPrefab_Scissors(pal);
            GameObject pfAltarKey  = BuildItemPrefab_AltarKey(pal);
            GameObject pfIncense   = BuildItemPrefab_Incense(pal);
            GameObject pfWaterCup  = BuildItemPrefab_WaterCup(pal);
            GameObject pfTalisman  = BuildItemPrefab_Talisman(pal);
            GameObject pfFuse      = BuildItemPrefab_Fuse(pal);
            GameObject pfGardenKey = BuildItemPrefab_GardenKey(pal);
            GameObject pfMatches   = BuildItemPrefab_Matches(pal);
            GameObject pfLongHook  = BuildItemPrefab_LongHook(pal);
            GameObject pfPondBox   = BuildItemPrefab_PondBox(pal);
            GameObject pfWitness1  = BuildItemPrefab_Witness(pal, "Prefab_DT_Witness1", pal.CandleRed);
            GameObject pfWitness2  = BuildItemPrefab_Witness(pal, "Prefab_DT_Witness2", pal.StrawYellow);
            GameObject pfRoom301Key= BuildItemPrefab_GardenKey(pal, "Prefab_DT_Room301Key", pal.Silver);
            GameObject pfUtDoll    = BuildItemPrefab_UtDoll(pal);
            GameObject pfLantern   = BuildItemPrefab_PaperLantern(pal);

            ItemData itemBattery   = MakeItem("Item_DT_Battery",   "battery",         "Pin con ó",          "Pin đại 1994 dùng nạp đèn pin (+50%).", true, pfBattery);
            ItemData itemCassette  = MakeItem("Item_DT_Cassette",  "item_cassette",   "Băng Cassette cổ",   "Cuộn băng từ cũ ghi lại chương trình truyện ma đêm khuya.", true, pfCassette);
            ItemData itemScissors  = MakeItem("Item_DT_Scissors",  "item_scissors",   "Kéo sắt cũ",         "Cây kéo thợ may gỉ sét dùng để cắt mạng dây chỉ đỏ.", true, pfScissors);
            ItemData itemAltarKey  = MakeItem("Item_DT_AltarKey",  "item_altar_key",  "Chìa khóa Gian Thờ", "Chìa đồng rêu xanh tìm thấy ở bến nước ven kênh.", true, pfAltarKey);
            ItemData itemIncense   = MakeItem("Item_DT_Incense",   "item_incense",    "Bó nhang trầm",      "Bó nhang cúng dùng bày lên Mâm Đồng trong Phòng Thờ Cấm.", true, pfIncense);
            ItemData itemWaterCup  = MakeItem("Item_DT_WaterCup",  "item_water_cup",  "Chén nước cúng",     "Chén sứ men lam đựng nước mưa sạch dùng cho nghi lễ.", true, pfWaterCup);
            ItemData itemTalisman  = MakeItem("Item_DT_Talisman",  "item_talisman",   "Lá bùa trấn trạch",  "Lá bùa vẽ chu sa đỏ dùng phong ấn Tứ Tượng.", true, pfTalisman);
            ItemData itemFuse      = MakeItem("Item_DT_Fuse",      "item_fuse",       "Cầu chì sứ",         "Cầu chì ống sứ 1994 dùng khôi phục điện bãi giữ xe.", true, pfFuse);
            ItemData itemGardenKey = MakeItem("Item_DT_GardenKey", "item_garden_key", "Chìa khóa cổng vườn","Chìa sắt cũ mở cổng tre dẫn ra vườn chuối sau nhà.", true, pfGardenKey);
            ItemData itemMatches   = MakeItem("Item_DT_Matches",   "item_matches",    "Hộp diêm Thống Nhất","Hộp diêm 1994 còn nguyên que dùng thắp nhang & đèn dầu.", true, pfMatches);
            ItemData itemLongHook  = MakeItem("Item_DT_LongHook",  "item_long_hook",  "Cây móc sắt dài",    "Sào gỗ gắn móc sắt dùng vớt đồ chìm dưới ao bèo.", true, pfLongHook);
            ItemData itemPondBox   = MakeItem("Item_DT_PondBox",   "item_pond_box",   "Hộp thiếc (Chứng Nhân #3)", "Chứng Nhân #3: Rối Đáy Ao của Ông Bảy Thầy. Mặt dưới khắc: 'Số 3 — Vía bé Út (1994) chôn dưới ao bèo. Đủ 3 chứng nhân mới giải được oan.'", true, pfPondBox);
            ItemData itemWitness1  = MakeItem("Item_DT_Witness1",  "item_witness_1",  "Chứng Nhân #1: Rối Bếp Cũ",  "Con rối gỗ ám khói bếp khắc vội: 'Số 1 — Đêm rằm tháng 7/1994, ông Bảy dụ bé Út vào ngõ chỉ đỏ sau gian bếp.'", true, pfWitness1);
            ItemData itemWitness2  = MakeItem("Item_DT_Witness2",  "item_witness_2",  "Chứng Nhân #2: Rối Chuồng Gà","Con rối gỗ giấu trong ổ rơm, ghi rõ: 'Số 2 — Bà Tư chứng kiến ông Bảy giấu vía con gái thứ hai trong chuồng gà.'", true, pfWitness2);
            ItemData itemRoom301Key= MakeItem("Item_DT_Room301Key","item_room301_key", "Chìa khóa Phòng 301", "Chìa khóa đồng gắn thẻ gỗ khắc '301 — Bà Tư' giữ tại Chốt Bảo Vệ.", true, pfRoom301Key);
            ItemData itemUtDoll    = MakeItem("Item_DT_UtDoll",    "item_ut_doll",    "Búp bê vải của Bé Út","Con búp bê áo bà ba sờn cũ của bé Út, trên tay vẫn còn vệt bùn non bến nước.", true, pfUtDoll);
            ItemData itemLantern   = MakeItem("Item_DT_PaperLantern","item_paper_lantern","Đèn hoa đăng giấy","Đèn hoa đăng hình hoa sen chưa thắp — mang ra Bến Nước cùng búp bê Bé Út để tiễn em.", true, pfLantern);

            Sprite puppetDiagramSprite = AssetDatabase.LoadAssetAtPath<Sprite>(TexRoot + "Tex_Note_PuppetDiagram.png");

            NoteData noteDiary = MakeNote("Note_DT_Diary1994", "note_dt_diary", "Nhật ký Phòng 302 — Đêm Rằm Tháng 7/1994",
                "Cư Xá Thủy Lợi (Bến Sen), Đồng Tháp — 14/07/1994.\n\n" +
                "Mùa nước nổi năm nay nước rạch lên sát bậc gạch tàu. Mẹ dặn Hải (21 tuổi) tối nay trông chừng bé Út, tuyệt đối đừng cho em lại gần phòng 304 của Ông Bảy Thầy.\n\n" +
                "Mật mã mở cửa phòng đã khắc dưới đáy tượng gỗ đặt trên đôn giữa phòng. Nếu ra được hành lang, hãy tìm cuộn băng cassette ở phòng khách để nghe đài radio cũ...");
            NoteData noteObituary = MakeNote("Note_DT_Obituary", "note_dt_obituary", "Thông báo Niêm Phong Cư Xá Bến Sen (1994)",
                "BAN QUẢN LÝ KHU CƯ XÁ THỦY LỢI ĐỒNG THÁP — THÔNG BÁO KHẨN.\n\n" +
                "Sau thảm kịch đêm rằm tháng 7 năm Giáp Tuất (1994) khiến Ông Bảy Thầy tử vong tại hành lang và bé Út (Phòng 302) mất tích, khu tập thể bị niêm phong Phòng 304 và ngắt cầu dao tổng khu bãi giữ xe.\n" +
                "Bà Tư (Phòng 301) đã để lại chìa khóa cổng vườn sau trên trang thờ hành lang trước khi rời đi.");
            NoteData noteKitchen = MakeNote("Note_DT_Kitchen", "note_dt_kitchen", "Sổ Ghi Chép Gian Bếp (Ông Bảy Thầy)",
                "Ngõ sau nối ra sân gạch tàu đã bị chăng kín mạng dây chỉ đỏ dẫn hồn. Cây kéo sắt nằm trên nắp lu nước mưa giữa bếp, bên cạnh hộp diêm để thắp nhang ngoài Bàn thờ Ông Thiên.\n\n" +
                "Bà Tư nhắc: Ông Bảy giấu 3 Chứng Nhân Rối Gỗ quanh Gian Bếp, Chuồng Gà và dưới đáy Ao Bèo. Còn chìa Gian Thờ 304 và chén nước cúng nằm ngoài cầu gỗ bến xuồng.");
            NoteData noteRitual = MakeNote("Note_DT_Ritual", "note_dt_ritual", "Sổ Nghi Lễ Trấn Yểm — Phòng 304",
                "Nghi thức tráo vía của Ông Bảy Thầy: muốn mở phong ấn lấy cặp cầu chì tổng (2 viên) xuống Bãi Giữ Xe, phải bày đủ 3 lễ vật lên Mâm Đồng:\n" +
                "1. Bó nhang trầm (Gian bếp)\n2. Chén nước cúng (Bến nước xuồng ba lá)\n3. Lá bùa trấn trạch (Cạnh bàn thờ phụ)\n\n" +
                "Sau đó xem tờ \"Pháp Đồ Trấn Yêu — Tứ Tượng\" trên bục gỗ cạnh cửa vào để xoay 4 Tượng Rối Gỗ (I, II, III, IV) đúng theo chiều mũi tên đỏ!");
            NoteData noteDiagram = MakeNote("Note_DT_PuppetDiagram", "note_dt_puppet_diagram", "Pháp Đồ Trấn Yêu — Tứ Tượng",
                "Xoay mặt bốn tượng rối gỗ theo đúng chiều mũi tên đỏ.",
                puppetDiagramSprite);
            NoteData noteCalendarClue = MakeNote("Note_DT_CalendarClue", "note_dt_calendar_clue", "Tờ Lịch Cũ 1994 Kẹp Tủ TV",
                "Ngày rằm tháng 7 năm 1994 bị khoanh tròn bằng mực đỏ. Mặt sau có nét chữ run rẩy của Bà Tư:\n\n" +
                "\"Hải ơi, hai số đầu mở hòm chòi kho ngoài vườn là:  7 4 _ _\n" +
                "Hai số cuối bác giấu kỹ trong ổ rơm Chuồng Gà...\"");
            NoteData noteCoopClue = MakeNote("Note_DT_CoopClue", "note_dt_coop_clue", "Mảnh Giấy Của Bà Tư Trong Ổ Rơm",
                "Mảnh giấy nhàu nát mùi rơm ẩm:\n\n" +
                "\"_ _ 2 9  — Hai số cuối mở hòm gỗ Chòi Kho để lấy Cây móc sắt dài.\n" +
                "Hãy ra cầu khỉ Ao Bèo vớt hộp thiếc chứa Chứng Nhân cuối cùng, đừng bỏ mặc bé Út thêm 5 năm nữa!\"");
            NoteData noteGuardLog = MakeNote("Note_DT_GuardLog", "note_dt_guard_log", "Sổ Trực Đêm Chú Sáu (15/07/1994)",
                "NHẬT KÝ CA TRỰC ĐÊM — BẢO VỆ CHÚ SÁU.\n\n" +
                "02:15 rạng sáng 15/07: Nghe tiếng bé Út khóc nấc và tiếng đập cửa Phòng 304. Chạy lên thì cửa đã khóa trái, chỉ thấy Bà Tư lặng lẽ khóa cửa Phòng 301 rồi gửi lại chìa khóa tại chốt trực.\n\n" +
                "02:30: Đồng hồ quả lắc nhà Bà Tư chết đứng ở đúng 02:15. Đèn hoa đăng bà để lại nhờ Hải mang xuống Bến Nước...");
            NoteData noteMrsTuLetter = MakeNote("Note_DT_MrsTuLetter", "note_dt_mrs_tu_letter", "Thư Tuyệt Mệnh của Bà Tư (Phòng 301)",
                "Hải con,\n\n" +
                "Đêm 02:15 hôm ấy bác nghe tiếng bé Út gọi anh ngoài hành lang nhưng không dám mở cửa vì sợ bùa chú của Ông Bảy. Khi chạy ra thì đã muộn...\n" +
                "Bác giấu con búp bê vải của bé Út trong hộc đồng hồ. Hãy thu đủ 3 Chứng Nhân Rối Gỗ, mang búp bê cùng Đèn hoa đăng ra Bến Nước thả xuống đầm sen để đón em về.");
            NoteData noteIntroLetter = MakeNote("Note_DT_IntroLetter", "note_dt_intro_letter", "Lá Thư Nặc Danh (1999) — Gửi Hải",
                "Gửi Hải (cựu cư dân Phòng 302),\n\n" +
                "Năm năm kể từ đêm rằm tháng 7/1994, người dân quanh rạch Bến Sen vẫn nghe tiếng khóc trẻ con lúc 02:15 sáng.\n" +
                "Chịu hết nổi ray rứt trước lúc đi xa, tôi gửi lại cháu chiếc chìa khóa cũ này. Em gái cháu — bé Út — vẫn chưa thể siêu thoát khỏi Phòng Thờ Cấm 304.\n\n" +
                "Hãy tìm lại 3 Chứng Nhân Rối Gỗ, hỏi Chú Sáu ở chốt bảo vệ về căn Phòng 301, và đừng để bóng tối hành lang đánh lừa ký ức của chính mình.");

            ItemData[] allItems = { itemBattery, itemCassette, itemScissors, itemAltarKey, itemIncense, itemWaterCup, itemTalisman, itemFuse, itemGardenKey, itemMatches, itemLongHook, itemPondBox, itemWitness1, itemWitness2, itemRoom301Key, itemUtDoll, itemLantern };
            NoteData[] allNotes = { noteIntroLetter, noteDiary, noteObituary, noteKitchen, noteRitual, noteDiagram, noteCalendarClue, noteCoopClue, noteGuardLog, noteMrsTuLetter };

            // Load audio clips
            AudioClip ambIndoor = LoadClip(AudioRoot + "Amb_Night1994.wav");
            AudioClip ambOutdoor = LoadClip(AudioDtRoot + "Amb_Outdoor_DongThapNight.wav");
            AudioClip sfxBuzz = LoadClip(AudioRoot + "Sfx_FluorescentBuzz.wav");
            AudioClip sfxStep = LoadClip(AudioRoot + "Sfx_Footstep_Tile.wav");
            AudioClip sfxCreak = LoadClip(AudioRoot + "Sfx_DoorCreak.wav");
            AudioClip sfxScare = LoadClip(AudioRoot + "Sfx_Jumpscare_Sting.wav");
            AudioClip sfxClick = LoadClip(AudioRoot + "Sfx_FlashlightClick.wav");
            AudioClip sfxGate = LoadClip(AudioDtRoot + "Sfx_IronGateSlide.wav");
            AudioClip sfxSnip = LoadClip(AudioDtRoot + "Sfx_ScissorsSnip.wav");
            AudioClip sfxRadStatic = LoadClip(AudioDtRoot + "Sfx_RadioStatic.wav");
            AudioClip sfxRadClue = LoadClip(AudioDtRoot + "Sfx_RadioClue.wav");
            AudioClip sfxRadVoice = LoadClip(AudioDtRoot + "Sfx_RadioVoice_Clue.wav");
            AudioClip sfxStatueCrk = LoadClip(AudioDtRoot + "Sfx_StatueCreak.wav");
            AudioClip sfxCrt = LoadClip(AudioDtRoot + "Sfx_CrtStatic.wav");
            AudioClip sfxDrip = LoadClip(AudioDtRoot + "Sfx_WaterDrip.wav");

            // 4. Atmosphere, Skybox, Fog, Global Volume
            SetupAtmosphereAndPostProcess();

            // 5. Core Managers & Player & UI (re-bind PauseMenu & NoteUI to the new scene's Player!)
            BuildManagers(ambIndoor);
            FirstPersonController fpc = BuildPlayer(sfxClick, sfxStep, allItems, allNotes);
            BuildUiCanvas(uiCanvasPrefab, fpc);

            GameObject envRoot = new GameObject("--- ENVIRONMENT_DONG_THAP ---");
            GameObject gameplayRoot = new GameObject("--- GAMEPLAY_SYSTEMS ---");

            // 6. Build all 6 Zones interconnected cleanly
            // =========================================================================
            // ZONE 1A (Phòng ngủ 90s: X[-5..1], Z[-4..4]) & ZONE 1B (Phòng khách: X[1..8], Z[-4..4])
            // =========================================================================
            GameObject z1 = MakeGroup("Zone1_LivingAndBedroom90s", envRoot.transform);
            BuildZone1(z1.transform, gameplayRoot.transform, pal, noteDiary, noteCalendarClue, itemBattery, itemCassette,
                sfxCreak, sfxClick, sfxCrt, out DoorInteractable mainDoor, out CeilingFanSpinner livingFan, out CrtTvScareProp crtTv);
            BuildNotePickup("Note_Z1_IntroLetter", gameplayRoot.transform, new Vector3(-3.55f, 0.84f, 2.25f), noteIntroLetter, pal);

            // =========================================================================
            // ZONE 2 (Hành lang Cư xá & Cầu thang: X[-2..12], Z[4..15])
            // =========================================================================
            GameObject z2 = MakeGroup("Zone2_ApartmentHallway", envRoot.transform);
            BuildZone2(z2.transform, gameplayRoot.transform, pal, noteObituary, itemCassette, itemGardenKey, itemRoom301Key,
                sfxBuzz, sfxCreak, sfxGate, sfxRadStatic, sfxRadClue, sfxRadVoice, sfxScare, sfxClick,
                mainDoor, livingFan, crtTv, out SlidingIronGateInteractable parkingGate);

            // =========================================================================
            // ZONE 2B (Phòng 301 — Căn hộ Bà Tư: X[2..8], Z[15..21])
            // =========================================================================
            GameObject z2b = MakeGroup("Zone2B_Room301_MrsTu", envRoot.transform);
            BuildZone2B(z2b.transform, gameplayRoot.transform, pal, itemUtDoll, noteMrsTuLetter, sfxClick, sfxScare);

            // =========================================================================
            // ZONE 3A (Gian bếp quê: X[-10..-2], Z[6..14]) & ZONE 3B (Ngõ dây chỉ đỏ: X[-7.5..-5.5], Z[14..21])
            // =========================================================================
            GameObject z3 = MakeGroup("Zone3_KitchenAndRedThreadAlley", envRoot.transform);
            BuildZone3(z3.transform, gameplayRoot.transform, pal, noteKitchen, itemScissors, itemIncense, itemMatches, itemWitness1,
                sfxSnip, sfxDrip, sfxStatueCrk, sfxCreak, out RedThreadBarrierInteractable redBarrier);

            // =========================================================================
            // ZONE 4 (Sân gạch tàu & Bến nước ven kênh Đồng Tháp: X[-14..6], Z[21..35])
            // =========================================================================
            GameObject z4 = MakeGroup("Zone4_CourtyardAndCanalDock", envRoot.transform);
            BuildZone4(z4.transform, gameplayRoot.transform, pal, itemAltarKey, itemWaterCup, itemBattery, itemGardenKey, itemMatches,
                ambIndoor, ambOutdoor, sfxScare, sfxCreak, sfxClick);

            // =========================================================================
            // ZONE 4B/4C/4D (Vườn Chuối, Chuồng Gà, Chòi Kho & Ao Bèo Sau Vườn: X[-30..-14], Z[20..36])
            // =========================================================================
            GameObject z4Garden = MakeGroup("Zone4_BackyardBananaCoopAndPond", envRoot.transform);
            BuildZone4Garden(z4Garden.transform, gameplayRoot.transform, pal,
                noteCoopClue, itemMatches, itemBattery, itemLongHook, itemPondBox, itemWitness2, sfxCreak, sfxClick, sfxDrip, sfxScare, sfxStatueCrk);

            // =========================================================================
            // ZONE 5 (Phòng Thờ Cấm: X[-12..-4], Z[35..43])
            // =========================================================================
            GameObject z5 = MakeGroup("Zone5_ForbiddenAltarRoom", envRoot.transform);
            BuildZone5(z5.transform, gameplayRoot.transform, pal, noteRitual, noteDiagram, itemAltarKey,
                itemIncense, itemWaterCup, itemTalisman, itemFuse, sfxCreak, sfxStatueCrk, sfxScare, out AltarRitualPuzzle altarPuzzle);

            // =========================================================================
            // ZONE 6 (Khu Cầu Dao Tổng & Bãi Giữ Xe — Cổng Thoát: X[12..20], Z[6..16])
            // =========================================================================
            GameObject z6 = MakeGroup("Zone6_ParkingFuseAndExit", envRoot.transform);
            BuildZone6(z6.transform, gameplayRoot.transform, pal, itemFuse, sfxBuzz, sfxGate, sfxScare, sfxClick, parkingGate);

            // =========================================================================
            // ZONE 6B (Chốt Bảo Vệ Chú Sáu: X[12..18], Z[0..6])
            // =========================================================================
            GameObject z6b = MakeGroup("Zone6B_GuardPost", envRoot.transform);
            BuildZone6B(z6b.transform, gameplayRoot.transform, pal, noteGuardLog, itemRoom301Key, itemLantern);

            // =========================================================================
            // V3 SYSTEMS: Phones, Hiding Spots, Safe Oil Lamps, Lantern Release, Stalker, Checkpoints, Narrative
            // =========================================================================
            BuildV3GameplaySystems(envRoot.transform, gameplayRoot.transform, pal, sfxClick, sfxCreak, sfxScare, sfxStatueCrk, redBarrier, altarPuzzle);

            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuildSettings(ScenePath);

            return "SUCCESS: Built 6-Zone Dong Thap 1994 map at " + ScenePath;
        }

        // =========================================================================
        // ZONE 1: PHÒNG NGỦ 90s (GẠCH CARO, MÙNG, VÕNG, GUITAR) & PHÒNG KHÁCH (QUẠT, CRT)
        // =========================================================================
        private static void BuildZone1(
            Transform parent, Transform gpRoot, Palette pal,
            NoteData noteDiary, NoteData noteCalendarClue, ItemData itemBattery, ItemData itemCassette,
            AudioClip sfxCreak, AudioClip sfxClick, AudioClip sfxCrt,
            out DoorInteractable mainDoor, out CeilingFanSpinner livingFan, out CrtTvScareProp crtTv)
        {
            // Floors (1A Checkered, 1B Gach Bong)
            MakeFloor("Floor_Z1A_Bedroom", parent, new Vector3(-2f, 0f, 0f), new Vector3(6f, 0.1f, 8f), pal.FloorCheckered, FootstepSurface.Tile);
            MakeFloor("Floor_Z1B_Living", parent, new Vector3(4.5f, 0f, 0f), new Vector3(7f, 0.1f, 8f), pal.FloorGachBong, FootstepSurface.Tile);
            // Ceiling + Concrete beams
            MakeBox("Ceiling_Z1", parent, new Vector3(1.5f, 3.45f, 0f), new Vector3(13.2f, 0.1f, 8.2f), pal.CeilingConcrete, true);
            MakeBox("Beam_Z1_01", parent, new Vector3(1.5f, 3.25f, -1.5f), new Vector3(13f, 0.3f, 0.25f), pal.CeilingConcrete, true);
            MakeBox("Beam_Z1_02", parent, new Vector3(1.5f, 3.25f, 1.5f), new Vector3(13f, 0.3f, 0.25f), pal.CeilingConcrete, true);

            // Outer walls
            MakeBox("Wall_Z1_Back", parent, new Vector3(1.5f, 1.7f, -4f), new Vector3(13.2f, 3.4f, 0.2f), pal.WallPlasterOld, true);
            MakeBox("Wall_Z1_Right", parent, new Vector3(8f, 1.7f, 0f), new Vector3(0.2f, 3.4f, 8.2f), pal.WallPlasterOld, true);

            // Left wall with barred window (X=-5, Z[-1.2..1.2], Y[1.0..2.3])
            MakeBox("Wall_Z1_Left_Bot", parent, new Vector3(-5f, 0.5f, 0f), new Vector3(0.2f, 1.0f, 8.2f), pal.WallDadoGreen, true);
            MakeBox("Wall_Z1_Left_Top", parent, new Vector3(-5f, 2.85f, 0f), new Vector3(0.2f, 1.1f, 8.2f), pal.WallPlasterOld, true);
            MakeBox("Wall_Z1_Left_Back", parent, new Vector3(-5f, 1.65f, -2.6f), new Vector3(0.2f, 1.3f, 2.8f), pal.WallPlasterOld, true);
            MakeBox("Wall_Z1_Left_Front", parent, new Vector3(-5f, 1.65f, 2.6f), new Vector3(0.2f, 1.3f, 2.8f), pal.WallPlasterOld, true);
            BuildBarredWindow("Win_Z1_Bedroom", parent, new Vector3(-5f, 1.65f, 0f), 2.4f, 1.3f, true, pal);
            // Ao ba ba trang treo khung cua so
            GameObject aoBaBa = MakePropRoot("Prop_AoBaBa_Window", parent, new Vector3(-4.82f, 1.68f, 0.95f));
            MakeVisualPart("Dress", aoBaBa.transform, PrimitiveType.Cube, Vector3.zero, Vector3.zero, new Vector3(0.04f, 0.85f, 0.34f), pal.FabricWhiteSheer);

            // Partition between 1A & 1B (X=1) with open archway Z[-1.0..1.0] & colorful plastic bead curtain!
            MakeBox("Wall_Z1_Mid_Back", parent, new Vector3(1f, 1.7f, -2.5f), new Vector3(0.2f, 3.4f, 3f), pal.WallPlasterOld, true);
            MakeBox("Wall_Z1_Mid_Front", parent, new Vector3(1f, 1.7f, 2.5f), new Vector3(0.2f, 3.4f, 3f), pal.WallPlasterOld, true);
            MakeBox("Wall_Z1_Mid_Top", parent, new Vector3(1f, 2.85f, 0f), new Vector3(0.2f, 1.1f, 2f), pal.WallPlasterOld, true);
            GameObject beadCurtain = MakePropRoot("Prop_PlasticBeadCurtain", parent, new Vector3(1f, 2.25f, 0f));
            for (int i = 0; i < 9; i++)
            {
                float zOff = -0.8f + i * 0.2f;
                Material m = (i % 3 == 0) ? pal.PlasticRed : (i % 3 == 1 ? pal.AltarYellow : pal.WallTealMold);
                MakeVisualPart("Strand_" + i, beadCurtain.transform, PrimitiveType.Cylinder, new Vector3(0f, -0.45f, zOff), Vector3.zero, new Vector3(0.025f, 0.45f, 0.025f), m);
            }

            // Front wall dividing Zone 1 from Zone 2 (Z=4), doorway at X[1.5..2.6], Y[0..2.3]
            MakeBox("Wall_Z1_Front_L", parent, new Vector3(-1.75f, 1.7f, 4f), new Vector3(6.5f, 3.4f, 0.2f), pal.WallPlasterOld, true);
            MakeBox("Wall_Z1_Front_R", parent, new Vector3(5.3f, 1.7f, 4f), new Vector3(5.4f, 3.4f, 0.2f), pal.WallPlasterOld, true);
            MakeBox("Wall_Z1_Front_Top", parent, new Vector3(2.05f, 2.85f, 4f), new Vector3(1.1f, 1.1f, 0.2f), pal.WallPlasterOld, true);
            BuildDoorFrame("Frame_Z1_MainDoor", parent, new Vector3(2.05f, 0f, 4f), 1.1f, 2.3f, pal.WoodDark);

            // Main Door (locked by Padlock 1994)
            mainDoor = BuildDoor("Door_Z1_ToHallway", gpRoot, new Vector3(1.5f, 0f, 4f), 1.1f, 2.3f, pal.WoodDark,
                lockedByPuzzle: true, keyItem: null, sfxCreak: sfxCreak, saveId: "dt_door_z1_main");

            // Padlock 1994 placed right next to the main door in Zone 1B (X=2.88, Y=1.25, Z=3.84)
            BuildPadlock("Padlock_Z1_Main", gpRoot, new Vector3(2.88f, 1.25f, 3.84f), "1994", pal, sfxClick, mainDoor);

            // === Zone 1A Props ===
            // Bed with sheer transparent mosquito net (giường gỗ giăng mùng trắng bán trong suốt + chiếu cói đỏ)
            GameObject bed = MakePropRoot("Prop_BedWithMosquitoNet", parent, new Vector3(-3.6f, 0f, -2.2f));
            MakeBox("BedFrame", bed.transform, new Vector3(0f, 0.22f, 0f), new Vector3(1.7f, 0.3f, 2.2f), pal.WoodDark, true);
            MakeVisualPart("RedMat", bed.transform, PrimitiveType.Cube, new Vector3(0f, 0.39f, 0f), Vector3.zero, new Vector3(1.58f, 0.04f, 2.08f), pal.FabricRed);
            MakeVisualPart("NetTop", bed.transform, PrimitiveType.Cube, new Vector3(0f, 1.72f, 0f), Vector3.zero, new Vector3(1.72f, 0.02f, 2.22f), pal.MosquitoNet);
            MakeVisualPart("NetSideF", bed.transform, PrimitiveType.Cube, new Vector3(0.86f, 1.05f, 0f), Vector3.zero, new Vector3(0.02f, 1.35f, 2.2f), pal.MosquitoNet);
            MakeVisualPart("NetSideR", bed.transform, PrimitiveType.Cube, new Vector3(0f, 1.05f, 1.1f), Vector3.zero, new Vector3(1.7f, 1.35f, 0.02f), pal.MosquitoNet);

            // Hammock (võng xếp miền Tây) đặt gọn giữa phòng ngủ không vướng bàn
            GameObject hammock = MakePropRoot("Prop_Hammock_MienTay", parent, new Vector3(-1.8f, 0f, -2.6f));
            MakeVisualPart("FrameL", hammock.transform, PrimitiveType.Cylinder, new Vector3(-0.9f, 0.45f, 0f), new Vector3(0f, 0f, -22f), new Vector3(0.04f, 0.5f, 0.04f), pal.IronDark);
            MakeVisualPart("FrameR", hammock.transform, PrimitiveType.Cylinder, new Vector3(0.9f, 0.45f, 0f), new Vector3(0f, 0f, 22f), new Vector3(0.04f, 0.5f, 0.04f), pal.IronDark);
            MakeVisualPart("Cloth", hammock.transform, PrimitiveType.Cube, new Vector3(0f, 0.52f, 0f), Vector3.zero, new Vector3(1.55f, 0.06f, 0.58f), pal.WallDadoGreen);

            // Desk with 4 sturdy wooden legs, red food cover (lồng bàn nhựa đỏ), thermos, and Diary Note
            MakeBox("Desk_Z1A_Top", parent, new Vector3(-4.1f, 0.78f, 2.6f), new Vector3(1.2f, 0.06f, 0.75f), pal.WoodDark, true);
            MakeVisualPart("Desk_LegFL", parent, PrimitiveType.Cube, new Vector3(-4.64f, 0.39f, 2.28f), Vector3.zero, new Vector3(0.06f, 0.78f, 0.06f), pal.WoodDark);
            MakeVisualPart("Desk_LegFR", parent, PrimitiveType.Cube, new Vector3(-3.56f, 0.39f, 2.28f), Vector3.zero, new Vector3(0.06f, 0.78f, 0.06f), pal.WoodDark);
            MakeVisualPart("Desk_LegBL", parent, PrimitiveType.Cube, new Vector3(-4.64f, 0.39f, 2.92f), Vector3.zero, new Vector3(0.06f, 0.78f, 0.06f), pal.WoodDark);
            MakeVisualPart("Desk_LegBR", parent, PrimitiveType.Cube, new Vector3(-3.56f, 0.39f, 2.92f), Vector3.zero, new Vector3(0.06f, 0.78f, 0.06f), pal.WoodDark);
            MakeVisualPart("LongBanDo", parent, PrimitiveType.Sphere, new Vector3(-4.4f, 0.85f, 2.65f), Vector3.zero, new Vector3(0.42f, 0.22f, 0.42f), pal.PlasticRed);
            MakeVisualPart("PhichNuoc", parent, PrimitiveType.Cylinder, new Vector3(-3.72f, 0.96f, 2.75f), Vector3.zero, new Vector3(0.11f, 0.16f, 0.11f), pal.PlasticRed);
            BuildNotePickup("Note_Z1_Diary1994", gpRoot, new Vector3(-3.95f, 0.84f, 2.4f), noteDiary, pal);

            // Guitar on wall + Ong Dia floor altar
            GameObject guitar = MakePropRoot("Prop_Guitar_Wall", parent, new Vector3(-0.3f, 1.65f, -3.86f));
            MakeVisualPart("Body", guitar.transform, PrimitiveType.Sphere, new Vector3(0f, -0.15f, 0f), Vector3.zero, new Vector3(0.36f, 0.46f, 0.1f), pal.CandleRed);
            MakeVisualPart("Neck", guitar.transform, PrimitiveType.Cube, new Vector3(0f, 0.28f, 0f), Vector3.zero, new Vector3(0.07f, 0.52f, 0.04f), pal.WoodDark);

            GameObject ongDia = MakePropRoot("Prop_BanThoOngDia", parent, new Vector3(0.35f, 0f, -3.55f));
            MakeBox("ShrineBox", ongDia.transform, new Vector3(0f, 0.34f, 0f), new Vector3(0.55f, 0.68f, 0.45f), pal.CandleRed, true);
            MakeCandleLight("Light_OngDiaRed", ongDia.transform, new Vector3(0f, 0.45f, 0.15f), new Color(1f, 0.22f, 0.12f), 1.5f, 3.8f);

            // Pedestal + Inspectable Old Statue (code 1994 underneath!)
            MakeBox("Pedestal_Z1_Statue", parent, new Vector3(-1.3f, 0.37f, 2.5f), new Vector3(0.65f, 0.74f, 0.65f), pal.WoodDark, true);
            BuildInspectableStatue("Tuong_Go_Co", gpRoot, new Vector3(-1.3f, 0.74f, 2.5f), pal);

            // Warm bedroom lamp
            MakeCandleLight("Light_Z1A_WarmLamp", parent, new Vector3(-3.9f, 1.35f, 2.5f), new Color(1f, 0.72f, 0.38f), 2.4f, 6.2f);
            // Moonlight outside bedroom window
            MakeSpotLight("Light_Z1A_Moon", parent, new Vector3(-6.2f, 2.2f, 0f), Quaternion.Euler(22f, 90f, 0f), new Color(0.38f, 0.56f, 0.88f), 18f, 12f, 75f);

            // === Zone 1B Props (Phòng khách 90s) ===
            // Ceiling Fan (CeilingFanSpinner) + Switch
            livingFan = BuildCeilingFan("CeilingFan_Z1B", gpRoot, new Vector3(4.5f, 3.38f, 0f), pal);
            BuildWallSwitch("Switch_Z1B_Fan", gpRoot, new Vector3(3.55f, 1.25f, 3.88f), livingFan, null,
                "[E] Bật quạt trần", "[E] Tắt quạt trần", sfxClick, pal);

            // TV Cabinet + CRT TV (CrtTvScareProp) + Cassette Tape + Calendar Clue Note
            MakeBox("Cabinet_Z1B_TV", parent, new Vector3(7.35f, 0.48f, -0.5f), new Vector3(0.75f, 0.96f, 1.8f), pal.WoodDark, true);
            crtTv = BuildCrtTv("Prop_CRT_TV_Z1B", gpRoot, new Vector3(7.35f, 1.22f, -0.5f), pal, sfxCrt);
            BuildItemPickup("Pickup_Z1B_Cassette", gpRoot, new Vector3(7.25f, 1.02f, 0.15f), itemCassette, "dt_pickup_cassette", pal.IronDark, inspectBeforePickup: true);
            BuildNotePickup("Note_Z1B_CalendarClue", gpRoot, new Vector3(7.25f, 0.99f, -1.12f), noteCalendarClue, pal);

            // Round Feast Table (Mâm cỗ trái cây miền Tây) + Battery pickup
            MakeVisualPart("TableTop", parent, PrimitiveType.Cylinder, new Vector3(4.6f, 0.75f, -0.6f), Vector3.zero, new Vector3(1.35f, 0.04f, 1.35f), pal.FabricRed);
            MakeBox("TableBase", parent, new Vector3(4.6f, 0.37f, -0.6f), new Vector3(0.35f, 0.74f, 0.35f), pal.WoodDark, true);
            MakeVisualPart("FruitBowl", parent, PrimitiveType.Sphere, new Vector3(4.5f, 0.85f, -0.6f), Vector3.zero, new Vector3(0.35f, 0.16f, 0.35f), pal.AltarYellow);
            BuildItemPickup("Pickup_Z1B_Battery01", gpRoot, new Vector3(4.95f, 0.83f, -0.25f), itemBattery, "dt_pickup_bat01", pal.PlasticRed);
        }

        // =========================================================================
        // ZONE 2: HÀNH LANG CƯ XÁ & CẦU THANG (CỬA SẮT XẾP, HIỆN TRƯỜNG, RADIO)
        // =========================================================================
        private static void BuildZone2(
            Transform parent, Transform gpRoot, Palette pal,
            NoteData noteObituary, ItemData itemCassette, ItemData itemGardenKey, ItemData itemRoom301Key,
            AudioClip sfxBuzz, AudioClip sfxCreak, AudioClip sfxGate,
            AudioClip sfxRadStatic, AudioClip sfxRadClue, AudioClip sfxRadVoice, AudioClip sfxScare, AudioClip sfxClick,
            DoorInteractable mainDoor, CeilingFanSpinner livingFan, CrtTvScareProp crtTv,
            out SlidingIronGateInteractable parkingGate)
        {
            MakeFloor("Floor_Z2_Hallway", parent, new Vector3(5f, 0f, 9.5f), new Vector3(14f, 0.1f, 11f), pal.FloorConcrete, FootstepSurface.Concrete);
            MakeBox("Ceiling_Z2", parent, new Vector3(5f, 3.45f, 9.5f), new Vector3(14.2f, 0.1f, 11.2f), pal.CeilingConcrete, true);

            // North wall Z=15 with doorway to Zone 2B Room 301 at X[4.0..5.2]
            MakeBox("Wall_Z2_North_W", parent, new Vector3(1.0f, 1.7f, 15f), new Vector3(6.0f, 3.4f, 0.2f), pal.WallTealMold, true);
            MakeBox("Wall_Z2_North_E", parent, new Vector3(8.6f, 1.7f, 15f), new Vector3(6.8f, 3.4f, 0.2f), pal.WallTealMold, true);
            MakeBox("Wall_Z2_North_Top", parent, new Vector3(4.6f, 2.85f, 15f), new Vector3(1.2f, 1.1f, 0.2f), pal.WallTealMold, true);
            BuildDoor("Door_Z2_ToRoom301", gpRoot, new Vector3(4.0f, 0f, 15f), 1.2f, 2.3f, pal.WoodDark,
                lockedByPuzzle: false, keyItem: itemRoom301Key, sfxCreak: sfxCreak, saveId: "dt_door_z2_room301", rotY: 0f);
            // West wall X=-2 (doorway to Zone 3 Kitchen at Z[8..9.2])
            MakeBox("Wall_Z2_West_S", parent, new Vector3(-2f, 1.7f, 6f), new Vector3(0.2f, 3.4f, 4f), pal.WallTealMold, true);
            MakeBox("Wall_Z2_West_N", parent, new Vector3(-2f, 1.7f, 12.1f), new Vector3(0.2f, 3.4f, 5.8f), pal.WallTealMold, true);
            MakeBox("Wall_Z2_West_Top", parent, new Vector3(-2f, 2.85f, 8.6f), new Vector3(0.2f, 1.1f, 1.2f), pal.WallTealMold, true);
            BuildDoor("Door_Z2_ToKitchen", gpRoot, new Vector3(-2f, 0f, 8f), 1.2f, 2.3f, pal.WoodDark,
                lockedByPuzzle: false, keyItem: null, sfxCreak: sfxCreak, saveId: "dt_door_z2_kitchen", rotY: -90f);

            // East wall X=12 (opening to Zone 6 Parking at Z[8.5..10.5] blocked by SlidingIronGate, sealed cleanly to Z=16.1!)
            MakeBox("Wall_Z2_East_S", parent, new Vector3(12f, 1.7f, 6.25f), new Vector3(0.2f, 3.4f, 4.5f), pal.WallTealMold, true);
            MakeBox("Wall_Z2_East_N", parent, new Vector3(12f, 1.7f, 13.3f), new Vector3(0.2f, 3.4f, 5.6f), pal.WallTealMold, true);
            MakeBox("Wall_Z2_East_Top", parent, new Vector3(12f, 2.85f, 9.5f), new Vector3(0.2f, 1.1f, 2.0f), pal.WallTealMold, true);

            // South wall extension X[8..12] at Z=4
            MakeBox("Wall_Z2_South_Ext", parent, new Vector3(10f, 1.7f, 4f), new Vector3(4.2f, 3.4f, 0.2f), pal.WallTealMold, true);

            // Hand-painted wall sign "BÃI GIỮ XE ->"
            MakeWallSign("Sign_BaiGiuXe", parent, new Vector3(9.5f, 1.95f, 14.88f), Vector3.zero, "BÃI GIỮ XE\nđi lối này →", new Color(0.55f, 0.12f, 0.08f));
            BuildNoticeBoardZ2(parent, new Vector3(6.3f, 1.65f, 14.87f), pal);

            // Decorative Sliding Iron Gate (Apt 302) + Interactive Gate to Zone 6 Parking (Room 301 doorway left completely clear!)
            BuildDecorativeIronGate("Gate_Z2_Apt302", parent, new Vector3(7.8f, 0f, 14.85f), 1.4f, 2.3f, pal.IronGateRusty);
            parkingGate = BuildSlidingIronGate("Gate_Z2_ToParking", gpRoot, new Vector3(12f, 0f, 9.5f), 90f, 2.0f, 2.3f,
                pal.IronGateRusty, lockedByPuzzle: false, keyItem: null, sfxGate: sfxGate, saveId: "dt_gate_to_parking");

            // Hallway Crime Scene (Chiếu cói đỏ phủ hình người, dưa hấu, bát hương, ghế nhựa đỏ + RadioTunerPuzzle)
            GameObject sceneProp = MakePropRoot("Prop_HallwayCrimeScene", parent, new Vector3(3.2f, 0.05f, 10.2f));
            MakeVisualPart("RedMatCover", sceneProp.transform, PrimitiveType.Cube, new Vector3(0f, 0.12f, 0f), new Vector3(0f, 12f, 0f), new Vector3(1.65f, 0.22f, 0.95f), pal.FabricRed);
            MakeVisualPart("Watermelon", sceneProp.transform, PrimitiveType.Sphere, new Vector3(-0.95f, 0.18f, 0.25f), Vector3.zero, new Vector3(0.28f, 0.26f, 0.34f), pal.FoliageDark);
            MakeVisualPart("IncenseBowl", sceneProp.transform, PrimitiveType.Cylinder, new Vector3(0.95f, 0.14f, -0.35f), Vector3.zero, new Vector3(0.22f, 0.14f, 0.22f), pal.ClayPot);
            MakeVisualPart("RedStool", sceneProp.transform, PrimitiveType.Cube, new Vector3(1.1f, 0.22f, 0.45f), Vector3.zero, new Vector3(0.36f, 0.44f, 0.36f), pal.PlasticRed);

            // RadioTunerPuzzle sitting on the red plastic stool with real Vietnamese clue voice!
            BuildRadioTuner("Radio_Z2_Hallway", gpRoot, new Vector3(4.3f, 0.56f, 10.65f), itemCassette, pal, sfxRadStatic, sfxRadClue, sfxRadVoice, sfxClick);

            // Note Obituary posted on wall
            BuildNotePickup("Note_Z2_Obituary", gpRoot, new Vector3(0.6f, 1.45f, 14.85f), noteObituary, pal, rotX: 90f);

            // Wall shrine with eerie red light + Garden Gate Key resting on shelf!
            MakeBox("Shrine_Z2_Wall", parent, new Vector3(0.2f, 1.5f, 4.3f), new Vector3(0.55f, 0.06f, 0.35f), pal.WoodDark, true);
            MakeCandleLight("Light_Z2_ShrineRed", parent, new Vector3(0.2f, 1.75f, 4.4f), new Color(1f, 0.16f, 0.1f), 1.8f, 4.5f);
            BuildItemPickup("Pickup_Z2_GardenKey", gpRoot, new Vector3(0.2f, 1.56f, 4.3f), itemGardenKey, "dt_pickup_garden_key", pal.IronDark);

            // Flickering fluorescent light in hallway
            FlickeringLight hallFlicker = BuildFlickeringLight("Light_Z2_Fluorescent", gpRoot, new Vector3(5.0f, 3.25f, 9.5f), pal, sfxBuzz, startPowered: true);

            // Ao Dai Ghost at end of Zone 2 hallway + ScareTrigger
            GhostEventController z2Ghost = BuildGhost("Ghost_Z2_Hallway", gpRoot, new Vector3(9.8f, 0f, 11.2f), -90f, pal, sfxScare, GhostScenarioType.PeekAndVanish);
            BuildScareTrigger("Scare_Z2_Hallway", gpRoot, new Vector3(2.2f, 1.2f, 7.2f), new Vector3(3.2f, 2.4f, 1.8f), "dt_scare_z2",
                new Action[] {
                    () => { /* wired via UnityEvent below */ }
                }, crtTv, livingFan, hallFlicker, z2Ghost, parkingGate);
        }

        // =========================================================================
        // ZONE 2B: PHÒNG 301 — CĂN HỘ BÀ TƯ (X[2..8], Z[15..21])
        // =========================================================================
        private static void BuildZone2B(
            Transform parent, Transform gpRoot, Palette pal,
            ItemData itemUtDoll, NoteData noteMrsTuLetter, AudioClip sfxClick, AudioClip sfxScare)
        {
            MakeFloor("Floor_Z2B_Room301", parent, new Vector3(5f, 0f, 18f), new Vector3(6f, 0.1f, 6f), pal.FloorGachBong, FootstepSurface.Tile);
            MakeBox("Ceiling_Z2B", parent, new Vector3(5f, 3.35f, 18f), new Vector3(6.2f, 0.1f, 6.2f), pal.CeilingConcrete, true);
            MakeBox("Wall_Z2B_West", parent, new Vector3(2f, 1.65f, 18f), new Vector3(0.2f, 3.3f, 6.2f), pal.WallTealMold, true);
            MakeBox("Wall_Z2B_East", parent, new Vector3(8f, 1.65f, 18f), new Vector3(0.2f, 3.3f, 6.2f), pal.WallTealMold, true);
            MakeBox("Wall_Z2B_North", parent, new Vector3(5f, 1.65f, 21f), new Vector3(6.2f, 3.3f, 0.2f), pal.WallTealMold, true);

            MakeWallSign("Sign_Phong301", parent, new Vector3(4.6f, 2.55f, 14.88f), Vector3.zero, "PHÒNG 301", new Color(0.85f, 0.78f, 0.55f));
            MakeCandleLight("Light_Z2B_Warm", parent, new Vector3(5f, 2.6f, 18f), new Color(1f, 0.72f, 0.40f), 1.8f, 7.0f);

            // Small wooden table (with 4 legs!) & chair in Room 301
            MakeBox("Table_Z2B_Tea", parent, new Vector3(5.0f, 0.65f, 19.6f), new Vector3(1.1f, 0.08f, 0.7f), pal.WoodDark, true);
            MakeVisualPart("TableZ2B_Leg1", parent, PrimitiveType.Cube, new Vector3(4.52f, 0.32f, 19.30f), Vector3.zero, new Vector3(0.06f, 0.64f, 0.06f), pal.WoodDark);
            MakeVisualPart("TableZ2B_Leg2", parent, PrimitiveType.Cube, new Vector3(5.48f, 0.32f, 19.30f), Vector3.zero, new Vector3(0.06f, 0.64f, 0.06f), pal.WoodDark);
            MakeVisualPart("TableZ2B_Leg3", parent, PrimitiveType.Cube, new Vector3(4.52f, 0.32f, 19.90f), Vector3.zero, new Vector3(0.06f, 0.64f, 0.06f), pal.WoodDark);
            MakeVisualPart("TableZ2B_Leg4", parent, PrimitiveType.Cube, new Vector3(5.48f, 0.32f, 19.90f), Vector3.zero, new Vector3(0.06f, 0.64f, 0.06f), pal.WoodDark);
            MakeVisualPart("Chair_Z2B", parent, PrimitiveType.Cube, new Vector3(4.2f, 0.25f, 19.6f), Vector3.zero, new Vector3(0.45f, 0.5f, 0.45f), pal.WoodDark);

            // Peephole from Zone 2 hallway looking into Room 301 (triggers Mrs Tu ghost silhouette on first peek!)
            GhostEventController mrsTuGhost = BuildGhost("Ghost_Z2B_MrsTu", gpRoot, new Vector3(5.2f, 0f, 18.8f), 180f, pal, sfxScare, GhostScenarioType.FlashAppear);
            GameObject peepGo = new GameObject("Peephole_Z2_Room301");
            peepGo.layer = _layerInteractable;
            peepGo.transform.SetParent(gpRoot, false);
            peepGo.transform.position = new Vector3(3.75f, 1.48f, 14.82f);
            BoxCollider peepBc = peepGo.AddComponent<BoxCollider>();
            peepBc.size = new Vector3(0.42f, 0.42f, 0.28f);
            MakeVisualPart("BrassRing", peepGo.transform, PrimitiveType.Cylinder, Vector3.zero, new Vector3(90f, 0f, 0f), new Vector3(0.08f, 0.02f, 0.08f), pal.Brass);
            GameObject peepView = new GameObject("PeekView");
            peepView.transform.SetParent(peepGo.transform, false);
            peepView.transform.position = new Vector3(4.6f, 0.0f, 15.35f);
            peepView.transform.rotation = Quaternion.identity;
            PeepholeInteractable peep = peepGo.AddComponent<PeepholeInteractable>();
            SetSerializedString(peep, "saveUniqueId", "dt_peep_z2_301");
            SetSerializedString(peep, "promptText", "[E] Nhìn qua lỗ khóa Phòng 301");
            SetSerializedObject(peep, "peekViewPoint", peepView.transform);
            SerializedObject peepSo = new SerializedObject(peep);
            var peepEvtField = typeof(PeepholeInteractable).GetField("onPeekFirstTime", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (peepEvtField != null && peepEvtField.GetValue(peep) is UnityEvent peepEvt)
            {
                UnityEditor.Events.UnityEventTools.AddPersistentListener(peepEvt, mrsTuGhost.TriggerGhost);
            }

            // Secret Compartment Rewards (initially inactive until ClockPuzzle solved at 02:15!)
            GameObject clockRewards = new GameObject("ClockRewards_Z2B");
            clockRewards.transform.SetParent(gpRoot, false);
            clockRewards.SetActive(false);
            BuildItemPickup("Pickup_Z2B_UtDoll", clockRewards.transform, new Vector3(6.6f, 0.85f, 18.0f), itemUtDoll, "dt_pickup_ut_doll", pal.FabricRed, inspectBeforePickup: true);
            BuildNotePickup("Note_Z2B_MrsTuLetter", clockRewards.transform, new Vector3(6.6f, 0.85f, 18.45f), noteMrsTuLetter, pal);

            // Grandfather Clock Puzzle ("02:15") on East wall of Room 301
            GameObject clockGo = new GameObject("ClockPuzzle_Z2B");
            clockGo.layer = _layerInteractable;
            clockGo.transform.SetParent(gpRoot, false);
            clockGo.transform.position = new Vector3(7.35f, 0f, 18.0f);
            clockGo.transform.rotation = Quaternion.Euler(0f, -90f, 0f);
            BoxCollider clockBc = clockGo.AddComponent<BoxCollider>();
            clockBc.center = new Vector3(0f, 1.1f, 0f);
            clockBc.size = new Vector3(0.75f, 2.2f, 0.55f);

            MakeVisualPart("Case", clockGo.transform, PrimitiveType.Cube, new Vector3(0f, 1.05f, 0f), Vector3.zero, new Vector3(0.62f, 2.1f, 0.42f), pal.WoodDark);
            MakeVisualPart("Dial", clockGo.transform, PrimitiveType.Cylinder, new Vector3(0f, 1.62f, 0.21f), new Vector3(90f, 0f, 0f), new Vector3(0.42f, 0.02f, 0.42f), pal.FabricWhiteSheer);
            // Dial numbers 12, 3 (right from viewer = -X), 6, 9 (left from viewer = +X)
            string[] clockLabels = { "12", "3", "6", "9" };
            Vector3[] clockOffsets = { new Vector3(0f, 1.77f, 0.232f), new Vector3(-0.15f, 1.62f, 0.232f), new Vector3(0f, 1.47f, 0.232f), new Vector3(0.15f, 1.62f, 0.232f) };
            for (int c = 0; c < 4; c++)
            {
                GameObject numGo = new GameObject("ClockNum_" + clockLabels[c]);
                numGo.transform.SetParent(clockGo.transform, false);
                numGo.transform.localPosition = clockOffsets[c];
                numGo.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                TextMeshPro nTmp = numGo.AddComponent<TextMeshPro>();
                nTmp.text = clockLabels[c];
                nTmp.fontSize = 0.6f;
                nTmp.fontStyle = FontStyles.Bold;
                nTmp.alignment = TextAlignmentOptions.Center;
                nTmp.color = new Color(0.12f, 0.08f, 0.06f, 1f);
            }
            GameObject hourPivot = new GameObject("HourHandPivot");
            hourPivot.transform.SetParent(clockGo.transform, false);
            hourPivot.transform.localPosition = new Vector3(0f, 1.62f, 0.23f);
            MakeVisualPart("HourHand", hourPivot.transform, PrimitiveType.Cube, new Vector3(0f, 0.06f, 0f), Vector3.zero, new Vector3(0.025f, 0.12f, 0.015f), pal.IronDark);
            GameObject minPivot = new GameObject("MinuteHandPivot");
            minPivot.transform.SetParent(clockGo.transform, false);
            minPivot.transform.localPosition = new Vector3(0f, 1.62f, 0.245f);
            MakeVisualPart("MinHand", minPivot.transform, PrimitiveType.Cube, new Vector3(0f, 0.085f, 0f), Vector3.zero, new Vector3(0.018f, 0.17f, 0.012f), pal.CandleRed);

            GameObject clockFocus = new GameObject("ClockFocusPoint");
            clockFocus.transform.SetParent(clockGo.transform, false);
            clockFocus.transform.localPosition = new Vector3(0f, 1.58f, 1.05f);
            clockFocus.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);

            ClockPuzzle clockPuzzle = clockGo.AddComponent<ClockPuzzle>();
            SetSerializedString(clockPuzzle, "saveUniqueId", "dt_clock_z2b");
            SetSerializedObject(clockPuzzle, "cameraFocusPoint", clockFocus.transform);
            SetSerializedObject(clockPuzzle, "hourHandTransform", hourPivot.transform);
            SetSerializedObject(clockPuzzle, "minuteHandTransform", minPivot.transform);
            SetSerializedObject(clockPuzzle, "secretCompartmentReward", clockRewards);
            SetSerializedObject(clockPuzzle, "tickSfx", sfxClick);
        }

        // =========================================================================
        // ZONE 3A (GIAN BẾP QUÊ) & ZONE 3B (NGÕ HẸP DÂY CHỈ ĐỎ + RỐI GỖ DỊCH CHUYỂN)
        // =========================================================================
        private static void BuildZone3(
            Transform parent, Transform gpRoot, Palette pal,
            NoteData noteKitchen, ItemData itemScissors, ItemData itemIncense, ItemData itemMatches, ItemData itemWitness1,
            AudioClip sfxSnip, AudioClip sfxDrip, AudioClip sfxStatueCrk, AudioClip sfxCreak,
            out RedThreadBarrierInteractable redBarrier)
        {
            // Zone 3A Kitchen: X[-10..-2], Z[6..14]
            MakeFloor("Floor_Z3A_Kitchen", parent, new Vector3(-6f, 0f, 10f), new Vector3(8f, 0.1f, 8f), pal.FloorWood, FootstepSurface.Wood);
            MakeBox("Ceiling_Z3A", parent, new Vector3(-6f, 3.35f, 10f), new Vector3(8.2f, 0.1f, 8.2f), pal.WallBambooWood, true);
            MakeBox("Wall_Z3A_South", parent, new Vector3(-6f, 1.65f, 6f), new Vector3(8.2f, 3.3f, 0.2f), pal.WallRawBrick, true);
            MakeBox("Wall_Z3A_West", parent, new Vector3(-10f, 1.65f, 10f), new Vector3(0.2f, 3.3f, 8.2f), pal.WallBambooWood, true);
            // North wall Z=14 opens to narrow alley X[-7.5..-5.5]
            MakeBox("Wall_Z3A_North_L", parent, new Vector3(-8.75f, 1.65f, 14f), new Vector3(2.5f, 3.3f, 0.2f), pal.WallRawBrick, true);
            MakeBox("Wall_Z3A_North_R", parent, new Vector3(-3.75f, 1.65f, 14f), new Vector3(3.5f, 3.3f, 0.2f), pal.WallRawBrick, true);
            MakeBox("Wall_Z3A_North_Top", parent, new Vector3(-6.5f, 2.85f, 14f), new Vector3(2.0f, 1.0f, 0.2f), pal.WallRawBrick, true);

            // Kitchen Props: Lu/Khạp nước mưa, chum vại bịt vải, bàn bếp quê & đèn dầu
            for (int i = 0; i < 3; i++)
            {
                GameObject jar = MakePropRoot("Prop_ClayJar_" + i, parent, new Vector3(-9.2f, 0f, 7.4f + i * 1.15f));
                MakeVisualPart("Pot", jar.transform, PrimitiveType.Sphere, new Vector3(0f, 0.42f, 0f), Vector3.zero, new Vector3(0.68f, 0.82f, 0.68f), pal.ClayPot);
                MakeVisualPart("ClothLid", jar.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.80f, 0f), Vector3.zero, new Vector3(0.45f, 0.05f, 0.45f), pal.FabricWhiteSheer);
            }

            MakeBox("Table_Z3A_Kitchen", parent, new Vector3(-5.2f, 0.78f, 10.2f), new Vector3(1.6f, 0.08f, 0.9f), pal.WoodDark, true);
            MakeVisualPart("KitchenLegFL", parent, PrimitiveType.Cube, new Vector3(-5.92f, 0.39f, 9.82f), Vector3.zero, new Vector3(0.07f, 0.78f, 0.07f), pal.WoodDark);
            MakeVisualPart("KitchenLegFR", parent, PrimitiveType.Cube, new Vector3(-4.48f, 0.39f, 9.82f), Vector3.zero, new Vector3(0.07f, 0.78f, 0.07f), pal.WoodDark);
            MakeVisualPart("KitchenLegBL", parent, PrimitiveType.Cube, new Vector3(-5.92f, 0.39f, 10.58f), Vector3.zero, new Vector3(0.07f, 0.78f, 0.07f), pal.WoodDark);
            MakeVisualPart("KitchenLegBR", parent, PrimitiveType.Cube, new Vector3(-4.48f, 0.39f, 10.58f), Vector3.zero, new Vector3(0.07f, 0.78f, 0.07f), pal.WoodDark);
            MakeBox("Shelf_Z3A_Brick", parent, new Vector3(-4.2f, 0.85f, 6.45f), new Vector3(2.4f, 0.08f, 0.65f), pal.WoodDark, true);
            MakeVisualPart("ShelfLegL", parent, PrimitiveType.Cube, new Vector3(-5.25f, 0.42f, 6.7f), Vector3.zero, new Vector3(0.07f, 0.84f, 0.07f), pal.WoodDark);
            MakeVisualPart("ShelfLegR", parent, PrimitiveType.Cube, new Vector3(-3.15f, 0.42f, 6.7f), Vector3.zero, new Vector3(0.07f, 0.84f, 0.07f), pal.WoodDark);
            MakeCandleLight("Light_Z3A_OilLamp", parent, new Vector3(-5.5f, 1.08f, 10.2f), new Color(1f, 0.62f, 0.24f), 2.8f, 7.5f);

            BuildNotePickup("Note_Z3_Kitchen", gpRoot, new Vector3(-5.0f, 0.85f, 10.2f), noteKitchen, pal);
            // Scissors resting flush on the middle clay jar lid (-9.2, 0.86, 8.55) with real scissors silhouette!
            BuildScissorsPickup("Pickup_Z3_Scissors", gpRoot, new Vector3(-9.2f, 0.865f, 8.55f), itemScissors, "dt_pickup_scissors", pal);
            BuildItemPickup("Pickup_Z3_Incense", gpRoot, new Vector3(-4.2f, 0.94f, 6.45f), itemIncense, "dt_pickup_incense", pal.CandleRed);
            BuildItemPickup("Pickup_Z3_Witness1", gpRoot, new Vector3(-3.45f, 0.96f, 6.45f), itemWitness1, "dt_pickup_witness1", pal.CandleRed, inspectBeforePickup: true);
            BuildItemPickup("Pickup_Z3_Matches", gpRoot, new Vector3(-5.65f, 0.85f, 10.35f), itemMatches, "dt_pickup_matches", pal.PlasticRed);

            // Zone 3B Narrow Red-Thread Alley: X[-7.5..-5.5], Z[14..21]
            MakeFloor("Floor_Z3B_Alley", parent, new Vector3(-6.5f, 0f, 17.5f), new Vector3(2.0f, 0.1f, 7f), pal.FloorConcrete, FootstepSurface.Concrete);
            MakeBox("Ceiling_Z3B", parent, new Vector3(-6.5f, 3.25f, 17.5f), new Vector3(2.2f, 0.1f, 7.2f), pal.CeilingConcrete, true);
            MakeBox("Wall_Z3B_West", parent, new Vector3(-7.5f, 1.6f, 17.5f), new Vector3(0.2f, 3.2f, 7.2f), pal.WallRawBrick, true);
            MakeBox("Wall_Z3B_East", parent, new Vector3(-5.5f, 1.6f, 17.5f), new Vector3(0.2f, 3.2f, 7.2f), pal.WallRawBrick, true);

            // Red Thread Barrier (RedThreadBarrierInteractable)
            redBarrier = BuildRedThreadBarrier("Barrier_Z3B_RedThreads", gpRoot, new Vector3(-6.5f, 1.25f, 17.2f), itemScissors, pal, sfxSnip);

            // Dripping faucet audio + eerie orange-red alley light
            GameObject dripGo = new GameObject("Audio_Z3B_WaterDrip");
            dripGo.transform.SetParent(gpRoot, false);
            dripGo.transform.position = new Vector3(-5.7f, 0.9f, 16.0f);
            DripWaterAudio drip = dripGo.AddComponent<DripWaterAudio>();
            SetSerializedObject(drip, "dripClip", sfxDrip);
            MakeCandleLight("Light_Z3B_AlleyRed", parent, new Vector3(-6.5f, 2.2f, 19.6f), new Color(1f, 0.30f, 0.10f), 2.5f, 7.0f);

            // Shifting Wooden Puppet in Alley (StatueShiftController)
            BuildShiftingPuppet("Puppet_Z3B_Shifter", gpRoot, new Vector3(-7.05f, 0f, 19.4f), 90f, pal, sfxStatueCrk, "dt_shift_alley_puppet");
        }

        // =========================================================================
        // ZONE 4: SÂN GẠCH TÀU NGOÀI TRỜI & BẾN NƯỚC VEN KÊNH ĐỒNG THÁP
        // =========================================================================
        private static void BuildZone4(
            Transform parent, Transform gpRoot, Palette pal,
            ItemData itemAltarKey, ItemData itemWaterCup, ItemData itemBattery,
            ItemData itemGardenKey, ItemData itemMatches,
            AudioClip ambIndoor, AudioClip ambOutdoor, AudioClip sfxScare, AudioClip sfxCreak, AudioClip sfxClick)
        {
            // Courtyard Wet Terracotta Tiles: X[-14..6], Z[21..35] (canal water on East side X[-1..6], Z[27..35])
            MakeFloor("Floor_Z4_Courtyard", parent, new Vector3(-7.5f, 0f, 28f), new Vector3(13f, 0.1f, 14f), pal.FloorGachTauWet, FootstepSurface.Tile);
            MakeFloor("Floor_Z4_EastApron", parent, new Vector3(2.5f, 0f, 24f), new Vector3(7f, 0.1f, 6f), pal.FloorGachTauWet, FootstepSurface.Tile);

            // Canal Water WITH solid safety floor collider underneath + invisible canal-edge guard rails (player can NEVER fall out of map!)
            MakeBox("Canal_WaterSurface", parent, new Vector3(2.5f, -0.35f, 31f), new Vector3(8.5f, 0.2f, 9.0f), pal.WaterCanal, true);
            MakeFloor("Dock_Z4_WoodPier", parent, new Vector3(0.6f, 0.03f, 30.2f), new Vector3(3.4f, 0.12f, 2.0f), pal.FloorWood, FootstepSurface.Wood);
            // 4 wooden pier posts into the water
            MakeVisualPart("PierPost1", parent, PrimitiveType.Cylinder, new Vector3(-0.85f, -0.2f, 29.35f), Vector3.zero, new Vector3(0.12f, 0.45f, 0.12f), pal.WoodDark);
            MakeVisualPart("PierPost2", parent, PrimitiveType.Cylinder, new Vector3( 2.15f, -0.2f, 29.35f), Vector3.zero, new Vector3(0.12f, 0.45f, 0.12f), pal.WoodDark);
            MakeVisualPart("PierPost3", parent, PrimitiveType.Cylinder, new Vector3(-0.85f, -0.2f, 31.05f), Vector3.zero, new Vector3(0.12f, 0.45f, 0.12f), pal.WoodDark);
            MakeVisualPart("PierPost4", parent, PrimitiveType.Cylinder, new Vector3( 2.15f, -0.2f, 31.05f), Vector3.zero, new Vector3(0.12f, 0.45f, 0.12f), pal.WoodDark);

            // Invisible canal edge blockers around the water (leaving dock walkway at X[-1..2.3], Z[29.2..31.2] completely open!)
            MakeInvisibleBlocker("CanalGuard_South", parent, new Vector3(2.5f, 1.2f, 27.05f), new Vector3(7.2f, 2.4f, 0.25f));
            MakeInvisibleBlocker("CanalGuard_WestS", parent, new Vector3(-0.95f, 1.2f, 28.1f), new Vector3(0.25f, 2.4f, 2.2f));
            MakeInvisibleBlocker("CanalGuard_WestN", parent, new Vector3(-0.95f, 1.2f, 33.1f), new Vector3(0.25f, 2.4f, 3.8f));
            MakeInvisibleBlocker("CanalGuard_PierN", parent, new Vector3(0.6f, 1.2f, 31.25f), new Vector3(3.4f, 2.4f, 0.2f));
            MakeInvisibleBlocker("CanalGuard_PierS", parent, new Vector3(0.6f, 1.2f, 29.15f), new Vector3(3.4f, 2.4f, 0.2f));
            MakeInvisibleBlocker("CanalGuard_PierE", parent, new Vector3(2.35f, 1.2f, 30.2f), new Vector3(0.2f, 2.4f, 2.2f));

            GameObject boat = MakePropRoot("Prop_XuongBaLa", gpRoot, new Vector3(3.4f, -0.20f, 30.4f));
            MakeVisualPart("Hull", boat.transform, PrimitiveType.Cube, Vector3.zero, new Vector3(0f, 14f, 0f), new Vector3(0.95f, 0.28f, 3.2f), pal.WoodDark);
            MakeVisualPart("Bench", boat.transform, PrimitiveType.Cube, new Vector3(0f, 0.12f, 0f), new Vector3(0f, 14f, 0f), new Vector3(0.85f, 0.05f, 0.28f), pal.WallBambooWood);
            boat.AddComponent<BoatGentleRock>();

            // Perimeter walls / fences keeping player cleanly inside Zone 4, with 2.4m bamboo gate opening to Backyard Garden (X=-14, Z[26.8..29.2])!
            MakeBox("Fence_Z4_West_S", parent, new Vector3(-14f, 1.3f, 23.9f), new Vector3(0.2f, 2.6f, 5.8f), pal.WallRawBrick, true);
            MakeBox("Fence_Z4_West_N", parent, new Vector3(-14f, 1.3f, 32.1f), new Vector3(0.2f, 2.6f, 5.8f), pal.WallRawBrick, true);
            MakeBox("Fence_Z4_West_PostS", parent, new Vector3(-14f, 1.25f, 26.8f), new Vector3(0.24f, 2.5f, 0.22f), pal.WoodDark, true);
            MakeBox("Fence_Z4_West_PostN", parent, new Vector3(-14f, 1.25f, 29.2f), new Vector3(0.24f, 2.5f, 0.22f), pal.WoodDark, true);
            BuildDoor("Gate_Z4_ToGarden", gpRoot, new Vector3(-14f, 0f, 26.9f), 2.2f, 1.85f, pal.WallBambooWood,
                lockedByPuzzle: false, keyItem: itemGardenKey, sfxCreak: sfxCreak, saveId: "dt_gate_z4_garden", rotY: -90f);

            MakeBox("Fence_Z4_SouthL", parent, new Vector3(-10.75f, 1.3f, 21f), new Vector3(6.5f, 2.6f, 0.2f), pal.WallRawBrick, true);
            MakeBox("Fence_Z4_SouthR", parent, new Vector3(0.25f, 1.3f, 21f), new Vector3(11.5f, 2.6f, 0.2f), pal.WallRawBrick, true);
            MakeBox("Fence_Z4_East", parent, new Vector3(6f, 1.3f, 28f), new Vector3(0.2f, 2.6f, 14.2f), pal.IronDark, true);
            MakeBox("Fence_Z4_NorthL", parent, new Vector3(-13f, 1.3f, 35f), new Vector3(2.2f, 2.6f, 0.2f), pal.WallRawBrick, true);
            MakeBox("Fence_Z4_NorthR", parent, new Vector3(1f, 1.3f, 35f), new Vector3(10.2f, 2.6f, 0.2f), pal.IronDark, true);

            // Bàn thờ Ông Thiên ngoài sân (Mekong Delta signature!) - Player lights incense with Matches!
            GameObject ongThien = MakePropRoot("Prop_BanThoOngThien", parent, new Vector3(-6.5f, 0f, 26.5f));
            MakeBox("Pillar", ongThien.transform, new Vector3(0f, 0.72f, 0f), new Vector3(0.22f, 1.44f, 0.22f), pal.WallPlasterOld, true);
            MakeBox("Table", ongThien.transform, new Vector3(0f, 1.48f, 0f), new Vector3(0.65f, 0.08f, 0.55f), pal.WallPlasterOld, true);
            MakeVisualPart("Incense", ongThien.transform, PrimitiveType.Cylinder, new Vector3(0f, 1.6f, 0f), Vector3.zero, new Vector3(0.16f, 0.1f, 0.16f), pal.ClayPot);
            Light lightOngThien = MakeCandleLight("Light_OngThienRed", ongThien.transform, new Vector3(0f, 1.78f, 0f), new Color(1f, 0.22f, 0.08f), 0.25f, 6.0f, addFlicker: false);
            GameObject flameOngThienVis = MakeVisualPart("FlameGlow", ongThien.transform, PrimitiveType.Sphere, new Vector3(0f, 1.74f, 0f), Vector3.zero, new Vector3(0.06f, 0.09f, 0.06f), pal.LampEmissive);
            flameOngThienVis.SetActive(false);

            GameObject flameOngThien = new GameObject("Flame_Z4A_OngThien");
            flameOngThien.layer = _layerInteractable;
            flameOngThien.transform.SetParent(gpRoot, false);
            flameOngThien.transform.position = new Vector3(-6.5f, 1.62f, 26.5f);
            BoxCollider bcOngThien = flameOngThien.AddComponent<BoxCollider>();
            bcOngThien.size = new Vector3(0.75f, 0.65f, 0.65f);
            FlameRitualInteractable ritualOngThien = flameOngThien.AddComponent<FlameRitualInteractable>();
            SetSerializedObject(ritualOngThien, "requiredMatchItem", itemMatches);
            SetSerializedString(ritualOngThien, "requiredMatchIdOverride", "item_matches");
            SetSerializedString(ritualOngThien, "shrineDisplayName", "Bàn thờ Ông Thiên");
            SetSerializedObject(ritualOngThien, "flameVisualRoot", flameOngThienVis);
            SetSerializedObject(ritualOngThien, "shrineLight", lightOngThien);
            SetSerializedFloat(ritualOngThien, "litIntensity", 2.6f);
            SetSerializedFloat(ritualOngThien, "unlitIntensity", 0.25f);
            SetSerializedObject(ritualOngThien, "lightSfx", sfxClick);
            SetSerializedString(ritualOngThien, "saveUniqueId", "dt_flame_ongthien");

            // Banana clumps & Melaleuca trees silhouettes + Dim yellow streetlamp
            Vector3[] treePos = { new Vector3(-12.2f, 0f, 23.5f), new Vector3(-12.5f, 0f, 31f), new Vector3(4.5f, 0f, 23f), new Vector3(4.6f, 0f, 33.5f) };
            for (int i = 0; i < treePos.Length; i++)
            {
                GameObject tr = MakePropRoot("Prop_BananaTree_" + i, parent, treePos[i]);
                MakeVisualPart("Trunk", tr.transform, PrimitiveType.Cylinder, new Vector3(0f, 1.4f, 0f), Vector3.zero, new Vector3(0.22f, 1.4f, 0.22f), pal.FoliageDark);
                MakeVisualPart("Canopy", tr.transform, PrimitiveType.Sphere, new Vector3(0f, 2.9f, 0f), Vector3.zero, new Vector3(2.2f, 1.1f, 2.2f), pal.FoliageDark);
            }
            MakeBox("LampPost_Z4", parent, new Vector3(-2.5f, 2.2f, 24.5f), new Vector3(0.12f, 4.4f, 0.12f), pal.IronDark, true);
            MakeSpotLight("Light_Z4_StreetYellow", parent, new Vector3(-2.5f, 4.3f, 24.5f), Quaternion.Euler(85f, 0f, 0f), new Color(1f, 0.78f, 0.35f), 28f, 14f, 95f);

            // Key items on the canal wooden dock!
            BuildItemPickup("Pickup_Z4_AltarKey", gpRoot, new Vector3(1.2f, 0.16f, 30.2f), itemAltarKey, "dt_pickup_altar_key", pal.Brass);
            BuildItemPickup("Pickup_Z4_WaterCup", gpRoot, new Vector3(0.5f, 0.16f, 30.6f), itemWaterCup, "dt_pickup_water_cup", pal.Silver);
            BuildItemPickup("Pickup_Z4_Battery02", gpRoot, new Vector3(-6.2f, 1.56f, 26.5f), itemBattery, "dt_pickup_bat02", pal.PlasticRed);

            // ZoneAtmosphereTriggers: Crossing into courtyard thickens fog & crossfades to Mekong Delta frogs/crickets/canal!
            BuildZoneAtmosphereTrigger("ZoneTrigger_ToOutdoorDongThap", gpRoot, new Vector3(-6.5f, 1.4f, 21.8f), new Vector3(2.6f, 2.8f, 1.0f),
                new Color(0.016f, 0.026f, 0.036f, 1f), 0.082f, ambOutdoor);
            BuildZoneAtmosphereTrigger("ZoneTrigger_BackIndoor", gpRoot, new Vector3(-6.5f, 1.4f, 19.8f), new Vector3(2.2f, 2.8f, 1.0f),
                new Color(0.022f, 0.030f, 0.028f, 1f), 0.055f, ambIndoor);

            // Canal Ghost (FlashAppear) across the water when player reaches dock
            GhostEventController canalGhost = BuildGhost("Ghost_Z4_Canal", gpRoot, new Vector3(4.2f, -0.1f, 33.2f), 180f, pal, sfxScare, GhostScenarioType.FlashAppear);
            BuildSimpleGhostTrigger("Scare_Z4_CanalDock", gpRoot, new Vector3(0.6f, 1.2f, 29.8f), new Vector3(2.6f, 2.4f, 2.0f), "dt_scare_z4_dock", canalGhost);
        }

        // =========================================================================
        // ZONE 4B/4C/4D: VƯỜN CHUỐI, CHUỒNG GÀ, CHÒI KHO & AO BÈO SAU VƯỜN
        // =========================================================================
        private static void BuildZone4Garden(
            Transform parent, Transform gpRoot, Palette pal,
            NoteData noteCoopClue, ItemData itemMatches, ItemData itemBattery, ItemData itemLongHook, ItemData itemPondBox, ItemData itemWitness2,
            AudioClip sfxCreak, AudioClip sfxClick, AudioClip sfxDrip, AudioClip sfxScare, AudioClip sfxStatueCrk)
        {
            // Zone 4B Muddy Garden Ground: X[-30..-14], Z[20..36] (leave pond cutout by keeping mud floor around/below pond)
            MakeFloor("Floor_Z4B_GardenSouth", parent, new Vector3(-22f, -0.02f, 24.5f), new Vector3(16f, 0.1f, 9f), pal.FloorMudGarden, FootstepSurface.Default);
            MakeFloor("Floor_Z4B_GardenEast",  parent, new Vector3(-15.75f, -0.02f, 32.5f), new Vector3(3.5f, 0.1f, 7f), pal.FloorMudGarden, FootstepSurface.Default);
            MakeFloor("Floor_Z4B_GardenWest",  parent, new Vector3(-29.25f, -0.02f, 32.5f), new Vector3(1.5f, 0.1f, 7f), pal.FloorMudGarden, FootstepSurface.Default);

            // Stepping stone footpath from Gate_Z4_ToGarden (-14, 28) into banana grove & toward Coop/Pond
            for (int i = 0; i < 8; i++)
            {
                MakeBox("SteppingStone_Main_" + i, parent, new Vector3(-14.8f - i * 1.35f, 0.03f, 28.0f + Mathf.Sin(i * 0.7f) * 0.35f),
                    new Vector3(0.75f, 0.04f, 0.65f), pal.FloorGachTauWet, true);
            }
            for (int i = 0; i < 4; i++)
            {
                MakeBox("SteppingStone_Coop_" + i, parent, new Vector3(-19.5f - i * 0.7f, 0.03f, 27.2f - i * 0.9f),
                    new Vector3(0.65f, 0.04f, 0.60f), pal.FloorGachTauWet, true);
            }

            // Perimeter Bamboo + Rusty B40 Wire Mesh Fences sealing Zone 4B/4C/4D completely (X=-30, Z=20, Z=36)
            BuildWireFenceLine("Fence_Z4B_West",  parent, new Vector3(-30f, 0f, 28f),  16.2f, rotY: 90f, pal);
            BuildWireFenceLine("Fence_Z4B_South", parent, new Vector3(-22f, 0f, 20f),  16.2f, rotY: 0f,  pal);
            BuildWireFenceLine("Fence_Z4B_North", parent, new Vector3(-22f, 0f, 36f),  16.2f, rotY: 0f,  pal);

            // 14 Lush Vietnamese Banana Clumps (Vườn chuối Đồng Tháp) + 4 Melaleuca trees
            Vector3[] bananaPositions = {
                new Vector3(-15.5f, 0f, 22.0f), new Vector3(-17.8f, 0f, 21.5f), new Vector3(-15.8f, 0f, 31.2f),
                new Vector3(-16.2f, 0f, 34.4f), new Vector3(-18.6f, 0f, 25.8f), new Vector3(-22.2f, 0f, 26.8f),
                new Vector3(-24.8f, 0f, 28.6f), new Vector3(-28.6f, 0f, 26.2f), new Vector3(-28.8f, 0f, 22.0f),
                new Vector3(-28.6f, 0f, 30.2f), new Vector3(-28.8f, 0f, 34.2f), new Vector3(-24.0f, 0f, 21.2f),
                new Vector3(-20.5f, 0f, 28.9f), new Vector3(-17.2f, 0f, 29.8f)
            };
            for (int i = 0; i < bananaPositions.Length; i++)
            {
                BuildBananaClump("Prop_BananaClump_" + i, parent, bananaPositions[i], i * 37f, pal);
            }

            // Scarecrow in Ao Ba Ba standing eerily in the banana grove - silently turns head when player looks away!
            GameObject scarecrow = MakePropRoot("Prop_Z4B_Scarecrow", gpRoot, new Vector3(-19.8f, 0f, 28.2f));
            scarecrow.transform.localRotation = Quaternion.Euler(0f, 65f, 0f);
            MakeVisualPart("PoleV", scarecrow.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.95f, 0f), Vector3.zero, new Vector3(0.06f, 0.95f, 0.06f), pal.WoodDark);
            MakeVisualPart("PoleH", scarecrow.transform, PrimitiveType.Cylinder, new Vector3(0f, 1.38f, 0f), new Vector3(0f, 0f, 90f), new Vector3(0.045f, 0.65f, 0.045f), pal.WoodDark);
            MakeVisualPart("TorsoShirt", scarecrow.transform, PrimitiveType.Cube, new Vector3(0f, 1.25f, 0f), Vector3.zero, new Vector3(0.42f, 0.58f, 0.18f), pal.FabricWhiteSheer);
            GameObject scarecrowHead = new GameObject("HeadPivot");
            scarecrowHead.transform.SetParent(scarecrow.transform, false);
            scarecrowHead.transform.localPosition = new Vector3(0f, 1.70f, 0f);
            MakeVisualPart("StrawHead", scarecrowHead.transform, PrimitiveType.Sphere, Vector3.zero, Vector3.zero, new Vector3(0.24f, 0.26f, 0.24f), pal.StrawYellow);
            MakeVisualPart("ConicalHat", scarecrowHead.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.14f, 0f), new Vector3(8f, 0f, 0f), new Vector3(0.55f, 0.04f, 0.55f), pal.StrawYellow);
            StatueShiftController scarecrowShift = scarecrow.AddComponent<StatueShiftController>();
            SetSerializedString(scarecrowShift, "saveUniqueId", "dt_shift_z4b_scarecrow");
            SetSerializedObject(scarecrowShift, "targetPart", scarecrowHead.transform);
            SetSerializedObject(scarecrowShift, "woodCreakSfx", sfxStatueCrk);
            SetSerializedFloat(scarecrowShift, "activationRadius", 14f);
            SetSerializedBool(scarecrowShift, "loopPoses", true);
            SerializedObject scSo = new SerializedObject(scarecrowShift);
            SerializedProperty posesProp = scSo.FindProperty("localEulerPoses");
            if (posesProp != null)
            {
                posesProp.arraySize = 4;
                posesProp.GetArrayElementAtIndex(0).vector3Value = Vector3.zero;
                posesProp.GetArrayElementAtIndex(1).vector3Value = new Vector3(10f, 48f, 8f);
                posesProp.GetArrayElementAtIndex(2).vector3Value = new Vector3(-8f, -52f, -10f);
                posesProp.GetArrayElementAtIndex(3).vector3Value = new Vector3(15f, 110f, 6f);
                scSo.ApplyModifiedPropertiesWithoutUndo();
            }

            // Banana Grove Stalker Ghost peeking behind banana clump on stepping-stone path
            GhostEventController bananaGhost = BuildGhost("Ghost_Z4B_BananaStalker", gpRoot, new Vector3(-22.8f, 0f, 29.3f), 145f, pal, sfxScare, GhostScenarioType.FlashAppear);
            BuildSimpleGhostTrigger("Scare_Z4B_BananaPath", gpRoot, new Vector3(-18.2f, 1.2f, 28.0f), new Vector3(2.4f, 2.4f, 3.2f), "dt_scare_z4b_banana", bananaGhost);

            // Small Roadside Earth Shrine (Miếu Thổ Địa ven rào) - Player lights with Matches to reveal hidden Battery!
            GameObject shrine = MakePropRoot("Prop_Z4B_GardenShrine", parent, new Vector3(-28.4f, 0f, 27.8f));
            shrine.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            MakeBox("Pillar", shrine.transform, new Vector3(0f, 0.55f, 0f), new Vector3(0.26f, 1.1f, 0.26f), pal.WallRawBrick, true);
            MakeBox("Base",   shrine.transform, new Vector3(0f, 1.15f, 0f), new Vector3(0.75f, 0.10f, 0.65f), pal.WallPlasterOld, true);
            MakeBox("WallB",  shrine.transform, new Vector3(0f, 1.45f, -0.28f), new Vector3(0.70f, 0.55f, 0.06f), pal.WallRawBrick, true);
            MakeBox("Roof",   shrine.transform, new Vector3(0f, 1.76f, 0f), new Vector3(0.86f, 0.07f, 0.78f), pal.RoofRustyMetal, true);
            MakeVisualPart("IncensePot", shrine.transform, PrimitiveType.Cylinder, new Vector3(0f, 1.26f, 0.08f), Vector3.zero, new Vector3(0.14f, 0.08f, 0.14f), pal.ClayPot);
            Light lightShrine = MakeCandleLight("Light_Z4B_ShrineRed", shrine.transform, new Vector3(0f, 1.48f, 0.12f), new Color(1f, 0.20f, 0.08f), 0.25f, 6.5f, addFlicker: false);
            GameObject flameShrineVis = MakeVisualPart("FlameGlow", shrine.transform, PrimitiveType.Sphere, new Vector3(0f, 1.44f, 0.08f), Vector3.zero, new Vector3(0.055f, 0.085f, 0.055f), pal.LampEmissive);
            flameShrineVis.SetActive(false);

            GameObject shrineBattery = BuildItemPickup("Pickup_Z4B_ShrineBattery", gpRoot, new Vector3(-28.18f, 1.26f, 27.58f), itemBattery, "dt_pickup_z4b_bat", pal.PlasticRed);
            shrineBattery.SetActive(false);

            GameObject flameShrine = new GameObject("Flame_Z4B_GardenShrine");
            flameShrine.layer = _layerInteractable;
            flameShrine.transform.SetParent(gpRoot, false);
            flameShrine.transform.position = new Vector3(-28.32f, 1.38f, 27.8f);
            BoxCollider bcShrine = flameShrine.AddComponent<BoxCollider>();
            bcShrine.size = new Vector3(0.75f, 0.7f, 0.75f);
            FlameRitualInteractable ritualShrine = flameShrine.AddComponent<FlameRitualInteractable>();
            SetSerializedObject(ritualShrine, "requiredMatchItem", itemMatches);
            SetSerializedString(ritualShrine, "requiredMatchIdOverride", "item_matches");
            SetSerializedString(ritualShrine, "shrineDisplayName", "Miếu Thổ Địa Vườn Chuối");
            SetSerializedObject(ritualShrine, "flameVisualRoot", flameShrineVis);
            SetSerializedObject(ritualShrine, "shrineLight", lightShrine);
            SetSerializedFloat(ritualShrine, "litIntensity", 2.5f);
            SetSerializedFloat(ritualShrine, "unlitIntensity", 0.25f);
            SetSerializedObject(ritualShrine, "lightSfx", sfxClick);
            SetSerializedString(ritualShrine, "saveUniqueId", "dt_flame_garden_shrine");
            UnityEditor.Events.UnityEventTools.AddBoolPersistentListener(ritualShrine.OnLit, shrineBattery.SetActive, true);

            // === ZONE 4C: CHUỒNG GÀ MIỀN TÂY & CHÒI KHO NÔNG CỤ ===
            BuildChickenCoop("Prop_Z4C_ChickenCoop", parent, gpRoot, new Vector3(-21.2f, 0f, 22.8f), pal, noteCoopClue, itemWitness2, sfxCreak, sfxScare);
            BuildGardenShed("Prop_Z4C_GardenShed", parent, gpRoot, new Vector3(-26.8f, 0f, 22.6f), pal, itemLongHook, sfxClick);

            // === ZONE 4D: AO BÈO NHỎ & CẦU KHỈ GỖ MỤC (X[-28.5..-17.5], Z[29..35.4]) ===
            MakeBox("Pond_Z4D_WaterSurface", parent, new Vector3(-23.0f, -0.35f, 32.2f), new Vector3(11.0f, 0.20f, 6.4f), pal.WaterCanal, true);
            // Wooden monkey-bridge / plank pier extending from East bank X=-17.5 out to X=-20.8
            MakeFloor("Dock_Z4D_PondPlank", parent, new Vector3(-19.1f, 0.04f, 32.0f), new Vector3(3.6f, 0.10f, 1.35f), pal.FloorWood, FootstepSurface.Wood);
            MakeVisualPart("PlankPost1", parent, PrimitiveType.Cylinder, new Vector3(-17.8f, 0.35f, 31.38f), Vector3.zero, new Vector3(0.08f, 0.75f, 0.08f), pal.WoodDark);
            MakeVisualPart("PlankPost2", parent, PrimitiveType.Cylinder, new Vector3(-20.6f, 0.35f, 31.38f), Vector3.zero, new Vector3(0.08f, 0.75f, 0.08f), pal.WoodDark);
            MakeVisualPart("PlankRail",  parent, PrimitiveType.Cylinder, new Vector3(-19.2f, 0.96f, 31.38f), new Vector3(0f, 0f, 90f), new Vector3(0.05f, 1.55f, 0.05f), pal.WallBambooWood);

            // Invisible Pond Guard Colliders (keeps player safely on bank & wooden plank, NEVER falling into void/water!)
            MakeInvisibleBlocker("PondGuard_South",  parent, new Vector3(-23.0f, 1.2f, 29.05f), new Vector3(11.0f, 2.4f, 0.25f));
            MakeInvisibleBlocker("PondGuard_North",  parent, new Vector3(-23.0f, 1.2f, 35.35f), new Vector3(11.0f, 2.4f, 0.25f));
            MakeInvisibleBlocker("PondGuard_West",   parent, new Vector3(-28.45f, 1.2f, 32.2f), new Vector3(0.25f, 2.4f, 6.4f));
            MakeInvisibleBlocker("PondGuard_EastS",  parent, new Vector3(-17.55f, 1.2f, 30.2f), new Vector3(0.25f, 2.4f, 2.3f));
            MakeInvisibleBlocker("PondGuard_EastN",  parent, new Vector3(-17.55f, 1.2f, 34.0f), new Vector3(0.25f, 2.4f, 2.6f));
            MakeInvisibleBlocker("PondGuard_PlankS", parent, new Vector3(-19.2f, 1.2f, 31.28f), new Vector3(3.6f, 2.4f, 0.2f));
            MakeInvisibleBlocker("PondGuard_PlankN", parent, new Vector3(-19.2f, 1.2f, 32.72f), new Vector3(3.6f, 2.4f, 0.2f));
            MakeInvisibleBlocker("PondGuard_PlankW", parent, new Vector3(-20.95f, 1.2f, 32.0f), new Vector3(0.2f, 2.4f, 1.6f));

            // Floating Duckweed & Lotus Pads on Pond Water
            for (int i = 0; i < 18; i++)
            {
                float px = -27.5f + (i % 6) * 1.65f + ((i % 2) * 0.45f);
                float pz = 30.0f + (i / 6) * 1.95f + ((i % 3) * 0.35f);
                float rad = 0.38f + (i % 4) * 0.16f;
                MakeVisualPart("LotusPad_" + i, parent, PrimitiveType.Cylinder, new Vector3(px, -0.23f, pz),
                    new Vector3(0f, i * 29f, 0f), new Vector3(rad, 0.015f, rad), (i % 2 == 0) ? pal.FoliageBanana : pal.FoliageDark);
            }
            // Subtle eerie cold moonlight glow over pond
            MakeCandleLight("Light_Z4D_PondEerie", parent, new Vector3(-21.2f, 0.9f, 32.0f), new Color(0.45f, 0.72f, 0.68f), 1.4f, 7.0f);

            // Submerged Pond Tin Box Retrieval Spot near the tip of Dock_Z4D_PondPlank (requires Long Hook!) + Pond Reflection Ghost!
            GhostEventController pondGhost = BuildGhost("Ghost_Z4D_PondReflection", gpRoot, new Vector3(-21.9f, -0.45f, 32.0f), 90f, pal, sfxScare, GhostScenarioType.FlashAppear);

            GameObject pondSpot = new GameObject("PondSpot_Z4D_TinBox");
            pondSpot.layer = _layerInteractable;
            pondSpot.transform.SetParent(gpRoot, false);
            pondSpot.transform.position = new Vector3(-21.35f, -0.18f, 32.0f);
            BoxCollider pondCol = pondSpot.AddComponent<BoxCollider>();
            pondCol.size = new Vector3(1.1f, 0.9f, 1.1f);
            GameObject submergedVis = MakeVisualPart("SubmergedTinBox", pondSpot.transform, PrimitiveType.Cube, Vector3.zero,
                new Vector3(10f, 25f, 8f), new Vector3(0.24f, 0.14f, 0.18f), pal.Brass);
            PondRetrievalInteractable pondRet = pondSpot.AddComponent<PondRetrievalInteractable>();
            SetSerializedObject(pondRet, "requiredTool", itemLongHook);
            SetSerializedString(pondRet, "requiredToolIdOverride", "item_long_hook");
            SetSerializedObject(pondRet, "rewardItem", itemPondBox);
            SetSerializedObject(pondRet, "submergedVisual", submergedVis);
            SetSerializedObject(pondRet, "retrieveSfx", sfxDrip);
            SetSerializedString(pondRet, "saveUniqueId", "dt_pond_retrieval");
            UnityEditor.Events.UnityEventTools.AddPersistentListener(pondRet.OnRetrieved, pondGhost.TriggerGhost);
        }

        private static void BuildWireFenceLine(string name, Transform parent, Vector3 center, float length, float rotY, Palette pal)
        {
            GameObject fence = MakePropRoot(name, parent, center);
            fence.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);
            MakeBox("MeshPanel", fence.transform, new Vector3(0f, 1.15f, 0f), new Vector3(length, 2.3f, 0.10f), pal.WallWireMesh, true);
            MakeBox("TopRail",   fence.transform, new Vector3(0f, 2.25f, 0f), new Vector3(length, 0.08f, 0.14f), pal.WoodDark, true);
            int posts = Mathf.Max(3, Mathf.RoundToInt(length / 2.6f) + 1);
            for (int i = 0; i < posts; i++)
            {
                float x = -length * 0.5f + length * (i / (float)(posts - 1));
                MakeVisualPart("Post_" + i, fence.transform, PrimitiveType.Cylinder, new Vector3(x, 1.2f, 0f), Vector3.zero, new Vector3(0.11f, 1.2f, 0.11f), pal.WoodDark);
            }
        }

        private static void BuildBananaClump(string name, Transform parent, Vector3 pos, float rotY, Palette pal)
        {
            GameObject clump = MakePropRoot(name, parent, pos);
            clump.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);
            // 2 banana pseudostems
            MakeVisualPart("StemMain", clump.transform, PrimitiveType.Cylinder, new Vector3(0f, 1.25f, 0f), new Vector3(4f, 0f, -3f), new Vector3(0.22f, 1.25f, 0.22f), pal.FoliageBanana);
            MakeVisualPart("StemSub",  clump.transform, PrimitiveType.Cylinder, new Vector3(0.28f, 0.95f, 0.18f), new Vector3(-6f, 0f, 8f), new Vector3(0.15f, 0.95f, 0.15f), pal.FoliageDark);
            // 6 arched long banana leaves
            for (int l = 0; l < 6; l++)
            {
                float yaw = l * 60f + 15f;
                float pitch = 24f + (l % 2) * 14f;
                GameObject leafPivot = new GameObject("LeafPivot_" + l);
                leafPivot.transform.SetParent(clump.transform, false);
                leafPivot.transform.localPosition = new Vector3(0f, 2.35f, 0f);
                leafPivot.transform.localRotation = Quaternion.Euler(pitch, yaw, 0f);
                MakeVisualPart("LeafBlade", leafPivot.transform, PrimitiveType.Cube, new Vector3(0f, 0f, 0.85f), new Vector3(12f, 0f, 0f), new Vector3(0.42f, 0.02f, 1.65f),
                    (l % 2 == 0) ? pal.FoliageBanana : pal.FoliageDark);
            }
        }

        private static void BuildChickenCoop(string name, Transform parent, Transform gpRoot, Vector3 pos, Palette pal, NoteData noteCoopClue, ItemData itemWitness2, AudioClip sfxCreak, AudioClip sfxScare)
        {
            GameObject coop = MakePropRoot(name, parent, pos);
            // Elevated wooden floor + bamboo back/side walls + slanted rusty corrugated metal roof
            MakeBox("Floor", coop.transform, new Vector3(0f, 0.15f, 0f), new Vector3(3.2f, 0.12f, 2.4f), pal.FloorWood, true);
            MakeBox("WallBack",  coop.transform, new Vector3(0f, 1.0f, -1.15f), new Vector3(3.2f, 1.7f, 0.10f), pal.WallBambooWood, true);
            MakeBox("WallLeft",  coop.transform, new Vector3(-1.55f, 1.0f, 0f), new Vector3(0.10f, 1.7f, 2.4f), pal.WallBambooWood, true);
            MakeBox("WallRight", coop.transform, new Vector3( 1.55f, 1.0f, 0f), new Vector3(0.10f, 1.7f, 2.4f), pal.WallBambooWood, true);
            // Front wire mesh panels leaving 1.0m doorway in center
            MakeBox("FrontL", coop.transform, new Vector3(-1.02f, 1.0f, 1.15f), new Vector3(1.1f, 1.7f, 0.08f), pal.WallWireMesh, true);
            MakeBox("FrontR", coop.transform, new Vector3( 1.02f, 1.0f, 1.15f), new Vector3(1.1f, 1.7f, 0.08f), pal.WallWireMesh, true);
            GameObject roof = MakeBox("Roof", coop.transform, new Vector3(0f, 1.98f, 0f), new Vector3(3.6f, 0.08f, 2.8f), pal.RoofRustyMetal, true);
            roof.transform.localRotation = Quaternion.Euler(7f, 0f, 0f);

            // Interactive Coop Door
            DoorInteractable coopDoor = BuildDoor("Door_Z4C_ChickenCoop", gpRoot, pos + new Vector3(-0.48f, 0.21f, 1.15f), 0.96f, 1.55f, pal.WallWireMesh,
                lockedByPuzzle: false, keyItem: null, sfxCreak: sfxCreak, saveId: "dt_door_z4c_coop", rotY: 0f);

            // Inside Coop: 2 Straw Nests (ổ rơm) + wooden feed trough + Clue Note (__29) + Witness #2
            for (int n = 0; n < 2; n++)
            {
                float nx = -0.85f + n * 1.7f;
                MakeVisualPart("StrawNest_" + n, coop.transform, PrimitiveType.Cylinder, new Vector3(nx, 0.28f, -0.55f), Vector3.zero, new Vector3(0.68f, 0.14f, 0.68f), pal.StrawYellow);
                MakeVisualPart("NestHollow_" + n, coop.transform, PrimitiveType.Cylinder, new Vector3(nx, 0.34f, -0.55f), Vector3.zero, new Vector3(0.42f, 0.08f, 0.42f), pal.WoodDark);
            }
            BuildNotePickup("Note_Z4C_CoopClue", gpRoot, pos + new Vector3(-0.85f, 0.42f, -0.55f), noteCoopClue, pal);
            BuildItemPickup("Pickup_Z4C_Witness2", gpRoot, pos + new Vector3(0.85f, 0.44f, -0.55f), itemWitness2, "dt_pickup_witness2", pal.StrawYellow, inspectBeforePickup: true);
            MakeBox("FeedTrough", coop.transform, new Vector3(0.3f, 0.28f, 0.35f), new Vector3(0.95f, 0.14f, 0.28f), pal.WoodDark, true);
            Light coopLight = MakeCandleLight("Light_Z4C_CoopWarm", coop.transform, new Vector3(0f, 1.65f, 0.3f), new Color(1f, 0.68f, 0.30f), 1.4f, 5.5f);

            // Coop Panic Scare: Entering the coop slams the wire door shut and snaps out the light!
            GameObject coopScare = new GameObject("Scare_Z4C_CoopPanic");
            coopScare.transform.SetParent(gpRoot, false);
            coopScare.transform.position = pos + new Vector3(0f, 1.0f, -0.15f);
            BoxCollider scBc = coopScare.AddComponent<BoxCollider>();
            scBc.isTrigger = true;
            scBc.size = new Vector3(2.2f, 1.8f, 1.4f);
            ScareTrigger st = coopScare.AddComponent<ScareTrigger>();
            SetSerializedString(st, "saveUniqueId", "dt_scare_z4c_coop");
            SerializedObject scSo = new SerializedObject(st);
            SerializedProperty stepsProp = scSo.FindProperty("steps");
            if (stepsProp != null)
            {
                stepsProp.arraySize = 1;
                stepsProp.GetArrayElementAtIndex(0).FindPropertyRelative("delaySeconds").floatValue = 0.35f;
                stepsProp.GetArrayElementAtIndex(0).FindPropertyRelative("sfx3DClip").objectReferenceValue = sfxScare;
                scSo.ApplyModifiedPropertiesWithoutUndo();
            }
            var field = typeof(ScareTrigger).GetField("steps", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (field != null && field.GetValue(st) is Array arr && arr.Length >= 1)
            {
                var evt = arr.GetValue(0).GetType().GetField("onStepTriggered")?.GetValue(arr.GetValue(0)) as UnityEvent;
                if (evt != null)
                {
                    if (coopDoor != null)
                    {
                        UnityEditor.Events.UnityEventTools.AddPersistentListener(evt, coopDoor.SlamShut);
                    }
                    if (coopLight != null)
                    {
                        UnityEditor.Events.UnityEventTools.AddBoolPersistentListener(evt, coopLight.gameObject.SetActive, false);
                    }
                }
            }
        }

        private static void BuildGardenShed(string name, Transform parent, Transform gpRoot, Vector3 pos, Palette pal, ItemData itemLongHook, AudioClip sfxClick)
        {
            GameObject shed = MakePropRoot(name, parent, pos);
            MakeBox("Floor", shed.transform, new Vector3(0f, 0.05f, 0f), new Vector3(3.4f, 0.10f, 3.0f), pal.FloorWood, true);
            MakeBox("WallBack",  shed.transform, new Vector3(0f, 1.25f, -1.45f), new Vector3(3.4f, 2.4f, 0.12f), pal.WallBambooWood, true);
            MakeBox("WallLeft",  shed.transform, new Vector3(-1.65f, 1.25f, 0f), new Vector3(0.12f, 2.4f, 3.0f), pal.WallBambooWood, true);
            MakeBox("WallRight", shed.transform, new Vector3( 1.65f, 1.25f, 0f), new Vector3(0.12f, 2.4f, 3.0f), pal.WallBambooWood, true);
            GameObject roof = MakeBox("Roof", shed.transform, new Vector3(0f, 2.52f, 0f), new Vector3(3.8f, 0.09f, 3.4f), pal.RoofRustyMetal, true);
            roof.transform.localRotation = Quaternion.Euler(8f, 0f, 0f);

            // Wooden workbench, tin bucket, wooden crate + 4-digit Padlock ("7429") -> reveals Long Hook!
            MakeBox("Workbench", shed.transform, new Vector3(-0.4f, 0.55f, -0.95f), new Vector3(1.8f, 0.90f, 0.75f), pal.WoodDark, true);
            MakeVisualPart("TinBucket", shed.transform, PrimitiveType.Cylinder, new Vector3(0.85f, 0.28f, -0.75f), Vector3.zero, new Vector3(0.34f, 0.22f, 0.34f), pal.Silver);
            MakeBox("OldToolChest", shed.transform, new Vector3(-0.7f, 1.15f, -0.95f), new Vector3(0.62f, 0.30f, 0.44f), pal.WoodDark, true);
            MakeCandleLight("Light_Z4C_ShedLamp", shed.transform, new Vector3(0.2f, 1.35f, -0.85f), new Color(1f, 0.65f, 0.25f), 2.6f, 7.5f);

            GameObject longHookPickup = BuildItemPickup("Pickup_Z4C_LongHook", gpRoot, pos + new Vector3(-0.7f, 1.38f, -0.95f), itemLongHook, "dt_pickup_z4c_hook", pal.IronDark);
            longHookPickup.SetActive(false);

            BuildPadlock("Padlock_Z4C_ShedChest", gpRoot, pos + new Vector3(-0.7f, 1.15f, -0.70f), "7429", pal, sfxClick, null,
                rotY: 180f, saveId: "dt_padlock_z4c_shed", activateOnSolved: longHookPickup);

            // Tai Uong style Environmental Perspective Hint (white fragmented paint "7429" across stacked crates)
            BuildPerspectiveWhitePaintZ4C(shed.transform, pal);

            // Tai Uong style 3x3 Carton Tile Rotation Puzzle behind iron bars on Back Wall (reveals "02:15")
            BuildCartonTilePuzzleZ4C("Puzzle_Z4C_CartonTiles", gpRoot, pos + new Vector3(0.45f, 1.66f, -1.35f), pal, sfxClick);
        }

        // =========================================================================
        // ZONE 5: PHÒNG THỜ CẤM (KHĂN VÀNG THƯ PHÁP, MÂM ĐỒNG & 4 TƯỢNG RỐI GỖ)
        // =========================================================================
        private static void BuildZone5(
            Transform parent, Transform gpRoot, Palette pal,
            NoteData noteRitual, NoteData noteDiagram, ItemData itemAltarKey,
            ItemData itemIncense, ItemData itemWaterCup, ItemData itemTalisman, ItemData itemFuse,
            AudioClip sfxCreak, AudioClip sfxStatueCrk, AudioClip sfxScare,
            out AltarRitualPuzzle altarPuzzle)
        {
            // Room X[-12..-4], Z[35..43]
            MakeFloor("Floor_Z5_AltarRoom", parent, new Vector3(-8f, 0f, 39f), new Vector3(8f, 0.1f, 8f), pal.FloorGachBong, FootstepSurface.Tile);
            MakeVisualPart("AltarRedMat", parent, PrimitiveType.Cube, new Vector3(-8f, 0.06f, 39.2f), Vector3.zero, new Vector3(4.2f, 0.02f, 4.2f), pal.FabricRed);
            MakeBox("Ceiling_Z5", parent, new Vector3(-8f, 3.45f, 39f), new Vector3(8.2f, 0.1f, 8.2f), pal.WallBambooWood, true);
            MakeBox("Wall_Z5_North", parent, new Vector3(-8f, 1.7f, 43f), new Vector3(8.2f, 3.4f, 0.2f), pal.WallPlasterOld, true);
            MakeBox("Wall_Z5_West", parent, new Vector3(-12f, 1.7f, 39f), new Vector3(0.2f, 3.4f, 8.2f), pal.WallPlasterOld, true);
            MakeBox("Wall_Z5_East", parent, new Vector3(-4f, 1.7f, 39f), new Vector3(0.2f, 3.4f, 8.2f), pal.WallPlasterOld, true);

            // South wall Z=35 with locked door at X[-8.6..-7.4]
            MakeBox("Wall_Z5_South_L", parent, new Vector3(-10.3f, 1.7f, 35f), new Vector3(3.4f, 3.4f, 0.2f), pal.WallPlasterOld, true);
            MakeBox("Wall_Z5_South_R", parent, new Vector3(-5.7f, 1.7f, 35f), new Vector3(3.4f, 3.4f, 0.2f), pal.WallPlasterOld, true);
            MakeBox("Wall_Z5_South_Top", parent, new Vector3(-8f, 2.85f, 35f), new Vector3(1.2f, 1.1f, 0.2f), pal.WallPlasterOld, true);
            BuildDoorFrame("Frame_Z5_Door", parent, new Vector3(-8f, 0f, 35f), 1.2f, 2.3f, pal.WoodDark);
            BuildDoor("Door_Z5_AltarRoom", gpRoot, new Vector3(-8.6f, 0f, 35f), 1.2f, 2.3f, pal.WoodDark,
                lockedByPuzzle: false, keyItem: itemAltarKey, sfxCreak: sfxCreak, saveId: "dt_door_z5_altar");

            // Main Ancestor Altar with Yellow Calligraphy Cloth & Red Curtain Backdrop
            MakeVisualPart("RedBackdropCurtain", parent, PrimitiveType.Cube, new Vector3(-8f, 1.8f, 42.82f), Vector3.zero, new Vector3(3.8f, 3.0f, 0.06f), pal.FabricRed);
            MakeBox("AltarTable_Main", parent, new Vector3(-8f, 0.62f, 42.1f), new Vector3(2.8f, 1.24f, 1.0f), pal.WoodDark, true);
            MakeVisualPart("AltarYellowCloth", parent, PrimitiveType.Cube, new Vector3(-8f, 0.62f, 41.58f), Vector3.zero, new Vector3(2.82f, 1.18f, 0.03f), pal.AltarYellow);
            MakeVisualPart("VeiledStatue", parent, PrimitiveType.Capsule, new Vector3(-8f, 1.62f, 42.2f), Vector3.zero, new Vector3(0.45f, 0.45f, 0.45f), pal.AltarYellow);

            // Red ritual candles lighting the altar in crimson-amber
            MakeCandleLight("Light_Z5_AltarRedL", parent, new Vector3(-9.1f, 1.55f, 41.9f), new Color(1f, 0.16f, 0.08f), 3.4f, 9f);
            MakeCandleLight("Light_Z5_AltarRedR", parent, new Vector3(-6.9f, 1.55f, 41.9f), new Color(1f, 0.35f, 0.10f), 3.0f, 9f);

            // Wooden Lectern right beside Zone 5 entrance displaying the minimalist 4-dot Puppet Diagram ("Pháp Đồ Trấn Yêu — Tứ Tượng")!
            GameObject lectern = MakePropRoot("Prop_RitualLectern_Z5", parent, new Vector3(-5.1f, 0f, 36.1f));
            MakeBox("StandPost", lectern.transform, new Vector3(0f, 0.45f, 0f), new Vector3(0.20f, 0.90f, 0.20f), pal.WoodDark, true);
            MakeBox("StandTop", lectern.transform, new Vector3(0f, 0.92f, 0f), new Vector3(0.68f, 0.06f, 0.52f), pal.WoodDark, true);
            MakeCandleLight("Light_Z5_LecternWarm", parent, new Vector3(-5.1f, 1.32f, 36.1f), new Color(1f, 0.68f, 0.30f), 2.1f, 4.5f);
            BuildNotePickup("Note_Z5_PuppetDiagram", gpRoot, new Vector3(-5.1f, 0.97f, 36.1f), noteDiagram, pal);

            // Side table with Note_RitualScroll & Pickup_Talisman
            MakeBox("SideTable_Z5", parent, new Vector3(-5.2f, 0.45f, 41.8f), new Vector3(1.1f, 0.9f, 0.8f), pal.WoodDark, true);
            BuildNotePickup("Note_Z5_RitualScroll", gpRoot, new Vector3(-5.2f, 0.95f, 41.6f), noteRitual, pal);
            BuildItemPickup("Pickup_Z5_Talisman", gpRoot, new Vector3(-5.2f, 0.95f, 42.0f), itemTalisman, "dt_pickup_talisman", pal.AltarYellow, inspectBeforePickup: true);

            // Reward Fuses (initially hidden until AltarRitualPuzzle is solved!)
            GameObject rewardRoot = new GameObject("Reward_Z5_Fuses");
            rewardRoot.transform.SetParent(gpRoot, false);
            BuildItemPickup("Pickup_Z5_Fuse01", rewardRoot.transform, new Vector3(-8.35f, 1.32f, 41.85f), itemFuse, "dt_pickup_fuse01", pal.Silver);
            BuildItemPickup("Pickup_Z5_Fuse02", rewardRoot.transform, new Vector3(-7.65f, 1.32f, 41.85f), itemFuse, "dt_pickup_fuse02", pal.Silver);
            rewardRoot.SetActive(false);

            // Center Brass Tray + 4 Rotating Wooden Puppets (8-direction AltarRitualPuzzle!)
            altarPuzzle = BuildAltarRitualPuzzle("Puzzle_Z5_AltarRitual", gpRoot, new Vector3(-8f, 0.08f, 39.2f),
                new[] { itemIncense, itemWaterCup, itemTalisman }, pal, sfxStatueCrk, sfxScare, rewardRoot);
        }

        // =========================================================================
        // ZONE 6: KHU CẦU DAO TỔNG & BÃI GIỮ XE — CỔNG THOÁT
        // =========================================================================
        private static void BuildZone6(
            Transform parent, Transform gpRoot, Palette pal, ItemData itemFuse,
            AudioClip sfxBuzz, AudioClip sfxGate, AudioClip sfxScare, AudioClip sfxClick,
            SlidingIronGateInteractable parkingGate)
        {
            // X[12..20], Z[6..16]
            MakeFloor("Floor_Z6_Parking", parent, new Vector3(16f, 0f, 11f), new Vector3(8f, 0.1f, 10f), pal.FloorConcrete, FootstepSurface.Concrete);
            MakeBox("Ceiling_Z6", parent, new Vector3(16f, 3.45f, 11f), new Vector3(8.2f, 0.1f, 10.2f), pal.CeilingConcrete, true);
            // South wall Z=6 with open doorway into Zone 6B Guard Post at X[14.2..15.6]
            MakeBox("Wall_Z6_South_W", parent, new Vector3(13.1f, 1.7f, 6f), new Vector3(2.2f, 3.4f, 0.2f), pal.WallTealMold, true);
            MakeBox("Wall_Z6_South_E", parent, new Vector3(17.8f, 1.7f, 6f), new Vector3(4.4f, 3.4f, 0.2f), pal.WallTealMold, true);
            MakeBox("Wall_Z6_South_Top", parent, new Vector3(14.9f, 2.85f, 6f), new Vector3(1.4f, 1.1f, 0.2f), pal.WallTealMold, true);
            MakeBox("Wall_Z6_North", parent, new Vector3(16f, 1.7f, 16f), new Vector3(8.2f, 3.4f, 0.2f), pal.WallTealMold, true);

            // East exit wall X=20 with large exit gate Z[9.5..12.5]
            MakeBox("Wall_Z6_East_S", parent, new Vector3(20f, 1.7f, 7.75f), new Vector3(0.2f, 3.4f, 3.5f), pal.WallTealMold, true);
            MakeBox("Wall_Z6_East_N", parent, new Vector3(20f, 1.7f, 14.25f), new Vector3(0.2f, 3.4f, 3.5f), pal.WallTealMold, true);
            MakeBox("Wall_Z6_East_Top", parent, new Vector3(20f, 2.95f, 11f), new Vector3(0.2f, 0.9f, 3.0f), pal.WallTealMold, true);

            MakeWallSign("Sign_CongThoat", parent, new Vector3(19.86f, 2.75f, 11f), new Vector3(0f, 90f, 0f), "CỔNG THOÁT", new Color(0.85f, 0.18f, 0.12f));

            // Exit SlidingIronGate (locked by FuseBoxPuzzle!)
            SlidingIronGateInteractable exitGate = BuildSlidingIronGate("Gate_Z6_ExitEscape", gpRoot, new Vector3(20f, 0f, 11f), 90f, 3.0f, 2.5f,
                pal.IronGateWhite, lockedByPuzzle: true, keyItem: null, sfxGate: sfxGate, saveId: "dt_gate_z6_exit");

            // Parking Light (starts OFF until FuseBoxPuzzle solved!)
            FlickeringLight parkingLight = BuildFlickeringLight("Light_Z6_Parking", gpRoot, new Vector3(16f, 3.25f, 11f), pal, sfxBuzz, startPowered: false);

            // Final Climax Ghost
            GhostEventController finalGhost = BuildGhost("Ghost_Z6_Finale", gpRoot, new Vector3(18.5f, 0f, 11f), -90f, pal, sfxScare, GhostScenarioType.FlashAppear);

            // FuseBoxPuzzle (requires 2 Fuses from Zone 5 Altar Ritual) -> Powers parkingLight, unlocks exitGate, triggers finale ghost!
            BuildFuseBox("FuseBox_Z6_MainPower", gpRoot, new Vector3(16f, 1.35f, 15.82f), itemFuse, 2, pal, sfxClick, parkingLight, exitGate, finalGhost);

            // Exit Escape Apron & Ending Trigger outside Gate_Z6_ExitEscape (Normal Ending vs True Ending)
            MakeFloor("Floor_Z6_ExitApron", parent, new Vector3(21.5f, 0f, 11f), new Vector3(3.0f, 0.1f, 3.6f), pal.FloorConcrete, FootstepSurface.Concrete);
            GameObject endTrigGo = new GameObject("Trigger_Z6_Ending");
            endTrigGo.transform.SetParent(gpRoot, false);
            endTrigGo.transform.position = new Vector3(21.4f, 1.3f, 11f);
            BoxCollider endBc = endTrigGo.AddComponent<BoxCollider>();
            endBc.isTrigger = true;
            endBc.size = new Vector3(1.6f, 2.6f, 3.2f);
            endTrigGo.AddComponent<EndingTrigger>();
        }

        // =========================================================================
        // ZONE 6B: CHỐT BẢO VỆ CHÚ SÁU (X[12..18], Z[0..6])
        // =========================================================================
        private static void BuildZone6B(
            Transform parent, Transform gpRoot, Palette pal,
            NoteData noteGuardLog, ItemData itemRoom301Key, ItemData itemLantern)
        {
            MakeFloor("Floor_Z6B_GuardPost", parent, new Vector3(15f, 0f, 3f), new Vector3(6f, 0.1f, 6f), pal.FloorConcrete, FootstepSurface.Concrete);
            MakeBox("Ceiling_Z6B", parent, new Vector3(15f, 3.35f, 3f), new Vector3(6.2f, 0.1f, 6.2f), pal.CeilingConcrete, true);
            MakeBox("Wall_Z6B_West", parent, new Vector3(12f, 1.65f, 3f), new Vector3(0.2f, 3.3f, 6.2f), pal.WallTealMold, true);
            MakeBox("Wall_Z6B_East", parent, new Vector3(18f, 1.65f, 3f), new Vector3(0.2f, 3.3f, 6.2f), pal.WallTealMold, true);
            MakeBox("Wall_Z6B_South", parent, new Vector3(15f, 1.65f, 0f), new Vector3(6.2f, 3.3f, 0.2f), pal.WallTealMold, true);

            MakeWallSign("Sign_ChotBaoVe", parent, new Vector3(14.9f, 2.55f, 5.88f), Vector3.zero, "CHỐT BẢO VỆ", new Color(0.85f, 0.72f, 0.35f));

            // Guard Desk & Warm Desk Lamp
            MakeBox("Desk_Z6B_Guard", parent, new Vector3(15.2f, 0.45f, 1.8f), new Vector3(2.2f, 0.9f, 0.9f), pal.WoodDark, true);
            MakeCandleLight("Light_Z6B_DeskWarm", parent, new Vector3(15.2f, 1.45f, 1.8f), new Color(1f, 0.72f, 0.36f), 2.4f, 6.5f);

            BuildNotePickup("Note_Z6B_GuardLog", gpRoot, new Vector3(14.6f, 0.95f, 1.8f), noteGuardLog, pal);
            BuildItemPickup("Pickup_Z6B_Room301Key", gpRoot, new Vector3(15.2f, 0.96f, 1.8f), itemRoom301Key, "dt_pickup_301_key", pal.Silver);
            BuildItemPickup("Pickup_Z6B_PaperLantern", gpRoot, new Vector3(15.85f, 0.98f, 1.8f), itemLantern, "dt_pickup_lantern", pal.FabricRed, inspectBeforePickup: true);
        }

        // =========================================================================
        // V3 GAMEPLAY SYSTEMS: Phones, Hiding, Safe Lamps, Lantern, Stalker, Checkpoints, Narrative
        // =========================================================================
        private static void BuildV3GameplaySystems(
            Transform envRoot, Transform gpRoot, Palette pal,
            AudioClip sfxClick, AudioClip sfxCreak, AudioClip sfxScare, AudioClip sfxStatueCrk,
            RedThreadBarrierInteractable redBarrier, AltarRitualPuzzle altarPuzzle)
        {
            GameObject v3Group = MakeGroup("V3_NarrativeAndStealthSystems", envRoot);

            // 1. Rotary Desk Telephones (1994) on grounded wooden stands
            RotaryPhoneInteractable phoneZ1B = BuildRotaryPhone("RotaryPhone_Z1B", gpRoot, v3Group.transform, new Vector3(6.8f, 0.83f, 2.2f), "dt_phone_z1b", pal, sfxClick,
                new[]
                {
                    new RotaryPhoneCallConfig
                    {
                        callIndex = 0,
                        lines = new[]
                        {
                            new RotaryPhoneLineConfig { speaker = "Bà Tư", text = "Hải đó hả con... Đừng mở cửa Phòng 304 khi chưa đủ 3 Chứng Nhân Rối Gỗ.", durationSeconds = 4.0f },
                            new RotaryPhoneLineConfig { speaker = "Bà Tư", text = "Chú Sáu bảo vệ còn giữ chìa Phòng 301 của bác ở Bãi Giữ Xe...", durationSeconds = 4.0f }
                        }
                    }
                });

            RotaryPhoneInteractable phoneZ2 = BuildRotaryPhone("RotaryPhone_Z2", gpRoot, v3Group.transform, new Vector3(2.0f, 0.83f, 14.3f), "dt_phone_z2", pal, sfxClick,
                new[]
                {
                    new RotaryPhoneCallConfig
                    {
                        callIndex = 0,
                        lines = new[]
                        {
                            new RotaryPhoneLineConfig { speaker = "Bé Út", text = "Anh Hải ơi... ngoài bến nước tối quá, đừng bỏ em một mình...", durationSeconds = 4.2f }
                        }
                    }
                });
            // Trigger Zone 1B phone when player enters Zone 1B -> Zone 2 doorway area
            if (phoneZ1B != null)
            {
                GameObject trigPhone1 = new GameObject("Trigger_Call_Z1B");
                trigPhone1.transform.SetParent(gpRoot, false);
                trigPhone1.transform.position = new Vector3(4.5f, 1.2f, 2.0f);
                BoxCollider bc1 = trigPhone1.AddComponent<BoxCollider>();
                bc1.isTrigger = true;
                bc1.size = new Vector3(3.0f, 2.4f, 3.0f);
                NarrativeTrigger nt = trigPhone1.AddComponent<NarrativeTrigger>();
                SetSerializedString(nt, "saveUniqueId", "dt_narr_phone1");
                SetSerializedString(nt, "speaker", "Hải");
                SetSerializedString(nt, "subtitleText", "Tiếng chuông điện thoại bàn... Ở đây từ năm 1994 sao vẫn còn reo?");
                phoneZ1B.TriggerCall(0);
            }

            // 2. Three Hiding Spots (Bedroom 302 clear of study desk, Room 301, Garden Shed 4C clear of TinBucket)
            BuildHidingSpot("HidingSpot_Z1A_Wardrobe", gpRoot, v3Group.transform, new Vector3(-4.35f, 0f, -1.6f), 90f, "dt_hide_z1a", "Tủ gỗ Phòng 302", pal, sfxCreak);
            BuildHidingSpot("HidingSpot_Z2B_Wardrobe", gpRoot, v3Group.transform, new Vector3(2.7f, 0f, 18.2f), 90f, "dt_hide_z2b", "Tủ gỗ Phòng 301", pal, sfxCreak);
            BuildHidingSpot("HidingSpot_Z4C_Shed", gpRoot, v3Group.transform, new Vector3(-25.45f, 0f, 23.0f), -90f, "dt_hide_z4c", "Tủ gỗ Chòi Kho", pal, sfxCreak);

            // 3. Three Safe Oil Lamps on grounded wooden pedestals (Hallway Z2, Courtyard Z4A, Banana Grove Z4B)
            BuildSafeOilLamp("SafeOilLamp_Z2_Hallway", gpRoot, v3Group.transform, new Vector3(1.2f, 0.83f, 9.2f), "dt_lamp_z2", pal, sfxClick);
            BuildSafeOilLamp("SafeOilLamp_Z4A_Courtyard", gpRoot, v3Group.transform, new Vector3(-8.5f, 0.83f, 25.0f), "dt_lamp_z4a", pal, sfxClick);
            BuildSafeOilLamp("SafeOilLamp_Z4B_Banana", gpRoot, v3Group.transform, new Vector3(-17.0f, 0.83f, 28.5f), "dt_lamp_z4b", pal, sfxClick);

            // 4. Canal Pier Lantern Release (Zone 4A)
            LanternReleaseInteractable lanternRelease = BuildLanternRelease("LanternRelease_Z4A_Pier", gpRoot, new Vector3(1.9f, 0.35f, 30.2f), pal, sfxClick);

            // 5. Patrolling Stalker Entity (Ông Bảy) + Waypoints
            Vector3[] wpCoords = {
                new Vector3(5.0f, 0f, 9.5f),
                new Vector3(-5.5f, 0f, 10.0f),
                new Vector3(-6.5f, 0f, 22.5f),
                new Vector3(-10.5f, 0f, 28.0f),
                new Vector3(-6.5f, 0f, 33.5f),
                new Vector3(15.0f, 0f, 9.5f),
                new Vector3(5.0f, 0f, 17.5f)
            };
            Transform[] wps = new Transform[wpCoords.Length];
            GameObject wpParent = new GameObject("StalkerWaypoints_OngBay");
            wpParent.transform.SetParent(gpRoot, false);
            for (int i = 0; i < wpCoords.Length; i++)
            {
                GameObject wp = new GameObject("WP_" + i);
                wp.transform.SetParent(wpParent.transform, false);
                wp.transform.position = wpCoords[i];
                wps[i] = wp.transform;
            }

            GameObject stalkerGo = new GameObject("Stalker_OngBay");
            stalkerGo.transform.SetParent(gpRoot, false);
            stalkerGo.transform.position = wpCoords[0];
            GameObject stalkerVis = BuildWoodenPuppetMesh(stalkerGo.transform, pal, scale: 1.55f);
            stalkerVis.name = "Visual_OngBay";
            StalkerEntityController stalker = stalkerGo.AddComponent<StalkerEntityController>();
            SetSerializedString(stalker, "saveUniqueId", "dt_stalker_ongbay");
            SetSerializedObject(stalker, "visualRoot", stalkerVis);
            SetSerializedObject(stalker, "caneTapSfx", sfxStatueCrk);
            SetSerializedObject(stalker, "catchScareSfx", sfxScare);
            SerializedObject stSo = new SerializedObject(stalker);
            SerializedProperty wpArr = stSo.FindProperty("patrolWaypoints");
            if (wpArr != null)
            {
                wpArr.arraySize = wps.Length;
                for (int i = 0; i < wps.Length; i++) wpArr.GetArrayElementAtIndex(i).objectReferenceValue = wps[i];
                stSo.ApplyModifiedPropertiesWithoutUndo();
            }

            if (redBarrier != null)
            {
                UnityEditor.Events.UnityEventTools.AddPersistentListener(redBarrier.OnBarrierCleared, stalker.ActivatePatrol);
            }
            if (altarPuzzle != null)
            {
                UnityEditor.Events.UnityEventTools.AddPersistentListener(altarPuzzle.OnPuzzleSolved, stalker.TriggerFinalChase);
            }
            if (lanternRelease != null)
            {
                UnityEditor.Events.UnityEventTools.AddPersistentListener(lanternRelease.OnLanternReleased, stalker.Pacify);
                if (phoneZ2 != null)
                {
                    // Ring Zone 2 phone when player approaches the hallway scene
                    GameObject trigPhone2 = new GameObject("Trigger_Call_Z2");
                    trigPhone2.transform.SetParent(gpRoot, false);
                    trigPhone2.transform.position = new Vector3(1.5f, 1.2f, 13.5f);
                    BoxCollider bc2 = trigPhone2.AddComponent<BoxCollider>();
                    bc2.isTrigger = true;
                    bc2.size = new Vector3(3.0f, 2.4f, 2.4f);
                    trigPhone2.AddComponent<NarrativeTrigger>();
                    phoneZ2.TriggerCall(0);
                }
            }

            // 6. Four Soft-Respawn Checkpoints
            BuildRespawnCheckpoint("Checkpoint_Z1B_Living", gpRoot, new Vector3(4.5f, 1.0f, 2.5f));
            BuildRespawnCheckpoint("Checkpoint_Z2_Hallway", gpRoot, new Vector3(3.0f, 1.0f, 8.0f));
            BuildRespawnCheckpoint("Checkpoint_Z4A_Courtyard", gpRoot, new Vector3(-6.5f, 1.0f, 23.0f));
            BuildRespawnCheckpoint("Checkpoint_Z6_Parking", gpRoot, new Vector3(14.5f, 1.0f, 9.5f));

            // 7. Six One-Shot Story NarrativeTriggers
            BuildNarrativeTrigger("Narr_Z1A_Start", gpRoot, new Vector3(-2.0f, 1.2f, 0.5f), new Vector3(3.5f, 2.4f, 3.5f), "dt_narr_z1a", "Hải", "Cơn mưa cuối năm 1999 lạnh buốt... Căn phòng 302 này vẫn y hệt đêm rằm tháng 7 năm 1994.");
            BuildNarrativeTrigger("Narr_Z2_Hallway", gpRoot, new Vector3(3.2f, 1.2f, 6.0f), new Vector3(3.5f, 2.4f, 2.5f), "dt_narr_z2", "Hải", "Hành lang ngập mùi nhang tàn... Chiếc radio và tấm chiếu cói kia gợi lại điều gì đó rất quen.");
            BuildNarrativeTrigger("Narr_Z3A_Kitchen", gpRoot, new Vector3(-5.0f, 1.2f, 8.5f), new Vector3(3.5f, 2.4f, 2.5f), "dt_narr_z3a", "Hải", "Gian bếp quê của Ông Bảy... Ngõ sau chăng đầy dây chỉ đỏ dẫn ra sân gạch tàu.");
            BuildNarrativeTrigger("Narr_Z4A_Pier", gpRoot, new Vector3(0.0f, 1.2f, 29.8f), new Vector3(2.8f, 2.4f, 2.8f), "dt_narr_z4a", "Hải", "Bến nước xuồng ba lá... Năm xưa Út biến mất ngay tại đầu cầu gỗ này.");
            BuildNarrativeTrigger("Narr_Z2B_Room301", gpRoot, new Vector3(4.6f, 1.2f, 16.8f), new Vector3(3.2f, 2.4f, 2.5f), "dt_narr_z2b", "Hải", "Phòng 301 của Bà Tư. Chiếc đồng hồ quả lắc kia dường như đang đợi mình chỉnh lại đúng giờ.");
            BuildNarrativeTrigger("Narr_Z6B_GuardPost", gpRoot, new Vector3(15.0f, 1.2f, 4.2f), new Vector3(3.2f, 2.4f, 2.5f), "dt_narr_z6b", "Hải", "Chốt bảo vệ của Chú Sáu... Có cuốn sổ trực đêm 15/07/1994 và chiếc đèn hoa đăng giấy.");
        }

        private static void BuildWoodenPedestal(Transform envParent, Vector3 topPropPos, Palette pal, string standName)
        {
            GameObject stand = MakePropRoot(standName, envParent, new Vector3(topPropPos.x, 0f, topPropPos.z));
            float topY = topPropPos.y - 0.05f;
            MakeBox("Top", stand.transform, new Vector3(0f, topY - 0.025f, 0f), new Vector3(0.46f, 0.05f, 0.42f), pal.WoodDark, true);
            MakeVisualPart("Leg1", stand.transform, PrimitiveType.Cube, new Vector3(-0.18f, topY * 0.5f, -0.16f), Vector3.zero, new Vector3(0.05f, topY, 0.05f), pal.WoodDark);
            MakeVisualPart("Leg2", stand.transform, PrimitiveType.Cube, new Vector3( 0.18f, topY * 0.5f, -0.16f), Vector3.zero, new Vector3(0.05f, topY, 0.05f), pal.WoodDark);
            MakeVisualPart("Leg3", stand.transform, PrimitiveType.Cube, new Vector3(-0.18f, topY * 0.5f,  0.16f), Vector3.zero, new Vector3(0.05f, topY, 0.05f), pal.WoodDark);
            MakeVisualPart("Leg4", stand.transform, PrimitiveType.Cube, new Vector3( 0.18f, topY * 0.5f,  0.16f), Vector3.zero, new Vector3(0.05f, topY, 0.05f), pal.WoodDark);
        }

        private static RotaryPhoneInteractable BuildRotaryPhone(string name, Transform parent, Transform envParent, Vector3 pos, string saveId, Palette pal, AudioClip clickSfx, RotaryPhoneCallConfig[] calls)
        {
            BuildWoodenPedestal(envParent, pos, pal, name + "_Stand");

            GameObject go = new GameObject(name);
            go.layer = _layerInteractable;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            BoxCollider bc = go.AddComponent<BoxCollider>();
            bc.size = new Vector3(0.32f, 0.24f, 0.30f);

            MakeVisualPart("Base", go.transform, PrimitiveType.Cube, Vector3.zero, Vector3.zero, new Vector3(0.22f, 0.10f, 0.20f), pal.IronDark);
            MakeVisualPart("Dial", go.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.06f, 0.02f), new Vector3(25f, 0f, 0f), new Vector3(0.11f, 0.015f, 0.11f), pal.Brass);
            MakeVisualPart("Handset", go.transform, PrimitiveType.Cube, new Vector3(0f, 0.12f, -0.02f), Vector3.zero, new Vector3(0.24f, 0.045f, 0.065f), pal.IronDark);

            RotaryPhoneInteractable phone = go.AddComponent<RotaryPhoneInteractable>();
            SetSerializedString(phone, "saveUniqueId", saveId);
            SetSerializedObject(phone, "pickupClickClip", clickSfx);
            SerializedObject so = new SerializedObject(phone);
            SerializedProperty callsProp = so.FindProperty("calls");
            if (callsProp != null && calls != null)
            {
                callsProp.arraySize = calls.Length;
                for (int i = 0; i < calls.Length; i++)
                {
                    SerializedProperty cProp = callsProp.GetArrayElementAtIndex(i);
                    cProp.FindPropertyRelative("callIndex").intValue = calls[i].callIndex;
                    SerializedProperty lProp = cProp.FindPropertyRelative("lines");
                    lProp.arraySize = calls[i].lines.Length;
                    for (int j = 0; j < calls[i].lines.Length; j++)
                    {
                        SerializedProperty lineEl = lProp.GetArrayElementAtIndex(j);
                        lineEl.FindPropertyRelative("speaker").stringValue = calls[i].lines[j].speaker;
                        lineEl.FindPropertyRelative("text").stringValue = calls[i].lines[j].text;
                        lineEl.FindPropertyRelative("durationSeconds").floatValue = calls[i].lines[j].durationSeconds;
                    }
                }
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            return phone;
        }

        private static void BuildHidingSpot(string name, Transform gpRoot, Transform envParent, Vector3 pos, float rotY, string spotId, string displayName, Palette pal, AudioClip creakSfx)
        {
            GameObject go = new GameObject(name);
            go.layer = _layerInteractable;
            go.transform.SetParent(gpRoot, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
            BoxCollider bc = go.AddComponent<BoxCollider>();
            bc.center = new Vector3(0f, 1.05f, 0.18f);
            bc.size = new Vector3(1.1f, 2.1f, 0.90f);

            // Hollow 5-sided wardrobe + 2 front doors leaving a 16cm center peek slit!
            GameObject cab = MakePropRoot(name + "_Visual", envParent, pos);
            cab.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
            MakeVisualPart("BackWall",  cab.transform, PrimitiveType.Cube, new Vector3(0f, 1.05f, -0.35f), Vector3.zero, new Vector3(1.06f, 2.1f, 0.06f), pal.WoodDark);
            MakeVisualPart("LeftWall",  cab.transform, PrimitiveType.Cube, new Vector3(-0.50f, 1.05f, 0f), Vector3.zero, new Vector3(0.06f, 2.1f, 0.76f), pal.WoodDark);
            MakeVisualPart("RightWall", cab.transform, PrimitiveType.Cube, new Vector3( 0.50f, 1.05f, 0f), Vector3.zero, new Vector3(0.06f, 2.1f, 0.76f), pal.WoodDark);
            MakeVisualPart("TopWall",   cab.transform, PrimitiveType.Cube, new Vector3(0f, 2.08f, 0f), Vector3.zero, new Vector3(1.06f, 0.06f, 0.76f), pal.WoodDark);
            // Front doors with 16cm vertical peek slit in center (X[-0.08..0.08] open!)
            MakeVisualPart("DoorLeft",  cab.transform, PrimitiveType.Cube, new Vector3(-0.29f, 1.05f, 0.35f), Vector3.zero, new Vector3(0.42f, 2.05f, 0.05f), pal.WoodDark);
            MakeVisualPart("DoorRight", cab.transform, PrimitiveType.Cube, new Vector3( 0.29f, 1.05f, 0.35f), Vector3.zero, new Vector3(0.42f, 2.05f, 0.05f), pal.WoodDark);

            GameObject hideView = new GameObject("HideViewPoint");
            hideView.transform.SetParent(go.transform, false);
            hideView.transform.localPosition = new Vector3(0f, 1.38f, 0.05f);

            GameObject exitPt = new GameObject("ExitPoint");
            exitPt.transform.SetParent(go.transform, false);
            exitPt.transform.localPosition = new Vector3(0f, 1.0f, 1.05f);

            HidingSpotInteractable spot = go.AddComponent<HidingSpotInteractable>();
            SetSerializedString(spot, "spotId", spotId);
            SetSerializedString(spot, "spotDisplayName", displayName);
            SetSerializedObject(spot, "hideViewPoint", hideView.transform);
            SetSerializedObject(spot, "exitPoint", exitPt.transform);
            SetSerializedObject(spot, "enterExitSfx", creakSfx);
        }

        private static void BuildSafeOilLamp(string name, Transform parent, Transform envParent, Vector3 pos, string saveId, Palette pal, AudioClip sfxClick)
        {
            BuildWoodenPedestal(envParent, pos, pal, name + "_Stand");

            GameObject go = new GameObject(name);
            go.layer = _layerInteractable;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            BoxCollider bc = go.AddComponent<BoxCollider>();
            bc.size = new Vector3(0.45f, 0.55f, 0.45f);

            MakeVisualPart("Base", go.transform, PrimitiveType.Cylinder, Vector3.zero, Vector3.zero, new Vector3(0.18f, 0.08f, 0.18f), pal.Brass);
            MakeVisualPart("Glass", go.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.14f, 0f), Vector3.zero, new Vector3(0.12f, 0.12f, 0.12f), pal.FabricWhiteSheer);
            GameObject flame = MakeVisualPart("Flame", go.transform, PrimitiveType.Sphere, new Vector3(0f, 0.14f, 0f), Vector3.zero, new Vector3(0.05f, 0.08f, 0.05f), pal.LampEmissive);
            Light l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1f, 0.68f, 0.25f);
            l.intensity = 2.6f;
            l.range = 7.0f;
            l.shadows = LightShadows.None;

            SafeOilLampInteractable lamp = go.AddComponent<SafeOilLampInteractable>();
            SetSerializedString(lamp, "saveUniqueId", saveId);
            SetSerializedObject(lamp, "lampLight", l);
            SetSerializedObject(lamp, "flameVisual", flame);
            SetSerializedObject(lamp, "lightSfx", sfxClick);
        }

        private static LanternReleaseInteractable BuildLanternRelease(string name, Transform parent, Vector3 pos, Palette pal, AudioClip sfxClick)
        {
            GameObject go = new GameObject(name);
            go.layer = _layerInteractable;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            BoxCollider bc = go.AddComponent<BoxCollider>();
            bc.size = new Vector3(0.85f, 0.75f, 0.85f);

            GameObject lantern = new GameObject("FloatingLotusLantern");
            lantern.transform.SetParent(go.transform, false);
            lantern.transform.position = new Vector3(pos.x + 0.6f, -0.22f, pos.z);
            MakeVisualPart("PetalBase", lantern.transform, PrimitiveType.Cylinder, Vector3.zero, Vector3.zero, new Vector3(0.35f, 0.04f, 0.35f), pal.PlasticRed);
            MakeVisualPart("GlowCore", lantern.transform, PrimitiveType.Sphere, new Vector3(0f, 0.10f, 0f), Vector3.zero, new Vector3(0.16f, 0.18f, 0.16f), pal.LampEmissive);
            Light l = lantern.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1f, 0.72f, 0.32f);
            l.intensity = 2.8f;
            l.range = 8.0f;
            l.shadows = LightShadows.None;

            LanternReleaseInteractable lr = go.AddComponent<LanternReleaseInteractable>();
            SetSerializedString(lr, "saveUniqueId", "dt_lantern_z4a");
            SetSerializedObject(lr, "floatingLanternTransform", lantern.transform);
            SetSerializedObject(lr, "releaseSfx", sfxClick);
            return lr;
        }

        private static void BuildRespawnCheckpoint(string name, Transform parent, Vector3 pos)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            BoxCollider bc = go.AddComponent<BoxCollider>();
            bc.isTrigger = true;
            bc.size = new Vector3(3.2f, 2.4f, 3.2f);
            go.AddComponent<RespawnCheckpoint>();
        }

        private static void BuildNarrativeTrigger(string name, Transform parent, Vector3 pos, Vector3 size, string saveId, string speaker, string text)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            BoxCollider bc = go.AddComponent<BoxCollider>();
            bc.isTrigger = true;
            bc.size = size;
            NarrativeTrigger nt = go.AddComponent<NarrativeTrigger>();
            SetSerializedString(nt, "saveUniqueId", saveId);
            SetSerializedString(nt, "speaker", speaker);
            SetSerializedString(nt, "subtitleText", text);
        }

        // =========================================================================
        // CORE SYSTEM & PREFAB BUILDERS
        // =========================================================================
        private static void BuildManagers(AudioClip indoorAmbient)
        {
            GameObject root = new GameObject("--- MANAGERS ---");

            GameObject gmGo = new GameObject("GameManager");
            gmGo.transform.SetParent(root.transform, false);
            gmGo.AddComponent<GameManager>();

            GameObject amGo = new GameObject("AudioManager");
            amGo.transform.SetParent(root.transform, false);
            AudioManager am = amGo.AddComponent<AudioManager>();
            if (indoorAmbient != null)
            {
                AudioSource ambSrc = amGo.AddComponent<AudioSource>();
                ambSrc.clip = indoorAmbient;
                ambSrc.loop = true;
                ambSrc.playOnAwake = true;
                ambSrc.volume = 0.36f;
            }

            GameObject smGo = new GameObject("SaveManager");
            smGo.transform.SetParent(root.transform, false);
            smGo.AddComponent<SaveManager>();
        }

        private static FirstPersonController BuildPlayer(AudioClip clickSfx, AudioClip stepSfx, ItemData[] itemCatalog, NoteData[] noteCatalog)
        {
            GameObject player = new GameObject("Player");
            player.tag = "Player";
            player.layer = _layerPlayer;
            player.transform.position = new Vector3(-2.0f, 1.0f, -0.5f);

            CharacterController cc = player.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.35f;
            cc.center = Vector3.zero;

            UnityInputSystemAdapter inputAdapter = player.AddComponent<UnityInputSystemAdapter>();
            InputActionAsset inputAsset = AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/_Project/Input/HorrorGameInputActions.inputactions");
            if (inputAsset != null)
            {
                SetSerializedObject(inputAdapter, "inputActions", inputAsset);
            }

            FirstPersonController fpc = player.AddComponent<FirstPersonController>();
            if (stepSfx != null)
            {
                SerializedObject fso = new SerializedObject(fpc);
                SerializedProperty prop = fso.GetIterator();
                bool enter = true;
                while (prop.NextVisible(enter))
                {
                    enter = false;
                    if (prop.isArray && prop.name.ToLower().Contains("step"))
                    {
                        prop.arraySize = 1;
                        prop.GetArrayElementAtIndex(0).objectReferenceValue = stepSfx;
                    }
                }
                fso.ApplyModifiedPropertiesWithoutUndo();
            }

            InventoryManager invMgr = player.AddComponent<InventoryManager>();
            SerializedObject iso = new SerializedObject(invMgr);
            if (itemCatalog != null)
            {
                SerializedProperty icProp = iso.FindProperty("itemCatalog");
                if (icProp != null)
                {
                    icProp.arraySize = itemCatalog.Length;
                    for (int i = 0; i < itemCatalog.Length; i++)
                    {
                        icProp.GetArrayElementAtIndex(i).objectReferenceValue = itemCatalog[i];
                    }
                }
            }
            if (noteCatalog != null)
            {
                SerializedProperty ncProp = iso.FindProperty("noteCatalog");
                if (ncProp != null)
                {
                    ncProp.arraySize = noteCatalog.Length;
                    for (int i = 0; i < noteCatalog.Length; i++)
                    {
                        ncProp.GetArrayElementAtIndex(i).objectReferenceValue = noteCatalog[i];
                    }
                }
            }
            iso.ApplyModifiedPropertiesWithoutUndo();

            InteractionDetector detector = player.AddComponent<InteractionDetector>();

            GameObject pivot = new GameObject("CameraPivot");
            pivot.transform.SetParent(player.transform, false);
            pivot.transform.localPosition = new Vector3(0f, 0.72f, 0f);
            pivot.AddComponent<HeadBob>();

            GameObject mainCamGo = new GameObject("Main Camera");
            mainCamGo.tag = "MainCamera";
            mainCamGo.transform.SetParent(pivot.transform, false);
            Camera mainCam = mainCamGo.AddComponent<Camera>();
            mainCam.nearClipPlane = 0.08f;
            mainCam.farClipPlane = 65f;
            mainCam.cullingMask = ~(1 << _layerInspection);
            mainCamGo.AddComponent<AudioListener>();
            UniversalAdditionalCameraData mainCamData = mainCamGo.AddComponent<UniversalAdditionalCameraData>();
            mainCamData.renderPostProcessing = true;

            // Inspection Overlay Camera & Stage
            GameObject inspCamGo = new GameObject("InspectionCamera");
            inspCamGo.transform.SetParent(mainCamGo.transform, false);
            Camera inspCam = inspCamGo.AddComponent<Camera>();
            inspCam.clearFlags = CameraClearFlags.Depth;
            inspCam.cullingMask = 1 << _layerInspection;
            inspCam.nearClipPlane = 0.05f;
            inspCam.farClipPlane = 10f;
            UniversalAdditionalCameraData inspCamData = inspCamGo.AddComponent<UniversalAdditionalCameraData>();
            inspCamData.renderType = CameraRenderType.Overlay;
            mainCamData.cameraStack.Add(inspCam);

            GameObject inspLightGo = new GameObject("InspectionLight");
            inspLightGo.transform.SetParent(inspCamGo.transform, false);
            inspLightGo.transform.localPosition = new Vector3(0.4f, 0.5f, 0.2f);
            Light inspLight = inspLightGo.AddComponent<Light>();
            inspLight.type = LightType.Directional;
            inspLight.intensity = 1.6f;
            inspLight.cullingMask = 1 << _layerInspection;

            GameObject inspStage = new GameObject("InspectionStage");
            inspStage.layer = _layerInspection;
            inspStage.transform.SetParent(inspCamGo.transform, false);
            inspStage.transform.localPosition = new Vector3(0f, 0f, 0.85f);

            InspectionSystem inspSys = player.AddComponent<InspectionSystem>();
            SetSerializedObject(inspSys, "playerController", fpc);
            SetSerializedObject(inspSys, "inspectionCamera", inspCam);
            SetSerializedObject(inspSys, "objectAnchor", inspStage.transform);
            SetSerializedObject(inspSys, "inspectionLight", inspLight);

            // Flashlight
            GameObject flashGo = new GameObject("Flashlight");
            flashGo.transform.SetParent(mainCamGo.transform, false);
            Light fl = flashGo.AddComponent<Light>();
            fl.type = LightType.Spot;
            fl.color = new Color(1.0f, 0.94f, 0.80f, 1f);
            fl.intensity = 24f;
            fl.range = 24f;
            fl.spotAngle = 58f;
            fl.innerSpotAngle = 24f;
            fl.shadows = LightShadows.Soft;

            FlashlightController fc = flashGo.AddComponent<FlashlightController>();
            SetSerializedObject(fc, "flashlightLight", fl);
            SetSerializedObject(fc, "toggleSfx", clickSfx);
            SetSerializedObject(fc, "emptyClickSfx", clickSfx);

            // Wire FirstPersonController & InteractionDetector references
            SetSerializedObject(fpc, "cameraPivot", pivot.transform);
            SetSerializedObject(fpc, "playerCamera", mainCam);
            SetSerializedObject(fpc, "flashlightController", fc);
            SetSerializedObject(fpc, "inspectionSystem", inspSys);
            SetSerializedObject(detector, "playerCamera", mainCam);
            SerializedObject dso = new SerializedObject(detector);
            SerializedProperty maskProp = dso.FindProperty("interactableLayerMask");
            if (maskProp != null)
            {
                maskProp.intValue = 1 << _layerInteractable;
                dso.ApplyModifiedPropertiesWithoutUndo();
            }

            return fpc;
        }

        private static GameObject CaptureOrLoadHudCanvasPrefab()
        {
            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(UiPrefabPath);
            if (existing != null)
            {
                return existing;
            }

            GameObject sceneCanvas = GameObject.Find("Canvas");
            if (sceneCanvas != null && sceneCanvas.GetComponentInChildren<HUDController>(true) != null)
            {
                EnsureDir("Assets/_Project/Prefabs/UI");
                return PrefabUtility.SaveAsPrefabAsset(sceneCanvas, UiPrefabPath);
            }

            return null;
        }

        private static void BuildUiCanvas(GameObject uiPrefab, FirstPersonController player)
        {
            if (uiPrefab != null)
            {
                GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(uiPrefab);
                instance.name = "Canvas";

                // Re-bind scene-local playerController reference & inject IllustrationImage for visual ritual scrolls!
                if (player != null)
                {
                    foreach (PauseMenu pm in instance.GetComponentsInChildren<PauseMenu>(true))
                    {
                        SetSerializedObject(pm, "playerController", player);
                    }
                    foreach (NoteUI noteUi in instance.GetComponentsInChildren<NoteUI>(true))
                    {
                        SetSerializedObject(noteUi, "playerController", player);
                        EnsureNoteIllustrationImage(noteUi);
                    }
                    BuildQuickInventoryUi(instance.transform, player);
                    BuildInspectionOverlayUi(instance.transform);
                    instance.AddComponent<ObjectiveHUDView>();
                    instance.AddComponent<SubtitleHUDView>();
                    instance.AddComponent<IntroPrologueView>();
                    instance.AddComponent<EndingScreenUI>();
                }
            }

            GameObject es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();
        }

        private static void EnsureNoteIllustrationImage(NoteUI noteUi)
        {
            if (noteUi == null) return;
            SerializedObject so = new SerializedObject(noteUi);
            GameObject panelRoot = so.FindProperty("notePanelRoot")?.objectReferenceValue as GameObject;
            if (panelRoot == null) return;

            Transform existing = panelRoot.transform.Find("IllustrationImage");
            Image img;
            if (existing != null)
            {
                img = existing.GetComponent<Image>();
            }
            else
            {
                GameObject go = new GameObject("IllustrationImage", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                go.transform.SetParent(panelRoot.transform, false);
                RectTransform rt = go.GetComponent<RectTransform>();
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = new Vector2(36f, 76f);
                rt.offsetMax = new Vector2(-36f, -74f);
                img = go.GetComponent<Image>();
                img.preserveAspect = true;
                img.raycastTarget = false;
                go.SetActive(false);
            }

            SetSerializedObject(noteUi, "illustrationImage", img);
        }

        private static void BuildQuickInventoryUi(Transform canvasTransform, FirstPersonController player)
        {
            if (canvasTransform == null) return;

            GameObject rootGo = new GameObject("QuickInventory_Root", typeof(RectTransform), typeof(QuickInventoryUI));
            rootGo.transform.SetParent(canvasTransform, false);
            RectTransform rootRt = rootGo.GetComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;

            GameObject panelGo = new GameObject("QuickInventoryPanel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            panelGo.transform.SetParent(rootGo.transform, false);
            RectTransform panelRt = panelGo.GetComponent<RectTransform>();
            panelRt.anchorMin = Vector2.zero;
            panelRt.anchorMax = Vector2.one;
            panelRt.offsetMin = Vector2.zero;
            panelRt.offsetMax = Vector2.zero;
            panelGo.GetComponent<Image>().color = new Color(0.03f, 0.035f, 0.04f, 0.80f);

            // Top-Left Red Header ("VẬT PHẨM" / "TÀI LIỆU")
            TMP_Text secTitle = MakeUiTmp("SectionTitleText", panelGo.transform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(68f, -54f), new Vector2(520f, 70f), "VẬT PHẨM", 46f, FontStyles.Bold, TextAlignmentOptions.Left, new Color(0.84f, 0.08f, 0.07f, 1f));

            // Sub-tab switcher buttons ("Vật phẩm" | "Tài liệu")
            Button itemsBtn = MakeUiTabButton("ItemsTabButton", panelGo.transform, new Vector2(68f, -124f), new Vector2(160f, 36f), "VẬT PHẨM", out TMP_Text itemsLbl);
            Button notesBtn = MakeUiTabButton("NotesTabButton", panelGo.transform, new Vector2(236f, -124f), new Vector2(160f, 36f), "TÀI LIỆU", out TMP_Text notesLbl);

            // Scrollable Left Column Container
            GameObject listGo = new GameObject("ListContainer", typeof(RectTransform), typeof(VerticalLayoutGroup));
            listGo.transform.SetParent(panelGo.transform, false);
            RectTransform listRt = listGo.GetComponent<RectTransform>();
            listRt.anchorMin = new Vector2(0f, 0f);
            listRt.anchorMax = new Vector2(0f, 1f);
            listRt.pivot = new Vector2(0f, 1f);
            listRt.anchoredPosition = new Vector2(68f, -176f);
            listRt.sizeDelta = new Vector2(460f, -240f);
            VerticalLayoutGroup vlg = listGo.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 8f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            // Template Entry Button (crimson slash highlight when selected)
            GameObject entryGo = new GameObject("EntryTemplateButton", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(LayoutElement));
            entryGo.transform.SetParent(listGo.transform, false);
            entryGo.GetComponent<LayoutElement>().preferredHeight = 46f;
            Image entryBg = entryGo.GetComponent<Image>();
            entryBg.color = new Color(0.76f, 0.06f, 0.05f, 0.90f);
            Button entryBtn = entryGo.GetComponent<Button>();
            TMP_Text entryTxt = MakeUiTmp("Label", entryGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, "Tên vật phẩm", 26f, FontStyles.Bold, TextAlignmentOptions.Left, Color.white);
            entryTxt.rectTransform.offsetMin = new Vector2(18f, 4f);
            entryTxt.rectTransform.offsetMax = new Vector2(-14f, -4f);

            TMP_Text emptyTxt = MakeUiTmp("EmptyListText", panelGo.transform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(68f, -196f), new Vector2(460f, 46f), "Chưa nhặt vật phẩm nào.", 22f, FontStyles.Italic, TextAlignmentOptions.Left, new Color(0.70f, 0.68f, 0.64f, 0.85f));

            // Right Column Details (placed cleanly above ControlsHintText!)
            TMP_Text detTitle = MakeUiTmp("DetailTitleText", panelGo.transform, new Vector2(0.5f, 0f), new Vector2(1f, 0f),
                new Vector2(0f, 178f), new Vector2(-120f, 44f), "", 30f, FontStyles.Bold, TextAlignmentOptions.Center, new Color(0.92f, 0.24f, 0.18f, 1f));
            TMP_Text detDesc = MakeUiTmp("DetailDescriptionText", panelGo.transform, new Vector2(0.5f, 0f), new Vector2(1f, 0f),
                new Vector2(0f, 118f), new Vector2(-120f, 58f), "", 21f, FontStyles.Normal, TextAlignmentOptions.Top, new Color(0.92f, 0.90f, 0.86f, 0.95f));
            detDesc.overflowMode = TextOverflowModes.Ellipsis;
            TMP_Text hintTxt = MakeUiTmp("ControlsHintText", panelGo.transform, new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-42f, 34f), new Vector2(720f, 34f), "[Chuột trái] Xoay  ·  [Cuộn] Thu phóng  ·  [Tab / ESC] Đóng", 18f, FontStyles.Normal, TextAlignmentOptions.Right, new Color(0.80f, 0.78f, 0.74f, 0.85f));

            QuickInventoryUI qui = rootGo.GetComponent<QuickInventoryUI>();
            SetSerializedObject(qui, "playerController", player);
            SetSerializedObject(qui, "panelRoot", panelGo);
            SetSerializedObject(qui, "sectionTitleText", secTitle);
            SetSerializedObject(qui, "itemsTabButton", itemsBtn);
            SetSerializedObject(qui, "notesTabButton", notesBtn);
            SetSerializedObject(qui, "itemsTabLabel", itemsLbl);
            SetSerializedObject(qui, "notesTabLabel", notesLbl);
            SetSerializedObject(qui, "listContainer", listGo.transform);
            SetSerializedObject(qui, "entryTemplateButton", entryBtn);
            SetSerializedObject(qui, "emptyListText", emptyTxt);
            SetSerializedObject(qui, "detailTitleText", detTitle);
            SetSerializedObject(qui, "detailDescriptionText", detDesc);
            SetSerializedObject(qui, "controlsHintText", hintTxt);
            panelGo.SetActive(false);
        }

        private static void BuildInspectionOverlayUi(Transform canvasTransform)
        {
            if (canvasTransform == null) return;

            GameObject rootGo = new GameObject("InspectionOverlay_Root", typeof(RectTransform), typeof(InspectionOverlayUI));
            rootGo.transform.SetParent(canvasTransform, false);
            RectTransform rootRt = rootGo.GetComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;

            GameObject panelGo = new GameObject("OverlayPanel", typeof(RectTransform));
            panelGo.transform.SetParent(rootGo.transform, false);
            RectTransform pRt = panelGo.GetComponent<RectTransform>();
            pRt.anchorMin = Vector2.zero;
            pRt.anchorMax = Vector2.one;
            pRt.offsetMin = Vector2.zero;
            pRt.offsetMax = Vector2.zero;

            // Top-left red title + short description (matching Tai Ương Inspect-Before-Pickup!)
            TMP_Text titleTxt = MakeUiTmp("TitleText", panelGo.transform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(68f, -52f), new Vector2(680f, 52f), "", 34f, FontStyles.Bold, TextAlignmentOptions.Left, new Color(0.92f, 0.14f, 0.12f, 1f));
            TMP_Text descTxt = MakeUiTmp("DescriptionText", panelGo.transform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(68f, -108f), new Vector2(640f, 64f), "", 20f, FontStyles.Normal, TextAlignmentOptions.TopLeft, new Color(0.92f, 0.90f, 0.86f, 0.92f));

            // Bottom-right controls prompt
            TMP_Text ctrlTxt = MakeUiTmp("ControlsText", panelGo.transform, new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-48f, 36f), new Vector2(780f, 40f), "[Chuột trái] Xoay   ·   [Cuộn] Thu phóng   ·   [E] Nhặt   ·   [ESC] Bỏ xuống", 22f, FontStyles.Bold, TextAlignmentOptions.Right, Color.white);

            InspectionOverlayUI ui = rootGo.GetComponent<InspectionOverlayUI>();
            SetSerializedObject(ui, "overlayRoot", panelGo);
            SetSerializedObject(ui, "titleText", titleTxt);
            SetSerializedObject(ui, "descriptionText", descTxt);
            SetSerializedObject(ui, "controlsText", ctrlTxt);
            panelGo.SetActive(false);
        }

        private static TMP_Text MakeUiTmp(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 sizeDelta,
            string text, float fontSize, FontStyles style, TextAlignmentOptions align, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = new Vector2(anchorMin.x == 1f ? 1f : (anchorMin.x == 0f ? 0f : 0.5f), anchorMin.y == 1f ? 1f : (anchorMin.y == 0f ? 0f : 0.5f));
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;
            TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.fontStyle = style;
            tmp.alignment = align;
            tmp.color = color;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            return tmp;
        }

        private static Button MakeUiTabButton(string name, Transform parent, Vector2 anchoredPos, Vector2 size, string label, out TMP_Text lbl)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            go.GetComponent<Image>().color = new Color(0.10f, 0.10f, 0.11f, 0.65f);
            lbl = MakeUiTmp("Text", go.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, label, 20f, FontStyles.Bold, TextAlignmentOptions.Center, Color.white);
            return go.GetComponent<Button>();
        }

        private static void SetupAtmosphereAndPostProcess()
        {
            GameObject dirGo = new GameObject("Directional Light (Moon)");
            dirGo.transform.rotation = Quaternion.Euler(26f, 122f, 0f);
            Light dl = dirGo.AddComponent<Light>();
            dl.type = LightType.Directional;
            dl.color = new Color(0.30f, 0.44f, 0.68f, 1f);
            dl.intensity = 0.25f;
            dl.shadows = LightShadows.Soft;
            dl.shadowStrength = 0.85f;

            Material nightSky = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Environment/Mat_NightSky_1994.mat");
            if (nightSky != null)
            {
                RenderSettings.skybox = nightSky;
            }

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.05f, 0.068f, 0.085f, 1f);
            RenderSettings.ambientEquatorColor = new Color(0.032f, 0.044f, 0.040f, 1f);
            RenderSettings.ambientGroundColor = new Color(0.015f, 0.018f, 0.018f, 1f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.022f, 0.030f, 0.028f, 1f);
            RenderSettings.fogDensity = 0.055f;

            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/_Project/Settings/HorrorPostProcessProfile.asset");
            GameObject volGo = new GameObject("Global Volume");
            Volume vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.weight = 1f;
            if (profile != null)
            {
                vol.sharedProfile = profile;
            }
        }

        // =========================================================================
        // INTERACTABLE / PUZZLE / HORROR HELPER BUILDERS
        // =========================================================================
        private static DoorInteractable BuildDoor(string name, Transform parent, Vector3 pos, float width, float height, Material mat,
            bool lockedByPuzzle, ItemData keyItem, AudioClip sfxCreak, string saveId, float rotY = 0f)
        {
            GameObject hinge = new GameObject(name);
            hinge.transform.SetParent(parent, false);
            hinge.transform.position = pos;
            hinge.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

            GameObject mesh = GameObject.CreatePrimitive(PrimitiveType.Cube);
            mesh.name = "Visual";
            mesh.layer = _layerInteractable;
            mesh.transform.SetParent(hinge.transform, false);
            mesh.transform.localPosition = new Vector3(width * 0.5f, height * 0.5f, 0f);
            mesh.transform.localScale = new Vector3(width, height, 0.09f);
            mesh.GetComponent<MeshRenderer>().sharedMaterial = mat;

            DoorInteractable door = hinge.AddComponent<DoorInteractable>();
            SetSerializedObject(door, "hingePivot", hinge.transform);
            SetSerializedObject(door, "openSfx", sfxCreak);
            SetSerializedObject(door, "closeSfx", sfxCreak);
            SetSerializedString(door, "saveUniqueId", saveId);
            SetSerializedBool(door, "lockedByPuzzle", lockedByPuzzle);
            if (keyItem != null)
            {
                SetSerializedBool(door, "startsLocked", true);
                SetSerializedObject(door, "requiredKey", keyItem);
            }

            return door;
        }

        private static SlidingIronGateInteractable BuildSlidingIronGate(string name, Transform parent, Vector3 pos, float rotY,
            float width, float height, Material mat, bool lockedByPuzzle, ItemData keyItem, AudioClip sfxGate, string saveId)
        {
            GameObject root = new GameObject(name);
            root.layer = _layerInteractable;
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            root.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

            BoxCollider col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, height * 0.5f, 0f);
            col.size = new Vector3(width, height, 0.2f);

            GameObject leaf = new GameObject("Visual");
            leaf.layer = _layerInteractable;
            leaf.transform.SetParent(root.transform, false);
            int bars = Mathf.Max(5, Mathf.RoundToInt(width * 5f));
            for (int i = 0; i < bars; i++)
            {
                float x = -width * 0.48f + (width * 0.96f) * (i / (float)(bars - 1));
                MakeVisualPart("Bar_" + i, leaf.transform, PrimitiveType.Cube, new Vector3(x, height * 0.5f, 0f), Vector3.zero, new Vector3(0.045f, height, 0.045f), mat);
            }
            MakeVisualPart("RailTop", leaf.transform, PrimitiveType.Cube, new Vector3(0f, height - 0.05f, 0f), Vector3.zero, new Vector3(width, 0.08f, 0.08f), mat);
            MakeVisualPart("RailMid", leaf.transform, PrimitiveType.Cube, new Vector3(0f, height * 0.45f, 0f), Vector3.zero, new Vector3(width, 0.55f, 0.03f), mat);

            SlidingIronGateInteractable gate = root.AddComponent<SlidingIronGateInteractable>();
            SetSerializedObject(gate, "slidingLeaf", leaf.transform);
            SetSerializedObject(gate, "blockingCollider", col);
            SetSerializedObject(gate, "slideSfx", sfxGate);
            SetSerializedObject(gate, "lockedRattleSfx", sfxGate);
            SetSerializedString(gate, "saveUniqueId", saveId);
            SetSerializedBool(gate, "lockedByPuzzle", lockedByPuzzle);
            if (keyItem != null)
            {
                SetSerializedBool(gate, "startsLocked", true);
                SetSerializedObject(gate, "requiredKey", keyItem);
            }

            return gate;
        }

        private static void BuildPadlock(
            string name, Transform parent, Vector3 pos, string code, Palette pal, AudioClip clickSfx, DoorInteractable targetDoor,
            float rotY = 0f, string saveId = "dt_padlock_z1", GameObject activateOnSolved = null)
        {
            GameObject root = new GameObject(name);
            root.layer = _layerInteractable;
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            root.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

            BoxCollider bc = root.AddComponent<BoxCollider>();
            bc.size = new Vector3(0.45f, 0.35f, 0.2f);

            GameObject fp = new GameObject("FocusPoint");
            fp.transform.SetParent(root.transform, false);
            fp.transform.localPosition = new Vector3(0f, 0.02f, -0.52f);

            Transform[] wheels = new Transform[4];
            float[] wx = { -0.135f, -0.045f, 0.045f, 0.135f };
            for (int i = 0; i < 4; i++)
            {
                GameObject w = new GameObject("Wheel_" + i);
                w.layer = _layerInteractable;
                w.transform.SetParent(root.transform, false);
                w.transform.localPosition = new Vector3(wx[i], 0f, 0f);
                BoxCollider wbc = w.AddComponent<BoxCollider>();
                wbc.size = new Vector3(0.075f, 0.125f, 0.125f);

                MakeVisualPart("Drum", w.transform, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0f, 0f, 90f), new Vector3(0.105f, 0.032f, 0.105f), pal.Brass);
                for (int d = 0; d < 10; d++)
                {
                    GameObject dg = new GameObject("D_" + d);
                    dg.layer = _layerInteractable;
                    dg.transform.SetParent(w.transform, false);
                    Quaternion q = Quaternion.Euler(-d * 36f, 0f, 0f);
                    dg.transform.localPosition = q * new Vector3(0f, 0f, -0.055f);
                    dg.transform.localRotation = q;
                    TextMeshPro tmp = dg.AddComponent<TextMeshPro>();
                    tmp.text = d.ToString();
                    tmp.fontSize = 0.30f;
                    tmp.fontStyle = FontStyles.Bold;
                    tmp.alignment = TextAlignmentOptions.Center;
                    tmp.color = new Color(0.98f, 0.94f, 0.80f, 1f);
                }

                wheels[i] = w.transform;
            }

            GameObject body = MakePropRoot("Visual", root.transform, Vector3.zero);
            MakeVisualPart("Frame", body.transform, PrimitiveType.Cube, new Vector3(0f, 0f, 0.045f), Vector3.zero, new Vector3(0.42f, 0.22f, 0.04f), pal.IronDark);
            MakeVisualPart("RedL", body.transform, PrimitiveType.Cube, new Vector3(-0.195f, 0f, -0.055f), Vector3.zero, new Vector3(0.025f, 0.012f, 0.01f), pal.PlasticRed);
            MakeVisualPart("RedR", body.transform, PrimitiveType.Cube, new Vector3(0.195f, 0f, -0.055f), Vector3.zero, new Vector3(0.025f, 0.012f, 0.01f), pal.PlasticRed);

            GameObject shackle = MakePropRoot("Shackle", root.transform, Vector3.zero);
            MakeVisualPart("ArmL", shackle.transform, PrimitiveType.Cylinder, new Vector3(-0.11f, 0.175f, 0.02f), Vector3.zero, new Vector3(0.032f, 0.09f, 0.032f), pal.Silver);
            MakeVisualPart("ArmR", shackle.transform, PrimitiveType.Cylinder, new Vector3(0.11f, 0.175f, 0.02f), Vector3.zero, new Vector3(0.032f, 0.09f, 0.032f), pal.Silver);
            MakeVisualPart("Arch", shackle.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.26f, 0.02f), new Vector3(0f, 0f, 90f), new Vector3(0.032f, 0.115f, 0.032f), pal.Silver);

            PadlockPuzzle pad = root.AddComponent<PadlockPuzzle>();
            SetSerializedString(pad, "saveUniqueId", saveId);
            SetSerializedString(pad, "targetCode", code);
            SetSerializedObject(pad, "cameraFocusPoint", fp.transform);
            SetSerializedObject(pad, "shackleTransform", shackle.transform);
            SetSerializedObject(pad, "wheelClickSfx", clickSfx);

            SerializedObject so = new SerializedObject(pad);
            SerializedProperty arr = so.FindProperty("wheelTransforms");
            if (arr != null)
            {
                arr.arraySize = 4;
                for (int i = 0; i < 4; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = wheels[i];
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            if (targetDoor != null)
            {
                UnityEditor.Events.UnityEventTools.AddPersistentListener(pad.OnPuzzleSolved, targetDoor.Unlock);
            }

            if (activateOnSolved != null)
            {
                UnityEditor.Events.UnityEventTools.AddBoolPersistentListener(pad.OnPuzzleSolved, activateOnSolved.SetActive, true);
            }
        }

        private static void BuildRadioTuner(string name, Transform parent, Vector3 pos, ItemData cassetteItem,
            Palette pal, AudioClip staticClip, AudioClip clueClip, AudioClip voiceClip, AudioClip solvedClip)
        {
            GameObject root = new GameObject(name);
            root.layer = _layerInteractable;
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            root.transform.rotation = Quaternion.Euler(0f, 180f, 0f);

            BoxCollider bc = root.AddComponent<BoxCollider>();
            bc.size = new Vector3(0.42f, 0.26f, 0.18f);

            GameObject vis = MakePropRoot("Visual", root.transform, Vector3.zero);
            MakeVisualPart("Body", vis.transform, PrimitiveType.Cube, Vector3.zero, Vector3.zero, new Vector3(0.38f, 0.22f, 0.14f), pal.WoodDark);
            MakeVisualPart("DialPanel", vis.transform, PrimitiveType.Cube, new Vector3(0f, 0.04f, -0.072f), Vector3.zero, new Vector3(0.30f, 0.06f, 0.01f), pal.AltarYellow);
            GameObject needle = MakeVisualPart("Needle", vis.transform, PrimitiveType.Cube, new Vector3(-0.12f, 0.04f, -0.08f), Vector3.zero, new Vector3(0.012f, 0.065f, 0.012f), pal.PlasticRed);

            // Digital/etched frequency readout on the front face of the radio so players see MHz clearly while tuning!
            GameObject freqGo = new GameObject("FreqDisplay");
            freqGo.layer = _layerInteractable;
            freqGo.transform.SetParent(vis.transform, false);
            freqGo.transform.localPosition = new Vector3(0f, -0.045f, -0.076f);
            TextMeshPro freqTmp = freqGo.AddComponent<TextMeshPro>();
            freqTmp.text = "89.2 MHz";
            freqTmp.fontSize = 0.42f;
            freqTmp.fontStyle = FontStyles.Bold;
            freqTmp.alignment = TextAlignmentOptions.Center;
            freqTmp.color = new Color(0.95f, 0.25f, 0.18f, 1f);
            RectTransform frt = freqGo.GetComponent<RectTransform>();
            if (frt != null) frt.sizeDelta = new Vector2(0.34f, 0.08f);

            GameObject fp = new GameObject("FocusPoint");
            fp.transform.SetParent(root.transform, false);
            fp.transform.localPosition = new Vector3(0f, 0.02f, -0.50f);

            AudioSource srcStatic = root.AddComponent<AudioSource>();
            srcStatic.clip = staticClip;
            srcStatic.loop = true;
            srcStatic.playOnAwake = false;
            srcStatic.spatialBlend = 1f;
            srcStatic.rolloffMode = AudioRolloffMode.Linear;
            srcStatic.minDistance = 0.8f;
            srcStatic.maxDistance = 5.0f;
            srcStatic.dopplerLevel = 0f;

            AudioSource srcClue = root.AddComponent<AudioSource>();
            srcClue.clip = clueClip;
            srcClue.loop = true;
            srcClue.playOnAwake = false;
            srcClue.spatialBlend = 1f;
            srcClue.rolloffMode = AudioRolloffMode.Linear;
            srcClue.minDistance = 0.8f;
            srcClue.maxDistance = 5.0f;
            srcClue.dopplerLevel = 0f;

            AudioSource srcVoice = root.AddComponent<AudioSource>();
            srcVoice.clip = voiceClip;
            srcVoice.loop = false;
            srcVoice.playOnAwake = false;
            srcVoice.spatialBlend = 1f;
            srcVoice.rolloffMode = AudioRolloffMode.Linear;
            srcVoice.minDistance = 0.8f;
            srcVoice.maxDistance = 5.0f;
            srcVoice.dopplerLevel = 0f;

            RadioTunerPuzzle radio = root.AddComponent<RadioTunerPuzzle>();
            SetSerializedString(radio, "saveUniqueId", "dt_radio_z2");
            SetSerializedObject(radio, "requiredCassette", cassetteItem);
            SetSerializedObject(radio, "cameraFocusPoint", fp.transform);
            SetSerializedObject(radio, "dialNeedle", needle.transform);
            SetSerializedObject(radio, "frequencyDisplayText", freqTmp);
            SetSerializedObject(radio, "staticLoopSource", srcStatic);
            SetSerializedObject(radio, "clueLoopSource", srcClue);
            SetSerializedObject(radio, "voiceAudioSource", srcVoice);
            SetSerializedFloat(radio, "voiceMaxHearDistance", 5.0f);
            SetSerializedObject(radio, "solvedChimeSfx", solvedClip);
            SetSerializedObject(radio, "solvedVoiceClip", voiceClip);
        }

        private static RedThreadBarrierInteractable BuildRedThreadBarrier(string name, Transform parent, Vector3 pos, ItemData scissorsItem, Palette pal, AudioClip snipSfx)
        {
            GameObject root = new GameObject(name);
            root.layer = _layerInteractable;
            root.transform.SetParent(parent, false);
            root.transform.position = pos;

            BoxCollider bc = root.AddComponent<BoxCollider>();
            bc.size = new Vector3(1.9f, 2.5f, 0.6f);

            GameObject vis = MakePropRoot("Visual", root.transform, Vector3.zero);
            for (int i = 0; i < 14; i++)
            {
                float y = -0.9f + (i % 7) * 0.34f;
                float rz = (i % 2 == 0 ? 18f : -22f) + (i * 3f);
                MakeVisualPart("Thread_" + i, vis.transform, PrimitiveType.Cylinder, new Vector3(0f, y, (i % 3 - 1) * 0.14f),
                    new Vector3(0f, 0f, 90f + rz), new Vector3(0.015f, 1.05f, 0.015f), pal.RedThreadGlow);
            }
            // Hanging photos & talismans on red threads
            for (int p = 0; p < 4; p++)
            {
                MakeVisualPart("HangingPhoto_" + p, vis.transform, PrimitiveType.Cube,
                    new Vector3(-0.45f + p * 0.3f, 0.25f + (p % 2) * 0.3f, (p % 2 == 0 ? -0.1f : 0.1f)),
                    new Vector3(0f, 0f, (p - 1.5f) * 8f), new Vector3(0.22f, 0.28f, 0.01f), pal.AltarYellow);
            }

            RedThreadBarrierInteractable barrier = root.AddComponent<RedThreadBarrierInteractable>();
            SetSerializedString(barrier, "saveUniqueId", "dt_barrier_z3_threads");
            SetSerializedObject(barrier, "requiredTool", scissorsItem);
            SetSerializedObject(barrier, "threadVisualRoot", vis);
            SetSerializedObject(barrier, "blockingCollider", bc);
            SetSerializedObject(barrier, "cutSfx", snipSfx);
            return barrier;
        }

        private static AltarRitualPuzzle BuildAltarRitualPuzzle(string name, Transform parent, Vector3 centerPos, ItemData[] offeringItems,
            Palette pal, AudioClip rotateSfx, AudioClip solvedSfx, GameObject rewardRoot)
        {
            GameObject root = new GameObject(name);
            root.layer = _layerInteractable;
            root.transform.SetParent(parent, false);
            root.transform.position = centerPos;

            BoxCollider bc = root.AddComponent<BoxCollider>();
            bc.center = new Vector3(0f, 0.12f, 0f);
            bc.size = new Vector3(1.1f, 0.3f, 1.1f);

            GameObject trayVis = MakePropRoot("Visual", root.transform, Vector3.zero);
            MakeVisualPart("BrassTray", trayVis.transform, PrimitiveType.Cylinder, Vector3.zero, Vector3.zero, new Vector3(0.95f, 0.03f, 0.95f), pal.Brass);
            MakeVisualPart("RedCrossTalisman1", trayVis.transform, PrimitiveType.Cube, new Vector3(0f, 0.035f, 0f), new Vector3(0f, 45f, 0f), new Vector3(0.82f, 0.01f, 0.14f), pal.PlasticRed);
            MakeVisualPart("RedCrossTalisman2", trayVis.transform, PrimitiveType.Cube, new Vector3(0f, 0.035f, 0f), new Vector3(0f, -45f, 0f), new Vector3(0.82f, 0.01f, 0.14f), pal.PlasticRed);

            // 3 placed offering visuals (hidden until player places each item)
            GameObject[] placedVis = new GameObject[3];
            placedVis[0] = MakeVisualPart("Placed_Incense", root.transform, PrimitiveType.Cylinder, new Vector3(-0.22f, 0.14f, 0f), Vector3.zero, new Vector3(0.08f, 0.14f, 0.08f), pal.CandleRed);
            placedVis[1] = MakeVisualPart("Placed_WaterCup", root.transform, PrimitiveType.Cylinder, new Vector3(0.22f, 0.10f, 0f), Vector3.zero, new Vector3(0.11f, 0.08f, 0.11f), pal.Silver);
            placedVis[2] = MakeVisualPart("Placed_Talisman", root.transform, PrimitiveType.Cube, new Vector3(0f, 0.055f, -0.22f), Vector3.zero, new Vector3(0.18f, 0.015f, 0.24f), pal.AltarYellow);
            for (int i = 0; i < 3; i++) placedVis[i].SetActive(false);

            AltarRitualPuzzle ritual = root.AddComponent<AltarRitualPuzzle>();
            SetSerializedString(ritual, "saveUniqueId", "dt_puzzle_z5_altar");
            SetSerializedInt(ritual, "directionCount", 8);
            SetSerializedObject(ritual, "placeOfferingSfx", rotateSfx);
            SetSerializedObject(ritual, "puppetRotateSfx", rotateSfx);
            SetSerializedObject(ritual, "ritualSolvedSfx", solvedSfx);

            // 4 Large Lacquered Wooden Puppets matching the minimalist 4-dot Diagram when facing the Altar (+Z = Top):
            //   I  (Top-Left:  -X, +Z) : start 0 (N)  -> target 2 (E  →, facing Tượng II)
            //   II (Top-Right: +X, +Z) : start 2 (E)  -> target 5 (SW ↙, facing Tượng III)
            //   III(Bot-Left:  -X, -Z) : start 5 (SW) -> target 0 (N  ↑, facing Tượng I)
            //   IV (Bot-Right: +X, -Z) : start 3 (SE) -> target 6 (W  ←, facing Tượng III)
            Vector3[] pOffsets = {
                new Vector3(-1.55f, 0f,  1.25f),
                new Vector3( 1.55f, 0f,  1.25f),
                new Vector3(-1.55f, 0f, -1.25f),
                new Vector3( 1.55f, 0f, -1.25f)
            };
            int[] initialSteps = { 0, 2, 5, 3 };
            int[] targetSteps  = { 2, 5, 0, 6 };
            string[] romanLabels = { "I", "II", "III", "IV" };
            Transform[] puppetTrs = new Transform[4];

            for (int i = 0; i < 4; i++)
            {
                GameObject pGo = new GameObject("RitualPuppet_" + romanLabels[i]);
                pGo.layer = _layerInteractable;
                pGo.transform.SetParent(root.transform, false);
                pGo.transform.localPosition = pOffsets[i];
                BoxCollider pbc = pGo.AddComponent<BoxCollider>();
                pbc.center = new Vector3(0f, 0.72f, 0f);
                pbc.size = new Vector3(0.55f, 1.44f, 0.55f);

                BuildWoodenPuppetMesh(pGo.transform, pal, scale: 1.45f);

                AltarPuppetInteractable pi = pGo.AddComponent<AltarPuppetInteractable>();
                SetSerializedObject(pi, "ownerPuzzle", ritual);
                SetSerializedInt(pi, "puppetIndex", i);
                puppetTrs[i] = pGo.transform;
            }

            // Wire Serialized arrays on AltarRitualPuzzle
            SerializedObject so = new SerializedObject(ritual);
            SerializedProperty offArr = so.FindProperty("offeringSlots");
            if (offArr != null)
            {
                offArr.arraySize = 3;
                for (int i = 0; i < 3; i++)
                {
                    SerializedProperty el = offArr.GetArrayElementAtIndex(i);
                    el.FindPropertyRelative("requiredItem").objectReferenceValue = offeringItems[i];
                    el.FindPropertyRelative("placedVisualObject").objectReferenceValue = placedVis[i];
                }
            }
            SerializedProperty pupArr = so.FindProperty("puppets");
            if (pupArr != null)
            {
                pupArr.arraySize = 4;
                for (int i = 0; i < 4; i++)
                {
                    SerializedProperty el = pupArr.GetArrayElementAtIndex(i);
                    el.FindPropertyRelative("puppetTransform").objectReferenceValue = puppetTrs[i];
                    el.FindPropertyRelative("initialStep").intValue = initialSteps[i];
                    el.FindPropertyRelative("targetStep").intValue = targetSteps[i];
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            if (rewardRoot != null)
            {
                UnityEditor.Events.UnityEventTools.AddBoolPersistentListener(ritual.OnPuzzleSolved, rewardRoot.SetActive, true);
            }

            return ritual;
        }

        private static void BuildFuseBox(string name, Transform parent, Vector3 pos, ItemData fuseItem, int slotCount, Palette pal,
            AudioClip clickSfx, FlickeringLight targetLight, SlidingIronGateInteractable exitGate, GhostEventController finalGhost)
        {
            GameObject root = new GameObject(name);
            root.layer = _layerInteractable;
            root.transform.SetParent(parent, false);
            root.transform.position = pos;

            BoxCollider bc = root.AddComponent<BoxCollider>();
            bc.size = new Vector3(0.55f, 0.65f, 0.25f);
            MakeVisualPart("Visual", root.transform, PrimitiveType.Cube, Vector3.zero, Vector3.zero, new Vector3(0.48f, 0.58f, 0.16f), pal.IronDark);

            // Visual installed fuses inside the fusebox (appear as player installs each of the 2 fuses)
            GameObject[] fuseVis = new GameObject[slotCount];
            for (int i = 0; i < slotCount; i++)
            {
                float x = (i - (slotCount - 1) * 0.5f) * 0.14f;
                fuseVis[i] = MakeVisualPart("InstalledFuse_" + i, root.transform, PrimitiveType.Cylinder, new Vector3(x, 0.04f, -0.09f), Vector3.zero, new Vector3(0.05f, 0.12f, 0.05f), pal.Silver);
                fuseVis[i].SetActive(false);
            }

            FuseBoxPuzzle fb = root.AddComponent<FuseBoxPuzzle>();
            SetSerializedString(fb, "saveUniqueId", "dt_fusebox_z6");
            SetSerializedObject(fb, "insertFuseSfx", clickSfx);
            SetSerializedObject(fb, "powerRestoredSfx", clickSfx);

            // IMPORTANT: FuseBoxPuzzle field is named "slots" with child "requiredItem" & "installedVisual"!
            SerializedObject so = new SerializedObject(fb);
            SerializedProperty slotArr = so.FindProperty("slots");
            if (slotArr != null)
            {
                slotArr.arraySize = slotCount;
                for (int i = 0; i < slotCount; i++)
                {
                    SerializedProperty el = slotArr.GetArrayElementAtIndex(i);
                    SerializedProperty reqProp = el.FindPropertyRelative("requiredItem");
                    if (reqProp != null) reqProp.objectReferenceValue = fuseItem;
                    SerializedProperty visProp = el.FindPropertyRelative("installedVisual");
                    if (visProp != null) visProp.objectReferenceValue = fuseVis[i];
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            if (targetLight != null)
            {
                UnityEditor.Events.UnityEventTools.AddBoolPersistentListener(fb.OnPuzzleSolved, targetLight.SetPowerState, true);
            }
            if (exitGate != null)
            {
                UnityEditor.Events.UnityEventTools.AddPersistentListener(fb.OnPuzzleSolved, exitGate.Unlock);
            }
            if (finalGhost != null)
            {
                UnityEditor.Events.UnityEventTools.AddPersistentListener(fb.OnPuzzleSolved, finalGhost.TriggerGhost);
            }
        }

        private static void BuildInspectableStatue(string name, Transform parent, Vector3 pos, Palette pal)
        {
            GameObject root = new GameObject(name);
            root.layer = _layerInteractable;
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            root.transform.rotation = Quaternion.Euler(0f, 180f, 0f);

            CapsuleCollider cap = root.AddComponent<CapsuleCollider>();
            cap.center = new Vector3(0f, 0.28f, 0f);
            cap.radius = 0.18f;
            cap.height = 0.56f;

            BuildWoodenPuppetMesh(root.transform, pal, scale: 0.45f);

            InspectableInteractable insp = root.AddComponent<InspectableInteractable>();
            SetSerializedString(insp, "displayNameOverride", "Tượng rối gỗ cổ");
            GameObject existingPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Props/Prefab_OldStatue_Inspect.prefab");
            if (existingPrefab != null)
            {
                SetSerializedObject(insp, "inspectPrefabOverride", existingPrefab);
            }
        }

        private static void BuildShiftingPuppet(string name, Transform parent, Vector3 pos, float rotY, Palette pal, AudioClip creakSfx, string saveId)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            root.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

            GameObject headPivot = BuildWoodenPuppetMesh(root.transform, pal, scale: 1.25f);
            StatueShiftController ctrl = root.AddComponent<StatueShiftController>();
            SetSerializedString(ctrl, "saveUniqueId", saveId);
            SetSerializedObject(ctrl, "targetPart", headPivot.transform);
            SetSerializedObject(ctrl, "woodCreakSfx", creakSfx);
        }

        private static GameObject BuildWoodenPuppetMesh(Transform parent, Palette pal, float scale)
        {
            GameObject vis = MakePropRoot("Visual", parent, Vector3.zero);
            vis.transform.localScale = Vector3.one * scale;
            MakeVisualPart("Base", vis.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.06f, 0f), Vector3.zero, new Vector3(0.38f, 0.06f, 0.38f), pal.WoodDark);
            MakeVisualPart("Body", vis.transform, PrimitiveType.Capsule, new Vector3(0f, 0.48f, 0f), Vector3.zero, new Vector3(0.30f, 0.32f, 0.22f), pal.WoodDark);
            MakeVisualPart("RedSash", vis.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.38f, 0f), Vector3.zero, new Vector3(0.32f, 0.05f, 0.24f), pal.CandleRed);
            MakeVisualPart("ArmL", vis.transform, PrimitiveType.Capsule, new Vector3(-0.22f, 0.48f, 0.04f), new Vector3(15f, 0f, -20f), new Vector3(0.08f, 0.20f, 0.08f), pal.WoodDark);
            MakeVisualPart("ArmR", vis.transform, PrimitiveType.Capsule, new Vector3( 0.22f, 0.48f, 0.04f), new Vector3(15f, 0f,  20f), new Vector3(0.08f, 0.20f, 0.08f), pal.WoodDark);

            GameObject headPivot = new GameObject("HeadPivot");
            headPivot.transform.SetParent(vis.transform, false);
            headPivot.transform.localPosition = new Vector3(0f, 0.86f, 0f);
            MakeVisualPart("Head", headPivot.transform, PrimitiveType.Sphere, Vector3.zero, Vector3.zero, new Vector3(0.28f, 0.30f, 0.26f), pal.FabricWhiteSheer);
            MakeVisualPart("Hair", headPivot.transform, PrimitiveType.Sphere, new Vector3(0f, 0.04f, -0.03f), Vector3.zero, new Vector3(0.29f, 0.27f, 0.27f), pal.IronDark);
            MakeVisualPart("EyeL", headPivot.transform, PrimitiveType.Sphere, new Vector3(-0.055f, 0.01f, 0.12f), Vector3.zero, new Vector3(0.04f, 0.03f, 0.02f), pal.IronDark);
            MakeVisualPart("EyeR", headPivot.transform, PrimitiveType.Sphere, new Vector3( 0.055f, 0.01f, 0.12f), Vector3.zero, new Vector3(0.04f, 0.03f, 0.02f), pal.IronDark);
            MakeVisualPart("Lips", headPivot.transform, PrimitiveType.Sphere, new Vector3(0f, -0.065f, 0.12f), Vector3.zero, new Vector3(0.05f, 0.02f, 0.02f), pal.CandleRed);
            return headPivot;
        }

        private static GhostEventController BuildGhost(string name, Transform parent, Vector3 pos, float rotY, Palette pal, AudioClip scareSfx, GhostScenarioType scenario)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            root.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

            // Reuse detailed Vietnamese Ao Dai Ghost materials from Props (with fallback to Palette)
            Material matCloth  = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Props/Mat_Ghost_AoDai.mat") ?? pal.FabricWhiteSheer;
            Material matFace   = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Props/Mat_Ghost_PaleFace.mat") ?? pal.FabricWhiteSheer;
            Material matBlood  = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Props/Mat_Ghost_BloodStain.mat") ?? pal.CandleRed;
            Material matHair   = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Props/Mat_Ghost_HairBlack.mat") ?? pal.IronDark;
            Material matHollow = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Props/Mat_Ghost_Hollow.mat") ?? pal.IronDark;
            Material matPupil  = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Props/Mat_Ghost_PupilGlow.mat") ?? pal.LampEmissive;

            GameObject vis = MakePropRoot("Visual", root.transform, Vector3.zero);
            // Soft Ao Dai skirt + hem blood stains + slender waist/chest + traditional standing collar
            MakeVisualPart("AoDai_Skirt", vis.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.62f, 0f), Vector3.zero, new Vector3(0.32f, 0.46f, 0.21f), matCloth);
            MakeVisualPart("HemStain1",   vis.transform, PrimitiveType.Cube,     new Vector3(-0.05f, 0.28f, 0.105f), new Vector3(-4f, 0f, 6f), new Vector3(0.12f, 0.22f, 0.015f), matBlood);
            MakeVisualPart("HemStain2",   vis.transform, PrimitiveType.Cube,     new Vector3( 0.06f, 0.24f, 0.102f), new Vector3(-4f, 0f, -8f), new Vector3(0.10f, 0.18f, 0.015f), matBlood);
            MakeVisualPart("Waist",       vis.transform, PrimitiveType.Cylinder, new Vector3(0f, 1.12f, 0f), Vector3.zero, new Vector3(0.24f, 0.12f, 0.16f), matCloth);
            MakeVisualPart("Chest",       vis.transform, PrimitiveType.Capsule,  new Vector3(0f, 1.34f, 0f), Vector3.zero, new Vector3(0.32f, 0.20f, 0.19f), matCloth);
            MakeVisualPart("Collar",      vis.transform, PrimitiveType.Cylinder, new Vector3(0f, 1.53f, 0.01f), Vector3.zero, new Vector3(0.125f, 0.045f, 0.125f), matCloth);
            MakeVisualPart("ShoulderL",   vis.transform, PrimitiveType.Sphere,   new Vector3(-0.18f, 1.44f, 0f), Vector3.zero, new Vector3(0.12f, 0.11f, 0.12f), matCloth);
            MakeVisualPart("ShoulderR",   vis.transform, PrimitiveType.Sphere,   new Vector3( 0.18f, 1.44f, 0f), Vector3.zero, new Vector3(0.12f, 0.11f, 0.12f), matCloth);

            // Thin arms + bony hands with 4 elongated fingers
            MakeVisualPart("UpperArmL", vis.transform, PrimitiveType.Capsule, new Vector3(-0.21f, 1.28f, 0.02f), new Vector3(8f, 0f, -10f), new Vector3(0.085f, 0.18f, 0.085f), matCloth);
            MakeVisualPart("UpperArmR", vis.transform, PrimitiveType.Capsule, new Vector3( 0.21f, 1.28f, 0.02f), new Vector3(8f, 0f,  10f), new Vector3(0.085f, 0.18f, 0.085f), matCloth);
            MakeVisualPart("ForeArmL",  vis.transform, PrimitiveType.Capsule, new Vector3(-0.24f, 1.03f, 0.07f), new Vector3(16f, 0f, -6f), new Vector3(0.075f, 0.16f, 0.075f), matCloth);
            MakeVisualPart("ForeArmR",  vis.transform, PrimitiveType.Capsule, new Vector3( 0.24f, 1.03f, 0.07f), new Vector3(16f, 0f,  6f), new Vector3(0.075f, 0.16f, 0.075f), matCloth);
            for (int s = -1; s <= 1; s += 2)
            {
                GameObject hand = MakePropRoot(s < 0 ? "HandL" : "HandR", vis.transform, new Vector3(s * 0.255f, 0.87f, 0.11f));
                hand.transform.localRotation = Quaternion.Euler(20f, 0f, s * 8f);
                MakeVisualPart("Palm", hand.transform, PrimitiveType.Sphere, Vector3.zero, Vector3.zero, new Vector3(0.055f, 0.075f, 0.032f), matFace);
                for (int f = 0; f < 4; f++)
                {
                    float fx = (f - 1.5f) * 0.015f;
                    MakeVisualPart("Finger_" + f, hand.transform, PrimitiveType.Capsule, new Vector3(fx, -0.055f, 0.01f), new Vector3(18f, 0f, 0f), new Vector3(0.012f, 0.042f, 0.012f), matFace);
                }
            }

            // Natural draped long black hair down the back
            MakeVisualPart("HairBackMain", vis.transform, PrimitiveType.Cube, new Vector3(0f, 1.36f, -0.11f), new Vector3(4f, 0f, 0f), new Vector3(0.30f, 0.78f, 0.07f), matHair);
            MakeVisualPart("HairBackL",    vis.transform, PrimitiveType.Cube, new Vector3(-0.10f, 1.36f, -0.11f), new Vector3(4f, 0f, -4f), new Vector3(0.09f, 0.64f, 0.07f), matHair);
            MakeVisualPart("HairBackR",    vis.transform, PrimitiveType.Cube, new Vector3( 0.10f, 1.36f, -0.11f), new Vector3(4f, 0f,  4f), new Vector3(0.09f, 0.68f, 0.07f), matHair);

            // Neck + Eerily tilted head (22 deg) with hollow sockets, glowing pale pupils, open mouth & blood streak
            MakeVisualPart("Neck", vis.transform, PrimitiveType.Cylinder, new Vector3(0f, 1.59f, 0.01f), new Vector3(8f, 0f, 10f), new Vector3(0.085f, 0.06f, 0.085f), matFace);
            GameObject headPivot = MakePropRoot("HeadPivot", vis.transform, new Vector3(0.015f, 1.71f, 0.03f));
            headPivot.transform.localRotation = Quaternion.Euler(10f, 0f, 22f);
            MakeVisualPart("Skull",      headPivot.transform, PrimitiveType.Sphere, new Vector3(0f, 0.02f, 0f), Vector3.zero, new Vector3(0.20f, 0.25f, 0.21f), matFace);
            MakeVisualPart("Jaw",        headPivot.transform, PrimitiveType.Sphere, new Vector3(0f, -0.075f, 0.025f), Vector3.zero, new Vector3(0.135f, 0.13f, 0.15f), matFace);
            MakeVisualPart("EyeSocketL", headPivot.transform, PrimitiveType.Sphere, new Vector3(-0.044f, 0.018f, 0.092f), Vector3.zero, new Vector3(0.046f, 0.056f, 0.032f), matHollow);
            MakeVisualPart("EyeSocketR", headPivot.transform, PrimitiveType.Sphere, new Vector3( 0.044f, 0.018f, 0.092f), Vector3.zero, new Vector3(0.046f, 0.056f, 0.032f), matHollow);
            MakeVisualPart("PupilL",     headPivot.transform, PrimitiveType.Sphere, new Vector3(-0.042f, 0.018f, 0.106f), Vector3.zero, new Vector3(0.013f, 0.013f, 0.008f), matPupil);
            MakeVisualPart("PupilR",     headPivot.transform, PrimitiveType.Sphere, new Vector3( 0.042f, 0.018f, 0.106f), Vector3.zero, new Vector3(0.013f, 0.013f, 0.008f), matPupil);
            MakeVisualPart("MouthOpen",  headPivot.transform, PrimitiveType.Sphere, new Vector3(0f, -0.072f, 0.092f), Vector3.zero, new Vector3(0.048f, 0.068f, 0.032f), matHollow);
            MakeVisualPart("BloodTear",  headPivot.transform, PrimitiveType.Cube,   new Vector3(0.022f, -0.108f, 0.096f), new Vector3(0f, 0f, -8f), new Vector3(0.010f, 0.045f, 0.008f), matBlood);
            MakeVisualPart("HairCrown",  headPivot.transform, PrimitiveType.Sphere, new Vector3(0f, 0.045f, -0.022f), Vector3.zero, new Vector3(0.235f, 0.24f, 0.245f), matHair);
            MakeVisualPart("HairVeilL",  headPivot.transform, PrimitiveType.Cube,   new Vector3(-0.062f, -0.05f, 0.102f), new Vector3(0f, 0f, -10f), new Vector3(0.028f, 0.26f, 0.012f), matHair);
            MakeVisualPart("HairVeilR",  headPivot.transform, PrimitiveType.Cube,   new Vector3( 0.072f, -0.03f, 0.098f), new Vector3(0f, 0f,  12f), new Vector3(0.022f, 0.22f, 0.012f), matHair);

            // Subtle cold rim light attached to Ghost Visual (turns off automatically when ghost vanishes!)
            GameObject eerieGo = new GameObject("Ghost_EerieLight");
            eerieGo.transform.SetParent(vis.transform, false);
            eerieGo.transform.localPosition = new Vector3(0f, 1.55f, 0.52f);
            Light el = eerieGo.AddComponent<Light>();
            el.type = LightType.Point;
            el.color = new Color(0.50f, 0.78f, 0.72f, 1f);
            el.intensity = 0.40f;
            el.range = 2.2f;
            el.shadows = LightShadows.None;

            GhostEventController ctrl = root.AddComponent<GhostEventController>();
            SetSerializedString(ctrl, "saveUniqueId", "dt_" + name.ToLower());
            SetSerializedObject(ctrl, "ghostVisualRoot", vis);
            SetSerializedObject(ctrl, "appearSfx", scareSfx);
            SerializedObject so = new SerializedObject(ctrl);
            SerializedProperty scen = so.FindProperty("scenario");
            if (scen != null) { scen.enumValueIndex = (int)scenario; so.ApplyModifiedPropertiesWithoutUndo(); }
            return ctrl;
        }

        private static void BuildScissorsPickup(string name, Transform parent, Vector3 pos, ItemData itemData, string saveId, Palette pal)
        {
            GameObject go = new GameObject(name);
            go.layer = _layerInteractable;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            BoxCollider bc = go.AddComponent<BoxCollider>();
            bc.size = new Vector3(0.28f, 0.10f, 0.16f);

            GameObject vis = MakePropRoot("Visual", go.transform, Vector3.zero);
            // Two crossed metallic blades + pivot screw + two dark handle rings resting flat on jar lid!
            MakeVisualPart("Blade1", vis.transform, PrimitiveType.Cube, new Vector3(0.05f, 0.008f, 0.01f), new Vector3(0f, 12f, 0f), new Vector3(0.16f, 0.008f, 0.018f), pal.Silver);
            MakeVisualPart("Blade2", vis.transform, PrimitiveType.Cube, new Vector3(0.05f, 0.014f, -0.01f), new Vector3(0f, -12f, 0f), new Vector3(0.16f, 0.008f, 0.018f), pal.Silver);
            MakeVisualPart("Pivot",  vis.transform, PrimitiveType.Cylinder, new Vector3(-0.01f, 0.011f, 0f), Vector3.zero, new Vector3(0.016f, 0.01f, 0.016f), pal.Brass);
            MakeVisualPart("Loop1",  vis.transform, PrimitiveType.Cylinder, new Vector3(-0.075f, 0.01f,  0.032f), Vector3.zero, new Vector3(0.055f, 0.008f, 0.045f), pal.IronDark);
            MakeVisualPart("Loop2",  vis.transform, PrimitiveType.Cylinder, new Vector3(-0.075f, 0.01f, -0.032f), Vector3.zero, new Vector3(0.055f, 0.008f, 0.045f), pal.IronDark);

            ItemPickup pickup = go.AddComponent<ItemPickup>();
            SetSerializedObject(pickup, "itemData", itemData);
            SetSerializedString(pickup, "saveUniqueId", saveId);
        }

        private static void MakeInvisibleBlocker(string name, Transform parent, Vector3 pos, Vector3 size)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.isStatic = true;
            BoxCollider bc = go.AddComponent<BoxCollider>();
            bc.size = size;
        }

        private static void BuildScareTrigger(string name, Transform parent, Vector3 pos, Vector3 size, string saveId,
            Action[] _, CrtTvScareProp crtTv, CeilingFanSpinner fan, FlickeringLight flicker, GhostEventController ghost, SlidingIronGateInteractable gate)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            BoxCollider bc = go.AddComponent<BoxCollider>();
            bc.isTrigger = true;
            bc.size = size;

            ScareTrigger st = go.AddComponent<ScareTrigger>();
            SetSerializedString(st, "saveUniqueId", saveId);

            SerializedObject so = new SerializedObject(st);
            SerializedProperty steps = so.FindProperty("steps");
            if (steps != null)
            {
                steps.arraySize = 3;
                steps.GetArrayElementAtIndex(0).FindPropertyRelative("delaySeconds").floatValue = 0.0f;
                steps.GetArrayElementAtIndex(1).FindPropertyRelative("delaySeconds").floatValue = 0.6f;
                steps.GetArrayElementAtIndex(2).FindPropertyRelative("delaySeconds").floatValue = 1.2f;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            // Wire UnityEvents cleanly after array allocation
            var field = typeof(ScareTrigger).GetField("steps", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (field != null && field.GetValue(st) is Array arr && arr.Length >= 3)
            {
                var step0Evt = arr.GetValue(0).GetType().GetField("onStepTriggered")?.GetValue(arr.GetValue(0)) as UnityEvent;
                var step1Evt = arr.GetValue(1).GetType().GetField("onStepTriggered")?.GetValue(arr.GetValue(1)) as UnityEvent;
                var step2Evt = arr.GetValue(2).GetType().GetField("onStepTriggered")?.GetValue(arr.GetValue(2)) as UnityEvent;

                if (step0Evt != null && crtTv != null)
                    UnityEditor.Events.UnityEventTools.AddPersistentListener(step0Evt, crtTv.TriggerStaticOn);
                if (step0Evt != null && gate != null)
                    UnityEditor.Events.UnityEventTools.AddPersistentListener(step0Evt, gate.Rattle);
                if (step1Evt != null && fan != null)
                    UnityEditor.Events.UnityEventTools.AddFloatPersistentListener(step1Evt, fan.SetSpeedMultiplier, 3.2f);
                if (step2Evt != null && ghost != null)
                    UnityEditor.Events.UnityEventTools.AddPersistentListener(step2Evt, ghost.TriggerGhost);
            }
        }

        private static void BuildSimpleGhostTrigger(string name, Transform parent, Vector3 pos, Vector3 size, string saveId, GhostEventController ghost)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            BoxCollider bc = go.AddComponent<BoxCollider>();
            bc.isTrigger = true;
            bc.size = size;

            ScareTrigger st = go.AddComponent<ScareTrigger>();
            SetSerializedString(st, "saveUniqueId", saveId);

            SerializedObject so = new SerializedObject(st);
            SerializedProperty steps = so.FindProperty("steps");
            if (steps != null)
            {
                steps.arraySize = 1;
                steps.GetArrayElementAtIndex(0).FindPropertyRelative("delaySeconds").floatValue = 0.25f;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            var field = typeof(ScareTrigger).GetField("steps", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (field != null && field.GetValue(st) is Array arr && arr.Length >= 1)
            {
                var evt = arr.GetValue(0).GetType().GetField("onStepTriggered")?.GetValue(arr.GetValue(0)) as UnityEvent;
                if (evt != null && ghost != null)
                {
                    UnityEditor.Events.UnityEventTools.AddPersistentListener(evt, ghost.TriggerGhost);
                }
            }
        }

        private static FlickeringLight BuildFlickeringLight(string name, Transform parent, Vector3 pos, Palette pal, AudioClip buzzClip, bool startPowered)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = pos;

            GameObject tube = MakeVisualPart("Visual_Tube", root.transform, PrimitiveType.Cube, new Vector3(0f, 0.1f, 0f), Vector3.zero, new Vector3(0.18f, 0.07f, 1.15f), pal.LampEmissive);
            Light l = root.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(0.84f, 0.96f, 0.78f, 1f);
            l.intensity = 3.2f;
            l.range = 11f;
            l.shadows = LightShadows.Soft;

            AudioSource buzz = root.AddComponent<AudioSource>();
            buzz.clip = buzzClip;
            buzz.loop = true;
            buzz.playOnAwake = startPowered;
            buzz.spatialBlend = 1f;
            buzz.maxDistance = 11f;
            buzz.volume = 0.28f;

            FlickeringLight fl = root.AddComponent<FlickeringLight>();
            SetSerializedObject(fl, "targetLight", l);
            SetSerializedObject(fl, "emissiveRenderer", tube.GetComponent<MeshRenderer>());
            SetSerializedObject(fl, "buzzAudioSource", buzz);
            SetSerializedBool(fl, "startsPowered", startPowered);
            return fl;
        }

        private static CeilingFanSpinner BuildCeilingFan(string name, Transform parent, Vector3 pos, Palette pal)
        {
            GameObject fan = new GameObject(name);
            fan.transform.SetParent(parent, false);
            fan.transform.position = pos;
            MakeVisualPart("Rod", fan.transform, PrimitiveType.Cylinder, new Vector3(0f, -0.25f, 0f), Vector3.zero, new Vector3(0.03f, 0.25f, 0.03f), pal.IronDark);

            GameObject rotor = new GameObject("RotorPivot");
            rotor.transform.SetParent(fan.transform, false);
            rotor.transform.localPosition = new Vector3(0f, -0.48f, 0f);
            MakeVisualPart("Hub", rotor.transform, PrimitiveType.Cylinder, Vector3.zero, Vector3.zero, new Vector3(0.28f, 0.06f, 0.28f), pal.WallTealMold);
            for (int b = 0; b < 3; b++)
            {
                GameObject bp = new GameObject("Blade_" + b);
                bp.transform.SetParent(rotor.transform, false);
                bp.transform.localRotation = Quaternion.Euler(0f, b * 120f, 0f);
                MakeVisualPart("Visual", bp.transform, PrimitiveType.Cube, new Vector3(0.45f, 0f, 0f), new Vector3(6f, 0f, 0f), new Vector3(0.65f, 0.015f, 0.14f), pal.WallTealMold);
            }

            CeilingFanSpinner spinner = fan.AddComponent<CeilingFanSpinner>();
            SetSerializedObject(spinner, "rotorPivot", rotor.transform);
            return spinner;
        }

        private static void BuildWallSwitch(string name, Transform parent, Vector3 pos, CeilingFanSpinner fan, Light lightTarget,
            string onPrompt, string offPrompt, AudioClip clickSfx, Palette pal)
        {
            GameObject sw = new GameObject(name);
            sw.layer = _layerInteractable;
            sw.transform.SetParent(parent, false);
            sw.transform.position = pos;
            BoxCollider bc = sw.AddComponent<BoxCollider>();
            bc.size = new Vector3(0.22f, 0.28f, 0.12f);

            MakeVisualPart("Plate", sw.transform, PrimitiveType.Cube, Vector3.zero, Vector3.zero, new Vector3(0.14f, 0.20f, 0.02f), pal.WoodDark);
            GameObject rocker = MakeVisualPart("Rocker", sw.transform, PrimitiveType.Cube, new Vector3(0f, 0.03f, -0.015f), Vector3.zero, new Vector3(0.035f, 0.05f, 0.025f), pal.IronDark);

            ToggleSwitchInteractable comp = sw.AddComponent<ToggleSwitchInteractable>();
            SetSerializedObject(comp, "targetFan", fan);
            SetSerializedObject(comp, "targetLight", lightTarget);
            SetSerializedObject(comp, "switchRocker", rocker.transform);
            SetSerializedString(comp, "turnOnPrompt", onPrompt);
            SetSerializedString(comp, "turnOffPrompt", offPrompt);
            SetSerializedObject(comp, "clickSfx", clickSfx);
        }

        private static CrtTvScareProp BuildCrtTv(string name, Transform parent, Vector3 pos, Palette pal, AudioClip crtSfx)
        {
            GameObject tv = new GameObject(name);
            tv.transform.SetParent(parent, false);
            tv.transform.position = pos;
            MakeVisualPart("Box", tv.transform, PrimitiveType.Cube, Vector3.zero, Vector3.zero, new Vector3(0.45f, 0.44f, 0.54f), pal.IronDark);
            GameObject scr = MakeVisualPart("Screen", tv.transform, PrimitiveType.Cube, new Vector3(-0.23f, 0.02f, 0f), Vector3.zero, new Vector3(0.02f, 0.34f, 0.42f), pal.ScreenOff);

            GameObject lgo = new GameObject("ScreenGlow");
            lgo.transform.SetParent(tv.transform, false);
            lgo.transform.localPosition = new Vector3(-0.4f, 0.05f, 0f);
            Light gl = lgo.AddComponent<Light>();
            gl.type = LightType.Point;
            gl.color = new Color(0.55f, 0.85f, 0.92f, 1f);
            gl.range = 4.5f;
            gl.enabled = false;

            AudioSource src = tv.AddComponent<AudioSource>();
            src.clip = crtSfx;
            src.loop = true;
            src.playOnAwake = false;
            src.spatialBlend = 1f;
            src.maxDistance = 9f;
            src.volume = 0.35f;

            CrtTvScareProp prop = tv.AddComponent<CrtTvScareProp>();
            SetSerializedString(prop, "saveUniqueId", "dt_crt_tv_z1b");
            SetSerializedObject(prop, "screenRenderer", scr.GetComponent<MeshRenderer>());
            SetSerializedObject(prop, "screenGlowLight", gl);
            SetSerializedObject(prop, "staticAudioSource", src);
            return prop;
        }

        private static GameObject BuildItemPickup(string name, Transform parent, Vector3 pos, ItemData itemData, string saveId, Material mat, bool inspectBeforePickup = false)
        {
            GameObject go = new GameObject(name);
            go.layer = _layerInteractable;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            BoxCollider bc = go.AddComponent<BoxCollider>();
            bc.size = new Vector3(0.24f, 0.22f, 0.24f);

            if (itemData != null && itemData.Prefab3D != null)
            {
                GameObject vis = (GameObject)PrefabUtility.InstantiatePrefab(itemData.Prefab3D, go.transform);
                vis.name = "Visual";
                vis.transform.localPosition = Vector3.zero;
                vis.transform.localRotation = Quaternion.Euler(0f, 15f, 0f);
                SetLayerRecursively(vis.transform, _layerInteractable);
                foreach (Collider c in vis.GetComponentsInChildren<Collider>(true))
                {
                    UnityEngine.Object.DestroyImmediate(c);
                }
            }
            else
            {
                MakeVisualPart("Visual", go.transform, PrimitiveType.Cube, Vector3.zero, new Vector3(0f, 15f, 0f), new Vector3(0.18f, 0.10f, 0.14f), mat);
            }

            ItemPickup pickup = go.AddComponent<ItemPickup>();
            SetSerializedObject(pickup, "itemData", itemData);
            SetSerializedString(pickup, "saveUniqueId", saveId);
            SetSerializedBool(pickup, "inspectBeforePickup", inspectBeforePickup);
            return go;
        }

        private static void SetLayerRecursively(Transform node, int layer)
        {
            node.gameObject.layer = layer;
            for (int i = 0; i < node.childCount; i++)
            {
                SetLayerRecursively(node.GetChild(i), layer);
            }
        }

        private static void BuildNotePickup(string name, Transform parent, Vector3 pos, NoteData noteData, Palette pal, float rotX = 0f)
        {
            GameObject go = new GameObject(name);
            go.layer = _layerInteractable;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(rotX, 0f, 0f);
            BoxCollider bc = go.AddComponent<BoxCollider>();
            bc.size = new Vector3(0.32f, 0.08f, 0.40f);

            MakeVisualPart("Visual", go.transform, PrimitiveType.Cube, Vector3.zero, Vector3.zero, new Vector3(0.28f, 0.03f, 0.36f), pal.AltarYellow);
            NoteInteractable ni = go.AddComponent<NoteInteractable>();
            SetSerializedObject(ni, "noteData", noteData);
        }

        private static void BuildZoneAtmosphereTrigger(string name, Transform parent, Vector3 pos, Vector3 size, Color fogColor, float fogDensity, AudioClip clip)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            BoxCollider bc = go.AddComponent<BoxCollider>();
            bc.isTrigger = true;
            bc.size = size;

            ZoneAtmosphereTrigger zt = go.AddComponent<ZoneAtmosphereTrigger>();
            SetSerializedColor(zt, "targetFogColor", fogColor);
            SetSerializedFloat(zt, "targetFogDensity", fogDensity);
            SetSerializedObject(zt, "zoneAmbientClip", clip);
        }

        // =========================================================================
        // GEOMETRY, LIGHTING & ASSET UTILITY HELPERS
        // =========================================================================
        private static void BuildBarredWindow(string name, Transform parent, Vector3 center, float width, float height, bool alongZ, Palette pal)
        {
            GameObject win = MakePropRoot(name, parent, center);
            int bars = 6;
            for (int i = 0; i < bars; i++)
            {
                float offset = -width * 0.42f + (width * 0.84f) * (i / (float)(bars - 1));
                Vector3 p = alongZ ? new Vector3(0f, 0f, offset) : new Vector3(offset, 0f, 0f);
                MakeVisualPart("BarV_" + i, win.transform, PrimitiveType.Cube, p, Vector3.zero, new Vector3(0.03f, height, 0.03f), pal.IronDark);
            }
            Vector3 hScale = alongZ ? new Vector3(0.03f, 0.03f, width) : new Vector3(width, 0.03f, 0.03f);
            MakeVisualPart("BarH_1", win.transform, PrimitiveType.Cube, new Vector3(0f, -height * 0.2f, 0f), Vector3.zero, hScale, pal.IronDark);
            MakeVisualPart("BarH_2", win.transform, PrimitiveType.Cube, new Vector3(0f,  height * 0.2f, 0f), Vector3.zero, hScale, pal.IronDark);
        }

        private static void BuildDoorFrame(string name, Transform parent, Vector3 bottomCenter, float width, float height, Material mat)
        {
            GameObject f = MakePropRoot(name, parent, bottomCenter);
            MakeBox("L", f.transform, new Vector3(-width * 0.5f - 0.04f, height * 0.5f, 0f), new Vector3(0.08f, height, 0.25f), mat, true);
            MakeBox("R", f.transform, new Vector3( width * 0.5f + 0.04f, height * 0.5f, 0f), new Vector3(0.08f, height, 0.25f), mat, true);
            MakeBox("T", f.transform, new Vector3(0f, height + 0.04f, 0f), new Vector3(width + 0.16f, 0.08f, 0.25f), mat, true);
        }

        private static void BuildDecorativeIronGate(string name, Transform parent, Vector3 bottomCenter, float width, float height, Material mat)
        {
            GameObject g = MakePropRoot(name, parent, bottomCenter);
            for (int i = 0; i < 7; i++)
            {
                float x = -width * 0.45f + (width * 0.9f) * (i / 6f);
                MakeVisualPart("Bar_" + i, g.transform, PrimitiveType.Cube, new Vector3(x, height * 0.5f, 0f), Vector3.zero, new Vector3(0.04f, height, 0.04f), mat);
            }
            MakeVisualPart("Sheet", g.transform, PrimitiveType.Cube, new Vector3(0f, height * 0.45f, 0f), Vector3.zero, new Vector3(width, height * 0.45f, 0.025f), mat);
        }

        private static void MakeWallSign(string name, Transform parent, Vector3 pos, Vector3 euler, string text, Color col)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(euler);
            TextMeshPro tmp = go.AddComponent<TextMeshPro>();
            tmp.text = text;
            tmp.fontSize = 3.2f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = col;
        }

        private static Light MakeCandleLight(string name, Transform parent, Vector3 pos, Color col, float intensity, float range, bool addFlicker = true)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            Light l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = col;
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;
            if (addFlicker)
            {
                CandleFlickerLight fl = go.AddComponent<CandleFlickerLight>();
                SetSerializedObject(fl, "targetLight", l);
                SetSerializedFloat(fl, "baseIntensity", intensity);
            }
            return l;
        }

        private static void MakeSpotLight(string name, Transform parent, Vector3 pos, Quaternion rot, Color col, float intensity, float range, float angle)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = rot;
            Light l = go.AddComponent<Light>();
            l.type = LightType.Spot;
            l.color = col;
            l.intensity = intensity;
            l.range = range;
            l.spotAngle = angle;
            l.shadows = LightShadows.Soft;
        }

        private static GameObject MakeFloor(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, FootstepSurface surface)
        {
            GameObject go = MakeBox(name, parent, pos, scale, mat, true);
            go.layer = _layerGround;
            FootstepSurfaceMarker marker = go.AddComponent<FootstepSurfaceMarker>();
            SerializedObject so = new SerializedObject(marker);
            SerializedProperty prop = so.FindProperty("surface");
            if (prop != null) { prop.enumValueIndex = (int)surface; so.ApplyModifiedPropertiesWithoutUndo(); }
            return go;
        }

        private static GameObject MakeBox(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool isStatic)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.isStatic = isStatic;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        private static GameObject MakeVisualPart(string name, Transform parent, PrimitiveType prim, Vector3 lpos, Vector3 lrot, Vector3 lscale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(prim);
            go.name = name;
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = lpos;
            go.transform.localRotation = Quaternion.Euler(lrot);
            go.transform.localScale = lscale;
            Collider c = go.GetComponent<Collider>();
            if (c != null) UnityEngine.Object.DestroyImmediate(c);
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        private static GameObject MakeGroup(string name, Transform parent)
        {
            GameObject g = new GameObject(name);
            g.transform.SetParent(parent, false);
            return g;
        }

        private static GameObject MakePropRoot(string name, Transform parent, Vector3 pos)
        {
            GameObject g = new GameObject(name);
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;
            return g;
        }

        private static Palette BuildMaterials()
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            var p = new Palette();
            p.FloorCheckered = MakeMat(urpLit, "Mat_DT_FloorCheckered", "Tex_Floor_Checkered90s", new Color(0.82f, 0.82f, 0.80f), 0.30f, 0f, new Vector2(4f, 5f), 0.65f);
            p.FloorGachBong = MakeMatFromPath(urpLit, "Mat_DT_FloorGachBong", "Assets/_Project/Textures/Environment/Tex_Floor_GachBong1994", new Color(0.76f, 0.76f, 0.72f), 0.32f, 0f, new Vector2(5f, 5f), 0.7f);
            p.FloorGachTauWet = MakeMat(urpLit, "Mat_DT_FloorGachTauWet", "Tex_Floor_GachTauWet", new Color(0.78f, 0.74f, 0.72f), 0.52f, 0f, new Vector2(8f, 8f), 0.85f);
            p.FloorConcrete = MakeMatFromPath(urpLit, "Mat_DT_FloorConcrete", "Assets/_Project/Textures/Environment/Tex_Ceiling_WaterStain", new Color(0.55f, 0.56f, 0.54f), 0.25f, 0f, new Vector2(6f, 5f), 0.5f);
            p.FloorWood = MakeMatFromPath(urpLit, "Mat_DT_FloorWood", "Assets/_Project/Textures/Environment/Tex_Wood_OldVN", new Color(0.66f, 0.58f, 0.50f), 0.22f, 0f, new Vector2(4f, 4f), 0.7f);
            p.WallTealMold = MakeMat(urpLit, "Mat_DT_WallTealMold", "Tex_Wall_TealMold", new Color(0.84f, 0.88f, 0.86f), 0.20f, 0f, new Vector2(3f, 1.3f), 0.75f);
            p.WallPlasterOld = MakeMatFromPath(urpLit, "Mat_DT_WallPlasterOld", "Assets/_Project/Textures/Environment/Tex_Wall_Plaster1994", new Color(0.84f, 0.84f, 0.78f), 0.14f, 0f, new Vector2(3f, 1.3f), 0.6f);
            p.WallDadoGreen = MakeMatFromPath(urpLit, "Mat_DT_WallDadoGreen", "Assets/_Project/Textures/Environment/Tex_Wall_Plaster1994", new Color(0.28f, 0.46f, 0.38f), 0.34f, 0f, new Vector2(3f, 0.6f), 0.45f);
            p.WallRawBrick = MakeMat(urpLit, "Mat_DT_WallRawBrick", "Tex_Wall_RawBrickOld", new Color(0.82f, 0.78f, 0.74f), 0.12f, 0f, new Vector2(3f, 1.5f), 0.85f);
            p.WallBambooWood = MakeMat(urpLit, "Mat_DT_WallBambooWood", "Tex_Wall_BambooWood", new Color(0.76f, 0.70f, 0.62f), 0.16f, 0f, new Vector2(3f, 1.4f), 0.8f);
            p.CeilingConcrete = MakeMatFromPath(urpLit, "Mat_DT_CeilingConcrete", "Assets/_Project/Textures/Environment/Tex_Ceiling_WaterStain", new Color(0.68f, 0.68f, 0.65f), 0.10f, 0f, new Vector2(4f, 4f), 0.45f);
            p.WoodDark = MakeMatFromPath(urpLit, "Mat_DT_WoodDark", "Assets/_Project/Textures/Environment/Tex_Wood_OldVN", new Color(0.62f, 0.54f, 0.46f), 0.24f, 0f, Vector2.one, 0.8f);
            p.IronGateWhite = MakeMat(urpLit, "Mat_DT_IronGateWhite", null, new Color(0.62f, 0.65f, 0.63f), 0.35f, 0.6f, Vector2.one, 0f);
            p.IronGateRusty = MakeMat(urpLit, "Mat_DT_IronGateRusty", null, new Color(0.45f, 0.22f, 0.15f), 0.28f, 0.65f, Vector2.one, 0f);
            p.IronDark = MakeMat(urpLit, "Mat_DT_IronDark", null, new Color(0.14f, 0.15f, 0.16f), 0.35f, 0.7f, Vector2.one, 0f);
            p.AltarYellow = MakeMat(urpLit, "Mat_DT_AltarYellow", "Tex_Altar_YellowCloth", new Color(0.95f, 0.90f, 0.78f), 0.14f, 0f, Vector2.one, 0.35f);
            p.FabricRed = MakeMat(urpLit, "Mat_DT_FabricRed", null, new Color(0.55f, 0.10f, 0.09f), 0.12f, 0f, Vector2.one, 0f);
            p.FabricWhiteSheer = MakeMat(urpLit, "Mat_DT_FabricWhite", null, new Color(0.76f, 0.78f, 0.74f), 0.10f, 0f, Vector2.one, 0f);
            p.MosquitoNet = MakeMat(urpLit, "Mat_DT_MosquitoNet", null, new Color(0.86f, 0.88f, 0.85f, 0.24f), 0.05f, 0f, Vector2.one, 0f);
            p.MosquitoNet.SetFloat("_Surface", 1f);
            p.MosquitoNet.SetFloat("_Blend", 0f);
            p.MosquitoNet.SetFloat("_ZWrite", 0f);
            p.MosquitoNet.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            p.MosquitoNet.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            p.MosquitoNet.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            p.MosquitoNet.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            EditorUtility.SetDirty(p.MosquitoNet);

            p.RedThreadGlow = MakeMat(urpLit, "Mat_DT_RedThreadGlow", null, new Color(0.78f, 0.08f, 0.06f, 1f), 0.2f, 0f, Vector2.one, 0f);
            p.RedThreadGlow.EnableKeyword("_EMISSION");
            p.RedThreadGlow.SetColor("_EmissionColor", new Color(0.32f, 0.03f, 0.02f, 1f));
            EditorUtility.SetDirty(p.RedThreadGlow);
            p.WaterCanal = MakeMat(urpLit, "Mat_DT_WaterCanal", null, new Color(0.04f, 0.08f, 0.07f), 0.88f, 0.15f, Vector2.one, 0f);
            p.FoliageDark = MakeMat(urpLit, "Mat_DT_FoliageDark", null, new Color(0.10f, 0.22f, 0.11f), 0.18f, 0f, Vector2.one, 0f);
            p.LampEmissive = MakeMat(urpLit, "Mat_DT_LampEmissive", null, new Color(0.72f, 0.78f, 0.68f), 0.4f, 0f, Vector2.one, 0f);
            p.LampEmissive.EnableKeyword("_EMISSION");
            p.LampEmissive.SetColor("_EmissionColor", new Color(1.3f, 1.55f, 1.1f, 1f));
            p.CandleRed = MakeMat(urpLit, "Mat_DT_CandleRed", null, new Color(0.62f, 0.08f, 0.07f), 0.3f, 0f, Vector2.one, 0f);
            p.Brass = MakeMat(urpLit, "Mat_DT_Brass", null, new Color(0.64f, 0.50f, 0.22f), 0.6f, 0.82f, Vector2.one, 0f);
            p.Silver = MakeMat(urpLit, "Mat_DT_Silver", null, new Color(0.76f, 0.78f, 0.80f), 0.75f, 0.85f, Vector2.one, 0f);
            p.ClayPot = MakeMat(urpLit, "Mat_DT_ClayPot", null, new Color(0.42f, 0.29f, 0.20f), 0.28f, 0f, Vector2.one, 0f);
            p.PlasticRed = MakeMat(urpLit, "Mat_DT_PlasticRed", null, new Color(0.72f, 0.12f, 0.10f), 0.45f, 0f, Vector2.one, 0f);
            p.ScreenOff = MakeMat(urpLit, "Mat_DT_ScreenOff", null, new Color(0.05f, 0.06f, 0.06f), 0.65f, 0.1f, Vector2.one, 0f);
            p.ScreenOff.EnableKeyword("_EMISSION");
            p.ScreenOff.SetColor("_EmissionColor", Color.black);
            p.FloorMudGarden = MakeMat(urpLit, "Mat_DT_FloorMudGarden", "Tex_Floor_MudGarden", new Color(0.84f, 0.82f, 0.78f), 0.36f, 0f, new Vector2(6f, 6f), 0.85f);
            p.RoofRustyMetal = MakeMat(urpLit, "Mat_DT_RoofRustyMetal", "Tex_Roof_RustyMetal", new Color(0.78f, 0.74f, 0.70f), 0.30f, 0.55f, new Vector2(3f, 2f), 0.80f);
            p.WallWireMesh = MakeMat(urpLit, "Mat_DT_WallWireMesh", "Tex_Wall_WireMesh", new Color(0.78f, 0.75f, 0.70f), 0.32f, 0.45f, new Vector2(5f, 1.5f), 0.75f);
            p.FoliageBanana = MakeMat(urpLit, "Mat_DT_FoliageBanana", null, new Color(0.14f, 0.30f, 0.12f), 0.25f, 0f, Vector2.one, 0f);
            p.StrawYellow = MakeMat(urpLit, "Mat_DT_StrawYellow", null, new Color(0.68f, 0.56f, 0.26f), 0.10f, 0f, Vector2.one, 0f);
            return p;
        }

        private static Material MakeMat(Shader shader, string matName, string texBaseName, Color col, float smoothness, float metallic, Vector2 tiling, float bumpScale)
        {
            string fullTexBase = string.IsNullOrEmpty(texBaseName) ? null : (TexRoot + texBaseName);
            return MakeMatFromPath(shader, matName, fullTexBase, col, smoothness, metallic, tiling, bumpScale);
        }

        private static Material MakeMatFromPath(Shader shader, string matName, string texPathNoExt, Color col, float smoothness, float metallic, Vector2 tiling, float bumpScale)
        {
            string path = MatRoot + matName + ".mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(shader);
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetColor("_BaseColor", col);
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_Metallic", metallic);

            if (!string.IsNullOrEmpty(texPathNoExt))
            {
                Texture2D albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(texPathNoExt + ".jpg");
                Texture2D normal = AssetDatabase.LoadAssetAtPath<Texture2D>(texPathNoExt + "_Normal.jpg");
                if (albedo != null)
                {
                    m.SetTexture("_BaseMap", albedo);
                    m.SetTextureScale("_BaseMap", tiling);
                }
                if (normal != null && bumpScale > 0.01f)
                {
                    m.SetTexture("_BumpMap", normal);
                    m.SetFloat("_BumpScale", bumpScale);
                    m.EnableKeyword("_NORMALMAP");
                }
            }

            EditorUtility.SetDirty(m);
            return m;
        }

        private static void ImportDongThapTextures()
        {
            string[] names = {
                "Tex_Floor_Checkered90s", "Tex_Floor_GachTauWet", "Tex_Wall_TealMold",
                "Tex_Wall_RawBrickOld", "Tex_Wall_BambooWood", "Tex_Altar_YellowCloth",
                "Tex_Floor_MudGarden", "Tex_Roof_RustyMetal", "Tex_Wall_WireMesh"
            };
            for (int i = 0; i < names.Length; i++)
            {
                string ap = TexRoot + names[i] + ".jpg";
                if (AssetImporter.GetAtPath(ap) is TextureImporter ai)
                {
                    ai.textureType = TextureImporterType.Default;
                    ai.wrapMode = TextureWrapMode.Repeat;
                    ai.anisoLevel = 8;
                    ai.maxTextureSize = 2048;
                    ai.SaveAndReimport();
                }

                string np = TexRoot + names[i] + "_Normal.jpg";
                if (AssetImporter.GetAtPath(np) is TextureImporter ni)
                {
                    ni.textureType = TextureImporterType.NormalMap;
                    ni.convertToNormalmap = true;
                    ni.heightmapScale = 0.08f;
                    ni.normalmapFilter = TextureImporterNormalFilter.Sobel;
                    ni.wrapMode = TextureWrapMode.Repeat;
                    ni.anisoLevel = 8;
                    ni.maxTextureSize = 2048;
                    ni.SaveAndReimport();
                }
            }

            // Import illustrated ritual diagram parchment as a crisp UI Sprite
            string diagPath = TexRoot + "Tex_Note_PuppetDiagram.png";
            if (AssetImporter.GetAtPath(diagPath) is TextureImporter di)
            {
                di.textureType = TextureImporterType.Sprite;
                di.spriteImportMode = SpriteImportMode.Single;
                di.mipmapEnabled = false;
                di.maxTextureSize = 2048;
                di.textureCompression = TextureImporterCompression.Uncompressed;
                di.SaveAndReimport();
            }
        }

        private static ItemData MakeItem(string assetName, string id, string displayName, string desc, bool isInspectable, GameObject prefab3D = null)
        {
            string path = SoRoot + assetName + ".asset";
            ItemData soAsset = AssetDatabase.LoadAssetAtPath<ItemData>(path);
            if (soAsset == null)
            {
                soAsset = ScriptableObject.CreateInstance<ItemData>();
                AssetDatabase.CreateAsset(soAsset, path);
            }
            SetSerializedString(soAsset, "itemId", id);
            SetSerializedString(soAsset, "displayName", displayName);
            SetSerializedString(soAsset, "description", desc);
            SetSerializedBool(soAsset, "isInspectable", isInspectable);
            SetSerializedObject(soAsset, "prefab3D", prefab3D);
            EditorUtility.SetDirty(soAsset);
            return soAsset;
        }

        private const string ItemPrefabRoot = "Assets/_Project/Prefabs/DongThap/Items/";

        private static GameObject SaveItemPrefab(string fileName, GameObject tempRoot)
        {
            EnsureDir("Assets/_Project/Prefabs/DongThap/Items");
            string path = ItemPrefabRoot + fileName + ".prefab";
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(tempRoot, path);
            UnityEngine.Object.DestroyImmediate(tempRoot);
            return saved;
        }

        private static GameObject BuildItemPrefab_Battery(Palette pal)
        {
            GameObject root = new GameObject("Prefab_DT_Battery");
            MakeVisualPart("Body", root.transform, PrimitiveType.Cylinder, Vector3.zero, Vector3.zero, new Vector3(0.065f, 0.055f, 0.065f), pal.PlasticRed);
            MakeVisualPart("Band", root.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.025f, 0f), Vector3.zero, new Vector3(0.067f, 0.018f, 0.067f), pal.AltarYellow);
            MakeVisualPart("CapBottom", root.transform, PrimitiveType.Cylinder, new Vector3(0f, -0.056f, 0f), Vector3.zero, new Vector3(0.062f, 0.005f, 0.062f), pal.Silver);
            MakeVisualPart("CapTop", root.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.058f, 0f), Vector3.zero, new Vector3(0.026f, 0.008f, 0.026f), pal.Brass);
            return SaveItemPrefab("Prefab_DT_Battery", root);
        }

        private static GameObject BuildItemPrefab_Cassette(Palette pal)
        {
            GameObject root = new GameObject("Prefab_DT_Cassette");
            MakeVisualPart("Shell", root.transform, PrimitiveType.Cube, Vector3.zero, Vector3.zero, new Vector3(0.16f, 0.024f, 0.105f), pal.IronDark);
            MakeVisualPart("Label", root.transform, PrimitiveType.Cube, new Vector3(0f, 0.013f, 0.008f), Vector3.zero, new Vector3(0.135f, 0.003f, 0.068f), pal.AltarYellow);
            MakeVisualPart("ReelL", root.transform, PrimitiveType.Cylinder, new Vector3(-0.036f, 0.015f, 0.008f), Vector3.zero, new Vector3(0.026f, 0.003f, 0.026f), pal.FabricWhiteSheer);
            MakeVisualPart("ReelR", root.transform, PrimitiveType.Cylinder, new Vector3(0.036f, 0.015f, 0.008f), Vector3.zero, new Vector3(0.026f, 0.003f, 0.026f), pal.FabricWhiteSheer);
            MakeVisualPart("TapeBridge", root.transform, PrimitiveType.Cube, new Vector3(0f, 0.015f, 0.008f), Vector3.zero, new Vector3(0.044f, 0.003f, 0.014f), pal.IronDark);
            return SaveItemPrefab("Prefab_DT_Cassette", root);
        }

        private static GameObject BuildItemPrefab_Scissors(Palette pal)
        {
            GameObject root = new GameObject("Prefab_DT_Scissors");
            MakeVisualPart("Blade1", root.transform, PrimitiveType.Cube, new Vector3(0.05f, 0.008f, 0.01f), new Vector3(0f, 12f, 0f), new Vector3(0.16f, 0.008f, 0.018f), pal.Silver);
            MakeVisualPart("Blade2", root.transform, PrimitiveType.Cube, new Vector3(0.05f, 0.014f, -0.01f), new Vector3(0f, -12f, 0f), new Vector3(0.16f, 0.008f, 0.018f), pal.Silver);
            MakeVisualPart("Pivot", root.transform, PrimitiveType.Cylinder, new Vector3(-0.01f, 0.011f, 0f), Vector3.zero, new Vector3(0.016f, 0.01f, 0.016f), pal.Brass);
            MakeVisualPart("Loop1", root.transform, PrimitiveType.Cylinder, new Vector3(-0.075f, 0.01f, 0.032f), Vector3.zero, new Vector3(0.055f, 0.008f, 0.045f), pal.IronDark);
            MakeVisualPart("Loop2", root.transform, PrimitiveType.Cylinder, new Vector3(-0.075f, 0.01f, -0.032f), Vector3.zero, new Vector3(0.055f, 0.008f, 0.045f), pal.IronDark);
            return SaveItemPrefab("Prefab_DT_Scissors", root);
        }

        private static GameObject BuildItemPrefab_AltarKey(Palette pal)
        {
            GameObject root = new GameObject("Prefab_DT_AltarKey");
            MakeVisualPart("RingOuter", root.transform, PrimitiveType.Cylinder, new Vector3(-0.06f, 0f, 0f), Vector3.zero, new Vector3(0.058f, 0.008f, 0.058f), pal.Brass);
            MakeVisualPart("Shaft", root.transform, PrimitiveType.Cylinder, new Vector3(0.025f, 0f, 0f), new Vector3(0f, 0f, 90f), new Vector3(0.014f, 0.07f, 0.014f), pal.Brass);
            MakeVisualPart("Tooth1", root.transform, PrimitiveType.Cube, new Vector3(0.072f, 0f, 0.016f), Vector3.zero, new Vector3(0.018f, 0.008f, 0.026f), pal.Brass);
            MakeVisualPart("Tooth2", root.transform, PrimitiveType.Cube, new Vector3(0.048f, 0f, 0.013f), Vector3.zero, new Vector3(0.014f, 0.008f, 0.018f), pal.Brass);
            return SaveItemPrefab("Prefab_DT_AltarKey", root);
        }

        private static GameObject BuildItemPrefab_Incense(Palette pal)
        {
            GameObject root = new GameObject("Prefab_DT_Incense");
            for (int i = 0; i < 7; i++)
            {
                float ang = i * (360f / 7f) * Mathf.Deg2Rad;
                float ox = Mathf.Cos(ang) * 0.013f;
                float oz = Mathf.Sin(ang) * 0.013f;
                MakeVisualPart("Stick_" + i, root.transform, PrimitiveType.Cylinder, new Vector3(ox, 0f, oz), new Vector3(90f, 0f, 0f), new Vector3(0.008f, 0.14f, 0.008f), pal.ClayPot);
            }
            MakeVisualPart("WrapPaper", root.transform, PrimitiveType.Cylinder, new Vector3(0f, 0f, -0.04f), new Vector3(90f, 0f, 0f), new Vector3(0.042f, 0.045f, 0.042f), pal.PlasticRed);
            return SaveItemPrefab("Prefab_DT_Incense", root);
        }

        private static GameObject BuildItemPrefab_WaterCup(Palette pal)
        {
            GameObject root = new GameObject("Prefab_DT_WaterCup");
            MakeVisualPart("Foot", root.transform, PrimitiveType.Cylinder, new Vector3(0f, -0.036f, 0f), Vector3.zero, new Vector3(0.056f, 0.008f, 0.056f), pal.FabricWhiteSheer);
            MakeVisualPart("Bowl", root.transform, PrimitiveType.Cylinder, Vector3.zero, Vector3.zero, new Vector3(0.095f, 0.032f, 0.095f), pal.FabricWhiteSheer);
            MakeVisualPart("BlueRim", root.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.028f, 0f), Vector3.zero, new Vector3(0.098f, 0.005f, 0.098f), pal.WallTealMold);
            MakeVisualPart("Water", root.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.031f, 0f), Vector3.zero, new Vector3(0.084f, 0.003f, 0.084f), pal.WaterCanal);
            return SaveItemPrefab("Prefab_DT_WaterCup", root);
        }

        private static GameObject BuildItemPrefab_Talisman(Palette pal)
        {
            GameObject root = new GameObject("Prefab_DT_Talisman");
            MakeVisualPart("Paper", root.transform, PrimitiveType.Cube, Vector3.zero, Vector3.zero, new Vector3(0.11f, 0.006f, 0.24f), pal.AltarYellow);
            MakeVisualPart("BorderTop", root.transform, PrimitiveType.Cube, new Vector3(0f, 0.004f, 0.09f), Vector3.zero, new Vector3(0.08f, 0.003f, 0.012f), pal.PlasticRed);
            MakeVisualPart("SealMid", root.transform, PrimitiveType.Cube, new Vector3(0f, 0.004f, 0.01f), Vector3.zero, new Vector3(0.022f, 0.003f, 0.13f), pal.PlasticRed);
            MakeVisualPart("Cross1", root.transform, PrimitiveType.Cube, new Vector3(0f, 0.004f, 0.04f), new Vector3(0f, 25f, 0f), new Vector3(0.065f, 0.003f, 0.012f), pal.PlasticRed);
            MakeVisualPart("Cross2", root.transform, PrimitiveType.Cube, new Vector3(0f, 0.004f, -0.02f), new Vector3(0f, -25f, 0f), new Vector3(0.065f, 0.003f, 0.012f), pal.PlasticRed);
            return SaveItemPrefab("Prefab_DT_Talisman", root);
        }

        private static GameObject BuildItemPrefab_Fuse(Palette pal)
        {
            GameObject root = new GameObject("Prefab_DT_Fuse");
            MakeVisualPart("CeramicBody", root.transform, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0f, 0f, 90f), new Vector3(0.038f, 0.055f, 0.038f), pal.FabricWhiteSheer);
            MakeVisualPart("CapL", root.transform, PrimitiveType.Cylinder, new Vector3(-0.062f, 0f, 0f), new Vector3(0f, 0f, 90f), new Vector3(0.042f, 0.014f, 0.042f), pal.Silver);
            MakeVisualPart("CapR", root.transform, PrimitiveType.Cylinder, new Vector3(0.062f, 0f, 0f), new Vector3(0f, 0f, 90f), new Vector3(0.042f, 0.014f, 0.042f), pal.Silver);
            MakeVisualPart("CopperRing", root.transform, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0f, 0f, 90f), new Vector3(0.041f, 0.008f, 0.041f), pal.Brass);
            return SaveItemPrefab("Prefab_DT_Fuse", root);
        }

        private static GameObject BuildItemPrefab_GardenKey(Palette pal, string prefabName = "Prefab_DT_GardenKey", Material mat = null)
        {
            Material m = mat != null ? mat : pal.Brass;
            GameObject root = new GameObject(prefabName);
            MakeVisualPart("Bow", root.transform, PrimitiveType.Cylinder, new Vector3(-0.045f, 0f, 0f), Vector3.zero, new Vector3(0.048f, 0.008f, 0.048f), m);
            MakeVisualPart("Shaft", root.transform, PrimitiveType.Cylinder, new Vector3(0.025f, 0f, 0f), new Vector3(0f, 0f, 90f), new Vector3(0.014f, 0.055f, 0.014f), m);
            MakeVisualPart("Tooth1", root.transform, PrimitiveType.Cube, new Vector3(0.068f, 0f, 0.015f), Vector3.zero, new Vector3(0.012f, 0.008f, 0.024f), m);
            MakeVisualPart("Tooth2", root.transform, PrimitiveType.Cube, new Vector3(0.048f, 0f, 0.012f), Vector3.zero, new Vector3(0.010f, 0.008f, 0.018f), m);
            return SaveItemPrefab(prefabName, root);
        }

        private static GameObject BuildItemPrefab_Matches(Palette pal)
        {
            GameObject root = new GameObject("Prefab_DT_Matches");
            MakeVisualPart("Sleeve", root.transform, PrimitiveType.Cube, Vector3.zero, Vector3.zero, new Vector3(0.068f, 0.022f, 0.048f), pal.PlasticRed);
            MakeVisualPart("Tray", root.transform, PrimitiveType.Cube, new Vector3(0.018f, 0f, 0f), Vector3.zero, new Vector3(0.064f, 0.018f, 0.042f), pal.StrawYellow);
            MakeVisualPart("StrikeStrip", root.transform, PrimitiveType.Cube, new Vector3(0f, 0f, 0.0245f), Vector3.zero, new Vector3(0.066f, 0.014f, 0.002f), pal.WoodDark);
            return SaveItemPrefab("Prefab_DT_Matches", root);
        }

        private static GameObject BuildItemPrefab_LongHook(Palette pal)
        {
            GameObject root = new GameObject("Prefab_DT_LongHook");
            MakeVisualPart("WoodGrip", root.transform, PrimitiveType.Cylinder, new Vector3(-0.065f, 0f, 0f), new Vector3(0f, 0f, 90f), new Vector3(0.024f, 0.05f, 0.024f), pal.WoodDark);
            MakeVisualPart("IronPole", root.transform, PrimitiveType.Cylinder, new Vector3(0.04f, 0f, 0f), new Vector3(0f, 0f, 90f), new Vector3(0.014f, 0.08f, 0.014f), pal.IronDark);
            MakeVisualPart("HookBend", root.transform, PrimitiveType.Cube, new Vector3(0.115f, 0f, 0.022f), new Vector3(0f, 35f, 0f), new Vector3(0.014f, 0.014f, 0.045f), pal.Silver);
            MakeVisualPart("HookTip", root.transform, PrimitiveType.Cube, new Vector3(0.102f, 0f, 0.042f), new Vector3(0f, -50f, 0f), new Vector3(0.012f, 0.012f, 0.026f), pal.Silver);
            return SaveItemPrefab("Prefab_DT_LongHook", root);
        }

        private static GameObject BuildItemPrefab_PondBox(Palette pal)
        {
            GameObject root = new GameObject("Prefab_DT_PondBox");
            MakeVisualPart("BoxBody", root.transform, PrimitiveType.Cube, Vector3.zero, Vector3.zero, new Vector3(0.13f, 0.065f, 0.095f), pal.IronDark);
            MakeVisualPart("BoxLid", root.transform, PrimitiveType.Cube, new Vector3(0f, 0.036f, 0f), Vector3.zero, new Vector3(0.136f, 0.014f, 0.101f), pal.Brass);
            MakeVisualPart("Latch", root.transform, PrimitiveType.Cube, new Vector3(0f, 0.022f, 0.052f), Vector3.zero, new Vector3(0.024f, 0.020f, 0.008f), pal.Silver);
            return SaveItemPrefab("Prefab_DT_PondBox", root);
        }

        private static GameObject BuildItemPrefab_Witness(Palette pal, string prefabName, Material sashMat)
        {
            GameObject root = new GameObject(prefabName);
            MakeVisualPart("Base", root.transform, PrimitiveType.Cylinder, new Vector3(0f, -0.055f, 0f), Vector3.zero, new Vector3(0.055f, 0.01f, 0.055f), pal.WoodDark);
            MakeVisualPart("Torso", root.transform, PrimitiveType.Capsule, new Vector3(0f, 0.0f, 0f), Vector3.zero, new Vector3(0.044f, 0.048f, 0.034f), pal.WoodDark);
            MakeVisualPart("Sash", root.transform, PrimitiveType.Cylinder, new Vector3(0f, -0.01f, 0f), Vector3.zero, new Vector3(0.048f, 0.012f, 0.038f), sashMat);
            MakeVisualPart("Head", root.transform, PrimitiveType.Sphere, new Vector3(0f, 0.062f, 0f), Vector3.zero, new Vector3(0.045f, 0.048f, 0.042f), pal.FabricWhiteSheer);
            MakeVisualPart("EyeL", root.transform, PrimitiveType.Sphere, new Vector3(-0.009f, 0.065f, 0.019f), Vector3.zero, new Vector3(0.008f, 0.007f, 0.005f), pal.IronDark);
            MakeVisualPart("EyeR", root.transform, PrimitiveType.Sphere, new Vector3( 0.009f, 0.065f, 0.019f), Vector3.zero, new Vector3(0.008f, 0.007f, 0.005f), pal.IronDark);
            return SaveItemPrefab(prefabName, root);
        }

        private static GameObject BuildItemPrefab_UtDoll(Palette pal)
        {
            GameObject root = new GameObject("Prefab_DT_UtDoll");
            MakeVisualPart("AoBaBa", root.transform, PrimitiveType.Capsule, Vector3.zero, Vector3.zero, new Vector3(0.055f, 0.055f, 0.042f), pal.FabricWhiteSheer);
            MakeVisualPart("Pants", root.transform, PrimitiveType.Cube, new Vector3(0f, -0.055f, 0f), Vector3.zero, new Vector3(0.052f, 0.04f, 0.035f), pal.IronDark);
            MakeVisualPart("Head", root.transform, PrimitiveType.Sphere, new Vector3(0f, 0.068f, 0f), Vector3.zero, new Vector3(0.046f, 0.048f, 0.045f), pal.StrawYellow);
            MakeVisualPart("HairBow", root.transform, PrimitiveType.Cube, new Vector3(0f, 0.095f, 0f), Vector3.zero, new Vector3(0.036f, 0.014f, 0.016f), pal.CandleRed);
            return SaveItemPrefab("Prefab_DT_UtDoll", root);
        }

        private static GameObject BuildItemPrefab_PaperLantern(Palette pal)
        {
            GameObject root = new GameObject("Prefab_DT_PaperLantern");
            MakeVisualPart("Base", root.transform, PrimitiveType.Cylinder, new Vector3(0f, -0.03f, 0f), Vector3.zero, new Vector3(0.11f, 0.012f, 0.11f), pal.StrawYellow);
            MakeVisualPart("LotusRing", root.transform, PrimitiveType.Cylinder, Vector3.zero, Vector3.zero, new Vector3(0.095f, 0.032f, 0.095f), pal.PlasticRed);
            MakeVisualPart("Candle", root.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.015f, 0f), Vector3.zero, new Vector3(0.025f, 0.025f, 0.025f), pal.FabricWhiteSheer);
            return SaveItemPrefab("Prefab_DT_PaperLantern", root);
        }

        private static NoteData MakeNote(string assetName, string id, string title, string content, Sprite illustration = null)
        {
            string path = SoRoot + assetName + ".asset";
            NoteData soAsset = AssetDatabase.LoadAssetAtPath<NoteData>(path);
            if (soAsset == null)
            {
                soAsset = ScriptableObject.CreateInstance<NoteData>();
                AssetDatabase.CreateAsset(soAsset, path);
            }
            SetSerializedString(soAsset, "noteId", id);
            SetSerializedString(soAsset, "title", title);
            SetSerializedString(soAsset, "content", content);
            SetSerializedObject(soAsset, "illustration", illustration);
            EditorUtility.SetDirty(soAsset);
            return soAsset;
        }

        private static AudioClip LoadClip(string path) => AssetDatabase.LoadAssetAtPath<AudioClip>(path);

        private static void CacheLayers()
        {
            _layerPlayer = LayerMask.NameToLayer("Player"); if (_layerPlayer < 0) _layerPlayer = 6;
            _layerInteractable = LayerMask.NameToLayer("Interactable"); if (_layerInteractable < 0) _layerInteractable = 7;
            _layerInspection = LayerMask.NameToLayer("Inspection"); if (_layerInspection < 0) _layerInspection = 8;
            _layerGround = LayerMask.NameToLayer("Ground"); if (_layerGround < 0) _layerGround = 9;
        }

        private static void EnsureFolders()
        {
            EnsureDir("Assets/_Project/Scenes");
            EnsureDir("Assets/_Project/Materials/DongThap");
            EnsureDir("Assets/_Project/Textures/DongThap");
            EnsureDir("Assets/_Project/ScriptableObjects/DongThap");
            EnsureDir("Assets/_Project/Prefabs/UI");
            EnsureDir("Assets/_Project/Prefabs/DongThap/Items");
        }

        private static void EnsureDir(string assetFolder)
        {
            if (AssetDatabase.IsValidFolder(assetFolder)) return;
            string[] parts = assetFolder.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }

        private static void AddSceneToBuildSettings(string scenePath)
        {
            var scenes = EditorBuildSettings.scenes;
            for (int i = 0; i < scenes.Length; i++)
            {
                if (scenes[i].path == scenePath) return;
            }
            var list = new System.Collections.Generic.List<EditorBuildSettingsScene>(scenes);
            list.Add(new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = list.ToArray();
        }

        private static void SetSerializedObject(UnityEngine.Object target, string propName, UnityEngine.Object val)
        {
            if (target == null) return;
            SerializedObject so = new SerializedObject(target);
            SerializedProperty p = so.FindProperty(propName);
            if (p != null) { p.objectReferenceValue = val; so.ApplyModifiedPropertiesWithoutUndo(); }
        }

        private static void SetSerializedString(UnityEngine.Object target, string propName, string val)
        {
            if (target == null) return;
            SerializedObject so = new SerializedObject(target);
            SerializedProperty p = so.FindProperty(propName);
            if (p != null) { p.stringValue = val; so.ApplyModifiedPropertiesWithoutUndo(); }
        }

        private static void SetSerializedBool(UnityEngine.Object target, string propName, bool val)
        {
            if (target == null) return;
            SerializedObject so = new SerializedObject(target);
            SerializedProperty p = so.FindProperty(propName);
            if (p != null) { p.boolValue = val; so.ApplyModifiedPropertiesWithoutUndo(); }
        }

        private static void SetSerializedInt(UnityEngine.Object target, string propName, int val)
        {
            if (target == null) return;
            SerializedObject so = new SerializedObject(target);
            SerializedProperty p = so.FindProperty(propName);
            if (p != null) { p.intValue = val; so.ApplyModifiedPropertiesWithoutUndo(); }
        }

        private static void SetSerializedFloat(UnityEngine.Object target, string propName, float val)
        {
            if (target == null) return;
            SerializedObject so = new SerializedObject(target);
            SerializedProperty p = so.FindProperty(propName);
            if (p != null) { p.floatValue = val; so.ApplyModifiedPropertiesWithoutUndo(); }
        }

        private static void SetSerializedColor(UnityEngine.Object target, string propName, Color val)
        {
            if (target == null) return;
            SerializedObject so = new SerializedObject(target);
            SerializedProperty p = so.FindProperty(propName);
            if (p != null) { p.colorValue = val; so.ApplyModifiedPropertiesWithoutUndo(); }
        }

        private static void MakeLocalSign(string name, Transform parent, Vector3 localPos, Vector3 localEuler, string text, Color color, float fontSize = 0.65f)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localEulerAngles = localEuler;
            TextMeshPro tmp = go.AddComponent<TextMeshPro>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = color;
            tmp.rectTransform.sizeDelta = new Vector2(1.4f, 0.8f);
        }

        private static void BuildNoticeBoardZ2(Transform parent, Vector3 pos, Palette pal)
        {
            GameObject board = MakePropRoot("NoticeBoard_Z2_Hallway", parent, pos);
            MakeVisualPart("BoardFrame", board.transform, PrimitiveType.Cube, Vector3.zero, Vector3.zero, new Vector3(1.18f, 0.86f, 0.04f), pal.WoodDark);
            Material boardGreenMat = new Material(pal.WallTealMold.shader) { color = new Color(0.09f, 0.16f, 0.12f, 1f) };
            MakeVisualPart("BoardSurface", board.transform, PrimitiveType.Cube, new Vector3(0f, 0f, -0.022f), Vector3.zero, new Vector3(1.08f, 0.76f, 0.01f), boardGreenMat);

            MakeLocalSign("BoardHeader", board.transform, new Vector3(0f, 0.30f, -0.032f), Vector3.zero, "BẢNG TIN CƯ XÁ", new Color(0.88f, 0.84f, 0.74f), 0.72f);

            // Tờ giấy vàng ghi ký hiệu 301 nổi bật (kiểu tờ A1 trong Tai Ương)
            Material yellowPaperMat = new Material(pal.WallPlasterOld.shader) { color = new Color(0.85f, 0.56f, 0.22f, 1f) };
            MakeVisualPart("Paper_301_Tag", board.transform, PrimitiveType.Cube, new Vector3(-0.22f, -0.02f, -0.03f), new Vector3(0f, 0f, 2f), new Vector3(0.32f, 0.40f, 0.008f), yellowPaperMat);
            MakeLocalSign("Text_301_Tag", board.transform, new Vector3(-0.22f, -0.01f, -0.038f), new Vector3(0f, 0f, 2f), "← 301", new Color(0.28f, 0.05f, 0.03f), 0.95f);

            // Tờ rao thuê căn hộ cũ bên cạnh
            MakeVisualPart("Paper_Ad", board.transform, PrimitiveType.Cube, new Vector3(0.24f, -0.04f, -0.03f), new Vector3(0f, 0f, -1.5f), new Vector3(0.34f, 0.42f, 0.008f), pal.WallPlasterOld);
            MakeLocalSign("Text_Ad", board.transform, new Vector3(0.24f, -0.04f, -0.038f), new Vector3(0f, 0f, -1.5f), "CẤM VÀO PHÒNG 301\nSAU NỬA ĐÊM\nLH CHỐT BẢO VỆ\nCHÚ SÁU", new Color(0.18f, 0.14f, 0.10f), 0.34f);
        }

        private static void BuildPerspectiveWhitePaintZ4C(Transform shedTransform, Palette pal)
        {
            GameObject crates = MakePropRoot("PerspectiveHint_Z4C_Crates", shedTransform, Vector3.zero);
            // Thùng/tủ xếp lệch chiều sâu ở góc trái kho; đứng từ cửa nhìn vào ghép thành "7429"
            MakeBox("CrateLeftBack", crates.transform, new Vector3(-1.32f, 0.52f, 0.05f), new Vector3(0.46f, 0.94f, 0.52f), pal.WoodDark, true);
            MakeBox("CrateLeftMid",  crates.transform, new Vector3(-1.20f, 1.24f, 0.30f), new Vector3(0.42f, 0.50f, 0.48f), pal.WallBambooWood, true);
            MakeBox("CrateLeftFront",crates.transform, new Vector3(-1.05f, 0.40f, 0.72f), new Vector3(0.44f, 0.70f, 0.46f), pal.WoodDark, true);

            Color whitePaint = new Color(0.92f, 0.92f, 0.89f, 0.90f);
            MakeLocalSign("PaintFrag_7", crates.transform, new Vector3(-1.08f, 0.80f, 0.06f), new Vector3(0f, -90f, 0f), "7", whitePaint, 2.2f);
            MakeLocalSign("PaintFrag_4", crates.transform, new Vector3(-0.98f, 1.25f, 0.30f), new Vector3(0f, -90f, 0f), "4", whitePaint, 2.2f);
            MakeLocalSign("PaintFrag_2", crates.transform, new Vector3(-0.82f, 0.56f, 0.72f), new Vector3(0f, -90f, 0f), "2", whitePaint, 2.2f);
            MakeLocalSign("PaintFrag_9", crates.transform, new Vector3(-1.08f, 0.34f, 0.08f), new Vector3(0f, -90f, 0f), "9", whitePaint, 2.2f);
        }

        private static void BuildCartonTilePuzzleZ4C(string name, Transform gpRoot, Vector3 pos, Palette pal, AudioClip sfxClick)
        {
            GameObject root = new GameObject(name);
            root.layer = _layerInteractable;
            root.transform.SetParent(gpRoot, false);
            root.transform.position = pos;
            root.transform.rotation = Quaternion.Euler(0f, 180f, 0f); // Mặt nhìn hướng +Z (vào trong nhà kho)

            BoxCollider trigger = root.AddComponent<BoxCollider>();
            trigger.size = new Vector3(0.88f, 0.88f, 0.20f);

            // Khung gỗ tối phía sau
            MakeVisualPart("BackingBoard", root.transform, PrimitiveType.Cube, new Vector3(0f, 0f, 0.03f), Vector3.zero, new Vector3(0.90f, 0.90f, 0.03f), pal.WoodDark);

            // Tạo texture 3x3 nét sơn đỏ ghép số "02:15" + nét phấn trắng nhiễu
            Texture2D fullTex = CreateCartonMasterTexture();
            Transform[] tileTransforms = new Transform[CartonTilePuzzleLogic.TileCount];
            const float step = 0.27f;

            for (int row = 0; row < 3; row++)
            {
                for (int col = 0; col < 3; col++)
                {
                    int idx = row * 3 + col;
                    float lx = (col - 1) * step;
                    float ly = (1 - row) * step;

                    GameObject tileGo = new GameObject("CartonTile_" + idx);
                    tileGo.transform.SetParent(root.transform, false);
                    tileGo.transform.localPosition = new Vector3(lx, ly, -0.005f);

                    GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    quad.name = "Mesh";
                    quad.transform.SetParent(tileGo.transform, false);
                    quad.transform.localScale = new Vector3(0.245f, 0.245f, 0.015f);

                    Texture2D subTex = SliceCartonTile(fullTex, col, row);
                    Material tileMat = new Material(pal.WallBambooWood.shader);
                    tileMat.color = Color.white;
                    if (tileMat.HasProperty("_BaseMap")) tileMat.SetTexture("_BaseMap", subTex);
                    if (tileMat.HasProperty("_MainTex")) tileMat.SetTexture("_MainTex", subTex);
                    quad.GetComponent<MeshRenderer>().sharedMaterial = tileMat;

                    // Đinh ghim nhỏ ở giữa mỗi mảnh bìa
                    MakeVisualPart("Pin", tileGo.transform, PrimitiveType.Sphere, new Vector3(0f, 0f, -0.012f), Vector3.zero, new Vector3(0.022f, 0.022f, 0.015f), pal.IronDark);
                    tileTransforms[idx] = tileGo.transform;
                }
            }

            // Song sắt thưa phía trước không có collider (không cản raycast click chuột)
            for (int b = 0; b < 3; b++)
            {
                float by = (b - 1) * 0.27f;
                GameObject bar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                bar.name = "IronBar_" + b;
                UnityEngine.Object.DestroyImmediate(bar.GetComponent<Collider>());
                bar.transform.SetParent(root.transform, false);
                bar.transform.localPosition = new Vector3(0f, by, -0.055f);
                bar.transform.localRotation = Quaternion.Euler(0f, 0f, b == 1 ? 87f : 90f);
                bar.transform.localScale = new Vector3(0.024f, 0.48f, 0.024f);
                bar.GetComponent<MeshRenderer>().sharedMaterial = pal.IronGateRusty;
            }

            // Selection Highlight
            GameObject selGo = new GameObject("SelectionHighlight");
            selGo.transform.SetParent(root.transform, false);
            Material selMat = new Material(pal.LampEmissive.shader) { color = new Color(1f, 0.78f, 0.22f, 1f) };
            MakeVisualPart("FrameTop", selGo.transform, PrimitiveType.Cube, new Vector3(0f, 0.125f, 0f), Vector3.zero, new Vector3(0.26f, 0.014f, 0.01f), selMat);
            MakeVisualPart("FrameBot", selGo.transform, PrimitiveType.Cube, new Vector3(0f, -0.125f, 0f), Vector3.zero, new Vector3(0.26f, 0.014f, 0.01f), selMat);
            selGo.SetActive(false);

            // Camera focus point (đặt chân trên sàn kho Y = pos.y - 1.56f, cách bảng 1.05m để mắt nhìn thẳng chính giữa bảng)
            GameObject camFocus = new GameObject("CameraFocusPoint");
            camFocus.transform.SetParent(root.transform, false);
            camFocus.transform.localPosition = new Vector3(0f, -1.56f, -1.05f);
            camFocus.transform.localRotation = Quaternion.identity;

            CartonTilePuzzle puzzle = root.AddComponent<CartonTilePuzzle>();
            SetSerializedString(puzzle, "uniqueId", "dt_carton_z4c");
            SetSerializedString(puzzle, "promptVerb", "Kiểm tra bảng bìa carton");
            SetSerializedObject(puzzle, "cameraFocusPoint", camFocus.transform);
            SetSerializedObject(puzzle, "selectionHighlight", selGo.transform);
            SetSerializedObject(puzzle, "rotateSfx", sfxClick);
            SetSerializedObject(puzzle, "solvedSfx", sfxClick);

            SerializedObject pSo = new SerializedObject(puzzle);
            SerializedProperty arr = pSo.FindProperty("tileTransforms");
            if (arr != null)
            {
                arr.arraySize = CartonTilePuzzleLogic.TileCount;
                for (int i = 0; i < CartonTilePuzzleLogic.TileCount; i++)
                {
                    arr.GetArrayElementAtIndex(i).objectReferenceValue = tileTransforms[i];
                }
                pSo.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static Texture2D CreateCartonMasterTexture()
        {
            const int size = 384;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color baseCarton = new Color(0.54f, 0.39f, 0.25f, 1f);
            Color[] pixels = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float rib = (y % 6 == 0) ? -0.03f : 0f;
                    float noise = Mathf.PerlinNoise(x * 0.04f, y * 0.04f) * 0.07f;
                    pixels[y * size + x] = new Color(
                        Mathf.Clamp01(baseCarton.r + rib + noise),
                        Mathf.Clamp01(baseCarton.g + rib + noise * 0.8f),
                        Mathf.Clamp01(baseCarton.b + rib + noise * 0.6f), 1f);
                }
            }

            tex.SetPixels(pixels);

            // Phấn trắng nhiễu nhẹ giống Tai Ương
            Color chalk = new Color(0.86f, 0.85f, 0.80f, 1f);
            DrawThickLine(tex, 30, 80, 170, 120, 4, chalk);
            DrawThickLine(tex, 170, 120, 220, 260, 4, chalk);
            DrawThickLine(tex, 250, 70, 340, 150, 4, chalk);
            DrawThickLine(tex, 60, 310, 310, 290, 4, chalk);

            // Sơn đỏ đậm vẽ số "02:15" trải khắp 3x3 ô
            Color redPaint = new Color(0.68f, 0.06f, 0.05f, 1f);
            // '0' (trái trên - giữa trái)
            DrawThickRectOutline(tex, 34, 210, 82, 130, 10, redPaint);
            // '2' (giữa trên)
            DrawThickLine(tex, 148, 336, 224, 336, 10, redPaint);
            DrawThickLine(tex, 224, 336, 224, 275, 10, redPaint);
            DrawThickLine(tex, 224, 275, 148, 275, 10, redPaint);
            DrawThickLine(tex, 148, 275, 148, 212, 10, redPaint);
            DrawThickLine(tex, 148, 212, 224, 212, 10, redPaint);
            // ':' (dấu hai chấm ở giữa)
            DrawThickRectOutline(tex, 250, 295, 14, 14, 7, redPaint);
            DrawThickRectOutline(tex, 250, 235, 14, 14, 7, redPaint);
            // '1' (phải trên)
            DrawThickLine(tex, 312, 336, 312, 212, 10, redPaint);
            // '5' (hàng dưới trải rộng để hàng 3 có hướng rõ ràng)
            DrawThickLine(tex, 110, 165, 275, 165, 10, redPaint);
            DrawThickLine(tex, 110, 165, 110, 105, 10, redPaint);
            DrawThickLine(tex, 110, 105, 275, 105, 10, redPaint);
            DrawThickLine(tex, 275, 105, 275, 42, 10, redPaint);
            DrawThickLine(tex, 110, 42, 275, 42, 10, redPaint);

            tex.Apply();
            return tex;
        }

        private static Texture2D SliceCartonTile(Texture2D master, int col, int row)
        {
            const int tileSize = 128;
            int sx = col * tileSize;
            int sy = (2 - row) * tileSize; // Texture2D Y=0 ở dưới cùng
            Texture2D sub = new Texture2D(tileSize, tileSize, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp
            };
            sub.SetPixels(master.GetPixels(sx, sy, tileSize, tileSize));
            sub.Apply();
            return sub;
        }

        private static void DrawThickRectOutline(Texture2D tex, int x, int y, int w, int h, int thickness, Color col)
        {
            DrawThickLine(tex, x, y, x + w, y, thickness, col);
            DrawThickLine(tex, x + w, y, x + w, y + h, thickness, col);
            DrawThickLine(tex, x + w, y + h, x, y + h, thickness, col);
            DrawThickLine(tex, x, y + h, x, y, thickness, col);
        }

        private static void DrawThickLine(Texture2D tex, int x0, int y0, int x1, int y1, int thickness, Color col)
        {
            int steps = Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0));
            if (steps == 0) steps = 1;
            int half = thickness / 2;
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                int cx = Mathf.RoundToInt(Mathf.Lerp(x0, x1, t));
                int cy = Mathf.RoundToInt(Mathf.Lerp(y0, y1, t));
                for (int dy = -half; dy <= half; dy++)
                {
                    for (int dx = -half; dx <= half; dx++)
                    {
                        int px = cx + dx;
                        int py = cy + dy;
                        if (px >= 0 && px < tex.width && py >= 0 && py < tex.height)
                        {
                            tex.SetPixel(px, py, col);
                        }
                    }
                }
            }
        }
    }
}
#endif
