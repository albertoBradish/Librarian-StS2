using System.Runtime.CompilerServices;
using Godot;
using HarmonyLib;
using Librarian.LibrarianCode;
using Librarian.LibrarianCode.Cards;
using MegaCrit.Sts2.Core.Combat.History;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.ValueProps;

namespace Librarian.Mechanics;

internal enum LibrarianGuardInk
{
    None, MarginBrace, BankedAsh, SeedHusk, WovenVine, FloodGate, TidePlate, Underline,
    Quench, LeafRib, Hearth, Folios, BookClasp, OrbitLeaf, CrossStitch, Tributary,
    BrokenSeal, Binding, PairedCover
}

internal static class LibrarianGuardVfx
{
    // A card play follows the native history entry, including SharedShelter's explicit copy.
    // Four passive rules supply their own source because their native block command has no card play.
    private sealed record PassiveGrant(Player Owner, Creature Receiver, string Source);
    private static readonly AsyncLocal<PassiveGrant?> Passive = new();
    private sealed class Gain { internal int Value; }
    private static readonly ConditionalWeakTable<Creature, Gain> ActualGains = new();
    private static readonly ConditionalWeakTable<CardPlay, Gain> FolioCounts = new();
    internal static Action<string, string, Creature, decimal, Node2D>? Observer = null;

    internal static async Task<decimal> GrantPassive(Player owner, Creature receiver, int requested, string source, bool fast = false)
    {
        var previous = Passive.Value;
        Passive.Value = new(owner, receiver, source);
        try { return await CreatureCmd.GainBlock(receiver, requested, ValueProp.Unpowered, null, fast: fast); }
        finally { Passive.Value = previous; }
    }

    // Every native GainBlockInternal has already rounded and capped the value here.
    // Its synchronous history commit consumes this one readback before the game waits.
    internal static void RecordDelta(Creature receiver, int delta) =>
        ActualGains.GetOrCreateValue(receiver).Value = delta;

    [HarmonyPatch(typeof(CombatHistory), nameof(CombatHistory.BlockGained))]
    private static class OnBlockCommitted
    {
        private static void Postfix(Creature __1, CardPlay? __4)
        {
            if (!ActualGains.TryGetValue(__1, out var measured)) return;
            int actual = measured.Value;
            measured.Value = 0;
            if (actual <= 0) return;
            if (__4?.Card is ILibrarianCard)
                Show(__4.Card.Owner, __1, __4.Card.GetType().Name, actual, __4);
            else if (__4 is null && Passive.Value is { } passive && passive.Receiver == __1)
                Show(passive.Owner, __1, passive.Source, actual, null);
        }
    }

    private static LibrarianGuardInk Motif(string card) => card switch
    {
        "CombatNotes" => LibrarianGuardInk.MarginBrace,
        "QuietEmbers" => LibrarianGuardInk.BankedAsh,
        "SproutingSeed" => LibrarianGuardInk.SeedHusk,
        "VineShield" => LibrarianGuardInk.WovenVine,
        "EmberPierce" => LibrarianGuardInk.FloodGate,
        "DamBreak" => LibrarianGuardInk.TidePlate,
        "Evaporation" => LibrarianGuardInk.Underline,
        "Cooldown" => LibrarianGuardInk.Quench,
        "SproutingBulwark" => LibrarianGuardInk.LeafRib,
        "ResidualWarmth" => LibrarianGuardInk.Hearth,
        "ArchiveBulwark" => LibrarianGuardInk.Folios,
        "Ignite" => LibrarianGuardInk.BookClasp,
        "ShiftingPages" => LibrarianGuardInk.OrbitLeaf,
        "SongOfIceAndFire" => LibrarianGuardInk.CrossStitch,
        "WaterSpirit" => LibrarianGuardInk.Tributary,
        "AncientCatalog" => LibrarianGuardInk.BrokenSeal,
        "MultiplayerPlaceholderB" => LibrarianGuardInk.Binding,
        "SharedShelter" => LibrarianGuardInk.PairedCover,
        _ => LibrarianGuardInk.None
    };

    private static void Show(Player owner, Creature receiver, string card, int actual, CardPlay? play)
    {
        var motif = Motif(card);
        if (motif == LibrarianGuardInk.None) return;
        LibrarianOrbVfx.Safely(() =>
        {
            if (!LibrarianCardVfx050.Available(owner) || receiver.IsDead ||
                NCombatRoom.Instance is not { } room || room.GetCreatureNode(receiver)?.Hitbox is not { } box) return;
            if (LibrarianCardVfx050.Active >= LibrarianPreferences050.Current.EffectLimit)
            { LibrarianCardVfx050.RecordDropped(); return; }
            int sheet = motif == LibrarianGuardInk.Folios && play is not null ? FolioCounts.GetOrCreateValue(play).Value++ : 0;
            var node = new LibrarianGuardStroke { Name = "LibrarianGuardInk", OwnerPlayer = owner,
                Receiver = box, Motif = motif, Sheet = sheet, Facing = receiver == owner.Creature ? 1 : -1 };
            room.CombatVfxContainer.AddChild(node);
            node.Place();
            Observer?.Invoke(card, motif.ToString(), receiver, actual, node);
            LibrarianCardVisualRemaster.Observer?.Invoke(card, "guard-" + motif, receiver);
        });
    }
}
