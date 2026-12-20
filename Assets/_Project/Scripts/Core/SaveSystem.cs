using System.IO;
using UnityEngine;

namespace MemoryLobby
{
    /// <summary>
    /// JSON 저장 시스템. 슬롯 3개, 파일은 Application.persistentDataPath 에 저장한다.
    /// 전체 진행: slot0_game.json / 던전별 진행: slot0_dungeon1.json
    /// </summary>
    public static class SaveSystem
    {
        public const int SlotCount = 3;

        private static string Folder => Application.persistentDataPath;
        private static string GamePath(int slot) => Path.Combine(Folder, $"slot{slot}_game.json");
        private static string DungeonPath(int slot, int dungeon) => Path.Combine(Folder, $"slot{slot}_dungeon{dungeon}.json");

        public static bool HasSave(int slot) => File.Exists(GamePath(slot));

        public static GameSaveData LoadGame(int slot)
        {
            string path = GamePath(slot);
            GameSaveData data = null;
            if (File.Exists(path))
            {
                try
                {
                    data = JsonUtility.FromJson<GameSaveData>(File.ReadAllText(path));
                }
                catch (System.Exception e)
                {
                    Debug.LogWarning($"[SaveSystem] 저장 파일을 읽지 못했습니다: {path}\n{e.Message}");
                }
            }
            if (data == null) data = new GameSaveData();
            data.Validate();
            return data;
        }

        public static void SaveGame(int slot, GameSaveData data)
        {
            Directory.CreateDirectory(Folder);
            File.WriteAllText(GamePath(slot), JsonUtility.ToJson(data, true));
        }

        /// <summary>던전별 진행 데이터 불러오기. 없으면 새로 만든다.</summary>
        public static T LoadDungeon<T>(int slot, int dungeon) where T : class, new()
        {
            string path = DungeonPath(slot, dungeon);
            if (!File.Exists(path)) return new T();
            try
            {
                return JsonUtility.FromJson<T>(File.ReadAllText(path)) ?? new T();
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[SaveSystem] 던전 저장 파일을 읽지 못했습니다: {path}\n{e.Message}");
                return new T();
            }
        }

        public static void SaveDungeon<T>(int slot, int dungeon, T data)
        {
            Directory.CreateDirectory(Folder);
            File.WriteAllText(DungeonPath(slot, dungeon), JsonUtility.ToJson(data, true));
        }

        /// <summary>슬롯의 모든 파일 삭제 (새 게임)</summary>
        public static void DeleteSlot(int slot)
        {
            if (File.Exists(GamePath(slot))) File.Delete(GamePath(slot));
            for (int d = 1; d <= GameSaveData.DungeonCount; d++)
            {
                string path = DungeonPath(slot, d);
                if (File.Exists(path)) File.Delete(path);
            }
        }
    }
}
