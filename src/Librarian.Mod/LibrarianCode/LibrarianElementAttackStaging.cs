using Godot;

namespace Librarian.Mechanics;

public partial class LibrarianCardFlightVfx
{
    // Each coordinate is measured from the recipient of this native hit.
    // Only Contact may release the blow. An early/late attack wait can hold the last anticipation pose.
    private bool DrawElementAttack(float alpha, bool reduced, bool detail)
    {
        var stroke = CardStroke;
        if (stroke is not (Stroke.Ash or Stroke.Root or Stroke.Char or Stroke.Seed or Stroke.Steam
            or Stroke.Hammer or Stroke.BorrowedFire or Stroke.Bite or Stroke.Stored)) return false;
        if (reduced && !HasContact) return true;
        float t = Progress;
        float tail = HasContact ? Math.Clamp(_contactAge / PrintedTail, 0f, 1f) : 0f;
        float a = alpha * (HasContact ? 1f - Beat(.48f, 1f, tail) : Beat(0f, .12f, t));
        if (a < .004f) return true;
        if (reduced) tail = .18f;
        float u = Unit;
        float h = Math.Clamp(TargetDesignSize.Y, 60, 260);
        float width = Math.Clamp(TargetDesignSize.X * .46f, 36, 74);
        bool groundContact = stroke is Stroke.Root or Stroke.Char or Stroke.Seed or Stroke.Bite;
        float anchorHeight = groundContact ? .88f : .46f;
        Vector2 floor = _end + Vector2.Down * (TargetDesignSize.Y * (.9f - anchorHeight) * u);
        if (detail && !reduced && stroke is (Stroke.Ash or Stroke.Char)) DrawFirebrands(a,false);
        switch (stroke)
        {
            case Stroke.Ash: CoalImplosion(_end, width, u, t, tail, a, detail && !reduced); break;
            case Stroke.Root: GrowRootCage(floor, width, h, u, t, tail, a); break;
            case Stroke.Char: BurnRootSeam(floor, width, u, t, tail, a, detail && !reduced); break;
            case Stroke.Seed: DropSamara(floor, h, u, t, tail, a); break;
            case Stroke.Steam: OpenSteamVent(floor, h, u, t, tail, a, detail && !reduced); break;
            case Stroke.Hammer: WorkAnvil(_end, u, t, tail, a, detail && !reduced); break;
            case Stroke.BorrowedFire: BorrowFlame(_end, width, u, t, tail, a); break;
            case Stroke.Bite: EatMargin(floor + Vector2.Up * (.37f * h * u), u, t, tail, a, detail && !reduced); break;
            case Stroke.Stored: CompressRings(_end, width, u, t, tail, a, detail && !reduced); break;
        }
        return true;
    }

    private static float Beat(float start, float end, float t) => Mathf.SmoothStep(start, end, t);

    private static Vector2 OnBend(Vector2 a, Vector2 control, Vector2 b, float t)
        => a.Lerp(control,t).Lerp(control.Lerp(b,t),t);

    private void InkTo(Vector2 a, Vector2 control, Vector2 b, float t, float width, Color color, float alpha)
    {
        PrintedRibbon(a, a.Lerp(control,t), OnBend(a,control,b,t), width, A(color,alpha));
    }

    private static readonly Color CharPlate = new("26192c"), CharPlane = new("53283c"),
        Magma = new("ef4724"), Furnace = new("ffb128"), WhiteHeat = new("fff3b0");

