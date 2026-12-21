using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MemoryLobby
{
    /// <summary>
    /// 씬마다 하나 있는 화면 UI. GameEvents 를 듣고 표시만 한다.
    /// 안내, 알림, 자막, 회상, 기록지, 확인 창, 일시정지 메뉴, 상태 표시.
    /// </summary>
    public class GameHUD : MonoBehaviour
    {
        [Header("기본 표시")]
        [SerializeField] private TextMeshProUGUI promptText;
        [SerializeField] private TextMeshProUGUI fragmentText;
        [SerializeField] private TextMeshProUGUI statusText;

        [Header("알림, 자막, 회상")]
        [SerializeField] private CanvasGroup toastGroup;
        [SerializeField] private TextMeshProUGUI toastText;
        [SerializeField] private CanvasGroup subtitleGroup;
        [SerializeField] private TextMeshProUGUI subtitleText;
        [SerializeField] private CanvasGroup flashbackGroup;
        [SerializeField] private TextMeshProUGUI flashbackText;

        [Header("기록지")]
        [SerializeField] private GameObject recordPanel;
        [SerializeField] private TextMeshProUGUI recordText;
        [SerializeField] private Button recordCloseButton;

        [Header("확인 창")]
        [SerializeField] private GameObject confirmPanel;
        [SerializeField] private TextMeshProUGUI confirmText;
        [SerializeField] private Button confirmYesButton;
        [SerializeField] private Button confirmNoButton;

        [Header("일시정지")]
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button lobbyButton;
        [SerializeField] private Button titleButton;
        [SerializeField] private bool allowPause = true;

        [Header("시간")]
        [SerializeField, Range(1f, 8f)] private float toastSeconds = 3f;
        [SerializeField, Range(1f, 8f)] private float flashbackSeconds = 3.5f;
        [SerializeField] private Color truthColor = new Color(0.9f, 0.95f, 1f);
        [SerializeField] private Color coverColor = new Color(1f, 0.35f, 0.35f);

        private Coroutine toastRoutine;
        private Coroutine subtitleRoutine;
        private Coroutine flashbackRoutine;
        private Action pendingYes;
        private Action pendingNo;
        private bool recordOpen;
        private bool confirmOpen;
        private bool pauseOpen;
        private int recordOpenedFrame;

        private void Awake()
        {
            GameInput.EnsureInit();
            if (recordCloseButton) recordCloseButton.onClick.AddListener(CloseRecord);
            if (confirmYesButton) confirmYesButton.onClick.AddListener(OnConfirmYes);
            if (confirmNoButton) confirmNoButton.onClick.AddListener(OnConfirmNo);
            if (resumeButton) resumeButton.onClick.AddListener(ClosePause);
            if (lobbyButton) lobbyButton.onClick.AddListener(OnLobbyButton);
            if (titleButton) titleButton.onClick.AddListener(OnTitleButton);

            SetGroup(toastGroup, 0f);
            SetGroup(subtitleGroup, 0f);
            SetGroup(flashbackGroup, 0f);
            if (recordPanel) recordPanel.SetActive(false);
            if (confirmPanel) confirmPanel.SetActive(false);
            if (pausePanel) pausePanel.SetActive(false);
            if (promptText) promptText.text = "";
            if (statusText) statusText.text = "";
        }

        private void OnEnable()
        {
            GameEvents.PromptChanged += OnPrompt;
            GameEvents.ToastRequested += ShowToast;
            GameEvents.SubtitleRequested += ShowSubtitle;
            GameEvents.FlashbackRequested += ShowFlashback;
            GameEvents.RecordSheetOpened += OpenRecord;
            GameEvents.ConfirmRequested += OpenConfirm;
            GameEvents.StatusChanged += OnStatus;
            GameEvents.DungeonCleared += OnProgressChanged;
            GameEvents.ArtifactChanged += OnArtifactChanged;
        }

        private void OnDisable()
        {
            GameEvents.PromptChanged -= OnPrompt;
            GameEvents.ToastRequested -= ShowToast;
            GameEvents.SubtitleRequested -= ShowSubtitle;
            GameEvents.FlashbackRequested -= ShowFlashback;
            GameEvents.RecordSheetOpened -= OpenRecord;
            GameEvents.ConfirmRequested -= OpenConfirm;
            GameEvents.StatusChanged -= OnStatus;
            GameEvents.DungeonCleared -= OnProgressChanged;
            GameEvents.ArtifactChanged -= OnArtifactChanged;
        }

        private void Start() => RefreshFragments();

        private void Update()
        {
            if (confirmOpen) return; // 버튼으로만 닫는다

            if (recordOpen)
            {
                bool closePressed = GameInput.Interact.WasPressedThisFrame() || GameInput.Tab.WasPressedThisFrame()
                                    || GameInput.Pause.WasPressedThisFrame();
                if (Time.frameCount > recordOpenedFrame && closePressed) CloseRecord();
                return;
            }

            if (pauseOpen)
            {
                if (GameInput.Pause.WasPressedThisFrame()) ClosePause();
                return;
            }

            if (allowPause && !GameInput.GameplayBlocked && !GameInput.JustUnblocked && GameInput.Pause.WasPressedThisFrame())
                OpenPause();
        }

        // ---------- 기본 표시 ----------

        private void OnPrompt(string text)
        {
            if (promptText) promptText.text = text ?? "";
        }

        private void OnStatus(string text)
        {
            if (statusText) statusText.text = text ?? "";
        }

        private void OnProgressChanged(int dungeon) => RefreshFragments();
        private void OnArtifactChanged(int dungeon, ArtifactData artifact) => RefreshFragments();

        private void RefreshFragments()
        {
            if (fragmentText) fragmentText.text = $"기억 조각 {GameSession.TotalFragments} / 6";
        }

        // ---------- 알림, 자막, 회상 ----------

        private void ShowToast(string text)
        {
            if (toastGroup == null) return;
            toastText.text = text;
            if (toastRoutine != null) StopCoroutine(toastRoutine);
            toastRoutine = StartCoroutine(ShowFor(toastGroup, toastSeconds));
        }

        private void ShowSubtitle(string text, float seconds)
        {
            if (subtitleGroup == null) return;
            subtitleText.text = text;
            if (subtitleRoutine != null) StopCoroutine(subtitleRoutine);
            subtitleRoutine = StartCoroutine(ShowFor(subtitleGroup, seconds));
        }

        private void ShowFlashback(string text, ArtifactType type)
        {
            if (flashbackGroup == null) return;
            flashbackText.text = text;
            flashbackText.color = type == ArtifactType.Truth ? truthColor : coverColor;
            if (flashbackRoutine != null) StopCoroutine(flashbackRoutine);
            flashbackRoutine = StartCoroutine(ShowFor(flashbackGroup, flashbackSeconds));
        }

        private IEnumerator ShowFor(CanvasGroup group, float seconds)
        {
            yield return FadeGroup(group, group.alpha, 1f, 0.2f);
            yield return new WaitForSecondsRealtime(seconds);
            yield return FadeGroup(group, 1f, 0f, 0.4f);
        }

        private static IEnumerator FadeGroup(CanvasGroup group, float from, float to, float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                group.alpha = Mathf.Lerp(from, to, elapsed / duration);
                yield return null;
            }
            group.alpha = to;
        }

        private static void SetGroup(CanvasGroup group, float alpha)
        {
            if (group == null) return;
            group.alpha = alpha;
            group.blocksRaycasts = false;
            group.interactable = false;
        }

        // ---------- 기록지 ----------

        private void OpenRecord(string text)
        {
            if (recordPanel == null || recordOpen) return;
            recordText.text = text;
            recordPanel.SetActive(true);
            recordOpen = true;
            recordOpenedFrame = Time.frameCount;
            GameInput.PushBlock();
        }

        private void CloseRecord()
        {
            if (!recordOpen) return;
            recordOpen = false;
            recordPanel.SetActive(false);
            GameInput.PopBlock();
            GameEvents.RaiseRecordSheetClosed();
        }

        // ---------- 확인 창 ----------

        private void OpenConfirm(string message, Action onYes, Action onNo)
        {
            if (confirmPanel == null) { onYes?.Invoke(); return; }
            if (confirmOpen) return;
            confirmText.text = message;
            pendingYes = onYes;
            pendingNo = onNo;
            confirmPanel.SetActive(true);
            confirmOpen = true;
            GameInput.PushBlock();
        }

        private void OnConfirmYes() => CloseConfirm(pendingYes);
        private void OnConfirmNo() => CloseConfirm(pendingNo);

        private void CloseConfirm(Action callback)
        {
            if (!confirmOpen) return;
            confirmOpen = false;
            confirmPanel.SetActive(false);
            pendingYes = null;
            pendingNo = null;
            GameInput.PopBlock();
            callback?.Invoke();
        }

        // ---------- 일시정지 ----------

        private void OpenPause()
        {
            if (pausePanel == null) return;
            pauseOpen = true;
            pausePanel.SetActive(true);
            Time.timeScale = 0f;
            GameInput.PushBlock();
        }

        private void ClosePause()
        {
            if (!pauseOpen) return;
            pauseOpen = false;
            pausePanel.SetActive(false);
            Time.timeScale = 1f;
            GameInput.PopBlock();
        }

        private void OnLobbyButton()
        {
            ClosePause();
            if (!GameEvents.RaiseLeaveDungeon())
            {
                GameSession.Save();
                SceneLoader.Load(SceneLoader.Lobby);
            }
        }

        private void OnTitleButton()
        {
            ClosePause();
            GameSession.Save();
            SceneLoader.Load(SceneLoader.Title);
        }

        /// <summary>UIFactory 가 화면을 만든 뒤 참조를 연결할 때 사용</summary>
        public void Bind(TextMeshProUGUI prompt, TextMeshProUGUI fragments, TextMeshProUGUI status,
            CanvasGroup toastG, TextMeshProUGUI toast, CanvasGroup subtitleG, TextMeshProUGUI subtitle,
            CanvasGroup flashbackG, TextMeshProUGUI flashback,
            GameObject record, TextMeshProUGUI recordBody, Button recordClose,
            GameObject confirm, TextMeshProUGUI confirmBody, Button yes, Button no,
            GameObject pause, Button resume, Button lobby, Button title, bool canPause)
        {
            promptText = prompt;
            fragmentText = fragments;
            statusText = status;
            toastGroup = toastG;
            toastText = toast;
            subtitleGroup = subtitleG;
            subtitleText = subtitle;
            flashbackGroup = flashbackG;
            flashbackText = flashback;
            recordPanel = record;
            recordText = recordBody;
            recordCloseButton = recordClose;
            confirmPanel = confirm;
            confirmText = confirmBody;
            confirmYesButton = yes;
            confirmNoButton = no;
            pausePanel = pause;
            resumeButton = resume;
            lobbyButton = lobby;
            titleButton = title;
            allowPause = canPause;
        }
    }
}
