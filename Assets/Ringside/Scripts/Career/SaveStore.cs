using System;
using System.Collections.Generic;
using System.IO;

namespace Ringside.Career
{
    /// <summary>Pluggable serializer: Unity uses JsonUtility, headless tests use System.Text.Json.</summary>
    public interface ISaveSerializer
    {
        string Serialize(CareerSave save);
        CareerSave Deserialize(string text);
    }

    public sealed class SaveSlotInfo
    {
        public string Slot = "";
        public string Path = "";
        public DateTime LastWrite;
        public int BackupCount;
    }

    /// <summary>
    /// Versioned JSON saves in a directory (Application.persistentDataPath in Unity) with rolling backups:
    /// keep the last 3, auto-backup before each week-tick (hook <see cref="AttachAutoBackup"/>).
    /// Layout: {dir}/{slot}.json and {dir}/{slot}.bak1.json (newest) .. .bak3.json (oldest).
    /// </summary>
    public sealed class SaveStore
    {
        /// <summary>Bump when CareerSave's shape changes; add a step to <see cref="Migrate"/>.</summary>
        public const int CurrentVersion = 1;
        public const int MaxBackups = 3;
        public const string Extension = ".json";

        readonly string _dir;
        readonly ISaveSerializer _ser;

        /// <summary>Migration hook: (save, fromVersion) → upgraded save. Runs once per version step.</summary>
        public Func<CareerSave, int, CareerSave> MigrationStep;

        public SaveStore(string directory, ISaveSerializer serializer)
        {
            _dir = directory ?? throw new ArgumentNullException(nameof(directory));
            _ser = serializer ?? throw new ArgumentNullException(nameof(serializer));
            Directory.CreateDirectory(_dir);
        }

        public string DirectoryPath => _dir;

        public string PathFor(string slot) => Path.Combine(_dir, Sanitize(slot) + Extension);
        public string BackupPath(string slot, int n) => Path.Combine(_dir, Sanitize(slot) + ".bak" + n + Extension);

        static string Sanitize(string slot)
        {
            if (string.IsNullOrEmpty(slot)) throw new ArgumentException("slot");
            foreach (char c in Path.GetInvalidFileNameChars()) slot = slot.Replace(c, '_');
            return slot.Replace('.', '_');
        }

        /// <summary>Write the save (stamped with the current version). Atomic: temp file then move.</summary>
        public void Save(string slot, CareerSave save)
        {
            save.SaveVersion = CurrentVersion;
            string path = PathFor(slot);
            string tmp = path + ".tmp";
            File.WriteAllText(tmp, _ser.Serialize(save));
            // Swap in one step: deleting first would leave no save at all if the game died in between.
            if (File.Exists(path)) File.Replace(tmp, path, null);
            else File.Move(tmp, path);
        }

        /// <summary>A real career, not an empty or unrelated file that happens to parse.</summary>
        public static bool IsUsable(CareerSave s) =>
            s != null && s.Player != null && !string.IsNullOrEmpty(s.CareerId) && s.World != null && s.World.Roster.Count > 0;

        public CareerSave Load(string slot) => LoadFile(PathFor(slot));

        public CareerSave LoadBackup(string slot, int n) => LoadFile(BackupPath(slot, n));

        CareerSave LoadFile(string path)
        {
            if (!File.Exists(path)) return null;
            var s = _ser.Deserialize(File.ReadAllText(path));
            return s == null ? null : Migrate(s);
        }

        /// <summary>Upgrade an older save step by step to CurrentVersion.</summary>
        public CareerSave Migrate(CareerSave s)
        {
            if (s.SaveVersion > CurrentVersion) throw new InvalidOperationException("Save is from a newer version (" + s.SaveVersion + ")");
            while (s.SaveVersion < CurrentVersion)
            {
                int from = s.SaveVersion;
                if (MigrationStep != null) s = MigrationStep(s, from) ?? s;
                s.SaveVersion = from + 1;
            }
            return s;
        }

        /// <summary>Rotate backups: slot → bak1 → bak2 → bak3 (oldest dropped). Keeps the last 3.</summary>
        public void Backup(string slot)
        {
            string path = PathFor(slot);
            if (!File.Exists(path)) return;
            string oldest = BackupPath(slot, MaxBackups);
            if (File.Exists(oldest)) File.Delete(oldest);
            for (int i = MaxBackups - 1; i >= 1; i--)
            {
                string from = BackupPath(slot, i);
                if (File.Exists(from)) File.Move(from, BackupPath(slot, i + 1));
            }
            File.Copy(path, BackupPath(slot, 1));
        }

        /// <summary>Auto-backup + save before each week-tick: the backup holds the pre-tick state.</summary>
        public void AttachAutoBackup(CareerManager career, string slot)
        {
            career.BeforeWeekTick += s =>
            {
                Save(slot, s);
                Backup(slot);
            };
        }

        public int BackupCount(string slot)
        {
            int n = 0;
            for (int i = 1; i <= MaxBackups + 1; i++) if (File.Exists(BackupPath(slot, i))) n++;
            return n;
        }

        public List<SaveSlotInfo> ListSlots()
        {
            var l = new List<SaveSlotInfo>();
            foreach (var f in Directory.GetFiles(_dir, "*" + Extension))
            {
                string name = Path.GetFileNameWithoutExtension(f);
                if (name.Contains(".bak")) continue;
                l.Add(new SaveSlotInfo { Slot = name, Path = f, LastWrite = File.GetLastWriteTimeUtc(f), BackupCount = BackupCount(name) });
            }
            // A career whose main file is gone still shows, so its backups can be loaded.
            foreach (var f in Directory.GetFiles(_dir, "*.bak*" + Extension))
            {
                string name = Path.GetFileNameWithoutExtension(f);
                name = name.Substring(0, name.IndexOf(".bak", StringComparison.Ordinal));
                if (File.Exists(PathFor(name)) || l.Exists(x => x.Slot == name)) continue;
                l.Add(new SaveSlotInfo { Slot = name, Path = f, LastWrite = File.GetLastWriteTimeUtc(f), BackupCount = BackupCount(name) });
            }
            l.Sort((a, b) => b.LastWrite.CompareTo(a.LastWrite));
            return l;
        }

        public bool Exists(string slot) => File.Exists(PathFor(slot));

        public void Delete(string slot)
        {
            if (File.Exists(PathFor(slot))) File.Delete(PathFor(slot));
            for (int i = 1; i <= MaxBackups + 1; i++) if (File.Exists(BackupPath(slot, i))) File.Delete(BackupPath(slot, i));
        }
    }
}