    private void CoalImplosion(Vector2 center, float w, float u, float t, float tail, float a, bool detail)
    {
        float gather = Beat(.06f,.93f,t);
        float burst = HasContact ? 1 - MathF.Pow(1 - Beat(0,.57f,tail),3) : 0;
        float light = HasContact ? 1 - Beat(.27f,.78f,tail) : 0;
        float reach = Math.Clamp(w * 1.36f, 49, 84);
        var axis = Vector2.Right.Rotated(-.32f);
        var normal = Perp(axis);
        Vector2 P(float x,float y) => center + (axis*x + normal*y)*u;
        // Two ragged lips pinch shut. Split them along the same fault as the cast.
        for (int side=-1;side<=1;side+=2)
        {
            for (int i=0;i<3;i++)
            {
                float x=(i-1)*(24 + 19*burst + 14*(1-gather));
                float y=side*(3 + 23*(1-gather) + (17+5*(i%2))*burst)
                    + (i==1?-3:1) + 39*tail*tail;
                var v=P(x,y);
                var d=axis.Rotated(side*((i-1)*.19f + burst*(i==1?.65f:-.44f)));
                var n=Perp(d)*side;
                Vector2 Q(float dx,float dy) => v + (d*dx+n*dy)*u;
                float r=i==1?29:19;
                Panel(Q(-14,2),Q(13,-2),Q(11,r*.58f),Q(-8,r),A(CharPlate,a));
                Panel(Q(-14,2),Q(13,-2),Q(5,5),Q(-6,9),A(CharPlane,a));
                PrintedFacet(Q(-14,2),Q(13,-2),n*(3.8f*u),A(Magma,a));
                DrawLine(Q(-10,2),Q(6,0),A(Furnace,a*gather),2.5f*u,true);
                if(detail && HasContact)
                    PrintedFacet(Q(9,r+4),Q(16,r+5+burst*15),d*4*u,A(CharPlane,a));
            }
        }
        if (!HasContact) return;
        float hot = a*light;
        // A broken white core crosses the body on the hit, never during the hold.
        for(int s=-1;s<=1;s+=2)
        {
            var tip=P(s*reach*(1+.35f*burst),-s*3);
            var mid=P(s*reach*.48f,-s*9);
            PrintedFacet(P(-s*16,4),tip,normal*(14*u*light),A(Magma,hot));
            PrintedFacet(P(-s*12,2),mid,normal*(9*u),A(Furnace,hot));
            PrintedFacet(mid,tip,normal*(7*u),A(WhiteHeat,hot));
            DrawLine(P(-s*7,3),mid,A(WhiteHeat,hot),5.8f*u,true);
        }
        Glimmer(center,normal,31*u*light,6*u,WhiteHeat,hot);
    }

    private void GrowRootCage(Vector2 floor, float w, float h, float u, float t, float tail, float a)
    {
        float height = Math.Clamp(h*.66f,47,103);
        float closing = Beat(.60f,1f,t);
        for (int dir=-1;dir<=1;dir+=2)
        {
            float grow = Beat(dir<0?.03f:.15f,dir<0?.87f:.94f,t);
            Vector2 basePoint = floor + new Vector2(dir*w*.90f,2)*u;
            Vector2 control = floor + new Vector2(dir*w*1.28f,-height*.83f)*u;
            Vector2 top = floor + new Vector2(dir*w*(.73f-.39f*closing),-height+5*dir+6*tail)*u;
            Vector2 footing = basePoint + new Vector2(dir*(12+8*grow), 4)*u;
            PrintedRibbon(footing, basePoint+new Vector2(dir*5,6)*u, basePoint+Vector2.Up*(10*grow+1)*u,
                3.8f*u,A(Loam,a));
            InkTo(basePoint,control,top,grow,9*u,Loam,a);
            InkTo(basePoint+new Vector2(-dir*1.5f,0)*u,control+Vector2.Up*3*u,top,grow,6.3f*u,Moss.Lerp(new Color("b6d552"),closing*.62f),a);
            for (int j=0;j<3;j++)
            {
                float point = .26f+j*.25f, opened = Beat(point,point+.19f,grow);
                if (opened < .008f) continue;
                Vector2 bud = OnBend(basePoint,control,top,point);
                Vector2 leaf = bud + new Vector2(dir*(j%2==0?-14:9),-10-j*3)*opened*u;
                PrintedFacet(bud,leaf,Perp((leaf-bud).Normalized())*(3.8f*opened*u),A(j==1?Moss:Sap,a));
            }
            if (grow>.74f)
            {
                Vector2 end = top + new Vector2(-dir*(12+7*closing),8+4*tail)*u;
                InkTo(top,top+new Vector2(-dir*23,-16)*u,end,Beat(.74f,1,grow),6.5f*u,Sap.Lerp(new Color("fff49d"),closing),a);
            }
            if (HasContact)
            {
                Vector2 across = floor + new Vector2(-dir*w*.36f,-height*.52f)*u;
                InkTo(basePoint,basePoint+new Vector2(-dir*w*.7f,6)*u,across,
                    .54f+.46f*Beat(0,.32f,tail),6.2f*u,FernInk.Lerp(Sap,closing*.72f),a);
            }
        }
    }

    private static readonly Color FernInk = new("7ba56e");

