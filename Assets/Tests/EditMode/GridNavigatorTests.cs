using Aurora.Core;
using Aurora.UI;
using NUnit.Framework;

namespace Aurora.Tests.EditMode
{
    // F1-05: backpack grid — 6 tool slots (3x2) followed by the pouch row(s).
    public class GridNavigatorTests
    {
        private const int Columns = 3;

        [TestCase(0, CardinalDirection.Left, 0)]
        [TestCase(0, CardinalDirection.Up, 0)]
        [TestCase(0, CardinalDirection.Right, 1)]
        [TestCase(2, CardinalDirection.Right, 2)]
        [TestCase(1, CardinalDirection.Down, 4)]
        [TestCase(4, CardinalDirection.Up, 1)]
        public void Move_WithinToolGrid(int from, CardinalDirection direction, int expected)
        {
            Assert.AreEqual(expected, GridNavigator.Move(from, direction, Columns, 6));
        }

        [Test]
        public void Move_DownFromTools_ReachesPouch_EvenWhenPouchRowIsShort()
        {
            // 6 tool slots + 1 key item at index 6.
            Assert.AreEqual(6, GridNavigator.Move(5, CardinalDirection.Down, Columns, 7));
            Assert.AreEqual(6, GridNavigator.Move(3, CardinalDirection.Down, Columns, 7));
        }

        [Test]
        public void Move_DownFromLastRow_StaysPut()
        {
            Assert.AreEqual(4, GridNavigator.Move(4, CardinalDirection.Down, Columns, 6));
        }

        [Test]
        public void Move_EmptyGrid_ReturnsMinusOne()
        {
            Assert.AreEqual(-1, GridNavigator.Move(0, CardinalDirection.Down, Columns, 0));
        }
    }
}
