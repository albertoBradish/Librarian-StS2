using System.Runtime.CompilerServices;
using Godot;
using Librarian.Core;
using Librarian.LibrarianCode.Cards;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Settings;

namespace Librarian.Mechanics;

internal enum LibrarianInkMark
{
    None, Ember, Water, Leaf, Lock, Unlock, Dim, Restore, Exchange, PageIn, PageOut, Bookmark,
    Quill, Thorn, Sinew, Vigor, Heal, Energy, Fault, Imbue, Wave, PageFan, Plates, Pulse
}

internal static class LibrarianCardVisualRemaster
{
    private readonly record struct Origin(string Card, bool Power);
    private sealed class OrbMarks
    {
        internal readonly LibrarianCardVisualRemasterMark?[] Cards = new LibrarianCardVisualRemasterMark?[3];
        internal readonly LibrarianCardVisualRemasterMark?[] Pulses = new LibrarianCardVisualRemasterMark?[3];
        internal readonly LibrarianCardVisualRemasterMark?[] Powers = new LibrarianCardVisualRemasterMark?[3];
    }
    private static readonly ConditionalWeakTable<LibrarianSession, OrbMarks> OrbNodes = new();
    private static readonly Dictionary<string, string> OriginNames = BuildOriginNames();
    internal static Action<string, string, Creature>? Observer = null;

    internal static bool Owns(string source) => LibrarianCardVfx050.Profiles.ContainsKey(source)
        && source is not ("FlameStrike" or "NeedleFlurry" or "TidalErosion" or "LibrarianDefend" or "LifeSymphony");
    internal static bool Owns(CardModel card) => card is ILibrarianCard && Owns(card.GetType().Name);

    private static Dictionary<string, string> BuildOriginNames()
    {
        var names = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (string name in LibrarianCardVfx050.Profiles.Keys)
            if (Owns(name)) names[name] = name;
        names["SeedburialPending"] = "SeedburialStrike";
        names["ChargedStrike"] = "TreeRingBurst";
        names["CrowdKindling"] = "MultiplayerPlaceholderA";
        names["AfterRain"] = "UnretreatingTide";
        return names;
    }

    // Only registered model IDs can claim an operation. Natural settlement, relics and other players' cards retain their own presentation.
    private static Origin? ReadOrigin(string source)
    {
        const string prefix = "LIBRARIAN-";
        int start = source.IndexOf(prefix, StringComparison.OrdinalIgnoreCase);
        if (start < 0) return null;
        string id = source[(start + prefix.Length)..].Replace("_", "", StringComparison.Ordinal);
        bool power = id.EndsWith("Power", StringComparison.OrdinalIgnoreCase);
        if (power) id = id[..^5];
        return OriginNames.TryGetValue(id, out string? card) ? new(card, power) : null;
    }

    internal static void OrbOperation(LibrarianSession session, OrbOperationResult result, int donorMask = 0) => LibrarianOrbVfx.Safely(() =>
    {
        if (result.Status != OrbOperationStatus.Applied || result.Events.Count == 0 ||
            ReadOrigin(result.Events[0].Origin.Source) is not { } origin || origin.Card == "SproutingBulwark") return;
        bool reacted = false;
        var display = LibrarianOrbPanel.GetDisplay(session);
        // Gain, switch and imbue can describe a single spell on the same orb.
        for (int i = 0; i < 3; i++)
        {
            var orb = (OrbKind)i;
            var mark = LibrarianInkMark.None;
            int priority = 0;
            foreach (var change in result.Events)
            {
                if (change.Orb != orb) continue;
                var next = OrbMark(change);
                if (next.Rank > priority) { mark = next.Mark; priority = next.Rank; }
            }
            if (mark == LibrarianInkMark.None) continue;
            if (!reacted && origin.Power && origin.Card is ("SeedburialStrike" or "ThornBurst" or "RingCurriculum" or
                "EndlessTide" or "CropRotation" or "EmberBookmark"))
            {
                React(session.Player, origin.Card);
                reacted = true;
            }
            if (origin.Card == "OverlimitForm") continue; // Its own successful unlock/imbue beat is emitted below.
            if (!LibrarianCardVfx050.Available(session.Player) || !LibrarianCardVfx050.Available(session.Player, true) ||
                display?.GetOrbAnchor(orb) is not { } anchor) continue;
            var layers = OrbNodes.GetValue(session, _ => new OrbMarks());
            var slots = origin.Power ? layers.Powers : layers.Cards;
            if (slots[i] is { } old && GodotObject.IsInstanceValid(old) && old.IsInsideTree() && !old.IsQueuedForDeletion())
            {
                if (origin.Power && old.RenewPassive(origin.Card, mark))
                {
                    Observer?.Invoke(origin.Card, $"orb-{mark}", session.Player.Creature);
                    continue;
                }
                old.FinishWriting();
            }
            slots[i] = MakeMark(session.Player.Creature, session.Player, mark, anchor, 1f, true, display, orb);
            if (slots[i] is { } spell)
            {
                spell.StartOrbSpell(origin.Card, origin.Power, mark, orb, anchor, donorMask);
                Observer?.Invoke(origin.Card, $"orb-{mark}", session.Player.Creature);
            }
        }
    });

