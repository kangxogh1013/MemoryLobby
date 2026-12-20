using UnityEngine;

namespace MemoryLobby
{
    /// <summary>
    /// [개발용] 던전 6 방 퍼즐을 바로 완료하고 열쇠를 얻는 버튼.
    /// 실제 퍼즐을 만들면 퍼즐 완료 시 GameSession.Data.puzzleSolved[index] = true 로 바꾼다.
    /// </summary>
    public class DevPuzzleButton : MonoBehaviour, IInteractable
    {
        [SerializeField, Range(0, 4)] private int roomIndex;

        private bool Solved => GameSession.Data.puzzleSolved[roomIndex];

        public string Prompt => Solved ? "열쇠를 이미 얻었다" : "E - [개발용] 퍼즐 완료";
        public bool CanInteract => true;

        public void Interact(PlayerInteractor interactor)
        {
            if (Solved) return;
            GameSession.Data.puzzleSolved[roomIndex] = true;
            GameSession.Save();
            GameEvents.RaiseToast($"{roomIndex + 1}번 방의 열쇠를 얻었다. 문에 열쇠와 유물을 넣자.");
        }

#if UNITY_EDITOR
        public void EditorSetup(int index) => roomIndex = index;
#endif
    }
}
