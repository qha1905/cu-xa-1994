using UnityEngine;

namespace HorrorGame.Interaction
{
    /// <summary>
    /// Smoothly spins a ceiling fan rotor around local Y with realistic inertia when toggled on or off.
    /// </summary>
    public sealed class CeilingFanSpinner : MonoBehaviour
    {
        [SerializeField] private Transform rotorPivot;
        [SerializeField] private bool isRunning = true;
        [SerializeField] private float targetDegreesPerSecond = 150f;
        [SerializeField] private float acceleration = 90f;

        private float _currentSpeed;

        public bool IsRunning => isRunning;

        private void Awake()
        {
            if (rotorPivot == null)
            {
                rotorPivot = transform;
            }

            _currentSpeed = isRunning ? targetDegreesPerSecond : 0f;
        }

        private void Update()
        {
            float desiredSpeed = isRunning ? targetDegreesPerSecond : 0f;
            _currentSpeed = Mathf.MoveTowards(_currentSpeed, desiredSpeed, acceleration * Time.deltaTime);

            if (_currentSpeed > 0.01f && rotorPivot != null)
            {
                rotorPivot.Rotate(0f, _currentSpeed * Time.deltaTime, 0f, Space.Self);
            }
        }

        public void SetRunning(bool running)
        {
            isRunning = running;
        }

        public void Toggle()
        {
            isRunning = !isRunning;
        }
    }
}
