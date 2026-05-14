using System.Text.Json;
using System.Text.Json.Serialization;

namespace MagicTrackpad.Core.Settings;

public sealed class TrackpadSettings
{
    // ── Pointer ───────────────────────────────────────────────────────────────

    /// <summary>Pointer speed multiplier [0.1, 5.0]. Default 1.0.</summary>
    public float PointerSpeed { get; set; } = 1.0f;

    // ── Scroll ────────────────────────────────────────────────────────────────

    public bool  ScrollEnabled    { get; set; } = true;

    /// <summary>Scroll speed multiplier [0.1, 5.0]. Default 1.0.</summary>
    public float ScrollSpeed      { get; set; } = 1.0f;

    /// <summary>Natural (macOS-style) = content follows finger direction.</summary>
    public bool  NaturalScrolling { get; set; } = true;

    // ── Gestures ──────────────────────────────────────────────────────────────

    public bool TapToClickEnabled    { get; set; } = true;
    public bool PinchZoomEnabled     { get; set; } = true;
    public bool SwipeGesturesEnabled { get; set; } = true;

    // ── Force Touch ───────────────────────────────────────────────────────────

    public bool  ForceTouchEnabled   { get; set; } = true;

    /// <summary>Force-touch activation threshold [0.0, 1.0]. Default 0.5.</summary>
    public float ForceTouchThreshold { get; set; } = 0.5f;

    // ── Persistence ───────────────────────────────────────────────────────────

    [JsonIgnore]
    private static readonly string _settingsPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "MagicTrackpad", "settings.json");

    private static readonly JsonSerializerOptions _jsonOptions = new()
    {
        WriteIndented = true,
    };

    public static TrackpadSettings Load()
    {
        try
        {
            if (File.Exists(_settingsPath))
            {
                string json = File.ReadAllText(_settingsPath);
                return JsonSerializer.Deserialize<TrackpadSettings>(json, _jsonOptions)
                       ?? new TrackpadSettings();
            }
        }
        catch { /* return defaults on any error */ }

        return new TrackpadSettings();
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_settingsPath)!);
            File.WriteAllText(_settingsPath, JsonSerializer.Serialize(this, _jsonOptions));
        }
        catch { /* non-critical */ }
    }
}
