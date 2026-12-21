using UnityEngine;

namespace MemoryLobby
{
    /// <summary>
    /// 민의 쪽지 한 장. 던전마다 3장씩, 총 15장.
    /// 주우면 로비 추억 보드에 붙는다. 플레이에는 영향이 없는 순수 수집 요소.
    /// </summary>
    [CreateAssetMenu(menuName = "MemoryLobby/Memory Note", fileName = "Note")]
    public class MemoryNoteData : ScriptableObject
    {
        [Tooltip("0~14. 저장 파일의 notesFound 인덱스")]
        [SerializeField, Range(0, 14)] private int index;
        [SerializeField, Range(1, 5)] private int dungeon = 1;
        [Tooltip("보드에 표시되는 짧은 제목")]
        [SerializeField] private string title;
        [SerializeField, TextArea(2, 5)] private string text;

        public int Index => index;
        public int Dungeon => dungeon;
        public string Title => title;
        public string Text => text;

#if UNITY_EDITOR
        public void EditorInit(int newIndex, int newDungeon, string newTitle, string newText)
        {
            index = newIndex;
            dungeon = newDungeon;
            title = newTitle;
            text = newText;
        }
#endif
    }
}
