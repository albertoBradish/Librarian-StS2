using System.Runtime.CompilerServices;
using Godot;
using MegaCrit.Sts2.Core.Entities.Cards;

namespace Librarian.Mechanics;

// The native hit factory may start before the Spine release key. A repeated play of
// the same mutable card must never borrow the previous occurrence's world socket.
internal static class LibrarianAttackRelease
{
    private sealed record Release(long Occurrence, Vector2 Point);
    private static readonly ConditionalWeakTable<CardPlay, Release> Releases = new();
    private static bool _subscribed;

    internal static void Observe()
    {
        if (_subscribed) return;
        LibrarianSpineRuntime.VisualCue += cue =>
        {
            if (cue.Stage != LibrarianSpineCueStage.Release || cue.Socket is not { } socket ||
                cue.Play.Card.GetType().Name != "WearyIncantation") return;
            Releases.Remove(cue.Play);
            Releases.Add(cue.Play, new(cue.OccurrenceId, socket.GlobalPosition));
        };
        _subscribed = true;
    }

    internal static bool TryGet(CardPlay play, out Vector2 point)
    {
        point = default;
        if (!Releases.TryGetValue(play, out var sample) ||
            sample.Occurrence != LibrarianSpineCardExecution.Get(play).Id) return false;
        point = sample.Point;
        return true;
    }
}

public partial class LibrarianCardFlightVfx
{
    private Vector2 _wearyMuzzle;
    private float _wearyDeparture = -1;

    private float WearyTravel()
    {
        if (_wearyDeparture < 0)
        {
            if (Play is { } play && LibrarianAttackRelease.TryGet(play, out var release))
            {
                _wearyMuzzle = ToLocal(release);
                _wearyDeparture = Math.Min(Progress, .33f);
            }
            else if (Play is { } pending && Progress < .24f && LibrarianSpineRuntime.HasPendingVisual(pending))
            {
                var hand = LibrarianSpineMotionProfiles.Resolve(Card)?.Socket ?? LibrarianSpineSocket.ScreenRight;
                if (LibrarianSpineRuntime.TryGetSocket(Card.Owner.Creature, hand, out var socket))
                    _wearyMuzzle = ToLocal(socket.GlobalPosition);
                return -1;
            }
            else _wearyDeparture = Math.Min(Progress, .24f);
        }
        return Mathf.Clamp((Progress - _wearyDeparture) / (1 - _wearyDeparture), 0, 1);
    }
}
