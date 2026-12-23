using System.IO;
using NUnit.Framework;
using Ringside.Career;

namespace Ringside.Tests.Career
{
    public class CrashLogTests
    {
        string _dir;

        [SetUp] public void SetUp() => _dir = Path.Combine(Path.GetTempPath(), "ringside-log-" + System.Guid.NewGuid().ToString("N"));
        [TearDown] public void TearDown() { if (Directory.Exists(_dir)) Directory.Delete(_dir, true); }

        [Test]
        public void WritesAProblemOnce_HoweverOftenItRepeats()
        {
            var log = new CrashLogFile(_dir, "test build");
            log.Open();
            Assert.That(File.Exists(log.LogPath), Is.False, "nothing to report, no file");
            for (int i = 0; i < 100; i++) log.Add("Exception", "boom", "at Somewhere()");
            string text = File.ReadAllText(log.LogPath);
            Assert.That(text, Does.Contain("test build"));
            Assert.That(text.Split("boom").Length - 1, Is.EqualTo(1));
        }

        [Test]
        public void NotesASessionThatNeverClosed_AndNotOneThatDid()
        {
            var first = new CrashLogFile(_dir, "a");
            first.Open();
            first.Close();
            var second = new CrashLogFile(_dir, "b");
            second.Open();
            Assert.That(File.Exists(second.LogPath), Is.False);
            var third = new CrashLogFile(_dir, "c"); // the second never closed
            third.Open();
            Assert.That(File.ReadAllText(third.LogPath), Does.Contain("without closing"));
        }

        [Test]
        public void StaysSmall()
        {
            for (int session = 0; session < 40; session++)
            {
                var log = new CrashLogFile(_dir, "s");
                for (int i = 0; i < CrashLogFile.MaxEntriesPerSession + 10; i++) log.Add("Error", "problem " + i, new string('x', 500));
            }
            foreach (var f in Directory.GetFiles(_dir)) Assert.That(new FileInfo(f).Length, Is.LessThan(CrashLogFile.MaxBytes + 2000), f);
            Assert.That(Directory.GetFiles(_dir).Length, Is.LessThanOrEqualTo(2));
        }
    }
}
