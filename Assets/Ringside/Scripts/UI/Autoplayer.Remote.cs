#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Ringside.UI
{
    /// <summary>
    /// Editor-only remote control for playtests (menu hook "remote"). Commands are read from Temp/ringside-bot.txt,
    /// one per line: dump | click TEXT [#n] | wait SECONDS | shot NAME | burst NAME COUNT SECONDS |
    /// until TEXT|SECONDS | speed X. Results go to the same log as the bot. It also reports sprites that jump.
    /// </summary>
    public sealed partial class Autoplayer
    {
        public const string RemoteKey = "Ringside.AutoplayRemote";

        readonly Dictionary<SpriteRenderer, Vector3> _lastPos = new Dictionary<SpriteRenderer, Vector3>();
        int _jumps;

        IEnumerator Remote()
        {
            string cmdPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Temp", "ringside-bot.txt"));
            if (File.Exists(cmdPath)) File.Delete(cmdPath);
            Write("REMOTE ready");
            Flush();
            while (true)
            {
                Application.runInBackground = true;
                string[] lines = null;
                if (File.Exists(cmdPath))
                {
                    try { lines = File.ReadAllLines(cmdPath); File.Delete(cmdPath); }
                    catch (IOException) { lines = null; }
                }
                if (lines == null) { Flush(); yield return new WaitForSecondsRealtime(0.4f); continue; }
                foreach (var raw in lines)
                {
                    var line = raw.Trim();
                    if (line.Length == 0) continue;
                    Write("> " + line);
                    int sp = line.IndexOf(' ');
                    string verb = sp < 0 ? line : line.Substring(0, sp), arg = sp < 0 ? "" : line.Substring(sp + 1).Trim();
                    if (verb == "wait") yield return new WaitForSecondsRealtime(Num(arg, 1f));
                    else if (verb == "shot") { Shot(arg); yield return null; yield return null; }
                    else if (verb == "speed") Time.timeScale = Num(arg, 1f);
                    else if (verb == "dump") Dump();
                    else if (verb == "click") { ClickText(arg); yield return new WaitForSecondsRealtime(0.8f); }
                    else if (verb == "burst")
                    {
                        var p = arg.Split(' ');
                        int n = (int)Num(p.Length > 1 ? p[1] : "", 5);
                        float gap = Num(p.Length > 2 ? p[2] : "", 2f);
                        for (int i = 0; i < n; i++) { Shot(p[0] + "-" + i.ToString("00")); yield return new WaitForSecondsRealtime(gap); }
                    }
                    else if (verb == "until")
                    {
                        var p = arg.Split('|');
                        float end = Time.realtimeSinceStartup + Num(p.Length > 1 ? p[1] : "", 30f);
                        bool found = false;
                        while (!found && Time.realtimeSinceStartup < end)
                        {
                            var b = new List<Button>(); var t = new List<string>(); Collect(b, t);
                            found = t.Concat(b.Select(x => Label(x))).Any(x => x.IndexOf(p[0], StringComparison.OrdinalIgnoreCase) >= 0);
                            if (!found) yield return new WaitForSecondsRealtime(0.5f);
                        }
                        Write(found ? "found " + p[0] : "TIMEOUT " + p[0]);
                    }
                    else Write("unknown command");
                    Flush();
                }
                Write("DONE");
                Flush();
            }
        }

        static float Num(string s, float fallback) =>
            float.TryParse(s, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var v) ? v : fallback;

        void Dump()
        {
            var buttons = new List<Button>(); var texts = new List<string>();
            Collect(buttons, texts);
            Write("TEXT: " + Trim(string.Join(" / ", texts.Distinct()), 2500));
            Write("BUTTONS: " + string.Join(" | ", buttons.Select(b => "[" + Label(b) + "]")));
            foreach (var a in FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
                if (a.isPlaying && a.clip != null && a.volume > 0.005f)
                    Write("AUDIO: " + a.clip.name + " at " + a.time.ToString("0.0") + "/" + a.clip.length.ToString("0.0") + " vol " + a.volume.ToString("0.00") + (a.loop ? " loop" : ""));
        }

        void ClickText(string arg)
        {
            int nth = 0, hash = arg.LastIndexOf('#');
            if (hash > 0 && int.TryParse(arg.Substring(hash + 1), out var k)) { nth = k; arg = arg.Substring(0, hash).Trim(); }
            var buttons = new List<Button>(); var texts = new List<string>();
            Collect(buttons, texts);
            var hits = buttons.Where(b => string.Equals(Label(b).Trim(), arg, StringComparison.OrdinalIgnoreCase)).ToList();
            if (hits.Count == 0) hits = buttons.Where(b => Label(b).IndexOf(arg, StringComparison.OrdinalIgnoreCase) >= 0).ToList();
            if (nth >= hits.Count) { Write("NO BUTTON " + arg + " in: " + string.Join(" | ", buttons.Select(b => Label(b)))); return; }
            Click(hits[nth]);
        }

        void LateUpdate()
        {
            if (PlayerPrefs.GetInt(RemoteKey, 0) != 1 || _jumps >= 150) return;
            foreach (var r in FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
            {
                if (!r.enabled || r.sprite == null) continue;
                var id = r;
                var p = r.transform.position;
                if (_lastPos.TryGetValue(id, out var was) && Time.deltaTime < 0.1f && ((Vector2)(p - was)).magnitude > 0.9f)
                {
                    _jumps++;
                    Write("JUMP " + r.name + " / " + r.transform.parent?.name + " sprite " + r.sprite.name + " " + was.ToString("0.0") + " -> " + p.ToString("0.0"));
                }
                _lastPos[id] = p;
            }
        }
    }
}
#endif
