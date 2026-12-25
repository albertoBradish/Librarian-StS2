using Godot;
using Librarian.Core;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace Librarian.Mechanics;

public partial class LibrarianCardVisualRemasterMark
{
    private string _source = "";
    private Vector2 _releaseGlobal;
    private bool _fromHand;
    private bool _passive;
    private int _donorMask;

    internal bool RenewPassive(string card, LibrarianInkMark mark)
    {
        if (_source != card || _mark != mark || !_passive) return false;
        _age = Math.Min(_age, _duration * .56f);
        return true;
    }

    internal void FinishWriting() => _age = Math.Max(_age, _duration * .82f);

    // Paired vertices allow curved strips to taper and overlap without polygon triangulation.
    private const int Samples = 22;
    private readonly Vector2[] _strip = new Vector2[Samples * 2];
    private readonly Color[] _stripColor = new Color[1];
    private static readonly int[] StripIndices = BuildStrip();
    private static readonly Color Soot = new("64263b"), Vermilion = new("ed5732"), Honey = new("ffb537"), Candle = new("fff2b5");
    private static readonly Color Deep = new("193e67"), Ocean = new("198ca6"), Aqua = new("64dfdb"), Foam = new("e0fff0");
    private static readonly Color Bark = new("4f5740"), Fern = new("5fa56c"), Sap = new("bdda82"), Bud = new("f2e7a2");
    private static readonly Color Night = new("393051"), Amethyst = new("986acc"), Lilac = new("e6caf4");

    private static int[] BuildStrip()
    {
        var indices = new int[(Samples - 1) * 6];
        for (int i = 0; i < Samples - 1; i++)
        {
            int j = i * 6, v = i * 2;
            indices[j] = v; indices[j + 1] = v + 1; indices[j + 2] = v + 2;
            indices[j + 3] = v + 1; indices[j + 4] = v + 3; indices[j + 5] = v + 2;
        }
        return indices;
    }

    internal void StartOrbSpell(string card, bool passive, LibrarianInkMark mark, OrbKind orb, Vector2 anchor, int donorMask)
    {
        _source = card;
        _passive = passive;
        _donorMask = donorMask;
        _fromHand = false;
        if (!passive && LibrarianCardMotionCatalog.ByCard.TryGetValue(card, out var route))
        {
            if (LibrarianSpineRuntime.TryGetSocket(EffectOwner.Creature, route.Motion.Socket, out var hand))
            {
                _releaseGlobal = hand.GlobalPosition;
                _fromHand = true;
            }
            else if (NCombatRoom.Instance?.GetCreatureNode(EffectOwner.Creature)?.Hitbox is { } box)
            {
                _releaseGlobal = box.GetGlobalTransform() * (box.Size * new Vector2(.5f, .48f));
                _fromHand = true;
            }
        }
        GlobalPosition = anchor;
        bool fast = LibrarianSpineIntegration.ReadSettings().Speed == LibrarianSpineSpeed.Fast;
        Restart(mark, fast ? .43f : passive ? .72f : .88f, orb);
    }

    private void InkRibbon(Vector2 a, Vector2 b, Vector2 c, Vector2 d, float start, float end,
        float radius, Color color, float alpha)
    {
        if (end - start < .004f || radius < .1f || alpha < .008f) return;
        for (int i = 0; i < Samples; i++)
        {
            float u = i / (Samples - 1f);
            float t = Mathf.Lerp(start, end, u);
            var p = a.BezierInterpolate(b, c, d, t);
            var tangent = a.BezierDerivative(b, c, d, t).Normalized();
            var normal = new Vector2(-tangent.Y, tangent.X);
            float w = radius * (.028f + .972f * Mathf.Sin(Mathf.Pi * u)) * (.73f + .44f * u);
            _strip[2 * i] = p - normal * w;
            _strip[2 * i + 1] = p + normal * w;
        }
        _stripColor[0] = Ink(color, alpha);
        RenderingServer.CanvasItemAddTriangleArray(GetCanvasItem(), StripIndices, _strip, _stripColor);
    }

