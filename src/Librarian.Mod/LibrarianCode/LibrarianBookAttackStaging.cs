using Godot;

namespace Librarian.Mechanics;

public partial class LibrarianCardFlightVfx
{
    private bool DrawBookAttack(float opacity, bool reduced, bool particles)
    {
        // All positions are in this hit's canvas. Zero is its captured release socket;
        // _end belongs to the recipient selected for this one native damage command.
        float u = Unit;
        float tail = Folio == FolioAction.None ? PrintedTail : FolioTail;
        float t = HasContact ? Math.Clamp(_contactAge / tail, 0, 1) : Progress;
        float a = opacity * (HasContact ? 1 - Mathf.SmoothStep(.50f, 1, t) : 1);
        bool detail = particles && !reduced;
        if (Folio is FolioAction.Fire or FolioAction.Needles or FolioAction.Tide)
        {
            if (reduced && !HasContact) return true;
            switch (Folio)
            {
                case FolioAction.Fire: CutAtTarget(t,u,a,reduced,detail,true); break;
                case FolioAction.Needles: CrossStitch(t,u,a,reduced,detail); break;
                case FolioAction.Tide: Undertow(t,u,a,reduced,detail); break;
            }
            return true;
        }
        switch (CardStroke)
        {
            case Stroke.Blade:
                if (!reduced || HasContact) CutAtTarget(t,u,a,reduced,detail,false);
                break;
            case Stroke.Proof:
                if (!reduced || HasContact) CorrectLine(t,u,a,reduced);
                break;
            case Stroke.Tab:
                if (!reduced || HasContact) Imprint(t,u,a,reduced,detail);
                break;
            case Stroke.Spread:
                if (!reduced || HasContact) RuleAcross(t,u,a,reduced);
                break;
            case Stroke.LoosePage:
                if (!reduced || HasContact) FallingLeaf(t,u,a,reduced,detail);
                break;
            case Stroke.Needle:
                if (!reduced || HasContact) FindSeam(t,u,a,reduced,detail);
                break;
            case Stroke.Momentum:
                if (!reduced || HasContact) InscribeArc(t,u,a,reduced,detail);
                break;
            case Stroke.Quill:
                if (HasContact)
                    DrawEngravedImpact(Stroke.Quill,_end,(_end-_wearyMuzzle).Normalized(),u,t,reduced,detail,opacity);
                else if (!reduced)
                {
                    float released = WearyTravel();
                    // Hold for the actual release; accelerate out of the hand, carry
                    // the cast through mid-field and compress the final few frames.
                    float swept = released < 0 ? -1 : Mathf.SmoothStep(0,1,released) * .70f + released * .30f;
                    DrawEngravedFlight(Stroke.Quill,(_end-_wearyMuzzle).Normalized(),u,swept,detail,opacity);
                }
                break;
            default: return false;
        }
        return true;
    }

    // Draw only the wet part of a brush stroke. Its edges are indexed separately so
    // even a tightly curling or nearly straight stroke can never self-triangulate.
    private const int BrushSamples = 19;
    private static readonly int[] BrushFaces = MakeBrushFaces();
    private readonly Vector2[] _attackBrush = new Vector2[BrushSamples * 2];
    private readonly Color[] _attackInk = new Color[1];

    private static int[] MakeBrushFaces()
    {
        var triangles = new int[(BrushSamples-1)*6];
        for (int i=0;i<BrushSamples-1;i++)
        {
            int j=i*6, v=i*2;
            triangles[j]=v; triangles[j+1]=v+1; triangles[j+2]=v+2;
            triangles[j+3]=v+1; triangles[j+4]=v+3; triangles[j+5]=v+2;
        }
        return triangles;
    }

    private void WriteCurve(Vector2 start, Vector2 b, Vector2 c, Vector2 end, float tail, float head,
        float halfWidth, Color color, float alpha)
    {
        if (head-tail<.004f || alpha<.007f || halfWidth<.12f) return;
        for (int i=0;i<BrushSamples;i++)
        {
            float s=i/(BrushSamples-1f), t=Mathf.Lerp(tail,head,s);
            var p=start.BezierInterpolate(b,c,end,t);
            var normal=start.BezierDerivative(b,c,end,t).Normalized().Orthogonal();
            float w=halfWidth*(.035f + .965f*Mathf.Sin(s*Mathf.Pi))*(.63f+.55f*s);
            _attackBrush[2*i]=p-normal*w;
            _attackBrush[2*i+1]=p+normal*w;
        }
        _attackInk[0]=A(color,alpha);
        RenderingServer.CanvasItemAddTriangleArray(GetCanvasItem(),BrushFaces,_attackBrush,_attackInk);
    }

