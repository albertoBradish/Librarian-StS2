using Godot;
using Librarian.Core;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace Librarian.Mechanics;

public partial class LibrarianCardVisualRemasterMark : Node2D
{
    internal Player EffectOwner { get; init; } = null!;
    internal bool OrbEffect { get; init; }
    internal LibrarianOrbDisplay? Following { get; init; }
    private LibrarianInkMark _mark;
    internal string? BookmarkSource { get; init; }
    internal int PageCount { get; init; }
    private OrbKind _orb;
    private float _age, _duration;
    private LibrarianThermalField? _wick;

    private void UpdateWick()
    {
        if (Following is null) return;
        bool corona = _mark==LibrarianInkMark.Pulse && BookmarkSource=="AncientSpark";
        if (!corona && !(_source=="ImmortalSpark" && _mark==LibrarianInkMark.Ember)) return;
        _wick ??= new(this,LibrarianThermalField.Surface.Wick,new Vector2(0,corona?-23:-32),
            corona?new Vector2(184,154):new Vector2(136,150),corona?1.73f:4.41f,1,1);
        var prefs=LibrarianPreferences050.Current;
        float t=Math.Clamp(_age/_duration,0,1);
        float charge=corona?1:Mathf.SmoothStep(.17f,.55f,t);
        _wick.Update(_age,charge,corona?t:t<.55f?-1:(t-.55f)/.45f,
            prefs.EffectOpacity/100f,prefs.ReducedMotion);
    }
    private readonly Vector2[] _facet = new Vector2[4];
    private readonly Vector2[] _stroke = new Vector2[15];
    private static readonly Color Gold = new("d6b77e"), Cream = new("f9e9c1"), Umber = new("857357");
    private static readonly Color Flame = new("e89564"), Tide = new("87c2c4"), Growth = new("b9c88b"), Violet = new("b7a8cc");

