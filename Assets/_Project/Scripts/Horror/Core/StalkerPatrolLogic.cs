using System;
using System.Collections.Generic;
using HorrorGame.Core;

namespace HorrorGame.Horror
{
    public readonly struct CoreVec3
    {
        public readonly float X;
        public readonly float Y;
        public readonly float Z;

        public CoreVec3(float x, float y, float z)
        {
            X = x;
            Y = y;
            Z = z;
        }

        public static float DistancePlanar(CoreVec3 a, CoreVec3 b)
        {
            float dx = a.X - b.X;
            float dz = a.Z - b.Z;
            return (float)Math.Sqrt(dx * dx + dz * dz);
        }
    }

    public struct StalkerSensorInput
    {
        public CoreVec3 PlayerPosition;
        public bool PlayerFlashlightOn;
        public bool PlayerSprinting;
        public bool PlayerHiding;
        public bool PlayerGasping;
        public bool HasLineOfSight;
        public float NearestSafeLampDistance;
        public float SafeLampRadius;
    }

    public readonly struct StalkerTickResult
    {
        public readonly CoreVec3 NextPosition;
        public readonly float MoveSpeed;
        public readonly bool CaughtPlayer;

        public StalkerTickResult(CoreVec3 nextPosition, float moveSpeed, bool caughtPlayer)
        {
            NextPosition = nextPosition;
            MoveSpeed = moveSpeed;
            CaughtPlayer = caughtPlayer;
        }
    }

    /// <summary>
    /// Pure C# FSM for the patrolling Stalker entity (Ông Bảy):
    /// Dormant -> Patrol -> Investigate -> Chase -> Cooldown.
    /// Reacts to flashlight, sprint noise, hiding + breath gasping, and safe oil lamps.
    /// </summary>
    public sealed class StalkerPatrolLogic : ISaveable
    {
        public const float BaseSightRange = 9.0f;
        public const float FlashlightSightRange = 14.5f;
        public const float SprintHearRange = 10.0f;
        public const float GaspHearRange = 12.0f;
        public const float CatchRange = 1.35f;

        public const float PatrolSpeed = 2.1f;
        public const float InvestigateSpeed = 2.8f;
        public const float ChaseSpeed = 4.1f;
        public const float FinalChaseSpeed = 4.7f;

        private readonly EventBus _eventBus;
        private readonly List<CoreVec3> _waypoints = new List<CoreVec3>();

        private int _waypointIndex;
        private CoreVec3 _investigateTarget;
        private float _stateTimer;
        private bool _sawPlayerEnterHiding;

        public string UniqueId { get; }
        public StalkerState State { get; private set; } = StalkerState.Dormant;
        public CoreVec3 CurrentPosition { get; private set; }
        public bool IsActivated { get; private set; }
        public bool IsFinalChase { get; private set; }
        public bool IsPacified { get; private set; }

        public StalkerPatrolLogic(string uniqueId, IReadOnlyList<CoreVec3> waypoints, EventBus eventBus = null)
        {
            UniqueId = string.IsNullOrWhiteSpace(uniqueId) ? "dt_stalker_ongbay" : uniqueId;
            _eventBus = eventBus;

            if (waypoints != null)
            {
                for (int i = 0; i < waypoints.Count; i++)
                {
                    _waypoints.Add(waypoints[i]);
                }
            }

            if (_waypoints.Count == 0)
            {
                _waypoints.Add(new CoreVec3(0f, 0f, 0f));
            }

            CurrentPosition = _waypoints[0];
        }

        public void ActivatePatrol()
        {
            if (IsPacified || IsActivated)
            {
                return;
            }

            IsActivated = true;
            SetState(StalkerState.Patrol);
        }

        public void TriggerFinalChase()
        {
            if (IsPacified)
            {
                return;
            }

            IsActivated = true;
            IsFinalChase = true;
            SetState(StalkerState.Patrol);
        }

        public void Pacify()
        {
            IsPacified = true;
            IsFinalChase = false;
            _sawPlayerEnterHiding = false;
            SetState(StalkerState.Dormant);
        }

        public void PlaceAtFarthestWaypoint(CoreVec3 playerPosition)
        {
            int bestIndex = 0;
            float bestDist = -1f;
            for (int i = 0; i < _waypoints.Count; i++)
            {
                float d = CoreVec3.DistancePlanar(_waypoints[i], playerPosition);
                if (d > bestDist)
                {
                    bestDist = d;
                    bestIndex = i;
                }
            }

            _waypointIndex = bestIndex;
            CurrentPosition = _waypoints[bestIndex];
        }

