using System;
using System.Collections.Generic;
using HorrorGame.Core;

namespace HorrorGame.Puzzles
{
    /// <summary>
    /// Pure C# logic for the 3x3 Carton Tile Rotation puzzle inspired by Tai Uong.
    /// Players rotate 9 carton pieces (0..3 in 90-degree clockwise steps) behind iron bars
    /// until the red painted lines align to reveal the hidden code.
    /// </summary>
    public sealed class CartonTilePuzzleLogic : ISaveable
    {
        public const int TileCount = 9;

        private readonly int[] _currentRotations = new int[TileCount];
        private readonly int[] _targetRotations = new int[TileCount];
        private readonly EventBus _eventBus;
        private readonly Action _onSolved;

        public string UniqueId { get; }
        public int SelectedTileIndex { get; private set; }
        public bool IsSolved { get; private set; }

        public CartonTilePuzzleLogic(
            string uniqueId,
            int[] initialRotations = null,
            int[] targetRotations = null,
            EventBus eventBus = null,
            Action onSolved = null)
        {
            UniqueId = string.IsNullOrWhiteSpace(uniqueId) ? "dt_carton_z4c" : uniqueId;
            _eventBus = eventBus;
            _onSolved = onSolved;

            int[] defaultInitial = { 1, 2, 3, 1, 2, 2, 3, 1, 2 };
            for (int i = 0; i < TileCount; i++)
            {
                int init = initialRotations != null && i < initialRotations.Length ? initialRotations[i] : defaultInitial[i];
                int target = targetRotations != null && i < targetRotations.Length ? targetRotations[i] : 0;
                _currentRotations[i] = NormalizeStep(init);
                _targetRotations[i] = NormalizeStep(target);
            }
        }

        public int GetTileRotation(int index)
        {
            if (index < 0 || index >= TileCount) return 0;
            return _currentRotations[index];
        }

        public void SelectTile(int index)
        {
            if (index < 0 || index >= TileCount) return;
            SelectedTileIndex = index;
        }

        public void MoveSelection(int deltaCol, int deltaRow)
        {
            int col = SelectedTileIndex % 3;
            int row = SelectedTileIndex / 3;
            col = ((col + deltaCol) % 3 + 3) % 3;
            row = ((row + deltaRow) % 3 + 3) % 3;
            SelectedTileIndex = row * 3 + col;
        }

        public bool RotateTile(int index, int steps = 1)
        {
            if (IsSolved || index < 0 || index >= TileCount || steps == 0)
            {
                return false;
            }

            SelectedTileIndex = index;
            _currentRotations[index] = NormalizeStep(_currentRotations[index] + steps);
            CheckSolved();
            return true;
        }

        public bool RotateSelected(int steps = 1)
        {
            return RotateTile(SelectedTileIndex, steps);
        }

        private void CheckSolved()
        {
            if (IsSolved) return;

            for (int i = 0; i < TileCount; i++)
            {
                if (_currentRotations[i] != _targetRotations[i])
                {
                    return;
                }
            }

            IsSolved = true;
            _onSolved?.Invoke();
            _eventBus?.Publish(new PuzzleSolvedEvent(UniqueId));
        }

        private static int NormalizeStep(int step)
        {
            return ((step % 4) + 4) % 4;
        }

        public string CaptureStateJson()
        {
            var state = new Dictionary<string, object>
            {
                ["isSolved"] = IsSolved
            };

            for (int i = 0; i < TileCount; i++)
            {
                state["t" + i] = _currentRotations[i];
            }

            return SimpleJson.Serialize(state);
        }

        public void RestoreStateJson(string stateJson)
        {
            Dictionary<string, object> dict = SimpleJson.DeserializeObject(stateJson);
            if (dict == null)
            {
                return;
            }

            for (int i = 0; i < TileCount; i++)
            {
                _currentRotations[i] = NormalizeStep(SimpleJson.GetInt(dict, "t" + i, _currentRotations[i]));
            }

            if (SimpleJson.GetBool(dict, "isSolved", false))
            {
                IsSolved = true;
                for (int i = 0; i < TileCount; i++)
                {
                    _currentRotations[i] = _targetRotations[i];
                }
            }
        }
    }
}
