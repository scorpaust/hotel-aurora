#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using Aurora.Core;
using NUnit.Framework;
using UnityEngine;

namespace Aurora.Tests.EditMode
{
    // F4-07 "Testes / EditMode": what shows in each context, sizes and places on phones, and the saved places.
    public class TouchTests
    {
        private static readonly TouchControl[] All = (TouchControl[])Enum.GetValues(typeof(TouchControl));

        private static IEnumerable<TouchControl> In(InputContext context) => All.Where(c => TouchLayout.Shows(c, context));

        [Test]
        public void EachContext_ShowsOnlyItsOwn()
        {
            CollectionAssert.AreEquivalent(All.Where(c => c is not (TouchControl.Cancel or TouchControl.Skip)), In(InputContext.Gameplay));
            CollectionAssert.AreEquivalent(new[] { TouchControl.Stick, TouchControl.Interact, TouchControl.Cancel }, In(InputContext.Mechanism));
            CollectionAssert.AreEquivalent(new[] { TouchControl.Skip }, In(InputContext.Dialogue));
            Assert.IsEmpty(In(InputContext.UI));
            Assert.IsEmpty(In(InputContext.Pause));
            Assert.IsEmpty(In(InputContext.Cutscene));
        }

        // Width × height in pixels, height in mm, notch on one side.
        [TestCase(1920, 1080, 62f, 0f)]
        [TestCase(2340, 1080, 65f, 90f)]
        [TestCase(2400, 1080, 68f, 110f)]
        [TestCase(1600, 720, 60f, 60f)]
        public void Pieces_AreBigEnough_Apart_AndInsideTheSafeArea(int width, int height, float heightInMm, float notch)
        {
            var mm = height / heightInMm;
            var safe = new Rect(notch, 0f, width - notch, height - 40f); // and the gesture bar below
            foreach (var scale in new[] { 0.8f, 1f, 1.5f })
            foreach (var mirrored in new[] { false, true })
            {
                var spots = TouchLayout.Build(safe, mm, scale, mirrored);
                foreach (var control in All)
                {
                    var spot = spots[(int)control];
                    var name = $"{control} at {scale}, mirrored {mirrored}";
                    Assert.GreaterOrEqual(spot.Radius * 2f / mm, TouchLayout.MinDiameter - 0.001f, name);
                    Assert.GreaterOrEqual(spot.Center.x - spot.Radius, safe.xMin, name);
                    Assert.LessOrEqual(spot.Center.x + spot.Radius, safe.xMax, name);
                    Assert.GreaterOrEqual(spot.Center.y - spot.Radius, safe.yMin, name);
                    Assert.LessOrEqual(spot.Center.y + spot.Radius, safe.yMax, name);
                }

                foreach (var context in new[] { InputContext.Gameplay, InputContext.Mechanism })
                foreach (var a in In(context))
                foreach (var b in In(context).Where(b => b > a))
                {
                    var gap = (Vector2.Distance(spots[(int)a].Center, spots[(int)b].Center) - spots[(int)a].Radius - spots[(int)b].Radius) / mm;
                    Assert.GreaterOrEqual(gap, TouchLayout.Gap - 0.01f, $"{a}–{b} at {scale}");
                }
            }
        }

        [Test]
        public void Mirrored_PutsTheStickOnTheOtherSide()
        {
            var safe = new Rect(0f, 0f, 2400f, 1080f);
            var normal = TouchLayout.Build(safe, 16f, 1f, false);
            var mirrored = TouchLayout.Build(safe, 16f, 1f, true);
            Assert.Less(normal[0].Center.x, 1200f);
            Assert.AreEqual(2400f - normal[0].Center.x, mirrored[0].Center.x, 0.01f);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void APieceMovedByHand_StaysWhereItWasLeft(bool mirrored)
        {
            var safe = new Rect(100f, 0f, 2200f, 1080f);
            var point = new Vector2(1500f, 500f);
            var moved = new Dictionary<TouchControl, TouchPlacement> { [TouchControl.Tool] = TouchLayout.PlacementAt(point, safe, mirrored, 1.2f) };
            var loaded = TouchPlacements.Load(TouchPlacements.Save(moved));
            var spot = TouchLayout.Build(safe, 16f, 1f, mirrored, loaded)[(int)TouchControl.Tool];
            Assert.Less(Vector2.Distance(point, spot.Center), 1f);
            Assert.AreEqual(12f, spot.Radius * 2f / 16f, 0.01f);
        }

        [Test]
        public void GivingUp_FollowsTheLantern_ClearOfAMovedKeyhole()
        {
            var safe = new Rect(0f, 0f, 2400f, 1080f);
            var normal = TouchLayout.Build(safe, 16f, 1f, false);
            Vector2 lantern = normal[(int)TouchControl.Lantern].Center, keyhole = normal[(int)TouchControl.Interact].Center;
            var moved = new Dictionary<TouchControl, TouchPlacement>
            {
                [TouchControl.Interact] = TouchLayout.PlacementAt(lantern, safe, false, 1f),
                [TouchControl.Lantern] = TouchLayout.PlacementAt(keyhole, safe, false, 1f)
            };
            var spots = TouchLayout.Build(safe, 16f, 1f, false, moved);
            Assert.Less(Vector2.Distance(keyhole, spots[(int)TouchControl.Cancel].Center), 1f);
        }

        [Test]
        public void SavedPlaces_ThatCannotBeRead_AreLeftOut()
        {
            Assert.IsEmpty(TouchPlacements.Load(null));
            Assert.IsEmpty(TouchPlacements.Load("rubbish;Nobody=1,1,1;Tool=a,b,c;Tool=1,2;99=0,0,1;Tool=NaN,0,1"));
            Assert.AreEqual(1, TouchPlacements.Load("Tool=5,-1,9;x").Count);
            Assert.AreEqual(new Vector2(1f, 0f), TouchPlacements.Load("Tool=5,-1,9")[TouchControl.Tool].Position);
        }

        [Test]
        public void Stick_RunsPastTheRim_AndLetsGoALittleInside()
        {
            var stick = new TouchStick();
            stick.Move(new Vector2(0.9f, 0f));
            Assert.AreEqual(1f, stick.Value.x, 0.001f);
            Assert.IsFalse(stick.Runs);
            stick.Move(new Vector2(1.2f, 0f));
            Assert.IsTrue(stick.Runs);
            stick.Move(new Vector2(1.05f, 0f));
            Assert.IsTrue(stick.Runs, "no flicker on the edge");
            stick.Move(new Vector2(0.95f, 0f));
            Assert.IsFalse(stick.Runs);
            stick.Move(new Vector2(0f, -0.7f));
            Assert.AreEqual(1f, stick.Value.y, 0.001f, "up on the screen is up");
        }

        [Test]
        public void Aim_IsRelative_Clamped_AndUpIsUpBothWays()
        {
            var aim = new TouchAim();
            Assert.AreEqual(Vector2.right, aim.Direction(true));
            aim.Drag(5f, 1f);
            Assert.Greater(aim.Direction(true).y, 0f);
            Assert.AreEqual(aim.Direction(true).y, aim.Direction(false).y, 0.0001f);
            Assert.Less(aim.Direction(false).x, 0f);
            aim.Drag(500f, 1f);
            Assert.AreEqual(TouchAim.MaxTilt, aim.Tilt);
        }
    }
}
