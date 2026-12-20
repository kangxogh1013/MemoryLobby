using System;
using UnityEngine;

namespace MemoryLobby
{
    /// <summary>
    /// 게임 전체 이벤트 모음. 시스템끼리 직접 참조하지 않고 이벤트로 연결한다.
    /// </summary>
    public static class GameEvents
    {
        public static event Action<int> DungeonCleared;                       // 클리어한 던전 번호
        public static event Action<int, ArtifactData> ArtifactChanged;        // 던전 번호, 반출 유물
        public static event Action<string> PromptChanged;                     // 상호작용 안내 (null 이면 숨김)
        public static event Action<string> ToastRequested;                    // 짧은 알림
        public static event Action<string, float> SubtitleRequested;          // 자막, 표시 시간
        public static event Action<string, ArtifactType> FlashbackRequested;  // 유물 회상 문구
        public static event Action<string> RecordSheetOpened;                 // 기록지 열기
        public static event Action RecordSheetClosed;                         // 기록지 닫힘
        public static event Action<string, Action, Action> ConfirmRequested;  // 확인 창 (문구, 예, 아니오)
        public static event Action LeaveDungeonRequested;                     // 던전에서 로비로
        public static event Action<string> StatusChanged;                     // 화면 좌상단 보조 상태 문구

        public static void RaiseDungeonCleared(int dungeon) => DungeonCleared?.Invoke(dungeon);
        public static void RaiseArtifactChanged(int dungeon, ArtifactData artifact) => ArtifactChanged?.Invoke(dungeon, artifact);
        public static void RaisePrompt(string text) => PromptChanged?.Invoke(text);
        public static void RaiseToast(string text) => ToastRequested?.Invoke(text);
        public static void RaiseSubtitle(string text, float seconds) => SubtitleRequested?.Invoke(text, seconds);
        public static void RaiseFlashback(string text, ArtifactType type) => FlashbackRequested?.Invoke(text, type);
        public static void RaiseRecordSheetOpened(string text) => RecordSheetOpened?.Invoke(text);
        public static void RaiseRecordSheetClosed() => RecordSheetClosed?.Invoke();
        public static void RaiseConfirm(string message, Action onYes, Action onNo) => ConfirmRequested?.Invoke(message, onYes, onNo);
        public static void RaiseStatus(string text) => StatusChanged?.Invoke(text);

        /// <summary>던전 관리자가 듣고 있으면 true. 없으면 호출한 쪽이 직접 로비로 보낸다.</summary>
        public static bool RaiseLeaveDungeon()
        {
            if (LeaveDungeonRequested == null) return false;
            LeaveDungeonRequested.Invoke();
            return true;
        }

        // 플레이 모드 재시작 시 남은 구독 제거 (도메인 리로드를 꺼도 안전)
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            DungeonCleared = null;
            ArtifactChanged = null;
            PromptChanged = null;
            ToastRequested = null;
            SubtitleRequested = null;
            FlashbackRequested = null;
            RecordSheetOpened = null;
            RecordSheetClosed = null;
            ConfirmRequested = null;
            LeaveDungeonRequested = null;
            StatusChanged = null;
        }
    }
}