    private void SettlementPulse(float t, float fade, bool reduced)
    {
        float bloom=reduced?.64f:Mathf.SmoothStep(0,.52f,t);
        float shrink=reduced?0:Mathf.SmoothStep(.49f,1,t);
        bool fire=BookmarkSource=="AncientSpark";
        bool fork=BookmarkSource=="DrawBranch";
        Color light=fire?Candle:fork?Bud:Cream;
        Color baseInk=fire?Vermilion:fork?Fern:Gold;
        for(int sign=-1;sign<=1;sign+=2)
        {
            var tip=new Vector2(sign*(43+21*bloom),-34-11*bloom);
            var root=new Vector2(sign*18,-18);
            if(fire)
            {
                // The core rises in the shader. Flecks leave it at separate angles.
                float reach=sign<0?1.14f:.83f;
                var spark=new Vector2(sign*(25+22*bloom),-26-reach*37*bloom);
                Facet(spark,spark+new Vector2(sign*4,-9*reach),2.3f,Ink(Candle,fade));
            }
            else if(fork)
            {
                InkRibbon(root,new(sign*31,-48),new(sign*55,-24),tip,shrink,1,6,baseInk,fade);
                Facet(tip+new Vector2(-sign*14,4),tip+new Vector2(sign*12,-11),7,Ink(Sap,fade));
            }
            else
            {
                var ray=Vector2.FromAngle(sign*.88f-Mathf.Pi*.5f);
                PageLeaf(ray*(33+11*bloom),new(sign*(12+7*bloom),-13),9,Cream,baseInk,fade);
            }
            float angle=sign<0?Mathf.Pi:0;
            DrawArc(Vector2.Zero,31+13*bloom-11*shrink,angle-1.17f,angle+1.07f,20,Ink(light,fade),4,true);
        }
    }

    private void DrawOrbSpell(float t, float fade, bool reduced, bool detail)
    {
        if (_mark==LibrarianInkMark.Pulse)
        {
            SettlementPulse(t,fade,reduced);
            return;
        }
        // Layout tweens move the three orb identities after a gain. Resolve the live end
        // every frame and keep the casting point fixed at the original wrist release.
        Vector2 hand = _fromHand ? ToLocal(_releaseGlobal) : Vector2.Zero;
        if (_mark is LibrarianInkMark.Ember or LibrarianInkMark.Water or LibrarianInkMark.Leaf)
        {
            float approach = reduced ? 1 : Mathf.SmoothStep(0, .46f, t);
            float arrival = reduced ? .72f : Mathf.SmoothStep(.29f, .78f, t);
            float release = reduced ? 0 : Mathf.SmoothStep(.45f, .91f, t);
            // Rise from the top of the sphere. Its center remains open for the printed value.
            float side = hand.X < 0 ? -1 : 1;
            var rim = new Vector2(12 * side, -19);
            if (_fromHand && !reduced && hand.DistanceTo(rim) > 12 && release < .996f)
                DrawConduit(hand, rim, approach, release, t, fade, detail);
            if (_source=="ImmortalSpark")
            {
                // The coal keeps a dark shell after the delivery stroke dissolves.
                float ember=reduced?.75f:Mathf.SmoothStep(.26f,.60f,t);
                float flare=reduced?.45f:Mathf.Sin(Mathf.Pi*Mathf.SmoothStep(.54f,.93f,t));
                var at=new Vector2(0,-34-12*ember);
                for(int i=-1;i<=1;i+=2)
                {
                    var edge=at+new Vector2(i*(6+4*flare),0);
                    Facet(edge+new Vector2(-11,17),edge+new Vector2(9,-22),15,Ink(new Color("231b34"),fade));
                    Facet(edge+new Vector2(-9,10),edge+new Vector2(5,-15),7,Ink(Soot,fade));
                }
                var foot=at+new Vector2(-20,9);
                var head=at+new Vector2(19,-17-17*flare);
                InkRibbon(foot,at+new Vector2(22,2),at+new Vector2(-17,-6),head,0,1,7+4*flare,Vermilion,fade);
                InkRibbon(foot,at+new Vector2(22,2),at+new Vector2(-17,-6),head,0,1,3+3*flare,Candle,fade);
                return;
            }
            if (_mark == LibrarianInkMark.Ember) DrawEmbers(side, arrival, t, fade, detail);
            else if (_mark == LibrarianInkMark.Water) DrawSpring(side, arrival, t, fade, detail);
            else DrawSprig(side, arrival, fade, detail);
            if (_source=="SpacetimeTwist")
            {
                for(int i=-1;i<=1;i+=2)
                {
                    var basePt=new Vector2(i*28,-19);
                    Facet(basePt,basePt+new Vector2(i*(10+17*arrival),-22),7,Ink(Aqua,fade));
                }
            }
            DrawCardInscription(arrival, fade, side, detail);
            return;
        }
        if (_source=="ReRead" && _mark==LibrarianInkMark.Restore)
        {
            float level=reduced?1:Mathf.SmoothStep(0,.55f,t);
            for(int i=-1;i<=1;i+=2)
            {
                var a=new Vector2(i*40,13);
                var b=new Vector2(i*40,-33);
                DrawLine(b-new Vector2(10,0),b+new Vector2(10,0),Ink(Gold,fade),3,true);
                DrawLine(a,b,Ink(Deep,fade),5,true);
                var tab=a.Lerp(b,level);
                Facet(tab+Vector2.Down*10,tab+Vector2.Up*12,9,Ink(Candle,fade));
            }
            DrawArc(Vector2.Zero,42,-2.41f,-.73f,20,Ink(Aqua,fade*level),3.8f,true);
            return;
        }
        if (_source=="SpacetimeTwist")
        {
            bool lockBeat=_mark==LibrarianInkMark.Lock;
            float pulse=reduced?.72f:Mathf.SmoothStep(0,.55f,t);
            for(int i=-1;i<=1;i+=2)
            {
                float x=i*(33+24*(lockBeat?1-pulse:pulse));
                var ink=Ink(lockBeat?Lilac:Aqua,fade);
                Facet(new(x,-28),new(x,17),6,ink);
                DrawLine(new(x,-24),new(x-i*9,-32),ink,3,true);
            }
        }
        if (_source=="DrawBranch" && _mark==LibrarianInkMark.Exchange && !reduced && _fromHand)
        {
            var d=ToLocal(_releaseGlobal);
            if (d.LengthSquared()>64*64)
                InkRibbon(d,d+Vector2.Up*25,d*.6f,d.Normalized()*33,Mathf.SmoothStep(.40f,.8f,t),
                    Mathf.SmoothStep(.09f,.52f,t),5.4f,Sap,fade);
        }
        DrawOrbChange(t, fade, reduced, detail);
        if (_donorMask != 0 && !reduced && Following is { } display)
        {
            for (int i = 0; i < 3; i++)
            {
                if ((_donorMask & (1 << i)) == 0 || display.GetOrbAnchor((OrbKind)i) is not { } anchor) continue;
                var relative=ToLocal(anchor);
                if (relative.LengthSquared()<80*80) continue;
                var radial=relative.Normalized();
                Vector2 a=relative-radial*29, d=radial*32;
                Vector2 bend = (d - a).Orthogonal().Normalized() * (i % 2 == 0 ? 37 : -37);
                var b = a.Lerp(d, .32f) + bend; var c = a.Lerp(d, .74f) + bend;
                float lead = Mathf.SmoothStep(0, .51f, t), tail = Mathf.SmoothStep(.49f, .93f, t);
                var color = (OrbKind)i switch { OrbKind.Fire => Honey, OrbKind.Tide => Aqua, _ => Sap };
                InkRibbon(a,b,c,d,tail,lead,5.5f,color,fade);
                InkRibbon(a,b + Vector2.Up*2,c,d,tail,lead,1.9f,Cream,fade);
            }
        }
    }