    private void BurnRootSeam(Vector2 floor, float w, float u, float t, float tail, float a, bool detail)
    {
        float bleed = Beat(.17f,.98f,t);
        float split = Beat(0,.49f,tail);
        for (int side=-1;side<=1;side+=2)
        {
            Vector2 tip=floor+new Vector2(side*(w+25+9*split),-9-4*side)*u;
            Vector2 elbow=floor+new Vector2(side*(w*.60f+10*split),-22-9*split)*u;
            Vector2 joint=floor+new Vector2(side*(2+12*split),-4-9*split)*u;
            Vector2 twig=elbow+new Vector2(side*(13+4*side),-22+6*side)*u;
            var fork=twig+new Vector2(-side*13,-13)*u;
            DrawLine(tip,elbow,A(Charcoal,a),7.7f*u,true);
            DrawLine(elbow,joint,A(Charcoal,a),8.3f*u,true);
            DrawLine(elbow,twig,A(Charcoal,a),6.4f*u,true);
            PrintedFacet(twig,fork,Vector2.Right*3*u,A(Charcoal,a));
            PrintedRibbon(tip,tip.Lerp(elbow,.55f)+Vector2.Up*6*u,elbow,10.4f*u,A(Charcoal,a));
            PrintedRibbon(elbow,elbow.Lerp(joint,.48f)+Vector2.Down*7*u,joint,12.5f*u,A(Charcoal,a));
            PrintedFacet(elbow,twig,new Vector2(4,0)*u,A(Bark,a));
            float outer=Beat(0,.48f,bleed),inner=Beat(.36f,1,bleed);
            InkTo(tip,tip.Lerp(elbow,.54f)+Vector2.Up*6*u,elbow,outer,2.7f*u,Coals,a);
            InkTo(elbow,elbow.Lerp(joint,.48f)+Vector2.Down*7*u,joint,inner,3.1f*u,HotPith,a);
            Vector2 spark=bleed<.44f ? tip.Lerp(elbow,outer) : elbow.Lerp(joint,inner);
            Glimmer(spark,Vector2.Up.Rotated(.23f*side),11f*u,3.5f*u,Kiln,a);
            WriteCurve(elbow,elbow+Vector2.Up*17*u,twig,twig+new Vector2(-side*6,-19)*u,split*.76f,outer,3*u,Coals,a);
            if (detail && HasContact)
                PrintedFacet(twig+Vector2.Up*8*split*u,twig+new Vector2(side*8,-14-17*split)*u,
                    Vector2.Right*2.8f*u,A(Cinder,a));
        }
        if (HasContact)
            SnapCharredBranch(floor+Vector2.Up*(8+14*split)*u,Vector2.Up,Vector2.Right,.93f*u,split,detail,a);
    }

    private void DropSamara(Vector2 floor, float h, float u, float t, float tail, float a)
    {
        float height = Math.Clamp(h*.87f,69,137);
        float prepare = Beat(0,.52f,t);
        float fall = Math.Clamp((t-.54f)/.46f,0,1);
        float heightNow = (height+15*prepare)*(1-fall*fall);
        float angle = -.72f*(1-prepare) + .24f*(1-fall) - .10f*Beat(0,.35f,tail);
        Vector2 direction = Vector2.Down.Rotated(angle);
        Vector2 seed = floor + new Vector2(34*(1-fall*fall)-12*(1-prepare),-heightNow-14)*u;
        float shadow = .28f+.72f*fall;
        Bow(floor,Vector2.Right,(21+9*shadow)*u,(5+4*shadow)*u,.16f,2.78f,2.6f*u,Loam,a*(.44f+.56f*shadow));
        if (HasContact)
        {
            var pit = floor+Vector2.Up*9*u;
            float cave=Beat(0,.45f,tail);
            Oval(pit,Vector2.Right,(31+9*cave)*u,9*u,Loam,a);
            for(int sign=-1;sign<=1;sign+=2)
                PrintedFacet(pit+Vector2.Right*sign*8*u,pit+new Vector2(sign*43,-16+8*cave)*u,
                    Vector2.Up*7*u,A(Bark,a));
            SeedIntoEarth(pit,1.1f*u,cave,false,a);
        }
        else DrawWingedSeed(seed,direction,1.07f*u,a);
        if (!HasContact && fall>.10f)
        {
            for(int side=-1;side<=1;side+=2)
                PrintedRibbon(seed+new Vector2(side*12,-3)*u,seed+new Vector2(side*14,-22)*u,
                    seed+new Vector2(side*6,-Math.Min(45,16+28*fall))*u,2.1f*u,A(Sap,a*.66f));
        }
    }

