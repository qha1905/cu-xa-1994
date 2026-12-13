using System;

namespace HorrorGame.Core
{
    /// <summary>
    /// Holds normalized [0..1] volume values for Master, SFX, and Ambient channels.
    /// </summary>
    public sealed class AudioVolumeSettings
    {
        private float _master = 1f;
        private float _sfx = 1f;
        private float _ambient = 1f;

        public float GetVolume(AudioChannel channel)
        {
            switch (channel)
            {
                case AudioChannel.Master:
                    return _master;
                case AudioChannel.SFX:
                    return _sfx;
                case AudioChannel.Ambient:
                    return _ambient;
                default:
                    throw new ArgumentOutOfRangeException(nameof(channel), channel, null);
            }
        }

        public void SetVolume(AudioChannel channel, float value)
        {
            float clamped = Clamp01(value);
            switch (channel)
            {
                case AudioChannel.Master:
                    _master = clamped;
                    break;
                case AudioChannel.SFX:
                    _sfx = clamped;
                    break;
                case AudioChannel.Ambient:
                    _ambient = clamped;
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(channel), channel, null);
            }
        }

        public float GetEffectiveVolume(AudioChannel channel)
        {
            switch (channel)
            {
                case AudioChannel.Master:
                    return _master;
                case AudioChannel.SFX:
                    return _master * _sfx;
                case AudioChannel.Ambient:
                    return _master * _ambient;
                default:
                    throw new ArgumentOutOfRangeException(nameof(channel), channel, null);
            }
        }

        private static float Clamp01(float value)
        {
            if (value < 0f)
            {
                return 0f;
            }
            if (value > 1f)
            {
                return 1f;
            }
            return value;
        }
    }
}