        public StalkerTickResult Tick(float deltaTime, in StalkerSensorInput sensor)
        {
            if (IsPacified || !IsActivated || State == StalkerState.Dormant || deltaTime <= 0f)
            {
                return new StalkerTickResult(CurrentPosition, 0f, false);
            }

            // Repel by Safe Oil Lamp unless in direct final-chase lunge
            if (sensor.SafeLampRadius > 0f && sensor.NearestSafeLampDistance <= sensor.SafeLampRadius
                && (!IsFinalChase || sensor.NearestSafeLampDistance > 2.0f)
                && State != StalkerState.Cooldown)
            {
                _stateTimer = 4.5f;
                AdvanceWaypoint();
                SetState(StalkerState.Cooldown);
            }

            float distToPlayer = CoreVec3.DistancePlanar(CurrentPosition, sensor.PlayerPosition);
            bool canDetect = EvaluateDetection(distToPlayer, sensor);

            if (State == StalkerState.Cooldown)
            {
                _stateTimer -= deltaTime;
                if (_stateTimer <= 0f)
                {
                    SetState(StalkerState.Patrol);
                }
                return new StalkerTickResult(CurrentPosition, 0f, false);
            }

            if (canDetect)
            {
                _investigateTarget = sensor.PlayerPosition;
                if (State != StalkerState.Chase)
                {
                    SetState(StalkerState.Chase);
                }

                if (distToPlayer <= CatchRange)
                {
                    _sawPlayerEnterHiding = false;
                    _stateTimer = 8.0f;
                    SetState(StalkerState.Cooldown);
                    PlaceAtFarthestWaypoint(sensor.PlayerPosition);
                    _eventBus?.Publish(new PlayerCaughtByStalkerEvent(UniqueId));
                    return new StalkerTickResult(CurrentPosition, 0f, true);
                }

                float speed = IsFinalChase ? FinalChaseSpeed : ChaseSpeed;
                CurrentPosition = MoveTowards(CurrentPosition, sensor.PlayerPosition, speed * deltaTime);
                return new StalkerTickResult(CurrentPosition, speed, false);
            }

            // Lost sight: investigate last known spot or noise
            if (State == StalkerState.Chase)
            {
                _stateTimer = 3.5f;
                SetState(StalkerState.Investigate);
            }
            else if (EvaluateHearing(distToPlayer, sensor) && State == StalkerState.Patrol)
            {
                _investigateTarget = sensor.PlayerPosition;
                _stateTimer = 4.0f;
                SetState(StalkerState.Investigate);
            }

            if (State == StalkerState.Investigate)
            {
                CurrentPosition = MoveTowards(CurrentPosition, _investigateTarget, InvestigateSpeed * deltaTime);
                float rem = CoreVec3.DistancePlanar(CurrentPosition, _investigateTarget);
                _stateTimer -= deltaTime;
                if (rem <= 0.45f || _stateTimer <= 0f)
                {
                    _sawPlayerEnterHiding = false;
                    SetState(StalkerState.Patrol);
                }
                return new StalkerTickResult(CurrentPosition, InvestigateSpeed, false);
            }

            // Patrol between waypoints
            CoreVec3 wp = _waypoints[_waypointIndex];
            CurrentPosition = MoveTowards(CurrentPosition, wp, PatrolSpeed * deltaTime);
            if (CoreVec3.DistancePlanar(CurrentPosition, wp) <= 0.45f)
            {
                AdvanceWaypoint();
            }

            return new StalkerTickResult(CurrentPosition, PatrolSpeed, false);
        }

        private bool EvaluateDetection(float distToPlayer, in StalkerSensorInput sensor)
        {
            if (!sensor.HasLineOfSight)
            {
                if (!sensor.PlayerHiding)
                {
                    _sawPlayerEnterHiding = false;
                }
                return false;
            }

            if (sensor.PlayerHiding)
            {
                if (sensor.PlayerFlashlightOn || sensor.PlayerGasping || _sawPlayerEnterHiding)
                {
                    float hideRange = sensor.PlayerFlashlightOn ? FlashlightSightRange : BaseSightRange;
                    return distToPlayer <= hideRange;
                }
                return false;
            }

            float sightRange = sensor.PlayerFlashlightOn ? FlashlightSightRange : BaseSightRange;
            if (IsFinalChase)
            {
                sightRange += 3.0f;
            }

            bool seen = distToPlayer <= sightRange;
            if (seen)
            {
                _sawPlayerEnterHiding = true;
            }
            else
            {
                _sawPlayerEnterHiding = false;
            }

            return seen;
        }

        private static bool EvaluateHearing(float distToPlayer, in StalkerSensorInput sensor)
        {
            if (sensor.PlayerGasping && distToPlayer <= GaspHearRange)
            {
                return true;
            }

            if (!sensor.PlayerHiding && sensor.PlayerSprinting && distToPlayer <= SprintHearRange)
            {
                return true;
            }

            return false;
        }

        private void AdvanceWaypoint()
        {
            _waypointIndex = (_waypointIndex + 1) % _waypoints.Count;
        }

        private void SetState(StalkerState next)
        {
            if (State == next)
            {
                return;
            }

            StalkerState prev = State;
            State = next;
            _eventBus?.Publish(new StalkerStateChangedEvent(prev, next));
        }

        private static CoreVec3 MoveTowards(CoreVec3 current, CoreVec3 target, float maxDelta)
        {
            float dx = target.X - current.X;
            float dz = target.Z - current.Z;
            float dist = (float)Math.Sqrt(dx * dx + dz * dz);
            if (dist <= maxDelta || dist <= 0.0001f)
            {
                return new CoreVec3(target.X, current.Y, target.Z);
            }

            float scale = maxDelta / dist;
            return new CoreVec3(current.X + dx * scale, current.Y, current.Z + dz * scale);
        }

        public string CaptureStateJson()
        {
            return SimpleJson.Serialize(new Dictionary<string, object>
            {
                ["isActivated"] = IsActivated,
                ["isFinalChase"] = IsFinalChase,
                ["isPacified"] = IsPacified
            });
        }

        public void RestoreStateJson(string stateJson)
        {
            Dictionary<string, object> dict = SimpleJson.DeserializeObject(stateJson);
            if (dict == null)
            {
                return;
            }

            IsActivated = SimpleJson.GetBool(dict, "isActivated", IsActivated);
            IsFinalChase = SimpleJson.GetBool(dict, "isFinalChase", IsFinalChase);
            IsPacified = SimpleJson.GetBool(dict, "isPacified", IsPacified);
            _sawPlayerEnterHiding = false;

            if (IsPacified || !IsActivated)
            {
                State = StalkerState.Dormant;
            }
            else
            {
                State = StalkerState.Patrol;
            }
        }
    }
}
