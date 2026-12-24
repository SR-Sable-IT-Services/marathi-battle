using GanimiKava.Content;
using Unity.Cinemachine;
using UnityEngine;

namespace GanimiKava.Player
{
    /// <summary>The high view for scouting and planning, panned by dragging.</summary>
    public sealed class OverheadCamera : MonoBehaviour
    {
        private const float Limit = 60f;
        private CameraTuning tuning;
        private Vector3 focus;

        public void Init(CameraTuning cameraTuning)
        {
            tuning = cameraTuning;
            gameObject.AddComponent<CinemachineCamera>().Lens.FieldOfView = tuning.fieldOfView;
            Place();
        }

        public void Pan(Vector2 pixels)
        {
            focus.x = Mathf.Clamp(focus.x - pixels.x * tuning.panMetresPerPixel, -Limit, Limit);
            focus.z = Mathf.Clamp(focus.z + pixels.y * tuning.panMetresPerPixel, -Limit, Limit);
            Place();
        }

        private void Place()
        {
            var rotation = Quaternion.Euler(tuning.overheadPitch, 0f, 0f);
            var back = tuning.overheadHeight / Mathf.Sin(tuning.overheadPitch * Mathf.Deg2Rad);
            transform.SetPositionAndRotation(focus - rotation * Vector3.forward * back, rotation);
        }
    }
}
