using System.IO;
using NUnit.Framework;
using Ringside.Career;

namespace Ringside.Tests.Career
{
    public class SaveStoreTests
    {
        string _dir;

        [SetUp]
        public void SetUp()
        {
            _dir = Path.Combine(Path.GetTempPath(), "ringside-save-tests-" + System.Guid.NewGuid().ToString("N"));
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
        }

        [Test]
        public void RoundTrip_PreservesCareer_AndStampsVersion()
        {
            var cm = CareerManager.NewCareer(CareerTestUtil.Options(111));
            for (int w = 0; w < 80; w++) cm.QuickWeek();
            var store = new SaveStore(_dir, CareerTestUtil.Json);
            cm.Save.SaveVersion = 0;
            store.Save("slot1", cm.Save);
            Assert.That(cm.Save.SaveVersion, Is.EqualTo(SaveStore.CurrentVersion), "version stamped on save");
            var loaded = store.Load("slot1");
            Assert.That(loaded.SaveVersion, Is.EqualTo(SaveStore.CurrentVersion));
            Assert.That(CareerTestUtil.Json.Serialize(loaded), Is.EqualTo(CareerTestUtil.Json.Serialize(cm.Save)));
            Assert.That(loaded.Player.Name, Is.EqualTo(cm.Player.Name));
            Assert.That(loaded.MatchHistory.Count, Is.EqualTo(cm.Save.MatchHistory.Count));
            Assert.That(loaded.World.Roster.Count, Is.EqualTo(cm.World.Roster.Count));
        }

        [Test]
        public void MissingMainFile_StillListsSlotFromBackups_AndBlankSaveIsRejected()
        {
            var store = new SaveStore(_dir, CareerTestUtil.Json);
            var cm = CareerManager.NewCareer(CareerTestUtil.Options(333));
            store.Save("slot1", cm.Save);
            store.Backup("slot1");
            store.Save("slot1", cm.Save); // overwriting an existing file
            File.Delete(store.PathFor("slot1"));

            var slots = store.ListSlots();
            Assert.That(slots.Count, Is.EqualTo(1));
            Assert.That(slots[0].Slot, Is.EqualTo("slot1"));
            Assert.That(SaveStore.IsUsable(store.LoadBackup("slot1", 1)), Is.True);
            Assert.That(SaveStore.IsUsable(new CareerSave()), Is.False);
        }

        [Test]
        public void Migration_HookRunsPerVersionStep()
        {
            var store = new SaveStore(_dir, CareerTestUtil.Json);
            int calls = 0;
            store.MigrationStep = (s, from) => { calls++; return s; };
            var old = new CareerSave { SaveVersion = 0 };
            var m = store.Migrate(old);
            Assert.That(m.SaveVersion, Is.EqualTo(SaveStore.CurrentVersion));
            Assert.That(calls, Is.EqualTo(SaveStore.CurrentVersion));
            Assert.Throws<System.InvalidOperationException>(() => store.Migrate(new CareerSave { SaveVersion = SaveStore.CurrentVersion + 1 }));
        }

        [Test]
        public void AutoBackup_BeforeEachWeekTick_KeepsLast3()
        {
            var store = new SaveStore(_dir, CareerTestUtil.Json);
            var cm = CareerManager.NewCareer(CareerTestUtil.Options(222));
            store.AttachAutoBackup(cm, "career");
            for (int w = 0; w < 6; w++) cm.QuickWeek();
            Assert.That(store.BackupCount("career"), Is.EqualTo(SaveStore.MaxBackups), "rolling backups keep the last 3");
            Assert.That(File.Exists(store.BackupPath("career", 4)), Is.False);
            // Newest backup = state right before the last tick.
            Assert.That(store.LoadBackup("career", 1).Week, Is.EqualTo(cm.Week - 1));
            Assert.That(store.LoadBackup("career", 2).Week, Is.EqualTo(cm.Week - 2));
            Assert.That(store.LoadBackup("career", 3).Week, Is.EqualTo(cm.Week - 3));

            var slots = store.ListSlots();
            Assert.That(slots.Count, Is.EqualTo(1));
            Assert.That(slots[0].Slot, Is.EqualTo("career"));
            store.Delete("career");
            Assert.That(store.ListSlots(), Is.Empty);
            Assert.That(store.BackupCount("career"), Is.EqualTo(0));
        }
    }
}
