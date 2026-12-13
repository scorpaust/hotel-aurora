#nullable enable

using System.Collections.Generic;
using Aurora.Core;
using NUnit.Framework;

namespace Aurora.Tests.EditMode
{
    // F1-06 "Testes": WorldFlags.
    public class WorldFlagsServiceTests
    {
        [Test]
        public void SetFlag_RaisesChanged_OnlyWhenTheValueChanges()
        {
            var flags = new WorldFlagsService();
            var changes = new List<string>();
            flags.Changed += changes.Add;

            flags.SetFlag("quartos.porta.aberta", 1);
            flags.SetFlag("quartos.porta.aberta", 1);
            flags.SetFlag("quartos.porta.aberta", 2);

            CollectionAssert.AreEqual(new[] { "quartos.porta.aberta", "quartos.porta.aberta" }, changes);
            Assert.AreEqual(2, flags.GetFlag("quartos.porta.aberta"));
        }

        [Test]
        public void Increment_StartsFromZero_AndReturnsTheNewValue()
        {
            var flags = new WorldFlagsService();

            Assert.AreEqual(1, flags.Increment("rececao.sino.toques"));
            Assert.AreEqual(4, flags.Increment("rececao.sino.toques", 3));
            Assert.AreEqual(4, flags.GetFlag("rececao.sino.toques"));
        }

        [Test]
        public void Snapshot_IsACopy()
        {
            var flags = new WorldFlagsService();
            flags.SetFlag("a", 1);

            var snapshot = flags.Snapshot();
            flags.SetFlag("a", 2);

            Assert.AreEqual(1, snapshot["a"]);
        }

        [Test]
        public void ReplaceAll_SwapsEverything_AndReportsAddedChangedAndRemovedKeys()
        {
            var flags = new WorldFlagsService();
            flags.SetFlag("kept", 1);
            flags.SetFlag("changed", 1);
            flags.SetFlag("removed", 1);
            var changes = new List<string>();
            flags.Changed += changes.Add;

            flags.ReplaceAll(new Dictionary<string, int> { ["kept"] = 1, ["changed"] = 5, ["added"] = 7 });

            CollectionAssert.AreEquivalent(new[] { "changed", "removed", "added" }, changes);
            Assert.IsFalse(flags.HasFlag("removed"));
            Assert.AreEqual(5, flags.GetFlag("changed"));
            Assert.AreEqual(7, flags.GetFlag("added"));
        }
    }
}
