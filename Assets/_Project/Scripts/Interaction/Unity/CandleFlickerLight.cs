using UnityEngine;

namespace HorrorGame.Interaction
{
    /// <summary>
    /// Organic warm flame flicker for altar candles and oil lamps (đèn dầu / nến thờ).
    /// </summary>
    public sealed class CandleFlickerLight : MonoBehaviour
    {
        [SerializeField] private Light targetLight;
        [SerializeField] private float baseIntensity = 2.2f;
        [SerializeField] private float intensityAmplitude = 0.45f;
        [SerializeField] private float flickerSpeed = 7.5f;
        [SerializeField] private float positionJitter = 0.015f;

        private Vector3 _initialLocalPos;
        private float _seed;

        private void Awake()
        {
            if (targetLight == null)
            {
                targetLight = GetComponent<Light>();
            }

            _initialLocalPos = transform.localPosition;
            _seed = (transform.position.x * 13.7f + transform.position.z * 7.3f) % 100f;
        }

        private void Update()
        {
            float t = Time.time * flickerSpeed + _seed;
            float noise = Mathf.PerlinNoise(t, _seed) * 2f - 1f;

            if (targetLight != null)
            {
                targetLight.intensity = Mathf.Max(0.1f, baseIntensity + noise * intensityAmplitude);
            }

            if (positionJitter > 0.0001f)
            {
                float ox = (Mathf.PerlinNoise(t * 1.3f, _seed + 5f) - 0.5f) * positionJitter;
                float oz = (Mathf.PerlinNoise(_seed + 11f, t * 1.1f) - 0.5f) * positionJitter;
                transform.localPosition = _initialLocalPos + new Vector3(ox, 0f, oz);
            }
        }
    }
}
