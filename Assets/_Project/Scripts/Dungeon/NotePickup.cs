using UnityEngine;

namespace MemoryLobby
{
    /// <summary>
    /// 던전에 놓인 민의 쪽지. E 로 주우면 바로 저장되고 로비 추억 보드에 붙는다.
    /// 클리어 여부와 상관없이 한 번 주운 쪽지는 다시 나오지 않는다.
    /// </summary>
    public class NotePickup : MonoBehaviour, IInteractable
    {
        [Header("데이터")]
        [Tooltip("0~14. MemoryNoteData 의 Index 와 같아야 한다")]
        [SerializeField, Range(0, 14)] private int noteIndex;

        [Header("연출")]
        [Tooltip("위아래로 떠다니는 폭 (m)")]
        [SerializeField, Range(0f, 0.3f)] private float bobHeight = 0.06f;
        [SerializeField, Range(0f, 5f)] private float bobSpeed = 1.6f;

        private Vector3 basePosition;

        public string Prompt => "E - 쪽지 줍기";
        public bool CanInteract => !GameSession.IsNoteFound(noteIndex);

        private void Start()
        {
            basePosition = transform.position;
            // 이미 주운 쪽지는 숨긴다
            if (GameSession.IsNoteFound(noteIndex)) gameObject.SetActive(false);
        }

        private void Update()
        {
            // 할당 없이 위치만 갱신
            float y = Mathf.Sin(Time.time * bobSpeed + noteIndex) * bobHeight;
            transform.position = basePosition + new Vector3(0f, y, 0f);
        }

        public void Interact(PlayerInteractor interactor)
        {
            if (GameSession.IsNoteFound(noteIndex)) return;

            GameSession.MarkNoteFound(noteIndex);
            GameSession.Save();

            MemoryNoteData note = GameSession.Database != null ? GameSession.Database.GetNote(noteIndex) : null;
            int count = GameSession.NotesFoundCount;
            string body = note != null
                ? $"[ 민의 쪽지 {noteIndex + 1} - {note.Title} ]\n\n\"{note.Text}\"\n\n<size=80%>모은 쪽지 {count} / 15</size>"
                : $"[ 민의 쪽지 {noteIndex + 1} ]";
            GameEvents.RaiseRecordSheetOpened(body);

            if (count == GameSaveData.NoteCount)
                GameEvents.RaiseToast("쪽지가 전부 모였다. 어딘가에서 하나로 이어질 것 같다.");

            interactor.ForgetTarget();
            gameObject.SetActive(false);
            Debug.Log($"[Note] 쪽지 {noteIndex + 1} 획득 ({count}/15)");
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 0.85f, 0.4f, 0.8f);
            Gizmos.DrawWireSphere(transform.position, 0.35f);
        }

#if UNITY_EDITOR
        public void EditorSetup(int index) => noteIndex = index;
#endif
    }
}
