using System.Drawing;
using System.Drawing.Drawing2D;

namespace DeadPixelTester.Core
{
    public static class Painter
    {
        public const int CheckerCell = 8;

        public static void Paint(Graphics g, Size size, Pattern pattern)
        {
            var all = new Rectangle(Point.Empty, size);
            if (size.Width <= 0 || size.Height <= 0) return;
            if (pattern == Pattern.Gradient) { Gradients(g, size); return; }
            if (pattern == Pattern.Checkerboard) { Checker(g, all); return; }
            using (var brush = new SolidBrush(Patterns.SolidColor(pattern))) g.FillRectangle(brush, all);
        }

        /// <summary>Four bands from black to white, red, green and blue, to show banding.</summary>
        private static void Gradients(Graphics g, Size size)
        {
            Color[] ends = { Color.White, Color.Red, Color.Lime, Color.Blue };
            for (var i = 0; i < ends.Length; i++)
            {
                var top = size.Height * i / ends.Length;
                var band = new Rectangle(0, top, size.Width, size.Height * (i + 1) / ends.Length - top);
                if (band.Height <= 0) continue;
                using (var brush = new LinearGradientBrush(new Rectangle(0, top, size.Width, band.Height), Color.Black, ends[i], LinearGradientMode.Horizontal))
                {
                    brush.WrapMode = WrapMode.TileFlipX; // avoids a stray pixel column at the edges
                    g.FillRectangle(brush, band);
                }
            }
        }

        private static void Checker(Graphics g, Rectangle area)
        {
            using (var tile = new Bitmap(CheckerCell * 2, CheckerCell * 2))
            {
                using (var t = Graphics.FromImage(tile))
                {
                    t.Clear(Color.Black);
                    t.FillRectangle(Brushes.White, 0, 0, CheckerCell, CheckerCell);
                    t.FillRectangle(Brushes.White, CheckerCell, CheckerCell, CheckerCell, CheckerCell);
                }
                using (var brush = new TextureBrush(tile)) g.FillRectangle(brush, area);
            }
        }
    }
}
