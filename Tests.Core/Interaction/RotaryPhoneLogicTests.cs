using HorrorGame.Core;
using HorrorGame.Interaction;
using Xunit;

namespace HorrorGame.Tests.Interaction
{
    public sealed class RotaryPhoneLogicTests
    {
        [Fact]
        public void TriggerAnswerTick_PlaysSequentialLinesAndReturnsToIdle()
        {
            EventBus events = new EventBus();
            RotaryPhoneRingingEvent lastRing = default;
            SubtitleRequestedEvent lastSub = default;
            int subCount = 0;

            events.Subscribe<RotaryPhoneRingingEvent>(e => lastRing = e);
            events.Subscribe<SubtitleRequestedEvent>(e =>
            {
                lastSub = e;
                subCount++;
            });

            RotaryCallDefinition[] defs =
            {
                new RotaryCallDefinition(0, new[]
                {
                    new RotaryCallLine("Bà Tư", "Đừng mở cửa phòng 304...", 2.0f),
                    new RotaryCallLine("Bà Tư", "Hãy tìm đồng hồ ở phòng 301...", 2.5f)
                })
            };

            RotaryPhoneLogic phone = new RotaryPhoneLogic("dt_phone_z1b", defs, events);

            Assert.True(phone.TriggerCall(0));
            Assert.Equal(RotaryPhoneState.Ringing, phone.State);
            Assert.Equal("dt_phone_z1b", lastRing.PhoneId);
            Assert.Equal(0, lastRing.CallIndex);

            Assert.True(phone.Answer());
            Assert.Equal(RotaryPhoneState.PlayingCall, phone.State);
            Assert.Equal(1, subCount);
            Assert.Contains("304", lastSub.Text);

            phone.Tick(2.1f);
            Assert.Equal(2, subCount);
            Assert.Contains("301", lastSub.Text);

            phone.Tick(2.6f);
            Assert.Equal(RotaryPhoneState.Idle, phone.State);
            Assert.True(phone.HasHeardCall(0));
            Assert.False(phone.TriggerCall(0));
        }

        [Fact]
        public void SaveAndRestore_PreventsHeardCallFromRingingAgain()
        {
            RotaryCallDefinition[] defs =
            {
                new RotaryCallDefinition(1, new[] { new RotaryCallLine("Radio", "Alo...", 1.5f) })
            };

            RotaryPhoneLogic phone = new RotaryPhoneLogic("dt_phone_z2", defs);
            Assert.True(phone.TriggerCall(1));
            Assert.True(phone.Answer());
            string json = phone.CaptureStateJson();

            RotaryPhoneLogic restored = new RotaryPhoneLogic("dt_phone_z2", defs);
            restored.RestoreStateJson(json);

            Assert.Equal(RotaryPhoneState.Idle, restored.State);
            Assert.True(restored.HasHeardCall(1));
            Assert.False(restored.TriggerCall(1));
        }

        [Fact]
        public void NarrativeTriggerLogic_FiresOnceAndPersistsViaISaveable()
        {
            NarrativeTriggerLogic trig = new NarrativeTriggerLogic("dt_narr_z1");
            Assert.True(trig.TryTrigger());
            Assert.False(trig.TryTrigger());

            string json = trig.CaptureStateJson();
            NarrativeTriggerLogic restored = new NarrativeTriggerLogic("dt_narr_z1");
            restored.RestoreStateJson(json);

            Assert.True(restored.HasTriggered);
            Assert.False(restored.TryTrigger());
        }
    }
}
