using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace IPLLegends.Presentation
{
    /// <summary>
    /// Adds a lightweight, touch-friendly BCR identity header to the four front-end
    /// scenes. Existing career, squad and match setup controls remain owned by
    /// FrontEndSceneController; this component is presentation-only.
    /// </summary>
    public static class FrontEndMobileChrome
    {
        private const string MainMenu = "IPLLegends_MainMenu";
        private const string FranchiseHub = "IPLLegends_FranchiseHub";
        private const string TeamSelection = "IPLLegends_TeamSelection";
        private const string MatchSetup = "IPLLegends_MatchSetup";
        private const string LogoResourceName = "BCRGroupLogo";
        private static bool subscribed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Initialize()
        {
            if (!subscribed)
            {
                SceneManager.sceneLoaded += HandleSceneLoaded;
                subscribed = true;
            }
            BuildFor(SceneManager.GetActiveScene());
        }

        private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            BuildFor(scene);
        }

        private static void BuildFor(Scene scene)
        {
            if (scene.name != MainMenu && scene.name != FranchiseHub &&
                scene.name != TeamSelection && scene.name != MatchSetup)
                return;

            var canvasObject = new GameObject("BCR Front-End Mobile Chrome",
                typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            var safeArea = CreateRect("Safe Area", canvasObject.transform);
            safeArea.gameObject.AddComponent<SafeAreaFitter>();
            safeArea.anchorMin = Vector2.zero;
            safeArea.anchorMax = Vector2.one;
            safeArea.offsetMin = Vector2.zero;
            safeArea.offsetMax = Vector2.zero;

            var header = CreateRect("BCR Header", safeArea);
            header.anchorMin = new Vector2(0f, 1f);
            header.anchorMax = new Vector2(1f, 1f);
            header.pivot = new Vector2(0.5f, 1f);
            header.sizeDelta = new Vector2(0f, FrontEndMobileChromePolicy.HeaderHeight);
            header.anchoredPosition = Vector2.zero;
            AddImage(header.gameObject, new Color(0.025f, 0.035f, 0.060f, 1f));

            var accent = CreateRect("Gold Accent", header);
            accent.anchorMin = new Vector2(0f, 0f);
            accent.anchorMax = new Vector2(1f, 0f);
            accent.pivot = new Vector2(0.5f, 0f);
            accent.sizeDelta = new Vector2(0f, 3f);
            accent.anchoredPosition = Vector2.zero;
            AddImage(accent.gameObject, new Color(0.88f, 0.66f, 0.25f, 1f));

            var logoRect = CreateRect("Official BCR Logo", header);
            logoRect.anchorMin = new Vector2(0f, 0.5f);
            logoRect.anchorMax = new Vector2(0f, 0.5f);
            logoRect.pivot = new Vector2(0f, 0.5f);
            logoRect.sizeDelta = new Vector2(104f, 104f);
            logoRect.anchoredPosition = new Vector2(16f, 0f);
            var logoImage = logoRect.gameObject.AddComponent<Image>();
            logoImage.preserveAspect = true;
            Texture2D texture = Resources.Load<Texture2D>(LogoResourceName);
            if (texture != null)
                logoImage.sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height),
                    new Vector2(0.5f, 0.5f), 100f);
            else
                logoImage.color = new Color(0.12f, 0.14f, 0.18f, 1f);

            var title = CreateText("BCR GROUP", header, 28, FontStyle.Bold,
                new Color(0.96f, 0.77f, 0.36f));
            title.anchorMin = new Vector2(0f, 0.56f);
            title.anchorMax = new Vector2(0.72f, 0.92f);
            title.offsetMin = new Vector2(132f, 0f);
            title.offsetMax = new Vector2(0f, 0f);

            var subtitle = CreateText("BCR STUDIOS  •  IPL LEGENDS  •  SINCE 2026", header,
                16, FontStyle.Normal, new Color(0.88f, 0.88f, 0.90f));
            subtitle.anchorMin = new Vector2(0f, 0.16f);
            subtitle.anchorMax = new Vector2(0.82f, 0.53f);
            subtitle.offsetMin = new Vector2(134f, 0f);
            subtitle.offsetMax = new Vector2(0f, 0f);

            var mode = CreateText("OFFLINE", header, 15, FontStyle.Bold,
                new Color(0.96f, 0.77f, 0.36f));
            mode.alignment = TextAnchor.MiddleRight;
            mode.anchorMin = new Vector2(0.78f, 0.34f);
            mode.anchorMax = new Vector2(0.97f, 0.70f);
            mode.offsetMin = Vector2.zero;
            mode.offsetMax = Vector2.zero;
        }

        private static RectTransform CreateRect(string name, Transform parent)
        {
            var item = new GameObject(name, typeof(RectTransform));
            item.transform.SetParent(parent, false);
            return item.GetComponent<RectTransform>();
        }

        private static Image AddImage(GameObject target, Color color)
        {
            var image = target.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static RectTransform CreateText(string value, Transform parent, int size,
            FontStyle style, Color color)
        {
            var rect = CreateRect(value, parent);
            var label = rect.gameObject.AddComponent<Text>();
            label.text = value;
            label.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            label.fontSize = size;
            label.fontStyle = style;
            label.color = color;
            label.alignment = TextAnchor.MiddleLeft;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            label.raycastTarget = false;
            return rect;
        }
    }

    public static class FrontEndMobileChromePolicy
    {
        public const float HeaderHeight = 128f;

        public static float CalculateHeaderHeight(float referenceHeight)
        {
            return Mathf.Clamp(referenceHeight * 0.067f, 88f, 132f);
        }
    }
}
