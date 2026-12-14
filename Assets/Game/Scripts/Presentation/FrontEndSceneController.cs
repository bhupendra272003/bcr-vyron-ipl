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
using IPLLegends.Tournament;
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
    }

    /// <summary>Stable labels and descriptions for the two offline game modes.</summary>
    public static class FrontEndGameModePolicy
    {
        public static string GetTitle(GameMode mode)
        {
            return mode == GameMode.FranchiseAuction
                ? "FRANCHISE OWNER / PLAYER AUCTION"
                : "DIRECT TOURNAMENT";
        }

        public static string GetDescription(GameMode mode)
        {
            return mode == GameMode.FranchiseAuction
                ? "Build your franchise, manage its purse and assemble a squad through player signings."
                : "Skip the auction. Choose a franchise, manage its squad and Playing XI, then play the offline tournament.";
        }
    }

    /// <summary>Single source for the user-facing BCR GROUP brand identity.</summary>
    public static class FrontEndBrandingIdentity
    {
        public const string GameTitle = "BCR'S IPL";
        public const string CompanyName = "BCR GROUP";
        public const string Tagline = "A Cricket Franchise Experience";
        public const string LogoResourceName = "BCRGroupLogo";

        public static Texture2D LoadOfficialLogo()
        {
            return Resources.Load<Texture2D>(LogoResourceName);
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
        private static string selectedDirectTournamentSeasonId = "";
        private static int selectedOvers = 20;
        private static GameMode selectedGameMode = GameMode.FranchiseAuction;
        private bool showModeSelection;
        private bool showGraphicsSettings;
        private string opponentCareerId = "";
        private bool homeBatsFirst = true;
        private readonly CareerSaveService saves = new CareerSaveService();
        private CareerSquadService squads;
        private PlayingXISelectionService playingXI;
        private AuctionRoomPanel auctionPanel;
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
        private int lastTouchScrollFrame = -1;
        private string message = "";
        private Texture2D officialLogo;

        private void Start()
        {
            officialLogo = FrontEndBrandingIdentity.LoadOfficialLogo();
            if (officialLogo == null)
                Debug.LogError("Official BCRGroupLogo resource is missing from the front-end.", this);
            squads = new CareerSquadService(saves);
            playingXI = new PlayingXISelectionService(saves);
            auctionPanel = GetComponent<AuctionRoomPanel>();
            if (auctionPanel == null) auctionPanel = gameObject.AddComponent<AuctionRoomPanel>();
            Refresh();
            activeCareer = LoadSelectedCareer();
        }
        private bool showPlayerRegistration;
        private bool showAuctionSetup;
        private bool showDirectTradeWindow;
        private readonly List<FranchiseBranding> auctionOpponents = new List<FranchiseBranding>();
        private string tradePartnerCareerId = "";
        private string tradePlayerId = "";
        private string tradeOwnPlayerId = "";
        private string tradeCashAdjustmentText = "0";
        private string tradeFeeText = "1000000";
        private string lastRenderedPage = "";
        private static bool themeReady;

        private void Update()
        {
            if (!Input.GetKeyDown(KeyCode.Escape)) return;
            if (auctionPanel != null && auctionPanel.IsVisible)
            {
                auctionPanel.Hide();
                message = "Returned to career management.";
                return;
            }
            string page = SceneManager.GetActiveScene().name;
            if (page == Teams && showPlayerRegistration)
            {
                showPlayerRegistration = false;
                message = "";
                return;
            }
            if (page == Teams && showAuctionSetup)
            {
                showAuctionSetup = false;
                message = "";
                return;
            }
            if (page == Teams) SceneNavigator.Load(Hub);
            else if (page == Setup) SceneNavigator.Load(Teams);
            else if (page == Hub) SceneNavigator.Load("IPLLegends_MainMenu");
            else if (page == Preview) SceneNavigator.Load(Setup);
        }
        private static Texture2D panelTexture, buttonTexture, buttonHoverTexture, fieldTexture, accentTexture;
        private void OnGUI()
        {
            // The auction panel owns the full interaction surface while active.
            if (auctionPanel != null && auctionPanel.IsVisible) return;
            ApplyVisualTheme();
            Rect safe = Screen.safeArea;
            float left = safe.xMin + 12f;
            float top = Screen.height - safe.yMax + 10f;
            float width = Mathf.Max(1f, safe.width - 24f);
            float height = Mathf.Max(1f, safe.height - 20f);
            Rect frame = new Rect(left, top, width, height);
            string page = SceneManager.GetActiveScene().name;
            if (!string.Equals(lastRenderedPage, page, StringComparison.Ordinal))
            {
                scroll = Vector2.zero;
                lastRenderedPage = page;
                // Never carry a registration overlay across careers or game modes.
                if (page != Teams)
                {
                    showPlayerRegistration = false;
                    showAuctionSetup = false;
                }
            }

            // Direct Tournament is roster-complete by design. A stale UI flag must
            // never expose the manual registration form in this mode.
            CareerSave pageCareer = page == Teams ? SelectedCareer() : null;
            if (pageCareer != null && pageCareer.gameMode == GameMode.DirectTournament)
                showPlayerRegistration = false;

            // Fixed brand header; only the content region scrolls.
            Rect header = new Rect(frame.x, frame.y, frame.width, 104f);
            GUI.Box(header, GUIContent.none, GUI.skin.box);
            if (officialLogo != null)
                GUI.DrawTexture(new Rect(header.x + 12f, header.y + 10f, 76f, 76f), officialLogo, ScaleMode.ScaleToFit, true);
            GUI.Label(new Rect(header.x + 96f, header.y + 18f, header.width - 108f, 34f),
                FrontEndBrandingIdentity.GameTitle, FrontEndUiStyles.title);
            GUI.Label(new Rect(header.x + 98f, header.y + 52f, header.width - 110f, 22f),
                FrontEndBrandingIdentity.CompanyName + "  •  " + FrontEndBrandingIdentity.Tagline, FrontEndUiStyles.subtitle);

            float footerHeight = page == Teams ? 76f : 0f;
            Rect content = new Rect(frame.x, frame.y + 112f, frame.width,
                Mathf.Max(100f, frame.height - 120f - footerHeight));
            ApplyMobileScrollInput(content);
            GUILayout.BeginArea(content);
            scroll = GUILayout.BeginScrollView(scroll, false, true);
            GUILayout.Space(10f);
            if (page == "IPLLegends_MainMenu") MainMenu();
            else if (page == Hub) FranchiseHub();
            else if (page == Teams && showPlayerRegistration) PlayerRegistrationScreen();
            else if (page == Teams && showDirectTradeWindow) DirectTournamentTradeWindow();
            else if (page == Teams) TeamSelection();
            else if (page == Setup) MatchSetup();
            else StadiumPreview();
            if (!string.IsNullOrEmpty(message))
                GUILayout.Label(message, FrontEndUiStyles.notice, GUILayout.MinHeight(44f));
            GUILayout.EndScrollView();
            GUILayout.EndArea();

            if (page == Teams)
            {
                Rect footer = new Rect(frame.x, frame.y + frame.height - 70f, frame.width, 70f);
                GUI.Box(footer, GUIContent.none, GUI.skin.box);
                if (showPlayerRegistration)
                {
                    float gap = 10f, half = (footer.width - gap - 24f) * 0.5f;
                    if (GUI.Button(new Rect(footer.x + 10f, footer.y + 10f, half, 50f), "BACK TO SQUAD", FrontEndUiStyles.secondaryButton))
                    { showPlayerRegistration = false; message = ""; }
                    if (GUI.Button(new Rect(footer.x + 14f + half, footer.y + 10f, half, 50f), "REGISTER PLAYER", FrontEndUiStyles.primaryButton))
                        AddPlayer(SelectedCareer());
                }
                else
                {
                    if (GUI.Button(new Rect(footer.x + 10f, footer.y + 10f, footer.width - 20f, 50f),
                        "CONTINUE TO MATCH SETUP", FrontEndUiStyles.primaryButton))
                        ContinueToMatchSetup();
                }
            }
        }

        private void ApplyMobileScrollInput(Rect viewport)
        {
            // Handle the editor mouse wheel on its own IMGUI event.
            if (Event.current != null && Event.current.type == EventType.ScrollWheel)
            {
                Vector2 mouse = Event.current.mousePosition;
                if (viewport.Contains(mouse))
                {
                    scroll.y = Mathf.Max(0f, scroll.y + Event.current.delta.y * 24f);
                    Event.current.Use();
                }
                return;
            }

            // IMGUI can invoke OnGUI several times per frame (Layout, Repaint, etc.).
            // Apply each touch delta once per rendered frame to avoid multiplying scroll speed.
            if (Input.touchCount <= 0 || Event.current == null ||
                Event.current.type != EventType.Repaint || lastTouchScrollFrame == Time.frameCount)
                return;

            lastTouchScrollFrame = Time.frameCount;
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch touch = Input.GetTouch(i);
                Vector2 guiPoint = new Vector2(touch.position.x, Screen.height - touch.position.y);
                if (!viewport.Contains(guiPoint) || touch.phase != TouchPhase.Moved) continue;
                scroll.y = Mathf.Max(0f, scroll.y + touch.deltaPosition.y);
            }
        }

        private static void ApplyVisualTheme()
        {
            if (themeReady) return;
            themeReady = true;
            panelTexture = MakeTexture(new Color(0.035f, 0.055f, 0.085f, 0.98f));
            buttonTexture = MakeTexture(new Color(0.12f, 0.17f, 0.23f, 1f));
            buttonHoverTexture = MakeTexture(new Color(0.18f, 0.25f, 0.32f, 1f));
            fieldTexture = MakeTexture(new Color(0.075f, 0.10f, 0.14f, 1f));
            accentTexture = MakeTexture(new Color(0.72f, 0.55f, 0.22f, 1f));
            GUI.skin.box.normal.background = panelTexture;
            GUI.skin.box.border = new RectOffset(12, 12, 12, 12);
            GUI.skin.box.padding = new RectOffset(14, 14, 12, 12);
            GUI.skin.label.normal.textColor = new Color(0.91f, 0.93f, 0.96f);
            GUI.skin.label.fontSize = 17;
            GUI.skin.label.wordWrap = true;
            GUI.skin.button.normal.background = buttonTexture;
            GUI.skin.button.hover.background = buttonHoverTexture;
            GUI.skin.button.active.background = accentTexture;
            GUI.skin.button.normal.textColor = Color.white;
            GUI.skin.button.hover.textColor = Color.white;
            GUI.skin.button.fontSize = 17;
            GUI.skin.button.fontStyle = FontStyle.Bold;
            GUI.skin.button.padding = new RectOffset(12, 12, 12, 12);
            GUI.skin.textField.normal.background = fieldTexture;
            GUI.skin.textField.focused.background = fieldTexture;
            GUI.skin.textField.normal.textColor = Color.white;
            GUI.skin.textField.fontSize = 18;
            GUI.skin.textField.padding = new RectOffset(12, 12, 10, 10);
            GUI.skin.toggle.normal.textColor = Color.white;
            GUI.skin.toggle.fontSize = 16;
            FrontEndUiStyles.Build();
        }

        private static Texture2D MakeTexture(Color color)
        {
            Texture2D texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            texture.hideFlags = HideFlags.HideAndDontSave;
            texture.SetPixel(0, 0, color);
            texture.Apply();
            return texture;
        }

        private void PlayerRegistrationScreen()
        {
            CareerSave career = SelectedCareer();
            if (career == null) { GUILayout.Label("Select a valid saved franchise first."); return; }
            int count = squads.GetSquad(career.careerId).Count;
            GUILayout.Label("PLAYER REGISTRATION", FrontEndUiStyles.sectionTitle);
            GUILayout.Label("Add a player to " + career.franchise.branding.franchiseName + ". Your entry is saved locally.");
            GUILayout.Label("SQUAD CAPACITY  " + count + " / 25", FrontEndUiStyles.pill);
            playerName = Field("Player name", playerName);
            countryCode = Field("Country code (e.g. IND)", countryCode);
            countryName = Field("Country name", countryName);
            playerAge = Field("Age (16–50)", playerAge);
            playerSalary = Field("Contract salary (whole currency units)", playerSalary);
            string[] roles = Enum.GetNames(typeof(PlayerRole));
            GUILayout.Label("PLAYER ROLE", FrontEndUiStyles.fieldLabel);
            playerRoleIndex = GUILayout.SelectionGrid(Mathf.Clamp(playerRoleIndex, 0, roles.Length - 1), roles, 2);
            GUILayout.Label("Use accurate player details from a roster/source you are entitled to use.", FrontEndUiStyles.muted);
        }

        private void ContinueToMatchSetup()
        {
            CareerSave c = SelectedCareer();
            CareerSave latest = c == null ? null : saves.LoadCareer(c.careerId);
            if (latest == null)
            {
                message = "Select a valid franchise before continuing.";
                return;
            }
            SquadCompositionResult squad = SquadCompositionPolicy.ValidateComplete(latest.squad);
            if (!squad.IsValid)
            {
                message = "Complete a valid 18–25 player squad first: " + string.Join(" ", squad.Errors);
                return;
            }
            PlayingXIValidationResult xi = PlayingXISelectionPolicy.Validate(latest, latest.playingXI);
            if (xi.IsValid) SceneNavigator.Load(Setup);
            else message = "Save a valid Playing XI before continuing: " + string.Join(" ", xi.Errors);
        }
        private void MainMenu()
        {
            GUILayout.Space(8f);
            GUILayout.BeginVertical(GUI.skin.box);
            GUILayout.Label("WELCOME TO BCR'S IPL", FrontEndUiStyles.sectionTitle);
            GUILayout.Label("Build your squad. Lead your team. Win the championship.", FrontEndUiStyles.muted);
            GUILayout.Space(8f);
            if (GUILayout.Button("▶  CONTINUE CAREER", FrontEndUiStyles.primaryButton, GUILayout.Height(58f)))
            {
                Refresh();
                if (careers.Count > 0)
                {
                    selectedCareerId = careers[0].careerId;
                    selectedGameMode = careers[0].gameMode;
                    SceneNavigator.Load(Teams);
                }
                else
                {
                    message = "No saved career yet. Start a new game below.";
                    showModeSelection = true;
                }
            }
            if (GUILayout.Button(showModeSelection ? "CLOSE GAME MODES" : "＋  NEW GAME", FrontEndUiStyles.secondaryButton, GUILayout.Height(52f)))
                showModeSelection = !showModeSelection;
            GUILayout.EndVertical();

            if (showModeSelection) ModeSelection();

            GUILayout.Space(12f);
            GUILayout.BeginVertical(GUI.skin.box);
            GUILayout.Label("DEVICE & PERFORMANCE", FrontEndUiStyles.sectionTitle);
            GUILayout.Label("Choose the visual preset that suits your phone.", FrontEndUiStyles.muted);
            if (GUILayout.Button(showGraphicsSettings ? "HIDE GRAPHICS SETTINGS" : "GRAPHICS SETTINGS", FrontEndUiStyles.secondaryButton, GUILayout.Height(46f)))
                showGraphicsSettings = !showGraphicsSettings;
            if (showGraphicsSettings) RenderGraphicsSettings();
            GUILayout.EndVertical();
        }

        private void RenderGraphicsSettings()
        {
            GUILayout.Label("VISUAL QUALITY", FrontEndUiStyles.sectionTitle);
            GUILayout.Label("Choose a preset for your phone. High uses longer shadows and more detail; Low prioritizes smoother play and battery.");
            MobileGraphicsPreset current = MobileGraphicsQuality.Current;
            GUILayout.BeginHorizontal();
            if (GUILayout.Button((current == MobileGraphicsPreset.Low ? "✓ " : "") + "LOW", GUILayout.Height(48)))
                MobileGraphicsQuality.Apply(MobileGraphicsPreset.Low);
            if (GUILayout.Button((current == MobileGraphicsPreset.Balanced ? "✓ " : "") + "BALANCED", GUILayout.Height(48)))
                MobileGraphicsQuality.Apply(MobileGraphicsPreset.Balanced);
            if (GUILayout.Button((current == MobileGraphicsPreset.High ? "✓ " : "") + "HIGH", GUILayout.Height(48)))
                MobileGraphicsQuality.Apply(MobileGraphicsPreset.High);
            GUILayout.EndHorizontal();
            GUILayout.Label("Active preset: " + current + "  •  Target " +
                (current == MobileGraphicsPreset.Low ? "30" : current == MobileGraphicsPreset.High ? "60" : "45") + " FPS");
            GUILayout.Label("High preset may reduce frame rate or increase heat on entry-level devices.", FrontEndUiStyles.muted);
        }
        private void ModeSelection()
        {
            GUILayout.Space(10f);
            GUILayout.BeginVertical(GUI.skin.box);
            GUILayout.Label("CHOOSE YOUR CAREER", FrontEndUiStyles.sectionTitle);
            GUILayout.Label("Two ways to take your team to the title.", FrontEndUiStyles.muted);
            GUILayout.Space(8f);
            if (GUILayout.Button("DIRECT TOURNAMENT", FrontEndUiStyles.primaryButton, GUILayout.Height(60f)))
            {
                selectedGameMode = GameMode.DirectTournament;
                SceneNavigator.Load(Hub);
            }
            GUILayout.Label("Pick one of the 10 fixed teams. No player auction.", FrontEndUiStyles.muted);
            GUILayout.Space(8f);
            if (GUILayout.Button("PLAYER AUCTION", FrontEndUiStyles.secondaryButton, GUILayout.Height(60f)))
            {
                selectedGameMode = GameMode.FranchiseAuction;
                SceneNavigator.Load(Hub);
            }
            GUILayout.Label("Pick one of the same 10 teams and build its squad through AI bidding.", FrontEndUiStyles.muted);
            GUILayout.EndVertical();
        }

        private void FranchiseHub()
        {
            GUILayout.Space(6f);
            GUILayout.BeginVertical(GUI.skin.box);
            GUILayout.Label(FrontEndGameModePolicy.GetTitle(selectedGameMode), FrontEndUiStyles.sectionTitle);
            GUILayout.Label(FrontEndGameModePolicy.GetDescription(selectedGameMode), FrontEndUiStyles.muted);
            GUILayout.EndVertical();

            if (selectedGameMode == GameMode.DirectTournament)
            {
                GUILayout.Space(8f);
                GUILayout.BeginVertical(GUI.skin.box);
                GUILayout.Label("DIRECT TOURNAMENT", FrontEndUiStyles.sectionTitle);
                GUILayout.Label("10 fixed franchises  •  18–25 player squads  •  max 8 overseas  •  at least 1 Associate player", FrontEndUiStyles.muted);
                GUILayout.Space(8f);
                if (GUILayout.Button("START NEW TOURNAMENT", FrontEndUiStyles.primaryButton, GUILayout.Height(56f)))
                    CreateDirectTournament();
                GUILayout.EndVertical();
            }
            else
            {
                GUILayout.Space(8f);
                GUILayout.BeginVertical(GUI.skin.box);
                GUILayout.Label("SELECT YOUR TEAM", FrontEndUiStyles.sectionTitle);
                GUILayout.Label("Choose one existing franchise. Custom franchise creation is disabled.", FrontEndUiStyles.muted);
                foreach (FranchiseBranding team in FixedFranchiseCatalog.GetAll())
                {
                    GUILayout.BeginVertical(GUI.skin.box);
                    GUILayout.Label(team.franchiseName, FrontEndUiStyles.sectionTitle);
                    GUILayout.Label(team.city + "  •  " + team.homeGroundName, FrontEndUiStyles.muted);
                    if (GUILayout.Button("SELECT " + team.shortName, FrontEndUiStyles.secondaryButton, GUILayout.Height(46f)))
                        SelectOrCreateFixedAuctionCareer(team);
                    GUILayout.EndVertical();
                }
                GUILayout.EndVertical();
            }

            GUILayout.Space(12f);
            GUILayout.BeginVertical(GUI.skin.box);
            GUILayout.Label("SAVED CAREERS", FrontEndUiStyles.sectionTitle);
            if (careers.Count == 0) GUILayout.Label("No saved careers yet.", FrontEndUiStyles.muted);
            foreach (var c in careers)
            {
                if (c == null || c.franchise == null || c.franchise.branding == null) continue;
                if (GUILayout.Button(c.careerName + "  •  " + c.franchise.branding.franchiseName, FrontEndUiStyles.secondaryButton, GUILayout.Height(46f)))
                {
                    selectedCareerId = c.careerId;
                    selectedGameMode = c.gameMode;
                    activeCareer = c;
                    SceneNavigator.Load(Teams);
                }
            }
            if (GUILayout.Button("BACK TO MAIN MENU", FrontEndUiStyles.secondaryButton, GUILayout.Height(44f)))
                SceneNavigator.Load("IPLLegends_MainMenu");
            GUILayout.EndVertical();
        }
        private void TeamSelection()
        {
            GUILayout.Label("TEAM SELECTION");
            CareerSave c=SelectedCareer();
            if (c == null && selectedGameMode == GameMode.DirectTournament &&
                !string.IsNullOrWhiteSpace(selectedDirectTournamentSeasonId))
            {
                GUILayout.Label("CHOOSE YOUR FRANCHISE", GUI.skin.box);
                GUILayout.Label("Select the team you want to manage before opening its squad and Playing XI.");
                foreach (CareerSave team in careers)
                {
                    if (team == null || team.gameMode != GameMode.DirectTournament ||
                        !string.Equals(team.seasonId, selectedDirectTournamentSeasonId, StringComparison.Ordinal) ||
                        team.franchise == null || team.franchise.branding == null) continue;
                    string label = team.franchise.branding.franchiseName + "  •  " +
                        team.franchise.branding.city + "  •  " + team.franchise.branding.homeGroundName;
                    if (GUILayout.Button(label, GUILayout.Height(54)))
                    {
                        selectedCareerId = team.careerId;
                        activeCareer = team;
                        opponentCareerId = "";
                        showDirectTradeWindow = false;
                        message = "Selected " + team.franchise.branding.franchiseName + ". Review its squad and Playing XI.";
                    }
                }
                if (GUILayout.Button("BACK TO FRANCHISE HUB")) SceneNavigator.Load(Hub);
                return;
            }
            if (c==null) { GUILayout.Label("Select a valid saved career first."); if(GUILayout.Button("FRANCHISE HUB")) SceneNavigator.Load(Hub); return; }
            var b=c.franchise.branding;
            GUILayout.Label("YOUR FRANCHISE",GUI.skin.box); GUILayout.Label(b.franchiseName+" ("+b.shortName+")");
            GUILayout.Label("City: "+b.city+"   |   Home: "+b.homeGroundName);
            GUILayout.Label("Career: "+c.careerName);
            if (c.gameMode == GameMode.DirectTournament)
            {
                if (GUILayout.Button("OPEN PRE-SEASON TRADE WINDOW", GUILayout.Height(48))) showDirectTradeWindow = true;
                GUILayout.Label("DIRECT TOURNAMENT — SQUAD MANAGEMENT", GUI.skin.box);
                GUILayout.Label("Players: " + (c.squad == null ? 0 : c.squad.Count) +
                    "  •  Playing XI: " + (c.playingXI == null || c.playingXI.playerIds == null ? 0 : c.playingXI.playerIds.Count) + "/11");
                GUILayout.Label("Manage your selected franchise squad here. Keep 18–25 contracted players, no more than 8 overseas (including Associate players), and at least 1 Associate player. Set your Playing XI before continuing.");
                GUILayout.Label("SELECT YOUR TEAM", GUI.skin.box);
                foreach (CareerSave team in careers)
                {
                    if (team == null || team.gameMode != GameMode.DirectTournament ||
                        !string.Equals(team.seasonId, c.seasonId, StringComparison.Ordinal) ||
                        team.franchise == null || team.franchise.branding == null) continue;
                    bool isSelected = team.careerId == c.careerId;
                    if (GUILayout.Button((isSelected ? "✓ " : "") + team.franchise.branding.franchiseName,
                        GUILayout.Height(42)))
                    {
                        selectedCareerId = team.careerId;
                        activeCareer = team;
                        opponentCareerId = "";
                        c = team;
                    }
                }
                RenderSquad(c);
                RenderPlayingXI(c);
            }
            else
            {
                RenderSquad(c);
                RenderPlayingXI(c);
            }
            // The fixed bottom action bar owns the primary Continue button.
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
            {
                if (bowlingOnly && (player == null || player.playerId == wicketKeeperId ||
                    (player.condition != null && player.condition.injuryStatus == PlayerInjuryStatus.Injured)))
                    continue;
                options.Add(player);
            }
            GUILayout.Label(label);
            if (options.Count == 0)
            {
                GUILayout.Label(bowlingOnly ? "Select a fit non-wicketkeeper from the Playing XI." : "No selected players available.");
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
            GUILayout.Space(10); GUILayout.Label("CAREER SQUAD  ("+(career.squad==null?0:career.squad.Count)+"/25)",GUI.skin.box);
            if (career.gameMode == GameMode.FranchiseAuction)
            {
                if (career.auction != null)
                {
                    if (GUILayout.Button("RESUME SAVED PLAYER AUCTION", FrontEndUiStyles.primaryButton, GUILayout.Height(50f)))
                        ResumeSavedAuction(career);
                }
                else if (GUILayout.Button("SET UP NEW PLAYER AUCTION", FrontEndUiStyles.primaryButton, GUILayout.Height(50f)))
                {
                    showAuctionSetup = !showAuctionSetup;
                    message = "";
                }

                if (showAuctionSetup)
                {
                    GUILayout.BeginVertical(GUI.skin.box);
                    GUILayout.Label("BCR FIXED-FRANCHISE AUCTION", FrontEndUiStyles.sectionTitle);
                    IList<FranchiseBranding> fixedOpponents =
                        FixedFranchiseCatalog.CreateAiOpponents(career.franchise.branding.shortName);
                    GUILayout.Label("Your team: " + career.franchise.branding.franchiseName);
                    GUILayout.Label("AI opponents: " + fixedOpponents.Count + "  •  Total franchises: " +
                        (fixedOpponents.Count + 1) + "/10");
                    foreach (FranchiseBranding opponent in fixedOpponents)
                        GUILayout.Label(opponent.shortName + "  •  " + opponent.franchiseName + " — " + opponent.city);
                    GUILayout.Label("No franchise creation or custom opponent setup. All ten teams come from the fixed BCR catalog.");
                    if (GUILayout.Button("START AUCTION WITH 10 FIXED FRANCHISES", FrontEndUiStyles.primaryButton, GUILayout.Height(50f)))
                        StartNewAuction(career);
                    if (GUILayout.Button("CANCEL", FrontEndUiStyles.secondaryButton, GUILayout.Height(40f)))
                        showAuctionSetup = false;
                    GUILayout.EndVertical();
                }
            }
            List<PlayerRecord> squad=squads.GetSquad(career.careerId);
            if(squad.Count==0) GUILayout.Label("No players registered. Add players using verified roster information; entries are stored locally.");
            foreach(PlayerRecord player in squad)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label(player.displayName+"  •  "+player.role+"  •  "+player.countryCode);
                if(GUILayout.Button("RELEASE",GUILayout.Width(90))) { squads.ReleasePlayer(career.careerId,player.playerId); activeCareer=saves.LoadCareer(career.careerId); message="Released "+player.displayName+" from the active squad."; }
                GUILayout.EndHorizontal();
            }
            GUILayout.Space(12f);
            GUILayout.BeginVertical(GUI.skin.box);
            GUILayout.Label("SQUAD MANAGEMENT", FrontEndUiStyles.sectionTitle);
            GUILayout.Label("Add, review and release locally saved player contracts.");
            if (GUILayout.Button("OPEN PLAYER REGISTRATION  +", FrontEndUiStyles.primaryButton, GUILayout.Height(50f)))
            { showPlayerRegistration = true; message = ""; }
            GUILayout.EndVertical();
        }
        private void EnsureDefaultAuctionOpponent()
        {
            if (auctionOpponents.Count == 0)
                auctionOpponents.Add(CreateDefaultAuctionOpponent(1));
        }

        private static FranchiseBranding CreateDefaultAuctionOpponent(int index)
        {
            string suffix = index.ToString();
            return new FranchiseBranding
            {
                franchiseName = "AI Rivals " + suffix,
                shortName = ("RIV" + suffix).Substring(0, Math.Min(5, ("RIV" + suffix).Length)),
                city = "Rival City " + suffix,
                homeGroundId = "rival-ground-" + suffix,
                homeGroundName = "Rival Arena " + suffix,
                homeGroundCity = "Rival City " + suffix
            };
        }

        private void StartNewAuction(CareerSave career)
        {
            try
            {
                CareerSave latest = saves.LoadCareer(career.careerId);
                if (latest == null || latest.franchise == null)
                    throw new InvalidOperationException("The selected franchise career could not be loaded.");

                IList<FranchiseBranding> fixedOpponents =
                    FixedFranchiseCatalog.CreateAiOpponents(latest.franchise.branding.shortName);
                AuctionRoomService room = AuctionRoomSetupService.CreateRoom(
                    latest, new List<FranchiseBranding>(fixedOpponents));
                var autosave = new AuctionCareerAutosaveBridge(saves, latest, room);
                auctionPanel.Initialize(room, autosave, latest.franchise.franchiseId);
                if (!autosave.TrySaveNow())
                    throw new InvalidOperationException("The new auction could not be saved: " + autosave.LastSaveError);

                activeCareer = saves.LoadCareer(latest.careerId);
                showAuctionSetup = false;
                auctionPanel.Show();
                message = "Auction opened with your selected franchise and nine fixed AI opponents. Add verified player lots to begin bidding.";
            }
            catch (Exception ex)
            {
                message = "Could not create auction: " + ex.Message;
                Debug.LogException(ex, this);
            }
        }

        private void ResumeSavedAuction(CareerSave career)
        {
            try
            {
                CareerSave latest = saves.LoadCareer(career.careerId);
                if (latest == null || latest.auction == null)
                {
                    message = "No resumable auction checkpoint exists for this career.";
                    return;
                }
                AuctionRoomService room = AuctionCareerAutosaveBridge.RestoreRoom(latest);
                var autosave = new AuctionCareerAutosaveBridge(saves, latest, room);
                auctionPanel.Initialize(room, autosave, latest.franchise.franchiseId);
                activeCareer = latest;
                auctionPanel.Show();
                message = "Auction restored. Open lots and bids are ready.";
            }
            catch (Exception ex)
            {
                message = "Could not resume auction: " + ex.Message;
                Debug.LogException(ex, this);
            }
        }

        private void AddPlayer(CareerSave career)
        {
            if (career == null)
            {
                message = "Select a valid saved franchise before registering a player.";
                return;
            }
            int age; long salary;
            if(!int.TryParse(playerAge,out age) || !long.TryParse(playerSalary,out salary))
            { message="Enter a valid age and whole-number contract salary."; return; }
            try
            {
                CareerSquadResult result=squads.CreateAndRegisterPlayer(career.careerId,playerName,countryCode,countryName,age,
                    (PlayerRole)playerRoleIndex,salary,1);
                if(!result.Success)
                {
                    message=string.Join(" ",result.Errors);
                    Debug.LogWarning("Player registration rejected: " + message, this);
                    return;
                }
                activeCareer=saves.LoadCareer(career.careerId);
                Refresh();
                playerName="";
                playerAge="24";
                playerSalary="5000000";
                showPlayerRegistration = false;
                message="Player registered and saved to this career (" + squads.GetSquad(career.careerId).Count + "/25).";
                Debug.Log(message, this);
            }
            catch (Exception ex)
            {
                message="Registration could not be saved: " + ex.Message;
                Debug.LogException(ex, this);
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
            GUILayout.Label("HOME TEAM: " + home.franchise.branding.franchiseName);
            if (home.gameMode == GameMode.DirectTournament)
            {
                if (!home.directTradeWindowClosed)
                {
                    GUILayout.Label("The pre-season trade window must be closed before the tournament starts.");
                    if (GUILayout.Button("RETURN TO TRADE WINDOW", GUILayout.Height(48))) { showDirectTradeWindow = true; SceneNavigator.Load(Teams); }
                    return;
                }
                // Use the first scheduled league fixture for this team. Choosing an
                // arbitrary saved team can skip the season schedule and desync standings.
                opponentCareerId = FindScheduledTournamentOpponent(home);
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

            CareerSave opponent = careers.Find(x => x != null && x.careerId == opponentCareerId);
            if (home.gameMode == GameMode.DirectTournament)
            {
                GUILayout.Label("DIRECT TOURNAMENT — AUTOMATIC OPPONENT", GUI.skin.box);
                GUILayout.Label(opponent == null
                    ? "No other valid team was found in this tournament save."
                    : "Opponent: " + opponent.franchise.branding.franchiseName);
                GUILayout.Label("Each franchise maintains its own squad and Playing XI. The selected team must have a valid saved XI.");
            }
            else
            {
                GUILayout.Space(12);
                GUILayout.Label("SELECT LOCAL OPPONENT", GUI.skin.box);
                int eligibleOpponents = 0;
                foreach (CareerSave candidate in careers)
                {
                    if (candidate == null || candidate.franchise == null ||
                        candidate.careerId == home.careerId ||
                        candidate.franchise.franchiseId == home.franchise.franchiseId)
                        continue;
                    PlayingXIValidationResult validation =
                        PlayingXISelectionPolicy.Validate(candidate, candidate.playingXI);
                    if (!validation.IsValid) continue;
                    eligibleOpponents++;
                    bool selected = opponentCareerId == candidate.careerId;
                    if (GUILayout.Button((selected ? "✓ " : "") +
                        candidate.franchise.branding.franchiseName + "  •  " + candidate.careerName,
                        GUILayout.Height(42)))
                        opponentCareerId = candidate.careerId;
                }
                if (eligibleOpponents == 0)
                    GUILayout.Label("No opponent career has a valid saved Playing XI yet. Create another local franchise and register its squad.");
                if (opponent != null)
                {
                    GUILayout.Label("OPPONENT: " + opponent.franchise.branding.franchiseName, GUI.skin.box);
                    GUILayout.Label("Both teams must have 11 valid contracted players and all five starting roles assigned.");
                }
                else GUILayout.Label("Choose a second saved career with a valid Playing XI.");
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
        private string FindScheduledTournamentOpponent(CareerSave home)
        {
            if (home == null || home.tournament == null || home.franchise == null)
                return string.Empty;
            try
            {
                TournamentService tournament = TournamentService.FromSnapshot(home.tournament);
                foreach (TournamentFixture fixture in tournament.Fixtures)
                {
                    if (fixture == null || fixture.stage != TournamentFixtureStage.League ||
                        fixture.status != TournamentFixtureStatus.Scheduled)
                        continue;
                    string opponentId = fixture.homeTeamId == home.franchise.franchiseId
                        ? fixture.awayTeamId
                        : fixture.awayTeamId == home.franchise.franchiseId
                            ? fixture.homeTeamId : string.Empty;
                    if (string.IsNullOrWhiteSpace(opponentId)) continue;
                    CareerSave opponent = careers.Find(candidate => candidate != null &&
                        candidate.gameMode == GameMode.DirectTournament &&
                        candidate.franchise != null &&
                        candidate.franchise.franchiseId == opponentId &&
                        string.Equals(candidate.seasonId, home.seasonId, StringComparison.Ordinal));
                    if (opponent != null &&
                        PlayingXISelectionPolicy.Validate(opponent, opponent.playingXI).IsValid)
                        return opponent.careerId;
                }
            }
            catch (Exception ex)
            {
                Debug.LogException(ex, this);
            }
            return string.Empty;
        }


        private void DirectTournamentTradeWindow()
        {
            Refresh();
            CareerSave buyer = SelectedCareer();
            if (buyer == null || buyer.gameMode != GameMode.DirectTournament) { GUILayout.Label("Select a Direct Tournament team first."); return; }
            if (buyer.directTradeWindowClosed)
            {
                GUILayout.Label("TRADE WINDOW CLOSED", FrontEndUiStyles.sectionTitle);
                GUILayout.Label("This season's pre-tournament trading period has ended.");
                if (GUILayout.Button("BACK TO TEAM SELECTION")) showDirectTradeWindow = false;
                return;
            }
            GUILayout.Label("PRE-SEASON TRADE WINDOW", FrontEndUiStyles.sectionTitle);
            GUILayout.Label("Trade reserve players before the first fixture. Players in either team's Playing XI are unavailable.");
            GUILayout.Label("YOUR FRANCHISE • " + buyer.franchise.branding.franchiseName, GUI.skin.box);
            GUILayout.Label("Squad: " + buyer.squad.Count + "/25 • Overseas: " + SquadCompositionPolicy.ValidateComplete(buyer.squad).OverseasPlayers + "/8 • Purse: " + buyer.franchise.finance.playerPurse.ToString("N0"));
            GUILayout.Label("SELECT TRADE PARTNER", FrontEndUiStyles.fieldLabel);
            foreach (CareerSave team in careers)
            {
                if (team == null || team.careerId == buyer.careerId || team.gameMode != GameMode.DirectTournament || team.seasonId != buyer.seasonId || team.franchise == null || team.franchise.branding == null || team.directTradeWindowClosed) continue;
                bool selected = tradePartnerCareerId == team.careerId;
                if (GUILayout.Button((selected ? "✓ " : "") + team.franchise.branding.franchiseName + " • " + team.squad.Count + " players", GUILayout.Height(42)))
                { tradePartnerCareerId = team.careerId; tradePlayerId = ""; }
            }
            CareerSave seller = careers.Find(x => x != null && x.careerId == tradePartnerCareerId);
            if (seller == null) { GUILayout.Label("Choose a franchise to view its available reserve players."); return; }
            GUILayout.Label("YOUR AVAILABLE RESERVE PLAYERS", GUI.skin.box);
            foreach (PlayerRecord ownPlayer in buyer.squad)
            {
                if (ownPlayer == null || ownPlayer.contract == null || !ownPlayer.contract.IsActive ||
                    ownPlayer.contract.franchiseId != buyer.franchise.franchiseId ||
                    (buyer.playingXI != null && buyer.playingXI.playerIds != null && buyer.playingXI.playerIds.Contains(ownPlayer.playerId))) continue;
                bool ownChosen = tradeOwnPlayerId == ownPlayer.playerId;
                if (GUILayout.Button((ownChosen ? "✓ " : "") + ownPlayer.displayName + " • " + ownPlayer.countryName + " (" + ownPlayer.countryCode + ") • " + ownPlayer.role, GUILayout.Height(42)))
                    tradeOwnPlayerId = ownPlayer.playerId;
            }
            GUILayout.Label("AVAILABLE RESERVE PLAYERS — " + seller.franchise.branding.franchiseName, GUI.skin.box);
            GUILayout.Label("Seller purse: " + seller.franchise.finance.playerPurse.ToString("N0") + " • Squad: " + seller.squad.Count + "/25");
            int available = 0;
            foreach (PlayerRecord player in seller.squad)
            {
                if (player == null || player.contract == null || !player.contract.IsActive || player.contract.franchiseId != seller.franchise.franchiseId || (seller.playingXI != null && seller.playingXI.playerIds != null && seller.playingXI.playerIds.Contains(player.playerId))) continue;
                available++;
                long value = Math.Max(100000L, player.contract.salary);
                bool chosen = tradePlayerId == player.playerId;
                if (GUILayout.Button((chosen ? "✓ " : "") + player.displayName + " • " + player.countryName + " (" + player.countryCode + ") • " + player.role + " • Indicative value " + value.ToString("N0"), GUILayout.Height(48)))
                { tradePlayerId = player.playerId; tradeFeeText = value.ToString(); }
            }
            if (available == 0) GUILayout.Label("No eligible reserve players are available from this franchise.");
            PlayerRecord ownSelectedPlayer = buyer.squad.Find(x => x != null && x.playerId == tradeOwnPlayerId);
            PlayerRecord partnerSelectedPlayer = seller.squad.Find(x => x != null && x.playerId == tradePlayerId);
            if (ownSelectedPlayer != null && partnerSelectedPlayer != null)
            {
                GUILayout.Label("PLAYER SWAP OFFER", FrontEndUiStyles.sectionTitle);
                GUILayout.Label(ownSelectedPlayer.displayName + " (" + ownSelectedPlayer.countryCode + ") ↔ " + partnerSelectedPlayer.displayName + " (" + partnerSelectedPlayer.countryCode + ")");
                tradeCashAdjustmentText = Field("Cash adjustment paid by your team", tradeCashAdjustmentText);
                if (GUILayout.Button("PROPOSE TWO-WAY PLAYER SWAP", GUILayout.Height(50)))
                {
                    long adjustment;
                    if (!long.TryParse(tradeCashAdjustmentText, out adjustment) || adjustment < 0)
                        message = "Enter a valid non-negative cash adjustment.";
                    else
                    {
                        string error;
                        if (PlayerTradeWindowService.TrySwap(buyer, ownSelectedPlayer.playerId, seller, partnerSelectedPlayer.playerId, adjustment, true, out error))
                        {
                            saves.SaveCareer(buyer); saves.SaveCareer(seller);
                            message = "Player swap completed. Both squads and purses have been updated.";
                            tradeOwnPlayerId = ""; tradePlayerId = ""; Refresh();
                        }
                        else message = error;
                    }
                }
            }
            PlayerRecord selectedPlayer = seller.squad.Find(x => x != null && x.playerId == tradePlayerId);
            if (selectedPlayer != null)
            {
                GUILayout.Label("TRANSFER OFFER", FrontEndUiStyles.sectionTitle);
                GUILayout.Label("Player: " + selectedPlayer.displayName + " • " + selectedPlayer.countryName);
                tradeFeeText = Field("Transfer fee / negotiated price", tradeFeeText);
                if (GUILayout.Button("OFFER TRADE & TRANSFER PLAYER", GUILayout.Height(52)))
                {
                    long fee;
                    if (!long.TryParse(tradeFeeText, out fee) || fee <= 0) message = "Enter a valid positive transfer fee.";
                    else
                    {
                        string error;
                        if (PlayerTradeWindowService.TryTrade(buyer, seller, selectedPlayer.playerId, fee, true, out error))
                        {
                            saves.SaveCareer(buyer); saves.SaveCareer(seller);
                            message = selectedPlayer.displayName + " transferred successfully. Both team purses and squads have been updated.";
                            Refresh(); tradePlayerId = "";
                        }
                        else message = error;
                    }
                }
            }
            GUILayout.Label("Rules: 18–25 players per squad • maximum 8 overseas including Associates • at least 1 Associate player • XI players may be traded, but both affected teams must reselect their XI.", FrontEndUiStyles.muted);
            if (GUILayout.Button("CLOSE TRADE WINDOW & CONTINUE TO TEAM SELECTION", GUILayout.Height(52)))
            {
                CloseTradeWindowForSeason(buyer);
                showDirectTradeWindow = false;
                message = "Trade window closed for all franchises in this season.";
            }
        }

        private void CloseTradeWindowForSeason(CareerSave selected)
        {
            if (selected == null) return;
            foreach (CareerSave team in saves.ListCareers())
            {
                if (team == null || team.gameMode != GameMode.DirectTournament || !string.Equals(team.seasonId, selected.seasonId, StringComparison.Ordinal)) continue;
                team.directTradeWindowClosed = true;
                saves.SaveCareer(team);
            }
            Refresh();
        }

        private void CreateDirectTournament()
        {
            try
            {
                string tournamentKey = "SEASON-" + DateTime.UtcNow.ToString("yyyy");
                var provisioning = new DirectTournamentProvisioningService(saves);
                List<CareerSave> teams = provisioning.CreateOrLoad(tournamentKey);
                if (teams == null || teams.Count < 2)
                    throw new InvalidOperationException("The tournament needs at least two valid teams.");
                selectedDirectTournamentSeasonId = teams[0].seasonId;
                selectedCareerId = "";
                selectedGameMode = GameMode.DirectTournament;
                activeCareer = null;
                opponentCareerId = "";
                Refresh();
                showDirectTradeWindow = false;
                message = "Tournament created. Choose your franchise to manage its squad.";
                SceneNavigator.Load(Teams);
            }
            catch (Exception ex)
            {
                message = "Could not create Direct Tournament: " + ex.Message;
            }
        }

        private void SelectOrCreateFixedAuctionCareer(FranchiseBranding branding)
        {
            if (branding == null) return;
            try
            {
                foreach (CareerSave existing in careers)
                {
                    if (existing == null || existing.gameMode != GameMode.FranchiseAuction ||
                        existing.franchise == null || existing.franchise.branding == null ||
                        !string.Equals(existing.franchise.branding.shortName, branding.shortName, StringComparison.Ordinal) ||
                        !string.Equals(existing.franchise.branding.franchiseName, branding.franchiseName, StringComparison.Ordinal))
                        continue;

                    selectedCareerId = existing.careerId;
                    selectedGameMode = GameMode.FranchiseAuction;
                    activeCareer = saves.LoadCareer(existing.careerId);
                    showAuctionSetup = false;
                    SceneNavigator.Load(Teams);
                    message = "Selected " + branding.franchiseName + ". Your saved auction career is ready.";
                    return;
                }

                FranchiseRecord franchise = FranchiseService.CreateFranchise(
                    branding, 1000000000L, 800000000L, 100000000L, FranchiseAcquisitionType.Created);
                CareerSave career = saves.CreateCareer(
                    "BCR Player Auction - " + branding.franchiseName,
                    GameMode.FranchiseAuction, "BCR-AUCTION-2026", franchise);
                selectedCareerId = career.careerId;
                selectedGameMode = GameMode.FranchiseAuction;
                activeCareer = career;
                Refresh();
                SceneNavigator.Load(Teams);
                message = "Selected " + branding.franchiseName + ". Nine fixed AI franchises are ready for the auction.";
            }
            catch (Exception ex)
            {
                message = "Could not select franchise: " + ex.Message;
                Debug.LogException(ex, this);
            }
        }

        private void CreateCareer()
        {
            try {
                var branding=new FranchiseBranding { franchiseName=franchiseName, shortName=shortName, city=city,
                    homeGroundId=groundId, homeGroundName=groundName, homeGroundCity=city };
                FranchiseRecord franchise=FranchiseService.CreateFranchise(branding,1000000000L,800000000L,100000000L,FranchiseAcquisitionType.Created);
                CareerSave career=saves.CreateCareer(careerName,selectedGameMode,"IPL-2026",franchise);
                selectedCareerId=career.careerId; activeCareer=career; Refresh(); SceneNavigator.Load(Teams);
            } catch(Exception ex) { message="Could not save career: "+ex.Message; }
        }
        private void Refresh() { try { careers=saves.ListCareers(); } catch(Exception ex) { message="Career save error: "+ex.Message; } if(careers==null) careers=new List<CareerSave>(); }
        private CareerSave SelectedCareer() { if(activeCareer!=null && activeCareer.careerId==selectedCareerId) return activeCareer; activeCareer=LoadSelectedCareer(); return activeCareer; }
        private CareerSave LoadSelectedCareer() { if(string.IsNullOrEmpty(selectedCareerId)) return null; try{return saves.LoadCareer(selectedCareerId);}catch(Exception ex){message=ex.Message;return null;} }
    }
}