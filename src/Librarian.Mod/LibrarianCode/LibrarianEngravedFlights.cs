using Godot;

namespace Librarian.Mechanics;

public partial class LibrarianCardFlightVfx
{
    private static readonly Color Midnight = new("231e39"), Parchment = new("fff1be"), GoldLeaf = new("f6bd62");
    private static readonly Color PageBlue = new("80d8d7"), BookTeal = new("267984"), Azure = new("467c99");
    private static readonly Color Amethyst = new("9b4cde"), Iris = new("ce85fa"), Moon = new("f9dcff");
    private static readonly Color Loam = new("675046"), Moss = new("72904f"), Sap = new("cce888");
    private static readonly Color Brick = new("a44843"), Coals = new("f77a42"), Kiln = new("ffd58a");
    private static readonly Color SmokeBlue = new("76a6b3"), Mist = new("c2e8eb"), VapourLight = new("f1f3d8");
    private readonly Vector2[] _ellipse = new Vector2[40];

    private static Vector2 Perp(Vector2 v) => new(-v.Y, v.X);

    // Outlines are drawn from ellipses and tapered quadratic ribbons. All coordinates are
    // in the pose's design space. No screen-sized quad, screen sample or per-frame node.
    private void Oval(Vector2 center, Vector2 d, float rx, float ry, Color ink, float alpha)
    {
        if (rx < .3f || ry < .3f || alpha < .005f) return;
        Vector2 n = Perp(d);
        for (int i = 0; i < _ellipse.Length; i++)
        {
            float theta = i * Mathf.Tau / _ellipse.Length;
            _ellipse[i] = center + d * (Mathf.Cos(theta) * rx) + n * (Mathf.Sin(theta) * ry);
        }
        DrawColoredPolygon(_ellipse, A(ink, alpha));
    }

    // A torus seen at an angle. Painting only a portion leaves a real open counter and
    // allows separate strokes to pass in front of and behind the spell.
    private void Bow(Vector2 center, Vector2 d, float rx, float ry, float start, float sweep,
        float width, Color ink, float alpha)
    {
        if (alpha < .005f || rx <= .2f || ry <= .2f) return;
        Vector2 n = Perp(d);
        for (int i = 0; i < _ellipse.Length; i++)
        {
            float angle = start + sweep * i / (_ellipse.Length - 1);
            _ellipse[i] = center + d * (rx * Mathf.Cos(angle)) + n * (ry * Mathf.Sin(angle));
        }
        DrawPolyline(_ellipse, A(ink, alpha), Math.Max(.55f, width), true);
    }

    private void Glimmer(Vector2 p, Vector2 d, float length, float width, Color c, float a)
    {
        Vector2 n = Perp(d);
        PrintedFacet(p - d * length, p + d * length, n * width, A(c, a));
        PrintedFacet(p - n * length * .6f, p + n * length * .6f, d * width * .65f, A(c, a));
    }

    private void Trail(Stroke stroke, float head, float behind, float offset, float bow,
        float width, float u, Color ink, float alpha)
    {
        float start = Math.Max(0, head - behind);
        if (head - start < .003f) return;
        Vector2 first = PrintedPoint(stroke, start, u), last = PrintedPoint(stroke, head, u);
        Vector2 normal = Perp((last - first).Normalized());
        float grow = Mathf.SmoothStep(0, .15f, head);
        Vector2 bend = PrintedPoint(stroke, (start + head) * .5f, u) + normal * (bow * u * grow);
        PrintedRibbon(first + normal * (offset * u * grow), bend, last, width * u * grow, A(ink, alpha));
    }

