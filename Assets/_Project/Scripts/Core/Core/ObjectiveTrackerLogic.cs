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
        private bool _hasLongHook;
        private bool _hasWitness1;
        private bool _hasWitness2;
        private bool _hasPondBox;
        private bool _altarSolved;
        private bool _fuseBoxSolved;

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
                case "item_long_hook":
                    _hasLongHook = true;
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

            PublishCurrent();
        }

        private string ComputeObjective()
        {
            if (_fuseBoxSolved)
            {
                return WitnessCount >= TotalWitnesses
                    ? "Đủ 3 Chứng Nhân — Thoát qua Cổng Thoát ở Bãi Giữ Xe (Kết thúc Thật)"
                    : "Thoát qua Cổng Thoát ở Bãi Giữ Xe (Hoặc tìm đủ 3 Chứng Nhân)";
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
                ["hasLongHook"] = _hasLongHook,
                ["hasWitness1"] = _hasWitness1,
                ["hasWitness2"] = _hasWitness2,
                ["hasPondBox"] = _hasPondBox,
                ["altarSolved"] = _altarSolved,
                ["fuseBoxSolved"] = _fuseBoxSolved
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
            _hasLongHook = SimpleJson.GetBool(dict, "hasLongHook", _hasLongHook);
            _hasWitness1 = SimpleJson.GetBool(dict, "hasWitness1", _hasWitness1);
            _hasWitness2 = SimpleJson.GetBool(dict, "hasWitness2", _hasWitness2);
            _hasPondBox = SimpleJson.GetBool(dict, "hasPondBox", _hasPondBox);
            _altarSolved = SimpleJson.GetBool(dict, "altarSolved", _altarSolved);
            _fuseBoxSolved = SimpleJson.GetBool(dict, "fuseBoxSolved", _fuseBoxSolved);
            PublishCurrent();
        }
    }
}
