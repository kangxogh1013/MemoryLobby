using System;
using System.Collections;
using UnityEngine;

namespace MemoryLobby
{
    /// <summary>
    /// 던전 1 거대 알 클리커 진행 관리.
    /// 알을 때린 대미지만큼 돈을 얻고(알바 대미지 포함), 상점과 알바, 무기로 성장해 알(기억 용량 1억)을 깬다.
    /// 체력이 줄면 금이 간 알 재질로 바뀌고, 0 이 되면 껍질 파편이 터져 흩어진 뒤 클리어된다.
    /// </summary>
    public class EggClickerManager : MonoBehaviour
    {
        private const int DungeonNumber = 1;

        [Header("데이터")]
        [SerializeField] private EggClickerConfig config;

        [Header("참조")]
        [SerializeField] private DungeonManager dungeonManager;
        [SerializeField] private FirstPersonController player;
        [SerializeField] private FirstPersonHands hands;
        [SerializeField] private Collider eggCollider;
        [SerializeField] private Renderer eggRenderer;
        [Tooltip("0 = 멀쩡함, 1~3 = 체력 75/50/25% 아래에서 쓰는 금 간 재질")]
        [SerializeField] private Material[] crackMaterials;
        [Tooltip("알이 터질 때 날아가는 껍질 파편")]
        [SerializeField] private Rigidbody[] fragments;
        [SerializeField] private ParticleSystem crackDust;
        [SerializeField] private ParticleSystem burstDust;
        [SerializeField] private Light burstLight;
        [Tooltip("알이 깨진 자리에 나타나는 방해 유물")]
        [SerializeField] private GameObject coverArtifact;
        [SerializeField] private Renderer[] hiddenPlatforms;
        [Tooltip("알 방 위쪽 비밀방 벽 (진실 유물과 쪽지가 안에 있다)")]
        [SerializeField] private RisingDoor secretDoor;
        [SerializeField] private DamagePopupPool popups;

        [Header("연출")]
        [SerializeField, Range(0f, 0.2f)] private float punchScale = 0.03f;
        [SerializeField, Range(1f, 30f)] private float punchRecover = 12f;
        [SerializeField, Range(100f, 3000f)] private float burstForce = 900f;
        [SerializeField, Range(10f, 120f)] private float autoSaveSeconds = 60f;

        private EggClickerSave save;
        private Transform cameraPivot;
        private Transform eggVisual;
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
        private int crackStage = -1;

        /// <summary>돈, 레벨, 알바 수, 무기가 바뀌면 호출 (UI 갱신용)</summary>
        public event Action Changed;
        /// <summary>알바를 고용했을 때 (방 번호)</summary>
        public event Action<int> WorkerHired;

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
        public int EquippedWeapon => save.equippedWeapon;

        public int Level(EggUpgrade u) => save.upgradeLevels[(int)u];
        public int WorkerCount(int index) => save.workerCounts[index];
        public bool IsRoomUnlocked(int index) => save.totalDamage >= config.Workers[index].unlockDamage;
        public bool IsRoomOpened(int index) => save.roomOpened[index];
        public bool HasWeapon(int index) => index >= 0 && index < save.weapons.Length && save.weapons[index];

        private void Awake()
        {
            save = SaveSystem.LoadDungeon<EggClickerSave>(GameSession.Slot, DungeonNumber);
            save.Validate();
            if (!save.started)
            {
                save.started = true;
                save.eggHp = config.EggMaxHp;
            }
            if (GameSession.IsCleared(DungeonNumber)) save.eggBroken = true;

            hitTimes = new float[Mathf.Max(1, config.BurningHits)];
            if (eggRenderer != null)
            {
                eggVisual = eggRenderer.transform;
                eggBaseScale = eggVisual.localScale;
            }
            if (player != null) cameraPivot = player.CameraPivot;
            RecalculateWorkerDps();
        }

        private void Start()
        {
            ApplyMovement();
            SetPlatformsVisible(false);
            if (hands != null) hands.Equip(save.equippedWeapon);

            // 비밀방 벽: 처음부터 밀어 올릴 수 있다 (발판으로 올라가는 게 어려움)
            if (secretDoor != null)
            {
                if (save.secretOpened) secretDoor.SetOpenImmediate();
                else secretDoor.SetLocked(false, "");
                secretDoor.Opened += OnSecretOpened;
            }

            if (save.eggBroken) ShowBrokenImmediate();
            else ApplyCrackStage(false);
            if (coverArtifact != null) coverArtifact.SetActive(save.eggBroken);

            if (!save.eggBroken)
                GameEvents.RaiseToast("가까이 가서 좌클릭으로 알을 때리자. 상점은 입구 카운터, 인벤토리는 I.");
            Changed?.Invoke();
        }

        private void OnDestroy()
        {
            if (secretDoor != null) secretDoor.Opened -= OnSecretOpened;
            if (save != null) Save();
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
                HandleHotkeys();
            }

