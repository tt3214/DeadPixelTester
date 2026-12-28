using System;
using System.Drawing;
using System.Windows.Forms;
using DeadPixelTester.Core;
using WUH.Shared;

namespace DeadPixelTester.UI
{
    /// <summary>A small flashing square the user drags over a stuck pixel.</summary>
    public sealed class FlasherForm : Form
    {
        private readonly Timer _timer = new Timer { Interval = Flasher.IntervalMs };
        private int _step;
        private Point _grab;

        public FlasherForm(Rectangle bounds)
        {
            Text = "Dead Pixel Tester - flasher";
            Icon = UtilityForm.LoadAppIcon();
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            MinimumSize = new Size(1, 1);
            Bounds = bounds;
            TopMost = true;
            Cursor = Cursors.SizeAll;
            BackColor = Flasher.At(0);
            KeyPreview = true;
            AccessibleName = "Flashing square. Drag to move. Arrow keys nudge it. Escape or double-click closes it.";
            _timer.Tick += (s, e) => BackColor = Flasher.At(++_step);
            _timer.Start();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left) _grab = e.Location;
            else if (e.Button == MouseButtons.Right) Close();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (e.Button == MouseButtons.Left) Location = new Point(Left + e.X - _grab.X, Top + e.Y - _grab.Y);
        }

        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            base.OnMouseDoubleClick(e);
            Close();
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            var step = (keyData & Keys.Shift) != 0 ? 20 : 1;
            switch (keyData & Keys.KeyCode)
            {
                case Keys.Escape: Close(); return true;
                case Keys.Left: Left -= step; return true;
                case Keys.Right: Left += step; return true;
                case Keys.Up: Top -= step; return true;
                case Keys.Down: Top += step; return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            _timer.Dispose();
            base.OnFormClosed(e);
        }
    }
}
