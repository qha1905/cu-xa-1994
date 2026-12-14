using System;
using System.Collections.Generic;
using HorrorGame.Inventory;

namespace HorrorGame.Core
{
    /// <summary>
    /// Pure C# objective tracker listening to EventBus milestones (items & puzzles)
    /// and publishing ObjectiveUpdatedEvent for the subtle HUD tracker.
    /// </summary>
    public sealed class ObjectiveTrackerLogic : ISaveable, IDisposable
    {
        public const int TotalWitnesses = 3;

        private readonly EventBus _eventBus;
        private bool _hasGardenKey;
        private bool _hasRoom301Key;
        private bool _hasLongHook;
        private bool _hasUtDoll;
        private bool _hasWitness1;
        private bool _hasWitness2;
        private bool _hasPondBox;
        private bool _clockSolved;
        private bool _altarSolved;
        private bool _fuseBoxSolved;
        private bool _lanternReleased;

        public string UniqueId => "dt_objective_tracker";
        public string CurrentObjective { get; private set; }
        public int WitnessCount => (_hasWitness1 ? 1 : 0) + (_hasWitness2 ? 1 : 0) + (_hasPondBox ? 1 : 0);

        public ObjectiveTrackerLogic(EventBus eventBus)
        {
            _eventBus = eventBus;
            CurrentObjective = ComputeObjective();

            if (_eventBus != null)
            {
                _eventBus.Subscribe<InventoryChangedEvent>(OnInventoryChanged);
                _eventBus.Subscribe<PuzzleSolvedEvent>(OnPuzzleSolved);
                _eventBus.Subscribe<LanternReleasedEvent>(OnLanternReleased);
            }
        }

        public void PublishCurrent()
        {
            CurrentObjective = ComputeObjective();
            _eventBus?.Publish(new ObjectiveUpdatedEvent(CurrentObjective, WitnessCount, TotalWitnesses));
        }

        public void Dispose()
        {
            if (_eventBus != null)
            {
                _eventBus.Unsubscribe<InventoryChangedEvent>(OnInventoryChanged);
                _eventBus.Unsubscribe<PuzzleSolvedEvent>(OnPuzzleSolved);
                _eventBus.Unsubscribe<LanternReleasedEvent>(OnLanternReleased);
            }
        }

        private void OnInventoryChanged(InventoryChangedEvent evt)
        {
            if (string.IsNullOrEmpty(evt.ItemId) || evt.NewCount <= 0)
            {
                return;
            }

            switch (evt.ItemId)
            {
                case "item_garden_key":
                    _hasGardenKey = true;
                    break;
                case "item_room301_key":
                    _hasRoom301Key = true;
                    break;
                case "item_long_hook":
                    _hasLongHook = true;
                    break;
                case "item_ut_doll":
                    _hasUtDoll = true;
                    break;
                case "item_witness_1":
                    _hasWitness1 = true;
                    break;
                case "item_witness_2":
                    _hasWitness2 = true;
                    break;
                case "item_pond_box":
                    _hasPondBox = true;
                    break;
            }

            PublishCurrent();
        }

        private void OnPuzzleSolved(PuzzleSolvedEvent evt)
        {
            if (string.IsNullOrEmpty(evt.PuzzleId))
            {
                return;
            }

            if (evt.PuzzleId == "dt_altar_ritual")
            {
                _altarSolved = true;
            }
            else if (evt.PuzzleId == "dt_fuse_box")
            {
                _fuseBoxSolved = true;
            }
            else if (evt.PuzzleId == "dt_clock_z2b")
            {
                _clockSolved = true;
            }

            PublishCurrent();
        }

        private void OnLanternReleased(LanternReleasedEvent evt)
        {
            _lanternReleased = true;
            PublishCurrent();
        }

        private string ComputeObjective()
        {
            if (_fuseBoxSolved)
            {
                if (WitnessCount >= TotalWitnesses && _lanternReleased)
                {
                    return "Hoa đăng đã thả — Thoát qua Cổng Thoát ở Bãi Giữ Xe (Kết thúc Ẩn)";
                }

                return WitnessCount >= TotalWitnesses
                    ? "Đủ 3 Chứng Nhân — Thoát qua Cổng Thoát ở Bãi Giữ Xe (Kết thúc Thật)"
                    : "Thoát qua Cổng Thoát ở Bãi Giữ Xe (Hoặc tìm đủ 3 Chứng Nhân)";
            }

            if (_hasUtDoll && !_lanternReleased)
            {
                return "Mang Búp bê Bé Út, Đèn hoa đăng & Diêm ra Bến Nước thả hoa đăng";
            }

            if (_hasRoom301Key && !_clockSolved)
            {
                return "Mở Phòng 301 (Bà Tư), chỉnh Đồng hồ quả lắc về 02:15";
            }

            if (_altarSolved)
            {
                return "Lắp 2 Cầu Chì vào Cầu Dao Tổng ở Bãi Giữ Xe (Zone 6)";
            }

            if (_hasLongHook && !_hasPondBox)
            {
                return "Dùng Cây móc sắt vớt vật chìm dưới Ao Bèo sau vườn";
            }

            if (_hasGardenKey && !_hasLongHook)
            {
                return "Mở cổng Vườn Chuối, tìm mã 4 số mở hòm Chòi Kho";
            }

            return "Khám phá Cư Xá 1994, tìm manh mối và vật phẩm mở Phòng Thờ Cấm";
        }

        public string CaptureStateJson()
        {
            return SimpleJson.Serialize(new Dictionary<string, object>
            {
                ["hasGardenKey"] = _hasGardenKey,
                ["hasRoom301Key"] = _hasRoom301Key,
                ["hasLongHook"] = _hasLongHook,
                ["hasUtDoll"] = _hasUtDoll,
                ["hasWitness1"] = _hasWitness1,
                ["hasWitness2"] = _hasWitness2,
                ["hasPondBox"] = _hasPondBox,
                ["clockSolved"] = _clockSolved,
                ["altarSolved"] = _altarSolved,
                ["fuseBoxSolved"] = _fuseBoxSolved,
                ["lanternReleased"] = _lanternReleased
            });
        }

        public void RestoreStateJson(string stateJson)
        {
            Dictionary<string, object> dict = SimpleJson.DeserializeObject(stateJson);
            if (dict == null)
            {
                return;
            }

            _hasGardenKey = SimpleJson.GetBool(dict, "hasGardenKey", _hasGardenKey);
            _hasRoom301Key = SimpleJson.GetBool(dict, "hasRoom301Key", _hasRoom301Key);
            _hasLongHook = SimpleJson.GetBool(dict, "hasLongHook", _hasLongHook);
            _hasUtDoll = SimpleJson.GetBool(dict, "hasUtDoll", _hasUtDoll);
            _hasWitness1 = SimpleJson.GetBool(dict, "hasWitness1", _hasWitness1);
            _hasWitness2 = SimpleJson.GetBool(dict, "hasWitness2", _hasWitness2);
            _hasPondBox = SimpleJson.GetBool(dict, "hasPondBox", _hasPondBox);
            _clockSolved = SimpleJson.GetBool(dict, "clockSolved", _clockSolved);
            _altarSolved = SimpleJson.GetBool(dict, "altarSolved", _altarSolved);
            _fuseBoxSolved = SimpleJson.GetBool(dict, "fuseBoxSolved", _fuseBoxSolved);
            _lanternReleased = SimpleJson.GetBool(dict, "lanternReleased", _lanternReleased);
            PublishCurrent();
        }
    }
}
