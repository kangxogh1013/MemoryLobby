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

        [MenuItem("LOBBY/테스트/던전 1 - 알바 방 해금만 (벽은 직접 열기)", priority = 113)]
        public static void TestD1UnlockRooms()
        {
            EggClickerSave s = LoadD1Save();
            const double unlockAll = 3e7;
            if (s.totalDamage < unlockAll)
            {
                s.eggHp = System.Math.Max(1, s.eggHp - (unlockAll - s.totalDamage));
                s.totalDamage = unlockAll;
            }
            SaveSystem.SaveDungeon(0, 1, s);
            Debug.Log("[LOBBY] 슬롯 0 던전 1: 알바 방 12개 해금 (벽은 E 로 직접 밀어 올려야 열림)");
        }

        [MenuItem("LOBBY/테스트/던전 1 - 알바 방 1~6 열기 + 2명씩", priority = 114)]
        public static void TestD1Workers()
        {
            EggClickerSave s = LoadD1Save();
            if (s.totalDamage < 1e5)
            {
                s.eggHp = System.Math.Max(1, s.eggHp - (1e5 - s.totalDamage));
                s.totalDamage = 1e5;
            }
            for (int i = 0; i < 6; i++)
            {
                s.roomOpened[i] = true;
                s.workerCounts[i] = System.Math.Max(s.workerCounts[i], 2);
            }
            SaveSystem.SaveDungeon(0, 1, s);
            Debug.Log("[LOBBY] 슬롯 0 던전 1: 알바 방 1~6 열림, 알바 2명씩");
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
            // 상점 무기: 장착하면 클릭 대미지 배율 (인벤토리에 들어간다)
            var weapons = new[]
            {
                new EggWeaponDef { name = "드라이버", description = "작지만 껍질 틈을 정확히 찌른다", price = 300, damageMultiplier = 1.5f },
                new EggWeaponDef { name = "곡괭이", description = "광산에서 쓰던 것. 손에 익은 무게다", price = 3e4, damageMultiplier = 2.5f },
                new EggWeaponDef { name = "드릴", description = "껍질을 뚫고 들어간다", price = 1.5e6, damageMultiplier = 4f },
            };
            cfg.EditorInit(upgrades, workers, weapons, 6f); // 알 표면에서 6m 안에서만 때릴 수 있다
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
            SetupLighting(new Color(0.3f, 0.28f, 0.24f), 0.15f);

            // 텍스처: 피그마 'LOBBY - 던전 1 아트' (Art/D1/Textures)
            Material floor = TexMat("D1_Floor", "Textures/T_D1_Floor.png", new Color(0.32f, 0.28f, 0.2f), Vector2.one);
            Material wall = TexMat("D1_Wall", "Textures/T_D1_Wall.png", new Color(0.78f, 0.7f, 0.52f), Vector2.one);
            Material ceiling = TexMat("D1_Ceiling", "Textures/T_D1_Ceiling.png", new Color(0.75f, 0.65f, 0.48f), Vector2.one);
            Material eggWall = TexMat("D1_EggRoomWall", "Textures/T_D1_EggRoomWall.png", new Color(0.75f, 0.66f, 0.48f), Vector2.one);
            var crackMats = new Material[4];
            for (int i = 0; i < 4; i++)
                crackMats[i] = TexMat($"D1_Egg_{i}", $"Textures/T_D1_Egg_{i}.png", new Color(0.98f, 0.93f, 0.8f), Vector2.one, 0.12f);
            Material hidden = TexMat("D1_HiddenPlatform", "Textures/T_D1_HiddenPlatform.png", new Color(0.55f, 0.85f, 1f), Vector2.one, 1.2f);
            Material shelf = ThemeMat("D1_Shelf", new Color(0.45f, 0.35f, 0.25f));

            var env = new GameObject("Environment").transform;

            // ----- 입구 홀 -----
            var hall = new GameObject("EntranceHall").transform;
            hall.SetParent(env, false);
            Box("Floor", hall, new Vector3(0f, -0.1f, 0f), new Vector3(10f, 0.2f, 10f), floor);
            Box("Ceiling", hall, new Vector3(0f, 4.1f, 0f), new Vector3(10f, 0.2f, 10f), ceiling);
            Box("Wall_South", hall, new Vector3(0f, 2f, -5f), new Vector3(10f, 4f, 0.3f), wall);
            Box("Wall_West", hall, new Vector3(-5f, 2f, 0f), new Vector3(0.3f, 4f, 10f), wall);
            Box("Wall_East", hall, new Vector3(5f, 2f, 0f), new Vector3(0.3f, 4f, 10f), wall);
            Box("Wall_North_L", hall, new Vector3(-4f, 2f, 5f), new Vector3(2f, 4f, 0.3f), wall);
            Box("Wall_North_R", hall, new Vector3(4f, 2f, 5f), new Vector3(2f, 4f, 0.3f), wall);
            BuildPendantLamp("HallLamp", hall, new Vector3(-0.5f, 4f, -0.5f), 0.7f, new Color(1f, 0.88f, 0.7f), 2.6f, 12f, true, 0.55f);

            Quad("InfoBoard", hall, new Vector3(-4.84f, 2.4f, 0f), FaceToward(Vector3.right), new Vector2(7.4f, 3.7f),
                CutoutMat("D1_SignBoard", "Signs/SG_D1_Board.png", false));
            WorldText("Info", hall, new Vector3(-4.8f, 2.4f, 0f), Quaternion.Euler(0f, -90f, 0f),
                $"{d.Number}. {d.DisplayName}\n<size=55%>{d.GoalText}\n\n좌클릭으로 알을 때리면 대미지만큼 돈을 번다\n" +
                "누적 대미지가 쌓이면 복도 벽 뒤의 알바 방을 열 수 있다\nI - 인벤토리, 1 2 3 - 무기 바꾸기</size>",
                4f, new Color(0.15f, 0.12f, 0.08f), new Vector2(7f, 3f));

            // 플레이어, HUD
            FirstPersonController player = CreatePlayer(new Vector3(0f, 0f, -3f), 0f, new Color(0.08f, 0.07f, 0.05f));
            FirstPersonHands hands = player.CameraPivot.GetComponent<FirstPersonHands>();
            Transform grip = player.CameraPivot.Find("Hand_R/Grip");
            var heldWeapons = new GameObject[3];
            for (int w = 0; w < 3; w++)
            {
                heldWeapons[w] = BuildWeaponModel(w, grip, 1f, false);
                heldWeapons[w].SetActive(false);
            }
            hands.EditorSetWeapons(heldWeapons);
            UIFactory.BuildHUD(font, true, true);
            UIFactory.CreateEventSystem();

            var manager = new GameObject("DungeonManager").AddComponent<DungeonManager>();
            var egg = new GameObject("EggClickerManager").AddComponent<EggClickerManager>();

            GameObject exit = Box("ExitPortal", null, new Vector3(0f, 1.7f, -4.7f), new Vector3(2.4f, 3.4f, 0.2f), M("Portal"));
            exit.AddComponent<DungeonExit>();

            // ----- 상점 부스 -----
            GameObject counter = BuildShopBooth(hall, out Vector3 noteSpot);
            Quad("ShopSign", hall, new Vector3(4.84f, 3.35f, 0.5f), FaceToward(Vector3.left), new Vector2(2.2f, 1.1f),
                CutoutMat("D1_SignShop", "Signs/SG_D1_Shop.png", false));
            EggShop shop = counter.AddComponent<EggShop>();
            BuildNote(0, noteSpot, 30f); // 쪽지 1: 상점 카운터 위 (쉬움)

            // ----- 복도와 알바 방 (벽 뒤에 숨어 있다) -----
            BuildCorridorAndRooms(env, floor, wall, ceiling, egg, cfg);
            // 쪽지 2: 6번 방(굴착기 기사, 누적 5만) 안쪽 구석
            BuildNote(1, new Vector3(RoomOuter - 0.8f, 0.45f, RoomCenterZ(2) + 2.2f), -20f);

            // ----- 알 방 -----
            Transform eggRoom = BuildEggRoom(env, floor, eggWall, ceiling, out RisingDoor secretDoor, out Vector3 alcoveCenter, out Quaternion alcoveRot);

            GameObject eggObj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            eggObj.name = "GiantEgg";
            eggObj.transform.position = EggRoomCenter + new Vector3(0f, 5f, 0f);
            eggObj.transform.localScale = new Vector3(7f, 9f, 7f);
            Object.DestroyImmediate(eggObj.GetComponent<Collider>());
            var eggCol = eggObj.AddComponent<MeshCollider>(); // 보이는 모양 그대로 맞게
            eggCol.sharedMesh = eggObj.GetComponent<MeshFilter>().sharedMesh;
            var eggRend = eggObj.GetComponent<Renderer>();
            eggRend.sharedMaterial = crackMats[0];
            Box("Nest", eggRoom, new Vector3(0f, 0.3f, 0f), new Vector3(7f, 0.6f, 7f), shelf);
            Rigidbody[] fragments = BuildEggFragments(eggObj.transform, crackMats[3]);
            ParticleSystem crackFx = BuildDust("CrackDust", EggRoomCenter + new Vector3(0f, 5f, -3.6f), 40, 2f, 5f, 0.06f, 0.14f, 0.9f);
            ParticleSystem burstFx = BuildDust("BurstDust", EggRoomCenter + new Vector3(0f, 5f, 0f), 260, 6f, 16f, 0.08f, 0.3f, 2.2f);
            Light burstLight = PointLight("BurstLight", EggRoomCenter + new Vector3(0f, 5f, 0f), new Color(1f, 0.85f, 0.55f), 0f, 30f);

            // ----- 숨은 발판 점프맵 (점프 Lv3 + 이속 Lv1 이상) > 비밀방 -----
            Renderer[] platforms = BuildHiddenPlatforms(eggRoom, hidden, shelf);

            // 비밀방 안: 진실 유물과 쪽지 3 (밖에서는 보이지 않는다)
            ArtifactPickup truth = BuildPickup(d.TruthArtifact, manager, alcoveCenter + alcoveRot * new Vector3(0f, 0f, -0.6f), alcoveRot.eulerAngles.y + 180f);
            BuildNote(2, alcoveCenter + alcoveRot * new Vector3(1.1f, 0.45f, -0.9f), 0f);
            ArtifactPickup cover = BuildPickup(d.CoverArtifact, manager, EggRoomCenter + new Vector3(0f, 0.6f, -1.5f), 0f);

            DamagePopupPool popups = BuildPopupPool();
            BuildEggHUD(egg);
            BuildShopUI(shop, egg);
            BuildInventoryUI(egg);

            Transform spawn = Marker("Spawn", new Vector3(0f, 0f, -3f), 0f);
            manager.EditorSetup(d, player, spawn, new[] { truth, cover }, exit);
            egg.EditorSetup(cfg, manager, player, hands, eggCol, eggRend, crackMats, fragments, crackFx, burstFx, burstLight,
                cover.gameObject, platforms, secretDoor, popups);

            int tiled = AddTiling(scene, floor, 2f) + AddTiling(scene, wall, 2f) + AddTiling(scene, ceiling, 2.5f) + AddTiling(scene, eggWall, 4f);
            Debug.Log($"[LOBBY] 던전 1: 타일링 박스 {tiled}개");
            return SaveScene(scene, d.SceneName);
        }

        private static float RoomCenterZ(int k) => CorridorStart + (k + 0.5f) * (CorridorLength / 6f);

        /// <summary>복도 40m 와 양옆 알바 방 12개. 방 입구는 복도 벽과 같은 벽(RisingDoor)으로 막혀 있다.</summary>
        private static void BuildCorridorAndRooms(Transform env, Material floor, Material wall, Material ceiling,
            EggClickerManager egg, EggClickerConfig cfg)
        {
            var root = new GameObject("Corridor").transform;
            root.SetParent(env, false);
            float zEnd = CorridorStart + CorridorLength;
            float zMid = CorridorStart + CorridorLength / 2f;
            const float height = 4f;
            const float doorHalf = 1.2f;
            const float doorHeight = 3f;

            Box("Floor", root, new Vector3(0f, -0.1f, zMid), new Vector3(CorridorHalfWidth * 2f + 0.4f, 0.2f, CorridorLength), floor);
            Box("Ceiling", root, new Vector3(0f, height + 0.1f, zMid), new Vector3(CorridorHalfWidth * 2f + 0.4f, 0.2f, CorridorLength), ceiling);
            for (int i = 0; i < 4; i++)
                BuildPendantLamp($"CorridorLamp_{i}", root, new Vector3(0f, height, CorridorStart + 5f + i * 10f), 0.6f,
                    new Color(1f, 0.85f, 0.65f), 2.2f, 11f, i % 2 == 0); // 그림자 등은 2개만 (그림자 아틀라스 한도)

            Material terminal = MakeMat("D1_Terminal", new Color(0.25f, 0.55f, 0.45f), 0.6f);
            Material rock = TexMat("D1_Rock", "Textures/T_D1_EggShell.png", new Color(0.85f, 0.8f, 0.68f), Vector2.one);

            for (int side = -1; side <= 1; side += 2)
            {
                float wx = side * CorridorHalfWidth;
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
                    BuildWorkerRoom(root, index, side, RoomCenterZ(k), floor, wall, ceiling, terminal, rock, egg, cfg);
                }
            }
        }

        private static void BuildWorkerRoom(Transform parent, int index, int side, float zc, Material floor, Material wall,
            Material ceiling, Material terminalMat, Material rock, EggClickerManager egg, EggClickerConfig cfg)
        {
            var room = new GameObject($"WorkerRoom_{index + 1:00}").transform;
            room.SetParent(parent, false);
            float depth = RoomOuter - CorridorHalfWidth;
            float cx = side * (CorridorHalfWidth + depth / 2f);
            float len = CorridorLength / 6f - 0.4f;
            const float h = 3.6f;

            Box("Floor", room, new Vector3(cx, -0.1f, zc), new Vector3(depth, 0.2f, len), floor);
            Box("Ceiling", room, new Vector3(cx, h + 0.1f, zc), new Vector3(depth, 0.2f, len), ceiling);
            Box("Wall_Back", room, new Vector3(side * RoomOuter, h / 2f, zc), new Vector3(0.3f, h, len), wall);
            Box("Wall_A", room, new Vector3(cx, h / 2f, zc - len / 2f), new Vector3(depth, h, 0.3f), wall);
            Box("Wall_B", room, new Vector3(cx, h / 2f, zc + len / 2f), new Vector3(depth, h, 0.3f), wall);
            BuildPendantLamp("RoomLamp", room, new Vector3(cx, h, zc), 0.4f, new Color(1f, 0.85f, 0.7f), 1.2f, 6.5f, false, 0.3f);

            // 입구: 복도 벽과 똑같이 생긴 벽. 벽(0.3)보다 얇게(0.26) 만들어 올라갈 때 위쪽 벽 속으로 들어간다
            GameObject gateObj = Box("GateWall", room, new Vector3(side * CorridorHalfWidth, 1.5f, zc), new Vector3(0.26f, 3f, 2.4f), wall);
            RisingDoor gate = gateObj.AddComponent<RisingDoor>();
            gate.EditorSetup(3.2f, "E - 벽을 밀어 올린다");

            // 알바들이 때리는 알 파편 덩어리
            Box("EggChunk", room, new Vector3(side * (RoomOuter - 1.4f), 0.6f, zc), new Vector3(1.4f, 1.2f, 1.4f), rock);

            // 3D 알바 5명 (보유 수만큼 보인다): 덩어리를 바라보며 둘러선다
            Color hatColor = Color.HSVToRGB((index * 0.083f + 0.12f) % 1f, 0.75f, 0.95f);
            var figures = new Transform[5];
            Vector3 chunk = new Vector3(side * (RoomOuter - 1.4f), 0f, zc);
            for (int i = 0; i < 5; i++)
            {
                float ang = (i - 2) * 0.6f;
                const float r = 1.5f;
                var pos = new Vector3(chunk.x - side * Mathf.Cos(ang) * r, 0f, zc + Mathf.Sin(ang) * r);
                Vector3 toChunk = chunk - pos;
                float yaw = Mathf.Atan2(toChunk.x, toChunk.z) * Mathf.Rad2Deg;
                figures[i] = BuildWorker3D($"Worker_{i + 1}", room, pos, yaw, index, cfg.Workers[index].color, hatColor, $"{index + 1:00}");
                figures[i].gameObject.SetActive(false);
            }

            // 문패 (복도 쪽 벽, 문 위)
            Quaternion face = Quaternion.Euler(0f, side < 0 ? -90f : 90f, 0f);
            Quad("PlateBack", room, new Vector3(side * (CorridorHalfWidth - 0.16f), 3.45f, zc), FaceToward(new Vector3(-side, 0f, 0f)),
                new Vector2(2.4f, 0.9f), CutoutMat("D1_SignPlate", "Signs/SG_D1_Plate.png", false));
            TextMeshPro info = WorldText("Plate", room, new Vector3(side * (CorridorHalfWidth - 0.17f), 3.45f, zc), face, "",
                3.2f, new Color(0.15f, 0.12f, 0.08f), new Vector2(2.4f, 0.9f));

            // 고용 단말기: 방 안쪽, 입구 옆
            GameObject terminal = Box("HireTerminal", room, new Vector3(side * (CorridorHalfWidth + 0.6f), 0.6f, zc + 1.9f),
                new Vector3(0.5f, 1.2f, 0.5f), terminalMat);
            Box("TerminalScreen", room, new Vector3(side * (CorridorHalfWidth + 0.6f), 1.05f, zc + 1.62f), new Vector3(0.36f, 0.24f, 0.04f),
                MakeMat("D1_TerminalScreen", new Color(0.4f, 1f, 0.7f), 1.5f), false);
            terminal.AddComponent<WorkerRoom>().EditorSetup(index, egg, gate, figures, info);
        }

        /// <summary>
        /// 지름 30m 원형 방 (벽 24조각, 남쪽 2조각은 복도 입구).
        /// 232.5도 조각에는 높이 16m 에 비밀방 벽(RisingDoor)이 있고, 그 뒤에 작은 방이 있다.
        /// </summary>
        private static Transform BuildEggRoom(Transform env, Material floor, Material wall, Material ceiling,
            out RisingDoor secretDoor, out Vector3 alcoveCenter, out Quaternion alcoveRot)
        {
            var room = new GameObject("EggRoom").transform;
            room.SetParent(env, false);
            room.position = EggRoomCenter;

            Box("Floor", room, new Vector3(0f, -0.1f, 0f), new Vector3(EggRoomRadius * 2f + 2f, 0.2f, EggRoomRadius * 2f + 2f), floor);
            Box("Ceiling", room, new Vector3(0f, EggRoomHeight + 0.25f, 0f), new Vector3(EggRoomRadius * 2f + 2f, 0.5f, EggRoomRadius * 2f + 2f), ceiling);

            const int segments = 24;
            float chord = 2f * EggRoomRadius * Mathf.Sin(Mathf.PI / segments) + 0.25f;
            secretDoor = null;
            alcoveCenter = Vector3.zero;
            alcoveRot = Quaternion.identity;
            for (int i = 0; i < segments; i++)
            {
                float deg = (i + 0.5f) * 360f / segments;
                if (deg > 250f && deg < 290f) continue; // 남쪽(270도) 복도 입구
                float rad = deg * Mathf.Deg2Rad;
                Quaternion rot = Quaternion.Euler(0f, -(deg + 90f), 0f);
                var radial = new Vector3(Mathf.Cos(rad), 0f, Mathf.Sin(rad));
                if (i != SecretSegment)
                {
                    GameObject seg = Box($"Wall_{i:00}", room, radial * EggRoomRadius + Vector3.up * (EggRoomHeight / 2f), new Vector3(chord, EggRoomHeight, 0.5f), wall);
                    seg.transform.localRotation = rot;
                    continue;
                }

                // 비밀방 조각: 아래 벽 / 문 양옆 / 문 / 위 벽
                float doorBottom = ShelfTopY;
                const float doorH = 3f, doorW = 2.4f;
                float sideW = (chord - doorW) / 2f;
                Vector3 tangent = rot * Vector3.right;
                Vector3 c = radial * EggRoomRadius;
                Piece(room, "Secret_Bottom", c + Vector3.up * (doorBottom / 2f), rot, new Vector3(chord, doorBottom, 0.5f), wall);
                Piece(room, "Secret_SideA", c + tangent * (doorW / 2f + sideW / 2f) + Vector3.up * (doorBottom + doorH / 2f), rot, new Vector3(sideW, doorH, 0.5f), wall);
                Piece(room, "Secret_SideB", c - tangent * (doorW / 2f + sideW / 2f) + Vector3.up * (doorBottom + doorH / 2f), rot, new Vector3(sideW, doorH, 0.5f), wall);
                float topH = EggRoomHeight - doorBottom - doorH;
                Piece(room, "Secret_Top", c + Vector3.up * (doorBottom + doorH + topH / 2f), rot, new Vector3(chord, topH, 0.5f), wall);
                GameObject door = Piece(room, "SecretDoor", c + Vector3.up * (doorBottom + doorH / 2f), rot, new Vector3(doorW, doorH, 0.4f), wall);
                secretDoor = door.AddComponent<RisingDoor>();
                secretDoor.EditorSetup(3.3f, "E - 이 벽만 소리가 다르다. 밀어 올린다");

                // 뒤쪽 작은 방 (바깥쪽 = -로컬 Z 방향이 아니라 radial 방향)
                alcoveRot = Quaternion.LookRotation(-radial); // 방 안에서 알 방을 바라보는 방향이 +Z
                alcoveCenter = room.position + radial * (EggRoomRadius + 1.9f) + Vector3.up * doorBottom;
                BuildAlcove(room, alcoveCenter, alcoveRot, floor, wall, ceiling);
            }

            // 입구 위쪽 벽
            Box("EntranceLintel", room, new Vector3(0f, (4f + EggRoomHeight) / 2f, -EggRoomRadius + 0.3f), new Vector3(8.5f, EggRoomHeight - 4f, 0.5f), wall);
            Box("EntranceSide_L", room, new Vector3(-3.6f, 2f, -EggRoomRadius + 0.3f), new Vector3(1.3f, 4f, 0.5f), wall);
            Box("EntranceSide_R", room, new Vector3(3.6f, 2f, -EggRoomRadius + 0.3f), new Vector3(1.3f, 4f, 0.5f), wall);

            // 전등: 천장 고리 샹들리에 (그림자) + 벽 등 4개
            BuildPendantLamp("EggChandelier", room, new Vector3(0f, EggRoomHeight, 0f), 2.2f,
                new Color(1f, 0.92f, 0.75f), 5f, 42f, true, 1.4f);
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI / 2f + Mathf.PI / 4f;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                BuildWallSconce($"EggSconce_{i}", room, EggRoomCenter + dir * (EggRoomRadius - 0.3f) + Vector3.up * 4.2f, -dir,
                    new Color(1f, 0.8f, 0.55f), 2.2f, 15f, false);
            }
            Quad("MemoryCapacityPlaque", room, EggRoomCenter + new Vector3(0f, 12f, EggRoomRadius - 0.75f), FaceToward(Vector3.back),
                new Vector2(8f, 2f), CutoutMat("D1_SignMemory", "Signs/SG_D1_MemoryCapacity.png", false));
            return room;
        }

        private const int SecretSegment = 15;           // (15 + 0.5) * 15 = 232.5 도
        private const float SecretDeg = 232.5f;
        private const float PlatformRise = 1.6f;        // 점프 기본 1.2m, Lv2 1.56m 로는 못 오르고 Lv3(1.74m) 부터
        private const int PlatformCount = 9;
        private const float ShelfTopY = PlatformRise * (PlatformCount + 1); // 16m

        private static GameObject Piece(Transform parent, string name, Vector3 localPos, Quaternion rot, Vector3 size, Material mat)
        {
            GameObject g = Box(name, parent, localPos, size, mat);
            g.transform.localRotation = rot;
            return g;
        }

        /// <summary>비밀방: 바닥, 천장, 벽 3면, 작은 등. center 는 바닥 가운데, rot 의 +Z 가 알 방 쪽(입구)</summary>
        private static void BuildAlcove(Transform parent, Vector3 center, Quaternion rot, Material floor, Material wall, Material ceiling)
        {
            Transform a = Node("SecretAlcove", parent, Vector3.zero);
            a.SetPositionAndRotation(center, rot);
            const float w = 3.2f, dpt = 3.2f, h = 3.1f;
            Box("Floor", a, new Vector3(0f, -0.1f, 0f), new Vector3(w + 0.6f, 0.2f, dpt + 0.6f), floor);
            Box("Ceiling", a, new Vector3(0f, h + 0.1f, 0f), new Vector3(w + 0.6f, 0.2f, dpt + 0.6f), ceiling);
            Box("Back", a, new Vector3(0f, h / 2f, -dpt / 2f - 0.15f), new Vector3(w + 0.6f, h, 0.3f), wall);
            Box("SideL", a, new Vector3(-w / 2f - 0.15f, h / 2f, 0f), new Vector3(0.3f, h, dpt + 0.6f), wall);
            Box("SideR", a, new Vector3(w / 2f + 0.15f, h / 2f, 0f), new Vector3(0.3f, h, dpt + 0.6f), wall);
            Light l = PointLight("AlcoveLight", center + rot * new Vector3(0f, 2.6f, -0.5f), new Color(1f, 0.85f, 0.6f), 1.4f, 6f);
            l.transform.SetParent(a, true);
        }

        /// <summary>
        /// 벽을 따라 올라가는 투명 발판 9개 + 비밀방 앞 선반.
        /// 한 칸 높이 1.6m (점프 Lv3 필요), 발판 사이 가장자리 간격 약 4m (달리기 + 이속 Lv1 이상 필요).
        /// 발판 위에는 아무것도 두지 않는다 (위치를 미리 알 수 없게).
        /// </summary>
        private static Renderer[] BuildHiddenPlatforms(Transform eggRoom, Material hidden, Material shelfMat)
        {
            var root = new GameObject("HiddenPlatforms").transform;
            root.SetParent(eggRoom, false);
            const float radius = 12.5f;
            const float stepDeg = 28f;
            var renderers = new Renderer[PlatformCount];
            for (int k = 1; k <= PlatformCount; k++)
            {
                float deg = SecretDeg - stepDeg * (PlatformCount + 1 - k);
                float rad = deg * Mathf.Deg2Rad;
                float topY = PlatformRise * k;
                var local = new Vector3(Mathf.Cos(rad) * radius, topY - 0.15f, Mathf.Sin(rad) * radius);
                GameObject p = Box($"Platform_{k:00}", root, local, new Vector3(2f, 0.3f, 2f), hidden);
                renderers[k - 1] = p.GetComponent<Renderer>();
            }

            // 비밀방 문 앞 선반 (보이는 발판)
            float sRad = SecretDeg * Mathf.Deg2Rad;
            var shelfLocal = new Vector3(Mathf.Cos(sRad) * 13.4f, ShelfTopY - 0.2f, Mathf.Sin(sRad) * 13.4f);
            GameObject shelf = Box("SecretLedge", eggRoom, shelfLocal, new Vector3(3f, 0.4f, 2.6f), shelfMat);
            shelf.transform.localRotation = Quaternion.Euler(0f, -(SecretDeg + 90f), 0f);
            return renderers;
        }

        /// <summary>알 껍질 파편 30조각: 알 표면에 붙어 숨어 있다가 터질 때 날아간다</summary>
        private static Rigidbody[] BuildEggFragments(Transform eggT, Material shellMat)
        {
            var root = new GameObject("EggFragments").transform;
            var rng = new System.Random(11);
            const int count = 30;
            var bodies = new Rigidbody[count];
            Vector3 c = eggT.position;
            Vector3 half = eggT.localScale * 0.5f;
            for (int i = 0; i < count; i++)
            {
                // 고르게 퍼진 방향 (피보나치 구)
                float y = 1f - (i + 0.5f) / count * 2f;
                float r = Mathf.Sqrt(1f - y * y);
                float th = i * 2.39996f;
                var dir = new Vector3(Mathf.Cos(th) * r, y, Mathf.Sin(th) * r);
                Vector3 pos = c + Vector3.Scale(dir, half) * 0.97f;
                float sx = 1.1f + (float)rng.NextDouble() * 1.1f;
                float sz = 0.9f + (float)rng.NextDouble() * 0.9f;
                GameObject f = Prim(PrimitiveType.Sphere, $"Fragment_{i:00}", root, pos, new Vector3(sx, 0.16f, sz), shellMat, default, false, true);
                f.transform.rotation = Quaternion.FromToRotation(Vector3.up, dir) * Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
                var col = f.AddComponent<BoxCollider>();
                col.size = new Vector3(1f, 1f, 1f);
                var rb = f.AddComponent<Rigidbody>();
                rb.mass = 3f;
                rb.isKinematic = true;
                rb.interpolation = RigidbodyInterpolation.Interpolate;
                f.SetActive(false);
                bodies[i] = rb;
            }
            return bodies;
        }

        /// <summary>껍질 가루 파티클 (한 번에 burst 개 터진다)</summary>
        private static ParticleSystem BuildDust(string name, Vector3 pos, int burst, float minSpeed, float maxSpeed,
            float minSize, float maxSize, float life)
        {
            var go = new GameObject(name);
            go.transform.position = pos;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 1f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.6f, life);
            main.startSpeed = new ParticleSystem.MinMaxCurve(minSpeed, maxSpeed);
            main.startSize = new ParticleSystem.MinMaxCurve(minSize, maxSize);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.98f, 0.94f, 0.82f), new Color(0.85f, 0.75f, 0.55f));
            main.gravityModifier = 1.4f;
            main.maxParticles = burst + 10;
            ParticleSystem.EmissionModule em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)burst) });
            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.8f;
            var col = ps.collision;
            col.enabled = true;
            col.type = ParticleSystemCollisionType.World;
            col.bounce = 0.2f;
            col.dampen = 0.5f;
            var rend = go.GetComponent<ParticleSystemRenderer>();
            rend.sharedMaterial = ParticleMat();
            return ps;
        }

        private static Material ParticleMat()
        {
            string path = $"{MatFolder}/D1_Particle.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null) return m;
            Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            m = new Material(sh != null ? sh : Shader.Find("Sprites/Default"));
            m.SetColor("_BaseColor", Color.white);
            AssetDatabase.CreateAsset(m, path);
            return m;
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
            SetSliced(fill, D1Sprite("UI/UI_D1_HpFill.png"), new Color(0.9f, 0.6f, 0.22f));
            TextMeshProUGUI hp = UIFactory.CreateText(back.transform, "HpText", font, 24, TextAlignmentOptions.Center, new Color(1f, 0.97f, 0.9f));
            UIFactory.Stretch(hp.rectTransform);

            TextMeshProUGUI buff = UIFactory.CreateText(root, "Buff", font, 26, TextAlignmentOptions.Top, new Color(1f, 0.6f, 0.3f));
            UIFactory.Place(buff.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -80f), new Vector2(900f, 80f));

            TextMeshProUGUI money = UIFactory.CreateText(root, "Money", font, 34, TextAlignmentOptions.TopRight, new Color(1f, 0.92f, 0.6f));
            UIFactory.Place(money.rectTransform, new Vector2(1f, 1f), new Vector2(-40f, -30f), new Vector2(600f, 110f));

            TextMeshProUGUI hint = UIFactory.CreateText(root, "Hint", font, 22, TextAlignmentOptions.BottomLeft, new Color(0.85f, 0.85f, 0.85f, 0.8f),
                "좌클릭 - 알 때리기 (가까이, 누르고 있으면 자동)\nE - 상점 / 벽 열기 / 알바 고용   I - 인벤토리");
            UIFactory.Place(hint.rectTransform, new Vector2(0f, 0f), new Vector2(40f, 40f), new Vector2(800f, 80f));

            canvas.gameObject.AddComponent<EggHUD>().EditorSetup(egg, fill.rectTransform, hp, money, buff);
        }

        private static readonly string[] WeaponIconFiles = { "I_D1_W0_Driver", "I_D1_W1_Pickaxe", "I_D1_W2_Drill" };

        /// <summary>단축 슬롯 (화면 아래) + 인벤토리 창 (I)</summary>
        private static void BuildInventoryUI(EggClickerManager egg)
        {
            Canvas canvas = UIFactory.CreateCanvas("EggInventoryUI", 15);
            Sprite slot = D1Sprite("UI/UI_D1_Slot.png");
            Sprite panelSprite = D1Sprite("UI/UI_D1_Panel.png");
            Sprite buttonSprite = D1Sprite("UI/UI_D1_Button.png");

            // 단축 슬롯 3칸
            var frames = new Image[3];
            var icons = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                frames[i] = UIFactory.CreatePanel(canvas.transform, $"Hotbar_{i}", Color.white);
                frames[i].raycastTarget = false;
                SetSliced(frames[i], slot, Color.white);
                UIFactory.Place(frames[i].rectTransform, new Vector2(0.5f, 0f), new Vector2((i - 1) * 100f, 40f), new Vector2(90f, 90f));
                icons[i] = UIFactory.CreatePanel(frames[i].transform, "Icon", Color.white);
                icons[i].raycastTarget = false;
                icons[i].sprite = D1Sprite($"Icons/{WeaponIconFiles[i]}.png");
                UIFactory.Place(icons[i].rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(68f, 68f));
                TextMeshProUGUI key = UIFactory.CreateText(frames[i].transform, "Key", font, 20, TextAlignmentOptions.TopLeft, new Color(1f, 0.95f, 0.8f), $"{i + 1}");
                UIFactory.Place(key.rectTransform, new Vector2(0f, 1f), new Vector2(8f, -4f), new Vector2(30f, 26f));
            }

            // 인벤토리 창
            Image panel = UIFactory.CreatePanel(canvas.transform, "InventoryPanel", UIFactory.PanelDark);
            SetSliced(panel, panelSprite, Color.white);
            UIFactory.Place(panel.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1000f, 620f));
            TextMeshProUGUI title = UIFactory.CreateText(panel.transform, "Title", font, 42, TextAlignmentOptions.Center, Color.white, "인벤토리");
            UIFactory.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(600f, 60f));

            var buttons = new Button[6];
            var slotIcons = new Image[3];
            var labels = new TextMeshProUGUI[3];
            for (int i = 0; i < 6; i++)
            {
                int col = i % 3, row = i / 3;
                Button b = UIFactory.CreateButton(panel.transform, $"Slot_{i}", "", font, new Vector2(150f, 150f));
                UIFactory.Place((RectTransform)b.transform, new Vector2(0f, 1f), new Vector2(60f + col * 175f, -120f - row * 200f), new Vector2(150f, 150f));
                SetSliced(b.GetComponent<Image>(), slot, Color.white);
                buttons[i] = b;
                if (i < 3)
                {
                    slotIcons[i] = UIFactory.CreatePanel(b.transform, "Icon", Color.white);
                    slotIcons[i].raycastTarget = false;
                    slotIcons[i].sprite = D1Sprite($"Icons/{WeaponIconFiles[i]}.png");
                    UIFactory.Place(slotIcons[i].rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 12f), new Vector2(96f, 96f));
                    labels[i] = b.GetComponentInChildren<TextMeshProUGUI>();
                    labels[i].fontSize = 18;
                    labels[i].alignment = TextAlignmentOptions.Bottom;
                    labels[i].rectTransform.offsetMin = new Vector2(4f, 4f);
                }
                else b.interactable = false; // 빈 칸 (다른 던전 물건 자리)
            }
            TextMeshProUGUI detail = UIFactory.CreateText(panel.transform, "Detail", font, 24, TextAlignmentOptions.TopLeft, new Color(0.95f, 0.9f, 0.8f), "");
            UIFactory.Place(detail.rectTransform, new Vector2(1f, 1f), new Vector2(-40f, -120f), new Vector2(360f, 380f));
            Button close = UIFactory.CreateButton(panel.transform, "Close", "닫기 (I)", font, new Vector2(240f, 60f));
            UIFactory.Place((RectTransform)close.transform, new Vector2(0.5f, 0f), new Vector2(0f, 25f), new Vector2(240f, 60f));
            StyleD1Button(close, buttonSprite);

            canvas.gameObject.AddComponent<EggInventoryUI>().EditorSetup(egg, frames, icons, panel.gameObject, buttons, slotIcons, labels, detail, close);
        }

        /// <summary>상점 창: 왼쪽 업그레이드 8줄, 오른쪽 무기 3칸</summary>
        private static void BuildShopUI(EggShop shop, EggClickerManager egg)
        {
            Canvas canvas = UIFactory.CreateCanvas("EggShopUI", 20);
            Image panel = UIFactory.CreatePanel(canvas.transform, "ShopPanel", UIFactory.PanelDark);
            SetSliced(panel, D1Sprite("UI/UI_D1_Panel.png"), Color.white);
            Sprite rowSprite = D1Sprite("UI/UI_D1_Row.png");
            Sprite buttonSprite = D1Sprite("UI/UI_D1_Button.png");
            string[] iconFiles = { "I_D1_0_Damage", "I_D1_1_AttackSpeed", "I_D1_2_Critical", "I_D1_3_Burning",
                                   "I_D1_4_BurningDuration", "I_D1_5_MoveSpeed", "I_D1_6_Jump", "I_D1_7_Reveal" };
            UIFactory.Place(panel.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1760f, 960f));
            Transform p = panel.transform;

            TextMeshProUGUI title = UIFactory.CreateText(p, "Title", font, 44, TextAlignmentOptions.Center, Color.white, "상점");
            UIFactory.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -25f), new Vector2(600f, 60f));
            TextMeshProUGUI money = UIFactory.CreateText(p, "Money", font, 28, TextAlignmentOptions.Right, new Color(1f, 0.92f, 0.6f));
            UIFactory.Place(money.rectTransform, new Vector2(1f, 1f), new Vector2(-40f, -38f), new Vector2(500f, 40f));
            TextMeshProUGUI left = UIFactory.CreateText(p, "UpgradeTitle", font, 26, TextAlignmentOptions.Left, new Color(1f, 0.85f, 0.55f), "능력 업그레이드");
            UIFactory.Place(left.rectTransform, new Vector2(0f, 1f), new Vector2(40f, -100f), new Vector2(400f, 36f));
            TextMeshProUGUI right = UIFactory.CreateText(p, "WeaponTitle", font, 26, TextAlignmentOptions.Left, new Color(1f, 0.85f, 0.55f), "무기 (사면 인벤토리로)");
            UIFactory.Place(right.rectTransform, new Vector2(1f, 1f), new Vector2(-80f, -100f), new Vector2(500f, 36f));

            const int rows = 8;
            var names = new TextMeshProUGUI[rows];
            var infos = new TextMeshProUGUI[rows];
            var buttons = new Button[rows];
            var labels = new TextMeshProUGUI[rows];
            for (int i = 0; i < rows; i++)
            {
                float y = -150f - i * 90f;
                Image row = UIFactory.CreatePanel(p, $"Row_{i}", new Color(1f, 1f, 1f, 0.05f));
                row.raycastTarget = false;
                UIFactory.Place(row.rectTransform, new Vector2(0f, 1f), new Vector2(40f, y), new Vector2(1100f, 82f));
                SetSliced(row, rowSprite, Color.white);

                Image icon = UIFactory.CreatePanel(row.transform, "Icon", Color.white);
                icon.raycastTarget = false;
                icon.sprite = D1Sprite($"Icons/{iconFiles[i]}.png");
                UIFactory.Place(icon.rectTransform, new Vector2(0f, 0.5f), new Vector2(12f, 0f), new Vector2(66f, 66f));

                names[i] = UIFactory.CreateText(row.transform, "Name", font, 25, TextAlignmentOptions.Left, new Color(1f, 0.93f, 0.78f));
                UIFactory.Place(names[i].rectTransform, new Vector2(0f, 0.5f), new Vector2(92f, 0f), new Vector2(280f, 70f));
                infos[i] = UIFactory.CreateText(row.transform, "Info", font, 21, TextAlignmentOptions.Left, new Color(0.85f, 0.85f, 0.85f));
                UIFactory.Place(infos[i].rectTransform, new Vector2(0f, 0.5f), new Vector2(380f, 0f), new Vector2(490f, 76f));
                buttons[i] = UIFactory.CreateButton(row.transform, "Buy", "", font, new Vector2(200f, 62f));
                UIFactory.Place((RectTransform)buttons[i].transform, new Vector2(1f, 0.5f), new Vector2(-15f, 0f), new Vector2(200f, 62f));
                StyleD1Button(buttons[i], buttonSprite);
                labels[i] = buttons[i].GetComponentInChildren<TextMeshProUGUI>();
                labels[i].fontSize = 24;
            }

            var wNames = new TextMeshProUGUI[3];
            var wInfos = new TextMeshProUGUI[3];
            var wButtons = new Button[3];
            var wLabels = new TextMeshProUGUI[3];
            for (int i = 0; i < 3; i++)
            {
                Image card = UIFactory.CreatePanel(p, $"WeaponCard_{i}", Color.white);
                card.raycastTarget = false;
                SetSliced(card, rowSprite, Color.white);
                UIFactory.Place(card.rectTransform, new Vector2(1f, 1f), new Vector2(-40f, -150f - i * 240f), new Vector2(540f, 220f));
                Image icon = UIFactory.CreatePanel(card.transform, "Icon", Color.white);
                icon.raycastTarget = false;
                icon.sprite = D1Sprite($"Icons/{WeaponIconFiles[i]}.png");
                UIFactory.Place(icon.rectTransform, new Vector2(0f, 0.5f), new Vector2(20f, 10f), new Vector2(120f, 120f));
                wNames[i] = UIFactory.CreateText(card.transform, "Name", font, 30, TextAlignmentOptions.Left, new Color(1f, 0.93f, 0.78f));
                UIFactory.Place(wNames[i].rectTransform, new Vector2(0f, 1f), new Vector2(160f, -18f), new Vector2(360f, 44f));
                wInfos[i] = UIFactory.CreateText(card.transform, "Info", font, 21, TextAlignmentOptions.TopLeft, new Color(0.85f, 0.85f, 0.85f));
                UIFactory.Place(wInfos[i].rectTransform, new Vector2(0f, 1f), new Vector2(160f, -66f), new Vector2(360f, 80f));
                wButtons[i] = UIFactory.CreateButton(card.transform, "Buy", "", font, new Vector2(200f, 56f));
                UIFactory.Place((RectTransform)wButtons[i].transform, new Vector2(1f, 0f), new Vector2(-20f, 18f), new Vector2(200f, 56f));
                StyleD1Button(wButtons[i], buttonSprite);
                wLabels[i] = wButtons[i].GetComponentInChildren<TextMeshProUGUI>();
                wLabels[i].fontSize = 24;
            }

            Button close = UIFactory.CreateButton(p, "Close", "닫기 (E)", font, new Vector2(260f, 64f));
            UIFactory.Place((RectTransform)close.transform, new Vector2(0.5f, 0f), new Vector2(0f, 25f), new Vector2(260f, 64f));
            StyleD1Button(close, buttonSprite);

            shop.EditorSetup(egg, panel.gameObject, money, names, infos, buttons, labels, close, wNames, wInfos, wButtons, wLabels);
        }
    }
}
