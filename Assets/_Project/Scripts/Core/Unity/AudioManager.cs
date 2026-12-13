using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace HorrorGame.Core
{
    /// <summary>
    /// Centralized audio manager with 3 volume channels (Master, SFX, Ambient), 2D SFX playback,
    /// pooled 3D spatial AudioSources, and dual-source ambient crossfading.
    /// </summary>
    [DefaultExecutionOrder(-90)]
    public sealed class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        private const string MasterPrefKey = "HorrorGame_Volume_Master";
        private const string SfxPrefKey = "HorrorGame_Volume_SFX";
        private const string AmbientPrefKey = "HorrorGame_Volume_Ambient";

        [Header("Lifecycle")]
        [SerializeField] private bool dontDestroyOnLoad = true;

        [Header("3D Spatial SFX Pool")]
        [SerializeField] private int initial3DPoolSize = 12;
        [SerializeField] private int max3DPoolSize = 32;
        [SerializeField] private float default3DMinDistance = 1.5f;
        [SerializeField] private float default3DMaxDistance = 20f;

        [Header("Ambient")]
        [SerializeField] private AudioClip initialAmbientClip;
        [SerializeField] private float initialAmbientFadeSeconds = 1.5f;

        public AudioVolumeSettings VolumeSettings { get; private set; }

        private AudioSource _sfx2DSource;
        private AudioSource _ambientSourceA;
        private AudioSource _ambientSourceB;
        private bool _usingAmbientA = true;
        private float _activeAmbientTargetWeight = 1f;
        private Coroutine _ambientFadeCoroutine;

        private readonly List<AudioSource> _spatialPool = new List<AudioSource>();
        private int _nextStealIndex;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            if (dontDestroyOnLoad)
            {
                DontDestroyOnLoad(gameObject);
            }

            VolumeSettings = new AudioVolumeSettings();
            LoadSavedVolumes();
            InitializeSources();
        }

        private void Start()
        {
            if (initialAmbientClip != null)
            {
                PlayAmbient(initialAmbientClip, initialAmbientFadeSeconds);
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public float GetVolume(AudioChannel channel)
        {
            return VolumeSettings.GetVolume(channel);
        }

        public void SetVolume(AudioChannel channel, float value)
        {
            VolumeSettings.SetVolume(channel, value);
            SaveVolumeToPrefs(channel, VolumeSettings.GetVolume(channel));
            RefreshAmbientVolumes();
        }

        public void PlaySfx2D(AudioClip clip, float volumeScale = 1f, float pitch = 1f)
        {
            if (clip == null || _sfx2DSource == null)
            {
                return;
            }

            _sfx2DSource.pitch = Mathf.Clamp(pitch, 0.25f, 3f);
            float effective = VolumeSettings.GetEffectiveVolume(AudioChannel.SFX) * Mathf.Clamp01(volumeScale);
            _sfx2DSource.PlayOneShot(clip, effective);
        }

        public void PlaySfx3D(
            AudioClip clip,
            Vector3 worldPosition,
            float volumeScale = 1f,
            float pitch = 1f,
            float maxDistance = -1f)
        {
            if (clip == null)
            {
                return;
            }

            AudioSource source = AcquireSpatialSource();
            if (source == null)
            {
                return;
            }

            source.transform.position = worldPosition;
            source.clip = clip;
            source.pitch = Mathf.Clamp(pitch, 0.25f, 3f);
            source.volume = VolumeSettings.GetEffectiveVolume(AudioChannel.SFX) * Mathf.Clamp01(volumeScale);
            source.minDistance = default3DMinDistance;
            source.maxDistance = maxDistance > 0f ? maxDistance : default3DMaxDistance;
            source.Play();
        }

        public void PlayAmbient(AudioClip clip, float fadeDuration = 1.5f)
        {
            if (clip == null)
            {
                StopAmbient(fadeDuration);
                return;
            }

            AudioSource active = _usingAmbientA ? _ambientSourceA : _ambientSourceB;
            if (active != null && active.isPlaying && active.clip == clip)
            {
                return;
            }

            if (_ambientFadeCoroutine != null)
            {
                StopCoroutine(_ambientFadeCoroutine);
            }

            _ambientFadeCoroutine = StartCoroutine(CrossfadeAmbientRoutine(clip, Mathf.Max(0f, fadeDuration)));
        }

        public void StopAmbient(float fadeDuration = 1.0f)
        {
            if (_ambientFadeCoroutine != null)
            {
                StopCoroutine(_ambientFadeCoroutine);
            }

            _ambientFadeCoroutine = StartCoroutine(FadeOutAmbientRoutine(Mathf.Max(0f, fadeDuration)));
        }

        private void InitializeSources()
        {
            _sfx2DSource = CreateChildAudioSource("SFX_2D", spatialBlend: 0f, loop: false);
            _ambientSourceA = CreateChildAudioSource("Ambient_A", spatialBlend: 0f, loop: true);
            _ambientSourceB = CreateChildAudioSource("Ambient_B", spatialBlend: 0f, loop: true);

            int count = Mathf.Max(1, initial3DPoolSize);
            for (int i = 0; i < count; i++)
            {
                _spatialPool.Add(CreateSpatialAudioSource(i));
            }
        }

        private AudioSource CreateChildAudioSource(string objectName, float spatialBlend, bool loop)
        {
            var go = new GameObject(objectName);
            go.transform.SetParent(transform, false);
            var source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = spatialBlend;
            source.loop = loop;
            return source;
        }

        private AudioSource CreateSpatialAudioSource(int index)
        {
            AudioSource source = CreateChildAudioSource("SFX_3D_" + index, spatialBlend: 1f, loop: false);
            source.rolloffMode = AudioRolloffMode.Logarithmic;
            source.minDistance = default3DMinDistance;
            source.maxDistance = default3DMaxDistance;
            return source;
        }

        private AudioSource AcquireSpatialSource()
        {
            for (int i = 0; i < _spatialPool.Count; i++)
            {
                if (!_spatialPool[i].isPlaying)
                {
                    return _spatialPool[i];
                }
            }

            if (_spatialPool.Count < max3DPoolSize)
            {
                AudioSource expanded = CreateSpatialAudioSource(_spatialPool.Count);
                _spatialPool.Add(expanded);
                return expanded;
            }

            if (_spatialPool.Count == 0)
            {
                return null;
            }

            AudioSource stolen = _spatialPool[_nextStealIndex % _spatialPool.Count];
            _nextStealIndex = (_nextStealIndex + 1) % _spatialPool.Count;
            stolen.Stop();
            return stolen;
        }

        private IEnumerator CrossfadeAmbientRoutine(AudioClip nextClip, float duration)
        {
            AudioSource outgoing = _usingAmbientA ? _ambientSourceA : _ambientSourceB;
            AudioSource incoming = _usingAmbientA ? _ambientSourceB : _ambientSourceA;
            _usingAmbientA = !_usingAmbientA;

            incoming.clip = nextClip;
            incoming.volume = 0f;
            incoming.Play();

            float startOutgoingWeight = outgoing.isPlaying ? _activeAmbientTargetWeight : 0f;
            _activeAmbientTargetWeight = 1f;

            if (duration <= 0.001f)
            {
                outgoing.Stop();
                outgoing.volume = 0f;
                incoming.volume = VolumeSettings.GetEffectiveVolume(AudioChannel.Ambient);
                _ambientFadeCoroutine = null;
                yield break;
            }

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float effectiveAmbient = VolumeSettings.GetEffectiveVolume(AudioChannel.Ambient);
                incoming.volume = effectiveAmbient * t;
                outgoing.volume = effectiveAmbient * startOutgoingWeight * (1f - t);
                yield return null;
            }

            outgoing.Stop();
            outgoing.volume = 0f;
            incoming.volume = VolumeSettings.GetEffectiveVolume(AudioChannel.Ambient);
            _ambientFadeCoroutine = null;
        }

        private IEnumerator FadeOutAmbientRoutine(float duration)
        {
            AudioSource active = _usingAmbientA ? _ambientSourceA : _ambientSourceB;
            AudioSource inactive = _usingAmbientA ? _ambientSourceB : _ambientSourceA;
            inactive.Stop();
            inactive.volume = 0f;

            if (!active.isPlaying || duration <= 0.001f)
            {
                active.Stop();
                active.volume = 0f;
                _activeAmbientTargetWeight = 0f;
                _ambientFadeCoroutine = null;
                yield break;
            }

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = 1f - Mathf.Clamp01(elapsed / duration);
                active.volume = VolumeSettings.GetEffectiveVolume(AudioChannel.Ambient) * t;
                yield return null;
            }

            active.Stop();
            active.volume = 0f;
            _activeAmbientTargetWeight = 0f;
            _ambientFadeCoroutine = null;
        }

        private void RefreshAmbientVolumes()
        {
            if (_ambientFadeCoroutine != null)
            {
                return;
            }

            AudioSource active = _usingAmbientA ? _ambientSourceA : _ambientSourceB;
            if (active != null && active.isPlaying)
            {
                active.volume = VolumeSettings.GetEffectiveVolume(AudioChannel.Ambient) * _activeAmbientTargetWeight;
            }
        }

        private void LoadSavedVolumes()
        {
            VolumeSettings.SetVolume(AudioChannel.Master, PlayerPrefs.GetFloat(MasterPrefKey, 1f));
            VolumeSettings.SetVolume(AudioChannel.SFX, PlayerPrefs.GetFloat(SfxPrefKey, 1f));
            VolumeSettings.SetVolume(AudioChannel.Ambient, PlayerPrefs.GetFloat(AmbientPrefKey, 1f));
        }

        private static void SaveVolumeToPrefs(AudioChannel channel, float value)
        {
            switch (channel)
            {
                case AudioChannel.Master:
                    PlayerPrefs.SetFloat(MasterPrefKey, value);
                    break;
                case AudioChannel.SFX:
                    PlayerPrefs.SetFloat(SfxPrefKey, value);
                    break;
                case AudioChannel.Ambient:
                    PlayerPrefs.SetFloat(AmbientPrefKey, value);
                    break;
            }
            PlayerPrefs.Save();
        }
    }
}
