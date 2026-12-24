using GanimiKava.Content;
using GanimiKava.Gameplay;
using Unity.Cinemachine;
using UnityEngine;

namespace GanimiKava.Player
{
    /// <summary>Over-the-shoulder Cinemachine camera that follows a pivot turned by the look input.</summary>
    public sealed class HeroCamera : MonoBehaviour
    {
        private CameraTuning tuning;
        private PlayerInputState input;
        private HeroController hero;
        private float sensitivity, yaw, pitch = 10f, height;
        private CinemachineCamera lens;
        private Vector3 shake;

        public void Init(CameraTuning cameraTuning, PlayerInputState inputState, float userSensitivity, float startYaw)
        {
            tuning = cameraTuning;
            input = inputState;
            sensitivity = userSensitivity;
            yaw = startYaw;
            height = tuning.pivotHeight;
        }

        public void Follow(HeroController target)
        {
            hero = target;

            var main = Camera.main;
            if (main == null) main = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
            if (main.GetComponent<CinemachineBrain>() == null) main.gameObject.AddComponent<CinemachineBrain>();

            var virtualCamera = new GameObject("HeroCamera").AddComponent<CinemachineCamera>();
            lens = virtualCamera;
            virtualCamera.Follow = transform;
            virtualCamera.Lens.FieldOfView = tuning.fieldOfView;

            var follow = virtualCamera.gameObject.AddComponent<CinemachineThirdPersonFollow>();
            follow.CameraDistance = tuning.distance;
            follow.ShoulderOffset = new Vector3(tuning.shoulderOffset, 0f, 0f);
            follow.VerticalArmLength = tuning.armLength;
            follow.CameraSide = 1f;
            follow.Damping = Vector3.one * tuning.damping;

            var avoid = follow.AvoidObstacles;
            avoid.Enabled = true;
            avoid.CollisionFilter = Physics.DefaultRaycastLayers;
            avoid.IgnoreTag = "Player";
            avoid.CameraRadius = tuning.collisionRadius;
            follow.AvoidObstacles = avoid;

            Place();
        }

        public float Sensitivity { set => sensitivity = value; }

        public void SetView(bool active)
        {
            if (lens != null) lens.gameObject.SetActive(active);
        }

        /// <summary>A momentary change of zoom and position, for impact.</summary>
        public void Kick(float fieldOfView, Vector3 offset)
        {
            if (lens != null) lens.Lens.FieldOfView = tuning.fieldOfView + fieldOfView;
            shake = offset;
        }

        private void LateUpdate()
        {
            if (hero == null) return;
            yaw += input.LookX * tuning.yawDegreesPerPixel * sensitivity;
            pitch = Mathf.Clamp(pitch + input.LookY * tuning.pitchDegreesPerPixel * sensitivity, tuning.minPitch, tuning.maxPitch);
            var target = hero.Movement.Crouching ? tuning.crouchPivotHeight : tuning.pivotHeight;
            height = Mathf.MoveTowards(height, target, 3f * Time.deltaTime);
            Place();
        }

        private void Place()
        {
            transform.SetPositionAndRotation(hero.transform.position + Vector3.up * height + shake, Quaternion.Euler(pitch, yaw, 0f));
        }
    }
}
