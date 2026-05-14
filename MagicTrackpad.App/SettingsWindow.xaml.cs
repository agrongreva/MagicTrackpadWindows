using System.Windows;
using MagicTrackpad.Core;
using Brush = System.Windows.Media.Brush;

namespace MagicTrackpad.App;

public partial class SettingsWindow : Window
{
    private readonly TrackpadService _service;
    private bool _loading = true;

    public SettingsWindow(TrackpadService service)
    {
        InitializeComponent();
        _service = service;

        _service.DeviceConnected    += (_, _) => Dispatcher.Invoke(() => SetStatus(true));
        _service.DeviceDisconnected += (_, _) => Dispatcher.Invoke(() => SetStatus(false));

        LoadSettings();
        SetStatus(_service.IsConnected);
        _loading = false;
    }

    private void LoadSettings()
    {
        var s = _service.Settings;

        PointerSpeedSlider.Value = s.PointerSpeed;
        PointerSpeedLabel.Text   = s.PointerSpeed.ToString("F1");

        ScrollEnabledCb.IsChecked    = s.ScrollEnabled;
        ScrollSpeedSlider.Value      = s.ScrollSpeed;
        ScrollSpeedLabel.Text        = s.ScrollSpeed.ToString("F1");
        NaturalScrollCb.IsChecked    = s.NaturalScrolling;

        TapToClickCb.IsChecked       = s.TapToClickEnabled;
        PinchZoomCb.IsChecked        = s.PinchZoomEnabled;
        SwipeGesturesCb.IsChecked    = s.SwipeGesturesEnabled;

        ForceTouchCb.IsChecked       = s.ForceTouchEnabled;
        ForceTouchSlider.Value       = s.ForceTouchThreshold;
        ForceTouchLabel.Text         = s.ForceTouchThreshold.ToString("F2");
    }

    private void SetStatus(bool connected)
    {
        StatusDot.Fill   = connected
            ? (Brush)FindResource("GreenBrush")
            : (Brush)FindResource("RedBrush");
        StatusLabel.Text = connected ? "Connected" : "Disconnected";
    }

    // ── Event handlers ────────────────────────────────────────────────────────

    private void PointerSpeedSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_loading) return;
        float v = (float)Math.Round(e.NewValue, 1);
        _service.Settings.PointerSpeed = v;
        PointerSpeedLabel.Text = v.ToString("F1");
    }

    private void ScrollEnabled_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _service.Settings.ScrollEnabled = ScrollEnabledCb.IsChecked ?? true;
    }

    private void ScrollSpeedSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_loading) return;
        float v = (float)Math.Round(e.NewValue, 1);
        _service.Settings.ScrollSpeed = v;
        ScrollSpeedLabel.Text = v.ToString("F1");
    }

    private void NaturalScroll_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _service.Settings.NaturalScrolling = NaturalScrollCb.IsChecked ?? true;
    }

    private void Gesture_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _service.Settings.TapToClickEnabled    = TapToClickCb.IsChecked    ?? true;
        _service.Settings.PinchZoomEnabled     = PinchZoomCb.IsChecked     ?? true;
        _service.Settings.SwipeGesturesEnabled = SwipeGesturesCb.IsChecked ?? true;
    }

    private void ForceTouch_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _service.Settings.ForceTouchEnabled = ForceTouchCb.IsChecked ?? true;
    }

    private void ForceTouchSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_loading) return;
        float v = (float)Math.Round(e.NewValue, 2);
        _service.Settings.ForceTouchThreshold = v;
        ForceTouchLabel.Text = v.ToString("F2");
    }

    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        _service.Settings.Save();
        Title = "Magic Trackpad Settings — Saved";
        Task.Delay(1500).ContinueWith(_ =>
            Dispatcher.Invoke(() => Title = "Magic Trackpad Settings"));
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();
}
