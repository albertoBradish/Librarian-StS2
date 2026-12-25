using Godot;

namespace Librarian.Mechanics;

public partial class LibrarianCardFlightVfx
{
    private void DrawEngravedImpact(Stroke stroke, Vector2 at, Vector2 d, float u, float t,
        bool reduced, bool detail, float alpha)
    {
        float a=alpha*(1-Mathf.SmoothStep(.30f,1,t));
        if(a<.005f) return;
        float e=reduced ? .42f : 1-Mathf.Pow(1-t,3);
        if (reduced) u*=.72f;
        detail&=!reduced;
        Vector2 n=Perp(d);
        switch(stroke)
        {
            case Stroke.Quill: WearyImpact(at,d,u,e,detail,a); return;
            case Stroke.Root: RootClutch(at,u,e,a); return;
            case Stroke.Bite: BiteClosed(at,d,u,e,detail,a); return;
            case Stroke.Seed: SeedIntoEarth(at,u,e,detail,a); return;
            case Stroke.Steam: SteamBlossom(at,u,e,detail,a); return;
            case Stroke.Char:
                SnapCharredBranch(at,d,n,u*2.28f,e,detail,a);
                if(detail) DrawCinders(at,d.Rotated(2.2f),u,e,a);
                return;
            case Stroke.Ash:
            case Stroke.Hammer:
            case Stroke.BorrowedFire:
            case Stroke.FolioFire:
                KilnImpact(stroke,at,d,u,e,detail,a);
                return;
            case Stroke.Stored: RingBreak(at,d,u,e,detail,a); return;
            case Stroke.Needle: Puncture(at,d,u,e,detail,a); return;
            case Stroke.LoosePage:
            {
                Vector2 spin=d.Rotated(-.7f+e*1.5f+FolioOrdinal*.32f);
                DrawLooseLeaf(at+spin*(5+e*12)*u,spin,u*(.8f-.24f*e),.9f-.38f*e,detail,a);
                for(int i=-1;i<=1;i+=2)
                {
                    Vector2 ray=spin.Rotated(i*.59f),end=at+ray*(20+31*e)*u;
                    PrintedFacet(end-ray*14*u,end,Perp(ray)*4.2f*u,A(i==1?GoldLeaf:Parchment,a));
                }
                return;
            }
            case Stroke.Tab:
            {
                Vector2 punch=d.Rotated(-.38f+(FolioOrdinal%3)*.32f);
                DrawWaxTab(at-punch*(3+8*e)*u,punch,u*(.68f-.15f*e),a);
                for(int i=-1;i<=1;i+=2)
                {
                    Vector2 edge=Perp(punch)*i;
                    Vector2 start=at+edge*(13+8*e)*u-punch*19*u;
                    PrintedRibbon(start,start+edge*6*u,at+edge*(11+7*e)*u+punch*(19+e*16)*u,
                        4*u,A(i==1?Coals:Parchment,a));
                }
                return;
            }
            case Stroke.Proof:
            {
                int mirror=FolioOrdinal%2==0 ? 1 : -1;
                ProofHook(at,d.Rotated(mirror*(.08f+e*.18f)),mirror,u*(.94f+e*.43f),a);
                return;
            }
            case Stroke.Spread:
            {
                Vector2 hinge=at-d*25*u;
                for(int i=-1;i<=1;i+=2)
                {
                    Vector2 wing=d.Rotated(i*(.21f+.39f*e));
                    Vector2 tip=hinge+wing*(62+18*e)*u;
                    PrintedRibbon(hinge,hinge+wing*39*u-Perp(wing)*i*12*u,tip,8*u,A(i==1?GoldLeaf:PageBlue,a));
                    PrintedFacet(tip-wing*23*u,tip,Perp(wing)*2.7f*u,A(Parchment,a));
                }
                return;
            }
            case Stroke.Momentum:
                MomentumHead(at+d*e*7*u,d.Rotated(-.45f),u*(.95f+e*.42f),a);
                for(int i=0;i<DrawnSettlements();i++)
                {
                    Vector2 edge=d.Rotated(-.85f+.39f*i);
                    Vector2 heel=at+edge*(14+11*e)*u,cut=at+edge*(25+23*e)*u;
                    PrintedFacet(heel,cut,Perp(edge)*2.6f*u,A(GoldLeaf,a));
                }
                if(detail) Glimmer(at+d*(18+24*e)*u,d.Rotated(-.47f),9*u,2.5f*u,Parchment,a);
                return;
            case Stroke.Blade:
            {
                Vector2 edge=d.Rotated(-.64f),side=Perp(edge);
                Vector2 back=at-edge*(22+e*14)*u,tip=at+edge*(32+e*26)*u;
                PrintedRibbon(back,at+side*13*u,tip,8*u,A(GoldLeaf,a));
                PrintedRibbon(back+side*2*u,at+side*11*u,tip,3*u,A(Parchment,a));
                if(detail) PrintedFacet(at+edge*3*u+side*10*u,tip+side*9*u,side*2.6f*u,A(GoldLeaf,a*.83f));
                return;
            }
        }
    }

