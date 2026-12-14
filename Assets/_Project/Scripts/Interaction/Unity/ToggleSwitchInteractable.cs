using HorrorGame.Core;
using HorrorGame.Player;
using UnityEngine;

namespace HorrorGame.Interaction
{
    /// <summary>
    /// Interactive 1994 wall switch that toggles a ceiling fan and/or light with tactile rocker tilt and click SFX.
    /// </summary>
    public sealed class ToggleSwitchInteractable : MonoBehaviour, IInteractable
    {
        [Header("Targets")]
        [SerializeField] private CeilingFanSpinner targetFan;
        [SerializeField] private Light targetLight;
        [SerializeField] private Transform switchRocker;

        [Header("Prompts")]
        [SerializeField] private string turnOnPrompt = "[E] Bật công tắc";
        [SerializeField] private string turnOffPrompt = "[E] Tắt công tắc";

        [Header("Audio")]
        [SerializeField] private AudioClip clickSfx;

        [SerializeField] private bool isOn = true;

        private void Start()
        {
            ApplyVisualState();
        }

        public string GetInteractionPrompt()
        {
            return isOn ? turnOffPrompt : turnOnPrompt;
        }

        public void Interact(FirstPersonController player)
        {
            isOn = !isOn;

            if (targetFan != null)
            {
                targetFan.SetRunning(isOn);
            }

            if (targetLight != null)
            {
                targetLight.enabled = isOn;
            }

            ApplyVisualState();

            if (clickSfx != null && AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySfx3D(clickSfx, transform.position);
            }
        }

        private void ApplyVisualState()
        {
            if (switchRocker != null)
            {
                switchRocker.localRotation = Quaternion.Euler(isOn ? -16f : 16f, 0f, 0f);
            }
        }
    }
}