    private void DrawEngravedFlight(Stroke stroke, Vector2 aim, float u, float t, bool detail, float alpha)
    {
        bool gathering = t < 0;
        float p = Mathf.Clamp(t, 0, 1);
        // Give a continuous reading of the silhouette through the centre of the frame.
        p *= .74f + .26f * p;
        Vector2 h = PrintedPoint(stroke, p, u);
        Vector2 d = (PrintedPoint(stroke, Math.Min(1,p+.016f),u) -
                     PrintedPoint(stroke, Math.Max(0,p-.016f),u)).Normalized();
        if (d.LengthSquared() < .5f) d = aim;
        Vector2 n = Perp(d);
        if (stroke == Stroke.Quill)
        {
            DrawWearyWisp(h, d, u, p, gathering, detail, alpha);
            return;
        }
        float build = Mathf.Lerp(.33f,1,Mathf.SmoothStep(0,.13f,p));
        switch (stroke)
        {
            case Stroke.Blade:
                Trail(stroke,p,.26f,-4,12,7,u,GoldLeaf,alpha*.65f);
                FoldedBlade(h,d,u*build,alpha);
                break;
            case Stroke.Proof:
            {
                int mirror = FolioOrdinal % 2 == 0 ? 1 : -1;
                Trail(stroke,p,.31f,mirror*18,mirror*32,8,u,BookTeal,alpha*.83f);
                Trail(stroke,p,.22f,-mirror*5,-mirror*10,3.2f,u,PageBlue,alpha*.84f);
                ProofHook(h,d,mirror,u*build,alpha);
                break;
            }
            case Stroke.Tab:
                Trail(stroke,p,.32f,10,12,7,u,Brick,alpha*.85f);
                DrawWaxTab(h,d.Rotated(-.14f+(FolioOrdinal%2)*.26f),u*build,alpha);
                break;
            case Stroke.Spread:
                Trail(stroke,p,.27f,14,25,8,u,GoldLeaf,alpha*.75f);
                Trail(stroke,p,.24f,-16,-19,5,u,PageBlue,alpha*.75f);
                OpenQuire(h,d,u*build,.4f+Mathf.Sin(p*Mathf.Pi)*.6f,alpha);
                break;
            case Stroke.LoosePage:
                Trail(stroke,p,.23f,9,19,5,u,GoldLeaf,alpha*.7f);
                DrawLooseLeaf(h,d.Rotated(Mathf.Sin(p*5.8f+FolioOrdinal)*.56f),
                    u*build,.52f+.48f*Mathf.Abs(Mathf.Cos(p*5.8f+FolioOrdinal)),detail,alpha);
                break;
            case Stroke.Needle:
            {
                float wave=Mathf.Sin(p*Mathf.Tau);
                Trail(stroke,p,.48f,-10,34*wave+8,4.1f,u,Brick,alpha);
                Trail(stroke,p,.48f,-11,33*wave+6,1.7f,u,Coals,alpha);
                BindingNeedle(h,d,u*build,alpha);
                break;
            }
            case Stroke.Root: VineRun(stroke,h,d,u,p,detail,alpha); break;
            case Stroke.Seed:
                Trail(stroke,p,.29f,-8,-12,7,u,Moss,alpha*.72f);
                DrawWingedSeed(h,d.Rotated(-.14f+p*.72f),u*build,alpha);
                break;
            case Stroke.Bite:
                DrawPaperWorm(h,d,u*build,p,detail,alpha);
                break;
            case Stroke.Steam:
                DrawSteamColumn(h,d,u,p,detail,alpha);
                break;
            case Stroke.Momentum:
                Trail(stroke,p,.33f,0,-7,5,u,Iris,alpha*.76f);
                Trail(stroke,p,.21f,0,-3,2.5f,u,GoldLeaf,alpha*.94f);
                MomentumHead(h,d,u*build,alpha);
                break;
            case Stroke.Stored:
                DrawGrowthLance(h,d,u,p,detail,alpha);
                break;
            case Stroke.Char:
                Trail(stroke,p,.25f,-16,-26,8,u,Brick,alpha*.78f);
                Trail(stroke,p,.17f,12,18,4,u,Coals,alpha*.74f);
                DrawCharredBranch(h,d,n,u*2.55f*build,detail,alpha);
                if (detail) DrawCinders(h,d,u*build,p,alpha);
                break;
            default:
                DrawKilnFlight(stroke,h,d,u,p,build,detail,alpha);
                break;
        }
    }

