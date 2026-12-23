
using Microsoft.Win32;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace ApexHardwareBar;

public sealed class BarForm : Form
{
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 2000 };
    private readonly HardwareReader _reader;
    private HardwareSnapshot _data = new();
    private readonly ContextMenuStrip _menu = new();
    private bool _closing;

    private const int WS_EX_TOOLWINDOW = 0x00000080;
    private const int WS_EX_NOACTIVATE = 0x08000000;

    [DllImport("user32.dll")]
    private static extern IntPtr FindWindow(string? lpClassName, string? lpWindowName);

    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(
        IntPtr hWnd, IntPtr hWndInsertAfter,
        int X, int Y, int cx, int cy, uint uFlags);

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT
    {
        public int Left, Top, Right, Bottom;
    }

    private static readonly IntPtr HWND_TOPMOST = new(-1);
    private const uint SWP_NOACTIVATE = 0x0010;
    private const uint SWP_SHOWWINDOW = 0x0040;

    public BarForm()
    {
        Text = "Apex Hardware Bar";
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
        Width = 610;
        Height = 46;
        BackColor = Color.FromArgb(35, 12, 18);
        DoubleBuffered = true;

        _reader = new HardwareReader();

        _menu.Items.Add("Refresh now", null, (_, _) => RefreshReadings());
        _menu.Items.Add("Start with Windows", null, (_, _) => ToggleStartup());
        _menu.Items.Add("Exit", null, (_, _) => Close());

        ContextMenuStrip = _menu;

        MouseUp += (_, e) =>
        {
            if (e.Button == MouseButtons.Right)
                _menu.Show(Cursor.Position);
        };

        _timer.Tick += (_, _) =>
        {
            RefreshReadings();
            PositionOverWeatherArea();
        };

        Shown += (_, _) =>
        {
            PositionOverWeatherArea();
            RefreshReadings();
            _timer.Start();
        };

        FormClosing += (_, _) =>
        {
            _closing = true;
            _timer.Stop();
            _reader.Dispose();
        };
    }

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE;
            return cp;
        }
    }

    protected override bool ShowWithoutActivation => true;

    private void PositionOverWeatherArea()
    {
        if (_closing || !IsHandleCreated)
            return;

        var taskbar = FindWindow("Shell_TrayWnd", null);

        if (taskbar == IntPtr.Zero ||
            !GetWindowRect(taskbar, out var r))
            return;

        int taskbarHeight = Math.Max(40, r.Bottom - r.Top);
        int h = Math.Min(Height, taskbarHeight - 4);
        int y = r.Top + Math.Max(0, (taskbarHeight - h) / 2);
        int x = r.Left + 4;

        SetWindowPos(
            Handle,
            HWND_TOPMOST,
            x, y,
            Width, h,
            SWP_NOACTIVATE | SWP_SHOWWINDOW
        );
    }

    private void RefreshReadings()
    {
        try
        {
            _data = _reader.Read();
            Invalidate();
        }
        catch
        {
            // Keep last good readings if a sensor temporarily fails.
        }
    }

    private void ToggleStartup()
    {
        const string keyPath =
            @"Software\Microsoft\Windows\CurrentVersion\Run";

        using var key =
            Registry.CurrentUser.OpenSubKey(keyPath, true) ??
            Registry.CurrentUser.CreateSubKey(keyPath);

        string exe = Application.ExecutablePath;

        if (key.GetValue("ApexHardwareBar") is not null)
            key.DeleteValue("ApexHardwareBar", false);
        else
            key.SetValue("ApexHardwareBar", $"\"{exe}\"");
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);

        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        var rect = new Rectangle(0, 0, Width - 1, Height - 1);

        using var path = RoundedRect(rect, 22);
        using var bg = new SolidBrush(Color.FromArgb(238, 43, 18, 25));
        using var outline = new Pen(Color.FromArgb(110, 115, 68, 74), 1);

        g.FillPath(bg, path);
        g.DrawPath(outline, path);

        int x = 18;

        DrawMetric(g, ref x, "CPU", Temp(_data.CpuTemp),
            Color.FromArgb(255, 204, 77));

        DrawMetric(g, ref x, "GPU", Temp(_data.GpuTemp),
            Color.FromArgb(45, 190, 128));

        DrawMetric(g, ref x, "SSD", Temp(_data.SsdTemp),
            Color.FromArgb(240, 95, 95));

        DrawMetric(g, ref x, "RAM",
            $"{_data.RamUsedGb:0.0}/{_data.RamTotalGb:0}G",
            Color.Gainsboro);

        DrawMetric(g, ref x, "CPU", Percent(_data.CpuLoad),
            Color.FromArgb(255, 204, 77));

        DrawMetric(g, ref x, "GPU", Percent(_data.GpuLoad),
            Color.FromArgb(45, 190, 128));

        DrawMetric(g, ref x, "FPS", "—", Color.Silver);

        DrawMetric(g, ref x, "FRAME", "— ms", Color.Silver);
    }

    private static string Temp(float? value) =>
        value.HasValue ? $"{value.Value:0}°C" : "N/A";

    private static string Percent(float? value) =>
        value.HasValue ? $"{value.Value:0}%" : "N/A";

    private static void DrawMetric(
        Graphics g,
        ref int x,
        string label,
        string value,
        Color accent)
    {
        // Corrected font declarations
        using var labelFont = new Font(
            new FontFamily("Segoe UI"),
            8.5f,
            FontStyle.Regular
        );

        using var valueFont = new Font(
            new FontFamily("Segoe UI"),
            12.5f,
            FontStyle.Bold
        );

        using var labelBrush =
            new SolidBrush(Color.FromArgb(195, 220, 210, 212));

        using var valueBrush =
            new SolidBrush(Color.WhiteSmoke);

        using var accentBrush =
            new SolidBrush(accent);

        g.DrawString(label, labelFont, labelBrush, x, 14);

        x += (int)g.MeasureString(label, labelFont).Width + 5;

        g.FillRoundedRectangle(
            accentBrush,
            new Rectangle(x, 15, 3, 16),
            2
        );

        x += 9;

        g.DrawString(value, valueFont, valueBrush, x, 9);

        x += (int)g.MeasureString(value, valueFont).Width + 17;
    }

    private static GraphicsPath RoundedRect(
        Rectangle bounds,
        int radius)
    {
        int d = radius * 2;

        var p = new GraphicsPath();

        p.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
        p.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
        p.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
        p.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);

        p.CloseFigure();

        return p;
    }
}

internal static class GraphicsExtensions
{
    public static void FillRoundedRectangle(
        this Graphics g,
        Brush brush,
        Rectangle bounds,
        int radius)
    {
        int d = radius * 2;

        using var p = new GraphicsPath();

        p.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
        p.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
        p.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
        p.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);

        p.CloseFigure();

        g.FillPath(brush, p);
    }
}