    private static (LibrarianInkMark Mark, int Rank) OrbMark(OrbEvent e)
    {
        var element = e.Orb switch { OrbKind.Fire => LibrarianInkMark.Ember, OrbKind.Tide => LibrarianInkMark.Water, _ => LibrarianInkMark.Leaf };
        return e.Kind switch
        {
            OrbEventKind.Locked => (LibrarianInkMark.Lock, 5),
            OrbEventKind.Unlocked => (LibrarianInkMark.Unlock, 5),
            OrbEventKind.Extinguished => (LibrarianInkMark.Dim, 5),
            OrbEventKind.Lost when e.ActualAmount > 0 => (LibrarianInkMark.Dim, 4),
            OrbEventKind.ValuesRedistributed when e.BeforeValue != e.AfterValue => (LibrarianInkMark.Exchange, 4),
            OrbEventKind.Strengthened when e.ActualAmount > 0 => (LibrarianInkMark.Restore, 3),
            OrbEventKind.Gained when e.ActualAmount > 0 => (element, 3),
            OrbEventKind.Imbued => (LibrarianInkMark.Imbue, 2),
            _ => (LibrarianInkMark.None, 0)
        };
    }

    internal static void Settlement(LibrarianSession session, SettlementRequest request) => LibrarianOrbVfx.Safely(() =>
    {
        if (request.Reason == SettlementReason.NaturalEndTurn || ReadOrigin(request.Source) is not { Power: false } origin) return;
        if (origin.Card is "Reignite" or "BurnTheRiver" or "OverloadBurn" or "DrawBranch" or "ThreefoldUnity" or "MultipleEruption" or "AncientSpark")
            React(session.Player, origin.Card);
        if (origin.Card is not ("MultipleEruption" or "DrawBranch" or "AncientSpark")) return;
        if (!LibrarianCardVfx050.Available(session.Player) ||
            LibrarianOrbPanel.GetDisplay(session) is not { } display ||
            display.GetOrbAnchor(request.Orb) is not { } anchor) return;
        // Each request is observed after its actual native result. A zero-X
        // cast never reaches this path. Reuse the node on rapid repetitions.
        var slots=OrbNodes.GetValue(session,_=>new OrbMarks()).Pulses;
        int index=(int)request.Orb;
        if(slots[index] is { } prev && GodotObject.IsInstanceValid(prev) &&
            prev.IsInsideTree() && !prev.IsQueuedForDeletion())
        {
            if(prev.BookmarkSource==origin.Card)
            {
                prev.Restart(LibrarianInkMark.Pulse,Math.Min(.29f,TimedDuration()*.46f),request.Orb);
                return;
            }
            prev.FinishWriting();
        }
        slots[index]=MakeMark(session.Player.Creature,session.Player,LibrarianInkMark.Pulse,
            anchor,1f,true,display,request.Orb,origin.Card);
        slots[index]?.Restart(LibrarianInkMark.Pulse,Math.Min(.29f,TimedDuration()*.46f),request.Orb);
    });

    internal static void React(Player owner, string card) => LibrarianOrbVfx.Safely(() =>
    {
        LibrarianSpineRuntime.React(owner, card);
        Observer?.Invoke(card, "resolved-reaction", owner.Creature);
    });

    internal static void SuccessfulHeal(Player owner, string card) => LibrarianOrbVfx.Safely(() =>
    {
        React(owner, card);
        ActorMark(owner.Creature, owner, card, LibrarianInkMark.Heal, "heal");
    });