    private void CutAtTarget(float t,float u,float a,bool reduced,bool detail,bool fire)
    {
        // A paper cut pivots from the book edge. The fire variant hooks upwards
        // under the target; it has a broad hot belly and a separate scorched lip.
        float facing=_end.X>=0?1:-1;
        float w=Math.Clamp(TargetDesignSize.X*.52f,47,81)*u;
        float h=Math.Clamp(TargetDesignSize.Y*.47f,42,78)*u;
        var heel=_end+new Vector2(-facing*w,-h*.87f);
        var tip=_end+new Vector2(facing*w*.92f,h*.67f);
        var b=_end+new Vector2(-facing*w*.79f,-h*.45f);
        var c=_end+new Vector2(facing*w*.12f,h*.62f);
        if (fire)
        {
            heel=_end+new Vector2(-facing*w*.94f,-h*.39f);
            b=_end+new Vector2(-facing*w*.72f,h*.98f);
            c=_end+new Vector2(facing*w*.65f,h*.35f);
            tip=_end+new Vector2(facing*w*.70f,-h);
        }
        float sweep=HasContact?1:Mathf.SmoothStep(.41f,.99f,t);
        float dry=HasContact&&!reduced?Mathf.SmoothStep(.12f,.99f,t)*.88f:0;
        if (!HasContact)
        {
            // The wrist lays down a short local counter-stroke without crossing the field.
            var start=new Vector2(-facing*20,16)*u;
            WriteCurve(start,start+Vector2.Up*28*u,new Vector2(facing*6,-27)*u,new Vector2(facing*26,-18)*u,
                Mathf.SmoothStep(.43f,.85f,t),Mathf.SmoothStep(0,.34f,t),4.3f*u,fire?Coals:Parchment,a*.88f);
        }
        WriteCurve(heel,b,c,tip,dry,sweep,(fire?15:9)*u,fire?Brick:Midnight,a);
        WriteCurve(heel,b+Vector2.Up*3*u,c+Vector2.Up*3*u,tip,dry,sweep,(fire?10:5.8f)*u,fire?Coals:Parchment,a);
        WriteCurve(heel,b+Vector2.Up*5*u,c+Vector2.Up*6*u,tip,dry,sweep,(fire?4.4f:2.3f)*u,fire?Kiln:GoldLeaf,a);
        if (HasContact && fire && !reduced)
        {
            float lift=Mathf.Sin(t*Mathf.Pi);
            for (int i=0;i<(detail?4:2);i++)
            {
                float ratio=.33f+i*.13f;
                var foot=heel.BezierInterpolate(b,c,tip,ratio);
                var tongue=foot+new Vector2(facing*(10+i*3),-17-i*5-21*lift)*u;
                WriteCurve(foot,foot+Vector2.Up*21*u,tongue+new Vector2(-12*facing,10)*u,tongue,0,1,5.6f*u,Coals,a);
            }
        }
        if (HasContact && !fire && detail)
            Glimmer(_end,new Vector2(facing,.4f).Normalized(),(16-8*t)*u,2.3f*u,Parchment,a);
    }

    private void CorrectLine(float t,float u,float a,bool reduced)
    {
        int side=FolioOrdinal%2==0?1:-1;
        Vector2 P(float x,float y)=>_end+new Vector2(side*x,y)*u;
        float sweep=HasContact?1:Mathf.SmoothStep(.13f,.99f,t);
        float erase=HasContact&&!reduced?Mathf.SmoothStep(.48f,1,t)*.54f:0;
        // The first pen motion descends into the correction; the upstroke starts
        // at that joint. The genuine bottom-deck second hit writes it backwards.
        float down=Mathf.SmoothStep(0,.37f,sweep), up=Mathf.SmoothStep(.32f,1,sweep);
        WriteCurve(P(-54,-20),P(-43,-9),P(-29,18),P(-14,23),erase,down,7.5f*u,BookTeal,a);
        WriteCurve(P(-14,23),P(2,17),P(17,-17),P(49,-38),0,up,8.6f*u,PageBlue,a);
        WriteCurve(P(-14,23),P(3,15),P(19,-20),P(49,-38),0,up,2.7f*u,Parchment,a);
        if (HasContact)
            WriteCurve(P(-34,29),P(-2,33),P(24,18),P(43,14),0,reduced?1:Mathf.SmoothStep(0,.45f,t),2.7f*u,GoldLeaf,a);
    }

