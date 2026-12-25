using Godot;
using Librarian.Core;

namespace Librarian.Mechanics;

public partial class LibrarianCardFlightVfx
{
    private static readonly Color BurnPaper = new("f7dd9b"), BurnFold = new("bc824b"), Scorch = new("512c3d"),
        RedHeat = new("d24e37"), AmberHeat = new("ffa13e"), PaleHeat = new("fff1b3"), CooledAsh = new("9f9894");

    private LibrarianThermalField? _heat;
    private LibrarianThermalField? _casterHeat;
    private Vector2 _hearth;
    private float _thermalSeed;

    private void PrepareHeat()
    {
        var stroke=CardStroke;
        if (stroke is not (Stroke.FolioFire or Stroke.Ash or Stroke.Char or Stroke.Steam)) return;
        if (stroke==Stroke.FolioFire && PaidFire<=0) return;
        var surface=stroke switch
        {
            Stroke.FolioFire => LibrarianThermalField.Surface.Manuscript,
            Stroke.Char => LibrarianThermalField.Surface.Roots,
            Stroke.Steam => LibrarianThermalField.Surface.Steam,
            _ => LibrarianThermalField.Surface.Carbon
        };
        float u=Unit;
        float body=Math.Clamp(TargetDesignSize.Y,55,240);
        float depth=stroke switch { Stroke.Char => -.03f, Stroke.Ash => .15f, _ => .32f };
        _hearth=_end+Vector2.Down*(body*depth*u);
        float width=Math.Clamp(TargetDesignSize.X*1.94f,213,315);
        float height=Math.Clamp(body*1.92f,220,324);
        if(stroke==Stroke.FolioFire && PassNumber>=3) { width*=1.12f; height*=1.15f; }
        if(stroke==Stroke.Char) height*=.72f;
        float fuel=stroke==Stroke.FolioFire ? .76f+.28f*Mathf.Sqrt(Math.Min(25,PaidFire)/25f) : 1;
        _thermalSeed=(HitIdentity%251)*.07163f+FolioOrdinal*.912f;
        _heat=new(this,surface,_hearth,new Vector2(width,height)*u,_thermalSeed,PassNumber,fuel);
        if(stroke==Stroke.FolioFire && LeadsBurningPass && PassNumber==1)
            _casterHeat=new(this,LibrarianThermalField.Surface.Wick,new Vector2(14,-7)*u,
                new Vector2(122,144)*u,_thermalSeed+.39f,1,.9f);
        AnimateHeat();
    }

    private void AnimateHeat()
    {
        if (_heat is null) return;
        var prefs=LibrarianPreferences050.Current;
        float tail=HasContact?Math.Clamp(_contactAge/PrintedTail,0,1):-1;
        float opacity=prefs.EffectOpacity/100f;
        _heat.Update(_age,Progress,tail,opacity,prefs.ReducedMotion);
        _casterHeat?.Update(_age,Progress,tail,prefs.ReducedMotion?0:opacity*.82f,false);
    }

    // Particles are integrated analytically from initial velocity and drag. There
    // is no game RNG consumption, background timer or emitter left past the hit.
    private void DrawFirebrands(float alpha,bool ash)
    {
        float u=Unit;
        int count=ash ? (PassNumber==3 ? 22 : 14) : 9;
        for(int i=0;i<count;i++)
        {
            float random = Mathf.PosMod((i+1)*.618034f+_thermalSeed,1);
            float pick = Mathf.PosMod(i*.754878f+_thermalSeed*.43f,1);
            bool flake=ash && i%4==0;
            float life=.26f+.37f*pick;
            float seconds=i%3==0 ? _age-(.18f+pick*.6f)*TravelDuration :
                HasContact ? _contactAge-.145f*random : -1;
            if(seconds<=0 || seconds>=life) continue;
            float time=seconds/life;
            float fade=alpha*Mathf.SmoothStep(0,.12f,time)*(1-Beat(.48f,1,time));
            float speed=(i%3==0?100:183)+154*random;
            float side=i%2==0?-1:1;
            float drift=side*(27+pick*250);
            float drag=(1-Mathf.Exp(-3.7f*seconds))/3.7f;
            float phase=pick*6+seconds*(7+5*random);
            float x=side*(pick*33+8)+drift*drag+Mathf.Sin(phase)*14*time;
            float y=-10-speed*seconds+(flake?62:233)*seconds*seconds-25*pick;
            Vector2 where=_hearth+new Vector2(x,y)*u;
            var dir=Vector2.FromAngle(flake?phase*1.8f:new Vector2(drift*(1-time),-speed+420*seconds).Angle());
            var color=flake?CooledAsh.Lerp(Scorch,time):PaleHeat.Lerp(RedHeat,time);
            float width=flake?2.2f+3.7f*Math.Abs(Mathf.Cos(phase)):1.1f+pick;
            float length=flake?7+5*random:3+7*(1-time);
            PrintedFacet(where-dir*length*u,where+dir*2.5f*u,Perp(dir)*(width*u),A(color,fade));
            if(flake)
                DrawLine(where-dir*length*u,where,A(AmberHeat,fade*(1-time)),1.7f*u,true);
            else
                Glimmer(where,dir,6*u,3.5f*u,AmberHeat,fade*.38f);
        }
    }