    private void WearyImpact(Vector2 at,Vector2 d,float u,float e,bool detail,float a)
    {
        Vector2 n=Perp(d);
        float grow=.38f+.62f*e;
        Oval(at,d,(27+17*e)*u,(20+11*e)*u,Amethyst,a*.13f);
        for(int i=-1;i<=1;i+=2)
        {
            Vector2 root=at-d*23*u+n*i*6*u;
            Vector2 tip=at+d*(10+24*e)*u+n*i*(15+28*e)*u;
            Vector2 hook=tip+d*(12+8*e)*u-n*i*14*u;
            PrintedRibbon(root,at+d*20*u+n*i*9*u,tip,9*u*grow,A(Amethyst,a));
            PrintedRibbon(root+n*i*2*u,at+d*20*u+n*i*14*u,tip,4*u*grow,A(Iris,a));
            PrintedRibbon(tip,tip+d*8*u,hook,3.3f*u,A(Moon,a*.94f));
        }
        Vector2 axis=d.Rotated(-.52f);
        Bow(at,axis,(13+20*e)*u,(8+10*e)*u,2.67f,2.54f,3.8f*u,Iris,a);
        if(detail)
        {
            Vector2 spark=at+d*(26+29*e)*u-n*(5+14*e)*u;
            Glimmer(spark,axis,8*u,2.3f*u,Moon,a);
        }
    }

    private void RootClutch(Vector2 at,float u,float e,float a)
    {
        float w=Math.Clamp(TargetDesignSize.X*.32f,26,62)*u;
        float h=Math.Clamp(TargetDesignSize.Y*.39f,35,88)*(.42f+.58f*e)*u;
        for(int i=-1;i<=1;i+=2)
        {
            Vector2 heel=at+new Vector2(-i*w*.62f,2*u);
            Vector2 tip=at+new Vector2(i*w*.70f,-h);
            Vector2 elbow=at+new Vector2(i*w*1.52f,-h*.22f);
            PrintedRibbon(heel,elbow,tip,8*u,A(Loam,a));
            PrintedRibbon(heel-Vector2.Down*2*u,elbow-Vector2.Down*3*u,tip,4.5f*u,A(Moss,a));
            PrintedRibbon(tip,tip+new Vector2(-i*w*.2f,-10*u),tip+new Vector2(-i*w*.40f,-7*u),
                4*u,A(Sap,a));
            Vector2 bud=heel.BezierInterpolate(elbow,elbow,tip,.63f);
            PrintedFacet(bud,bud+new Vector2(i*13,-10)*u,Vector2.Down*4*u,A(Sap,a));
        }
    }

    private void SeedIntoEarth(Vector2 at,float u,float e,bool detail,float a)
    {
        float sink=e*7*u;
        Vector2 pivot=at+Vector2.Down*sink;
        Bow(pivot,Vector2.Right,(19+28*e)*u,(5+5*e)*u,.1f,2.86f,4.2f*u,Loam,a);
        DrawWingedSeed(pivot-Vector2.Down*(7-3*e)*u,new Vector2(.22f,.98f).Normalized(),u*(.87f-.37f*e),a);
        for(int i=-1;i<=1;i+=2)
        {
            Vector2 back=at+new Vector2(4*i,0)*u,chip=at+new Vector2(i*(15+27*e),-4-12*e+13*e*e)*u;
            PrintedRibbon(back,at+new Vector2(i*23,-24*e)*u,chip,4.2f*u,A(Moss,a));
            if(detail) PrintedFacet(chip,chip+new Vector2(i*9,-6)*u,Vector2.Down*3*u,A(GoldLeaf,a));
        }
    }