    private void DrawCardInscription(float open, float fade, float side, bool detail)
    {
        switch (_source)
        {
            case "BurningPages":
            case "Rekindle":
                // Two blackened folio corners lift into the flame; the returning folio falls closed.
                for (int i = -1; i <= 1; i += 2)
                {
                    var fold = new Vector2(i * 23, -17 - 6 * open);
                    var axis = new Vector2(i * (9 + 11 * open), -13 - (_source == "Rekindle" ? 4 : 13) * open);
                    PageLeaf(fold, axis, 5.2f, Soot, Honey, fade);
                    Facet(fold + axis * .56f, fold + axis * 1.1f, 2.8f, Ink(Vermilion, fade));
                }
                break;
            case "AncientSpark":
                // First flare. Additional crowns follow the actual settlements.
                for (int i = 0; i < 5; i++)
                {
                    float angle = -2.76f + i * .59f;
                    var n = Vector2.FromAngle(angle); var tangent = n.Orthogonal();
                    var root = new Vector2(0, -11) + n * 22;
                    var tip = root + n * (6 + 14 * open);
                    InkRibbon(root, root + tangent * 7, tip - n * 6, tip, 0, 1, 3.3f, Honey, fade);
                }
                break;
            case "ChannelFlow":
            case "WaterSpirit":
            case "EndlessTide":
                // ChannelFlow runs through a narrow sluice. The spirit leaves two longer flowing fins.
                for (int i = 0; i < 2; i++)
                {
                    float y = -3 - i * 8;
                    var a = new Vector2(-side * (48 + 8 * open), y);
                    var d = new Vector2(side * (25 + 11 * open), y - 19);
                    if (_source == "ChannelFlow") PageLeaf(a, new(side * 16, -9), 3, Gold, Cream, fade);
                    else InkRibbon(a, a + new Vector2(side * 7, -23), d - new Vector2(side * 28, -15), d, 0, 1, 3.6f, Aqua, fade);
                }
                break;
            case "Afforestation":
            case "SeedburialStrike":
            case "ThornBurst":
                if (_orb != OrbKind.Growth) break;
                // The planted seed splits, then a pair of shoots flank the central stem.
                for (int i = -1; i <= 1; i += 2)
                {
                    var root = new Vector2(i * 15, -16);
                    var tip = root + new Vector2(i * (9 + 13 * open), -26 * open);
                    Facet(root + new Vector2(-i * 5, 1), root + new Vector2(i * 8, -12 * open), 5, Ink(Bark, fade));
                    InkRibbon(root, root + Vector2.Up * 9, tip - new Vector2(i * 3, 2), tip, 0, 1, 2.5f, Sap, fade);
                    if (detail) Facet(tip - Vector2.Up * 1, tip + new Vector2(i * 9, -4), 3.3f, Ink(Fern, fade));
                }
                break;
            case "ReadWidely":
                PageLeaf(new(side * 24, -11), new(side * (11 + 9 * open), -17), 5, Gold, Cream, fade);
                break;
            case "RidgeWard":
                for (int i = 0; i < 3; i++)
                    PageLeaf(new Vector2(-18 + 12 * i, -21 - 5 * i), new Vector2(8, -13 - 4 * open),
                        4.4f, i == 1 ? Ocean : Deep, Aqua, fade);
                break;
            case "RingCurriculum":
                DrawArc(new(0, -22), 16 + 13 * open, -2.88f, -.32f, 24, Ink(Bud, fade), 2.2f, true);
                DrawArc(new(0, -22), 12 + 9 * open, -2.65f, -.48f, 20, Ink(Fern, fade), 2, true);
                break;
        }
    }

