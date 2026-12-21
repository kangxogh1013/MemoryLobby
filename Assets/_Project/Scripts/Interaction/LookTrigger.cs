using UnityEngine;
using UnityEngine.Events;

namespace MemoryLobby
{
    /// <summary>
    /// 플레이어가 대상을 가까이에서 바라보면 한 번만 반응한다 (떡밥용, 상호작용 키 불필요).
    /// 매 프레임 내적 계산만 하므로 가볍다.
    /// </summary>
    public class LookTrigger : MonoBehaviour
    {
        [SerializeField, Range(0.5f, 10f)] private float maxDistance = 3f;
        [Tooltip("1 에 가까울수록 정확히 바라봐야 반응")]
        [SerializeField, Range(0.8f, 1f)] private float lookPrecision = 0.97f;
        [Tooltip("바라봤을 때 표시할 독백 (비우면 이벤트만 실행)")]
        [SerializeField, TextArea(1, 3)] private string monologue;
        [SerializeField, Range(1f, 6f)] private float monologueSeconds = 2.5f;
        [SerializeField] private UnityEvent onLooked;

        private Transform viewer;
        private bool fired;

        /// <summary>코드에서 구독하는 반응 이벤트</summary>
        public event System.Action Looked;

        public bool Fired => fired;

        private void Start()
        {
            if (Camera.main != null) viewer = Camera.main.transform;
        }

        private void Update()
        {
            if (fired || viewer == null || GameInput.GameplayBlocked) return;

            Vector3 toTarget = transform.position - viewer.position;
            float sqrDist = toTarget.sqrMagnitude;
            if (sqrDist > maxDistance * maxDistance) return;

            float dot = Vector3.Dot(viewer.forward, toTarget / Mathf.Sqrt(sqrDist));
            if (dot < lookPrecision) return;

            fired = true;
            if (!string.IsNullOrEmpty(monologue)) GameEvents.RaiseSubtitle(monologue, monologueSeconds);
            onLooked?.Invoke();
            Looked?.Invoke();
        }

        /// <summary>이미 본 것으로 처리 (다시 반응하지 않음)</summary>
        public void MarkFired() => fired = true;

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.6f, 0f, 0.6f);
            Gizmos.DrawWireSphere(transform.position, maxDistance);
        }

#if UNITY_EDITOR
        public void EditorSetup(string line, float distance)
        {
            monologue = line;
            maxDistance = distance;
        }
#endif
    }
}
