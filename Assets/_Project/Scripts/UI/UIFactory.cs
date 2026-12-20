using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace MemoryLobby
{
    /// <summary>
    /// UI 오브젝트를 코드로 만드는 도우미. 에디터 씬 생성 도구에서 사용한다.
    /// 기준 해상도 1920 x 1080, Canvas Scaler Match 0.5.
    /// </summary>
    public static class UIFactory
    {
        public static readonly Color PanelDark = new Color(0.06f, 0.06f, 0.08f, 0.92f);
        public static readonly Color Paper = new Color(0.96f, 0.95f, 0.91f, 1f);
        public static readonly Color ButtonColor = new Color(0.2f, 0.2f, 0.24f, 1f);

        public static Canvas CreateCanvas(string name, int sortingOrder)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            return canvas;
        }

        public static EventSystem CreateEventSystem()
        {
            var go = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            go.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
            return go.GetComponent<EventSystem>();
        }

        /// <summary>앵커와 크기 지정. anchor 는 0~1, pos 는 앵커 기준 위치</summary>
        public static RectTransform Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        /// <summary>부모를 꽉 채우기</summary>
        public static RectTransform Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return rt;
        }

        public static Image CreatePanel(Transform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.color = color;
            return img;
        }

        public static TextMeshProUGUI CreateText(Transform parent, string name, TMP_FontAsset font, float size,
            TextAlignmentOptions align, Color color, string text = "")
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<TextMeshProUGUI>();
            if (font != null) t.font = font;
            t.fontSize = size;
            t.alignment = align;
            t.color = color;
            t.text = text;
            t.raycastTarget = false;
            return t;
        }

        public static Button CreateButton(Transform parent, string name, string label, TMP_FontAsset font, Vector2 size)
        {
            Image img = CreatePanel(parent, name, ButtonColor);
            ((RectTransform)img.transform).sizeDelta = size;
            var button = img.gameObject.AddComponent<Button>();
            button.targetGraphic = img;
            var colors = button.colors;
            colors.highlightedColor = new Color(0.35f, 0.35f, 0.42f, 1f);
            colors.pressedColor = new Color(0.15f, 0.15f, 0.18f, 1f);
            button.colors = colors;
            TextMeshProUGUI t = CreateText(img.transform, "Label", font, 30, TextAlignmentOptions.Center, Color.white, label);
            Stretch(t.rectTransform);
            return button;
        }

        private static CanvasGroup AddGroup(GameObject go)
        {
            var g = go.AddComponent<CanvasGroup>();
            g.alpha = 0f;
            g.blocksRaycasts = false;
            g.interactable = false;
            return g;
        }

        /// <summary>
        /// 게임 HUD 전체를 만든다. allowPause = Esc 메뉴 사용, showLobbyButton = 일시정지에 로비 버튼 표시
        /// </summary>
        public static GameHUD BuildHUD(TMP_FontAsset font, bool allowPause, bool showLobbyButton)
        {
            Canvas canvas = CreateCanvas("HUD", 10);
            Transform root = canvas.transform;
            var hud = canvas.gameObject.AddComponent<GameHUD>();

            // 조준점
            Image dot = CreatePanel(root, "Crosshair", new Color(1f, 1f, 1f, 0.8f));
            dot.raycastTarget = false;
            Place(dot.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(6f, 6f));

            // 상호작용 안내 (화면 중앙 아래)
            TextMeshProUGUI prompt = CreateText(root, "Prompt", font, 30, TextAlignmentOptions.Center, Color.white);
            Place(prompt.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 220f), new Vector2(1200f, 60f));

            // 기억 조각 수 (좌상단)
            TextMeshProUGUI fragments = CreateText(root, "Fragments", font, 26, TextAlignmentOptions.TopLeft, Color.white);
            Place(fragments.rectTransform, new Vector2(0f, 1f), new Vector2(40f, -30f), new Vector2(700f, 40f));

            // 던전 상태 (좌상단 아래)
            TextMeshProUGUI status = CreateText(root, "Status", font, 22, TextAlignmentOptions.TopLeft, new Color(0.85f, 0.85f, 0.85f));
            Place(status.rectTransform, new Vector2(0f, 1f), new Vector2(40f, -72f), new Vector2(900f, 90f));

            // 알림 (상단 중앙)
            Image toastBg = CreatePanel(root, "Toast", new Color(0f, 0f, 0f, 0.6f));
            toastBg.raycastTarget = false;
            Place(toastBg.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -110f), new Vector2(1100f, 80f));
            CanvasGroup toastGroup = AddGroup(toastBg.gameObject);
            TextMeshProUGUI toast = CreateText(toastBg.transform, "Text", font, 28, TextAlignmentOptions.Center, Color.white);
            Stretch(toast.rectTransform);

            // 자막 (하단)
            Image subBg = CreatePanel(root, "Subtitle", new Color(0f, 0f, 0f, 0.45f));
            subBg.raycastTarget = false;
            Place(subBg.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 80f), new Vector2(1400f, 90f));
            CanvasGroup subGroup = AddGroup(subBg.gameObject);
            TextMeshProUGUI subtitle = CreateText(subBg.transform, "Text", font, 32, TextAlignmentOptions.Center, Color.white);
            Stretch(subtitle.rectTransform);

            // 회상 (전체 화면)
            Image flashBg = CreatePanel(root, "Flashback", new Color(0f, 0f, 0f, 0.75f));
            flashBg.raycastTarget = false;
            Stretch(flashBg.rectTransform);
            CanvasGroup flashGroup = AddGroup(flashBg.gameObject);
            TextMeshProUGUI flash = CreateText(flashBg.transform, "Text", font, 40, TextAlignmentOptions.Center, Color.white);
            Place(flash.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1400f, 400f));

            // 기록지
            Image recordBg = CreatePanel(root, "RecordSheet", Paper);
            Place(recordBg.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(920f, 940f));
            TextMeshProUGUI recordText = CreateText(recordBg.transform, "Text", font, 26, TextAlignmentOptions.TopLeft, new Color(0.12f, 0.12f, 0.14f));
            Stretch(recordText.rectTransform);
            recordText.rectTransform.offsetMin = new Vector2(50f, 110f);
            recordText.rectTransform.offsetMax = new Vector2(-50f, -50f);
            Button recordClose = CreateButton(recordBg.transform, "CloseButton", "닫기 (E)", font, new Vector2(240f, 64f));
            Place((RectTransform)recordClose.transform, new Vector2(0.5f, 0f), new Vector2(0f, 30f), new Vector2(240f, 64f));

            // 확인 창
            Image confirmBg = CreatePanel(root, "Confirm", PanelDark);
            Place(confirmBg.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1000f, 420f));
            TextMeshProUGUI confirmText = CreateText(confirmBg.transform, "Text", font, 30, TextAlignmentOptions.Center, Color.white);
            Stretch(confirmText.rectTransform);
            confirmText.rectTransform.offsetMin = new Vector2(40f, 120f);
            confirmText.rectTransform.offsetMax = new Vector2(-40f, -30f);
            Button yes = CreateButton(confirmBg.transform, "YesButton", "예", font, new Vector2(240f, 70f));
            Place((RectTransform)yes.transform, new Vector2(0.5f, 0f), new Vector2(-150f, 35f), new Vector2(240f, 70f));
            Button no = CreateButton(confirmBg.transform, "NoButton", "아니오", font, new Vector2(240f, 70f));
            Place((RectTransform)no.transform, new Vector2(0.5f, 0f), new Vector2(150f, 35f), new Vector2(240f, 70f));

            // 일시정지
            Image pauseBg = CreatePanel(root, "Pause", new Color(0f, 0f, 0f, 0.7f));
            Stretch(pauseBg.rectTransform);
            TextMeshProUGUI pauseTitle = CreateText(pauseBg.transform, "Title", font, 56, TextAlignmentOptions.Center, Color.white, "일시정지");
            Place(pauseTitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 220f), new Vector2(800f, 100f));
            Button resume = CreateButton(pauseBg.transform, "ResumeButton", "계속하기", font, new Vector2(420f, 80f));
            Place((RectTransform)resume.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, 60f), new Vector2(420f, 80f));
            Button lobby = null;
            if (showLobbyButton)
            {
                lobby = CreateButton(pauseBg.transform, "LobbyButton", "로비로 돌아가기", font, new Vector2(420f, 80f));
                Place((RectTransform)lobby.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, -50f), new Vector2(420f, 80f));
            }
            Button title = CreateButton(pauseBg.transform, "TitleButton", "타이틀로", font, new Vector2(420f, 80f));
            Place((RectTransform)title.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, -160f), new Vector2(420f, 80f));

            hud.Bind(prompt, fragments, status, toastGroup, toast, subGroup, subtitle, flashGroup, flash,
                recordBg.gameObject, recordText, recordClose,
                confirmBg.gameObject, confirmText, yes, no,
                pauseBg.gameObject, resume, lobby, title, allowPause);

            recordBg.gameObject.SetActive(false);
            confirmBg.gameObject.SetActive(false);
            pauseBg.gameObject.SetActive(false);
            return hud;
        }
    }
}
