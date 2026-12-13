using HorrorGame.Core;
using UnityEngine;

namespace HorrorGame.Horror
{
    /// <summary>
    /// URP fluorescent light adapter synchronizing Light intensity, Renderer Emissive color
    /// via MaterialPropertyBlock (zero material instancing), and 3D electrical buzz audio.
    /// </summary>
    public sealed class FlickeringLight : MonoBehaviour
    {
        [Header("Light & Emissive References")]
        [SerializeField] private Light targetLight;
        [SerializeField] private Renderer[] emissiveRenderers;
        [SerializeField] private string emissionColorProperty = "_EmissionColor";
        [SerializeField] private Color baseEmissionColor = new Color(0.85f, 0.95f, 1.0f, 1.0f);
        [SerializeField] private float maxLightIntensity = 3.0f;
        [SerializeField] private float maxEmissionIntensity = 2.0f;

        [Header("Flicker Configuration")]
        [SerializeField] private bool startsPowered = true;
        [SerializeField, Range(0f, 1f)] private float minIntensity = 0.15f;
        [SerializeField, Range(0f, 1f)] private float maxIntensity = 1.0f;
        [SerializeField, Min(0.01f)] private float minHoldDuration = 0.04f;
        [SerializeField, Min(0.01f)] private float maxHoldDuration = 0.35f;
        [SerializeField] private int randomSeed;

        [Header("3D Buzz Audio (Optional)")]
        [SerializeField] private AudioSource buzzAudioSource;
        [SerializeField, Range(0f, 1f)] private float buzzMaxVolume = 0.35f;

        [Header("Persistence")]
        [SerializeField] private bool persistPowerState = true;
        [SerializeField] private string saveUniqueId;

        private FlickerLogic _logic;
        private MaterialPropertyBlock _propertyBlock;
        private int _emissionColorId;
        private float _lastAppliedIntensity = -1f;
        private float _lastAppliedSfxChannel = -1f;

        public bool IsPowered => _logic != null ? _logic.IsPowered : startsPowered;
        public FlickerLogic Logic => _logic;

        private void Awake()
        {
            if (targetLight == null)
            {
                targetLight = GetComponentInChildren<Light>();
            }

            if (targetLight != null && maxLightIntensity <= 0f)
            {
                maxLightIntensity = targetLight.intensity;
            }

            _propertyBlock = new MaterialPropertyBlock();
            _emissionColorId = Shader.PropertyToID(
                string.IsNullOrWhiteSpace(emissionColorProperty) ? "_EmissionColor" : emissionColorProperty);

            string uniqueId = string.IsNullOrWhiteSpace(saveUniqueId) ? gameObject.name : saveUniqueId;
            int seed = randomSeed != 0 ? randomSeed : uniqueId.GetHashCode();

            _logic = new FlickerLogic(
                uniqueId,
                startsPowered,
                minIntensity,
                maxIntensity,
                minHoldDuration,
                maxHoldDuration,
                seed,
                onRestored: ForceApplyOutput);

            if (buzzAudioSource != null)
            {
                buzzAudioSource.loop = true;
                buzzAudioSource.spatialBlend = 1f;
                buzzAudioSource.playOnAwake = false;
            }

            if (persistPowerState && SaveManager.Instance != null)
            {
                SaveManager.Instance.Register(_logic);
            }
        }

        private void OnEnable()
        {
            ForceApplyOutput();
        }

        private void OnDisable()
        {
            if (buzzAudioSource != null && buzzAudioSource.isPlaying)
            {
                buzzAudioSource.Stop();
                buzzAudioSource.volume = 0f;
            }
        }

        private void OnDestroy()
        {
            if (persistPowerState && SaveManager.Instance != null && _logic != null)
            {
                SaveManager.Instance.Unregister(_logic);
            }
        }

        private void Update()
        {
            if (_logic == null)
            {
                return;
            }

            _logic.Tick(Time.deltaTime);
            ApplyOutputIfChanged();
        }

        /// <summary>
        /// Remote power toggle intended for FuseBoxPuzzle.OnPuzzleSolved and ScareTrigger UnityEvents.
        /// Safe to call even before Awake().
        /// </summary>
        public void SetPowerState(bool isPowered)
        {
            startsPowered = isPowered;
            if (_logic == null)
            {
                return;
            }

            _logic.SetPowerState(isPowered);
            ForceApplyOutput();
        }

        private void ForceApplyOutput()
        {
            _lastAppliedIntensity = -1f;
            _lastAppliedSfxChannel = -1f;
            ApplyOutputIfChanged();
        }

        private void ApplyOutputIfChanged()
        {
            if (_logic == null)
            {
                return;
            }

            float normalized = _logic.CurrentNormalizedIntensity;
            float sfxChannel = AudioManager.Instance != null
                ? AudioManager.Instance.VolumeSettings.GetEffectiveVolume(AudioChannel.SFX)
                : 1f;

            if (Mathf.Abs(normalized - _lastAppliedIntensity) < 0.0005f &&
                Mathf.Abs(sfxChannel - _lastAppliedSfxChannel) < 0.0005f)
            {
                return;
            }

            _lastAppliedIntensity = normalized;
            _lastAppliedSfxChannel = sfxChannel;

            bool isLit = _logic.IsPowered && normalized > 0.001f;

            if (targetLight != null)
            {
                targetLight.enabled = isLit;
                targetLight.intensity = maxLightIntensity * normalized;
            }

            if (emissiveRenderers != null && _propertyBlock != null)
            {
                Color emission = isLit
                    ? baseEmissionColor * (maxEmissionIntensity * normalized)
                    : Color.black;

                for (int i = 0; i < emissiveRenderers.Length; i++)
                {
                    Renderer rend = emissiveRenderers[i];
                    if (rend == null)
                    {
                        continue;
                    }

                    rend.GetPropertyBlock(_propertyBlock);
                    _propertyBlock.SetColor(_emissionColorId, emission);
                    rend.SetPropertyBlock(_propertyBlock);
                }
            }

            ApplyBuzzAudio(isLit && isActiveAndEnabled, normalized, sfxChannel);
        }

        private void ApplyBuzzAudio(bool shouldPlayBuzz, float normalizedIntensity, float sfxChannel)
        {
            if (buzzAudioSource == null)
            {
                return;
            }

            if (!shouldPlayBuzz)
            {
                if (buzzAudioSource.isPlaying)
                {
                    buzzAudioSource.Stop();
                }
                buzzAudioSource.volume = 0f;
                return;
            }

            buzzAudioSource.volume = sfxChannel * buzzMaxVolume * normalizedIntensity;
            if (!buzzAudioSource.isPlaying && buzzAudioSource.clip != null)
            {
                buzzAudioSource.Play();
            }
        }
    }
}
