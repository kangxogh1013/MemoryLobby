using System;
using System.Text;
using UnityEngine;

namespace MemoryLobby
{
    /// <summary>던전 1 상점 업그레이드 종류. 배열 인덱스와 같다.</summary>
    public enum EggUpgrade
    {
        Damage = 0,          // 클릭 대미지
        AttackSpeed = 1,     // 홀드 공속
        Critical = 2,        // 크리티컬 확률
        Burning = 3,         // 버닝 해금
        BurningDuration = 4, // 버닝 지속 시간
        MoveSpeed = 5,       // 이동 속도
        Jump = 6,            // 점프 높이
        Reveal = 7,          // 숨은 발판 보기
    }

    [Serializable]
    public class EggUpgradeDef
    {
        public string name;
        [TextArea(1, 2)] public string description;
        [Min(1)] public int maxLevel = 1;
        [Min(0)] public double baseCost = 10;
        [Tooltip("레벨마다 가격 배율. 1 이면 고정 가격")]
        [Min(1f)] public float costGrowth = 1f;

        public double CostAt(int level) => baseCost * Math.Pow(costGrowth, level);
    }

    /// <summary>상점에서 파는 무기. 장착하면 클릭 대미지에 배율이 붙는다.</summary>
    [Serializable]
    public class EggWeaponDef
    {
        public string name;
        [TextArea(1, 2)] public string description;
        [Min(0)] public double price = 100;
        [Tooltip("클릭 대미지 배율 (추가 대미지)")]
        [Min(1f)] public float damageMultiplier = 1.5f;
    }

    [Serializable]
    public class EggWorkerDef
    {
        [Tooltip("문패에 보이는 이름 (복선: 번호)")]
        public string plateName;
        [Tooltip("고용할 때 보이는 이름")]
        public string jobName;
        [Tooltip("방이 열리는 누적 대미지")]
        [Min(0)] public double unlockDamage;
        [Min(0)] public double basePrice;
        [Tooltip("1명당 초당 대미지")]
        [Min(0)] public double dps;
        public Color color = Color.white;
    }

    /// <summary>
    /// 던전 1 거대 알 클리커 수치 테이블. 기획서 v0.3 던전 1 표 기준, 알바 DPS 는 시뮬레이션 후 1.5배로 조정.
    /// </summary>
    [CreateAssetMenu(menuName = "MemoryLobby/Dungeon1/Egg Clicker Config", fileName = "EggClickerConfig")]
    public class EggClickerConfig : ScriptableObject
    {
        [Header("알")]
        [Tooltip("알 체력 = 기억 용량")]
        [SerializeField, Min(1)] private double eggMaxHp = 1e8;
        [Tooltip("카메라에서 알 표면까지 이 거리 안이어야 때릴 수 있다 (m)")]
        [SerializeField, Range(1f, 60f)] private float hitRange = 6f;

        [Header("플레이어 능력")]
        [SerializeField, Min(0.1f)] private float baseClickDamage = 1f;
        [SerializeField, Min(1f)] private float damageGrowth = 1.6f;
        [SerializeField, Range(0.5f, 10f)] private float baseAttackRate = 3f;
        [SerializeField, Range(0f, 2f)] private float attackRatePerLevel = 0.5f;
        [SerializeField, Range(0f, 0.1f)] private float critChancePerLevel = 0.03f;
        [SerializeField, Range(0f, 1f)] private float critChanceMax = 0.3f;
        [SerializeField, Range(1f, 10f)] private float critMultiplier = 3f;

        [Header("버닝 (3초 안에 15타 > 5초간 2배)")]
        [SerializeField, Range(2, 40)] private int burningHits = 15;
        [SerializeField, Range(1f, 10f)] private float burningWindow = 3f;
        [SerializeField, Range(1f, 20f)] private float burningBaseDuration = 5f;
        [SerializeField, Range(0f, 5f)] private float burningDurationPerLevel = 1f;
        [SerializeField, Range(1f, 5f)] private float burningMultiplier = 2f;