    internal void Restart(LibrarianInkMark mark, float duration, OrbKind orb)
    {
        _mark = mark; _duration = duration; _age = 0; _orb = orb;
        QueueRedraw();
    }
    public override void _EnterTree() => LibrarianCardVfx050.Enter();
    public override void _ExitTree() => LibrarianCardVfx050.Exit();
    public override void _Process(double delta)
    {
        _age += (float)delta;
        if (_age >= _duration || NCombatRoom.Instance is null || !LibrarianCardVfx050.Enabled(EffectOwner, OrbEffect)
            || OrbEffect && !LibrarianPreferences050.Current.CardEffects)
        { QueueFree(); return; }
        if (Following is { } display)
        {
            if (!GodotObject.IsInstanceValid(display) || !display.IsInsideTree() || display.GetOrbAnchor(_orb) is not { } anchor)
            { QueueFree(); return; }
            GlobalPosition = anchor;
            UpdateWick();
        }
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (_duration <= 0) return;
        var prefs = LibrarianPreferences050.Current;
        float t = Math.Clamp(_age / _duration, 0, 1);
        float spread = prefs.ReducedMotion ? .31f : 1 - Mathf.Pow(1 - t, 3);
        float fade = (1 - Mathf.SmoothStep(.61f, 1, t)) * prefs.EffectOpacity / 100f;
        if (fade < .006f) return;
        Color light = Ink(Cream, fade), gold = Ink(Gold, fade), charcoal = Ink(Umber, fade);
        var tint = Ink(_orb switch { OrbKind.Fire => Flame, OrbKind.Tide => Tide, _ => Growth }, fade);
        bool detail = prefs.Particles && !prefs.ReducedMotion;
        if (BookmarkSource == "OverlimitForm" && OrbEffect)
        {
            bool release = _mark == LibrarianInkMark.Unlock;
            float gap = release ? .06f + .79f*spread : .08f;
            float radius = release ? 17+12*spread : 33-15*spread;
            for(int side=-1;side<=1;side+=2)
            {
                float pivot=side<0?Mathf.Pi:0;
                var tone = release ? Amethyst : Candle;
                DrawArc(Vector2.Zero,radius,pivot-1.53f+gap,pivot+1.53f-gap,24,Ink(tone,fade),3.7f,true);
                Facet(new(side*(radius-2),0),new(side*(radius+8),-4),3.4f,Ink(release?Lilac:Honey,fade));
            }
            return;
        }
        if (Following is not null)
        {
            DrawOrbSpell(t, fade, prefs.ReducedMotion, detail);
            return;
        }
        // The orb's center and the label immediately below it belong to its value and status.
        Vector2 at = OrbEffect ? new Vector2(27, -20) : Vector2.Zero;
        switch (_mark)
        {
            case LibrarianInkMark.Ember:
                Flick(at, 1.8f + spread, Ink(Flame, fade), light, detail);
                break;
            case LibrarianInkMark.Water:
                for (int i = 0; i < (detail ? 2 : 1); i++)
                {
                    Vector2 p = at + new Vector2(3 * i, 4 * i);
                    Curve(p + new Vector2(-10, 3), p + new Vector2(-3, 11), p + new Vector2(7, -5 - spread * 2),
                        p + new Vector2(10, -2), i == 0 ? Ink(Tide, fade) : light, i == 0 ? 2.3f : 1.15f);
                }
                break;
            case LibrarianInkMark.Leaf:
            case LibrarianInkMark.Heal:
            case LibrarianInkMark.Thorn:
                Vector2 stem = at + new Vector2(-3, 8);
                Vector2 tip = at + new Vector2(3, -8 - 3 * spread);
                Curve(stem, at + Vector2.Left * 3, tip + Vector2.Left * 3, tip, gold, 1.6f);
                if (_mark == LibrarianInkMark.Thorn)
                {
                    Facet(at - new Vector2(2, 1), at + new Vector2(-11, -4), 2.5f, Ink(Growth, fade));
                    Facet(at + new Vector2(1, -5), at + new Vector2(7, -10), 1.9f, light);
                }
                else
                {
                    Facet(at, at + new Vector2(10, -5 - spread), 3.1f, Ink(Growth, fade));
                    Facet(at - new Vector2(2, -3), at + new Vector2(-10, -2), 2.8f, light);
                    if (_mark == LibrarianInkMark.Heal && detail)
                        Facet(tip, tip + new Vector2(3, -6), 2, Ink(Growth, fade));
                }
                break;
            case LibrarianInkMark.Lock:
            case LibrarianInkMark.Unlock:
                float opening = _mark == LibrarianInkMark.Unlock ? 2 + spread * 5 : (1 - spread) * 3;
                Color metal = _mark == LibrarianInkMark.Lock ? Ink(Violet, fade) : gold;
                Curve(at + new Vector2(-9, 0), at + new Vector2(-5, -9), at + new Vector2(0, -9), at + new Vector2(4 - opening, -4), metal, 2);
                Curve(at + new Vector2(10, 0), at + new Vector2(7, 8), at + new Vector2(1, 8), at + new Vector2(-3 + opening, 4), metal, 2);
                DrawLine(at + new Vector2(-4, 4), at + new Vector2(4 - opening, -4), light, 1.25f, true);
                break;
            case LibrarianInkMark.Dim:
                for (int i = 0; i < (detail ? 3 : 2); i++)
                {
                    Vector2 center = at + new Vector2(-8 + i * 5, 3 + 4 * spread - i * 2);
                    Facet(center + new Vector2(-3, -5), center + new Vector2(1, 2), 1.9f, i == 0 ? tint : charcoal);
                }
                break;
            case LibrarianInkMark.Restore:
            case LibrarianInkMark.Exchange:
                float bend = _mark == LibrarianInkMark.Exchange ? -1 : 1;
                Curve(at + new Vector2(-10, 6 * bend), at + new Vector2(-3, 8 * bend), at + new Vector2(4, -7 * bend),
                    at + new Vector2(10, -6 * bend), tint, 2.3f);
                Facet(at + new Vector2(4, -3 * bend), at + new Vector2(11, -8 * bend), 2.3f, light);
                if (_mark == LibrarianInkMark.Exchange)
                    Curve(at + new Vector2(5, -5), at + new Vector2(3, -10), at + new Vector2(-2, -9), at + new Vector2(-6, -3), gold, 1.3f);
                break;
            case LibrarianInkMark.PageIn:
            case LibrarianInkMark.PageOut:
                float shift = _mark == LibrarianInkMark.PageIn ? (1 - spread) * 5 : -spread * 5;
                Vector2 top = at + new Vector2(-5, -8 + shift);
                _facet[0] = top; _facet[1] = top + new Vector2(9, -1); _facet[2] = top + new Vector2(8, 12); _facet[3] = top + new Vector2(-1, 14);
                DrawColoredPolygon(_facet, Ink(Cream, fade * .84f));
                DrawLine(top + new Vector2(2, 2), top + new Vector2(1, 11), charcoal, 1.4f, true);
                DrawLine(top + new Vector2(3, 1), top + new Vector2(8, 0), light, 1.15f, true);
                float dir = _mark == LibrarianInkMark.PageOut ? -1 : 1;
                if (BookmarkSource == "FuelTheFire" && _mark==LibrarianInkMark.PageOut)
                    InkRibbon(top+new Vector2(-5,14),top+new Vector2(2,20),top+new Vector2(21,5),
                        top+new Vector2(12,-10),0,1,4,Vermilion,fade);
                Curve(at + new Vector2(2, 7), at + new Vector2(9, 8), at + new Vector2(10, -3), at + new Vector2(17, -6 * dir), gold, 1.5f);
                break;
            case LibrarianInkMark.Bookmark:
                DrawBinding(at, t, fade, prefs.ReducedMotion);
                break;
            case LibrarianInkMark.Plates:
                // The conversion power flashes only after Plating really increased.
                for (int i=0;i<3;i++)
                {
                    float set=prefs.ReducedMotion?1:Mathf.SmoothStep(.085f*i,.41f+.085f*i,t);
                    float y=57-i*18+(1-set)*18;
                    for(int side=-1;side<=1;side+=2)
                    {
                        float x=side*(76-i*9+18*(1-set));
                        _facet[0]=new(0,y+6);_facet[1]=new(x,y-12);
                        _facet[2]=new(x*.83f,y+8);_facet[3]=new(0,y+25);
                        DrawColoredPolygon(_facet,Ink(Deep.Lerp(Ocean,.68f-.2f*i),fade*.92f));
                        DrawLine(_facet[2],_facet[3],Ink(Gold,fade),4,true);
                        DrawLine(_facet[0],_facet[1],Ink(Foam,fade*(1-.55f*set)),2,true);
                    }
                }
                break;
            case LibrarianInkMark.Wave:
                DrawWaveSpell(t, fade, detail, prefs.ReducedMotion);
                break;
            case LibrarianInkMark.PageFan:
                DrawWorkingPages(t, fade, prefs.ReducedMotion);
                break;
            case LibrarianInkMark.Quill:
            case LibrarianInkMark.Sinew:
            case LibrarianInkMark.Vigor:
            case LibrarianInkMark.Energy:
                Vector2 tilt = _mark switch { LibrarianInkMark.Energy => new(7, -12), LibrarianInkMark.Sinew => new(4, -13), _ => new(11, -9) };
                Facet(at - tilt * .7f, at + tilt, _mark == LibrarianInkMark.Energy ? 4.8f : 3.3f,
                    Ink(_mark == LibrarianInkMark.Sinew ? Flame : _mark == LibrarianInkMark.Quill ? Violet : Gold, fade));
                DrawLine(at - tilt * .8f, at + tilt * .76f, light, 1.5f, true);
                if (detail && _mark != LibrarianInkMark.Energy)
                    Facet(at + new Vector2(-4, 4), at + tilt * .60f + new Vector2(-4, 1), 1.8f, gold);
                break;
            case LibrarianInkMark.Fault:
                DrawFault(spread, fade, detail);
                break;
        }
    }

