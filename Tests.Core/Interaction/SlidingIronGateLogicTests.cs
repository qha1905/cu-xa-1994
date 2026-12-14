using HorrorGame.Core;
using HorrorGame.Interaction;
using HorrorGame.Inventory;
using Xunit;

namespace Tests.Core.Interaction
{
    public sealed class SlidingIronGateLogicTests
    {
        [Fact]
        public void UnlockedGate_TogglesOpenAndClosed_AndUpdatesPrompt()
        {
            var gate = new SlidingIronGateLogic("gate_hallway", isLocked: false);

            Assert.Equal("[E] Kéo mở cửa sắt", gate.GetInteractionPrompt());
            Assert.Equal(SlidingGateOutcome.Opened, gate.TryInteract(null));
            Assert.True(gate.IsOpen);
            Assert.Equal("[E] Kéo đóng cửa sắt", gate.GetInteractionPrompt());

            Assert.Equal(SlidingGateOutcome.Closed, gate.TryInteract(null));
            Assert.False(gate.IsOpen);
        }

        [Fact]
        public void KeyLockedGate_RequiresKey_ThenUnlocksAndConsumesKey()
        {
            var events = new EventBus();
            string lastToast = null;
            events.Subscribe<ToastNotificationEvent>(e => lastToast = e.Message);

            var inv = new InventoryModel(events);
            var gate = new SlidingIronGateLogic(
                "gate_parking",
                isLocked: true,
                requiredKeyId: "item_gate_key",
                requiredKeyDisplayName: "Chìa khóa cổng sắt",
                consumeKeyOnUse: true,
                eventBus: events);

            Assert.Equal(SlidingGateOutcome.LockedMissingKey, gate.TryInteract(inv));
            Assert.Contains("Chìa khóa cổng sắt", lastToast);
            Assert.False(gate.IsOpen);

            inv.AddItem("item_gate_key", 1);
            Assert.Equal(SlidingGateOutcome.UnlockedAndOpened, gate.TryInteract(inv));
            Assert.False(gate.IsLocked);
            Assert.True(gate.IsOpen);
            Assert.Equal(0, inv.GetItemCount("item_gate_key"));
        }

        [Fact]
        public void PuzzleLockedGate_UnlocksExternally_AndForceLockOverrides()
        {
            var gate = new SlidingIronGateLogic("gate_exit", lockedByPuzzle: true);

            Assert.Equal(SlidingGateOutcome.LockedByPuzzle, gate.TryInteract(null));
            gate.Unlock();
            Assert.Equal(SlidingGateOutcome.Opened, gate.TryInteract(null));
            Assert.True(gate.IsOpen);

            gate.ForceLock();
            Assert.False(gate.IsOpen);
            Assert.True(gate.IsLocked);
            Assert.Equal(SlidingGateOutcome.Locked, gate.TryInteract(null));
        }

        [Fact]
        public void CaptureAndRestore_PreservesGateState()
        {
            bool restoredCalled = false;
            var gate = new SlidingIronGateLogic("gate_save", isLocked: true, requiredKeyId: "k1");
            gate.Unlock();
            gate.TryInteract(null);

            string json = gate.CaptureStateJson();

            var loaded = new SlidingIronGateLogic(
                "gate_save",
                isLocked: true,
                requiredKeyId: "k1",
                onRestored: () => restoredCalled = true);
            loaded.RestoreStateJson(json);

            Assert.True(restoredCalled);
            Assert.False(loaded.IsLocked);
            Assert.True(loaded.IsOpen);
        }
    }
}
