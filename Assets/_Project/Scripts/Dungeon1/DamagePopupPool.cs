using TMPro;
using UnityEngine;

namespace MemoryLobby
{
    /// <summary>
    /// 대미지 숫자 풀. 미리 만든 TextMeshPro 를 돌려 쓰므로 타격마다 오브젝트를 만들지 않는다.
    /// </summary>
    public class DamagePopupPool : MonoBehaviour
    {
        [SerializeField] private TextMeshPro[] texts;
        [SerializeField, Range(0.2f, 3f)] private float lifetime = 0.8f;
        [SerializeField, Range(0f, 5f)] private float riseSpeed = 1.6f;
        [Tooltip("거리 1m 당 글자 크기. 거리에 비례시켜 화면에서 늘 비슷한 크기로 보이게 한다")]
        [SerializeField, Range(0.05f, 1f)] private float sizePerMeter = 0.55f;
        [SerializeField] private Color normalColor = Color.white;
        [SerializeField] private Color critColor = new Color(1f, 0.85f, 0.2f);
        [SerializeField] private Color burningColor = new Color(1f, 0.45f, 0.2f);

        private float[] born;
        private int cursor;
        private Transform cam;

        private void Awake()
        {
            born = new float[texts.Length];
            for (int i = 0; i < texts.Length; i++)
            {
                born[i] = -100f;
                if (texts[i] != null) texts[i].gameObject.SetActive(false);
            }
        }

        public void Show(Vector3 point, double damage, bool crit, bool burning)
        {
            if (texts == null || texts.Length == 0) return;
            if (cam == null && Camera.main != null) cam = Camera.main.transform;

            TextMeshPro t = texts[cursor];
            born[cursor] = Time.time;
            cursor = (cursor + 1) % texts.Length;
            if (t == null) return;

            t.gameObject.SetActive(true);
            t.text = crit ? "치명 " + BigNumber.Format(damage) : BigNumber.Format(damage);
            t.color = crit ? critColor : burning ? burningColor : normalColor;
            float dist = cam != null ? Vector3.Distance(cam.position, point) : 10f;
            t.fontSize = Mathf.Max(0.5f, dist * sizePerMeter) * (crit ? 1.5f : 1f);
            Vector3 offset = Random.insideUnitSphere * (0.05f * dist);
            t.transform.position = point + offset + (cam != null ? -cam.forward * 0.3f : Vector3.zero);
        }

        private void LateUpdate()
        {
            if (cam == null) return;
            for (int i = 0; i < texts.Length; i++)
            {
                TextMeshPro t = texts[i];
                if (t == null || !t.gameObject.activeSelf) continue;
                float age = Time.time - born[i];
                if (age >= lifetime)
                {
                    t.gameObject.SetActive(false);
                    continue;
                }
                t.transform.position += Vector3.up * (riseSpeed * Time.deltaTime);
                // 항상 카메라 쪽을 보게 (TMP 는 forward 가 보는 사람 반대쪽일 때 읽힌다)
                t.transform.rotation = Quaternion.LookRotation(t.transform.position - cam.position);
                Color c = t.color;
                c.a = 1f - age / lifetime;
                t.color = c;
            }
        }

#if UNITY_EDITOR
        public void EditorSetup(TextMeshPro[] pool) => texts = pool;
#endif
    }
}
