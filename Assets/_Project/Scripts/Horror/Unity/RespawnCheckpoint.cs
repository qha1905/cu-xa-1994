using HorrorGame.Player;
using UnityEngine;

namespace HorrorGame.Horror
{
    /// <summary>
    /// Trigger zone recording the latest safe respawn checkpoint for soft-respawn if caught by Stalker.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public sealed class RespawnCheckpoint : MonoBehaviour
    {
        [SerializeField] private Transform spawnPoint;

        public static bool HasActiveCheckpoint { get; private set; }
        public static Vector3 ActivePosition { get; private set; }
        public static float ActiveYaw { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            HasActiveCheckpoint = false;
            ActivePosition = Vector3.zero;
            ActiveYaw = 0f;
        }

        private void Awake()
        {
            BoxCollider bc = GetComponent<BoxCollider>();
            if (bc != null)
            {
                bc.isTrigger = true;
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other == null || other.GetComponentInParent<FirstPersonController>() == null)
            {
                return;
            }

            Transform target = spawnPoint != null ? spawnPoint : transform;
            HasActiveCheckpoint = true;
            ActivePosition = target.position;
            ActiveYaw = target.eulerAngles.y;
        }
    }
}
