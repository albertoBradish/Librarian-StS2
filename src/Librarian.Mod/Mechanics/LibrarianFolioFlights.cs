using Godot;
using static Librarian.Mechanics.LibrarianFolioInk;

namespace Librarian.Mechanics;

public partial class LibrarianCardFlightVfx
{
    internal FolioAction Folio { get; init; }
    internal int FolioOrdinal { get; init; }
    internal bool CarriesTide { get; set; }
    internal float FolioTail => Folio switch { FolioAction.Fire => .46f, FolioAction.Tide => .55f, _ => .32f };

    private void DrawFolioFlight(float alpha, bool reduced, bool particles)
    {
        float u = Unit;
        float t = HasContact ? Mathf.Clamp(_contactAge / FolioTail, 0, 1) : Progress;
        if (reduced)
        {
            if (!HasContact) return;
            var mark = Folio == FolioAction.Fire ? FolioMark.Scorch : Folio == FolioAction.Tide ? FolioMark.Crest : FolioMark.Needle;
            Stamp(this,mark,_end - Vector2.Down * (Folio == FolioAction.Tide ? 12 : 0) * u,
                new Vector2(42,38) * u,0,alpha * (1 - Ease(t)));
            return;
        }
        switch (Folio)
        {
            case FolioAction.Fire: DrawQuill(t,u,alpha,particles); break;
            case FolioAction.Needles: DrawStitch(t,u,alpha,particles); break;
            case FolioAction.Tide: DrawBreakers(t,u,alpha,particles); break;
        }
    }

    private Vector2 QuillPath(float t, float u)
    {
        return Bezier(Vector2.Zero, _end * .27f + Vector2.Down * 78 * u,
            _end * .68f + Vector2.Down * 56 * u, _end,t);
    }

    private void DrawQuill(float t, float u, float alpha, bool particles)
    {
        if (!HasContact)
        {
            float lead = Mathf.Lerp(.015f, .988f, t*t*(1.85f - .85f*t));
            float tail = Math.Max(0,lead - .32f);
            for (int i = 0; i < _path.Length; i++)
                _path[i] = QuillPath(Mathf.Lerp(tail,lead,i/(float)(_path.Length-1)),u);
            Stroke(this,_path,Carmine,18*u,alpha*.85f);
            Stroke(this,_path,Flame,9*u,alpha);
            Vector2 head = _path[^1], axis = (head - QuillPath(Math.Max(0,lead-.016f),u)).Normalized();
            Stamp(this,FolioMark.Quill,head-axis*29*u,new Vector2(138,92)*u,axis.Angle()+.38f,alpha);
            if (particles)
                for (int i=0;i<4;i++)
                {
                    float v = Math.Max(0,lead-.08f-i*.058f);
                    Vector2 spot = QuillPath(v,u) + new Vector2(0,Mathf.Sin(i*2.1f+t*5)*10-i*3)*u;
                    Glint(this,spot,(4-i*.5f)*u,Ivory,alpha*.8f*t);
                }
            return;
        }
        float fade=1-Ease((t-.16f)/.84f);
        float burst=Out(t/.32f);
        Stamp(this,FolioMark.Scorch,_end+new Vector2(8,-7)*u,
            new Vector2(83+burst*52,96+burst*50)*u,-.23f+t*.13f,alpha*fade);
        // A single dark counterstroke gives the pale nib an edge on light-armoured enemies.
        if (particles)
            for (int i=0;i<7;i++)
            {
                float a=-2.95f+i*.51f, length=(23 + (i*19%38))*u;
                var d=Vector2.FromAngle(a);
                var where=_end+d*length*(.2f+Out(t)*1.15f)+Vector2.Down*t*t*19*u;
                Stamp(this,FolioMark.Quill,where,new Vector2(15+(i%3)*5,7)*u,a+.31f,alpha*fade);
            }
    }

    private Vector2 StitchPath(float t,float u)
    {
        float side=(FolioOrdinal%2==0 ? 1 : -1);
        return Bezier(Vector2.Zero,_end*.24f+Vector2.Down*side*62*u,
            _end*.68f+Vector2.Down*(side*44+15)*u,_end,t);
    }

