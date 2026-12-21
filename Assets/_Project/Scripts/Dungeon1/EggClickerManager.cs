using System;
using System.Collections;
using UnityEngine;

namespace MemoryLobby
{
    /// <summary>
    /// 던전 1 거대 알 클리커 진행 관리.
    /// 알을 때린 대미지만큼 돈을 얻고(알바 대미지 포함), 상점과 알바로 성장해 알(기억 용량 1억)을 깬다.
    /// 알이 깨지면 방해 유물이 나타나고 DungeonManager.ClearDungeon() 을 부른다.
    /// </summary>
    public class EggClickerManager : MonoBehaviour
    {
        private const int DungeonNumber = 1;

        [Header("데이터")]
        [SerializeField] private EggClickerConfig config;

        [Header("참조")]
        [SerializeField] private DungeonManager dungeonManager;
        [SerializeField] private FirstPersonController player;
        [SerializeField] private Collider eggCollider;
        [SerializeField] private Transform eggVisual;
        [Tooltip("체력 75%, 50%, 25% 에서 켜지는 금 오브젝트")]
        [SerializeField] private GameObject[] crackStages;
        [Tooltip("알이 깨지면 켜지는 파편")]
        [SerializeField] private GameObject shards;
        [Tooltip("알이 깨진 자리에 나타나는 방해 유물")]
        [SerializeField] private GameObject coverArtifact;
        [SerializeField] private Renderer[] hiddenPlatforms;
        [SerializeField] private DamagePopupPool popups;

        [Header("연출")]
        [SerializeField, Range(0f, 0.2f)] private float punchScale = 0.04f;
        [SerializeField, Range(1f, 30f)] private float punchRecover = 12f;
        [SerializeField, Range(10f, 120f)] private float autoSaveSeconds = 60f;

        private EggClickerSave save;
        private Transform cameraPivot;
        private Vector3 eggBaseScale;
        private float punch;
        private float nextHitTime;
        private float burningUntil;
        private float[] hitTimes;          // 버닝 판정용 최근 타격 시각 (원형 버퍼)
        private int hitCursor;
        private int hitCount;
        private float revealUntil;
        private float revealReadyAt;
        private float autoSaveTimer;
        private double cachedWorkerDps;

        /// <summary>돈, 레벨, 알바 수가 바뀌면 호출 (UI 갱신용)</summary>
        public event Action Changed;

        public EggClickerConfig Config => config;
        public double Money => save.money;
        public double TotalDamage => save.totalDamage;
        public double EggHp => save.eggHp;
        public bool EggBroken => save.eggBroken;
        public double WorkerDps => cachedWorkerDps;
        public bool IsBurning => Time.time < burningUntil;
        public float BurningLeft => Mathf.Max(0f, burningUntil - Time.time);
        public bool HasReveal => Level(EggUpgrade.Reveal) > 0;
        public float RevealCooldownLeft => Mathf.Max(0f, revealReadyAt - Time.time);
        public bool IsRevealing => Time.time < revealUntil;

        public int Level(EggUpgrade u) => save.upgradeLevels[(int)u];
        public int WorkerCount(int index) => save.workerCounts[index];
        public bool IsRoomUnlocked(int index) => save.totalDamage >= config.Workers[index].unlockDamage;

        private void Awake()
        {
            save = SaveSystem.LoadDungeon<EggClickerSave>(GameSession.Slot, DungeonNumber);
            save.Validate();
            if (!save.started)
            {
                save.started = true;
                save.eggHp = config.EggMaxHp;
            }
            // 이미 클리어한 회차면 알은 깨진 상태
            if (GameSession.IsCleared(DungeonNumber)) save.eggBroken = true;

            hitTimes = new float[Mathf.Max(1, config.BurningHits)];
            if (eggVisual != null) eggBaseScale = eggVisual.localScale;
            if (player != null) cameraPivot = player.CameraPivot;
            RecalculateWorkerDps();
        }

        private void Start()
        {
            ApplyMovement();
            SetPlatformsVisible(false);
            ApplyEggState();
            if (coverArtifact != null) coverArtifact.SetActive(save.eggBroken);
            if (!save.eggBroken)
                GameEvents.RaiseToast("좌클릭으로 알을 때리자. 누르고 있으면 계속 때린다. 상점은 입구 카운터.");
            Changed?.Invoke();
        }

