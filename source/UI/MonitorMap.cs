using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using DeadPixelTester.Core;
using WUH.Shared;

namespace DeadPixelTester.UI
{
    /// <summary>Picture of the monitor arrangement. Click a monitor to pick it (the list below does the same by keyboard).</summary>
    public sealed class MonitorMap : Control
    {
        private readonly Theme _theme;
        private IList<MonitorEntry> _monitors = new List<MonitorEntry>();
        private List<Rectangle> _boxes = new List<Rectangle>();
        private int _selected;

        public event Action<int> Picked;

        public MonitorMap(Theme theme)
        {
            _theme = theme;
            DoubleBuffered = true;
            SetStyle(ControlStyles.Selectable, false);
            AccessibleName = "Monitor arrangement";
        }

        public void SetData(IList<MonitorEntry> monitors, int selected)
        {
            _monitors = monitors;
            _selected = selected;
            _boxes = MonitorLayout.Fit(monitors.Select(m => m.Bounds).ToList(), ClientSize, Height / 10);
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            var i = _boxes.FindIndex(b => b.Contains(e.Location));
            if (i >= 0) Picked?.Invoke(i);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            Cursor = _boxes.Any(b => b.Contains(e.Location)) ? Cursors.Hand : Cursors.Default;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(_theme.Surface);
            using (var border = new Pen(_theme.Border))
            using (var big = new Font("Segoe UI Semibold", 14f))
            using (var small = new Font("Segoe UI", 8.25f))
            {
                e.Graphics.DrawRectangle(border, 0, 0, Width - 1, Height - 1);
                for (var i = 0; i < _boxes.Count; i++)
                {
                    var box = Rectangle.Inflate(_boxes[i], -2, -2);
                    var on = i == _selected;
                    using (var fill = new SolidBrush(on ? _theme.Primary : _theme.InputBackground)) e.Graphics.FillRectangle(fill, box);
                    e.Graphics.DrawRectangle(border, box);
                    var color = on ? _theme.OnPrimary : _theme.Text;
                    var half = box.Height / 2;
                    TextRenderer.DrawText(e.Graphics, (i + 1).ToString(), big, new Rectangle(box.X, box.Y, box.Width, half + 8), color,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.Bottom);
                    TextRenderer.DrawText(e.Graphics, _monitors[i].Bounds.Width + " × " + _monitors[i].Bounds.Height, small,
                        new Rectangle(box.X, box.Y + half + 8, box.Width, half - 8), color, TextFormatFlags.HorizontalCenter | TextFormatFlags.Top);
                }
            }
        }
    }
}
