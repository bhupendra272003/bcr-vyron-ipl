using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using IPLLegends.Application;
using IPLLegends.Core;
using IPLLegends.Franchise;
using IPLLegends.Persistence;
using IPLLegends.Players;

namespace IPLLegends.Presentation
{
    /// <summary>
    /// Native uGUI franchise hub. It uses the same CareerSaveService and
    /// FranchiseService as the existing career flow; no sample careers are created.
    /// </summary>
    public static class FranchiseHubCanvas
    {
        private const string HubScene = "IPLLegends_FranchiseHub";
        private const string MainMenuScene = "IPLLegends_MainMenu";
        private static bool subscribed;
        private static Font font;
        private static readonly Color Navy = new Color(0.035f, 0.055f, 0.09f, 1f);
        private static readonly Color Panel = new Color(0.075f, 0.095f, 0.14f, 1f);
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
            var controller = UnityEngine.Object.FindObjectOfType<FrontEndSceneController>();
            if (controller != null) controller.enabled = scene.name != HubScene;
            if (scene.name != HubScene) return;
            if (GameObject.Find("IPL LEGENDS Native Franchise Hub") != null) return;

            font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            if (UnityEngine.Object.FindObjectOfType<EventSystem>() == null)
            {
                new GameObject("IPL LEGENDS UI Event System",
                    typeof(EventSystem), typeof(StandaloneInputModule));
            }
            var root = new GameObject("IPL LEGENDS Native Franchise Hub",
                typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 200;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            var background = Image(root, "Background", Navy);
            Stretch(background.rectTransform);
            var safe = Rect("Safe Content", root.transform);
            safe.gameObject.AddComponent<SafeAreaFitter>();
            Stretch(safe);

            var header = Rect("Hub Header", safe);
            header.anchorMin = new Vector2(0f, 1f);
            header.anchorMax = new Vector2(1f, 1f);
            header.pivot = new Vector2(0.5f, 1f);
            header.sizeDelta = new Vector2(0f, 128f);
            Image(header.gameObject, "Header Background", Panel);

            var logoRect = Rect("Official BCR Group Logo", header);
            logoRect.anchorMin = new Vector2(0f, 0.5f);
            logoRect.anchorMax = new Vector2(0f, 0.5f);
            logoRect.pivot = new Vector2(0f, 0.5f);
            logoRect.sizeDelta = new Vector2(104f, 104f);
            logoRect.anchoredPosition = new Vector2(18f, 0f);
            var logo = logoRect.gameObject.AddComponent<Image>();
            logo.preserveAspect = true;
            Texture2D logoTexture = Resources.Load<Texture2D>("BCRGroupLogo");
            if (logoTexture != null)
                logo.sprite = Sprite.Create(logoTexture,
                    new Rect(0f, 0f, logoTexture.width, logoTexture.height),
                    new Vector2(0.5f, 0.5f), 100f);
            else
                logo.color = new Color(0.16f, 0.18f, 0.22f, 1f);

            var title = Label(Rect("Hub Title", header), "FRANCHISE HUB", 30, Gold, FontStyle.Bold);
            title.rectTransform.anchorMin = new Vector2(0f, 0.53f);
            title.rectTransform.anchorMax = new Vector2(1f, 0.95f);
            title.rectTransform.offsetMin = new Vector2(138f, 0f);
            title.rectTransform.offsetMax = new Vector2(-18f, 0f);
            title.alignment = TextAnchor.MiddleLeft;
            var subtitle = Label(Rect("Hub Subtitle", header),
                "BCR GROUP  •  BCR STUDIOS  •  IPL LEGENDS", 15, Muted, FontStyle.Normal);
            subtitle.rectTransform.anchorMin = new Vector2(0f, 0.12f);
            subtitle.rectTransform.anchorMax = new Vector2(1f, 0.52f);
            subtitle.rectTransform.offsetMin = new Vector2(140f, 0f);
            subtitle.rectTransform.offsetMax = new Vector2(-18f, 0f);
            subtitle.alignment = TextAnchor.MiddleLeft;

            var scrollRect = Rect("Hub Scroll View", safe);
            scrollRect.anchorMin = Vector2.zero;
            scrollRect.anchorMax = Vector2.one;
            scrollRect.offsetMin = new Vector2(24f, 20f);
            scrollRect.offsetMax = new Vector2(-24f, -140f);
            var viewport = Rect("Viewport", scrollRect);
            Stretch(viewport);
            viewport.gameObject.AddComponent<RectMask2D>();
            var content = Rect("Content", viewport);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(8, 8, 12, 24);
            layout.spacing = 14f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = scrollRect.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 35f;

            BuildCreateForm(content);
            BuildSavedCareers(content);

            var footer = Rect("Hub Footer", safe);
            footer.anchorMin = new Vector2(0f, 0f);
            footer.anchorMax = new Vector2(1f, 0f);
            footer.pivot = new Vector2(0.5f, 0f);
            footer.sizeDelta = new Vector2(0f, 76f);
            var back = Button(footer, "MAIN MENU", false);
            back.onClick.AddListener(() => SceneNavigator.Load(MainMenuScene));
            back.GetComponent<RectTransform>().anchorMin = new Vector2(0.08f, 0.12f);
            back.GetComponent<RectTransform>().anchorMax = new Vector2(0.92f, 0.88f);
            back.GetComponent<RectTransform>().offsetMin = Vector2.zero;
            back.GetComponent<RectTransform>().offsetMax = Vector2.zero;
        }

