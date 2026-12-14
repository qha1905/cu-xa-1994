using System.Collections.Generic;
using HorrorGame.Core;
using UnityEngine;

namespace HorrorGame.Interaction
{
    /// <summary>
    /// Vintage 1990s CRT television prop that can suddenly turn on with snow static, eerie cyan glow,
    /// and buzzing audio when triggered by a ScareTrigger. Persists its power state via ISaveable.
    /// </summary>
    public sealed class CrtTvScareProp : MonoBehaviour, ISaveable
    {
        [SerializeField] private string saveUniqueId;
        [SerializeField] private MeshRenderer screenRenderer;
        [SerializeField] private Light screenGlowLight;
        [SerializeField] private AudioSource staticAudioSource;
        [SerializeField] private Color offColor = new Color(0.05f, 0.06f, 0.06f, 1f);
        [SerializeField] private Color staticEmissionColor = new Color(0.55f, 0.78f, 0.82f, 1f);
        [SerializeField] private bool startsOn;

        private MaterialPropertyBlock _mpb;
        private bool _isOn;

        public string UniqueId => string.IsNullOrWhiteSpace(saveUniqueId) ? gameObject.name : saveUniqueId;
        public bool IsOn => _isOn;

        private void Awake()
        {
            _mpb = new MaterialPropertyBlock();
            _isOn = startsOn;
            ApplyState();

            if (SaveManager.Instance != null)
            {
                SaveManager.Instance.Register(this);
            }
        }

        private void OnDestroy()
        {
            if (SaveManager.Instance != null)
            {
                SaveManager.Instance.Unregister(this);
            }
        }

        private void Update()
        {
            if (!_isOn)
            {
                return;
            }

            float jitter = 0.8f + Mathf.PerlinNoise(Time.time * 28f, 1.7f) * 0.4f;
            if (screenGlowLight != null)
            {
                screenGlowLight.intensity = 1.6f * jitter;
            }

            if (screenRenderer != null)
            {
                screenRenderer.GetPropertyBlock(_mpb);
                _mpb.SetColor("_EmissionColor", staticEmissionColor * jitter);
                screenRenderer.SetPropertyBlock(_mpb);
            }
        }

        public void TriggerStaticOn()
        {
            SetPower(true);
        }

        public void TurnOff()
        {
            SetPower(false);
        }

        public void SetPower(bool on)
        {
            _isOn = on;
            ApplyState();
        }

        public string CaptureStateJson()
        {
            var dict = new Dictionary<string, object> { ["isOn"] = _isOn };
            return SimpleJson.Serialize(dict);
        }

        public void RestoreStateJson(string stateJson)
        {
            Dictionary<string, object> dict = SimpleJson.DeserializeObject(stateJson);
            if (dict == null)
            {
                return;
            }

            _isOn = SimpleJson.GetBool(dict, "isOn", _isOn);
            ApplyState();
        }

        private void ApplyState()
        {
            if (screenGlowLight != null)
            {
                screenGlowLight.enabled = _isOn;
            }

            if (staticAudioSource != null)
            {
                if (_isOn && !staticAudioSource.isPlaying)
                {
                    staticAudioSource.Play();
                }
                else if (!_isOn && staticAudioSource.isPlaying)
                {
                    staticAudioSource.Stop();
                }
            }

            if (screenRenderer != null)
            {
                if (_mpb == null)
                {
                    _mpb = new MaterialPropertyBlock();
                }

                screenRenderer.GetPropertyBlock(_mpb);
                _mpb.SetColor("_BaseColor", _isOn ? new Color(0.75f, 0.85f, 0.88f, 1f) : offColor);
                _mpb.SetColor("_EmissionColor", _isOn ? staticEmissionColor : Color.black);
                screenRenderer.SetPropertyBlock(_mpb);
            }
        }
    }
}
