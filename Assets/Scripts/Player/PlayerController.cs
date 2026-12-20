using Sentinel.Core;
using UnityEngine;

namespace Sentinel.Player
{
    /// <summary>First-person movement + mouse look. Sprinting makes noise that enemies can hear.</summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        public Transform cameraPivot;

        [Header("Movement")]
        [SerializeField] private float walkSpeed = 5f;
        [SerializeField] private float sprintSpeed = 8f;
        [SerializeField] private float jumpHeight = 1.1f;
        [SerializeField] private float gravity = -20f;

        [Header("Look")]
        [SerializeField] private float mouseSensitivity = 2f;
        [SerializeField] private float maxPitch = 85f;

        [Header("Noise (AI hearing)")]
        [SerializeField] private float sprintNoiseRadius = 12f;
        [SerializeField] private float noiseInterval = 0.45f;

        private CharacterController controller;
        private float pitch;
        private float verticalVelocity;
        private float noiseTimer;

        public bool InputEnabled { get; private set; } = true;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
        }

        private void Start()
        {
            SetCursorLocked(true);
        }

        public void SetInputEnabled(bool value)
        {
            InputEnabled = value;
        }

        private void Update()
        {
            if (!InputEnabled) return;

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                SetCursorLocked(Cursor.lockState != CursorLockMode.Locked);
            }
            else if (Cursor.lockState != CursorLockMode.Locked && Input.GetMouseButtonDown(0))
            {
                SetCursorLocked(true);
            }

            if (Cursor.lockState != CursorLockMode.Locked) return;

            Look();
            Move();
        }

        private void Look()
        {
            float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity;
            float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity;

            transform.Rotate(0f, mouseX, 0f);
            pitch = Mathf.Clamp(pitch - mouseY, -maxPitch, maxPitch);
            cameraPivot.localEulerAngles = new Vector3(pitch, 0f, 0f);
        }

        private void Move()
        {
            Vector3 input = new Vector3(Input.GetAxisRaw("Horizontal"), 0f, Input.GetAxisRaw("Vertical"));
            input = Vector3.ClampMagnitude(input, 1f);

            bool moving = input.sqrMagnitude > 0.01f;
            bool sprinting = moving && Input.GetKey(KeyCode.LeftShift) && input.z > 0f;
            float speed = sprinting ? sprintSpeed : walkSpeed;

            Vector3 horizontal = transform.TransformDirection(input) * speed;

            if (controller.isGrounded && verticalVelocity < 0f)
            {
                verticalVelocity = -2f; // small downward force keeps the controller grounded
            }

            if (controller.isGrounded && Input.GetButtonDown("Jump"))
            {
                verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
            }

            verticalVelocity += gravity * Time.deltaTime;

            controller.Move((horizontal + Vector3.up * verticalVelocity) * Time.deltaTime);

            // Sprinting is loud: enemies within the radius will investigate.
            if (sprinting && controller.isGrounded)
            {
                noiseTimer -= Time.deltaTime;
                if (noiseTimer <= 0f)
                {
                    NoiseSystem.Emit(transform.position, sprintNoiseRadius);
                    noiseTimer = noiseInterval;
                }
            }
        }

        private static void SetCursorLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