    private void DrawBookmark(Vector2 at, float spread, float fade)
    {
        // A shared brass point ties the instruments to the same book. Each outer silhouette names its rule.
        Vector2 P(float x, float y) => at + new Vector2(x, y);
        Color brass = Ink(Gold, fade), paper = Ink(Cream, fade), shadow = Ink(Umber, fade);
        Color water = Ink(Tide, fade), flame = Ink(Flame, fade), leaf = Ink(Growth, fade), violet = Ink(Violet, fade);
        DrawLine(P(-3,-8),P(3,-9),brass,2.1f,true);
        switch (BookmarkSource)
        {
            case "CropRotation":
                Curve(P(-12,6),P(-12,-5),P(-1,-8),P(6,-5),leaf,2.5f);
                Facet(P(3,-5),P(10,-2),3,leaf);
                Curve(P(12,0),P(15,10),P(0,16),P(-8,9),brass,2.3f);
                Facet(P(-6,10),P(-11,5),2.5f,paper);
                break;
            case "ShiftingPages":
                Curve(P(-13,6),P(-17,-3),P(-4,-12),P(8,-9),water,2.8f);
                Facet(P(5,-9),P(13,-7),3,paper);
                Curve(P(12,-1),P(19,7),P(4,15),P(-7,11),brass,2.4f);
                break;
            case "TidalMark":
                for (int i=0; i<3; i++)
                {
                    float y=-7+6*i;
                    Curve(P(-11,y+2),P(-4,y-5),P(3,y+6),P(11,y-1),i==1?paper:water,2.2f);
                }
                break;
            case "TreeRingBurst":
                DrawArc(P(0,0),10,-2.8f,2.8f,24,brass,2.3f,true);
                DrawArc(P(0,0),6,-2.6f,2.6f,18,flame,2.0f,true);
                Facet(P(-4,6),P(8,-10),2.7f,paper);
                break;
            case "EternalGrimoire":
                Facet(P(-1,11),P(-12,-7),5,brass);
                Facet(P(0,10),P(0,-11),4.3f,paper);
                Facet(P(1,11),P(13,-7),5,brass);
                DrawLine(P(-4,9),P(4,9),shadow,1.8f,true);
                break;
            case "PracticeMakesPerfect":
                DrawLine(P(-10,8),P(11,8),brass,2.6f,true);
                for (int i = 0; i < 3; i++)
                    Facet(P(-9 + i*7,6),P(-6 + i*7,-1-i*3),2.0f,i==2?paper:brass);
                break;
            case "ToBeContinued":
                Curve(P(-8,-7),P(2,-13),P(9,-11),P(7,-3),paper,2.6f);
                DrawLine(P(7,-4),P(2,5),paper,2.4f,true);
                Facet(P(3,1),P(-4,13),3.4f,violet);
                DrawLine(P(-5,10),P(-12,7),brass,2.1f,true);
                break;
            case "FuelTheFire":
                DrawLine(P(-10,-6),P(7,-6),brass,2.2f,true);
                DrawLine(P(-11,-2),P(6,-2),paper,1.9f,true);
                Curve(P(7,-1),P(13,4),P(1,8),P(-9,8+2*spread),brass,3.3f);
                Facet(P(-4,4),P(-12,9),2.2f,flame);
                break;
            case "Sedimentation":
                Facet(P(-5,-7),P(7,-7),2.5f,paper);
                Facet(P(-9,-1),P(9,-1),2.7f,water);
                Facet(P(-13,6),P(12,6),3.0f,brass);
                break;
            case "RingCurriculum":
                DrawArc(P(0,1),9+spread,-2.5f,2.9f,24,leaf,2.2f,true);
                DrawArc(P(0,1),5.1f,-2.8f,2.4f,17,brass,1.8f,true);
                DrawLine(P(1,1),P(7,-7),paper,1.6f,true);
                break;
            case "Lifeline":
                Curve(P(-14,6),P(-6,5),P(-2,-4),P(2,-2),paper,2.1f);
                Curve(P(2,-2),P(9,-1),P(4,8),P(-1,5),brass,2.1f);
                Facet(P(1,1),P(12,-9),2.4f,leaf);
                break;
            case "SpacetimeTwist":
                Curve(P(-8,-10),P(13,-9),P(0,-1),P(-4,3),violet,3.2f);
                Curve(P(-4,3),P(-13,12),P(-1,13),P(8,9),paper,2.8f);
                DrawLine(P(-9,-10),P(8,-10),brass,1.5f,true);
                DrawLine(P(-8,11),P(8,11),brass,1.5f,true);
                break;
            case "MultiplayerPlaceholderA":
                Facet(P(-11,10),P(6,-7),2.7f,brass);
                Facet(P(12,8),P(-8,-6),2.8f,paper);
                Facet(P(0,2),P(1,-10-2*spread),3.7f,flame);
                break;
            case "BlazingChapter":
                DrawLine(P(-9,-9),P(-9,9),brass,2.6f,true);
                DrawLine(P(-9,9),P(7,10),brass,2.6f,true);
                Facet(P(-6,5),P(11,-6),3.6f,flame);
                Facet(P(-4,7),P(13,0),2.6f,paper);
                break;
            case "EmberBookmark":
                Facet(P(0,13),P(-4,-4),4.2f,brass);
                Curve(P(-4,-4),P(-9,-10),P(3,-8),P(1,-15),flame,2.65f);
                Facet(P(1,0),P(6,-8),2.1f,paper);
                break;
            case "EndlessTide":
                Curve(P(-13,6),P(-4,13),P(2,-9),P(11,-7),water,3.1f);
                Curve(P(11,-7),P(16,-4),P(9,1),P(7,-2),paper,2.1f);
                Curve(P(-7,10),P(0,14),P(3,1),P(9,4),brass,1.6f);
                break;
            case "AncientCatalog":
                DrawLine(P(-9,-6),P(-11,6),violet,2.6f,true);
                DrawLine(P(-11,6),P(-2,10),violet,2.6f,true);
                DrawLine(P(-2,10),P(9,3),brass,2.4f,true);
                DrawLine(P(9,3),P(7,-6),brass,2.4f,true);
                Facet(P(-1,6),P(2,-4),2.7f,paper);
                break;
            case "OverlimitForm":
                Facet(P(-2,9),P(-11,-9),3.7f,violet);
                Facet(P(2,9),P(12,-9),3.7f,brass);
                DrawLine(P(-7,0),P(5,3),paper,2.2f,true);
                break;
            default:
                Facet(P(0,12),P(0,-8),4.2f,brass);
                break;
        }
    }

