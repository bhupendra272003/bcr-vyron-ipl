using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using IPLLegends.Persistence;

namespace IPLLegends.Presentation
{
    /// <summary>Native, touch-first Main Menu. Career state remains owned by CareerSaveService.</summary>
    public static class FrontEndMainMenuCanvas
    {
        private const string MainMenuScene = FrontEndSceneCatalog.MainMenu;
        private static bool subscribed;
        private static Font font;
        private static readonly Color Navy = new Color(0.025f, 0.045f, 0.075f, 1f);
        private static readonly Color Gold = new Color(0.94f, 0.72f, 0.30f, 1f);
        private static readonly Color Ivory = new Color(0.94f, 0.94f, 0.92f, 1f);
        private static readonly Color Muted = new Color(0.68f, 0.72f, 0.78f, 1f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Initialize()
        {
            if (!subscribed)
            {
                SceneManager.sceneLoaded += OnSceneLoaded;
                subscribed = true;
            }
            Build(SceneManager.GetActiveScene());
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) { Build(scene); }

        private static void Build(Scene scene)
        {
            FrontEndSceneController controller = Object.FindObjectOfType<FrontEndSceneController>();
            if (controller != null && scene.name == MainMenuScene) controller.enabled = false;
            if (scene.name != MainMenuScene ||
                GameObject.Find("IPL LEGENDS Native Main Menu") != null) return;

            font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            if (Object.FindObjectOfType<EventSystem>() == null)
                new GameObject("IPL LEGENDS UI Event System", typeof(EventSystem), typeof(StandaloneInputModule));

            GameObject root = new GameObject("IPL LEGENDS Native Main Menu",
                typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 210;
            CanvasScaler scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            Image background = root.AddComponent<Image>();
            background.color = Navy;
            background.raycastTarget = false;
            RectTransform backgroundRect = background.rectTransform;
            Stretch(backgroundRect);

            RectTransform safe = Rect("Safe Content", root.transform);
            safe.gameObject.AddComponent<SafeAreaFitter>();
            Stretch(safe);

            RectTransform content = CreateMainMenuContent(safe);
            content.anchorMin = new Vector2(0.08f, 0.12f);
            content.anchorMax = new Vector2(0.92f, 0.88f);
            content.offsetMin = Vector2.zero;
            content.offsetMax = Vector2.zero;
            VerticalLayoutGroup layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(12, 12, 20, 20);
            layout.spacing = 18f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            Texture2D logoTexture = Resources.Load<Texture2D>("BCRGroupLogo");
            if (logoTexture != null)
            {
                RectTransform logoRect = Rect("Official BCR Group Crest", content);
                logoRect.gameObject.AddComponent<LayoutElement>().preferredHeight = 260f;
                Image logo = logoRect.gameObject.AddComponent<Image>();
                logo.preserveAspect = true;
                logo.sprite = Sprite.Create(logoTexture,
                    new Rect(0f, 0f, logoTexture.width, logoTexture.height),
                    new Vector2(0.5f, 0.5f), 100f);
                logo.raycastTarget = false;
            }

            AddLabel(content, "IPL LEGENDS", 48, Gold, FontStyle.Bold, 76f, TextAnchor.MiddleCenter);
            AddLabel(content, "YOUR FRANCHISE. YOUR LEGACY.", 23, Ivory, FontStyle.Bold, 48f, TextAnchor.MiddleCenter);
            AddLabel(content, "OFFLINE CRICKET FRANCHISE SIMULATOR\nBCR GROUP  •  SINCE 2026",
                17, Muted, FontStyle.Normal, 74f, TextAnchor.MiddleCenter);

            AddButton(content, "CONTINUE CAREER", true, () =>
            {
                var savedCareers = new CareerSaveService().ListCareers();
                string careerId = FrontEndMainMenuPolicy.GetFirstSavedCareerId(savedCareers);
                if (!string.IsNullOrEmpty(careerId))
                {
                    FrontEndSceneController.SelectCareerAndOpenTeams(careerId);
                    return;
                }
                SceneNavigator.Load(FrontEndSceneCatalog.FranchiseHub);
            });
            AddButton(content, "NEW FRANCHISE", false,
                () => SceneNavigator.Load(FrontEndSceneCatalog.FranchiseHub));
            AddLabel(content, "ALL CAREERS ARE SAVED LOCALLY ON THIS DEVICE",
                13, Muted, FontStyle.Normal, 38f, TextAnchor.MiddleCenter);
        }

        private static void AddLabel(Transform parent, string value, int size, Color color,
            FontStyle style, float height, TextAnchor alignment)
        {
            RectTransform rect = Rect(value + " Label", parent);
            Text text = rect.gameObject.AddComponent<Text>();
            text.font = font;
            text.text = value;
            text.fontSize = size;
            text.color = color;
            text.fontStyle = style;
            text.alignment = alignment;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.raycastTarget = false;
            rect.gameObject.AddComponent<LayoutElement>().preferredHeight = height;
        }

        private static void AddButton(Transform parent, string value, bool primary, UnityEngine.Events.UnityAction action)
        {
            RectTransform rect = Rect(value + " Button", parent);
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = primary ? new Color(0.42f, 0.29f, 0.09f, 1f) : new Color(0.10f, 0.14f, 0.20f, 1f);
            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(action);
            Text label = rect.gameObject.AddComponent<Text>();
            label.font = font;
            label.text = value;
            label.fontSize = 24;
            label.fontStyle = FontStyle.Bold;
            label.color = primary ? Color.white : Gold;
            label.alignment = TextAnchor.MiddleCenter;
            label.raycastTarget = false;
            rect.gameObject.AddComponent<LayoutElement>().preferredHeight = primary ? 78f : 70f;
        }

        private static RectTransform CreateMainMenuContent(Transform parent)
        {
            GameObject template = Resources.Load<GameObject>("MainMenuCanvasRoot");
            if (template == null)
                return Rect("Main Menu Content", parent);

            GameObject instance = Object.Instantiate(template, parent, false);
            instance.name = "Main Menu Content";
            RectTransform rect = instance.GetComponent<RectTransform>();
            if (rect == null)
            {
                Object.Destroy(instance);
                return Rect("Main Menu Content", parent);
            }
            return rect;
        }

        private static RectTransform Rect(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go.GetComponent<RectTransform>();
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }

    /// <summary>Pure saved-career routing policy for the native Main Menu.</summary>
    public static class FrontEndMainMenuPolicy
    {
        public static string GetContinueCareerTarget(int savedCareerCount)
        {
            return FrontEndSceneCatalog.GetContinueCareerTarget(savedCareerCount > 0);
        }

        /// <summary>Returns the first usable persisted career ID, skipping malformed entries.</summary>
        public static string GetFirstSavedCareerId(IList<CareerSave> careers)
        {
            if (careers == null) return null;
            for (int i = 0; i < careers.Count; i++)
            {
                CareerSave career = careers[i];
                if (career != null && !string.IsNullOrWhiteSpace(career.careerId))
                    return career.careerId;
            }
            return null;
        }
    }
}
