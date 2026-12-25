using Godot;

namespace Librarian.Mechanics;

public partial class LibrarianCardFlightVfx
{
    private enum Stroke { None, Blade, Proof, Tab, Spread, Quill, LoosePage, Ash, Needle, Root, Char, Seed, Steam, Hammer, BorrowedFire, Bite, FolioFire, Momentum, Stored }
    private Stroke? _cardStroke;
    private readonly Vector2[] _cardRibbon = new Vector2[22];
    private readonly Vector2[] _cardLeaf = new Vector2[4];
    private static readonly Color CoalFace = new("533c40"), CoalEdge = new("985448"), EmberEdge = new("f6af75");
    private static readonly Color ClaspShadow = new("5c4241"), ClaspCopper = new("ae7760"), ClaspRim = new("f0c08b");
    private static readonly Color FoldShadow = new("604b46"), PageRim = new("e1c39b");

    private Stroke CardStroke => _cardStroke ??= Card.GetType().Name switch
    {
        "LibrarianStrike" => Stroke.Blade, "WaveStrike" => Stroke.Proof, "ScatteredFlames" => Stroke.Tab,
        "CombatNotes" => Stroke.Spread, "WearyIncantation" => Stroke.Quill, "FlyingPages" => Stroke.LoosePage,
        "AshenBlow" => Stroke.Ash, "GapNeedle" => Stroke.Needle, "Rootbind" => Stroke.Root,
        "BurnRoots" => Stroke.Char, "SeedburialStrike" => Stroke.Seed, "SteamBlast" => Stroke.Steam,
        "EmberReckoning" => Stroke.Hammer, "OverloadBurn" => Stroke.BorrowedFire, "Bookworm" => Stroke.Bite,
        "BookBurning" => Stroke.FolioFire, "FireInscription" => Stroke.Momentum, "TreeRingBurst" => Stroke.Stored,
        _ => Stroke.None
    };
    internal bool HasVisualRemasterFlight => CardStroke != Stroke.None;

    internal float PrintedTail => CardStroke switch
    {
        Stroke.FolioFire => PassNumber >= 3 ? .82f : .56f,
        Stroke.Quill or Stroke.Root or Stroke.Steam => .64f,
        Stroke.Hammer or Stroke.Ash or Stroke.Char or Stroke.Stored => .57f,
        Stroke.Tab or Stroke.Proof or Stroke.LoosePage => .39f,
        _ => .48f
    };

    internal bool TryDrawVisualRemasterFlight(float alpha, bool reducedMotion, bool particles)
    {
        var stroke = CardStroke;
        if (stroke == Stroke.None) return false;
        float u = Unit;
        Vector2 end = PrintedEndpoint(stroke, u);
        Vector2 aim = end.LengthSquared() > .001f ? end.Normalized() : Vector2.Right;
        if (HasContact)
        {
            float t = Mathf.Clamp(_contactAge / PrintedTail, 0, 1);
            DrawEngravedImpact(stroke, end, aim, u, t, reducedMotion, particles, alpha);
        }
        else if (!reducedMotion)
        {
            float t = stroke == Stroke.Quill ? WearyTravel() : Progress;
            DrawEngravedFlight(stroke, aim, u, t, particles, alpha);
        }
        return true;
    }

    private Vector2 PrintedEndpoint(Stroke stroke, float u) => stroke == Stroke.Bite
        ? _end + Vector2.Up * Math.Clamp(TargetDesignSize.Y * .32f, 10, 58) * u : _end;