        private static void BuildCreateForm(Transform parent)
        {
            var card = Rect("Create Franchise Card", parent);
            Image(card.gameObject, "Card Background", Panel);
            var vertical = card.gameObject.AddComponent<VerticalLayoutGroup>();
            vertical.padding = new RectOffset(22, 22, 20, 22);
            vertical.spacing = 10f;
            vertical.childControlWidth = true;
            vertical.childControlHeight = true;
            vertical.childForceExpandWidth = true;
            vertical.childForceExpandHeight = false;
            var size = card.gameObject.AddComponent<LayoutElement>();
            size.minHeight = 670f;
            size.preferredHeight = 670f;

            AddLabel(card, "CREATE YOUR FRANCHISE", 26, Gold, FontStyle.Bold, 44f);
            AddLabel(card, "All details are saved locally on this device.", 17, Muted, FontStyle.Normal, 32f);
            var career = AddInput(card, "Career name", "");
            var franchise = AddInput(card, "Franchise name", "");
            var shortName = AddInput(card, "Short name (up to 5 characters)", "");
            var city = AddInput(card, "City", "");
            var groundId = AddInput(card, "Home ground ID", "");
            var groundName = AddInput(card, "Home ground name", "");
            var status = AddLabel(card, "", 16, Gold, FontStyle.Normal, 54f);
            var create = Button(card, "CREATE & SAVE FRANCHISE", true);
            create.onClick.AddListener(() =>
            {
                try
                {
                    if (string.IsNullOrWhiteSpace(career.text) ||
                        string.IsNullOrWhiteSpace(franchise.text) ||
                        string.IsNullOrWhiteSpace(shortName.text) ||
                        string.IsNullOrWhiteSpace(city.text) ||
                        string.IsNullOrWhiteSpace(groundId.text) ||
                        string.IsNullOrWhiteSpace(groundName.text))
                    {
                        status.text = "Complete every franchise and home-ground field before saving.";
                        return;
                    }

                    var branding = new FranchiseBranding
                    {
                        franchiseName = franchise.text.Trim(),
                        shortName = shortName.text.Trim().ToUpperInvariant(),
                        city = city.text.Trim(),
                        homeGroundId = groundId.text.Trim(),
                        homeGroundName = groundName.text.Trim(),
                        homeGroundCity = city.text.Trim()
                    };
                    var record = FranchiseService.CreateFranchise(branding,
                        1000000000L, 800000000L, 100000000L, FranchiseAcquisitionType.Created);
                    var save = new CareerSaveService().CreateCareer(
                        career.text, GameMode.FranchiseAuction, "IPL-2026", record);
                    FrontEndSceneController.SelectCareerAndOpenTeams(save.careerId);
                }
                catch (Exception ex)
                {
                    status.text = ex.Message;
                }
            });
            var note = AddLabel(card, "Budget setup: 1,000,000,000 starting budget; 800,000,000 player purse; 100,000,000 operations reserve. Remaining budget is calculated by the existing franchise finance model.", 14, Muted, FontStyle.Normal, 66f);
            note.resizeTextForBestFit = true;
        }