    internal static void SuccessfulEnergy(Player owner, string card) => LibrarianOrbVfx.Safely(() =>
    {
        React(owner, card);
        ActorMark(owner.Creature, owner, card, LibrarianInkMark.Energy, "energy");
    });

    internal static void WavesGained(Player owner, string? source, CardModel? card, int amount) => LibrarianOrbVfx.Safely(() =>
    {
        if (source is "OpeningTide" or "WaveCurtain" or "BuildCanal" or "DeepSeaBarrier" or "TidalMark")
        {
            int pages = source == "DeepSeaBarrier" && card is not null
                ? amount / Math.Max(1, card.DynamicVars["Waves"].IntValue) : 0;
            ActorMark(owner.Creature, owner, source, LibrarianInkMark.Wave, "waves", pages);
        }
    });

    internal static void PagesMoved(Player recipient, Player owner, string source, int drawn = 0) => LibrarianOrbVfx.Safely(() =>
        ActorMark(recipient.Creature, owner, source, LibrarianInkMark.PageFan, "pages", drawn));

    internal static bool TryStatus(PowerModel power, CardModel? source, decimal delta)
    {
        if (source is null || !Owns(source)) return false;
        if (delta == 0) return true;
        string card = source.GetType().Name, kind = power.GetType().Name;
        var mark = (card, kind) switch
        {
            ("Rootbind", "RootbindPower") or ("Bookworm", "BookwormPower") => LibrarianInkMark.Thorn,
            ("WearyIncantation", "WeakPower") => LibrarianInkMark.Quill,
            ("NourishingLife", "RegenPower") => LibrarianInkMark.Heal,
            ("EmberReckoning", "StrengthPower") or ("StudyNotes", "StrengthPower") => LibrarianInkMark.Sinew,
            ("Evaporation", "VigorPower") => LibrarianInkMark.Vigor,
            ("StudyNotes", "ThornsPower") => LibrarianInkMark.Thorn,
            ("StudyNotes", "DexterityPower") => LibrarianInkMark.Quill,
            ("DamBreak", "DexterityPower") => LibrarianInkMark.Quill,
            ("EmberPierce", "BufferPower") => LibrarianInkMark.Vigor,
            ("CropRotation", "CropRotationPower") or ("ShiftingPages", "ShiftingPagesPower")
                or ("TidalMark", "TidalMarkPower") or ("TreeRingBurst", "ChargedStrikePower") => LibrarianInkMark.Bookmark,
            // Registration marks the rule being installed. Its future payoff has a separately observed cause.
            ("EternalGrimoire", "EternalGrimoirePower") or ("PracticeMakesPerfect", "PracticeMakesPerfectPower")
                or ("ToBeContinued", "ToBeContinuedPower") or ("FuelTheFire", "FuelTheFirePower")
                or ("Sedimentation", "SedimentationPower") or ("RingCurriculum", "RingCurriculumPower")
                or ("Lifeline", "LifelinePower") or ("SpacetimeTwist", "SpacetimeTwistPower")
                or ("MultiplayerPlaceholderA", "CrowdKindlingPower") or ("BlazingChapter", "BlazingChapterPower")
                or ("EmberBookmark", "EmberBookmarkPower") or ("EndlessTide", "EndlessTidePower")
                or ("AncientCatalog", "AncientCatalogPower") or ("OverlimitForm", "OverlimitFormPower") => LibrarianInkMark.Bookmark,
            _ => LibrarianInkMark.None
        };
        if (mark != LibrarianInkMark.None && delta > 0)
            LibrarianOrbVfx.Safely(() => ActorMark(power.Owner, source.Owner, card, mark, "status"));
        return true;
    }