    private void DrawFault(float spread, float fade, bool detail)
    {
        Color dark = Ink(new Color("8e795f"), fade), light = Ink(new Color("e8d5a0"), fade);
        for (int side = -1; side <= 1; side += 2)
        {
            Vector2 start = new(0, 2), seam = new(side * (8 + 12 * spread), -2), end = new(side * (15 + 24 * spread), 3);
            DrawLine(start, seam, dark, 3.4f, true); DrawLine(seam, end, light, 1.35f, true);
            for (int i = 0; i < (detail ? 3 : 1); i++)
            {
                Vector2 basePoint = seam + new Vector2(side * (5 * i - 2), -1);
                Vector2 tip = basePoint + new Vector2(side * (2 + i), -(6 + (2 - i) * 3) * (1 + .42f * spread));
                Facet(basePoint, tip, 2.8f - i * .5f, i == 1 ? light : dark);
            }
        }
    }
    private void Flick(Vector2 origin, float spread, Color tint, Color light, bool detail)
    {
        Curve(origin + new Vector2(-8, 8), origin + new Vector2(7, 1), origin - new Vector2(3, 3),
            origin + new Vector2(2, -10 - spread), tint, 2.8f);
        Facet(origin + new Vector2(-2, 5), origin + new Vector2(4, -5), 2.4f, light);
        if (detail) Facet(origin + new Vector2(6, -3), origin + new Vector2(9, -8), 1.4f, tint);
    }
    private void Facet(Vector2 back, Vector2 front, float halfWidth, Color color)
    {
        var d = (front - back).Normalized(); var n = new Vector2(-d.Y, d.X) * halfWidth;
        _facet[0] = back; _facet[1] = back.Lerp(front, .43f) + n; _facet[2] = front; _facet[3] = back.Lerp(front, .4f) - n;
        DrawColoredPolygon(_facet, color);
    }
    private void Curve(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color color, float width)
    {
        for (int i = 0; i < _stroke.Length; i++)
            _stroke[i] = a.BezierInterpolate(b, c, d, i / (float)(_stroke.Length - 1));
        DrawPolyline(_stroke, color, width, true);
    }
    private static Color Ink(Color color, float alpha) => new(color.R, color.G, color.B, alpha);
}
