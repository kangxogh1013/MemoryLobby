using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace MemoryLobby.EditorTools
{
    /// <summary>
    /// 기억 로비 v0.4 기획서 기준으로 데이터 에셋과 씬을 자동 생성한다.
    /// 메뉴: LOBBY > 전체 생성 (데이터 + 씬)
    /// 다시 실행하면 데이터 문구와 씬을 새로 만든다 (씬에서 손으로 바꾼 내용은 덮어써진다).
    /// </summary>
    public static partial class ProjectBuilder
    {
        private const string Root = "Assets/_Project";
        private const string DataFolder = Root + "/Data";
        private const string SceneFolder = Root + "/Scenes";
        private const string MatFolder = Root + "/Art/Materials";
        private const string DatabasePath = Root + "/Resources/GameDatabase.asset";

        private const string FontTtfPath = Root + "/Art/Fonts/NotoSansKR-Regular.ttf";
        private const string FontAssetPath = Root + "/Art/Fonts/NotoSansKR SDF.asset";

        private static TMP_FontAsset font;
        private static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();

        // =====================================================================
        // 메뉴
        // =====================================================================

        [MenuItem("LOBBY/전체 생성 (데이터 + 씬)", priority = 0)]
        public static void BuildAll()
        {
            if (!EditorUtility.DisplayDialog("기억 로비 생성",
                    "데이터 에셋과 씬 9개(Title, Lobby, D1~D6, Ending)를 새로 만듭니다.\n" +
                    "이미 있는 _Project 씬은 덮어써집니다. 진행할까요?", "생성", "취소"))
                return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (!EnsureTmpEssentials()) return;

            GameDatabase db = BuildData();
            BuildScenes(db);
            EditorSceneManager.OpenScene($"{SceneFolder}/Title.unity");
            Debug.Log("[LOBBY] 생성 완료. Title 씬에서 플레이를 누르세요.");
        }

        [MenuItem("LOBBY/1. 데이터만 다시 생성", priority = 20)]
        public static void BuildDataOnly()
        {
            BuildData();
            Debug.Log("[LOBBY] 데이터 생성 완료");
        }

        [MenuItem("LOBBY/테스트/저장 슬롯 0 삭제 (처음부터)", priority = 100)]
        public static void DeleteSave()
        {
            SaveSystem.DeleteSlot(0);
            Debug.Log("[LOBBY] 저장 슬롯 0 을 삭제했습니다.");
        }

        [MenuItem("LOBBY/테스트/던전 1~5 클리어 + 진실 유물", priority = 101)]
        public static void TestAllTruth() => TestSetAll(ArtifactType.Truth);

        [MenuItem("LOBBY/테스트/던전 1~5 클리어 + 방해 유물", priority = 102)]
        public static void TestAllCover() => TestSetAll(ArtifactType.Cover);

        [MenuItem("LOBBY/테스트/쪽지 15장 모두 획득 (편지 장면 테스트)", priority = 104)]
        public static void TestAllNotes()
        {
            GameSaveData data = SaveSystem.LoadGame(0);
            data.openingSeen = true;
            for (int i = 0; i < GameSaveData.NoteCount; i++) data.notesFound[i] = true;
            data.letterRead = false;
            SaveSystem.SaveGame(0, data);
            Debug.Log("[LOBBY] 슬롯 0: 쪽지 15장 획득, 편지 미열람. 던전 6 최종 방에서 편지 장면이 나옵니다.");
        }

        [MenuItem("LOBBY/테스트/저장 폴더 열기", priority = 103)]
        public static void OpenSaveFolder() => EditorUtility.RevealInFinder(Application.persistentDataPath);

        private static void TestSetAll(ArtifactType type)
        {
            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>(DatabasePath);
            if (db == null)
            {
                Debug.LogError("[LOBBY] GameDatabase 가 없습니다. 전체 생성을 먼저 실행하세요.");
                return;
            }
            GameSaveData data = SaveSystem.LoadGame(0);
            data.openingSeen = true;
            for (int n = 1; n <= 5; n++)
            {
                data.cleared[n - 1] = true;
                DungeonData d = db.GetDungeon(n);
                data.carriedArtifactIds[n - 1] = type == ArtifactType.Truth ? d.TruthArtifact.Id : d.CoverArtifact.Id;
            }
            SaveSystem.SaveGame(0, data);
            Debug.Log($"[LOBBY] 슬롯 0: 던전 1~5 클리어, 유물 전부 {(type == ArtifactType.Truth ? "진실" : "방해")}. 타이틀에서 이어하기로 확인하세요.");
        }

        // =====================================================================
        // 데이터
        // =====================================================================

        private static GameDatabase BuildData()
        {
            EnsureFolder(DataFolder + "/Artifacts");
            EnsureFolder(DataFolder + "/Dungeons");
            EnsureFolder(DataFolder + "/Endings");
            EnsureFolder(Root + "/Resources");

            // ----- 유물 10개 -----
            ArtifactData a1t = Artifact("d1_truth", 1, ArtifactType.Truth, "피험자 번호표",
                "낡은 번호표 12장이 고리에 묶여 있다. 번호 옆에 지워진 이름의 흔적이 남아 있다. 잊으면 안 되는 것.",
                "번호가 아니라 이름이 있었다.\n그들은 알바가 아니었다.", new Color(0.9f, 0.92f, 1f));
            ArtifactData a1c = Artifact("d1_cover", 1, ArtifactType.Cover, "위조된 피험자 동의서",
                "모든 칸에 같은 필체로 서명이 되어 있다. 아무도 몰라야 하는 것.",
                "치워야 해.\n다들 동의했잖아.", new Color(0.85f, 0.2f, 0.2f));
            ArtifactData a2t = Artifact("d2_truth", 2, ArtifactType.Truth, "위조 승인 도장",
                "15단계 승인 서류에 찍힌 도장. 인주가 아직 마르지 않았다. 잊으면 안 되는 것.",
                "승인은 없었다.\n내가 찍었다.", new Color(0.9f, 0.92f, 1f));
            ArtifactData a2c = Artifact("d2_cover", 2, ArtifactType.Cover, "윤리 심사관의 서명",
                "심사관의 이름으로 된 서명. 책임은 그들에게 있다. 아무도 몰라야 하는 것.",
                "치워야 해.\n그들이 허락한 거야.", new Color(0.85f, 0.2f, 0.2f));
            ArtifactData a3t = Artifact("d3_truth", 3, ArtifactType.Truth, "붉게 물든 곡괭이 머리",
                "끝이 붉게 굳은 곡괭이 머리. 손잡이에서 부러져 있다. 잊으면 안 되는 것.",
                "누군가 손을 뻗었다.\n나를 밀어내는 손.", new Color(0.9f, 0.92f, 1f));
            ArtifactData a3c = Artifact("d3_cover", 3, ArtifactType.Cover, "깨끗이 닦인 곡괭이",
                "물에 씻겨 아무 흔적도 남지 않은 곡괭이. 아무도 몰라야 하는 것.",
                "치워야 해.\n그냥 사고였어.", new Color(0.85f, 0.2f, 0.2f));
            ArtifactData a4t = Artifact("d4_truth", 4, ArtifactType.Truth, "타 버린 메모리 칩",
                "녹아내린 메모리 칩. 백업 데이터 일부가 아직 읽힌다. 잊으면 안 되는 것.",
                "이 자료만은...\n민의 목소리가 들린다.", new Color(0.9f, 0.92f, 1f));
            ArtifactData a4c = Artifact("d4_cover", 4, ArtifactType.Cover, "고쳐 쓴 고발 자료",
                "실험 책임자 이름이 민으로 바뀐 고발 문서. 아무도 몰라야 하는 것.",
                "치워야 해.\n처음부터 민이 한 일이야.", new Color(0.85f, 0.2f, 0.2f));
            ArtifactData a5t = Artifact("d5_truth", 5, ArtifactType.Truth, "기억 삭제 기록",
                "LOBBY 장치의 사용 기록. 삭제 요청자: 본인. 잊으면 안 되는 것.",
                "내가 지웠다.\n내 손으로.", new Color(0.9f, 0.92f, 1f));
            ArtifactData a5c = Artifact("d5_cover", 5, ArtifactType.Cover, "LOBBY 마스터 키",
                "심문 장치의 관리자 권한 키. 기록을 다시 쓸 수 있다. 아무도 몰라야 하는 것.",
                "치워야 해.\n기록은 다시 쓰면 돼.", new Color(0.85f, 0.2f, 0.2f));

            // ----- 던전 6개 -----
            DungeonData d1 = Dungeon(1, "시작의 기억", "거대한 알을 깨라", "D1_Egg", new Color(1f, 0.85f, 0.35f), a1t, a1c,
                "구역 1 개방 - 시작의 기억. 피험자 열람 기록 복구", "구역 1 개방 - 시작의 기억");
            DungeonData d2 = Dungeon(2, "정상의 기억", "15층까지 올라라", "D2_Tower", new Color(1f, 0.55f, 0.25f), a2t, a2c,
                "구역 2 개방 - 정상의 기억. 승인 기록 불일치", "구역 2 개방 - 정상의 기억");
            DungeonData d3 = Dungeon(3, "어둠의 기억", "무너진 갱도에서 탈출하라", "D3_Mine", new Color(0.65f, 0.45f, 0.3f), a3t, a3c,
                "구역 3 개방 - 피험자 반응 이상", "구역 3 개방 - ---------");
            DungeonData d4 = Dungeon(4, "밤의 기억", "다섯 번의 밤을 지켜라", "D4_Defense", new Color(0.35f, 0.55f, 1f), a4t, a4c,
                "구역 4 개방 - 진술 일치율 62%", "구역 4 개방 - 진술 일치율 ---------");
            DungeonData d5 = Dungeon(5, "마지막 밤의 기억", "장치실에 도달하라", "D5_Horror", new Color(0.7f, 0.15f, 0.2f), a5t, a5c,
                "구역 5 개방 - 자백 임계치 근접", "구역 5 개방 - 피험자 저항 감지");
            DungeonData d6 = Dungeon(6, "잊힌 목소리", "모든 문을 열어라", "D6_Puzzle", new Color(0.95f, 0.95f, 0.95f), null, null, "", "");

            // ----- 엔딩 -----
            EndingSequence intro = Ending("Ending_Common", "공통 도입부", new List<EndingLine>
            {
                new EndingLine("", "큐브에 다섯 개의 기억 조각이 들어간다.\n빛이 방을 가득 채운다.", 3.5f),
                new EndingLine("", "[기억 1] 민과 아이디어가 부화한 날\n> 번호표를 단 피험자들", 4f),
                new EndingLine("", "[기억 2] 꼭대기에 오른 성공\n> 내 손으로 찍은 승인 도장", 4f),
                new EndingLine("", "[기억 4] 밤새 지킨 서버실\n> 지워지는 고발 자료", 4f),
                new EndingLine("", "[기억 5] 민을 구하러 간 밤\n> 스스로 기억을 지운 밤", 4f),
                new EndingLine("", "[기억 6] 민의 마지막 메시지\n> 고발 전날 남긴 음성 기록", 4f),
                new EndingLine("", "[기억 3] 갱도를 뚫고 나온 날\n> 쓰러진 실루엣, 떨어진 안경, 곡괭이를 쥔 손", 5f),
            }, "", false);

            EndingSequence end1 = Ending("Ending_1_Confession", "엔딩 1 - 자백", new List<EndingLine>
            {
                new EndingLine("", "[일러스트] 무너지는 갱도.\n쓰러진 민이 마지막 힘으로 나를 밀쳐 낸다.", 5f),
                new EndingLine("한민 (음성 기록)", "내일 이 자료를 넘길 거야.", 3f),
                new EndingLine("한민 (음성 기록)", "그 전에 오늘 밤 너한테 먼저 갈게.", 3f),
                new EndingLine("한민 (음성 기록)", "네가 직접 말하면 나도 옆에 서 있을게.", 3.5f),
                new EndingLine("한민 (음성 기록)", "같이 책임지자. 우리 둘이 시작한 거니까.", 3.5f),
                new EndingLine("한민 (음성 기록)", "그러니까 도망치지 마.", 3.5f),
                new EndingLine("", "흰 방. 벽이 모두 유리로 바뀐다.\n유리 너머에 민서가 서 있다.", 4f),
                new EndingLine("한민서", "이제 다 기억하지?", 3f),
                new EndingLine("진우", "...", 2f),
                new EndingLine("진우", "민은 그날 밤 저를 도우러 왔어요.", 3.5f),
                new EndingLine("진우", "그런데 저는 그걸 듣지도 않고.", 3.5f),
                new EndingLine("진우", "제가 죽였습니다.", 4f),
                new EndingLine("진우", "피험자들 기억을 되돌리는 방법도 전부 말할게요.", 4f),
                new EndingLine("한민서", "...왜 이제야.", 3f),
                new EndingLine("진우", "이번엔 끝까지 들었으니까요.", 4f),
                new EndingLine("진우", "민이 남긴 편지도... 끝까지 읽었어요.", 3.5f, false, true),
                new EndingLine("", "[기록지] 이름: 진우 - 진술 완료 - 재시도 종료", 3.5f),
                new EndingLine("", "[일러스트] 피험자 01, 02, 03...\n번호 대신 이름을 되찾는다.", 5f, true),
                new EndingLine("", "[일러스트] 수갑을 찬 채\n처음으로 민의 사진을 똑바로 바라본다.", 6f),
            }, "기억 로비\n\n엔딩 1 - 자백", false);

            EndingSequence end2 = Ending("Ending_2_Cover", "엔딩 2 - 은폐", new List<EndingLine>
            {
                new EndingLine("한민 (음성 기록)", "내일 이 자...", 1.5f),
                new EndingLine("", "(재생이 중단되었다)", 2.5f),
                new EndingLine("한민서", "이제 다 기억하지? 말해.", 3f),
                new EndingLine("진우", "...", 2f),
                new EndingLine("진우", "기억나요. 민은 붕괴 사고로 죽었어요.", 3.5f),
                new EndingLine("진우", "저는 끝까지 구하려고 했어요.", 3.5f),
                new EndingLine("", "[기록지] 이름: 판독 불가 - 진술 일치율 31% - 장치 기록 손상 - 증거 효력 없음", 4f),
                new EndingLine("", "[일러스트] 법정.", 2.5f),
                new EndingLine("변호인", "피험자 동의서, 윤리 심사 서명, 감식 결과 흔적 없는 곡괭이.", 4f),
                new EndingLine("변호인", "모든 증거가 사고였음을 가리키고 있습니다.", 3.5f),
                new EndingLine("한민서", "거짓말이야!", 2f),
                new EndingLine("한민서", "네가 죽였잖아! 진실을 말해!", 3f),
                new EndingLine("", "[일러스트] 피고인석에서 고개를 돌려\n민서를 보며 입꼬리만 올린다.", 4.5f),
                new EndingLine("판사", "정숙하십시오.", 2f),
                new EndingLine("판사", "증거 불충분으로 피고인에게 무죄를 선고합니다.", 4f),
                new EndingLine("", "[일러스트] 몇 년 뒤.\n연구 기업 대표가 된 나의 넓은 집.", 4f),
                new EndingLine("", "[일러스트] 비밀 진열실.\n진실 유물 다섯 개가 조명 아래 놓여 있다.", 4.5f),
                new EndingLine("", "[일러스트] 진열실 한가운데,\n열다섯 장을 이어 붙인 민의 편지.", 4.5f, false, true),
                new EndingLine("진우", "잊으면 안 되는 것들이니까.", 4f),
                new EndingLine("", "[일러스트] 와인 잔을 든 채\n민의 사진 앞에 선다.", 6f),
                new EndingLine("", "[편지 마지막 줄]\n그러니까 도망치지 마.", 4f, false, true),
            }, "기억 로비\n\n엔딩 2 - 은폐", true);

            // ----- 민의 쪽지 15장 (기획서 v0.5 지속성 장치) -----
            string[,] noteText =
            {
                { "라면", "라면 물 또 많이 넣었지. 설계도는 천재가 그리는데 라면은 왜 이 모양이냐." },
                { "우리 둘째", "엄마가 너보고 우리 둘째래. 나 서운해도 되냐?" },
                { "엄마의 이름", "이거 완성되면 엄마가 내 이름 다시 불러 주실까." },
                { "첫 성공", "첫 실험 성공! 오늘은 내가 산다. 아니 누나가 산대." },
                { "도시락", "누나가 도시락 두 개 싸 왔어. 네 거 반찬이 더 많아. 진짜로." },
                { "잠", "요즘 너 잠을 안 자더라. 천천히 가도 돼, 진우야." },
                { "생일 케이크", "생일 축하해. 케이크는 내가 만들었어. 맛은 묻지 마." },
                { "폐광", "폐광 실험실은 좀 무섭다. 너 혼자 거기 있지 마." },
                { "숨기는 것", "요즘 네가 뭘 숨기는 것 같아. 내가 틀렸으면 좋겠다." },
                { "질투", "엄마가 오늘 네 이름은 불렀어. 내 이름은 몰랐는데. 질투 나네." },
                { "장례식", "장례식 끝나고 네가 울어서 놀랐어. 너도 우는구나." },
                { "네 잘못 아니야", "엄마 일은 네 잘못 아니야. 그러니까 이제 멈춰도 돼." },
                { "자료", "자료는 다 모았어. 근데 아직 아무한테도 안 보냈어." },
                { "내일", "내일 너랑 얘기하고 싶어. 화내도 괜찮아. 들어만 줘." },
                { "기억해?", "우리가 이걸 왜 시작했는지 기억해? 나는 아직 기억해." },
            };
            EnsureFolder(DataFolder + "/Notes");
            var notes = new MemoryNoteData[15];
            for (int i = 0; i < 15; i++)
            {
                notes[i] = LoadOrCreate<MemoryNoteData>($"{DataFolder}/Notes/Note_{i + 1:00}.asset");
                notes[i].EditorInit(i, i / 3 + 1, noteText[i, 0], noteText[i, 1]);
                EditorUtility.SetDirty(notes[i]);
            }

            // ----- 던전 1 수치 테이블 -----
            BuildEggConfig();

            // ----- 데이터베이스 -----
            var db = LoadOrCreate<GameDatabase>(DatabasePath);
            db.EditorInit(
                new[] { d1, d2, d3, d4, d5, d6 },
                new[] { a1t, a1c, a2t, a2c, a3t, a3c, a4t, a4c, a5t, a5c },
                notes, RecordBase(), intro, end1, end2);
            EditorUtility.SetDirty(db);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return AssetDatabase.LoadAssetAtPath<GameDatabase>(DatabasePath);
        }

        private static string RecordBase() =>
            "[ LOBBY 기억 재구성 기록 ]\n\n" +
            "피험자 번호 : M-06\n" +
            "이름        : (얼룩으로 판독 불가)\n" +
            "상태        : 장기 기억 6개 구역 잠금 상태\n" +
            "처치        : 잠긴 구역을 순서대로 개방할 것\n" +
            "주의        : 복원된 기억 외의 물건은 반출 불가\n" +
            "<size=70%>의뢰 기관   : ---------\n" +
            "재시도      : 7회차</size>\n\n" +
            "- 손글씨 메모 1 -\n<i>\"열지 마. 열면 다시 아플 거야.\"</i>\n\n" +
            "- 손글씨 메모 2 -\n<i><color=#5A3A3A>\"그래도 열어 줘.\"</color></i>";

        private static ArtifactData Artifact(string id, int dungeon, ArtifactType type, string name,
            string desc, string flashback, Color color)
        {
            var a = LoadOrCreate<ArtifactData>($"{DataFolder}/Artifacts/{id}.asset");
            a.EditorInit(id, dungeon, type, name, desc, flashback, color);
            EditorUtility.SetDirty(a);
            return a;
        }

        private static DungeonData Dungeon(int number, string name, string goal, string scene, Color color,
            ArtifactData truth, ArtifactData cover, string lineTruth, string lineCover)
        {
            var d = LoadOrCreate<DungeonData>($"{DataFolder}/Dungeons/Dungeon{number}.asset");
            d.EditorInit(number, name, goal, scene, color, truth, cover, lineTruth, lineCover);
            EditorUtility.SetDirty(d);
            return d;
        }

        private static EndingSequence Ending(string file, string title, List<EndingLine> lines, string credit, bool silent)
        {
            var e = LoadOrCreate<EndingSequence>($"{DataFolder}/Endings/{file}.asset");
            e.EditorInit(title, lines, credit, silent);
            EditorUtility.SetDirty(e);
            return e;
        }

        // =====================================================================
        // 씬
        // =====================================================================

        private static void BuildScenes(GameDatabase db)
        {
            EnsureFolder(SceneFolder);
            EnsureFolder(MatFolder);
            LoadFont();
            CreateMaterials();

            // 던전 데이터는 디스크의 에셋에서 직접 다시 불러온다 (메모리 참조가 끊겨 null 이 되는 문제 방지)
            var dungeons = new DungeonData[7];
            for (int n = 1; n <= 6; n++)
            {
                dungeons[n] = LoadDungeonAsset(n);
                if (dungeons[n] == null)
                {
                    Debug.LogError($"[LOBBY] {DataFolder}/Dungeons/Dungeon{n}.asset 을 찾을 수 없습니다. LOBBY > 1. 데이터만 다시 생성 을 실행한 뒤 다시 시도하세요.");
                    return;
                }
                if (n <= 5 && (dungeons[n].TruthArtifact == null || dungeons[n].CoverArtifact == null))
                {
                    Debug.LogError($"[LOBBY] Dungeon{n} 의 유물 연결이 비어 있습니다. LOBBY > 1. 데이터만 다시 생성 을 실행한 뒤 다시 시도하세요.");
                    return;
                }
            }

            var scenes = new List<string>
            {
                BuildTitle(),
                BuildLobby(db),
            };
            scenes.Add(BuildDungeon1(1)); // 던전 1: 실제 게임 (거대 알 클리커)
            for (int n = 2; n <= 5; n++) scenes.Add(BuildPlaceholderDungeon(n));
            scenes.Add(BuildDungeon6(6));
            scenes.Add(BuildEnding());

            var list = new List<EditorBuildSettingsScene>();
            foreach (string path in scenes) list.Add(new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = list.ToArray();
            AssetDatabase.SaveAssets();
        }

        // ----- 타이틀 -----
        private static string BuildTitle()
        {
            Scene scene = NewScene();
            CreateUICamera(new Color(0.04f, 0.04f, 0.05f));
            UIFactory.CreateEventSystem();

            Canvas canvas = UIFactory.CreateCanvas("TitleCanvas", 0);
            Transform root = canvas.transform;
            var title = UIFactory.CreateText(root, "Title", font, 120, TextAlignmentOptions.Center, Color.white, "기억 로비");
            UIFactory.Place(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 230f), new Vector2(1200f, 160f));
            var sub = UIFactory.CreateText(root, "Subtitle", font, 40, TextAlignmentOptions.Center, new Color(0.7f, 0.7f, 0.75f), "LOBBY");
            UIFactory.Place(sub.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 120f), new Vector2(800f, 60f));

            var newGame = UIFactory.CreateButton(root, "NewGameButton", "새 게임", font, new Vector2(420f, 80f));
            UIFactory.Place((RectTransform)newGame.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, -40f), new Vector2(420f, 80f));
            var cont = UIFactory.CreateButton(root, "ContinueButton", "이어하기", font, new Vector2(420f, 80f));
            UIFactory.Place((RectTransform)cont.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, -150f), new Vector2(420f, 80f));
            var quit = UIFactory.CreateButton(root, "QuitButton", "종료", font, new Vector2(420f, 80f));
            UIFactory.Place((RectTransform)quit.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, -260f), new Vector2(420f, 80f));

            var menu = canvas.gameObject.AddComponent<TitleMenu>();
            menu.EditorSetup(newGame, cont, quit);
            return SaveScene(scene, "Title");
        }

        // ----- 로비 -----
        private static string BuildLobby(GameDatabase db)
        {
            Scene scene = NewScene();
            SetupLighting(new Color(0.5f, 0.5f, 0.53f), 0.55f);
            var env = new GameObject("Environment").transform;

            // 바닥과 벽 (천장 없음: 위쪽은 흰 배경)
            Box("Floor", env, new Vector3(0f, -0.1f, 0f), new Vector3(30f, 0.2f, 32f), M("LobbyFloor"));
            Box("Wall_North", env, new Vector3(0f, 4f, 16f), new Vector3(30f, 8f, 0.4f), M("LobbyWall"));
            Box("Wall_South", env, new Vector3(0f, 4f, -16f), new Vector3(30f, 8f, 0.4f), M("LobbyWall"));
            Box("Wall_West", env, new Vector3(-15f, 4f, 0f), new Vector3(0.4f, 8f, 32f), M("LobbyWall"));
            Box("Wall_East", env, new Vector3(15f, 4f, 0f), new Vector3(0.4f, 8f, 32f), M("LobbyWall"));

            // 플레이어와 HUD
            FirstPersonController player = CreatePlayer(new Vector3(0f, 0f, -3f), 0f, Color.white);
            UIFactory.BuildHUD(font, true, false);
            UIFactory.CreateEventSystem();

            // 기억 큐브
            GameObject cube = Box("MemoryCube", null, new Vector3(0f, 3f, 9f), Vector3.one * 1.6f, M("Cube"));
            cube.transform.rotation = Quaternion.Euler(45f, 0f, 45f);
            Light cubeLight = PointLight("CubeLight", new Vector3(0f, 3f, 8f), Color.white, 2f, 10f);
            cube.AddComponent<MemoryCube>().EditorSetup(cube.GetComponent<Renderer>(), cubeLight);

            // 게이트 6개 (왼쪽 1,2,3 / 오른쪽 4,5,6)
            float[] gateZ = { 8f, 2f, -4f };
            for (int i = 0; i < 6; i++)
            {
                bool left = i < 3;
                float z = gateZ[i % 3];
                BuildGate(i + 1, new Vector3(left ? -14.5f : 14.5f, 0f, z), left);
            }

            // 유물 받침대 5개
            for (int n = 1; n <= 5; n++)
            {
                var ped = new GameObject($"ArtifactPedestal_{n}").transform;
                ped.position = new Vector3(-4f + (n - 1) * 2f, 0f, 5.5f);
                Box("Base", ped, new Vector3(0f, 0.5f, 0f), new Vector3(0.6f, 1f, 0.6f), M("Pedestal"));
                GameObject show = Box("Display", ped, new Vector3(0f, 1.3f, 0f), Vector3.one * 0.35f, M("Artifact"), false);
                show.transform.localRotation = Quaternion.Euler(30f, 45f, 0f);
                TextMeshPro label = WorldText("Label", ped, new Vector3(0f, 2f, 0f), Quaternion.identity, "", 3f, Color.black, new Vector2(2f, 1f));
                ped.gameObject.AddComponent<ArtifactPedestal>().EditorSetup(n, show.GetComponent<Renderer>(), label);
            }

            // 오프닝 작은 방 + 기록지
            Transform openRoom = new GameObject("OpeningRoom").transform;
            Vector3 rc = new Vector3(0f, 0f, -11f);
            var parts = new List<Transform>
            {
                Box("Room_North", openRoom, rc + new Vector3(0f, 1.6f, 2.2f), new Vector3(4.6f, 3.2f, 0.15f), M("LobbyWall")).transform,
                Box("Room_South", openRoom, rc + new Vector3(0f, 1.6f, -2.2f), new Vector3(4.6f, 3.2f, 0.15f), M("LobbyWall")).transform,
                Box("Room_West", openRoom, rc + new Vector3(-2.2f, 1.6f, 0f), new Vector3(0.15f, 3.2f, 4.6f), M("LobbyWall")).transform,
                Box("Room_East", openRoom, rc + new Vector3(2.2f, 1.6f, 0f), new Vector3(0.15f, 3.2f, 4.6f), M("LobbyWall")).transform,
                Box("Room_Ceiling", openRoom, rc + new Vector3(0f, 3.25f, 0f), new Vector3(4.6f, 0.1f, 4.6f), M("LobbyWall")).transform,
            };
            Box("Bed", env, rc + new Vector3(-1.3f, 0.25f, 0.4f), new Vector3(1f, 0.5f, 2.1f), M("Pedestal"));
            Box("Desk", env, rc + new Vector3(0.8f, 0.4f, -1.5f), new Vector3(1.2f, 0.8f, 0.7f), M("Pedestal"));
            GameObject paper = Box("RecordSheet", env, rc + new Vector3(0.8f, 0.82f, -1.5f), new Vector3(0.45f, 0.03f, 0.6f), M("Paper"));
            paper.AddComponent<RecordSheetObject>();
            PointLight("RoomLight", rc + new Vector3(0f, 2.9f, 0f), Color.white, 1.2f, 6f);

            // 떡밥: 침대 옆 벽의 긁힌 글씨 (작은 방 벽과 함께 사라짐)
            TextMeshPro smallGraffiti = WorldText("Graffiti_Small", null, rc + new Vector3(-2.1f, 0.75f, 0.2f),
                Quaternion.Euler(0f, -90f, 0f), "또 왔어?", 1.4f, new Color(0.3f, 0.2f, 0.2f, 0.8f), new Vector2(1f, 0.3f));
            smallGraffiti.fontStyle = FontStyles.Italic;
            smallGraffiti.gameObject.AddComponent<LookTrigger>().EditorSetup("...내 글씨야.", 2.6f);
            parts.Add(smallGraffiti.transform);

            // 떡밥: 방이 넓어지기 직전 보이는 벽 너머 실루엣 (책상 쪽 남쪽 벽 안쪽)
            var ghost = new GameObject("GhostGlass").transform;
            ghost.position = rc + new Vector3(0f, 0f, -2.1f);
            Box("Glass", ghost, new Vector3(0f, 1.5f, 0f), new Vector3(2.4f, 2.4f, 0.02f), M("Glass"), false);
            Box("Person", ghost, new Vector3(0.3f, 1.35f, -0.02f), new Vector3(0.55f, 1.7f, 0.02f), M("Silhouette"), false);

            // 떡밥: 손 (카메라 앞, 손목 밴드 M-06, 굳은살과 붉은 얼룩)
            Transform pivot = player.CameraPivot;
            var hands = new GameObject("OpeningHands").transform;
            hands.SetParent(pivot, false);
            hands.localPosition = new Vector3(0f, -0.2f, 0.5f);
            hands.localRotation = Quaternion.Euler(-35f, 0f, 0f);
            Box("Hand_L", hands, new Vector3(-0.11f, 0f, 0f), new Vector3(0.09f, 0.03f, 0.19f), M("Skin"), false);
            Box("Hand_R", hands, new Vector3(0.11f, 0f, 0f), new Vector3(0.09f, 0.03f, 0.19f), M("Skin"), false);
            Box("Callus_R", hands, new Vector3(0.11f, 0.017f, 0.04f), new Vector3(0.06f, 0.005f, 0.03f), M("Callus"), false);
            Box("RedStain_R", hands, new Vector3(0.12f, 0.018f, -0.02f), new Vector3(0.05f, 0.005f, 0.05f), M("RedStain"), false);
            Box("WristBand_L", hands, new Vector3(-0.11f, 0.005f, -0.11f), new Vector3(0.1f, 0.04f, 0.035f), M("Paper"), false);
            TextMeshPro band = WorldText("WristBandText", hands, new Vector3(-0.11f, 0.03f, -0.11f), Quaternion.Euler(90f, 0f, 0f),
                "M-06", 0.35f, Color.black, new Vector2(0.1f, 0.04f));
            band.fontStyle = FontStyles.Bold;

            // 화면 연출 (검은 화면, 눈꺼풀, 따뜻한 회상). HUD(10)보다 아래라서 자막은 위에 보인다.
            Canvas overlay = UIFactory.CreateCanvas("OpeningOverlay", 5);
            Image black = UIFactory.CreatePanel(overlay.transform, "BlackScreen", Color.black);
            UIFactory.Stretch(black.rectTransform);
            black.raycastTarget = false;
            var blackGroup = black.gameObject.AddComponent<CanvasGroup>();
            Image topLid = UIFactory.CreatePanel(overlay.transform, "TopLid", Color.black);
            UIFactory.Stretch(topLid.rectTransform);
            topLid.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            topLid.raycastTarget = false;
            Image bottomLid = UIFactory.CreatePanel(overlay.transform, "BottomLid", Color.black);
            UIFactory.Stretch(bottomLid.rectTransform);
            bottomLid.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            bottomLid.raycastTarget = false;
            Image warm = UIFactory.CreatePanel(overlay.transform, "WarmFlash", new Color(1f, 0.72f, 0.4f, 0.38f));
            UIFactory.Stretch(warm.rectTransform);
            warm.raycastTarget = false;
            var warmGroup = warm.gameObject.AddComponent<CanvasGroup>();
            warmGroup.alpha = 0f;

            // 스피커 (북쪽 벽 위)
            GameObject speakerBox = Box("Speaker", null, new Vector3(0f, 6.8f, 15.7f), new Vector3(0.7f, 0.45f, 0.2f), M("GateFrame"), false);
            Light speakerLight = PointLight("SpeakerLight", new Vector3(0f, 6.8f, 15.3f), new Color(1f, 0.2f, 0.15f), 0f, 4f);
            var speaker = speakerBox.AddComponent<LobbySpeaker>();
            speaker.EditorSetup(speakerLight);

            Transform openSpawn = Marker("OpeningSpawn", rc + new Vector3(-1.3f, 0.5f, 0.9f), 180f);
            Transform returnSpawn = Marker("ReturnSpawn", new Vector3(0f, 0f, -3f), 0f);
            var opening = openRoom.gameObject.AddComponent<OpeningSequence>();
            opening.EditorSetup(player, openSpawn, parts.ToArray(), speaker,
                blackGroup, topLid.rectTransform, bottomLid.rectTransform, warmGroup, hands.gameObject, ghost.gameObject);

            // 벽 변화
            BuildWallState();
            BuildGraffitiWall();
            BuildMemoryBoard();

            var lobby = new GameObject("LobbyController").AddComponent<LobbyController>();
            lobby.EditorSetup(player, returnSpawn, opening);
            return SaveScene(scene, "Lobby");
        }

        private static void BuildGate(int number, Vector3 position, bool leftSide)
        {
            float side = leftSide ? 1f : -1f; // 방 안쪽 방향 (x)
            var gate = new GameObject($"Gate_{number}").transform;
            gate.position = position;

            Box("Frame", gate, new Vector3(0f, 2.2f, 0f), new Vector3(0.4f, 4.4f, 3.2f), M("GateFrame"));
            GameObject portal = Box("Portal", gate, new Vector3(0.25f * side, 2f, 0f), new Vector3(0.1f, 3.6f, 2.6f), M("Portal"));
            Quaternion facing = Quaternion.Euler(0f, leftSide ? -90f : 90f, 0f);
            TextMeshPro label = WorldText("Label", gate, new Vector3(0.5f * side, 5.4f, 0f), facing, "", 5f, Color.black, new Vector2(5f, 2.4f));

            gate.gameObject.AddComponent<GateController>().EditorSetup(number, portal.GetComponent<Renderer>(), label);
        }

        private static void BuildWallState()
        {
            var root = new GameObject("WallState").transform;

            // 금 (벽에 붙은 가는 선) 10개
            Vector3[] crackPos =
            {
                new Vector3(-6f, 5f, 15.75f), new Vector3(5f, 3f, 15.75f), new Vector3(-14.75f, 6f, 10f),
                new Vector3(14.75f, 5.5f, -1f), new Vector3(1f, 6.5f, 15.75f), new Vector3(-14.75f, 3f, -9f),
                new Vector3(14.75f, 2.5f, 11f), new Vector3(-10f, 4f, 15.75f), new Vector3(10f, 6f, 15.75f),
                new Vector3(14.75f, 6.5f, -10f),
            };
            var cracks = new GameObject[crackPos.Length];
            for (int i = 0; i < crackPos.Length; i++)
            {
                bool sideWall = Mathf.Abs(crackPos[i].x) > 14f;
                Vector3 scale = sideWall ? new Vector3(0.05f, 2.2f, 0.06f) : new Vector3(0.06f, 2.2f, 0.05f);
                cracks[i] = Box($"Crack_{i}", root, crackPos[i], scale, M("Crack"), false);
                cracks[i].transform.rotation = sideWall ? Quaternion.Euler(25f + i * 7f, 0f, 0f) : Quaternion.Euler(0f, 0f, 20f + i * 9f);
            }

            // 유리 패널과 실루엣 (북쪽 벽)
            var glass = new GameObject[5];
            var people = new GameObject[5];
            for (int i = 0; i < 5; i++)
            {
                float x = -8f + i * 4f;
                glass[i] = Box($"Glass_{i}", root, new Vector3(x, 4f, 15.75f), new Vector3(3f, 3f, 0.1f), M("Glass"), false);
                people[i] = Box($"Silhouette_{i}", root, new Vector3(x, 3.7f, 15.68f), new Vector3(0.7f, 2.1f, 0.02f), M("Silhouette"), false);
            }

            // 검은 자국 (바닥)
            Vector3[] stainPos =
            {
                new Vector3(-11f, 0.01f, 8f), new Vector3(11f, 0.01f, 2f), new Vector3(-6f, 0.01f, -7f),
                new Vector3(7f, 0.01f, 11f), new Vector3(3f, 0.01f, -13f),
            };
            var stains = new GameObject[stainPos.Length];
            for (int i = 0; i < stainPos.Length; i++)
                stains[i] = Box($"Stain_{i}", root, stainPos[i], new Vector3(2.4f, 0.02f, 1.6f), M("Stain"), false);

            Light red = PointLight("RedLight", new Vector3(0f, 7f, 0f), new Color(1f, 0.1f, 0.05f), 0f, 35f);
            root.gameObject.AddComponent<WallStateController>().EditorSetup(cracks, glass, people, stains, red);
        }

        /// <summary>이전 회차의 낙서 6줄 (남쪽 벽 안쪽, 북쪽을 보는 사람이 읽음)</summary>
        private static void BuildGraffitiWall()
        {
            var root = new GameObject("GraffitiWall").transform;
            Vector3[] pos =
            {
                new Vector3(-6.5f, 1.3f, -15.75f), new Vector3(5.5f, 2.3f, -15.75f), new Vector3(-3.5f, 3.1f, -15.75f),
                new Vector3(7.5f, 1.1f, -15.75f), new Vector3(-9f, 2.5f, -15.75f), new Vector3(3f, 3.6f, -15.75f),
            };
            float[] tilt = { -4f, 3f, -2f, 5f, -6f, 2f };
            var texts = new TextMeshPro[pos.Length];
            for (int i = 0; i < pos.Length; i++)
            {
                texts[i] = WorldText($"Line_{i + 1}", root, pos[i], Quaternion.Euler(0f, 180f, tilt[i]), "", 3.2f,
                    new Color(0.3f, 0.2f, 0.2f, 0.8f), new Vector2(5f, 0.6f));
                texts[i].fontStyle = FontStyles.Italic;
            }
            var look = new GameObject("LookPoint").AddComponent<LookTrigger>();
            look.transform.SetParent(root, false);
            look.transform.position = new Vector3(0f, 2.2f, -15.6f);
            look.EditorSetup("", 9f);
            root.gameObject.AddComponent<GraffitiWall>().EditorSetup(texts, look);
        }

        /// <summary>민의 쪽지 15칸 추억 보드 (동쪽 벽 남쪽 끝, 서쪽에서 동쪽을 보는 사람이 읽음)</summary>
        private static void BuildMemoryBoard()
        {
            Quaternion face = Quaternion.Euler(0f, 90f, 0f);
            GameObject board = Box("MemoryBoard", null, new Vector3(14.72f, 2.4f, -10f), new Vector3(0.1f, 2.8f, 4.4f), M("Cork"));
            var root = new GameObject("MemoryBoardSlots").transform;

            var texts = new TextMeshPro[15];
            var papers = new Renderer[15];
            for (int i = 0; i < 15; i++)
            {
                int col = i % 5;
                int row = i / 5;
                // 왼쪽(남쪽 끝)부터 1번
                float z = -11.6f + col * 0.8f;
                float y = 3.2f - row * 0.8f;
                GameObject paper = Box($"Paper_{i + 1}", root, new Vector3(14.65f, y, z), new Vector3(0.02f, 0.6f, 0.7f), M("Paper"), false);
                papers[i] = paper.GetComponent<Renderer>();
                texts[i] = WorldText($"Slot_{i + 1}", root, new Vector3(14.62f, y, z), face, "?", 1.6f,
                    new Color(0.2f, 0.15f, 0.12f), new Vector2(0.68f, 0.55f));
            }
            WorldText("Title", root, new Vector3(14.62f, 4.1f, -10f), face, "추억 보드", 3f, new Color(0.25f, 0.2f, 0.18f), new Vector2(4f, 0.5f));
            TextMeshPro count = WorldText("Count", root, new Vector3(14.62f, 0.75f, -10f), face, "", 2f,
                new Color(0.3f, 0.3f, 0.3f), new Vector2(4f, 0.4f));
            board.AddComponent<MemoryBoard>().EditorSetup(texts, papers, count);
        }

        // ----- 던전 1~5 임시 공간 -----
        private static string BuildPlaceholderDungeon(int number)
        {
            Scene scene = NewScene();
            DungeonData d = LoadDungeonAsset(number); // 새 씬을 만든 뒤에 불러와야 null 이 되지 않는다
            Color theme = d.ThemeColor;
            SetupLighting(Color.Lerp(theme, Color.white, 0.6f) * 0.7f, 0.8f);

            Material floor = ThemeMat($"D{d.Number}_Floor", Color.Lerp(theme, Color.black, 0.55f));
            Material wall = ThemeMat($"D{d.Number}_Wall", Color.Lerp(theme, Color.white, 0.35f));

            var env = new GameObject("Environment").transform;
            Box("Floor", env, new Vector3(0f, -0.1f, 0f), new Vector3(18f, 0.2f, 18f), floor);
            Box("Wall_North", env, new Vector3(0f, 3f, 9f), new Vector3(18f, 6f, 0.4f), wall);
            Box("Wall_South", env, new Vector3(0f, 3f, -9f), new Vector3(18f, 6f, 0.4f), wall);
            Box("Wall_West", env, new Vector3(-9f, 3f, 0f), new Vector3(0.4f, 6f, 18f), wall);
            Box("Wall_East", env, new Vector3(9f, 3f, 0f), new Vector3(0.4f, 6f, 18f), wall);
            Box("Ceiling", env, new Vector3(0f, 6.1f, 0f), new Vector3(18f, 0.2f, 18f), wall);
            PointLight("Light", new Vector3(0f, 5f, 0f), Color.white, 3f, 20f);

            WorldText("Info", env, new Vector3(0f, 3.6f, 8.7f), Quaternion.identity,
                $"{d.Number}. {d.DisplayName}\n<size=60%>{d.GoalText}</size>\n\n" +
                "<size=45%>이 던전의 실제 게임은 다음 단계에서 만듭니다.\n" +
                "유물 둘 중 하나를 줍고 빨간 버튼으로 클리어하세요.\n" +
                "진실 유물은 구석의 높은 단 위에 있습니다.\n" +
                "민의 쪽지 3장이 방 곳곳에 숨어 있습니다.</size>",
                6f, Color.black, new Vector2(14f, 5f));

            FirstPersonController player = CreatePlayer(new Vector3(0f, 0f, -7f), 0f, Color.black);
            UIFactory.BuildHUD(font, true, true);
            UIFactory.CreateEventSystem();

            var manager = new GameObject("DungeonManager").AddComponent<DungeonManager>();

            // 개발용 클리어 버튼
            GameObject button = Box("DevClearSwitch", null, new Vector3(0f, 0.5f, 2f), new Vector3(1f, 1f, 1f), M("DevRed"));
            button.AddComponent<DevClearSwitch>().EditorSetup(manager);

            // 방해 유물: 시작 지점 근처 (쉬움)
            ArtifactPickup cover = BuildPickup(d.CoverArtifact, manager, new Vector3(-3.5f, 0f, -5f), 0f);

            // 진실 유물: 구석의 높은 단 위 (점프 필요)
            Box("Step", env, new Vector3(5.2f, 0.3f, 4.6f), new Vector3(1.2f, 0.6f, 1.2f), wall);
            Box("HighLedge", env, new Vector3(7f, 0.6f, 7f), new Vector3(3f, 1.2f, 3f), wall);
            Box("Pillar", env, new Vector3(4.5f, 3f, 7.5f), new Vector3(1f, 6f, 1f), wall);
            ArtifactPickup truth = BuildPickup(d.TruthArtifact, manager, new Vector3(7.3f, 1.2f, 7.3f), 0f);

            // 출구 (클리어 후 표시)
            GameObject exit = Box("ExitPortal", null, new Vector3(0f, 1.7f, -8.7f), new Vector3(2.4f, 3.4f, 0.2f), M("Portal"));
            exit.AddComponent<DungeonExit>();

            // 민의 쪽지 3장: 쉬운 곳 / 기둥 뒤 / 먼 구석
            int first = (d.Number - 1) * 3;
            Box("NoteCrate", env, new Vector3(-6f, 0.4f, -2f), new Vector3(0.8f, 0.8f, 0.8f), wall);
            BuildNote(first, new Vector3(-6f, 1.0f, -2f), 20f);
            BuildNote(first + 1, new Vector3(4.5f, 0.45f, 8.4f), -35f);
            BuildNote(first + 2, new Vector3(-8.2f, 0.45f, 8.2f), 60f);

            Transform spawn = Marker("Spawn", new Vector3(0f, 0f, -7f), 0f);
            manager.EditorSetup(d, player, spawn, new[] { truth, cover }, exit);
            return SaveScene(scene, d.SceneName);
        }

        /// <summary>민의 쪽지 한 장 (살짝 빛나는 종이 + 작은 불빛)</summary>
        private static void BuildNote(int index, Vector3 position, float yaw)
        {
            GameObject note = Box($"Note_{index + 1:00}", null, position, new Vector3(0.32f, 0.03f, 0.42f), M("NoteGlow"));
            note.transform.rotation = Quaternion.Euler(12f, yaw, 0f);
            // 얇은 종이라 조준이 어렵지 않도록 판정 상자를 키운다
            var col = note.GetComponent<BoxCollider>();
            if (col != null) col.size = new Vector3(1.4f, 8f, 1.4f);
            note.AddComponent<NotePickup>().EditorSetup(index);
            Light l = PointLight("Glow", position + Vector3.up * 0.3f, new Color(1f, 0.85f, 0.55f), 0.6f, 2.2f);
            l.transform.SetParent(note.transform, true);
        }

        private static ArtifactPickup BuildPickup(ArtifactData data, DungeonManager manager, Vector3 basePos, float yaw)
        {
            var root = new GameObject($"Artifact_{data.Id}").transform;
            root.SetPositionAndRotation(basePos, Quaternion.Euler(0f, yaw, 0f));
            Box("Pedestal", root, new Vector3(0f, 0.45f, 0f), new Vector3(0.6f, 0.9f, 0.6f), M("Pedestal"));
            GameObject item = Box("Item", root, new Vector3(0f, 1.2f, 0f), Vector3.one * 0.45f, M("Artifact"));
            item.transform.localRotation = Quaternion.Euler(30f, 45f, 0f);
            TextMeshPro label = WorldText("Label", root, new Vector3(0f, 1.9f, 0f), Quaternion.identity, data.DisplayName, 3f, Color.white, new Vector2(3f, 0.8f));

            var pickup = root.gameObject.AddComponent<ArtifactPickup>();
            pickup.EditorSetup(data, manager, item.GetComponent<Renderer>(), item.GetComponent<Collider>(), label);
            return pickup;
        }

        // ----- 던전 6 -----
        private static string BuildDungeon6(int number)
        {
            Scene scene = NewScene();
            DungeonData d = LoadDungeonAsset(number);
            SetupLighting(new Color(0.55f, 0.55f, 0.6f), 0.4f);
            var env = new GameObject("Environment").transform;

            const float spacing = 14f;   // 방 사이 간격
            const float half = 5f;       // 방 절반 크기
            const float height = 4f;
            string[] puzzleNames = { "깨진 알", "15단 계단", "폐광 레일", "서버 회로", "그림자" };

            for (int i = 0; i < 5; i++)
            {
                float cz = i * spacing;
                var room = new GameObject($"Room_{i + 1}").transform;
                room.position = new Vector3(0f, 0f, cz);

                Box("Floor", room, new Vector3(0f, -0.1f, 0f), new Vector3(half * 2f, 0.2f, half * 2f), M("D6Floor"));
                Box("Ceiling", room, new Vector3(0f, height + 0.1f, 0f), new Vector3(half * 2f, 0.2f, half * 2f), M("LobbyWall"));
                GameObject west = Box("Wall_West", room, new Vector3(-half, height / 2f, 0f), new Vector3(0.3f, height, half * 2f), M("LobbyWall"));
                GameObject east = Box("Wall_East", room, new Vector3(half, height / 2f, 0f), new Vector3(0.3f, height, half * 2f), M("LobbyWall"));
                PointLight("Light", new Vector3(0f, height - 0.4f, cz), Color.white, 1.6f, 12f);

                // 뒤쪽 벽: 첫 방은 막힘, 나머지는 통로 구멍
                if (i == 0) Box("Wall_Back", room, new Vector3(0f, height / 2f, -half), new Vector3(half * 2f, height, 0.3f), M("LobbyWall"));
                else WallWithGap(room, -half, half, height);

                // 앞쪽 벽 + 문
                WallWithGap(room, half, half, height);
                GameObject door = Box("MemoryDoor", room, new Vector3(0f, 1.5f, half), new Vector3(3f, 3f, 0.35f), M("GateFrame"));
                door.AddComponent<MemoryDoor>().EditorSetup(i, door.transform,
                    new[] { west.GetComponent<Renderer>(), east.GetComponent<Renderer>() });
                WorldText("DoorLabel", room, new Vector3(0f, 3.5f, half - 0.2f), Quaternion.identity,
                    $"{i + 1}번 문\n<size=60%>열쇠 + 던전 {i + 1}의 유물</size>", 3f, Color.black, new Vector2(4f, 1f));

                // 퍼즐 자리 (개발용 버튼)
                GameObject puzzle = Box("DevPuzzleButton", room, new Vector3(2.8f, 0.5f, -1.5f), new Vector3(0.9f, 1f, 0.9f), M("DevRed"));
                puzzle.AddComponent<DevPuzzleButton>().EditorSetup(i);
                WorldText("PuzzleLabel", room, new Vector3(2.8f, 1.8f, -1.5f), Quaternion.identity,
                    $"{i + 1}번 방 - {puzzleNames[i]}\n<size=60%>[개발용] 퍼즐 자리</size>", 2.5f, Color.black, new Vector2(3f, 1f));

                // 다음 방으로 가는 통로
                float corridorZ = cz + spacing / 2f;
                var corridor = new GameObject($"Corridor_{i + 1}").transform;
                corridor.position = new Vector3(0f, 0f, corridorZ);
                float len = spacing - half * 2f;
                Box("Floor", corridor, new Vector3(0f, -0.1f, 0f), new Vector3(3f, 0.2f, len + 0.4f), M("D6Floor"));
                Box("Ceiling", corridor, new Vector3(0f, 3.1f, 0f), new Vector3(3f, 0.2f, len + 0.4f), M("LobbyWall"));
                Box("Wall_L", corridor, new Vector3(-1.65f, 1.5f, 0f), new Vector3(0.3f, 3f, len + 0.4f), M("LobbyWall"));
                Box("Wall_R", corridor, new Vector3(1.65f, 1.5f, 0f), new Vector3(0.3f, 3f, len + 0.4f), M("LobbyWall"));
            }

            // 최종 기억 복원 구역
            float fz = 5 * spacing;
            var final = new GameObject("FinalRoom").transform;
            final.position = new Vector3(0f, 0f, fz);
            Box("Floor", final, new Vector3(0f, -0.1f, 0f), new Vector3(12f, 0.2f, 12f), M("D6Floor"));
            Box("Wall_West", final, new Vector3(-6f, 3f, 0f), new Vector3(0.3f, 6f, 12f), M("LobbyWall"));
            Box("Wall_East", final, new Vector3(6f, 3f, 0f), new Vector3(0.3f, 6f, 12f), M("LobbyWall"));
            Box("Wall_Front", final, new Vector3(0f, 3f, 6f), new Vector3(12f, 6f, 0.3f), M("LobbyWall"));
            WallWithGap(final, -6f, 6f, 6f);
            GameObject finalCube = Box("FinalMemoryCube", final, new Vector3(0f, 1.6f, 1f), Vector3.one * 1.2f, M("Cube"));
            finalCube.transform.localRotation = Quaternion.Euler(45f, 0f, 45f);
            finalCube.AddComponent<FinalMemoryCube>();
            PointLight("FinalLight", new Vector3(0f, 4f, fz), Color.white, 3f, 15f);

            FirstPersonController player = CreatePlayer(new Vector3(0f, 0f, -3f), 0f, Color.black);
            UIFactory.BuildHUD(font, true, true);
            UIFactory.CreateEventSystem();
            Transform spawn = Marker("Spawn", new Vector3(0f, 0f, -3f), 0f);
            new GameObject("Dungeon6Manager").AddComponent<Dungeon6Manager>().EditorSetup(player, spawn);
            BuildLetterScene(player.transform, new Vector3(0f, 0f, fz));

            return SaveScene(scene, d.SceneName);
        }

        /// <summary>최종 방 히든 장면: 쪽지 15장이 큐브 위로 모여 민의 편지가 된다</summary>
        private static void BuildLetterScene(Transform player, Vector3 roomCenter)
        {
            var root = new GameObject("MinLetterScene").transform;
            root.position = roomCenter;
            var gather = new GameObject("GatherPoint").transform;
            gather.SetParent(root, false);
            gather.localPosition = new Vector3(0f, 3.1f, 1f);

            var papers = new Transform[GameSaveData.NoteCount];
            for (int i = 0; i < papers.Length; i++)
            {
                float angle = i * Mathf.PI * 2f / papers.Length;
                Vector3 local = new Vector3(Mathf.Cos(angle) * 3.4f, 1.3f + (i % 3) * 0.6f, 1f + Mathf.Sin(angle) * 3.4f);
                GameObject paper = Box($"LetterPaper_{i + 1:00}", root, local, new Vector3(0.3f, 0.4f, 0.02f), M("NoteGlow"), false);
                paper.transform.localRotation = Quaternion.Euler(0f, -angle * Mathf.Rad2Deg + 90f, (i % 2 == 0) ? 8f : -8f);
                papers[i] = paper.transform;
            }
            Light glow = PointLight("LetterGlow", roomCenter + new Vector3(0f, 3.1f, 1f), new Color(1f, 0.82f, 0.55f), 0f, 9f);
            glow.transform.SetParent(root, true);

            root.gameObject.AddComponent<MinLetterScene>().EditorSetup(player, gather, papers, glow, LetterText());
        }

        private static string LetterText() =>
            "<size=85%>진우에게.\n\n" +
            "이거 읽을 때쯤이면 너 화가 많이 나 있겠지. 그래도 끝까지 읽어 줘. " +
            "라면 물은 못 맞춰도, 넌 원래 끝까지 하는 애잖아.\n\n" +
            "엄마가 너를 우리 둘째라고 부르던 날, 사실 하나도 안 서운했어. " +
            "지켜야 할 사람이 하나 더 생긴 것 같아서 좋았어.\n\n" +
            "LOBBY는 엄마 때문에 시작했지만, 나는 그걸 만드는 너를 보는 게 더 좋았어. " +
            "설계도 위에 엎드려 자던 너, 누나 도시락 반찬을 몰래 바꿔 먹던 너.\n\n" +
            "번호로 불리는 사람들 일은 알고 있어. 그래서 내일 다 말할 거야. " +
            "그 전에 너한테 먼저 말하고 싶었어. 네가 직접 말하면, 나는 옆에 서 있을게.\n\n" +
            "엄마는 끝내 내 이름을 못 불렀지만 괜찮아. 대신 내가 기억할게. " +
            "엄마도, 너도, 우리가 이걸 왜 시작했는지도.\n\n" +
            "그러니까 도망치지 마. 같이 책임지자.\n\n" +
            "- 너의 친구, 민</size>";

        /// <summary>가운데에 폭 3m 통로 구멍이 있는 벽 (z 위치, 벽 절반 너비, 높이)</summary>
        private static void WallWithGap(Transform parent, float z, float halfWidth, float height)
        {
            float gapHalf = 1.5f;
            float segWidth = halfWidth - gapHalf;
            Box("Wall_L", parent, new Vector3(-(gapHalf + segWidth / 2f), height / 2f, z), new Vector3(segWidth, height, 0.3f), M("LobbyWall"));
            Box("Wall_R", parent, new Vector3(gapHalf + segWidth / 2f, height / 2f, z), new Vector3(segWidth, height, 0.3f), M("LobbyWall"));
            Box("Lintel", parent, new Vector3(0f, (height + 3f) / 2f, z), new Vector3(gapHalf * 2f, height - 3f, 0.3f), M("LobbyWall"));
        }

        // ----- 엔딩 -----
        private static string BuildEnding()
        {
            Scene scene = NewScene();
            CreateUICamera(Color.black);

            Canvas canvas = UIFactory.CreateCanvas("EndingCanvas", 0);
            Transform root = canvas.transform;
            UIFactory.Stretch(UIFactory.CreatePanel(root, "Background", Color.black).rectTransform);

            Image lineRoot = UIFactory.CreatePanel(root, "Lines", new Color(0f, 0f, 0f, 0f));
            UIFactory.Stretch(lineRoot.rectTransform);
            var group = lineRoot.gameObject.AddComponent<CanvasGroup>();

            var speaker = UIFactory.CreateText(lineRoot.transform, "Speaker", font, 32, TextAlignmentOptions.Center, new Color(0.65f, 0.65f, 0.7f));
            UIFactory.Place(speaker.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 90f), new Vector2(1200f, 50f));
            var line = UIFactory.CreateText(lineRoot.transform, "Line", font, 42, TextAlignmentOptions.Center, Color.white);
            UIFactory.Place(line.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 0f), new Vector2(1500f, 140f));
            var sceneText = UIFactory.CreateText(lineRoot.transform, "SceneText", font, 36, TextAlignmentOptions.Center, new Color(0.75f, 0.8f, 0.9f));
            UIFactory.Place(sceneText.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1500f, 300f));
            sceneText.fontStyle = FontStyles.Italic;

            var credit = UIFactory.CreateText(root, "Credit", font, 48, TextAlignmentOptions.Center, Color.white);
            UIFactory.Place(credit.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1200f, 400f));
            var hint = UIFactory.CreateText(root, "Hint", font, 22, TextAlignmentOptions.Center, new Color(0.5f, 0.5f, 0.5f), "좌클릭 / Space - 다음");
            UIFactory.Place(hint.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(900f, 40f));

            canvas.gameObject.AddComponent<EndingPlayer>().EditorSetup(group, speaker, line, sceneText, credit, hint);
            return SaveScene(scene, "Ending");
        }

        // =====================================================================
        // 도우미
        // =====================================================================

        /// <summary>
        /// 새 씬을 만든다. 새 씬을 만들면 Unity 가 쓰지 않는 에셋을 메모리에서 내리므로
        /// 들고 있던 폰트, 머티리얼 참조를 다시 불러온다.
        /// </summary>
        private static Scene NewScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            if (font == null) font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
            return scene;
        }

        private static string SaveScene(Scene scene, string name)
        {
            string path = $"{SceneFolder}/{name}.unity";
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, path);
            return path;
        }

        private static void SetupLighting(Color ambient, float sunIntensity)
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = ambient;
            var sun = new GameObject("Directional Light").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = sunIntensity;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(55f, -30f, 0f);
        }

        private static void CreateUICamera(Color background)
        {
            var cam = new GameObject("Main Camera").AddComponent<Camera>();
            cam.tag = "MainCamera";
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = background;
        }

        private static FirstPersonController CreatePlayer(Vector3 position, float yaw, Color background)
        {
            var go = new GameObject("Player");
            go.tag = "Player";
            go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));

            var cc = go.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.35f;
            cc.center = new Vector3(0f, 0.9f, 0f);
            cc.stepOffset = 0.35f;

            var fpc = go.AddComponent<FirstPersonController>();
            var pivot = new GameObject("CameraPivot").transform;
            pivot.SetParent(go.transform, false);
            pivot.localPosition = new Vector3(0f, 1.6f, 0f);

            var cam = pivot.gameObject.AddComponent<Camera>();
            cam.tag = "MainCamera";
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = background;
            cam.nearClipPlane = 0.05f;
            cam.fieldOfView = 70f;
            pivot.gameObject.AddComponent<AudioListener>();

            fpc.EditorSetup(pivot);
            go.AddComponent<PlayerInteractor>().EditorSetup(cam);
            return fpc;
        }

        private static GameObject Box(string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat, bool collider = true)
        {
            GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name = name;
            if (parent != null) g.transform.SetParent(parent, false);
            g.transform.localPosition = localPos;
            g.transform.localScale = scale;
            g.GetComponent<Renderer>().sharedMaterial = mat;
            if (!collider) Object.DestroyImmediate(g.GetComponent<Collider>());
            return g;
        }

        private static Light PointLight(string name, Vector3 position, Color color, float intensity, float range)
        {
            var l = new GameObject(name).AddComponent<Light>();
            l.type = LightType.Point;
            l.transform.position = position;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            return l;
        }

        private static Transform Marker(string name, Vector3 position, float yaw)
        {
            var t = new GameObject(name).transform;
            t.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            return t;
        }

        /// <summary>3D 공간 글자. TextMeshPro 는 transform.forward 방향을 바라보는 사람에게 바로 읽힌다.</summary>
        private static TextMeshPro WorldText(string name, Transform parent, Vector3 localPos, Quaternion localRot,
            string text, float size, Color color, Vector2 area)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            var t = go.AddComponent<TextMeshPro>();
            if (font != null) t.font = font;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = TextAlignmentOptions.Center;
            t.rectTransform.sizeDelta = area;
            return t;
        }

        /// <summary>
        /// TMP 필수 리소스(셰이더, 설정)가 없으면 ugui 패키지 안의 unitypackage 를 자동으로 가져온다.
        /// 가져오기는 비동기라서, 가져온 뒤에는 메뉴를 한 번 더 실행해야 한다.
        /// </summary>
        private static bool EnsureTmpEssentials()
        {
            if (AssetDatabase.FindAssets("t:TMP_Settings").Length > 0) return true;

            var info = UnityEditor.PackageManager.PackageInfo.FindForAssetPath("Packages/com.unity.ugui");
            string package = info != null
                ? Path.Combine(info.resolvedPath, "Package Resources", "TMP Essential Resources.unitypackage")
                : null;

            if (package != null && File.Exists(package))
            {
                AssetDatabase.ImportPackage(package, false);
                EditorUtility.DisplayDialog("TMP 필수 리소스",
                    "TextMesh Pro 필수 리소스를 가져왔습니다.\n가져오기가 끝나면 LOBBY > 전체 생성 을 한 번 더 실행하세요.", "확인");
            }
            else
            {
                EditorUtility.DisplayDialog("TMP 필수 리소스",
                    "메뉴 Window > TextMeshPro > Import TMP Essential Resources 를 먼저 실행한 뒤\nLOBBY > 전체 생성 을 다시 실행하세요.", "확인");
            }
            return false;
        }

        /// <summary>한글 TTF 로 동적 TMP 폰트 에셋을 만든다 (필요한 글자를 실행 중에 자동으로 추가)</summary>
        private static void LoadFont()
        {
            font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
            if (font != null) return;

            var ttf = AssetDatabase.LoadAssetAtPath<Font>(FontTtfPath);
            if (ttf == null)
            {
                Debug.LogWarning($"[LOBBY] 한글 폰트 파일이 없습니다: {FontTtfPath}. 한글이 네모로 보일 수 있습니다.");
                return;
            }

            font = TMP_FontAsset.CreateFontAsset(ttf);
            if (font == null)
            {
                Debug.LogWarning("[LOBBY] 한글 TMP 폰트 에셋을 만들지 못했습니다.");
                return;
            }
            font.name = "NotoSansKR SDF";
            AssetDatabase.CreateAsset(font, FontAssetPath);
            if (font.atlasTextures != null && font.atlasTextures.Length > 0 && font.atlasTextures[0] != null)
            {
                font.atlasTextures[0].name = "NotoSansKR SDF Atlas";
                AssetDatabase.AddObjectToAsset(font.atlasTextures[0], font);
            }
            if (font.material != null)
            {
                font.material.name = "NotoSansKR SDF Material";
                AssetDatabase.AddObjectToAsset(font.material, font);
            }
            EditorUtility.SetDirty(font);
            AssetDatabase.SaveAssets();
            Debug.Log("[LOBBY] 한글 TMP 폰트 에셋 생성: " + FontAssetPath);
        }

        private static void CreateMaterials()
        {
            mats.Clear();
            MakeMat("LobbyFloor", new Color(0.8f, 0.8f, 0.82f));
            MakeMat("LobbyWall", new Color(0.88f, 0.88f, 0.9f));
            MakeMat("GateFrame", new Color(0.2f, 0.2f, 0.23f));
            MakeMat("Portal", Color.white, 1.5f);
            MakeMat("Cube", new Color(0.8f, 0.8f, 0.85f), 1f);
            MakeMat("Pedestal", new Color(0.75f, 0.75f, 0.78f));
            MakeMat("Artifact", Color.white, 1f);
            MakeMat("Paper", new Color(0.98f, 0.96f, 0.9f));
            MakeMat("Crack", new Color(0.15f, 0.15f, 0.17f));
            MakeMat("Glass", new Color(0.55f, 0.72f, 0.85f), 0.25f);
            MakeMat("Silhouette", new Color(0.08f, 0.09f, 0.12f));
            MakeMat("Stain", new Color(0.05f, 0.04f, 0.04f));
            MakeMat("DevRed", new Color(0.85f, 0.15f, 0.15f), 0.6f);
            MakeMat("D6Floor", new Color(0.82f, 0.82f, 0.85f));
            MakeMat("Skin", new Color(0.86f, 0.7f, 0.6f));
            MakeMat("Callus", new Color(0.78f, 0.62f, 0.5f));
            MakeMat("RedStain", new Color(0.45f, 0.07f, 0.06f));
            MakeMat("Cork", new Color(0.62f, 0.48f, 0.33f));
            MakeMat("NoteGlow", new Color(1f, 0.93f, 0.72f), 0.9f);
        }

        private static Material M(string name)
        {
            if (mats.TryGetValue(name, out Material m) && m != null) return m;
            m = AssetDatabase.LoadAssetAtPath<Material>($"{MatFolder}/{name}.mat");
            if (m != null)
            {
                mats[name] = m;
                return m;
            }
            return MakeMat(name, Color.magenta);
        }

        private static Material ThemeMat(string name, Color color) => MakeMat(name, color);

        private static Material MakeMat(string name, Color color, float emission = 0f)
        {
            string path = $"{MatFolder}/{name}.mat";
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(shader);
                AssetDatabase.CreateAsset(m, path);
            }
            m.shader = shader;
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", 0.2f);
            if (emission > 0f)
            {
                m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                m.SetColor("_EmissionColor", color * emission);
            }
            else
            {
                m.DisableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", Color.black);
            }
            EditorUtility.SetDirty(m);
            mats[name] = m;
            return m;
        }

        private static DungeonData LoadDungeonAsset(int number) =>
            AssetDatabase.LoadAssetAtPath<DungeonData>($"{DataFolder}/Dungeons/Dungeon{number}.asset");

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<T>();
                AssetDatabase.CreateAsset(asset, path);
            }
            return asset;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
