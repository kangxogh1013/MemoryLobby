using TMPro;
using UnityEngine;

namespace MemoryLobby
{
    /// <summary>
    /// 이전 회차의 내가 남긴 낙서 벽. 처음엔 1줄, 던전을 클리어할 때마다 1줄씩 더 드러난다.
    /// 새로 드러난 줄을 바라보면 독백이 나온다.
    /// </summary>
    public class GraffitiWall : MonoBehaviour
    {
        [SerializeField] private TextMeshPro[] lineTexts;
        [SerializeField] private LookTrigger lookTrigger;
        [SerializeField] private Color oldLineColor = new Color(0.35f, 0.33f, 0.33f, 0.55f);
        [SerializeField] private Color newLineColor = new Color(0.25f, 0.12f, 0.12f, 0.95f);

        [SerializeField, TextArea(1, 2)] private string[] lines =
        {
            "또 왔어?",
            "알바들 이름을 기억해 내.",
            "도장은 내가 찍었어.",
            "광산에서 곡괭이 보지 마.",
            "스피커 목소리는 적이 아니야.",
            "이번엔 끝까지 들어. 제발.",
        };

        private void OnEnable()
        {
            if (lookTrigger != null) lookTrigger.Looked += OnLooked;
        }

        private void OnDisable()
        {
            if (lookTrigger != null) lookTrigger.Looked -= OnLooked;
        }

        private void Start()
        {
            int visible = Mathf.Clamp(GameSession.FragmentsFromDungeons + 1, 1, lines.Length);
            int seen = GameSession.Data.graffitiLinesSeen;

            for (int i = 0; i < lineTexts.Length; i++)
            {
                if (lineTexts[i] == null) continue;
                bool show = i < visible && i < lines.Length;
                lineTexts[i].gameObject.SetActive(show);
                if (!show) continue;
                lineTexts[i].text = lines[i];
                lineTexts[i].color = i >= seen ? newLineColor : oldLineColor;
            }

            // 새로 드러난 줄이 없으면 바라봐도 반응하지 않음
            if (lookTrigger != null && visible <= seen) lookTrigger.MarkFired();
        }

        /// <summary>새로 드러난 줄을 바라봤을 때: 그 줄을 읽는 독백</summary>
        public void OnLooked()
        {
            int visible = Mathf.Clamp(GameSession.FragmentsFromDungeons + 1, 1, lines.Length);
            int newest = visible - 1;
            string thought = newest == 0
                ? "...내 글씨야. 내가 언제 이걸?"
                : $"\"{lines[newest]}\" ...이것도 내 글씨다.";
            GameEvents.RaiseSubtitle(thought, 3f);
            GameSession.Data.graffitiLinesSeen = visible;
            GameSession.Save();
        }

#if UNITY_EDITOR
        public void EditorSetup(TextMeshPro[] texts, LookTrigger trigger)
        {
            lineTexts = texts;
            lookTrigger = trigger;
        }
#endif
    }
}
