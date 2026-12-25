using System.IO;

namespace Librarian.Mechanics;

#if LIBRARIAN_STORAGE || !LIBRARIAN_WORKSHOP
internal static class LibrarianExportDestination
{
    // Includes room for ".tmp/eng/static_hover_tips.json" within the game's 72-character limit.
    internal static string Unique(string kind) =>
        LibrarianStorage.Name($"exports/{kind}-{DateTime.UtcNow:yyMMddHHmmss}-{Guid.NewGuid().ToString("N")[..6]}");

#if LIBRARIAN_STORAGE
    internal static string Display(string name) => LibrarianStorage.DisplayRoot + name;
    internal static void Complete(string staging, string name)
    {
        if (!LibrarianStorage.Data.Move(staging, name)) throw new IOException("Cannot finish template export.");
    }
    internal static void Discard(string staging) => LibrarianStorage.Data.DeleteFolder(staging);
#else
    internal static string Display(string name) => name;
    internal static void Complete(string staging, string name) => Directory.Move(staging, name);
    internal static void Discard(string staging) { /* Keep incomplete private fixtures for diagnosis. */ }
#endif
}
#endif
