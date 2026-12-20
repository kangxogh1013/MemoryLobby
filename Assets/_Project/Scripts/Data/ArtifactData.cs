using UnityEngine;

namespace MemoryLobby
{
    public enum ArtifactType
    {
        Truth,  // 진실 유물
        Cover   // 방해 유물
    }

    /// <summary>진실 유물 또는 방해 유물 하나의 데이터</summary>
    [CreateAssetMenu(menuName = "MemoryLobby/Artifact Data", fileName = "Artifact")]
    public class ArtifactData : ScriptableObject
    {
        [Header("기본 정보")]
        [Tooltip("저장 파일에 기록되는 고유 ID (예: d1_truth)")]
        [SerializeField] private string id;
        [SerializeField, Range(1, 5)] private int dungeon = 1;
        [SerializeField] private ArtifactType type;
        [SerializeField] private string displayName;

        [Header("문구")]
        [Tooltip("획득 시 알림으로 표시. 진실은 '잊으면 안 되는 것', 방해는 '아무도 몰라야 하는 것'으로 끝낸다.")]
        [SerializeField, TextArea(2, 4)] private string description;
        [Tooltip("획득 및 던전 6 삽입 시 화면에 띄우는 회상 문구")]
        [SerializeField, TextArea(2, 4)] private string flashback;

        [Header("표시")]
        [SerializeField] private Color color = Color.white;

        public string Id => id;
        public int Dungeon => dungeon;
        public ArtifactType Type => type;
        public string DisplayName => displayName;
        public string Description => description;
        public string Flashback => flashback;
        public Color Color => color;

#if UNITY_EDITOR
        public void EditorInit(string newId, int newDungeon, ArtifactType newType, string newName,
            string newDescription, string newFlashback, Color newColor)
        {
            id = newId;
            dungeon = newDungeon;
            type = newType;
            displayName = newName;
            description = newDescription;
            flashback = newFlashback;
            color = newColor;
        }
#endif
    }
}
