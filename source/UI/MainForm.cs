using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using DeadPixelTester.Core;
using DeadPixelTester.Sys;
using WUH.Shared;

namespace DeadPixelTester.UI
{
    public sealed class MainForm : UtilityForm
    {
        private static readonly int[] AutoSeconds = { 2, 3, 5, 10 };

        private readonly StatusPanel _status;
        private readonly MonitorMap _map;
        private readonly ComboBox _monitorList, _interval, _size;
        private readonly CheckBox _gradient, _checker, _autoCycle, _understood;
        private readonly Button _start, _flash;
        private readonly bool _sample = Environment.GetEnvironmentVariable("WUH_SAMPLE") != null;
        private List<MonitorEntry> _monitors = new List<MonitorEntry>();
        private TestForm _test;
        private FlasherForm _flasher;

        public MainForm() : base("Dead Pixel Tester", "Full-screen solid colours to spot dead or stuck pixels.", 500)
        {
            _status = NewStatusPanel();
            _status.Margin = new Padding(0, 0, 0, S(10));
            Root.Controls.Add(_status);

            Root.Controls.Add(FieldLabel("Monitor to test"));
            _map = new MonitorMap(Theme) { Size = new Size(ContentWidth, S(110)), Margin = new Padding(0, 0, 0, S(6)) };
            _map.Picked += i => _monitorList.SelectedIndex = i;
            Root.Controls.Add(_map);
            _monitorList = List(ContentWidth, "Monitor to test");
            _monitorList.SelectedIndexChanged += (s, e) => _map.SetData(_monitors, _monitorList.SelectedIndex);
            Root.Controls.Add(_monitorList);

            Root.Controls.Add(HintLabel("Screens: black, white, red, green, blue and 50% grey. Click, Space or → for the next one, " +
                "← for the previous one, Esc to exit."));
            _gradient = Option("Also show gradients");
            _checker = Option("Also show a checkerboard");
            _gradient.Checked = _checker.Checked = true;
            Root.Controls.Add(Row(_gradient, _checker));
            _autoCycle = Option("Change colour automatically every");
            _interval = List(S(100), "Seconds between colours");
            foreach (var s in AutoSeconds) _interval.Items.Add(s + " seconds");
            _interval.SelectedIndex = 1;
            _interval.Enabled = false;
            _autoCycle.CheckedChanged += (s, e) => _interval.Enabled = _autoCycle.Checked;
            Root.Controls.Add(Row(_autoCycle, _interval));

            _start = PrimaryButton("Start test", 120);
            _start.Click += (s, e) => StartTest();
            var startRow = ButtonRow(_start);
            startRow.Margin = new Padding(0, S(6), 0, S(8));
            Root.Controls.Add(startRow);

            Root.Controls.Add(FieldLabel("Fix a stuck pixel (optional)"));
            Root.Controls.Add(new Label
            {
                Text = "⚠  Warning: this flashes colours very quickly. Do not use it if you or anyone who can see the screen " +
                       "has photosensitive epilepsy or is sensitive to flashing light. Look away while it runs.",
                AutoSize = true,
                MaximumSize = new Size(ContentWidth, 0),
                Padding = new Padding(S(10), S(8), S(10), S(8)),
                BackColor = Theme.WarningBackground,
                ForeColor = Theme.IsDark ? Theme.Text : Theme.Warning,
                Margin = new Padding(0, 0, 0, S(6)),
            });
            _understood = Option("I have read the warning and want to use the flasher");
            _understood.CheckedChanged += (s, e) =>
            {
                if (!_understood.Checked) _flasher?.Close();
                UpdateButtons();
            };
            Root.Controls.Add(_understood);
            _size = List(S(120), "Flasher size");
            foreach (var px in Flasher.Sizes) _size.Items.Add(px + " pixels");
            _size.SelectedIndex = 1;
            _flash = SecondaryButton("Start flasher", 120);
            _flash.Click += (s, e) => ToggleFlasher();
            _flash.Margin = new Padding(S(8), 0, 0, 0);
            Root.Controls.Add(Row(_size, _flash));
            Root.Controls.Add(HintLabel("Drag the square over the stuck pixel and leave it for 10 to 30 minutes. Esc, double-click or " +
                "right-click closes it. It sometimes helps a stuck (coloured) pixel; it cannot repair a dead (black) one."));

            var close = SecondaryButton("Close", 80);
            close.Click += (s, e) => Close();
            Root.Controls.Add(ButtonRow(close));
            Root.Controls.Add(FooterLabel("Version " + Version + "  ·  Changes no settings and sends nothing anywhere."));
            AcceptButton = _start;
            CancelButton = close;
        }

