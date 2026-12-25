using System.Runtime.CompilerServices;
using Godot;
using HarmonyLib;
using Librarian.LibrarianCode.Cards;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Screens;

namespace Librarian.Mechanics;

internal static class LibrarianCardArtwork
{
    private const string ClassicRoot = "res://Librarian/images/card_portraits/";
    private const string RedrawnRoot = "res://Librarian/images/card_portraits_redraw/";
    private static readonly ConditionalWeakTable<LibrarianRitsuCard, object> InspectionModels = new();

    internal static void Initialize() => LibrarianPreferences050.CardArtVersionChanged += RefreshLoadedCards;

    internal static bool UsesLargePortrait(LibrarianRitsuCard model) => InspectionModels.TryGetValue(model, out _);

    internal static void ApplyInspection(NCard card, LibrarianRitsuCard model)
    {
        // Inspect creates a private mutable clone on each page/upgrade change. Both
        // native animations and Ritsu refreshes can subsequently re-read its Portrait.
        InspectionModels.GetValue(model, static _ => new object());
        Apply(card, model, large: true);
    }

    internal static string ForPreference(string path)
    {
        // The optional Folio skin first resolves the classic small/big path through its
        // existing StringExtensions hook. A skin-owned path belongs to that skin.
        if (LibrarianPreferences050.Current.CardArtVersion != LibrarianCardArtVersion.Redrawn ||
            !path.StartsWith(ClassicRoot, StringComparison.Ordinal) || !path.EndsWith(".png", StringComparison.Ordinal))
            return path;

        string redrawn = RedrawnRoot + path[ClassicRoot.Length..^4] + ".webp";
        return ResourceLoader.Exists(redrawn) ? redrawn : path;
    }

    private static void RefreshLoadedCards()
    {
        if (NGame.Instance is not { } game) return;
        // Some hand, pile and compendium card nodes stay alive behind the settings page.
        // Swap only the texture, preserving upgrade previews, target and pile state.
        foreach (var card in game.FindChildren("*", "", true, false).OfType<NCard>())
            if (card.IsNodeReady() && card.Model is LibrarianRitsuCard model)
                Apply(card, model, large: card.GetParent() is NInspectCardScreen);
    }

    internal static void Apply(NCard card, LibrarianRitsuCard model, bool large)
    {
        var texture = ResourceLoader.Load<Texture2D>(model.ResolveIllustration(large));
        if (texture is null) return;
#if LIBRARIAN_API_0113
        card.SetPortraitTexture(texture);
#else
        var node = model.Rarity == CardRarity.Ancient ? "%AncientPortrait" : "%Portrait";
        if (card.GetNodeOrNull<TextureRect>(node) is { } portrait) portrait.Texture = texture;
#endif
    }
}

[HarmonyPatch(typeof(NInspectCardScreen), "UpdateCardDisplay")]
internal static class LibrarianInspectCardArtwork
{
    [HarmonyPriority(Priority.Last)]
    [HarmonyAfter("librarian.folio.skin")]
    private static void Postfix(NInspectCardScreen __instance)
    {
        if (__instance.GetNodeOrNull<NCard>("Card") is { Model: LibrarianRitsuCard model } card)
            LibrarianCardArtwork.ApplyInspection(card, model);
    }
}
