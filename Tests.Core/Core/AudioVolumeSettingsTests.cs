using HorrorGame.Core;
using Xunit;

namespace HorrorGame.Tests.Core
{
    public class AudioVolumeSettingsTests
    {
        [Fact]
        public void DefaultVolumes_AreFullAcrossAllThreeChannels()
        {
            var settings = new AudioVolumeSettings();

            Assert.Equal(1f, settings.GetVolume(AudioChannel.Master));
            Assert.Equal(1f, settings.GetVolume(AudioChannel.SFX));
            Assert.Equal(1f, settings.GetVolume(AudioChannel.Ambient));
            Assert.Equal(1f, settings.GetEffectiveVolume(AudioChannel.SFX));
            Assert.Equal(1f, settings.GetEffectiveVolume(AudioChannel.Ambient));
        }

        [Fact]
        public void SetVolume_ClampsOutOfRangeValuesAndMultipliesByMaster()
        {
            var settings = new AudioVolumeSettings();

            settings.SetVolume(AudioChannel.Master, 0.5f);
            settings.SetVolume(AudioChannel.SFX, 0.8f);
            settings.SetVolume(AudioChannel.Ambient, 1.5f);

            Assert.Equal(0.5f, settings.GetVolume(AudioChannel.Master), 4);
            Assert.Equal(0.8f, settings.GetVolume(AudioChannel.SFX), 4);
            Assert.Equal(1.0f, settings.GetVolume(AudioChannel.Ambient), 4);
            Assert.Equal(0.4f, settings.GetEffectiveVolume(AudioChannel.SFX), 4);
            Assert.Equal(0.5f, settings.GetEffectiveVolume(AudioChannel.Ambient), 4);

            settings.SetVolume(AudioChannel.SFX, -0.3f);
            Assert.Equal(0f, settings.GetVolume(AudioChannel.SFX), 4);
            Assert.Equal(0f, settings.GetEffectiveVolume(AudioChannel.SFX), 4);
        }
    }
}