        private ComboBox List(int width, string name) => new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            FlatStyle = Theme.IsDark ? FlatStyle.Flat : FlatStyle.Standard,
            Width = width,
            BackColor = Theme.InputBackground,
            ForeColor = Theme.Text,
            AccessibleName = name,
            Margin = new Padding(0, S(2), 0, S(2)),
        };

        private static FlowLayoutPanel Row(params Control[] controls)
        {
            var row = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty };
            row.Controls.AddRange(controls);
            return row;
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            LoadMonitors();
            _start.Focus();
        }

        private void LoadMonitors()
        {
            var previous = _monitorList.SelectedIndex >= 0 && _monitorList.SelectedIndex < _monitors.Count
                ? _monitors[_monitorList.SelectedIndex].DeviceName : null;
            _monitors = _sample ? Samples.Monitors() : Monitors.Read();
            _monitorList.Items.Clear();
            for (var i = 0; i < _monitors.Count; i++) _monitorList.Items.Add(_monitors[i].Describe(i + 1));
            if (_monitors.Count > 0)
            {
                _monitorList.SelectedIndex = Math.Max(0, _monitors.FindIndex(m => m.DeviceName == previous));
                _status.Show(StatusKind.Info, _monitors.Count == 1
                    ? "1 monitor found. Clean the screen, then select Start test."
                    : _monitors.Count + " monitors found. Pick one, then select Start test.");
            }
            else
            {
                _map.SetData(_monitors, -1);
                _status.Show(StatusKind.Error, "No monitor was found.", "A remote or locked session may hide the display.");
            }
            if (_sample)
            {
                _monitorList.SelectedIndex = 1;
                _status.Show(StatusKind.Success, "Test finished: you viewed 8 of 8 screens on monitor 2.",
                    "Saw a dot that stayed the same colour? Try the flasher below if it is lit, not black.");
            }
            UpdateButtons();
        }

        private void UpdateButtons()
        {
            _start.Enabled = _monitors.Count > 0 && _test == null;
            _flash.Enabled = _monitors.Count > 0 && _understood.Checked;
            _flash.Text = _flasher == null ? "Start flasher" : "Stop flasher";
        }

        /// <summary>The selected monitor, read again so an unplugged or moved display is not used.</summary>
        private MonitorEntry Target(out int number)
        {
            number = _monitorList.SelectedIndex + 1;
            if (number < 1) return null;
            var wanted = _monitors[number - 1];
            var live = Monitors.Read();
            var found = live.Find(m => m.DeviceName == wanted.DeviceName);
            return found ?? (_sample ? live.Find(m => m.Primary) : null);
        }

        private void StartTest()
        {
            if (_test != null) return;
            var monitor = Target(out var number);
            if (monitor == null) { LoadMonitors(); return; }
            var sequence = new TestSequence(Patterns.Build(_gradient.Checked, _checker.Checked));
            using (new DpiScope())
            {
                _test = new TestForm(monitor, sequence, _autoCycle.Checked ? AutoSeconds[_interval.SelectedIndex] : 0);
                _test.FormClosed += (s, e) =>
                {
                    var seq = _test.Sequence;
                    _test = null;
                    if (IsDisposed || Disposing) return;
                    _status.Show(StatusKind.Success, "Test finished: you viewed " + seq.Viewed + " of " + seq.Count + " screens on monitor " + number + ".");
                    UpdateButtons();
                    Activate();
                };
                _test.Show();
            }
            UpdateButtons();
        }

        private void ToggleFlasher()
        {
            if (_flasher != null) { _flasher.Close(); return; }
            var monitor = Target(out _);
            if (monitor == null) { LoadMonitors(); return; }
            var px = Flasher.Sizes[_size.SelectedIndex];
            var b = monitor.Bounds;
            using (new DpiScope())
            {
                _flasher = new FlasherForm(new Rectangle(b.X + (b.Width - px) / 2, b.Y + (b.Height - px) / 2, px, px));
                _flasher.FormClosed += (s, e) =>
                {
                    _flasher = null;
                    if (!IsDisposed && !Disposing) UpdateButtons();
                };
                _flasher.Show();
            }
            UpdateButtons();
        }

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if (m.Msg == 0x007E /* WM_DISPLAYCHANGE */ && IsHandleCreated && !_sample)
                BeginInvoke(new Action(() =>
                {
                    _test?.Close();
                    _flasher?.Close();
                    LoadMonitors();
                }));
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            _test?.Close();
            _flasher?.Close();
            base.OnFormClosing(e);
        }
    }
}
