using System;
using Ringside.Sim;
using UnityEngine;
using UnityEngine.UIElements;

namespace Ringside.Presentation
{
    /// <summary>
    /// The in-match pause menu (Esc or P). Freezes the match (Time.timeScale 0, audio paused), and offers volume,
    /// speed, a controls reminder and "skip to result". Closing it, or tearing the match down, restores both.
    /// </summary>
    public sealed class MatchPauseMenu
    {
        public static bool IsOpen { get; private set; }

        readonly Action<float> _setSpeed;
        readonly Action _skip;
        readonly Func<float> _getSpeed;
        VisualElement _root;
        float _savedScale = 1f;

        public MatchPauseMenu(Action<float> setSpeed, Func<float> getSpeed, Action skip)
        {
            _setSpeed = setSpeed; _getSpeed = getSpeed; _skip = skip;
        }

        public bool Visible => _root != null;

        public void Toggle() { if (Visible) Close(); else Open(); }

        public void Open()
        {
            if (Visible) return;
            _savedScale = Time.timeScale > 0f ? Time.timeScale : 1f;
            Time.timeScale = 0f;
            AudioListener.pause = true;
            IsOpen = true;
            Build();
        }

        public void Close()
        {
            if (_root != null) { _root.RemoveFromHierarchy(); _root = null; }
            if (IsOpen)
            {
                Time.timeScale = _savedScale;
                AudioListener.pause = false;
            }
            IsOpen = false;
        }

        void Build()
        {
            _root = UiKit.Overlay("MatchPause", new Color(0f, 0f, 0f, 0.7f), true);
            _root.style.alignItems = Align.Center;
            _root.style.justifyContent = Justify.Center;
            var card = UiKit.Box(UiKit.PanelBg, 14, 22);
            UiKit.Border(card, 4, UiKit.Gold);
            card.style.minWidth = 620;
            card.pickingMode = PickingMode.Position;
            _root.Add(card);

            card.Add(UiKit.Label("PAUSED", 48, UiKit.Gold, true));
            card.Add(UiKit.Label("The match is frozen. Esc or P resumes.", 16, UiKit.Muted));

            var sp = UiKit.Row(); sp.style.marginTop = 12; sp.style.flexWrap = Wrap.Wrap;
            sp.Add(UiKit.Label("Speed", 20, Color.white, true));
            foreach (var s in MatchSpeeds.Options)
            {
                float v = s;
                bool on = Mathf.Approximately(_getSpeed(), v);
                sp.Add(UiKit.Button(MatchSpeeds.Label(v), () => { _setSpeed(v); Rebuild(); }, on ? UiKit.ButtonHot : UiKit.ButtonBg, 18, 60));
            }
            card.Add(sp);

            card.Add(Vol("Master", "Master"));
            card.Add(Vol("Music", "Music"));
            card.Add(Vol("Sound effects", "Sfx"));
            card.Add(Vol("Crowd", "Crowd"));

            var help = UiKit.Label("Keys: 1 / 2 / 3 speed · S skip to result · Esc or P pause · Space or click skips an entrance\nController: LB / RB speed · Y skip to result · Start or B resumes · A skips an entrance", 14, UiKit.Muted);
            help.style.marginTop = 10;
            card.Add(help);

            var row = UiKit.Row(Justify.FlexEnd); row.style.marginTop = 14;
            row.Add(UiKit.Button("Skip to result", () => { Close(); _skip?.Invoke(); }, new Color(0.45f, 0.18f, 0.5f), 20));
            row.Add(UiKit.Button("Resume", Close, UiKit.ButtonHot, 24));
            card.Add(row);
        }

        void Rebuild()
        {
            if (_root == null) return;
            _root.RemoveFromHierarchy(); _root = null;
            Build();
        }

        VisualElement Vol(string label, string channel)
        {
            var r = UiKit.Row(); r.style.marginTop = 6; r.style.flexWrap = Wrap.NoWrap;
            var l = UiKit.Label(label, 20, Color.white, true); l.style.width = 170;
            r.Add(l);
            float v = AudioLevels.Get(channel);
            r.Add(UiKit.Button("-", () => { AudioLevels.Set(channel, Mathf.Round((AudioLevels.Get(channel) - 0.1f) * 10f) / 10f); Rebuild(); }, UiKit.ButtonBg, 20, 40));
            r.Add(UiKit.Bar(240, 18, UiKit.Gold, out var fill));
            UiKit.SetBar(fill, v);
            r.Add(UiKit.Button("+", () => { AudioLevels.Set(channel, Mathf.Round((AudioLevels.Get(channel) + 0.1f) * 10f) / 10f); Rebuild(); }, UiKit.ButtonBg, 20, 40));
            r.Add(UiKit.Label(Mathf.RoundToInt(v * 100) + "%", 18, Color.white));
            return r;
        }
    }
}
