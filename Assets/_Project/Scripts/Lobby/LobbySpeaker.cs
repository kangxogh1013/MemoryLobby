using System.Collections;
using UnityEngine;

namespace MemoryLobby
{
    /// <summary>
    /// 로비 스피커 (민서의 목소리). 던전을 새로 클리어하고 로비에 돌아올 때마다 한 번씩 말을 건다.
    /// 대사는 클리어 수 0~5 에 맞춰 점점 사적으로 바뀐다.
    /// </summary>
    public class LobbySpeaker : MonoBehaviour
    {
        [SerializeField] private Light speakerLight;
        [SerializeField, Range(0.5f, 5f)] private float delaySeconds = 1.5f;
        [SerializeField, Range(2f, 8f)] private float lineSeconds = 4f;

        [Tooltip("인덱스 = 클리어 수 (0 은 오프닝 직후)")]
        [SerializeField, TextArea(1, 3)] private string[] lines =
        {
            "...들려? 첫 번째 문부터 열어.",
            "잘했어. 다음 문으로 가.",
            "밥은 먹었어? ...아, 거기선 배 안 고프지.",
            "민이 좋아하던 노래 기억나? ...아니야, 계속해.",
            "이번엔 다를 거라고 믿고 싶어.",
            "마지막 문이야. 끝까지 가 줘. 부탁이야.",
        };

        private void Start()
        {
            if (speakerLight != null) speakerLight.intensity = 0f;
            GameSaveData data = GameSession.Data;
            if (!data.openingSeen) return; // 오프닝은 OpeningSequence 가 직접 PlayLine(0) 호출

            int clears = GameSession.FragmentsFromDungeons;
            if (clears > data.speakerLineShown) StartCoroutine(PlayAfterDelay(clears));
        }

        private IEnumerator PlayAfterDelay(int index)
        {
            yield return new WaitForSeconds(delaySeconds);
            PlayLine(index);
        }

        /// <summary>클리어 수에 맞는 대사를 재생하고 저장한다.</summary>
        public void PlayLine(int index)
        {
            if (lines == null || lines.Length == 0) return;
            index = Mathf.Clamp(index, 0, lines.Length - 1);
            GameEvents.RaiseSubtitle($"(스피커) {lines[index]}", lineSeconds);
            GameSession.Data.speakerLineShown = index;
            GameSession.Save();
            StartCoroutine(Blink());
        }

        private IEnumerator Blink()
        {
            if (speakerLight == null) yield break;
            float t = 0f;
            while (t < lineSeconds)
            {
                t += Time.deltaTime;
                speakerLight.intensity = 1.5f + Mathf.Sin(t * 18f) * 1.2f; // 말하는 동안 깜빡임
                yield return null;
            }
            speakerLight.intensity = 0f;
        }

#if UNITY_EDITOR
        public void EditorSetup(Light light) => speakerLight = light;
#endif
    }
}