    private void Imprint(float t,float u,float a,bool reduced,bool detail)
    {
        float shift=(FolioOrdinal%2==0?-1:1)*6;
        var contact=_end+new Vector2(shift,0)*u;
        var axis=Vector2.Right.Rotated((FolioOrdinal%2==0?-1:1)*.19f);
        if (!HasContact)
        {
            float lift=Mathf.Sin(Mathf.Pi*Mathf.Clamp(t/.44f,0,1))*9;
            float fall=Mathf.Pow(Mathf.SmoothStep(.36f,1,t),1.55f);
            var head=contact+new Vector2(24*(1-fall),-41*(1-fall)-lift)*u;
            DrawWaxTab(head,axis,u*(.89f+.11f*fall),a*Mathf.SmoothStep(0,.16f,t));
            Bow(contact,axis,25*u,8*u,0,Mathf.Tau,2*u,Brick,a*.57f);
            return;
        }
        float seat=reduced?0:Mathf.Sin(Mathf.Pi*Mathf.Clamp(t/.46f,0,1))*5;
        DrawWaxTab(contact+Vector2.Down*seat*u,axis,1.13f*u,a);
        float squash = reduced?.7f:Mathf.Sin(Mathf.Pi*Beat(0,.69f,t));
        var seal=contact+Vector2.Down*seat*u;
        Oval(seal,axis,(14+8*squash)*u,(13-3*squash)*u,new Color("a82a42"),a);
        Bow(seal,axis,(11+6*squash)*u,(10-3*squash)*u,.12f,5.9f,2.3f*u,GoldLeaf,a);
        PrintedFacet(seal-axis*7*u,seal+axis*7*u,Perp(axis)*6*u,A(Parchment,a));
        if (detail)
            for (int i=-1;i<=1;i+=2)
                PrintedFacet(contact+new Vector2(i*(24+t*12),-3)*u,contact+new Vector2(i*(36+t*17),-9-t*9)*u,
                    Vector2.Up*3*u,A(Coals,a));
    }

    private void RuleAcross(float t,float u,float a,bool reduced)
    {
        float span=Math.Clamp(TargetDesignSize.X*.58f,48,85)*u;
        float open=HasContact?1:Mathf.SmoothStep(.23f,.95f,t);
        float shiver=HasContact&&!reduced?Mathf.Sin(t*Mathf.Tau)*4*(1-t)*u:0;
        for (int row=0;row<3;row++)
        {
            float y=(row-1)*13*u;
            var left=_end+new Vector2(-span,y+10*u);
            var right=_end+new Vector2(span,y-10*u);
            float head=Mathf.SmoothStep(.09f*row,1,open);
            WriteCurve(left,left+new Vector2(span*.66f,shiver),right-new Vector2(span*.5f,6*u),right,0,head,
                (row==1?5.8f:2.3f)*u,row==1?Parchment:PageBlue,a);
        }
        if (HasContact)
        {
            var pen=_end+new Vector2(span*.63f,5*u);
            PrintedFacet(pen+new Vector2(-12,14)*u,pen+new Vector2(11,-17)*u,new Vector2(5,3)*u,A(GoldLeaf,a));
        }
    }

    private void FallingLeaf(float t,float u,float a,bool reduced,bool detail)
    {
        int i=FolioOrdinal%4;
        float side=i%2==0?1:-1;
        var start=_end+new Vector2(side*(81+8*i),-23-11*i)*u;
        var b=start+new Vector2(-side*18,-44)*u;
        var c=_end+new Vector2(side*34,15)*u;
        float p=HasContact?1:t*t*(1.35f-.35f*t);
        var point=start.BezierInterpolate(b,c,_end,p);
        var axis=new Vector2(side,0).Rotated(side*(.45f+Mathf.Sin(Mathf.Pi*p)*.95f));
        if (HasContact && !reduced) point+=new Vector2(-side*36*t,-13*Mathf.Sin(t*Mathf.Pi))*u;
        DrawLooseLeaf(point,axis,u*.96f,.57f+.36f*Mathf.Cos(p*Mathf.Tau+i),detail,
            a*(HasContact?1:Mathf.SmoothStep(0,.12f,t)));
        if (!HasContact)
            WriteCurve(start,b,c,_end,Math.Max(0,p-.25f),p,2.4f*u,GoldLeaf,a*.8f);
    }

