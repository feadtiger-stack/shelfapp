using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace VibeFall
{
    [DataContract]
    public class AppSettings
    {
        [DataMember] public bool Enabled { get; set; }
        [DataMember] public string ParticleType { get; set; }
        [DataMember] public string PlacementMode { get; set; }
        [DataMember] public bool AllMonitors { get; set; }
        [DataMember] public int MinSize { get; set; }
        [DataMember] public int MaxSize { get; set; }
        [DataMember] public int Count { get; set; }
        [DataMember] public double Speed { get; set; }
        [DataMember] public double Wind { get; set; }
        [DataMember] public double Opacity { get; set; }
        [DataMember] public int FpsLimit { get; set; }
        [DataMember] public bool BatterySaverFps { get; set; }
        [DataMember] public bool PauseFullscreen { get; set; }
        [DataMember] public bool MouseInteract { get; set; }
        [DataMember] public bool AccumulatePiles { get; set; }
        [DataMember] public string CustomImagePath { get; set; }

        public AppSettings()
        {
            Enabled = true;
            ParticleType = "snow";
            PlacementMode = "wallpaper";
            AllMonitors = true;
            MinSize = 18;
            MaxSize = 38;
            Count = 70;
            Speed = 1.0;
            Wind = 0.22;
            Opacity = 0.88;
            FpsLimit = 60;
            BatterySaverFps = true;
            PauseFullscreen = true;
            MouseInteract = true;
            AccumulatePiles = true;
            CustomImagePath = "";
        }

        private static string GetSettingsPath()
        {
            return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "settings.json");
        }

        public void Save()
        {
            try
            {
                DataContractJsonSerializer ser = new DataContractJsonSerializer(typeof(AppSettings));
                using (MemoryStream ms = new MemoryStream())
                {
                    ser.WriteObject(ms, this);
                    File.WriteAllText(GetSettingsPath(), Encoding.UTF8.GetString(ms.ToArray()), Encoding.UTF8);
                }
            }
            catch { }
        }

        public static AppSettings Load()
        {
            try
            {
                string path = GetSettingsPath();
                if (!File.Exists(path))
                    return new AppSettings();
                byte[] bytes = File.ReadAllBytes(path);
                DataContractJsonSerializer ser = new DataContractJsonSerializer(typeof(AppSettings));
                using (MemoryStream ms = new MemoryStream(bytes))
                {
                    AppSettings loaded = ser.ReadObject(ms) as AppSettings;
                    if (loaded == null) return new AppSettings();
                    if (string.IsNullOrEmpty(loaded.ParticleType)) loaded.ParticleType = "snow";
                    if (string.IsNullOrEmpty(loaded.PlacementMode)) loaded.PlacementMode = "wallpaper";
                    if (loaded.FpsLimit < 15) loaded.FpsLimit = 60;
                    if (loaded.Count < 5) loaded.Count = 70;
                    if (loaded.MinSize < 4) loaded.MinSize = 14;
                    if (loaded.MaxSize < loaded.MinSize) loaded.MaxSize = Math.Max(loaded.MinSize, 30);
                    if (loaded.Opacity <= 0.05) loaded.Opacity = 0.88;
                    if (loaded.Speed <= 0.05) loaded.Speed = 1.0;
                    return loaded;
                }
            }
            catch
            {
                return new AppSettings();
            }
        }
    }

    public struct WinRect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
        public int Width { get { return Right - Left; } }
        public int Height { get { return Bottom - Top; } }
    }

    public static class Win32
    {
        public const int GWL_EXSTYLE = -20;

        public const long WS_EX_LAYERED = 0x00080000L;
        public const long WS_EX_TRANSPARENT = 0x00000020L;
        public const long WS_EX_TOOLWINDOW = 0x00000080L;
        public const long WS_EX_TOPMOST = 0x00000008L;
        public const long WS_EX_NOACTIVATE = 0x08000000L;

        public static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        public static readonly IntPtr HWND_NOTOPMOST = new IntPtr(-2);
        public static readonly IntPtr HWND_BOTTOM = new IntPtr(1);

        public const uint SWP_NOSIZE = 0x0001;
        public const uint SWP_NOMOVE = 0x0002;
        public const uint SWP_NOZORDER = 0x0004;
        public const uint SWP_NOACTIVATE = 0x0010;
        public const uint SWP_FRAMECHANGED = 0x0020;

        public const int DWMWA_EXTENDED_FRAME_BOUNDS = 9;
        public const int DWMWA_CLOAKED = 14;
        public const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
        public const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
        public const int DWMWCP_ROUND = 2;

        public const int QUNS_RUNNING_D3D_FULL_SCREEN = 3;
        public const int QUNS_PRESENTATION_MODE = 4;

        public const byte AC_SRC_OVER = 0x00;
        public const byte AC_SRC_ALPHA = 0x01;
        public const int ULW_ALPHA = 0x02;

        private static readonly IntPtr DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2 = new IntPtr(-4);

        public delegate bool EnumWindowsProc(IntPtr hwnd, IntPtr lParam);

        [StructLayout(LayoutKind.Sequential)]
        public struct POINT
        {
            public int X;
            public int Y;
            public POINT(int x, int y) { X = x; Y = y; }
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct SIZE
        {
            public int cx;
            public int cy;
            public SIZE(int w, int h) { cx = w; cy = h; }
        }

        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        public struct BLENDFUNCTION
        {
            public byte BlendOp;
            public byte BlendFlags;
            public byte SourceConstantAlpha;
            public byte AlphaFormat;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct SYSTEM_POWER_STATUS
        {
            public byte ACLineStatus;
            public byte BatteryFlag;
            public byte BatteryLifePercent;
            public byte SystemStatusFlag; // 1 = Windows Battery/Energy Saver active
            public uint BatteryLifeTime;
            public uint BatteryFullLifeTime;
        }

        [DllImport("user32.dll")]
        private static extern bool SetProcessDpiAwarenessContext(IntPtr dpiFlag);

        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        [DllImport("user32.dll")]
        public static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

        [DllImport("user32.dll")]
        public static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool IsIconic(IntPtr hWnd);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

        [DllImport("user32.dll", EntryPoint = "GetWindowLongPtr")]
        private static extern IntPtr GetWindowLongPtr64(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll", EntryPoint = "SetWindowLongPtr")]
        private static extern IntPtr SetWindowLongPtr64(IntPtr hWnd, int nIndex, IntPtr dwNewLong);

        [DllImport("user32.dll", EntryPoint = "GetWindowLong")]
        private static extern int GetWindowLong32(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll", EntryPoint = "SetWindowLong")]
        private static extern int SetWindowLong32(IntPtr hWnd, int nIndex, int dwNewLong);

        [DllImport("user32.dll")]
        public static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern int GetWindowTextLength(IntPtr hWnd);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern IntPtr FindWindowEx(IntPtr hwndParent, IntPtr hwndChildAfter, string lpszClass, string lpszWindow);

        [DllImport("user32.dll")]
        public static extern bool GetWindowRect(IntPtr hWnd, out WinRect lpRect);

        [DllImport("user32.dll")]
        public static extern bool GetCursorPos(out POINT lpPoint);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool UpdateLayeredWindow(IntPtr hwnd, IntPtr hdcDst, ref POINT pptDst, ref SIZE psize, IntPtr hdcSrc, ref POINT pptSrc, int crKey, ref BLENDFUNCTION pblend, int dwFlags);

        [DllImport("user32.dll")]
        public static extern IntPtr GetDC(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

        [DllImport("gdi32.dll")]
        public static extern IntPtr CreateCompatibleDC(IntPtr hDC);

        [DllImport("gdi32.dll")]
        public static extern bool DeleteDC(IntPtr hdc);

        [DllImport("gdi32.dll")]
        public static extern IntPtr SelectObject(IntPtr hDC, IntPtr hObject);

        [DllImport("gdi32.dll")]
        public static extern bool DeleteObject(IntPtr hObject);

        [DllImport("dwmapi.dll")]
        private static extern int DwmGetWindowAttribute(IntPtr hwnd, int dwAttribute, out WinRect pvAttribute, int cbAttribute);

        [DllImport("dwmapi.dll", EntryPoint = "DwmGetWindowAttribute")]
        private static extern int DwmGetWindowAttributeInt(IntPtr hwnd, int dwAttribute, out int pvAttribute, int cbAttribute);

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int dwAttribute, ref int pvAttribute, int cbAttribute);

        [DllImport("kernel32.dll")]
        private static extern bool GetSystemPowerStatus(out SYSTEM_POWER_STATUS lpSystemPowerStatus);

        [DllImport("shell32.dll")]
        private static extern int SHQueryUserNotificationState(out int pquns);

        public static void EnableWin11DpiAwareness()
        {
            try
            {
                if (!SetProcessDpiAwarenessContext(DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2))
                    SetProcessDPIAware();
            }
            catch
            {
                try { SetProcessDPIAware(); } catch { }
            }
        }

        public static void ApplyWin11DarkWindow(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero) return;
            try
            {
                int dark = 1;
                if (DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE, ref dark, sizeof(int)) != 0)
                    DwmSetWindowAttribute(hwnd, 19, ref dark, sizeof(int)); // Windows 10 1903/1909 fallback
            }
            catch { }
            try
            {
                int corner = DWMWCP_ROUND;
                DwmSetWindowAttribute(hwnd, DWMWA_WINDOW_CORNER_PREFERENCE, ref corner, sizeof(int)); // Windows 11 rounded corners
            }
            catch { }
        }

        private static long GetWindowLongPtr(IntPtr hWnd, int nIndex)
        {
            if (IntPtr.Size == 8)
                return GetWindowLongPtr64(hWnd, nIndex).ToInt64();
            return GetWindowLong32(hWnd, nIndex);
        }

        private static void SetWindowLongPtr(IntPtr hWnd, int nIndex, long value)
        {
            if (IntPtr.Size == 8)
                SetWindowLongPtr64(hWnd, nIndex, new IntPtr(value));
            else
                SetWindowLong32(hWnd, nIndex, (int)value);
        }

        public static bool IsLowPowerMode(out bool onBattery, out bool energySaver)
        {
            onBattery = false;
            energySaver = false;
            SYSTEM_POWER_STATUS status;
            if (GetSystemPowerStatus(out status))
            {
                onBattery = (status.ACLineStatus == 0);
                energySaver = (status.SystemStatusFlag == 1);
            }
            return onBattery || energySaver;
        }

        private static bool IsSystemShellWindow(string cls)
        {
            return cls == "Progman" || cls == "WorkerW" || cls == "Shell_TrayWnd" ||
                   cls == "Shell_SecondaryTrayWnd" || cls == "EdgeUiInputTopWndClass" ||
                   cls == "Shell_InputSwitchTopLevelWindow" || cls == "TaskListThumbnailWnd" ||
                   cls == "Windows.UI.Core.CoreWindow" || cls == "XamlExplorerHostIslandWindow" ||
                   cls == "TopLevelWindowForOverflowXamlIsland" || cls == "NotifyIconOverflowWindow";
        }

        private static bool IsDesktopOrTaskbar(IntPtr hwnd)
        {
            StringBuilder sb = new StringBuilder(128);
            GetClassName(hwnd, sb, sb.Capacity);
            return IsSystemShellWindow(sb.ToString());
        }

        public static List<Rectangle> GetVisibleOpenWindowRects(IntPtr overlayHwnd, Rectangle screenBounds)
        {
            List<Rectangle> list = new List<Rectangle>(16);
            Rectangle localScreen = new Rectangle(0, 0, screenBounds.Width, screenBounds.Height);
            StringBuilder clsSb = new StringBuilder(128);
            StringBuilder titleSb = new StringBuilder(256);

            EnumWindows(delegate(IntPtr hwnd, IntPtr lParam)
            {
                if (hwnd == overlayHwnd)
                    return true;

                clsSb.Length = 0;
                GetClassName(hwnd, clsSb, clsSb.Capacity);
                string cls = clsSb.ToString();

                // Stop once we reach the Desktop layer (works on Win11 22H2, 23H2 & 24H2)
                if (cls == "Progman" || FindWindowEx(hwnd, IntPtr.Zero, "SHELLDLL_DefView", null) != IntPtr.Zero)
                    return false;

                if (!IsWindowVisible(hwnd) || IsIconic(hwnd))
                    return true;

                if (IsSystemShellWindow(cls))
                    return true;

                try
                {
                    int cloaked = 0;
                    if (DwmGetWindowAttributeInt(hwnd, DWMWA_CLOAKED, out cloaked, 4) == 0 && cloaked != 0)
                        return true;
                }
                catch { }

                long ex = GetWindowLongPtr(hwnd, GWL_EXSTYLE);
                if ((ex & WS_EX_TRANSPARENT) != 0 || (ex & WS_EX_NOACTIVATE) != 0 || (ex & WS_EX_TOOLWINDOW) != 0)
                    return true;

                int titleLen = GetWindowTextLength(hwnd);
                if (titleLen <= 0)
                    return true;

                titleSb.Length = 0;
                GetWindowText(hwnd, titleSb, titleSb.Capacity);
                string title = titleSb.ToString();
                if (title == "NVIDIA GeForce Overlay" || title == "Program Manager" ||
                    title == "Windows Input Experience" || title == "Microsoft Text Input Application" ||
                    title == "AMD Software: Adrenalin Edition Overlay" || title == "Xbox Game Bar")
                    return true;

                WinRect r = default(WinRect);
                bool gotRect = false;
                try
                {
                    gotRect = (DwmGetWindowAttribute(hwnd, DWMWA_EXTENDED_FRAME_BOUNDS, out r, Marshal.SizeOf(typeof(WinRect))) == 0);
                }
                catch { }
                if (!gotRect && !GetWindowRect(hwnd, out r))
                    return true;

                if (r.Width < 50 || r.Height < 50)
                    return true;

                Rectangle rect = new Rectangle(r.Left - screenBounds.Left, r.Top - screenBounds.Top, r.Width, r.Height);
                if (rect.IntersectsWith(localScreen))
                    list.Add(rect);

                return true;
            }, IntPtr.Zero);
            return list;
        }

        public static bool IsFullscreenAppActive(IntPtr overlayHwnd, IntPtr panelHwnd)
        {
            try
            {
                int state;
                if (SHQueryUserNotificationState(out state) == 0 &&
                    (state == QUNS_RUNNING_D3D_FULL_SCREEN || state == QUNS_PRESENTATION_MODE))
                    return true;
            }
            catch { }

            IntPtr fg = GetForegroundWindow();
            if (fg == IntPtr.Zero || fg == overlayHwnd || fg == panelHwnd || IsDesktopOrTaskbar(fg))
                return false;

            WinRect rect;
            if (!GetWindowRect(fg, out rect))
                return false;

            // Multi-monitor safe fullscreen check against the monitor hosting the foreground window
            Rectangle mon = Screen.FromHandle(fg).Bounds;
            return rect.Left <= mon.Left && rect.Top <= mon.Top &&
                   rect.Right >= mon.Right && rect.Bottom >= mon.Bottom;
        }

        public static bool TryGetForegroundWindowRect(IntPtr overlayHwnd, IntPtr panelHwnd, out WinRect rect)
        {
            rect = default(WinRect);
            IntPtr fg = GetForegroundWindow();
            if (fg == IntPtr.Zero || fg == overlayHwnd || fg == panelHwnd || IsDesktopOrTaskbar(fg))
                return false;

            int hr = DwmGetWindowAttribute(fg, DWMWA_EXTENDED_FRAME_BOUNDS, out rect, Marshal.SizeOf(typeof(WinRect)));
            if (hr != 0 && !GetWindowRect(fg, out rect))
                return false;

            return rect.Width >= 100 && rect.Height >= 80;
        }

        public static void SetOverlayZOrder(IntPtr hwnd, Rectangle bounds)
        {
            if (hwnd == IntPtr.Zero) return;

            long ex = GetWindowLongPtr(hwnd, GWL_EXSTYLE);
            ex |= WS_EX_LAYERED | WS_EX_TRANSPARENT | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE | WS_EX_TOPMOST;
            SetWindowLongPtr(hwnd, GWL_EXSTYLE, ex);

            SetWindowPos(hwnd, HWND_TOPMOST, bounds.Left, bounds.Top, bounds.Width, bounds.Height,
                SWP_NOACTIVATE | SWP_FRAMECHANGED);
        }

        private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string AppRegName = "VibeFall";

        public static bool GetAutostart()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKeyPath, false))
                    return key != null && key.GetValue(AppRegName) != null;
            }
            catch { return false; }
        }

        public static void SetAutostart(bool enabled)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKeyPath, true))
                {
                    if (key == null) return;
                    if (enabled)
                    {
                        string exe = Process.GetCurrentProcess().MainModule.FileName;
                        key.SetValue(AppRegName, "\"" + exe + "\" --minimized");
                    }
                    else
                    {
                        key.DeleteValue(AppRegName, false);
                    }
                }
            }
            catch { }
        }
    }

    public class Particle
    {
        public double X, Y, Vx, Vy, Size, Angle, Spin, Phase, SwayAmp, SwayFreq, Alpha, Depth;
        public int Variant;
    }

    public class ParticleEngine
    {
        private readonly Random _rng = new Random();
        public readonly List<Particle> Particles = new List<Particle>();
        public double Width;
        public double Height;
        public double ElapsedTime;
        public float[] GroundPiles = new float[96];
        public float[] IconPiles = new float[24];
        public Rectangle[] IconZones = new Rectangle[24];

        public void InitIconZones()
        {
            int idx = 0;
            for (int col = 0; col < 3; col++)
            {
                for (int row = 0; row < 8; row++)
                {
                    if (idx < IconZones.Length)
                    {
                        IconZones[idx] = new Rectangle(18 + col * 98, 22 + row * 106, 76, 86);
                        idx++;
                    }
                }
            }
        }

        public void ClearPiles()
        {
            Array.Clear(GroundPiles, 0, GroundPiles.Length);
            Array.Clear(IconPiles, 0, IconPiles.Length);
        }

        public void UpdatePiles(double mouseX, double mouseY, bool mouseValid, double dt)
        {
            string ptype = Settings.ParticleType;
            bool canPile = Settings.AccumulatePiles && (ptype == "snow" || ptype == "leaves" || ptype == "sakura");
            if (!canPile)
            {
                for (int i = 0; i < GroundPiles.Length; i++) GroundPiles[i] *= 0.90f;
                for (int i = 0; i < IconPiles.Length; i++) IconPiles[i] *= 0.90f;
                return;
            }
            if (IconZones[0].Width == 0) InitIconZones();

            double groundY = Math.Max(120, Height - 52);
            double binW = Math.Max(1.0, Width / GroundPiles.Length);
            for (int i = 0; i < Particles.Count; i++)
            {
                Particle pt = Particles[i];
                if (pt.Y >= groundY - 8 && pt.Y <= groundY + 14)
                {
                    int b = (int)(pt.X / binW);
                    if (b >= 0 && b < GroundPiles.Length)
                    {
                        GroundPiles[b] = Math.Min(34f, GroundPiles[b] + 0.14f);
                        if (b > 0) GroundPiles[b - 1] = Math.Min(34f, GroundPiles[b - 1] + 0.05f);
                        if (b + 1 < GroundPiles.Length) GroundPiles[b + 1] = Math.Min(34f, GroundPiles[b + 1] + 0.05f);
                    }
                }
                for (int z = 0; z < IconZones.Length; z++)
                {
                    Rectangle r = IconZones[z];
                    if (pt.X >= r.Left && pt.X <= r.Right && pt.Y >= r.Top - 6 && pt.Y <= r.Top + 12)
                    {
                        IconPiles[z] = Math.Min(22f, IconPiles[z] + 0.12f);
                    }
                }
            }

            if (mouseValid && Settings.MouseInteract)
            {
                if (mouseY >= groundY - 75)
                {
                    int centerB = (int)(mouseX / binW);
                    for (int b = Math.Max(0, centerB - 4); b <= Math.Min(GroundPiles.Length - 1, centerB + 4); b++)
                    {
                        if (GroundPiles[b] > 0.5f)
                            GroundPiles[b] = Math.Max(0f, GroundPiles[b] - (float)(dt * 65.0));
                    }
                }
                for (int z = 0; z < IconZones.Length; z++)
                {
                    Rectangle r = IconZones[z];
                    if (mouseX >= r.Left - 36 && mouseX <= r.Right + 36 && mouseY >= r.Top - 36 && mouseY <= r.Bottom + 24)
                    {
                        if (IconPiles[z] > 0.4f)
                            IconPiles[z] = Math.Max(0f, IconPiles[z] - (float)(dt * 55.0));
                    }
                }
            }
        }
        public AppSettings Settings;
        private string _appliedType;

        public ParticleEngine(double width, double height, AppSettings settings)
        {
            Width = Math.Max(1, width);
            Height = Math.Max(1, height);
            Settings = settings;
            _appliedType = settings.ParticleType;
            Rebuild();
        }

        public void Resize(double width, double height)
        {
            Width = Math.Max(1, width);
            Height = Math.Max(1, height);
            for (int i = 0; i < Particles.Count; i++)
            {
                if (Particles[i].X > Width) Particles[i].X = Rand(0, Width);
                if (Particles[i].Y > Height) Particles[i].Y = Rand(0, Height);
            }
        }

        private double Rand(double min, double max)
        {
            return min + _rng.NextDouble() * (max - min);
        }

        public void ApplySettings(AppSettings settings)
        {
            bool typeChanged = (_appliedType != settings.ParticleType);
            Settings = settings;
            _appliedType = settings.ParticleType;
            if (typeChanged)
            {
                Rebuild();
                return;
            }

            int target = Math.Max(5, Math.Min(300, settings.Count));
            while (Particles.Count < target)
                Particles.Add(Spawn(true));
            if (Particles.Count > target)
                Particles.RemoveRange(target, Particles.Count - target);

            double lo = Math.Min(settings.MinSize, settings.MaxSize);
            double hi = Math.Max(settings.MinSize, settings.MaxSize);
            for (int i = 0; i < Particles.Count; i++)
            {
                Particle p = Particles[i];
                p.Size = lo + (hi - lo) * ((p.Depth - 0.4) / 0.6);
            }
        }

        public void Rebuild()
        {
            Particles.Clear();
            int target = Math.Max(5, Math.Min(300, Settings.Count));
            for (int i = 0; i < target; i++)
                Particles.Add(Spawn(true));
        }

        private Particle Spawn(bool randomY)
        {
            double depth = Rand(0.4, 1.0);
            double lo = Math.Min(Settings.MinSize, Settings.MaxSize);
            double hi = Math.Max(Settings.MinSize, Settings.MaxSize);
            double size = lo + (hi - lo) * ((depth - 0.4) / 0.6);
            double x = Rand(-40, Width + 40);
            double y, vy, swayAmp, swayFreq, spin;

            string t = Settings.ParticleType;
            if (t == "fireflies")
            {
                y = randomY ? Rand(0, Height) : Height + size;
                vy = -Rand(18, 48) * depth;
                swayAmp = Rand(25, 65);
                swayFreq = Rand(0.6, 1.4);
                spin = 0;
            }
            else if (t == "rain")
            {
                y = randomY ? Rand(-Height, Height) : -Rand(20, 120);
                vy = Rand(420, 680) * depth;
                swayAmp = 0;
                swayFreq = 0;
                spin = 0;
            }
            else if (t == "sakura")
            {
                y = randomY ? Rand(0, Height) : -size - Rand(0, 60);
                vy = Rand(45, 95) * depth;
                swayAmp = Rand(35, 85);
                swayFreq = Rand(1.0, 2.2);
                spin = Rand(-90, 90);
            }
            else if (t == "leaves")
            {
                y = randomY ? Rand(0, Height) : -size - Rand(0, 60);
                vy = Rand(55, 115) * depth;
                swayAmp = Rand(45, 100);
                swayFreq = Rand(0.8, 1.8);
                spin = Rand(-110, 110);
            }
            else if (t == "stars")
            {
                y = randomY ? Rand(0, Height) : -size - Rand(0, 60);
                vy = Rand(25, 65) * depth;
                swayAmp = Rand(10, 30);
                swayFreq = Rand(0.5, 1.2);
                spin = Rand(-50, 50);
            }
            else
            {
                y = randomY ? Rand(0, Height) : -size - Rand(0, 60);
                vy = Rand(38, 88) * depth;
                swayAmp = Rand(18, 52);
                swayFreq = Rand(0.7, 1.6);
                spin = Rand(-35, 35);
            }

            return new Particle
            {
                X = x, Y = y, Vx = 0, Vy = vy, Size = size,
                Angle = Rand(0, 360), Spin = spin,
                Phase = Rand(0, Math.PI * 2), SwayAmp = swayAmp, SwayFreq = swayFreq,
                Alpha = Rand(0.55, 1.0) * depth, Variant = _rng.Next(0, 4), Depth = depth
            };
        }

        public void Step(double dt, bool hasMouse, double mx, double my)
        {
            if (dt > 0.05) dt = 0.05;
            ElapsedTime += dt;
            UpdatePiles(mx, my, hasMouse, dt);

            double speed = Settings.Speed;
            double windPx = Settings.Wind * 95.0;
            bool interact = Settings.MouseInteract && hasMouse;
            const double repelR = 115.0;
            const double repelR2 = repelR * repelR;
            double damp = Math.Max(0.0, 1.0 - 4.0 * dt);
            double horizScale = Math.Max(0.35, speed);

            for (int i = 0; i < Particles.Count; i++)
            {
                Particle p = Particles[i];
                double sway = Math.Sin(ElapsedTime * p.SwayFreq + p.Phase) * p.SwayAmp;
                p.X += (windPx * p.Depth + sway + p.Vx) * dt * horizScale;
                p.Y += p.Vy * dt * speed;
                p.Angle = (p.Angle + p.Spin * dt * speed) % 360.0;

                if (interact)
                {
                    double dx = p.X - mx;
                    double dy = p.Y - my;
                    double d2 = dx * dx + dy * dy;
                    if (d2 > 1.0 && d2 < repelR2)
                    {
                        double d = Math.Sqrt(d2);
                        double force = (1.0 - d / repelR) * 260.0;
                        p.Vx += (dx / d) * force * dt;
                    }
                }

                p.Vx *= damp;

                double margin = p.Size + 40;
                if (p.X < -margin) p.X = Width + margin * 0.5;
                else if (p.X > Width + margin) p.X = -margin * 0.5;

                if (Settings.ParticleType == "fireflies")
                {
                    if (p.Y < -margin) { p.Y = Height + p.Size; p.X = Rand(0, Width); }
                }
                else
                {
                    if (p.Y > Height + margin) { p.Y = -p.Size - Rand(0, 40); p.X = Rand(-20, Width + 20); p.Vx = 0; }
                }
            }
        }
    }

    public static class SpriteCache
    {
        private const int S = 96;

        public static Dictionary<string, Bitmap[]> BuildAll()
        {
            Dictionary<string, Bitmap[]> dict = new Dictionary<string, Bitmap[]>();
            dict.Add("snow", new Bitmap[] { MakeSnow(0), MakeSnow(1), MakeSnow(2), MakeSnow(3) });
            dict.Add("sakura", new Bitmap[] { MakeSakura(0), MakeSakura(1), MakeSakura(2), MakeSakura(3) });
            dict.Add("leaves", new Bitmap[] { MakeLeaf(0), MakeLeaf(1), MakeLeaf(2), MakeLeaf(3) });
            dict.Add("fireflies", new Bitmap[] { MakeFirefly(0), MakeFirefly(1), MakeFirefly(2), MakeFirefly(3) });
            dict.Add("stars", new Bitmap[] { MakeStar(0), MakeStar(1), MakeStar(2), MakeStar(3) });
            return dict;
        }

        public static Bitmap LoadCustom(string path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return null;
            try
            {
                using (Image src = Image.FromFile(path))
                {
                    Bitmap bmp = new Bitmap(S, S, PixelFormat.Format32bppPArgb);
                    using (Graphics g = Graphics.FromImage(bmp))
                    {
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.SmoothingMode = SmoothingMode.AntiAlias;
                        g.DrawImage(src, 0, 0, S, S);
                    }
                    return bmp;
                }
            }
            catch { return null; }
        }

        private static Bitmap MakeSnow(int variant)
        {
            Bitmap bmp = new Bitmap(S, S, PixelFormat.Format32bppPArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                float c = S / 2f;
                float r = S * 0.42f;
                if (variant == 3)
                {
                    using (Pen pen = new Pen(Color.FromArgb(250, 235, 248, 255), S * 0.042f))
                    {
                        pen.StartCap = LineCap.Round;
                        pen.EndCap = LineCap.Round;
                        g.TranslateTransform(c, c);
                        PointF[] hex = new PointF[6];
                        for (int i = 0; i < 6; i++)
                        {
                            double a = i * Math.PI / 3.0;
                            hex[i] = new PointF((float)(Math.Cos(a) * r * 0.34f), (float)(Math.Sin(a) * r * 0.34f));
                        }
                        g.DrawPolygon(pen, hex);
                        for (int i = 0; i < 6; i++)
                        {
                            g.RotateTransform(60f);
                            g.DrawLine(pen, 0, -r * 0.34f, 0, -r);
                            float y1 = -r * 0.60f, b1 = r * 0.28f;
                            g.DrawLine(pen, 0, y1, -b1 * 0.72f, y1 - b1 * 0.65f);
                            g.DrawLine(pen, 0, y1, b1 * 0.72f, y1 - b1 * 0.65f);
                            float y2 = -r * 0.82f, b2 = r * 0.18f;
                            g.DrawLine(pen, 0, y2, -b2 * 0.70f, y2 - b2 * 0.65f);
                            g.DrawLine(pen, 0, y2, b2 * 0.70f, y2 - b2 * 0.65f);
                        }
                    }
                    return bmp;
                }

                Color col = (variant % 2 == 0) ? Color.FromArgb(245, 242, 249, 255) : Color.FromArgb(240, 215, 236, 255);
                using (Pen pen = new Pen(col, S * 0.045f))
                {
                    pen.StartCap = LineCap.Round;
                    pen.EndCap = LineCap.Round;
                    g.TranslateTransform(c, c);
                    for (int i = 0; i < 6; i++)
                    {
                        g.RotateTransform(60f);
                        g.DrawLine(pen, 0, 0, 0, -r);
                        float y1 = -r * 0.45f, b1 = r * 0.28f;
                        g.DrawLine(pen, 0, y1, -b1 * 0.7f, y1 - b1 * 0.7f);
                        g.DrawLine(pen, 0, y1, b1 * 0.7f, y1 - b1 * 0.7f);
                        float y2 = -r * 0.74f, b2 = r * 0.20f;
                        g.DrawLine(pen, 0, y2, -b2 * 0.7f, y2 - b2 * 0.7f);
                        g.DrawLine(pen, 0, y2, b2 * 0.7f, y2 - b2 * 0.7f);
                    }
                }
            }
            return bmp;
        }

        private static Bitmap MakeSakura(int variant)
        {
            Bitmap bmp = new Bitmap(S, S, PixelFormat.Format32bppPArgb);
            Color[] light = { Color.FromArgb(245, 255, 200, 220), Color.FromArgb(245, 255, 216, 230), Color.FromArgb(245, 255, 184, 210), Color.FromArgb(245, 255, 230, 240) };
            Color[] dark = { Color.FromArgb(240, 255, 148, 184), Color.FromArgb(240, 248, 165, 194), Color.FromArgb(240, 235, 128, 168), Color.FromArgb(235, 255, 175, 202) };
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (GraphicsPath gp = new GraphicsPath())
                {
                    gp.AddBezier(S * 0.50f, S * 0.88f, S * 0.14f, S * 0.68f, S * 0.16f, S * 0.24f, S * 0.42f, S * 0.14f);
                    gp.AddLine(S * 0.42f, S * 0.14f, S * 0.50f, S * 0.26f);
                    gp.AddLine(S * 0.50f, S * 0.26f, S * 0.58f, S * 0.14f);
                    gp.AddBezier(S * 0.58f, S * 0.14f, S * 0.84f, S * 0.24f, S * 0.86f, S * 0.68f, S * 0.50f, S * 0.88f);
                    gp.CloseFigure();
                    using (LinearGradientBrush br = new LinearGradientBrush(new PointF(0, 0), new PointF(S, S), light[variant % 4], dark[variant % 4]))
                        g.FillPath(br, gp);
                    using (Pen pen = new Pen(Color.FromArgb(150, 255, 242, 248), 1.5f))
                        g.DrawPath(pen, gp);
                }
            }
            return bmp;
        }

        private static Bitmap MakeLeaf(int variant)
        {
            Bitmap bmp = new Bitmap(S, S, PixelFormat.Format32bppPArgb);
            Color[] c1 = { Color.FromArgb(245, 238, 118, 42), Color.FromArgb(245, 246, 182, 46), Color.FromArgb(245, 214, 58, 48), Color.FromArgb(245, 188, 148, 42) };
            Color[] c2 = { Color.FromArgb(245, 186, 62, 22), Color.FromArgb(245, 204, 122, 20), Color.FromArgb(245, 148, 28, 28), Color.FromArgb(245, 126, 84, 24) };
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (GraphicsPath gp = new GraphicsPath())
                {
                    gp.AddBezier(S * 0.50f, S * 0.10f, S * 0.82f, S * 0.30f, S * 0.86f, S * 0.64f, S * 0.50f, S * 0.84f);
                    gp.AddBezier(S * 0.50f, S * 0.84f, S * 0.14f, S * 0.64f, S * 0.18f, S * 0.30f, S * 0.50f, S * 0.10f);
                    gp.CloseFigure();
                    using (LinearGradientBrush br = new LinearGradientBrush(new PointF(0, 0), new PointF(S, S), c1[variant % 4], c2[variant % 4]))
                        g.FillPath(br, gp);
                    using (Pen stem = new Pen(Color.FromArgb(210, 95, 48, 18), S * 0.032f))
                    {
                        stem.StartCap = LineCap.Round;
                        stem.EndCap = LineCap.Round;
                        g.DrawLine(stem, S * 0.50f, S * 0.22f, S * 0.50f, S * 0.94f);
                    }
                }
            }
            return bmp;
        }

        private static Bitmap MakeFirefly(int variant)
        {
            Bitmap bmp = new Bitmap(S, S, PixelFormat.Format32bppPArgb);
            Color[] core = { Color.FromArgb(255, 255, 248, 180), Color.FromArgb(255, 180, 255, 220), Color.FromArgb(255, 255, 225, 140), Color.FromArgb(255, 210, 240, 255) };
            Color[] halo = { Color.FromArgb(0, 255, 200, 60), Color.FromArgb(0, 60, 230, 170), Color.FromArgb(0, 255, 145, 45), Color.FromArgb(0, 80, 185, 255) };
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (GraphicsPath gp = new GraphicsPath())
                {
                    gp.AddEllipse(4, 4, S - 8, S - 8);
                    using (PathGradientBrush br = new PathGradientBrush(gp))
                    {
                        br.CenterColor = core[variant % 4];
                        br.SurroundColors = new Color[] { halo[variant % 4] };
                        g.FillPath(br, gp);
                    }
                }
            }
            return bmp;
        }

        private static Bitmap MakeStar(int variant)
        {
            Bitmap bmp = new Bitmap(S, S, PixelFormat.Format32bppPArgb);
            Color[] cols = { Color.FromArgb(245, 255, 244, 176), Color.FromArgb(245, 220, 238, 255), Color.FromArgb(240, 255, 214, 150), Color.FromArgb(245, 255, 255, 255) };
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                PointF[] pts = new PointF[10];
                float c = S / 2f, outer = S * 0.44f, inner = S * 0.18f;
                for (int i = 0; i < 10; i++)
                {
                    double ang = (i * 36 - 90) * Math.PI / 180.0;
                    float rad = (i % 2 == 0) ? outer : inner;
                    pts[i] = new PointF(c + (float)(Math.Cos(ang) * rad), c + (float)(Math.Sin(ang) * rad));
                }
                using (SolidBrush br = new SolidBrush(cols[variant % 4]))
                    g.FillPolygon(br, pts);
            }
            return bmp;
        }
    }

    public class OverlayForm : Form
    {
        private AppSettings _settings;
        private readonly Func<IntPtr> _panelHwndGetter;
        private readonly ParticleEngine _engine;
        private readonly Dictionary<string, Bitmap[]> _sprites;
        private Bitmap _customSprite;
        private Bitmap _frameBuffer;
        private Rectangle _screenBounds;
        private Rectangle? _clipRect;
        private List<Rectangle> _occludingWindows = new List<Rectangle>();

        private readonly ImageAttributes _sharedAttrs = new ImageAttributes();
        private readonly ColorMatrix _sharedMatrix = new ColorMatrix();
        private readonly Pen _rainPen = new Pen(Color.FromArgb(180, 185, 220, 255), 1.5f);

        private readonly System.Windows.Forms.Timer _renderTimer;
        private readonly System.Windows.Forms.Timer _monitorTimer;
        private readonly Stopwatch _clock = Stopwatch.StartNew();
        private double _lastStepSec;
        private bool _onBattery;
        private bool _energySaver;
        private bool _pausedFullscreen;
        private bool _sessionLocked;
        private bool _wasEmptyFrame;
        private int _effectiveFps;
        private string _appliedPlacement;
        private bool _appliedEnabled;
        private bool _appliedAllMonitors;
        private string _appliedCustomPath;

        public OverlayForm(AppSettings settings, Func<IntPtr> panelHwndGetter)
        {
            _settings = settings;
            _panelHwndGetter = panelHwndGetter;
            _screenBounds = GetTargetBounds(settings.AllMonitors);

            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            Bounds = _screenBounds;
            TopMost = true;

            _rainPen.StartCap = LineCap.Round;
            _rainPen.EndCap = LineCap.Round;

            _engine = new ParticleEngine(_screenBounds.Width, _screenBounds.Height, settings);
            _sprites = SpriteCache.BuildAll();
            _customSprite = SpriteCache.LoadCustom(settings.CustomImagePath);
            _frameBuffer = new Bitmap(Math.Max(1, _screenBounds.Width), Math.Max(1, _screenBounds.Height), PixelFormat.Format32bppPArgb);

            _renderTimer = new System.Windows.Forms.Timer();
            _renderTimer.Tick += OnFrameTick;

            _monitorTimer = new System.Windows.Forms.Timer();
            _monitorTimer.Interval = 250;
            _monitorTimer.Tick += OnSystemCheck;
            _monitorTimer.Start();

            SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;
            SystemEvents.SessionSwitch += OnSessionSwitch;
            SystemEvents.PowerModeChanged += OnPowerModeChanged;

            UpdateFpsInterval();
        }

        private static Rectangle GetTargetBounds(bool allMonitors)
        {
            return allMonitors ? SystemInformation.VirtualScreen : Screen.PrimaryScreen.Bounds;
        }

        private void OnDisplaySettingsChanged(object sender, EventArgs e)
        {
            if (IsDisposed) return;
            BeginInvoke((Action)delegate
            {
                RebuildSurfaceBounds();
                ShowWithPlacement();
            });
        }

        private void OnSessionSwitch(object sender, SessionSwitchEventArgs e)
        {
            if (e.Reason == SessionSwitchReason.SessionLock)
            {
                _sessionLocked = true;
                _renderTimer.Stop();
            }
            else if (e.Reason == SessionSwitchReason.SessionUnlock)
            {
                _sessionLocked = false;
                if (_settings.Enabled && !_pausedFullscreen)
                {
                    _lastStepSec = _clock.Elapsed.TotalSeconds;
                    _renderTimer.Start();
                }
            }
        }

        private void OnPowerModeChanged(object sender, PowerModeChangedEventArgs e)
        {
            if (e.Mode == PowerModes.Suspend)
            {
                _renderTimer.Stop();
            }
            else if (e.Mode == PowerModes.Resume)
            {
                if (_settings.Enabled && !_pausedFullscreen && !_sessionLocked)
                {
                    _lastStepSec = _clock.Elapsed.TotalSeconds;
                    _renderTimer.Start();
                }
            }
        }

        private void RebuildSurfaceBounds()
        {
            Rectangle target = GetTargetBounds(_settings.AllMonitors);
            if (target == _screenBounds && _frameBuffer != null) return;
            _screenBounds = target;
            Bounds = _screenBounds;
            if (_frameBuffer != null) _frameBuffer.Dispose();
            _frameBuffer = new Bitmap(Math.Max(1, _screenBounds.Width), Math.Max(1, _screenBounds.Height), PixelFormat.Format32bppPArgb);
            _engine.Resize(_screenBounds.Width, _screenBounds.Height);
            _wasEmptyFrame = false;
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= (int)(Win32.WS_EX_LAYERED | Win32.WS_EX_TRANSPARENT | Win32.WS_EX_TOOLWINDOW | Win32.WS_EX_NOACTIVATE);
                return cp;
            }
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        public void ShowWithPlacement()
        {
            _appliedPlacement = _settings.PlacementMode;
            _appliedEnabled = _settings.Enabled;
            _appliedAllMonitors = _settings.AllMonitors;
            _appliedCustomPath = _settings.CustomImagePath;
            RebuildSurfaceBounds();

            if (!_settings.Enabled)
            {
                _renderTimer.Stop();
                ClearOverlay();
                Hide();
                return;
            }

            TopMost = true;
            if (!Visible) Show();
            Win32.SetOverlayZOrder(Handle, _screenBounds);

            if (_settings.PlacementMode == "wallpaper")
            {
                _clipRect = null;
                _occludingWindows = Win32.GetVisibleOpenWindowRects(Handle, _screenBounds);
            }
            else if (_settings.PlacementMode == "active_window")
            {
                _occludingWindows.Clear();
                UpdateActiveWindowClip();
            }
            else
            {
                _clipRect = null;
                _occludingWindows.Clear();
            }

            _wasEmptyFrame = false;
            _lastStepSec = _clock.Elapsed.TotalSeconds;
            if (!_sessionLocked) _renderTimer.Start();
        }

        public void ApplySettings(AppSettings settings)
        {
            bool placementChanged = (settings.PlacementMode != _appliedPlacement);
            bool enabledChanged = (settings.Enabled != _appliedEnabled);
            bool monitorChanged = (settings.AllMonitors != _appliedAllMonitors);
            bool customChanged = (settings.CustomImagePath != _appliedCustomPath);

            _settings = settings;
            _appliedPlacement = settings.PlacementMode;
            _appliedEnabled = settings.Enabled;
            _appliedAllMonitors = settings.AllMonitors;
            _appliedCustomPath = settings.CustomImagePath;

            if (customChanged)
            {
                if (_customSprite != null) _customSprite.Dispose();
                _customSprite = SpriteCache.LoadCustom(settings.CustomImagePath);
            }

            _engine.ApplySettings(settings);
            UpdateFpsInterval();

            if (placementChanged || enabledChanged || monitorChanged)
                ShowWithPlacement();
        }

        private void UpdateFpsInterval()
        {
            int fps = _settings.FpsLimit;
            if ((_onBattery || _energySaver) && _settings.BatterySaverFps)
                fps = Math.Min(fps, 30);
            _effectiveFps = Math.Max(15, fps);
            _renderTimer.Interval = Math.Max(4, (int)Math.Round(1000.0 / _effectiveFps));
        }

        private void UpdateActiveWindowClip()
        {
            IntPtr panelHwnd = _panelHwndGetter != null ? _panelHwndGetter() : IntPtr.Zero;
            IntPtr fg = Win32.GetForegroundWindow();
            if (fg == panelHwnd && _clipRect.HasValue)
                return;

            WinRect r;
            if (!Win32.TryGetForegroundWindowRect(Handle, panelHwnd, out r))
            {
                _clipRect = null;
                return;
            }
            _clipRect = new Rectangle(r.Left - _screenBounds.Left, r.Top - _screenBounds.Top, r.Width, r.Height);
        }

        private void OnSystemCheck(object sender, EventArgs e)
        {
            if (!_settings.Enabled || _sessionLocked) return;

            bool batt, saver;
            Win32.IsLowPowerMode(out batt, out saver);
            if (batt != _onBattery || saver != _energySaver)
            {
                _onBattery = batt;
                _energySaver = saver;
                UpdateFpsInterval();
            }

            if (_settings.PlacementMode == "wallpaper")
            {
                _occludingWindows = Win32.GetVisibleOpenWindowRects(Handle, _screenBounds);
            }

            if (_settings.PauseFullscreen && _settings.PlacementMode != "wallpaper")
            {
                IntPtr panelHwnd = _panelHwndGetter != null ? _panelHwndGetter() : IntPtr.Zero;
                bool fs = Win32.IsFullscreenAppActive(Handle, panelHwnd);
                if (fs != _pausedFullscreen)
                {
                    _pausedFullscreen = fs;
                    if (fs)
                    {
                        _renderTimer.Stop();
                        ClearOverlay();
                    }
                    else
                    {
                        _lastStepSec = _clock.Elapsed.TotalSeconds;
                        _renderTimer.Start();
                    }
                }
            }
            else if (_pausedFullscreen)
            {
                _pausedFullscreen = false;
                _lastStepSec = _clock.Elapsed.TotalSeconds;
                _renderTimer.Start();
            }

            if (_settings.PlacementMode == "active_window")
                UpdateActiveWindowClip();
        }

        private void OnFrameTick(object sender, EventArgs e)
        {
            if (!_settings.Enabled || _pausedFullscreen || _sessionLocked) return;

            double now = _clock.Elapsed.TotalSeconds;
            double dt = now - _lastStepSec;
            _lastStepSec = now;

            bool hasMouse = false;
            double mx = 0, my = 0;
            if (_settings.MouseInteract)
            {
                Win32.POINT pt;
                if (Win32.GetCursorPos(out pt))
                {
                    hasMouse = true;
                    mx = pt.X - _screenBounds.Left;
                    my = pt.Y - _screenBounds.Top;
                }
            }

            _engine.Step(dt, hasMouse, mx, my);
            RenderFrame();
        }

        private void ClearOverlay()
        {
            using (Graphics g = Graphics.FromImage(_frameBuffer))
                g.Clear(Color.Transparent);
            PushLayeredBitmap(_frameBuffer);
            _wasEmptyFrame = true;
        }

        private void RenderFrame()
        {
            using (Graphics g = Graphics.FromImage(_frameBuffer))
            {
                g.Clear(Color.Transparent);
                g.InterpolationMode = InterpolationMode.Bilinear;
                g.CompositingQuality = CompositingQuality.HighSpeed;

                if (_settings.PlacementMode == "wallpaper")
                {
                    for (int i = 0; i < _occludingWindows.Count; i++)
                        g.ExcludeClip(_occludingWindows[i]);

                    if (g.IsClipEmpty)
                    {
                        // Avoid pushing redundant empty frames -> ~0% CPU when a maximized app covers desktop
                        if (!_wasEmptyFrame)
                        {
                            PushLayeredBitmap(_frameBuffer);
                            _wasEmptyFrame = true;
                        }
                        return;
                    }
                }
                else if (_settings.PlacementMode == "active_window")
                {
                    if (!_clipRect.HasValue)
                    {
                        if (!_wasEmptyFrame)
                        {
                            PushLayeredBitmap(_frameBuffer);
                            _wasEmptyFrame = true;
                        }
                        return;
                    }
                    g.SetClip(_clipRect.Value);
                }

                _wasEmptyFrame = false;
                string ptype = _settings.ParticleType;
                double baseOpacity = _settings.Opacity;

                if (ptype == "rain")
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    float windDx = (float)(_settings.Wind * 12.0);
                    for (int i = 0; i < _engine.Particles.Count; i++)
                    {
                        Particle pt = _engine.Particles[i];
                        int a = Math.Max(10, Math.Min(255, (int)(pt.Alpha * baseOpacity * 220)));
                        _rainPen.Color = Color.FromArgb(a, 185, 220, 255);
                        _rainPen.Width = Math.Max(1f, (float)(pt.Size * 0.08));
                        g.DrawLine(_rainPen, (float)pt.X, (float)pt.Y, (float)pt.X + windDx, (float)(pt.Y + pt.Size * 1.15));
                    }
                }
                else
                {
                    Bitmap[] arr = null;
                    _sprites.TryGetValue(ptype, out arr);
                    double nowT = _engine.ElapsedTime;

                    for (int i = 0; i < _engine.Particles.Count; i++)
                    {
                        Particle pt = _engine.Particles[i];
                        Bitmap sprite = (ptype == "custom" && _customSprite != null)
                            ? _customSprite
                            : (arr != null ? arr[pt.Variant % arr.Length] : _sprites["snow"][0]);

                        double alpha = pt.Alpha * baseOpacity;
                        if (ptype == "fireflies")
                            alpha *= 0.45 + 0.55 * (0.5 + 0.5 * Math.Sin(nowT * 3.0 + pt.Phase));

                        _sharedMatrix.Matrix33 = (float)Math.Max(0.05, Math.Min(1.0, alpha));
                        _sharedAttrs.SetColorMatrix(_sharedMatrix, ColorMatrixFlag.Default, ColorAdjustType.Bitmap);

                        GraphicsState st = g.Save();
                        g.TranslateTransform((float)pt.X, (float)pt.Y);
                        if (Math.Abs(pt.Angle) > 0.01)
                            g.RotateTransform((float)pt.Angle);
                        int sz = Math.Max(4, (int)pt.Size);
                        int half = sz / 2;
                        g.DrawImage(sprite, new Rectangle(-half, -half, sz, sz), 0, 0, sprite.Width, sprite.Height, GraphicsUnit.Pixel, _sharedAttrs);
                        g.Restore(st);
                    }
                }
                if (_settings.AccumulatePiles && (ptype == "snow" || ptype == "leaves" || ptype == "sakura"))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    Color topCol = ptype == "snow" ? Color.FromArgb(230, 244, 250, 255)
                                 : (ptype == "sakura" ? Color.FromArgb(225, 255, 185, 212) : Color.FromArgb(225, 232, 124, 42));
                    Color botCol = ptype == "snow" ? Color.FromArgb(195, 196, 224, 248)
                                 : (ptype == "sakura" ? Color.FromArgb(195, 235, 130, 170) : Color.FromArgb(195, 178, 66, 28));

                    using (SolidBrush brTop = new SolidBrush(topCol))
                    using (SolidBrush brBot = new SolidBrush(botCol))
                    {
                        for (int z = 0; z < _engine.IconZones.Length; z++)
                        {
                            float h = _engine.IconPiles[z];
                            if (h > 1.2f)
                            {
                                Rectangle r = _engine.IconZones[z];
                                g.FillEllipse(brBot, r.Left + 4, r.Top - h * 0.65f, r.Width - 8, h * 1.15f);
                                g.FillEllipse(brTop, r.Left + 8, r.Top - h * 0.85f, r.Width - 16, h * 0.95f);
                            }
                        }
                        float groundY = Math.Max(120, _frameBuffer.Height - 48);
                        float binW = (float)_frameBuffer.Width / _engine.GroundPiles.Length;
                        for (int b = 0; b < _engine.GroundPiles.Length; b++)
                        {
                            float h = _engine.GroundPiles[b];
                            if (h > 1.2f)
                            {
                                float bx = b * binW;
                                g.FillEllipse(brBot, bx - binW * 0.5f, groundY - h, binW * 2.0f, h * 1.45f);
                                g.FillEllipse(brTop, bx - binW * 0.3f, groundY - h * 1.05f, binW * 1.6f, h * 1.1f);
                            }
                        }
                    }
                }
            }

            PushLayeredBitmap(_frameBuffer);
        }

        private void PushLayeredBitmap(Bitmap bmp)
        {
            IntPtr screenDc = Win32.GetDC(IntPtr.Zero);
            IntPtr memDc = Win32.CreateCompatibleDC(screenDc);
            IntPtr hBitmap = IntPtr.Zero;
            IntPtr oldBitmap = IntPtr.Zero;
            try
            {
                hBitmap = bmp.GetHbitmap(Color.FromArgb(0));
                oldBitmap = Win32.SelectObject(memDc, hBitmap);

                Win32.POINT dstPt = new Win32.POINT(_screenBounds.Left, _screenBounds.Top);
                Win32.SIZE size = new Win32.SIZE(bmp.Width, bmp.Height);
                Win32.POINT srcPt = new Win32.POINT(0, 0);
                Win32.BLENDFUNCTION blend = new Win32.BLENDFUNCTION
                {
                    BlendOp = Win32.AC_SRC_OVER,
                    BlendFlags = 0,
                    SourceConstantAlpha = 255,
                    AlphaFormat = Win32.AC_SRC_ALPHA
                };

                Win32.UpdateLayeredWindow(Handle, screenDc, ref dstPt, ref size, memDc, ref srcPt, 0, ref blend, Win32.ULW_ALPHA);
            }
            finally
            {
                Win32.ReleaseDC(IntPtr.Zero, screenDc);
                if (hBitmap != IntPtr.Zero)
                {
                    Win32.SelectObject(memDc, oldBitmap);
                    Win32.DeleteObject(hBitmap);
                }
                Win32.DeleteDC(memDc);
            }
        }

        public string CurrentStatusText()
        {
            if (!_settings.Enabled) return "Эффекты выключены";
            if (_sessionLocked) return "Пауза (экран заблокирован)";
            if (_pausedFullscreen) return "Авто-пауза (полноэкранный режим)";
            string mode = _settings.PlacementMode == "wallpaper"
                ? (_wasEmptyFrame ? "Обои (спящий режим, 0% CPU)" : string.Format("Обои (окон скрыто: {0})", _occludingWindows.Count))
                : (_settings.PlacementMode == "active_window" ? "Активное окно" : "Поверх окон");
            string mon = _settings.AllMonitors ? string.Format("{0} мон.", Screen.AllScreens.Length) : "Осн. экран";
            string power = _energySaver ? "Экономия" : (_onBattery ? "Батарея" : "От сети");
            return string.Format("{0} • {1} FPS • {2} • {3}", mode, _effectiveFps, mon, power);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
            SystemEvents.SessionSwitch -= OnSessionSwitch;
            SystemEvents.PowerModeChanged -= OnPowerModeChanged;
            _renderTimer.Stop();
            _monitorTimer.Stop();
            _sharedAttrs.Dispose();
            _rainPen.Dispose();
            if (_frameBuffer != null) _frameBuffer.Dispose();
            base.OnFormClosed(e);
        }
    }

    public class OptionItem
    {
        public string Key;
        public string Label;
        public OptionItem(string k, string l) { Key = k; Label = l; }
        public override string ToString() { return Label; }
    }

    public class ControlPanelForm : Form
    {
        private readonly AppSettings _settings;
        private readonly OverlayForm _overlay;
        private readonly NotifyIcon _tray;
        private readonly System.Windows.Forms.Timer _statusTimer;
        private bool _syncing;
        private bool _quitting;

        private Button _toggleBtn;
        private Label _statusLbl;
        private ComboBox _typeCombo;
        private ComboBox _placeCombo;
        private ComboBox _fpsCombo;
        private FlowLayoutPanel _customRow;
        private Label _customPathLbl;
        private TrackBar _minSizeTrack, _maxSizeTrack, _countTrack, _speedTrack, _windTrack, _opacityTrack;
        private Label _minSizeVal, _maxSizeVal, _countVal, _speedVal, _windVal, _opacityVal;
        private CheckBox _chkAllMonitors, _chkBattery, _chkFullscreen, _chkMouse, _chkAutostart;

        private readonly Color _bg = Color.FromArgb(16, 18, 24);
        private readonly Color _cardBg = Color.FromArgb(24, 28, 38);
        private readonly Color _fg = Color.FromArgb(234, 238, 246);
        private readonly Color _accent = Color.FromArgb(56, 132, 255);

        public ControlPanelForm(AppSettings settings, OverlayForm overlay)
        {
            _settings = settings;
            _overlay = overlay;

            AutoScaleMode = AutoScaleMode.Dpi;
            Text = "VibeFall — Windows 10 / 11 • shelfapp.ru";
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = _bg;
            ForeColor = _fg;
            Font = new Font("Segoe UI", 9.5f);

            Icon appIcon = BuildIcon();
            Icon = appIcon;

            BuildUi();
            _tray = BuildTray(appIcon);
            SyncUi();

            HandleCreated += delegate { Win32.ApplyWin11DarkWindow(Handle); };

            _statusTimer = new System.Windows.Forms.Timer();
            _statusTimer.Interval = 1000;
            _statusTimer.Tick += delegate { _statusLbl.Text = _overlay.CurrentStatusText(); };
            _statusTimer.Start();
        }

        private Icon BuildIcon()
        {
            Bitmap bmp = new Bitmap(32, 32);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);
                using (SolidBrush br = new SolidBrush(_accent))
                    g.FillEllipse(br, 2, 2, 28, 28);
                using (Pen p = new Pen(Color.White, 2.2f))
                {
                    p.StartCap = LineCap.Round;
                    p.EndCap = LineCap.Round;
                    g.TranslateTransform(16, 16);
                    for (int i = 0; i < 6; i++)
                    {
                        g.RotateTransform(60f);
                        g.DrawLine(p, 0, 0, 0, -9);
                    }
                }
            }
            return Icon.FromHandle(bmp.GetHicon());
        }

        private NotifyIcon BuildTray(Icon icon)
        {
            ContextMenuStrip menu = new ContextMenuStrip();
            menu.Items.Add("Открыть VibeFall", null, delegate { ShowAndFocus(); });
            menu.Items.Add("Включить / Выключить", null, delegate { ToggleEnabled(); });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Выход", null, delegate { QuitApp(); });

            NotifyIcon tray = new NotifyIcon();
            tray.Icon = icon;
            tray.Text = "VibeFall — живые эффекты Windows 10 / 11";
            tray.ContextMenuStrip = menu;
            tray.Visible = true;
            tray.DoubleClick += delegate { ShowAndFocus(); };
            return tray;
        }

        private Button MakeBtn(string text, int w, int h, bool primary)
        {
            Button b = new Button();
            b.Text = text;
            b.Size = new Size(w, h);
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderColor = primary ? Color.FromArgb(84, 148, 255) : Color.FromArgb(52, 62, 84);
            b.BackColor = primary ? _accent : Color.FromArgb(34, 41, 56);
            b.ForeColor = Color.White;
            b.Cursor = Cursors.Hand;
            return b;
        }

        private FlowLayoutPanel MakeCard(int width)
        {
            FlowLayoutPanel card = new FlowLayoutPanel();
            card.FlowDirection = FlowDirection.TopDown;
            card.WrapContents = false;
            card.AutoSize = true;
            card.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            card.MinimumSize = new Size(width, 10);
            card.BackColor = _cardBg;
            card.Padding = new Padding(12, 10, 12, 10);
            card.Margin = new Padding(0, 0, 0, 10);
            return card;
        }

        private Label MakeSection(string text)
        {
            Label l = new Label();
            l.Text = text;
            l.AutoSize = true;
            l.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            l.ForeColor = Color.FromArgb(125, 174, 255);
            l.Margin = new Padding(0, 0, 0, 6);
            return l;
        }

        private TrackBar AddSlider(FlowLayoutPanel card, int innerW, string title, int min, int max, out Label valLbl)
        {
            TableLayoutPanel header = new TableLayoutPanel();
            header.ColumnCount = 2;
            header.RowCount = 1;
            header.Width = innerW;
            header.AutoSize = true;
            header.Margin = new Padding(0, 2, 0, 0);
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 70f));
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30f));

            Label lbl = new Label { Text = title, AutoSize = true, ForeColor = _fg };
            header.Controls.Add(lbl, 0, 0);

            valLbl = new Label { AutoSize = true, Anchor = AnchorStyles.Right, ForeColor = Color.FromArgb(155, 196, 255), Font = new Font("Segoe UI", 9f, FontStyle.Bold) };
            header.Controls.Add(valLbl, 1, 0);
            card.Controls.Add(header);

            TrackBar tb = new TrackBar
            {
                Minimum = min, Maximum = max, TickStyle = TickStyle.None,
                AutoSize = false, Size = new Size(innerW, 24), BackColor = _cardBg, Margin = new Padding(0, 0, 0, 2)
            };
            tb.ValueChanged += OnSliderChanged;
            card.Controls.Add(tb);
            return tb;
        }

        private CheckBox MakeCheck(string text)
        {
            return new CheckBox { Text = text, AutoSize = true, ForeColor = Color.FromArgb(220, 227, 238), Margin = new Padding(0, 4, 0, 2) };
        }

        private void BuildUi()
        {
            int cardW = 468;
            int innerW = cardW - 24;

            FlowLayoutPanel root = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown,
                WrapContents = false, AutoScroll = true,
                Padding = new Padding(16, 14, 16, 14), BackColor = _bg
            };
            Controls.Add(root);

            TableLayoutPanel hdr = new TableLayoutPanel { ColumnCount = 2, RowCount = 1, Width = cardW, AutoSize = true, Margin = new Padding(0, 0, 0, 8) };
            hdr.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            hdr.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            FlowLayoutPanel titleBox = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, WrapContents = false, Margin = new Padding(0) };
            titleBox.Controls.Add(new Label { Text = "VibeFall", Font = new Font("Segoe UI", 15f, FontStyle.Bold), ForeColor = Color.White, AutoSize = true });
            titleBox.Controls.Add(new Label { Text = "Оптимизировано для Windows 10 / 11 • shelfapp.ru", Font = new Font("Segoe UI", 8.5f), ForeColor = Color.FromArgb(142, 154, 178), AutoSize = true });
            hdr.Controls.Add(titleBox, 0, 0);

            _toggleBtn = MakeBtn("Выключить", 122, 36, true);
            _toggleBtn.Anchor = AnchorStyles.Right;
            _toggleBtn.Click += delegate { ToggleEnabled(); };
            hdr.Controls.Add(_toggleBtn, 1, 0);
            root.Controls.Add(hdr);

            _statusLbl = new Label
            {
                Text = "Инициализация...", BackColor = Color.FromArgb(26, 38, 60), ForeColor = Color.FromArgb(155, 196, 255),
                Font = new Font("Segoe UI", 9f, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(10, 0, 10, 0), Size = new Size(cardW, 30), Margin = new Padding(0, 0, 0, 10)
            };
            root.Controls.Add(_statusLbl);

            FlowLayoutPanel card1 = MakeCard(cardW);
            card1.Controls.Add(MakeSection("ЭФФЕКТ И СЛОЙ ЭКРАНА"));
            card1.Controls.Add(new Label { Text = "Что падает:", AutoSize = true, Margin = new Padding(0, 0, 0, 3) });

            _typeCombo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, BackColor = Color.FromArgb(245, 247, 252), ForeColor = Color.FromArgb(18, 22, 30), Width = innerW, Margin = new Padding(0, 0, 0, 8) };
            _typeCombo.Items.AddRange(new object[] {
                new OptionItem("snow", "Снежинки"),
                new OptionItem("sakura", "Лепестки сакуры"),
                new OptionItem("leaves", "Осенние листья"),
                new OptionItem("rain", "Дождь"),
                new OptionItem("fireflies", "Светлячки"),
                new OptionItem("stars", "Звёзды"),
                new OptionItem("custom", "Своя картинка (PNG)")
            });
            _typeCombo.SelectedIndexChanged += OnTypeChanged;
            card1.Controls.Add(_typeCombo);

            _customRow = new FlowLayoutPanel { FlowDirection = FlowDirection.LeftToRight, AutoSize = true, Visible = false, Margin = new Padding(0, 0, 0, 8) };
            _customPathLbl = new Label { Text = "PNG не выбран", AutoSize = false, Size = new Size(innerW - 138, 26), TextAlign = ContentAlignment.MiddleLeft, ForeColor = Color.FromArgb(140, 150, 170) };
            Button pickBtn = MakeBtn("Выбрать PNG...", 130, 28, false);
            pickBtn.Click += OnPickPng;
            _customRow.Controls.Add(_customPathLbl);
            _customRow.Controls.Add(pickBtn);
            card1.Controls.Add(_customRow);

            card1.Controls.Add(new Label { Text = "Где падает:", AutoSize = true, Margin = new Padding(0, 0, 0, 3) });
            _placeCombo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, BackColor = Color.FromArgb(245, 247, 252), ForeColor = Color.FromArgb(18, 22, 30), Width = innerW };
            _placeCombo.Items.AddRange(new object[] {
                new OptionItem("wallpaper", "Только на обоях (за окнами)"),
                new OptionItem("overlay", "Поверх всех окон"),
                new OptionItem("active_window", "Только в активном окне")
            });
            _placeCombo.SelectedIndexChanged += OnPlaceChanged;
            card1.Controls.Add(_placeCombo);
            root.Controls.Add(card1);

            FlowLayoutPanel card2 = MakeCard(cardW);
            card2.Controls.Add(MakeSection("РАЗМЕР И ФИЗИКА"));
            _minSizeTrack = AddSlider(card2, innerW, "Мин. размер", 6, 48, out _minSizeVal);
            _maxSizeTrack = AddSlider(card2, innerW, "Макс. размер", 10, 80, out _maxSizeVal);
            _countTrack = AddSlider(card2, innerW, "Количество частиц", 10, 220, out _countVal);
            _speedTrack = AddSlider(card2, innerW, "Скорость падения", 20, 250, out _speedVal);
            _windTrack = AddSlider(card2, innerW, "Ветер", -150, 150, out _windVal);
            _opacityTrack = AddSlider(card2, innerW, "Прозрачность", 20, 100, out _opacityVal);
            root.Controls.Add(card2);

            FlowLayoutPanel card3 = MakeCard(cardW);
            card3.Controls.Add(MakeSection("ОПТИМИЗАЦИЯ WINDOWS 10 / 11"));

            TableLayoutPanel fpsRow = new TableLayoutPanel { ColumnCount = 2, RowCount = 1, Width = innerW, AutoSize = true, Margin = new Padding(0, 0, 0, 6) };
            fpsRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            fpsRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            fpsRow.Controls.Add(new Label { Text = "Лимит FPS (от сети):", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 0);

            _fpsCombo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, BackColor = Color.FromArgb(245, 247, 252), ForeColor = Color.FromArgb(18, 22, 30), Width = 100 };
            _fpsCombo.Items.AddRange(new object[] { 30, 60, 90, 120, 144, 165, 240 });
            _fpsCombo.SelectedIndexChanged += OnFpsChanged;
            fpsRow.Controls.Add(_fpsCombo, 1, 0);
            card3.Controls.Add(fpsRow);

            _chkAllMonitors = MakeCheck("Отображать на всех мониторах (Multi-Monitor)");
            _chkBattery = MakeCheck("Снижать до 30 FPS от батареи / в режиме экономии");
            _chkFullscreen = MakeCheck("Авто-пауза в полноэкранных играх и видео");
            _chkMouse = MakeCheck("Отталкивание частиц от курсора мыши");
            _chkAutostart = MakeCheck("Запускать вместе с Windows (в трей)");

            _chkAllMonitors.CheckedChanged += OnFlagChanged;
            _chkBattery.CheckedChanged += OnFlagChanged;
            _chkFullscreen.CheckedChanged += OnFlagChanged;
            _chkMouse.CheckedChanged += OnFlagChanged;
            _chkAutostart.CheckedChanged += delegate { if (!_syncing) Win32.SetAutostart(_chkAutostart.Checked); };

            card3.Controls.Add(_chkAllMonitors);
            card3.Controls.Add(_chkBattery);
            card3.Controls.Add(_chkFullscreen);
            card3.Controls.Add(_chkMouse);
            card3.Controls.Add(_chkAutostart);
            root.Controls.Add(card3);

            TableLayoutPanel footer = new TableLayoutPanel { ColumnCount = 2, RowCount = 1, Width = cardW, AutoSize = true };
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));

            Button hideBtn = MakeBtn("Свернуть в трей", 220, 36, false);
            hideBtn.Dock = DockStyle.Fill;
            hideBtn.Margin = new Padding(0, 0, 5, 0);
            hideBtn.Click += delegate { Hide(); };
            footer.Controls.Add(hideBtn, 0, 0);

            Button quitBtn = MakeBtn("Выход", 220, 36, false);
            quitBtn.Dock = DockStyle.Fill;
            quitBtn.Margin = new Padding(5, 0, 0, 0);
            quitBtn.Click += delegate { QuitApp(); };
            footer.Controls.Add(quitBtn, 1, 0);
            root.Controls.Add(footer);

            TableLayoutPanel promoBar = new TableLayoutPanel { ColumnCount = 2, RowCount = 1, Width = cardW, Height = 26, Margin = new Padding(0, 8, 0, 0) };
            promoBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            promoBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            LinkLabel ad1 = new LinkLabel { Text = "floxystore.ru — сайты и игры", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, BackColor = Color.FromArgb(46, 30, 14), LinkColor = Color.FromArgb(255, 186, 82), VisitedLinkColor = Color.FromArgb(255, 186, 82), LinkBehavior = LinkBehavior.HoverUnderline, Font = new Font("Segoe UI", 8f, FontStyle.Bold), Margin = new Padding(0, 0, 3, 0), Cursor = Cursors.Hand };
            ad1.Click += delegate { try { Process.Start("https://floxystore.ru/"); } catch { } };
            LinkLabel ad2 = new LinkLabel { Text = "FloxyShop — звёзды, Robux, ИИ", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, BackColor = Color.FromArgb(52, 28, 12), LinkColor = Color.FromArgb(255, 165, 58), VisitedLinkColor = Color.FromArgb(255, 165, 58), LinkBehavior = LinkBehavior.HoverUnderline, Font = new Font("Segoe UI", 8f, FontStyle.Bold), Margin = new Padding(3, 0, 0, 0), Cursor = Cursors.Hand };
            ad2.Click += delegate { try { Process.Start("https://floxystore.ru/shop/"); } catch { } };
            promoBar.Controls.Add(ad1, 0, 0);
            promoBar.Controls.Add(ad2, 1, 0);
            root.Controls.Add(promoBar);

            int maxH = Screen.PrimaryScreen.WorkingArea.Height - 60;
            ClientSize = new Size(cardW + 52, Math.Min(850, maxH));
        }

        private void SyncUi()
        {
            _syncing = true;
            SelectByKey(_typeCombo, _settings.ParticleType);
            SelectByKey(_placeCombo, _settings.PlacementMode);
            _fpsCombo.SelectedItem = _settings.FpsLimit;
            if (_fpsCombo.SelectedIndex < 0) _fpsCombo.SelectedIndex = 1;

            _minSizeTrack.Value = Clamp(_settings.MinSize, 6, 48);
            _maxSizeTrack.Value = Clamp(_settings.MaxSize, 10, 80);
            _countTrack.Value = Clamp(_settings.Count, 10, 220);
            _speedTrack.Value = Clamp((int)Math.Round(_settings.Speed * 100), 20, 250);
            _windTrack.Value = Clamp((int)Math.Round(_settings.Wind * 100), -150, 150);
            _opacityTrack.Value = Clamp((int)Math.Round(_settings.Opacity * 100), 20, 100);

            _chkAllMonitors.Checked = _settings.AllMonitors;
            _chkBattery.Checked = _settings.BatterySaverFps;
            _chkFullscreen.Checked = _settings.PauseFullscreen;
            _chkMouse.Checked = _settings.MouseInteract;
            _chkAutostart.Checked = Win32.GetAutostart();

            UpdateLabels();
            UpdateCustomVis();
            _toggleBtn.Text = _settings.Enabled ? "Выключить" : "Включить";
            _statusLbl.Text = _overlay.CurrentStatusText();
            _syncing = false;
        }

        private static int Clamp(int v, int lo, int hi) { return v < lo ? lo : (v > hi ? hi : v); }

        private static void SelectByKey(ComboBox cb, string key)
        {
            for (int i = 0; i < cb.Items.Count; i++)
            {
                OptionItem item = cb.Items[i] as OptionItem;
                if (item != null && item.Key == key) { cb.SelectedIndex = i; return; }
            }
            if (cb.Items.Count > 0) cb.SelectedIndex = 0;
        }

        private void UpdateLabels()
        {
            _minSizeVal.Text = _settings.MinSize + " px";
            _maxSizeVal.Text = _settings.MaxSize + " px";
            _countVal.Text = _settings.Count + " шт.";
            _speedVal.Text = string.Format("{0:0.00}x", _settings.Speed);
            _windVal.Text = string.Format("{0:+0.00;-0.00;0.00}", _settings.Wind);
            _opacityVal.Text = ((int)Math.Round(_settings.Opacity * 100)) + "%";
        }

        private void UpdateCustomVis()
        {
            _customRow.Visible = (_settings.ParticleType == "custom");
            _customPathLbl.Text = string.IsNullOrEmpty(_settings.CustomImagePath) ? "PNG не выбран" : Path.GetFileName(_settings.CustomImagePath);
        }

        private void Commit()
        {
            _settings.Save();
            _overlay.ApplySettings(_settings);
            _statusLbl.Text = _overlay.CurrentStatusText();
        }

        private void ToggleEnabled()
        {
            _settings.Enabled = !_settings.Enabled;
            _toggleBtn.Text = _settings.Enabled ? "Выключить" : "Включить";
            Commit();
        }

        private void OnTypeChanged(object sender, EventArgs e)
        {
            if (_syncing) return;
            OptionItem item = _typeCombo.SelectedItem as OptionItem;
            if (item == null) return;
            _settings.ParticleType = item.Key;
            UpdateCustomVis();
            Commit();
        }

        private void OnPlaceChanged(object sender, EventArgs e)
        {
            if (_syncing) return;
            OptionItem item = _placeCombo.SelectedItem as OptionItem;
            if (item == null) return;
            _settings.PlacementMode = item.Key;
            Commit();
        }

        private void OnPickPng(object sender, EventArgs e)
        {
            using (OpenFileDialog dlg = new OpenFileDialog { Title = "Выберите PNG-спрайт", Filter = "Изображения (*.png;*.ico)|*.png;*.ico" })
            {
                if (dlg.ShowDialog() == DialogResult.OK)
                {
                    _settings.CustomImagePath = dlg.FileName;
                    UpdateCustomVis();
                    Commit();
                }
            }
        }

        private void OnSliderChanged(object sender, EventArgs e)
        {
            if (_syncing) return;
            int minS = _minSizeTrack.Value;
            int maxS = _maxSizeTrack.Value;
            if (sender == _minSizeTrack && minS > maxS) { maxS = minS; _syncing = true; _maxSizeTrack.Value = maxS; _syncing = false; }
            else if (sender == _maxSizeTrack && maxS < minS) { minS = maxS; _syncing = true; _minSizeTrack.Value = minS; _syncing = false; }

            _settings.MinSize = minS;
            _settings.MaxSize = maxS;
            _settings.Count = _countTrack.Value;
            _settings.Speed = _speedTrack.Value / 100.0;
            _settings.Wind = _windTrack.Value / 100.0;
            _settings.Opacity = _opacityTrack.Value / 100.0;

            UpdateLabels();
            Commit();
        }

        private void OnFpsChanged(object sender, EventArgs e)
        {
            if (_syncing || _fpsCombo.SelectedItem == null) return;
            _settings.FpsLimit = (int)_fpsCombo.SelectedItem;
            Commit();
        }

        private void OnFlagChanged(object sender, EventArgs e)
        {
            if (_syncing) return;
            _settings.AllMonitors = _chkAllMonitors.Checked;
            _settings.BatterySaverFps = _chkBattery.Checked;
            _settings.PauseFullscreen = _chkFullscreen.Checked;
            _settings.MouseInteract = _chkMouse.Checked;
            Commit();
        }

        public void ShowAndFocus()
        {
            Show();
            WindowState = FormWindowState.Normal;
            Activate();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!_quitting && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                Hide();
                _tray.ShowBalloonTip(1500, "VibeFall", "Свёрнуто в системный трей.", ToolTipIcon.Info);
                return;
            }
            base.OnFormClosing(e);
        }

        private void QuitApp()
        {
            _quitting = true;
            _settings.Save();
            _tray.Visible = false;
            _tray.Dispose();
            _overlay.Close();
            Application.Exit();
        }
    }

    public static class Program
    {
        private static Mutex _singleInstance;

        [STAThread]
        public static void Main(string[] args)
        {
            bool createdNew;
            _singleInstance = new Mutex(true, "VibeFall_ShelfApp_Win11_SingleInstance", out createdNew);
            if (!createdNew) return;

            Win32.EnableWin11DpiAwareness();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            AppSettings settings = AppSettings.Load();
            ControlPanelForm panel = null;

            OverlayForm overlay = new OverlayForm(settings, delegate
            {
                return (panel != null && panel.Visible) ? panel.Handle : IntPtr.Zero;
            });
            panel = new ControlPanelForm(settings, overlay);

            overlay.ShowWithPlacement();

            bool minimized = false;
            for (int i = 0; i < args.Length; i++)
            {
                if (string.Equals(args[i], "--minimized", StringComparison.OrdinalIgnoreCase))
                    minimized = true;
            }

            if (!minimized)
                panel.Show();

            Application.Run();
        }
    }
}
