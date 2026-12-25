using Godot;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Settings;

namespace Librarian.Mechanics;

/// <summary>One marginal illustration at the creature that received this particular block gain.</summary>
public partial class LibrarianGuardStroke : Node2D
{
    internal Player OwnerPlayer { get; init; } = null!;
    internal Control Receiver { get; init; } = null!;
    internal LibrarianGuardInk Motif { get; init; }
    internal int Sheet { get; init; }
    internal int Facing { get; init; }

    private float _age, _duration, _opacity;
    private readonly Vector2[] _patch = new Vector2[4];
    private readonly Vector2[] _line = new Vector2[14];
    private static readonly Color Paper = new("f3e2b4"), Brass = new("c69b5e"), Shadow = new("544b53");
    private static readonly Color Ember = new("e99664"), Opal = new("a8dccc"), Blue = new("5d91ab");
    private static readonly Color Moss = new("a6bc80"), Leaf = new("648e78"), Plum = new("a597ba");

    public override void _EnterTree()
    {
        LibrarianCardVfx050.Enter();
        bool fast = SaveManager.Instance.PrefsSave.FastMode == FastModeType.Fast;
        _duration = fast ? .37f : Motif == LibrarianGuardInk.Folios ? .76f : .64f;
    }
    public override void _ExitTree() => LibrarianCardVfx050.Exit();
    internal void Place()
    {
        var transform = Receiver.GetGlobalTransform();
        // The hinge stays on this beneficiary, with the illustrated face outside
        // the opaque native shield. Reflected allies open towards their own margin.
        GlobalPosition = transform * (Receiver.Size * new Vector2(Facing > 0 ? .965f : .035f,.52f));
        var parentScale = GetParent<CanvasItem>().GetGlobalTransform().Scale.Abs();
        float size = Math.Clamp(transform.Scale.Abs().X, .38f, 2f) / Math.Max(.01f,parentScale.X);
        Scale = new(Facing * size * 1.75f, size * 1.75f);
    }
    public override void _Process(double delta)
    {
        _age += (float)delta;
        if (_age >= _duration || !GodotObject.IsInstanceValid(Receiver) || !Receiver.IsInsideTree() ||
            !LibrarianCardVfx050.Enabled(OwnerPlayer))
        { QueueFree(); return; }
        Place();
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (_duration <= 0) return;
        float t = Math.Clamp(_age / _duration, 0, 1);
        var prefs = LibrarianPreferences050.Current;
        float open = prefs.ReducedMotion ? .87f : Mathf.SmoothStep(0,.52f,t);
        float slip = 1 - open;
        _opacity = (.34f + .66f * Mathf.SmoothStep(0,.12f,t)) *
            (1 - Mathf.SmoothStep(.66f,1,t)) * prefs.EffectOpacity / 100f;
        if (_opacity < .005f) return;
        bool detail = prefs.Particles && !prefs.ReducedMotion;
        switch (Motif)
        {
            case LibrarianGuardInk.MarginBrace:
                // Thumb-indexed corner of a combat notebook; the short red rule is its ruling.
                Plate(new(-15 + 7 * slip,12),new(-7,-9),new(18,-14),new(9,7),Paper);
                Plate(new(-7,-9),new(18,-14),new(17,-10),new(-8,-5),Brass);
                Stroke(new(-9,7),new(-2,1),new(3,1),new(12,-4),Ember,2.5f);
                Stroke(new(-6,-5),new(-4,-5),new(-2,-4),new(3,-7),Shadow,1.45f);
                break;
            case LibrarianGuardInk.BankedAsh:
                for (int i=0;i<3;i++)
                {
                    float y=10-8*i-5*slip*(1+i*.4f);
                    Plate(new(-15+i*3,y),new(4+i*4,y-6),new(14-i,y-3),new(-6,y+4),i==1?Shadow:Brass);
                    if (i!=2) Edge(new(-7,y+1),new(5,y-3),i==0?Ember:Paper,1.8f);
                }
                break;
            case LibrarianGuardInk.SeedHusk:
                Blade(new(-1,12),new(-5-8*slip,-13),6.4f,Leaf);
                Blade(new(0,12),new(8+8*slip,-13),6,Moss);
                Blade(new(0,8),new(2,-9),2.8f,Paper);
                Edge(new(-5,4),new(-8,-7),Brass,1.6f);
                break;
            case LibrarianGuardInk.WovenVine:
                for (int i=0;i<3;i++)
                {
                    float y=-11+8*i;
                    Stroke(new(-18,y+4+3*slip),new(-4,y-9),new(6,y+10),new(16,y-3),i==1?Moss:Leaf,3.3f);
                }
                Stroke(new(-11,13),new(-6,4),new(5,-7),new(11,-15),Brass,2.1f);
                Blade(new(7,-9),new(17,-14),2.8f,Paper);
                break;
            case LibrarianGuardInk.FloodGate:
                for (int i=0;i<3;i++)
                {
                    float x=-10+i*9, y=-13-9*slip+i%2*3;
                    Plate(new(x,y),new(x+6,y-1),new(x+3,10),new(x-3,12),i==1?Blue:Brass);
                }
                Stroke(new(-18,14),new(-8,5),new(4,18),new(18,7),Opal,2.3f);
                break;
            case LibrarianGuardInk.TidePlate:
                Plate(new(-18,-6-6*slip),new(1,-17-6*slip),new(17,-10-6*slip),new(-2,0),Blue);
                Plate(new(-16,2+7*slip),new(2,-6),new(17,-2),new(-1,11+7*slip),Opal);
                Edge(new(-13,5),new(-1,13),Brass,2.2f);
                Edge(new(0,10),new(16,0),Paper,1.7f);
                break;
            case LibrarianGuardInk.Underline:
                Stroke(new(-20,6),new(-9,10),new(2,-4),new(13+7*open,-7),Plum,3.4f);
                Stroke(new(-15,11),new(-4,12),new(7,0),new(14,-1),Brass,1.6f);
                Plate(new(3,-5),new(15,-14),new(12,-5),new(6,-1),Paper);
                break;
            case LibrarianGuardInk.Quench:
                Stroke(new(-12,12),new(-18,1),new(-3,-10),new(13,-12),Ember.Lerp(Blue,open),3.5f);
                Stroke(new(-7,14),new(-10,2),new(6,-9),new(16,-9),Opal,2.2f);
                Blade(new(5,4+3*slip),new(12,-6),3,Paper);
                if (detail) Blade(new(-16,0),new(-14,-7),1.9f,Blue);
                break;
            case LibrarianGuardInk.LeafRib:
                Stroke(new(-12,16),new(-7,4),new(4,-7),new(10,-17),Brass,2.9f);
                for (int i=0;i<3;i++)
                {
                    var root = new Vector2(-7+i*5,9-i*7);
                    Blade(root,root+new Vector2(9+4*open,-2-i),3.1f-i*.4f,Moss);
                    Blade(root,root+new Vector2(-3-3*open,-9),2.6f-i*.3f,i==1?Paper:Leaf);
                }
                break;
            case LibrarianGuardInk.Hearth:
                Stroke(new(-17,6),new(-12,15),new(2,16),new(17,3),Brass,2.5f);
                Blade(new(-8,7),new(-5,-4-4*open),3.5f,Ember);
                Blade(new(-1,9),new(5,-9-3*open),4.2f,Ember);
                Blade(new(1,7),new(4,-3),1.6f,Paper);
                if (detail) Blade(new(11,-3),new(13,-8),1.4f,Brass);
                break;
            case LibrarianGuardInk.Folios:
                int leafIndex = Math.Min(Sheet,3);
                Vector2 hinge = new(5 + 3 * leafIndex, 10 - 5 * leafIndex);
                Page(hinge + new Vector2(1, 2), 1.12f, Shadow, Brass);
                Page(hinge + new Vector2(6 - 5 * slip, -3 - 7 * slip), 1.08f, Paper, Brass);
                Stroke(hinge + new Vector2(-7,1),hinge + new Vector2(0,-1),hinge + new Vector2(4,-5),
                    hinge + new Vector2(12,-7),Shadow,1.65f);
                break;
            case LibrarianGuardInk.BookClasp:
                Plate(new(-16,-10),new(-2,-6),new(1,14+3*slip),new(-13,8),Brass);
                Plate(new(0,-6),new(15,-14),new(13,8),new(1,14),Paper);
                Stroke(new(-10,-3),new(-4,2),new(3,2),new(9,-3-7*slip),Shadow,3.2f);
                Blade(new(5,-2),new(12,-7),2.2f,Ember);
                break;
            case LibrarianGuardInk.OrbitLeaf:
                Stroke(new(-18,2),new(-20,-15),new(17,-18),new(17,-2),Blue,2.2f);
                Page(new(-1+5*open,4-5*open),.78f,Paper,Brass);
                Stroke(new(16,1),new(15,13),new(-4,18),new(-15,9),Opal,2.3f);
                break;
            case LibrarianGuardInk.CrossStitch:
                Stroke(new(-17,-10),new(-5,-10),new(3,9),new(16,12),Ember,3.1f);
                Stroke(new(-17,12),new(-4,12),new(5,-10),new(17,-10),Opal,3.1f);
                Blade(new(-2,3+2*slip),new(4,-5),2.6f,Paper);
                if (detail) { Edge(new(-12,-4),new(-6,1),Brass,1.3f); Edge(new(8,-2),new(14,-6),Blue,1.3f); }
                break;
            case LibrarianGuardInk.Tributary:
                Stroke(new(-19,5),new(-8,12),new(1,-11),new(17,-6),Blue,3.6f);
                Stroke(new(-18,10),new(-4,15),new(6,-6),new(19,-2),Opal,2.5f);
                Blade(new(3,-2),new(5,-12-3*open),2.6f,Paper);
                break;
            case LibrarianGuardInk.BrokenSeal:
                Stroke(new(-8,-12),new(-19,-11),new(-17,8),new(-3,12),Plum,3.3f);
                Stroke(new(3,12),new(17,12),new(19,-8),new(11,-10),Brass,2.5f);
                Edge(new(-3,-12-3*slip),new(2,-5),Paper,2.4f); Edge(new(2,-5),new(-2,0),Paper,2.4f);
                Blade(new(-2,0),new(6,6),2,Plum);
                break;
            case LibrarianGuardInk.Binding:
                for (int i=0;i<3;i++)
                {
                    float x=-11+9*i;
                    Stroke(new(x,-10-3*slip),new(x-6,-2),new(x+8,9),new(x+3,13),i==1?Paper:Brass,2.8f);
                }
                Edge(new(-13,6),new(14,1),Plum,1.7f);
                break;
            case LibrarianGuardInk.PairedCover:
                Page(new(2+5*slip,-1),1,Paper,Brass);
                Stroke(new(-16,-4),new(-3,2),new(-8,10),new(5,13),Plum,2.5f);
                Blade(new(2,11),new(11,15),2.6f,Brass);
                break;
        }
    }

