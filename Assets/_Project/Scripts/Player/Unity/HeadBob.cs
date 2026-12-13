using System;
using HorrorGame.Core;
using UnityEngine;

namespace HorrorGame.Player
{
    /// <summary>
    /// Thin Unity adapter applying HeadBobLogic delta camera offsets (safe alongside crouch height updates)
    /// and playing 3D footstep clips matching the detected FootstepSurface underneath the player.
    /// </summary>
    public sealed class HeadBob : MonoBehaviour
    {
        [Serializable]
        public struct FootstepSurfaceSoundSet
        {
            public FootstepSurface surface;
            public AudioClip[] clips;
        }

        [Header("References")]
        [SerializeField] private FirstPersonController playerController;
        [SerializeField] private Transform bobTarget;

        [Header("Bob Parameters")]
        [SerializeField] private float walkFrequency = 10.0f;
        [SerializeField] private float walkAmplitudeY = 0.045f;
        [SerializeField] private float walkAmplitudeX = 0.025f;
        [SerializeField] private float sprintFrequency = 14.5f;
        [SerializeField] private float sprintAmplitudeY = 0.075f;
        [SerializeField] private float sprintAmplitudeX = 0.04f;
        [SerializeField] private float crouchFrequency = 6.5f;
        [SerializeField] private float crouchAmplitudeY = 0.025f;
        [SerializeField] private float crouchAmplitudeX = 0.015f;
        [SerializeField] private float resetSpeed = 8.0f;

        [Header("Footstep Audio & Detection")]
        [SerializeField] private LayerMask groundMask = ~0;
        [SerializeField] private float groundRayDistance = 0.6f;
        [SerializeField] private AudioClip[] defaultFootstepClips;
        [SerializeField] private FootstepSurfaceSoundSet[] surfaceSoundSets;
        [SerializeField, Range(0f, 1f)] private float walkVolume = 0.75f;
        [SerializeField, Range(0f, 1f)] private float sprintVolume = 1.0f;
        [SerializeField, Range(0f, 1f)] private float crouchVolume = 0.45f;
        [SerializeField] private Vector2 pitchRange = new Vector2(0.92f, 1.08f);

        private HeadBobLogic _logic;
        private Vector3 _appliedOffset;
        private int _lastClipIndex = -1;

        private void Awake()
        {
            if (playerController == null)
            {
                playerController = GetComponentInParent<FirstPersonController>();
            }

            if (bobTarget == null)
            {
                bobTarget = playerController != null && playerController.PlayerCamera != null
                    ? playerController.PlayerCamera.transform
                    : transform;
            }

            var config = new HeadBobConfig
            {
                WalkFrequency = walkFrequency,
                WalkAmplitudeY = walkAmplitudeY,
                WalkAmplitudeX = walkAmplitudeX,
                SprintFrequency = sprintFrequency,
                SprintAmplitudeY = sprintAmplitudeY,
                SprintAmplitudeX = sprintAmplitudeX,
                CrouchFrequency = crouchFrequency,
                CrouchAmplitudeY = crouchAmplitudeY,
                CrouchAmplitudeX = crouchAmplitudeX,
                ResetSpeed = resetSpeed
            };

            EventBus events = GameManager.Instance != null ? GameManager.Instance.Events : null;
            _logic = new HeadBobLogic(config, events);
        }

        private void OnDisable()
        {
            ResetBobImmediate();
        }

        public void ResetBobImmediate()
        {
            if (bobTarget != null && _appliedOffset != Vector3.zero)
            {
                bobTarget.localPosition -= _appliedOffset;
                _appliedOffset = Vector3.zero;
            }
        }

        private void LateUpdate()
        {
            if (playerController == null || _logic == null || bobTarget == null)
            {
                return;
            }

            PlayerMode currentMode = GameManager.Instance != null
                ? GameManager.Instance.CurrentMode
                : PlayerMode.Exploring;

            // Yield camera control completely while a Puzzle (e.g. PadlockPuzzle) is animating camera focus.
            if (currentMode == PlayerMode.SolvingPuzzle)
            {
                ResetBobImmediate();
                return;
            }

            FootstepSurface surface = DetectSurfaceUnderPlayer();
            HeadBobStepResult step = _logic.Tick(
                Time.deltaTime,
                playerController.ActualPlanarSpeed,
                playerController.TargetMoveSpeed,
                playerController.IsGrounded,
                playerController.IsSprinting,
                playerController.IsCrouching,
                currentMode,
                surface);

            Vector3 nextOffset = new Vector3(step.HorizontalOffset, step.VerticalOffset, 0f);
            bobTarget.localPosition += nextOffset - _appliedOffset;
            _appliedOffset = nextOffset;

            if (step.StepTriggered)
            {
                PlayFootstepSound(step.Surface, playerController.IsSprinting, playerController.IsCrouching);
            }
        }

        private FootstepSurface DetectSurfaceUnderPlayer()
        {
            Vector3 origin = playerController.transform.position + Vector3.up * 0.25f;
            if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, groundRayDistance + 0.25f, groundMask, QueryTriggerInteraction.Ignore))
            {
                var marker = hit.collider.GetComponent<FootstepSurfaceMarker>();
                if (marker != null)
                {
                    return marker.Surface;
                }
            }

            return FootstepSurface.Default;
        }

        private void PlayFootstepSound(FootstepSurface surface, bool isSprinting, bool isCrouching)
        {
            if (AudioManager.Instance == null)
            {
                return;
            }

            AudioClip[] clips = FindClipsForSurface(surface);
            if (clips == null || clips.Length == 0)
            {
                return;
            }

            int index = PickClipIndex(clips.Length);
            AudioClip clip = clips[index];
            if (clip == null)
            {
                return;
            }

            float volume = isCrouching ? crouchVolume : (isSprinting ? sprintVolume : walkVolume);
            float pitch = UnityEngine.Random.Range(pitchRange.x, pitchRange.y);
            AudioManager.Instance.PlaySfx3D(clip, playerController.transform.position, volume, pitch);
        }

        private AudioClip[] FindClipsForSurface(FootstepSurface surface)
        {
            if (surfaceSoundSets != null)
            {
                for (int i = 0; i < surfaceSoundSets.Length; i++)
                {
                    if (surfaceSoundSets[i].surface == surface &&
                        surfaceSoundSets[i].clips != null &&
                        surfaceSoundSets[i].clips.Length > 0)
                    {
                        return surfaceSoundSets[i].clips;
                    }
                }
            }

            return defaultFootstepClips;
        }

        private int PickClipIndex(int length)
        {
            if (length <= 1)
            {
                _lastClipIndex = 0;
                return 0;
            }

            int index = UnityEngine.Random.Range(0, length);
            if (index == _lastClipIndex)
            {
                index = (index + 1) % length;
            }
            _lastClipIndex = index;
            return index;
        }
    }
}
