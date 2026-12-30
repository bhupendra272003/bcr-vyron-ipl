using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using IPLLegends.Persistence;
using IPLLegends.Players;

namespace IPLLegends.Presentation
{
    /// <summary>Touch-first native Team Selection. Persistence and eligibility remain owned by domain services.</summary>
    public static class FrontEndTeamSelectionCanvas
    {
        private const string SceneName = FrontEndSceneCatalog.TeamSelection;
        private const string RootName = "IPL LEGENDS Native Team Selection";
        private static bool subscribed;
        private static Font font;
        private static CareerSaveService saves;
        private static CareerSquadService squads;
        private static PlayingXISelectionService playingXI;
        private static CareerSave career;
        private static readonly List<PlayerRecord> roster = new List<PlayerRecord>();
        private static readonly List<string> selected = new List<string>();
        private static readonly string[] roleNames = { "Captain", "Wicketkeeper", "Opening striker", "Opening non-striker", "Opening bowler" };
        private static readonly string[] roleIds = new string[5];
        private static Text status;
        private static Button saveButton;
        private static Button continueButton;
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
            if (scene.name != SceneName) return;
            if (GameObject.Find(RootName) != null) return;
            var controller = Object.FindObjectOfType<FrontEndSceneController>();
            if (controller != null) controller.enabled = false;
            EnsureServices();
            LoadCareerAndSelection();

            font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            if (Object.FindObjectOfType<EventSystem>() == null)
                new GameObject("IPL LEGENDS UI Event System", typeof(EventSystem), typeof(StandaloneInputModule));

            GameObject root = new GameObject(RootName, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 220;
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
            RectTransform screenRoot = CreateScreenRoot("TeamSelectionCanvasRoot", "Team Selection Content", safe);
            RectTransform header = Rect("Team Selection Header", screenRoot);
            header.anchorMin = new Vector2(0f, 1f);
            header.anchorMax = new Vector2(1f, 1f);
            header.pivot = new Vector2(0.5f, 1f);
            header.sizeDelta = new Vector2(0f, 128f);
            Image headerImage = header.gameObject.AddComponent<Image>();
            headerImage.color = Panel;
            Text headerTitle = AddLabel(header, "TEAM SELECTION", 30, Gold, 90f);
            headerTitle.rectTransform.anchorMin = new Vector2(0.08f, 0f);
            headerTitle.rectTransform.anchorMax = new Vector2(0.94f, 1f);
            headerTitle.rectTransform.offsetMin = new Vector2(0f, 0f);
            headerTitle.rectTransform.offsetMax = Vector2.zero;

            RectTransform scrollRect = Rect("Squad Scroll View", screenRoot);
            scrollRect.anchorMin = Vector2.zero;
            scrollRect.anchorMax = Vector2.one;
            scrollRect.offsetMin = new Vector2(20f, 176f);
            scrollRect.offsetMax = new Vector2(-20f, -144f);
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
            layout.spacing = 10f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            ContentSizeFitter fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.content = content;
            scroll.viewport = viewport;

            string franchiseName = career != null && career.franchise != null && career.franchise.branding != null
                ? career.franchise.branding.franchiseName : "No saved franchise selected";
            AddLabel(content, franchiseName, 23, Ivory, 52f);
            AddLabel(content, "SELECT EXACTLY 11 CONTRACTED PLAYERS • MAXIMUM 4 OVERSEAS", 15, Gold, 48f);
            if (roster.Count == 0)
                AddLabel(content, "No saved squad players. Register verified roster entries in Franchise Hub first.", 17, Ivory, 90f);
            for (int i = 0; i < roster.Count; i++) AddPlayerToggle(content, roster[i]);

            AddLabel(content, "STARTING ROLE ASSIGNMENTS", 22, Gold, 54f);
            for (int i = 0; i < roleNames.Length; i++) AddRoleCycle(content, i);
            status = AddLabel(content, "", 16, Ivory, 92f);
            saveButton = AddButton(content, "VALIDATE & SAVE PLAYING XI", true, SaveSelection);
            continueButton = AddButton(content, "CONTINUE TO MATCH SETUP", true, ContinueToSetup);
            AddButton(content, "BACK TO FRANCHISE HUB", false,
                () => SceneNavigator.Load(FrontEndSceneCatalog.FranchiseHub));
            RefreshStatus();
        }