    private void FindSeam(float t,float u,float a,bool reduced,bool detail)
    {
        var aim=new Vector2(.97f,-.23f).Normalized();
        float wind=HasContact?1:Mathf.SmoothStep(.44f,.99f,t);
        float space=(HasContact?1:Mathf.SmoothStep(.05f,.51f,t))*u;
        for(int sign=-1;sign<=1;sign+=2)
        {
            var rim=_end+Perp(aim)*sign*(7*space);
            WriteCurve(rim-aim*32*u,rim-aim*12*u+Perp(aim)*sign*5*u,
                rim+aim*12*u+Perp(aim)*sign*5*u,rim+aim*32*u,0,1,2.6f*u,BookTeal,a*.92f);
        }
        if (HasContact)
        {
            Puncture(_end,aim,u,reduced?.4f:t,detail,a);
            PrintedFacet(_end-aim*51*u,_end+aim*15*u,Perp(aim)*2.9f*u,A(GoldLeaf,a));
            return;
        }
        var nose=_end-aim*((1-wind)*46+5)*u + Vector2.Up*(1-wind)*24*u;
        BindingNeedle(nose,aim,.74f*u,a*Mathf.SmoothStep(0,.20f,t));
    }

    private void CrossStitch(float t,float u,float a,bool reduced,bool detail)
    {
        float side=FolioOrdinal%2==0?1:-1;
        var axis=new Vector2(.70f*side,.72f).Normalized();
        var p=_end;
        Vector2 entry=p-axis*44*u, exit=p+axis*32*u;
        Vector2 b=entry+Perp(axis)*28*u, c=exit-Perp(axis)*23*u;
        float stab=HasContact?1:Mathf.SmoothStep(.14f,.99f,t);
        float drawTight=HasContact?(reduced?.55f:Mathf.SmoothStep(0,.47f,t)):0;
        WriteCurve(entry,b.Lerp(entry.Lerp(exit,.33f),drawTight),c.Lerp(entry.Lerp(exit,.67f),drawTight),exit,
            HasContact?Mathf.SmoothStep(.64f,1,t)*.80f:0,stab,3.7f*u,LibrarianFolioInk.ThreadRed,a);
        if (!HasContact)
        {
            Vector2 point=entry.BezierInterpolate(b,c,exit,stab);
            var tangent=entry.BezierDerivative(b,c,exit,stab).Normalized();
            LibrarianFolioInk.Stamp(this,FolioMark.Needle,point-tangent*12*u,new Vector2(86,72)*u,tangent.Angle(),a);
        }
        else
        {
            float taut=reduced?.6f:Mathf.Sin(Mathf.Pi*Beat(0,.67f,t));
            PrintedFacet(entry,exit,Perp(axis)*2.7f*u,A(new Color("ffb276"),a*taut));
            if (detail) Glimmer(p,axis,(11-5*t)*u,2*u,Parchment,a);
        }
    }

