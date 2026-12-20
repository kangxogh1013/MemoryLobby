using UnityEngine;

namespace MemoryLobby
{
    /// <summary>
    /// 던전 6 최종 기억 복원 구역. 다섯 문에 유물을 모두 넣으면 여섯 번째 기억 조각을 복원하고 엔딩을 판정한다.
    /// 진실 유물 3개 이상 = 엔딩 1 (자백), 방해 유물 3개 이상 = 엔딩 2 (은폐)
    /// </summary>
    public class FinalMemoryCube : MonoBehaviour, IInteractable
    {
        [SerializeField, Range(1, 5)] private int truthNeeded = 3;
        [SerializeField, Range(0f, 90f)] private float spinSpeed = 25f;

        private GameSaveData Data => GameSession.Data;

        private bool AllInserted
        {
            get
            {
                foreach (string id in Data.insertedArtifactIds)
                    if (string.IsNullOrEmpty(id)) return false;
                return true;
            }
        }

        public string Prompt => AllInserted ? "E - 기억 조각을 하나로 모은다" : "다섯 개의 문을 모두 열어야 한다";
        public bool CanInteract => true;

        private void Update() => transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);

        public void Interact(PlayerInteractor interactor)
        {
            if (!AllInserted)
            {
                GameEvents.RaiseToast("아직 열리지 않은 문이 있다.");
                return;
            }

            int truth = CountInserted(ArtifactType.Truth);
            Data.endingResult = truth >= truthNeeded ? 1 : 2;
            GameSession.MarkCleared(6); // 여섯 번째 기억 조각
            GameSession.Save();
            Debug.Log($"[Ending] 진실 유물 {truth}개 > 엔딩 {Data.endingResult}");
            SceneLoader.Load(SceneLoader.Ending);
        }

        public static int CountInserted(ArtifactType type)
        {
            int count = 0;
            foreach (string id in GameSession.Data.insertedArtifactIds)
            {
                ArtifactData a = GameSession.Database.FindArtifact(id);
                if (a != null && a.Type == type) count++;
            }
            return count;
        }
    }
}
