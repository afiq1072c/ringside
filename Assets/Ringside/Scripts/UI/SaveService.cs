using System;
using System.Collections.Generic;
using System.IO;
using Ringside.Career;
using UnityEngine;

namespace Ringside.UI
{
    /// <summary>Quick facts about a save file for the Load screen (read without starting the career).</summary>
    public sealed class SaveSummary
    {
        public string Slot = "";
        public string Path = "";
        public bool Ok;
        public string Error = "";
        public string Name = "";
        public int Week;
        public int Tier;
        public int Generation;
        public int Version;
        public Difficulty Difficulty;
        public DateTime LastWrite;
        public int Matches, Wins;
        public List<HallOfFameEntry> HallOfFame = new List<HallOfFameEntry>();
    }

    /// <summary>
    /// Career saves at Application.persistentDataPath/Ringside/saves via the career's SaveStore
    /// (versioned JSON, atomic writes, 3 rolling backups). Auto-backup before each week tick
    /// (SaveStore.AttachAutoBackup) + autosave after each week. Loading falls back to the newest
    /// readable backup if the main file is damaged.
    /// </summary>
    public sealed class SaveService
    {
        public readonly SaveStore Store;

        public SaveService()
        {
            GameTitle.AdoptOldSaves(Application.persistentDataPath);
#if UNITY_EDITOR
            const string folder = "editor-saves"; // playtest careers never show up under CONTINUE in the real game
#else
            string folder = TestRun.Away ? "test-saves" : "saves";
#endif
            string dir = System.IO.Path.Combine(Application.persistentDataPath, "Ringside", folder);
            Store = new SaveStore(dir, new JsonSaveSerializer());
        }

        public string Directory => Store.DirectoryPath;

        /// <summary>Slot name for a career: readable name + the career id (unique per seed).</summary>
        public static string SlotFor(CareerSave s)
        {
            string name = s?.Player?.Name ?? "career";
            var chars = new List<char>();
            foreach (char c in name)
                if (char.IsLetterOrDigit(c)) chars.Add(char.ToLowerInvariant(c));
                else if (chars.Count > 0 && chars[chars.Count - 1] != '-') chars.Add('-');
            string clean = new string(chars.ToArray()).Trim('-');
            if (clean.Length > 24) clean = clean.Substring(0, 24);
            if (clean.Length == 0) clean = "career";
            string id = string.IsNullOrEmpty(s?.CareerId) ? "x" : s.CareerId.Replace("career-", "");
            return clean + "_" + id;
        }

        public void Attach(CareerManager career, string slot) => Store.AttachAutoBackup(career, slot);

        public bool TrySave(string slot, CareerSave save, out string error)
        {
            error = "";
            try { using (Ringside.Presentation.Hitch.Time("save")) Store.Save(slot, save); return true; }
            catch (Exception e) { error = e.Message; Debug.LogException(e); return false; }
        }

        public List<SaveSummary> ListSlots()
        {
            var list = new List<SaveSummary>();
            List<SaveSlotInfo> slots;
            try { slots = Store.ListSlots(); }
            catch (Exception e) { Debug.LogException(e); return list; }
            foreach (var info in slots)
            {
                var sum = Peek(info.Path);
                sum.Slot = info.Slot;
                sum.LastWrite = info.LastWrite;
                list.Add(sum);
            }
            return list;
        }

        /// <summary>Backups 1 (newest) .. 3 (oldest) of a slot; missing ones are left out.</summary>
        public List<(int n, SaveSummary summary)> Backups(string slot)
        {
            var l = new List<(int, SaveSummary)>();
            for (int n = 1; n <= SaveStore.MaxBackups; n++)
            {
                string p = Store.BackupPath(slot, n);
                if (!File.Exists(p)) continue;
                var s = Peek(p);
                s.Slot = slot;
                s.LastWrite = File.GetLastWriteTimeUtc(p);
                l.Add((n, s));
            }
            return l;
        }

        SaveSummary Peek(string path)
        {
            var sum = new SaveSummary { Path = path };
            try
            {
                var s = new JsonSaveSerializer().Deserialize(File.ReadAllText(path));
                if (!SaveStore.IsUsable(s)) { sum.Error = "Empty or unreadable file"; return sum; }
                sum.Ok = true;
                sum.Name = s.Player.Name;
                sum.Week = s.Week;
                sum.Tier = s.Player.Tier;
                sum.Generation = s.Generation;
                sum.Version = s.SaveVersion;
                sum.Difficulty = s.Difficulty;
                sum.Matches = s.Player.Matches;
                sum.Wins = s.Player.Wins;
                if (s.HallOfFame != null) sum.HallOfFame.AddRange(s.HallOfFame);
                if (s.SaveVersion > SaveStore.CurrentVersion) { sum.Ok = false; sum.Error = "Saved by a newer version of Red Boots (v" + s.SaveVersion + ")"; }
            }
            catch (Exception e) { sum.Error = "Damaged save: " + e.Message; }
            return sum;
        }

        /// <summary>Load a slot; if the main file is damaged, fall back to the newest readable backup.</summary>
        public CareerSave LoadRobust(string slot, out string note)
        {
            note = "";
            try
            {
                var s = Store.Load(slot);
                if (SaveStore.IsUsable(s)) return s;
                note = "The main save was empty.";
            }
            catch (Exception e) { note = "The main save was damaged (" + e.Message + ")."; Debug.LogWarning("[Ringside] " + note); }
            for (int n = 1; n <= SaveStore.MaxBackups; n++)
            {
                try
                {
                    var b = Store.LoadBackup(slot, n);
                    if (SaveStore.IsUsable(b))
                    {
                        note += " Restored from backup " + n + ".";
                        return b;
                    }
                }
                catch (Exception e) { Debug.LogWarning("[Ringside] Backup " + n + " of " + slot + " unreadable: " + e.Message); }
            }
            note += " No readable backup.";
            return null;
        }

        /// <summary>Make backup n the main save (overwrites the main file; the other backups stay).</summary>
        public CareerSave RestoreBackup(string slot, int n, out string error)
        {
            error = "";
            try
            {
                var b = Store.LoadBackup(slot, n);
                if (b == null) { error = "Backup " + n + " is missing."; return null; }
                Store.Save(slot, b);
                return b;
            }
            catch (Exception e) { error = e.Message; Debug.LogException(e); return null; }
        }

        public void Delete(string slot)
        {
            try { Store.Delete(slot); } catch (Exception e) { Debug.LogException(e); }
        }
    }
}
