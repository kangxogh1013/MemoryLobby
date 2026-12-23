using UnityEngine;

namespace MemoryLobby
{
    /// <summary>
    /// 1인칭 손. 카메라 아래에 붙어서 걸을 때 흔들리고, 공격하면 휘두르고, 무기를 쥔다.
    /// 손가락은 관절(Transform)을 굽혀서 쥔 손과 편 손을 오간다.
    /// </summary>
    public class FirstPersonHands : MonoBehaviour
    {
        public enum Pose
        {
            Idle,     // 화면 아래 양쪽
            Inspect,  // 눈앞으로 들어 올려 손등을 본다 (오프닝)
        }

        [Header("참조")]
        [SerializeField] private FirstPersonController controller;
        [SerializeField] private Transform leftHand;
        [SerializeField] private Transform rightHand;
        [Tooltip("오른손 손가락 관절 (굽힐 축은 로컬 X)")]
        [SerializeField] private Transform[] rightJoints;
        [SerializeField] private Transform[] leftJoints;
        [Tooltip("오른손에 쥐는 무기 모델 (인덱스 = 무기 번호)")]
        [SerializeField] private GameObject[] weaponModels;

        [Header("자세 (카메라 기준 위치, 각도)")]
        [SerializeField] private Vector3 rightIdlePos = new Vector3(0.2f, -0.21f, 0.36f);
        [SerializeField] private Vector3 rightIdleRot = new Vector3(8f, -12f, -18f);
        [SerializeField] private Vector3 leftIdlePos = new Vector3(-0.24f, -0.25f, 0.33f);
        [SerializeField] private Vector3 leftIdleRot = new Vector3(14f, 14f, 22f);
        [SerializeField] private Vector3 rightInspectPos = new Vector3(0.085f, -0.11f, 0.3f);
        [SerializeField] private Vector3 rightInspectRot = new Vector3(18f, -6f, 0f);
        [SerializeField] private Vector3 leftInspectPos = new Vector3(-0.085f, -0.11f, 0.3f);
        [SerializeField] private Vector3 leftInspectRot = new Vector3(18f, 6f, 0f);

        [Header("움직임")]
        [SerializeField, Range(0f, 0.05f)] private float bobAmount = 0.012f;
        [SerializeField, Range(1f, 20f)] private float bobSpeed = 9f;
        [SerializeField, Range(1f, 30f)] private float poseLerp = 8f;
        [SerializeField, Range(0.05f, 0.6f)] private float swingSeconds = 0.18f;
        [Tooltip("손가락 관절 하나가 완전히 쥘 때 굽는 각도")]
        [SerializeField, Range(30f, 110f)] private float gripAngle = 75f;

        private Pose pose = Pose.Idle;
        private bool visible = true;
        private float swingTimer;
        private float bobPhase;
        private float rightCurl = 0.35f;
        private float leftCurl = 0.25f;
        private int equipped = -1;

        public int Equipped => equipped;

        private void Awake()
        {
            SetPoseImmediate();
            Equip(-1);
        }

        public void SetVisible(bool value)
        {
            visible = value;
            if (leftHand != null) leftHand.gameObject.SetActive(value);
            if (rightHand != null) rightHand.gameObject.SetActive(value);
        }

        public void SetPose(Pose p) => pose = p;

        /// <summary>무기 장착 (-1 = 맨손)</summary>
        public void Equip(int index)
        {
            equipped = index;
            if (weaponModels == null) return;
            for (int i = 0; i < weaponModels.Length; i++)
                if (weaponModels[i] != null) weaponModels[i].SetActive(i == index);
        }

        /// <summary>한 번 휘두르기 (공격할 때)</summary>
        public void Swing() => swingTimer = swingSeconds;

        private void SetPoseImmediate()
        {
            if (rightHand != null) rightHand.SetLocalPositionAndRotation(rightIdlePos, Quaternion.Euler(rightIdleRot));
            if (leftHand != null) leftHand.SetLocalPositionAndRotation(leftIdlePos, Quaternion.Euler(leftIdleRot));
        }

        private void LateUpdate()
        {
            if (!visible) return;
            float dt = Time.deltaTime;

            // 걷는 속도에 맞춘 흔들림
            float speed = 0f;
            if (controller != null && controller.IsGrounded)
            {
                Vector3 v = controller.Velocity;
                speed = new Vector2(v.x, v.z).magnitude;
            }
            bobPhase += dt * bobSpeed * Mathf.Clamp01(speed / 4f);
            float bobW = Mathf.Clamp01(speed / 4f);
            Vector3 bob = new Vector3(Mathf.Cos(bobPhase) * bobAmount, Mathf.Abs(Mathf.Sin(bobPhase)) * bobAmount, 0f) * bobW;
            // 가만히 있을 때 숨쉬는 정도의 움직임
            Vector3 breathe = new Vector3(0f, Mathf.Sin(Time.time * 1.6f) * 0.002f, 0f);

            // 휘두르기: 앞으로 찌르며 아래로 내려친다
            float s = 0f;
            if (swingTimer > 0f)
            {
                swingTimer -= dt;
                float k = 1f - Mathf.Clamp01(swingTimer / swingSeconds);
                s = Mathf.Sin(k * Mathf.PI);
            }

            bool inspect = pose == Pose.Inspect;
            Vector3 rPos = (inspect ? rightInspectPos : rightIdlePos) + bob + breathe + new Vector3(-0.03f, 0.02f, 0.12f) * s;
            Quaternion rRot = Quaternion.Euler((inspect ? rightInspectRot : rightIdleRot) + new Vector3(-35f, 0f, 0f) * s);
            Vector3 lPos = (inspect ? leftInspectPos : leftIdlePos) - bob * 0.6f + breathe;
            Quaternion lRot = Quaternion.Euler(inspect ? leftInspectRot : leftIdleRot);

            float t = 1f - Mathf.Exp(-poseLerp * dt);
            if (rightHand != null)
                rightHand.SetLocalPositionAndRotation(Vector3.Lerp(rightHand.localPosition, rPos, t), Quaternion.Slerp(rightHand.localRotation, rRot, t));
            if (leftHand != null)
                leftHand.SetLocalPositionAndRotation(Vector3.Lerp(leftHand.localPosition, lPos, t), Quaternion.Slerp(leftHand.localRotation, lRot, t));

            // 손가락: 무기를 들면 꽉 쥐고, 살펴볼 때는 편다
            float rTarget = inspect ? 0.08f : equipped >= 0 ? 1f : 0.35f + s * 0.5f;
            float lTarget = inspect ? 0.08f : 0.25f;
            rightCurl = Mathf.Lerp(rightCurl, rTarget, t);
            leftCurl = Mathf.Lerp(leftCurl, lTarget, t);
            Curl(rightJoints, rightCurl);
            Curl(leftJoints, leftCurl);
        }

        private void Curl(Transform[] joints, float amount)
        {
            if (joints == null) return;
            Quaternion r = Quaternion.Euler(gripAngle * amount, 0f, 0f);
            for (int i = 0; i < joints.Length; i++)
                if (joints[i] != null) joints[i].localRotation = r;
        }

#if UNITY_EDITOR
        public void EditorSetup(FirstPersonController fpc, Transform left, Transform right, Transform[] rJoints, Transform[] lJoints, GameObject[] weapons)
        {
            controller = fpc;
            leftHand = left;
            rightHand = right;
            rightJoints = rJoints;
            leftJoints = lJoints;
            weaponModels = weapons;
        }

        public void EditorSetWeapons(GameObject[] weapons) => weaponModels = weapons;
#endif
    }
}
