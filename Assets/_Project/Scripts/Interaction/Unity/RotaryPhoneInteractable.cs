using System;
using System.Collections.Generic;
using HorrorGame.Core;
using HorrorGame.Player;
using UnityEngine;

namespace HorrorGame.Interaction
{
    [Serializable]
    public struct RotaryPhoneLineConfig
    {
        public string speaker;
        [TextArea] public string text;
        public float durationSeconds;
    }

    [Serializable]
    public struct RotaryPhoneCallConfig
    {
        public int callIndex;
        public AudioClip voiceClip;
        public RotaryPhoneLineConfig[] lines;
    }

    /// <summary>
    /// Thin Unity adapter for the 1994 rotary desk telephone.
    /// Rings in 3D until answered with [E], then plays sequential voice & subtitles.
    /// </summary>
    public sealed class RotaryPhoneInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private string saveUniqueId = "dt_phone";
        [SerializeField] private AudioClip ringLoopClip;
        [SerializeField] private AudioClip pickupClickClip;
        [SerializeField] private RotaryPhoneCallConfig[] calls;

        private RotaryPhoneLogic _logic;
        private AudioSource _ringSource;
        private RotaryPhoneState _lastSyncedState = RotaryPhoneState.Idle;

        public RotaryPhoneLogic Logic => _logic;

        private void Awake()
        {
            List<RotaryCallDefinition> defs = new List<RotaryCallDefinition>();
            if (calls != null)
            {
                for (int i = 0; i < calls.Length; i++)
                {
                    RotaryPhoneCallConfig cfg = calls[i];
                    List<RotaryCallLine> lines = new List<RotaryCallLine>();
                    if (cfg.lines != null)
                    {
                        for (int j = 0; j < cfg.lines.Length; j++)
                        {
                            lines.Add(new RotaryCallLine(cfg.lines[j].speaker, cfg.lines[j].text, cfg.lines[j].durationSeconds));
                        }
                    }

                    defs.Add(new RotaryCallDefinition(cfg.callIndex, lines));
                }
            }

            EventBus events = GameManager.Instance != null ? GameManager.Instance.Events : null;
            string uid = string.IsNullOrWhiteSpace(saveUniqueId) ? gameObject.name : saveUniqueId;
            _logic = new RotaryPhoneLogic(uid, defs, events);

            if (SaveManager.Instance != null)
            {
                SaveManager.Instance.Register(_logic);
            }

            _ringSource = gameObject.AddComponent<AudioSource>();
            _ringSource.spatialBlend = 1f;
            _ringSource.minDistance = 1.5f;
            _ringSource.maxDistance = 16f;
            _ringSource.loop = true;
            _ringSource.playOnAwake = false;
            _ringSource.clip = ringLoopClip;
        }

        private void OnDestroy()
        {
            if (SaveManager.Instance != null && _logic != null)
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
            if (_logic.State != _lastSyncedState)
            {
                SyncAudioState();
            }
        }

        public void TriggerCall(int callIndex)
        {
            if (_logic != null && _logic.TriggerCall(callIndex))
            {
                SyncAudioState();
            }
        }

        public string GetInteractionPrompt()
        {
            return _logic != null ? _logic.GetPrompt() : string.Empty;
        }

        public void Interact(FirstPersonController player)
        {
            if (_logic == null || _logic.State != RotaryPhoneState.Ringing)
            {
                return;
            }

            int answeredCallIndex = _logic.ActiveCallIndex;
            if (_logic.Answer())
            {
                SyncAudioState();
                if (AudioManager.Instance != null)
                {
                    if (pickupClickClip != null)
                    {
                        AudioManager.Instance.PlaySfx3D(pickupClickClip, transform.position);
                    }

                    AudioClip voiceClip = FindVoiceClip(answeredCallIndex);
                    if (voiceClip != null)
                    {
                        AudioManager.Instance.PlaySfx3D(voiceClip, transform.position);
                    }
                }
            }
        }

        private AudioClip FindVoiceClip(int callIndex)
        {
            if (calls == null)
            {
                return null;
            }

            for (int i = 0; i < calls.Length; i++)
            {
                if (calls[i].callIndex == callIndex)
                {
                    return calls[i].voiceClip;
                }
            }

            return null;
        }

        private void SyncAudioState()
        {
            _lastSyncedState = _logic.State;
            if (_ringSource == null)
            {
                return;
            }

            if (_lastSyncedState == RotaryPhoneState.Ringing && ringLoopClip != null)
            {
                if (!_ringSource.isPlaying)
                {
                    _ringSource.Play();
                }
            }
            else if (_ringSource.isPlaying)
            {
                _ringSource.Stop();
            }
        }
    }
}