        private static void BuildSavedCareers(Transform parent)
        {
            var card = Rect("Saved Careers Card", parent);
            Image(card.gameObject, "Card Background", Panel);
            var vertical = card.gameObject.AddComponent<VerticalLayoutGroup>();
            vertical.padding = new RectOffset(22, 22, 18, 20);
            vertical.spacing = 12f;
            vertical.childControlWidth = true;
            vertical.childControlHeight = true;
            vertical.childForceExpandWidth = true;
            vertical.childForceExpandHeight = false;

            var service = new CareerSaveService();
            var careers = service.ListCareers();
            AddLabel(card, "SAVED FRANCHISES  •  " + careers.Count, 24, Gold, FontStyle.Bold, 42f);
            if (careers.Count == 0)
            {
                AddLabel(card, "No saved careers yet. Create your first franchise above.", 17, Muted, FontStyle.Normal, 54f);
                return;
            }

            foreach (CareerSave save in careers)
            {
                if (save == null || string.IsNullOrWhiteSpace(save.careerId) ||
                    save.franchise == null || save.franchise.branding == null) continue;

                string careerId = save.careerId;
                string label = save.franchise.branding.franchiseName + "  (" +
                    save.franchise.branding.shortName + ")\n" + save.careerName +
                    "  •  " + save.franchise.branding.city;
                AddLabel(card, label, 19, Ivory, FontStyle.Bold, 58f);

                CareerSave latest = service.LoadCareer(careerId);
                Text summary = AddLabel(card, FranchiseHubSquadSummaryPolicy.GetSummary(latest),
                    15, Muted, FontStyle.Normal, 36f);

                var open = Button(card, "OPEN TEAM SELECTION", false);
                open.onClick.AddListener(() => FrontEndSceneController.SelectCareerAndOpenTeams(careerId));

                var registration = Rect("Register Player Form " + careerId, card);
                Image(registration.gameObject, "Registration Panel", new Color(0.055f, 0.075f, 0.11f, 1f));
                var registrationLayout = registration.gameObject.AddComponent<VerticalLayoutGroup>();
                registrationLayout.padding = new RectOffset(16, 16, 14, 16);
                registrationLayout.spacing = 8f;
                registrationLayout.childControlWidth = true;
                registrationLayout.childControlHeight = true;
                registrationLayout.childForceExpandWidth = true;
                registrationLayout.childForceExpandHeight = false;
                registration.gameObject.SetActive(false);

                var name = AddInput(registration, "Player full name", "");
                var countryCode = AddInput(registration, "Country code (3 letters)", "");
                var countryName = AddInput(registration, "Country name", "");
                var age = AddInput(registration, "Age (16-50)", "");
                var salary = AddInput(registration, "Contract salary", "");
                var seasons = AddInput(registration, "Contract seasons", "");

                PlayerRole[] roles = (PlayerRole[])Enum.GetValues(typeof(PlayerRole));
                int roleIndex = 0;
                var roleButton = Button(registration, "PLAYER ROLE: " + roles[roleIndex], false);
                roleButton.onClick.AddListener(() =>
                {
                    roleIndex = (roleIndex + 1) % roles.Length;
                    roleButton.GetComponentInChildren<Text>().text = "PLAYER ROLE: " + roles[roleIndex];
                });

                var feedback = AddLabel(registration, "Enter player identity and contract details. IDs are generated; gameplay ratings retain model defaults.",
                    14, Muted, FontStyle.Normal, 42f);
                var register = Button(registration, "REGISTER PLAYER TO THIS SQUAD", true);
                register.onClick.AddListener(() =>
                {
                    int parsedAge;
                    long parsedSalary;
                    int parsedSeasons;
                    if (!int.TryParse(age.text, out parsedAge) ||
                        !long.TryParse(salary.text, out parsedSalary) ||
                        !int.TryParse(seasons.text, out parsedSeasons))
                    {
                        feedback.text = "Age, salary and contract seasons must be valid whole numbers.";
                        return;
                    }

                    try
                    {
                        var saves = new CareerSaveService();
                        CareerSave current = saves.LoadCareer(careerId);
                        if (!FranchiseHubSquadSummaryPolicy.CanRegisterPlayer(current))
                        {
                            feedback.text = "This squad is full or the saved career is unavailable.";
                            return;
                        }

                        var result = new CareerSquadService(saves).CreateAndRegisterPlayer(
                            careerId, name.text, countryCode.text, countryName.text,
                            parsedAge, roles[roleIndex], parsedSalary, parsedSeasons);
                        if (!result.Success)
                        {
                            feedback.text = string.Join("  ", result.Errors);
                            return;
                        }

                        CareerSave updated = saves.LoadCareer(careerId);
                        summary.text = FranchiseHubSquadSummaryPolicy.GetSummary(updated);
                        feedback.text = "PLAYER REGISTERED AND SAVED LOCALLY. ID generated by CareerSquadService; gameplay ratings remain model defaults.";
                        name.text = "";
                    }
                    catch (Exception ex)
                    {
                        feedback.text = ex.Message;
                    }
                });

                var toggle = Button(card, "ADD PLAYER TO SQUAD", false);
                toggle.onClick.AddListener(() => registration.gameObject.SetActive(!registration.gameObject.activeSelf));
            }
        }

