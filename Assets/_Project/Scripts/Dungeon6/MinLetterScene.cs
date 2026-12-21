using System.Collections;
using UnityEngine;

namespace MemoryLobby
{
    /// <summary>
    /// 던전 6 최종 방 히든 장면. 민의 쪽지 15장을 모두 모았으면
    /// 최종 방에 들어설 때 쪽지들이 한 장의 편지로 합쳐지고, 편지를 읽게 된다.
    /// 쪽지가 모자라거나 이미 읽었으면 아무것도 하지 않는다.
    /// </summary>
    public class MinLetterScene : MonoBehaviour
    {
        [Header("참조")]
        [SerializeField] private Transform player;
        [Tooltip("쪽지가 모이는 지점")]
        [SerializeField] private Transform gatherPoint;
        [Tooltip("방 안을 떠다니는 쪽지 15장")]
        [SerializeField] private Transform[] papers;
        [SerializeField] private Light glow;

        [Header("연출")]
        [Tooltip("플레이어가 이 거리(m, 수평) 안으로 들어오면 시작")]
        [SerializeField, Range(1f, 10f)] private float triggerDistance = 5f;
        [SerializeField, Range(0.5f, 6f)] private float gatherSeconds = 2.8f;
        [SerializeField, Range(0f, 90f)] private float floatSpin = 20f;
        [Tooltip("시작할 때 카메라가 모이는 지점을 바라보게 돌아가는 시간")]
        [SerializeField, Range(0.1f, 3f)] private float lookSeconds = 0.9f;

        [Header("편지 내용")]
        [SerializeField, TextArea(8, 20)] private string letterText;

        private bool armed;      // 조건 충족, 아직 재생 전
        private bool playing;
        private bool recordClosed;
        private FirstPersonController controller; // Start 에서 한 번만 찾는다

        private void Start()
        {
            if (player != null) controller = player.GetComponent<FirstPersonController>();
            armed = GameSession.NotesFoundCount >= GameSaveData.NoteCount && !GameSession.Data.letterRead;
            SetPapersActive(armed);
            if (glow != null) glow.intensity = armed ? 0.8f : 0f;
        }

        private void OnEnable() => GameEvents.RecordSheetClosed += OnRecordClosed;
        private void OnDisable() => GameEvents.RecordSheetClosed -= OnRecordClosed;

        private void OnRecordClosed() => recordClosed = true;

        private void Update()
        {
            if (!armed || playing || player == null || gatherPoint == null) return;

            // 대기 중: 쪽지가 천천히 돈다
            if (papers != null)
                foreach (Transform p in papers)
                    if (p != null) p.RotateAround(gatherPoint.position, Vector3.up, floatSpin * Time.deltaTime);

            Vector3 d = player.position - gatherPoint.position;
            d.y = 0f;
            if (d.sqrMagnitude <= triggerDistance * triggerDistance) StartCoroutine(Play());
        }

        private IEnumerator Play()
        {
            playing = true;
            GameInput.PushBlock();
            GameEvents.RaiseSubtitle("(모아 온 쪽지들이 떨리기 시작한다)", 2.5f);
            yield return LookAtGather();

            // 1) 쪽지가 한 점으로 모인다
            int count = papers != null ? papers.Length : 0;
            var from = new Vector3[count];
            for (int i = 0; i < count; i++) if (papers[i] != null) from[i] = papers[i].position;

            float t = 0f;
            while (t < gatherSeconds)
            {
                t += Time.deltaTime;
                float k = Mathf.SmoothStep(0f, 1f, t / gatherSeconds);
                for (int i = 0; i < count; i++)
                {
                    if (papers[i] == null) continue;
                    papers[i].position = Vector3.Lerp(from[i], gatherPoint.position, k);
                    papers[i].Rotate(0f, 180f * Time.deltaTime, 0f, Space.World);
                }
                if (glow != null) glow.intensity = Mathf.Lerp(0.8f, 3f, k);
                yield return null;
            }

            // 2) 한 장만 남긴다
            for (int i = 1; i < count; i++) if (papers[i] != null) papers[i].gameObject.SetActive(false);
            if (count > 0 && papers[0] != null) papers[0].localScale *= 1.6f;

            GameEvents.RaiseSubtitle("...민의 글씨다.", 2.2f);
            yield return new WaitForSeconds(2.2f);

            // 3) 편지를 읽는다 (기록지 패널이 자체적으로 입력을 막으므로 먼저 해제)
            GameInput.PopBlock();
            recordClosed = false;
            GameEvents.RaiseRecordSheetOpened(letterText);
            while (!recordClosed) yield return null;

            // 4) 저장하고 마무리
            GameSession.Data.letterRead = true;
            GameSession.Save();
            SetPapersActive(false);
            if (glow != null) glow.intensity = 0f;
            GameEvents.RaiseSubtitle("...끝까지 읽었어, 민아.", 3f);
            armed = false;
            Debug.Log("[Letter] 민의 편지 장면 완료");
        }

        /// <summary>입력이 막힌 동안 카메라를 모이는 지점 쪽으로 부드럽게 돌린다</summary>
        private IEnumerator LookAtGather()
        {
            if (controller == null || controller.CameraPivot == null) yield break;

            Vector3 eye = controller.CameraPivot.position;
            Vector3 to = gatherPoint.position - eye;
            float flat = new Vector2(to.x, to.z).magnitude;
            float targetYaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
            float targetPitch = -Mathf.Atan2(to.y, flat) * Mathf.Rad2Deg; // 음수 = 위

            float startYaw = player.eulerAngles.y;
            float startPitch = controller.Pitch;
            float t = 0f;
            while (t < lookSeconds)
            {
                t += Time.deltaTime;
                float k = Mathf.SmoothStep(0f, 1f, t / lookSeconds);
                player.rotation = Quaternion.Euler(0f, Mathf.LerpAngle(startYaw, targetYaw, k), 0f);
                controller.SetPitch(Mathf.Lerp(startPitch, targetPitch, k));
                yield return null;
            }
        }

        private void SetPapersActive(bool active)
        {
            if (papers == null) return;
            foreach (Transform p in papers)
                if (p != null) p.gameObject.SetActive(active);
        }

        [ContextMenu("테스트 - 바로 재생")]
        private void TestPlay()
        {
            if (!Application.isPlaying || playing) return;
            armed = true;
            SetPapersActive(true);
            StartCoroutine(Play());
        }

        private void OnDrawGizmos()
        {
            if (gatherPoint == null) return;
            Gizmos.color = new Color(1f, 0.8f, 0.4f, 0.6f);
            Gizmos.DrawWireSphere(gatherPoint.position, 0.4f);
            Gizmos.color = new Color(1f, 0.8f, 0.4f, 0.2f);
            Gizmos.DrawWireSphere(new Vector3(gatherPoint.position.x, 0f, gatherPoint.position.z), triggerDistance);
        }

#if UNITY_EDITOR
        public void EditorSetup(Transform p, Transform gather, Transform[] paperList, Light light, string letter)
        {
            player = p;
            gatherPoint = gather;
            papers = paperList;
            glow = light;
            letterText = letter;
        }
#endif
    }
}
