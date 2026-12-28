using System.Collections.Generic;
using System.Drawing;

namespace DeadPixelTester.Core
{
    /// <summary>One display. Bounds are physical pixels in desktop coordinates.</summary>
    public sealed class MonitorEntry
    {
        public string DeviceName;
        public Rectangle Bounds;
        public int RefreshHz;
        public int ScalePercent;
        public bool Primary;

        public string Describe(int number)
        {
            var text = "Monitor " + number + ":  " + Bounds.Width + " × " + Bounds.Height;
            if (RefreshHz > 1) text += ",  " + RefreshHz + " Hz";
            if (ScalePercent > 0) text += ",  " + ScalePercent + "% scaling";
            if (Primary) text += "  (main)";
            return text;
        }
    }

    public static class MonitorLayout
    {
        /// <summary>Scales the desktop arrangement to fit inside an area, keeping proportions, centred.</summary>
        public static List<Rectangle> Fit(IList<Rectangle> bounds, Size area, int padding)
        {
            var result = new List<Rectangle>();
            if (bounds.Count == 0) return result;
            var all = bounds[0];
            foreach (var b in bounds) all = Rectangle.Union(all, b);
            var scale = System.Math.Min((area.Width - 2.0 * padding) / all.Width, (area.Height - 2.0 * padding) / all.Height);
            var ox = (area.Width - all.Width * scale) / 2;
            var oy = (area.Height - all.Height * scale) / 2;
            foreach (var b in bounds)
                result.Add(new Rectangle((int)(ox + (b.X - all.X) * scale), (int)(oy + (b.Y - all.Y) * scale),
                    (int)(b.Width * scale), (int)(b.Height * scale)));
            return result;
        }
    }

    public static class Samples
    {
        public static List<MonitorEntry> Monitors() => new List<MonitorEntry>
        {
            new MonitorEntry { DeviceName = "SAMPLE1", Bounds = new Rectangle(0, 0, 2560, 1440), RefreshHz = 144, ScalePercent = 125, Primary = true },
            new MonitorEntry { DeviceName = "SAMPLE2", Bounds = new Rectangle(2560, 180, 1920, 1080), RefreshHz = 60, ScalePercent = 100 },
        };
    }
}
