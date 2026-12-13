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

        public bool IsPowered => _logic != null && _logic.IsPowered;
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
                onRestored: ApplyOutput);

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

            ApplyOutput();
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
            ApplyOutput();
        }

        /// <summary>
        /// Remote power toggle intended for FuseBoxPuzzle.OnPuzzleSolved and ScareTrigger UnityEvents.
        /// </summary>
        public void SetPowerState(bool isPowered)
        {
            if (_logic == null)
            {
                return;
            }

            _logic.SetPowerState(isPowered);
            ApplyOutput();
        }

        private void ApplyOutput()
        {
            if (_logic == null)
            {
                return;
            }

            float normalized = _logic.CurrentNormalizedIntensity;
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

            ApplyBuzzAudio(isLit, normalized);
        }

        private void ApplyBuzzAudio(bool isLit, float normalizedIntensity)
        {
            if (buzzAudioSource == null)
            {
                return;
            }

            if (!isLit)
            {
                if (buzzAudioSource.isPlaying)
                {
                    buzzAudioSource.Stop();
                }
                buzzAudioSource.volume = 0f;
                return;
            }

            float sfxChannel = AudioManager.Instance != null
                ? AudioManager.Instance.VolumeSettings.GetEffectiveVolume(AudioChannel.SFX)
                : 1f;

            buzzAudioSource.volume = sfxChannel * buzzMaxVolume * normalizedIntensity;
            if (!buzzAudioSource.isPlaying && buzzAudioSource.clip != null)
            {
                buzzAudioSource.Play();
            }
        }
    }
}
