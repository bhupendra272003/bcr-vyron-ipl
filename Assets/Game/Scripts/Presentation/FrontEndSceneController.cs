using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using IPLLegends.Application;
using IPLLegends.Core;
using IPLLegends.Franchise;
using IPLLegends.Persistence;
using IPLLegends.Players;
using IPLLegends.Rules;
namespace IPLLegends.Presentation
{
    public static class FrontEndMatchSetupPolicy
    {
        public static MatchRuleset CreateRuleset(int overs)
        {
            if (overs != 5 && overs != 10 && overs != 20)
                throw new ArgumentOutOfRangeException(nameof(overs), "Choose 5, 10 or 20 overs.");
            var result = new MatchRuleset {
                rulesetId = "ipl-legends-" + overs + "over", format = (MatchFormat)overs,
                inningsOvers = overs, maxOversPerBowler = BowlingRules.GetMaxOversPerBowler(overs)
            };
            result.Validate();
            return result;
        }

        /// <summary>Prevents an opponent selected for one home career leaking into another setup.</summary>
        public static bool ShouldResetOpponentSelection(string previousHomeCareerId, string currentHomeCareerId)
        {
            return !string.Equals(previousHomeCareerId, currentHomeCareerId, StringComparison.Ordinal);
        }

        /// <summary>
        /// A local career is selectable as an opponent only when it is a distinct,
        /// identifiable franchise with a complete, persisted and valid Playing XI.
        /// </summary>
        public static bool IsEligibleOpponent(CareerSave home, CareerSave candidate)
        {
            if (home == null || candidate == null ||
                string.IsNullOrWhiteSpace(home.careerId) ||
                string.IsNullOrWhiteSpace(candidate.careerId) ||
                string.Equals(home.careerId, candidate.careerId, StringComparison.Ordinal) ||
                home.franchise == null || candidate.franchise == null ||
                home.franchise.branding == null || candidate.franchise.branding == null ||
                string.IsNullOrWhiteSpace(home.franchise.franchiseId) ||
                string.IsNullOrWhiteSpace(candidate.franchise.franchiseId) ||
                string.IsNullOrWhiteSpace(candidate.franchise.branding.franchiseName) ||
                string.Equals(home.franchise.franchiseId, candidate.franchise.franchiseId, StringComparison.Ordinal))
                return false;

            return PlayingXISelectionPolicy.Validate(candidate, candidate.playingXI).IsValid;
        }
    }
    public static class FrontEndTeamSelectionPolicy
    {
        public static PlayingXIValidationResult ValidateForMatchSetup(CareerSave career)
        {
            if (career == null)
            {
                var missing = new PlayingXIValidationResult();
                missing.Errors.Add("Select a saved franchise career first.");
                return missing;
            }
            return PlayingXISelectionPolicy.Validate(career, career.playingXI);
        }

        public static bool CanContinueToMatchSetup(CareerSave career)
        {
            return ValidateForMatchSetup(career).IsValid;
        }
    }

    public static class FrontEndSceneLayoutPolicy
    {
        private const float PanelMargin = 12f;

        public static Rect CalculatePanelRect(float screenWidth, float screenHeight)
        {
            return CalculatePanelRect(screenWidth, screenHeight,
                new Rect(0f, 0f, screenWidth, screenHeight), 0f);
        }

        public const float TeamNavigationFooterHeight = 62f;

        public static float CalculateScrollableViewportHeight(float panelHeight, bool reserveNavigationFooter)
        {
            return Mathf.Max(1f, panelHeight -
                (reserveNavigationFooter ? TeamNavigationFooterHeight : 0f));
        }

        /// <summary>
        /// Returns a top-left-origin IMGUI panel rectangle inside the device safe area,
        /// reserving the branded Canvas header so the first interactive control is not
        /// hidden beneath the higher-sorting overlay.
        /// </summary>
        public static Rect CalculatePanelRect(float screenWidth, float screenHeight,
            Rect safeAreaBottomLeft, float reservedHeaderHeight)
        {
            float safeWidth = Mathf.Max(1f, safeAreaBottomLeft.width);
            float width = Mathf.Min(720f, Mathf.Max(1f, safeWidth - PanelMargin * 2f));
            float safeTopInset = Mathf.Max(0f, screenHeight - safeAreaBottomLeft.yMax);
            float safeBottomInset = Mathf.Max(0f, safeAreaBottomLeft.yMin);
            float availableHeight = Mathf.Max(1f,
                safeAreaBottomLeft.height - Mathf.Max(0f, reservedHeaderHeight) - PanelMargin * 2f);
            float x = safeAreaBottomLeft.xMin + (safeWidth - width) * 0.5f;
            float y = safeTopInset + Mathf.Max(0f, reservedHeaderHeight) + PanelMargin;
            return new Rect(x, y, width, availableHeight);
        }
    }

