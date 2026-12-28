using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using DeadPixelTester.Core;
using DeadPixelTester.Sys;
using DeadPixelTester.UI;

namespace DeadPixelTester.Tests
{
    internal static class Program
    {
        private static int _passed;
        private static readonly List<string> Failures = new List<string>();

        [STAThread]
        private static int Main(string[] args)
        {
            Run("Sequence: default screens in order", () =>
                Assert(string.Join(",", Patterns.Build(false, false)) == "Black,White,Red,Green,Blue,Grey"));
            Run("Sequence: optional screens are appended", () =>
            {
                Assert(Patterns.Build(true, false).Last() == Pattern.Gradient);
                Assert(Patterns.Build(false, true).Last() == Pattern.Checkerboard);
                Assert(Patterns.Build(true, true).Count == 8);
            });
            Run("Sequence: solid colours", () =>
            {
                Assert(Patterns.SolidColor(Pattern.Black).ToArgb() == Color.Black.ToArgb());
                Assert(Patterns.SolidColor(Pattern.White).ToArgb() == Color.White.ToArgb());
                Assert(Patterns.SolidColor(Pattern.Green) == Color.FromArgb(0, 255, 0));
                Assert(Patterns.SolidColor(Pattern.Grey) == Color.FromArgb(128, 128, 128));
                Assert(Patterns.Name(Pattern.Grey) == "Grey 50%");
            });
            Run("Navigation: next and previous wrap", () =>
            {
                var s = new TestSequence(Patterns.Build(false, false));
                s.Previous();
                Assert(s.Current == Pattern.Grey && s.Index == 5);
                s.Next();
                Assert(s.Current == Pattern.Black && s.Index == 0);
                s.Next();
                Assert(s.Current == Pattern.White);
            });
            Run("Navigation: viewed counts each screen once", () =>
            {
                var s = new TestSequence(Patterns.Build(false, false));
                Assert(s.Viewed == 1);
                s.Next(); s.Previous(); s.Next();
                Assert(s.Viewed == 2);
                for (var i = 0; i < 20; i++) s.Next();
                Assert(s.Viewed == s.Count);
            });
            Run("Navigation: empty list is rejected", () =>
            {
                try { new TestSequence(new List<Pattern>()); }
                catch (ArgumentException) { return; }
                Assert(false);
            });
            Run("Navigation: key mapping", () =>
            {
                Assert(Navigation.ForKey(Keys.Space) == NavAction.Next);
                Assert(Navigation.ForKey(Keys.Right) == NavAction.Next);
                Assert(Navigation.ForKey(Keys.Left) == NavAction.Previous);
                Assert(Navigation.ForKey(Keys.Escape) == NavAction.Exit);
                Assert(Navigation.ForKey(Keys.H) == NavAction.ShowHint);
                Assert(Navigation.ForKey(Keys.A) == NavAction.None);
            });
            Run("Hint: visible, fades, gone at 3 s", () =>
            {
                Assert(Hint.Alpha(0) == 1 && Hint.Alpha(Hint.FadeStartMs) == 1);
                Assert(Hint.Alpha(2700) > 0.4 && Hint.Alpha(2700) < 0.6);
                Assert(Hint.Alpha(3000) == 0 && Hint.Alpha(60000) == 0);
            });
            Run("Flasher: colours repeat and always change", () =>
            {
                for (var i = 0; i < 12; i++) Assert(Flasher.At(i) != Flasher.At(i + 1));
                Assert(Flasher.At(Flasher.Length) == Flasher.At(0));
                Flasher.At(int.MaxValue); Flasher.At(int.MinValue);
            });
            Run("Monitors: description", () =>
            {
                var m = Samples.Monitors();
                Assert(m[0].Describe(1) == "Monitor 1:  2560 × 1440,  144 Hz,  125% scaling  (main)");
                Assert(!m[1].Describe(2).Contains("main"));
            });
            Run("Monitors: layout fits, keeps order, handles negative positions", () =>
            {
                var area = new Size(500, 110);
                var boxes = MonitorLayout.Fit(new[] { new Rectangle(-1920, 0, 1920, 1080), new Rectangle(0, 0, 2560, 1440) }, area, 10);
                Assert(boxes.Count == 2 && boxes[0].Right <= boxes[1].Left + 1);
                Assert(boxes.All(b => new Rectangle(Point.Empty, area).Contains(b) && b.Width > 0));
                Assert(MonitorLayout.Fit(new Rectangle[0], area, 10).Count == 0);
            });
            Run("Painter: solid screens fill every corner", () =>
            {
                foreach (var p in Patterns.Build(false, false))
                    using (var b = Render(p, 64, 48))
                    {
                        var want = Patterns.SolidColor(p).ToArgb();
                        foreach (var pt in new[] { new Point(0, 0), new Point(63, 0), new Point(0, 47), new Point(63, 47), new Point(31, 23) })
                            Assert(b.GetPixel(pt.X, pt.Y).ToArgb() == want);
                    }
            });
            Run("Painter: checkerboard alternates", () =>
            {
                using (var b = Render(Pattern.Checkerboard, 64, 64))
                {
                    var c = Painter.CheckerCell;
                    Assert(b.GetPixel(0, 0).R == 255 && b.GetPixel(c, 0).R == 0 && b.GetPixel(0, c).R == 0 && b.GetPixel(c, c).R == 255);
                }
            });
            Run("Painter: gradient goes dark to bright in four bands", () =>
            {
                using (var b = Render(Pattern.Gradient, 256, 80))
                {
                    for (var band = 0; band < 4; band++)
                    {
                        var left = b.GetPixel(0, band * 20 + 10);
                        var right = b.GetPixel(255, band * 20 + 10);
                        Assert(Math.Max(left.R, Math.Max(left.G, left.B)) < 10);
                        Assert(Math.Max(right.R, Math.Max(right.G, right.B)) > 245);
                    }
                    Assert(b.GetPixel(255, 30).R > 245 && b.GetPixel(255, 30).G < 10);
                    Painter.Paint(Graphics.FromImage(b), new Size(0, 0), Pattern.Gradient);
                }
            });

            if (args.Contains("--live")) Live();

            foreach (var f in Failures) Console.WriteLine("FAIL " + f);
            Console.WriteLine(_passed + " passed, " + Failures.Count + " failed");
            return Failures.Count == 0 ? 0 : 1;
        }

