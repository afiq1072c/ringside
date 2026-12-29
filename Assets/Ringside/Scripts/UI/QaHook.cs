#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using Ringside.Data;
using Ringside.Presentation;
using Ringside.Sim;
using Ringside.Walk;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;
using UnityEngine.UIElements;

namespace Ringside.UI
{
    /// <summary>
    /// Editor-only playtest commands for play mode started with "play", sent through Temp/ringside-cmd.txt:
    /// click TEXT[#N] | advance | key esc|enter|space|tab|left|right|up|down|a|d|e|1|2 | hold KEY MS | walk (home) | page you|moves|world|history | use KIND | list | burst COUNT MS NAME | timescale N | fps SECONDS | weeks N | money N | fall injury|scandal|torchpass [first] |
    /// match singles|tag|title|2of3|hardcore|ironman|countout|dq|sub|ambush|falsedawn|domination|war|sprint|clinic|limb|squash|final TIER [poster] | scene ID|off. Output in Temp/ringside-qa/.
    /// </summary>
    public sealed class QaHook : MonoBehaviour
    {
        static QaHook _i;
        VisualElement _scene;

        static string Dir
        {
            get
            {
                var d = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Temp", "ringside-qa"));
                Directory.CreateDirectory(d);
                return d;
            }
        }

        InputSettings.BackgroundBehavior _background;
        InputSettings.EditorInputBehaviorInPlayMode _editorInput;

        /// <summary>Keys sent by the hook must work with another window in front; put back when play stops.</summary>
        void OnEnable()
        {
            var s = InputSystem.settings;
            _background = s.backgroundBehavior;
            _editorInput = s.editorInputBehaviorInPlayMode;
            s.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            s.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        }

        void OnDisable()
        {
            var s = InputSystem.settings;
            if (s == null) return;
            s.backgroundBehavior = _background;
            s.editorInputBehaviorInPlayMode = _editorInput;
        }

        public static void Do(string command)
        {
            if (!Application.isPlaying) return;
            if (_i == null)
            {
                var go = new GameObject("QaHook");
                DontDestroyOnLoad(go);
                _i = go.AddComponent<QaHook>();
            }
            Application.runInBackground = true;
            try { _i.Run(command.Trim()); }
            catch (Exception e) { Debug.LogException(e); Note("FAILED " + command + ": " + e.Message); }
        }

        static void Note(string s)
        {
            Debug.Log("[Ringside] qa: " + s);
            File.AppendAllText(Path.Combine(Dir, "qa.txt"), DateTime.Now.ToString("HH:mm:ss.fff") + " " + s + "\n");
        }

        void Run(string command)
        {
            int sp = command.IndexOf(' ');
            string verb = sp < 0 ? command : command.Substring(0, sp), arg = sp < 0 ? "" : command.Substring(sp + 1).Trim();
            var parts = arg.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            var app = GameRoot.Instance;
            switch (verb)
            {
                case "click": ClickText(arg); break;
                case "advance": StartCoroutine(Press(Key.Space)); break;
                case "key": if (TryKey(arg, out var key)) StartCoroutine(Press(key)); else Note("unknown key " + arg); break;
                case "hold": if (TryKey(parts[0], out var held)) StartCoroutine(Press(held, float.Parse(parts[1], System.Globalization.CultureInfo.InvariantCulture) / 1000f)); else Note("unknown key " + arg); break;
                case "walk": app.ShowHome(); break;
                case "page": if (Enum.TryParse(arg, true, out WalkPage page) && Enum.IsDefined(typeof(WalkPage), page)) app.ShowPage(page); else Note("unknown page " + arg); break;
                case "use": Use(app, arg); break;
                case "list": List(); break;
                case "fps": StartCoroutine(Fps(float.Parse(arg, System.Globalization.CultureInfo.InvariantCulture))); break;
                case "timescale": Time.timeScale = float.Parse(arg, System.Globalization.CultureInfo.InvariantCulture); break;
                case "burst": StartCoroutine(Burst(int.Parse(parts[0]), int.Parse(parts[1]), parts[2])); break;
                case "weeks": Weeks(app, int.Parse(parts[0])); break;
                case "fall":
                    if (app?.Career != null && !app.Busy && Enum.TryParse(parts[0], true, out Ringside.Career.FallCycleType fallType))
                    {
                        var save = app.Career.Save;
                        save.Fall.Stage = Ringside.Career.FallStage.Foreshadowed;
                        save.Fall.PendingType = fallType;
                        save.Fall.DueWeek = save.Week;
                        if (parts.Length > 1) save.FallCycleCount = 0; // with the words of a first fall
                        Weeks(app, 1);
                        app.OpenFall(app.Career.PendingFall);
                    }
                    else Note("no open career, or an unknown fall");
                    break;
                case "money": if (app?.Career != null && !app.Busy) { app.Career.Player.Money = int.Parse(parts[0]); app.ShowHome(); } else Note("no open career"); break;
                case "match": Match(app, parts[0], parts.Length > 1 ? int.Parse(parts[1]) : 1, parts.Length > 2 && parts[2] == "poster"); break;
                case "scene": Scene(app, arg); break;
                default: Note("unknown command " + verb); return;
            }
            Note("ran " + command);
        }