    private void DrawWearyWisp(Vector2 head, Vector2 d, float u, float p, bool gathering, bool detail, float a)
    {
        Vector2 n=Perp(d);
        float shape = gathering ? .43f + .30f * Mathf.Clamp(Progress/.18f,0,1)
            : .68f + .32f * Mathf.SmoothStep(0,.17f,p);
        float v=u*shape;
        Vector2 core=head+d*3*v;
        float phase=p*8+Progress*2;
        // Three filaments exchange sides around an opaque aubergine body. A dark lower
        // hemisphere, violet middle and offset white-lilac cap keep the volume in busy rooms.
        if (!gathering)
        {
            Trail(Stroke.Quill,p,.42f,-23,-43+16*Mathf.Sin(phase),12,u,Amethyst,a*.78f);
            Trail(Stroke.Quill,p,.35f,26,42+9*Mathf.Cos(phase),10,u,Iris,a*.77f);
            Trail(Stroke.Quill,p,.27f,-12,-25,5,u,Moon,a*.8f);
        }
        Oval(core,d,49*v,37*v,Amethyst,a*.11f);
        Oval(core,d,41*v,30*v,Iris,a*.17f);
        Vector2 axis=d.Rotated(-.48f);
        Bow(core,axis,39*v,21*v,3.0f,2.9f,5*v,Iris,a*.92f);
        Oval(core,d,33*v,24*v,Midnight,a);
        Oval(core+d*2*v-n*2*v,d,29*v,21*v,Amethyst,a);
        Oval(core+d*6*v-n*7*v,d,20*v,13*v,Iris,a*.98f);
        Oval(core+d*11*v-n*11*v,d,10*v,5*v,Moon,a);
        Bow(core,axis,40*v,21*v,.06f,2.88f,5.5f*v,Moon,a);
        Bow(core,axis,36*v,17*v,.38f,1.93f,2.3f*v,Iris,a);
        if (detail)
        {
            Glimmer(core+d*18*v-n*13*v,d.Rotated(-.38f),7*v,1.9f*v,Moon,a);
            Glimmer(core-d*27*v+n*14*v,d.Rotated(.24f),4*v,1.5f*v,Iris,a);
        }
    }

    private void FoldedBlade(Vector2 h, Vector2 d, float u, float a)
    {
        d=d.Rotated(-.22f); Vector2 n=Perp(d);
        Vector2 heel=h-d*41*u+n*10*u,tip=h+d*40*u-n*12*u,crease=h-d*8*u;
        Panel(heel,h-d*16*u-n*12*u,tip,crease,A(Parchment,a));
        Panel(heel,crease,tip,h-d*10*u+n*15*u,A(GoldLeaf,a));
        DrawLine(heel,tip,A(Midnight,a*.85f),2.5f*u,true);
    }

    private void ProofHook(Vector2 h, Vector2 d, int mirror, float u, float a)
    {
        Vector2 n=Perp(d)*mirror;
        Vector2 heel=h-d*26*u-n*12*u,elbow=h-d*7*u+n*15*u,tip=h+d*30*u-n*18*u;
        PrintedRibbon(heel,heel+n*16*u,elbow,9*u,A(BookTeal,a));
        PrintedRibbon(elbow,elbow+d*15*u+n*3*u,tip,9*u,A(PageBlue,a));
        DrawLine(elbow-n*1.6f*u,tip,A(Parchment,a),2.3f*u,true);
    }

    private void DrawWaxTab(Vector2 h, Vector2 d, float u, float a)
    {
        Vector2 n=Perp(d);
        Vector2 At(float x,float y)=>h+(d*x+n*y)*u;
        Panel(At(-31,-16),At(18,-12),At(26,-3),At(-27,0),A(Parchment,a));
        Panel(At(-27,0),At(26,-3),At(19,13),At(-31,17),A(GoldLeaf,a));
        Panel(At(-32,17),At(-23,5),At(-7,3),At(-12,16),A(Brick,a));
        DrawLine(At(-14,-8),At(15,-6),A(Midnight,a*.9f),2.4f*u,true);
        Oval(At(2,0),d,12*u,11*u,Brick,a);
        Bow(At(2,0),d,8*u,7*u,.6f,3.8f,2*u,Coals,a);
        DrawLine(At(-3,3),At(6,-3),A(Parchment,a),3*u,true);
    }

