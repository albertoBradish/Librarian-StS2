using System.IO;
using System.Text.Json;
using Godot;
using Librarian.LibrarianCode;
using MegaCrit.Sts2.Core.Modding;

namespace Librarian.Mechanics;

/// <summary>Production names are relative to this mod. The private harness retains its isolated fixtures.</summary>
internal static class LibrarianStorage
{
    // Dynamic native table names must stay within res://localization/<language>/.
    internal static string? ReadGameTable(string language, string table)
    {
        if (string.IsNullOrEmpty(table) || !table.All(c => char.IsAsciiLetterOrDigit(c) || c is '_' or '-')
            || string.IsNullOrEmpty(language) || !language.All(c => char.IsAsciiLetterOrDigit(c) || c is '_' or '-'))
            return null;
        string path = $"res://localization/{language}/{table}.json";
#if LIBRARIAN_STORAGE
        return ModHelper.ReadGameText(path);
#else
        if (!Godot.FileAccess.FileExists(path)) return null;
        using var file = Godot.FileAccess.Open(path, Godot.FileAccess.ModeFlags.Read);
        return file?.GetAsText();
#endif
    }

#if LIBRARIAN_STORAGE
    internal static ModStorage Data => ModStorage.For(MainFile.ModId);
    internal const string DisplayRoot = "mod_data/librarian-24f57581408a17e5/data/";
    internal static string PackName(string path)
    {
        const string prefix = MainFile.ResPath + "/";
        if (!path.StartsWith(prefix, StringComparison.Ordinal)) throw new InvalidDataException(path);
        return path[prefix.Length..];
    }
    internal static string ReadPackText(string path) =>
        Data.ReadPackText(PackName(path)) ?? throw new IOException("Missing pack file: " + path);
    internal static string Name(string name) => name;
    internal static string? Read(string name) => Data.ReadText(name) ??
        (Data.Exists(name) ? throw new IOException("Cannot read " + name) : null);
    internal static void Write(string name, string text)
    {
        if (!Data.WriteText(name, text)) throw new IOException("Cannot save " + name);
    }
    internal static IEnumerable<string> LanguageFolders() => Data.List("languages")
        .Where(n => n.EndsWith("/pack.json", StringComparison.Ordinal) && n.Count(c => c == '/') == 2)
        .Select(n => n[..^"/pack.json".Length]);
#elif LIBRARIAN_WORKSHOP
    // Hosts predating ModStorage can run the game but cannot persist local preferences.
    private static readonly Dictionary<string, string> Session = new();
    internal static string Name(string name) => name;
    internal static string? Read(string name) => Session.GetValueOrDefault(name);
    internal static void Write(string name, string text) => Session[name] = text;
    internal static IEnumerable<string> LanguageFolders() => [];
#else
    internal static string Name(string name) => ProjectSettings.GlobalizePath("user://Librarian/" + name);
    internal static string? Read(string name) => File.Exists(name) ? File.ReadAllText(name) : null;
    internal static void Write(string name, string text)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(name)!);
        string temp = name + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try { File.WriteAllText(temp, text); File.Move(temp, name, true); }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }
    internal static IEnumerable<string> LanguageFolders() => Directory.Exists(Name("languages"))
        ? Directory.EnumerateDirectories(Name("languages")).Order() : [];
#endif

#if !LIBRARIAN_STORAGE
    internal static string ReadPackText(string path)
    {
        if (!path.StartsWith(MainFile.ResPath + "/", StringComparison.Ordinal) || path.Contains(".."))
            throw new InvalidDataException(path);
        using var file = Godot.FileAccess.Open(path, Godot.FileAccess.ModeFlags.Read);
        return file?.GetAsText() ?? throw new IOException("Missing pack file: " + path);
    }
#endif

    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    internal static void SaveJson<T>(string name, T value, Func<string, bool> valid)
    {
        // Keep the original on backup failure. Even the longest recovery name fits the 72-character API limit.
        if (Read(name) is { } previous)
        {
            bool ok;
            try { ok = valid(previous); }
            catch (JsonException) { ok = false; }
            if (!ok) Write(name + ".invalid-" + Guid.NewGuid().ToString("N"), previous);
        }
        Write(name, JsonSerializer.Serialize(value, JsonOptions));
    }

    internal static void OpenLink(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps)
            throw new ArgumentException("HTTPS links only.");
#if LIBRARIAN_STORAGE
        if (!ModHelper.OpenLink(url)) MainFile.Logger.Warn("Could not open HTTPS link.");
#elif LIBRARIAN_WORKSHOP
        // This game has no OpenLink API. The popup explicitly offers to copy the address.
        DisplayServer.ClipboardSet(url);
#else
        MegaCrit.Sts2.Core.Platform.PlatformUtil.OpenUrl(url);
#endif
    }
}
