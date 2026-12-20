using UnityEngine;

namespace MemoryLobby
{
    /// <summary>
    /// [개발용] 아직 게임 로직이 없는 던전을 바로 클리어하는 버튼.
    /// 각 던전의 실제 게임을 만들면 이 오브젝트를 지우고, 게임 로직에서 DungeonManager.ClearDungeon() 을 호출한다.
    /// </summary>
    public class DevClearSwitch : MonoBehaviour, IInteractable
    {
        [SerializeField] private DungeonManager manager;

        public string Prompt => "E - [개발용] 던전 클리어";
        public bool CanInteract => manager != null;

        public void Interact(PlayerInteractor interactor) => manager.ClearDungeon();

#if UNITY_EDITOR
        public void EditorSetup(DungeonManager owner) => manager = owner;
#endif
    }
}
