using HorrorGame.Core;
using HorrorGame.Interaction;
using HorrorGame.UI;
using Xunit;

namespace HorrorGame.Tests.UI
{
    public class HUDStateLogicTests
    {
        [Fact]
        public void CrosshairAndPrompt_ReflectInteractableStateAndHideOutsideExploring()
        {
            var bus = new EventBus();
            using (var hud = new HUDStateLogic(bus))
            {
                Assert.False(hud.IsTargetingInteractable);
                Assert.Equal(string.Empty, hud.PromptText);
                Assert.True(hud.IsGameplayHudVisible);

                bus.Publish(new InteractionPromptChangedEvent(true, "[E] Mở cửa"));
                Assert.True(hud.IsTargetingInteractable);
                Assert.Equal("[E] Mở cửa", hud.PromptText);

                bus.Publish(new PlayerModeChangedEvent(PlayerMode.Exploring, PlayerMode.Paused));
                Assert.False(hud.IsGameplayHudVisible);

                bus.Publish(new PlayerModeChangedEvent(PlayerMode.Paused, PlayerMode.Exploring));
                Assert.True(hud.IsGameplayHudVisible);
            }
        }

        [Fact]
        public void StaminaBar_HidesAtFullAndAppearsWhenBelowHundredThenFadesOut()
        {
            var bus = new EventBus();
            using (var hud = new HUDStateLogic(bus, staminaHideDelaySeconds: 0.5f, staminaFadeSpeed: 4.0f))
            {
                // Full stamina starts hidden.
                Assert.Equal(0f, hud.StaminaAlpha, 3);

                // Drain stamina -> bar appears immediately.
                bus.Publish(new StaminaChangedEvent(70f, 100f, isExhausted: false));
                hud.Tick(0.05f);
                Assert.True(hud.StaminaAlpha > 0.1f);
                Assert.Equal(0.7f, hud.StaminaNormalized, 3);

                // Recover to 100% -> stays visible during hold delay, then fades back to 0.
                bus.Publish(new StaminaChangedEvent(100f, 100f, isExhausted: false));
                hud.Tick(0.2f);
                Assert.True(hud.StaminaAlpha > 0.1f);

                hud.Tick(1.0f);
                Assert.Equal(0f, hud.StaminaAlpha, 3);
            }
        }

        [Fact]
        public void ToastQueue_ShowsMessagesSequentiallyAndFadesOutAfterDuration()
        {
            var bus = new EventBus();
            using (var hud = new HUDStateLogic(bus, toastFadeOutSeconds: 0.5f))
            {
                Assert.Equal(0f, hud.ToastAlpha, 3);

                bus.Publish(new ToastNotificationEvent("Đã nhặt Pin Con Ó.", durationSeconds: 1.0f));
                bus.Publish(new ToastNotificationEvent("Đã mở khóa cửa.", durationSeconds: 1.0f));

                hud.Tick(0.1f);
                Assert.Equal("Đã nhặt Pin Con Ó.", hud.ActiveToastMessage);
                Assert.Equal(1f, hud.ToastAlpha, 3);

                // During fade-out window (1.0s..1.5s) alpha decreases smoothly.
                hud.Tick(1.15f);
                Assert.Equal("Đã nhặt Pin Con Ó.", hud.ActiveToastMessage);
                Assert.InRange(hud.ToastAlpha, 0.05f, 0.95f);

                // After first toast finishes, second toast becomes active.
                hud.Tick(0.5f);
                Assert.Equal("Đã mở khóa cửa.", hud.ActiveToastMessage);
                Assert.Equal(1f, hud.ToastAlpha, 3);

                // After second toast finishes, toast hides cleanly.
                hud.Tick(2.0f);
                Assert.Equal(0f, hud.ToastAlpha, 3);
                Assert.Equal(string.Empty, hud.ActiveToastMessage);
            }
        }

        [Fact]
        public void FlashlightIndicator_TriggersRedWarningBlinkBelowTwentyPercent()
        {
            var bus = new EventBus();
            using (var hud = new HUDStateLogic(bus))
            {
                bus.Publish(new FlashlightChangedEvent(isOn: true, batteryPercent: 80f, isLowBattery: false, isFlickering: false));
                hud.Tick(0.1f);
                Assert.False(hud.IsBatteryWarningActive);
                Assert.Equal(80f, hud.BatteryPercent, 3);

                bus.Publish(new FlashlightChangedEvent(isOn: true, batteryPercent: 15f, isLowBattery: true, isFlickering: true));
                hud.Tick(0.1f);
                Assert.True(hud.IsBatteryWarningActive);

                bool sawBlinkChange = false;
                bool firstBlink = hud.IsBatteryWarningBlinkOn;
                for (int i = 0; i < 20; i++)
                {
                    hud.Tick(0.1f);
                    if (hud.IsBatteryWarningBlinkOn != firstBlink)
                    {
                        sawBlinkChange = true;
                        break;
                    }
                }
                Assert.True(sawBlinkChange);
            }
        }
    }
}
