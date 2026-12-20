using UnityEngine;

namespace MemoryLobby
{
    /// <summary>
    /// 로비 벽 변화 (기획서 8-2).
    /// 클리어 수만큼 금이 생기고, 진실 유물 수만큼 유리 패널, 방해 유물 수만큼 검은 자국과 붉은 빛이 늘어난다.
    /// </summary>
    public class WallStateController : MonoBehaviour
    {
        [Header("클리어 수에 따라 켜지는 금 (앞에서부터 순서대로)")]
        [SerializeField] private GameObject[] cracks;

        [Header("진실 유물 수에 따라")]
        [SerializeField] private GameObject[] glassPanels;
        [Tooltip("클리어 3개 이상 + 진실 유물이 있을 때 유리 너머에 보이는 인물")]
        [SerializeField] private GameObject[] silhouettes;

        [Header("방해 유물 수에 따라")]
        [SerializeField] private GameObject[] stains;
        [SerializeField] private Light redLight;
        [SerializeField, Range(0f, 5f)] private float redPerCover = 0.8f;

        [Header("클리어 4개 이상일 때 들리는 스피커")]
        [SerializeField] private bool speakerLineOnce = true;

        private bool speakerPlayed;

        private void OnEnable()
        {
            GameEvents.DungeonCleared += OnProgress;
            GameEvents.ArtifactChanged += OnArtifact;
        }

        private void OnDisable()
        {
            GameEvents.DungeonCleared -= OnProgress;
            GameEvents.ArtifactChanged -= OnArtifact;
        }

        private void Start()
        {
            Refresh();
            PlaySpeakerLine();
        }

        private void OnProgress(int dungeon) => Refresh();
        private void OnArtifact(int dungeon, ArtifactData artifact) => Refresh();

        private void Refresh()
        {
            int clears = GameSession.FragmentsFromDungeons;
            int truth = GameSession.CountCarried(ArtifactType.Truth);
            int cover = GameSession.CountCarried(ArtifactType.Cover);

            // 금: 클리어 1개당 2개씩
            SetCount(cracks, clears * 2);
            SetCount(glassPanels, truth);
            SetCount(silhouettes, clears >= 3 ? truth : 0);
            SetCount(stains, cover);
            if (redLight != null) redLight.intensity = cover * redPerCover;
        }

        private void PlaySpeakerLine()
        {
            if (speakerPlayed && speakerLineOnce) return;
            int clears = GameSession.FragmentsFromDungeons;
            if (clears < 4) return;
            speakerPlayed = true;

            int truth = GameSession.CountCarried(ArtifactType.Truth);
            int cover = GameSession.CountCarried(ArtifactType.Cover);
            string line = truth >= cover ? "...계속 진행해." : "...피험자 저항 감지.";
            GameEvents.RaiseSubtitle($"(스피커) {line}", 3f);
        }

        private static void SetCount(GameObject[] objects, int count)
        {
            if (objects == null) return;
            for (int i = 0; i < objects.Length; i++)
                if (objects[i] != null) objects[i].SetActive(i < count);
        }

#if UNITY_EDITOR
        public void EditorSetup(GameObject[] newCracks, GameObject[] newGlass, GameObject[] newSilhouettes,
            GameObject[] newStains, Light red)
        {
            cracks = newCracks;
            glassPanels = newGlass;
            silhouettes = newSilhouettes;
            stains = newStains;
            redLight = red;
        }
#endif
    }
}
