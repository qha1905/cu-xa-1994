using System;
using HorrorGame.Core;

namespace HorrorGame.UI
{
    public enum QuickInventoryTab
    {
        Items = 0,
        Notes = 1,
        CaseBoard = 2
    }

    /// <summary>
    /// Pure C# state controller for the Tab Quick-Inventory overlay (Items & CollectedNotes).
    /// Coordinates PlayerMode.ViewingInventory transitions cleanly with PlayerModeStateMachine.
    /// </summary>
    public sealed class QuickInventoryLogic
    {
        private readonly PlayerModeStateMachine _modeMachine;

        public bool IsOpen { get; private set; }
        public QuickInventoryTab ActiveTab { get; private set; } = QuickInventoryTab.Items;
        public int SelectedIndex { get; private set; }

        public QuickInventoryLogic(PlayerModeStateMachine modeMachine)
        {
            _modeMachine = modeMachine ?? throw new ArgumentNullException(nameof(modeMachine));
        }

        public bool TryOpen(QuickInventoryTab tab = QuickInventoryTab.Items)
        {
            if (IsOpen)
            {
                return false;
            }

            if (!_modeMachine.TrySetMode(PlayerMode.ViewingInventory))
            {
                return false;
            }

            IsOpen = true;
            ActiveTab = tab;
            SelectedIndex = 0;
            return true;
        }

        public bool TryClose()
        {
            if (!IsOpen)
            {
                return false;
            }

            IsOpen = false;
            if (_modeMachine.CurrentMode == PlayerMode.ViewingInventory)
            {
                _modeMachine.TrySetMode(PlayerMode.Exploring);
            }
            return true;
        }

        public bool Toggle()
        {
            return IsOpen ? TryClose() : TryOpen(ActiveTab);
        }

        public void SetTab(QuickInventoryTab tab)
        {
            if (ActiveTab == tab)
            {
                return;
            }

            ActiveTab = tab;
            SelectedIndex = 0;
        }

        public void SelectIndex(int index, int totalCount)
        {
            if (totalCount <= 0)
            {
                SelectedIndex = 0;
                return;
            }

            SelectedIndex = Math.Max(0, Math.Min(totalCount - 1, index));
        }

        public bool HandleExternalModeChanged(PlayerMode newMode)
        {
            if (!IsOpen || newMode == PlayerMode.ViewingInventory)
            {
                return false;
            }

            // Keep selected state if temporarily viewing a Note from CollectedNotes; otherwise close cleanly.
            if (newMode == PlayerMode.ReadingNote)
            {
                return false;
            }

            IsOpen = false;
            return true;
        }
    }
}