    private void Page(Vector2 origin, float size, Color face, Color trim)
    {
        var a=origin+new Vector2(-14,0)*size; var b=origin+new Vector2(8,-12)*size;
        var c=origin+new Vector2(16,-3)*size; var d=origin+new Vector2(-10,11)*size;
        Plate(a,b,c,d,face);
        Edge(d,c,trim,2.8f);
        Edge(a+new Vector2(4,1),b+new Vector2(-1,3),Shadow,1.5f);
    }
    private void Plate(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color color)
    {
        _patch[0]=a; _patch[1]=b; _patch[2]=c; _patch[3]=d;
        DrawColoredPolygon(_patch,new Color(color,_opacity));
    }
    private void Blade(Vector2 root, Vector2 tip, float width, Color color)
    {
        var normal = (tip-root).Orthogonal().Normalized()*width;
        Plate(root,root.Lerp(tip,.43f)+normal,tip,root.Lerp(tip,.56f)-normal,color);
    }
    private void Stroke(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color color, float width)
    {
        for (int i=0;i<_line.Length;i++) _line[i]=a.BezierInterpolate(b,c,d,i/(float)(_line.Length-1));
        DrawPolyline(_line,new Color(color,_opacity),width,true);
    }
    private void Edge(Vector2 a, Vector2 b, Color color, float width) =>
        DrawLine(a,b,new Color(color,_opacity),width,true);
}