        private void Update()
        {
            float dt = Time.deltaTime;

            // 알바: 알이 살아 있으면 대미지, 깨진 뒤에도 파편을 치워 돈은 계속 번다
            if (cachedWorkerDps > 0)
            {
                double amount = cachedWorkerDps * dt;
                save.money += amount;
                if (!save.eggBroken) ApplyDamage(amount);
            }

            if (!GameInput.GameplayBlocked)
            {
                HandleAttack();
                HandleReveal();
            }

            if (revealUntil > 0f && Time.time >= revealUntil)
            {
                revealUntil = 0f;
                SetPlatformsVisible(false);
            }

            // 맞은 알이 살짝 커졌다 돌아온다
            if (eggVisual != null && punch > 0f)
            {
                punch = Mathf.MoveTowards(punch, 0f, punchRecover * punchScale * dt);
                eggVisual.localScale = eggBaseScale * (1f + punch);
            }

            autoSaveTimer += dt;
            if (autoSaveTimer >= autoSaveSeconds)
            {
                autoSaveTimer = 0f;
                Save();
            }
        }

        // ---------------- 공격 ----------------

        private void HandleAttack()
        {
            if (save.eggBroken || cameraPivot == null) return;
            if (!GameInput.Attack.IsPressed()) return;
            if (Time.time < nextHitTime) return;

            Ray ray = new Ray(cameraPivot.position, cameraPivot.forward);
            if (!Physics.Raycast(ray, out RaycastHit hit, config.HitRange, ~0, QueryTriggerInteraction.Ignore)) return;
            if (hit.collider != eggCollider) return;

            float rate = config.AttackRate(Level(EggUpgrade.AttackSpeed));
            nextHitTime = Time.time + 1f / rate;

            double damage = config.ClickDamage(Level(EggUpgrade.Damage));
            bool crit = UnityEngine.Random.value < config.CritChance(Level(EggUpgrade.Critical));
            if (crit) damage *= config.CritMultiplier;
            if (IsBurning) damage *= config.BurningMultiplier;

            RegisterHitForBurning();
            save.money += damage;
            ApplyDamage(damage);
            punch = punchScale;
            if (popups != null) popups.Show(hit.point, damage, crit, IsBurning);
            Changed?.Invoke();
        }

        private void RegisterHitForBurning()
        {
            if (Level(EggUpgrade.Burning) == 0 || IsBurning) return;
            hitTimes[hitCursor] = Time.time;
            hitCursor = (hitCursor + 1) % hitTimes.Length;
            hitCount = Mathf.Min(hitCount + 1, hitTimes.Length);
            if (hitCount < hitTimes.Length) return;

            // 버퍼가 가득 찼을 때 가장 오래된 타격 = 지금 커서 위치
            float oldest = hitTimes[hitCursor];
            if (Time.time - oldest <= config.BurningWindow)
            {
                burningUntil = Time.time + config.BurningDuration(Level(EggUpgrade.BurningDuration));
                hitCount = 0;
                GameEvents.RaiseToast("버닝! 클릭 대미지 2배");
            }
        }

        private void ApplyDamage(double amount)
        {
            if (save.eggBroken) return;
            save.totalDamage += amount;
            save.eggHp -= amount;
            if (save.eggHp <= 0)
            {
                save.eggHp = 0;
                StartCoroutine(BreakEgg());
            }
            ApplyEggState();
        }

        private void ApplyEggState()
        {
            float ratio = (float)(save.eggHp / config.EggMaxHp);
            if (crackStages != null)
            {
                for (int i = 0; i < crackStages.Length; i++)
                {
                    if (crackStages[i] == null) continue;
                    float threshold = 0.75f - 0.25f * i; // 0.75, 0.5, 0.25
                    bool on = !save.eggBroken && ratio <= threshold;
                    if (crackStages[i].activeSelf != on) crackStages[i].SetActive(on);
                }
            }
            if (eggVisual != null && eggVisual.gameObject.activeSelf == save.eggBroken)
                eggVisual.gameObject.SetActive(!save.eggBroken);
            if (eggCollider != null) eggCollider.enabled = !save.eggBroken;
            if (shards != null && shards.activeSelf != save.eggBroken) shards.SetActive(save.eggBroken);
        }

        private IEnumerator BreakEgg()
        {
            if (save.eggBroken) yield break;
            save.eggBroken = true;
            ApplyEggState();
            Save();
            Changed?.Invoke();

            GameEvents.RaiseSubtitle("(알이 깨지며 기억이 흘러나온다)", 2.5f);
            yield return new WaitForSeconds(2.5f);
            GameEvents.RaiseSubtitle("민: 이거 되면 사람들 기억을 살릴 수 있어.", 3.5f);
            yield return new WaitForSeconds(3.5f);

            if (coverArtifact != null) coverArtifact.SetActive(true);
            GameEvents.RaiseToast("깨진 자리에 서류 한 장이 놓여 있다.");
            if (dungeonManager != null) dungeonManager.ClearDungeon();
        }

        // ---------------- 숨은 발판 ----------------