    private Vector2 PrintedPoint(Stroke stroke, float t, float u)
    {
        // The card preview occupies the upper centre of the field. Seat the hammer
        // below it for the traverse, then take the high part of its swing at the selected foe.
        if (stroke == Stroke.Hammer)
        {
            const float apexTime = .82f;
            Vector2 end = PrintedEndpoint(stroke, u);
            float reach = Math.Min(36*u,Math.Abs(end.X)*.12f);
            Vector2 axis = end.X >= 0 ? Vector2.Right : Vector2.Left;
            Vector2 seat = end + axis*reach;
            Vector2 apex = seat + Vector2.Up*65*u;
            if (t <= apexTime)
                return Vector2.Zero.BezierInterpolate(end*.29f+Vector2.Down*91*u,
                    seat+Vector2.Down*111*u, apex, t/apexTime);
            float fall = (t-apexTime)/(1-apexTime);
            return apex.BezierInterpolate(apex+Vector2.Up*7*u, end+Vector2.Up*49*u, end, fall);
        }
        float arc = stroke switch
        {
            Stroke.Root => -4, Stroke.Char => -41, Stroke.Stored => -13,
            Stroke.LoosePage => 35 + (FolioOrdinal % 3) * 32, Stroke.Seed => -47,
            Stroke.Steam => 62, Stroke.Ash => 34,
            Stroke.Bite => -28, Stroke.Needle => 30, Stroke.Proof => FolioOrdinal % 2 == 0 ? 48 : 4,
            Stroke.Tab => 34 + (FolioOrdinal % 3) * 12, Stroke.Quill => 80, _ => 55
        };
        Vector2 from = stroke == Stroke.Quill ? _wearyMuzzle : Vector2.Zero;
        return from.Lerp(PrintedEndpoint(stroke, u), t) + Vector2.Down * (Mathf.Sin(t * Mathf.Pi) * arc * u);
    }

    private static readonly Color Charcoal = new("554345"), Bark = new("8e6351"), Cinder = new("f08b4e"), HotPith = new("ffdc9c");

    private void DrawCharredBranch(Vector2 head, Vector2 d, Vector2 n, float u, bool detail, float alpha)
    {
        Vector2 At(float x, float y) => head + (d * x + n * y) * u;
        // The split fork is still joined at the heel. Its luminous pith stops on the two raw cuts.
        Panel(At(-38,7),At(-26,1),At(-12,0),At(-14,4),A(Charcoal,alpha));
        Panel(At(-15,1),At(-9,-1),At(-4,-14),At(-11,-10),A(Bark,alpha));
        Panel(At(-14,4),At(-12,-1),At(9,-5),At(4,0),A(Bark,alpha));
        DrawLine(At(-30,4),At(-14,2),A(Cinder,alpha*.92f),1.65f*u,true);
        DrawLine(At(-14,2),At(4,-2),A(Cinder,alpha),2f*u,true);
        DrawLine(At(-10,-8),At(-5,-13),A(HotPith,alpha),1.75f*u,true);
        DrawLine(At(4,0),At(9,-5),A(HotPith,alpha),1.9f*u,true);
        if (detail)
            PrintedFacet(At(-40,7),At(-48,9),n*1.2f*u,A(Bark,alpha*.75f));
    }

    private void SnapCharredBranch(Vector2 center, Vector2 d, Vector2 n, float u, float opening, bool detail, float alpha)
    {
        Vector2 left = center - d * (2 + 5 * opening) * u;
        Vector2 right = center + d * (1 + 3 * opening) * u;
        Vector2 Back(float x, float y) => left + (d * x + n * y) * u;
        Vector2 split = d.Rotated(-.4f - .47f * opening), cross = new(-split.Y, split.X);
        Vector2 Front(float x, float y) => right + (split * x + cross * y) * u;
        // Leave clear space between the glowing fractures as the second half tips away.
        Panel(Back(-26,7),Back(-15,-1),Back(-2,-3),Back(0,1),A(Charcoal,alpha));
        Panel(Back(-15,-1),Back(-5,-11),Back(-6,-5),Back(-10,-1),A(Bark,alpha));
        Panel(Front(0,0),Front(4,-3),Front(20,-2),Front(13,2),A(Bark,alpha));
        DrawLine(Back(-20,3),Back(-4,0),A(Cinder,alpha),1.65f*u,true);
        DrawLine(Back(-2,-3),Back(0,1),A(HotPith,alpha),2.2f*u,true);
        DrawLine(Front(0,0),Front(4,-3),A(HotPith,alpha),2.2f*u,true);
        DrawLine(Front(6,-1),Front(14,-1),A(Cinder,alpha*.83f),1.35f*u,true);
        if (detail)
        {
            Vector2 chip = center - d * (1 + 3 * opening) * u - n * (6 + 8 * opening) * u;
            PrintedFacet(chip, chip + (d * 3 - n * 5) * u, d * 1.7f * u, A(Cinder,alpha));
        }
    }

