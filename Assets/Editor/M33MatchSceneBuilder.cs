#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using IPLLegends.Presentation;
using IPLLegends.Rules;

namespace IPLLegends.EditorTools
{
    /// <summary>
    /// Creates a deterministic, editable M33 match-scene blockout and wires the existing
    /// presentation/evidence components. Generated geometry is a graybox, not final art.
    /// </summary>
    public static class M33MatchSceneBuilder
    {
        private const string SceneFolder = "Assets/Scenes";
        private const string ScenePath = SceneFolder + "/IPLLegends_Match_Blockout.unity";
        private const int DefaultLayer = 0;

        [MenuItem("IPLLegends/M46/Rebuild Registered Match Blockout Scene")]
        public static void BuildMatchScene()
        {
            BuildMatchScene(true);
        }

        /// <summary>Non-interactive deterministic rebuild for CI and APK production.</summary>
        public static void BuildMatchSceneForBuild()
        {
            BuildMatchScene(false);
        }

        private static void BuildMatchScene(bool confirmOverwrite)
        {
            if (confirmOverwrite && File.Exists(ScenePath) &&
                !EditorUtility.DisplayDialog("Replace M33 Match Scene?",
                    "The generated scene already exists. Replace it with a fresh graybox?", "Replace", "Cancel"))
                return;

            int groundLayer = EnsureGroundLayer();
            if (groundLayer < 0)
            {
                const string message = "No free user layer was available for the dedicated Ground layer. Free a user layer and try again.";
                if (confirmOverwrite)
                {
                    EditorUtility.DisplayDialog("Ground layer unavailable", message, "OK");
                    return;
                }

                // CI/build automation has no interactive dialog surface. Fail clearly
                // instead of hanging the batchmode editor on a modal prompt.
                throw new System.InvalidOperationException(message);
            }

            if (!AssetDatabase.IsValidFolder(SceneFolder))
                AssetDatabase.CreateFolder("Assets", "Scenes");

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            GameObject root = new GameObject("M33_MatchScene");
            // Keep the hierarchy inactive while components are added and serialized references are assigned.
            // This prevents OnEnable/Awake from running against half-configured scene objects.
            root.SetActive(false);
            GameObject environment = Child(root, "Environment");
            GameObject pitch = Child(root, "Pitch");
            GameObject wickets = Child(root, "Wickets");
            GameObject players = Child(root, "Players");
            GameObject physics = Child(root, "Physics");
            GameObject systems = Child(root, "MatchSystems");

            CreatePrimitive("Ground", PrimitiveType.Cube, environment.transform,
                new Vector3(0f, -0.2f, 0f), new Vector3(90f, 0.4f, 90f), groundLayer);
            GameObject pitchSurfaceObject = CreatePrimitive("PitchSurface", PrimitiveType.Cube, pitch.transform,
                new Vector3(0f, 0.015f, 0f), new Vector3(3.05f, 0.03f, 20.12f), groundLayer);
            BuildStadiumBlockout(environment.transform);

            Transform strikerWicket = CreateWicket("StrikerEnd_Wicket", wickets.transform, new Vector3(0f, 0f, 9.0f));
            Transform nonStrikerWicket = CreateWicket("NonStrikerEnd_Wicket", wickets.transform, new Vector3(0f, 0f, -9.0f));

            GameObject ballObject = CreatePrimitive("CricketBall", PrimitiveType.Sphere, physics.transform,
                new Vector3(0f, 1.8f, -8.3f), Vector3.one, DefaultLayer);
            SphereCollider ballCollider = ballObject.GetComponent<SphereCollider>();
            ballCollider.radius = 0.5f;
            Rigidbody ballBody = ballObject.AddComponent<Rigidbody>();
            ballBody.mass = 0.16f;
            ballBody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            CricketBallPhysics ball = ballObject.AddComponent<CricketBallPhysics>();
            BallGroundContactTracker groundTracker = ballObject.AddComponent<BallGroundContactTracker>();
            SetLayerMask(groundTracker, "groundLayers", 1 << groundLayer);

            Transform batterPlane = Marker("BatterPlane_Reference", pitch.transform, new Vector3(0f, 1f, 8.0f));
            Transform batterWaist = Marker("BatterWaist_Reference", pitch.transform, new Vector3(0f, 1.0f, 8.0f));
            Transform batterHead = Marker("BatterHead_Reference", pitch.transform, new Vector3(0f, 1.8f, 8.0f));
            M33DeliveryLegalitySceneSensor legalitySensor =
                ballObject.AddComponent<M33DeliveryLegalitySceneSensor>();
            LbwReviewEvidenceSceneSensor lbwReviewSensor =
                ballObject.AddComponent<LbwReviewEvidenceSceneSensor>();
            SetObject(legalitySensor, "ball", ballObject.transform);
            SetObject(legalitySensor, "batterPlane", batterPlane);
            SetObject(legalitySensor, "batterWaistReference", batterWaist);
            SetObject(legalitySensor, "batterHeadReference", batterHead);
            SetObject(legalitySensor, "groundContact", groundTracker);

            GameObject boundary = Child(root, "BoundaryEvidence");
            BoxCollider boundaryRootCollider = boundary.AddComponent<BoxCollider>();
            boundaryRootCollider.enabled = false;
            Rigidbody boundaryBody = boundary.AddComponent<Rigidbody>();
            boundaryBody.isKinematic = true;
            BoundaryLineDetector boundaryDetector = boundary.AddComponent<BoundaryLineDetector>();
            AddBoundaryTrigger(boundary.transform, "Boundary_North", new Vector3(0f, 1f, 26f), new Vector3(54f, 2f, 0.5f));
            AddBoundaryTrigger(boundary.transform, "Boundary_South", new Vector3(0f, 1f, -26f), new Vector3(54f, 2f, 0.5f));
            AddBoundaryTrigger(boundary.transform, "Boundary_East", new Vector3(26f, 1f, 0f), new Vector3(0.5f, 2f, 54f));
            AddBoundaryTrigger(boundary.transform, "Boundary_West", new Vector3(-26f, 1f, 0f), new Vector3(0.5f, 2f, 54f));

            Transform release = Marker("BowlerReleasePoint", physics.transform, new Vector3(0f, 1.8f, -8.3f));
            Transform yorker = Marker("YorkerLandingReference", pitch.transform, new Vector3(0f, 0.05f, 7.4f));
            Transform shortLength = Marker("ShortLandingReference", pitch.transform, new Vector3(0f, 0.05f, 5.6f));
            Transform pitchRight = Marker("PitchRightReference", pitch.transform, Vector3.zero);

            GameObject launcherObject = new GameObject("BowlingDeliveryLauncher");
            launcherObject.transform.SetParent(systems.transform, false);
            BowlingDeliveryLaunchController launcher = launcherObject.AddComponent<BowlingDeliveryLaunchController>();
            SetObject(launcher, "ball", ball);
            SetObject(launcher, "releasePoint", release);
            SetObject(launcher, "yorkerEnd", yorker);
            SetObject(launcher, "shortEnd", shortLength);
            SetObject(launcher, "pitchRightReference", pitchRight);

            GameObject inputObject = new GameObject("MatchInputRouter");
            inputObject.transform.SetParent(systems.transform, false);
            MatchInputRouter inputRouter = inputObject.AddComponent<MatchInputRouter>();
            GameObject battingPanelObject = new GameObject("BattingControlPanel");
            battingPanelObject.transform.SetParent(systems.transform, false);
            BattingControlPanel battingPanel = battingPanelObject.AddComponent<BattingControlPanel>();
            GameObject bowlingPanelObject = new GameObject("BowlingControlPanel");
            bowlingPanelObject.transform.SetParent(systems.transform, false);
            BowlingControlPanel bowlingPanel = bowlingPanelObject.AddComponent<BowlingControlPanel>();
            SetObject(inputRouter, "battingPanel", battingPanel);
            SetObject(inputRouter, "bowlingPanel", bowlingPanel);

            BattingContactController battingContact = CreateBat(players.transform, inputRouter);

            GameObject striker = CreateBatter("Striker", "batter_01", players.transform,
                new Vector3(0f, 0f, 8.15f), groundLayer);
            GameObject nonStriker = CreateBatter("NonStriker", "batter_02", players.transform,
                new Vector3(0f, 0f, -8.15f), groundLayer);
            striker.AddComponent<CricketPlayerBlockoutRig>().BuildRig();
            nonStriker.AddComponent<CricketPlayerBlockoutRig>().BuildRig();
            GameObject bowlerVisual = new GameObject("Bowler_BlockoutVisual");
            bowlerVisual.transform.SetParent(players.transform, false);
            bowlerVisual.transform.position = new Vector3(0f, 0f, -10.2f);
            bowlerVisual.AddComponent<CricketPlayerBlockoutRig>().BuildRig();

            Collider strikerPadCollider = striker.transform.Find("LBW_PadImpactProxy").GetComponent<Collider>();
            SetArray(legalitySensor, "batAndBatterColliders", new Object[]
            {
                battingContact.GetComponent<Collider>(),
                striker.GetComponentInChildren<Collider>(),
                strikerPadCollider,
                nonStriker.GetComponentInChildren<Collider>()
            });

            GameObject bowlerFoot = new GameObject("BowlerFrontFoot_Proxy");
            bowlerFoot.transform.SetParent(players.transform, false);
            bowlerFoot.transform.position = new Vector3(0f, 0.10f, -9.35f);
            Rigidbody bowlerFootBody = bowlerFoot.AddComponent<Rigidbody>();
            bowlerFootBody.isKinematic = true;
            BoxCollider bowlerFootCollider = bowlerFoot.AddComponent<BoxCollider>();
            bowlerFootCollider.size = new Vector3(0.24f, 0.16f, 0.42f);
            GameObject soleProbe = new GameObject("SoleGroundProbe");
            soleProbe.transform.SetParent(bowlerFoot.transform, false);
            soleProbe.transform.localPosition = new Vector3(0f, -0.09f, 0f);

            GameObject frontFootLine = new GameObject("FrontFoot_NoBallLine");
            frontFootLine.transform.SetParent(pitch.transform, false);
            frontFootLine.transform.localPosition = new Vector3(0f, 0.55f, -9.0f);
            BoxCollider frontFootLineCollider = frontFootLine.AddComponent<BoxCollider>();
            frontFootLineCollider.isTrigger = true;
            frontFootLineCollider.size = new Vector3(2.4f, 1.1f, 0.5f);
            M33FrontFootLineTrigger frontFootTrigger =
                frontFootLine.AddComponent<M33FrontFootLineTrigger>();
            SetObject(frontFootTrigger, "legalitySensor", legalitySensor);
            SetObject(frontFootTrigger, "designatedFrontFoot", bowlerFootCollider);
            SetObject(frontFootTrigger, "soleGroundProbe", soleProbe.transform);
            SetLayerMask(frontFootTrigger, "groundLayers", 1 << groundLayer);

            Vector3[] fielderSpawnPositions =
            {
                new Vector3(18f, 0.9f, 0f),
                new Vector3(10f, 0.9f, 15f),
                new Vector3(0f, 0.9f, 20f),
                new Vector3(-10f, 0.9f, 15f),
                new Vector3(-18f, 0.9f, 0f),
                new Vector3(-10f, 0.9f, -15f),
                new Vector3(0f, 0.9f, -20f),
                new Vector3(10f, 0.9f, -15f),
                new Vector3(-5f, 0.9f, 5f),
                new Vector3(5f, 0.9f, 5f),
                new Vector3(0f, 0.9f, -5f)
            };
            FielderChaseController[] fieldingControllers = new FielderChaseController[11];
            Transform[] fieldingPositions = new Transform[11];
            FieldingEvidenceAnimationRelay[] fielderRelays = new FieldingEvidenceAnimationRelay[11];
            for (int i = 0; i < fieldingPositions.Length; i++)
            {
                GameObject fielder = new GameObject("Fielder_" + (i + 1).ToString("00"));
                fielder.transform.SetParent(players.transform, false);
                fielder.transform.position = fielderSpawnPositions[i];
                Rigidbody fielderBody = fielder.AddComponent<Rigidbody>();
                fielderBody.isKinematic = true;
                CapsuleCollider fielderCollider = fielder.AddComponent<CapsuleCollider>();
                fielderCollider.height = 1.8f;
                FielderAnimationBridge animation = fielder.AddComponent<FielderAnimationBridge>();
                fielder.AddComponent<CricketPlayerBlockoutRig>().BuildRig();
                FielderChaseController chase = fielder.AddComponent<FielderChaseController>();
                SetObject(chase, "ballTarget", ball.transform);
                SetObject(chase, "body", fielderBody);
                GameObject handAnchorObject = new GameObject("Ball Hand Anchor");
                handAnchorObject.transform.SetParent(fielder.transform, false);
                handAnchorObject.transform.localPosition = new Vector3(0.36f, 0.22f, 0.28f);
                // Configure after FieldingEvidenceSceneAdapter is created below.
                fielder.AddComponent<FielderBallControlController>();
                fieldingControllers[i] = chase;
                fieldingPositions[i] = fielder.transform;
            }

            WicketBreakStateSensor strikerWicketSensor = strikerWicket.gameObject.AddComponent<WicketBreakStateSensor>();
            SetObject(strikerWicketSensor, "bailA", strikerWicket.Find("Bail_A"));
            SetObject(strikerWicketSensor, "bailB", strikerWicket.Find("Bail_B"));
            SetObject(strikerWicketSensor, "stumpRoot", strikerWicket.Find("Stumps"));
            SetEnum(strikerWicketSensor, "attackedEnd", (int)BattingEnd.Striker);

            WicketBreakStateSensor nonStrikerWicketSensor = nonStrikerWicket.gameObject.AddComponent<WicketBreakStateSensor>();
            SetObject(nonStrikerWicketSensor, "bailA", nonStrikerWicket.Find("Bail_A"));
            SetObject(nonStrikerWicketSensor, "bailB", nonStrikerWicket.Find("Bail_B"));
            SetObject(nonStrikerWicketSensor, "stumpRoot", nonStrikerWicket.Find("Stumps"));
            SetEnum(nonStrikerWicketSensor, "attackedEnd", (int)BattingEnd.NonStriker);

            GameObject adapterObject = new GameObject("FieldingEvidenceSceneAdapter");
            adapterObject.transform.SetParent(systems.transform, false);
            FieldingEvidenceSceneAdapter adapter = adapterObject.AddComponent<FieldingEvidenceSceneAdapter>();
            M33CompetitionRuleEvidenceSceneBridge competitionRuleBridge =
                systems.gameObject.AddComponent<M33CompetitionRuleEvidenceSceneBridge>();
            SetObject(competitionRuleBridge, "legalitySensor", legalitySensor);
            M33CompetitionRuleObservationRelay ruleObservationRelay =
                systems.gameObject.AddComponent<M33CompetitionRuleObservationRelay>();
            SetObject(ruleObservationRelay, "evidenceAdapter", adapter);
            Transform fieldingCircleCenter = Marker("FieldingCircle_Center", environment.transform, Vector3.zero);
            M33FieldingRestrictionSceneSensor fieldingRestrictionSensor =
                systems.gameObject.AddComponent<M33FieldingRestrictionSceneSensor>();
            SetObject(fieldingRestrictionSensor, "circleCenter", fieldingCircleCenter);
            SetArray(fieldingRestrictionSensor, "fielderPositions", new Object[]
            {
                fieldingPositions[0], fieldingPositions[1], fieldingPositions[2],
                fieldingPositions[3], fieldingPositions[4], fieldingPositions[5],
                fieldingPositions[6], fieldingPositions[7], fieldingPositions[8],
                fieldingPositions[9], fieldingPositions[10]
            });
            SetObject(fieldingRestrictionSensor, "observationRelay", ruleObservationRelay);
            M33FieldingPhaseRuleProvider fieldingPhaseRules =
                systems.gameObject.AddComponent<M33FieldingPhaseRuleProvider>();
            SetObject(adapter, "competitionRuleBridge", competitionRuleBridge);
            SetObject(adapter, "ballGroundContact", groundTracker);
            SetObject(adapter, "legalitySensor", legalitySensor);
            SetObject(adapter, "boundaryDetector", boundaryDetector);
            SetArray(adapter, "wicketBreakSensors", new Object[] { strikerWicketSensor, nonStrikerWicketSensor });
            for (int i = 0; i < fieldingControllers.Length; i++)
            {
                FielderChaseController chase = fieldingControllers[i];
                if (chase == null) continue;
                FielderBallControlController control = chase.GetComponent<FielderBallControlController>();
                Transform hand = chase.transform.Find("Ball Hand Anchor");
                if (control != null && hand != null) control.Configure(ball, adapter, chase, hand);
            }

            BatterCreaseGroundingSensor strikerCrease = CreateCreaseSensor("StrikerEnd_CreaseEvidence",
                pitch.transform, new Vector3(0f, 0.5f, 9.0f), BattingEnd.Striker, adapter);
            BatterCreaseGroundingSensor nonStrikerCrease = CreateCreaseSensor("NonStrikerEnd_CreaseEvidence",
                pitch.transform, new Vector3(0f, 0.5f, -9.0f), BattingEnd.NonStriker, adapter);

            BatterRunningMotionController strikerRunner = striker.AddComponent<BatterRunningMotionController>();
            SetObject(strikerRunner, "evidenceAdapter", adapter);
            SetObject(strikerRunner, "strikerSafeZone", strikerCrease.SafeCreaseZone);
            SetObject(strikerRunner, "nonStrikerSafeZone", nonStrikerCrease.SafeCreaseZone);
            BatterRunningMotionController nonStrikerRunner = nonStriker.AddComponent<BatterRunningMotionController>();
            SetObject(nonStrikerRunner, "evidenceAdapter", adapter);
            SetObject(nonStrikerRunner, "strikerSafeZone", strikerCrease.SafeCreaseZone);
            SetObject(nonStrikerRunner, "nonStrikerSafeZone", nonStrikerCrease.SafeCreaseZone);

            FieldingEvidenceAnimationRelay strikerRelay = AddRelay(striker, adapter, null, "batter_01");
            FieldingEvidenceAnimationRelay nonStrikerRelay = AddRelay(nonStriker, adapter, null, "batter_02");
            for (int i = 0; i < fielderRelays.Length; i++)
            {
                GameObject fielderObject = fieldingPositions[i].gameObject;
                fielderRelays[i] = AddRelay(fielderObject, adapter, ball.transform, null);
                SetPrivateString(fielderRelays[i], "fielderId", "fielder_" + (i + 1).ToString("00"));
            }

            Object[] fieldingControllerObjects = new Object[fieldingControllers.Length];
            for (int i = 0; i < fieldingControllers.Length; i++)
                fieldingControllerObjects[i] = fieldingControllers[i];

            GameObject matchObject = new GameObject("MatchFlowCoordinator");
            matchObject.transform.SetParent(systems.transform, false);
            FieldingPositioningCoordinator positioning = matchObject.AddComponent<FieldingPositioningCoordinator>();
            SetObject(positioning, "ballBody", ballBody);
            SetArray(positioning, "fielders", fieldingControllerObjects);
            MatchFlowCoordinator matchFlow = matchObject.AddComponent<MatchFlowCoordinator>();
            MatchCommentaryPresenter commentaryPresenter = matchObject.AddComponent<MatchCommentaryPresenter>();
            BuildCommentaryHud(systems.transform, commentaryPresenter);
            CommentarySpeechController speechController = matchObject.AddComponent<CommentarySpeechController>();
            SetObject(speechController, "commentaryPresenter", commentaryPresenter);
            matchObject.AddComponent<IPLLegends.Persistence.CareerMatchAutosaveController>();
            OfflineCpuOpponentTurnDirector cpuDirector = matchObject.AddComponent<OfflineCpuOpponentTurnDirector>();
            SetObject(cpuDirector, "coordinator", matchFlow);
            SetObject(cpuDirector, "inputRouter", inputRouter);
            SetObject(cpuDirector, "bowlingLauncher", launcher);
            SetObject(cpuDirector, "batterContactPoint", battingContact.transform);
            SetObject(cpuDirector, "battingContact", battingContact);
            SetObject(cpuDirector, "evidenceAdapter", adapter);
            SetArray(cpuDirector, "fielders", fieldingControllerObjects);
            FielderBallControlController[] fielderControls = new FielderBallControlController[fieldingControllers.Length];
            Object[] fielderControlObjects = new Object[fieldingControllers.Length];
            for (int i = 0; i < fieldingControllers.Length; i++)
            {
                fielderControls[i] = fieldingControllers[i] != null
                    ? fieldingControllers[i].GetComponent<FielderBallControlController>() : null;
                fielderControlObjects[i] = fielderControls[i];
            }
            OfflineFielderActionDirector fielderDirector = matchObject.AddComponent<OfflineFielderActionDirector>();
            SetObject(fielderDirector, "evidenceAdapter", adapter);
            SetArray(fielderDirector, "fielders", fielderControlObjects);
            SetObject(fielderDirector, "strikerWicket", strikerWicket);
            SetObject(fielderDirector, "nonStrikerWicket", nonStrikerWicket);
            SetObject(fielderDirector, "returnTarget", release);
            systems.gameObject.AddComponent<MatchBootstrapSceneBridge>();
            MatchRosterIdentityBinder rosterBinder = matchObject.AddComponent<MatchRosterIdentityBinder>();
            SetObject(rosterBinder, "strikerEndIdentity", striker.GetComponent<BatterGroundingIdentity>());
            SetObject(rosterBinder, "nonStrikerEndIdentity", nonStriker.GetComponent<BatterGroundingIdentity>());
            SetObject(rosterBinder, "strikerEndRelay", strikerRelay);
            SetObject(rosterBinder, "nonStrikerEndRelay", nonStrikerRelay);
            SetObject(matchFlow, "bowlingLauncher", launcher);
            SetObject(matchFlow, "fieldingEvidenceAdapter", adapter);
            SetObject(matchFlow, "battingContact", battingContact);
            SetObject(matchFlow, "inputRouter", inputRouter);
            SetObject(matchFlow, "ballTarget", ball.transform);
            SetObject(matchFlow, "fieldingPositioning", positioning);
            SetObject(matchFlow, "commentaryPresenter", commentaryPresenter);
            SetArray(matchFlow, "fielders", fieldingControllerObjects);

            M33FieldingRestrictionReleaseObserver fieldingReleaseObserver =
                systems.gameObject.AddComponent<M33FieldingRestrictionReleaseObserver>();
            SetObject(fieldingReleaseObserver, "matchFlow", matchFlow);
            SetObject(fieldingReleaseObserver, "fieldingSensor", fieldingRestrictionSensor);
            SetObject(fieldingReleaseObserver, "phaseRules", fieldingPhaseRules);

            M33FieldingPhaseScheduleController phaseScheduleController =
                systems.gameObject.AddComponent<M33FieldingPhaseScheduleController>();
            SetObject(phaseScheduleController, "matchFlow", matchFlow);
            SetObject(phaseScheduleController, "phaseRules", fieldingPhaseRules);

            GameObject touchHudObject = new GameObject("M33_TouchHUD");
            touchHudObject.transform.SetParent(systems.transform, false);
            M33UmpireAdjudicationController umpireController =
                touchHudObject.AddComponent<M33UmpireAdjudicationController>();
            SetObject(umpireController, "matchFlow", matchFlow);
            SetObject(umpireController, "evidenceAdapter", adapter);

            ReviewedDecisionScoringBridge scoringBridge =
                touchHudObject.AddComponent<ReviewedDecisionScoringBridge>();
            SetObject(scoringBridge, "matchFlow", matchFlow);
            SetObject(scoringBridge, "evidenceAdapter", adapter);

            DecisionReviewMatchController reviewController =
                touchHudObject.AddComponent<DecisionReviewMatchController>();
            SetObject(reviewController, "matchFlow", matchFlow);
            SetObject(reviewController, "evidenceAdapter", adapter);
            SetObject(reviewController, "lbwEvidenceSensor", lbwReviewSensor);
            SetObject(reviewController, "umpireController", umpireController);
            SetObject(reviewController, "scoringBridge", scoringBridge);

            M33MatchTouchHud touchHud = touchHudObject.AddComponent<M33MatchTouchHud>();
            SetObject(touchHud, "matchFlow", matchFlow);
            SetObject(touchHud, "inputRouter", inputRouter);
            SetObject(touchHud, "battingPanel", battingPanel);
            SetObject(touchHud, "bowlingPanel", bowlingPanel);
            SetObject(touchHud, "umpireController", umpireController);
            SetObject(touchHud, "reviewController", reviewController);

            SetObject(adapter, "matchFlow", matchFlow);
            SetObject(lbwReviewSensor, "matchFlow", matchFlow);
            SetObject(lbwReviewSensor, "evidenceAdapter", adapter);
            SetObject(lbwReviewSensor, "legalitySensor", legalitySensor);
            SetObject(lbwReviewSensor, "inputRouter", inputRouter);
            SetObject(lbwReviewSensor, "strikerWicket", strikerWicket);
            SetObject(lbwReviewSensor, "pitchSurfaceCollider", pitchSurfaceObject.GetComponent<Collider>());
            SetObject(lbwReviewSensor, "batCollider", battingContact.GetComponent<Collider>());
            SetObject(lbwReviewSensor, "strikerPadCollider", strikerPadCollider);
            SetLayerMask(lbwReviewSensor, "groundLayers", 1 << groundLayer);

            GameObject unifiedObject = new GameObject("UnifiedMatchSceneEvidenceController");
            unifiedObject.transform.SetParent(systems.transform, false);
            UnifiedMatchSceneEvidenceController unified =
                unifiedObject.AddComponent<UnifiedMatchSceneEvidenceController>();
            SetObject(unified, "matchFlow", matchFlow);
            SetObject(unified, "evidenceAdapter", adapter);
            SetArray(unified, "creaseSensors", new Object[] { strikerCrease, nonStrikerCrease });
            SetArray(unified, "wicketSensors", new Object[] { strikerWicketSensor, nonStrikerWicketSensor });
            Object[] allAnimationRelays = new Object[2 + fielderRelays.Length];
            allAnimationRelays[0] = strikerRelay;
            allAnimationRelays[1] = nonStrikerRelay;
            for (int i = 0; i < fielderRelays.Length; i++)
                allAnimationRelays[i + 2] = fielderRelays[i];
            SetArray(unified, "animationRelays", allAnimationRelays);

            BuildLifecycleUi(systems.transform, matchFlow);

            root.SetActive(true);
            inputRouter.SetBattingTurn(false);
            PositionDefaultCamera();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Selection.activeGameObject = root;
            Debug.Log("M33 graybox Match scene created at " + ScenePath +
                ". This is a wiring scaffold; boundary coverage, player rigs, UI, animations and physical tuning remain unfinished.");
        }


