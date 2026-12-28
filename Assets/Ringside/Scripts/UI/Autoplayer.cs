using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Ringside.Walk;
using UnityEngine;
using UnityEngine.UIElements;

namespace Ringside.UI
{
    /// <summary>
    /// Self-play QA bot. Started by the editor menu "Ringside/Autoplay Test" (PlayerPrefs flag), it clicks through the
    /// real game UI like a player: title → new career → tutorial → weeks in the rooms → matches → falls, and writes a log
    /// (every screen's text and buttons, every warning/error/exception) plus screenshots to Temp/ringside-autoplay/.
    /// Never ships behaviour: it only runs when that flag is set.
    /// </summary>
    public sealed partial class Autoplayer : MonoBehaviour
    {
        public const string FlagKey = "Ringside.Autoplay";
        public const string StepsKey = "Ringside.AutoplaySteps";
        /// <summary>Watch mode: matches play through at 3x (no skipping) and a stuck match is reported as FREEZE.</summary>
        public const string WatchKey = "Ringside.AutoplayWatch";
        bool _watch;
        int _matchStill;
        bool _set3x;

        static readonly string[] Avoid =
        {
            "quit", "menu", "settings", "load", "quick start", "hall of fame", "delete", "restore", "go back", "back", "reroll",
            "look around first", "older", "newer", "timeline", "save", "replay", "highlights", "watch highlights",
            "tier +1", "new tag match", "new singles", "simple mode", "try backups", "skip 8", "8w", "4w",
            "decline", "<", ">", "-", "+",
        };

        static readonly string[] Priority =
        {
            "new career", "step into the ring", "yes, this is the story", "let's go", "got it", "warm up and wrestle",
            "ring the bell", "face it (full screen)", "face it", "continue", "back to work", "done",
        };

        string _dir, _logPath;
        readonly StringBuilder _log = new StringBuilder();
        int _errors, _warnings, _shots, _clicks;
        System.Random _rng = new System.Random(7);
        string _lastSig = "";
        int _sameSig;
        readonly Dictionary<string, int> _clickCounts = new Dictionary<string, int>();
        float _startTime;
        readonly Dictionary<WalkSpotKind, int> _spotCounts = new Dictionary<WalkSpotKind, int>();
        int _walkX;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (PlayerPrefs.GetInt(FlagKey, 0) != 1) return;
            PlayerPrefs.DeleteKey(FlagKey);
            PlayerPrefs.Save();
            var go = new GameObject("Autoplayer");
            DontDestroyOnLoad(go);
            go.AddComponent<Autoplayer>();
        }

        void Awake()
        {
            _dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Temp", "ringside-autoplay"));
            try
            {
                if (Directory.Exists(_dir) && PlayerPrefs.GetInt("Ringside.AutoplayRemote", 0) != 1) foreach (var f in Directory.GetFiles(_dir)) File.Delete(f);
                Directory.CreateDirectory(_dir);
            }
            catch (Exception e) { Debug.LogWarning("[Autoplay] " + e.Message); }
            _logPath = Path.Combine(_dir, "log.txt");
            Application.logMessageReceived += OnLog;
#if UNITY_EDITOR
            Application.runInBackground = true;
            Write("editor focused: " + UnityEditorInternal.InternalEditorUtility.isApplicationActive);
#endif
            _startTime = Time.realtimeSinceStartup;
            Write("AUTOPLAY START " + DateTime.Now.ToString("HH:mm:ss") + " screen " + Screen.width + "x" + Screen.height);
        }

        void OnDestroy()
        {
            Application.logMessageReceived -= OnLog;
            Time.timeScale = 1f;
            Flush();
        }

        void OnLog(string msg, string stack, LogType type)
        {
            if (msg.StartsWith("[Autoplay]")) return;
            if (type == LogType.Warning) { _warnings++; Write("WARNING: " + msg); return; }
            if (type == LogType.Log) { Write("log: " + msg); return; }
            _errors++;
            Write(type.ToString().ToUpperInvariant() + ": " + msg + "\n" + Trim(stack, 1200));
        }

