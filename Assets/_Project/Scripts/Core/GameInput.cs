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
        public static InputAction Inventory { get; private set; } // I
        public static InputAction Slot1 { get; private set; }     // 1
        public static InputAction Slot2 { get; private set; }     // 2
        public static InputAction Slot3 { get; private set; }     // 3

        private static bool initialized;
        private static int blockCount;      // 플레이 입력을 막고 있는 UI 개수 (커서를 풀어 준다)
        private static int cinematicCount;  // 연출 중 입력 잠금 (커서는 잠근 채로 둔다)

        /// <summary>타이틀, 엔딩처럼 커서가 항상 보여야 하는 씬에서 true</summary>
        public static bool CursorAlwaysFree { get; set; }

        public static bool GameplayBlocked => blockCount > 0 || cinematicCount > 0;

        /// <summary>연출 중인지 (UI 창이 아니라 컷신 때문에 잠긴 상태)</summary>
        public static bool InCinematic => cinematicCount > 0;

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
            Inventory = new InputAction("Inventory", InputActionType.Button, "<Keyboard>/i");
            Slot1 = new InputAction("Slot1", InputActionType.Button, "<Keyboard>/1");
            Slot2 = new InputAction("Slot2", InputActionType.Button, "<Keyboard>/2");
            Slot3 = new InputAction("Slot3", InputActionType.Button, "<Keyboard>/3");

            Move.Enable();
            Look.Enable();
            Jump.Enable();
            Sprint.Enable();
            Interact.Enable();
            Attack.Enable();
            Tab.Enable();
            Pause.Enable();
            Inventory.Enable();
            Slot1.Enable();
            Slot2.Enable();
            Slot3.Enable();
        }

        /// <summary>
        /// 연출용 입력 잠금. 시점, 이동, 상호작용을 막지만 커서는 잠근 채로 둬서
        /// 잠금이 풀릴 때 커서가 화면 가운데로 돌아오며 시점이 튀는 일이 없다.
        /// </summary>
        public static void PushCinematic()
        {
            cinematicCount++;
            RefreshCursor();
        }

        public static void PopCinematic()
        {
            cinematicCount = Mathf.Max(0, cinematicCount - 1);
            if (!GameplayBlocked) UnblockedFrame = Time.frameCount;
            RefreshCursor();
        }

        public static void PushBlock()
        {
            blockCount++;
            RefreshCursor();
        }

        public static void PopBlock()
        {
            blockCount = Mathf.Max(0, blockCount - 1);
            if (!GameplayBlocked) UnblockedFrame = Time.frameCount;
            RefreshCursor();
        }

        /// <summary>씬이 바뀔 때 남아 있던 차단을 모두 해제</summary>
        public static void ResetBlocks()
        {
            blockCount = 0;
            cinematicCount = 0;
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
                Inventory?.Dispose();
                Slot1?.Dispose();
                Slot2?.Dispose();
                Slot3?.Dispose();
            }
            initialized = false;
            blockCount = 0;
            cinematicCount = 0;
            UnblockedFrame = -1;
            CursorAlwaysFree = false;
        }
    }
}
