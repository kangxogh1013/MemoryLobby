using UnityEngine;

namespace MemoryLobby
{
    /// <summary>
    /// 2D 스프라이트(알바 등)가 늘 카메라 쪽을 보게 Y 축으로만 돌린다.
    /// 화면 밖이면 계산하지 않는다.
    /// </summary>
    public class YBillboard : MonoBehaviour
    {
        private static Transform cam;
        private Renderer rend;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => cam = null;

        private void Awake() => rend = GetComponent<Renderer>();

        private void LateUpdate()
        {
            if (rend != null && !rend.isVisible) return;
            if (cam == null)
            {
                Camera main = Camera.main;
                if (main == null) return;
                cam = main.transform;
            }
            Vector3 d = transform.position - cam.position;
            d.y = 0f;
            if (d.sqrMagnitude < 0.0001f) return;
            // Quad 는 -Z 쪽에서 보이므로 카메라 반대 방향을 forward 로
            transform.rotation = Quaternion.LookRotation(d);
        }
    }
}
