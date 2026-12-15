#nullable enable

using System.Text;

namespace Aurora.UI
{
    /// <summary>
    /// Reveals a line a few characters at a time. The hidden part stays in the label, made
    /// transparent, so words never jump to the next line halfway through. Rich text tags count
    /// as nothing and are never cut in half.
    /// </summary>
    public sealed class TypewriterText
    {
        private const string HideTag = "<alpha=#00>";

        private readonly StringBuilder _builder = new();
        private string _full = string.Empty;
        private float _elapsed;
        private int _visible;
        private int _total;

        public bool IsComplete => _visible >= _total;
        public string Text { get; private set; } = string.Empty;

        public void Start(string text)
        {
            _full = text;
            _elapsed = 0f;
            _visible = 0;
            _total = CountVisible(text);
            Rebuild();
        }

        /// <summary>Returns true when Text changed. A speed of 0 or less shows everything at once.</summary>
        public bool Tick(float deltaTime, float charactersPerSecond)
        {
            if (IsComplete)
                return false;

            if (charactersPerSecond <= 0f)
            {
                Complete();
                return true;
            }

            _elapsed += deltaTime;
            var visible = (int)(_elapsed * charactersPerSecond);
            if (visible <= _visible)
                return false;

            _visible = visible;
            Rebuild();
            return true;
        }

        public void Complete()
        {
            _visible = _total;
            Rebuild();
        }

        private void Rebuild()
        {
            if (IsComplete)
            {
                Text = _full;
                return;
            }

            var cut = IndexAfterVisible(_full, _visible);
            _builder.Clear();
            _builder.Append(_full, 0, cut).Append(HideTag).Append(_full, cut, _full.Length - cut);
            Text = _builder.ToString();
        }

        private static int CountVisible(string text)
        {
            var count = 0;
            for (var i = 0; i < text.Length; i++)
            {
                i = SkipTags(text, i);
                if (i < text.Length)
                    count++;
            }

            return count;
        }

        private static int IndexAfterVisible(string text, int visible)
        {
            var count = 0;
            var i = 0;
            while (i < text.Length && count < visible)
            {
                i = SkipTags(text, i);
                if (i < text.Length)
                    i++;
                count++;
            }

            return i;
        }

        private static int SkipTags(string text, int index)
        {
            while (index < text.Length && text[index] == '<')
            {
                var close = text.IndexOf('>', index);
                if (close < 0)
                    break;
                index = close + 1;
            }

            return index;
        }
    }
}
