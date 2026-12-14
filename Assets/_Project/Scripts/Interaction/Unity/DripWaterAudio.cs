using HorrorGame.Core;
using UnityEngine;

namespace HorrorGame.Interaction
{
    /// <summary>
    /// Periodically plays a 3D spatial water-drip clip for damp narrow alleys and kitchen sinks.
    /// </summary>
    public sealed class DripWaterAudio : MonoBehaviour
    {
        [SerializeField] private AudioClip dripClip;
        [SerializeField] private float minIntervalSeconds = 2.2f;
        [SerializeField] private float maxIntervalSeconds = 4.8f;

        private float _timer;

        private void OnEnable()
        {
            _timer = Random.Range(minIntervalSeconds, maxIntervalSeconds);
        }

        private void Update()
        {
            if (dripClip == null)
            {
                return;
            }

            _timer -= Time.deltaTime;
            if (_timer <= 0f)
            {
                if (AudioManager.Instance != null)
                {
                    AudioManager.Instance.PlaySfx3D(dripClip, transform.position);
                }

                _timer = Random.Range(minIntervalSeconds, maxIntervalSeconds);
            }
        }
    }
}
