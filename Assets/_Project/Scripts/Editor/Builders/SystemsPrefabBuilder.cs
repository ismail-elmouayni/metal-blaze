using MetalSlugX.Audio;
using MetalSlugX.Core;
using MetalSlugX.Game;
using MetalSlugX.UI;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using static MetalSlugX.EditorTools.BuilderUtil;
using static MetalSlugX.EditorTools.PrefabKit;

namespace MetalSlugX.EditorTools
{
    /// <summary>Builds Resources/Systems.prefab: persistent services, flow controller, overlay canvas and EventSystem.</summary>
    public static class SystemsPrefabBuilder
    {
        private static readonly Vector2 Mid = new Vector2(0.5f, 0.5f);

        public static void Run()
        {
            var rules = Asset<GameRules>("Rules/GameRules");
            var scoring = Asset<ScoringRules>("Rules/ScoringRules");
            var mission = Asset<MetalSlugX.Level.MissionData>("Level/Mission_Stage1_Medina");

            var root = new GameObject("Systems");
            var sr = root.AddComponent<SystemsRoot>();
            SetRef(sr, "rules", rules);
            SetRef(sr, "scoring", scoring);

            Child(root, "Input", Vector3.zero).AddComponent<InputReader>();
            var time = Child(root, "Time", Vector3.zero).AddComponent<TimeService>();
            SetRef(time, "hitStopChannel", Ev<FloatEventChannel>("HitStop"));
            Child(root, "SceneLoader", Vector3.zero).AddComponent<SceneLoader>();
            var audio = Child(root, "Audio", Vector3.zero).AddComponent<AudioService>();
            SetRef(audio, "sfxChannel", Ev<AudioCueEventChannel>("Sfx"));
            SetRef(audio, "musicChannel", Ev<MusicEventChannel>("Music"));
            SetRef(audio, "bossDefeated", Ev<VoidEventChannel>("BossDefeated"));

            var bridge = Child(root, "SessionBridge", Vector3.zero).AddComponent<GameSessionBridge>();
            SetRef(bridge, "scoring", scoring);
            SetRef(bridge, "enemyKilled", Ev<EnemyKilledEventChannel>("EnemyKilled"));
            SetRef(bridge, "scoreAward", Ev<ScoreAwardEventChannel>("ScoreAward"));
            SetRef(bridge, "prisonerRescued", Ev<PrisonerRescuedEventChannel>("PrisonerRescued"));
            SetRef(bridge, "playerShotFired", Ev<VoidEventChannel>("PlayerShotFired"));
            SetRef(bridge, "playerShotHit", Ev<VoidEventChannel>("PlayerShotHit"));
            SetRef(bridge, "scoreChanged", Ev<IntEventChannel>("ScoreChanged"));
            SetRef(bridge, "livesChanged", Ev<IntEventChannel>("LivesChanged"));
            SetRef(bridge, "creditsChanged", Ev<IntEventChannel>("CreditsChanged"));
            SetRef(bridge, "prisonersChanged", Ev<IntEventChannel>("PrisonersChanged"));
            SetRef(bridge, "sfx", Ev<AudioCueEventChannel>("Sfx"));
            SetRef(bridge, "oneUpCue", Cue<AudioCue>("SFX_OneUp"));

            var overlayGo = BuildOverlay(root);

            var flow = Child(root, "Flow", Vector3.zero).AddComponent<GameFlowController>();
            SetRef(flow, "rules", rules);
            SetRef(flow, "scoring", scoring);
            SetRef(flow, "mission", mission);
            SetRef(flow, "overlay", overlayGo.GetComponent<FlowOverlay>());
            SetRef(flow, "playerDied", Ev<VoidEventChannel>("PlayerDied"));
            SetRef(flow, "bossDefeated", Ev<VoidEventChannel>("BossDefeated"));
            SetString(flow, "titleSceneName", "Title");

            var es = Child(root, "EventSystem", Vector3.zero);
            es.AddComponent<UnityEngine.EventSystems.EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();

            Save(root, "Assets/_Project/Resources/Systems.prefab");
        }

