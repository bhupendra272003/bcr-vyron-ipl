using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using IPLLegends.Persistence;

namespace IPLLegends.Presentation
{
    /// <summary>Touch-first Match Setup. The saved-career and match-bootstrap services remain authoritative.</summary>
    public static class FrontEndMatchSetupCanvas
    {
        private const string SceneName = FrontEndSceneCatalog.MatchSetup;
        private const string RootName = "IPL LEGENDS Native Match Setup";
        private static bool subscribed;
        private static Font font;
        private static CareerSaveService saves;
        private static CareerSave home;
        private static CareerSave opponent;
        private static readonly List<CareerSave> careers = new List<CareerSave>();
        private static int overs = 20;
        private static bool homeBatsFirst = true;
        private static string homeCareerId = "";
        private static Text status;
        private static Button startButton;

        private static readonly Color Navy = new Color(0.025f, 0.045f, 0.075f, 1f);
        private static readonly Color Gold = new Color(0.94f, 0.72f, 0.30f, 1f);
        private static readonly Color Ivory = new Color(0.94f, 0.94f, 0.92f, 1f);
        private static readonly Color Panel = new Color(0.075f, 0.095f, 0.14f, 1f);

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
            if (scene.name != SceneName || GameObject.Find(RootName) != null) return;

            FrontEndSceneController controller = Object.FindObjectOfType<FrontEndSceneController>();
            if (controller != null) controller.enabled = false;

            saves = new CareerSaveService();
            LoadCareersAndHome();
            font = Resources.GetBuiltinResource<Font>("Arial.ttf");

            if (Object.FindObjectOfType<EventSystem>() == null)
                new GameObject("IPL LEGENDS UI Event System", typeof(EventSystem), typeof(StandaloneInputModule));

            GameObject root = new GameObject(RootName, typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(FrontEndMatchSetupBackHandler));
            Canvas canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 225;
            CanvasScaler scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;
            Image background = root.AddComponent<Image>();
            background.color = Navy;
            Stretch(background.rectTransform);

            RectTransform safe = Rect("Safe Area", root.transform);
            safe.gameObject.AddComponent<SafeAreaFitter>();
            Stretch(safe);
            RectTransform screenRoot = CreateScreenRoot("MatchSetupCanvasRoot", "Match Setup Content", safe);

            RectTransform header = Rect("Match Setup Header", screenRoot);
            header.anchorMin = new Vector2(0f, 1f);
            header.anchorMax = new Vector2(1f, 1f);
            header.pivot = new Vector2(0.5f, 1f);
            header.sizeDelta = new Vector2(0f, 126f);
            header.gameObject.AddComponent<Image>().color = Panel;
            Text title = AddLabel(header, "MATCH SETUP", 30, Gold, 90f);
            title.rectTransform.anchorMin = new Vector2(0.08f, 0f);
            title.rectTransform.anchorMax = new Vector2(0.94f, 1f);
            title.rectTransform.offsetMin = Vector2.zero;
            title.rectTransform.offsetMax = Vector2.zero;

            RectTransform scrollRect = Rect("Match Setup Scroll View", screenRoot);
            scrollRect.anchorMin = Vector2.zero;
            scrollRect.anchorMax = Vector2.one;
            scrollRect.offsetMin = new Vector2(20f, 24f);
            scrollRect.offsetMax = new Vector2(-20f, -142f);
            ScrollRect scroll = scrollRect.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 42f;

            RectTransform viewport = Rect("Viewport", scrollRect);
            Stretch(viewport);
            viewport.gameObject.AddComponent<RectMask2D>();
            RectTransform content = Rect("Content", viewport);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            VerticalLayoutGroup layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(12, 12, 14, 20);
            layout.spacing = 12f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            ContentSizeFitter fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.content = content;
            scroll.viewport = viewport;