    private void OpenQuire(Vector2 h, Vector2 d, float u, float open, float a)
    {
        Vector2 n=Perp(d); Vector2 At(float x,float y)=>h+(d*x+n*y)*u;
        float s=15+open*15;
        Panel(At(-34,-s*.74f),At(-7,-s),At(29,-3),At(-6,1),A(Parchment,a));
        Panel(At(-6,1),At(29,-3),At(1,s*.67f),At(-35,s),A(GoldLeaf,a));
        DrawLine(At(-28,-s*.68f),At(-2,-s*.82f),A(Azure,a),2*u,true);
        DrawLine(At(-23,s*.74f),At(-2,s*.48f),A(Brick,a*.9f),2.2f*u,true);
        DrawLine(At(-6,1),At(27,-2),A(Midnight,a),3*u,true);
    }

    private void DrawLooseLeaf(Vector2 h, Vector2 d, float u, float roll, bool lines, float a)
    {
        Vector2 n=Perp(d);
        Vector2 At(float x,float y)=>h+(d*x+n*(y*roll))*u;
        Panel(At(-30,-22),At(8,-27),At(28,8),At(-12,24),A(Parchment,a));
        Panel(At(8,-27),At(25,-20),At(34,-3),At(28,8),A(GoldLeaf,a));
        DrawLine(At(8,-26),At(28,8),A(Midnight,a*.75f),2*u,true);
        if (lines)
            for(int i=0;i<3;i++) DrawLine(At(-22+i*4,-10+i*7),At(4+i*4,-14+i*7),A(BookTeal,a*.92f),2.1f*u,true);
    }

    private void BindingNeedle(Vector2 h,Vector2 d,float u,float a)
    {
        Vector2 n=Perp(d);
        Vector2 eye=h-d*36*u;
        PrintedFacet(eye+d*2*u,h+d*46*u,n*5.3f*u,A(Azure,a));
        DrawLine(eye+d*3*u-n*1.8f*u,h+d*45*u,A(Parchment,a),2.2f*u,true);
        Bow(eye,d,9*u,5.3f*u,0,Mathf.Tau,3.8f*u,PageBlue,a);
        PrintedRibbon(eye-d*29*u+n*16*u,eye-d*11*u-n*8*u,eye+2*d*u,3.1f*u,A(Coals,a));
    }

    private void VineRun(Stroke stroke,Vector2 h,Vector2 d,float u,float p,bool detail,float a)
    {
        float length=Math.Min(p,.47f);
        for(int i=0;i<4;i++)
        {
            float lo=p-length+i*length/4,hi=lo+length/4;
            Vector2 b=PrintedPoint(stroke,lo,u),e=PrintedPoint(stroke,hi,u),n=Perp(d);
            float sign=i%2==0?1:-1;
            Vector2 curl=(b+e)/2+n*(sign*13*u);
            PrintedRibbon(b,curl,e,(3+i*1.4f)*u,A(Moss,a));
            PrintedRibbon(b+n*u,curl-n*2*u,e,2.0f*u,A(Sap,a*.83f));
            if (detail && hi-lo>.009f)
            {
                Vector2 bud=b.Lerp(e,.63f);
                PrintedFacet(bud,bud-d*11*u-n*sign*(13+i*2)*u,d*4*u,A(Sap,a));
            }
        }
        if (p>.005f)
        {
            Vector2 normal=Perp(d);
            PrintedRibbon(h-d*24*u,h-d*11*u-normal*22*u,h+d*12*u-normal*23*u,6.5f*u,A(Sap,a));
            PrintedRibbon(h-d*23*u,h-d*9*u+normal*13*u,h+d*11*u+normal*10*u,4.2f*u,A(Moss,a));
        }
    }

