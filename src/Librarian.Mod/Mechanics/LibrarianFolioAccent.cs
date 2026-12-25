using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Settings;
using static Librarian.Mechanics.LibrarianFolioInk;

namespace Librarian.Mechanics;

internal enum FolioBeat { Prepare, Inscribe, Bloom }

public partial class LibrarianFolioAccent : Node2D
{
    private FolioAction _action;
    private FolioBeat _beat;
    private Player _owner = null!;
    private LibrarianSpineSocket _socket;
    private long _generation;
    private float _age, _duration;
    private readonly Vector2[] _curve = new Vector2[21];

    internal static LibrarianFolioAccent? Show(Player owner, Creature target, FolioAction action, FolioBeat beat,
        Vector2 origin,LibrarianSpineSocket socket = LibrarianSpineSocket.Book,long generation = 0)
    {
        if (!LibrarianCardVfx050.Available(owner) || NCombatRoom.Instance is not { } room
            || room.GetCreatureNode(target)?.Hitbox is not { } box) return null;
        if (LibrarianCardVfx050.Active >= LibrarianPreferences050.Current.EffectLimit)
        { LibrarianCardVfx050.RecordDropped(); return null; }
        float clock=SaveManager.Instance.PrefsSave.FastMode==FastModeType.Fast?.62f:1;
        float duration=beat switch { FolioBeat.Prepare=>.38f, FolioBeat.Inscribe=>.78f, _=>.92f };
        var node=new LibrarianFolioAccent
        {
            Name="LibrarianFolio"+beat, _action=action, _beat=beat, _owner=owner, _socket=socket,
            _generation=generation, _duration=duration*clock
        };
        room.CombatVfxContainer.AddChild(node);
        float scale=box.GetGlobalTransform().Scale.Abs().X/Math.Max(.01f,room.CombatVfxContainer.GetGlobalTransform().Scale.Abs().X);
        node.Scale=Vector2.One*scale;
        node.GlobalPosition=origin;
        return node;
    }
    internal static bool TryResult(Creature target, Player? owner, string source, string stage, Vector2 point, out bool emitted)
    {
        emitted=false;
        if (owner is null) return false;
        FolioBeat? beat=(source,stage) switch
        {
            ("LifeSymphony","status")=>FolioBeat.Inscribe,
            ("LifeSymphony","trigger")=>FolioBeat.Bloom, _=>null
        };
        if (beat is null) return false;
        emitted=Show(owner,target,FolioAction.Music,beat.Value,point) is not null;
        return true;
    }
    public override void _EnterTree() => LibrarianCardVfx050.Enter();
    public override void _ExitTree() => LibrarianCardVfx050.Exit();
    public override void _Process(double delta)
    {
        _age+=(float)delta;
        if(_age>=_duration || !LibrarianCardVfx050.Available(_owner) || _owner.Creature.IsDead)
        { QueueFree(); return; }
        if(_beat==FolioBeat.Prepare)
        {
            if(!LibrarianSpineRuntime.TryGetSocket(_owner.Creature,_socket,out var socket) || socket.Generation!=_generation)
            { QueueFree();return; }
            GlobalPosition=socket.GlobalPosition;
        }
        QueueRedraw();
    }
    public override void _Draw()
    {
        var settings=LibrarianPreferences050.Current;
        float t=Mathf.Clamp(_age/_duration,0,1), a=settings.EffectOpacity/100f;
        if(settings.ReducedMotion)
        {
            if(_beat!=FolioBeat.Prepare) Stamp(this,FolioMark.Shoot,
                new Vector2(58,16),new Vector2(54,58),0,a*(1-Ease(t)));
            return;
        }
        switch(_beat)
        {
            case FolioBeat.Prepare: DrawPreparation(t,a); break;
            default: DrawScore(t,a,settings.Particles); break;
        }
    }
    private void DrawPreparation(float t,float alpha)
    {
        float lift=Out(t/.40f), a=alpha*(.45f+.55f*lift);
        switch(_action)
        {
            case FolioAction.Fire:
                Stamp(this,FolioMark.Quill,new Vector2(9,-8*lift),new Vector2(42+35*lift,38+20*lift),-.65f+.26f*lift,a);break;
            case FolioAction.Needles:
                for(int i=0;i<3;i++)
                    Stamp(this,FolioMark.Needle,new Vector2(12,-3-i*6)*lift,new Vector2(53,47),-.28f+(i-1)*.29f*lift,a);
                break;
            case FolioAction.Tide:
                Stamp(this,FolioMark.Crest,new Vector2(3,-8),new Vector2(58+22*lift,30+20*lift),-.16f,a);break;
            case FolioAction.Music:
                Stamp(this,FolioMark.Leaf,new Vector2(12,-10),new Vector2(51,40),-.66f*lift,a);
                Glint(this,new Vector2(22,-24),5*lift,Ivory,a);break;
        }
    }
    private void DrawScore(float t,float alpha,bool particles)
    {
        bool bloom=_beat==FolioBeat.Bloom;
        float write=Out(t/(bloom?.48f:.60f)), erase=Ease((t-.62f)/.38f), fade=1-erase;
        Vector2 start=new(26,26), tip=bloom?new(173,-76):new(121,-45);
        Vector2 b=new(73,-27), c=bloom?new(125,56):new(115,31);
        int lines=bloom?3:2;
        for(int j=0;j<lines;j++)
        {
            for(int i=0;i<_curve.Length;i++)
            {
                float k=i/(float)(_curve.Length-1), s=Mathf.Lerp(erase*.84f,Math.Max(erase*.84f,write),k);
                _curve[i]=Bezier(start,b,c,tip,s)+new Vector2(0,(j-1)*8*Mathf.Sin(s*Mathf.Pi));
            }
            Stroke(this,_curve,j==1?Brass:Leaf,j==1?4.5f:2.6f,alpha*fade);
        }
        // The first phrase writes the stalk. Only the real end-turn power opens the whole spray.
        int leaves=bloom?6:4;
        for(int i=0;i<leaves;i++)
        {
            float at=.20f+i*.12f, growth=Out((write-at)/.23f);
            if (growth<=0) continue;
            var root=Bezier(start,b,c,tip,at); float flip=i%2==0?-1:1;
            float rotation=flip<0?-1.14f+.14f*growth:.39f-.16f*growth;
            var center=root+new Vector2(flip*7,-5)*growth;
            float width=(bloom?49:31)*growth;
            Stamp(this,FolioMark.Leaf,center,new Vector2(width,width*.82f),rotation,alpha*fade);
        }
        var end=Bezier(start,b,c,tip,write);
        if(bloom) Stamp(this,FolioMark.Shoot,end+new Vector2(0,-9*write),new Vector2(91,105)*write,-.12f,alpha*fade);
        else Glint(this,end,7, Ivory,alpha*fade);
        if(!particles || !bloom) return;
        for(int i=0;i<5;i++)
        {
            float rise=Ease((t-.12f-i*.045f)/.72f);
            var mote=Bezier(start,b,c,tip,.25f+i*.15f)+new Vector2(7*Mathf.Sin(rise*4+i),-rise*(18+3*i));
            Glint(this,mote,3+i%3, Ivory,alpha*Mathf.Sin(rise*Mathf.Pi)*fade);
        }
    }
}
