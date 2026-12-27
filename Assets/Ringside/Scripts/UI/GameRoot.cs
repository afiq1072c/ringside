using System;
using System.Collections.Generic;
using Ringside.Career;
using Ringside.Presentation;
using UnityEngine;
using UnityEngine.UIElements;

namespace Ringside.UI
{
    /// <summary>
    /// The app. Drop this ONE component in an empty scene (Ringside > Create Game Scene does it) and press Play.
    /// Builds camera, the shared EventSystem (via the presentation UiKit, InputSystemUIInputModule, never twice),
    /// the manager UIDocument, the screen router, toasts and the save service; holds the CareerManager and runs
    /// the game flow: Title → New Career → tutorial match → Career hub (week actions, matches, falls, saves).
    /// </summary>
    public sealed partial class GameRoot : MonoBehaviour
    {
        public static GameRoot Instance { get; private set; }

        public CareerManager Career { get; private set; }
        public string Slot { get; private set; } = "";
        public GameSettings Settings { get; private set; }
        public SaveService Saves { get; private set; }
        public ScreenRouter Router { get; private set; }
        public Toasts Toasts { get; private set; }
        public HubScreen Hub { get; private set; }

        /// <summary>Last week's career log lines (newest last), for the hub's "this week" feed.</summary>
        public readonly List<CareerLogEntry> RecentLog = new List<CareerLogEntry>();
        public WeekReport LastReport { get; private set; }

        UIDocument _doc;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        void OnDestroy()
        {
            MatchDirector.SpeedPicked -= RememberMatchSpeed;
            if (Instance == this) Instance = null;
            DetachCareer();
        }

        void Start()
        {
            // Cap the frame rate: the game is 2D and turn-based between matches; uncapped it burns a full GPU core.
            QualitySettings.vSyncCount = 1;
            Application.targetFrameRate = Balance.UiTargetFrameRate;
            var cam = CameraRig.Ensure();
            cam.SetBackground(UiKit.Backdrop);
            // Touching the presentation UI root creates its UIDocument and the ONE EventSystem
            // (InputSystemUIInputModule) for the scene; the manager panel shares it.
            var _ = Ringside.Presentation.UiKit.Root;
            var director = MatchDirector.Ensure();
            MatchAudio.Ensure(director.transform);

            var uiGo = new GameObject("ManagerUI");
            uiGo.transform.SetParent(transform, false);
            _doc = UiKit.CreateDocument(uiGo, 0);
            Router = new ScreenRouter(this, _doc.rootVisualElement);
            Toasts = Toasts.Create(transform);
            gameObject.AddComponent<PadNav>().Init(this);

            Settings = GameSettings.Load();
            ApplyAudioSettings();
            ApplyWindowMode();
            Ringside.Presentation.AudioLevels.Changed -= OnPauseLevelChanged;
            Ringside.Presentation.AudioLevels.Changed += OnPauseLevelChanged;
            MatchDirector.SpeedPicked -= RememberMatchSpeed;
            MatchDirector.SpeedPicked += RememberMatchSpeed;
            try { Saves = new SaveService(); }
            catch (Exception e)
            {
                Debug.LogException(e);
                Toasts.Show("Saves unavailable", "Could not open the save folder: " + e.Message);
            }
            ShowBoot();
        }

        /// <summary>First screen of the launch: the boot intro (once per launch, Settings "Play intro"), else the title.
        /// The QA autoplayer never sees it (it also has a real Skip button, just in case).</summary>
        void ShowBoot()
        {
            bool autoplay = PlayerPrefs.GetInt(Autoplayer.FlagKey, 0) == 1 || FindAnyObjectByType<Autoplayer>() != null;
            if (Settings.PlayIntro && !autoplay && !IntroScreen.PlayedThisLaunch)
            {
                IntroScreen.MarkPlayed();
                Busy = false;
                Router.SetVisible(true);
                Router.Show(new IntroScreen());
                return;
            }
            IntroScreen.MarkPlayed();
            ShowTitle();
        }

        /// <summary>Keyboard shortcuts (New Input System; the controller is PadNav): Space = Quick week (Play week in simple mode), 1-9 = hub tabs,
        /// Esc = close a dismissable card or go back.</summary>
        void UpdateShortcuts()
        {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null && kb.f11Key.wasPressedThisFrame) { ToggleFullscreen(); return; }
            if (kb == null || Router == null || !Router.Visible) return;
            if (FallEventScreen.Open != null) return;
            if (kb.tabKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame ||
                kb.leftArrowKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame)
            {
                UiKit.KeyboardNav = true;
                // On the hub itself PadNav moves the outline with the arrows; a first focus from here would skip a button.
                if (kb.tabKey.wasPressedThisFrame || Router.HasModal || !(Router.Current is HubScreen)) Router.EnsureFocus();
            }
            // Esc: close the top dismissable modal / celebration, or go back from a sub-screen.
            if (kb.escapeKey.wasPressedThisFrame) { Router.HandleBack(); return; }
            if (Career == null || Busy || Router.HasModal) return;
            if (!(Router.Current is HubScreen hub)) return;
            if (kb.spaceKey.wasPressedThisFrame)
            {
                DoQuickWeek();
                return;
            }
            UnityEngine.InputSystem.Controls.KeyControl[] digits =
                { kb.digit1Key, kb.digit2Key, kb.digit3Key, kb.digit4Key, kb.digit5Key, kb.digit6Key, kb.digit7Key, kb.digit8Key, kb.digit9Key };
            for (int i = 0; i < digits.Length; i++)
                if (digits[i].wasPressedThisFrame) { hub.SelectByNumber(i + 1); return; }
        }