    private void DrawFireObject(Stroke stroke, Vector2 head, Vector2 d, Vector2 n, float u, float p, bool detail, float alpha)
    {
        Vector2 At(float x, float y) => head + (d * x + n * y) * u;
        if (stroke == Stroke.Ash)
        {
            // A live ember between two slabs of carbon. The front plane stays black;
            // its long torn fissure carries enough heat to survive a dark room.
            Vector2 tail = At(-21,-2), shoulder = At(-12,-10), nose = At(8,-4);
            Vector2 heel = At(-8,9), toe = At(10,2), middle = At(-1,-.2f);
            PrintedRibbon(At(-11,1),At(-27,6),At(-36,-1),4.2f*u,A(Brick,alpha));
            PrintedRibbon(At(-12,1),At(-23,4),At(-29,0),1.7f*u,A(Coals,alpha));
            Panel(tail, shoulder, nose, middle, A(CoalFace,alpha));
            Panel(tail, middle, toe, heel, A(Brick,alpha));
            PrintedFacet(At(-18,-1),At(1,-1),n*2.5f*u,A(Coals,alpha));
            DrawLine(At(-15,-1),At(-5,1),A(Kiln,alpha),1.8f*u,true);
            DrawLine(At(-5,1),At(1,-2),A(Kiln,alpha),1.6f*u,true);
            DrawLine(At(1,-2),At(9,-1),A(Coals,alpha),1.35f*u,true);
            DrawLine(At(-5,1),At(-2,6),A(Coals,alpha),1.15f*u,true);
            if (detail)
            {
                PrintedFacet(At(-27,-3),At(-34,-5),n*1.35f*u,A(EmberEdge,alpha));
                PrintedFacet(At(-20,6),At(-27,8),n*1.05f*u,A(Kiln,alpha*.78f));
            }
            return;
        }
        if (stroke == Stroke.Hammer)
        {
            // A falling bronze book clasp. The heel stays horizontal and carries the brightest bevel.
            Vector2 down = Vector2.Down.Rotated(-.3f * (1 - p)), right = new(down.Y, -down.X);
            Vector2 Stem(float x, float y) => head + (right * x + down * y) * u;
            Panel(Stem(-2,-20),Stem(2,-20),Stem(2,-2),Stem(-2,-2),A(ClaspShadow,alpha));
            Panel(Stem(-13,-5),Stem(10,-5),Stem(12,2),Stem(-10,4),A(ClaspCopper,alpha));
            Panel(Stem(-10,4),Stem(12,2),Stem(9,7),Stem(-7,7),A(ClaspShadow,alpha));
            DrawLine(Stem(-12,-5),Stem(9,-5),A(Kiln,alpha),1.8f*u,true);
            DrawLine(Stem(1,-18),Stem(1,-5),A(ClaspRim,alpha*.78f),1.25f*u,true);
            DrawLine(Stem(-8,4),Stem(8,3),A(ClaspRim,alpha),1.65f*u,true);
            if (detail) DrawLine(Stem(-5,-6),Stem(-5,-13),A(ClaspCopper,alpha*.65f),1.2f*u,true);
            return;
        }
        if (stroke == Stroke.BorrowedFire)
        {
            DrawHookFire(head - d * 3 * u, d, n, u, alpha);
            return;
        }
        float turn = -.23f + .15f * Mathf.Sin(p * Mathf.Tau + FolioOrdinal * .67f);
        Vector2 pageAxis = d.Rotated(turn);
        SingedFold(head - d * 4 * u, pageAxis, new(-pageAxis.Y, pageAxis.X), u, .45f, detail, alpha);
    }

