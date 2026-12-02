using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using PenguinGame.Integration;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace PenguinGame.EditorTools
{
    /// <summary>
    /// Generates the menus, cutscenes, PauseMenu prefab, SceneFlowConfig and build scene list from code, and adds the
    /// integration objects (team characters, HUD, pause menu, camera follow, integration points) to the team's three level scenes,
    /// so the whole setup can be reproduced. After generation the scenes and prefab are ordinary assets you can edit by hand.
    /// Do not rerun the generator after hand edits to the menu and cutscene scenes, because it overwrites those files.
    /// In the team's level scenes it only replaces its own "[PenguinMenus] Integration" object (see IntegrateLevel*).
    /// Menu: Tools > Penguin Game. Batch: -executeMethod PenguinGame.EditorTools.PenguinProjectSetup.SetupAll
    /// </summary>
    public static class PenguinProjectSetup
    {
        private const string Root = "Assets/PenguinGame";
        private const string ArtUI = Root + "/Art/UI";
        private const string ArtCutscenes = Root + "/Art/Cutscenes";
        private const string FontPath = Root + "/Art/Fonts/PolarPixel.ttf";
        private const string PrefabPath = Root + "/Prefabs/PauseMenu.prefab";
        private const string ConfigPath = Root + "/Resources/PenguinGame/SceneFlowConfig.asset";

        public const string GameTitle = "Until We Meet Again"; // the team's product name
        public const string MainMenuPath = Root + "/Scenes/MainMenu.unity";
        public const string OpeningPath = Root + "/Scenes/OpeningCutscene.unity";
        public const string EndingPath = Root + "/Scenes/EndingCutscene.unity";
        // The team's level scenes (from the team's project zip).
        public const string Level1Path = "Assets/Scenes/Scene_01_Snow.unity";
        public const string Level2Path = "Assets/Scenes/Scene_02_Cave.unity";
        public const string Level3Path = "Assets/Scenes/Scene_03_Beach.unity";
        public const string IntegrationRootName = "[PenguinMenus] Integration";

        private static readonly Vector2 Reference = new Vector2(1920, 1080);
        private static readonly Color Ink = Hex("#0b1630");
        private static readonly Color Frost = Hex("#eef6ff");
        private static readonly Color FrostDim = Hex("#bfe3f5");
        private static readonly Color Gold = Hex("#ffd166");

        private static Font font;

        // ------------------------------------------------------------------ menu items

        [MenuItem("Tools/Penguin Game/Rebuild Generated Scenes and Prefab")]
        private static void RebuildFromMenu()
        {
            if (!EditorUtility.DisplayDialog("Rebuild generated content",
                    "This overwrites MainMenu, OpeningCutscene, EndingCutscene, the PauseMenu prefab and the SceneFlowConfig " +
                    "with freshly generated versions, and rebuilds the \"" + IntegrationRootName + "\" object in the three level scenes. " +
                    "Hand edits to those files and objects will be lost.", "Rebuild", "Cancel")) return;
            SetupAll();
        }

        [MenuItem("Tools/Penguin Game/Validate Scene Flow")]
        public static void ValidateFromMenu()
        {
            var config = AssetDatabase.LoadAssetAtPath<SceneFlowConfig>(ConfigPath);
            if (config == null) { Debug.LogError("SceneFlowConfig not found at " + ConfigPath); return; }
            var problems = config.Validate();
            if (problems.Count == 0) Debug.Log("[SceneFlow] Configuration OK: all scenes are assigned and in the build scene list.");
            foreach (var p in problems) Debug.LogError("[SceneFlow] " + p);
        }

        [MenuItem("Tools/Penguin Game/Build Windows (release)")]
        public static void BuildWindows() => Build("Builds/Windows/UntilWeMeetAgain.exe", null, GameTitle);

        [MenuItem("Tools/Penguin Game/Build Windows (autotest)")]
        public static void BuildWindowsAutotest() => Build("Builds/Autotest/UntilWeMeetAgain_Autotest.exe", new[] { "PENGUIN_AUTOTEST" }, GameTitle + " Autotest");

        // ------------------------------------------------------------------ entry point

        public static void SetupAll()
        {
            ConfigureProject();
            ConfigureImports();
            font = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
            if (font == null) throw new Exception("Pixel font missing at " + FontPath + " (run Tools/make_pixel_font.py)");

            var pausePrefab = BuildPauseMenuPrefab();
            BuildMainMenu();
            BuildCutscene(OpeningPath, "Opening", new[]
            {
                ("opening_01_march", "The colony marches toward the ocean. Two best friends waddle side by side, as always."),
                ("opening_02_blizzard", "The wind howls. A snowstorm swallows the path, and the colony can barely see ahead."),
                ("opening_03_avalanche", "With a deafening roar, an avalanche crashes down between the two friends."),
                ("opening_04_search", "When the snow settles, his friend is gone. He leaves the colony's route and sets off to search."),
            }, "Start Level", CutsceneEndAction.StartFirstLevel, false);
            BuildCutscene(EndingPath, "Ending", new[]
            {
                ("ending_01_thanks", "Back on the beach, the seal is beaten. The whole colony gathers to thank their brave hero."),
                ("ending_02_silence", "\"Where is my friend?\" he asks. The penguins fall silent and exchange looks."),
                ("ending_03_reveal", "Then the crowd parts, and his missing friend steps out from the colony."),
                ("ending_04_reunion", "Together again at last, the two friends hug by the ocean."),
            }, "Back to Main Menu", CutsceneEndAction.CompleteSessionAndReturnToMainMenu, true);
            IntegrateLevel1(pausePrefab);
            IntegrateLevel2(pausePrefab);
            IntegrateLevel3(pausePrefab);
            RegisterBuildScenes();
            BuildConfig();
            AssetDatabase.SaveAssets();

            var problems = AssetDatabase.LoadAssetAtPath<SceneFlowConfig>(ConfigPath).Validate();
            foreach (var p in problems) Debug.LogError("[SceneFlow] " + p);
            EditorSceneManager.OpenScene(MainMenuPath);
            Debug.Log(problems.Count == 0 ? "PENGUIN_SETUP_OK" : "PENGUIN_SETUP_FAIL");
        }

        // ------------------------------------------------------------------ project settings

        private static void ConfigureProject()
        {
            PlayerSettings.companyName = "DefaultCompany"; // same as the team's project
            PlayerSettings.productName = GameTitle;
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;
            PlayerSettings.SplashScreen.show = false;
            EditorSettings.defaultBehaviorMode = EditorBehaviorMode.Mode2D;

            SetInputHandlingBoth();

            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.antiAliasing = 0;
            }

            ConfigureTagsAndLayers(); // tag "Enemy" and layers 3/6/7, used by the team's characters

#if ENABLE_INPUT_SYSTEM
            // Same project-wide input actions as the team's project.
            var actions = AssetDatabase.LoadAssetAtPath<UnityEngine.InputSystem.InputActionAsset>("Assets/Settings/InputSystem_Actions.inputactions");
            if (actions != null && UnityEngine.InputSystem.InputSystem.actions != actions) UnityEngine.InputSystem.InputSystem.actions = actions;
#endif
        }

        /// <summary>
        /// Input handling "Both": the Input System package plus the legacy Input Manager. The team's level project uses
        /// "Input System Package" only, but the team's PlayerController reads the legacy Input class, which throws in that mode.
        /// </summary>
        private static void SetInputHandlingBoth()
        {
            var projectSettings = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset").FirstOrDefault();
            if (projectSettings == null) return;
            var so = new SerializedObject(projectSettings);
            var handler = so.FindProperty("activeInputHandler");
            if (handler != null && handler.intValue != 2)
            {
                handler.intValue = 2;
                so.ApplyModifiedPropertiesWithoutUndo();
                Debug.Log("PENGUIN_INPUT_HANDLER_CHANGED (takes effect after the editor restarts)");
            }
        }

        // ------------------------------------------------------------------ handover to the team

        public const string HandoverDir = "Handover";
        public const string MyPartPackage = "UntilWeMeetAgain_MenusAndSceneFlow.unitypackage";
        public const string IntegrationPackage = "UntilWeMeetAgain_TeamIntegration.unitypackage";

        /// <summary>The team files changed for the integration (each edit is marked "[PenguinMenus integration]") and the team's three levels.</summary>
        public static readonly string[] IntegrationFiles =
        {
            "Assets/Charcrer/Penguin/Script/PlayerController.cs",
            "Assets/Charcrer/Bear/script/BearController.cs",
            "Assets/level_2/ScenePortal.cs",
            "Assets/level_2/WaterDeathTrigger.cs",
            Level1Path, Level2Path, Level3Path,
        };

        /// <summary>
        /// Writes the two handover packages to Handover/:
        /// 1) my part: Assets/PenguinGame without the test harness (it uses the team's character classes directly);
        /// 2) the integration: the four edited team scripts and the three team levels with the "[PenguinMenus] Integration" object.
        /// </summary>
        [MenuItem("Tools/Penguin Game/Export Handover Packages")]
        public static void ExportHandoverPackages()
        {
            Directory.CreateDirectory(HandoverDir);
            var mine = AssetDatabase.GetSubFolders(Root).Where(f => f != Root + "/Tests").ToList();
            mine.AddRange(Directory.GetFiles(Root).Where(f => !f.EndsWith(".meta")).Select(f => f.Replace('\\', '/')));
            string myPart = Path.Combine(HandoverDir, MyPartPackage);
            AssetDatabase.ExportPackage(mine.ToArray(), myPart, ExportPackageOptions.Recurse);

            foreach (var file in IntegrationFiles)
                if (AssetDatabase.LoadMainAssetAtPath(file) == null) throw new Exception("Integration file missing: " + file);
            string integration = Path.Combine(HandoverDir, IntegrationPackage);
            AssetDatabase.ExportPackage(IntegrationFiles, integration, ExportPackageOptions.Default);
            Debug.Log($"PENGUIN_HANDOVER_OK {myPart} ({new FileInfo(myPart).Length / 1024} KB), {integration} ({new FileInfo(integration).Length / 1024} KB)");
        }

        /// <summary>
        /// One click for the team's project after importing the packages: input handling Both, the "Enemy" tag,
        /// layer names 3/6/7, and the build scene list (menus, the three levels, the ending). Then it validates the scene flow.
        /// It changes nothing else in the team's project settings.
        /// </summary>
        [MenuItem("Tools/Penguin Game/Set Up Team Project (input, tags, layers, build list)")]
        public static void SetupTeamProject()
        {
            SetInputHandlingBoth();
            ConfigureTagsAndLayers();
            RegisterBuildScenes();
            AssetDatabase.SaveAssets();
            var config = AssetDatabase.LoadAssetAtPath<SceneFlowConfig>(ConfigPath);
            var problems = config != null ? config.Validate() : new List<string> { "SceneFlowConfig not found at " + ConfigPath };
            foreach (var p in problems) Debug.LogError("[SceneFlow] " + p);
            Debug.Log(problems.Count == 0 ? "PENGUIN_TEAM_SETUP_OK" : "PENGUIN_TEAM_SETUP_FAIL");
        }

        private static void ConfigureImports()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Root + "/Art" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!(AssetImporter.GetAtPath(path) is TextureImporter importer)) continue;
                PixelArtImportRules.Apply(importer, path, true);
                importer.SaveAndReimport();
            }
            if (AssetImporter.GetAtPath(FontPath) is TrueTypeFontImporter fontImporter)
            {
                fontImporter.fontRenderingMode = FontRenderingMode.HintedRaster; // no anti-aliasing: hard pixel edges
                fontImporter.fontTextureCase = FontTextureCase.Dynamic;
                fontImporter.includeFontData = true;
                fontImporter.SaveAndReimport();
            }
        }

        // ------------------------------------------------------------------ pause menu prefab

        private static GameObject BuildPauseMenuPrefab()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = NewCanvas("PauseMenu", 100);
            var controller = root.AddComponent<PauseMenuController>();

            // Pause button, top-right. The prefab field "Pause Button Hud Offset" moves it clear of the team's HUD.
            var pauseButton = NewButton(root.transform, "PauseButton", null, 0, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-24, -24), new Vector2(96, 96), false);
            var icon = NewImage(pauseButton.transform, "Icon", Sprite(ArtUI + "/icon_pause.png"));
            Place(icon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(48, 48));
            icon.raycastTarget = false;

            var overlay = NewUI("Overlay", root.transform);
            Stretch(overlay.GetComponent<RectTransform>());
            var dim = NewImage(overlay.transform, "DimLayer", null);
            dim.color = new Color(0.02f, 0.04f, 0.1f, 0.62f);
            Stretch(dim.rectTransform);

            var panel = NewImage(overlay.transform, "Panel", Sprite(ArtUI + "/panel.png"));
            panel.type = Image.Type.Sliced;
            Place(panel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(640, 600));
            NewText(panel.transform, "Title", "Paused", 80, TextAnchor.MiddleCenter, Frost,
                new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -36), new Vector2(560, 110), true);
            var resume = NewButton(panel.transform, "ResumeButton", "Resume", 50, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 92), new Vector2(440, 104), true);
            var restart = NewButton(panel.transform, "RestartButton", "Restart", 50, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -32), new Vector2(440, 104), true);
            var quit = NewButton(panel.transform, "QuitButton", "Quit", 50, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -156), new Vector2(440, 104), true);
            NewText(panel.transform, "Hint", "Esc: resume", 30, TextAnchor.MiddleCenter, FrostDim,
                new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 26), new Vector2(560, 50), false);

            SetRef(controller, "pauseButton", pauseButton);
            SetRef(controller, "overlay", overlay);
            SetRef(controller, "resumeButton", resume);
            SetRef(controller, "restartButton", restart);
            SetRef(controller, "quitButton", quit);
            UnityEventTools.AddPersistentListener(pauseButton.onClick, new UnityAction(controller.Pause));
            UnityEventTools.AddPersistentListener(resume.onClick, new UnityAction(controller.Resume));
            UnityEventTools.AddPersistentListener(restart.onClick, new UnityAction(controller.Restart));
            UnityEventTools.AddPersistentListener(quit.onClick, new UnityAction(controller.QuitToMainMenu));
            overlay.SetActive(false);

            EnsureFolder(Path.GetDirectoryName(PrefabPath));
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        // ------------------------------------------------------------------ main menu

        private static void BuildMainMenu()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            NewCamera(Hex("#070f24"));
            var canvas = NewCanvas("MainMenuCanvas", 0);
            var controller = canvas.AddComponent<MainMenuController>();

            var bg = NewImage(canvas.transform, "Background", Sprite(ArtUI + "/menu_background.png"));
            Place(bg.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Reference);
            var fitter = bg.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = 16f / 9f;
            bg.raycastTarget = false;

            var title = NewText(canvas.transform, "Title", GameTitle, 120, TextAnchor.MiddleCenter, Frost,
                new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -90), new Vector2(1700, 150), true);
            title.GetComponent<Shadow>().effectDistance = new Vector2(8, -8);
            var subtitle = NewText(canvas.transform, "Subtitle", "After the Snowstorm", 50, TextAnchor.MiddleCenter, Gold,
                new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -246), new Vector2(1200, 70), true);

            var start = NewButton(canvas.transform, "StartButton", "Start", 50, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 70), new Vector2(520, 110), true);
            var cont = NewButton(canvas.transform, "ContinueButton", "Continue", 50, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -60), new Vector2(520, 110), true);
            var exit = NewButton(canvas.transform, "ExitButton", "Exit", 50, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -190), new Vector2(520, 110), true);
            var continueGroup = cont.gameObject.AddComponent<CanvasGroup>();
            var continueInfo = NewText(canvas.transform, "ContinueInfo", "", 30, TextAnchor.MiddleCenter, FrostDim,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -282), new Vector2(900, 50), true);

            NewText(canvas.transform, "PlaceholderTag", "Menu and cutscene art: placeholder", 30, TextAnchor.LowerLeft, Gold,
                new Vector2(0, 0), new Vector2(0, 0), new Vector2(32, 24), new Vector2(900, 50), true);
            NewText(canvas.transform, "ControlsHint", "Arrows/mouse: choose   Enter/click: confirm", 30, TextAnchor.LowerRight, Frost,
                new Vector2(1, 0), new Vector2(1, 0), new Vector2(-32, 24), new Vector2(1000, 50), true);

            SetRef(controller, "titleText", title);
            SetRef(controller, "subtitleText", subtitle);
            SetRef(controller, "continueInfoText", continueInfo);
            SetRef(controller, "startButton", start);
            SetRef(controller, "continueButton", cont);
            SetRef(controller, "exitButton", exit);
            SetRef(controller, "continueGroup", continueGroup);
            UnityEventTools.AddPersistentListener(start.onClick, new UnityAction(controller.OnStartPressed));
            UnityEventTools.AddPersistentListener(cont.onClick, new UnityAction(controller.OnContinuePressed));
            UnityEventTools.AddPersistentListener(exit.onClick, new UnityAction(controller.OnExitPressed));

            Save(scene, MainMenuPath);
        }

        // ------------------------------------------------------------------ cutscenes

        private static void BuildCutscene(string path, string label, (string file, string caption)[] shots, string lastLabel,
            CutsceneEndAction endAction, bool acceptStartShot)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            NewCamera(Hex("#0b1426"));
            var canvas = NewCanvas(label + "CutsceneCanvas", 0);
            var controller = canvas.AddComponent<CutsceneController>();

            // 1440x810 image area = exactly 3x the 480x270 art at 1920x1080 and 2x at 1280x720.
            var frame = NewImage(canvas.transform, "ShotFrame", Sprite(ArtUI + "/panel.png"));
            frame.type = Image.Type.Sliced;
            Place(frame.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -22), new Vector2(1464, 834));
            var shotGroupGo = NewUI("ShotGroup", frame.transform);
            var shotRect = shotGroupGo.GetComponent<RectTransform>();
            Place(shotRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1440, 810));
            var shotGroup = shotGroupGo.AddComponent<CanvasGroup>();
            var shotImage = NewImage(shotGroupGo.transform, "ShotImage", null);
            Stretch(shotImage.rectTransform);
            shotImage.preserveAspect = true;
            shotImage.raycastTarget = false;

            var captionPanel = NewImage(canvas.transform, "CaptionPanel", Sprite(ArtUI + "/panel.png"));
            captionPanel.type = Image.Type.Sliced;
            Place(captionPanel.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 22), new Vector2(1464, 190));
            var captionGroupGo = NewUI("CaptionGroup", captionPanel.transform);
            Stretch(captionGroupGo.GetComponent<RectTransform>());
            var captionGroup = captionGroupGo.AddComponent<CanvasGroup>();
            var caption = NewText(captionGroupGo.transform, "Caption", "", 40, TextAnchor.MiddleLeft, Frost,
                new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(40, 0), new Vector2(928, 160), true);
            caption.lineSpacing = 1.1f;
            var counter = NewText(captionPanel.transform, "Counter", "1 / 4", 30, TextAnchor.MiddleRight, FrostDim,
                new Vector2(1, 1), new Vector2(1, 1), new Vector2(-36, -12), new Vector2(420, 50), false);
            var next = NewButton(captionPanel.transform, "NextButton", "Next", 40, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-36, 24), new Vector2(420, 96), true);

            var so = new SerializedObject(controller);
            var list = so.FindProperty("shots");
            list.arraySize = shots.Length;
            for (int i = 0; i < shots.Length; i++)
            {
                var element = list.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("image").objectReferenceValue = Sprite($"{ArtCutscenes}/{shots[i].file}.png");
                element.FindPropertyRelative("caption").stringValue = shots[i].caption;
            }
            so.FindProperty("shotImage").objectReferenceValue = shotImage;
            so.FindProperty("captionText").objectReferenceValue = caption;
            so.FindProperty("counterText").objectReferenceValue = counter;
            so.FindProperty("nextButton").objectReferenceValue = next;
            so.FindProperty("nextButtonLabel").objectReferenceValue = next.transform.Find("Label").GetComponent<Text>();
            var groups = so.FindProperty("fadeGroups");
            groups.arraySize = 2;
            groups.GetArrayElementAtIndex(0).objectReferenceValue = shotGroup;
            groups.GetArrayElementAtIndex(1).objectReferenceValue = captionGroup;
            so.FindProperty("lastShotLabel").stringValue = lastLabel;
            so.FindProperty("endAction").intValue = (int)endAction;
            so.FindProperty("acceptStartShotFromSceneFlow").boolValue = acceptStartShot;
            so.ApplyModifiedPropertiesWithoutUndo();

            // Editor preview: show the first shot in the scene view.
            shotImage.sprite = Sprite($"{ArtCutscenes}/{shots[0].file}.png");
            caption.text = shots[0].caption;
            UnityEventTools.AddPersistentListener(next.onClick, new UnityAction(controller.OnNextPressed));
            Save(scene, path);
        }

        // ------------------------------------------------------------------ team levels (Assets/Scenes) + team characters (Assets/Charcrer)

        private const string TeamRoot = "Assets/Charcrer";
        private const int GroundLayer = 3;   // the team's PlayerController checks ground on layer 3
        private const int EnemyLayer = 6;    // the team's attack hits layer 6
        private const int PlayerLayer = 7;   // the team's penguin prefab is on layer 7

        private struct TeamHud
        {
            public GameObject root;
            public Transform playerHearts, bearHearts, sealHearts;
        }

        // Spawn points and enemy positions were read from the team's tile layouts (see README, "Team levels").
        public static readonly Vector2 Level1Spawn = new Vector2(-5.8f, -8f);
        public static readonly Vector2 Level2Spawn = new Vector2(-1.5f, -1f);
        public static readonly Vector2 Level3Spawn = new Vector2(-4.5f, -1f);

        private sealed class LevelContext
        {
            public Scene scene;
            public Transform root;
            public TeamHud hud;
            public GameObject penguin;
            public Rect bounds;
        }

        /// <summary>Scene_01_Snow: the igloo door at the far right (the team's ScenePortal) is the way into the cave.</summary>
        private static void IntegrateLevel1(GameObject pausePrefab)
        {
            var ctx = BeginLevel(Level1Path, Level1Spawn);
            // The exit door also carries a Portal2D whose script is missing in the team's project and whose links are empty.
            RemoveMissingScripts(ctx.scene, "Igloo_Door_L_0001");
            // BreakablePlatform reacts to collisions, but the two ice cubes had trigger colliders, so the penguin fell through them.
            foreach (var platform in TeamComponents(ctx.scene, "BreakablePlatform"))
                if (platform.TryGetComponent<Collider2D>(out var collider)) collider.isTrigger = false;
            EndLevel(ctx, pausePrefab);
        }

        /// <summary>Scene_02_Cave: the polar bear guards the path to the igloo door that leads to the beach.</summary>
        private static void IntegrateLevel2(GameObject pausePrefab)
        {
            var ctx = BeginLevel(Level2Path, Level2Spawn);
            // The team's "Water_DeathZone" had no script, although WaterDeathTrigger.cs exists for it, so the water did not kill.
            var deathScript = TeamScript("Assets/level_2/WaterDeathTrigger.cs");
            foreach (var go in ctx.scene.GetRootGameObjects())
                foreach (var t in go.GetComponentsInChildren<Transform>(true))
                    if (t.name == "Water_DeathZone" && deathScript != null && t.GetComponent(deathScript) == null)
                    {
                        t.gameObject.AddComponent(deathScript);
                        Debug.Log("[PenguinSetup] Scene_02_Cave: added WaterDeathTrigger to Water_DeathZone");
                    }
            var bear = PlaceTeamPrefab("Bear", new Vector2(18.5f, 2.2f), ctx.root);
            bear.SetActive(true); // Bear.prefab is saved inactive
            SetRefIfPresent(bear.GetComponent("BearController"), "bearHeartsParent", ctx.hud.bearHearts);
            SetRefIfEmpty(bear.GetComponent("BearController"), "heartContainerPrefab", HeartContainerPrefab());
            // The bear is a mid-game fight: its death must not show the team's "You Win!" panel,
            // whose Next button would load the next build scene and skip the rest of the story.
            var bearSo = new SerializedObject(bear.GetComponent("BearController"));
            var bearWin = bearSo.FindProperty("showWinScreenOnDeath");
            if (bearWin != null) { bearWin.boolValue = false; bearSo.ApplyModifiedPropertiesWithoutUndo(); }
            else Debug.LogWarning("[PenguinSetup] BearController has no showWinScreenOnDeath field; its death will show the You Win panel mid-game.");
            EndLevel(ctx, pausePrefab);
        }

        /// <summary>Scene_03_Beach: the seal boss waits on the long beach at the end; defeating it plays the ending.</summary>
        private static void IntegrateLevel3(GameObject pausePrefab)
        {
            var ctx = BeginLevel(Level3Path, Level3Spawn);

            // The seal sleeps until the penguin reaches the beach, because its movement code hops toward the penguin from any distance.
            var seal = PlaceTeamPrefab("Seal", new Vector2(26f, 0.5f), ctx.root);
            var sealController = seal.GetComponent("SealController") as Behaviour;
            sealController.enabled = false;
            var victory = seal.GetComponent("PenguinVictoryManager") as Behaviour;
            if (victory != null) victory.enabled = false; // the ending cutscene replaces the "You Win!" panel (see README)
            SetRefIfPresent(seal.GetComponent("SealHeartUI"), "sealHeartsParent", ctx.hud.sealHearts);
            SetRefIfEmpty(seal.GetComponent("SealHeartUI"), "heartContainerPrefab", HeartContainerPrefab());

            var arena = new GameObject("SealArena (wakes the seal)");
            arena.transform.SetParent(ctx.root);
            arena.transform.position = new Vector3(23.5f, 1.5f, 0);
            var arenaCollider = arena.AddComponent<BoxCollider2D>();
            arenaCollider.isTrigger = true;
            arenaCollider.size = new Vector2(15f, 8f);
            var wake = arena.AddComponent<ActivateOnPlayerEnter>();
            var wakeSo = new SerializedObject(wake);
            var wakeList = wakeSo.FindProperty("activate");
            wakeList.arraySize = 1;
            wakeList.GetArrayElementAtIndex(0).objectReferenceValue = sealController;
            wakeSo.ApplyModifiedPropertiesWithoutUndo();

            // INTEGRATION POINT 2: the seal's health reaches 0 -> ending cutscene (after its death animation).
            var handoff = new GameObject("SealDefeated -> Ending (SealDefeatWatcher)");
            handoff.transform.SetParent(ctx.root);
            var handoffComponent = handoff.AddComponent<SealDefeatedHandoff>();
            var handoffSo = new SerializedObject(handoffComponent);
            handoffSo.FindProperty("delaySeconds").floatValue = 1.2f;
            handoffSo.ApplyModifiedPropertiesWithoutUndo();
            var watcher = handoff.AddComponent<SealDefeatWatcher>();
            SetRef(watcher, "seal", sealController);

            EndLevel(ctx, pausePrefab);
        }

        /// <summary>Opens a team level, replaces this generator's previous integration object, and adds the HUD and the penguin.</summary>
        private static LevelContext BeginLevel(string path, Vector2 spawn)
        {
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            foreach (var go in scene.GetRootGameObjects())
                if (go.name == IntegrationRootName) Object.DestroyImmediate(go);
            var ctx = new LevelContext { scene = scene, bounds = LevelBounds(scene) };
            ctx.root = new GameObject(IntegrationRootName).transform;
            var spawnPoint = new GameObject("PenguinSpawn").transform;
            spawnPoint.SetParent(ctx.root);
            spawnPoint.position = spawn;
            ctx.hud = PlaceTeamHud(ctx.root);
            ctx.penguin = PlaceTeamPenguin(spawn, ctx.hud, ctx.root);
            return ctx;
        }

        private static void EndLevel(LevelContext ctx, GameObject pausePrefab)
        {
            int ground = AssignGroundLayer(ctx.scene);
            AddFallZone(ctx);
            AddCameraFollow(ctx);
            PlacePauseMenu(pausePrefab, ctx.penguin, ctx.root);
            EditorSceneManager.MarkSceneDirty(ctx.scene);
            EditorSceneManager.SaveScene(ctx.scene);
            Debug.Log($"[PenguinSetup] {ctx.scene.name}: integration added, {ground} level colliders on the Ground layer, camera bounds {ctx.bounds}");
        }

        /// <summary>The area the camera may show: the level's background picture (sorting layer "Background"), or the tiles.</summary>
        private static Rect LevelBounds(Scene scene)
        {
            Bounds? best = null;
            foreach (var go in scene.GetRootGameObjects())
                foreach (var sr in go.GetComponentsInChildren<SpriteRenderer>(true))
                    if (sr.sortingLayerName == "Background" && sr.sprite != null && (best == null || sr.bounds.size.x > best.Value.size.x))
                        best = sr.bounds;
            if (best == null)
                foreach (var go in scene.GetRootGameObjects())
                    foreach (var tr in go.GetComponentsInChildren<UnityEngine.Tilemaps.TilemapRenderer>(true))
                    {
                        var b = tr.bounds;
                        b.Expand(new Vector3(4f, 8f, 0f));
                        if (best == null) best = b; else { var u = best.Value; u.Encapsulate(b); best = u; }
                    }
            var bounds = best ?? new Bounds(Vector3.zero, new Vector3(40f, 20f, 0f));
            return Rect.MinMaxRect(bounds.min.x, bounds.min.y, bounds.max.x, bounds.max.y);
        }

        /// <summary>The team's PlayerController only treats layer 3 as ground, so solid level colliders on Default move to it.</summary>
        private static int AssignGroundLayer(Scene scene)
        {
            int count = 0;
            foreach (var go in scene.GetRootGameObjects())
            {
                if (go.name == IntegrationRootName) continue;
                foreach (var collider in go.GetComponentsInChildren<Collider2D>(true))
                {
                    if (collider.isTrigger || collider.gameObject.layer != 0) continue;
                    collider.gameObject.layer = GroundLayer;
                    count++;
                }
            }
            return count;
        }

        /// <summary>Falling out of the level restarts it, through the team's WaterDeathTrigger (it goes through SceneFlow).</summary>
        private static void AddFallZone(LevelContext ctx)
        {
            var zone = new GameObject("FallZone (restarts the level)");
            zone.transform.SetParent(ctx.root);
            zone.transform.position = new Vector3(ctx.bounds.center.x, ctx.bounds.yMin - 4f, 0f);
            var box = zone.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(ctx.bounds.width + 40f, 2f);
            var death = TeamScript("Assets/level_2/WaterDeathTrigger.cs");
            if (death != null) zone.AddComponent(death);
            else Debug.LogError("[PenguinSetup] Assets/level_2/WaterDeathTrigger.cs not found; the fall zone does nothing.");
        }

        private static void AddCameraFollow(LevelContext ctx)
        {
            Camera cam = null;
            foreach (var go in ctx.scene.GetRootGameObjects())
                foreach (var c in go.GetComponentsInChildren<Camera>(true))
                    if (c.CompareTag("MainCamera")) cam = c;
            if (cam == null) { Debug.LogError($"[PenguinSetup] {ctx.scene.name} has no Main Camera."); return; }
            foreach (var old in cam.GetComponents<CameraFollow2D>()) Object.DestroyImmediate(old);
            var follow = cam.gameObject.AddComponent<CameraFollow2D>();
            follow.Target = ctx.penguin.transform;
            follow.Bounds = ctx.bounds;
            EditorUtility.SetDirty(follow);
        }

        private static IEnumerable<MonoBehaviour> TeamComponents(Scene scene, string typeName)
        {
            foreach (var go in scene.GetRootGameObjects())
                foreach (var mb in go.GetComponentsInChildren<MonoBehaviour>(true))
                    if (mb != null && mb.GetType().Name == typeName) yield return mb;
        }

        private static void RemoveMissingScripts(Scene scene, string objectName)
        {
            foreach (var go in scene.GetRootGameObjects())
                foreach (var t in go.GetComponentsInChildren<Transform>(true))
                    if (t.name == objectName)
                    {
                        int removed = GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
                        if (removed > 0) Debug.Log($"[PenguinSetup] {scene.name}: removed {removed} missing script(s) from '{objectName}'");
                    }
        }

        private static Type TeamScript(string path)
        {
            var script = AssetDatabase.LoadAssetAtPath<MonoScript>(path);
            return script != null ? script.GetClass() : null;
        }

        /// <summary>The team's HeartSystem canvas: hearts, win/lose panels, BattleResultManager and its EventSystem.</summary>
        private static TeamHud PlaceTeamHud(Transform parent)
        {
            var root = PlaceTeamPrefab("HeartSystem", Vector2.zero, parent);
            // The prefab carries a second PlayerStats. Two PlayerStats make PlayerStats.Instance point at the wrong one,
            // so the instance in these demo scenes drops it; the penguin keeps its own.
            var duplicate = root.GetComponent("PlayerStats");
            if (duplicate != null)
            {
                try { Object.DestroyImmediate(duplicate); }
                catch (Exception)
                {
                    PrefabUtility.UnpackPrefabInstance(root, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction);
                    Object.DestroyImmediate(root.GetComponent("PlayerStats"));
                }
            }
            return new TeamHud
            {
                root = root,
                playerHearts = FindChild(root.transform, "PlayerHeartsParent"),
                bearHearts = FindChild(root.transform, "BearHeartsParent"),
                sealHearts = FindChild(root.transform, "SealHeartsParent"),
            };
        }

        private static GameObject PlaceTeamPenguin(Vector2 position, TeamHud hud, Transform parent)
        {
            var penguin = PlaceTeamPrefab("penguin", position, parent);
            penguin.name = "penguin"; // the team's scripts look it up by this exact name
            // Without a hearts parent, PlayerHeartUI uses the penguin itself and deletes its GroundCheck/AttackPoint children.
            SetRefIfPresent(penguin.GetComponent("PlayerHeartUI"), "playerHeartsParent", hud.playerHearts);
            return penguin;
        }

        private static GameObject PlaceTeamPrefab(string name, Vector2 position, Transform parent)
        {
            string path = $"{TeamRoot}/Prefabs/{name}.prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path) ?? throw new Exception("Team prefab not found: " + path);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            if (instance.GetComponent<RectTransform>() == null) instance.transform.position = position;
            return instance;
        }

        private static GameObject HeartContainerPrefab() =>
            AssetDatabase.LoadAssetAtPath<GameObject>(TeamRoot + "/HealthHeartSystem/Prefabs/HeartContainer.prefab");

        private static void PlacePauseMenu(GameObject pausePrefab, GameObject penguin, Transform parent)
        {
            var pause = (GameObject)PrefabUtility.InstantiatePrefab(pausePrefab, parent);
            // The team's PlayerController reads Input in Update (which still runs at timeScale 0), so the pause menu disables it.
            var playerController = penguin.GetComponent("PlayerController") as Behaviour;
            var so = new SerializedObject(pause.GetComponent<PauseMenuController>());
            var list = so.FindProperty("disableWhilePaused");
            list.arraySize = playerController != null ? 1 : 0;
            if (playerController != null) list.GetArrayElementAtIndex(0).objectReferenceValue = playerController;
            // The team's HUD puts the boss hearts along the top-right edge, so the pause button sits just below them.
            so.FindProperty("pauseButtonHudOffset").vector2Value = new Vector2(0f, 50f);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Transform FindChild(Transform root, string trimmedName)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.name.Trim() == trimmedName) return t;
            return null;
        }

        private static void SetRefIfPresent(Component target, string property, Object value)
        {
            if (target == null || value == null) return;
            SetRef(target, property, value);
        }

        private static void SetRefIfEmpty(Component target, string property, Object value)
        {
            if (target == null || value == null) return;
            var so = new SerializedObject(target);
            var p = so.FindProperty(property);
            if (p == null || p.objectReferenceValue != null) return;
            p.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void ConfigureTagsAndLayers()
        {
            var tagManager = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset").FirstOrDefault();
            if (tagManager == null) return;
            var so = new SerializedObject(tagManager);
            var tags = so.FindProperty("tags");
            bool hasEnemy = false;
            for (int i = 0; i < tags.arraySize; i++) hasEnemy |= tags.GetArrayElementAtIndex(i).stringValue == "Enemy";
            if (!hasEnemy)
            {
                tags.InsertArrayElementAtIndex(tags.arraySize);
                tags.GetArrayElementAtIndex(tags.arraySize - 1).stringValue = "Enemy";
            }
            var layers = so.FindProperty("layers");
            void Name(int index, string layerName)
            {
                var p = layers.GetArrayElementAtIndex(index);
                if (string.IsNullOrEmpty(p.stringValue)) p.stringValue = layerName;
            }
            Name(GroundLayer, "Ground");
            Name(EnemyLayer, "Enemy");
            Name(PlayerLayer, "Player");
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ------------------------------------------------------------------ build list and config

        private static void RegisterBuildScenes()
        {
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MainMenuPath, true),
                new EditorBuildSettingsScene(OpeningPath, true),
                new EditorBuildSettingsScene(Level1Path, true),
                new EditorBuildSettingsScene(Level2Path, true),
                new EditorBuildSettingsScene(Level3Path, true),
                new EditorBuildSettingsScene(EndingPath, true),
            };
        }

        private static void BuildConfig()
        {
            EnsureFolder(Path.GetDirectoryName(ConfigPath));
            var config = AssetDatabase.LoadAssetAtPath<SceneFlowConfig>(ConfigPath);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<SceneFlowConfig>();
                AssetDatabase.CreateAsset(config, ConfigPath);
            }
            config.mainMenu = SceneReference.FromPath(MainMenuPath);
            config.openingCutscene = SceneReference.FromPath(OpeningPath);
            config.endingCutscene = SceneReference.FromPath(EndingPath);
            config.levels = new List<SceneFlowConfig.Level>
            {
                new SceneFlowConfig.Level { levelId = "Level01_Snow", displayName = "Level 1 - Snow", scene = SceneReference.FromPath(Level1Path) },
                new SceneFlowConfig.Level { levelId = "Level02_Cave", displayName = "Level 2 - Ice Cave", scene = SceneReference.FromPath(Level2Path) },
                new SceneFlowConfig.Level { levelId = "Level03_Beach", displayName = "Level 3 - Beach", scene = SceneReference.FromPath(Level3Path) },
            };
            config.holeLeadsToLevelId = "Level02_Cave";
            config.saveKey = ProgressSave.DefaultKey;
            EditorUtility.SetDirty(config);
        }

        // ------------------------------------------------------------------ builds

        private static void Build(string path, string[] defines, string productName)
        {
            string previousProduct = PlayerSettings.productName;
            PlayerSettings.productName = productName; // separate PlayerPrefs for the autotest build
            try
            {
                var options = new BuildPlayerOptions
                {
                    scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                    locationPathName = path,
                    target = BuildTarget.StandaloneWindows64,
                    options = BuildOptions.None,
                    extraScriptingDefines = defines,
                };
                var report = BuildPipeline.BuildPlayer(options);
                Debug.Log($"PENGUIN_BUILD {report.summary.result} {path} errors={report.summary.totalErrors} size={report.summary.totalSize}");
                if (Application.isBatchMode && report.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
            }
            finally
            {
                PlayerSettings.productName = previousProduct;
            }
        }

        // ------------------------------------------------------------------ UI helpers

        private static Camera NewCamera(Color background)
        {
            var go = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = go.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = background;
            cam.orthographic = true;
            cam.orthographicSize = 5.625f;
            go.transform.position = new Vector3(0, 0, -10);
            go.AddComponent<AudioListener>();
            return cam;
        }

        private static GameObject NewCanvas(string name, int sortingOrder)
        {
            var go = new GameObject(name, typeof(RectTransform)) { layer = 5 };
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            canvas.pixelPerfect = true;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = Reference;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            scaler.referencePixelsPerUnit = 100f;
            go.AddComponent<GraphicRaycaster>();
            return go;
        }

        private static GameObject NewUI(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform)) { layer = 5 };
            go.transform.SetParent(parent, false);
            return go;
        }

        private static Image NewImage(Transform parent, string name, Sprite sprite)
        {
            var image = NewUI(name, parent).AddComponent<Image>();
            image.sprite = sprite;
            return image;
        }

        private static Text NewText(Transform parent, string name, string content, int size, TextAnchor alignment, Color color,
            Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 boxSize, bool shadow)
        {
            var text = NewUI(name, parent).AddComponent<Text>();
            text.font = font;
            text.text = content;
            text.fontSize = size;
            text.alignment = alignment;
            text.color = color;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            text.supportRichText = false;
            Place(text.rectTransform, anchor, pivot, position, boxSize);
            if (shadow)
            {
                var s = text.gameObject.AddComponent<Shadow>();
                s.effectColor = new Color(Ink.r, Ink.g, Ink.b, 0.9f);
                s.effectDistance = new Vector2(4, -4);
            }
            return text;
        }

        private static Button NewButton(Transform parent, string name, string label, int fontSize, Vector2 anchor, Vector2 pivot,
            Vector2 position, Vector2 size, bool feedback)
        {
            var image = NewImage(parent, name, Sprite(ArtUI + "/button_normal.png"));
            image.type = Image.Type.Sliced;
            Place(image.rectTransform, anchor, pivot, position, size);
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.SpriteSwap;
            var highlighted = Sprite(ArtUI + "/button_highlighted.png");
            button.spriteState = new SpriteState
            {
                highlightedSprite = highlighted,
                selectedSprite = highlighted,
                pressedSprite = Sprite(ArtUI + "/button_pressed.png"),
                disabledSprite = Sprite(ArtUI + "/button_disabled.png"),
            };
            if (label == null) return button;

            var text = NewText(image.transform, "Label", label, fontSize, TextAnchor.MiddleCenter, Frost,
                Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, true);
            Stretch(text.rectTransform, new Vector2(12, 8), new Vector2(-12, -4));
            if (!feedback) return button;

            var marker = NewImage(image.transform, "SelectionMarker", Sprite(ArtUI + "/icon_select_arrow.png"));
            marker.raycastTarget = false;
            Place(marker.rectTransform, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(-14, 0), new Vector2(30, 35));
            marker.gameObject.SetActive(false);
            var fb = image.gameObject.AddComponent<MenuButtonFeedback>();
            SetRef(fb, "selectionMarker", marker.rectTransform);
            SetRef(fb, "label", text);
            return button;
        }

        private static void Place(RectTransform rect, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private static void Stretch(RectTransform rect, Vector2 offsetMin = default, Vector2 offsetMax = default)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
        }

        // ------------------------------------------------------------------ misc helpers

        private static Sprite Sprite(string path)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null) throw new Exception("Sprite not found: " + path);
            return sprite;
        }

        private static void SetRef(Object target, string property, Object value)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(property) ?? throw new Exception($"{target.GetType().Name}.{property} not found");
            p.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetFloat(Object target, string property, float value)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(property) ?? throw new Exception($"{target.GetType().Name}.{property} not found");
            p.floatValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Save(UnityEngine.SceneManagement.Scene scene, string path)
        {
            EnsureFolder(Path.GetDirectoryName(path));
            if (!EditorSceneManager.SaveScene(scene, path)) throw new Exception("Could not save " + path);
        }

        private static void EnsureFolder(string folder)
        {
            folder = folder.Replace('\\', '/');
            if (AssetDatabase.IsValidFolder(folder)) return;
            string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }

        private static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out var color);
            return color;
        }
    }
}
