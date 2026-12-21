using UnityEngine;
using UnityEngine.InputSystem;

namespace MemoryLobby
{
    /// <summary>
    /// New Input System 액션을 코드로 만들어 쓰는 입력 모음.
    /// UI 창이 열리면 PushBlock 으로 플레이 입력을 막고 커서를 풀어 준다.
    /// </summary>
    public static class GameInput
    {
        public static InputAction Move { get; private set; }      // WASD
        public static InputAction Look { get; private set; }      // 마우스 이동량
        public static InputAction Jump { get; private set; }      // Space
        public static InputAction Sprint { get; private set; }    // Shift
        public static InputAction Interact { get; private set; }  // E
        public static InputAction Attack { get; private set; }    // 좌클릭
        public static InputAction Tab { get; private set; }       // Tab
        public static InputAction Pause { get; private set; }     // Esc

        private static bool initialized;
        private static int blockCount;   // 플레이 입력을 막고 있는 UI 개수

        /// <summary>타이틀, 엔딩처럼 커서가 항상 보여야 하는 씬에서 true</summary>
        public static bool CursorAlwaysFree { get; set; }

        public static bool GameplayBlocked => blockCount > 0;

        /// <summary>
        /// 마지막으로 입력 차단이 모두 풀린 프레임. UI 를 닫은 키(E)가 같은 프레임에
        /// 다시 상호작용으로 처리되지 않게 할 때 쓴다.
        /// </summary>
        public static int UnblockedFrame { get; private set; } = -1;
        public static bool JustUnblocked => UnblockedFrame == Time.frameCount;

        public static void EnsureInit()
        {
            if (initialized) return;
            initialized = true;

            Move = new InputAction("Move", InputActionType.Value);
            Move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");

            Look = new InputAction("Look", InputActionType.Value, "<Mouse>/delta");
            Jump = new InputAction("Jump", InputActionType.Button, "<Keyboard>/space");
            Sprint = new InputAction("Sprint", InputActionType.Button, "<Keyboard>/leftShift");
            Interact = new InputAction("Interact", InputActionType.Button, "<Keyboard>/e");
            Attack = new InputAction("Attack", InputActionType.Button, "<Mouse>/leftButton");
            Tab = new InputAction("Tab", InputActionType.Button, "<Keyboard>/tab");
            Pause = new InputAction("Pause", InputActionType.Button, "<Keyboard>/escape");

            Move.Enable();
            Look.Enable();
            Jump.Enable();
            Sprint.Enable();
            Interact.Enable();
            Attack.Enable();
            Tab.Enable();
            Pause.Enable();
        }

        public static void PushBlock()
        {
            blockCount++;
            RefreshCursor();
        }

        public static void PopBlock()
        {
            blockCount = Mathf.Max(0, blockCount - 1);
            if (blockCount == 0) UnblockedFrame = Time.frameCount;
            RefreshCursor();
        }

        /// <summary>씬이 바뀔 때 남아 있던 차단을 모두 해제</summary>
        public static void ResetBlocks()
        {
            blockCount = 0;
            RefreshCursor();
        }

        public static void RefreshCursor()
        {
            bool free = blockCount > 0 || CursorAlwaysFree;
            Cursor.lockState = free ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = free;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            if (initialized)
            {
                Move?.Dispose();
                Look?.Dispose();
                Jump?.Dispose();
                Sprint?.Dispose();
                Interact?.Dispose();
                Attack?.Dispose();
                Tab?.Dispose();
                Pause?.Dispose();
            }
            initialized = false;
            blockCount = 0;
            CursorAlwaysFree = false;
        }
    }
}
