using UnityEngine;

namespace MemoryLobby
{
    /// <summary>
    /// 현재 플레이 중인 저장 슬롯과 진행 규칙(게이트 해금, 유물 반출)을 다룬다.
    /// </summary>
    public static class GameSession
    {
        private static GameSaveData data;
        private static GameDatabase database;

        public static int Slot { get; private set; }

        /// <summary>로비에 도착했을 때 보여 줄 알림 (던전에서 넘겨줌)</summary>
        public static string PendingLobbyMessage { get; set; }

        public static GameSaveData Data
        {
            get
            {
                if (data == null) Load(Slot);
                return data;
            }
        }

        public static GameDatabase Database
        {
            get
            {
                if (database == null)
                {
                    database = Resources.Load<GameDatabase>("GameDatabase");
                    if (database == null)
                        Debug.LogError("[GameSession] Resources/GameDatabase 가 없습니다. 메뉴 LOBBY > 전체 생성 을 먼저 실행하세요.");
                }
                return database;
            }
        }

        public static void Load(int slot)
        {
            Slot = Mathf.Clamp(slot, 0, SaveSystem.SlotCount - 1);
            data = SaveSystem.LoadGame(Slot);
        }

        public static void NewGame(int slot)
        {
            Slot = Mathf.Clamp(slot, 0, SaveSystem.SlotCount - 1);
            SaveSystem.DeleteSlot(Slot);
            data = new GameSaveData();
            Save();
        }

        public static void Save() => SaveSystem.SaveGame(Slot, Data);

        public static bool IsCleared(int dungeon) =>
            dungeon >= 1 && dungeon <= GameSaveData.DungeonCount && Data.cleared[dungeon - 1];

        /// <summary>던전 1~5에서 모은 기억 조각 수</summary>
        public static int FragmentsFromDungeons
        {
            get
            {
                int count = 0;
                for (int i = 0; i < GameSaveData.ArtifactDungeonCount; i++)
                    if (Data.cleared[i]) count++;
                return count;
            }
        }

        /// <summary>전체 기억 조각 수 (던전 6 최종 퍼즐 포함, 최대 6)</summary>
        public static int TotalFragments => FragmentsFromDungeons + (Data.cleared[5] ? 1 : 0);

        public static int CarriedCount
        {
            get
            {
                int count = 0;
                foreach (string id in Data.carriedArtifactIds)
                    if (!string.IsNullOrEmpty(id)) count++;
                return count;
            }
        }

        public static int CountCarried(ArtifactType type)
        {
            int count = 0;
            for (int d = 1; d <= GameSaveData.ArtifactDungeonCount; d++)
            {
                ArtifactData a = GetCarried(d);
                if (a != null && a.Type == type) count++;
            }
            return count;
        }

        /// <summary>기획서 3-3 게이트 해금 조건</summary>
        public static bool IsUnlocked(int dungeon)
        {
            switch (dungeon)
            {
                case 1: return true;
                case 2: return IsCleared(1);
                case 3:
                case 4: return IsCleared(2);
                case 5: return IsCleared(3) && IsCleared(4);
                case 6: return FragmentsFromDungeons >= 5 && CarriedCount >= 5;
                default: return false;
            }
        }

        public static string LockReason(int dungeon)
        {
            switch (dungeon)
            {
                case 2: return "던전 1을 먼저 클리어해야 열린다.";
                case 3:
                case 4: return "던전 2를 먼저 클리어해야 열린다.";
                case 5: return "던전 3과 던전 4를 모두 클리어해야 열린다.";
                case 6:
                    if (FragmentsFromDungeons < 5) return $"기억 조각 5개가 필요하다. (현재 {FragmentsFromDungeons}개)";
                    return $"던전 1~5에서 유물을 하나씩 가져와야 한다. (현재 {CarriedCount}개)";
                default: return "아직 열 수 없다.";
            }
        }

        public static ArtifactData GetCarried(int dungeon)
        {
            if (dungeon < 1 || dungeon > GameSaveData.ArtifactDungeonCount || Database == null) return null;
            return Database.FindArtifact(Data.carriedArtifactIds[dungeon - 1]);
        }

        public static void SetCarried(int dungeon, ArtifactData artifact)
        {
            if (dungeon < 1 || dungeon > GameSaveData.ArtifactDungeonCount) return;
            Data.carriedArtifactIds[dungeon - 1] = artifact != null ? artifact.Id : "";
            GameEvents.RaiseArtifactChanged(dungeon, artifact);
        }

        public static void MarkCleared(int dungeon)
        {
            if (dungeon < 1 || dungeon > GameSaveData.DungeonCount) return;
            Data.cleared[dungeon - 1] = true;
            GameEvents.RaiseDungeonCleared(dungeon);
        }

        /// <summary>찾은 민의 쪽지 수</summary>
        public static int NotesFoundCount
        {
            get
            {
                int count = 0;
                foreach (bool found in Data.notesFound)
                    if (found) count++;
                return count;
            }
        }

        public static bool IsNoteFound(int index) =>
            index >= 0 && index < GameSaveData.NoteCount && Data.notesFound[index];

        public static void MarkNoteFound(int index)
        {
            if (index < 0 || index >= GameSaveData.NoteCount) return;
            Data.notesFound[index] = true;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            data = null;
            database = null;
            Slot = 0;
            PendingLobbyMessage = null;
        }
    }
}