    private static void ActorMark(Creature target, Player owner, string source, LibrarianInkMark mark, string phase, int pages = 0)
    {
        if (!LibrarianCardVfx050.Available(owner) || target.IsDead ||
            NCombatRoom.Instance?.GetCreatureNode(target)?.Hitbox is not { } box) return;
        if (phase == "status" && source is ("WearyIncantation" or "Rootbind" or "Bookworm"))
        {
            if (LibrarianAttackResultVfx.TryHostileStatus(target, owner, source))
            {
                Observer?.Invoke(source, phase, target);
                LibrarianCardVfx050.Observer?.Invoke(phase, target, source);
            }
            return;
        }
        // Side margin leaves the face, native status feedback and damage number unobstructed.
        var margin = new Vector2(target == owner.Creature ? .20f : .72f, .62f);
        // Native power light fills the book and both hands. Give the attached rule a
        // clear silhouette just beyond the casting hand and below the uppermost orb.
        if (mark == LibrarianInkMark.Bookmark) margin = new(1.18f, .34f);
        if (mark == LibrarianInkMark.Wave) margin = new(.52f, .79f);
        if (mark == LibrarianInkMark.PageFan) margin = new(.19f, .60f);
        if (source == "StudyNotes") margin = mark switch
        {
            LibrarianInkMark.Thorn => new(.15f, .53f), LibrarianInkMark.Sinew => new(.18f, .70f), _ => new(.34f, .76f)
        };
        var anchor = box.GetGlobalTransform() * (box.Size * margin);
        float scale = mark is LibrarianInkMark.Wave or LibrarianInkMark.PageFan ? 1f
            : mark == LibrarianInkMark.Bookmark ? 2.13f : 1.46f;
        if (MakeMark(target, owner, mark, anchor, scale, bookmarkSource: source, pages: pages) is not null)
        {
            Observer?.Invoke(source, phase, target);
            LibrarianCardVfx050.Observer?.Invoke(phase, target, source);
        }
    }

    internal static bool TryResult(Creature target, Player? owner, string source, string stage, Vector2 point, out bool emitted)
    {
        emitted = false;
        if (stage == "draw") return false; // The optional legacy draw trail has its own explicit preference.
        bool pile = stage is "bottom-read" or "bottom-return";
        if (!pile && !Owns(source)) return false;
        owner ??= target.Player;
        if (owner is null) return true;
        var mark = stage switch
        {
            "bottom-read" => LibrarianInkMark.PageOut,
            "bottom-return" => LibrarianInkMark.PageIn,
            "plating" when source == "RidgeWard" => LibrarianInkMark.Plates,
            "overlimit-imbue" => LibrarianInkMark.Restore,
            "overlimit-unlock" => LibrarianInkMark.Unlock,
            "impact" when source == "EarthCollapse" => LibrarianInkMark.Fault,
            _ => LibrarianInkMark.None
        };
        if (mark == LibrarianInkMark.None) return true;
        emitted = MakeMark(target, owner, mark, point, mark == LibrarianInkMark.Plates ? 1f : pile ? 1.45f : 1.7f, stage.StartsWith("overlimit-", StringComparison.Ordinal), bookmarkSource: source) is not null;
        if (emitted) Observer?.Invoke(source, stage, target);
        return true;
    }

    private static float TimedDuration() => SaveManager.Instance.PrefsSave.FastMode == FastModeType.Fast ? .36f : .70f;

    private static LibrarianCardVisualRemasterMark? MakeMark(Creature target, Player owner, LibrarianInkMark mark,
        Vector2 position, float size, bool orb = false, LibrarianOrbDisplay? display = null,
        OrbKind anchor = OrbKind.Fire, string? bookmarkSource = null, int pages = 0)
    {
        var room = NCombatRoom.Instance;
        if (room is null || !room.IsInsideTree() || !(mark == LibrarianInkMark.Fault
            ? LibrarianCardVfx050.Enabled(owner) : LibrarianCardVfx050.Available(owner, orb))) return null;
        if (LibrarianCardVfx050.Active >= LibrarianPreferences050.Current.EffectLimit) { LibrarianCardVfx050.RecordDropped(); return null; }
        var layer = room.CombatVfxContainer;
        var node = new LibrarianCardVisualRemasterMark
        { Name = "LibrarianPrintedInk", EffectOwner = owner, OrbEffect = orb, Following = display, BookmarkSource = bookmarkSource, PageCount = pages };
        node.Restart(mark, TimedDuration(), anchor);
        layer.AddChild(node);
        node.GlobalPosition = position;
        float actorScale = (room.GetCreatureNode(target)?.Hitbox?.GetGlobalTransform().Scale.Abs().X ?? 1);
        node.Scale = Vector2.One * (Math.Clamp(actorScale, .38f, 2f) * size / Math.Max(.01f, layer.GetGlobalTransform().Scale.Abs().X));
        return node;
    }
}
