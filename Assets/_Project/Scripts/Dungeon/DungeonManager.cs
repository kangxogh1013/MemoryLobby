using UnityEngine;

namespace MemoryLobby
{
    /// <summary>
    /// 던전 1~5 공통 관리자.
    /// 유물은 둘 중 하나만 들 수 있고, 클리어한 뒤 로비로 나갈 때 들고 있는 유물이 반출된다.
    /// 이미 반출한 던전에 다시 들어와 다른 유물을 들고 나가면 교체된다 (던전 6 입장 전까지).
    /// </summary>
    public class DungeonManager : MonoBehaviour
    {
        [Header("데이터")]
        [SerializeField] private DungeonData dungeon;

        [Header("참조")]
        [SerializeField] private FirstPersonController player;
        [SerializeField] private Transform spawnPoint;
        [Tooltip("이 던전의 유물 2개 (진실, 방해)")]
        [SerializeField] private ArtifactPickup[] pickups;
        [Tooltip("클리어 후 나타나는 출구")]
        [SerializeField] private GameObject exitPortal;

        private ArtifactPickup picked;  // 지금 들고 있는 유물

        public DungeonData Dungeon => dungeon;
        public int Number => dungeon != null ? dungeon.Number : 0;
        public bool IsCleared => GameSession.IsCleared(Number);
        public ArtifactData PickedArtifact => picked != null ? picked.Data : null;

        private void OnEnable() => GameEvents.LeaveDungeonRequested += Leave;
        private void OnDisable() => GameEvents.LeaveDungeonRequested -= Leave;

        private void Start()
        {
            if (spawnPoint != null) player.Teleport(spawnPoint.position, spawnPoint.eulerAngles.y);
            if (exitPortal != null) exitPortal.SetActive(IsCleared);

            // 이미 반출한 유물이 있으면 그 유물을 들고 있는 상태로 시작
            ArtifactData carried = GameSession.GetCarried(Number);
            if (carried != null && pickups != null)
            {
                foreach (ArtifactPickup p in pickups)
                {
                    if (p != null && p.Data == carried)
                    {
                        picked = p;
                        p.HideAsPicked();
                    }
                }
            }

            if (dungeon != null)
                GameEvents.RaiseSubtitle($"{dungeon.DisplayName} - {dungeon.GoalText}", 3f);
            RefreshStatus();
        }

        /// <summary>유물을 줍는다. 다른 유물을 들고 있었다면 그 유물은 제자리로 돌아간다.</summary>
        public void Pick(ArtifactPickup pickup)
        {
            if (pickup == null || pickup == picked) return;
            if (picked != null) picked.Restore();

            picked = pickup;
            pickup.HideAsPicked();

            ArtifactData a = pickup.Data;
            GameEvents.RaiseFlashback(a.Flashback, a.Type);
            GameEvents.RaiseToast($"{a.DisplayName} - {a.Description}");
            RefreshStatus();
        }

        /// <summary>던전 핵심 목표 달성 시 각 던전 게임 로직이 호출한다.</summary>
        [ContextMenu("테스트 - 던전 즉시 클리어")]
        public void ClearDungeon()
        {
            if (!IsCleared) GameSession.MarkCleared(Number);
            GameSession.Save();
            if (exitPortal != null) exitPortal.SetActive(true);
            RefreshStatus();

            string pickText = picked != null
                ? $"가져갈 유물: {picked.Data.DisplayName}"
                : "가져갈 유물: 없음\n(유물을 주운 뒤 출구로 나가면 함께 가져간다)";

            GameEvents.RaiseConfirm(
                $"기억 조각을 되찾았다.\n{pickText}\n\n로비로 돌아갈까요?",
                Leave,
                () => GameEvents.RaiseToast("출구가 열렸다. 준비되면 출구로 나가자."));
        }

        /// <summary>로비로 나간다. 클리어 상태면 들고 있는 유물을 반출한다.</summary>
        public void Leave()
        {
            GameSaveData data = GameSession.Data;
            string dungeonName = dungeon != null ? dungeon.DisplayName : "던전";
            string message;

            if (IsCleared && picked != null)
            {
                ArtifactData before = GameSession.GetCarried(Number);
                if (data.dungeon6Locked && before != picked.Data)
                {
                    message = $"{dungeonName}: 선택이 이미 확정되어 유물을 바꿀 수 없었다.";
                }
                else
                {
                    GameSession.SetCarried(Number, picked.Data);
                    message = before != null && before != picked.Data
                        ? $"{dungeonName}: 유물을 [{picked.Data.DisplayName}](으)로 바꿔 가지고 나왔다."
                        : $"{dungeonName}: 기억 조각과 [{picked.Data.DisplayName}]을 가지고 나왔다.";
                }
            }
            else if (IsCleared)
            {
                message = GameSession.GetCarried(Number) != null
                    ? $"{dungeonName}: 이전에 가져온 유물을 그대로 두었다."
                    : $"{dungeonName}: 기억 조각만 가지고 나왔다. 유물은 가져오지 않았다.";
            }
            else
            {
                message = $"{dungeonName}: 진행 상황은 던전에 남아 있다.";
            }

            GameSession.PendingLobbyMessage = message;
            GameSession.Save();
            SceneLoader.Load(SceneLoader.Lobby);
        }

        private void RefreshStatus()
        {
            if (dungeon == null) return;
            string pick = picked != null ? picked.Data.DisplayName : "없음";
            string state = IsCleared ? "복원됨" : "진행 중";
            GameEvents.RaiseStatus($"{dungeon.Number}. {dungeon.DisplayName} ({state})\n들고 있는 유물: {pick}");
        }

        private void OnDrawGizmos()
        {
            if (spawnPoint == null) return;
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(spawnPoint.position + Vector3.up, 0.4f);
            Gizmos.DrawLine(spawnPoint.position + Vector3.up, spawnPoint.position + Vector3.up + spawnPoint.forward);
        }

#if UNITY_EDITOR
        public void EditorSetup(DungeonData data, FirstPersonController p, Transform spawn, ArtifactPickup[] items, GameObject exit)
        {
            dungeon = data;
            player = p;
            spawnPoint = spawn;
            pickups = items;
            exitPortal = exit;
        }
#endif
    }
}
