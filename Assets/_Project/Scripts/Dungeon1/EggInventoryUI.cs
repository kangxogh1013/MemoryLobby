using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MemoryLobby
{
    /// <summary>
    /// 던전 1 인벤토리.
    /// - 화면 아래 단축 슬롯 3칸: 1, 2, 3 키로 무기 장착 (같은 키를 다시 누르면 맨손)
    /// - I 키: 인벤토리 창. 칸을 누르면 장착/해제, 설명을 보여 준다.
    /// </summary>
    public class EggInventoryUI : MonoBehaviour
    {
        [SerializeField] private EggClickerManager manager;

        [Header("단축 슬롯 (무기 번호 순서)")]
        [SerializeField] private Image[] hotbarFrames;
        [SerializeField] private Image[] hotbarIcons;

        [Header("인벤토리 창")]
        [SerializeField] private GameObject panel;
        [SerializeField] private Button[] slotButtons;
        [SerializeField] private Image[] slotIcons;
        [SerializeField] private TextMeshProUGUI[] slotLabels;
        [SerializeField] private TextMeshProUGUI detailText;
        [SerializeField] private Button closeButton;

        [Header("색")]
        [SerializeField] private Color selectedColor = new Color(1f, 0.82f, 0.35f);
        [SerializeField] private Color normalColor = new Color(1f, 1f, 1f, 0.8f);
        [SerializeField] private Color missingIconColor = new Color(0f, 0f, 0f, 0.55f);

        private bool open;
        private int openedFrame;

        private void Awake()
        {
            if (panel != null) panel.SetActive(false);
            if (closeButton != null) closeButton.onClick.AddListener(Close);
            for (int i = 0; i < slotButtons.Length; i++)
            {
                int captured = i;
                if (slotButtons[i] != null) slotButtons[i].onClick.AddListener(() => OnSlot(captured));
            }
        }

        private void OnEnable()
        {
            if (manager != null) manager.Changed += Refresh;
        }

        private void OnDisable()
        {
            if (manager != null) manager.Changed -= Refresh;
            if (open) Close();
        }

        private void Start() => Refresh();

        private void Update()
        {
            if (open)
            {
                if (Time.frameCount > openedFrame &&
                    (GameInput.Inventory.WasPressedThisFrame() || GameInput.Pause.WasPressedThisFrame() || GameInput.Interact.WasPressedThisFrame()))
                    Close();
                return;
            }
            if (!GameInput.GameplayBlocked && GameInput.Inventory.WasPressedThisFrame()) Open();
        }

        private void Open()
        {
            if (panel == null) return;
            open = true;
            openedFrame = Time.frameCount;
            panel.SetActive(true);
            GameInput.PushBlock();
            Refresh();
        }

        private void Close()
        {
            if (!open) return;
            open = false;
            panel.SetActive(false);
            GameInput.PopBlock();
        }

        private void OnSlot(int i)
        {
            if (manager == null || i >= manager.Config.Weapons.Length) return;
            manager.ToggleEquip(i);
            ShowDetail(i);
        }

        private void ShowDetail(int i)
        {
            if (detailText == null) return;
            EggWeaponDef w = manager.Config.Weapons[i];
            string state = !manager.HasWeapon(i) ? "<color=#b9a27a>미보유 - 상점에서 구매</color>"
                : manager.EquippedWeapon == i ? "<color=#ffd166>장착 중</color>" : "보유 - 눌러서 장착";
            detailText.text = $"<size=120%>{w.name}</size>\n{w.description}\n클릭 대미지 x{w.damageMultiplier:0.#}\n\n{state}";
        }

        private void Refresh()
        {
            if (manager == null) return;
            int count = manager.Config.Weapons.Length;
            for (int i = 0; i < count; i++)
            {
                bool has = manager.HasWeapon(i);
                bool eq = manager.EquippedWeapon == i;
                if (i < hotbarIcons.Length && hotbarIcons[i] != null) hotbarIcons[i].color = has ? Color.white : missingIconColor;
                if (i < hotbarFrames.Length && hotbarFrames[i] != null) hotbarFrames[i].color = eq ? selectedColor : normalColor;
                if (i < slotIcons.Length && slotIcons[i] != null) slotIcons[i].color = has ? Color.white : missingIconColor;
                if (i < slotLabels.Length && slotLabels[i] != null)
                    slotLabels[i].text = $"{i + 1}. {manager.Config.Weapons[i].name}" + (eq ? "\n<color=#ffd166>장착 중</color>" : has ? "" : "\n<color=#9a8a70>미보유</color>");
                if (i < slotButtons.Length && slotButtons[i] != null)
                {
                    var img = slotButtons[i].GetComponent<Image>();
                    if (img != null) img.color = eq ? selectedColor : Color.white;
                }
            }
            if (open && detailText != null && detailText.text.Length == 0) ShowDetail(0);
        }

#if UNITY_EDITOR
        public void EditorSetup(EggClickerManager owner, Image[] frames, Image[] icons, GameObject root, Button[] slots,
            Image[] sIcons, TextMeshProUGUI[] labels, TextMeshProUGUI detail, Button close)
        {
            manager = owner;
            hotbarFrames = frames;
            hotbarIcons = icons;
            panel = root;
            slotButtons = slots;
            slotIcons = sIcons;
            slotLabels = labels;
            detailText = detail;
            closeButton = close;
        }
#endif
    }
}
