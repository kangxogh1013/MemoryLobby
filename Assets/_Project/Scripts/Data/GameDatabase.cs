using UnityEngine;

namespace MemoryLobby
{
    /// <summary>
    /// 게임 전체 데이터 묶음. Resources/GameDatabase 에 두고 GameSession 이 불러온다.
    /// </summary>
    [CreateAssetMenu(menuName = "MemoryLobby/Game Database", fileName = "GameDatabase")]
    public class GameDatabase : ScriptableObject
    {
        [Header("던전 1~6")]
        [SerializeField] private DungeonData[] dungeons = new DungeonData[6];

        [Header("유물 10개")]
        [SerializeField] private ArtifactData[] artifacts = new ArtifactData[10];

        [Header("민의 쪽지 15장")]
        [SerializeField] private MemoryNoteData[] notes = new MemoryNoteData[15];

        [Header("기록지 기본 문구")]
        [SerializeField, TextArea(8, 20)] private string recordSheetBase;

        [Header("엔딩")]
        [SerializeField] private EndingSequence commonIntro;
        [SerializeField] private EndingSequence ending1;
        [SerializeField] private EndingSequence ending2;

        public string RecordSheetBase => recordSheetBase;
        public MemoryNoteData[] Notes => notes;
        public EndingSequence CommonIntro => commonIntro;
        public EndingSequence Ending1 => ending1;
        public EndingSequence Ending2 => ending2;

        public DungeonData GetDungeon(int number)
        {
            foreach (DungeonData d in dungeons)
                if (d != null && d.Number == number) return d;
            return null;
        }

        public ArtifactData FindArtifact(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            foreach (ArtifactData a in artifacts)
                if (a != null && a.Id == id) return a;
            return null;
        }

        public MemoryNoteData GetNote(int index)
        {
            foreach (MemoryNoteData n in notes)
                if (n != null && n.Index == index) return n;
            return null;
        }

#if UNITY_EDITOR
        public void EditorInit(DungeonData[] newDungeons, ArtifactData[] newArtifacts, MemoryNoteData[] newNotes,
            string recordBase, EndingSequence intro, EndingSequence end1, EndingSequence end2)
        {
            dungeons = newDungeons;
            artifacts = newArtifacts;
            notes = newNotes;
            recordSheetBase = recordBase;
            commonIntro = intro;
            ending1 = end1;
            ending2 = end2;
        }
#endif
    }
}