    private void OpenSteamVent(Vector2 floor, float h, float u, float t, float tail, float a, bool detail)
    {
        float side = FolioOrdinal % 2 == 0 ? 1f : -1f;
        float charge = Beat(.03f,.94f,t);
        float jet = HasContact ? 1 - Beat(.23f,.66f,tail) : 0;
        float release = HasContact ? 1 - MathF.Pow(1 - Beat(0,.68f,tail),3) : 0;
        float peel = Beat(.12f,.87f,tail);
        var vent = floor + new Vector2(-side*15,-6)*u;
        Vector2 P(float x,float y) => vent + new Vector2(side*x,y)*u;
        float gap=1+4*charge+10*jet;
        Panel(P(-36,1),P(-4,-gap),P(41,-4),P(1,4),A(Loam,a));
        PrintedFacet(P(-35,1),P(39,-4),Vector2.Up*gap*u,A(FlameCopper,a));
        PrintedFacet(P(-19,0),P(23,-4),Vector2.Up*gap*.52f*u,A(Kiln,a*charge));
        // The pressure crack is geometry. The plume is advected in the thermal
        // field, with the same clock as the actual hit and a separate lift phase.
        if (jet>.01f)
        {
            PrintedFacet(P(-40,0),P(52,-9),Vector2.Up*8*u,A(Kiln,a*jet));
            for(int sign=-1;sign<=1;sign+=2)
                PrintedFacet(P(sign*12,0),P(sign*(37+37*release),-24*release),Vector2.Up*4*u,A(Parchment,a*jet));
        }
        if (detail && HasContact)
        {
            var high=P(24+40*peel,-Math.Min(h,96)*(.45f+.45f*peel));
            WriteCurve(high, high+Vector2.Left*34*u,high+Vector2.Up*30*u,high+Vector2.Right*14*u,
                .72f*peel,1,2.7f*u,Parchment,a*.47f);
        }
    }

    private void WorkAnvil(Vector2 center, float u, float t, float tail, float a, bool detail)
    {
        Vector2 face=center+Vector2.Down*9*u;
        Vector2 P(float x,float y)=>face+new Vector2(x,y)*u;
        Panel(P(-32,0),P(26,-3),P(14,5),P(-20,7),A(ClaspCopper,a));
        Panel(P(-11,7),P(9,6),P(6,13),P(-7,14),A(ClaspShadow,a));
        DrawLine(P(-31,0),P(24,-2.6f),A(Kiln,a),2.5f*u,true);
        float windup=Beat(0,.57f,t), fall=Math.Clamp((t-.58f)/.42f,0,1);
        float rebound=HasContact ? Mathf.Sin(Mathf.Pi*Beat(0,.77f,tail))*18f : 0;
        float headY=-10-(33+31*windup)*(1-fall*fall*fall)-rebound;
        Vector2 hammer=P((41+13*windup)*(1-fall*fall),headY-5);
        DrawFireObject(Stroke.Hammer,hammer,Vector2.Right,Vector2.Down,2.18f*u,fall,detail,a);
        if (HasContact)
        {
            float fan=Beat(0,.56f,tail);
            for(int i=0;i<(detail?7:3);i++)
            {
                Vector2 ray=Vector2.FromAngle(-2.90f+2.65f*i/(detail?6:2));
                Vector2 hot=face+ray*((12+33*fan+(i%3)*5)*u)+Vector2.Down*(17*fan*fan*u);
                PrintedFacet(hot-ray*(7+5*fan)*u,hot,Perp(ray)*(2.4f*u),A(i%2==0?Kiln:Coals,a));
            }
        }
        else if(fall>.1f)
            PrintedRibbon(hammer+Vector2.Up*5*u,hammer+new Vector2(9,-19)*u,
                hammer+new Vector2(24,-34)*u,3.1f*u,A(ClaspRim,a*fall));
    }

    private void BorrowFlame(Vector2 center,float w,float u,float t,float tail,float a)
    {
        float draw=Beat(0,.63f,t), lash=Beat(.63f,.98f,t);
        Vector2 pinch=center+new Vector2(-w*.69f,5)*u;
        Vector2 elbow=center+new Vector2(-w*(.41f+.91f*draw),-35*draw-3)*u;
        Vector2 lifted=pinch+new Vector2(-w*.38f,-48)*draw*u;
        Vector2 tip=lifted.Lerp(center+new Vector2(6,-4)*u,lash);
        Vector2 recoil=HasContact?new Vector2(8*tail,-13*tail)*u:Vector2.Zero;
        tip+=recoil;
        PrintedRibbon(pinch,elbow,tip,7.5f*u,A(Brick,a));
        PrintedRibbon(pinch,elbow+Vector2.Up*4*u,tip,4.2f*u,A(Coals,a));
        PrintedRibbon(pinch.Lerp(tip,.16f),elbow.Lerp(tip,.47f),tip,1.8f*u,A(Kiln,a));
        Vector2 hook=Vector2.Up.Rotated(1.78f*lash+.31f*tail);
        DrawHookFire(tip,hook,Perp(hook),(.75f+.45f*draw)*u,a);
        if(HasContact) Bow(center,Vector2.Right.Rotated(-.75f),(13+17*tail)*u,(8+7*tail)*u,
            3.15f,2.50f,3.1f*u,HotPith,a);
    }

}
