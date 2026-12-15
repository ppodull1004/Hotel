using Hotel1.Flow;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Hotel1.Player
{
    /// <summary>
    /// First-person player controller using the Unity Input System and CharacterController.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class FirstPersonController : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField] private float moveSpeed = 4.5f;
        [SerializeField] private float gravity = -19.62f;

        [Header("Look")]
        [SerializeField] private Transform cameraPivot;
        [SerializeField] private float mouseSensitivity = 0.15f;
        [SerializeField] private bool invertY;
        [SerializeField] private float minPitch = -85f;
        [SerializeField] private float maxPitch = 85f;

        private CharacterController _controller;
        private float _verticalVelocity;
        private float _pitch;
        private bool _movementEnabled = true;
        private bool _isNotebookOpen;
        private int _suppressEscFrame = -1;

        public bool IsCursorLocked => Cursor.lockState == CursorLockMode.Locked;
        public bool IsMovementEnabled => _movementEnabled;
        public float MouseSensitivity => mouseSensitivity;
        public bool InvertY => invertY;

        public void SetLookSettings(float sensitivity, bool invertYAxis)
        {
            mouseSensitivity = Mathf.Clamp(sensitivity, 0.05f, 0.45f);
            invertY = invertYAxis;
        }

        public void SetMovementEnabled(bool enabled)
        {
            _movementEnabled = enabled;
        }

        public void SetNotebookOpen(bool isOpen)
        {
            _isNotebookOpen = isOpen;
            if (!isOpen)
            {
                _suppressEscFrame = Time.frameCount;
            }
        }

        public void TeleportTo(Vector3 worldPosition)
        {
            bool wasEnabled = _controller != null && _controller.enabled;
            if (_controller != null)
            {
                _controller.enabled = false;
            }

            transform.position = worldPosition;
            _verticalVelocity = 0f;
            Physics.SyncTransforms();

            if (_controller != null)
            {
                _controller.enabled = wasEnabled;
            }
        }

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            if (cameraPivot == null)
            {
                Camera childCam = GetComponentInChildren<Camera>();
                if (childCam != null)
                {
                    cameraPivot = childCam.transform;
                }
            }
        }

        private void Start()
        {
            if (cameraPivot != null)
            {
                float initialX = cameraPivot.localEulerAngles.x;
                if (initialX > 180f)
                {
                    initialX -= 360f;
                }
                _pitch = Mathf.Clamp(initialX, minPitch, maxPitch);
                cameraPivot.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
            }

            if (Application.isFocused && !GameFlowController.IsGameplayBlocked)
            {
                SetCursorLocked(true);
            }
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!_isNotebookOpen && !GameFlowController.IsGameplayBlocked)
            {
                if (!hasFocus)
                {
                    SetCursorLocked(false);
                }
                else if (GameFlowController.HasActiveInstance)
                {
                    SetCursorLocked(true);
                }
            }
        }

        private void Update()
        {
            if (_isNotebookOpen || GameFlowController.IsGameplayBlocked)
            {
                if (Time.timeScale > 0f)
                {
                    HandleMovement(readInput: false);
                }
                return;
            }

            HandleCursorState();

            if (IsCursorLocked && Application.isFocused)
            {
                HandleLook();
                HandleMovement(readInput: _movementEnabled);
            }
            else
            {
                HandleMovement(readInput: false);
            }
        }

        private void HandleCursorState()
        {
            Keyboard keyboard = Keyboard.current;
            Mouse mouse = Mouse.current;

            if (!GameFlowController.HasActiveInstance &&
                keyboard != null && keyboard.escapeKey.wasPressedThisFrame && Time.frameCount != _suppressEscFrame)
            {
                SetCursorLocked(false);
                return;
            }

            if (!IsCursorLocked && Application.isFocused && mouse != null && mouse.leftButton.wasPressedThisFrame)
            {
                SetCursorLocked(true);
            }
        }

        private void HandleLook()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null)
            {
                return;
            }

            Vector2 lookDelta = mouse.delta.ReadValue() * mouseSensitivity;

            transform.Rotate(Vector3.up * lookDelta.x, Space.Self);

            if (cameraPivot != null)
            {
                float verticalDelta = invertY ? -lookDelta.y : lookDelta.y;
                _pitch = Mathf.Clamp(_pitch - verticalDelta, minPitch, maxPitch);
                cameraPivot.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
            }
        }

        private void HandleMovement(bool readInput)
        {
            Vector3 horizontalMove = Vector3.zero;

            if (readInput && Keyboard.current != null)
            {
                Keyboard kb = Keyboard.current;
                float x = (kb.dKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed ? 1f : 0f);
                float z = (kb.wKey.isPressed ? 1f : 0f) - (kb.sKey.isPressed ? 1f : 0f);

                Vector2 input = new Vector2(x, z);
                if (input.sqrMagnitude > 1f)
                {
                    input.Normalize();
                }

                horizontalMove = (transform.right * input.x + transform.forward * input.y) * moveSpeed;
            }

            if (_controller.isGrounded && _verticalVelocity < 0f)
            {
                _verticalVelocity = -2f;
            }
            else
            {
                _verticalVelocity += gravity * Time.deltaTime;
            }

            Vector3 velocity = horizontalMove + Vector3.up * _verticalVelocity;
            _controller.Move(velocity * Time.deltaTime);
        }

        private static void SetCursorLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
