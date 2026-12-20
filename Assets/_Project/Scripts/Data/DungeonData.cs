using UnityEngine;

namespace MemoryLobby
{
    /// <summary>던전 하나의 기본 정보와 기록지 문구</summary>
    [CreateAssetMenu(menuName = "MemoryLobby/Dungeon Data", fileName = "Dungeon")]
    public class DungeonData : ScriptableObject
    {
        [Header("기본 정보")]
        [SerializeField, Range(1, 6)] private int number = 1;
        [SerializeField] private string displayName;
        [Tooltip("게이트에 표시되는 클리어 목표")]
        [SerializeField] private string goalText;
        [Tooltip("Build Settings 에 등록된 씬 이름")]
        [SerializeField] private string sceneName;
        [SerializeField] private Color themeColor = Color.white;

        [Header("유물 (던전 1~5)")]
        [SerializeField] private ArtifactData truthArtifact;
        [SerializeField] private ArtifactData coverArtifact;

        [Header("기록지 추가 문구")]
        [Tooltip("진실 유물을 가져왔을 때 기록지에 추가되는 줄")]
        [SerializeField] private string recordLineTruth;
        [Tooltip("방해 유물을 가져왔거나 유물이 없을 때 추가되는 줄")]
        [SerializeField] private string recordLineCover;

        public int Number => number;
        public string DisplayName => displayName;
        public string GoalText => goalText;
        public string SceneName => sceneName;
        public Color ThemeColor => themeColor;
        public ArtifactData TruthArtifact => truthArtifact;
        public ArtifactData CoverArtifact => coverArtifact;
        public string RecordLineTruth => recordLineTruth;
        public string RecordLineCover => recordLineCover;

#if UNITY_EDITOR
        public void EditorInit(int newNumber, string newName, string newGoal, string newScene, Color newColor,
            ArtifactData truth, ArtifactData cover, string lineTruth, string lineCover)
        {
            number = newNumber;
            displayName = newName;
            goalText = newGoal;
            sceneName = newScene;
            themeColor = newColor;
            truthArtifact = truth;
            coverArtifact = cover;
            recordLineTruth = lineTruth;
            recordLineCover = lineCover;
        }
#endif
    }
}
