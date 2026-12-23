using System.IO;
using NUnit.Framework;
using Ringside.Career;

namespace Ringside.Tests.Career
{
    public class GameTitleTests
    {
        string _company;

        [SetUp] public void SetUp() => _company = Path.Combine(Path.GetTempPath(), "ringside-title-" + System.Guid.NewGuid().ToString("N"));
        [TearDown] public void TearDown() { if (Directory.Exists(_company)) Directory.Delete(_company, true); }

        string Saves(string product) => Path.Combine(_company, product, "Ringside", "saves");

        void Write(string product, string file, string text)
        {
            Directory.CreateDirectory(Saves(product));
            File.WriteAllText(Path.Combine(Saves(product), file), text);
        }

        [Test]
        public void CopiesCareersFromTheOldName_AndLeavesThemThere()
        {
            Write("Ringside", "slot1.json", "career");
            Write("Ringside", "slot1.bak1.json", "older");
            Assert.That(GameTitle.AdoptOldSaves(Path.Combine(_company, "Red Boots")), Is.EqualTo(2));
            Assert.That(File.ReadAllText(Path.Combine(Saves("Red Boots"), "slot1.json")), Is.EqualTo("career"));
            Assert.That(File.Exists(Path.Combine(Saves("Ringside"), "slot1.json")), Is.True);
        }

        [Test]
        public void NeverOverwritesACareer_AndNeverBringsDeletedOnesBack()
        {
            Write("Ringside", "slot1.json", "old");
            Write("Red Boots", "slot1.json", "new");
            string data = Path.Combine(_company, "Red Boots");
            Assert.That(GameTitle.AdoptOldSaves(data), Is.EqualTo(0));
            File.Delete(Path.Combine(Saves("Red Boots"), "slot1.json"));
            Assert.That(GameTitle.AdoptOldSaves(data), Is.EqualTo(0));
            Assert.That(Directory.GetFiles(Saves("Red Boots")), Is.Empty);
        }
    }
}
