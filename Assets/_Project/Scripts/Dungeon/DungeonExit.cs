using UnityEngine;

namespace MemoryLobby
{
    /// <summary>던전 출구. E 를 누르면 로비로 돌아간다.</summary>
    public class DungeonExit : MonoBehaviour, IInteractable
    {
        public string Prompt => "E - 로비로 돌아가기";
        public bool CanInteract => true;

        public void Interact(PlayerInteractor interactor)
        {
            if (!GameEvents.RaiseLeaveDungeon())
            {
                GameSession.Save();
                SceneLoader.Load(SceneLoader.Lobby);
            }
        }
    }
}
