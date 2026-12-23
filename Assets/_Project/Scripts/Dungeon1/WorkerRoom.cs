using TMPro;
using UnityEngine;

namespace MemoryLobby
{
    /// <summary>
    /// 복도의 알바 방 하나. 처음에는 복도 벽처럼 막혀 있다.
    /// 누적 대미지가 기준을 넘으면 플레이어가 벽(RisingDoor)을 직접 밀어 올려 연다.
    /// 방 안 단말기에서 E 로 알바를 고용하면 3D 알바가 나타나 점프하고, 그 뒤로는 망치질을 한다.
    /// 문패에는 이름 대신 "피험자 0N" 번호가 붙어 있다 (복선).
    /// </summary>
    public class WorkerRoom : MonoBehaviour, IInteractable
    {
        [SerializeField, Range(0, 11)] private int index;
        [SerializeField] private EggClickerManager manager;
        [Tooltip("복도 벽처럼 보이는 문 (위로 밀어 올린다)")]
        [SerializeField] private RisingDoor gate;
        [Tooltip("방 안의 3D 알바 (최대 5명까지 보인다). 자식 ArmR 이 망치질하는 팔")]
        [SerializeField] private Transform[] figures;
        [SerializeField] private TextMeshPro infoText;

        [Header("움직임")]
        [SerializeField, Range(0f, 20f)] private float workSpeed = 7f;
        [SerializeField, Range(0.1f, 2f)] private float jumpHeight = 0.7f;
        [SerializeField, Range(0.2f, 2f)] private float jumpSeconds = 0.55f;

        private Vector3[] basePositions;
        private Transform[] arms;
        private float[] jumpTimers;
        private bool opened;

        public string Prompt
        {
            get
            {
                if (manager == null) return "";
                EggWorkerDef def = manager.Config.Workers[index];
                return $"E - {def.jobName} 고용 ({BigNumber.Format(manager.NextWorkerPrice(index))}원)  보유 {manager.WorkerCount(index)}명";
            }
        }

        public bool CanInteract => manager != null && opened;

        private void Awake()
        {
            int n = figures != null ? figures.Length : 0;
            basePositions = new Vector3[n];
            arms = new Transform[n];
            jumpTimers = new float[n];
            for (int i = 0; i < n; i++)
            {
                if (figures[i] == null) continue;
                basePositions[i] = figures[i].localPosition;
                arms[i] = figures[i].Find("ArmR"); // 한 번만 찾아 둔다
            }
        }

        private void OnEnable()
        {
            if (manager != null)
            {
                manager.Changed += Refresh;
                manager.WorkerHired += OnHired;
            }
            if (gate != null) gate.Opened += OnGateOpened;
        }

        private void OnDisable()
        {
            if (manager != null)
            {
                manager.Changed -= Refresh;
                manager.WorkerHired -= OnHired;
            }
            if (gate != null) gate.Opened -= OnGateOpened;
        }

        private void Start()
        {
            if (manager != null && manager.IsRoomOpened(index) && gate != null) gate.SetOpenImmediate();
            Refresh();
        }

        private void OnGateOpened()
        {
            manager.MarkRoomOpened(index);
            GameEvents.RaiseToast("방 안의 단말기에서 알바를 고용할 수 있다.");
        }

        private void OnHired(int room)
        {
            if (room != index) return;
            // 모두 한 번씩 폴짝, 새로 온 알바는 조금 늦게 더 높이
            for (int i = 0; i < jumpTimers.Length; i++) jumpTimers[i] = jumpSeconds + i * 0.05f;
        }

        private void Update()
        {
            if (!opened || figures == null) return;
            float dt = Time.deltaTime;
            for (int i = 0; i < figures.Length; i++)
            {
                Transform f = figures[i];
                if (f == null || !f.gameObject.activeSelf) continue;

                float y = 0f;
                if (jumpTimers[i] > 0f)
                {
                    jumpTimers[i] -= dt;
                    float k = 1f - Mathf.Clamp01(jumpTimers[i] / jumpSeconds);
                    y = 4f * jumpHeight * k * (1f - k); // 포물선
                }
                f.localPosition = basePositions[i] + new Vector3(0f, y, 0f);

                // 망치질: 오른팔을 들었다 내려친다 (점프 중에는 만세)
                if (arms[i] != null)
                {
                    float swing = y > 0f ? -150f : -20f - Mathf.Abs(Mathf.Sin(Time.time * workSpeed + i * 1.3f)) * 70f;
                    arms[i].localRotation = Quaternion.Euler(swing, 0f, 0f);
                }
            }
        }

        public void Interact(PlayerInteractor interactor) => manager.TryHireWorker(index);

        private void Refresh()
        {
            if (manager == null) return;
            bool unlocked = manager.IsRoomUnlocked(index);
            opened = manager.IsRoomOpened(index);
            EggWorkerDef def = manager.Config.Workers[index];

            if (gate != null && !opened)
                gate.SetLocked(!unlocked, $"{def.plateName} - 누적 대미지 {BigNumber.Format(def.unlockDamage)} 이 되면 벽을 열 수 있다");

            int count = manager.WorkerCount(index);
            if (figures != null)
                for (int i = 0; i < figures.Length; i++)
                    if (figures[i] != null)
                    {
                        bool show = opened && i < count;
                        if (figures[i].gameObject.activeSelf != show) figures[i].gameObject.SetActive(show);
                    }

            if (infoText != null)
            {
                string state = opened ? $"{count}명 - 초당 {BigNumber.Format(manager.WorkerGroupDps(index))}"
                    : unlocked ? "벽을 밀어 열 수 있다" : "잠김";
                infoText.text = $"{def.plateName}\n<size=55%>{state}</size>";
            }
        }

#if UNITY_EDITOR
        public void EditorSetup(int roomIndex, EggClickerManager owner, RisingDoor gateDoor, Transform[] workers, TextMeshPro info)
        {
            index = roomIndex;
            manager = owner;
            gate = gateDoor;
            figures = workers;
            infoText = info;
        }
#endif
    }
}
