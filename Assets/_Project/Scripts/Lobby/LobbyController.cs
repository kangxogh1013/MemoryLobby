using UnityEngine;

namespace MemoryLobby
{
    /// <summary>
    /// 로비 시작 처리. 첫 방문이면 오프닝, 아니면 로비 시작 위치에 플레이어를 둔다.
    /// </summary>
    public class LobbyController : MonoBehaviour
    {
        [Header("참조")]
        [SerializeField] private FirstPersonController player;
        [Tooltip("던전에서 돌아왔을 때 서는 위치")]
        [SerializeField] private Transform returnSpawn;
        [SerializeField] private OpeningSequence opening;

        private void Start()
        {
            GameSaveData data = GameSession.Data;

            if (!data.openingSeen && opening != null)
            {
                opening.Play();
            }
            else
            {
                if (opening != null) opening.SkipToEnd();
                if (returnSpawn != null) player.Teleport(returnSpawn.position, returnSpawn.eulerAngles.y);
            }

            GameEvents.RaiseStatus($"반출한 유물 {GameSession.CarriedCount} / 5");

            if (!string.IsNullOrEmpty(GameSession.PendingLobbyMessage))
            {
                GameEvents.RaiseToast(GameSession.PendingLobbyMessage);
                GameSession.PendingLobbyMessage = null;
            }
        }

        [ContextMenu("테스트 - 오프닝 다시 보기 상태로")]
        private void ResetOpening()
        {
            GameSession.Data.openingSeen = false;
            GameSession.Save();
            Debug.Log("[Lobby] 오프닝을 다시 볼 수 있게 했습니다. 플레이 모드를 다시 시작하세요.");
        }

        private void OnDrawGizmos()
        {
            if (returnSpawn == null) return;
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(returnSpawn.position + Vector3.up, 0.4f);
            Gizmos.DrawLine(returnSpawn.position + Vector3.up, returnSpawn.position + Vector3.up + returnSpawn.forward);
        }

#if UNITY_EDITOR
        public void EditorSetup(FirstPersonController p, Transform spawn, OpeningSequence seq)
        {
            player = p;
            returnSpawn = spawn;
            opening = seq;
        }
#endif
    }
}