    private void DrawWingedSeed(Vector2 h,Vector2 d,float u,float a)
    {
        Vector2 n=Perp(d);
        PrintedRibbon(h-d*42*u-n*22*u,h-d*16*u-n*25*u,h+d*4*u,10*u,A(Sap,a));
        PrintedRibbon(h-d*36*u+n*24*u,h-d*10*u+n*17*u,h+d*4*u,7*u,A(Moss,a));
        Oval(h,d,23*u,15*u,Loam,a);
        Oval(h+d*4*u-n*3*u,d,15*u,10*u,GoldLeaf,a);
        PrintedRibbon(h-d*17*u,h-d*5*u-n*14*u,h+d*16*u,2.6f*u,A(Parchment,a));
    }

    private void DrawPaperWorm(Vector2 h,Vector2 d,float u,float p,bool detail,float a)
    {
        Vector2 n=Perp(d);
        for(int i=4;i>=0;i--)
        {
            float radius=14-i*1.6f;
            Vector2 body=h-d*i*12*u+n*(Mathf.Sin(p*11-i*.9f)*7*u);
            Oval(body,d,(radius+3)*u,radius*u,Midnight,a);
            Oval(body-n*2*u,d,(radius+1)*u,(radius-1.5f)*u,i%2==0?Moss:Sap,a);
            if(i==0)
            {
                Vector2 jaw=body+d*11*u;
                for (int side=-1;side<=1;side+=2)
                    PrintedRibbon(jaw+n*side*6*u,jaw+d*12*u+n*side*14*u,jaw+d*20*u+n*side*6*u,
                        4*u,A(Parchment,a));
                if(detail) Oval(body+d*5*u-n*5*u,d,2.8f*u,2.8f*u,Parchment,a);
            }
        }
    }

    private void DrawSteamColumn(Vector2 h,Vector2 d,float u,float p,bool detail,float a)
    {
        float swell = .10f + .90f*Mathf.SmoothStep(0,.20f,p);
        float scale = u*swell;
        Vector2 n=Perp(d);
        Vector2 P(float x,float y)=>h+(d*x+n*y)*scale;
        // The tip is the hot, narrow pressure jet; the receding column curls over itself.
        // Separate visible crescents leave real holes between the two broad vapour layers.
        Trail(Stroke.Steam,p,.37f,12,23,11.5f,u,SmokeBlue,a*.58f);
        Trail(Stroke.Steam,p,.34f,4,14,7.0f,u,Mist,a*.78f);
        float curl = MathF.Sin(p*8)*4;
        PrintedRibbon(P(-102,9),P(-78,-21+curl),P(-43,-8),11*scale,A(SmokeBlue,a*.81f));
        PrintedRibbon(P(-88,-8),P(-62,-28+curl),P(-33,-7),9*scale,A(Mist,a));
        PrintedRibbon(P(-65,5),P(-49,23+curl),P(-27,7),8*scale,A(Mist,a*.85f));
        PrintedRibbon(P(-58,-4),P(-17,-17),P(10,0),10.8f*scale,A(VapourLight,a));
        PrintedRibbon(P(-39,9),P(-3,16),P(17,1),6.7f*scale,A(Mist,a));
        PrintedRibbon(P(-29,0),P(-1,-6),P(20,-2),4.4f*scale,A(Kiln,a));
        PrintedFacet(P(-5,0),P(22,-3),n*2.1f*scale,A(Parchment,a));
        if(detail)
        {
            Vector2 plume=P(-60,-8);
            Bow(plume,d,13*scale,8*scale,3.65f,3.86f,2.6f*scale,VapourLight,a*.90f);
            PrintedRibbon(P(-93,13),P(-85,24+curl),P(-69,19),2.5f*scale,A(Mist,a*.70f));
        }
    }

    private int _momentumCount = -1;
    private int DrawnSettlements()
    {
        if (_momentumCount < 0)
            _momentumCount = LibrarianRuntime.TryGet(Card.Owner,out var session) && session is not null
                ? Math.Clamp(session.Orbs.SettlementsThisCombat,0,4) : 0;
        return _momentumCount;
    }

