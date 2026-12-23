using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MemoryLobby
{
    /// <summary>
    /// 던전 1 상점 창. 입구 카운터에서 E 로 열고, E / Tab / Esc / 닫기 버튼으로 닫는다.
    /// 행 8개 = EggUpgrade 순서.
    /// </summary>
    public class EggShop : MonoBehaviour, IInteractable
    {
        [SerializeField] private EggClickerManager manager;

        [Header("UI")]
        [SerializeField] private GameObject panel;
        [SerializeField] private TextMeshProUGUI moneyText;
        [SerializeField] private TextMeshProUGUI[] nameTexts;
        [SerializeField] private TextMeshProUGUI[] infoTexts;
        [SerializeField] private Button[] buyButtons;
        [SerializeField] private TextMeshProUGUI[] buyLabels;
        [SerializeField] private Button closeButton;

        [Header("무기 (오른쪽 칸)")]
        [SerializeField] private TextMeshProUGUI[] weaponNames;
        [SerializeField] private TextMeshProUGUI[] weaponInfos;
        [SerializeField] private Button[] weaponButtons;
        [SerializeField] private TextMeshProUGUI[] weaponLabels;

        private bool open;
        private int openedFrame;

        public string Prompt => "E - 상점 열기";
        public bool CanInteract => manager != null && !open;

        private void Awake()
        {
            if (panel != null) panel.SetActive(false);
            if (closeButton != null) closeButton.onClick.AddListener(Close);
            for (int i = 0; i < buyButtons.Length; i++)
            {
                int captured = i; // 람다 캡처는 Awake 에서 한 번만
                if (buyButtons[i] != null) buyButtons[i].onClick.AddListener(() => Buy(captured));
            }
            for (int i = 0; i < weaponButtons.Length; i++)
            {
                int captured = i;
                if (weaponButtons[i] != null) weaponButtons[i].onClick.AddListener(() => BuyWeapon(captured));
            }
        }

        private void OnEnable()
        {
            if (manager != null) manager.Changed += RefreshIfOpen;
        }

        private void OnDisable()
        {
            if (manager != null) manager.Changed -= RefreshIfOpen;
            if (open) Close();
        }

        public void Interact(PlayerInteractor interactor)
        {
            if (open || panel == null) return;
            open = true;
            openedFrame = Time.frameCount;
            panel.SetActive(true);
            GameInput.PushBlock();
            Refresh();
        }

        private void Update()
        {
            if (!open || Time.frameCount <= openedFrame) return;
            if (GameInput.Interact.WasPressedThisFrame() || GameInput.Tab.WasPressedThisFrame() ||
                GameInput.Pause.WasPressedThisFrame())
                Close();
        }

        private void Close()
        {
            if (!open) return;
            open = false;
            panel.SetActive(false);
            GameInput.PopBlock();
        }

        private void Buy(int index)
        {
            manager.TryBuyUpgrade((EggUpgrade)index);
            Refresh();
        }

        private void BuyWeapon(int index)
        {
            manager.TryBuyWeapon(index);
            Refresh();
        }

        private void RefreshIfOpen()
        {
            if (open) Refresh();
        }

        private void Refresh()
        {
            if (manager == null) return;
            EggClickerConfig cfg = manager.Config;
            if (moneyText != null) moneyText.text = $"보유 금액  {BigNumber.Format(manager.Money)}원";

            for (int i = 0; i < cfg.Upgrades.Length && i < nameTexts.Length; i++)
            {
                var u = (EggUpgrade)i;
                EggUpgradeDef def = cfg.Upgrades[i];
                int lv = manager.Level(u);
                bool can = manager.CanBuyUpgrade(u, out double cost, out string reason);
                bool maxed = lv >= def.maxLevel;

                nameTexts[i].text = def.maxLevel > 1 ? $"{def.name}  Lv {lv} / {def.maxLevel}" : def.name;
                infoTexts[i].text = $"{def.description}\n<color=#9aa>{CurrentValue(u, lv)}</color>";
                buyLabels[i].text = maxed ? "완료" : $"{BigNumber.Format(cost)}원";
                buyButtons[i].interactable = can;
                if (!maxed && reason == "버닝 필요") buyLabels[i].text = "버닝 필요";
            }

            for (int i = 0; i < cfg.Weapons.Length && i < weaponNames.Length; i++)
            {
                EggWeaponDef w = cfg.Weapons[i];
                bool has = manager.HasWeapon(i);
                weaponNames[i].text = w.name;
                weaponInfos[i].text = $"{w.description}\n<color=#ffd166>클릭 대미지 x{w.damageMultiplier:0.#}</color>";
                weaponLabels[i].text = has ? (manager.EquippedWeapon == i ? "장착 중" : "보유") : $"{BigNumber.Format(w.price)}원";
                weaponButtons[i].interactable = manager.CanBuyWeapon(i, out _);
            }
        }

        /// <summary>현재 효과 수치 문구</summary>
        private string CurrentValue(EggUpgrade u, int lv)
        {
            EggClickerConfig c = manager.Config;
            switch (u)
            {
                case EggUpgrade.Damage: return $"현재 클릭 대미지 {BigNumber.Format(c.ClickDamage(lv))}";
                case EggUpgrade.AttackSpeed: return $"현재 초당 {c.AttackRate(lv):0.0}회";
                case EggUpgrade.Critical: return $"현재 확률 {c.CritChance(lv) * 100f:0}% (대미지 {c.CritMultiplier:0}배)";
                case EggUpgrade.Burning: return lv > 0 ? "보유 중 (초당 5회 이상 때려야 발동)" : "초당 5회 이상 때려야 발동";
                case EggUpgrade.BurningDuration: return $"현재 {c.BurningDuration(lv):0}초";
                case EggUpgrade.MoveSpeed: return $"현재 이동 속도 {c.MoveMultiplier(lv) * 100f:0}%";
                case EggUpgrade.Jump: return $"현재 점프 높이 {c.JumpMultiplier(lv) * 100f:0}%";
                case EggUpgrade.Reveal: return lv > 0 ? "보유 중 - Tab 으로 사용" : "Tab 으로 사용, 여러 번 가능";
                default: return "";
            }
        }

#if UNITY_EDITOR
        public void EditorSetup(EggClickerManager owner, GameObject root, TextMeshProUGUI money, TextMeshProUGUI[] names,
            TextMeshProUGUI[] infos, Button[] buttons, TextMeshProUGUI[] labels, Button close,
            TextMeshProUGUI[] wNames, TextMeshProUGUI[] wInfos, Button[] wButtons, TextMeshProUGUI[] wLabels)
        {
            weaponNames = wNames;
            weaponInfos = wInfos;
            weaponButtons = wButtons;
            weaponLabels = wLabels;
            manager = owner;
            panel = root;
            moneyText = money;
            nameTexts = names;
            infoTexts = infos;
            buyButtons = buttons;
            buyLabels = labels;
            closeButton = close;
        }
#endif
    }
}
