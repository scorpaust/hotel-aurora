#nullable enable

using UnityEngine;
using UnityEngine.UIElements;

namespace Aurora.UI
{
    /// <summary>A room key drawn in one flat grey, for setting the brightness (F4-05).</summary>
    public sealed class CalibrationKey : VisualElement
    {
        private Color _color;

        public CalibrationKey()
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("brightness__key");
            generateVisualContent += Draw;
        }

        public Color Color
        {
            get => _color;
            set
            {
                _color = value;
                MarkDirtyRepaint();
            }
        }

        private void Draw(MeshGenerationContext context)
        {
            var size = contentRect.size;
            if (size.x <= 0f || size.y <= 0f)
                return;

            var painter = context.painter2D;
            var x = size.x / 2f;
            var ring = size.x * 0.32f;
            var width = size.x * 0.14f;
            painter.strokeColor = _color;
            painter.lineWidth = width;
            painter.lineCap = LineCap.Butt;

            painter.BeginPath();
            painter.Arc(new Vector2(x, ring + width), ring, 0f, 360f);
            painter.ClosePath();
            painter.Stroke();

            Line(painter, new Vector2(x, 2f * ring + width), new Vector2(x, size.y));
            Line(painter, new Vector2(x, size.y - width / 2f), new Vector2(x + ring, size.y - width / 2f));
            Line(painter, new Vector2(x, size.y - width * 2.3f), new Vector2(x + ring * 0.75f, size.y - width * 2.3f));
        }

        private static void Line(Painter2D painter, Vector2 from, Vector2 to)
        {
            painter.BeginPath();
            painter.MoveTo(from);
            painter.LineTo(to);
            painter.Stroke();
        }
    }
}
