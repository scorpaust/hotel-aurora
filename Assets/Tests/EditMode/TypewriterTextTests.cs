#nullable enable

using Aurora.UI;
using NUnit.Framework;

namespace Aurora.Tests.EditMode
{
    public class TypewriterTextTests
    {
        [Test]
        public void Reveals_HidingTheRest()
        {
            var text = new TypewriterText();
            text.Start("Olá!");
            Assert.AreEqual("<alpha=#00>Olá!", text.Text);

            Assert.IsTrue(text.Tick(0.21f, 10f));
            Assert.AreEqual("Ol<alpha=#00>á!", text.Text);
            Assert.IsFalse(text.IsComplete);

            text.Tick(1f, 10f);
            Assert.AreEqual("Olá!", text.Text);
            Assert.IsTrue(text.IsComplete);
        }

        [Test]
        public void NeverCutsATag()
        {
            var text = new TypewriterText();
            text.Start("<b>ab</b>c");
            text.Tick(0.11f, 10f);
            Assert.AreEqual("<b>a<alpha=#00>b</b>c", text.Text);
            text.Tick(0.1f, 10f);
            Assert.AreEqual("<b>ab<alpha=#00></b>c", text.Text);
            text.Tick(0.1f, 10f);
            Assert.AreEqual("<b>ab</b>c", text.Text);
        }

        [Test]
        public void ZeroSpeed_ShowsEverything()
        {
            var text = new TypewriterText();
            text.Start("abc");
            text.Tick(0.01f, 0f);
            Assert.AreEqual("abc", text.Text);
        }
    }
}
