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
        [Tooltip("잠금이 풀린 뒤 마우스 이동량을 버리는 프레임 수 (커서가 가운데로 돌아올 때 시점이 튀지 않게)")]
        [SerializeField, Range(0, 10)] private int lookSettleFrames = 3;
        [Tooltip("한 프레임에 받아들이는 최대 마우스 이동량 (픽셀)")]
        [SerializeField, Range(20f, 500f)] private float maxLookDelta = 120f;

        private CharacterController controller;
        private float pitch;             // 위아래 각도 (음수 = 위)
        private float verticalVelocity;  // 중력 누적 속도
        private int settleFrames;        // 남은 시점 무시 프레임
        private bool wasBlocked;

        public float SpeedMultiplier { get; set; } = 1f;
        public float JumpMultiplier { get; set; } = 1f;
        public Transform CameraPivot => cameraPivot;
        public float Pitch => pitch;
        public Vector3 Velocity => controller != null ? controller.velocity : Vector3.zero;
        public bool IsGrounded => controller != null && controller.isGrounded;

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
                wasBlocked = true;
                ApplyGravityOnly();
                return;
            }
            if (wasBlocked)
            {
                wasBlocked = false;
                settleFrames = lookSettleFrames;
            }
            HandleLook();
            HandleMove();
        }

        private void HandleLook()
        {
            Vector2 raw = GameInput.Look.ReadValue<Vector2>();
            if (settleFrames > 0)
            {
                settleFrames--;
                return;
            }
            raw = Vector2.ClampMagnitude(raw, maxLookDelta);
            Vector2 delta = raw * mouseSensitivity;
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