    private void MomentumHead(Vector2 h,Vector2 d,float u,float a)
    {
        Vector2 n=Perp(d);
        int count=DrawnSettlements();
        Vector2 P(float x,float y)=>h+(d*x+n*y)*u;
        Vector2 heel=P(-30,7),nose=P(38+count*2,-7);
        // A tapered quill that inscribes the force accumulated from earlier orb settlements.
        PrintedRibbon(heel,P(-14,-24),nose,8.5f*u,A(Amethyst,a));
        PrintedRibbon(heel,P(-11,-18),nose,4.9f*u,A(Iris,a));
        PrintedFacet(heel,nose,n*2.1f*u,A(Parchment,a));
        PrintedFacet(P(17,-3),nose,n*4.8f*u,A(GoldLeaf,a));
        for(int i=0;i<count;i++)
        {
            Vector2 stem=P(-22+9*i,6-2*i),tip=stem-d*(8-i)*u+n*(13-i)*u;
            PrintedFacet(stem,tip,n*4.0f*u,A(i%2==0?GoldLeaf:Parchment,a));
        }
    }

    private void DrawGrowthLance(Vector2 h,Vector2 d,float u,float p,bool detail,float a)
    {
        Trail(Stroke.Stored,p,.61f,-3,0,8,u,Moss,a*.88f);
        Trail(Stroke.Stored,p,.43f,0,1,3,u,Parchment,a);
        Vector2 n=Perp(d);
        for(int i=2;i>=0;i--)
        {
            Vector2 at=h-d*(13+i*13)*u;
            Bow(at,d,5*u,(13+i*3)*u,-1.36f,5.41f,3.5f*u,i==1?GoldLeaf:Sap,a*(1-i*.14f));
        }
        PrintedFacet(h-d*14*u,h+d*35*u,n*8*u,A(Sap,a));
        if(detail) DrawLine(h-d*5*u,h+d*32*u,A(Parchment,a),2.3f*u,true);
    }

    private void DrawCinders(Vector2 h,Vector2 d,float u,float p,float a)
    {
        Vector2 n=Perp(d);
        for(int i=0;i<3;i++)
        {
            float f=(p*2.2f+i*.37f)%1;
            Vector2 at=h-d*(42+f*48)*u+n*(i-1)*(6+f*16)*u;
            PrintedFacet(at,at-d*(5+f*3)*u,n*2.3f*u,A(i==1?Kiln:Coals,a*(1-f*.7f)));
        }
    }

    private void DrawKilnFlight(Stroke stroke,Vector2 h,Vector2 d,float u,float p,float build,bool detail,float a)
    {
        Vector2 n=Perp(d);
        switch(stroke)
        {
            case Stroke.Ash:
                Trail(stroke,p,.29f,4,22,12,u,CoalEdge,a*.75f);
                DrawFireObject(stroke,h,d.Rotated(-.25f+p*.46f),Perp(d.Rotated(-.25f+p*.46f)),u*2.8f*build,p,detail,a);
                if(detail) DrawCinders(h,d,u*build,p,a);
                break;
            case Stroke.Hammer:
                Trail(stroke,p,.31f,-9,-26,8,u,Brick,a*.8f);
                Trail(stroke,p,.24f,5,-11,3,u,Kiln,a*.9f);
                DrawFireObject(stroke,h,d,n,u*3.05f*build,p,detail,a);
                break;
            case Stroke.BorrowedFire:
                Trail(stroke,p,.42f,-13,-31,11,u,Brick,a*.84f);
                Trail(stroke,p,.34f,20,34,6,u,Coals,a*.94f);
                DrawFireObject(stroke,h,d,n,u*2.65f*build,p,detail,a);
                break;
            case Stroke.FolioFire:
                Trail(stroke,p,.28f,14,25,8,u,Coals,a*.8f);
                DrawFireObject(stroke,h,d,n,u*2.6f*build,p,detail,a);
                if(detail) DrawCinders(h,d,u*build,p,a);
                break;
        }
    }
}
