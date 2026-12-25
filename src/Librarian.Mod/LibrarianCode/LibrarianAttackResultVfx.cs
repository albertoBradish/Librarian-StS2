using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Settings;

namespace Librarian.Mechanics;

/// <summary>Target-local illustrations created by confirmed status or direct-damage events.</summary>
public partial class LibrarianAttackResultVfx : Node2D
{
    private enum Result { Weariness, Roots, Bookworm, Upheaval, Tremor }

    // The selected target belongs to this execution even if a reaction displaces its pose.
    // Keep it distinct from DamageResult.Receiver, which owns the visible landing.
    private sealed class CollapseScope(CardModel card, Creature target, CollapseScope? parent) : IDisposable
    {
        internal readonly CardModel Card = card;
        internal readonly Creature Target = target;
        public void Dispose() => CurrentCollapse.Value = parent;
    }
    private static readonly AsyncLocal<CollapseScope?> CurrentCollapse = new();

    internal static IDisposable BeginCollapse(CardModel card, Creature selected)
    {
        var scope = new CollapseScope(card, selected, CurrentCollapse.Value);
        CurrentCollapse.Value = scope;
        return scope;
    }

    internal static bool TryFault(Creature receiver, Creature original, CardModel card)
    {
        var scope = CurrentCollapse.Value;
        if (scope is null || !ReferenceEquals(scope.Card, card)) return false;
        return Show(receiver, card.Owner, ReferenceEquals(scope.Target, original) ? Result.Upheaval : Result.Tremor);
    }

    internal static bool TryHostileStatus(Creature receiver, Player owner, string card) => card switch
    {
        "WearyIncantation" => Show(receiver, owner, Result.Weariness),
        "Rootbind" => Show(receiver, owner, Result.Roots),
        "Bookworm" => Show(receiver, owner, Result.Bookworm),
        _ => false
    };

    private Result _result;
    private Player _owner = null!;
    private Creature _target = null!;
    private Control _box = null!;
    private NCombatRoom _room = null!;
    private float _age, _lifetime, _radius;
    private bool OnGround => _result is Result.Upheaval or Result.Tremor;

    private static bool Show(Creature target, Player owner, Result result)
    {
        bool ground = result is Result.Upheaval or Result.Tremor;
        if (!(ground ? LibrarianCardVfx050.Enabled(owner) : LibrarianCardVfx050.Available(owner)) ||
            !ground && target.IsDead ||
            NCombatRoom.Instance is not { } room || !room.IsInsideTree() ||
            room.GetCreatureNode(target)?.Hitbox is not { } box || !box.IsInsideTree()) return false;
        if (LibrarianCardVfx050.Active >= LibrarianPreferences050.Current.EffectLimit)
        {
            LibrarianCardVfx050.RecordDropped();
            return false;
        }
        bool fast = SaveManager.Instance.PrefsSave.FastMode == FastModeType.Fast;
        float life = result switch { Result.Weariness => .91f, Result.Upheaval => .67f, Result.Tremor => .51f, _ => .72f };
        var node = new LibrarianAttackResultVfx
        {
            Name = "LibrarianAttackResult",
            _result = result, _owner = owner, _target = target, _room = room, _box = box,
            _lifetime = fast ? life * .62f : life,
            _radius = Math.Clamp(box.Size.X * .43f, 44f, 91f)
        };
        room.CombatVfxContainer.AddChild(node);
        node.Place();
        return true;
    }

    private void Place()
    {
        var transform = _box.GetGlobalTransform();
        float unit = transform.Scale.Abs().X / Math.Max(.01f, GetParent<CanvasItem>().GetGlobalTransform().Scale.Abs().X);
        Scale = Vector2.One * unit;
        GlobalPosition = transform * (_box.Size * new Vector2(.5f, OnGround ? .94f : .52f));
    }

    public override void _EnterTree() => LibrarianCardVfx050.Enter();
    public override void _ExitTree() => LibrarianCardVfx050.Exit();