    private void BiteClosed(Vector2 at,Vector2 d,float u,float e,bool detail,float a)
    {
        Vector2 n=Perp(d);
        float w=Math.Clamp(TargetDesignSize.X*.28f,25,53)*u;
        float gape=Mathf.Lerp(30,14,Mathf.SmoothStep(0,.65f,e))*u;
        for(int jaw=-1;jaw<=1;jaw+=2)
        {
            Vector2 gum=at+n*jaw*gape;
            Vector2 first=gum-d*w,mid=gum+n*jaw*14*u,last=gum+d*w;
            PrintedRibbon(first,mid,last,8*u,A(Loam,a));
            PrintedRibbon(first+n*jaw*2*u,mid+n*jaw*5*u,last,3*u,A(Sap,a));
            for(int i=-1;i<=1;i++)
            {
                Vector2 root=gum+d*(i*.58f*w)+n*jaw*(i==0?6:3)*u;
                PrintedFacet(root-d*2*u,root-n*jaw*(i==0?16:11)*u+d*3*u,d*4.2f*u,A(Parchment,a));
            }
        }
        if(detail) Glimmer(at+d*w*1.14f,d.Rotated(.36f),7*u,1.8f*u,GoldLeaf,a);
    }

    private void SteamBlossom(Vector2 at,float u,float e,bool detail,float a)
    {
        float height=(.32f+.68f*e)*u;
        Vector2 P(float x,float y)=>at+new Vector2(x*u,y*height);
        // Pressure opens sideways at impact before its three unequal jets rise.
        for(int i=-1;i<=1;i++)
        {
            float x = i==0 ? 7 : i*(28+17*e);
            float y = i==0 ? -68 : i<0 ? -42 : -49;
            Vector2 root=P(i*4,6),middle=P(i*25-5,y*.47f),tip=P(x,y);
            PrintedRibbon(root,middle+Vector2.Right*(6*u),tip,10*u,A(SmokeBlue,a*.83f));
            PrintedRibbon(root,middle-Vector2.Right*(4*u),tip,7.7f*u,A(Mist,a));
            PrintedRibbon(root,root.Lerp(middle,.64f)+Vector2.Left*(3*u),middle,4.4f*u,A(Kiln,a));
            Vector2 fold=P(x-i*6+3,y+5);
            PrintedRibbon(fold,P(x+i*7+9,y-12),P(x+i*11+12,y-4),3.4f*u,A(VapourLight,a));
            if(detail && i!=0)
                PrintedRibbon(P(i*26,-7),P(i*38,-9),P(i*45,-22),2.8f*u,A(Mist,a*.88f));
        }
        Glimmer(P(0,-6),Vector2.Right.Rotated(-.32f),9*u,2.6f*u,Parchment,a);
    }

    private void Puncture(Vector2 at,Vector2 d,float u,float e,bool detail,float a)
    {
        Vector2 n=Perp(d);
        Vector2 hole=at+d*(5+e*8)*u;
        Bow(hole,d.Rotated(.51f),(13+6*e)*u,(6+3*e)*u,0,Mathf.Tau,3.5f*u,PageBlue,a);
        PrintedRibbon(at-d*46*u-n*(17+e*9)*u,at-d*12*u+n*17*u,hole,4.6f*u,A(Brick,a));
        PrintedRibbon(hole,hole+d*17*u-n*9*u,hole+d*(24+23*e)*u-n*14*u,3*u,A(Coals,a));
        if(detail) Glimmer(hole+d*3*u,d.Rotated(-.48f),8*u,1.9f*u,Parchment,a);
    }

    private void RingBreak(Vector2 at,Vector2 d,float u,float e,bool detail,float a)
    {
        for(int i=0;i<3;i++)
        {
            float r=(14+i*11+e*(12+i*4))*u;
            Vector2 q=at+d*(i-1)*8*u;
            Bow(q,d,r*.52f,r,1.88f+i*.24f,4.78f-i*.29f,(4.3f-i*.6f)*u,i==1?GoldLeaf:Sap,a*(1-i*.11f));
        }
        if(detail) PrintedFacet(at-d*31*u,at+d*(31+e*25)*u,Perp(d)*4*u,A(Parchment,a));
    }

