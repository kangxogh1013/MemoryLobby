using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace MemoryLobby.EditorTools
{
    /// <summary>
    /// 기본 도형을 조합한 3D 모델: 1인칭 손, 무기 3종, 3D 알바, 전등, 상점 부스.
    /// </summary>
    public static partial class ProjectBuilder
    {
        // ------------------------------------------------------------------
        // 공용 도형
        // ------------------------------------------------------------------

        /// <summary>기본 도형 하나. 콜라이더는 기본으로 지운다.</summary>
        private static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 localScale,
            Material mat, Vector3 localEuler = default, bool collider = false, bool castShadows = true)
        {
            GameObject g = GameObject.CreatePrimitive(type);
            g.name = name;
            if (!collider) Object.DestroyImmediate(g.GetComponent<Collider>());
            if (parent != null) g.transform.SetParent(parent, false);
            g.transform.localPosition = localPos;
            g.transform.localRotation = Quaternion.Euler(localEuler);
            g.transform.localScale = localScale;
            var r = g.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            if (!castShadows) r.shadowCastingMode = ShadowCastingMode.Off;
            return g;
        }

        private static Transform Node(string name, Transform parent, Vector3 localPos, Vector3 localEuler = default)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = localPos;
            t.localRotation = Quaternion.Euler(localEuler);
            return t;
        }

        /// <summary>Z 방향으로 누운 캡슐 (길이 = 양 끝 포함, 반지름)</summary>
        private static GameObject CapsuleZ(string name, Transform parent, Vector3 center, float length, float radius, Material mat, bool shadows = true)
        {
            float half = Mathf.Max(length / 2f, radius);
            return Prim(PrimitiveType.Capsule, name, parent, center, new Vector3(radius * 2f, half, radius * 2f), mat, new Vector3(90f, 0f, 0f), false, shadows);
        }

        /// <summary>Z 방향으로 누운 원기둥 (길이, 반지름)</summary>
        private static GameObject CylinderZ(string name, Transform parent, Vector3 center, float length, float radius, Material mat, bool shadows = true)
            => Prim(PrimitiveType.Cylinder, name, parent, center, new Vector3(radius * 2f, length / 2f, radius * 2f), mat, new Vector3(90f, 0f, 0f), false, shadows);

        // ------------------------------------------------------------------
        // 1인칭 손 (손바닥, 손가락 3마디, 엄지 2마디, 손톱, 팔뚝, 소매)
        // ------------------------------------------------------------------

        /// <summary>카메라 피벗 아래에 양손을 만든다. 오른손 Grip 에 무기를 단다.</summary>
        private static FirstPersonHands BuildHands(Transform pivot, FirstPersonController fpc, out Transform leftHand, out Transform rightHand, out Transform grip)
        {
            Material skin = MakeMat("Hand_Skin", new Color(0.93f, 0.75f, 0.62f));
            skin.SetFloat("_Smoothness", 0.35f);
            Material nail = MakeMat("Hand_Nail", new Color(0.97f, 0.84f, 0.8f));
            nail.SetFloat("_Smoothness", 0.6f);
            Material sleeve = MakeMat("Hand_Sleeve", new Color(0.42f, 0.5f, 0.53f)); // 피험자 수술복

            var rJoints = new List<Transform>();
            var lJoints = new List<Transform>();
            rightHand = BuildOneHand("Hand_R", pivot, 1f, skin, nail, sleeve, rJoints, out grip);
            leftHand = BuildOneHand("Hand_L", pivot, -1f, skin, nail, sleeve, lJoints, out _);

            var hands = pivot.gameObject.AddComponent<FirstPersonHands>();
            hands.EditorSetup(fpc, leftHand, rightHand, rJoints.ToArray(), lJoints.ToArray(), new GameObject[0]);
            return hands;
        }

        /// <summary>side = 1 오른손, -1 왼손 (X 를 뒤집는다). 손등이 위, 손가락이 +Z.</summary>
        private static Transform BuildOneHand(string name, Transform pivot, float side, Material skin, Material nail, Material sleeve,
            List<Transform> joints, out Transform grip)
        {
            Transform hand = Node(name, pivot, Vector3.zero);
            // 팔뚝과 소매
            CapsuleZ("Forearm", hand, new Vector3(0f, -0.004f, -0.15f), 0.26f, 0.034f, skin, false);
            CylinderZ("Sleeve", hand, new Vector3(0f, -0.004f, -0.27f), 0.16f, 0.047f, sleeve, false);
            CylinderZ("Cuff", hand, new Vector3(0f, -0.004f, -0.19f), 0.02f, 0.049f, sleeve, false);
            // 손바닥: 납작한 타원 두 개로 두툼하게
            Prim(PrimitiveType.Sphere, "Palm", hand, new Vector3(0f, 0f, 0.005f), new Vector3(0.088f, 0.034f, 0.105f), skin, default, false, false);
            Prim(PrimitiveType.Sphere, "PalmHeel", hand, new Vector3(side * 0.006f, -0.004f, -0.035f), new Vector3(0.074f, 0.032f, 0.06f), skin, default, false, false);
            Prim(PrimitiveType.Sphere, "Wrist", hand, new Vector3(0f, -0.003f, -0.06f), new Vector3(0.068f, 0.034f, 0.05f), skin, default, false, false);

            // 손가락 4개 (검지 > 새끼), 오른손은 엄지가 -X 쪽
            float[] xs = { -0.029f, -0.0095f, 0.0095f, 0.028f };
            float[] lens = { 0.05f, 0.055f, 0.051f, 0.041f };
            float[] radii = { 0.0094f, 0.0097f, 0.0091f, 0.008f };
            float[] zs = { 0.05f, 0.054f, 0.051f, 0.044f };
            string[] names = { "Index", "Middle", "Ring", "Pinky" };
            for (int f = 0; f < 4; f++)
            {
                float r = radii[f];
                Transform j = Node($"{names[f]}_1", hand, new Vector3(side * xs[f], 0.002f, zs[f]), new Vector3(0f, side * (f - 1.5f) * 2.5f, 0f));
                Prim(PrimitiveType.Sphere, "Knuckle", j, Vector3.zero, Vector3.one * r * 2.3f, skin, default, false, false);
                float[] seg = { lens[f] * 0.45f, lens[f] * 0.3f, lens[f] * 0.25f };
                Transform cur = j;
                for (int s = 0; s < 3; s++)
                {
                    joints.Add(cur);
                    float rr = r * (1f - s * 0.08f);
                    CapsuleZ($"Phalanx{s + 1}", cur, new Vector3(0f, 0f, seg[s] / 2f), seg[s] + rr * 1.2f, rr, skin, false);
                    if (s == 2)
                        Prim(PrimitiveType.Sphere, "Nail", cur, new Vector3(0f, rr * 0.72f, seg[s] * 0.6f), new Vector3(rr * 1.5f, rr * 0.35f, rr * 1.8f), nail, default, false, false);
                    if (s < 2) cur = Node($"{names[f]}_{s + 2}", cur, new Vector3(0f, 0f, seg[s]));
                }
            }

            // 엄지: 손바닥 옆에서 비스듬히 나온다
            Transform t1 = Node("Thumb_1", hand, new Vector3(side * -0.042f, -0.006f, -0.012f), new Vector3(8f, side * -48f, side * -28f));
            Prim(PrimitiveType.Sphere, "ThumbBase", t1, new Vector3(0f, 0f, 0.012f), new Vector3(0.03f, 0.026f, 0.042f), skin, default, false, false);
            joints.Add(t1);
            CapsuleZ("ThumbPhalanx1", t1, new Vector3(0f, 0f, 0.022f), 0.04f, 0.011f, skin, false);
            Transform t2 = Node("Thumb_2", t1, new Vector3(0f, 0f, 0.038f));
            joints.Add(t2);
            CapsuleZ("ThumbPhalanx2", t2, new Vector3(0f, 0f, 0.014f), 0.03f, 0.0105f, skin, false);
            Prim(PrimitiveType.Sphere, "ThumbNail", t2, new Vector3(0f, 0.008f, 0.019f), new Vector3(0.016f, 0.004f, 0.019f), nail, default, false, false);

            // 무기 쥐는 자리: 주먹 안쪽, 앞을 향한다
            grip = Node("Grip", hand, new Vector3(0f, -0.028f, 0.045f), new Vector3(-8f, 0f, 0f));
            return hand;
        }

        // ------------------------------------------------------------------
        // 무기 3종 (드라이버, 곡괭이, 드릴). 쥐는 부분이 원점, 앞이 +Z
        // ------------------------------------------------------------------

        private static GameObject BuildWeaponModel(int index, Transform parent, float scale, bool castShadows)
        {
            Material metal = MakeMat("W_Metal", new Color(0.72f, 0.75f, 0.78f));
            metal.SetFloat("_Metallic", 0.8f);
            metal.SetFloat("_Smoothness", 0.65f);
            Material dark = MakeMat("W_Dark", new Color(0.16f, 0.16f, 0.17f));
            Material wood = MakeMat("W_Wood", new Color(0.55f, 0.38f, 0.22f));
            Material yellow = MakeMat("W_Yellow", new Color(0.96f, 0.78f, 0.15f));
            Material orange = MakeMat("W_Orange", new Color(0.9f, 0.45f, 0.12f));

            string[] names = { "Weapon_Driver", "Weapon_Pickaxe", "Weapon_Drill" };
            Transform root = Node(names[index], parent, Vector3.zero);
            root.localScale = Vector3.one * scale;
            bool s = castShadows;
            switch (index)
            {
                case 0: // 드라이버
                    CylinderZ("Handle", root, new Vector3(0f, 0f, 0f), 0.1f, 0.016f, yellow, s);
                    CylinderZ("GripRing", root, new Vector3(0f, 0f, 0.035f), 0.018f, 0.0172f, dark, s);
                    CylinderZ("GripRing2", root, new Vector3(0f, 0f, -0.03f), 0.012f, 0.017f, dark, s);
                    CylinderZ("Shaft", root, new Vector3(0f, 0f, 0.115f), 0.13f, 0.0045f, metal, s);
                    Prim(PrimitiveType.Cube, "Tip", root, new Vector3(0f, 0f, 0.185f), new Vector3(0.011f, 0.003f, 0.018f), metal, default, false, s);
                    break;
                case 1: // 곡괭이: 손잡이 끝에 위아래로 휜 쇠머리
                    CylinderZ("Handle", root, new Vector3(0f, 0f, 0.12f), 0.46f, 0.014f, wood, s);
                    Prim(PrimitiveType.Cube, "Collar", root, new Vector3(0f, 0f, 0.34f), new Vector3(0.036f, 0.05f, 0.05f), dark, default, false, s);
                    Prim(PrimitiveType.Cube, "HeadUp", root, new Vector3(0f, 0.085f, 0.325f), new Vector3(0.028f, 0.15f, 0.034f), metal, new Vector3(-18f, 0f, 0f), false, s);
                    Prim(PrimitiveType.Cube, "HeadDown", root, new Vector3(0f, -0.085f, 0.325f), new Vector3(0.028f, 0.15f, 0.034f), metal, new Vector3(18f, 0f, 0f), false, s);
                    Prim(PrimitiveType.Cube, "TipUp", root, new Vector3(0f, 0.17f, 0.298f), new Vector3(0.018f, 0.04f, 0.02f), metal, new Vector3(-30f, 0f, 0f), false, s);
                    Prim(PrimitiveType.Cube, "TipDown", root, new Vector3(0f, -0.17f, 0.298f), new Vector3(0.024f, 0.04f, 0.03f), metal, new Vector3(30f, 0f, 0f), false, s);
                    break;
                case 2: // 드릴
                    Prim(PrimitiveType.Cube, "Grip", root, new Vector3(0f, -0.01f, 0f), new Vector3(0.038f, 0.1f, 0.045f), dark, new Vector3(-12f, 0f, 0f), false, s);
                    Prim(PrimitiveType.Cube, "Body", root, new Vector3(0f, 0.055f, 0.045f), new Vector3(0.06f, 0.065f, 0.16f), orange, default, false, s);
                    Prim(PrimitiveType.Cube, "Battery", root, new Vector3(0f, -0.075f, -0.008f), new Vector3(0.062f, 0.034f, 0.075f), dark, default, false, s);
                    Prim(PrimitiveType.Cube, "Trigger", root, new Vector3(0f, 0.012f, 0.03f), new Vector3(0.012f, 0.025f, 0.012f), metal, default, false, s);
                    CylinderZ("Chuck", root, new Vector3(0f, 0.055f, 0.14f), 0.04f, 0.018f, dark, s);
                    CylinderZ("Bit", root, new Vector3(0f, 0.055f, 0.19f), 0.07f, 0.0045f, metal, s);
                    CylinderZ("BitTip", root, new Vector3(0f, 0.055f, 0.23f), 0.012f, 0.0025f, metal, s);
                    break;
            }
            return root.gameObject;
        }

        // ------------------------------------------------------------------
        // 3D 알바 (키 약 1.55m, 앞이 +Z). 자식 ArmR 을 WorkerRoom 이 망치질시킨다.
        // ------------------------------------------------------------------

        private static Transform BuildWorker3D(string name, Transform parent, Vector3 localPos, float yaw, int toolIndex,
            Color bodyColor, Color hatColor, string badge)
        {
            Material body = MakeMat($"D1_WorkerBody_{badge}", bodyColor);
            Material bodyDark = MakeMat($"D1_WorkerArm_{badge}", bodyColor * 0.8f);
            Material hat = MakeMat($"D1_WorkerHat_{badge}", hatColor);
            hat.SetFloat("_Smoothness", 0.6f);
            Material skin = MakeMat("D1_WorkerSkin", new Color(0.93f, 0.77f, 0.63f));
            Material pants = MakeMat("D1_WorkerPants", new Color(0.23f, 0.23f, 0.27f));
            Material boots = MakeMat("D1_WorkerBoots", new Color(0.16f, 0.13f, 0.11f));
            Material white = MakeMat("D1_WorkerBadge", new Color(0.96f, 0.94f, 0.9f));
            Material eye = MakeMat("D1_WorkerEye", new Color(0.18f, 0.12f, 0.1f));

            Transform root = Node(name, parent, localPos, new Vector3(0f, yaw, 0f));
            Prim(PrimitiveType.Capsule, "LegL", root, new Vector3(-0.09f, 0.36f, 0f), new Vector3(0.15f, 0.36f, 0.15f), pants);
            Prim(PrimitiveType.Capsule, "LegR", root, new Vector3(0.09f, 0.36f, 0f), new Vector3(0.15f, 0.36f, 0.15f), pants);
            Prim(PrimitiveType.Cube, "BootL", root, new Vector3(-0.09f, 0.05f, 0.03f), new Vector3(0.15f, 0.1f, 0.24f), boots);
            Prim(PrimitiveType.Cube, "BootR", root, new Vector3(0.09f, 0.05f, 0.03f), new Vector3(0.15f, 0.1f, 0.24f), boots);
            Prim(PrimitiveType.Capsule, "Body", root, new Vector3(0f, 0.93f, 0f), new Vector3(0.42f, 0.34f, 0.3f), body);
            Prim(PrimitiveType.Cube, "Bib", root, new Vector3(0f, 1.0f, 0.13f), new Vector3(0.24f, 0.2f, 0.05f), bodyDark);
            Prim(PrimitiveType.Cube, "Badge", root, new Vector3(0f, 1.02f, 0.158f), new Vector3(0.15f, 0.085f, 0.01f), white);
            TextMeshPro num = WorldText("BadgeText", root, new Vector3(0f, 1.02f, 0.165f), Quaternion.Euler(0f, 180f, 0f), badge,
                0.6f, new Color(0.12f, 0.12f, 0.12f), new Vector2(0.15f, 0.085f));
            num.fontStyle = FontStyles.Bold;
            Prim(PrimitiveType.Capsule, "ArmL", root, new Vector3(-0.27f, 0.93f, 0f), new Vector3(0.11f, 0.25f, 0.11f), bodyDark, new Vector3(0f, 0f, -8f));
            Prim(PrimitiveType.Sphere, "HandL", root, new Vector3(-0.3f, 0.66f, 0.02f), Vector3.one * 0.1f, skin);
            Prim(PrimitiveType.Sphere, "Neck", root, new Vector3(0f, 1.24f, 0f), new Vector3(0.14f, 0.1f, 0.14f), skin);
            Prim(PrimitiveType.Sphere, "Head", root, new Vector3(0f, 1.4f, 0f), new Vector3(0.33f, 0.35f, 0.33f), skin);
            // 무표정한 눈 (감정이 지워진 피험자)
            Prim(PrimitiveType.Cube, "EyeL", root, new Vector3(-0.065f, 1.42f, 0.158f), new Vector3(0.055f, 0.012f, 0.01f), eye);
            Prim(PrimitiveType.Cube, "EyeR", root, new Vector3(0.065f, 1.42f, 0.158f), new Vector3(0.055f, 0.012f, 0.01f), eye);
            Prim(PrimitiveType.Sphere, "Hat", root, new Vector3(0f, 1.53f, 0f), new Vector3(0.36f, 0.22f, 0.36f), hat);
            Prim(PrimitiveType.Cylinder, "Brim", root, new Vector3(0f, 1.515f, 0.03f), new Vector3(0.44f, 0.01f, 0.44f), hat);

            // 오른팔: 어깨에서 돈다
            Transform arm = Node("ArmR", root, new Vector3(0.27f, 1.17f, 0f));
            Prim(PrimitiveType.Capsule, "Upper", arm, new Vector3(0f, -0.24f, 0f), new Vector3(0.11f, 0.25f, 0.11f), bodyDark);
            Prim(PrimitiveType.Sphere, "HandR", arm, new Vector3(0f, -0.5f, 0.02f), Vector3.one * 0.1f, skin);
            Transform toolRoot = Node("Tool", arm, new Vector3(0f, -0.5f, 0.02f));
            BuildWorkerTool(toolIndex, toolRoot);
            return root;
        }

        /// <summary>알바 도구 12종 (손 위치 기준, 아래로 늘어진 팔에서 앞(+Z)으로 내민다)</summary>
        private static void BuildWorkerTool(int i, Transform t)
        {
            Material metal = MakeMat("W_Metal", new Color(0.72f, 0.75f, 0.78f));
            Material dark = MakeMat("W_Dark", new Color(0.16f, 0.16f, 0.17f));
            Material wood = MakeMat("W_Wood", new Color(0.55f, 0.38f, 0.22f));
            Material red = MakeMat("W_Red", new Color(0.75f, 0.2f, 0.16f));
            Material cyan = MakeMat("W_Cyan", new Color(0.35f, 0.9f, 0.95f), 2f);
            Material ember = MakeMat("W_Ember", new Color(0.95f, 0.45f, 0.12f), 2.5f);
            Material paper = MakeMat("W_Clock", new Color(0.96f, 0.94f, 0.9f));
            switch (i)
            {
                case 0: // 숟가락
                    CylinderZ("Handle", t, new Vector3(0f, 0f, 0.12f), 0.24f, 0.012f, wood);
                    Prim(PrimitiveType.Sphere, "Bowl", t, new Vector3(0f, 0f, 0.26f), new Vector3(0.07f, 0.02f, 0.09f), metal);
                    break;
                case 1: // 망치
                    CylinderZ("Handle", t, new Vector3(0f, 0f, 0.15f), 0.32f, 0.016f, wood);
                    Prim(PrimitiveType.Cube, "Head", t, new Vector3(0f, 0f, 0.3f), new Vector3(0.07f, 0.17f, 0.07f), metal);
                    break;
                case 2: BuildWeaponModel(1, t, 1.2f, true); break;   // 곡괭이
                case 3: BuildWeaponModel(2, t, 1.5f, true); break;   // 드릴
                case 4: // 착암기
                    Prim(PrimitiveType.Cylinder, "Body", t, new Vector3(0f, -0.2f, 0.12f), new Vector3(0.1f, 0.22f, 0.1f), metal);
                    Prim(PrimitiveType.Cube, "Bar", t, new Vector3(0f, 0.02f, 0.12f), new Vector3(0.32f, 0.04f, 0.04f), dark);
                    Prim(PrimitiveType.Cylinder, "Chisel", t, new Vector3(0f, -0.5f, 0.12f), new Vector3(0.025f, 0.1f, 0.025f), dark);
                    break;
                case 5: // 삽
                    CylinderZ("Handle", t, new Vector3(0f, 0f, 0.2f), 0.45f, 0.016f, wood);
                    Prim(PrimitiveType.Cube, "Blade", t, new Vector3(0f, -0.02f, 0.45f), new Vector3(0.2f, 0.02f, 0.22f), metal, new Vector3(15f, 0f, 0f));
                    break;
                case 6: // 쇠공
                    Prim(PrimitiveType.Cylinder, "Chain", t, new Vector3(0f, -0.15f, 0.06f), new Vector3(0.02f, 0.15f, 0.02f), dark);
                    Prim(PrimitiveType.Sphere, "Ball", t, new Vector3(0f, -0.38f, 0.06f), Vector3.one * 0.22f, dark);
                    break;
                case 7: // 다이너마이트
                    for (int k = 0; k < 3; k++)
                        Prim(PrimitiveType.Cylinder, $"Stick{k}", t, new Vector3((k - 1) * 0.045f, 0.02f, 0.1f), new Vector3(0.04f, 0.1f, 0.04f), red);
                    Prim(PrimitiveType.Sphere, "Spark", t, new Vector3(0f, 0.16f, 0.1f), Vector3.one * 0.04f, ember);
                    break;
                case 8: // 레이저
                    Prim(PrimitiveType.Cube, "Gun", t, new Vector3(0f, 0.02f, 0.1f), new Vector3(0.07f, 0.08f, 0.22f), metal);
                    CylinderZ("Beam", t, new Vector3(0f, 0.02f, 0.4f), 0.4f, 0.012f, cyan, false);
                    break;
                case 9: // 운석
                    Prim(PrimitiveType.Sphere, "Meteor", t, new Vector3(0f, 0.12f, 0.12f), Vector3.one * 0.2f, ember);
                    break;
                case 10: // 시계
                    Prim(PrimitiveType.Cylinder, "Clock", t, new Vector3(0f, 0.05f, 0.12f), new Vector3(0.2f, 0.015f, 0.2f), paper, new Vector3(90f, 0f, 0f));
                    Prim(PrimitiveType.Cube, "HandH", t, new Vector3(0f, 0.08f, 0.13f), new Vector3(0.012f, 0.06f, 0.01f), dark);
                    Prim(PrimitiveType.Cube, "HandM", t, new Vector3(0.03f, 0.05f, 0.13f), new Vector3(0.07f, 0.012f, 0.01f), dark);
                    break;
                default: // 기억의 파수꾼: 빛나는 구슬
                    Prim(PrimitiveType.Sphere, "Orb", t, new Vector3(0f, 0.08f, 0.12f), Vector3.one * 0.18f, cyan);
                    break;
            }
        }

        // ------------------------------------------------------------------
        // 전등: 천장 받침 + 전선 + 갓 + 전구 + 빛(그림자)
        // ------------------------------------------------------------------

        private static Light BuildPendantLamp(string name, Transform parent, Vector3 ceilingPoint, float drop, Color color,
            float intensity, float range, bool shadows, float shadeSize = 0.42f)
        {
            Material metal = MakeMat("Lamp_Metal", new Color(0.18f, 0.24f, 0.22f));
            metal.SetFloat("_Metallic", 0.6f);
            Material inner = MakeMat("Lamp_Inner", new Color(0.95f, 0.9f, 0.78f), 0.6f);
            Material bulb = MakeMat("Lamp_Bulb", new Color(1f, 0.88f, 0.62f), 4f);

            Transform root = Node(name, parent, ceilingPoint);
            Prim(PrimitiveType.Cylinder, "Rose", root, new Vector3(0f, -0.015f, 0f), new Vector3(0.14f, 0.015f, 0.14f), metal);
            Prim(PrimitiveType.Cylinder, "Cord", root, new Vector3(0f, -drop / 2f, 0f), new Vector3(0.012f, drop / 2f, 0.012f), metal, default, false, false);
            Prim(PrimitiveType.Cylinder, "Shade", root, new Vector3(0f, -drop - 0.03f, 0f), new Vector3(shadeSize, 0.06f, shadeSize), metal, default, false, false);
            Prim(PrimitiveType.Cylinder, "ShadeTop", root, new Vector3(0f, -drop + 0.04f, 0f), new Vector3(shadeSize * 0.45f, 0.04f, shadeSize * 0.45f), metal, default, false, false);
            Prim(PrimitiveType.Cylinder, "ShadeInner", root, new Vector3(0f, -drop - 0.092f, 0f), new Vector3(shadeSize * 0.9f, 0.002f, shadeSize * 0.9f), inner, default, false, false);
            Prim(PrimitiveType.Sphere, "Bulb", root, new Vector3(0f, -drop - 0.1f, 0f), Vector3.one * 0.11f, bulb, default, false, false);

            Light l = PointLight(name + "_Light", root.position + new Vector3(0f, -drop - 0.2f, 0f), color, intensity, range);
            l.transform.SetParent(root, true);
            ConfigureShadow(l, shadows);
            return l;
        }

        /// <summary>벽 등: 받침 + 둥근 전구 (벽 안쪽 방향 normal)</summary>
        private static Light BuildWallSconce(string name, Transform parent, Vector3 worldPos, Vector3 normal, Color color,
            float intensity, float range, bool shadows)
        {
            Material metal = MakeMat("Lamp_Metal", new Color(0.18f, 0.24f, 0.22f));
            Material bulb = MakeMat("Lamp_Bulb", new Color(1f, 0.88f, 0.62f), 4f);
            Transform root = Node(name, parent, Vector3.zero);
            root.position = worldPos;
            root.rotation = Quaternion.LookRotation(normal);
            Prim(PrimitiveType.Cube, "Plate", root, new Vector3(0f, 0f, 0.02f), new Vector3(0.3f, 0.4f, 0.04f), metal);
            Prim(PrimitiveType.Cube, "Arm", root, new Vector3(0f, -0.05f, 0.15f), new Vector3(0.05f, 0.05f, 0.26f), metal);
            Prim(PrimitiveType.Sphere, "Bulb", root, new Vector3(0f, 0.02f, 0.3f), Vector3.one * 0.2f, bulb, default, false, false);
            Prim(PrimitiveType.Cylinder, "Cap", root, new Vector3(0f, 0.15f, 0.3f), new Vector3(0.26f, 0.03f, 0.26f), metal, default, false, false);
            Light l = PointLight(name + "_Light", root.TransformPoint(new Vector3(0f, -0.05f, 0.5f)), color, intensity, range);
            l.transform.SetParent(root, true);
            ConfigureShadow(l, shadows);
            return l;
        }

        private static void ConfigureShadow(Light l, bool shadows)
        {
            l.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            l.shadowStrength = 0.85f;
            l.shadowNearPlane = 0.2f;
        }

        /// <summary>URP 설정: 포인트 라이트 그림자 허용 (모든 URP 에셋)</summary>
        private static void EnableUrpPointShadows()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:UniversalRenderPipelineAsset"))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                Object asset = AssetDatabase.LoadAssetAtPath<Object>(path);
                if (asset == null) continue;
                var so = new SerializedObject(asset);
                bool changed = false;
                changed |= SetBool(so, "m_AdditionalLightShadowsSupported", true);
                changed |= SetIntAtLeast(so, "m_AdditionalLightsShadowmapResolution", 4096);
                changed |= SetIntAtLeast(so, "m_AdditionalLightsPerObjectLimit", 8);
                if (changed)
                {
                    so.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(asset);
                    Debug.Log($"[LOBBY] URP 그림자 설정: {path}");
                }
            }
        }

        private static bool SetBool(SerializedObject so, string prop, bool value)
        {
            SerializedProperty p = so.FindProperty(prop);
            if (p == null || p.boolValue == value) return false;
            p.boolValue = value;
            return true;
        }

        private static bool SetIntAtLeast(SerializedObject so, string prop, int value)
        {
            SerializedProperty p = so.FindProperty(prop);
            if (p == null || p.intValue >= value) return false;
            p.intValue = value;
            return true;
        }

        // ------------------------------------------------------------------
        // 상점 부스 (입구 홀 동쪽): 카운터, 계산대, 차양, 진열대, 무기 걸이, 점원
        // ------------------------------------------------------------------

        private static GameObject BuildShopBooth(Transform hall, out Vector3 noteSpot)
        {
            Material woodDark = MakeMat("Shop_WoodDark", new Color(0.36f, 0.24f, 0.15f));
            Material woodLight = MakeMat("Shop_WoodLight", new Color(0.62f, 0.45f, 0.28f));
            Material stripeA = MakeMat("Shop_StripeRed", new Color(0.72f, 0.2f, 0.17f));
            Material stripeB = MakeMat("Shop_StripeCream", new Color(0.95f, 0.9f, 0.78f));
            Material metal = MakeMat("Shop_Metal", new Color(0.3f, 0.32f, 0.34f));
            Material screen = MakeMat("Shop_Screen", new Color(0.3f, 0.85f, 0.55f), 1.5f);
            Material carton = MakeMat("Shop_Carton", new Color(0.84f, 0.76f, 0.6f));
            Material jar = MakeMat("Shop_Jar", new Color(0.55f, 0.75f, 0.7f));
            Material box = MakeMat("Shop_Box", new Color(0.7f, 0.5f, 0.32f));
            Material peg = MakeMat("Shop_Pegboard", new Color(0.5f, 0.4f, 0.28f));

            Transform root = Node("ShopBooth", hall, Vector3.zero);

            // 카운터 (상호작용 대상)
            GameObject counter = Box("ShopCounter", root, new Vector3(3.0f, 0.52f, 0.5f), new Vector3(0.9f, 1.04f, 3.2f), woodDark);
            Box("CounterTop", root, new Vector3(3.0f, 1.07f, 0.5f), new Vector3(1.1f, 0.06f, 3.4f), woodLight, false);
            Box("CounterPanel", root, new Vector3(2.54f, 0.55f, 0.5f), new Vector3(0.02f, 0.8f, 2.9f), woodLight, false);
            // 계산대와 종
            Box("Register", root, new Vector3(3.15f, 1.21f, -0.6f), new Vector3(0.36f, 0.22f, 0.32f), metal, false);
            Box("RegisterScreen", root, new Vector3(3.0f, 1.38f, -0.6f), new Vector3(0.04f, 0.12f, 0.24f), screen, false);
            Prim(PrimitiveType.Sphere, "Bell", root, new Vector3(2.85f, 1.13f, 1.6f), new Vector3(0.1f, 0.06f, 0.1f), metal);
            noteSpot = new Vector3(2.9f, 1.25f, 1.2f);

            // 기둥과 줄무늬 차양
            Prim(PrimitiveType.Cylinder, "PostA", root, new Vector3(2.5f, 1.6f, -1.2f), new Vector3(0.08f, 1.6f, 0.08f), woodDark, default, true);
            Prim(PrimitiveType.Cylinder, "PostB", root, new Vector3(2.5f, 1.6f, 2.2f), new Vector3(0.08f, 1.6f, 0.08f), woodDark, default, true);
            for (int i = 0; i < 7; i++)
            {
                float z = -1.25f + i * 0.5f + 0.25f;
                Box($"Awning_{i}", root, new Vector3(2.95f, 3.15f, z), new Vector3(1.05f, 0.04f, 0.5f), i % 2 == 0 ? stripeA : stripeB, false)
                    .transform.localRotation = Quaternion.Euler(0f, 0f, -22f);
                Box($"AwningLip_{i}", root, new Vector3(2.47f, 2.9f, z), new Vector3(0.02f, 0.22f, 0.5f), i % 2 == 0 ? stripeA : stripeB, false);
            }

            // 뒤쪽 진열대 (동쪽 벽)
            for (int s = 0; s < 3; s++)
                Box($"Shelf_{s}", root, new Vector3(4.62f, 0.5f + s * 0.55f, 0.5f), new Vector3(0.5f, 0.04f, 3.0f), woodLight, false);
            Box("ShelfSideA", root, new Vector3(4.62f, 0.85f, -1.0f), new Vector3(0.5f, 1.7f, 0.04f), woodDark, false);
            Box("ShelfSideB", root, new Vector3(4.62f, 0.85f, 2.0f), new Vector3(0.5f, 1.7f, 0.04f), woodDark, false);
            var rnd = new System.Random(5);
            for (int s = 0; s < 3; s++)
            {
                float y = 0.52f + s * 0.55f;
                for (int k = 0; k < 6; k++)
                {
                    float z = -0.7f + k * 0.47f;
                    int kind = rnd.Next(3);
                    if (kind == 0) // 달걀판
                    {
                        Box($"Carton_{s}_{k}", root, new Vector3(4.6f, y + 0.05f, z), new Vector3(0.3f, 0.08f, 0.36f), carton, false);
                        for (int e = 0; e < 3; e++)
                            Prim(PrimitiveType.Sphere, "Egg", root, new Vector3(4.6f, y + 0.12f, z - 0.1f + e * 0.1f), new Vector3(0.06f, 0.075f, 0.06f), stripeB);
                    }
                    else if (kind == 1) // 유리병
                        Prim(PrimitiveType.Cylinder, $"Jar_{s}_{k}", root, new Vector3(4.6f, y + 0.12f, z), new Vector3(0.14f, 0.11f, 0.14f), jar);
                    else // 상자
                        Box($"Box_{s}_{k}", root, new Vector3(4.6f, y + 0.12f, z), new Vector3(0.28f, 0.22f, 0.3f), box, false);
                }
            }

            // 무기 걸이판 (진열대 위) + 가격표
            Box("Pegboard", root, new Vector3(4.82f, 2.35f, 0.5f), new Vector3(0.04f, 0.9f, 2.8f), peg, false);
            string[] tags = { "드라이버", "곡괭이", "드릴" };
            for (int w = 0; w < 3; w++)
            {
                Transform holder = Node($"Display_{w}", root, new Vector3(4.76f, 2.38f, -0.4f + w * 0.9f), new Vector3(0f, 0f, 90f));
                holder.localRotation = Quaternion.Euler(0f, -90f, 90f); // 옆모습이 손님 쪽으로
                BuildWeaponModel(w, holder, w == 1 ? 1.4f : 2.2f, true);
                WorldText($"Tag_{w}", root, new Vector3(4.78f, 1.98f, -0.4f + w * 0.9f), Quaternion.Euler(0f, 90f, 0f), tags[w],
                    1.6f, new Color(0.98f, 0.93f, 0.8f), new Vector2(0.7f, 0.2f));
            }

            // 점원: 번호표 00 (이곳도 피험자)
            Transform keeper = BuildWorker3D("Shopkeeper", root, new Vector3(3.95f, 0f, 0.5f), -90f, 0,
                new Color(0.55f, 0.55f, 0.58f), new Color(0.9f, 0.9f, 0.9f), "00");
            // 도구 대신 앞치마
            Transform tool = keeper.Find("ArmR/Tool");
            if (tool != null) Object.DestroyImmediate(tool.gameObject);
            Box("Apron", keeper, new Vector3(0f, 0.8f, 0.16f), new Vector3(0.36f, 0.5f, 0.02f), stripeB, false);
            keeper.gameObject.AddComponent<IdleBob>();

            return counter;
        }
    }
}