    private void DrawConduit(Vector2 hand, Vector2 end, float head, float tail, float t, float fade, bool detail)
    {
        int direction = hand.X < end.X ? -1 : 1;
        var distance = hand.DistanceTo(end);
        float bow = Math.Clamp(distance * .31f, 21, 76);
        Vector2 b, c;
        Color shadow, body, edge;
        switch (_mark)
        {
            case LibrarianInkMark.Ember:
                b = hand + new Vector2(direction * bow, -bow * 1.3f);
                c = end + new Vector2(direction * bow * .8f, bow * .6f);
                shadow = Soot; body = Vermilion; edge = Honey;
                break;
            case LibrarianInkMark.Water:
                b = hand + new Vector2(direction * bow * 1.75f, bow * .94f);
                c = end + new Vector2(direction * bow * 1.46f, -bow * 1.35f);
                shadow = Deep; body = Ocean; edge = Aqua;
                break;
            default:
                b = hand + new Vector2(direction * bow, -bow * .22f);
                c = end + new Vector2(direction * bow * 1.07f, -bow * .9f);
                shadow = Bark; body = Fern; edge = Sap;
                break;
        }
        float width = _source switch { "Spark" => 9.0f, "Trickle" => 7.7f, "ImmortalSpark" => 11f,
            "ReadWidely" => 5.4f, "Afforestation" => 6.1f, "AncientSpark" => 12f, _ => 7f };
        InkRibbon(hand, b, c, end, tail, head, width * 1.3f, shadow, fade * .86f);
        InkRibbon(hand, b, c, end, tail, head, width, body, fade);
        var lift = new Vector2(0, -width * .48f);
        InkRibbon(hand, b + lift, c + lift, end, tail, head, width * .4f, edge, fade);
        if (_mark == LibrarianInkMark.Water)
        {
            InkRibbon(hand, b + new Vector2(6, 8), c + new Vector2(-5, -15), end, tail, head, 1.8f, Foam, fade);
            if (detail)
                for (int i = 0; i < 3; i++)
                {
                    float u = (t * 1.5f + i * .29f) % 1;
                    if (u < tail || u > head) continue;
                    var p = hand.BezierInterpolate(b, c, end, u) + new Vector2(0, -width - 3 * i);
                    DrawCircle(p, 1.7f + i * .45f, Ink(Foam, fade * .8f));
                }
        }
        if (_mark == LibrarianInkMark.Ember && head > tail)
        {
            var tip = hand.BezierInterpolate(b, c, end, head);
            var forward = hand.BezierDerivative(b, c, end, head).Normalized();
            var cross = forward.Orthogonal();
            Facet(tip - 14 * forward, tip + 8 * forward, 5.5f, Ink(Candle, fade));
            InkRibbon(hand, b + 12 * cross, c + 18 * cross, end, tail, head, 2.5f, Honey, fade * .83f);
        }
    }

