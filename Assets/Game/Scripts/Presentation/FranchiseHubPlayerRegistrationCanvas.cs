using System;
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
    /// Dedicated, full-screen player registration surface. It is deliberately
    /// outside the Franchise Hub's long saved-career ScrollRect so its submit
    /// target cannot be buried in or intercepted by the list viewport.
    /// </summary>
    public static class FranchiseHubPlayerRegistrationCanvas
    {
        private const string RootName = "IPL LEGENDS Player Registration";
        private const string HubScene = "IPLLegends_FranchiseHub";
        private static readonly Color Navy = new Color(0.035f, 0.055f, 0.09f, 1f);
        private static readonly Color Panel = new Color(0.075f, 0.095f, 0.14f, 1f);
        private static readonly Color Gold = new Color(0.94f, 0.72f, 0.30f, 1f);
        private static readonly Color Ivory = new Color(0.94f, 0.94f, 0.92f, 1f);
        private static readonly Color Muted = new Color(0.68f, 0.72f, 0.78f, 1f);
        private static Font font;

        public static void Show(string careerId)
        {
            if (string.IsNullOrWhiteSpace(careerId)) return;
            GameObject previous = GameObject.Find(RootName);
            if (previous != null) UnityEngine.Object.Destroy(previous);

            font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            if (UnityEngine.Object.FindObjectOfType<EventSystem>() == null)
                new GameObject("IPL LEGENDS Registration Event System",
                    typeof(EventSystem), typeof(StandaloneInputModule));

            var root = new GameObject(RootName, typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 300;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            Image background = MakeImage(root.transform, "Background", Navy);
            Stretch(background.rectTransform);

            RectTransform header = MakeRect("Header", root.transform);
            header.anchorMin = new Vector2(0f, 1f);
            header.anchorMax = new Vector2(1f, 1f);
            header.pivot = new Vector2(0.5f, 1f);
            header.sizeDelta = new Vector2(0f, 132f);
            MakeImage(header, "Header Background", Panel);
            Text heading = MakeText(header, "REGISTER PLAYER", 30, Gold, FontStyle.Bold);
            Stretch(heading.rectTransform);
            heading.alignment = TextAnchor.MiddleCenter;

            RectTransform viewport = MakeRect("Registration Viewport", root.transform);
            viewport.anchorMin = new Vector2(0.04f, 0.13f);
            viewport.anchorMax = new Vector2(0.96f, 0.91f);
            viewport.offsetMin = Vector2.zero;
            viewport.offsetMax = Vector2.zero;
            viewport.gameObject.AddComponent<RectMask2D>();

            RectTransform content = MakeRect("Registration Content", viewport);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(18, 18, 18, 24);
            layout.spacing = 10f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit =
                ContentSizeFitter.FitMode.PreferredSize;

            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 36f;

            AddLabel(content, "Player identity and contract details are saved locally to this franchise.", 16, Muted, 48f);
            InputField name = AddInput(content, "Player full name");
            InputField countryCode = AddInput(content, "Country code (e.g. IND)");
            InputField countryName = AddInput(content, "Country name");
            InputField age = AddInput(content, "Age");
            InputField salary = AddInput(content, "Contract salary");
            InputField seasons = AddInput(content, "Contract seasons");

            PlayerRole[] roles = (PlayerRole[])Enum.GetValues(typeof(PlayerRole));
            int roleIndex = 0;
            Button roleButton = AddButton(content, "PLAYER ROLE: " + roles[roleIndex], false, null);
            roleButton.onClick.AddListener(() =>
            {
                roleIndex = (roleIndex + 1) % roles.Length;
                roleButton.GetComponentInChildren<Text>().text = "PLAYER ROLE: " + roles[roleIndex];
            });

            Text feedback = AddLabel(content,
                "Player and contract IDs are generated by CareerSquadService. Gameplay attributes retain model defaults.",
                14, Muted, 66f);
            Button register = AddButton(content, "REGISTER PLAYER", true, null);
            register.onClick.AddListener(() =>
            {
                int parsedAge;
                long parsedSalary;
                int parsedSeasons;
                string error;
                if (!FranchiseHubPlayerRegistrationInputPolicy.TryParse(
                    age.text, salary.text, seasons.text,
                    out parsedAge, out parsedSalary, out parsedSeasons, out error))
                {
                    feedback.text = error;
                    return;
                }

                try
                {
                    var saves = new CareerSaveService();
                    CareerSave current = saves.LoadCareer(careerId);
                    if (!FranchiseHubSquadSummaryPolicy.CanRegisterPlayer(current))
                    {
                        feedback.text = "This saved franchise is unavailable or its 25-player squad is full.";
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

                    feedback.text = "PLAYER REGISTERED. Refreshing the saved franchise...";
                    SceneManager.LoadScene(HubScene);
                }
                catch (Exception ex)
                {
                    feedback.text = ex.Message;
                }
            });

            RectTransform footer = MakeRect("Registration Footer", root.transform);
            footer.anchorMin = Vector2.zero;
            footer.anchorMax = new Vector2(1f, 0.12f);
            footer.offsetMin = new Vector2(24f, 12f);
            footer.offsetMax = new Vector2(-24f, 0f);
            Button back = AddButton(footer, "BACK TO FRANCHISE HUB", false, null);
            Stretch(back.GetComponent<RectTransform>());
            back.onClick.AddListener(() => UnityEngine.Object.Destroy(root));
        }

        private static InputField AddInput(Transform parent, string label)
        {
            AddLabel(parent, label, 16, Ivory, 28f);
            RectTransform rect = MakeRect(label + " Input", parent);
            Image image = MakeImage(rect, "Input Background", new Color(0.12f, 0.15f, 0.20f, 1f));
            Text text = MakeText(rect, "", 18, Ivory, FontStyle.Normal);
            text.alignment = TextAnchor.MiddleLeft;
            text.rectTransform.offsetMin = new Vector2(14f, 4f);
            text.rectTransform.offsetMax = new Vector2(-14f, -4f);
            var input = rect.gameObject.AddComponent<InputField>();
            input.textComponent = text;
            input.targetGraphic = image;
            input.lineType = InputField.LineType.SingleLine;
            rect.gameObject.AddComponent<LayoutElement>().preferredHeight = 50f;
            return input;
        }

        private static Text AddLabel(Transform parent, string value, int size, Color color, float height)
        {
            RectTransform rect = MakeRect(value + " Label", parent);
            Text text = MakeText(rect, value, size, color, FontStyle.Normal);
            text.alignment = TextAnchor.MiddleLeft;
            rect.gameObject.AddComponent<LayoutElement>().preferredHeight = height;
            return text;
        }

        private static Button AddButton(Transform parent, string value, bool primary, UnityEngine.Events.UnityAction action)
        {
            RectTransform rect = MakeRect(value + " Button", parent);
            Image image = MakeImage(rect, "Button Background",
                primary ? new Color(0.45f, 0.31f, 0.10f, 1f) : new Color(0.13f, 0.16f, 0.22f, 1f));
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            if (action != null) button.onClick.AddListener(action);
            Text label = MakeText(rect, value, 18, primary ? Color.white : Gold, FontStyle.Bold);
            Stretch(label.rectTransform);
            label.alignment = TextAnchor.MiddleCenter;
            rect.gameObject.AddComponent<LayoutElement>().preferredHeight = primary ? 64f : 60f;
            return button;
        }

        private static RectTransform MakeRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go.GetComponent<RectTransform>();
        }

        private static Image MakeImage(Transform parent, string name, Color color)
        {
            RectTransform rect = parent as RectTransform ?? MakeRect(name, parent);
            var image = rect.gameObject.GetComponent<Image>() ?? rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = true;
            return image;
        }

        private static Text MakeText(Transform parent, string value, int size, Color color, FontStyle style)
        {
            RectTransform rect = parent as RectTransform ?? MakeRect("Text", parent);
            var text = rect.gameObject.GetComponent<Text>() ?? rect.gameObject.AddComponent<Text>();
            text.font = font;
            text.text = value;
            text.fontSize = size;
            text.color = color;
            text.fontStyle = style;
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

    /// <summary>Parsing policy for numeric contract fields; domain validation remains in CareerSquadService.</summary>
    public static class FranchiseHubPlayerRegistrationInputPolicy
    {
        public static bool TryParse(string ageText, string salaryText, string seasonsText,
            out int age, out long salary, out int seasons, out string error)
        {
            age = 0;
            salary = 0;
            seasons = 0;
            error = string.Empty;
            if (!int.TryParse(ageText, out age) || age <= 0)
                error = "Enter a valid positive whole-number age.";
            else if (!long.TryParse(salaryText, out salary) || salary <= 0)
                error = "Enter a valid positive whole-number contract salary.";
            else if (!int.TryParse(seasonsText, out seasons) || seasons <= 0)
                error = "Enter a valid positive whole-number contract duration.";
            return error.Length == 0;
        }
    }
}
