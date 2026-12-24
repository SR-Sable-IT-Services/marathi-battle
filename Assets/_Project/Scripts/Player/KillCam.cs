using GanimiKava.Content;
using Unity.Cinemachine;
using UnityEngine;

namespace GanimiKava.Player
{
    /// <summary>A brief slow close-up of a fallen enemy.</summary>
    public sealed class KillCam : MonoBehaviour
    {
        private KillCamTuning tuning;
        private HeroCamera heroCamera;
        private CinemachineCamera lens;
        private float left, lastAt = float.NegativeInfinity;

        /// <summary>Game speed wanted by the close-up; 1 when none is showing.</summary>
        public float TimeScale => left > 0f ? tuning.slowScale : 1f;
        public float SinceLast => Time.unscaledTime - lastAt;

        public void Init(KillCamTuning killCam, HeroCamera camera, float fieldOfView)
        {
            tuning = killCam;
            heroCamera = camera;
            lens = new GameObject("KillCamera").AddComponent<CinemachineCamera>();
            lens.Lens.FieldOfView = fieldOfView;
            lens.gameObject.SetActive(false);
        }

        public void Show(Vector3 victim, Vector3 viewer)
        {
            var away = viewer - victim;
            away.y = 0f;
            var side = away.sqrMagnitude > 0.1f ? Vector3.Cross(Vector3.up, away.normalized) : Vector3.right;
            var position = victim + side * tuning.distance + Vector3.up * tuning.height;
            lens.transform.SetPositionAndRotation(position, Quaternion.LookRotation(victim + Vector3.up - position));

            left = tuning.seconds;
            lastAt = Time.unscaledTime;
            heroCamera.SetView(false);
            lens.gameObject.SetActive(true);
        }

        public void Stop()
        {
            if (left <= 0f) return;
            left = 0f;
            lens.gameObject.SetActive(false);
            heroCamera.SetView(true);
        }

        private void Update()
        {
            if (left <= 0f) return;
            if (left - Time.unscaledDeltaTime <= 0f) Stop();
            else left -= Time.unscaledDeltaTime;
        }
    }
}
