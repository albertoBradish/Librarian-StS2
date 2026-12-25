using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;
using Godot;
#if REMINISCENCE
using Librarian.LibrarianCode.Acts;
#endif
using STS2RitsuLib.Settings;

namespace Librarian.Mechanics;

public enum LibrarianCardArtVersion
{
    Redrawn = 0,
    Classic = 1
}

public enum LibrarianLockedOrbDisplayMode
{
    NegativeTurns = 0,
    LegacyTurns = 1,
    ValueAndTurns = 2
}

/// <summary>Local display and debug preferences. Saved runs retain their own route.</summary>
public sealed class LibrarianPreferences050
{
#if REMINISCENCE
    public ArchiveRouteChoice SecondAct { get; set; }
    public ArchiveRouteChoice ThirdAct { get; set; }
#endif
    public LibrarianCardArtVersion CardArtVersion { get; set; } = LibrarianCardArtVersion.Redrawn;
    public bool CardEffects { get; set; } = true;
    public bool LegacyDrawEffects { get; set; }
    public bool OrbEffects { get; set; } = true;
    public bool Particles { get; set; } = true;
    public bool ReducedMotion { get; set; }
    public bool TeammateEffects { get; set; } = true;
    public bool MagicCircle { get; set; } = true;
    public bool OrbIdle { get; set; } = true;
    public bool WaveBar { get; set; } = true;
    public bool TideBlockFeedback { get; set; }
    public bool CompactHoverTips { get; set; }
    public LibrarianLockedOrbDisplayMode LockedOrbDisplay { get; set; } = LibrarianLockedOrbDisplayMode.NegativeTurns;
    public bool OrbSounds { get; set; } = true;
    public int EffectOpacity { get; set; } = 80;
    public int SoundVolume { get; set; } = 100;
    public int EffectLimit { get; set; } = 24;
    internal static LibrarianPreferences050 CreateDefaults() => new();
    internal static LibrarianPreferences050 Current { get; private set; } = CreateDefaults();
    internal static event Action? CardArtVersionChanged;
    private static LibrarianCardArtVersion _appliedCardArtVersion = Current.CardArtVersion;
    internal static string FilePath => LibrarianStorage.Name("presentation.json");
    private static string _statusKey = "";
    internal static string Status => _statusKey.Length == 0 ? "" : LibrarianLanguage.Text("main_menu_ui", "LIBRARIAN_SETTINGS." + _statusKey);
    internal static void Normalize(LibrarianPreferences050 p)
    {
#if REMINISCENCE
        if (!Enum.IsDefined(p.SecondAct)) p.SecondAct = ArchiveRouteChoice.Random;
        if (!Enum.IsDefined(p.ThirdAct)) p.ThirdAct = ArchiveRouteChoice.Random;
#endif
        if (!Enum.IsDefined(p.CardArtVersion))
            p.CardArtVersion = LibrarianCardArtVersion.Redrawn;
        p.EffectOpacity = Math.Clamp(p.EffectOpacity, 10, 100);
        p.SoundVolume = Math.Clamp(p.SoundVolume, 0, 100);
        p.EffectLimit = Math.Clamp(p.EffectLimit, 4, 40);
        if (!Enum.IsDefined(typeof(LibrarianLockedOrbDisplayMode), p.LockedOrbDisplay))
            p.LockedOrbDisplay = CreateDefaults().LockedOrbDisplay;
    }
    internal static LibrarianPreferences050 Deserialize(string json)
    {
        var values = JsonNode.Parse(json) as JsonObject ?? throw new JsonException("Presentation preferences must be an object.");
        var mode = CreateDefaults().LockedOrbDisplay;
        if (values.TryGetPropertyValue(nameof(LockedOrbDisplay), out var modeNode))
        {
            if (modeNode is JsonValue storedMode && storedMode.TryGetValue<int>(out int number)
                && Enum.IsDefined(typeof(LibrarianLockedOrbDisplayMode), number))
                mode = (LibrarianLockedOrbDisplayMode)number;
        }
        else if (values["LockedOrbValues"] is JsonValue oldMode && oldMode.TryGetValue<bool>(out bool showValues) && showValues)
            mode = LibrarianLockedOrbDisplayMode.ValueAndTurns;
        values[nameof(LockedOrbDisplay)] = (int)mode;
        // A malformed art selection should not discard the player's other settings.
        if (values[nameof(CardArtVersion)] is not JsonValue art || !art.TryGetValue<int>(out _))
            values.Remove(nameof(CardArtVersion));
        var result = JsonSerializer.Deserialize<LibrarianPreferences050>(values.ToJsonString()) ?? CreateDefaults();
        Normalize(result);
        return result;
    }
    internal static void Load()
    {
        try
        {
            Current = LibrarianStorage.Read(FilePath) is { } json ? Deserialize(json) : CreateDefaults();
            Normalize(Current);
        }
        catch (Exception e)
        {
            Current = CreateDefaults();
            _statusKey = "preferences_load_failed";
            Librarian.LibrarianCode.MainFile.Logger.Warn("Settings load: " + e.GetType().Name);
        }
        NotifyCardArtVersionChanged();
    }
    internal static void Save()
    {
        Normalize(Current);
        try
        {
            LibrarianStorage.SaveJson(FilePath, Current, text => Deserialize(text) is not null);
            _statusKey = "";
        }
        catch (Exception e)
        {
            _statusKey = "preferences_save_failed";
            Librarian.LibrarianCode.MainFile.Logger.Warn("Settings save: " + e.GetType().Name);
        }
        NotifyCardArtVersionChanged();
    }
    private static void NotifyCardArtVersionChanged()
    {
        if (_appliedCardArtVersion == Current.CardArtVersion) return;
        _appliedCardArtVersion = Current.CardArtVersion;
        CardArtVersionChanged?.Invoke();
    }
    internal static void Reset() { Current = CreateDefaults(); Save(); }
    internal static IModSettingsValueBinding<T> Bind<T>(string key, Func<LibrarianPreferences050, T> read, Action<LibrarianPreferences050, T> write)
        => Bind(key, read, write, read(CreateDefaults()));
    internal static IModSettingsValueBinding<T> Bind<T>(string key, Func<LibrarianPreferences050, T> read, Action<LibrarianPreferences050, T> write, T defaultValue)
        => ModSettingsBindings.WithDefault(ModSettingsBindings.Callback("Librarian", key,
            () => read(Current), value =>
            {
                write(Current, value);
                Normalize(Current);
                NotifyCardArtVersionChanged();
            }, Save), () => defaultValue);
}
