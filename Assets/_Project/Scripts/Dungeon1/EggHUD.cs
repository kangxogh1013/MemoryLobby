using TMPro;
using UnityEngine;

namespace MemoryLobby
{
    /// <summary>
    /// 던전 1 전용 HUD: 알 체력 바(이름은 "기억 용량"), 돈, 초당 대미지, 버닝 / 발판 보기 상태.
    /// 문자열 생성을 줄이려고 0.1초마다 갱신한다.
    /// </summary>
    public class EggHUD : MonoBehaviour
    {
        [SerializeField] private EggClickerManager manager;
        [SerializeField] private RectTransform hpFill;
        [SerializeField] private TextMeshProUGUI hpText;
        [SerializeField] private TextMeshProUGUI moneyText;
        [SerializeField] private TextMeshProUGUI buffText;
        [SerializeField, Range(0.02f, 1f)] private float refreshInterval = 0.1f;

        private float timer;

        private void Update()
        {
            timer -= Time.deltaTime;
            if (timer > 0f || manager == null) return;
            timer = refreshInterval;

            double max = manager.Config.EggMaxHp;
            float ratio = Mathf.Clamp01((float)(manager.EggHp / max));
            if (hpFill != null) hpFill.anchorMax = new Vector2(ratio, 1f);
            if (hpText != null)
                hpText.text = manager.EggBroken
                    ? "기억 용량 - 복원 완료"
                    : $"기억 용량  {BigNumber.Format(manager.EggHp)} / {BigNumber.Format(max)}";

            if (moneyText != null)
                moneyText.text = $"돈 {BigNumber.Format(manager.Money)}원\n<size=75%>알바 초당 {BigNumber.Format(manager.WorkerDps)}</size>";

            if (buffText != null)
            {
                string burning = manager.IsBurning ? $"버닝 {manager.BurningLeft:0.0}초" : "";
                string reveal = "";
                if (manager.HasReveal)
                    reveal = manager.IsRevealing ? "숨은 발판 보이는 중"
                        : manager.RevealCooldownLeft > 0f ? $"발판 보기 {manager.RevealCooldownLeft:0}초" : "Tab - 숨은 발판 보기";
                buffText.text = burning.Length > 0 && reveal.Length > 0 ? burning + "\n" + reveal : burning + reveal;
            }
        }

#if UNITY_EDITOR
        public void EditorSetup(EggClickerManager owner, RectTransform fill, TextMeshProUGUI hp, TextMeshProUGUI money, TextMeshProUGUI buff)
        {
            manager = owner;
            hpFill = fill;
            hpText = hp;
            moneyText = money;
            buffText = buff;
        }
#endif
    }
}