    /// <summary>Pure Android/system-back routing policy for the front-end scene stack.</summary>
    public static class FrontEndBackNavigationPolicy
    {
        /// <returns>Target scene, or null when the current screen should simply close.</returns>
        public static string GetTarget(string currentScene, bool registrationScreenOpen)
        {
            if (currentScene == FrontEndSceneCatalog.TeamSelection && registrationScreenOpen)
                return null;
            switch (currentScene)
            {
                case FrontEndSceneCatalog.FranchiseHub: return FrontEndSceneCatalog.MainMenu;
                case FrontEndSceneCatalog.TeamSelection: return FrontEndSceneCatalog.FranchiseHub;
                case FrontEndSceneCatalog.MatchSetup: return FrontEndSceneCatalog.TeamSelection;
                case FrontEndSceneCatalog.MatchBlockout: return FrontEndSceneCatalog.MatchSetup;
                default: return null;
            }
        }
    }

    /// <summary>Offline front-end navigation with explicit local player entry and career squad management.</summary>
    public sealed class FrontEndSceneController : MonoBehaviour
    {
        private const string Hub = "IPLLegends_FranchiseHub";
        private const string Teams = "IPLLegends_TeamSelection";
        private const string Setup = "IPLLegends_MatchSetup";
        private const string Preview = "IPLLegends_Match_Blockout";
        private static string selectedCareerId;
        private static int selectedOvers = 20;
        private string opponentCareerId = "";
        private string matchSetupHomeCareerId = "";
        private bool homeBatsFirst = true;
        private bool showPlayerRegistration;
        private readonly CareerSaveService saves = new CareerSaveService();
        private CareerSquadService squads;
        private PlayingXISelectionService playingXI;
        private readonly List<string> selectedXiIds = new List<string>();
        private string xiCareerId = "";
        private string captainId = "", wicketKeeperId = "", openingStrikerId = "", openingNonStrikerId = "", openingBowlerId = "";
        private List<CareerSave> careers = new List<CareerSave>();
        private CareerSave activeCareer;
        private string careerName = "My IPL Career", franchiseName = "My Franchise", shortName = "MYFC";
        private string city = "Udaipur", groundId = "home-ground", groundName = "Home Stadium";
        private string playerName = "", countryCode = "IND", countryName = "India", playerAge = "24", playerSalary = "5000000";
        private int playerRoleIndex;
        private Vector2 scroll;
        private string message = "";
        /// <summary>Opens a selected locally saved career from native front-end UI.</summary>
        public static string SelectedCareerId => selectedCareerId;

        public static void SelectCareerAndOpenTeams(string careerId)
        {
            if (string.IsNullOrWhiteSpace(careerId)) return;
            selectedCareerId = careerId;
            SceneNavigator.Load(Teams);
        }

        private void Start()
        {
            // A previous in-memory match must never be silently reused by a fresh front-end visit.
            MatchBootstrapContext.Clear();
            matchSetupHomeCareerId = "";
            opponentCareerId = "";
            squads = new CareerSquadService(saves);
            playingXI = new PlayingXISelectionService(saves);
            Refresh();
            activeCareer = LoadSelectedCareer();
        }
        private void Update()
        {
            // Android system Back / Escape must remain available even when the content is scrolled.
            if (!Input.GetKeyDown(KeyCode.Escape)) return;
            string page = SceneManager.GetActiveScene().name;
            if (page == Teams && showPlayerRegistration)
            {
                showPlayerRegistration = false;
                return;
            }
            string target = FrontEndBackNavigationPolicy.GetTarget(page, showPlayerRegistration);
            if (!string.IsNullOrEmpty(target))
                SceneNavigator.Load(target);
        }

