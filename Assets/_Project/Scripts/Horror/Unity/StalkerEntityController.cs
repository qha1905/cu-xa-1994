using System.Collections;
using System.Collections.Generic;
using HorrorGame.Core;
using HorrorGame.Interaction;
using HorrorGame.Player;
using UnityEngine;

namespace HorrorGame.Horror
{
    /// <summary>
    /// Thin Unity adapter for StalkerPatrolLogic (Ông Bảy patrolling entity):
    /// moves between waypoints, checks line-of-sight & player stealth/flashlight state,
    /// plays 3D cane taps, and performs a 1.2s scare + soft-respawn to nearest checkpoint when catching player.
    /// </summary>
    public sealed class StalkerEntityController : MonoBehaviour
    {
        [SerializeField] private string saveUniqueId = "dt_stalker_ongbay";
        [SerializeField] private Transform[] patrolWaypoints;
        [SerializeField] private GameObject visualRoot;
        [SerializeField] private AudioClip caneTapSfx;
        [SerializeField] private AudioClip catchScareSfx;
        [SerializeField] private LayerMask occlusionMask = ~0;

        private StalkerPatrolLogic _logic;
        private FirstPersonController _player;
        private EventBus _events;
        private float _caneStepTimer;
        private bool _handlingCatch;

        public StalkerPatrolLogic Logic => _logic;

        private void Awake()
        {
            List<CoreVec3> wps = new List<CoreVec3>();
            if (patrolWaypoints != null)
            {
                for (int i = 0; i < patrolWaypoints.Length; i++)
                {
                    if (patrolWaypoints[i] != null)
                    {
                        Vector3 p = patrolWaypoints[i].position;
                        wps.Add(new CoreVec3(p.x, p.y, p.z));
                    }
                }
            }

            _events = GameManager.Instance != null ? GameManager.Instance.Events : null;
            _logic = new StalkerPatrolLogic(
                string.IsNullOrWhiteSpace(saveUniqueId) ? gameObject.name : saveUniqueId,
                wps,
                _events);

            if (SaveManager.Instance != null)
            {
                SaveManager.Instance.Register(_logic);
            }

            if (_events != null)
            {
                _events.Subscribe<LoadCompletedEvent>(OnLoadCompleted);
            }

            if (visualRoot != null)
            {
                visualRoot.SetActive(false);
            }
        }

        private void OnDestroy()
        {
            if (_events != null)
            {
                _events.Unsubscribe<LoadCompletedEvent>(OnLoadCompleted);
            }

            if (SaveManager.Instance != null && _logic != null)
            {
                SaveManager.Instance.Unregister(_logic);
            }
        }

        private void Update()
        {
            if (_logic == null || _handlingCatch)
            {
                return;
            }

            if (_player == null)
            {
                _player = FindFirstObjectByType<FirstPersonController>();
            }

            bool visible = _logic.IsActivated && !_logic.IsPacified && _logic.State != StalkerState.Dormant;
            if (visualRoot != null && visualRoot.activeSelf != visible)
            {
                visualRoot.SetActive(visible);
            }

            if (!visible || _player == null)
            {
                return;
            }

            PlayerMode mode = GameManager.Instance != null ? GameManager.Instance.CurrentMode : PlayerMode.Exploring;
            if (mode == PlayerMode.Paused)
            {
                return;
            }

            StalkerSensorInput sensor = BuildSensorInput(mode);
            StalkerTickResult res = _logic.Tick(Time.deltaTime, in sensor);

            Vector3 nextPos = new Vector3(res.NextPosition.X, transform.position.y, res.NextPosition.Z);
            Vector3 moveDelta = nextPos - transform.position;
            moveDelta.y = 0f;
            if (moveDelta.sqrMagnitude > 0.0001f)
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(moveDelta.normalized), Time.deltaTime * 8f);
            }
            transform.position = nextPos;

            if (res.MoveSpeed > 0.1f && caneTapSfx != null && AudioManager.Instance != null)
            {
                _caneStepTimer -= Time.deltaTime;
                if (_caneStepTimer <= 0f)
                {
                    AudioManager.Instance.PlaySfx3D(caneTapSfx, transform.position, 0.7f);
                    _caneStepTimer = res.MoveSpeed > 3.5f ? 0.35f : 0.65f;
                }
            }

