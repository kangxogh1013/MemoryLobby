using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MemoryLobby
{
    /// <summary>씬 이름 상수와 페이드 전환</summary>
    public static class SceneLoader
    {
        public const string Title = "Title";
        public const string Lobby = "Lobby";
        public const string Ending = "Ending";

        public static void Load(string sceneName) => FadeScreen.Get().LoadScene(sceneName);
    }

    /// <summary>
    /// 씬 전환용 검은 화면. 처음 쓸 때 자동으로 만들어지고 씬이 바뀌어도 유지된다.
    /// </summary>
    public class FadeScreen : MonoBehaviour
    {
        private static FadeScreen instance;

        private CanvasGroup group;
        private bool busy;

        [SerializeField, Range(0.1f, 2f)] private float fadeOutTime = 0.35f;
        [SerializeField, Range(0.1f, 2f)] private float fadeInTime = 0.45f;

        public static FadeScreen Get()
        {
            if (instance == null)
            {
                var go = new GameObject("FadeScreen");
                DontDestroyOnLoad(go);
                instance = go.AddComponent<FadeScreen>();
                instance.Build();
            }
            return instance;
        }

        private void Build()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000;
            group = gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;

            var black = new GameObject("Black", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            black.transform.SetParent(transform, false);
            var rt = (RectTransform)black.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            black.GetComponent<Image>().color = Color.black;
        }

        public void LoadScene(string sceneName)
        {
            if (busy) return;
            StartCoroutine(LoadRoutine(sceneName));
        }

        private IEnumerator LoadRoutine(string sceneName)
        {
            busy = true;
            group.blocksRaycasts = true;
            yield return Fade(0f, 1f, fadeOutTime);

            Time.timeScale = 1f;
            AsyncOperation op = SceneManager.LoadSceneAsync(sceneName);
            if (op == null)
            {
                Debug.LogError($"[SceneLoader] 씬을 찾을 수 없습니다: {sceneName}. Build Settings 에 등록됐는지 확인하세요.");
                yield return Fade(1f, 0f, fadeInTime);
                busy = false;
                group.blocksRaycasts = false;
                yield break;
            }
            while (!op.isDone) yield return null;

            GameInput.ResetBlocks();
            yield return Fade(1f, 0f, fadeInTime);
            group.blocksRaycasts = false;
            busy = false;
        }

        private IEnumerator Fade(float from, float to, float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                group.alpha = Mathf.Lerp(from, to, elapsed / duration);
                yield return null;
            }
            group.alpha = to;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => instance = null;
    }
}
