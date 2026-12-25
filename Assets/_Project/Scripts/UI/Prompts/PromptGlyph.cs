#nullable enable

using UnityEngine;
using UnityEngine.UIElements;

namespace Aurora.UI
{
    /// <summary>
    /// Draws a ControlGlyph as a small engraved key or button (F4-02). Outline by USS (USS_Prompts), the
    /// symbols with the element's own text colour, so they follow whatever it stands on.
    /// </summary>
    public sealed class PromptGlyph : VisualElement
    {
        private const string BaseClass = "glyph";

        private readonly Label _label = new() { pickingMode = PickingMode.Ignore };
        private GlyphSymbol _symbol;
        private GlyphShape _shape = GlyphShape.None;

        public PromptGlyph()
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList(BaseClass);
            AddToClassList(ClassOf(_shape));
            _label.AddToClassList("glyph__label");
            Add(_label);
            generateVisualContent += Draw;
        }

        public string Text => _label.text;
        public GlyphSymbol Symbol => _symbol;

        public void Show(in ControlGlyph glyph)
        {
            RemoveFromClassList(ClassOf(_shape));
            _shape = glyph.Shape;
            _symbol = glyph.Symbol;
            AddToClassList(ClassOf(_shape));
            _label.text = _symbol != GlyphSymbol.None || _shape == GlyphShape.Keyhole ? string.Empty : glyph.Text.Length > 0 ? glyph.Text : glyph.Name;
            MarkDirtyRepaint();
        }

        private static string ClassOf(GlyphShape shape) => shape switch
        {
            GlyphShape.Key => "glyph--key",
            GlyphShape.Round => "glyph--round",
            GlyphShape.Shoulder => "glyph--shoulder",
            GlyphShape.Mouse => "glyph--mouse",
            GlyphShape.Keyhole => "glyph--keyhole",
            GlyphShape.Finger => "glyph--finger",
            _ => "glyph--none"
        };

        private void Draw(MeshGenerationContext context)
        {
            if (_symbol == GlyphSymbol.None)
                return;
            var area = contentRect;
            var painter = context.painter2D;
            var color = resolvedStyle.color;
            painter.strokeColor = color;
            painter.fillColor = color;
            painter.lineWidth = Mathf.Max(2f, area.height * 0.09f);
            painter.lineCap = LineCap.Round;
            painter.lineJoin = LineJoin.Round;
            var c = area.center;
            var r = Mathf.Min(area.width, area.height) * 0.27f;

            switch (_symbol)
            {
                case GlyphSymbol.Cross:
                    Line(c + new Vector2(-r, -r), c + new Vector2(r, r));
                    Line(c + new Vector2(r, -r), c + new Vector2(-r, r));
                    break;
                case GlyphSymbol.Circle:
                    painter.BeginPath();
                    painter.Arc(c, r * 1.1f, 0f, 360f);
                    painter.Stroke();
                    break;
                case GlyphSymbol.Square:
                    Shape(false, c + new Vector2(-r, -r), c + new Vector2(r, -r), c + new Vector2(r, r), c + new Vector2(-r, r));
                    break;
                case GlyphSymbol.Triangle:
                    Shape(false, c + new Vector2(0f, -r * 1.15f), c + new Vector2(r * 1.1f, r * 0.8f), c + new Vector2(-r * 1.1f, r * 0.8f));
                    break;
                case GlyphSymbol.Up:
                    Arrow(Vector2.down);
                    break;
                case GlyphSymbol.Down:
                    Arrow(Vector2.up);
                    break;
                case GlyphSymbol.Left:
                    Arrow(Vector2.left);
                    break;
                case GlyphSymbol.Right:
                    Arrow(Vector2.right);
                    break;
                default:
                    DrawMouse();
                    break;
            }

            void Line(Vector2 from, Vector2 to)
            {
                painter.BeginPath();
                painter.MoveTo(from);
                painter.LineTo(to);
                painter.Stroke();
            }

            void Shape(bool filled, params Vector2[] points)
            {
                painter.BeginPath();
                painter.MoveTo(points[0]);
                for (var i = 1; i < points.Length; i++)
                    painter.LineTo(points[i]);
                painter.ClosePath();
                if (filled)
                    painter.Fill();
                else
                    painter.Stroke();
            }

            void Arrow(Vector2 way)
            {
                var side = new Vector2(-way.y, way.x);
                Shape(true, c + way * r, c - way * r * 0.7f + side * r, c - way * r * 0.7f - side * r);
            }

            void DrawMouse()
            {
                // The body is this element's own outline: a line under the buttons, and the one to press filled in.
                var middle = area.y + area.height * 0.45f;
                Line(new Vector2(area.xMin + 2f, middle), new Vector2(area.xMax - 2f, middle));
                if (_symbol is GlyphSymbol.MouseLeft or GlyphSymbol.MouseRight)
                {
                    var left = _symbol == GlyphSymbol.MouseLeft ? area.xMin + 3f : c.x + 1f;
                    var right = _symbol == GlyphSymbol.MouseLeft ? c.x - 1f : area.xMax - 3f;
                    var top = area.y + 4f;
                    Shape(true, new Vector2(left, top), new Vector2(right, top), new Vector2(right, middle - 3f), new Vector2(left, middle - 3f));
                    return;
                }

                Line(new Vector2(c.x, area.y + 5f), new Vector2(c.x, middle - 5f));
                if (_symbol != GlyphSymbol.MouseWheel)
                    return;
                var low = area.y + area.height * 0.73f;
                Line(new Vector2(c.x - 4f, low - 3f), new Vector2(c.x, low - 7f));
                Line(new Vector2(c.x + 4f, low - 3f), new Vector2(c.x, low - 7f));
                Line(new Vector2(c.x - 4f, low + 3f), new Vector2(c.x, low + 7f));
                Line(new Vector2(c.x + 4f, low + 3f), new Vector2(c.x, low + 7f));
            }
        }
    }
}
