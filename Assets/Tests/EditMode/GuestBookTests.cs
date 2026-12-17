#nullable enable

using System.Linq;
using Aurora.Core;
using Aurora.Narrative;
using NUnit.Framework;
using UnityEngine;

namespace Aurora.Tests.EditMode
{
    public class GuestBookTests
    {
        private WorldFlagsService _flags = null!;
        private MemoryJournal _journal = null!;
        private MemoryDefinition _memory = null!;
        private GuestBookCatalog _catalog = null!;

        private sealed class FakeRoom : ScriptableObject, IPlanRoom
        {
            public string Id => "hall";
            public string NameKey => "n";
            public int Floor => 0;
            public Rect PlanRect => new(0f, 0f, 1f, 1f);
        }

        [SetUp]
        public void SetUp()
        {
            _flags = new WorldFlagsService();
            _journal = new MemoryJournal(_flags);
            _memory = ScriptableObject.CreateInstance<MemoryDefinition>();
            _memory.Configure("m", "test", MemoryKind.Tomas, "t", new MemoryFragment[3], "extra.flag");

            var note = ScriptableObject.CreateInstance<GuestBookEntry>();
            note.Configure("note", GuestBookEntryKind.FatherNote, "t", "x", null, "note.read", false);
            var blank = ScriptableObject.CreateInstance<GuestBookEntry>();
            blank.Configure("beatriz", GuestBookEntryKind.Guest, "t", "x", null, "beatriz.name", true);
            var guest = ScriptableObject.CreateInstance<GuestBookEntry>();
            guest.Configure("maid", GuestBookEntryKind.Guest, "t", "x", null, "maid.known", false);
            _catalog = ScriptableObject.CreateInstance<GuestBookCatalog>();
            _catalog.Configure(new[] { _memory }, new[] { note, blank, guest }, new ScriptableObject[] { ScriptableObject.CreateInstance<FakeRoom>() });
        }

        [Test]
        public void ThreeFragments_InAnyOrder_CompleteTheMemory_Once()
        {
            var completed = 0;
            var found = 0;
            _journal.Completed += _ => completed++;
            _journal.FragmentRecovered += (_, _) => found++;

            Assert.IsTrue(_journal.Recover(_memory, 2));
            Assert.IsFalse(_journal.Recover(_memory, 2), "already had it");
            _journal.Recover(_memory, 0);
            Assert.IsFalse(_journal.IsComplete(_memory));
            _journal.Recover(_memory, 1);

            Assert.IsTrue(_journal.IsComplete(_memory));
            Assert.AreEqual((1, 3), (completed, found));
            Assert.AreEqual(1, _flags.GetFlag("extra.flag"));
            Assert.AreEqual(1, _flags.GetFlag("memoria.m.recuperada"), "what HasMemory reads");
        }

        [Test]
        public void Memories_ShowOnlyOnceStarted_WithTheMissingOnesEmpty()
        {
            Assert.IsEmpty(GuestBook.Memories(_catalog, _flags));
            _journal.Recover(_memory, 1);
            CollectionAssert.AreEqual(new[] { false, true, false }, GuestBook.Memories(_catalog, _flags).Select(p => p.IsUnlocked));
        }

        [Test]
        public void Entries_UnlockByFlag_AndBeatrizIsBlankUntilThen()
        {
            Assert.IsEmpty(GuestBook.Entries(_catalog, GuestBookEntryKind.FatherNote, _flags));
            var guests = GuestBook.Entries(_catalog, GuestBookEntryKind.Guest, _flags);
            Assert.AreEqual(1, guests.Count, "an unknown guest has no page, Beatriz has a blank one");
            Assert.AreEqual(("beatriz", false), (guests[0].Id, guests[0].IsUnlocked));

            _flags.SetFlag("note.read", 1);
            _flags.SetFlag("maid.known", 1);
            Assert.AreEqual(1, GuestBook.Entries(_catalog, GuestBookEntryKind.FatherNote, _flags).Count);
            Assert.AreEqual(2, GuestBook.Entries(_catalog, GuestBookEntryKind.Guest, _flags).Count);
        }

        [Test]
        public void Plan_ShowsOnlyVisitedRooms()
        {
            Assert.IsEmpty(GuestBook.VisitedRooms(_catalog, _flags));
            _flags.SetFlag(RoomFlags.Visited("hall"), 1);
            Assert.AreEqual(1, GuestBook.VisitedRooms(_catalog, _flags).Count);
        }
    }
}