    public override void _Process(double delta)
    {
        _age += (float)delta;
        if (_age >= _lifetime || !ReferenceEquals(_room, NCombatRoom.Instance) ||
            !LibrarianCardVfx050.Enabled(_owner))
        {
            QueueFree();
            return;
        }
        if (!OnGround)
        {
            if (_target.IsDead || !GodotObject.IsInstanceValid(_box) || !_box.IsInsideTree())
            {
                QueueFree();
                return;
            }
            Place();
        }
        QueueRedraw();
    }

    private static readonly Color VioletShade = new("492662"), Violet = new("a25bdb"), Orchid = new("db93fb"),
        Pearl = new("fee4ff"), Loam = new("574941"), Moss = new("708750"), Sap = new("cfdd84"),
        Russet = new("926047"), Pulp = new("f2d7a2"), Gilt = new("ffcf87"),
        Bedrock = new("51434a"), Ochre = new("af805c"), Sand = new("ebc78a");
    private readonly Vector2[] _facet = new Vector2[4];
    private readonly Vector2[] _chip = new Vector2[3];
    private const int Samples = 20;
    private readonly Vector2[] _strip = new Vector2[Samples * 2];
    private static readonly int[] Triangles = BuildStrip();
    private readonly Color[] _ink = new Color[1];
    private float _opacity;

    private static int[] BuildStrip()
    {
        var indices = new int[(Samples - 1) * 6];
        for (int i = 0; i < Samples - 1; i++)
        {
            int j = 6 * i, v = 2 * i;
            indices[j] = v; indices[j + 1] = v + 1; indices[j + 2] = v + 2;
            indices[j + 3] = v + 1; indices[j + 4] = v + 3; indices[j + 5] = v + 2;
        }
        return indices;
    }

    private void Brush(Vector2 a, Vector2 b, Vector2 c, Vector2 d, float width, Color color, float alpha = 1)
    {
        if (width < .09f || alpha < .005f) return;
        for (int i = 0; i < Samples; i++)
        {
            float t = i / (Samples - 1f);
            var p = a.BezierInterpolate(b, c, d, t);
            var normal = a.BezierDerivative(b, c, d, t).Normalized().Orthogonal();
            float w = (.05f + .95f * MathF.Sin(t * MathF.PI)) * width;
            _strip[2 * i] = p - normal * w;
            _strip[2 * i + 1] = p + normal * w;
        }
        _ink[0] = new(color, _opacity * alpha);
        RenderingServer.CanvasItemAddTriangleArray(GetCanvasItem(), Triangles, _strip, _ink);
    }

    private void Plane(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color ink)
    {
        _facet[0] = a; _facet[1] = b; _facet[2] = c; _facet[3] = d;
        DrawColoredPolygon(_facet, new Color(ink, _opacity));
    }

    private void Chip(Vector2 a, Vector2 b, Vector2 c, Color ink)
    {
        _chip[0] = a; _chip[1] = b; _chip[2] = c;
        DrawColoredPolygon(_chip, new Color(ink, _opacity));
    }

    public override void _Draw()
    {
        var prefs = LibrarianPreferences050.Current;
        float t = Math.Clamp(_age / _lifetime, 0f, 1f);
        bool reduced = prefs.ReducedMotion;
        bool detail = prefs.Particles && !reduced;
        _opacity = (1 - Mathf.SmoothStep(.57f, 1f, t)) * prefs.EffectOpacity / 100f;
        if (_opacity < .005f) return;
        float open = reduced ? .85f : Mathf.SmoothStep(0, .43f, t);
        switch (_result)
        {
            case Result.Weariness: DrawWeariness(t, open, detail, reduced); break;
            case Result.Roots: DrawShackles(open, detail); break;
            case Result.Bookworm: DrawChewedPage(open, detail); break;
            default: DrawFault(t, open, detail, reduced); break;
        }
    }

