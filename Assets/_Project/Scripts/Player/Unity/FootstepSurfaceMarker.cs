using UnityEngine;

namespace HorrorGame.Player
{
    /// <summary>
    /// Attach to floor colliders to tag their FootstepSurface material for 3D footstep audio.
    /// </summary>
    public sealed class FootstepSurfaceMarker : MonoBehaviour
    {
        [SerializeField] private FootstepSurface surface = FootstepSurface.Default;

        public FootstepSurface Surface => surface;
    }
}
