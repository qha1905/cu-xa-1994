using UnityEngine;

namespace HorrorGame.Interaction
{
    /// <summary>
    /// Gentle buoyancy bob and roll for a tethered Mekong Delta wooden sampan (xuồng ba lá).
    /// </summary>
    public sealed class BoatGentleRock : MonoBehaviour
    {
        [SerializeField] private float bobAmplitude = 0.035f;
        [SerializeField] private float bobFrequency = 0.9f;
        [SerializeField] private float rollAmplitudeDegrees = 2.4f;
        [SerializeField] private float pitchAmplitudeDegrees = 1.2f;

        private Vector3 _basePosition;
        private Quaternion _baseRotation;

        private void Awake()
        {
            _basePosition = transform.localPosition;
            _baseRotation = transform.localRotation;
        }

        private void Update()
        {
            float t = Time.time * bobFrequency;
            float yOffset = Mathf.Sin(t) * bobAmplitude;
            float roll = Mathf.Sin(t * 0.85f + 0.7f) * rollAmplitudeDegrees;
            float pitch = Mathf.Cos(t * 0.65f) * pitchAmplitudeDegrees;

            transform.localPosition = _basePosition + new Vector3(0f, yOffset, 0f);
            transform.localRotation = _baseRotation * Quaternion.Euler(pitch, 0f, roll);
        }
    }
}