    private void DrawFireImprint(Stroke stroke, Vector2 center, Vector2 aim, float u, float spread, bool detail, float alpha)
    {
        Vector2 At(float x, float y) => center + new Vector2(x, y) * u;
        if (stroke == Stroke.Ash)
        {
            float wide = 20 + 22 * spread, h = 3 + 2 * (1 - spread);
            Vector2 left = At(-wide,2), step = At(-wide*.49f,-h), broken = At(-4,1), centerStep = At(3,-2),
                spur = At(wide*.48f,h*.63f), rim = At(wide,-1);
            Panel(step,At(-9,-8+spread*3),At(3,-5+spread),broken,A(CoalFace,alpha));
            Panel(broken,centerStep,spur,At(9,5),A(CoalEdge,alpha*.90f));
            DrawLine(left,step,A(CoalEdge,alpha),2.65f*u,true);
            DrawLine(step,broken,A(EmberEdge,alpha*.92f),1.5f*u,true);
            DrawLine(broken,centerStep,A(EmberEdge,alpha),1.4f*u,true);
            DrawLine(centerStep,spur,A(CoalEdge,alpha),2.55f*u,true);
            DrawLine(spur,rim,A(EmberEdge,alpha*.84f),1.15f*u,true);
            if (detail)
            {
                DrawLine(step,At(-wide*.61f,-6.8f),A(CoalEdge,alpha*.80f),1.25f*u,true);
                DrawLine(spur,At(wide*.66f,6),A(CoalEdge,alpha*.66f),1.15f*u,true);
            }
            return;
        }
        if (stroke == Stroke.Hammer)
        {
            float height = 20 + 8 * spread;
            Panel(At(-9,1),At(9,1),At(5,6),At(-5,6),A(ClaspShadow,alpha));
            DrawLine(At(-8,1),At(8,1),A(ClaspRim,alpha),1.5f*u,true);
            for (int side=-1;side<=1;side+=2)
            {
                Vector2 shoulder=At(side*(6+spread*1.5f),-height), knee=At(side*4,-1), foot=At(side*(11+5*spread),5);
                PrintedRibbon(shoulder,At(side*4,-height*.35f),knee,2.25f*u,A(ClaspCopper,alpha));
                DrawLine(shoulder+Vector2.Right*side*u,At(side*5,-6),A(ClaspRim,alpha*.9f),1.12f*u,true);
                DrawLine(knee,foot,A(ClaspCopper,alpha),1.7f*u,true);
            }
            return;
        }
        if (stroke == Stroke.BorrowedFire)
        {
            var d = aim.Rotated(-.42f); var n = new Vector2(-d.Y,d.X);
            DrawHookFire(center + d * (3+2*spread) * u,d,n,u*(.72f+.06f*spread),alpha);
            return;
        }
        Vector2 fold = aim.Rotated(-.44f + spread*.18f);
        SingedFold(center,fold,new(-fold.Y,fold.X),u*(1.02f+spread*.13f),.75f+spread*.52f,detail,alpha);
    }

    private void DrawHookFire(Vector2 tip, Vector2 d, Vector2 n, float u, float alpha)
    {
        Vector2 At(float x,float y) => tip + (d*x+n*y)*u;
        Vector2 bend=At(-8,3), shoulder=At(4,-1), hook=At(3,-5);
        PrintedRibbon(At(-22,-3),At(-15,3),bend,1.1f*u,A(CoalEdge,alpha*.76f));
        PrintedRibbon(bend,At(1,4),shoulder,1.6f*u,A(FlameCopper,alpha));
        PrintedRibbon(shoulder,At(6,-4.5f),hook,1.15f*u,A(EmberEdge,alpha));
        DrawLine(hook,At(1,-3.9f),A(EmberEdge,alpha*.74f),.95f*u,true);
    }
    private static readonly Color FlameCopper = new("d78052");