    private void DrawWeariness(float t, float open, bool detail, bool reduced)
    {
        float r = _radius * (.76f + .22f * open);
        float droop = reduced ? .72f : Mathf.SmoothStep(.23f, .77f, t);
        float rimY = -r * (.46f - .12f * droop);
        // The two halves curl over the shoulders and then sag. Leave the face open
        // while the pointer below the rim makes the weakening read downwards.
        for (int side = -1; side <= 1; side += 2)
        {
            Vector2 P(float x, float y) => new(side * x, rimY + y);
            var a = P(r * .26f, -4 - 5 * open);
            var b = P(r * .85f, -29 - 9 * open);
            var c = P(r * 1.30f, -10 + 6 * droop);
            var d = P(r * (.74f - .13f * droop), 19 + 22 * droop);
            Brush(a, b, c, d, 9.3f, VioletShade);
            Brush(a, b + Vector2.Up * 1.6f, c, d, 6.2f, Violet);
            Brush(a, b + Vector2.Up * 3, c + new Vector2(side * 1.6f, -3), d, 2.5f, Orchid);
            var hook = P(r * .91f, 8);
            var tip = P(r * (.78f - .09f * droop), 31 + 21 * droop);
            Brush(hook, P(r * .91f, 15), P(r * .61f, 23), tip, 3.5f, Orchid);
            Chip(tip, tip + new Vector2(-side * 5, -9), tip + new Vector2(side * 2, -11), Pearl);
            if (detail)
            {
                var fleck = P(r * (1.05f + .13f * open), 14 + 21 * droop);
                Chip(fleck, fleck + new Vector2(-3, -7), fleck + new Vector2(3, -9), Violet);
            }
        }
        Vector2 center = new(0, rimY - 9 + 9 * droop);
        var gem = center + new Vector2(0, 3 + 6 * droop);
        Brush(center + new Vector2(-r * .42f, -2), center + new Vector2(-r * .25f, 4), gem, gem + Vector2.Down * 4, 3f, Orchid);
        Brush(center + new Vector2(r * .42f, -2), center + new Vector2(r * .25f, 4), gem, gem + Vector2.Down * 4, 3f, Orchid);
        var bottom = gem + new Vector2(0, 13);
        Chip(gem - Vector2.Right * 7, gem + Vector2.Up * 7, bottom, Violet);
        Chip(gem + Vector2.Up * 7, gem + Vector2.Right * 6, bottom, Pearl);
    }

    private void DrawShackles(float open, bool detail)
    {
        // Two tightening roots meet at the ground. Their hooks bend back into the body.
        for (int side = -1; side <= 1; side += 2)
        {
            float r = _radius;
            Vector2 P(float x, float y) => new(side * x * r, y * r);
            var a = P(.15f, .65f); var b = P(1.25f, .76f); var c = P(.52f, .04f);
            var d = P(.97f - .35f * open, -.20f - .30f * open);
            Brush(a, b, c, d, 8, Loam);
            Brush(a, b + Vector2.Up * 4, c, d, 5.4f, Moss);
            Brush(a, b - Vector2.Right * (side * 4), c, d, 1.7f, Sap);
            var twig = P(.78f, .22f);
            Brush(twig, P(.92f, .14f), P(1.12f, -.02f), P(1.05f, -.17f - .13f * open), 3.9f, Moss);
            if (detail) Chip(P(.75f, .32f), P(.65f, .17f), P(.87f, .20f), Sap);
        }
    }