    private void DrawStitch(float t,float u,float alpha,bool particles)
    {
        float direction=FolioOrdinal%2==0 ? 1 : -1;
        float p=HasContact?1:Mathf.Clamp(t*1.04f,0,1);
        float tail=HasContact?Mathf.Min(1,.68f+t*.72f):Math.Max(0,p-.43f);
        for(int i=0;i<_path.Length;i++)
        {
            float s=i/(float)(_path.Length-1);
            _path[i]=StitchPath(Mathf.Lerp(tail,p,s),u)+Vector2.Down*Mathf.Sin(s*Mathf.Pi*2)*direction*(1-s)
                *(HasContact?6*(1-t):12)*u;
        }
        float fade=HasContact?1-Ease(t):1;
        Stroke(this,_path,Ink,7.2f*u,alpha*fade);
        Stroke(this,_path,ThreadRed,4.5f*u,alpha*fade);
        Stroke(this,_path,Brass,1.35f*u,alpha*fade);
        Vector2 axis=(StitchPath(.99f,u)-StitchPath(.92f,u)).Normalized();
        if(!HasContact)
        {
            var head=StitchPath(p,u);
            var tangent=(StitchPath(Math.Min(1,p+.015f),u)-StitchPath(Math.Max(0,p-.015f),u)).Normalized();
            Stamp(this,FolioMark.Needle,head-tangent*34*u,new Vector2(110,106)*u,tangent.Angle(),alpha);
            Glint(this,head-tangent*48*u,4.5f*u,Ivory,alpha);
            return;
        }
        // The shaft holds across the contact, then slips out along its own entry direction.
        Vector2 entry=_end+axis*(Out(t)*9-16)*u;
        Stamp(this,FolioMark.Needle,entry,new Vector2(76,88)*u,axis.Angle(),alpha*fade);
        Vector2 knot=_end+axis*7*u;
        Glint(this,knot,(4+12*(1-Out(t)))*u,Ivory,alpha*fade);
        if (!particles) return;
        for(int i=0;i<3;i++)
        {
            var d=axis.Rotated((i-1)*.75f+.12f*direction);
            var tip=knot+d*(7+Out(t)*(20+8*i))*u;
            DrawLine(tip-d*(9-5*t)*u,tip,new Color(Brass,alpha*fade),2*u,true);
        }
    }

    private void DrawTideBody(float lead,float retreat,float u,float alpha)
    {
        float tail=Math.Max(0,lead-.76f)+retreat*.60f;
        if(lead-tail<.01f || Math.Abs(_end.X)<2*u) return;
        for(int i=0;i<_path.Length;i++)
        {
            float k=i/(float)(_path.Length-1), s=Mathf.Lerp(tail,lead,k);
            float swell=Mathf.Sin(k*Mathf.Pi)*(.50f+.50f*Mathf.Sin(k*12-lead*6));
            float shoulder=Mathf.Max(0,1-Mathf.Abs(k-.85f)*5);
            float h=(2+swell*15+shoulder*shoulder*34)*(1-retreat);
            Vector2 center=_end*s;
            _path[i]=center+Vector2.Up*h*u;
            _fluid[i]=_path[i];
            _fluid[_fluid.Length-1-i]=center+Vector2.Down*(1+Mathf.Sin(k*Mathf.Pi)*7)*u;
        }
        DrawColoredPolygon(_fluid,new Color(new Color("1c6479"),alpha*.93f));
        Stroke(this,_path,Sea,7*u,alpha);
        Stroke(this,_path,Foam,2.4f*u,alpha);
        for(int i=0;i<_path.Length;i++)
            _path[i]=_path[i].Lerp(_fluid[_fluid.Length-1-i],.70f);
        Stroke(this,_path,new Color("71b3af"),2.8f*u,alpha*.9f);
    }

    private void DrawBreakers(float t,float u,float alpha,bool particles)
    {
        float span=Mathf.Clamp(TargetDesignSize.X*.98f,96,159)*u;
        float retreat=HasContact?Ease((t-.12f)/.88f):0;
        float fade=1-retreat;
        if(CarriesTide)
        {
            float lead=HasContact?1:Ease(t);
            DrawTideBody(lead,retreat,u,alpha*fade);
            Vector2 head=_end*lead+new Vector2(-20*u,-25*(1-retreat)*u);
            float rise=Out(lead/.26f);
            Stamp(this,FolioMark.Crest,head,new Vector2(span*(1.06f+.22f*rise),(37+63*rise-42*retreat)*u),
                -.08f+retreat*.23f,alpha*fade*rise);
        }
        if(!HasContact) return;
        // The wave is shared. At each actual contact, its momentum splits into two sheets of spray.
        float spread=Out(t/.46f);
        for(int j=0;j<2;j++)
        {
            float side=j==0?-1:1;
            Vector2 a=_end+new Vector2(side*6,-3)*u;
            Vector2 b=a+new Vector2(side*(19+8*j),-2)*u;
            Vector2 c=a+new Vector2(side*(24+9*j),-31-spread*9)*u;
            Vector2 d=a+new Vector2(side*(12+17*j),-45-(FolioOrdinal%3)*6)*u;
            for(int i=0;i<_path.Length;i++)
            {
                float k=i/(float)(_path.Length-1);
                _path[i]=Bezier(a,b,c,d,Mathf.Lerp(retreat*.74f,Math.Max(retreat*.74f,spread),k));
            }
            Stroke(this,_path,Sea,9*u,alpha*fade);
            Stroke(this,_path,Foam,4*u,alpha*fade);
        }
        if (!particles) return;
        for(int i=0;i<6;i++)
        {
            float speed=36+(i*11%28);
            Vector2 d=new((i-2)*10+(i%2)*12,-speed);
            Vector2 pos=_end+new Vector2(span*.10f,-21*u)+d*(.30f+t*1.6f)*u+Vector2.Down*75*t*t*u;
            Vector2 fall=new(d.X,d.Y+95*t);
            DrawLine(pos,pos+fall.Normalized()*(4+i%3*2)*u,new Color(Foam,alpha*fade*.93f),(2+i%2)*u,true);
        }
    }
}
