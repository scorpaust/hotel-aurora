#nullable enable

using Aurora.Narrative;
using NUnit.Framework;

namespace Aurora.Tests.EditMode
{
    public class AmbientLineQueueTests
    {
        private AmbientLineQueue _queue = null!;

        [SetUp]
        public void SetUp() => _queue = new AmbientLineQueue();

        private static AmbientLine Line(string key, int priority = 0, float duration = 2f) => new("b", key, priority, duration);

        [Test]
        public void Waiting_HighestPriorityFirst_ThenOldest()
        {
            _queue.Enqueue(Line("now", 9));
            _queue.Enqueue(Line("low1"));
            _queue.Enqueue(Line("low2"));
            _queue.Enqueue(Line("high", 5));

            _queue.Tick(2f);
            Assert.AreEqual("high", _queue.Current!.Value.LineKey);
            _queue.Tick(2f);
            Assert.AreEqual("low1", _queue.Current!.Value.LineKey);
            _queue.Tick(2f);
            Assert.AreEqual("low2", _queue.Current!.Value.LineKey);
            _queue.Tick(2f);
            Assert.IsNull(_queue.Current);
        }

        [Test]
        public void HigherPriority_Interrupts()
        {
            _queue.Enqueue(Line("joke"));
            _queue.Enqueue(Line("warning", 10));
            Assert.AreEqual("warning", _queue.Current!.Value.LineKey);
        }

        [Test]
        public void RepeatedLine_DoesNotPileUp()
        {
            _queue.Enqueue(Line("a"));
            _queue.Enqueue(Line("a"));
            _queue.Enqueue(Line("b"));
            _queue.Enqueue(Line("b"));
            Assert.AreEqual(1, _queue.WaitingCount);
        }

        [Test]
        public void LineThatWaitedTooLong_IsDropped()
        {
            _queue.Enqueue(Line("long", 1, 20f));
            _queue.Enqueue(Line("stale"));
            _queue.Tick(AmbientLineQueue.MaxWaitSeconds + 0.1f);
            Assert.AreEqual(0, _queue.WaitingCount);
        }
    }
}
