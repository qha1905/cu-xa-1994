using System;

namespace HorrorGame.Core
{
    /// <summary>
    /// Holds normalized [0..1] volume values for Master, SFX, and Ambient channels.
    /// </summary>
    public sealed class AudioVolumeSettings
    {
        private readonly float[] _volumes = { 1f, 1f, 1f };

        public float GetVolume(AudioChannel channel)
        {
            int index = ToIndex(channel);
            return _volumes[index];
        }

        public void SetVolume(AudioChannel channel, float value)
        {
            int index = ToIndex(channel);
            _volumes[index] = CoreMath.Clamp01(value);
        }

        public float GetEffectiveVolume(AudioChannel channel)
        {
            int index = ToIndex(channel);
            return channel == AudioChannel.Master
                ? _volumes[index]
                : _volumes[(int)AudioChannel.Master] * _volumes[index];
        }

        private static int ToIndex(AudioChannel channel)
        {
            int index = (int)channel;
            if (index < 0 || index >= 3)
            {
                throw new ArgumentOutOfRangeException(nameof(channel), channel, null);
            }
            return index;
        }
    }
}