        private void OnGUI()
        {
            ApplyVisualTheme();
            Rect panel = FrontEndSceneLayoutPolicy.CalculatePanelRect(Screen.width, Screen.height,
                Screen.safeArea, FrontEndMobileChromePolicy.CalculateHeaderHeight(Screen.height));
            string page = SceneManager.GetActiveScene().name;
            const float fixedFooterHeight = FrontEndSceneLayoutPolicy.TeamNavigationFooterHeight;
            bool showTeamBack = page == Teams;
            bool registrationPage = showTeamBack && showPlayerRegistration;
            GUILayout.BeginArea(panel, GUI.skin.box);

            // The registration form is deliberately rendered OUTSIDE every scroll view.
            // This gives the primary touch action a stable hit target on Android devices.
            float viewportHeight = FrontEndSceneLayoutPolicy.CalculateScrollableViewportHeight(panel.height, showTeamBack);
            GUILayout.BeginArea(new Rect(0f, 0f, panel.width, viewportHeight));
            if (registrationPage)
            {
                GUILayout.BeginArea(new Rect(8f, 8f, panel.width - 16f, viewportHeight - 12f));
                PlayerRegistrationScreen();
                if (!string.IsNullOrEmpty(message)) GUILayout.Label(message, GUI.skin.box);
                GUILayout.EndArea();
            }
            else
            {
                scroll = GUILayout.BeginScrollView(scroll, false, true,
                    GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
                GUILayout.Space(12);
                GUILayout.Label("IPL LEGENDS", new GUIStyle(GUI.skin.label) { fontSize=30, fontStyle=FontStyle.Bold, alignment=TextAnchor.MiddleCenter });
                GUILayout.Label("OFFLINE CRICKET FRANCHISE SIMULATOR", new GUIStyle(GUI.skin.label) { alignment=TextAnchor.MiddleCenter, fontSize=12, fontStyle=FontStyle.Bold });
                GUILayout.Label("BCR GROUP  •  BUILD YOUR LEGACY", new GUIStyle(GUI.skin.label) { alignment=TextAnchor.MiddleCenter, fontSize=10 });
                GUILayout.Space(20);
                if (page == "IPLLegends_MainMenu") MainMenu();
                else if (page == Hub) FranchiseHub();
                else if (page == Teams) TeamSelection();
                else if (page == Setup) MatchSetup();
                else StadiumPreview();
                if (!string.IsNullOrEmpty(message)) GUILayout.Label(message, GUI.skin.box);
                GUILayout.EndScrollView();
            }
            GUILayout.EndArea();

            if (showTeamBack)
            {
                GUILayout.BeginArea(new Rect(8f, panel.height - fixedFooterHeight, panel.width - 16f, fixedFooterHeight - 6f));
                GUILayout.BeginHorizontal();
                if (registrationPage)
                {
                    if (GUILayout.Button("BACK TO TEAM", GUILayout.Height(48f)))
                        showPlayerRegistration = false;
                }
                else
                {
                    if (GUILayout.Button("BACK TO HUB", GUILayout.Height(48f)))
                        SceneNavigator.Load(Hub);
                    if (GUILayout.Button("ADD PLAYER  +", GUILayout.Height(48f)))
                        showPlayerRegistration = true;
                }
                GUILayout.EndHorizontal();
                GUILayout.EndArea();
            }
            GUILayout.EndArea();
        }
        private static void ApplyVisualTheme()
        {
            Color ivory = new Color(0.93f, 0.94f, 0.97f, 1f);
            Color gold = new Color(0.96f, 0.73f, 0.27f, 1f);
            GUI.color = ivory;
            GUI.backgroundColor = new Color(0.10f, 0.14f, 0.22f, 1f);
            GUI.skin.label.normal.textColor = ivory;
            GUI.skin.label.fontSize = 14;
            GUI.skin.button.fontSize = 14;
            GUI.skin.button.fontStyle = FontStyle.Bold;
            GUI.skin.button.normal.textColor = gold;
            GUI.skin.button.hover.textColor = Color.white;
            GUI.skin.button.active.textColor = Color.white;
            GUI.skin.box.normal.textColor = gold;
            GUI.skin.box.padding = new RectOffset(12, 12, 9, 9);
            GUI.skin.textField.fontSize = 14;
            GUI.skin.textField.fixedHeight = 34f;
            GUI.skin.toggle.fontSize = 13;
        }

        private void MainMenu()
        {
            GUILayout.Space(10f);
            Texture2D officialLogo = Resources.Load<Texture2D>("BCRGroupLogo");
            if (officialLogo != null)
            {
                Rect logoSlot = GUILayoutUtility.GetRect(150f, 174f, GUILayout.ExpandWidth(true));
                float logoSize = Mathf.Min(logoSlot.width * 0.58f, 174f);
                Rect logoRect = new Rect(logoSlot.center.x - logoSize * 0.5f,
                    logoSlot.y + (logoSlot.height - logoSize) * 0.5f, logoSize, logoSize);
                GUI.DrawTexture(logoRect, officialLogo, ScaleMode.ScaleToFit, true);
            }

            GUIStyle title = new GUIStyle(GUI.skin.label)
            {
                fontSize = Mathf.Clamp(Screen.width / 24, 25, 42),
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true
            };
            title.normal.textColor = new Color(0.96f, 0.78f, 0.39f);
            GUILayout.Label("IPL LEGENDS", title, GUILayout.ExpandWidth(true));
            GUIStyle strapline = new GUIStyle(GUI.skin.label)
            {
                fontSize = 15,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true
            };
            strapline.normal.textColor = new Color(0.91f, 0.91f, 0.94f);
            GUILayout.Label("YOUR FRANCHISE. YOUR LEGACY.", strapline, GUILayout.ExpandWidth(true));
            GUIStyle detail = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true
            };
            detail.normal.textColor = new Color(0.73f, 0.76f, 0.81f);
            GUILayout.Label("Build your squad. Lead your team. Own the stadium.\n100% OFFLINE  •  BCR STUDIOS", detail,
                GUILayout.ExpandWidth(true));
            GUILayout.Space(24f);

            GUIStyle action = new GUIStyle(GUI.skin.button)
            {
                fontSize = 17,
                fontStyle = FontStyle.Bold,
                fixedHeight = 58f,
                wordWrap = true
            };
            if (GUILayout.Button("CONTINUE CAREER", action, GUILayout.ExpandWidth(true)))
            {
                Refresh();
                bool hasSavedCareer = careers.Count > 0;
                if (hasSavedCareer)
                {
                    selectedCareerId = careers[0].careerId;
                    activeCareer = careers[0];
                }
                SceneNavigator.Load(FrontEndSceneCatalog.GetContinueCareerTarget(hasSavedCareer));
            }
            GUILayout.Space(10f);
            if (GUILayout.Button("NEW FRANCHISE", action, GUILayout.ExpandWidth(true)))
                SceneNavigator.Load(Hub);
            GUILayout.Space(18f);
            GUILayout.Label("BCR GROUP  •  SINCE 2026", detail, GUILayout.ExpandWidth(true));
        }
        private void FranchiseHub()
        {
            GUILayout.Label("FRANCHISE HUB"); GUILayout.Label("Create a locally saved career", GUI.skin.box);
            careerName=Field("Career name",careerName); franchiseName=Field("Franchise name",franchiseName);
            shortName=Field("Short name (max 5)",shortName); city=Field("City",city);
            groundId=Field("Home ground ID",groundId); groundName=Field("Home ground name",groundName);
            if (GUILayout.Button("CREATE & SAVE FRANCHISE",GUILayout.Height(48))) CreateCareer();
            GUILayout.Space(16); GUILayout.Label("SAVED CAREERS",GUI.skin.box);
            if (careers.Count==0) GUILayout.Label("No saved careers yet.");
            foreach (var c in careers)
                if (c!=null && c.franchise!=null && c.franchise.branding!=null &&
                    GUILayout.Button(c.careerName+"  •  "+c.franchise.branding.franchiseName,GUILayout.Height(42)))
                { selectedCareerId=c.careerId; activeCareer=c; SceneNavigator.Load(Teams); }
            if (GUILayout.Button("MAIN MENU")) SceneNavigator.Load("IPLLegends_MainMenu");
        }
        private void TeamSelection()
        {
            GUILayout.Label("TEAM SELECTION");
            CareerSave c=SelectedCareer();
            if (c==null) { GUILayout.Label("Select a valid saved career first."); if(GUILayout.Button("FRANCHISE HUB")) SceneNavigator.Load(Hub); return; }
            var b=c.franchise.branding;
            GUILayout.Label("YOUR FRANCHISE",GUI.skin.box); GUILayout.Label(b.franchiseName+" ("+b.shortName+")");
            GUILayout.Label("City: "+b.city+"   |   Home: "+b.homeGroundName);
            GUILayout.Label("Career: "+c.careerName);
            RenderSquad(c);
            RenderPlayingXI(c);
            PlayingXIValidationResult readiness = FrontEndTeamSelectionPolicy.ValidateForMatchSetup(saves.LoadCareer(c.careerId));
            GUILayout.Label(readiness.IsValid
                ? "MATCH READY  •  Valid saved Playing XI"
                : "MATCH NOT READY  •  " + string.Join(" ", readiness.Errors), GUI.skin.box);
            GUI.enabled = readiness.IsValid;
            if(GUILayout.Button("CONTINUE TO MATCH SETUP",GUILayout.Height(50)))
                SceneNavigator.Load(Setup);
            GUI.enabled = true;
            if(GUILayout.Button("CHANGE CAREER")) SceneNavigator.Load(Hub);
        }
        private void RenderPlayingXI(CareerSave career)
        {
            if (career == null) return;
            if (!string.Equals(xiCareerId, career.careerId, StringComparison.Ordinal))
            {
                xiCareerId = career.careerId;
                selectedXiIds.Clear();
                captainId = wicketKeeperId = openingStrikerId = openingNonStrikerId = openingBowlerId = "";
                PlayingXISelection saved = playingXI.Load(career.careerId);
                if (saved != null)
                {
                    selectedXiIds.AddRange(saved.playerIds);
                    captainId = saved.captainId;
                    wicketKeeperId = saved.wicketKeeperId;
                    openingStrikerId = saved.openingStrikerId;
                    openingNonStrikerId = saved.openingNonStrikerId;
                    openingBowlerId = saved.openingBowlerId;
                }
            }

            List<PlayerRecord> squad = squads.GetSquad(career.careerId);
            selectedXiIds.RemoveAll(id => squad.Find(p => p != null && p.playerId == id) == null);
            ClearInvalidAssignments();
            GUILayout.Space(14);
            GUILayout.Label("PLAYING XI SELECTION", GUI.skin.box);
            GUILayout.Label("Choose exactly 11 contracted players. The four-overseas-player limit is checked when saving.");
            if (squad.Count == 0)
                GUILayout.Label("Register players above before selecting your Playing XI.");

            int selectedCount = 0;
            for (int i = 0; i < squad.Count; i++)
            {
                PlayerRecord player = squad[i];
                bool selected = selectedXiIds.Contains(player.playerId);
                bool next = GUILayout.Toggle(selected,
                    player.displayName + "  •  " + player.role + "  •  " + player.countryCode +
                    (player.condition != null && player.condition.injuryStatus == PlayerInjuryStatus.Injured ? "  •  INJURED" : ""));
                if (next && !selected)
                {
                    if (selectedXiIds.Count < PlayingXISelectionPolicy.RequiredPlayers)
                        selectedXiIds.Add(player.playerId);
                    else
                        message = "The Playing XI can contain only 11 players.";
                }
                else if (!next && selected)
                {
                    selectedXiIds.Remove(player.playerId);
                    ClearInvalidAssignments();
                }
            }
            selectedCount = selectedXiIds.Count;
            GUILayout.Label("Selected: " + selectedCount + "/11", GUI.skin.box);

            List<PlayerRecord> chosen = new List<PlayerRecord>();
            foreach (PlayerRecord player in squad)
                if (selectedXiIds.Contains(player.playerId)) chosen.Add(player);
            if (chosen.Count > 0)
            {
                captainId = AssignmentField("Captain", chosen, captainId, false);
                wicketKeeperId = AssignmentField("Wicketkeeper", chosen, wicketKeeperId, false);
                openingStrikerId = AssignmentField("Opening striker", chosen, openingStrikerId, false);
                openingNonStrikerId = AssignmentField("Opening non-striker", chosen, openingNonStrikerId, false);
                openingBowlerId = AssignmentField("Opening bowler", chosen, openingBowlerId, true);
            }
            else
            {
                GUILayout.Label("Select players to assign match roles.");
            }

            if (GUILayout.Button("VALIDATE & SAVE PLAYING XI", GUILayout.Height(48)))
            {
                var selection = new PlayingXISelection
                {
                    playerIds = new List<string>(selectedXiIds),
                    captainId = captainId,
                    wicketKeeperId = wicketKeeperId,
                    openingStrikerId = openingStrikerId,
                    openingNonStrikerId = openingNonStrikerId,
                    openingBowlerId = openingBowlerId
                };
                PlayingXIValidationResult result = playingXI.Save(career.careerId, selection);
                message = result.IsValid
                    ? "Playing XI validated and saved successfully."
                    : "Playing XI validation: " + string.Join(" ", result.Errors);
                if (result.IsValid) activeCareer = saves.LoadCareer(career.careerId);
            }
            if (career.playingXI != null && selectedCount == 11)
                GUILayout.Label("A saved Playing XI is available for this career.");
        }

