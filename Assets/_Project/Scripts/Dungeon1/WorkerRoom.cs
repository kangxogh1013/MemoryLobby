using TMPro;
using UnityEngine;

namespace MemoryLobby
{
    /// <summary>
    /// 복도의 알바 방 하나. 누적 대미지가 기준을 넘으면 문이 열리고, 단말기에서 E 로 알바를 고용한다.
    /// 문패에는 이름 대신 "피험자 0N" 번호가 붙어 있다 (복선).
    /// </summary>
    public class WorkerRoom : MonoBehaviour, IInteractable
    {
        [SerializeField, Range(0, 11)] private int index;
        [SerializeField] private EggClickerManager manager;
        [Tooltip("잠겨 있을 때 막는 문")]
        [SerializeField] private GameObject door;
        [Tooltip("방 안에서 일하는 알바 모습 (최대 5명까지 보인다)")]
        [SerializeField] private Transform[] figures;
        [SerializeField] private TextMeshPro infoText;
        [SerializeField, Range(0f, 20f)] private float workSpeed = 8f;

        private Vector3[] basePositions;
        private bool unlocked;

        public string Prompt
        {
            get
            {
                if (manager == null) return "";
                EggWorkerDef def = manager.Config.Workers[index];
                if (!manager.IsRoomUnlocked(index))
                    return $"{def.plateName} - 누적 대미지 {BigNumber.Format(def.unlockDamage)} 이 되면 열린다";
                return $"E - {def.jobName} 고용 ({BigNumber.Format(manager.NextWorkerPrice(index))}원)  보유 {manager.WorkerCount(index)}명";
            }
        }

        public bool CanInteract => manager != null;

        private void Awake()
        {
            basePositions = new Vector3[figures != null ? figures.Length : 0];
            for (int i = 0; i < basePositions.Length; i++)
                if (figures[i] != null) basePositions[i] = figures[i].localPosition;
        }

        private void OnEnable()
        {
            if (manager != null) manager.Changed += Refresh;
        }

        private void OnDisable()
        {
            if (manager != null) manager.Changed -= Refresh;
        }

        private void Start() => Refresh();

        private void Update()
        {
            if (!unlocked || figures == null) return;
            // 일하는 모습: 위아래로 망치질하듯 움직인다 (할당 없음)
            for (int i = 0; i < figures.Length; i++)
            {
                Transform f = figures[i];
                if (f == null || !f.gameObject.activeSelf) continue;
                float y = Mathf.Abs(Mathf.Sin(Time.time * workSpeed + i * 1.3f)) * 0.15f;
                f.localPosition = basePositions[i] + new Vector3(0f, y, 0f);
            }
        }

        public void Interact(PlayerInteractor interactor) => manager.TryHireWorker(index);

        private void Refresh()
        {
            if (manager == null) return;
            unlocked = manager.IsRoomUnlocked(index);
            if (door != null && door.activeSelf == unlocked) door.SetActive(!unlocked);

            int count = manager.WorkerCount(index);
            if (figures != null)
                for (int i = 0; i < figures.Length; i++)
                    if (figures[i] != null) figures[i].gameObject.SetActive(unlocked && i < count);

            if (infoText != null)
            {
                EggWorkerDef def = manager.Config.Workers[index];
                infoText.text = unlocked
                    ? $"{def.plateName}\n<size=55%>{count}명 - 초당 {BigNumber.Format(manager.WorkerGroupDps(index))}</size>"
                    : $"{def.plateName}\n<size=55%>잠김</size>";
            }
        }

#if UNITY_EDITOR
        public void EditorSetup(int roomIndex, EggClickerManager owner, GameObject doorObject, Transform[] workers, TextMeshPro info)
        {
            index = roomIndex;
            manager = owner;
            door = doorObject;
            figures = workers;
            infoText = info;
        }
#endif
    }
}