        void Write(string s) { _log.Append('[').Append((Time.realtimeSinceStartup - _startTime).ToString("0.0")).Append("s] ").AppendLine(s); }
        void Flush() { try { File.WriteAllText(_logPath, _log.ToString()); } catch (Exception) { } }
        static string Trim(string s, int n) => s == null ? "" : s.Length <= n ? s : s.Substring(0, n) + "…";

        IEnumerator Start()
        {
            int steps = Mathf.Clamp(PlayerPrefs.GetInt(StepsKey, 160), 10, 2000);
            _watch = PlayerPrefs.GetInt(WatchKey, 0) == 1;
            if (_watch) Write("WATCH MODE: matches play through at 3x");
            yield return new WaitForSecondsRealtime(1.5f);
#if UNITY_EDITOR
            if (PlayerPrefs.GetInt(RemoteKey, 0) == 1) { yield return Remote(); yield break; }
#endif
            for (int step = 0; step < steps; step++)
            {
                Time.timeScale = 3f; // matches play 3x so a run covers several weeks
                var buttons = new List<Button>();
                var texts = new List<string>();
                Collect(buttons, texts);
                string sig = string.Join("|", texts.Take(6)) + "#" + string.Join("|", buttons.Select(b => Label(b)));
                bool changed = sig != _lastSig;
                if (changed)
                {
                    _sameSig = 0;
                    Write("---- step " + step + " SCREEN: " + Trim(string.Join(" / ", texts.Distinct().Take(40)), 1500));
                    Write("     buttons: " + string.Join(" | ", buttons.Select(b => "[" + Label(b) + "]")));
                    if (_shots < 80) { Shot("s" + step.ToString("000")); }
                }
                else _sameSig++;
                _lastSig = sig;
                bool inMatch = buttons.Any(b => Label(b).Trim() == "3x");
                if (!inMatch) _set3x = false;
                if (_watch && inMatch)
                {
                    // The match clock is part of the screen text: unchanged for ~20 s of real time means it is stuck.
                    _matchStill = changed ? 0 : _matchStill + 1;
                    if (_matchStill == 20)
                    {
                        Write("FREEZE: match screen unchanged for 20 steps: " + Trim(string.Join(" / ", texts.Distinct().Take(14)), 600));
                        _errors++;
                        Shot("freeze_s" + step.ToString("000"));
                    }
                }
                else _matchStill = 0;

                var walk = Room();
                var pick = walk != null ? Walk(walk, buttons) : Choose(buttons);
                if (pick != null && (_sameSig == 0 || _sameSig % 3 == 0 || buttons.Count > 0))
                {
                    Write("     click [" + Label(pick) + "]");
                    Click(pick);
                    _clicks++;
                    _clickCounts[Label(pick)] = _clickCounts.TryGetValue(Label(pick), out var n) ? n + 1 : 1;
                }
                else if (walk == null && buttons.Count == 0) Write("     (no buttons: waiting)");
                Flush();
                yield return new WaitForSecondsRealtime(pick != null ? 0.9f : 1.5f);
            }
            Shot("zz_final");
#if UNITY_EDITOR
            Write("editor focused: " + UnityEditorInternal.InternalEditorUtility.isApplicationActive);
#endif
            Write("AUTOPLAY END: steps " + steps + ", clicks " + _clicks + ", errors " + _errors + ", warnings " + _warnings);
            Write("clicks by button: " + string.Join(", ", _clickCounts.OrderByDescending(k => k.Value).Select(k => k.Key + "=" + k.Value)));
            if (GameRoot.Instance != null && GameRoot.Instance.Career != null)
            {
                try { Write("career: " + GameRoot.Instance.Career.Save.Player.Name + " week " + GameRoot.Instance.Career.Save.Week); } catch (Exception e) { Write("career read failed: " + e.Message); }
            }
            Flush();
            Time.timeScale = 1f;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }

