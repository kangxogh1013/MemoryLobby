using System.Collections;
using UnityEngine;

namespace MemoryLobby
{
    /// <summary>
    /// 던전 6의 문. 방 퍼즐을 풀어 열쇠를 얻은 뒤, 열쇠와 해당 던전의 유물을 넣으면 열린다.
    /// 문 번호 i (0~4) 에는 던전 i+1 에서 가져온 유물이 들어간다. 넣은 유물은 되돌릴 수 없다.
    /// </summary>
    public class MemoryDoor : MonoBehaviour, IInteractable
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        [Header("설정")]
        [Tooltip("0 = 1번 문 (던전 1 유물)")]
        [SerializeField, Range(0, 4)] private int doorIndex;
        [SerializeField] private Transform doorPanel;
        [SerializeField, Range(1f, 6f)] private float openHeight = 4f;
        [SerializeField, Range(0.2f, 4f)] private float openSeconds = 1.5f;

        [Header("방 벽 변화")]
        [Tooltip("유물을 넣으면 색이 바뀌는 이 방의 벽")]
        [SerializeField] private Renderer[] roomWalls;
        [SerializeField] private Color truthWallColor = new Color(0.55f, 0.75f, 0.9f);
        [SerializeField] private Color coverWallColor = new Color(0.08f, 0.06f, 0.07f);

        private bool opening;

        private GameSaveData Data => GameSession.Data;
        private bool Inserted => !string.IsNullOrEmpty(Data.insertedArtifactIds[doorIndex]);
        private bool KeyReady => Data.puzzleSolved[doorIndex];

        public string Prompt
        {
            get
            {
                if (!KeyReady) return "문이 잠겨 있다 - 이 방의 퍼즐을 먼저 풀자";
                ArtifactData a = GameSession.GetCarried(doorIndex + 1);
                return a != null ? $"E - 열쇠와 [{a.DisplayName}] 넣기" : "넣을 유물이 없다";
            }
        }

        public bool CanInteract => !Inserted && !opening;

        private void Start()
        {
            if (Inserted)
            {
                ApplyWallColor(GameSession.Database.FindArtifact(Data.insertedArtifactIds[doorIndex]));
                if (doorPanel != null) doorPanel.localPosition += Vector3.up * openHeight;
            }
        }

        public void Interact(PlayerInteractor interactor)
        {
            if (!KeyReady)
            {
                GameEvents.RaiseToast("이 방의 퍼즐을 풀어 열쇠를 찾아야 한다.");
                return;
            }

            ArtifactData artifact = GameSession.GetCarried(doorIndex + 1);
            if (artifact == null)
            {
                GameEvents.RaiseToast($"던전 {doorIndex + 1}에서 가져온 유물이 없다.");
                return;
            }

            GameEvents.RaiseConfirm(
                $"열쇠와 [{artifact.DisplayName}]을 문에 넣는다.\n넣은 유물은 다시 꺼낼 수 없다.\n\n넣으시겠습니까?",
                () => Insert(artifact),
                null);
        }

        private void Insert(ArtifactData artifact)
        {
            Data.insertedArtifactIds[doorIndex] = artifact.Id;
            GameSession.Save(); // 되돌릴 수 없는 선택이므로 즉시 저장

            GameEvents.RaiseFlashback(artifact.Flashback, artifact.Type);
            ApplyWallColor(artifact);
            StartCoroutine(OpenRoutine());
        }

        private IEnumerator OpenRoutine()
        {
            opening = true;
            if (doorPanel != null)
            {
                Vector3 from = doorPanel.localPosition;
                Vector3 to = from + Vector3.up * openHeight;
                float t = 0f;
                while (t < openSeconds)
                {
                    t += Time.deltaTime;
                    doorPanel.localPosition = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / openSeconds));
                    yield return null;
                }
            }
            opening = false;
        }

        private void ApplyWallColor(ArtifactData artifact)
        {
            if (artifact == null || roomWalls == null) return;
            Color c = artifact.Type == ArtifactType.Truth ? truthWallColor : coverWallColor;
            var block = new MaterialPropertyBlock();
            foreach (Renderer r in roomWalls)
            {
                if (r == null) continue;
                r.GetPropertyBlock(block);
                block.SetColor(BaseColorId, c);
                block.SetColor(EmissionId, artifact.Type == ArtifactType.Truth ? c * 0.3f : Color.black);
                r.SetPropertyBlock(block);
            }
        }

#if UNITY_EDITOR
        public void EditorSetup(int index, Transform panel, Renderer[] walls)
        {
            doorIndex = index;
            doorPanel = panel;
            roomWalls = walls;
        }
#endif
    }
}
