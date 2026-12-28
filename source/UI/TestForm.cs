using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Text;
using System.Windows.Forms;
using DeadPixelTester.Core;
using DeadPixelTester.Sys;
using WUH.Shared;

namespace DeadPixelTester.UI
{
    /// <summary>The borderless full-screen test window. Create and show it inside a <see cref="DpiScope"/>.</summary>
    public sealed class TestForm : Form
    {
        private readonly MonitorEntry _monitor;
        private readonly Stopwatch _hintClock = new Stopwatch();
        private readonly Timer _hintTimer = new Timer { Interval = 50 };
        private readonly Timer _auto = new Timer();
        private bool _cursorHidden;

        public TestSequence Sequence { get; }

        public TestForm(MonitorEntry monitor, TestSequence sequence, int autoSeconds)
        {
            _monitor = monitor;
            Sequence = sequence;
            Text = "Dead Pixel Tester - test screen";
            Icon = UtilityForm.LoadAppIcon();
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            Bounds = monitor.Bounds;
            BackColor = Color.Black;
            DoubleBuffered = true;
            KeyPreview = true;
            AccessibleName = "Test screen. Space for next, Left arrow for previous, Escape to exit.";
            SetStyle(ControlStyles.ResizeRedraw, true);

            _hintTimer.Tick += (s, e) =>
            {
                if (_hintClock.ElapsedMilliseconds >= Hint.GoneMs) { _hintTimer.Stop(); _hintClock.Reset(); }
                if (_hintClock.ElapsedMilliseconds >= Hint.FadeStartMs || !_hintClock.IsRunning) Invalidate(HintArea());
            };
            if (autoSeconds > 0)
            {
                _auto.Interval = autoSeconds * 1000;
                _auto.Tick += (s, e) => { Sequence.Next(); Invalidate(); };
                _auto.Start();
            }
        }

        public bool AutoCycling => _auto.Enabled;

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            Monitors.Place(Handle, _monitor.Bounds);
            Activate();
            ShowHint();
        }

        private void ShowHint()
        {
            _hintClock.Restart();
            _hintTimer.Start();
            Invalidate();
        }

        private Rectangle HintArea()
        {
            var scale = Math.Max(1f, _monitor.ScalePercent / 100f);
            int w = Math.Min(ClientSize.Width, (int)(640 * scale)), h = (int)(92 * scale);
            return new Rectangle((ClientSize.Width - w) / 2, ClientSize.Height - h - (int)(60 * scale), w, h);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Painter.Paint(e.Graphics, ClientSize, Sequence.Current);
            if (!_hintClock.IsRunning) return;
            var alpha = Hint.Alpha(_hintClock.ElapsedMilliseconds);
            if (alpha <= 0) return;
            var area = HintArea();
            var scale = Math.Max(1f, _monitor.ScalePercent / 100f);
            e.Graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            using (var back = new SolidBrush(Color.FromArgb((int)(220 * alpha), 20, 20, 24)))
            using (var fore = new SolidBrush(Color.FromArgb((int)(255 * alpha), 255, 255, 255)))
            using (var big = new Font("Segoe UI Semibold", 20 * scale, GraphicsUnit.Pixel))
            using (var small = new Font("Segoe UI", 14 * scale, GraphicsUnit.Pixel))
            using (var center = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                e.Graphics.FillRectangle(back, area);
                var half = area.Height / 2;
                e.Graphics.DrawString(Patterns.Name(Sequence.Current) + "   " + (Sequence.Index + 1) + " of " + Sequence.Count,
                    big, fore, new RectangleF(area.X, area.Y + 4 * scale, area.Width, half), center);
                e.Graphics.DrawString("Click, Space or → next     ← previous     H hint     Esc exit",
                    small, fore, new RectangleF(area.X, area.Y + half - 2 * scale, area.Width, half), center);
            }
        }

        private void Act(NavAction action)
        {
            if (action == NavAction.Exit) { Close(); return; }
            if (action == NavAction.ShowHint) { ShowHint(); return; }
            if (action == NavAction.Next) Sequence.Next();
            else if (action == NavAction.Previous) Sequence.Previous();
            else return;
            if (_auto.Enabled) { _auto.Stop(); _auto.Start(); } // full interval after a manual step
            Invalidate();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            var action = Navigation.ForKey(e.KeyCode);
            if (action != NavAction.None) e.Handled = true;
            Act(action);
            base.OnKeyDown(e);
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            Act(NavAction.Next);
        }

        // A fast second click arrives as a double click, not as a second click.
        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            base.OnMouseDoubleClick(e);
            Act(NavAction.Next);
        }

        private void HideCursor(bool hide)
        {
            if (hide == _cursorHidden) return;
            _cursorHidden = hide;
            if (hide) Cursor.Hide(); else Cursor.Show();
        }

        protected override void OnActivated(EventArgs e)
        {
            base.OnActivated(e);
            TopMost = true;
            HideCursor(true);
        }

        // Switching away (Alt+Tab) must give the other window and the pointer back.
        protected override void OnDeactivate(EventArgs e)
        {
            base.OnDeactivate(e);
            TopMost = false;
            HideCursor(false);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            HideCursor(false);
            _auto.Dispose();
            _hintTimer.Dispose();
            base.OnFormClosed(e);
        }
    }
}