        private string AssignmentField(string label, List<PlayerRecord> players, string currentId, bool bowlingOnly)
        {
            List<PlayerRecord> options = new List<PlayerRecord>();
            foreach (PlayerRecord player in players)
                if (!bowlingOnly || PlayingXISelectionPolicy.CanBowl(player)) options.Add(player);
            GUILayout.Label(label);
            if (options.Count == 0)
            {
                GUILayout.Label(bowlingOnly ? "No available bowling-capable player selected." : "No selected players available.");
                return "";
            }
            string[] labels = new string[options.Count + 1];
            labels[0] = "Unassigned";
            int selectedIndex = 0;
            for (int i = 0; i < options.Count; i++)
            {
                labels[i + 1] = options[i].displayName;
                if (options[i].playerId == currentId) selectedIndex = i + 1;
            }
            int nextIndex = GUILayout.SelectionGrid(selectedIndex, labels, 2);
            return nextIndex > 0 && nextIndex <= options.Count ? options[nextIndex - 1].playerId : "";
        }

        private void ClearInvalidAssignments()
        {
            if (!selectedXiIds.Contains(captainId)) captainId = "";
            if (!selectedXiIds.Contains(wicketKeeperId)) wicketKeeperId = "";
            if (!selectedXiIds.Contains(openingStrikerId)) openingStrikerId = "";
            if (!selectedXiIds.Contains(openingNonStrikerId)) openingNonStrikerId = "";
            if (!selectedXiIds.Contains(openingBowlerId)) openingBowlerId = "";
        }

