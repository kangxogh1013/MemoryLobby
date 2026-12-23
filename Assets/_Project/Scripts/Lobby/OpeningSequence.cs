using System.Collections;
using UnityEngine;

namespace MemoryLobby
{
    /// <summary>
    /// 오프닝 연출 (기획서 v0.5 초반 연출 컷 1~13).
    /// 여기에 온 이유는 말하지 않고 작은 떡밥 다섯 개만 남긴다:
    /// 손목 밴드 M-06, 손의 굳은살과 붉은 얼룩, 벽의 내 글씨, 먼 여자 목소리, 벽 너머 실루엣.
    /// </summary>
    public class OpeningSequence : MonoBehaviour
    {
        [Header("참조")]
        [SerializeField] private FirstPersonController player;
        [SerializeField] private Transform openingSpawn;
        [Tooltip("넓어질 작은 방의 벽과 천장")]
        [SerializeField] private Transform[] roomParts;
        [SerializeField] private LobbySpeaker speaker;

        [Header("연출 오브젝트")]
        [Tooltip("검은 화면, 눈꺼풀, 따뜻한 회상 화면")]
        [SerializeField] private CanvasGroup blackScreen;
        [SerializeField] private RectTransform topLid;
        [SerializeField] private RectTransform bottomLid;
        [SerializeField] private CanvasGroup warmFlash;
        [Tooltip("플레이어 1인칭 손 (손목 밴드, 붉은 얼룩 포함). 컷 4에서 눈앞으로 들어 올린다")]
        [SerializeField] private FirstPersonHands hands;
        [Tooltip("방이 넓어지기 직전 0.5초 보이는 벽 너머 실루엣")]
        [SerializeField] private GameObject ghostGlass;

        [Header("시간")]
        [SerializeField, Range(1f, 8f)] private float expandSeconds = 3f;
        [SerializeField, Range(2f, 30f)] private float expandDistance = 12f;

        private bool waitingForRecord;

        public void Play()
        {
            if (openingSpawn != null) player.Teleport(openingSpawn.position, openingSpawn.eulerAngles.y);
            if (hands != null) hands.SetVisible(false);
            if (ghostGlass != null) ghostGlass.SetActive(false);
            SetGroup(warmFlash, 0f);
            SetGroup(blackScreen, 1f);
            SetLids(1f);
            StartCoroutine(Run());
        }

        /// <summary>이미 오프닝을 본 경우: 작은 방과 연출 오브젝트를 바로 치운다.</summary>
        public void SkipToEnd()
        {
            foreach (Transform part in roomParts)
                if (part != null) part.gameObject.SetActive(false);
            if (hands != null)
            {
                hands.SetVisible(true);
                hands.SetPose(FirstPersonHands.Pose.Idle);
            }
            if (ghostGlass != null) ghostGlass.SetActive(false);
            SetGroup(blackScreen, 0f);
            SetGroup(warmFlash, 0f);
            SetLids(0f);
        }

        private void OnDisable() => GameEvents.RecordSheetClosed -= OnRecordClosed;

        private IEnumerator Run()
        {
            GameInput.PushCinematic(); // 연출 중: 시점, 이동, 상호작용 잠금 (커서는 잠근 채)
            player.SetPitch(-75f);

            // 컷 1. 검은 화면, 먼 목소리
            yield return Wait(1f);
            GameEvents.RaiseSubtitle("(멀리서 여자 목소리) ...일곱 번째야. 이번엔...", 3.2f);
            yield return Wait(3.6f);
            GameEvents.RaiseSubtitle("재시도 시작.", 2f);
            yield return Wait(2.2f);

            // 컷 2. 눈을 뜬다 (눈꺼풀 세 번 깜빡임)
            yield return Fade(blackScreen, 1f, 0f, 0.6f);
            yield return Lids(1f, 0.6f, 0.5f);
            yield return Lids(0.6f, 1f, 0.25f);
            yield return Lids(1f, 0.3f, 0.5f);
            yield return Lids(0.3f, 1f, 0.2f);
            yield return Lids(1f, 0f, 0.8f);

            // 컷 3. 일어난다
            yield return LookTo(-75f, 0f, 2.4f);
            GameEvents.RaiseSubtitle("...여긴 어디지.", 2.4f);
            yield return Wait(2.6f);

            // 컷 4. 손을 본다 (밴드 M-06, 굳은살, 붉은 얼룩)
            if (hands != null)
            {
                hands.SetVisible(true);
                hands.SetPose(FirstPersonHands.Pose.Inspect);
            }
            yield return LookTo(0f, 25f, 1.2f);
            yield return Wait(0.6f);
            GameEvents.RaiseSubtitle("연구자 손이 아닌데... 이건, 녹인가.", 3.2f);
            yield return Wait(3.6f);
            yield return LookTo(25f, 0f, 1f);
            if (hands != null) hands.SetPose(FirstPersonHands.Pose.Idle);

            // 컷 5~6. 작은 방 탐색: 기록지를 볼 때만 움직일 수 있다
            GameInput.PopCinematic();
            GameEvents.RaiseToast("책상 위의 기록지를 확인하자. (E)");
            waitingForRecord = true;
            GameEvents.RecordSheetClosed += OnRecordClosed;
            while (waitingForRecord) yield return null;
            GameEvents.RecordSheetClosed -= OnRecordClosed;

            // 컷 8. 독백 (다시 잠금)
            GameInput.PushCinematic();
            GameEvents.RaiseSubtitle("LOBBY... 내가 만든 장치.", 2.6f);
            yield return Wait(3f);
            GameEvents.RaiseSubtitle("민은... 깨어나지 못했지.", 2.6f);
            yield return Wait(3.2f);

            // 컷 9. 따뜻한 회상 (오프닝에서 유일하게 색이 있는 장면)
            yield return Fade(warmFlash, 0f, 1f, 0.8f);
            GameEvents.RaiseSubtitle("민: 야, 이거 완성되면... 엄마가 우리 이름 다시 불러 주실까?", 4.2f);
            yield return Wait(4.6f);
            yield return Fade(warmFlash, 1f, 0f, 1.2f);
            yield return Wait(0.6f);

            // 컷 10. 벽 너머 실루엣 (0.5초)
            if (ghostGlass != null)
            {
                ghostGlass.SetActive(true);
                yield return Wait(0.5f);
                ghostGlass.SetActive(false);
            }
            yield return Wait(0.8f);

            // 컷 11. 방이 넓어진다
            yield return ExpandRoom();
            GameInput.PopCinematic();

            GameSaveData data = GameSession.Data;
            data.openingSeen = true;
            data.graffitiLinesSeen = Mathf.Max(data.graffitiLinesSeen, 1); // "또 왔어?" 는 작은 방에서 이미 봄
            GameSession.Save();

            // 컷 12. 스피커
            yield return Wait(1.2f);
            if (speaker != null) speaker.PlayLine(0);
            else GameEvents.RaiseSubtitle("(스피커) ...들려? 첫 번째 문부터 열어.", 4f);
            yield return Wait(4.6f);

            // 컷 13. 목표 (플레이어가 믿는 목표)
            GameEvents.RaiseSubtitle("여섯 개의 문. 전부 열면... 민을 깨울 수 있을지도 몰라.", 3.6f);
        }

