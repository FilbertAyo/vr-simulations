using UnityEngine;
using UnityEngine.InputSystem;

namespace VirtualLab
{
    /// <summary>
    /// Simulation camera: orbits the selected point of interest.
    /// Hold the right mouse button and drag to rotate, scroll to zoom.
    /// The camera never leaves the room.
    /// </summary>
    public class LabCameraController : MonoBehaviour
    {
        public Transform focus;
        public float distance = 0.45f;
        public float minDistance = 0.15f;
        public float maxDistance = 8f;
        public float yaw = 0f;
        public float pitch = 35f;
        [Tooltip("How far you may rotate left or right from the start view. 180 = all the way round.")]
        public float yawLimit = 180f;
        public float rotateSpeed = 0.25f;
        public float smooth = 6f;

        [Header("Keep the camera inside the room")]
        public bool clampToRoom = true;
        public Vector3 roomMin = new Vector3(-4.8f, 0.3f, -3.8f);
        public Vector3 roomMax = new Vector3(4.8f, 3.0f, 3.8f);

        float baseYaw;
        Vector3 focusPoint;
        float currentDistance, currentYaw, currentPitch;

        void Start()
        {
            baseYaw = yaw;
            focusPoint = focus != null ? focus.position : Vector3.zero;
            currentDistance = distance;
            currentYaw = yaw;
            currentPitch = pitch;
            Place(1f);
        }

        public void SetFocus(Transform target, float newDistance, float newPitch = 35f, float newYaw = 0f)
        {
            focus = target;
            distance = Mathf.Clamp(newDistance, minDistance, maxDistance);
            yaw = baseYaw = newYaw;
            pitch = newPitch;
        }

        void LateUpdate()
        {
            var mouse = Mouse.current;
            if (mouse != null)
            {
                if (mouse.rightButton.isPressed)
                {
                    Vector2 d = mouse.delta.ReadValue();
                    yaw += d.x * rotateSpeed;
                    if (yawLimit < 180f) yaw = Mathf.Clamp(yaw, baseYaw - yawLimit, baseYaw + yawLimit);
                    pitch = Mathf.Clamp(pitch - d.y * rotateSpeed, 2f, 85f);
                }

                float scroll = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(scroll) > 0.01f)
                    distance = Mathf.Clamp(distance * (scroll > 0 ? 0.9f : 1.1f), minDistance, maxDistance);
            }

            // unscaled time so the view stays smooth whatever the experiment speed
            float t = 1f - Mathf.Exp(-smooth * Time.unscaledDeltaTime);
            Place(t);
        }

        void Place(float t)
        {
            Vector3 target = focus != null ? focus.position : Vector3.zero;
            focusPoint = Vector3.Lerp(focusPoint, target, t);
            currentDistance = Mathf.Lerp(currentDistance, distance, t);
            currentYaw = Mathf.LerpAngle(currentYaw, yaw, t);
            currentPitch = Mathf.Lerp(currentPitch, pitch, t);

            Quaternion rot = Quaternion.Euler(currentPitch, currentYaw, 0f);
            Vector3 pos = focusPoint - rot * Vector3.forward * currentDistance;
            if (clampToRoom)
            {
                pos = new Vector3(
                    Mathf.Clamp(pos.x, roomMin.x, roomMax.x),
                    Mathf.Clamp(pos.y, roomMin.y, roomMax.y),
                    Mathf.Clamp(pos.z, roomMin.z, roomMax.z));
            }
            transform.position = pos;
            transform.rotation = Quaternion.LookRotation(focusPoint - pos, Vector3.up);
        }
    }
}