        private static void Live()
        {
            Run("LIVE: monitors are listed with one main display", () =>
            {
                var m = Monitors.Read();
                Assert(m.Count > 0 && m.Count(x => x.Primary) == 1);
                foreach (var x in m) { Assert(x.Bounds.Width >= 640 && x.Bounds.Height >= 480); Console.WriteLine("  " + x.Describe(m.IndexOf(x) + 1)); }
            });
            Run("LIVE: a hidden test window can be placed exactly on every monitor", () =>
            {
                foreach (var m in Monitors.Read())
                    using (new DpiScope())
                    using (var f = new TestForm(m, new TestSequence(Patterns.Build(false, false)), 0))
                    {
                        Monitors.Place(f.Handle, m.Bounds); // never shown
                        Assert(GetWindowRect(f.Handle, out var r));
                        Assert(!f.Visible && Rectangle.FromLTRB(r.Left, r.Top, r.Right, r.Bottom) == m.Bounds);
                    }
            });
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT { public int Left, Top, Right, Bottom; }

        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(IntPtr hwnd, out RECT r);

        private static Bitmap Render(Pattern p, int w, int h)
        {
            var b = new Bitmap(w, h);
            using (var g = Graphics.FromImage(b)) Painter.Paint(g, b.Size, p);
            return b;
        }

        private static void Run(string name, Action test)
        {
            try { test(); _passed++; }
            catch (Exception ex) { Failures.Add(name + ": " + ex.Message); }
        }

        private static void Assert(bool condition)
        {
            if (!condition) throw new Exception("assertion failed");
        }
    }
}
