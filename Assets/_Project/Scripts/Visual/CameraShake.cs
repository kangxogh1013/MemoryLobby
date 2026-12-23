using UnityEngine;

namespace MemoryLobby
{
    /// <summary>
    /// 카메라 흔들림. 카메라 피벗 아래의 자식(ShakeRoot)을 흔들어서 시점 회전과 섞이지 않게 한다.
    /// 어디서든 CameraShake.Shake(세기, 시간) 으로 부른다.
    /// </summary>
    public class CameraShake : MonoBehaviour
    {
        private static CameraShake instance;

        private Vector3 basePos;
        private float amplitude;
        private float duration;
        private float timer;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => instance = null;

        private void Awake()
        {
            instance = this;
            basePos = transform.localPosition;
        }

        private void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        /// <summary>amp: 최대 흔들림 (m), seconds: 지속 시간. 더 센 흔들림이 우선한다.</summary>
        public static void Shake(float amp, float seconds)
        {
            if (instance == null) return;
            if (instance.timer > 0f && amp < instance.amplitude * (instance.timer / instance.duration)) return;
            instance.amplitude = amp;
            instance.duration = Mathf.Max(0.01f, seconds);
            instance.timer = instance.duration;
        }

        private void LateUpdate()
        {
            if (timer <= 0f)
            {
                transform.localPosition = basePos;
                return;
            }
            timer -= Time.deltaTime;
            float k = Mathf.Clamp01(timer / duration);
            float a = amplitude * k * k;
            // Perlin 노이즈로 부드럽게 (Random 보다 덜 어지럽다)
            float t = Time.time * 28f;
            var offset = new Vector3(Mathf.PerlinNoise(t, 0f) - 0.5f, Mathf.PerlinNoise(0f, t) - 0.5f, 0f) * (2f * a);
            transform.localPosition = basePos + offset;
        }
    }
}