        /// <summary>
        /// Creates the inspector-wired two-innings lifecycle UI. Real match rosters are
        /// supplied later by the match/team selection flow through presenter.Configure.
        /// </summary>
        private static void BuildLifecycleUi(Transform parent, MatchFlowCoordinator matchFlow)
        {
            GameObject eventSystemObject = new GameObject("EventSystem");
            eventSystemObject.transform.SetParent(parent, false);
            eventSystemObject.AddComponent<EventSystem>();
            eventSystemObject.AddComponent<StandaloneInputModule>();

            GameObject canvasObject = new GameObject("MatchLifecycleCanvas",
                typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(parent, false);
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            GameObject inningsPanelObject = CreateUiPanel("InningsBreakPanel", canvasObject.transform,
                new Vector2(760f, 620f));
            CanvasGroup inningsGroup = inningsPanelObject.AddComponent<CanvasGroup>();
            Text inningsTitle = CreateUiText("Title", inningsPanelObject.transform, "INNINGS BREAK",
                34, new Vector2(0f, 250f), new Vector2(680f, 64f), TextAnchor.MiddleCenter);
            Text firstScore = CreateUiText("FirstInningsScore", inningsPanelObject.transform,
                "FIRST INNINGS", 25, new Vector2(0f, 175f), new Vector2(680f, 54f), TextAnchor.MiddleCenter);
            Text target = CreateUiText("ChaseTarget", inningsPanelObject.transform,
                "CHASE TARGET", 30, new Vector2(0f, 115f), new Vector2(680f, 54f), TextAnchor.MiddleCenter);
            Dropdown striker = CreateUiDropdown("OpeningStriker", inningsPanelObject.transform,
                new Vector2(0f, 35f), "Select opening striker");
            Dropdown nonStriker = CreateUiDropdown("OpeningNonStriker", inningsPanelObject.transform,
                new Vector2(0f, -45f), "Select non-striker");
            Dropdown bowler = CreateUiDropdown("OpeningBowler", inningsPanelObject.transform,
                new Vector2(0f, -125f), "Select opening bowler");
            Text selectionStatus = CreateUiText("SelectionStatus", inningsPanelObject.transform,
                "Waiting for match roster data.", 18, new Vector2(0f, -195f),
                new Vector2(680f, 48f), TextAnchor.MiddleCenter);
            Button startButton = CreateUiButton("StartSecondInningsButton", inningsPanelObject.transform,
                "START SECOND INNINGS", new Vector2(0f, -255f), new Vector2(340f, 58f));

            GameObject resultPanelObject = CreateUiPanel("MatchResultPanel", canvasObject.transform,
                new Vector2(760f, 560f));
            CanvasGroup resultGroup = resultPanelObject.AddComponent<CanvasGroup>();
            Text resultTitle = CreateUiText("ResultTitle", resultPanelObject.transform, "MATCH RESULT",
                36, new Vector2(0f, 220f), new Vector2(680f, 64f), TextAnchor.MiddleCenter);
            Text resultSummary = CreateUiText("ResultSummary", resultPanelObject.transform, "MATCH COMPLETE",
                27, new Vector2(0f, 145f), new Vector2(680f, 64f), TextAnchor.MiddleCenter);
            Text firstResult = CreateUiText("FirstInningsResult", resultPanelObject.transform, "",
                23, new Vector2(0f, 65f), new Vector2(680f, 58f), TextAnchor.MiddleCenter);
            Text secondResult = CreateUiText("SecondInningsResult", resultPanelObject.transform, "",
                23, new Vector2(0f, 0f), new Vector2(680f, 58f), TextAnchor.MiddleCenter);
            Text resultDetail = CreateUiText("ResultDetail", resultPanelObject.transform, "",
                22, new Vector2(0f, -95f), new Vector2(680f, 100f), TextAnchor.MiddleCenter);

            MatchLifecycleScreenPresenter presenter = canvasObject.AddComponent<MatchLifecycleScreenPresenter>();
            SetObject(presenter, "matchCoordinator", matchFlow);
            SetObject(presenter, "inningsBreakPanel", inningsGroup);
            SetObject(presenter, "matchResultPanel", resultGroup);
            SetObject(presenter, "inningsBreakTitle", inningsTitle);
            SetObject(presenter, "firstInningsScoreText", firstScore);
            SetObject(presenter, "targetText", target);
            SetObject(presenter, "strikerDropdown", striker);
            SetObject(presenter, "nonStrikerDropdown", nonStriker);
            SetObject(presenter, "openingBowlerDropdown", bowler);
            SetObject(presenter, "startSecondInningsButton", startButton);
            SetObject(presenter, "selectionStatusText", selectionStatus);
            SetObject(presenter, "resultSummaryText", resultSummary);
            SetObject(presenter, "firstInningsResultText", firstResult);
            SetObject(presenter, "secondInningsResultText", secondResult);
            SetObject(presenter, "resultDetailText", resultDetail);

            // Result panel title is static scene chrome; keep the reference in the hierarchy.
            resultTitle.raycastTarget = false;
            SetPanelVisibility(inningsGroup, false);
            SetPanelVisibility(resultGroup, false);

            // Impact Player controls are part of the registered match scene and are
            // connected before the scene root is activated.
            GameObject impactPanelObject = CreateUiPanel("ImpactPlayerSelectionPanel", canvasObject.transform,
                new Vector2(760f, 340f));
            impactPanelObject.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -330f);
            CreateUiText("ImpactPlayerTitle", impactPanelObject.transform, "IMPACT PLAYER", 26,
                new Vector2(0f, 125f), new Vector2(680f, 48f), TextAnchor.MiddleCenter);
            Dropdown incomingImpactPlayer = CreateUiDropdown("IncomingImpactPlayer", impactPanelObject.transform,
                new Vector2(0f, 65f), "Select nominated substitute");
            Dropdown replacedImpactPlayer = CreateUiDropdown("ReplacedImpactPlayer", impactPanelObject.transform,
                new Vector2(0f, 5f), "Select current XI player");
            Text impactEligibility = CreateUiText("ImpactPlayerEligibility", impactPanelObject.transform,
                "Waiting for match and roster data.", 17, new Vector2(0f, -65f),
                new Vector2(680f, 48f), TextAnchor.MiddleCenter);
            Text impactStatus = CreateUiText("ImpactPlayerStatus", impactPanelObject.transform,
                "Impact Player selection is not configured.", 16, new Vector2(0f, -108f),
                new Vector2(680f, 38f), TextAnchor.MiddleCenter);
            Button applyImpactPlayer = CreateUiButton("ApplyImpactPlayer", impactPanelObject.transform,
                "CONFIRM IMPACT PLAYER", new Vector2(0f, -150f), new Vector2(340f, 52f));

            ImpactPlayerSelectionPanel selectionPanel =
                impactPanelObject.AddComponent<ImpactPlayerSelectionPanel>();
            SetObject(selectionPanel, "incomingPlayerDropdown", incomingImpactPlayer);
            SetObject(selectionPanel, "replacedPlayerDropdown", replacedImpactPlayer);
            SetObject(selectionPanel, "applyButton", applyImpactPlayer);
            SetObject(selectionPanel, "eligibilityText", impactEligibility);
            SetObject(selectionPanel, "statusText", impactStatus);

            ImpactPlayerMatchBridge impactBridge =
                impactPanelObject.AddComponent<ImpactPlayerMatchBridge>();
            SetObject(impactBridge, "selectionPanel", selectionPanel);
            SetObject(impactBridge, "matchFlowCoordinator", matchFlow);
        }