        private void RenderSquad(CareerSave career)
        {
            GUILayout.Space(10);
            List<PlayerRecord> squad=squads.GetSquad(career.careerId);
            int overseasCount = 0;
            foreach (PlayerRecord registered in squad)
                if (registered != null && PlayerEligibilityPolicy.CountsAsOverseas(registered.countryCode, "IND"))
                    overseasCount++;
            GUILayout.Label("CAREER SQUAD  (" + squad.Count + "/25)", GUI.skin.box);
            GUILayout.Label((25 - squad.Count) + " squad slots remaining  •  " +
                overseasCount + "/8 overseas players");
            if (squad.Count >= CareerSquadService.DefaultMaximumSquadSize)
                GUILayout.Label("SQUAD FULL — release a player before registering another.", GUI.skin.box);
            if(squad.Count==0) GUILayout.Label("No players registered. Add players using verified roster information; entries are stored locally.");
            foreach(PlayerRecord player in squad)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label(player.displayName+"  •  "+player.role+"  •  "+player.countryCode);
                if(GUILayout.Button("RELEASE",GUILayout.Width(90))) { squads.ReleasePlayer(career.careerId,player.playerId); activeCareer=saves.LoadCareer(career.careerId); message="Released "+player.displayName+" from the active squad."; }
                GUILayout.EndHorizontal();
            }
        }