    private void DrawBurningManuscript(float opacity,bool reduced,bool particles)
    {
        float u=Unit;
        if (reduced && !HasContact) return;
        float tail=HasContact?Math.Clamp(_contactAge/PrintedTail,0,1):0;
        float a=opacity*(HasContact?1-Beat(.48f,1,tail):Beat(0,.15f,Progress));
        if(a<.005f)return;
        if(PaidFire<=0)
        {
            if(PassNumber==1) ScoredPage(_end+Vector2.Down*6*u,Vector2.Right.Rotated(-.16f),21*u,16*u,Progress,.2f,0,a*.64f);
            return;
        }
        float heat=.5f+.5f*Mathf.Sqrt(Math.Min(PaidFire,25)/25f);
        float span=Math.Clamp(TargetDesignSize.X*.58f,57,85)*u;
        float h=Math.Clamp(TargetDesignSize.Y*.62f,50,83)*u;
        if(LeadsBurningPass && PassNumber==1 && !reduced)
            DrawManuscriptIgnition(Progress,tail,heat,u,a,false);
        if(particles && !reduced)DrawFirebrands(a,true);
        if(PassNumber>=4 && HasContact)
        {
            float pressure=reduced?.6f:Beat(0,.24f,tail);
            float seal=a*(1-Beat(.14f,.45f,tail));
            var center=_hearth+Vector2.Up*h*.49f;
            var side=Vector2.Right.Rotated(-.085f);
            Glimmer(center,side,span*(.59f+.83f*pressure),6*u,Kiln,seal);
        }
    }



    private void DrawManuscriptIgnition(float lead,float fade,float heat,float u,float a,bool reduced)
    {
        var hinge = new Vector2(22,-8)*u; // Local zero is this attack's captured casting point.
        if (!reduced && LibrarianCardVfx050.Enabled(Card.Owner, true) &&
            LibrarianRuntime.TryGet(Card.Owner,out var session) && session is not null &&
            LibrarianOrbPanel.GetDisplay(session)?.GetOrbAnchor(OrbKind.Fire) is { } fire)
        {
            var start=ToLocal(fire);
            var b=start+new Vector2(35,-32)*u;
            var c=hinge+new Vector2(14,-35)*u;
            float tail=HasContact ? Mathf.SmoothStep(0,.38f,fade) : 0;
            WriteCurve(start,b,c,hinge,tail,lead,6.8f*u,RedHeat,a*.86f);
            WriteCurve(start,b+Vector2.Up*3*u,c,hinge,tail,lead,2.7f*u,PaleHeat,a);
        }
        float open=.22f+.78f*lead;
        var tip=hinge+Vector2.Up*25*u;
        ScoredPage(tip+Vector2.Left*11*u,Vector2.Right.Rotated(-.54f*open),12*u,19*u,lead,fade*.64f,heat,a);
        ScoredPage(tip+Vector2.Right*10*u,Vector2.Right.Rotated(.48f*open),12*u,19*u,lead,fade*.73f,heat,a);
        PrintedFacet(hinge+Vector2.Down*3*u,tip+Vector2.Up*12*u,Vector2.Right*2*u,A(AmberHeat,a));
    }

    // An open folio is ruled before its free edge blackens. The shrinking paper
    // and the independent hot rim describe a burn travelling through the sheet.
    private void ScoredPage(Vector2 center,Vector2 axis,float w,float h,float writing,float burnt,float heat,float a)
    {
        if (w<.45f || h<.45f || a<.006f) return;
        var down=Perp(axis);
        Vector2 P(float x,float y)=>center+axis*(x*w)+down*(y*h);
        float remain=1-.76f*burnt;
        var top=P(-1,-.94f);var corner=P(remain,-.82f+.34f*burnt);
        var edge=P(remain*.75f,.76f);var heel=P(-.84f,.98f);
        Panel(top,corner,edge,heel,A(BurnFold,a));
        float inset= Math.Min(2.3f*Unit,h*.13f);
        Panel(top-down*inset,corner-down*inset,edge-down*inset,heel-down*inset,A(BurnPaper,a));
        for(int i=0;i<3;i++)
        {
            float y=-.53f+.41f*i, length=Mathf.SmoothStep(.11f*i,1,writing);
            var left=P(-.73f,y);var right=P(i==2?-.08f:remain*.64f,y+.04f);
            if (length>.015f) DrawLine(left,left.Lerp(right,length),A(Scorch,a*.89f),Math.Max(.72f,1.6f*Unit),true);
        }
        if (heat<=0) return;
        var nick=P(remain-.29f, -.08f);
        WriteCurve(corner,corner.Lerp(nick,.7f),nick.Lerp(edge,.4f),edge,0,1,3.6f*Unit,Scorch,a);
        WriteCurve(corner,corner.Lerp(nick,.8f),nick.Lerp(edge,.3f),edge,0,writing,2.1f*Unit,AmberHeat,a*heat);
    }

}
