using System.Text;
using TMPro;
using UnityEngine;

namespace MemoryLobby
{
    /// <summary>
    /// 로비 추억 보드. 모은 민의 쪽지 15칸을 보여 주고, E 로 모은 쪽지 전체를 읽는다.
    /// </summary>
    public class MemoryBoard : MonoBehaviour, IInteractable
    {
        [Tooltip("15칸. 인덱스 = 쪽지 번호")]
        [SerializeField] private TextMeshPro[] slotTexts;
        [SerializeField] private Renderer[] slotPapers;
        [SerializeField] private TextMeshPro countText;

        public string Prompt => $"E - 추억 보드 보기 ({GameSession.NotesFoundCount} / 15)";
        public bool CanInteract => true;

        private void Start() => Refresh();

        private void Refresh()
        {
            GameDatabase db = GameSession.Database;
            for (int i = 0; i < GameSaveData.NoteCount; i++)
            {
                bool found = GameSession.IsNoteFound(i);
                MemoryNoteData note = db != null ? db.GetNote(i) : null;
                if (slotTexts != null && i < slotTexts.Length && slotTexts[i] != null)
                    slotTexts[i].text = found && note != null ? note.Title : "?";
                if (slotPapers != null && i < slotPapers.Length && slotPapers[i] != null)
                    slotPapers[i].enabled = found;
            }
            if (countText != null) countText.text = $"추억 {GameSession.NotesFoundCount} / 15";
        }

        public void Interact(PlayerInteractor interactor)
        {
            GameEvents.RaiseRecordSheetOpened(Compose());
        }

        private static string Compose()
        {
            GameDatabase db = GameSession.Database;
            var sb = new StringBuilder("[ 추억 보드 ]\n\n");
            int found = 0;
            for (int i = 0; i < GameSaveData.NoteCount; i++)
            {
                if (!GameSession.IsNoteFound(i)) continue;
                MemoryNoteData note = db.GetNote(i);
                if (note == null) continue;
                sb.Append("- ").Append(note.Text).Append("\n\n");
                found++;
            }
            if (found == 0)
                sb.Append("아직 아무것도 붙어 있지 않다.\n\n<size=80%><i>빈 칸 아래에 작은 글씨: \"민\"</i></size>");
            return sb.ToString();
        }

#if UNITY_EDITOR
        public void EditorSetup(TextMeshPro[] texts, Renderer[] papers, TextMeshPro count)
        {
            slotTexts = texts;
            slotPapers = papers;
            countText = count;
        }
#endif
    }
}
