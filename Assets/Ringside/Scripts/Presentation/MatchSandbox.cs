using System.Collections.Generic;
using Ringside.Data;
using Ringside.Sim;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Ringside.Presentation
{
    /// <summary>
    /// Standalone dev entry: drop this ONE component on an empty GameObject in an empty scene and press Play.
    /// Builds camera, light, arena, wrestlers and UI from code, shows the Tale of the Tape, then plays an
    /// exhibition match. Keys: 1/2/4 speed, S skip, P pep talk, F call finish, T tactics, R replay,
    /// H highlights, N new singles, G new tag match, Space rings the bell. Every key has an on-screen button.
    /// Menu: Ringside > Create Match Sandbox Scene builds and saves a scene with this component.
    /// </summary>
    public sealed class MatchSandbox : MonoBehaviour
    {
        [Range(0, 3)] public int Tier = 1;
        public bool TagMatch;
        public bool ShowTaleOfTheTape = true;
        public Stakes Stakes = Stakes.Standard;
        [Tooltip("0 = random seed each match")] public int Seed;

        Label _status;
        System.Action _pendingBell;

        void Start()
        {
            CameraRig.Ensure();
            MatchDirector.Ensure();
            BuildToolbar();
            NewMatch();
        }

        void BuildToolbar()
        {
            var bar = UiKit.Column(Align.Stretch);
            bar.name = "SandboxToolbar";
            bar.style.position = Position.Absolute;
            bar.style.left = 24; bar.style.top = 150; bar.style.width = 300;
            var box = UiKit.Box(new Color(0.05f, 0.04f, 0.08f, 0.75f), 12, 10);
            box.Add(UiKit.Label("MATCH SANDBOX", 18, UiKit.Gold, true));
            box.Add(UiKit.Button("New singles [N]", () => { TagMatch = false; NewMatch(); }, UiKit.ButtonBg, 18));
            box.Add(UiKit.Button("New tag match [G]", () => { TagMatch = true; NewMatch(); }, UiKit.ButtonBg, 18));
            box.Add(UiKit.Button("Tier +1 (next match)", () => { Tier = (Tier + 1) % 4; UpdateStatus(); }, UiKit.ButtonBg, 18));
            box.Add(UiKit.Button("Replay [R]", () => MatchDirector.Instance?.Replay(), UiKit.ButtonBg, 18));
            box.Add(UiKit.Button("Highlights [H]", () => MatchDirector.Instance?.WatchHighlights(), UiKit.ButtonBg, 18));
            _status = UiKit.Label("", 16, UiKit.Muted);
            box.Add(_status);
            bar.Add(box);
            UiKit.Root.Add(bar);
            UpdateStatus();
        }

        void UpdateStatus()
        {
            if (_status != null) _status.text = $"Tier {Tier} | {(TagMatch ? "Tag" : "Singles")} | {Stakes}";
        }

        public void NewMatch()
        {
            UpdateStatus();
            ResultsPanel.Hide();
            TaleOfTheTapeScreen.Hide();
            var cfg = MakeConfig();
            if (ShowTaleOfTheTape)
            {
                _pendingBell = () => Begin(cfg);
                TaleOfTheTapeScreen.Show(cfg, 50, cfg.RivalryMeter > 0 ? "They have met before. It got heated." : "", () => { _pendingBell = null; Begin(cfg); });
            }
            else Begin(cfg);
        }

        MatchConfig MakeConfig()
        {
            int seed = Seed != 0 ? Seed : Random.Range(1, int.MaxValue);
            var rng = new System.Random(seed);
            var pool = PlaceholderRoster.All();
            var picks = new List<WrestlerSnapshot>();
            int need = TagMatch ? 4 : 2;
            while (picks.Count < need)
            {
                var w = pool[rng.Next(pool.Count)];
                if (!picks.Contains(w)) picks.Add(w);
            }
            var cfg = TagMatch
                ? MatchConfig.Tag(picks[0], picks[1], picks[2], picks[3], Tier, seed)
                : MatchConfig.Singles(picks[0], picks[1], Tier, seed, Stakes);
            cfg.Stakes = Stakes;
            cfg.RivalryMeter = rng.Next(0, 3) == 0 ? rng.Next(30, 90) : 0;
            cfg.HasHistory = cfg.RivalryMeter > 0;
            cfg.ArenaName = new[] { "Mulligan's Backyard", "Eastside Rec Center", "Channel 9 Arena", "The Grand Dome" }[Mathf.Clamp(Tier, 0, 3)];
            return cfg;
        }

        void Begin(MatchConfig cfg)
        {
            var opts = new MatchPresentationOptions { AvgPopularity = 50, ArenaName = cfg.ArenaName };
            MatchDirector.Play(cfg, opts, r => Debug.Log($"[Ringside] Sandbox match over: team {(r.WinningTeam == 0 ? "A" : "B")} won in {r.Ticks} ticks. Press N for another."));
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null) return;
            var d = MatchDirector.Instance;
            if (kb.spaceKey.wasPressedThisFrame && TaleOfTheTapeScreen.IsOpen && _pendingBell != null)
            {
                var bell = _pendingBell; _pendingBell = null;
                TaleOfTheTapeScreen.Hide();
                bell();
                return;
            }
            if (kb.nKey.wasPressedThisFrame) { TagMatch = false; NewMatch(); return; }
            if (kb.gKey.wasPressedThisFrame) { TagMatch = true; NewMatch(); return; }
            if (d == null) return;
            if (kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame) d.SetSpeed(Balance.SpeedSlow);
            if (kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame) d.SetSpeed(Balance.SpeedNormal);
            if (kb.digit4Key.wasPressedThisFrame || kb.numpad4Key.wasPressedThisFrame) d.SetSpeed(Balance.SpeedFast);
            if (kb.sKey.wasPressedThisFrame) d.SkipToResult();
            if (kb.pKey.wasPressedThisFrame) d.PepTalk();
            if (kb.fKey.wasPressedThisFrame) d.CallFinish();
            if (kb.tKey.wasPressedThisFrame) d.CycleTactics();
            if (kb.rKey.wasPressedThisFrame && !d.IsPlaying) d.Replay();
            if (kb.hKey.wasPressedThisFrame && !d.IsPlaying) d.WatchHighlights();
        }
    }
}