    private void KilnImpact(Stroke stroke,Vector2 at,Vector2 d,float u,float e,bool detail,float a)
    {
        if(stroke==Stroke.Ash)
        {
            DrawFireImprint(stroke,at,d,u*1.85f,e,detail,a);
            for(int side=-1;side<=1;side+=2)
            {
                Vector2 edge=at+new Vector2(side*13,-2)*u;
                Vector2 tip=at+new Vector2(side*(21+28*e),-7-11*e)*u;
                PrintedRibbon(edge,at+new Vector2(side*23,-13)*u,tip,5.5f*u,A(Coals,a));
                PrintedRibbon(edge,at+new Vector2(side*24,-12)*u,tip,2.2f*u,A(Kiln,a));
            }
            for(int i=0;i<(detail?5:3);i++)
            {
                float f=(i-2)*.5f;
                Vector2 q=at+new Vector2(f*(13+29*e),-(1-Mathf.Abs(f)*.32f)*(9+34*e)+e*e*12)*u;
                PrintedFacet(q,q+new Vector2(6-i*.8f,-6-i%2*3)*u,Vector2.Right*(3+i%2)*u,A(i%2==0?EmberEdge:Brick,a));
            }
        }
        else if(stroke==Stroke.Hammer)
        {
            Vector2 stamp=at+Vector2.Down*4*u;
            Vector2 P(float x,float y)=>stamp+new Vector2(x,y)*u;
            // Fixed anvil and recoiling head part at contact; their silhouette can be
            // read against the fire even while the game's damage flash is on screen.
            Panel(P(-31,0),P(22,-3),P(15,4),P(-18,6),A(ClaspCopper,a));
            Panel(P(-11,5),P(9,4),P(5,11),P(-5,13),A(CoalFace,a));
            DrawLine(P(-30,0),P(20,-3),A(Kiln,a),2.9f*u,true);
            DrawFireObject(stroke,stamp+Vector2.Up*(9+13*e)*u,d,Perp(d),u*(1.78f-e*.25f),1,detail,a);
            for(int i=-1;i<=1;i+=2)
            {
                Vector2 heel=stamp+new Vector2(i*8,6)*u,edge=stamp+new Vector2(i*(25+34*e),7)*u;
                PrintedRibbon(heel,heel.Lerp(edge,.58f)-Vector2.Down*(13*e*u),edge,5.7f*u,A(ClaspCopper,a));
                PrintedRibbon(heel,heel.Lerp(edge,.58f)-Vector2.Down*(10*e*u),edge,2.3f*u,A(Kiln,a));
            }
        }
        else if(stroke==Stroke.BorrowedFire)
        {
            Vector2 hook=d.Rotated(-.52f-e*.39f);
            DrawHookFire(at,hook,Perp(hook),u*(1.78f+.66f*e),a);
            Bow(at+hook*5*u,hook,(18+16*e)*u,(13+9*e)*u,3.75f,2.1f,4.3f*u,Coals,a);
        }
        else
        {
            // The flying sheet chars on contact: a brief luminous fold tumbles away while
            // a fan of flame and torn slivers rises out of the actual target.
            Vector2 axis=d.Rotated(-.43f-e*.28f), n=Perp(axis);
            Vector2 turn=at+n*(7*e*u)+d*(12*e*u);
            SingedFold(turn,axis,n,u*(1.29f-.45f*e),e,detail,a);
            for(int i=-1;i<=1;i++)
            {
                Vector2 foot=at+new Vector2(i*7,3)*u;
                Vector2 heel=foot+new Vector2(i*8,0)*u;
                Vector2 lip=foot+new Vector2(i*(13+10*e)-9,-(i==0?40:28)*(0.45f+e))*u;
                PrintedRibbon(foot,heel+new Vector2(11,-29)*u,lip,8.8f*u,A(Coals,a));
                PrintedRibbon(foot+Vector2.Up*2*u,heel+new Vector2(9,-24)*u,
                    lip.Lerp(foot,.16f),4.1f*u,A(Kiln,a));
                if(detail) PrintedFacet(lip+Vector2.Up*3*u,lip+new Vector2(i*6,-12)*u,
                    Vector2.Right*2*u,A(Parchment,a*.9f));
            }
        }
    }
}
