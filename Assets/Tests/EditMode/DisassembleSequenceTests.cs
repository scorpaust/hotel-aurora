using Aurora.Core;
using NUnit.Framework;
using UnityEngine;

namespace Aurora.Tests.EditMode
{
    // F1-05 "Testes": DisassembleSequence — failing only restarts the current step.
    public class DisassembleSequenceTests
    {
        private static DisassembleSequence Make() => new(new[]
        {
            new DisassembleStep(DisassembleInput.Left, 2),
            new DisassembleStep(DisassembleInput.Up),
            new DisassembleStep(DisassembleInput.Confirm)
        });

        [Test]
        public void CorrectInputs_CompleteTheSequence()
        {
            var sequence = Make();

            Assert.AreEqual(DisassembleResult.Progressed, sequence.Submit(DisassembleInput.Left));
            Assert.AreEqual(DisassembleResult.StepCompleted, sequence.Submit(DisassembleInput.Left));
            Assert.AreEqual(DisassembleResult.StepCompleted, sequence.Submit(DisassembleInput.Up));
            Assert.AreEqual(DisassembleResult.SequenceCompleted, sequence.Submit(DisassembleInput.Confirm));
            Assert.IsTrue(sequence.IsComplete);
        }

        [Test]
        public void WrongInput_RestartsOnlyTheCurrentStep()
        {
            var sequence = Make();
            sequence.Submit(DisassembleInput.Left);
            sequence.Submit(DisassembleInput.Left); // step 0 done
            Assert.AreEqual(1, sequence.CurrentStepIndex);

            Assert.AreEqual(DisassembleResult.Failed, sequence.Submit(DisassembleInput.Down));

            Assert.AreEqual(1, sequence.CurrentStepIndex, "earlier steps are kept");
            Assert.AreEqual(0, sequence.CurrentStepPresses);
        }

        [Test]
        public void WrongInput_MidStep_ResetsThatStepsPresses()
        {
            var sequence = Make();
            sequence.Submit(DisassembleInput.Left);
            Assert.AreEqual(1, sequence.CurrentStepPresses);

            Assert.AreEqual(DisassembleResult.Failed, sequence.Submit(DisassembleInput.Right));
            Assert.AreEqual(0, sequence.CurrentStepIndex);
            Assert.AreEqual(0, sequence.CurrentStepPresses);

            // Still needs both presses again.
            Assert.AreEqual(DisassembleResult.Progressed, sequence.Submit(DisassembleInput.Left));
            Assert.AreEqual(DisassembleResult.StepCompleted, sequence.Submit(DisassembleInput.Left));
        }

        [Test]
        public void AfterCompletion_InputIsIgnored_UntilReset()
        {
            var sequence = new DisassembleSequence(new[] { new DisassembleStep(DisassembleInput.Confirm) });
            sequence.Submit(DisassembleInput.Confirm);

            Assert.AreEqual(DisassembleResult.Ignored, sequence.Submit(DisassembleInput.Confirm));

            sequence.Reset();
            Assert.IsFalse(sequence.IsComplete);
            Assert.AreEqual(0, sequence.CurrentStepIndex);
        }

        [Test]
        public void EmptySteps_Throws()
        {
            Assert.Throws<System.ArgumentException>(() => new DisassembleSequence(new DisassembleStep[0]));
        }

        [Test]
        public void StepPresses_BelowOne_CountAsOne()
        {
            Assert.AreEqual(1, new DisassembleStep(DisassembleInput.Up, 0).Presses);
        }

        [Test]
        public void DirectionEdge_FiresOncePerPress()
        {
            var edge = new DirectionEdgeDetector();

            Assert.AreEqual(CardinalDirection.Left, edge.Update(Vector2.left));
            Assert.AreEqual(CardinalDirection.None, edge.Update(Vector2.left), "held: no repeat");
            Assert.AreEqual(CardinalDirection.None, edge.Update(Vector2.zero));
            Assert.AreEqual(CardinalDirection.Left, edge.Update(Vector2.left));
            Assert.AreEqual(CardinalDirection.Up, edge.Update(Vector2.up), "changing direction fires");
        }

        [Test]
        public void CardinalDirections_IgnoresSmallStickDrift()
        {
            Assert.AreEqual(CardinalDirection.None, CardinalDirections.FromVector(new Vector2(0.3f, 0.2f)));
            Assert.AreEqual(CardinalDirection.Right, CardinalDirections.FromVector(new Vector2(0.9f, 0.4f)));
            Assert.AreEqual(CardinalDirection.Down, CardinalDirections.FromVector(new Vector2(0.2f, -0.9f)));
        }
    }
}