            if (res.CaughtPlayer)
            {
                StartCoroutine(HandleCatchRoutine());
            }
        }

        public void ActivatePatrol()
        {
            _logic?.ActivatePatrol();
            if (visualRoot != null)
            {
                visualRoot.SetActive(true);
            }

            _events?.Publish(new SubtitleRequestedEvent(
                "Hải",
                "Tiếng gậy gỗ gõ cộc cộc ngoài hành lang... Ông Bảy đang đi tuần! Tắt đèn pin [F] hoặc chui vào tủ trốn khi hắn lại gần!",
                5.5f,
                true));
        }

        public void TriggerFinalChase()
        {
            _logic?.TriggerFinalChase();
        }

        public void Pacify()
        {
            _logic?.Pacify();
            if (visualRoot != null)
            {
                visualRoot.SetActive(false);
            }
        }

        private StalkerSensorInput BuildSensorInput(PlayerMode mode)
        {
            Vector3 pPos = _player.transform.position;
            Vector3 eyeOrigin = transform.position + Vector3.up * 1.55f;
            Vector3 playerEye = pPos + Vector3.up * 1.45f;
            Vector3 dir = playerEye - eyeOrigin;
            float dist = dir.magnitude;
            bool los = true;
            if (dist > 0.2f && Physics.Raycast(eyeOrigin, dir.normalized, out RaycastHit hit, dist, occlusionMask, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.GetComponentInParent<FirstPersonController>() == null)
                {
                    los = false;
                }
            }

            float nearestLampDist = float.MaxValue;
            float lampRadius = 0f;
            for (int i = 0; i < SafeOilLampInteractable.ActiveLitLamps.Count; i++)
            {
                SafeOilLampInteractable lamp = SafeOilLampInteractable.ActiveLitLamps[i];
                if (lamp == null)
                {
                    continue;
                }

                float d = Vector3.Distance(transform.position, lamp.transform.position);
                if (d < nearestLampDist)
                {
                    nearestLampDist = d;
                    lampRadius = lamp.SafeRadius;
                }
            }

            bool flashlightOn = _player.FlashlightController != null
                && _player.FlashlightController.Model != null
                && _player.FlashlightController.Model.IsOn;

            bool gasping = _player.Breath != null && _player.Breath.IsGasping;

            return new StalkerSensorInput
            {
                PlayerPosition = new CoreVec3(pPos.x, pPos.y, pPos.z),
                PlayerFlashlightOn = flashlightOn,
                PlayerSprinting = _player.IsSprinting,
                PlayerHiding = mode == PlayerMode.Hiding,
                PlayerGasping = gasping,
                HasLineOfSight = los,
                NearestSafeLampDistance = nearestLampDist,
                SafeLampRadius = lampRadius
            };
        }

        private IEnumerator HandleCatchRoutine()
        {
            _handlingCatch = true;
            if (AudioManager.Instance != null && catchScareSfx != null)
            {
                AudioManager.Instance.PlaySfx2D(catchScareSfx, 1.0f);
            }

            _events?.Publish(new SubtitleRequestedEvent("Hải", "Không... Ông Bảy đang ở ngay sau lưng!", 2.2f, interrupt: true));

            yield return new WaitForSeconds(1.2f);

            if (GameManager.Instance != null)
            {
                GameManager.Instance.ResetToExploring();
            }

            if (_player != null)
            {
                Vector3 respawnPos = RespawnCheckpoint.HasActiveCheckpoint
                    ? RespawnCheckpoint.ActivePosition
                    : new Vector3(-2.0f, 1.0f, -0.5f);
                float respawnYaw = RespawnCheckpoint.HasActiveCheckpoint
                    ? RespawnCheckpoint.ActiveYaw
                    : 0f;

                _player.TeleportTo(respawnPos, respawnYaw);
            }

            transform.position = new Vector3(_logic.CurrentPosition.X, transform.position.y, _logic.CurrentPosition.Z);
            _handlingCatch = false;
        }

        private void OnLoadCompleted(LoadCompletedEvent evt)
        {
            if (_logic != null && _player != null && _logic.IsActivated && !_logic.IsPacified)
            {
                Vector3 p = _player.transform.position;
                _logic.PlaceAtFarthestWaypoint(new CoreVec3(p.x, p.y, p.z));
                transform.position = new Vector3(_logic.CurrentPosition.X, transform.position.y, _logic.CurrentPosition.Z);
            }
        }
    }
}
