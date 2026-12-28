using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace DeadPixelTester.Core
{
    public enum Pattern { Black, White, Red, Green, Blue, Grey, Gradient, Checkerboard }

    public enum NavAction { None, Next, Previous, Exit, ShowHint }

    public static class Patterns
    {
        public static List<Pattern> Build(bool gradient, bool checkerboard)
        {
            var list = new List<Pattern> { Pattern.Black, Pattern.White, Pattern.Red, Pattern.Green, Pattern.Blue, Pattern.Grey };
            if (gradient) list.Add(Pattern.Gradient);
            if (checkerboard) list.Add(Pattern.Checkerboard);
            return list;
        }

        public static string Name(Pattern p)
        {
            switch (p)
            {
                case Pattern.Grey: return "Grey 50%";
                case Pattern.Gradient: return "Gradients";
                default: return p.ToString();
            }
        }

        public static Color SolidColor(Pattern p)
        {
            switch (p)
            {
                case Pattern.White: return Color.FromArgb(255, 255, 255);
                case Pattern.Red: return Color.FromArgb(255, 0, 0);
                case Pattern.Green: return Color.FromArgb(0, 255, 0);
                case Pattern.Blue: return Color.FromArgb(0, 0, 255);
                case Pattern.Grey: return Color.FromArgb(128, 128, 128);
                default: return Color.FromArgb(0, 0, 0);
            }
        }
    }

    public static class Navigation
    {
        public static NavAction ForKey(Keys key)
        {
            switch (key)
            {
                case Keys.Space:
                case Keys.Right: return NavAction.Next;
                case Keys.Left: return NavAction.Previous;
                case Keys.Escape: return NavAction.Exit;
                case Keys.H: return NavAction.ShowHint;
                default: return NavAction.None;
            }
        }
    }

    /// <summary>The screens of one test run. Next and Previous wrap around.</summary>
    public sealed class TestSequence
    {
        private readonly List<Pattern> _items;
        private readonly HashSet<int> _viewed = new HashSet<int> { 0 };

        public TestSequence(List<Pattern> items)
        {
            if (items == null || items.Count == 0) throw new ArgumentException("At least one pattern is needed.");
            _items = items;
        }

        public int Index { get; private set; }
        public int Count => _items.Count;
        public int Viewed => _viewed.Count;
        public Pattern Current => _items[Index];

        public void Next() => Move(1);
        public void Previous() => Move(-1);

        private void Move(int by)
        {
            Index = (Index + by + Count) % Count;
            _viewed.Add(Index);
        }
    }

    /// <summary>The on-screen hint: fully visible, then fades so nothing covers the screen after 3 s.</summary>
    public static class Hint
    {
        public const int FadeStartMs = 2400;
        public const int GoneMs = 3000;

        public static double Alpha(long elapsedMs)
        {
            if (elapsedMs <= FadeStartMs) return 1;
            if (elapsedMs >= GoneMs) return 0;
            return (GoneMs - elapsedMs) / (double)(GoneMs - FadeStartMs);
        }
    }

    /// <summary>Colours of the stuck-pixel flasher, in order.</summary>
    public static class Flasher
    {
        public const int IntervalMs = 30;
        public static readonly int[] Sizes = { 40, 80, 160 };
        private static readonly Color[] Colors =
        {
            Color.FromArgb(255, 0, 0), Color.FromArgb(0, 255, 0), Color.FromArgb(0, 0, 255),
            Color.FromArgb(255, 255, 255), Color.FromArgb(0, 0, 0),
        };

        public static int Length => Colors.Length;
        public static Color At(int step) => Colors[(int)((uint)step % Colors.Length)];
    }
}