        static void ClickText(string text)
        {
            var buttons = new List<Button>(); var texts = new List<string>();
            Autoplayer.Collect(buttons, texts);
            // "click Load#3" takes the third button that starts with Load
            int nth = 1, hash = text.LastIndexOf('#');
            if (hash > 0 && int.TryParse(text.Substring(hash + 1), out int n)) { nth = n; text = text.Substring(0, hash); }
            var hit = buttons.Where(b => Autoplayer.Label(b).Trim().StartsWith(text, StringComparison.OrdinalIgnoreCase)).Skip(nth - 1).FirstOrDefault();
            if (hit == null) Note("NO BUTTON " + text + " in: " + string.Join(" | ", buttons.Select(b => Autoplayer.Label(b))));
            else Autoplayer.Click(hit);
        }

        static bool TryKey(string name, out Key key)
        {
            switch (name.ToLowerInvariant())
            {
                case "esc": key = Key.Escape; return true;
                case "enter": key = Key.Enter; return true;
                case "space": key = Key.Space; return true;
                case "left": key = Key.LeftArrow; return true;
                case "right": key = Key.RightArrow; return true;
                case "up": key = Key.UpArrow; return true;
                case "down": key = Key.DownArrow; return true;
                case "tab": key = Key.Tab; return true;
                case "a": key = Key.A; return true;
                case "d": key = Key.D; return true;
                case "e": key = Key.E; return true;
                case "1": key = Key.Digit1; return true;
                case "2": key = Key.Digit2; return true;
                case "3": key = Key.Digit3; return true;
                case "q": key = Key.Q; return true;
                case "w": key = Key.W; return true;
                case "s": key = Key.S; return true;
                default: key = Key.None; return false;
            }
        }

        static IEnumerator Press(Key key, float seconds = 0f)
        {
            var kb = Keyboard.current;
            if (kb == null) { Note("no keyboard"); yield break; }
            InputSystem.QueueStateEvent(kb, new KeyboardState(key));
            yield return null;
            yield return null;
            if (seconds > 0f) yield return new WaitForSecondsRealtime(seconds);
            InputSystem.QueueStateEvent(kb, new KeyboardState());
        }