    private void DrawEmbers(float side, float open, float t, float fade, bool detail)
    {
        // A strike of flint blooms into folded flames. Two shoulders leave a hole over the number.
        bool scorched = _source is "BurningPages" or "BurnTheRiver" or "Rekindle";
        float length = _source switch { "Spark" => 54, "AncientSpark" => 76, _ => 47 };
        if (_passive) length *= .73f;
        float heat = (.12f + .88f * open) * (1 - .32f * Mathf.SmoothStep(.78f, 1, t));
        for (int i = 0; i < 3; i++)
        {
            float x = (i - 1) * 18f;
            var foot = new Vector2(x, -14 - (i == 1 ? 8 : 0));
            float height = length * (i == 1 ? 1 : i == 0 ? .69f : .55f) * heat;
            float drift = side * (7 + 6 * Mathf.Sin(5 * t + i * 1.3f)) * heat;
            var top = foot + new Vector2(drift + x * .4f, -height);
            var a = foot + new Vector2(-14 * heat, -height * .35f);
            var b = top + new Vector2(17 * heat, height * .40f);
            InkRibbon(foot, a, b, top, 0, 1, (i == 1 ? 14 : 9) * heat, Soot, fade);
            InkRibbon(foot, a, b, top, 0, 1, (i == 1 ? 11 : 7.5f) * heat, Vermilion, fade);
            InkRibbon(foot, a + new Vector2(3, 2), b, top, 0, .81f, (i == 1 ? 6 : 3.6f) * heat, Honey, fade);
            if (i == 1) InkRibbon(foot, a, b, top, .07f, .53f, 3.6f * heat, Candle, fade);
        }
        if (scorched) Facet(new(-17, -22), new(-31, -42 - 13 * open), 8, Ink(new("be7d54"), fade));
        if (!detail) return;
        for (int i = 0; i < 5; i++)
        {
            float beat = Mathf.SmoothStep(.18f + .044f * i, .82f + .025f * i, t);
            var p = new Vector2((i - 2) * (9 + 10 * beat), -18 - (24 + i % 3 * 14) * beat);
            Facet(p, p + new Vector2(side * (i % 2 == 0 ? 3 : -3), -3 - 5 * beat), 2.1f, Ink(i % 2 == 0 ? Candle : Honey, fade * (1 - .5f * beat)));
        }
    }

    private void DrawSpring(float side, float open, float t, float fade, bool detail)
    {
        float span = _source == "Trickle" ? 49 : _source == "WaterSpirit" ? 56 : 42;
        if (_passive) span *= .78f;
        // The broad, dark underside lifts, rolls its crest over, then breaks into a white lip.
        float height = .14f + .86f * open;
        Vector2 P(float x, float y) => new(x * side * span / 49, y * height - 14);
        var foot = P(-29, 8); var lip = P(22, -3); var top = P(30, -43);
        InkRibbon(foot, P(-6, 15), P(-1, -39), top, 0, 1, 11 * height, Deep, fade);
        InkRibbon(foot, P(-5, 12), P(-1, -43), top, 0, 1, 8.4f * height, Ocean, fade);
        InkRibbon(foot, P(-2, 9), P(0, -43), top, 0, 1, 3.5f * height, Aqua, fade);
        InkRibbon(top, P(54, -54), P(46, -17), P(27, -23), 0, 1, 5.4f * height, Aqua, fade);
        InkRibbon(top, P(53, -54), P(47, -20), P(28, -25), 0, 1, 2.3f * height, Foam, fade);
        InkRibbon(P(-36, 15), P(-10, 27), P(6, -8), lip, 0, 1, 3.2f, Aqua, fade);
        if (!detail) return;
        for (int i = 0; i < 4; i++)
        {
            float f = Mathf.SmoothStep(.31f + .04f * i, .95f, t);
            Vector2 drop = P(28 + (6 + 6 * i) * f, -30 - (13 + i % 2 * 10) * MathF.Sin(f * MathF.PI) + 7 * f);
            Facet(drop + new Vector2(-2 * side, 1), drop + new Vector2(2 * side, -5), 2, Ink(i % 2 == 0 ? Foam : Aqua, fade));
        }
    }

