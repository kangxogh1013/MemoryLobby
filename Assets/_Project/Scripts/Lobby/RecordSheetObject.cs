using System.Text;
using UnityEngine;

namespace MemoryLobby
{
    /// <summary>
    /// 로비 기록지. 기본 문구에 클리어한 던전의 문구를 이어 붙여 보여 준다.
    /// 진실 유물을 가져온 던전은 진실 문구, 그 외에는 방해 문구.
    /// </summary>
    public class RecordSheetObject : MonoBehaviour, IInteractable
    {
        public string Prompt => "E - 기록지 읽기";
        public bool CanInteract => true;

        public void Interact(PlayerInteractor interactor)
        {
            GameEvents.RaiseRecordSheetOpened(Compose());
        }

        public static string Compose()
        {
            GameDatabase db = GameSession.Database;
            if (db == null) return "";

            var sb = new StringBuilder(db.RecordSheetBase);
            bool header = false;
            for (int n = 1; n <= GameSaveData.ArtifactDungeonCount; n++)
            {
                if (!GameSession.IsCleared(n)) continue;
                DungeonData dungeon = db.GetDungeon(n);
                if (dungeon == null) continue;

                if (!header)
                {
                    sb.Append("\n\n- 복원 기록 -");
                    header = true;
                }
                ArtifactData carried = GameSession.GetCarried(n);
                bool truth = carried != null && carried.Type == ArtifactType.Truth;
                sb.Append('\n').Append(truth ? dungeon.RecordLineTruth : dungeon.RecordLineCover);
            }
            return sb.ToString();
        }
    }
}
