using TMPro;
using UnityEngine;

namespace MemoryLobby
{
    /// <summary>
    /// 로비의 던전 게이트. 이름과 목표를 표시하고, 해금되면 E 로 입장한다.
    /// 던전 6은 입장 전에 선택 확정 경고를 띄운다.
    /// </summary>
    public class GateController : MonoBehaviour, IInteractable
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        [Header("설정")]
        [SerializeField, Range(1, 6)] private int dungeonNumber = 1;
        [SerializeField] private Renderer portalRenderer;
        [SerializeField] private TextMeshPro label;

        [Header("색상")]
        [SerializeField] private Color lockedColor = new Color(0.35f, 0.35f, 0.38f);
        [SerializeField, Range(0f, 5f)] private float unlockedGlow = 1.6f;

        private DungeonData data;
        private MaterialPropertyBlock block;

        private bool Unlocked => GameSession.IsUnlocked(dungeonNumber);

        public string Prompt
        {
            get
            {
                if (data == null) return "";
                return Unlocked ? $"E - {data.DisplayName} 입장" : $"{data.DisplayName} - 잠김";
            }
        }

        public bool CanInteract => data != null;

        private void OnEnable()
        {
            GameEvents.DungeonCleared += OnProgress;
            GameEvents.ArtifactChanged += OnArtifact;
        }

        private void OnDisable()
        {
            GameEvents.DungeonCleared -= OnProgress;
            GameEvents.ArtifactChanged -= OnArtifact;
        }

        private void Start()
        {
            data = GameSession.Database != null ? GameSession.Database.GetDungeon(dungeonNumber) : null;
            Refresh();
        }

        private void OnProgress(int dungeon) => Refresh();
        private void OnArtifact(int dungeon, ArtifactData artifact) => Refresh();

        public void Interact(PlayerInteractor interactor)
        {
            if (!Unlocked)
            {
                GameEvents.RaiseToast(GameSession.LockReason(dungeonNumber));
                return;
            }

            if (dungeonNumber == 6 && !GameSession.Data.dungeon6Locked)
            {
                GameEvents.RaiseConfirm(
                    "이 문을 지나면 가져온 기억을 바꿀 수 없습니다.\n던전 1~5의 유물 선택이 확정됩니다.\n\n들어가시겠습니까?",
                    () =>
                    {
                        GameSession.Data.dungeon6Locked = true;
                        Enter();
                    },
                    null);
                return;
            }

            Enter();
        }

        private void Enter()
        {
            GameSession.Save();
            SceneLoader.Load(data.SceneName);
        }

        private void Refresh()
        {
            if (data == null) return;
            bool unlocked = Unlocked;
            bool cleared = GameSession.IsCleared(dungeonNumber);

            if (label != null)
            {
                string state = cleared ? "\n<size=60%>- 복원됨 -</size>" : unlocked ? "" : "\n<size=60%>잠김</size>";
                label.text = $"{dungeonNumber}. {data.DisplayName}\n<size=65%>{data.GoalText}</size>{state}";
                label.color = unlocked ? Color.black : new Color(0.45f, 0.45f, 0.45f);
            }

            if (portalRenderer != null)
            {
                if (block == null) block = new MaterialPropertyBlock();
                Color c = unlocked ? data.ThemeColor : lockedColor;
                if (cleared) c = Color.Lerp(c, Color.white, 0.5f);
                portalRenderer.GetPropertyBlock(block);
                block.SetColor(BaseColorId, c);
                block.SetColor(EmissionId, unlocked ? c * unlockedGlow : Color.black);
                portalRenderer.SetPropertyBlock(block);
            }
        }

#if UNITY_EDITOR
        public void EditorSetup(int number, Renderer portal, TextMeshPro text)
        {
            dungeonNumber = number;
            portalRenderer = portal;
            label = text;
        }
#endif
    }
}
