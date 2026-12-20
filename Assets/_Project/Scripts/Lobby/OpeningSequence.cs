using System.Collections;
using UnityEngine;

namespace MemoryLobby
{
    /// <summary>
    /// 오프닝: 누운 채 눈을 뜸 > 작은 흰 방 > 기록지 읽기 > 방이 넓어지며 로비로 변함.
    /// 작은 방의 벽과 천장(roomParts)이 바깥쪽으로 밀려나며 바닥으로 가라앉는다.
    /// </summary>
    public class OpeningSequence : MonoBehaviour
    {
        [Header("참조")]
        [SerializeField] private FirstPersonController player;
        [SerializeField] private Transform openingSpawn;
        [Tooltip("넓어질 작은 방의 벽과 천장")]
        [SerializeField] private Transform[] roomParts;

        [Header("연출")]
        [SerializeField, Range(0.5f, 5f)] private float wakeUpSeconds = 2.5f;
        [SerializeField, Range(1f, 8f)] private float expandSeconds = 3f;
        [SerializeField, Range(2f, 30f)] private float expandDistance = 12f;

        [Header("대사")]
        [SerializeField] private string wakeLine = "...재시도 시작.";
        [SerializeField] private string hintLine = "책상 위의 기록지를 확인하자. (E)";
        [SerializeField] private string[] afterRecordLines =
        {
            "LOBBY... 내가 만든 장치.",
            "민은... 깨어나지 못했지.",
        };
        [SerializeField] private string finalLine = "여섯 개의 문. 전부 열어야 한다.";

        private bool waitingForRecord;

        public void Play()
        {
            if (openingSpawn != null) player.Teleport(openingSpawn.position, openingSpawn.eulerAngles.y);
            StartCoroutine(Run());
        }

        /// <summary>이미 오프닝을 본 경우 작은 방을 바로 치운다.</summary>
        public void SkipToEnd()
        {
            foreach (Transform part in roomParts)
                if (part != null) part.gameObject.SetActive(false);
        }

        private void OnDisable() => GameEvents.RecordSheetClosed -= OnRecordClosed;

        private IEnumerator Run()
        {
            // 1. 누운 상태에서 천장을 보다가 일어남
            GameInput.PushBlock();
            player.SetPitch(-75f);
            yield return new WaitForSeconds(0.8f);
            GameEvents.RaiseSubtitle(wakeLine, 2.5f);

            float t = 0f;
            while (t < wakeUpSeconds)
            {
                t += Time.deltaTime;
                player.SetPitch(Mathf.Lerp(-75f, 0f, Mathf.SmoothStep(0f, 1f, t / wakeUpSeconds)));
                yield return null;
            }
            GameInput.PopBlock();

            // 2. 기록지를 읽을 때까지 대기
            GameEvents.RaiseToast(hintLine);
            waitingForRecord = true;
            GameEvents.RecordSheetClosed += OnRecordClosed;
            while (waitingForRecord) yield return null;
            GameEvents.RecordSheetClosed -= OnRecordClosed;

            // 3. 독백
            foreach (string line in afterRecordLines)
            {
                GameEvents.RaiseSubtitle(line, 2.6f);
                yield return new WaitForSeconds(3f);
            }

            // 4. 방이 넓어짐
            yield return ExpandRoom();

            GameSession.Data.openingSeen = true;
            GameSession.Save();
            GameEvents.RaiseSubtitle(finalLine, 3f);
        }

        private void OnRecordClosed() => waitingForRecord = false;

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
            SkipToEnd();
        }

#if UNITY_EDITOR
        public void EditorSetup(FirstPersonController p, Transform spawn, Transform[] parts)
        {
            player = p;
            openingSpawn = spawn;
            roomParts = parts;
        }
#endif
    }
}
