using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace HorrorGame.Core
{
    /// <summary>
    /// Centralized audio manager with 3 volume channels (Master, SFX, Ambient),
    /// pooled 2D SFX playback (so overlapping pitches never interfere),
    /// pooled 3D spatial AudioSources, and click-free dual-source ambient crossfading.
    /// </summary>
    [DefaultExecutionOrder(-90)]
    public sealed class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        private static readonly string[] VolumePrefKeys =
        {
            "HorrorGame_Volume_Master",
            "HorrorGame_Volume_SFX",
            "HorrorGame_Volume_Ambient"
        };

        [Header("Lifecycle")]
        [SerializeField] private bool dontDestroyOnLoad = true;

        [Header("2D SFX Pool")]
        [SerializeField] private int sfx2DPoolSize = 4;

        [Header("3D Spatial SFX Pool")]
        [SerializeField] private int initial3DPoolSize = 12;
        [SerializeField] private int max3DPoolSize = 32;
        [SerializeField] private float default3DMinDistance = 1.5f;
        [SerializeField] private float default3DMaxDistance = 20f;

        [Header("Ambient")]
        [SerializeField] private AudioClip initialAmbientClip;
        [SerializeField] private float initialAmbientFadeSeconds = 1.5f;

        public AudioVolumeSettings VolumeSettings { get; private set; }

        private readonly List<AudioSource> _sfx2DPool = new List<AudioSource>();
        private int _next2DStealIndex;

        private readonly List<AudioSource> _spatialPool = new List<AudioSource>();
        private int _next3DStealIndex;

        private AudioSource _ambientSourceA;
        private AudioSource _ambientSourceB;
        private float _ambientAWeight;
        private float _ambientBWeight;
        private bool _usingAmbientA = true;
        private Coroutine _ambientFadeCoroutine;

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
            PlayerPrefs.SetFloat(VolumePrefKeys[(int)channel], VolumeSettings.GetVolume(channel));
            PlayerPrefs.Save();
            ApplyAmbientWeights();
        }

        public void PlaySfx2D(AudioClip clip, float volumeScale = 1f, float pitch = 1f)
        {
            if (clip == null)
            {
                return;
            }

            AudioSource source = Acquire2DSource();
            if (source == null)
            {
                return;
            }

            source.clip = clip;
            source.pitch = Mathf.Clamp(pitch, 0.25f, 3f);
            source.volume = VolumeSettings.GetEffectiveVolume(AudioChannel.SFX) * Mathf.Clamp01(volumeScale);
            source.Play();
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
            if (active != null && active.isPlaying && active.clip == clip && _ambientFadeCoroutine == null)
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
            int count2D = Mathf.Max(1, sfx2DPoolSize);
            for (int i = 0; i < count2D; i++)
            {
                _sfx2DPool.Add(CreateChildAudioSource("SFX_2D_" + i, spatialBlend: 0f, loop: false));
            }

            _ambientSourceA = CreateChildAudioSource("Ambient_A", spatialBlend: 0f, loop: true);
            _ambientSourceB = CreateChildAudioSource("Ambient_B", spatialBlend: 0f, loop: true);

            int count3D = Mathf.Max(1, initial3DPoolSize);
            for (int i = 0; i < count3D; i++)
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

        private AudioSource Acquire2DSource()
        {
            for (int i = 0; i < _sfx2DPool.Count; i++)
            {
                if (!_sfx2DPool[i].isPlaying)
                {
                    return _sfx2DPool[i];
                }
            }

            if (_sfx2DPool.Count == 0)
            {
                return null;
            }

            AudioSource stolen = _sfx2DPool[_next2DStealIndex % _sfx2DPool.Count];
            _next2DStealIndex = (_next2DStealIndex + 1) % _sfx2DPool.Count;
            stolen.Stop();
            return stolen;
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

            AudioSource stolen = _spatialPool[_next3DStealIndex % _spatialPool.Count];
            _next3DStealIndex = (_next3DStealIndex + 1) % _spatialPool.Count;
            stolen.Stop();
            return stolen;
        }

        private IEnumerator CrossfadeAmbientRoutine(AudioClip nextClip, float duration)
        {
            // Keep the louder currently-playing track as outgoing so interrupting a fade mid-way never jumps volume.
            bool outgoingIsA = _ambientAWeight >= _ambientBWeight;
            AudioSource outgoing = outgoingIsA ? _ambientSourceA : _ambientSourceB;
            AudioSource incoming = outgoingIsA ? _ambientSourceB : _ambientSourceA;
            float startOutgoingWeight = outgoingIsA ? _ambientAWeight : _ambientBWeight;

            _usingAmbientA = !outgoingIsA;

            incoming.clip = nextClip;
            incoming.volume = 0f;
            incoming.Play();

            if (duration <= 0.001f)
            {
                outgoing.Stop();
                SetAmbientWeights(outgoingIsA ? 0f : 1f, outgoingIsA ? 1f : 0f);
                _ambientFadeCoroutine = null;
                yield break;
            }

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float outWeight = startOutgoingWeight * (1f - t);
                float inWeight = t;
                SetAmbientWeights(outgoingIsA ? outWeight : inWeight, outgoingIsA ? inWeight : outWeight);
                yield return null;
            }

            outgoing.Stop();
            SetAmbientWeights(outgoingIsA ? 0f : 1f, outgoingIsA ? 1f : 0f);
            _ambientFadeCoroutine = null;
        }

        private IEnumerator FadeOutAmbientRoutine(float duration)
        {
            float startA = _ambientAWeight;
            float startB = _ambientBWeight;

            if (duration <= 0.001f || (startA <= 0.001f && startB <= 0.001f))
            {
                _ambientSourceA.Stop();
                _ambientSourceB.Stop();
                SetAmbientWeights(0f, 0f);
                _ambientFadeCoroutine = null;
                yield break;
            }

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = 1f - Mathf.Clamp01(elapsed / duration);
                SetAmbientWeights(startA * t, startB * t);
                yield return null;
            }

            _ambientSourceA.Stop();
            _ambientSourceB.Stop();
            SetAmbientWeights(0f, 0f);
            _ambientFadeCoroutine = null;
        }

        private void SetAmbientWeights(float weightA, float weightB)
        {
            _ambientAWeight = Mathf.Clamp01(weightA);
            _ambientBWeight = Mathf.Clamp01(weightB);
            ApplyAmbientWeights();
        }

        private void ApplyAmbientWeights()
        {
            float effectiveAmbient = VolumeSettings.GetEffectiveVolume(AudioChannel.Ambient);
            if (_ambientSourceA != null)
            {
                _ambientSourceA.volume = effectiveAmbient * _ambientAWeight;
            }
            if (_ambientSourceB != null)
            {
                _ambientSourceB.volume = effectiveAmbient * _ambientBWeight;
            }
        }

        private void LoadSavedVolumes()
        {
            VolumeSettings.SetVolume(AudioChannel.Master, PlayerPrefs.GetFloat(VolumePrefKeys[(int)AudioChannel.Master], 1f));
            VolumeSettings.SetVolume(AudioChannel.SFX, PlayerPrefs.GetFloat(VolumePrefKeys[(int)AudioChannel.SFX], 1f));
            VolumeSettings.SetVolume(AudioChannel.Ambient, PlayerPrefs.GetFloat(VolumePrefKeys[(int)AudioChannel.Ambient], 1f));
        }
    }
}