        static void List()
        {
            var buttons = new List<Button>(); var texts = new List<string>();
            Autoplayer.Collect(buttons, texts);
            var s = new StringBuilder();
            s.AppendLine("timescale " + Time.timeScale);
            s.AppendLine("TEXT: " + string.Join(" / ", texts.Distinct()));
            s.AppendLine("BUTTONS: " + string.Join(" | ", buttons.Select(b => "[" + Autoplayer.Label(b) + "]")));
            foreach (var a in FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
                if (a.isPlaying && a.clip != null && a.volume > 0.005f)
                    s.AppendLine("AUDIO: " + a.clip.name + " at " + a.time.ToString("0.0") + "/" + a.clip.length.ToString("0.0") + " vol " + a.volume.ToString("0.00"));
            s.AppendLine("SCENES: " + string.Join(" ", Ringside.Animation.Pixel.CineScenes.Names));
            File.WriteAllText(Path.Combine(Dir, "screen.txt"), s.ToString());
        }

        /// <summary>Frames are read back and encoded off the main thread, so the game neither slows nor stutters.</summary>
        static IEnumerator Burst(int count, int ms, string name)
        {
            var dir = Dir;
            var log = Path.Combine(dir, name + ".txt");
            File.WriteAllText(log, "");
            float next = Time.realtimeSinceStartup;
            for (int i = 0; i < count; i++)
            {
                while (Time.realtimeSinceStartup < next) yield return null;
                next += ms / 1000f;
                yield return new WaitForEndOfFrame();
                int w = 960, h = Mathf.Max(2, Screen.height * 960 / Mathf.Max(1, Screen.width));
                var full = RenderTexture.GetTemporary(Screen.width, Screen.height, 0, RenderTextureFormat.ARGB32);
                var small = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32);
                ScreenCapture.CaptureScreenshotIntoRenderTexture(full);
                if (SystemInfo.graphicsUVStartsAtTop) Graphics.Blit(full, small, new Vector2(1, -1), new Vector2(0, 1));
                else Graphics.Blit(full, small);
                string file = Path.Combine(dir, name + "_" + i.ToString("000") + ".jpg");
                AsyncGPUReadback.Request(small, 0, TextureFormat.RGBA32, r =>
                {
                    if (r.hasError) return;
                    var data = r.GetData<byte>().ToArray();
                    ThreadPool.QueueUserWorkItem(_ => File.WriteAllBytes(file,
                        ImageConversion.EncodeArrayToJPG(data, UnityEngine.Experimental.Rendering.GraphicsFormat.R8G8B8A8_SRGB, (uint)w, (uint)h, 0, 85)));
                });
                RenderTexture.ReleaseTemporary(full);
                RenderTexture.ReleaseTemporary(small);
                var buttons = new List<Button>(); var texts = new List<string>();
                Autoplayer.Collect(buttons, texts);
                var sim = MatchDirector.Instance != null ? MatchDirector.Instance.Simulator : null;
                File.AppendAllText(log, i.ToString("000") + " tick " + (sim != null ? sim.CurrentTick.ToString() : "-") +
                    " clock " + (sim != null ? (sim.CurrentTick * Balance.SecondsPerTick).ToString("0") + "s" : "-") +
                    " | music " + Ringside.Presentation.Music.DebugState() +
                    " | " + string.Join(" / ", texts.Distinct().Take(16)).Replace("\n", " ") + "\n");
            }
            Note("burst " + name + " done");
        }

        /// <summary>"fps SECONDS": times every frame of that stretch and notes the average, the slow ones and the garbage collections.</summary>
        IEnumerator Fps(float seconds)
        {
            var ms = new List<float>();
            int gc = GC.CollectionCount(0);
            yield return null;
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                ms.Add(Time.unscaledDeltaTime * 1000f);
                if (Time.unscaledDeltaTime > 0.1f) Note($"slow frame: {Time.unscaledDeltaTime * 1000f:0} ms, {t:0.0} s in; before it: {Hitch.LastFrame()}");
                yield return null;
            }
            ms.Sort();
            float Pct(double p) => ms[Math.Min(ms.Count - 1, (int)(ms.Count * p))];
            Note($"fps {1000f / ms.Average():0} avg | frame ms median {Pct(0.5):0.0} p99 {Pct(0.99):0.0} worst {ms[ms.Count - 1]:0.0} | over 20 ms {ms.Count(m => m > 20f) * 100f / ms.Count:0.0}% | GCs {GC.CollectionCount(0) - gc} | {Screen.width}x{Screen.height} vsync {QualitySettings.vSyncCount} target {Application.targetFrameRate}");
        }

        /// <summary>"use coach": walk to that kind of spot in the current room and use it.</summary>
        static void Use(GameRoot app, string kind)
        {
            if (!(app?.Router.Current is WalkScreen walk)) { Note("not in a room"); return; }
            var spot = walk.Spots.FirstOrDefault(s => string.Equals(s.Kind.ToString(), kind, StringComparison.OrdinalIgnoreCase));
            if (spot == null) Note("no " + kind + " here: " + string.Join(" ", walk.Spots.Select(s => s.Kind.ToString())));
            else walk.GoTo(spot);
        }

