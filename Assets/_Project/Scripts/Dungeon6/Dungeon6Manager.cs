using UnityEngine;

namespace MemoryLobby
{
    /// <summary>던전 6 시작 처리와 진행 표시</summary>
    public class Dungeon6Manager : MonoBehaviour
    {
        [SerializeField] private FirstPersonController player;
        [SerializeField] private Transform spawnPoint;

        private void Start()
        {
            if (spawnPoint != null) player.Teleport(spawnPoint.position, spawnPoint.eulerAngles.y);
            GameEvents.RaiseSubtitle("잊힌 목소리 - 모든 문을 열어라", 3f);
            RefreshStatus();
        }

        private void Update()
        {
            // 문 상태는 저장 데이터에서 바로 읽으므로 가볍게 1초마다 갱신
            if (Time.frameCount % 60 == 0) RefreshStatus();
        }

        private void RefreshStatus()
        {
            int opened = 0;
            foreach (string id in GameSession.Data.insertedArtifactIds)
                if (!string.IsNullOrEmpty(id)) opened++;
            GameEvents.RaiseStatus($"6. 잊힌 목소리\n열린 문 {opened} / 5");
        }

#if UNITY_EDITOR
        public void EditorSetup(FirstPersonController p, Transform spawn)
        {
            player = p;
            spawnPoint = spawn;
        }
#endif
    }
}