        private void OnRecordClosed() => waitingForRecord = false;

        // ---------- 연출 도우미 ----------

        private static WaitForSeconds Wait(float seconds) => new WaitForSeconds(seconds);

        private IEnumerator LookTo(float from, float to, float seconds)
        {
            float t = 0f;
            while (t < seconds)
            {
                t += Time.deltaTime;
                player.SetPitch(Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / seconds)));
                yield return null;
            }
            player.SetPitch(to);
        }

        private static IEnumerator Fade(CanvasGroup group, float from, float to, float seconds)
        {
            if (group == null) yield break;
            float t = 0f;
            while (t < seconds)
            {
                t += Time.deltaTime;
                group.alpha = Mathf.Lerp(from, to, t / seconds);
                yield return null;
            }
            group.alpha = to;
        }

        /// <summary>눈꺼풀 닫힘 정도 (1 = 완전히 감음, 0 = 완전히 뜸)</summary>
        private IEnumerator Lids(float from, float to, float seconds)
        {
            float t = 0f;
            while (t < seconds)
            {
                t += Time.deltaTime;
                SetLids(Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / seconds)));
                yield return null;
            }
            SetLids(to);
        }

        private void SetLids(float closed)
        {
            // 눈꺼풀은 화면 높이의 절반씩 위아래에서 덮는다 (앵커 비율로 조절)
            if (topLid != null) topLid.anchorMin = new Vector2(0f, 1f - closed * 0.5f);
            if (bottomLid != null) bottomLid.anchorMax = new Vector2(1f, closed * 0.5f);
        }

        private static void SetGroup(CanvasGroup group, float alpha)
        {
            if (group == null) return;
            group.alpha = alpha;
            group.blocksRaycasts = false;
            group.interactable = false;
        }

        private IEnumerator ExpandRoom()
        {
            int count = roomParts.Length;
            var from = new Vector3[count];
            var to = new Vector3[count];
            Vector3 center = openingSpawn != null ? openingSpawn.position : transform.position;

            for (int i = 0; i < count; i++)
            {
                if (roomParts[i] == null) continue;
                from[i] = roomParts[i].position;
                Vector3 dir = roomParts[i].position - center;
                dir.y = 0f;
                // 얇고 넓은 판(천장)은 위로 올리고, 벽은 바깥으로 밀며 바닥으로 가라앉힌다
                bool isCeiling = roomParts[i].lossyScale.y < 0.5f;
                to[i] = isCeiling
                    ? from[i] + Vector3.up * expandDistance
                    : from[i] + dir.normalized * expandDistance + Vector3.down * 4f;
            }

            float t = 0f;
            while (t < expandSeconds)
            {
                t += Time.deltaTime;
                float k = Mathf.SmoothStep(0f, 1f, t / expandSeconds);
                for (int i = 0; i < count; i++)
                    if (roomParts[i] != null) roomParts[i].position = Vector3.Lerp(from[i], to[i], k);
                yield return null;
            }
            foreach (Transform part in roomParts)
                if (part != null) part.gameObject.SetActive(false);
        }

#if UNITY_EDITOR
        public void EditorSetup(FirstPersonController p, Transform spawn, Transform[] parts, LobbySpeaker lobbySpeaker,
            CanvasGroup black, RectTransform top, RectTransform bottom, CanvasGroup warm, FirstPersonHands handsObject, GameObject ghost)
        {
            player = p;
            openingSpawn = spawn;
            roomParts = parts;
            speaker = lobbySpeaker;
            blackScreen = black;
            topLid = top;
            bottomLid = bottom;
            warmFlash = warm;
            hands = handsObject;
            ghostGlass = ghost;
        }
#endif
    }
}
