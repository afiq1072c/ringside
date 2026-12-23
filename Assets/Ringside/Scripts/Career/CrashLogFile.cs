using System;
using System.IO;

namespace Ringside.Career
{
    /// <summary>
    /// The problem log a player can find and send: errors only, on their own disk, never uploaded. It keeps one older
    /// file when it grows too big. A marker file shows that the last session ended without closing (a crash or a kill).
    /// Writing the log never throws: a full disk must not take the game down with it.
    /// </summary>
    public sealed class CrashLogFile
    {
        public const string FileName = "problem-log.txt";
        const string OldName = "problem-log.old.txt";
        const string MarkerName = "session-open";
        public const int MaxBytes = 256 * 1024;
        public const int MaxEntriesPerSession = 50;

        readonly string _dir, _header;
        readonly object _lock = new object();
        string _last = "";
        int _written;
        bool _headerDone;

        public CrashLogFile(string directory, string header) { _dir = directory; _header = header; }

        public string LogPath => Path.Combine(_dir, FileName);

        /// <summary>Call once at start-up. Notes it if the last session never reached <see cref="Close"/>.</summary>
        public void Open()
        {
            string marker = Path.Combine(_dir, MarkerName);
            bool unclean = false;
            try
            {
                Directory.CreateDirectory(_dir);
                unclean = File.Exists(marker);
                File.WriteAllText(marker, "");
            }
            catch (Exception) { }
            if (unclean) Add("Note", "The last session ended without closing the game.", "");
        }

        public void Close()
        {
            try { File.Delete(Path.Combine(_dir, MarkerName)); } catch (Exception) { }
        }

        /// <summary>Safe from any thread. The same problem repeated every frame is written once.</summary>
        public void Add(string kind, string message, string stack)
        {
            lock (_lock)
            {
                string key = kind + message + stack;
                if (key == _last || _written >= MaxEntriesPerSession) return;
                _last = key;
                _written++;
                try
                {
                    Directory.CreateDirectory(_dir);
                    var file = new FileInfo(LogPath);
                    if (file.Exists && file.Length >= MaxBytes)
                    {
                        string old = Path.Combine(_dir, OldName);
                        File.Delete(old);
                        File.Move(LogPath, old);
                        _headerDone = false;
                    }
                    string text = _headerDone ? "" : "\n==== " + DateTime.Now.ToString("yyyy-MM-dd HH:mm") + " | " + _header + "\n";
                    text += DateTime.Now.ToString("HH:mm:ss") + " " + kind + ": " + message + "\n";
                    if (!string.IsNullOrEmpty(stack)) text += stack.TrimEnd() + "\n";
                    File.AppendAllText(LogPath, text);
                    _headerDone = true;
                }
                catch (Exception) { }
            }
        }
    }
}