        // ------------------------------------------------------------------ navigation

        public void ShowTitle()
        {
            Busy = false;
            Router.SetVisible(true);
            Ringside.Presentation.Music.PlayMenu();
            Router.Show(new TitleScreen());
        }

        public void ShowNewCareer() => Router.Show(new NewCareerScreen());
        /// <summary>The look editor for the running career.</summary>
        public void ShowRestyle() { if (Career != null && !Busy) Router.Show(new NewCareerScreen(true)); }

        /// <summary>START GAME: a slow fade to black, the story's opening, then its last question: "What do I call you?"</summary>
        public void StartGame() => StoryPlayer.FromTitle(this, () =>
        {
            Ringside.Presentation.Music.Play(StoryScript.KiteTheme, 0.6f, 2f);
            ShowNewCareer();
        });

        public void ShowLoad() => Router.Show(new LoadScreen());
        public void ShowSettings(Action back) => Router.Show(new SettingsScreen(back));
        public void ShowGlobalHallOfFame() => Router.Show(new HallOfFameScreen());
        public void ShowCredits(Action back) => Router.Show(new CreditsScreen(back));

        public void ShowHub(HubTab tab = HubTab.Career)
        {
            if (Career == null) { ShowTitle(); return; }
            WalkMode = false;
            Router.SetVisible(true);
            Ringside.Presentation.Music.HubTier = Career.Player.Tier;
            if (tab == HubTab.Training) Ringside.Presentation.Music.PlayTraining(); else Ringside.Presentation.Music.PlayHub();
            Hub = Router.Show(new HubScreen(tab));
        }

        public void RefreshHub()
        {
            if (Hub != null && Router.Current == Hub) Hub.Refresh();
        }

        // ------------------------------------------------------------------ career lifecycle

        public void StartNewCareer(CareerOptions o)
        {
            o.InteractiveMatches = true;
            CareerManager cm;
            try { cm = CareerManager.NewCareer(o); }
            catch (Exception e)
            {
                Debug.LogException(e);
                Router.Message("Couldn't start the career", e.Message);
                return;
            }
            AttachCareer(cm, SaveService.SlotFor(cm.Save));
            Autosave();
            BeginFirstWeek();
        }

        public void LoadCareer(CareerSave save, string slot)
        {
            if (save == null) return;
            CareerManager cm;
            try { cm = CareerManager.Load(save, new CareerOptions { InteractiveMatches = true }); }
            catch (Exception e)
            {
                Debug.LogException(e);
                Router.Message("Couldn't load the career", e.Message);
                return;
            }
            AttachCareer(cm, slot);
            ShowHub();
            RunInterstitials(null, WeekKind.Normal, false);
        }

        public void LoadSlot(string slot)
        {
            if (Saves == null) return;
            var s = Saves.LoadRobust(slot, out var note);
            if (s == null) { Router.Message("Save can't be read", note.Trim()); return; }
            if (note.Contains("Restored")) Toasts.Show("Save recovered", note.Trim());
            LoadCareer(s, slot);
        }

        void AttachCareer(CareerManager cm, string slot)
        {
            DetachCareer();
            Career = cm;
            Cinematics.CareerSource = () => Career;
            Cinematics.FoeName = null;
            Cinematics.FriendName = null;
            _debutShown = -1;
            Slot = slot;
            RecentLog.Clear();
            LastReport = null;
            LastWeekDeltas.Clear();
            cm.OnMilestone += OnMilestone;
            cm.OnLog += OnCareerLog;
            if (Saves != null) Saves.Attach(cm, slot);
            Settings.LastSlot = slot;
            Settings.Save();
        }

        void DetachCareer()
        {
            _weekBefore = null;
            _weekLog.Clear();
            WalkMode = false;
            if (Career == null) return;
            Career.OnMilestone -= OnMilestone;
            Career.OnLog -= OnCareerLog;
            // SaveStore.AttachAutoBackup has no detach: the old manager is dropped, so its hook goes with it.
            Career = null;
        }