        [Header("이동 (Lv당 배율 증가)")]
        [SerializeField, Range(0f, 0.5f)] private float moveSpeedPerLevel = 0.1f;
        [SerializeField, Range(0f, 0.5f)] private float jumpPerLevel = 0.15f;

        [Header("숨은 발판 보기")]
        [SerializeField, Range(1f, 30f)] private float revealSeconds = 10f;
        [SerializeField, Range(0f, 60f)] private float revealCooldown = 20f;

        [Header("알바")]
        [SerializeField, Range(1f, 2f)] private float workerPriceGrowth = 1.15f;
        [Tooltip("같은 알바 이 수마다 DPS 2배")]
        [SerializeField, Range(1, 50)] private int workerDoubleEvery = 10;

        [Header("테이블")]
        [SerializeField] private EggUpgradeDef[] upgrades = new EggUpgradeDef[8];
        [SerializeField] private EggWorkerDef[] workers = new EggWorkerDef[12];
        [SerializeField] private EggWeaponDef[] weapons = new EggWeaponDef[3];

        public double EggMaxHp => eggMaxHp;
        public float HitRange => hitRange;
        public int BurningHits => burningHits;
        public float BurningWindow => burningWindow;
        public float BurningMultiplier => burningMultiplier;
        public float CritMultiplier => critMultiplier;
        public float RevealSeconds => revealSeconds;
        public float RevealCooldown => revealCooldown;
        public EggUpgradeDef[] Upgrades => upgrades;
        public EggWorkerDef[] Workers => workers;
        public EggWeaponDef[] Weapons => weapons;

        /// <summary>장착 무기의 대미지 배율 (-1 이면 맨손 1배)</summary>
        public float WeaponMultiplier(int index) =>
            index >= 0 && weapons != null && index < weapons.Length && weapons[index] != null ? weapons[index].damageMultiplier : 1f;

        // ----- 레벨별 값 -----
        public double ClickDamage(int lv) => baseClickDamage * Math.Pow(damageGrowth, lv);
        public float AttackRate(int lv) => baseAttackRate + attackRatePerLevel * lv;
        public float CritChance(int lv) => Mathf.Min(critChanceMax, critChancePerLevel * lv);
        public float BurningDuration(int lv) => burningBaseDuration + burningDurationPerLevel * lv;
        public float MoveMultiplier(int lv) => 1f + moveSpeedPerLevel * lv;
        public float JumpMultiplier(int lv) => 1f + jumpPerLevel * lv;

        public double WorkerPrice(int index, int owned) => workers[index].basePrice * Math.Pow(workerPriceGrowth, owned);

        /// <summary>같은 알바 n명의 합계 DPS (10명마다 2배)</summary>
        public double WorkerGroupDps(int index, int owned) =>
            workers[index].dps * owned * Math.Pow(2, owned / workerDoubleEvery);

        // =====================================================================
        // 밸런스 확인용 시뮬레이션: 매초 "가격 대비 DPS 증가"가 가장 좋은 것을 산다
        // =====================================================================

        [ContextMenu("클리어 시뮬레이션")]
        public void LogSimulation() => Debug.Log(Simulate(1f) + "\n" + Simulate(0.5f));