        private static GameObject CreateUiPanel(string name, Transform parent, Vector2 size)
        {
            GameObject panel = new GameObject(name, typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(parent, false);
            RectTransform rect = panel.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = Vector2.zero;
            Image image = panel.GetComponent<Image>();
            image.color = new Color(0.035f, 0.055f, 0.10f, 0.96f);
            return panel;
        }

        private static Text CreateUiText(string name, Transform parent, string value, int fontSize,
            Vector2 position, Vector2 size, TextAnchor alignment)
        {
            GameObject textObject = new GameObject(name, typeof(RectTransform), typeof(Text));
            textObject.transform.SetParent(parent, false);
            RectTransform rect = textObject.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            Text text = textObject.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = fontSize;
            text.color = Color.white;
            text.alignment = alignment;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.text = value;
            return text;
        }

        private static Dropdown CreateUiDropdown(string name, Transform parent, Vector2 position, string placeholder)
        {
            GameObject dropdownObject = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Dropdown));
            dropdownObject.transform.SetParent(parent, false);
            RectTransform rect = dropdownObject.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(560f, 54f);
            rect.anchoredPosition = position;
            dropdownObject.GetComponent<Image>().color = new Color(0.12f, 0.17f, 0.25f, 1f);

            Text caption = CreateUiText("Caption", dropdownObject.transform, placeholder, 20,
                Vector2.zero, new Vector2(520f, 48f), TextAnchor.MiddleLeft);
            RectTransform captionRect = caption.rectTransform;
            captionRect.anchorMin = Vector2.zero;
            captionRect.anchorMax = Vector2.one;
            captionRect.offsetMin = new Vector2(18f, 0f);
            captionRect.offsetMax = new Vector2(-38f, 0f);

