using UnityEngine;

namespace MemoryLobby
{
    /// <summary>
    /// 카메라 정면으로 레이를 쏴서 IInteractable 을 찾고 E 키로 상호작용한다.
    /// 같은 콜라이더를 계속 보고 있으면 GetComponent 를 다시 하지 않는다.
    /// </summary>
    public class PlayerInteractor : MonoBehaviour
    {
        [SerializeField] private Camera viewCamera;
        [SerializeField, Range(1f, 8f)] private float range = 3.2f;
        [SerializeField] private LayerMask mask = ~0;

        private Collider lastCollider;
        private IInteractable current;
        private string lastPrompt;

        public FirstPersonController Controller { get; private set; }

        private void Awake()
        {
            Controller = GetComponent<FirstPersonController>();
            GameInput.EnsureInit();
        }

        private void Update()
        {
            if (GameInput.GameplayBlocked)
            {
                SetPrompt(null);
                return;
            }

            FindTarget();

            // 파괴된 오브젝트 정리 (인터페이스는 Unity null 비교가 안 되므로 직접 확인)
            if (current is MonoBehaviour mb && mb == null) current = null;

            bool usable = current != null && current.CanInteract;
            // 잠긴 벽 문은 열 수 없어도 "누적 대미지가 필요하다" 같은 안내를 보여 준다
            bool hint = !usable && current is RisingDoor;
            SetPrompt(usable || hint ? current.Prompt : null);

            // UI 를 닫은 E 가 같은 프레임에 다시 상호작용을 일으키지 않게 한다
            if (usable && !GameInput.JustUnblocked && GameInput.Interact.WasPressedThisFrame())
                current.Interact(this);
        }

        private void FindTarget()
        {
            Transform cam = viewCamera.transform;
            if (Physics.Raycast(cam.position, cam.forward, out RaycastHit hit, range, mask, QueryTriggerInteraction.Collide))
            {
                if (hit.collider != lastCollider)
                {
                    lastCollider = hit.collider;
                    current = hit.collider.GetComponentInParent<IInteractable>();
                }
            }
            else
            {
                lastCollider = null;
                current = null;
            }
        }

        private void SetPrompt(string prompt)
        {
            if (prompt == lastPrompt) return;
            lastPrompt = prompt;
            GameEvents.RaisePrompt(prompt);
        }

        /// <summary>오브젝트 상태가 바뀌어 다시 찾아야 할 때 (예: 줍고 사라짐)</summary>
        public void ForgetTarget()
        {
            lastCollider = null;
            current = null;
        }

        private void OnDrawGizmosSelected()
        {
            if (viewCamera == null) return;
            Gizmos.color = Color.cyan;
            Transform cam = viewCamera.transform;
            Gizmos.DrawLine(cam.position, cam.position + cam.forward * range);
        }

#if UNITY_EDITOR
        public void EditorSetup(Camera cam) => viewCamera = cam;
#endif
    }
}
