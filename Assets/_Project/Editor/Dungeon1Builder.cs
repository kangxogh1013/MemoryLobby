using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace MemoryLobby.EditorTools
{
    /// <summary>
    /// 던전 1 거대 알 클리커 씬 생성 (기획서 v0.3 던전 1).
    /// 입구 홀 10x10 > 복도 40m (알바 방 12개) > 원형 알 방 지름 30m, 천장 20m
    /// </summary>
    public static partial class ProjectBuilder
    {
        private const string EggConfigPath = DataFolder + "/Dungeon1/EggClickerConfig.asset";
        private const string D1SimPath = DataFolder + "/Dungeon1/D1_Simulation.txt";

        // 배치 상수
        private const float CorridorStart = 5f;
        private const float CorridorLength = 40f;
        private const float CorridorHalfWidth = 3f;
        private const float RoomOuter = 8f;          // 알바 방 바깥 벽 x
        private const float EggRoomRadius = 15f;
        private const float EggRoomHeight = 20f;
        private static readonly Vector3 EggRoomCenter = new Vector3(0f, 0f, CorridorStart + CorridorLength + EggRoomRadius);

        // ------------------------------------------------------------------
        // 메뉴
        // ------------------------------------------------------------------

        [MenuItem("LOBBY/테스트/던전 1 - 돈 1억 지급", priority = 110)]
        public static void TestD1Money()
        {
            EggClickerSave s = LoadD1Save();
            s.money += 1e8;
            SaveSystem.SaveDungeon(0, 1, s);
            Debug.Log("[LOBBY] 슬롯 0 던전 1: 돈 1억 지급");
        }

        [MenuItem("LOBBY/테스트/던전 1 - 알 체력 1000 으로", priority = 111)]
        public static void TestD1AlmostBreak()
        {
            EggClickerSave s = LoadD1Save();
            s.eggHp = 1000;
            s.eggBroken = false;
            SaveSystem.SaveDungeon(0, 1, s);
            Debug.Log("[LOBBY] 슬롯 0 던전 1: 알 체력 1000");
        }

        [MenuItem("LOBBY/테스트/던전 1 - 알바 방 전부 열기 + 3명씩", priority = 113)]
        public static void TestD1Workers()
        {
            EggClickerSave s = LoadD1Save();
            const double unlockAll = 3e7;
            if (s.totalDamage < unlockAll)
            {
                s.eggHp = System.Math.Max(1, s.eggHp - (unlockAll - s.totalDamage));
                s.totalDamage = unlockAll;
            }
            for (int i = 0; i < s.workerCounts.Length; i++) s.workerCounts[i] = System.Math.Max(s.workerCounts[i], 3);
            SaveSystem.SaveDungeon(0, 1, s);
            Debug.Log("[LOBBY] 슬롯 0 던전 1: 알바 방 12개 열림, 알바 3명씩");
        }

        [MenuItem("LOBBY/테스트/던전 1 - 클리어 시뮬레이션 (파일로 저장)", priority = 112)]
        public static void TestD1Simulation()
        {
            var cfg = AssetDatabase.LoadAssetAtPath<EggClickerConfig>(EggConfigPath);
            if (cfg == null)
            {
                Debug.LogError("[LOBBY] EggClickerConfig 가 없습니다. 전체 생성을 먼저 실행하세요.");
                return;
            }
            string result = cfg.Simulate(1f) + "\n\n" + cfg.Simulate(0.5f);
            File.WriteAllText(D1SimPath, result);
            AssetDatabase.Refresh();
            Debug.Log(result);
        }

        private static EggClickerSave LoadD1Save()
        {
            var cfg = AssetDatabase.LoadAssetAtPath<EggClickerConfig>(EggConfigPath);
            EggClickerSave s = SaveSystem.LoadDungeon<EggClickerSave>(0, 1);
            s.Validate();
            if (!s.started)
            {
                s.started = true;
                s.eggHp = cfg != null ? cfg.EggMaxHp : 1e8;
            }
            return s;
        }

        // ------------------------------------------------------------------
        // 데이터
        // ------------------------------------------------------------------

        private static EggClickerConfig BuildEggConfig()
        {
            EnsureFolder(DataFolder + "/Dungeon1");
            var cfg = LoadOrCreate<EggClickerConfig>(EggConfigPath);

            EggUpgradeDef U(string n, string d, int max, double cost, float growth) =>
                new EggUpgradeDef { name = n, description = d, maxLevel = max, baseCost = cost, costGrowth = growth };

            var upgrades = new[]
            {
                U("대미지 증가", "클릭 대미지가 Lv당 1.6배", 20, 20, 2.2f),
                U("공속 증가", "누르고 있을 때 초당 공격 +0.5회", 10, 100, 3f),
                U("크리티컬 확률", "Lv당 +3%, 크리티컬은 3배 대미지", 10, 500, 3f),
                U("버닝", "3초 안에 15번 때리면 5초간 클릭 대미지 2배", 1, 5000, 1f),
                U("버닝 지속 시간", "버닝 시간 Lv당 +1초", 5, 20000, 3f),
                U("이속 증가", "이동 속도 Lv당 +10%", 5, 1000, 2f),
                U("점프 증가", "점프 높이 Lv당 +15%", 5, 1000, 2f),
                U("숨은 발판 보기", "투명 발판이 10초간 보인다 (재사용 가능)", 1, 50000, 1f),
            };

            // 기획서 표 + 시뮬레이션 조정 (알바 DPS 1.5배: 최적 20분, 클릭 절반 22분)
            string[] jobs = { "병아리 알바", "망치 알바", "곡괭이 알바", "드릴 기사", "착암기 기사", "굴착기 기사",
                              "철거반", "폭파 전문가", "레이저 기술자", "운석 소환사", "시간 가속자", "기억의 파수꾼" };
            double[] unlock = { 100, 500, 1000, 5000, 1e4, 5e4, 1e5, 5e5, 1e6, 5e6, 1e7, 3e7 };
            double[] price = { 50, 300, 800, 4000, 1e4, 5e4, 1.2e5, 6e5, 1.5e6, 7e6, 1.5e7, 4e7 };
            double[] dps = { 2, 8, 18, 75, 180, 750, 1800, 7500, 18000, 75000, 180000, 525000 };

            var workers = new EggWorkerDef[12];
            for (int i = 0; i < 12; i++)
            {
                workers[i] = new EggWorkerDef
                {
                    plateName = $"피험자 {i + 1:00}",
                    jobName = jobs[i],
                    unlockDamage = unlock[i],
                    basePrice = price[i],
                    dps = dps[i],
                    color = Color.HSVToRGB(i / 12f, 0.45f, 0.85f),
                };
            }
            cfg.EditorInit(upgrades, workers);
            EditorUtility.SetDirty(cfg);
            return cfg;
        }

        // ------------------------------------------------------------------
        // 씬
        // ------------------------------------------------------------------

        private static string BuildDungeon1(int number)
        {
            ConfigureD1Art(); // Art/D1 텍스처 가져오기 설정 (새 씬을 만들기 전에)
            Scene scene = NewScene();
            DungeonData d = LoadDungeonAsset(number);
            var cfg = AssetDatabase.LoadAssetAtPath<EggClickerConfig>(EggConfigPath);
            SetupLighting(new Color(0.42f, 0.39f, 0.33f), 0.35f);

            // 텍스처: 피그마 'LOBBY - 던전 1 아트' (Art/D1/Textures)
            Material floor = TexMat("D1_Floor", "Textures/T_D1_Floor.png", new Color(0.32f, 0.28f, 0.2f), Vector2.one);
            Material wall = TexMat("D1_Wall", "Textures/T_D1_Wall.png", new Color(0.78f, 0.7f, 0.52f), Vector2.one);
            Material ceiling = TexMat("D1_Ceiling", "Textures/T_D1_Ceiling.png", new Color(0.75f, 0.65f, 0.48f), Vector2.one);
            Material eggWall = TexMat("D1_EggRoomWall", "Textures/T_D1_EggRoomWall.png", new Color(0.75f, 0.66f, 0.48f), Vector2.one);
            Material eggMat = TexMat("D1_Egg", "Textures/T_D1_EggShell.png", new Color(0.98f, 0.93f, 0.8f), new Vector2(2f, 2f), 0.15f);
            Material crackMat = MakeMat("D1_Crack", new Color(0.12f, 0.08f, 0.05f));
            Material hidden = TexMat("D1_HiddenPlatform", "Textures/T_D1_HiddenPlatform.png", new Color(0.55f, 0.85f, 1f), Vector2.one, 1.2f);
            Material shelf = ThemeMat("D1_Shelf", new Color(0.45f, 0.35f, 0.25f));

            var env = new GameObject("Environment").transform;

            // ----- 입구 홀 -----
            var hall = new GameObject("EntranceHall").transform;
            hall.SetParent(env, false);
            Box("Floor", hall, new Vector3(0f, -0.1f, 0f), new Vector3(10f, 0.2f, 10f), floor);
            Box("Ceiling", hall, new Vector3(0f, 4.1f, 0f), new Vector3(10f, 0.2f, 10f), wall);
            Box("Wall_South", hall, new Vector3(0f, 2f, -5f), new Vector3(10f, 4f, 0.3f), wall);
            Box("Wall_West", hall, new Vector3(-5f, 2f, 0f), new Vector3(0.3f, 4f, 10f), wall);
            Box("Wall_East", hall, new Vector3(5f, 2f, 0f), new Vector3(0.3f, 4f, 10f), wall);
            Box("Wall_North_L", hall, new Vector3(-4f, 2f, 5f), new Vector3(2f, 4f, 0.3f), wall);
            Box("Wall_North_R", hall, new Vector3(4f, 2f, 5f), new Vector3(2f, 4f, 0.3f), wall);
            PointLight("HallLight", new Vector3(0f, 3.6f, 0f), new Color(1f, 0.9f, 0.75f), 2f, 12f);

            Quad("InfoBoard", hall, new Vector3(-4.84f, 2.6f, 0f), FaceToward(Vector3.right), new Vector2(8.4f, 4.2f),
                CutoutMat("D1_SignBoard", "Signs/SG_D1_Board.png", false));
            WorldText("Info", hall, new Vector3(-4.8f, 2.6f, 0f), Quaternion.Euler(0f, -90f, 0f),
                $"{d.Number}. {d.DisplayName}\n<size=55%>{d.GoalText}\n\n좌클릭으로 알을 때리면 대미지만큼 돈을 번다\n" +
                "누적 대미지가 쌓이면 복도의 알바 방이 열린다</size>", 4.5f, new Color(0.15f, 0.12f, 0.08f), new Vector2(8f, 3f));

            // 플레이어, HUD
            FirstPersonController player = CreatePlayer(new Vector3(0f, 0f, -3f), 0f, new Color(0.08f, 0.07f, 0.05f));
            UIFactory.BuildHUD(font, true, true);
            UIFactory.CreateEventSystem();

            var manager = new GameObject("DungeonManager").AddComponent<DungeonManager>();
            var egg = new GameObject("EggClickerManager").AddComponent<EggClickerManager>();

            // 출구 (클리어 후 표시)
            GameObject exit = Box("ExitPortal", null, new Vector3(0f, 1.7f, -4.7f), new Vector3(2.4f, 3.4f, 0.2f), M("Portal"));
            exit.AddComponent<DungeonExit>();

            // 상점 카운터
            GameObject counter = Box("ShopCounter", hall, new Vector3(3.6f, 0.55f, 0.5f), new Vector3(1.2f, 1.1f, 3f), M("Pedestal"));
            Quad("ShopSign", hall, new Vector3(4.84f, 2.7f, 0.5f), FaceToward(Vector3.left), new Vector2(2.8f, 1.4f),
                CutoutMat("D1_SignShop", "Signs/SG_D1_Shop.png", false));
            EggShop shop = counter.AddComponent<EggShop>();
            BuildNote(0, new Vector3(3.6f, 1.35f, -0.6f), 30f); // 쪽지 1: 상점 카운터 위 (쉬움)

            // ----- 복도와 알바 방 -----
            WorkerRoom[] rooms = BuildCorridorAndRooms(env, floor, wall, egg, cfg,
                TexMat("D1_Door", "Textures/T_D1_Door.png", new Color(0.3f, 0.32f, 0.35f), Vector2.one));
            // 쪽지 2: 6번 방(굴착기 기사, 누적 5만) 안쪽 구석
            float room6Z = RoomCenterZ(2);
            BuildNote(1, new Vector3(RoomOuter - 0.8f, 0.45f, room6Z + 2.2f), -20f);

            // ----- 알 방 -----
            Transform eggRoom = BuildEggRoom(env, floor, eggWall);

            // 거대 알 (체력 바 이름은 "기억 용량")
            GameObject eggObj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            eggObj.name = "GiantEgg";
            eggObj.transform.position = EggRoomCenter + new Vector3(0f, 5f, 0f);
            eggObj.transform.localScale = new Vector3(7f, 9f, 7f);
            eggObj.GetComponent<Renderer>().sharedMaterial = eggMat;
            Box("Nest", eggRoom, new Vector3(0f, 0.3f, 0f), new Vector3(7f, 0.6f, 7f), shelf);
            GameObject[] cracks = BuildCracks(eggObj.transform, crackMat);
            GameObject shards = BuildShards(eggRoom, eggMat);

            // ----- 숨은 발판 점프맵과 진실 유물 선반 -----
            Renderer[] platforms = BuildHiddenPlatforms(eggRoom, hidden, out Vector3 notePlatformTop, out Vector3 shelfTop, shelf);
            BuildNote(2, notePlatformTop + new Vector3(0f, 0.45f, 0f), 0f); // 쪽지 3: 중간 높이 숨은 발판 위

            ArtifactPickup truth = BuildPickup(d.TruthArtifact, manager, shelfTop, 0f);
            ArtifactPickup cover = BuildPickup(d.CoverArtifact, manager, EggRoomCenter + new Vector3(0f, 0.6f, -1.5f), 0f);

            // 대미지 숫자 풀
            DamagePopupPool popups = BuildPopupPool();

            // D1 전용 HUD 와 상점 창
            BuildEggHUD(egg);
            BuildShopUI(shop, egg);

            Transform spawn = Marker("Spawn", new Vector3(0f, 0f, -3f), 0f);
            manager.EditorSetup(d, player, spawn, new[] { truth, cover }, exit);
            egg.EditorSetup(cfg, manager, player, eggObj.GetComponent<Collider>(), eggObj.transform, cracks, shards,
                cover.gameObject, platforms, popups);

            // 천장은 이름으로 찾아 천장 텍스처로, 박스 크기에 맞춰 타일링
            foreach (MeshRenderer r in env.GetComponentsInChildren<MeshRenderer>(true))
                if (r.gameObject.name == "Ceiling") r.sharedMaterial = ceiling;
            int tiled = AddTiling(scene, floor, 2f) + AddTiling(scene, wall, 2f) + AddTiling(scene, ceiling, 2.5f) + AddTiling(scene, eggWall, 4f);
            Debug.Log($"[LOBBY] 던전 1: 타일링 박스 {tiled}개");

            return SaveScene(scene, d.SceneName);
        }

        private static float RoomCenterZ(int k) => CorridorStart + (k + 0.5f) * (CorridorLength / 6f);

        /// <summary>복도 40m 와 양옆 알바 방 12개. 방 번호는 왼쪽 1, 오른쪽 2, 왼쪽 3 ... 순서</summary>
        private static WorkerRoom[] BuildCorridorAndRooms(Transform env, Material floor, Material wall,
            EggClickerManager egg, EggClickerConfig cfg, Material doorTex)
        {
            var root = new GameObject("Corridor").transform;
            root.SetParent(env, false);
            float zEnd = CorridorStart + CorridorLength;
            float zMid = CorridorStart + CorridorLength / 2f;
            const float height = 4f;
            const float doorHalf = 1.2f;
            const float doorHeight = 3f;

            Box("Floor", root, new Vector3(0f, -0.1f, zMid), new Vector3(CorridorHalfWidth * 2f + 0.4f, 0.2f, CorridorLength), floor);
            Box("Ceiling", root, new Vector3(0f, height + 0.1f, zMid), new Vector3(CorridorHalfWidth * 2f + 0.4f, 0.2f, CorridorLength), wall);
            for (int i = 0; i < 4; i++)
                PointLight($"CorridorLight_{i}", new Vector3(0f, 3.6f, CorridorStart + 5f + i * 10f), new Color(1f, 0.85f, 0.65f), 1.6f, 11f);

            var rooms = new WorkerRoom[12];
            Material doorMat = doorTex;
            Material terminal = MakeMat("D1_Terminal", new Color(0.25f, 0.55f, 0.45f), 0.6f);
            Material rock = ThemeMat("D1_Rock", new Color(0.85f, 0.8f, 0.68f));

            for (int side = -1; side <= 1; side += 2)
            {
                float wx = side * CorridorHalfWidth;
                // 복도 벽: 문 6개 자리를 비우고 조각으로 만든다
                float cursor = CorridorStart;
                for (int k = 0; k < 6; k++)
                {
                    float zc = RoomCenterZ(k);
                    float a = zc - doorHalf;
                    Box($"Wall_{side}_{k}", root, new Vector3(wx, height / 2f, (cursor + a) / 2f), new Vector3(0.3f, height, a - cursor), wall);
                    Box($"Lintel_{side}_{k}", root, new Vector3(wx, (doorHeight + height) / 2f, zc), new Vector3(0.3f, height - doorHeight, doorHalf * 2f), wall);
                    cursor = zc + doorHalf;
                }
                Box($"Wall_{side}_end", root, new Vector3(wx, height / 2f, (cursor + zEnd) / 2f), new Vector3(0.3f, height, zEnd - cursor), wall);

                for (int k = 0; k < 6; k++)
                {
                    int index = k * 2 + (side < 0 ? 0 : 1);
                    rooms[index] = BuildWorkerRoom(root, index, side, RoomCenterZ(k), floor, wall, doorMat, terminal, rock, egg, cfg);
                }
            }
            return rooms;
        }

        private static WorkerRoom BuildWorkerRoom(Transform parent, int index, int side, float zc, Material floor, Material wall,
            Material doorMat, Material terminalMat, Material rock, EggClickerManager egg, EggClickerConfig cfg)
        {
            var room = new GameObject($"WorkerRoom_{index + 1:00}").transform;
            room.SetParent(parent, false);
            float depth = RoomOuter - CorridorHalfWidth;
            float cx = side * (CorridorHalfWidth + depth / 2f);
            float len = CorridorLength / 6f - 0.4f;
            const float h = 3.6f;

            Box("Floor", room, new Vector3(cx, -0.1f, zc), new Vector3(depth, 0.2f, len), floor);
            Box("Ceiling", room, new Vector3(cx, h + 0.1f, zc), new Vector3(depth, 0.2f, len), wall);
            Box("Wall_Back", room, new Vector3(side * RoomOuter, h / 2f, zc), new Vector3(0.3f, h, len), wall);
            Box("Wall_A", room, new Vector3(cx, h / 2f, zc - len / 2f), new Vector3(depth, h, 0.3f), wall);
            Box("Wall_B", room, new Vector3(cx, h / 2f, zc + len / 2f), new Vector3(depth, h, 0.3f), wall);
            Light l = PointLight("RoomLight", new Vector3(cx, 3.1f, zc), new Color(1f, 0.85f, 0.7f), 1.1f, 6f);
            l.transform.SetParent(room, true);

            // 문 (잠겨 있으면 막힘)
            GameObject door = Box("Door", room, new Vector3(side * CorridorHalfWidth, 1.5f, zc), new Vector3(0.25f, 3f, 2.4f), doorMat);

            // 알바들이 때리는 작은 알 파편 덩어리
            Box("EggChunk", room, new Vector3(side * (RoomOuter - 1.4f), 0.6f, zc), new Vector3(1.4f, 1.2f, 1.4f), rock);

            // 알바 5명 (보유 수만큼 보인다)
            Material workerMat = CutoutMat($"D1_WorkerSprite_{index + 1:00}", $"Workers/S_D1_Worker_{index + 1:00}.png", true);
            var figures = new Transform[5];
            for (int i = 0; i < 5; i++)
            {
                float ang = (i - 2) * 0.55f;
                const float r = 1.6f;
                var pos = new Vector3(side * (RoomOuter - 1.4f) - side * Mathf.Cos(ang) * r, 0.75f, zc + Mathf.Sin(ang) * r);
                GameObject f = Quad($"Worker_{i + 1}", room, pos, FaceToward(new Vector3(-side, 0f, 0f)), new Vector2(1f, 1.5f), workerMat);
                f.AddComponent<YBillboard>();
                figures[i] = f.transform;
            }

            // 문패 (복도 쪽 벽, 문 위)
            Quaternion face = Quaternion.Euler(0f, side < 0 ? -90f : 90f, 0f);
            Quad("PlateBack", room, new Vector3(side * (CorridorHalfWidth - 0.16f), 3.45f, zc), FaceToward(new Vector3(-side, 0f, 0f)),
                new Vector2(2.4f, 0.9f), CutoutMat("D1_SignPlate", "Signs/SG_D1_Plate.png", false));
            TextMeshPro info = WorldText("Plate", room, new Vector3(side * (CorridorHalfWidth - 0.17f), 3.45f, zc), face, "",
                3.2f, new Color(0.15f, 0.12f, 0.08f), new Vector2(2.4f, 0.9f));

            // 고용 단말기 (문 옆)
            GameObject terminal = Box("HireTerminal", room, new Vector3(side * (CorridorHalfWidth - 0.45f), 0.6f, zc + 1.75f),
                new Vector3(0.5f, 1.2f, 0.5f), terminalMat);
            WorkerRoom wr = terminal.AddComponent<WorkerRoom>();
            wr.EditorSetup(index, egg, door, figures, info);
            return wr;
        }

        /// <summary>지름 30m 원형 방 (벽 24조각, 남쪽 2조각은 복도 입구)</summary>
        private static Transform BuildEggRoom(Transform env, Material floor, Material wall)
        {
            var room = new GameObject("EggRoom").transform;
            room.SetParent(env, false);
            room.position = EggRoomCenter;

            Box("Floor", room, new Vector3(0f, -0.1f, 0f), new Vector3(EggRoomRadius * 2f + 2f, 0.2f, EggRoomRadius * 2f + 2f), floor);
            Box("Ceiling", room, new Vector3(0f, EggRoomHeight + 0.25f, 0f), new Vector3(EggRoomRadius * 2f + 2f, 0.5f, EggRoomRadius * 2f + 2f), wall);

            const int segments = 24;
            float chord = 2f * EggRoomRadius * Mathf.Sin(Mathf.PI / segments) + 0.25f;
            for (int i = 0; i < segments; i++)
            {
                float deg = (i + 0.5f) * 360f / segments;
                if (deg > 250f && deg < 290f) continue; // 남쪽(270도) 복도 입구
                float rad = deg * Mathf.Deg2Rad;
                var local = new Vector3(Mathf.Cos(rad) * EggRoomRadius, EggRoomHeight / 2f, Mathf.Sin(rad) * EggRoomRadius);
                GameObject seg = Box($"Wall_{i:00}", room, local, new Vector3(chord, EggRoomHeight, 0.5f), wall);
                seg.transform.localRotation = Quaternion.Euler(0f, -(deg + 90f), 0f);
            }
            // 입구 위쪽을 막는 벽 (복도 높이 4m 위)
            Box("EntranceLintel", room, new Vector3(0f, (4f + EggRoomHeight) / 2f, -EggRoomRadius + 0.3f),
                new Vector3(8.5f, EggRoomHeight - 4f, 0.5f), wall);
            Box("EntranceSide_L", room, new Vector3(-3.6f, 2f, -EggRoomRadius + 0.3f), new Vector3(1.3f, 4f, 0.5f), wall);
            Box("EntranceSide_R", room, new Vector3(3.6f, 2f, -EggRoomRadius + 0.3f), new Vector3(1.3f, 4f, 0.5f), wall);

            PointLight("EggLight_Top", EggRoomCenter + new Vector3(0f, 16f, 0f), new Color(1f, 0.92f, 0.75f), 4f, 40f);
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI / 2f + Mathf.PI / 4f;
                PointLight($"EggLight_{i}", EggRoomCenter + new Vector3(Mathf.Cos(a) * 9f, 3f, Mathf.Sin(a) * 9f),
                    new Color(1f, 0.8f, 0.55f), 1.6f, 14f);
            }
            Quad("MemoryCapacityPlaque", room, EggRoomCenter + new Vector3(0f, 13f, EggRoomRadius - 0.75f), FaceToward(Vector3.back),
                new Vector2(8f, 2f), CutoutMat("D1_SignMemory", "Signs/SG_D1_MemoryCapacity.png", false));
            return room;
        }

        /// <summary>알 표면의 금. 단계마다 더 많이 보인다 (75%, 50%, 25%)</summary>
        private static GameObject[] BuildCracks(Transform eggT, Material crackMat)
        {
            var rng = new System.Random(7);
            int[] perStage = { 4, 7, 12 };
            var stages = new GameObject[3];
            for (int s = 0; s < 3; s++)
            {
                var stage = new GameObject($"Crack_Stage{s + 1}");
                stage.transform.SetParent(eggT, false);
                for (int i = 0; i < perStage[s]; i++)
                {
                    // 앞쪽(남쪽, 플레이어 쪽) 반구 위주로 배치
                    float yaw = (float)(rng.NextDouble() * 220.0 - 110.0) * Mathf.Deg2Rad;
                    float pitch = (float)(rng.NextDouble() * 120.0 - 60.0) * Mathf.Deg2Rad;
                    var dir = new Vector3(Mathf.Sin(yaw) * Mathf.Cos(pitch), Mathf.Sin(pitch), -Mathf.Cos(yaw) * Mathf.Cos(pitch));
                    GameObject c = Box($"Crack_{i}", stage.transform, dir * 0.497f, new Vector3(0.008f, 0.14f + s * 0.05f, 0.012f), crackMat, false);
                    c.transform.localRotation = Quaternion.LookRotation(dir) * Quaternion.Euler(0f, 0f, (float)(rng.NextDouble() * 180.0));
                }
                stage.SetActive(false);
                stages[s] = stage;
            }
            return stages;
        }

        private static GameObject BuildShards(Transform eggRoom, Material eggMat)
        {
            var root = new GameObject("EggShards");
            root.transform.SetParent(eggRoom, false);
            var rng = new System.Random(3);
            for (int i = 0; i < 14; i++)
            {
                float a = (float)(rng.NextDouble() * Mathf.PI * 2.0);
                float r = 1.5f + (float)rng.NextDouble() * 3.5f;
                GameObject s = Box($"Shard_{i}", root.transform, new Vector3(Mathf.Cos(a) * r, 0.25f, Mathf.Sin(a) * r),
                    new Vector3(0.6f + (float)rng.NextDouble(), 0.12f, 0.5f + (float)rng.NextDouble()), eggMat);
                s.transform.localRotation = Quaternion.Euler((float)rng.NextDouble() * 40f, (float)rng.NextDouble() * 360f, (float)rng.NextDouble() * 40f);
            }
            root.SetActive(false);
            return root;
        }

        /// <summary>
        /// 벽을 따라 올라가는 투명 발판 10개 + 천장 근처 선반.
        /// 한 칸 높이 1.45m: 점프 기본 1.2m 로는 못 오르고 점프 Lv2 이상(1.56m), Lv3 이면 여유 있게 오른다.
        /// </summary>
        private static Renderer[] BuildHiddenPlatforms(Transform eggRoom, Material hidden, out Vector3 noteTop, out Vector3 shelfTop, Material shelfMat)
        {
            var root = new GameObject("HiddenPlatforms").transform;
            root.SetParent(eggRoom, false);
            const int count = 10;
            const float rise = 1.45f;
            const float radius = 12.3f;
            const float startDeg = -55f;
            const float stepDeg = 17f;

            var renderers = new Renderer[count];
            noteTop = Vector3.zero;
            for (int k = 1; k <= count; k++)
            {
                float rad = (startDeg + stepDeg * k) * Mathf.Deg2Rad;
                float topY = rise * k;
                var local = new Vector3(Mathf.Cos(rad) * radius, topY - 0.15f, Mathf.Sin(rad) * radius);
                GameObject p = Box($"Platform_{k:00}", root, local, new Vector3(1.8f, 0.3f, 1.8f), hidden);
                renderers[k - 1] = p.GetComponent<Renderer>();
                if (k == 6) noteTop = EggRoomCenter + new Vector3(local.x, topY, local.z);
            }

            float shelfRad = (startDeg + stepDeg * (count + 1)) * Mathf.Deg2Rad;
            float shelfY = rise * (count + 1);
            var shelfLocal = new Vector3(Mathf.Cos(shelfRad) * 13.2f, shelfY - 0.2f, Mathf.Sin(shelfRad) * 13.2f);
            GameObject shelf = Box("TruthShelf", eggRoom, shelfLocal, new Vector3(2.6f, 0.4f, 2.6f), shelfMat);
            shelf.transform.localRotation = Quaternion.Euler(0f, -(startDeg + stepDeg * (count + 1)), 0f);
            shelfTop = EggRoomCenter + new Vector3(shelfLocal.x, shelfY, shelfLocal.z);
            return renderers;
        }

        private static DamagePopupPool BuildPopupPool()
        {
            var root = new GameObject("DamagePopups");
            var texts = new TextMeshPro[16];
            for (int i = 0; i < texts.Length; i++)
            {
                texts[i] = WorldText($"Popup_{i}", root.transform, Vector3.zero, Quaternion.identity, "", 6f, Color.white, new Vector2(4f, 1f));
                texts[i].fontStyle = FontStyles.Bold;
                texts[i].gameObject.SetActive(false);
            }
            DamagePopupPool pool = root.AddComponent<DamagePopupPool>();
            pool.EditorSetup(texts);
            return pool;
        }

        private static void BuildEggHUD(EggClickerManager egg)
        {
            Canvas canvas = UIFactory.CreateCanvas("EggHUD", 9);
            Transform root = canvas.transform;

            // 체력 바 (상단 가운데)
            Image back = UIFactory.CreatePanel(root, "HpBack", new Color(0f, 0f, 0f, 0.6f));
            back.raycastTarget = false;
            UIFactory.Place(back.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(900f, 38f));
            SetSliced(back, D1Sprite("UI/UI_D1_HpFrame.png"), Color.white);
            Image eggIcon = UIFactory.CreatePanel(back.transform, "EggIcon", Color.white);
            eggIcon.raycastTarget = false;
            eggIcon.sprite = D1Sprite("UI/UI_D1_EggIcon.png");
            UIFactory.Place(eggIcon.rectTransform, new Vector2(0f, 0.5f), new Vector2(-52f, 0f), new Vector2(56f, 56f));
            Image fill = UIFactory.CreatePanel(back.transform, "HpFill", new Color(0.95f, 0.78f, 0.4f, 0.95f));
            fill.raycastTarget = false;
            UIFactory.Stretch(fill.rectTransform);
            fill.rectTransform.offsetMin = new Vector2(5f, 5f);
            fill.rectTransform.offsetMax = new Vector2(-5f, -5f);
            // 진한 호박색으로 물들여 흰 글자가 채움 위, 어두운 틀 위 모두에서 읽히게 한다
            SetSliced(fill, D1Sprite("UI/UI_D1_HpFill.png"), new Color(0.9f, 0.6f, 0.22f));
            TextMeshProUGUI hp = UIFactory.CreateText(back.transform, "HpText", font, 24, TextAlignmentOptions.Center, new Color(1f, 0.97f, 0.9f));
            UIFactory.Stretch(hp.rectTransform);

            TextMeshProUGUI buff = UIFactory.CreateText(root, "Buff", font, 26, TextAlignmentOptions.Top, new Color(1f, 0.6f, 0.3f));
            UIFactory.Place(buff.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -80f), new Vector2(900f, 80f));

            // 돈 (우상단)
            TextMeshProUGUI money = UIFactory.CreateText(root, "Money", font, 34, TextAlignmentOptions.TopRight, new Color(1f, 0.92f, 0.6f));
            UIFactory.Place(money.rectTransform, new Vector2(1f, 1f), new Vector2(-40f, -30f), new Vector2(600f, 110f));

            // 조작 안내 (좌하단)
            TextMeshProUGUI hint = UIFactory.CreateText(root, "Hint", font, 22, TextAlignmentOptions.BottomLeft, new Color(0.85f, 0.85f, 0.85f, 0.8f),
                "좌클릭 - 알 때리기 (누르고 있으면 자동)\nE - 상점 / 알바 고용");
            UIFactory.Place(hint.rectTransform, new Vector2(0f, 0f), new Vector2(40f, 40f), new Vector2(700f, 80f));

            canvas.gameObject.AddComponent<EggHUD>().EditorSetup(egg, fill.rectTransform, hp, money, buff);
        }

        private static void BuildShopUI(EggShop shop, EggClickerManager egg)
        {
            Canvas canvas = UIFactory.CreateCanvas("EggShopUI", 20);
            Image panel = UIFactory.CreatePanel(canvas.transform, "ShopPanel", UIFactory.PanelDark);
            SetSliced(panel, D1Sprite("UI/UI_D1_Panel.png"), Color.white);
            Sprite rowSprite = D1Sprite("UI/UI_D1_Row.png");
            Sprite buttonSprite = D1Sprite("UI/UI_D1_Button.png");
            string[] iconFiles = { "I_D1_0_Damage", "I_D1_1_AttackSpeed", "I_D1_2_Critical", "I_D1_3_Burning",
                                   "I_D1_4_BurningDuration", "I_D1_5_MoveSpeed", "I_D1_6_Jump", "I_D1_7_Reveal" };
            UIFactory.Place(panel.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1200f, 960f));
            Transform p = panel.transform;

            TextMeshProUGUI title = UIFactory.CreateText(p, "Title", font, 44, TextAlignmentOptions.Center, Color.white, "상점");
            UIFactory.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -25f), new Vector2(600f, 60f));
            TextMeshProUGUI money = UIFactory.CreateText(p, "Money", font, 28, TextAlignmentOptions.Right, new Color(1f, 0.92f, 0.6f));
            UIFactory.Place(money.rectTransform, new Vector2(1f, 1f), new Vector2(-40f, -38f), new Vector2(500f, 40f));

            const int rows = 8;
            var names = new TextMeshProUGUI[rows];
            var infos = new TextMeshProUGUI[rows];
            var buttons = new Button[rows];
            var labels = new TextMeshProUGUI[rows];
            for (int i = 0; i < rows; i++)
            {
                float y = -110f - i * 90f;
                Image row = UIFactory.CreatePanel(p, $"Row_{i}", new Color(1f, 1f, 1f, 0.05f));
                row.raycastTarget = false;
                UIFactory.Place(row.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(1140f, 82f));
                SetSliced(row, rowSprite, Color.white);

                Image icon = UIFactory.CreatePanel(row.transform, "Icon", Color.white);
                icon.raycastTarget = false;
                icon.sprite = D1Sprite($"Icons/{iconFiles[i]}.png");
                UIFactory.Place(icon.rectTransform, new Vector2(0f, 0.5f), new Vector2(12f, 0f), new Vector2(66f, 66f));

                names[i] = UIFactory.CreateText(row.transform, "Name", font, 25, TextAlignmentOptions.Left, new Color(1f, 0.93f, 0.78f));
                UIFactory.Place(names[i].rectTransform, new Vector2(0f, 0.5f), new Vector2(92f, 0f), new Vector2(280f, 70f));
                infos[i] = UIFactory.CreateText(row.transform, "Info", font, 21, TextAlignmentOptions.Left, new Color(0.85f, 0.85f, 0.85f));
                UIFactory.Place(infos[i].rectTransform, new Vector2(0f, 0.5f), new Vector2(360f, 0f), new Vector2(560f, 76f));
                buttons[i] = UIFactory.CreateButton(row.transform, "Buy", "", font, new Vector2(200f, 62f));
                UIFactory.Place((RectTransform)buttons[i].transform, new Vector2(1f, 0.5f), new Vector2(-15f, 0f), new Vector2(200f, 62f));
                StyleD1Button(buttons[i], buttonSprite);
                labels[i] = buttons[i].GetComponentInChildren<TextMeshProUGUI>();
                labels[i].fontSize = 24;
            }

            Button close = UIFactory.CreateButton(p, "Close", "닫기 (E)", font, new Vector2(260f, 64f));
            StyleD1Button(close, buttonSprite);
            UIFactory.Place((RectTransform)close.transform, new Vector2(0.5f, 0f), new Vector2(0f, 25f), new Vector2(260f, 64f));

            shop.EditorSetup(egg, panel.gameObject, money, names, infos, buttons, labels, close);
        }
    }
}
