using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Adilisha.Lab
{
    /// <summary>
    /// Keyboard-only lab explorer. WASD walks and turns; E uses the nearest
    /// station. No mouse look — the cursor stays free for UI later.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class LabPlayer : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float moveSpeed = 4f;
        [SerializeField, Min(0f)] private float turnSpeed = 120f;
        [SerializeField] private Transform cameraPivot;
        [SerializeField, Min(0f)] private float interactDistance = 2.5f;

        private CharacterController _controller;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void Update()
        {
            HandleMove();
            HandleInteract();
        }

        private void HandleMove()
        {
            var input = ReadMove();
            transform.Rotate(0f, input.x * turnSpeed * Time.deltaTime, 0f);
            _controller.SimpleMove(transform.forward * input.y * moveSpeed);
        }

        private void HandleInteract()
        {
            if (!ReadInteract()) return;

            Station nearest = null;
            var best = interactDistance;
            foreach (var station in FindObjectsByType<Station>(FindObjectsSortMode.None))
            {
                var distance = Vector3.Distance(transform.position, station.transform.position);
                if (distance >= best) continue;
                best = distance;
                nearest = station;
            }

            nearest?.Activate();
        }

        private static Vector2 ReadMove()
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current == null) return Vector2.zero;
            return new Vector2(
                (Keyboard.current.dKey.isPressed ? 1f : 0f) - (Keyboard.current.aKey.isPressed ? 1f : 0f),
                (Keyboard.current.wKey.isPressed ? 1f : 0f) - (Keyboard.current.sKey.isPressed ? 1f : 0f));
#else
            return new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
#endif
        }

        private static bool ReadInteract()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.E);
#endif
        }
    }
}