        void Shot(string name)
        {
            _shots++;
            try { ScreenCapture.CaptureScreenshot(Path.Combine(_dir, name + ".png")); } catch (Exception e) { Write("shot failed " + e.Message); }
        }

        /// <summary>A button's words: its own text, or the labels inside it (the story answers are built that way).</summary>
        internal static string Label(Button b) =>
            !string.IsNullOrWhiteSpace(b.text) ? b.text : string.Join(" ", b.Query<TextElement>().ToList().Where(t => t != b).Select(t => t.text));

        internal static void Collect(List<Button> buttons, List<string> texts)
        {
            var docs = FindObjectsByType<UIDocument>(FindObjectsSortMode.None).OrderByDescending(d => d.panelSettings != null ? d.panelSettings.sortingOrder * 1000 + d.sortingOrder : d.sortingOrder);
            foreach (var d in docs)
            {
                var root = d.rootVisualElement;
                if (root == null) continue;
                root.Query<VisualElement>().ForEach(e =>
                {
                    if (!Visible(e)) return;
                    if (e is Button b) { if (b.enabledInHierarchy && !string.IsNullOrWhiteSpace(Label(b))) buttons.Add(b); return; }
                    if (e is TextElement t && !(e.parent is Button) && !string.IsNullOrWhiteSpace(t.text)) texts.Add(t.text.Replace("\n", " "));
                });
            }
        }

        static bool Visible(VisualElement e)
        {
            for (var p = e; p != null; p = p.parent)
            {
                if (p.resolvedStyle.display == DisplayStyle.None || p.resolvedStyle.visibility == Visibility.Hidden || p.resolvedStyle.opacity < 0.05f) return false;
            }
            var r = e.worldBound;
            return r.width > 1 && r.height > 1 && !float.IsNaN(r.x);
        }

        /// <summary>The room the wrestler is free to move about in, or null (no room on screen, or a card over it).</summary>
        static WalkScreen Room()
        {
            var router = GameRoot.Instance != null ? GameRoot.Instance.Router : null;
            if (router == null || !router.Visible || router.HasModal || FallEventScreen.Open != null) return null;
            return router.Current as WalkScreen;
        }

        /// <summary>In a room: often let a week go by (or skip to the ring), otherwise walk to something and use it,
        /// the least-used kinds first. Returns the button to press, or null.</summary>
        Button Walk(WalkScreen walk, List<Button> buttons)
        {
            if (walk.X != _walkX) { _walkX = walk.X; return null; } // still on the way
            string label = walk.IsShowNight ? "skip to the ring" : "quick week";
            var button = buttons.FirstOrDefault(b => Label(b).Trim().ToLowerInvariant().StartsWith(label));
            if (button != null && _rng.NextDouble() < 0.45) return button;
            var spots = walk.Spots;
            if (spots.Count == 0) return button;
            int min = spots.Min(s => _spotCounts.TryGetValue(s.Kind, out var n) ? n : 0);
            var least = spots.Where(s => (_spotCounts.TryGetValue(s.Kind, out var n) ? n : 0) == min).ToList();
            var spot = least[_rng.Next(least.Count)];
            _spotCounts[spot.Kind] = min + 1;
            Write("     walk to [" + spot.Label + "]");
            walk.GoTo(spot);
            return null;
        }