        private static void EnsureServices()
        {
            saves = new CareerSaveService();
            squads = new CareerSquadService(saves);
            playingXI = new PlayingXISelectionService(saves);
        }

        private static void LoadCareerAndSelection()
        {
            roster.Clear();
            selected.Clear();
            for (int i = 0; i < roleIds.Length; i++) roleIds[i] = "";
            string careerId = FrontEndSceneController.SelectedCareerId;
            career = string.IsNullOrWhiteSpace(careerId) ? null : saves.LoadCareer(careerId);
            if (career == null) return;
            roster.AddRange(squads.GetSquad(career.careerId));
            roster.RemoveAll(p => p == null || string.IsNullOrWhiteSpace(p.playerId));
            PlayingXISelection saved = playingXI.Load(career.careerId);
            if (saved == null) return;
            if (saved.playerIds != null) selected.AddRange(saved.playerIds);
            roleIds[0] = saved.captainId;
            roleIds[1] = saved.wicketKeeperId;
            roleIds[2] = saved.openingStrikerId;
            roleIds[3] = saved.openingNonStrikerId;
            roleIds[4] = saved.openingBowlerId;
            selected.RemoveAll(id => roster.Find(p => p != null && p.playerId == id) == null);
        }

        private static void AddPlayerToggle(Transform parent, PlayerRecord player)
        {
            RectTransform row = Rect("Player " + player.playerId, parent);
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = 68f;
            Image image = row.gameObject.AddComponent<Image>();
            image.color = Panel;
            Toggle toggle = row.gameObject.AddComponent<Toggle>();
            toggle.targetGraphic = image;
            toggle.isOn = selected.Contains(player.playerId);
            Text label = row.gameObject.AddComponent<Text>();
            label.font = font;
            label.fontSize = 17;
            label.color = Ivory;
            label.alignment = TextAnchor.MiddleLeft;
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = new Vector2(18f, 0f);
            label.rectTransform.offsetMax = new Vector2(-8f, 0f);
            label.raycastTarget = false;
            label.text = "   " + player.displayName + "  •  " + player.role + "  •  " + player.countryCode +
                (player.condition != null && player.condition.injuryStatus == PlayerInjuryStatus.Injured ? "  •  INJURED" : "");
            toggle.onValueChanged.AddListener(on =>
            {
                if (on)
                {
                    if (!FrontEndTeamSelectionCanvasPolicy.CanToggleSelection(selected.Count, false))
                    {
                        toggle.SetIsOnWithoutNotify(false);
                        SetStatus("A Playing XI can contain only 11 players.");
                        return;
                    }
                    if (!selected.Contains(player.playerId)) selected.Add(player.playerId);
                }
                else
                {
                    selected.Remove(player.playerId);
                    for (int i = 0; i < roleIds.Length; i++)
                        if (roleIds[i] == player.playerId) roleIds[i] = "";
                }
                RefreshStatus();
            });
        }

        private static void AddRoleCycle(Transform parent, int roleIndex)
        {
            Button roleButton = null;
            roleButton = AddButton(parent, "", false, () =>
            {
                List<PlayerRecord> choices = new List<PlayerRecord>();
                foreach (PlayerRecord p in roster)
                    if (selected.Contains(p.playerId) && (roleIndex != 4 || PlayingXISelectionPolicy.CanBowl(p)))
                        choices.Add(p);
                if (choices.Count == 0) { SetStatus("Select eligible XI players before assigning " + roleNames[roleIndex] + "."); return; }
                int current = choices.FindIndex(p => p.playerId == roleIds[roleIndex]);
                roleIds[roleIndex] = choices[(current + 1) % choices.Count].playerId;
                RefreshRoleLabel(roleButton, roleIndex);
                RefreshStatus();
            });
            RefreshRoleLabel(roleButton, roleIndex);
        }

