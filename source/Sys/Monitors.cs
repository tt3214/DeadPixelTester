using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using DeadPixelTester.Core;

namespace DeadPixelTester.Sys
{
    /// <summary>
    /// Makes the current thread per-monitor DPI aware for a short while, so monitor sizes are read and test
    /// windows are created in real pixels of each monitor, without Windows stretching them.
    /// </summary>
    public sealed class DpiScope : IDisposable
    {
        private readonly IntPtr _old;

        public DpiScope()
        {
            try
            {
                _old = SetThreadDpiAwarenessContext(new IntPtr(-4)); // per monitor v2
                if (_old == IntPtr.Zero) _old = SetThreadDpiAwarenessContext(new IntPtr(-3)); // per monitor
            }
            catch (EntryPointNotFoundException) { }
        }

        public void Dispose()
        {
            if (_old != IntPtr.Zero) SetThreadDpiAwarenessContext(_old);
        }

        [DllImport("user32.dll")]
        private static extern IntPtr SetThreadDpiAwarenessContext(IntPtr context);
    }

    public static class Monitors
    {
        public static List<MonitorEntry> Read()
        {
            var list = new List<MonitorEntry>();
            using (new DpiScope())
            {
                EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, (IntPtr handle, IntPtr hdc, IntPtr rect, IntPtr data) =>
                {
                    var info = new MONITORINFOEX { cbSize = Marshal.SizeOf(typeof(MONITORINFOEX)) };
                    if (!GetMonitorInfo(handle, ref info)) return true;
                    var r = info.rcMonitor;
                    var entry = new MonitorEntry
                    {
                        DeviceName = info.szDevice,
                        Bounds = Rectangle.FromLTRB(r.Left, r.Top, r.Right, r.Bottom),
                        Primary = (info.dwFlags & 1) != 0,
                    };
                    var mode = new DEVMODE { dmSize = (short)Marshal.SizeOf(typeof(DEVMODE)) };
                    if (EnumDisplaySettings(info.szDevice, -1, ref mode)) entry.RefreshHz = mode.dmDisplayFrequency;
                    try
                    {
                        if (GetDpiForMonitor(handle, 0, out var dpiX, out _) == 0) entry.ScalePercent = (int)Math.Round(dpiX * 100 / 96.0);
                    }
                    catch (DllNotFoundException) { }
                    catch (EntryPointNotFoundException) { }
                    list.Add(entry);
                    return true;
                }, IntPtr.Zero);
            }
            // Main display first, then left to right.
            list.Sort((a, b) => a.Primary != b.Primary ? (a.Primary ? -1 : 1)
                : a.Bounds.X != b.Bounds.X ? a.Bounds.X.CompareTo(b.Bounds.X) : a.Bounds.Y.CompareTo(b.Bounds.Y));
            return list;
        }

        /// <summary>Puts a window exactly over the given physical rectangle, above the taskbar.</summary>
        public static void Place(IntPtr hwnd, Rectangle r) =>
            SetWindowPos(hwnd, new IntPtr(-1), r.X, r.Y, r.Width, r.Height, 0x0010 /* no activate */);

        private delegate bool MonitorEnumProc(IntPtr monitor, IntPtr hdc, IntPtr rect, IntPtr data);

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT { public int Left, Top, Right, Bottom; }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct MONITORINFOEX
        {
            public int cbSize;
            public RECT rcMonitor;
            public RECT rcWork;
            public int dwFlags;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string szDevice;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct DEVMODE
        {
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmDeviceName;
            public short dmSpecVersion, dmDriverVersion, dmSize, dmDriverExtra;
            public int dmFields, dmPositionX, dmPositionY, dmDisplayOrientation, dmDisplayFixedOutput;
            public short dmColor, dmDuplex, dmYResolution, dmTTOption, dmCollate;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmFormName;
            public short dmLogPixels;
            public int dmBitsPerPel, dmPelsWidth, dmPelsHeight, dmDisplayFlags, dmDisplayFrequency;
            public int dmICMMethod, dmICMIntent, dmMediaType, dmDitherType, dmReserved1, dmReserved2, dmPanningWidth, dmPanningHeight;
        }

        [DllImport("user32.dll")]
        private static extern bool EnumDisplayMonitors(IntPtr hdc, IntPtr clip, MonitorEnumProc proc, IntPtr data);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern bool GetMonitorInfo(IntPtr monitor, ref MONITORINFOEX info);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern bool EnumDisplaySettings(string device, int mode, ref DEVMODE devMode);

        [DllImport("shcore.dll")]
        private static extern int GetDpiForMonitor(IntPtr monitor, int type, out uint dpiX, out uint dpiY);

        [DllImport("user32.dll")]
        private static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int cx, int cy, uint flags);
    }
}