            AddLabel(content, "HOME FRANCHISE", 18, Gold, 42f);
            AddLabel(content, home == null ? "No valid saved career selected" :
                home.franchise.branding.franchiseName + "  •  " + home.careerName, 22, Ivory, 64f);
            AddLabel(content, "INNINGS FORMAT", 18, Gold, 42f);
            RectTransform formatRow = Rect("Format Buttons", content);
            formatRow.gameObject.AddComponent<LayoutElement>().preferredHeight = 64f;
            HorizontalLayoutGroup formatLayout = formatRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            formatLayout.spacing = 10f;
            formatLayout.childControlWidth = true;
            formatLayout.childForceExpandWidth = true;
            formatLayout.childControlHeight = true;
            AddFormatButton(formatRow, 5);
            AddFormatButton(formatRow, 10);
            AddFormatButton(formatRow, 20);
            AddLabel(content, "Bowling quota: 5 overs = 1 • 10 overs = 2 • 20 overs = 4 per bowler.", 15, Ivory, 54f);

            AddLabel(content, "TOSS / BATTING ORDER", 18, Gold, 42f);
            AddButton(content, "HOME TEAM BATS FIRST", false, () => { homeBatsFirst = true; RefreshStatus(); });
            AddButton(content, "OPPONENT BATS FIRST", false, () => { homeBatsFirst = false; RefreshStatus(); });

            AddLabel(content, "SELECT LOCAL OPPONENT", 18, Gold, 48f);
            int eligible = 0;
            foreach (CareerSave candidate in careers)
            {
                if (!FrontEndMatchSetupPolicy.IsEligibleOpponent(home, candidate)) continue;
                eligible++;
                CareerSave captured = candidate;
                AddButton(content, captured.franchise.branding.franchiseName + "  •  " + captured.careerName,
                    false, () => { opponent = captured; RefreshStatus(); });
            }
            if (eligible == 0)
                AddLabel(content, "No other saved franchise has a valid persisted Playing XI. Create another local franchise and complete its Team Selection first.",
                    16, Ivory, 100f);

            AddLabel(content, "MATCH VALIDATION", 18, Gold, 42f);
            status = AddLabel(content, "", 16, Ivory, 112f);
            startButton = AddButton(content, "VALIDATE TEAMS & START OFFLINE MATCH", true, StartMatch);
            AddButton(content, "BACK TO TEAM SELECTION", false,
                () => SceneNavigator.Load(FrontEndSceneCatalog.TeamSelection));
            RefreshStatus();
        }

        private static void LoadCareersAndHome()
        {
            careers.Clear();
            try { careers.AddRange(saves.ListCareers()); }
            catch (System.Exception ex) { Debug.LogError("Could not load local careers: " + ex.Message); }

            string selectedId = FrontEndSceneController.SelectedCareerId;
            string previousOpponentId = opponent == null ? "" : opponent.careerId;
            if (FrontEndMatchSetupPolicy.ShouldResetOpponentSelection(homeCareerId, selectedId))
                previousOpponentId = "";
            homeCareerId = selectedId ?? "";
            home = string.IsNullOrWhiteSpace(homeCareerId) ? null : saves.LoadCareer(homeCareerId);
            if (home != null && (home.franchise == null || home.franchise.branding == null))
                home = null;
            opponent = string.IsNullOrWhiteSpace(previousOpponentId)
                ? null : careers.Find(c => c != null && c.careerId == previousOpponentId);
            if (!FrontEndMatchSetupPolicy.IsEligibleOpponent(home, opponent))
                opponent = null;
        }

        private static void AddFormatButton(Transform parent, int value)
        {
            AddButton(parent, value + " OVERS", false, () =>
            {
                if (!FrontEndMatchSetupCanvasPolicy.IsSupportedOvers(value)) return;
                overs = value;
                RefreshStatus();
            });
        }

