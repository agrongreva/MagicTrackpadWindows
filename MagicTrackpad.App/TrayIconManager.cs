using System.Drawing;
using System.Windows.Forms;
using MagicTrackpad.Core;

namespace MagicTrackpad.App;

/// <summary>
/// Manages the system tray icon and its context menu.
/// </summary>
internal sealed class TrayIconManager : IDisposable
{
    private readonly NotifyIcon  _icon;
    private readonly TrackpadService _service;
    private SettingsWindow? _settingsWindow;

    public TrayIconManager(TrackpadService service)
    {
        _service = service;

        _icon = new NotifyIcon
        {
            Text    = "Magic Trackpad",
            Visible = true,
            Icon    = BuildIcon(connected: false),
        };

        _icon.DoubleClick += (_, _) => OpenSettings();
        _icon.ContextMenuStrip = BuildMenu();
    }

    public void UpdateStatus(bool connected)
    {
        _icon.Icon = BuildIcon(connected);
        _icon.Text = connected
            ? "Magic Trackpad — Connected"
            : "Magic Trackpad — Disconnected";
    }

    public void Dispose()
    {
        _icon.Visible = false;
        _icon.Dispose();
    }

    private ContextMenuStrip BuildMenu()
    {
        var menu = new ContextMenuStrip();
        menu.Items.Add("Settings",   null, (_, _) => OpenSettings());
        menu.Items.Add("-");
        menu.Items.Add("Exit", null, (_, _) =>
        {
            System.Windows.Application.Current.Shutdown();
        });
        return menu;
    }

    private void OpenSettings()
    {
        if (_settingsWindow == null || !_settingsWindow.IsLoaded)
        {
            _settingsWindow = new SettingsWindow(_service);
            _settingsWindow.Show();
        }
        else
        {
            _settingsWindow.Activate();
        }
    }

    private static Icon BuildIcon(bool connected)
    {
        // Draw a simple 16×16 trackpad icon in code (no resource file needed)
        using var bmp = new Bitmap(16, 16);
        using var g = Graphics.FromImage(bmp);

        g.Clear(Color.Transparent);

        var outline = connected ? Color.FromArgb(137, 180, 250) : Color.FromArgb(100, 100, 120);
        using var pen = new Pen(outline, 1.5f);
        g.DrawRectangle(pen, 1, 1, 13, 13);

        if (connected)
        {
            using var dot = new SolidBrush(Color.FromArgb(166, 227, 161));
            g.FillEllipse(dot, 6, 6, 4, 4);
        }

        var hIcon = bmp.GetHicon();
        return Icon.FromHandle(hIcon);
    }
}