        private static GameObject BuildOverlay(GameObject systems)
        {
            var canvas = UiKit.Canvas("Overlay", 100);
            canvas.transform.SetParent(systems.transform, false);
            var overlay = canvas.AddComponent<FlowOverlay>();

            // Banner
            var bannerGo = UiKit.Rect(canvas, "Banner").gameObject;
            UiKit.Stretch((RectTransform)bannerGo.transform);
            var bannerText = UiKit.Text(bannerGo, "Label", "MISSION", 28, TextAlignmentOptions.Center, Mid, Vector2.zero, new Vector2(620, 60));
            var banner = bannerGo.AddComponent<BannerView>();
            SetRef(banner, "label", bannerText);
            SetRef(banner, "root", bannerText.gameObject);

            // Pause menu
            var pause = Panel(canvas, "PauseMenu", new Color(0, 0, 0, 0.6f));
            UiKit.Text(pause, "Title", "PAUSED", 22, TextAlignmentOptions.Center, Mid, new Vector2(0, 70), new Vector2(300, 30));
            var resume = UiKit.Button(pause, "Resume", "RESUME", new Vector2(0, 25));
            var opts = UiKit.Button(pause, "Options", "OPTIONS", new Vector2(0, -5));
            var quit = UiKit.Button(pause, "Quit", "QUIT TO TITLE", new Vector2(0, -35));
            var pauseView = pause.AddComponent<PauseMenuView>();
            SetRef(pauseView, "resumeButton", resume);
            SetRef(pauseView, "optionsButton", opts);
            SetRef(pauseView, "quitButton", quit);

            // Options
            var options = Panel(canvas, "Options", new Color(0, 0, 0, 0.8f));
            UiKit.Text(options, "Title", "OPTIONS", 22, TextAlignmentOptions.Center, Mid, new Vector2(0, 90), new Vector2(300, 30));
            var ml = UiKit.Text(options, "MasterLabel", "MASTER", 10, TextAlignmentOptions.Center, Mid, new Vector2(0, 62), new Vector2(200, 14));
            var ms = UiKit.Slider(options, "Master", new Vector2(0, 48));
            var mul = UiKit.Text(options, "MusicLabel", "MUSIC", 10, TextAlignmentOptions.Center, Mid, new Vector2(0, 28), new Vector2(200, 14));
            var mus = UiKit.Slider(options, "Music", new Vector2(0, 14));
            var sl = UiKit.Text(options, "SfxLabel", "SFX", 10, TextAlignmentOptions.Center, Mid, new Vector2(0, -6), new Vector2(200, 14));
            var ss = UiKit.Slider(options, "Sfx", new Vector2(0, -20));
            var close = UiKit.Button(options, "Close", "BACK", new Vector2(0, -60));
            var optionsView = options.AddComponent<OptionsView>();
            SetRef(optionsView, "masterSlider", ms);
            SetRef(optionsView, "musicSlider", mus);
            SetRef(optionsView, "sfxSlider", ss);
            SetRef(optionsView, "masterLabel", ml);
            SetRef(optionsView, "musicLabel", mul);
            SetRef(optionsView, "sfxLabel", sl);
            SetRef(optionsView, "closeButton", close);

            // Continue
            var cont = Panel(canvas, "Continue", new Color(0, 0, 0, 0.6f));
            var countdown = UiKit.Text(cont, "Countdown", "CONTINUE? 10", 26, TextAlignmentOptions.Center, Mid, new Vector2(0, 20), new Vector2(500, 40));
            var credits = UiKit.Text(cont, "Credits", "CREDITS 03", 12, TextAlignmentOptions.Center, Mid, new Vector2(0, -20), new Vector2(300, 20));
            UiKit.Text(cont, "Hint", "PRESS START", 12, TextAlignmentOptions.Center, Mid, new Vector2(0, -45), new Vector2(300, 20));
            var contView = cont.AddComponent<ContinueView>();
            SetRef(contView, "countdownText", countdown);
            SetRef(contView, "creditsText", credits);

            // Tally
            var tallyGo = Panel(canvas, "Tally", new Color(0, 0, 0, 0.7f));
            UiKit.Text(tallyGo, "Title", "MISSION COMPLETE", 20, TextAlignmentOptions.Center, Mid, new Vector2(0, 110), new Vector2(500, 30));
            var lines = new TMP_Text[6];
            for (int i = 0; i < lines.Length; i++)
                lines[i] = UiKit.Text(tallyGo, "Line" + i, "", 14, TextAlignmentOptions.Center, Mid, new Vector2(0, 70 - i * 24), new Vector2(400, 22));
            var tallyView = tallyGo.AddComponent<TallyView>();
            SetRefArray(tallyView, "lines", lines);

            // Name entry
            var nameGo = Panel(canvas, "NameEntry", new Color(0, 0, 0, 0.8f));
            UiKit.Text(nameGo, "Title", "ENTER YOUR NAME", 18, TextAlignmentOptions.Center, Mid, new Vector2(0, 60), new Vector2(400, 30));
            var letters = new TMP_Text[3];
            for (int i = 0; i < 3; i++)
                letters[i] = UiKit.Text(nameGo, "Letter" + i, "A", 30, TextAlignmentOptions.Center, Mid, new Vector2(-40 + i * 40, 10), new Vector2(36, 40));
            UiKit.Text(nameGo, "Hint", "MOVE: CHANGE / ACCEPT: SUBMIT", 9, TextAlignmentOptions.Center, Mid, new Vector2(0, -30), new Vector2(500, 16));
            var nameView = nameGo.AddComponent<NameEntryView>();
            SetRefArray(nameView, "letters", letters);

            // High scores
            var hsGo = Panel(canvas, "HighScores", new Color(0, 0, 0, 0.85f));
            UiKit.Text(hsGo, "Title", "HIGH SCORES", 20, TextAlignmentOptions.Center, Mid, new Vector2(0, 100), new Vector2(400, 30));
            var rows = new TMP_Text[5];
            for (int i = 0; i < rows.Length; i++)
                rows[i] = UiKit.Text(hsGo, "Row" + i, "", 14, TextAlignmentOptions.Center, Mid, new Vector2(0, 60 - i * 24), new Vector2(400, 22));
            var hsView = hsGo.AddComponent<HighScoreView>();
            SetRefArray(hsView, "rows", rows);

            var gameOver = UiKit.Text(canvas, "GameOver", "GAME OVER", 30, TextAlignmentOptions.Center, Mid, Vector2.zero, new Vector2(500, 60));

            SetRef(overlay, "banner", banner);
            SetRef(overlay, "pauseMenu", pauseView);
            SetRef(overlay, "options", optionsView);
            SetRef(overlay, "continueView", contView);
            SetRef(overlay, "tally", tallyView);
            SetRef(overlay, "nameEntry", nameView);
            SetRef(overlay, "highScores", hsView);
            SetRef(overlay, "gameOverText", gameOver);
            return canvas;
        }

        private static GameObject Panel(GameObject parent, string name, Color color)
        {
            var img = UiKit.Panel(parent, name, color);
            return img.gameObject;
        }
    }
}