            GameObject arrow = new GameObject("Arrow", typeof(RectTransform), typeof(Text));
            arrow.transform.SetParent(dropdownObject.transform, false);
            RectTransform arrowRect = arrow.GetComponent<RectTransform>();
            arrowRect.anchorMin = arrowRect.anchorMax = new Vector2(1f, 0.5f);
            arrowRect.sizeDelta = new Vector2(40f, 48f);
            arrowRect.anchoredPosition = new Vector2(-22f, 0f);
            Text arrowText = arrow.GetComponent<Text>();
            arrowText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            arrowText.fontSize = 22;
            arrowText.color = Color.white;
            arrowText.alignment = TextAnchor.MiddleCenter;
            arrowText.text = "▼";

            GameObject template = new GameObject("Template", typeof(RectTransform), typeof(Image), typeof(ScrollRect));
            template.transform.SetParent(dropdownObject.transform, false);
            RectTransform templateRect = template.GetComponent<RectTransform>();
            templateRect.anchorMin = new Vector2(0f, 0f);
            templateRect.anchorMax = new Vector2(1f, 0f);
            templateRect.pivot = new Vector2(0.5f, 1f);
            templateRect.sizeDelta = new Vector2(0f, 180f);
            templateRect.anchoredPosition = new Vector2(0f, -4f);
            template.GetComponent<Image>().color = new Color(0.08f, 0.11f, 0.17f, 1f);

