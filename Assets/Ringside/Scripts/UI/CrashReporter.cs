using System.IO;
using Ringside.Career;
using UnityEngine;

namespace Ringside.UI
{
    /// <summary>
    /// Sends the game's errors to a <see cref="CrashLogFile"/> beside the saves. Nothing leaves the computer. A hard
    /// engine crash can't be caught from here: Unity's own Player.log sits one folder up and records those.
    /// </summary>
    public static class CrashReporter
    {
        static CrashLogFile _log;

        public static string Folder => Path.Combine(Application.persistentDataPath, "Ringside");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Start()
        {
            // Statics outlive a play session in this project, so take the old hooks off first.
            Application.logMessageReceivedThreaded -= OnLog;
            Application.quitting -= OnQuit;
            _log = new CrashLogFile(Folder, GameTitle.Name + " " + Application.version + " | Unity " + Application.unityVersion + " | " +
                SystemInfo.operatingSystem + " | " + SystemInfo.graphicsDeviceName + " | " + SystemInfo.systemMemorySize + " MB");
            _log.Open();
            Application.logMessageReceivedThreaded += OnLog;
            Application.quitting += OnQuit;
        }

        static void OnLog(string message, string stack, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) _log?.Add(type.ToString(), message, stack);
        }

        static void OnQuit() => _log?.Close();

        /// <summary>Opens the folder that holds the log, for the player to attach it to a message.</summary>
        public static void OpenFolder()
        {
            Directory.CreateDirectory(Folder);
            Application.OpenURL(new System.Uri(Folder).AbsoluteUri);
        }
    }
}