    private void SingedFold(Vector2 center, Vector2 d, Vector2 n, float u, float open, bool detail, float alpha)
    {
        // A single unfurling leaf, with its trailing corner burning back toward the caster.
        // The turn changes the exposed face and flame lengths without hiding the silhouette.
        float curl = .5f + .5f * MathF.Sin(open * 5 + FolioOrdinal * .7f);
        Vector2 P(float x, float y) => center + (d*x + n*y)*u;
        Vector2 trailing = P(-8,0), lead = P(21,-8), lifted = P(10,7);
        Vector2 crest = P(-6,-8-3*curl), inner = P(-10,-1);

        // Both sides of the fire remain attached to the receding, torn edge.
        PrintedRibbon(P(-4,0), P(-17,-12-6*curl), P(-42,-7-6*curl), 5.4f*u, A(Coals,alpha));
        PrintedRibbon(P(-5,-1), P(-18,-8-5*curl), P(-31,-7-4*curl), 2.5f*u, A(Kiln,alpha));
        PrintedRibbon(P(-5,2), P(-22,12), P(-38,8+5*curl), 5.0f*u, A(Brick,alpha));
        PrintedRibbon(P(-6,2), P(-20,10), P(-33,7+5*curl), 3.1f*u, A(Coals,alpha));
        PrintedRibbon(P(-7,2), P(-16,7), P(-27,8+3*curl), 1.5f*u, A(Parchment,alpha));

        // One continuous, slanted illuminated face. The narrow lower strip curls over.
        Panel(trailing, crest, lead, lifted, A(Parchment,alpha));
        Panel(trailing, lifted, P(13,6), P(5,10), A(PageRim,alpha));
        Panel(crest, P(-12,-8+curl), P(-9,-4), inner, A(ClaspCopper,alpha));
        DrawLine(crest,lead,A(Kiln,alpha),1.15f*u,true);
        DrawLine(P(-2,-3),P(12,-5),A(FoldShadow,alpha*.94f),1.75f*u,true);
        DrawLine(P(-3,0),P(8,-1.8f),A(FoldShadow,alpha*.90f),1.4f*u,true);
        PrintedRibbon(P(-11,-7+curl),P(-5,-2),P(2,1),1.8f*u,A(Coals,alpha));
        if (detail)
        {
            PrintedFacet(P(-27,-4),P(-35,-7+curl),n*1.45f*u,A(Kiln,alpha*.92f));
            PrintedFacet(P(-35,4),P(-42,3-2*curl),n*1.1f*u,A(Coals,alpha));
        }
    }

    private void Panel(Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color color)
    {
        _cardLeaf[0]=a; _cardLeaf[1]=b; _cardLeaf[2]=c; _cardLeaf[3]=d;
        DrawColoredPolygon(_cardLeaf,color);
    }

    private void PrintedFacet(Vector2 back, Vector2 front, Vector2 width, Color color)
    {
        Vector2 fold = back.Lerp(front, .38f);
        _cardLeaf[0] = back; _cardLeaf[1] = fold + width; _cardLeaf[2] = front; _cardLeaf[3] = fold - width * .76f;
        if (back.DistanceSquaredTo(front) > .01f && Math.Abs((front - back).Cross(width)) > .04f)
            DrawColoredPolygon(_cardLeaf, color);
    }

    private void PrintedRibbon(Vector2 start, Vector2 control, Vector2 end, float width, Color color)
    {
        Vector2 chord = end - start;
        float length = chord.Length();
        if (length < 1) return;
        Vector2 axis = chord / length;
        Vector2 normal = new(-axis.Y, axis.X);
        Vector2 handle = control - start;
        // A just-released trail can be shorter than its prescribed curl. Keep the spine advancing
        // along its own chord and open both edges across that chord so its contour cannot cross.
        control = start + axis * Math.Clamp(handle.Dot(axis), length * .10f, length * .90f)
            + normal * Math.Clamp(handle.Dot(normal), -length, length);
        width = Math.Min(width, length * .26f);
        const int last = 10;
        for (int i = 0; i <= last; i++)
        {
            float t = i / (float)last;
            Vector2 a = start.Lerp(control, t), b = control.Lerp(end, t);
            Vector2 offset = normal * (width * (.015f + Mathf.Sin(Mathf.Pi * t)));
            _cardRibbon[i] = a.Lerp(b, t) + offset;
            _cardRibbon[2 * last + 1 - i] = a.Lerp(b, t) - offset;
        }
        DrawColoredPolygon(_cardRibbon, color);
    }
}