        private static InputField AddInput(Transform parent, string label, string initial)
        {
            AddLabel(parent, label, 16, Ivory, FontStyle.Bold, 28f);
            var field = Rect(label + " Input", parent);
            Image(field.gameObject, "Input Background", new Color(0.12f, 0.15f, 0.20f, 1f));
            var input = field.gameObject.AddComponent<InputField>();
            var textRect = Rect("Input Text", field);
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(14f, 6f);
            textRect.offsetMax = new Vector2(-14f, -6f);
            var text = Label(textRect, initial, 18, Ivory, FontStyle.Normal);
            text.alignment = TextAnchor.MiddleLeft;
            input.textComponent = text;
            input.text = initial;
            input.lineType = InputField.LineType.SingleLine;
            input.targetGraphic = field.GetComponent<Image>();
            field.gameObject.AddComponent<LayoutElement>().preferredHeight = 48f;
            return input;
        }

        private static Text AddLabel(Transform parent, string value, int size, Color color, FontStyle style, float height)
        {
            var rect = Rect(value + " Label", parent);
            var label = Label(rect, value, size, color, style);
            label.alignment = TextAnchor.MiddleLeft;
            rect.gameObject.AddComponent<LayoutElement>().preferredHeight = height;
            return label;
        }

        private static Button Button(Transform parent, string value, bool primary)
        {
            var rect = Rect(value + " Button", parent);
            var image = Image(rect.gameObject, "Button Background",
                primary ? new Color(0.45f, 0.31f, 0.10f, 1f) : new Color(0.13f, 0.16f, 0.22f, 1f));
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.highlightedColor = new Color(0.62f, 0.45f, 0.16f, 1f);
            colors.pressedColor = new Color(0.32f, 0.23f, 0.10f, 1f);
            button.colors = colors;
            var label = Label(rect, value, 18, primary ? Color.white : Gold, FontStyle.Bold);
            label.alignment = TextAnchor.MiddleCenter;
            rect.gameObject.AddComponent<LayoutElement>().preferredHeight = primary ? 58f : 64f;
            return button;
        }

        private static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go.GetComponent<RectTransform>();
        }

        private static Image Image(GameObject go, string name, Color color)
        {
            var image = go.GetComponent<Image>() ?? go.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = true;
            return image;
        }

        private static Text Label(Transform parent, string value, int size, Color color, FontStyle style)
        {
            var rect = parent as RectTransform ?? Rect("Text", parent);
            var text = rect.gameObject.AddComponent<Text>();
            text.font = font;
            text.text = value;
            text.fontSize = size;
            text.color = color;
            text.fontStyle = style;
            text.alignment = TextAnchor.MiddleLeft;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.raycastTarget = false;
            return text;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }

}
