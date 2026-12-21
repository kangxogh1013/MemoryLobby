using System;

namespace MemoryLobby
{
    /// <summary>던전 1 진행 저장 데이터 (slot{n}_dungeon1.json)</summary>
    [Serializable]
    public class EggClickerSave
    {
        public const int UpgradeCount = 8;
        public const int WorkerCount = 12;

        public bool started;                             // 처음 들어왔는지 (체력 초기화용)
        public double eggHp;                             // 남은 기억 용량
        public double money;
        public double totalDamage;                       // 누적 대미지 (알바 방 해금 기준)
        public int[] upgradeLevels = new int[UpgradeCount];
        public int[] workerCounts = new int[WorkerCount];
        public bool eggBroken;

        public void Validate()
        {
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
    }
}
