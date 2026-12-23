using System;

namespace MemoryLobby
{
    /// <summary>던전 1 진행 저장 데이터 (slot{n}_dungeon1.json)</summary>
    [Serializable]
    public class EggClickerSave
    {
        public const int UpgradeCount = 8;
        public const int WorkerCount = 12;
        public const int WeaponCount = 3;

        public bool started;                             // 처음 들어왔는지 (체력 초기화용)
        public double eggHp;                             // 남은 기억 용량
        public double money;
        public double totalDamage;                       // 누적 대미지 (알바 방 해금 기준)
        public int[] upgradeLevels = new int[UpgradeCount];
        public int[] workerCounts = new int[WorkerCount];
        public bool eggBroken;
        public bool[] roomOpened = new bool[WorkerCount];   // 플레이어가 벽을 밀어 올린 알바 방
        public bool secretOpened;                           // 알 방 위쪽 비밀방 벽
        public bool[] weapons = new bool[WeaponCount];      // 인벤토리: 보유 무기
        public int equippedWeapon = -1;                     // 장착 무기 (-1 = 맨손)

        public void Validate()
        {
            roomOpened = Fit(roomOpened, WorkerCount);
            weapons = Fit(weapons, WeaponCount);
            if (equippedWeapon >= WeaponCount || (equippedWeapon >= 0 && !weapons[equippedWeapon])) equippedWeapon = -1;
            if (upgradeLevels == null || upgradeLevels.Length != UpgradeCount)
            {
                var fixedLv = new int[UpgradeCount];
                if (upgradeLevels != null) Array.Copy(upgradeLevels, fixedLv, Math.Min(upgradeLevels.Length, UpgradeCount));
                upgradeLevels = fixedLv;
            }
            if (workerCounts == null || workerCounts.Length != WorkerCount)
            {
                var fixedW = new int[WorkerCount];
                if (workerCounts != null) Array.Copy(workerCounts, fixedW, Math.Min(workerCounts.Length, WorkerCount));
                workerCounts = fixedW;
            }
        }

        private static bool[] Fit(bool[] src, int length)
        {
            if (src != null && src.Length == length) return src;
            var dst = new bool[length];
            if (src != null) Array.Copy(src, dst, Math.Min(src.Length, length));
            return dst;
        }
    }
}