        static void Weeks(GameRoot app, int n)
        {
            var c = app != null ? app.Career : null;
            if (c == null || app.Busy) { Note("no open career, or a week is playing"); return; }
            int done = 0;
            for (; done < n; done++)
            {
                if (c.PendingFall != null) { Note("stopped: a Fall is waiting"); break; }
                if (c.Events.Any(e => e.Kind.ToString().StartsWith("Feud"))) { Note("stopped: a feud card is waiting"); break; }
                var report = c.QuickWeek();
                if (report != null && report.AwaitingMatch && c.PendingMatch != null) c.SimulatePendingMatch();
            }
            c.ClearMissedEvents();
            if (c.PendingTierIntro != null) c.AcknowledgeTierIntro();
            app.Autosave();
            app.ShowHome();
            Note("weeks run " + done + ", now week " + c.Week);
        }

        static void Match(GameRoot app, string kind, int tier, bool poster)
        {
            if (app == null || app.Busy) { Note("a week is playing"); return; }
            tier = Mathf.Clamp(tier, 0, 3);
            int seed = UnityEngine.Random.Range(1, int.MaxValue);
            var rng = new System.Random(seed);
            var pool = PlaceholderRoster.All().OrderBy(_ => rng.Next()).ToList();
            var picks = new List<WrestlerSnapshot>();
            foreach (var w in pool) if (picks.Count < 4 && picks.All(p => p.Archetype != w.Archetype)) picks.Add(w);
            foreach (var w in pool) if (picks.Count < 4 && !picks.Contains(w)) picks.Add(w);
            var cfg = kind == "tag"
                ? MatchConfig.Tag(picks[0], picks[1], picks[2], picks[3], tier, seed)
                : MatchConfig.Singles(picks[0], picks[1], tier, seed, kind == "title" ? Stakes.Title : Stakes.Standard);
            cfg.Story = Enum.TryParse(kind, true, out MatchStory story) && Enum.IsDefined(typeof(MatchStory), story) ? story : MatchStory.Auto;
            if (kind == "final") { cfg.Stakes = Stakes.Grudge; cfg.CareerMomentFlag = cfg.Showdown = true; }
            if (kind == "2of3") cfg.Stipulation = MatchStipulation.TwoOutOfThreeFalls;
            if (kind == "hardcore") cfg.Stipulation = MatchStipulation.Hardcore;
            if (kind == "ironman") cfg.Stipulation = MatchStipulation.IronMan;
            if (kind == "countout" || kind == "dq" || kind == "sub")
            {
                // About 1 match in 25 ends this way: search the seeds for one.
                var want = kind == "dq" ? FinishType.Disqualification : kind == "sub" ? FinishType.Submission : FinishType.CountOut;
                int found = -1;
                for (int i = 1; i <= 2000 && found < 0; i++)
                    if (new MatchSimulator(cfg.WithSeed(i)).RunToEnd().FinishType == want) found = i;
                if (found < 0) { Note("no " + kind + " found"); return; }
                cfg = cfg.WithSeed(found);
            }
            cfg.ArenaName = "Playtest";
            var opts = new MatchPresentationOptions { AvgPopularity = 50, ArenaName = cfg.ArenaName, IsTitle = kind == "title" };
            MatchDirector.Instance?.Teardown();
            TaleOfTheTapeScreen.Hide();
            app.Router.SetVisible(false);
            Action play = () => MatchDirector.Play(cfg, opts, r =>
            {
                MatchDirector.Instance?.Teardown();
                app.Router.SetVisible(true);
                app.ShowHome();
                Note("match over, team " + r.WinningTeam);
            });
            if (poster) TaleOfTheTapeScreen.Show(cfg, 50, "", play); else play();
        }

        void Scene(GameRoot app, string id)
        {
            _scene?.RemoveFromHierarchy();
            _scene = null;
            if (id == "off" || app == null) return;
            var view = Cinematics.Backdrop(id, new Shot(1f, 0.5f, 0.5f, 1.06f, 0.5f, 0.5f), 8f, 0f);
            if (view == null) { Note("no scene " + id); return; }
            app.GetComponentsInChildren<UIDocument>().First().rootVisualElement.Add(view);
            _scene = view;
        }
    }
}
#endif