        public void QuitToTitle()
        {
            if (Career != null) Autosave();
            DetachCareer();
            Hub = null;
            ShowTitle();
        }

        void OnMilestone(MilestoneRecord m)
        {
            // During a week the milestone gets a full celebration card (from the MILESTONE log line).
            if (!MilestoneCelebratedThisWeek) Toasts.Show("MILESTONE: " + UiFormat.MilestoneTitle(m.Type), m.Detail, UiKit.Purple);
            Career?.Milestones.ClearToasts();
        }

        void OnCareerLog(CareerLogEntry e)
        {
            RecentLog.Add(e);
            RecordWeekLog(e);
            while (RecentLog.Count > Balance.UiWeekFeedLines * 4) RecentLog.RemoveAt(0);
        }

        /// <summary>Save after each week (the pre-tick backup is SaveStore.AttachAutoBackup).</summary>
        public bool Autosave()
        {
            if (Career == null || Saves == null || string.IsNullOrEmpty(Slot)) return false;
            if (!Saves.TrySave(Slot, Career.Save, out var err))
            {
                Toasts.Show("Autosave failed", err);
                return false;
            }
            return true;
        }

        // ------------------------------------------------------------------ settings

        public void ApplyAudioSettings()
        {
            AudioListener.volume = Mathf.Clamp01(Settings.MasterVolume);
            Ringside.Presentation.Music.SetVolume(Settings.MusicVolume);
            Ringside.Presentation.AudioLevels.Master = Settings.MasterVolume;
            Ringside.Presentation.AudioLevels.Music = Settings.MusicVolume;
            Ringside.Presentation.AudioLevels.Sfx = Settings.SfxVolume;
            Ringside.Presentation.AudioLevels.Crowd = Settings.CrowdVolume;
        }

        /// <summary>The in-match pause menu changed a level: store it and apply it at once.</summary>
        void OnPauseLevelChanged(string channel)
        {
            var a = Ringside.Presentation.AudioLevels.Get(channel);
            switch (channel)
            {
                case "Master": Settings.MasterVolume = a; break;
                case "Music": Settings.MusicVolume = a; break;
                case "Sfx": Settings.SfxVolume = a; break;
                default: Settings.CrowdVolume = a; break;
            }
            SaveSettings();
        }

        /// <summary>Apply the saved window mode (0 windowed, 1 fullscreen). 2 = leave the player's default.</summary>
        public void ApplyWindowMode()
        {
            if (Settings.WindowMode == 2) return;
            Screen.fullScreenMode = Settings.WindowMode == 1 ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
        }

        public void ToggleFullscreen()
        {
            bool full = Screen.fullScreenMode != FullScreenMode.Windowed;
            Settings.WindowMode = full ? 0 : 1;
            SaveSettings();
            ApplyWindowMode();
        }

        /// <summary>Esc on the hub: the game menu (resume, save, settings, load, quit).</summary>
        public void ShowGameMenu()
        {
            if (Career == null || Busy || Router.HasModal) return;
            var modal = UiKit.Modal(out var card, 520, UiKit.Yellow);
            card.Add(UiKit.Headline("MENU", 52, UiKit.Paper));
            card.Add(UiKit.Text(Career.Player.Name + " · " + UiFormat.Week(Career.Week), 16, UiKit.Muted));
            var col = UiKit.Column(); col.style.marginTop = 10;
            col.Add(UiKit.Button("Resume", () => Router.CloseModal(modal), UiKit.Red, UiKit.Paper, 24));
            col.Add(UiKit.Button("Save now", () => { if (Autosave()) Toasts.Show("Saved", UiFormat.Week(Career.Week), UiKit.Green, Balance.UiShortToastSeconds); }, UiKit.Paper, null, 20));
            col.Add(UiKit.Button("Settings", () => { Router.CloseModal(modal); RememberWalk(); ShowSettings(ShowHome); }, UiKit.Paper, null, 20));
            col.Add(UiKit.Button("Save slots (load / delete)", () => { Router.CloseModal(modal); RememberWalk(); ShowLoad(); }, UiKit.Paper, null, 20));
            col.Add(UiKit.Button("Quit to title", () => Router.Confirm("Quit to the title?", "Your career is saved first.", "Quit", () => { Router.CloseModal(modal); QuitToTitle(); }), UiKit.PaperDim, null, 20));
            card.Add(col);
            Router.PushModal(modal);
            Router.SetDismiss(modal, () => Router.CloseModal(modal));
        }

        /// <summary>afiq (20 Dec): every match starts at 1x. The speed bar only changes the match on screen;
        /// the default speed is the one picked in Settings.</summary>
        void RememberMatchSpeed(float speed) { }

        public void SaveSettings()
        {
            Settings.Save();
            ApplyAudioSettings();
        }

        void Update()
        {
            UpdateWatchdog();
            UpdateShortcuts();
        }
    }
}