    private void DrawChewedPage(float open, bool detail)
    {
        // Only the acknowledged strength-loss event places this hollow ex-libris
        // on the creature. Its open centre echoes the actual hole in the scroll.
        var center = new Vector2(_radius * .48f, -_radius * .28f);
        float s = .68f + .32f * open;
        for (int side = -1; side <= 1; side += 2)
        {
            Vector2 P(float x, float y) => center + new Vector2(side * x * s, y * s);
            // Engraved halves close from opposite page margins. The ivory inner lips
            // are interrupted at the bite, and the lower split leaves two ink runs.
            Plane(P(2,-25),P(24,-11),P(18,-6),P(3,-17),Loam);
            Plane(P(24,-11),P(21,11),P(15,7),P(18,-6),Moss);
            Plane(P(21,11),P(4,25),P(4,16),P(15,7),Loam);
            Brush(P(3,-25),P(9,-23),P(19,-17),P(23,-12),2.7f,Gilt);
            Brush(P(18,-8),P(16,-5),P(13,-7),P(15,0),2.6f,Pulp);
            Brush(P(17,4),P(14,9),P(8,15),P(4,16),2.4f,Sap);
            Chip(P(4,16),P(9,14),P(6,25+10*open),Russet);
            if (detail)
            {
                for (int nib = 0; nib < 3; nib++)
                {
                    float x = 7 + nib * 4.8f, y = -20 + nib * 3.7f;
                    Brush(P(x,y),P(x+1,y-1),P(x+3,y-2),P(x+3.5f,y-4),1.65f,Pulp);
                }
            }
        }
    }

    private void DrawFault(float t, float open, bool detail, bool reduced)
    {
        bool primary = _result == Result.Upheaval;
        float span = Math.Clamp(_radius * (primary ? 1.27f : .83f), 35, 100);
        // A heavy central slab kicks up first, stalls under its weight, then falls.
        // The smaller native splash mutates later and gets a shorter, shallower bounce.
        float rise = Mathf.SmoothStep(0, primary ? .20f : .28f,t);
        float drop = Mathf.SmoothStep(primary ? .33f : .29f, .79f,t);
        float rebound = Mathf.Sin(Mathf.Pi * Mathf.SmoothStep(.74f,1,t));
        float lift = reduced ? .70f : .12f + .92f*rise - .80f*drop + .10f*rebound;
        int pieces = primary ? 4 : 3;
        if (primary)
        {
            float width=span*.66f, roof=12+49*lift;
            var left = new Vector2(-width, -7);
            var right = new Vector2(width, -4);
            var rear = new Vector2(-width*.59f,-roof);
            var lip = new Vector2(width*.7f,-roof*.76f);
            Plane(left,rear,lip,right,Bedrock);
            Chip(left,rear,new Vector2(-width*.17f,-11),Russet);
            Chip(rear,lip,new Vector2(-width*.17f,-11),Ochre);
            Brush(left,rear,rear,lip,3.5f,Gilt);
            Brush(lip,lip,lip.Lerp(right,.54f),right,2.2f,Sand);
        }
        for (int side = -1; side <= 1; side += 2)
        {
            Vector2 a = new(side * 4, 0), b = new(side * span * .43f, 4);
            Vector2 c = new(side * span * .66f, -4), d = new(side * span * (.79f + .28f * open), 1);
            Brush(a, b, c, d, primary ? 6.0f : 3.6f, Bedrock);
            Brush(a, b, c, d, primary ? 2.2f : 1.35f, Gilt);
        }
        for (int i = 0; i < pieces; i++)
        {
            float u = (i / (pieces - 1f) - .5f) * 2;
            float x = u * span * (.55f + .18f * open);
            float half = span * (primary ? .099f : .14f);
            float h = (primary ? 41 : 36) * (1 - .63f * Math.Abs(u)) * (i % 2 == 0 ? 1f : .82f) * lift;
            Vector2 heel = new(x - half, 1), toe = new(x + half, 2);
            Vector2 crown = new(x + u * h * .39f + 1, -h);
            Vector2 top = crown + new Vector2(half * .82f, Math.Min(4 + h * .15f, h * .55f));
            var seam = new Vector2(x + half * .12f, -2);
            Plane(heel, crown, top, toe, Bedrock);
            Chip(heel, crown, seam, Ochre);
            Chip(crown, top, seam, i % 2 == 0 ? Sand : Russet);
            Brush(heel, heel.Lerp(crown, .3f), crown, crown, 1.5f, Gilt);
            if (detail && h > 7)
            {
                var chip = crown + new Vector2(u * 8, -2 - open * (7 + i % 2 * 6));
                Chip(chip, chip + new Vector2(-2.8f, 4), chip + new Vector2(3.3f, 2), Sand);
            }
        }
    }
}
