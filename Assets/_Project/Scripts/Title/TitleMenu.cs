using UnityEngine;
using UnityEngine.UI;

namespace MemoryLobby
{
    /// <summary>타이틀 화면. 새 게임 / 이어하기 / 종료 (저장 슬롯 0 사용)</summary>
    public class TitleMenu : MonoBehaviour
    {
        [SerializeField] private Button newGameButton;
        [SerializeField] private Button continueButton;
        [SerializeField] private Button quitButton;
        [SerializeField, Range(0, 2)] private int saveSlot;

        private void Start()
        {
            GameInput.EnsureInit();
            GameInput.CursorAlwaysFree = true;
            GameInput.RefreshCursor();

            continueButton.interactable = SaveSystem.HasSave(saveSlot);
            newGameButton.onClick.AddListener(OnNewGame);
            continueButton.onClick.AddListener(OnContinue);
            quitButton.onClick.AddListener(OnQuit);
        }

        private void OnDestroy() => GameInput.CursorAlwaysFree = false;

        private void OnNewGame()
        {
            GameSession.NewGame(saveSlot);
            SceneLoader.Load(SceneLoader.Lobby);
        }

        private void OnContinue()
        {
            GameSession.Load(saveSlot);
            SceneLoader.Load(SceneLoader.Lobby);
        }

        private void OnQuit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

#if UNITY_EDITOR
        public void EditorSetup(Button newGame, Button cont, Button quit)
        {
            newGameButton = newGame;
            continueButton = cont;
            quitButton = quit;
        }
#endif
    }
}