            if (revealUntil > 0f && Time.time >= revealUntil)
            {
                revealUntil = 0f;
                SetPlatformsVisible(false);
            }

            if (eggVisual != null && punch > 0f)
            {
                punch = Mathf.MoveTowards(punch, 0f, punchRecover * punchScale * dt);
                eggVisual.localScale = eggBaseScale * (1f + punch);
            }

            if (burstLight != null && burstLight.intensity > 0f)
                burstLight.intensity = Mathf.MoveTowards(burstLight.intensity, 0f, 12f * dt);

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
            if (cameraPivot == null || !GameInput.Attack.IsPressed()) return;
            if (Time.time < nextHitTime) return;

            float rate = config.AttackRate(Level(EggUpgrade.AttackSpeed));
            nextHitTime = Time.time + 1f / rate;
            if (hands != null) hands.Swing(); // 허공에 휘둘러도 손은 움직인다

            if (save.eggBroken) return;
            var ray = new Ray(cameraPivot.position, cameraPivot.forward);
            // 적당히 가까이 가야 맞는다 (멀리서 때리기 방지)
            if (!Physics.Raycast(ray, out RaycastHit hit, config.HitRange, ~0, QueryTriggerInteraction.Ignore)) return;
            if (hit.collider != eggCollider) return;

            double damage = config.ClickDamage(Level(EggUpgrade.Damage)) * config.WeaponMultiplier(save.equippedWeapon);
            bool crit = UnityEngine.Random.value < config.CritChance(Level(EggUpgrade.Critical));
            if (crit) damage *= config.CritMultiplier;
            if (IsBurning) damage *= config.BurningMultiplier;