        private static void RefreshRoleLabel(Button button, int index)
        {
            Text label = button.GetComponentInChildren<Text>();
            PlayerRecord assigned = roster.Find(p => p != null && p.playerId == roleIds[index]);
            label.text = roleNames[index] + ": " + (assigned == null ? "TAP TO ASSIGN" : assigned.displayName);
        }

        private static void SaveSelection()
        {
            if (career == null) { SetStatus("Select a saved franchise career first."); return; }
            var selection = new PlayingXISelection
            {
                playerIds = new List<string>(selected),
                captainId = roleIds[0],
                wicketKeeperId = roleIds[1],
                openingStrikerId = roleIds[2],
                openingNonStrikerId = roleIds[3],
                openingBowlerId = roleIds[4]
            };
            PlayingXIValidationResult result = playingXI.Save(career.careerId, selection);
            RefreshStatus();
            SetStatus(result.IsValid ? "PLAYING XI SAVED AND VALIDATED." : string.Join("  ", result.Errors));
        }

        private static void ContinueToSetup()
        {
            if (career == null) { SetStatus("Select a saved franchise career first."); return; }
            CareerSave latest = saves.LoadCareer(career.careerId);
            PlayingXIValidationResult result = FrontEndTeamSelectionPolicy.ValidateForMatchSetup(latest);
            if (!result.IsValid) { SetStatus(string.Join("  ", result.Errors)); return; }
            SceneNavigator.Load(FrontEndSceneCatalog.MatchSetup);
        }

        private static void RefreshStatus()
        {
            PlayingXISelection currentSelection = new PlayingXISelection
            {
                playerIds = new List<string>(selected),
                captainId = roleIds[0], wicketKeeperId = roleIds[1],
                openingStrikerId = roleIds[2], openingNonStrikerId = roleIds[3],
                openingBowlerId = roleIds[4]
            };
            PlayingXIValidationResult result = career == null
                ? FrontEndTeamSelectionPolicy.ValidateForMatchSetup(null)
                : PlayingXISelectionPolicy.Validate(career, currentSelection);
            bool savedMatches = false;
            if (career != null)
            {
                PlayingXISelection saved = playingXI.Load(career.careerId);
                if (saved != null && saved.playerIds != null && saved.playerIds.Count == selected.Count)
                {
                    savedMatches = true;
                    foreach (string id in selected) if (!saved.playerIds.Contains(id)) savedMatches = false;
                    savedMatches = savedMatches && saved.captainId == roleIds[0] &&
                        saved.wicketKeeperId == roleIds[1] && saved.openingStrikerId == roleIds[2] &&
                        saved.openingNonStrikerId == roleIds[3] && saved.openingBowlerId == roleIds[4];
                }
            }
            if (status != null)
            {
                string state = !result.IsValid ? "MATCH NOT READY\n" + string.Join("  ", result.Errors)
                    : (savedMatches ? "MATCH READY" : "VALID SELECTION — SAVE TO CONTINUE");
                status.text = "SELECTED " + selected.Count + "/11  •  " + state;
            }
            if (continueButton != null) continueButton.interactable = result.IsValid && savedMatches;
            if (saveButton != null) saveButton.interactable = career != null;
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
            Text text = rect.gameObject.AddComponent<Text>();
            text.font = font;
            text.text = value;
            text.fontSize = 19;
            text.fontStyle = FontStyle.Bold;
            text.color = primary ? Color.white : Gold;
            text.alignment = TextAnchor.MiddleCenter;
            text.raycastTarget = false;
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

    public static class FrontEndTeamSelectionCanvasPolicy
    {
        public static bool CanToggleSelection(int selectedCount, bool currentlySelected)
        {
            return currentlySelected || selectedCount < PlayingXISelectionPolicy.RequiredPlayers;
        }
    }
}
