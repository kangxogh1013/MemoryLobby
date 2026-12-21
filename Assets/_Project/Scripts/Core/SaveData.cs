using System;
using UnityEngine;

namespace MemoryLobby
{
    /// <summary>
    /// 전체 진행 저장 데이터 (JSON). 배열 인덱스 0 = 던전 1.
    /// </summary>
    [Serializable]
    public class GameSaveData
    {
        public const int DungeonCount = 6;          // 전체 던전 수
        public const int ArtifactDungeonCount = 5;  // 유물이 있는 던전 수 (1~5)

        public bool openingSeen;                                              // 오프닝을 봤는지
        public bool[] cleared = new bool[DungeonCount];                       // 던전별 클리어 여부
        public string[] carriedArtifactIds = new string[ArtifactDungeonCount]; // 던전 1~5에서 반출한 유물 ID
        public bool dungeon6Locked;                                           // 던전 6 입장으로 선택 확정
        public bool[] puzzleSolved = new bool[ArtifactDungeonCount];          // 던전 6 방별 퍼즐 완료
        public string[] insertedArtifactIds = new string[ArtifactDungeonCount]; // 던전 6 문별 삽입 유물 ID
        public int endingResult;                                              // 0 없음, 1 자백, 2 은폐

        public const int NoteCount = 15;                                      // 민의 쪽지 수 (던전당 3장)
        public bool[] notesFound = new bool[NoteCount];                       // 쪽지 획득 여부
        public int speakerLineShown = -1;                                     // 로비 스피커가 마지막으로 말한 클리어 수
        public int graffitiLinesSeen;                                         // 독백까지 본 낙서 줄 수
        public bool letterRead;                                               // 던전 6 민의 편지 장면을 봤는지

        /// <summary>예전 저장 파일처럼 배열 길이가 안 맞으면 바로잡는다.</summary>
        public void Validate()
        {
            cleared = FixBool(cleared, DungeonCount);
            puzzleSolved = FixBool(puzzleSolved, ArtifactDungeonCount);
            carriedArtifactIds = FixString(carriedArtifactIds, ArtifactDungeonCount);
            insertedArtifactIds = FixString(insertedArtifactIds, ArtifactDungeonCount);
            notesFound = FixBool(notesFound, NoteCount);
        }

        private static bool[] FixBool(bool[] source, int length)
        {
            if (source != null && source.Length == length) return source;
            var result = new bool[length];
            if (source != null) Array.Copy(source, result, Mathf.Min(source.Length, length));
            return result;
        }

        private static string[] FixString(string[] source, int length)
        {
            if (source != null && source.Length == length) return source;
            var result = new string[length];
            if (source != null) Array.Copy(source, result, Mathf.Min(source.Length, length));
            return result;
        }
    }
}
