namespace MemoryLobby
{
    /// <summary>E 키로 상호작용할 수 있는 오브젝트</summary>
    public interface IInteractable
    {
        /// <summary>바라볼 때 화면 아래에 표시할 안내 문구</summary>
        string Prompt { get; }

        /// <summary>지금 상호작용 가능한지</summary>
        bool CanInteract { get; }

        void Interact(PlayerInteractor interactor);
    }
}
