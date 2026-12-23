using System;
using System.Collections;
using UnityEngine;

namespace MemoryLobby
{
    /// <summary>
    /// 벽처럼 보이는 문. 열 수 있게 되면 플레이어가 E 로 밀어 올린다.
    /// 화면이 흔들리면서 벽이 위로 올라간다 (자동으로 열리지 않는다).
    /// 잠금 여부와 문구는 주인(WorkerRoom, EggClickerManager)이 정한다.
    /// </summary>
    public class RisingDoor : MonoBehaviour, IInteractable
    {
        [Header("움직임")]
        [Tooltip("위로 올라가는 거리 (m)")]
        [SerializeField, Range(0.5f, 10f)] private float riseHeight = 3.2f;
        [SerializeField, Range(0.3f, 6f)] private float riseSeconds = 2.6f;
        [Tooltip("올라가기 전에 덜컹거리는 시간")]
        [SerializeField, Range(0f, 2f)] private float rattleSeconds = 0.5f;
        [SerializeField, Range(0f, 0.2f)] private float shakeAmount = 0.05f;

        [Header("문구")]
        [SerializeField] private string openPrompt = "E - 벽을 밀어 올린다";

        private bool locked = true;
        private string lockedPrompt = "";
        private bool opened;
        private bool moving;
        private Vector3 closedPos;

        /// <summary>문이 다 열렸을 때</summary>
        public event Action Opened;

        public bool IsOpen => opened;
        public string Prompt => opened || moving ? "" : locked ? lockedPrompt : openPrompt;
        public bool CanInteract => !opened && !moving && !locked;

        private void Awake() => closedPos = transform.position;

        /// <summary>열 수 있는지와 잠겼을 때 보일 문구 (빈 문구면 아무것도 안 보인다)</summary>
        public void SetLocked(bool value, string prompt)
        {
            locked = value;
            lockedPrompt = prompt ?? "";
        }

        /// <summary>저장된 상태 복원: 연출 없이 바로 열린 위치로</summary>
        public void SetOpenImmediate()
        {
            opened = true;
            transform.position = closedPos + Vector3.up * riseHeight;
            gameObject.SetActive(false); // 다 올라간 벽은 보일 일이 없다
        }

        public void Interact(PlayerInteractor interactor)
        {
            if (!CanInteract) return;
            interactor.ForgetTarget();
            StartCoroutine(Rise());
        }

        private IEnumerator Rise()
        {
            moving = true;
            // 덜컹: 제자리에서 떨린다
            CameraShake.Shake(shakeAmount * 0.6f, rattleSeconds + 0.2f);
            float t = 0f;
            while (t < rattleSeconds)
            {
                t += Time.deltaTime;
                transform.position = closedPos + new Vector3(0f, Mathf.Abs(Mathf.Sin(t * 60f)) * 0.02f, 0f);
                yield return null;
            }

            // 올라간다: 처음엔 무겁게, 끝에서 멈춘다
            CameraShake.Shake(shakeAmount, riseSeconds);
            t = 0f;
            while (t < riseSeconds)
            {
                t += Time.deltaTime;
                float k = Mathf.SmoothStep(0f, 1f, t / riseSeconds);
                transform.position = closedPos + Vector3.up * (riseHeight * k);
                yield return null;
            }
            CameraShake.Shake(shakeAmount * 1.4f, 0.25f); // 끝에서 쿵
            opened = true;
            moving = false;
            Opened?.Invoke();
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.8f, 0.2f, 0.5f);
            Vector3 p = Application.isPlaying ? closedPos : transform.position;
            Gizmos.DrawLine(p, p + Vector3.up * riseHeight);
        }

#if UNITY_EDITOR
        public void EditorSetup(float height, string prompt)
        {
            riseHeight = height;
            openPrompt = prompt;
        }
#endif
    }
}
