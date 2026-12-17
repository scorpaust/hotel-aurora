#nullable enable

using System.Collections.Generic;

namespace Aurora.Core
{
    /// <summary>Decides what the guest book shows from the world flags alone (so a loaded save shows the right pages).</summary>
    public static class GuestBook
    {
        /// <summary>Every photograph of every memory Tomás has started; the missing ones as empty spaces.</summary>
        public static List<GuestBookPage> Memories(GuestBookCatalog catalog, IWorldFlagsService flags)
        {
            var pages = new List<GuestBookPage>();
            foreach (var memory in catalog.Memories)
            {
                if (CountFragments(memory, flags) == 0)
                    continue;

                for (var i = 0; i < memory.Fragments.Count; i++)
                {
                    var fragment = memory.Fragments[i];
                    var found = flags.GetFlag(memory.FragmentFlag(i)) > 0;
                    pages.Add(new GuestBookPage(memory.FragmentFlag(i), fragment.TitleKey, fragment.TextKey, found ? fragment.Photo : null, found));
                }
            }

            return pages;
        }

        public static List<GuestBookPage> Entries(GuestBookCatalog catalog, GuestBookEntryKind kind, IWorldFlagsService flags)
        {
            var pages = new List<GuestBookPage>();
            foreach (var entry in catalog.Entries)
            {
                var unlocked = flags.GetFlag(entry.UnlockFlag) > 0;
                if (entry.Kind == kind && (unlocked || entry.BlankUntilUnlocked))
                    pages.Add(new GuestBookPage(entry.Id, entry.TitleKey, entry.TextKey, unlocked ? entry.Photo : null, unlocked));
            }

            return pages;
        }

        public static List<IPlanRoom> VisitedRooms(GuestBookCatalog catalog, IWorldFlagsService flags)
        {
            var rooms = new List<IPlanRoom>();
            foreach (var room in catalog.PlanRooms)
            {
                if (flags.GetFlag(RoomFlags.Visited(room.Id)) > 0)
                    rooms.Add(room);
            }

            return rooms;
        }

        public static int CountFragments(MemoryDefinition memory, IWorldFlagsService flags)
        {
            var count = 0;
            for (var i = 0; i < memory.Fragments.Count; i++)
            {
                if (flags.GetFlag(memory.FragmentFlag(i)) > 0)
                    count++;
            }

            return count;
        }
    }
}