        private void PlayerRegistrationScreen()
        {
            CareerSave career = SelectedCareer();
            if (career == null)
            {
                GUILayout.Label("No active franchise selected.");
                if (GUILayout.Button("RETURN TO FRANCHISE HUB", GUILayout.Height(48f)))
                    SceneNavigator.Load(Hub);
                return;
            }
            List<PlayerRecord> squad = squads.GetSquad(career.careerId);
            GUILayout.Label("REGISTER PLAYER", GUI.skin.box);
            GUILayout.Label("CAREER SQUAD  (" + squad.Count + "/25)");
            if (squad.Count >= CareerSquadService.DefaultMaximumSquadSize)
            {
                GUILayout.Label("SQUAD FULL — release a player before registering another.", GUI.skin.box);
                return;
            }
            GUILayout.Space(4f);
            playerName=CompactField("Player name",playerName);
            countryCode=CompactField("Country code",countryCode);
            countryName=CompactField("Country name",countryName);
            playerAge=CompactField("Age (16–50)",playerAge);
            playerSalary=CompactField("Contract salary",playerSalary);
            string[] roles=Enum.GetNames(typeof(PlayerRole));
            GUILayout.Label("PLAYER ROLE");
            playerRoleIndex=GUILayout.SelectionGrid(Mathf.Clamp(playerRoleIndex,0,roles.Length-1),roles,2,
                GUILayout.Height(Mathf.Clamp(roles.Length * 25f, 50f, 100f)));
            GUILayout.Label("Use verified roster information. Saved locally to this franchise.");
            GUI.enabled = squad.Count < CareerSquadService.DefaultMaximumSquadSize;
            if(GUILayout.Button("REGISTER PLAYER",GUILayout.Height(54f))) AddPlayer(career);
            GUI.enabled = true;
        }
        private static string CompactField(string label, string value)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, GUILayout.Width(118f), GUILayout.Height(40f));
            string next = GUILayout.TextField(value ?? "", GUILayout.Height(40f), GUILayout.ExpandWidth(true));
            GUILayout.EndHorizontal();
            return next;
        }

        private void AddPlayer(CareerSave career)
        {
            try
            {
                int age; long salary;
                if(!int.TryParse(playerAge,out age) || !long.TryParse(playerSalary,out salary))
                { message="Enter a valid age and whole-number contract salary."; return; }
                CareerSquadResult result=squads.CreateAndRegisterPlayer(career.careerId,playerName,countryCode,countryName,age,
                    (PlayerRole)playerRoleIndex,salary,1);
                if(!result.Success) { message=string.Join(" ",result.Errors); return; }
                activeCareer=saves.LoadCareer(career.careerId);
                playerName=""; message="Player registered and saved to this career.";
                showPlayerRegistration = false;
            }
            catch(Exception ex)
            {
                message = "Registration could not be saved: " + ex.Message;
            }
        }
        private void MatchSetup()
        {
            Refresh();
            GUILayout.Label("MATCH SETUP");
            CareerSave home = SelectedCareer();
            if (home == null)
            {
                GUILayout.Label("Select a saved franchise first.");
                if (GUILayout.Button("TEAM SELECTION")) SceneNavigator.Load(Teams);
                return;
            }
            if (FrontEndMatchSetupPolicy.ShouldResetOpponentSelection(matchSetupHomeCareerId, home.careerId))
            {
                matchSetupHomeCareerId = home.careerId;
                opponentCareerId = "";
            }
            GUILayout.Label("HOME TEAM: " + home.franchise.branding.franchiseName);
            PlayingXIValidationResult homeReadiness = FrontEndTeamSelectionPolicy.ValidateForMatchSetup(home);
            if (!homeReadiness.IsValid)
            {
                GUILayout.Label("HOME TEAM NOT READY: " + string.Join(" ", homeReadiness.Errors), GUI.skin.box);
                if (GUILayout.Button("RETURN TO TEAM SELECTION", GUILayout.Height(48)))
                    SceneNavigator.Load(Teams);
                return;
            }
            GUILayout.Label("INNINGS FORMAT");
            GUILayout.BeginHorizontal(); Format(5); Format(10); Format(20); GUILayout.EndHorizontal();
            MatchRuleset rules = FrontEndMatchSetupPolicy.CreateRuleset(selectedOvers);
            GUILayout.Label(selectedOvers + " overs per innings  •  " + rules.maxOversPerBowler +
                " overs maximum per bowler");
            GUILayout.Label("Bowling quota: 5 overs = 1, 10 overs = 2, 20 overs = 4 per bowler.");
            GUILayout.Label("TOSS / BATTING ORDER", GUI.skin.box);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button((homeBatsFirst ? "✓ " : "") + "HOME BATS FIRST", GUILayout.Height(42)))
                homeBatsFirst = true;
            if (GUILayout.Button((!homeBatsFirst ? "✓ " : "") + "OPPONENT BATS FIRST", GUILayout.Height(42)))
                homeBatsFirst = false;
            GUILayout.EndHorizontal();

            GUILayout.Space(12);
            GUILayout.Label("SELECT LOCAL OPPONENT", GUI.skin.box);
            int eligibleOpponents = 0;
            foreach (CareerSave candidate in careers)
            {
                if (!FrontEndMatchSetupPolicy.IsEligibleOpponent(home, candidate))
                    continue;
                eligibleOpponents++;
                bool selected = opponentCareerId == candidate.careerId;
                if (GUILayout.Button((selected ? "✓ " : "") +
                    candidate.franchise.branding.franchiseName + "  •  " + candidate.careerName,
                    GUILayout.Height(42)))
                    opponentCareerId = candidate.careerId;
            }
            if (eligibleOpponents == 0)
                GUILayout.Label("No opponent career has a valid saved Playing XI yet. Create another local franchise and register its squad.");

            CareerSave opponent = careers.Find(x => x != null && x.careerId == opponentCareerId);
            if (opponent != null)
            {
                GUILayout.Label("OPPONENT: " + opponent.franchise.branding.franchiseName, GUI.skin.box);
                GUILayout.Label("Both teams must have 11 valid contracted players and all five starting roles assigned.");
            }
            else
            {
                GUILayout.Label("Choose a second saved career with a valid Playing XI.");
            }

            MatchBootstrapResult preview = opponent == null
                ? null : MatchBootstrapService.Create(home, opponent, selectedOvers, homeBatsFirst);
            if (preview != null && !preview.IsValid)
                GUILayout.Label(string.Join(" ", preview.Errors), GUI.skin.box);

            if (GUILayout.Button("VALIDATE TEAMS & START OFFLINE MATCH", GUILayout.Height(54)))
            {
                MatchBootstrapResult result = MatchBootstrapService.Create(home, opponent, selectedOvers, homeBatsFirst);
                if (!result.IsValid)
                {
                    message = string.Join(" ", result.Errors);
                    return;
                }
                MatchBootstrapContext.Set(result.Data);
                SceneNavigator.Load(Preview);
            }
            if (GUILayout.Button("BACK TO TEAM SELECTION")) SceneNavigator.Load(Teams);
        }
        private void StadiumPreview()
        {
            GUILayout.Label("STADIUM / OFFLINE MATCH");
            MatchBootstrapData data = MatchBootstrapContext.Current;
            GUILayout.Label(data == null
                ? "No validated match setup is loaded. Return to Match Setup and select two valid teams."
                : data.firstBattingTeamName + " vs " + data.secondBattingTeamName +
                  "  •  " + data.oversPerInnings + " overs per innings");
            GUILayout.Label("The scene bridge initializes the coordinator from both saved Playing XIs.");
            if(GUILayout.Button("RETURN TO MATCH SETUP",GUILayout.Height(48))) SceneNavigator.Load(Setup);
            if(GUILayout.Button("MAIN MENU")) SceneNavigator.Load("IPLLegends_MainMenu");
        }
        private void Format(int value) { if(GUILayout.Button((selectedOvers==value?"✓ ":"")+value+" OVERS",GUILayout.Height(46))) selectedOvers=value; }
        private static string Field(string label,string value) { GUILayout.Label(label); return GUILayout.TextField(value??"",GUILayout.Height(34)); }
        private void CreateCareer()
        {
            try {
                var branding=new FranchiseBranding { franchiseName=franchiseName, shortName=shortName, city=city,
                    homeGroundId=groundId, homeGroundName=groundName, homeGroundCity=city };
                FranchiseRecord franchise=FranchiseService.CreateFranchise(branding,1000000000L,800000000L,100000000L,FranchiseAcquisitionType.Created);
                CareerSave career=saves.CreateCareer(careerName,GameMode.FranchiseAuction,"IPL-2026",franchise);
                selectedCareerId=career.careerId; activeCareer=career; Refresh(); SceneNavigator.Load(Teams);
            } catch(Exception ex) { message="Could not save career: "+ex.Message; }
        }
        private void Refresh() { try { careers=saves.ListCareers(); } catch(Exception ex) { message="Career save error: "+ex.Message; } if(careers==null) careers=new List<CareerSave>(); }
        private CareerSave SelectedCareer() { if(activeCareer!=null && activeCareer.careerId==selectedCareerId) return activeCareer; activeCareer=LoadSelectedCareer(); return activeCareer; }
        private CareerSave LoadSelectedCareer() { if(string.IsNullOrEmpty(selectedCareerId)) return null; try{return saves.LoadCareer(selectedCareerId);}catch(Exception ex){message=ex.Message;return null;} }
    }
}