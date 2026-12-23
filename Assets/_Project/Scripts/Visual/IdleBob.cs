using UnityEngine;

namespace MemoryLobby
{
    /// <summary>제자리에서 숨쉬듯 천천히 위아래로 움직이고 몸을 살짝 돌린다 (상점 점원 등)</summary>
    public class IdleBob : MonoBehaviour
    {
        [SerializeField, Range(0f, 0.2f)] private float height = 0.03f;
        [SerializeField, Range(0f, 5f)] private float speed = 1.4f;
        [SerializeField, Range(0f, 20f)] private float turnDegrees = 6f;

        private Vector3 basePos;
        private Quaternion baseRot;

        private void Awake()
        {
            basePos = transform.localPosition;
            baseRot = transform.localRotation;
        }

        private void Update()
        {
            float t = Time.time * speed;
            transform.localPosition = basePos + new Vector3(0f, Mathf.Sin(t) * height, 0f);
            transform.localRotation = baseRot * Quaternion.Euler(0f, Mathf.Sin(t * 0.37f) * turnDegrees, 0f);
        }
    }
}