        private void HandleReveal()
        {
            if (!HasReveal || !GameInput.Tab.WasPressedThisFrame()) return;
            if (Time.time < revealReadyAt)
            {
                GameEvents.RaiseToast($"숨은 발판 보기 재사용까지 {RevealCooldownLeft:0}초");
                return;
            }
            revealUntil = Time.time + config.RevealSeconds;
            revealReadyAt = Time.time + config.RevealCooldown;
            SetPlatformsVisible(true);
        }

        private void SetPlatformsVisible(bool visible)
        {
            if (hiddenPlatforms == null) return;
            foreach (Renderer r in hiddenPlatforms)
                if (r != null) r.enabled = visible;
        }

        // ---------------- 구매 ----------------

        public bool CanBuyUpgrade(EggUpgrade u, out double cost, out string reason)
        {
            EggUpgradeDef def = config.Upgrades[(int)u];
            int lv = Level(u);
            cost = def.CostAt(lv);
            reason = null;
            if (lv >= def.maxLevel) { reason = "최대 레벨"; return false; }
            if (u == EggUpgrade.BurningDuration && Level(EggUpgrade.Burning) == 0) { reason = "버닝 필요"; return false; }
            if (save.money < cost) { reason = "돈 부족"; return false; }
            return true;
        }

        public bool TryBuyUpgrade(EggUpgrade u)
        {
            if (!CanBuyUpgrade(u, out double cost, out string reason))
            {
                GameEvents.RaiseToast(reason);
                return false;
            }
            save.money -= cost;
            save.upgradeLevels[(int)u]++;
            if (u == EggUpgrade.MoveSpeed || u == EggUpgrade.Jump) ApplyMovement();
            if (u == EggUpgrade.Reveal) GameEvents.RaiseToast("Tab - 숨은 발판이 잠시 보인다");
            Save();
            Changed?.Invoke();
            return true;
        }

        public double NextWorkerPrice(int index) => config.WorkerPrice(index, save.workerCounts[index]);

        public bool TryHireWorker(int index)
        {
            if (!IsRoomUnlocked(index))
            {
                GameEvents.RaiseToast($"누적 대미지 {BigNumber.Format(config.Workers[index].unlockDamage)} 이 필요하다.");
                return false;
            }
            double price = NextWorkerPrice(index);
            if (save.money < price)
            {
                GameEvents.RaiseToast($"돈이 부족하다. ({BigNumber.Format(price)} 필요)");
                return false;
            }
            save.money -= price;
            save.workerCounts[index]++;
            RecalculateWorkerDps();
            Save();
            Changed?.Invoke();
            return true;
        }

        public double WorkerGroupDps(int index) => config.WorkerGroupDps(index, save.workerCounts[index]);

        private void RecalculateWorkerDps()
        {
            double sum = 0;
            for (int i = 0; i < save.workerCounts.Length && i < config.Workers.Length; i++)
                sum += config.WorkerGroupDps(i, save.workerCounts[i]);
            cachedWorkerDps = sum;
        }

        private void ApplyMovement()
        {
            if (player == null) return;
            player.SpeedMultiplier = config.MoveMultiplier(Level(EggUpgrade.MoveSpeed));
            player.JumpMultiplier = config.JumpMultiplier(Level(EggUpgrade.Jump));
        }

        // ---------------- 저장 ----------------

        public void Save() => SaveSystem.SaveDungeon(GameSession.Slot, DungeonNumber, save);

        private void OnDestroy()
        {
            if (save != null) Save();
        }

        [ContextMenu("테스트 - 돈 +100만")]
        private void TestMoney()
        {
            save.money += 1e6;
            Changed?.Invoke();
        }

        [ContextMenu("테스트 - 알 체력 1000 으로")]
        private void TestAlmostBreak()
        {
            save.eggHp = Math.Min(save.eggHp, 1000);
            ApplyEggState();
        }

        private void OnDrawGizmos()
        {
            if (eggCollider == null || config == null) return;
            Gizmos.color = new Color(1f, 0.6f, 0.2f, 0.3f);
            Gizmos.DrawWireSphere(eggCollider.bounds.center, config.HitRange);
        }

#if UNITY_EDITOR
        public void EditorSetup(EggClickerConfig cfg, DungeonManager manager, FirstPersonController p, Collider egg,
            Transform visual, GameObject[] cracks, GameObject shardRoot, GameObject cover, Renderer[] platforms,
            DamagePopupPool popupPool)
        {
            config = cfg;
            dungeonManager = manager;
            player = p;
            eggCollider = egg;
            eggVisual = visual;
            crackStages = cracks;
            shards = shardRoot;
            coverArtifact = cover;
            hiddenPlatforms = platforms;
            popups = popupPool;
        }
#endif
    }
}
