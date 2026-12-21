using System;
using System.Collections.Generic;
using UnityEngine;

namespace MemoryLobby
{
    [Serializable]
    public class EndingLine
    {
        [Tooltip("말하는 사람. 비우면 장면 설명(일러스트 자리)으로 표시")]
        public string speaker;
        [TextArea(2, 4)] public string text;
        [Min(0.5f)] public float duration = 3f;
        [Tooltip("진실 유물 5개를 모두 넣었을 때만 나오는 줄")]
        public bool onlyIfAllTruth;
        [Tooltip("던전 6에서 민의 편지(쪽지 15장)를 읽었을 때만 나오는 줄")]
        public bool onlyIfLetter;

        public EndingLine() { }

        public EndingLine(string speaker, string text, float duration = 3f, bool onlyIfAllTruth = false, bool onlyIfLetter = false)
        {
            this.speaker = speaker;
            this.text = text;
            this.duration = duration;
            this.onlyIfAllTruth = onlyIfAllTruth;
            this.onlyIfLetter = onlyIfLetter;
        }
    }

    /// <summary>
    /// 엔딩 연출 데이터. 지금은 일러스트 자리를 장면 설명 문구로 채우고, 일러스트가 나오면 이미지를 추가한다.
    /// </summary>
    [CreateAssetMenu(menuName = "MemoryLobby/Ending Sequence", fileName = "Ending")]
    public class EndingSequence : ScriptableObject
    {
        [SerializeField] private string title;
        [SerializeField] private List<EndingLine> lines = new List<EndingLine>();
        [Tooltip("마지막에 표시되는 크레딧 문구. 비우면 크레딧 없음")]
        [SerializeField, TextArea(2, 6)] private string creditText;
        [Tooltip("크레딧 동안 음악을 끌지 여부 (엔딩 2는 무음)")]
        [SerializeField] private bool silentCredits;

        public string Title => title;
        public IReadOnlyList<EndingLine> Lines => lines;
        public string CreditText => creditText;
        public bool SilentCredits => silentCredits;

#if UNITY_EDITOR
        public void EditorInit(string newTitle, List<EndingLine> newLines, string newCredit, bool silent)
        {
            title = newTitle;
            lines = newLines;
            creditText = newCredit;
            silentCredits = silent;
        }
#endif
    }
}
