using System.Collections.Generic;
using HorrorGame.Core;
using HorrorGame.Tests.Fakes;
using Xunit;

namespace HorrorGame.Tests.Core
{
    public class SaveSystemTests
    {
        private sealed class FakeSaveable : ISaveable
        {
            public string UniqueId { get; }
            public string Label { get; set; }
            public float Value { get; set; }
            public bool Flag { get; set; }

            public FakeSaveable(string uniqueId, string label = "", float value = 0f, bool flag = false)
            {
                UniqueId = uniqueId;
                Label = label;
                Value = value;
                Flag = flag;
            }

            public string CaptureStateJson()
            {
                var data = new Dictionary<string, object>
                {
                    { "label", Label },
                    { "value", Value },
                    { "flag", Flag }
                };
                return SimpleJson.Serialize(data);
            }

            public void RestoreStateJson(string stateJson)
            {
                var data = SimpleJson.DeserializeObject(stateJson);
                Label = SimpleJson.GetString(data, "label", "");
                Value = SimpleJson.GetFloat(data, "value", 0f);
                Flag = SimpleJson.GetBool(data, "flag", false);
            }
        }

        [Fact]
        public void SaveAndLoad_RoundTripsAllRegisteredSaveablesThroughJson()
        {
            var storage = new InMemorySaveStorage();
            var bus = new EventBus();
            var saveEvents = new List<SaveCompletedEvent>();
            var loadEvents = new List<LoadCompletedEvent>();
            bus.Subscribe<SaveCompletedEvent>(e => saveEvents.Add(e));
            bus.Subscribe<LoadCompletedEvent>(e => loadEvents.Add(e));

            var saveSystem = new SaveSystem(storage, bus);
            var itemA = new FakeSaveable("door_01", "Cửa phòng \"102\"\nTầng 2", 45.75f, true);
            var itemB = new FakeSaveable("fuse_box", "Cầu dao", -12.5f, false);
            saveSystem.Register(itemA);
            saveSystem.Register(itemB);

            Assert.True(saveSystem.Save("slot1"));
            Assert.True(saveSystem.HasSave("slot1"));
            Assert.Single(saveEvents);
            Assert.True(saveEvents[0].Success);

            // Simulate a fresh world instance with default values.
            var freshSystem = new SaveSystem(storage, bus);
            var restoredA = new FakeSaveable("door_01");
            var restoredB = new FakeSaveable("fuse_box");
            freshSystem.Register(restoredA);
            freshSystem.Register(restoredB);

            Assert.True(freshSystem.Load("slot1"));
            Assert.Equal("Cửa phòng \"102\"\nTầng 2", restoredA.Label);
            Assert.Equal(45.75f, restoredA.Value, 3);
            Assert.True(restoredA.Flag);

            Assert.Equal("Cầu dao", restoredB.Label);
            Assert.Equal(-12.5f, restoredB.Value, 3);
            Assert.False(restoredB.Flag);

            Assert.Single(loadEvents);
            Assert.True(loadEvents[0].Success);
        }

        [Fact]
        public void Load_ReturnsFalseWhenSlotDoesNotExist()
        {
            var storage = new InMemorySaveStorage();
            var bus = new EventBus();
            var loadEvents = new List<LoadCompletedEvent>();
            bus.Subscribe<LoadCompletedEvent>(e => loadEvents.Add(e));

            var saveSystem = new SaveSystem(storage, bus);
            var target = new FakeSaveable("player", "initial", 10f, true);
            saveSystem.Register(target);

            bool loaded = saveSystem.Load("missing_slot");

            Assert.False(loaded);
            Assert.Equal("initial", target.Label);
            Assert.Single(loadEvents);
            Assert.False(loadEvents[0].Success);
        }

        [Fact]
        public void Load_IgnoresUnknownIdsAndKeepsUnmatchedSaveablesIntact()
        {
            var storage = new InMemorySaveStorage();
            var saveSystem = new SaveSystem(storage);
            saveSystem.Register(new FakeSaveable("removed_prop", "old", 5f, true));
            saveSystem.Register(new FakeSaveable("kept_prop", "saved", 99.5f, true));
            saveSystem.Save();

            var freshSystem = new SaveSystem(storage);
            var kept = new FakeSaveable("kept_prop", "default", 0f, false);
            var brandNew = new FakeSaveable("new_prop", "untouched", 7f, false);
            freshSystem.Register(kept);
            freshSystem.Register(brandNew);

            Assert.True(freshSystem.Load());
            Assert.Equal("saved", kept.Label);
            Assert.Equal(99.5f, kept.Value, 3);
            Assert.Equal("untouched", brandNew.Label);
            Assert.Equal(7f, brandNew.Value, 3);
        }
    }
}