        /// <summary>clickEfficiency = 플레이어가 알을 때리는 시간 비율 (1 = 쉬지 않고 홀드)</summary>
        public string Simulate(float clickEfficiency)
        {
            int[] lv = new int[upgrades.Length];
            int[] owned = new int[workers.Length];
            bool[] weaponOwned = new bool[weapons != null ? weapons.Length : 0];
            double money = 0, total = 0;
            int t = 0;
            var log = new StringBuilder();
            log.Append($"[D1 시뮬레이션] 클릭 비율 {clickEfficiency * 100f:0}%\n");

            while (total < eggMaxHp && t < 7200)
            {
                while (true)
                {
                    double baseDps = SimDps(lv, owned, weaponOwned, clickEfficiency);
                    int bestKind = -1, bestIndex = -1;
                    double bestValue = 0, bestCost = 0;

                    for (int i = 0; i < upgrades.Length; i++)
                    {
                        if (!SimCanBuy(lv, i)) continue;
                        double cost = upgrades[i].CostAt(lv[i]);
                        lv[i]++;
                        double gain = SimDps(lv, owned, weaponOwned, clickEfficiency) - baseDps;
                        lv[i]--;
                        if (cost > 0 && gain / cost > bestValue) { bestValue = gain / cost; bestKind = 0; bestIndex = i; bestCost = cost; }
                    }
                    for (int i = 0; i < workers.Length; i++)
                    {
                        if (total < workers[i].unlockDamage) continue;
                        double cost = WorkerPrice(i, owned[i]);
                        owned[i]++;
                        double gain = SimDps(lv, owned, weaponOwned, clickEfficiency) - baseDps;
                        owned[i]--;
                        if (gain / cost > bestValue) { bestValue = gain / cost; bestKind = 1; bestIndex = i; bestCost = cost; }
                    }
                    for (int i = 0; i < weaponOwned.Length; i++)
                    {
                        if (weaponOwned[i]) continue;
                        double cost = weapons[i].price;
                        weaponOwned[i] = true;
                        double gain = SimDps(lv, owned, weaponOwned, clickEfficiency) - baseDps;
                        weaponOwned[i] = false;
                        if (cost > 0 && gain / cost > bestValue) { bestValue = gain / cost; bestKind = 2; bestIndex = i; bestCost = cost; }
                    }
                    if (bestKind < 0 || bestCost > money) break;
                    money -= bestCost;
                    if (bestKind == 0) lv[bestIndex]++;
                    else if (bestKind == 1) owned[bestIndex]++;
                    else weaponOwned[bestIndex] = true;
                }

                double dps = SimDps(lv, owned, weaponOwned, clickEfficiency);
                money += dps;
                total += dps;
                t++;
                if (t % 300 == 0) log.Append($"  {t / 60}분: DPS {BigNumber.Format(dps)}, 누적 {BigNumber.Format(total)}\n");
            }
            log.Append($"  클리어 시간: {t / 60f:0.0}분");
            return log.ToString();
        }

        private bool SimCanBuy(int[] lv, int i)
        {
            if (lv[i] >= upgrades[i].maxLevel) return false;
            // 이동, 점프, 발판 보기는 대미지에 영향이 없어 시뮬레이션에서 제외
            if (i == (int)EggUpgrade.MoveSpeed || i == (int)EggUpgrade.Jump || i == (int)EggUpgrade.Reveal) return false;
            if (i == (int)EggUpgrade.BurningDuration && lv[(int)EggUpgrade.Burning] == 0) return false;
            return true;
        }

        private double SimDps(int[] lv, int[] owned, bool[] weaponOwned, float clickEfficiency)
        {
            float rate = AttackRate(lv[(int)EggUpgrade.AttackSpeed]);
            float best = 1f; // 가진 무기 중 가장 센 것을 든다고 가정
            for (int i = 0; i < weaponOwned.Length; i++)
                if (weaponOwned[i]) best = Mathf.Max(best, weapons[i].damageMultiplier);
            double click = ClickDamage(lv[(int)EggUpgrade.Damage]) * best * rate * clickEfficiency;
            click *= 1 + CritChance(lv[(int)EggUpgrade.Critical]) * (critMultiplier - 1f);
            if (lv[(int)EggUpgrade.Burning] > 0 && rate * burningWindow >= burningHits)
            {
                float d = BurningDuration(lv[(int)EggUpgrade.BurningDuration]);
                click *= 1 + (burningMultiplier - 1f) * d / (d + burningWindow);
            }
            double w = 0;
            for (int i = 0; i < owned.Length; i++) w += WorkerGroupDps(i, owned[i]);
            return click + w;
        }

#if UNITY_EDITOR
        public void EditorInit(EggUpgradeDef[] newUpgrades, EggWorkerDef[] newWorkers, EggWeaponDef[] newWeapons, float range)
        {
            upgrades = newUpgrades;
            workers = newWorkers;
            weapons = newWeapons;
            hitRange = range;
        }
#endif
    }
}