            GameObject viewport = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(Mask));
            viewport.transform.SetParent(template.transform, false);
            RectTransform viewportRect = viewport.GetComponent<RectTransform>();
            viewportRect.anchorMin = Vector2.zero;
            viewportRect.anchorMax = Vector2.one;
            viewportRect.offsetMin = Vector2.zero;
            viewportRect.offsetMax = Vector2.zero;
            viewport.GetComponent<Image>().color = Color.white;
            viewport.GetComponent<Mask>().showMaskGraphic = false;

            GameObject content = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            content.transform.SetParent(viewport.transform, false);
            RectTransform contentRect = content.GetComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.pivot = new Vector2(0.5f, 1f);
            contentRect.sizeDelta = new Vector2(0f, 0f);
            VerticalLayoutGroup layout = content.GetComponent<VerticalLayoutGroup>();
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandHeight = false;
            layout.childForceExpandWidth = true;
            ContentSizeFitter fitter = content.GetComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            GameObject item = new GameObject("Item", typeof(RectTransform), typeof(Toggle), typeof(Image), typeof(LayoutElement));
            item.transform.SetParent(content.transform, false);
            RectTransform itemRect = item.GetComponent<RectTransform>();
            itemRect.sizeDelta = new Vector2(0f, 44f);
            Image itemBackground = item.GetComponent<Image>();
            itemBackground.color = new Color(0.12f, 0.17f, 0.25f, 1f);
            Toggle toggle = item.GetComponent<Toggle>();
            toggle.targetGraphic = itemBackground;

