using UnityEngine;

namespace MemoryLobby
{
    /// <summary>
    /// 1인칭 이동과 시점. CharacterController 기반.
    /// 던전별 업그레이드(이속, 점프)는 SpeedMultiplier, JumpMultiplier 로 적용한다.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class FirstPersonController : MonoBehaviour
    {
        [Header("참조")]
        [Tooltip("카메라가 붙어 있는 머리 위치")]
        [SerializeField] private Transform cameraPivot;

        [Header("이동")]
        [SerializeField, Range(1f, 10f)] private float walkSpeed = 4f;
        [SerializeField, Range(1f, 15f)] private float sprintSpeed = 6.5f;
        [SerializeField, Range(0.2f, 5f)] private float jumpHeight = 1.2f;
        [SerializeField] private float gravity = -20f;

        [Header("시점")]
        [Tooltip("마우스 감도 (이동량 1 픽셀당 회전 각도)")]
        [SerializeField, Range(0.01f, 1f)] private float mouseSensitivity = 0.12f;
        [SerializeField, Range(30f, 89f)] private float pitchLimit = 85f;

        private CharacterController controller;
        private float pitch;             // 위아래 각도 (음수 = 위)
        private float verticalVelocity;  // 중력 누적 속도

        public float SpeedMultiplier { get; set; } = 1f;
        public float JumpMultiplier { get; set; } = 1f;
        public Transform CameraPivot => cameraPivot;
        public float Pitch => pitch;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            GameInput.EnsureInit();
        }

        private void Start()
        {
            GameInput.RefreshCursor();
        }

        private void Update()
        {
            if (GameInput.GameplayBlocked)
            {
                ApplyGravityOnly();
                return;
            }
            HandleLook();
            HandleMove();
        }

        private void HandleLook()
        {
            Vector2 delta = GameInput.Look.ReadValue<Vector2>() * mouseSensitivity;
            transform.Rotate(0f, delta.x, 0f);
            pitch = Mathf.Clamp(pitch - delta.y, -pitchLimit, pitchLimit);
            cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        private void HandleMove()
        {
            Vector2 input = GameInput.Move.ReadValue<Vector2>();
            float speed = (GameInput.Sprint.IsPressed() ? sprintSpeed : walkSpeed) * SpeedMultiplier;

            Vector3 move = transform.right * input.x + transform.forward * input.y;
            if (move.sqrMagnitude > 1f) move.Normalize();

            if (controller.isGrounded)
            {
                if (verticalVelocity < 0f) verticalVelocity = -2f; // 바닥에 붙여 두기
                if (GameInput.Jump.WasPressedThisFrame())
                    verticalVelocity = Mathf.Sqrt(jumpHeight * JumpMultiplier * -2f * gravity);
            }
            verticalVelocity += gravity * Time.deltaTime;

            Vector3 velocity = move * speed;
            velocity.y = verticalVelocity;
            controller.Move(velocity * Time.deltaTime);
        }

        private void ApplyGravityOnly()
        {
            if (!controller.enabled) return;
            if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
            verticalVelocity += gravity * Time.deltaTime;
            controller.Move(new Vector3(0f, verticalVelocity, 0f) * Time.deltaTime);
        }

        /// <summary>순간 이동. CharacterController 는 잠깐 꺼야 위치가 바뀐다.</summary>
        public void Teleport(Vector3 position, float yaw)
        {
            if (controller == null) controller = GetComponent<CharacterController>();
            controller.enabled = false;
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            controller.enabled = true;
            verticalVelocity = 0f;
        }

        public void SetPitch(float value)
        {
            pitch = Mathf.Clamp(value, -89f, 89f);
            cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

#if UNITY_EDITOR
        public void EditorSetup(Transform pivot) => cameraPivot = pivot;
#endif
    }
}
