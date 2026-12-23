using System;
using System.IO;
using System.Linq;

namespace Ringside.Career
{
    /// <summary>
    /// The game's name as the player sees it (code, folders and the repository still say Ringside), and the one-time
    /// move of careers saved under the old name: Unity keeps its data folder under the product name.
    /// </summary>
    public static class GameTitle
    {
        public const string Name = "Red Boots";
        public const string Logo = "RED BOOTS";
        const string Checked = "checked-old-saves";

        /// <summary>
        /// Call before anything reads a save. When <paramref name="dataPath"/> (the persistent data folder) holds no
        /// career, copies the careers from the sibling folder that was saved to most recently. The originals stay where
        /// they are. Looks only once, so a player who deletes every career does not get them back.
        /// </summary>
        public static int AdoptOldSaves(string dataPath)
        {
            try
            {
                string home = Path.Combine(dataPath, "Ringside");
                string marker = Path.Combine(home, Checked);
                if (File.Exists(marker)) return 0;
                string saves = Path.Combine(home, "saves");
                var parent = Directory.GetParent(Path.GetFullPath(dataPath));
                int copied = 0;
                if (!HasSaves(saves) && parent != null)
                {
                    var old = parent.GetDirectories()
                        .Select(d => Path.Combine(d.FullName, "Ringside", "saves"))
                        .Where(d => d != Path.GetFullPath(saves) && HasSaves(d))
                        .OrderByDescending(d => Directory.GetFiles(d, "*.json").Max(f => File.GetLastWriteTimeUtc(f)))
                        .FirstOrDefault();
                    if (old != null)
                    {
                        Directory.CreateDirectory(saves);
                        foreach (var f in Directory.GetFiles(old))
                        {
                            File.Copy(f, Path.Combine(saves, Path.GetFileName(f)), true);
                            copied++;
                        }
                    }
                }
                Directory.CreateDirectory(home);
                File.WriteAllText(marker, "");
                return copied;
            }
            catch (IOException) { return 0; } // try again next start
            catch (UnauthorizedAccessException) { return 0; }
        }

        static bool HasSaves(string dir) => Directory.Exists(dir) && Directory.GetFiles(dir, "*.json").Length > 0;
    }
}