            GameObject itemLabelObject = new GameObject("Item Label", typeof(RectTransform), typeof(Text));
            itemLabelObject.transform.SetParent(item.transform, false);
            RectTransform itemLabelRect = itemLabelObject.GetComponent<RectTransform>();
            itemLabelRect.anchorMin = Vector2.zero;
            itemLabelRect.anchorMax = Vector2.one;
            itemLabelRect.offsetMin = new Vector2(16f, 0f);
            itemLabelRect.offsetMax = new Vector2(-12f, 0f);
            Text itemLabel = itemLabelObject.GetComponent<Text>();
            itemLabel.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            itemLabel.fontSize = 18;
            itemLabel.color = Color.white;
            itemLabel.alignment = TextAnchor.MiddleLeft;

            toggle.graphic = null;
            ScrollRect scroll = template.GetComponent<ScrollRect>();
            scroll.content = contentRect;
            scroll.viewport = viewportRect;
            scroll.horizontal = false;
            scroll.vertical = true;

            Dropdown dropdown = dropdownObject.GetComponent<Dropdown>();
            dropdown.targetGraphic = dropdownObject.GetComponent<Image>();
            dropdown.captionText = caption;
            dropdown.itemText = itemLabel;
            dropdown.template = templateRect;
            dropdown.options.Clear();
            dropdown.options.Add(new Dropdown.OptionData(placeholder));
            template.SetActive(false);
            return dropdown;
        }

        private static Button CreateUiButton(string name, Transform parent, string label,
            Vector2 position, Vector2 size)
        {
            GameObject buttonObject = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(parent, false);
            RectTransform rect = buttonObject.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            Image image = buttonObject.GetComponent<Image>();
            image.color = new Color(0.78f, 0.52f, 0.12f, 1f);
            Button button = buttonObject.GetComponent<Button>();
            button.targetGraphic = image;
            Text text = CreateUiText("Label", buttonObject.transform, label, 19,
                Vector2.zero, size, TextAnchor.MiddleCenter);
            text.color = Color.white;
            return button;
        }

        private static void SetPanelVisibility(CanvasGroup group, bool visible)
        {
            group.alpha = visible ? 1f : 0f;
            group.interactable = visible;
            group.blocksRaycasts = visible;
        }

        private static GameObject CreateBatter(string label, string id, Transform parent, Vector3 position, int groundLayer)
        {
            GameObject root = new GameObject(label);
            root.transform.SetParent(parent, false);
            root.transform.position = position;
            Rigidbody body = root.AddComponent<Rigidbody>();
            body.constraints = RigidbodyConstraints.FreezeAll;
            body.mass = 75f;
            BatterGroundContactSensor ground = root.AddComponent<BatterGroundContactSensor>();
            SetLayerMask(ground, "groundLayers", 1 << groundLayer);
            GameObject foot = CreatePrimitive(label + "_GroundingFoot", PrimitiveType.Cube, root.transform,
                new Vector3(0f, 0.08f, 0f), new Vector3(0.28f, 0.16f, 0.42f), DefaultLayer);
            if (id == "batter_01")
                CreatePrimitive("LBW_PadImpactProxy", PrimitiveType.Cube, root.transform,
                    new Vector3(0f, 0.50f, 0f), new Vector3(0.52f, 0.90f, 0.22f), DefaultLayer);
            BatterGroundingIdentity identity = root.AddComponent<BatterGroundingIdentity>();
            SetPrivateString(identity, "batterId", id);
            SetObject(identity, "groundContact", ground);
            SetArray(identity, "groundingParts", new Object[] { foot.GetComponent<Collider>() });
            return root;
        }

        private static BattingContactController CreateBat(Transform parent, MatchInputRouter inputRouter)
        {
            GameObject bat = CreatePrimitive("Bat_ContactProxy", PrimitiveType.Cube, parent,
                new Vector3(0.45f, 0.9f, 8.0f), new Vector3(0.12f, 0.8f, 0.08f), DefaultLayer);
            BattingContactController contact = bat.AddComponent<BattingContactController>();
            SetObject(contact, "inputRouter", inputRouter);
            return contact;
        }

        private static BatterCreaseGroundingSensor CreateCreaseSensor(string name, Transform parent,
            Vector3 position, BattingEnd end, FieldingEvidenceSceneAdapter adapter)
        {
            GameObject host = new GameObject(name);
            host.transform.SetParent(parent, false);
            host.transform.position = position;
            BoxCollider approach = host.AddComponent<BoxCollider>();
            approach.isTrigger = true;
            approach.size = new Vector3(2.2f, 1.5f, 1.8f);
            GameObject safe = new GameObject("SafeCreaseZone");
            safe.transform.SetParent(host.transform, false);
            safe.transform.localPosition = new Vector3(0f, -0.42f, end == BattingEnd.Striker ? -0.6f : 0.6f);
            BoxCollider safeCollider = safe.AddComponent<BoxCollider>();
            safeCollider.isTrigger = true;
            safeCollider.size = new Vector3(1.8f, 0.12f, 0.45f);
            BatterCreaseGroundingSensor sensor = host.AddComponent<BatterCreaseGroundingSensor>();
            SetObject(sensor, "evidenceAdapter", adapter);
            SetObject(sensor, "safeCreaseZone", safeCollider);
            SetEnum(sensor, "end", (int)end);
            return sensor;
        }

        private static void AddBoundaryTrigger(Transform parent, string name, Vector3 position, Vector3 size)
        {
            GameObject trigger = new GameObject(name);
            trigger.transform.SetParent(parent, false);
            trigger.transform.localPosition = position;
            BoxCollider collider = trigger.AddComponent<BoxCollider>();
            collider.isTrigger = true;
            collider.size = size;
        }

        private static Transform CreateWicket(string name, Transform parent, Vector3 position)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = position;
            GameObject stumps = new GameObject("Stumps");
            stumps.transform.SetParent(root.transform, false);
            for (int i = 0; i < 3; i++)
            {
                GameObject stump = CreatePrimitive("Stump_" + (i + 1), PrimitiveType.Cylinder, stumps.transform,
                    new Vector3((i - 1) * 0.11f, 0.36f, 0f), new Vector3(0.035f, 0.36f, 0.035f), DefaultLayer);
            }
            Transform bailA = CreatePrimitive("Bail_A", PrimitiveType.Cube, root.transform,
                new Vector3(-0.055f, 0.75f, 0f), new Vector3(0.13f, 0.025f, 0.035f), DefaultLayer).transform;
            Transform bailB = CreatePrimitive("Bail_B", PrimitiveType.Cube, root.transform,
                new Vector3(0.055f, 0.75f, 0f), new Vector3(0.13f, 0.025f, 0.035f), DefaultLayer).transform;
            Rigidbody a = bailA.gameObject.AddComponent<Rigidbody>();
            Rigidbody b = bailB.gameObject.AddComponent<Rigidbody>();
            a.mass = 0.02f; b.mass = 0.02f;
            return root.transform;
        }

        private static FieldingEvidenceAnimationRelay AddRelay(GameObject host,
            FieldingEvidenceSceneAdapter adapter, Transform ball, string batterId)
        {
            FieldingEvidenceAnimationRelay relay = host.AddComponent<FieldingEvidenceAnimationRelay>();
            SetObject(relay, "evidenceAdapter", adapter);
            SetObject(relay, "ballTransform", ball);
            if (!string.IsNullOrEmpty(batterId)) SetPrivateString(relay, "batterId", batterId);
            return relay;
        }

        private static GameObject CreatePrimitive(string name, PrimitiveType type, Transform parent,
            Vector3 position, Vector3 scale, int layer)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            go.layer = layer;
            return go;
        }

        private static GameObject Child(GameObject parent, string name)
        {
            GameObject child = new GameObject(name);
            child.transform.SetParent(parent.transform, false);
            return child;
        }

        private static Transform Marker(string name, Transform parent, Vector3 position)
        {
            GameObject marker = new GameObject(name);
            marker.transform.SetParent(parent, false);
            marker.transform.position = position;
            return marker.transform;
        }

        private static void BuildCommentaryHud(Transform parent, MatchCommentaryPresenter presenter)
        {
            GameObject canvasObject = new GameObject("OfflineCommentaryHUD",
                typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(parent, false);
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 30;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            GameObject panel = new GameObject("CommentaryPanel", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(canvasObject.transform, false);
            RectTransform panelRect = panel.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.08f, 1f);
            panelRect.anchorMax = new Vector2(0.92f, 1f);
            panelRect.pivot = new Vector2(0.5f, 1f);
            panelRect.anchoredPosition = new Vector2(0f, -16f);
            panelRect.sizeDelta = new Vector2(0f, 150f);
            panel.GetComponent<Image>().color = new Color(0.035f, 0.055f, 0.09f, 0.82f);

            Text latest = CreateCommentaryText("LatestCommentary", panel.transform,
                new Vector2(0.03f, 0.48f), new Vector2(0.97f, 0.96f), 28, TextAnchor.MiddleLeft);
            Text feed = CreateCommentaryText("CommentaryFeed", panel.transform,
                new Vector2(0.03f, 0.06f), new Vector2(0.97f, 0.50f), 17, TextAnchor.UpperLeft);
            Text language = CreateCommentaryText("CommentaryLanguage", panel.transform,
                new Vector2(0.78f, 0.78f), new Vector2(0.97f, 0.98f), 13, TextAnchor.UpperRight);
            language.color = new Color(1f, 0.78f, 0.32f, 1f);
            SetObject(presenter, "latestCommentaryText", latest);
            SetObject(presenter, "commentaryFeedText", feed);
            SetObject(presenter, "languageLabel", language);
        }

        private static Text CreateCommentaryText(string name, Transform parent,
            Vector2 anchorMin, Vector2 anchorMax, int fontSize, TextAnchor alignment)
        {
            GameObject textObject = new GameObject(name, typeof(RectTransform), typeof(Text));
            textObject.transform.SetParent(parent, false);
            RectTransform rect = textObject.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            Text text = textObject.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.color = Color.white;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.supportRichText = false;
            return text;
        }

        private static void BuildStadiumBlockout(Transform parent)
        {
            StadiumPresentationController controller =
                parent.GetComponent<StadiumPresentationController>();
            if (controller == null) controller = parent.gameObject.AddComponent<StadiumPresentationController>();
            if (!controller.ConfigureForFranchise("RR"))
                throw new System.InvalidOperationException("M125 could not build the Rajputana Royals primary home venue (Udaipur).");
        }


        private static void PositionDefaultCamera()
        {
            Camera camera = Camera.main;
            if (camera == null) return;
            camera.transform.position = new Vector3(0f, 24f, -29f);
            camera.transform.rotation = Quaternion.Euler(34f, 0f, 0f);
            camera.fieldOfView = 55f;
        }

        private static int EnsureGroundLayer()
        {
            int existing = LayerMask.NameToLayer("Ground");
            if (existing >= 0) return existing;

            Object[] settings = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (settings == null || settings.Length == 0)
            {
                Debug.LogError("Could not load ProjectSettings/TagManager.asset.");
                return -1;
            }

            SerializedObject tagManager = new SerializedObject(settings[0]);
            SerializedProperty layers = tagManager.FindProperty("layers");
            if (layers == null) return -1;

            for (int i = 8; i < layers.arraySize; i++)
            {
                SerializedProperty layer = layers.GetArrayElementAtIndex(i);
                if (string.IsNullOrEmpty(layer.stringValue))
                {
                    layer.stringValue = "Ground";
                    tagManager.ApplyModifiedProperties();
                    return i;
                }
            }

            Debug.LogError("No free user layer is available for the Ground layer.");
            return -1;
        }

        private static void SetObject(Object target, string property, Object value)
        {
            SerializedObject serialized = new SerializedObject(target);
            SerializedProperty field = serialized.FindProperty(property);
            if (field == null) { Debug.LogWarning("M33 builder could not find serialized field: " + property); return; }
            field.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetArray(Object target, string property, Object[] values)
        {
            SerializedObject serialized = new SerializedObject(target);
            SerializedProperty field = serialized.FindProperty(property);
            if (field == null || !field.isArray)
            {
                Debug.LogWarning("M33 builder could not find serialized array: " + property);
                return;
            }
            field.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
                field.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetEnum(Object target, string property, int index)
        {
            SerializedObject serialized = new SerializedObject(target);
            SerializedProperty field = serialized.FindProperty(property);
            if (field == null) { Debug.LogWarning("M33 builder could not find enum field: " + property); return; }
            field.enumValueIndex = index;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetLayerMask(Object target, string property, int mask)
        {
            SerializedObject serialized = new SerializedObject(target);
            SerializedProperty field = serialized.FindProperty(property);
            if (field == null) { Debug.LogWarning("M33 builder could not find layer mask: " + property); return; }
            field.intValue = mask;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetPrivateString(Object target, string property, string value)
        {
            SerializedObject serialized = new SerializedObject(target);
            SerializedProperty field = serialized.FindProperty(property);
            if (field == null) { Debug.LogWarning("M33 builder could not find string field: " + property); return; }
            field.stringValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
#endif