using System.Collections;
using HorrorGame.Core;
using UnityEngine;

namespace HorrorGame.Horror
{
    /// <summary>
    /// Zone trigger that smoothly transitions RenderSettings fog (color + density) and crossfades
    /// ambient audio via AudioManager when the player crosses between indoor apartment zones and
    /// the humid Mekong Delta outdoor courtyard/canal dock.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public sealed class ZoneAtmosphereTrigger : MonoBehaviour
    {
        [Header("Zone Fog Settings")]
        [SerializeField] private Color targetFogColor = new Color(0.018f, 0.028f, 0.036f, 1f);
        [SerializeField] private float targetFogDensity = 0.085f;
        [SerializeField] private float fogTransitionDuration = 1.6f;

        [Header("Zone Ambient Audio")]
        [SerializeField] private AudioClip zoneAmbientClip;
        [SerializeField] private float ambientCrossfadeDuration = 1.8f;

        private static Coroutine s_activeFogCoroutine;
        private static MonoBehaviour s_activeFogHost;

        private void Reset()
        {
            BoxCollider bc = GetComponent<BoxCollider>();
            if (bc != null)
            {
                bc.isTrigger = true;
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other == null || !other.CompareTag("Player"))
            {
                return;
            }

            if (s_activeFogCoroutine != null && s_activeFogHost != null)
            {
                s_activeFogHost.StopCoroutine(s_activeFogCoroutine);
            }

            s_activeFogHost = this;
            s_activeFogCoroutine = StartCoroutine(TransitionFogRoutine());

            if (zoneAmbientClip != null && AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayAmbient(zoneAmbientClip, ambientCrossfadeDuration);
            }
        }

        private IEnumerator TransitionFogRoutine()
        {
            RenderSettings.fog = true;
            Color startColor = RenderSettings.fogColor;
            float startDensity = RenderSettings.fogDensity;
            float dur = Mathf.Max(0.05f, fogTransitionDuration);
            float elapsed = 0f;

            while (elapsed < dur)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / dur));
                RenderSettings.fogColor = Color.Lerp(startColor, targetFogColor, t);
                RenderSettings.fogDensity = Mathf.Lerp(startDensity, targetFogDensity, t);
                yield return null;
            }

            RenderSettings.fogColor = targetFogColor;
            RenderSettings.fogDensity = targetFogDensity;
            s_activeFogCoroutine = null;
        }
    }
}