        private static void StartMatch()
        {
            if (home == null || opponent == null)
            {
                SetStatus("Choose a valid home franchise and a different local opponent.");
                return;
            }
            // Re-read both records immediately before bootstrap so the match cannot use stale
            // in-memory squads or a Playing XI that was changed after this screen was opened.
            home = saves.LoadCareer(homeCareerId);
            opponent = opponent == null ? null : saves.LoadCareer(opponent.careerId);
            if (!FrontEndMatchSetupPolicy.IsEligibleOpponent(home, opponent))
            {
                SetStatus("The selected opponent is no longer eligible. Choose a saved franchise with a current valid Playing XI.");
                RefreshStatus();
                return;
            }
            MatchBootstrapResult result = MatchBootstrapService.Create(home, opponent, overs, homeBatsFirst);
            if (!result.IsValid)
            {
                SetStatus(string.Join("  ", result.Errors));
                RefreshStatus();
                return;
            }
            MatchBootstrapContext.Set(result.Data);
            SceneNavigator.Load(FrontEndSceneCatalog.MatchBlockout);
        }

        private static void RefreshStatus()
        {
            MatchBootstrapResult preview = home == null || opponent == null || !FrontEndMatchSetupCanvasPolicy.IsSupportedOvers(overs)
                ? null : MatchBootstrapService.Create(home, opponent, overs, homeBatsFirst);
            bool valid = preview != null && preview.IsValid;
            if (status != null)
            {
                if (home == null) status.text = "HOME CAREER NOT READY. Return to Team Selection and save a valid Playing XI.";
                else if (opponent == null) status.text = "Select another saved franchise with a valid 11-player Playing XI.";
                else if (!valid) status.text = string.Join("  ", preview.Errors);
                else status.text = "READY • " + preview.Data.firstBattingTeamName + " bats first • " +
                    preview.Data.oversPerInnings + " overs • 22 saved player records resolved locally.";
            }
            if (startButton != null)
                startButton.interactable = FrontEndMatchSetupCanvasPolicy.CanStartMatch(home != null, opponent != null, valid);
        }

        private static void SetStatus(string value) { if (status != null) status.text = value; }

        private static RectTransform CreateScreenRoot(string resourceKey, string instanceName, Transform parent)
        {
            GameObject template = Resources.Load<GameObject>(resourceKey);
            if (template == null) return Rect(instanceName, parent);
            GameObject instance = Object.Instantiate(template, parent, false);
            instance.name = instanceName;
            RectTransform rect = instance.GetComponent<RectTransform>();
            if (rect == null)
            {
                Object.Destroy(instance);
                return Rect(instanceName, parent);
            }
            Stretch(rect);
            return rect;
        }

        private static RectTransform Rect(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go.GetComponent<RectTransform>();
        }

        private static Text AddLabel(Transform parent, string value, int size, Color color, float height)
        {
            RectTransform rect = Rect(value + " Label", parent);
            rect.gameObject.AddComponent<LayoutElement>().preferredHeight = height;
            Text text = rect.gameObject.AddComponent<Text>();
            text.font = font;
            text.text = value;
            text.fontSize = size;
            text.color = color;
            text.alignment = TextAnchor.MiddleLeft;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            return text;
        }

        private static Button AddButton(Transform parent, string value, bool primary, UnityEngine.Events.UnityAction action)
        {
            RectTransform rect = Rect(value + " Button", parent);
            rect.gameObject.AddComponent<LayoutElement>().preferredHeight = 64f;
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = primary ? new Color(0.42f, 0.29f, 0.09f, 1f) : Panel;
            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(action);
            Text label = rect.gameObject.AddComponent<Text>();
            label.font = font;
            label.text = value;
            label.fontSize = 18;
            label.fontStyle = FontStyle.Bold;
            label.color = primary ? Color.white : Gold;
            label.alignment = TextAnchor.MiddleCenter;
            label.raycastTarget = false;
            return button;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }

    public static class FrontEndMatchSetupCanvasPolicy
    {
        public static bool IsSupportedOvers(int value) { return value == 5 || value == 10 || value == 20; }

        public static bool CanStartMatch(bool hasHomeCareer, bool hasOpponent, bool bootstrapIsValid)
        {
            return hasHomeCareer && hasOpponent && bootstrapIsValid;
        }
    }

}
