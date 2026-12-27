using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using ZeroUI.Core.Media;
using ZeroUI.WinForms.Base;
using ZeroUI.WinForms.Rendering;
using ZeroUI.WinForms.Theme;

namespace ZeroUI.WinForms.Media
{
    public sealed class VisualAnnotationItem
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N");
        public AnnotationShapeType ShapeType { get; set; } = AnnotationShapeType.BoundingBox;
        public AnnotationSeverity Severity { get; set; } = AnnotationSeverity.Defect;
        public string Label { get; set; } = "Defect";
        public PointF StartPoint { get; set; }
        public PointF EndPoint { get; set; }
        public Color StrokeColor { get; set; } = Color.FromArgb(243, 139, 168);
        public Color FillColor { get; set; } = Color.FromArgb(40, 243, 139, 168);
        public float StrokeThickness { get; set; } = 2f;
        public bool IsSelected { get; set; }
    }

    /// <summary>
    /// Vector defect/inspection annotation canvas with undo stack (WinForms).
    /// </summary>
    [ToolboxItem(true)]
    [Category("ZeroUI - Media")]
    [Description("Vector shape annotation canvas for inspection and defect markup")]
    public class ZAnnotationCanvas : ControlBase
    {
        private readonly List<VisualAnnotationItem> _annotations = new List<VisualAnnotationItem>();
        private readonly Stack<VisualAnnotationItem> _redoStack = new Stack<VisualAnnotationItem>();
        private AnnotationShapeType _currentTool = AnnotationShapeType.BoundingBox;
        private AnnotationSeverity _currentSeverity = AnnotationSeverity.Defect;
        private bool _isDrawingMode = true;
        private float _defaultStrokeThickness = 2f;
        private bool _isDrawing;
        private PointF _startPt;
        private PointF _curPt;

        public event EventHandler? AnnotationsChanged;

        public ZAnnotationCanvas()
        {
            Size = new Size(360, 240);
            MinimumSize = new Size(80, 60);
        }

        [Browsable(false)]
        public IList<VisualAnnotationItem> Annotations => _annotations;

        [Category("Behavior")]
        [DefaultValue(AnnotationShapeType.BoundingBox)]
        public AnnotationShapeType CurrentTool { get => _currentTool; set => _currentTool = value; }

        [Category("Behavior")]
        [DefaultValue(AnnotationSeverity.Defect)]
        public AnnotationSeverity CurrentSeverity { get => _currentSeverity; set => _currentSeverity = value; }

        [Category("Behavior")]
        [DefaultValue(true)]
        public bool IsDrawingMode { get => _isDrawingMode; set => _isDrawingMode = value; }

        [Category("Appearance")]
        [DefaultValue(2f)]
        public float DefaultStrokeThickness { get => _defaultStrokeThickness; set => _defaultStrokeThickness = Math.Max(1f, value); }

        public void AddAnnotation(VisualAnnotationItem item)
        {
            if (item == null) return;
            _annotations.Add(item);
            _redoStack.Clear();
            AnnotationsChanged?.Invoke(this, EventArgs.Empty);
            Invalidate();
        }

        public bool Undo()
        {
            if (_annotations.Count == 0) return false;
            var last = _annotations[_annotations.Count - 1];
            _annotations.RemoveAt(_annotations.Count - 1);
            _redoStack.Push(last);
            AnnotationsChanged?.Invoke(this, EventArgs.Empty);
            Invalidate();
            return true;
        }

        public bool Redo()
        {
            if (_redoStack.Count == 0) return false;
            _annotations.Add(_redoStack.Pop());
            AnnotationsChanged?.Invoke(this, EventArgs.Empty);
            Invalidate();
            return true;
        }

        public void ClearAnnotations()
        {
            _annotations.Clear();
            _redoStack.Clear();
            AnnotationsChanged?.Invoke(this, EventArgs.Empty);
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (!_isDrawingMode || e.Button != MouseButtons.Left) return;
            _isDrawing = true;
            _startPt = e.Location;
            _curPt = e.Location;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (!_isDrawing) return;
            _curPt = e.Location;
            Invalidate();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (!_isDrawing) return;
            _isDrawing = false;
            var color = ZeroTheme.Colors.Danger;
            AddAnnotation(new VisualAnnotationItem
            {
                ShapeType = _currentTool,
                Severity = _currentSeverity,
                StartPoint = _startPt,
                EndPoint = e.Location,
                StrokeColor = color,
                FillColor = Color.FromArgb(40, color),
                StrokeThickness = _defaultStrokeThickness
            });
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var p = ZeroTheme.Colors;

            using (var bg = new SolidBrush(p.Surface))
            using (var border = new Pen(p.Border, 1f))
            {
                g.FillRectangle(bg, 0, 0, Width - 1, Height - 1);
                g.DrawRectangle(border, 0, 0, Width - 1, Height - 1);
            }

            var font = ZeroFontCache.Get("Segoe UI", 8f, FontStyle.Bold);
            for (int i = 0; i < _annotations.Count; i++)
            {
                DrawShape(g, _annotations[i], font);
            }

            if (_isDrawing)
            {
                DrawShape(g, new VisualAnnotationItem
                {
                    ShapeType = _currentTool,
                    StartPoint = _startPt,
                    EndPoint = _curPt,
                    StrokeColor = p.Primary,
                    FillColor = Color.FromArgb(30, p.Primary),
                    StrokeThickness = _defaultStrokeThickness,
                    Label = string.Empty
                }, font);
            }
        }

        private static void DrawShape(Graphics g, VisualAnnotationItem item, Font font)
        {
            float x = Math.Min(item.StartPoint.X, item.EndPoint.X);
            float y = Math.Min(item.StartPoint.Y, item.EndPoint.Y);
            float w = Math.Abs(item.EndPoint.X - item.StartPoint.X);
            float h = Math.Abs(item.EndPoint.Y - item.StartPoint.Y);

            using var pen = new Pen(item.StrokeColor, item.StrokeThickness);
            using var fill = new SolidBrush(item.FillColor);

            if (item.ShapeType == AnnotationShapeType.Arrow || item.ShapeType == AnnotationShapeType.Line)
            {
                g.DrawLine(pen, item.StartPoint, item.EndPoint);
            }
            else if (item.ShapeType == AnnotationShapeType.Ellipse)
            {
                g.FillEllipse(fill, x, y, Math.Max(1f, w), Math.Max(1f, h));
                g.DrawEllipse(pen, x, y, Math.Max(1f, w), Math.Max(1f, h));
            }
            else
            {
                g.FillRectangle(fill, x, y, Math.Max(1f, w), Math.Max(1f, h));
                g.DrawRectangle(pen, x, y, Math.Max(1f, w), Math.Max(1f, h));
            }

            if (!string.IsNullOrEmpty(item.Label))
            {
                using var tb = new SolidBrush(item.StrokeColor);
                g.DrawString(item.Label, font, tb, x, Math.Max(0f, y - 14f));
            }
        }
    }
}
