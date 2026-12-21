using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace MemoryLobby
{
    /// <summary>
    /// 엔딩 재생기. 공통 도입부 다음에 판정 결과에 맞는 엔딩을 재생하고 크레딧을 보여 준다.
    /// 좌클릭 또는 Space 로 다음 줄로 넘긴다.
    /// 일러스트가 완성되면 EndingLine 에 이미지 필드를 추가해 같은 방식으로 표시한다.
    /// </summary>
    public class EndingPlayer : MonoBehaviour
    {
        [Header("참조")]
        [SerializeField] private CanvasGroup lineGroup;
        [SerializeField] private TextMeshProUGUI speakerText;
        [SerializeField] private TextMeshProUGUI lineText;
        [SerializeField] private TextMeshProUGUI sceneText;   // 장면 설명 (일러스트 자리)
        [SerializeField] private TextMeshProUGUI creditText;
        [SerializeField] private TextMeshProUGUI skipHint;

        [Header("연출")]
        [SerializeField, Range(0.1f, 2f)] private float fadeSeconds = 0.4f;
        [SerializeField, Range(1f, 10f)] private float creditSeconds = 6f;

        private void Start()
        {
            GameInput.EnsureInit();
            GameInput.CursorAlwaysFree = false;
            GameInput.RefreshCursor();
            if (creditText) creditText.text = "";
            if (lineGroup) lineGroup.alpha = 0f;

            GameDatabase db = GameSession.Database;
            int result = GameSession.Data.endingResult;
            if (result == 0)
            {
                Debug.LogWarning("[Ending] 엔딩 판정 결과가 없어 엔딩 1로 재생합니다. (테스트 실행)");
                result = 1;
            }

            var sequences = new List<EndingSequence> { db.CommonIntro, result == 1 ? db.Ending1 : db.Ending2 };
            bool allTruth = FinalMemoryCube.CountInserted(ArtifactType.Truth) >= 5;
            bool letter = GameSession.Data.letterRead;
            StartCoroutine(Play(sequences, allTruth, letter));
        }

        private IEnumerator Play(List<EndingSequence> sequences, bool allTruth, bool letter)
        {
            yield return new WaitForSeconds(0.8f);
            EndingSequence last = null;

            foreach (EndingSequence seq in sequences)
            {
                if (seq == null) continue;
                last = seq;
                foreach (EndingLine line in seq.Lines)
                {
                    if (line.onlyIfAllTruth && !allTruth) continue;
                    if (line.onlyIfLetter && !letter) continue; // 편지를 읽은 회차에만
                    yield return ShowLine(line);
                }
            }

            // 크레딧
            if (last != null && !string.IsNullOrEmpty(last.CreditText) && creditText != null)
            {
                creditText.text = last.CreditText;
                yield return WaitOrSkip(creditSeconds);
            }

            if (skipHint) skipHint.text = "아무 키나 누르면 타이틀로 돌아갑니다";
            while (!AnyPressed()) yield return null;
            SceneLoader.Load(SceneLoader.Title);
        }

        private IEnumerator ShowLine(EndingLine line)
        {
            bool isScene = string.IsNullOrEmpty(line.speaker);
            if (speakerText) speakerText.text = isScene ? "" : line.speaker;
            if (lineText) lineText.text = isScene ? "" : line.text;
            if (sceneText) sceneText.text = isScene ? line.text : "";

            yield return Fade(0f, 1f);
            yield return WaitOrSkip(line.duration);
            yield return Fade(1f, 0f);
        }

        private IEnumerator WaitOrSkip(float seconds)
        {
            float t = 0f;
            yield return null; // 같은 프레임 입력으로 바로 넘어가지 않게
            while (t < seconds)
            {
                if (AnyPressed()) yield break;
                t += Time.deltaTime;
                yield return null;
            }
        }

        private IEnumerator Fade(float from, float to)
        {
            if (lineGroup == null) yield break;
            float t = 0f;
            while (t < fadeSeconds)
            {
                t += Time.deltaTime;
                lineGroup.alpha = Mathf.Lerp(from, to, t / fadeSeconds);
                yield return null;
            }
            lineGroup.alpha = to;
        }

        private static bool AnyPressed() =>
            GameInput.Attack.WasPressedThisFrame() || GameInput.Jump.WasPressedThisFrame() || GameInput.Interact.WasPressedThisFrame();

#if UNITY_EDITOR
        public void EditorSetup(CanvasGroup group, TextMeshProUGUI speaker, TextMeshProUGUI line, TextMeshProUGUI scene,
            TextMeshProUGUI credit, TextMeshProUGUI hint)
        {
            lineGroup = group;
            speakerText = speaker;
            lineText = line;
            sceneText = scene;
            creditText = credit;
            skipHint = hint;
        }
#endif
    }
}
