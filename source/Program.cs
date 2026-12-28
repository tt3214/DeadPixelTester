using System;
using DeadPixelTester.UI;
using WUH.Shared;

namespace DeadPixelTester
{
    internal static class Program
    {
        [STAThread]
        private static void Main() => UtilityForm.RunApp("Dead Pixel Tester", () => new MainForm());
    }
}