        Button Choose(List<Button> buttons)
        {
            if (_watch)
            {
                var x3 = buttons.FirstOrDefault(b => Label(b).Trim() == "3x");
                if (x3 != null)
                {
                    if (_set3x) return null; // let the match play
                    _set3x = true;
                    return x3;
                }
            }
            var ok = buttons.Where(b => !Avoid.Any(a => Matches(Label(b), a))).ToList();
            foreach (var p in Priority)
            {
                var hit = buttons.FirstOrDefault(b => Label(b).Trim().ToLowerInvariant().StartsWith(p));
                if (hit != null && (_sameSig < 4 || _rng.Next(2) == 0)) return hit;
            }
            // One of the books: look around, then go back to the room.
            var app = GameRoot.Instance;
            if (app != null && app.Router.Current is BookScreen && !app.Router.HasModal && (ok.Count == 0 || _sameSig >= 3 || _rng.NextDouble() < 0.35))
            {
                var back = buttons.FirstOrDefault(b => Label(b).Trim() == "Back");
                if (back != null) return back;
            }
            if (ok.Count == 0) return null;
            // A quick week offered in a talk box is taken often: it moves the career on.
            var quick = ok.FirstOrDefault(b => Label(b).ToLowerInvariant().Contains("quick week") || Label(b).ToLowerInvariant().Contains("play week"));
            if (quick != null && _rng.NextDouble() < 0.45) return quick;
            // Prefer least-clicked buttons so the run explores.
            int min = ok.Min(b => _clickCounts.TryGetValue(Label(b), out var n) ? n : 0);
            var least = ok.Where(b => (_clickCounts.TryGetValue(Label(b), out var n) ? n : 0) <= min + 1).ToList();
            return least[_rng.Next(least.Count)];
        }

        static bool Matches(string text, string avoid)
        {
            var t = (text ?? "").Trim().ToLowerInvariant();
            if (avoid.Length <= 2) return t == avoid;
            return t == avoid || t.StartsWith(avoid + " (") || t.StartsWith(avoid + ":") || t.StartsWith(avoid + " now") || t.StartsWith(avoid + "  [");
        }

        /// <summary>
        /// The bot clicks by sending events straight to the button, which skips hit-testing. So first check that a real
        /// pointer at the button's centre would reach it: nothing pickable on top in this panel or in the match panel,
        /// and no element still holding the pointer. Problems are logged as warnings.
        /// </summary>
        static void CheckReachable(Button b)
        {
            try
            {
                var panel = b.panel;
                if (panel == null) return;
                var c = b.worldBound.center;
                var hit = panel.Pick(c);
                if (hit != null && hit != b && !b.Contains(hit))
                    Debug.LogWarning("[Ringside] button [" + Label(b) + "] is covered by " + Describe(hit));
                var cap = PointerCaptureHelper.GetCapturingElement(panel, PointerId.mousePointerId) as VisualElement;
                if (cap != null && cap != b) Debug.LogWarning("[Ringside] pointer is captured by " + Describe(cap) + " while clicking [" + Label(b) + "]");
                var pres = Ringside.Presentation.UiKit.Root;
                var myRoot = panel.visualTree;
                if (pres?.panel != null && pres.panel != panel && myRoot != null && myRoot.layout.width > 0 && pres.layout.width > 0)
                {
                    var p = new Vector2(c.x / myRoot.layout.width * pres.layout.width, c.y / myRoot.layout.height * pres.layout.height);
                    var top = pres.panel.Pick(p);
                    if (top != null && top != pres) Debug.LogWarning("[Ringside] button [" + Label(b) + "] is covered by the match panel's " + Describe(top));
                }
            }
            catch (Exception ex) { Debug.LogWarning("[Ringside] reachability check failed: " + ex.Message); }
        }

        static string Describe(VisualElement e)
        {
            var sb = new StringBuilder();
            for (var x = e; x != null && sb.Length < 200; x = x.parent)
                sb.Append(string.IsNullOrEmpty(x.name) ? x.GetType().Name : x.name).Append(" < ");
            return sb.ToString();
        }

        internal static void Click(Button b)
        {
            CheckReachable(b);
            try
            {
                using (var e = NavigationSubmitEvent.GetPooled())
                {
                    e.target = b;
                    b.SendEvent(e);
                }
            }
            catch (Exception ex) { Debug.LogException(ex); }
        }
    }
}