    private void DrawSprig(float side, float open, float fade, bool detail)
    {
        float height = _source is "Afforestation" or "Renewal" ? 64 : 52;
        if (_passive) height *= .78f;
        Vector2 P(float x, float y) => new(x * side, -18 + y);
        var a = P(-18, 9); var b = P(-19, -11); var c = P(18, -27); var d = P(8, -height);
        float end = .16f + .84f * open;
        InkRibbon(a, b, c, d, 0, end, 4.4f, Bark, fade);
        InkRibbon(a, b, c, d, 0, end, 2.3f, Sap, fade);
        for (int i = 0; i < 5; i++)
        {
            float u = .16f + i * .177f;
            float grow = Mathf.SmoothStep(u - .09f, u + .16f, end);
            if (grow < .01f) continue;
            var start = a.BezierInterpolate(b, c, d, u);
            float x = side * (i % 2 == 0 ? 1 : -1);
            var tip = start + new Vector2(x * (21 - i * 1.4f), -10 - i) * grow;
            var middle = start.Lerp(tip, .57f) + new Vector2(4 * x, -5) * grow;
            InkRibbon(start, start.Lerp(middle, .8f), middle, tip, 0, 1, 6 * grow, i % 2 == 0 ? Fern : Sap, fade);
            if (detail) InkRibbon(start, start, middle, tip, .07f, .92f, 1.2f, Bud, fade);
        }
    }

    private void DrawOrbChange(float t, float fade, bool reduced, bool detail)
    {
        float settle = reduced ? 1 : Mathf.SmoothStep(0, .55f, t);
        Color main = _orb == OrbKind.Fire ? Vermilion : _orb == OrbKind.Tide ? Ocean : Fern;
        Color bright = _orb == OrbKind.Fire ? Candle : _orb == OrbKind.Tide ? Foam : Bud;
        if (_mark is LibrarianInkMark.Lock or LibrarianInkMark.Unlock)
        {
            bool sealedNow = _mark == LibrarianInkMark.Lock;
            float spread = sealedNow ? 1 - settle : settle;
            for (int i = -1; i <= 1; i += 2)
            {
                float x = i * (25 + 15 * spread);
                var a = new Vector2(x * .55f, -31 - 8 * spread);
                var d = new Vector2(x * .63f, 18);
                var b = new Vector2(x * 1.66f, -22); var c = new Vector2(x * 1.6f, 9);
                InkRibbon(a, b, c, d, 0, 1, 6.8f, Night, fade);
                InkRibbon(a, b, c, d, 0, 1, 4.0f, sealedNow ? Amethyst : Gold, fade);
                Facet(a, a + new Vector2(-i * 8, -5), 3.4f, Ink(sealedNow ? Lilac : Candle, fade));
            }
            if (sealedNow)
                Facet(new(0, -40 - 7 * (1 - settle)), new(0, -24), 5.4f, Ink(Lilac, fade));
        }
        else if (_mark == LibrarianInkMark.Dim)
        {
            for (int i = -1; i <= 1; i++)
            {
                var root = new Vector2(i * 14, -21);
                var tip = root + new Vector2(i * (9 + 12 * settle), -25 - 17 * settle + 6 * i * i);
                InkRibbon(root, root + new Vector2(-4, -22), tip + new Vector2(9, 13), tip, 0, 1,
                    5.7f - settle * 2, main.Darkened(.27f), fade);
                if (detail) Facet(tip, tip + new Vector2(i * 5, -8), 2.7f, Ink(bright, fade * .83f));
            }
        }
        else
        {
            // Restoration travels upwards in two strokes; redistribution crosses the two orbits.
            bool exchange = _mark == LibrarianInkMark.Exchange;
            for (int i = -1; i <= 1; i += 2)
            {
                var a = new Vector2(i * 26, 15); var b = new Vector2(i * 52, -2);
                var c = new Vector2((exchange ? -i : i) * 38, -38);
                var d = new Vector2((exchange ? -i : i) * 8, -35 - 11 * settle);
                InkRibbon(a, b, c, d, 0, .24f + .76f * settle, 5.1f, main, fade);
                InkRibbon(a, b + Vector2.Up * 3, c, d, 0, .24f + .76f * settle, 1.9f, bright, fade);
            }
        }
    }
}