            RegisterHitForBurning();
            save.money += damage;
            ApplyDamage(damage);
            punch = punchScale;
            CameraShake.Shake(crit ? 0.025f : 0.008f, 0.1f);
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
                return;
            }
            ApplyCrackStage(true);
        }

        /// <summary>체력 비율에 맞는 금 단계 재질. 단계가 올라갈 때만 연출한다.</summary>
        private void ApplyCrackStage(bool withEffect)
        {
            float ratio = (float)(save.eggHp / config.EggMaxHp);
            int stage = ratio > 0.75f ? 0 : ratio > 0.5f ? 1 : ratio > 0.25f ? 2 : 3;
            if (stage == crackStage) return;
            bool up = stage > crackStage && crackStage >= 0;
            crackStage = stage;
            if (eggRenderer != null && crackMaterials != null && stage < crackMaterials.Length && crackMaterials[stage] != null)
                eggRenderer.sharedMaterial = crackMaterials[stage];
            if (withEffect && up)
            {
                CameraShake.Shake(0.06f + stage * 0.02f, 0.5f);
                if (crackDust != null) crackDust.Play();
                GameEvents.RaiseToast(stage == 3 ? "알이 곧 깨질 것 같다!" : "쩍... 알에 금이 갔다.");
            }
        }

        private IEnumerator BreakEgg()
        {
            if (save.eggBroken) yield break;
            save.eggBroken = true;
            Save();
            Changed?.Invoke();

            // 터지기 직전: 크게 흔들리며 부풀어 오른다
            GameInput.PushCinematic();
            CameraShake.Shake(0.12f, 1.2f);
            float t = 0f;
            while (t < 1f && eggVisual != null)
            {
                t += Time.deltaTime;
                eggVisual.localScale = eggBaseScale * (1f + 0.06f * t + Mathf.Sin(t * 50f) * 0.01f);
                yield return null;
            }

            Explode();
            GameInput.PopCinematic();
            GameEvents.RaiseSubtitle("(알이 터지며 기억이 흘러나온다)", 2.5f);
            yield return new WaitForSeconds(2.8f);
            GameEvents.RaiseSubtitle("민: 이거 되면 사람들 기억을 살릴 수 있어.", 3.5f);
            yield return new WaitForSeconds(3.5f);

            if (coverArtifact != null) coverArtifact.SetActive(true);
            GameEvents.RaiseToast("깨진 자리에 서류 한 장이 놓여 있다.");
            if (dungeonManager != null) dungeonManager.ClearDungeon();
        }

        /// <summary>알을 숨기고 껍질 파편을 바깥으로 날린다</summary>
        private void Explode()
        {
            Vector3 center = eggVisual != null ? eggVisual.position : transform.position;
            HideEgg();
            if (fragments != null)
            {
                foreach (Rigidbody rb in fragments)
                {
                    if (rb == null) continue;
                    rb.gameObject.SetActive(true);
                    rb.isKinematic = false;
                    rb.AddExplosionForce(burstForce, center + Vector3.down * 1.5f, 14f, 0.6f, ForceMode.Impulse);
                    rb.AddTorque(UnityEngine.Random.insideUnitSphere * 30f, ForceMode.Impulse);
                }
            }
            if (burstDust != null) burstDust.Play();
            if (burstLight != null) burstLight.intensity = 9f;
            CameraShake.Shake(0.2f, 1f);
        }

        /// <summary>이미 깨진 회차: 파편은 바닥에 떨어진 채로</summary>
        private void ShowBrokenImmediate()
        {
            HideEgg();
            if (fragments == null) return;
            foreach (Rigidbody rb in fragments)
            {
                if (rb == null) continue;
                rb.gameObject.SetActive(true);
                rb.isKinematic = false; // 제자리에서 떨어져 바닥에 쌓인다
            }
        }

        private void HideEgg()
        {
            if (eggVisual != null) eggVisual.gameObject.SetActive(false);
            if (eggCollider != null) eggCollider.enabled = false;
        }

        // ---------------- 숨은 발판, 비밀방 ----------------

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

        private void OnSecretOpened()
        {
            save.secretOpened = true;
            Save();
            GameEvents.RaiseToast("벽 뒤에 작은 방이 있다.");
        }

        // ---------------- 무기, 인벤토리 ----------------

        private void HandleHotkeys()
        {
            if (GameInput.Slot1.WasPressedThisFrame()) ToggleEquip(0);
            else if (GameInput.Slot2.WasPressedThisFrame()) ToggleEquip(1);
            else if (GameInput.Slot3.WasPressedThisFrame()) ToggleEquip(2);
        }

        /// <summary>같은 무기를 다시 고르면 맨손</summary>
        public void ToggleEquip(int index)
        {
            if (!HasWeapon(index))
            {
                GameEvents.RaiseToast("아직 없는 무기다. 상점에서 살 수 있다.");
                return;
            }
            Equip(save.equippedWeapon == index ? -1 : index);
        }

        public void Equip(int index)
        {
            if (index >= 0 && !HasWeapon(index)) return;
            save.equippedWeapon = index;
            if (hands != null) hands.Equip(index);
            Changed?.Invoke();
        }

        public bool CanBuyWeapon(int index, out string reason)
        {
            reason = null;
            if (HasWeapon(index)) { reason = "보유 중"; return false; }
            if (save.money < config.Weapons[index].price) { reason = "돈 부족"; return false; }
            return true;
        }

        public bool TryBuyWeapon(int index)
        {
            if (!CanBuyWeapon(index, out string reason))
            {
                GameEvents.RaiseToast(reason);
                return false;
            }
            save.money -= config.Weapons[index].price;
            save.weapons[index] = true;
            Equip(index);
            GameEvents.RaiseToast($"{config.Weapons[index].name} 을(를) 인벤토리에 넣고 손에 들었다. ({index + 1} / I)");
            Save();
            return true;
        }

        // ---------------- 업그레이드, 알바 ----------------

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

        /// <summary>방 벽을 밀어 올렸을 때 (WorkerRoom 이 부른다)</summary>
        public void MarkRoomOpened(int index)
        {
            save.roomOpened[index] = true;
            Save();
            Changed?.Invoke();
        }

        public bool TryHireWorker(int index)
        {
            if (!IsRoomOpened(index)) return false;
            double price = NextWorkerPrice(index);
            if (save.money < price)
            {
                GameEvents.RaiseToast($"돈이 부족하다. ({BigNumber.Format(price)}원 필요)");
                return false;
            }
            save.money -= price;
            save.workerCounts[index]++;
            RecalculateWorkerDps();
            Save();
            WorkerHired?.Invoke(index);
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

        public void Save() => SaveSystem.SaveDungeon(GameSession.Slot, DungeonNumber, save);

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
            ApplyCrackStage(true);
        }

        private void OnDrawGizmos()
        {
            if (eggCollider == null || config == null) return;
            Gizmos.color = new Color(1f, 0.6f, 0.2f, 0.3f);
            Gizmos.DrawWireSphere(eggCollider.bounds.center, eggCollider.bounds.extents.magnitude * 0.6f + config.HitRange);
        }

#if UNITY_EDITOR
        public void EditorSetup(EggClickerConfig cfg, DungeonManager manager, FirstPersonController p, FirstPersonHands h,
            Collider egg, Renderer eggRend, Material[] cracks, Rigidbody[] frags, ParticleSystem crackFx, ParticleSystem burstFx,
            Light flash, GameObject cover, Renderer[] platforms, RisingDoor secret, DamagePopupPool popupPool)
        {
            config = cfg;
            dungeonManager = manager;
            player = p;
            hands = h;
            eggCollider = egg;
            eggRenderer = eggRend;
            crackMaterials = cracks;
            fragments = frags;
            crackDust = crackFx;
            burstDust = burstFx;
            burstLight = flash;
            coverArtifact = cover;
            hiddenPlatforms = platforms;
            secretDoor = secret;
            popups = popupPool;
        }
#endif
    }
}