    private void Undertow(float t,float u,float a,bool reduced,bool detail)
    {
        float w=Math.Clamp(TargetDesignSize.X*.61f,49,92)*u;
        float h=Math.Clamp(TargetDesignSize.Y*.67f,47,97)*u;
        float facing=_end.X>=0 ? 1 : -1;
        float gather=HasContact ? 1 : Mathf.SmoothStep(0,.47f,t);
        float rise=HasContact ? 1 : Mathf.SmoothStep(.25f+.03f*(FolioOrdinal%3),.95f,t);
        float roll=HasContact ? (reduced ? .30f : Mathf.SmoothStep(.04f,.66f,t)) : 0;
        float collapse=HasContact && !reduced ? Mathf.SmoothStep(.28f,.96f,t) : 0;
        float depth=(.09f+.91f*rise)*(1-.88f*collapse);
        Vector2 P(float x,float y)=>_end+new Vector2(facing*x*w,y*h);

        // Two surface currents meet at the heel. A single sheet then overturns
        // above an open trough. The undercut face and forward-falling lip stay
        // legible against both the monster and the game's native damage flash.
        var baseBack=P(-1.02f+.14f*roll,.02f);
        var backControl=P(-.42f,-.15f*depth);
        var crown=P(-.59f+.21f*roll,-1.55f*depth);
        var lip=P(.26f+.39f*roll,-(.83f-.21f*roll)*depth);
        var baseFront=P(.98f+.12f*roll,.025f);
        var pool=P(-.48f+.19f*roll,.16f*depth);
        var undercut=P(-.29f+.24f*roll,-1.07f*depth);
        for(int i=0;i<BrushSamples;i++)
        {
            float s=i/(BrushSamples-1f);
            _attackBrush[2*i]=baseBack.BezierInterpolate(backControl,crown,lip,s);
            _attackBrush[2*i+1]=baseFront.BezierInterpolate(pool,undercut,lip,s);
        }
        _attackInk[0]=A(BookTeal,a*gather*.88f);
        RenderingServer.CanvasItemAddTriangleArray(GetCanvasItem(),BrushFaces,_attackBrush,_attackInk);
        WriteCurve(baseBack,backControl,crown,lip,0,1,4.6f*u,PageBlue,a*gather);
        WriteCurve(baseFront,pool,undercut,lip,.10f,.94f,2.7f*u,Azure,a*gather);
        WriteCurve(P(-.79f,-.015f),P(-.42f,-.23f*depth),P(-.56f,-.77f*depth),P(-.13f+.09f*roll,-.87f*depth),
            0,1,2.2f*u,PageBlue,a*rise*.93f);
        var foamEnd=P(.17f+.53f*roll,-(.43f-.27f*roll)*depth);
        var foamBack=P(.53f+.38f*roll,-.91f*depth);
        var foamFront=P(.45f+.41f*roll,-.29f*depth);
        WriteCurve(baseBack,backControl,crown,lip,.43f,1,5.2f*u,LibrarianFolioInk.Foam,a*rise);
        WriteCurve(lip,foamBack,foamFront,foamEnd,0,1,5.2f*u,LibrarianFolioInk.Foam,a*rise);
        WriteCurve(P(-1.18f,.01f),P(-.96f,.12f),P(-.64f,.03f),P(-.46f,-.08f*depth),
            0,gather,2.2f*u,PageBlue,a);
        WriteCurve(P(1.13f,.07f),P(.87f,.15f),P(.41f,.09f),P(.18f,-.015f),
            0,gather,2.8f*u,LibrarianFolioInk.Foam,a*(1-.55f*rise));
        if(!detail || !HasContact || reduced) return;
        for(int i=0;i<3;i++)
        {
            float fling=Mathf.SmoothStep(i*.055f,.76f+i*.055f,t);
            var drop=lip+new Vector2(facing*(8+i*5+fling*(15+6*i)),
                -(i+1)*3-(13+4*i)*Mathf.Sin(Mathf.Pi*fling)+fling*fling*23)*u;
            PrintedFacet(drop,drop+new Vector2(facing*(4+2*i),-3+6*fling)*u,Vector2.Up*2.1f*u,A(LibrarianFolioInk.Foam,a));
        }
    }

    private void InscribeArc(float t,float u,float a,bool reduced,bool detail)
    {
        int count=DrawnSettlements();
        float mass=count*.25f;
        float wind=HasContact?1:Beat(.04f,.8f,t);
        float set=HasContact?(reduced?.23f:t):0;
        float press=HasContact?1:Beat(.78f,1,t)*.6f;
        float peel=Beat(.21f,.86f,set);
        var center=_end+Vector2.Up*4*u;
        Vector2 P(float x,float y)=>center+new Vector2(x,y)*u;
        var tip=P(18-17*press, -35+43*press);
        // The visible layers load a single nib. No extra hit for a heavier stroke.
        for(int i=count;i>=0;i--)
        {
            float band=i*(1-.68f*press);
            float dx=49+band*9;
            float head=HasContact?1:Math.Max(0,wind-i*.043f);
            var from=P(-dx, -3-band*5);
            var b=P(-dx*.46f,-60-band*10);
            var c=P(dx*1.47f,-48-band*9);
            WriteCurve(from,b,c,tip,peel*.92f,head,(i==0?7+mass*11:6)*u,
                i==0?Iris:i%2==1?new Color("5c295b"):new Color("bd5279"),a);
            WriteCurve(from,b+Vector2.Up*6*u,c+Vector2.Up*6*u,tip,peel*.95f,head,
                (i==0?2.8f:1.6f)*u,GoldLeaf,a);
        }
        if(!HasContact)
        {
            var feather=P(-49,-3).BezierInterpolate(P(-22,-60),P(72,-48),tip,wind);
            MomentumHead(feather,Vector2.FromAngle(-.98f+wind*3.05f),(.83f+.38f*mass)*u,a*wind);
            return;
        }
        var stop=P(1,7);
        for(int sign=-1;sign<=1;sign+=2)
        {
            var end=P(sign*(31+44*mass+13*peel),-5-11*mass);
            PrintedFacet(stop,end,Vector2.Up*(4+8*mass)*u,A(Brick,a));
            PrintedFacet(stop,end,Vector2.Up*(2+3*mass)*u,A(GoldLeaf,a));
            if(detail) Glimmer(end,Vector2.Up,8*u,2*u,Parchment,a*(1-peel));
        }
        Glimmer(stop,Vector2.FromAngle(-.89f),(16+30*mass)*u,(4+7*mass)*u,Parchment,a*(1-peel));
    }

}
