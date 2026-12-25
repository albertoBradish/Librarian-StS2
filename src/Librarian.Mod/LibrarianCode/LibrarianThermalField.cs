using Godot;

namespace Librarian.Mechanics;

/// <summary>One local canvas pass, no scene copy or texture input. Every instance
/// uses the owning effect's clock, so pausing and reduced motion freeze the flow.</summary>
internal sealed class LibrarianThermalField
{
    internal enum Surface { Manuscript, Carbon, Roots, Steam, Wick }
    private static Shader? _shader;
    private readonly ColorRect _quad;
    private readonly ShaderMaterial _ink;

    // Submit the first pipeline while the battlefield is being assembled.
    // The transparent priming draw has no clock, hit, input or effect budget.
    internal static void Prime(Control display)
    {
        if (_shader is not null || DisplayServer.GetName()=="headless" ||
            !LibrarianPreferences050.Current.CardEffects) return;
        _shader = new Shader { Code = ThermalShader };
        var material = new ShaderMaterial { Shader = _shader };
        material.SetShaderParameter("cue", Vector4.Zero);
        material.SetShaderParameter("source_data", Vector4.Zero);
        var prime = new ColorRect
        {
            Name = "LibrarianThermalPrimer", Size = new Vector2(2,2),
            MouseFilter = Control.MouseFilterEnum.Ignore, Material = material
        };
        display.AddChild(prime);
        var cleanup = prime.CreateTween();
        cleanup.TweenInterval(.12);
        cleanup.TweenCallback(Callable.From(prime.QueueFree));
    }

    internal LibrarianThermalField(Node2D parent, Surface surface, Vector2 foot, Vector2 extent,
        float seed, int pass, float fuel)
    {
        _ink = new ShaderMaterial { Shader = _shader ??= new Shader { Code = ThermalShader } };
        _ink.SetShaderParameter("source_data", new Vector4(seed, pass, fuel, (float)surface));
        _quad = new ColorRect
        {
            Name = "LibrarianHeat", Size = extent,
            Position = foot - extent * new Vector2(.5f, .845f),
            Material = _ink, MouseFilter = Control.MouseFilterEnum.Ignore,
            ShowBehindParent = true, Visible = false
        };
        parent.AddChild(_quad);
    }

    internal void Update(float clock, float wind, float tail, float opacity, bool reduced)
    {
        bool contact = tail >= 0;
        _quad.Visible = opacity > .002f && (!reduced || contact);
        if (!_quad.Visible) return;
        float alpha = contact ? 1-Mathf.SmoothStep(.57f,1,tail) : Mathf.SmoothStep(0,.21f,wind);
        _ink.SetShaderParameter("cue", new Vector4(reduced ? .57f : clock,
            reduced ? 1 : wind, reduced ? .23f : tail, alpha*opacity));
    }

    // Fixed canvas shader authored with this mod. Coordinates are in local effect
    // space. Emission adds to the lit background, ash and paper occlude it.
    private const string ThermalShader = """
        shader_type canvas_item;
        render_mode unshaded, blend_premul_alpha;

        // x age (seconds), y wind-up, z elapsed after impact (-1 during wind-up), w opacity
        uniform vec4 cue;
        // x seed, y pass, z intensity, w material (0 manuscript, 1 coal, 2 roots, 3 steam, 4 pilot)
        uniform vec4 source_data;

        float jitter(vec2 i) {
            vec3 h = fract(vec3(i.xyx)*vec3(.1031,.1030,.0973));
            h += dot(h,h.yzx+33.33);
            return fract((h.x+h.y)*h.z);
        }
        float grain(vec2 p) {
            vec2 v=floor(p);
            vec2 f=fract(p);
            f=f*f*(3.-2.*f);
            return mix(mix(jitter(v),jitter(v+vec2(1.,0.)),f.x),
                       mix(jitter(v+vec2(0.,1.)),jitter(v+vec2(1.,1.)),f.x),f.y);
        }
        float eddies(vec2 p) {
            mat2 spin=mat2(vec2(1.72,1.21),vec2(-1.21,1.72));
            float n=.54*grain(p);
            p=spin*p+7.31;
            n+=.27*grain(p);
            p=spin*p+1.75;
            return n+.13*grain(p)+.06*grain(spin*p);
        }
        float soft(float x) {return clamp(x,0.,1.);}
        vec4 over(vec4 base,vec3 rgb,float opacity) {
            return base*(1.-opacity)+vec4(rgb,1.)*opacity;
        }
        void fragment() {
            vec2 p = vec2((UV.x-.5)*2.,(.845-UV.y)*2.);
            float sec=cue.x;
            float wind=cue.y;
            float hit=step(0.,cue.z);
            float tail=max(0.,cue.z);
            float seed=source_data.x;
            float chapter=source_data.y;
            float fuel=source_data.z;
            float kind=source_data.w;
            bool book=kind<.5;
            bool coal=kind>.5 && kind<1.5;
            bool roots=kind>1.5 && kind<2.5;
            bool steam=kind>2.5 && kind<3.5;
            bool pilot=kind>3.5;
            float open=smoothstep(0.,.42,wind);
            float flare=hit*(1.-smoothstep(.05,.63,tail));
            float fan=smoothstep(0.,.31,tail);
            float finale=book && chapter==3. ? 1. : 0.;
            float seal=book && chapter>=4. ? 1. : 0.;
            float split=book && chapter==2. ? 1. : 0.;
            float lean=sin(seed*11.73)*.19;
            float edge=(1.-smoothstep(.77,.994,abs(p.x)))*(1.-smoothstep(1.45,1.68,p.y))*smoothstep(-.28,-.08,p.y);
            // Slowly travelling vortices entrain a much faster, fine-scale rising field.
            float height=max(0.,p.y);
            vec2 plume=vec2(p.x-lean*height,p.y);
            float speed=steam?1.34:2.08;
            vec2 flow=vec2(plume.x*3.05+seed*13.,(plume.y-sec*speed)*1.62+seed);
            vec2 curl=vec2(eddies(flow+vec2(0.,sec*.36)),eddies(flow.yx+vec2(3.1,6.2)))-.5;
            plume.x+=curl.x*(.17+.47*height)+.046*sin(height*11.-sec*13.+seed)*height;
            plume.y+=curl.y*.18;
            float fire=eddies(vec2(plume.x*6.7+seed,plume.y*2.46-sec*5.9)+curl*1.08);
            float lace=grain(vec2(plume.x*16.,plume.y*7.-sec*17.)+curl*2.7);
            float v=fire*.86+lace*.14;
            float pool=exp(-4.7*p.x*p.x-27.*(p.y-.055)*(p.y-.055));
            vec4 col=vec4(0.);
            if(steam) {
                // A pressure front, followed by rolling billows. The exhaust curls back
                // under its own head as the jet loses pressure.
                float lift=smoothstep(0.,.77,tail);
                float y=p.y-.59*lift;
                float drift=sin(seed*27.)>.0 ? 1. : -1.;
                float x=p.x*drift-.25*height;
                float swell=.71+.42*fan;
                float turn=atan(y-.48,x+.08)+sec*2.8;
                vec2 cloud=vec2(x,y)+(.58*curl+.09*vec2(sin(turn),cos(turn)))*swell;
                float puff=length((cloud-vec2(.05,.46))*vec2(1.,1.19))-.39*swell;
                puff=min(puff,length((cloud-vec2(-.26,.33))*vec2(1.,1.28))-.22*swell);
                puff=min(puff,length((cloud-vec2(.36,.54))*vec2(1.,1.17))-.24*swell);
                float density=-puff+.26*(v-.5)-.24*smoothstep(.37,1.,tail);
                float exhaust=smoothstep(-.055,.046,density);
                float nozzle=1.-smoothstep(.018,.095,abs(x+curl.x*.12)-.32*height);
                nozzle*=smoothstep(-.025,.04,p.y)*(1.-smoothstep(.25,.69,p.y))*(1.-lift);
                vec3 steam_color=mix(vec3(.39,.32,.45),vec3(.93,.79,.76),smoothstep(-.036,.13,density+.16*curl.y));
                steam_color=mix(steam_color,vec3(1.,.995,.886),smoothstep(.06,.27,density+.24*(v-.4)+.06*y));
                col=over(col,steam_color,max(exhaust*.93,nozzle)*hit*(1.-smoothstep(.48,.96,tail)));
                col.rgb+=vec3(1.,.59,.24)*(.56*nozzle*hit+.48*pool*flare);
            } else {
                float erupt=smoothstep(.06,.98,wind);
                float life=1.-smoothstep(.17,.92,tail);
                float pressure=fuel*(.58+.42*erupt);
                float rise=(.18+.34*erupt+.35*flare+.48*finale*flare+.1*split)*pressure;
                float width=.47+.19*flare+.14*finale;
                if(coal){rise*=.87;width=.48+.20*fan;}
                if(roots){rise*=.77;width=.70;}
                if(pilot){rise=.46+.50*flare;width=.38+.24*flare;}
                float tongue=abs(plume.x);
                if(split>.5)tongue=abs(tongue-.31*(.28+.72*erupt+.28*fan));
                if(roots)tongue=abs(tongue-.53*(1.-erupt));
                float band=1.-smoothstep(.0,width,tongue);
                float body=rise*(.19+.82*band)*life;
                float gate=smoothstep(-.085,.019,p.y+.105*(v-.48));
                float column=body+.59*(v-.49)+.20*curl.y-plume.y;
                // Fingers of cooler gas cut into the rising column, leaving
                // short-lived, detached tongues over the main flame.
                column-=.23*smoothstep(.57,.82,lace)*smoothstep(.15,.78,height);
                float feed=soft(wind*2.0)*gate*(1.-smoothstep(width*.66,width+.09,tongue))*(1.-smoothstep(.6,.94,tail));
                float warm=column+.076*(lace-.5);
                float smoke=1.-smoothstep(.04,.56,abs(plume.x)+.44*(v-.6));
                smoke*=smoothstep(.06,.42,p.y)*(1.-smoothstep(.4+rise,1.1+rise,p.y))*smoothstep(.24,.68,fire);
                col=over(col,vec3(.19,.112,.16),smoke*open*(.18+.26*fan));
                // The light spills farther than the opaque core. RGB above alpha is
                // intentionally additive in premultiplied mode.
                float glow=exp(-3.8*p.x*p.x-4.*(p.y-.24)*(p.y-.24))*(.24+.52*flare)*pressure*life;
                col.rgb+=vec3(1.,.195,.014)*(glow+pool*(.55+.55*flare)*life)*erupt;
                float front=0.;
                if(book) {
                    // A ruled sheet with a moving fold. Fibre noise is in paper space,
                    // so the burn front cannot slide off the paper as its halves separate.
                    float fold=abs(p.x);
                    float angle=split*(.13+.57*erupt+.2*fan)+finale*(.52-.2*erupt)+seal*(.80-.73*erupt);
                    vec2 q=vec2(fold-.26*split*erupt-.10*fan,p.y-.10);
                    q=mat2(vec2(cos(angle),-sin(angle)),vec2(sin(angle),cos(angle)))*q;
                    q.y-=.33*q.x+.04*sin(7.*q.x+sec*5.+seed);
                    q.x/=(.34+.66*open);
                    float size=.5-.14*split-.07*finale;
                    float top=.32+.106*q.x+.036*cos(7.*q.x);
                    float rect=min(min(size-q.x,q.x+.002),min(top-q.y,q.y+.024));
                    vec2 fibre=vec2(q.x*sign(p.x),q.y);
                    float holes=eddies(fibre*10.+seed);
                    float cinder=holes*.36+q.x*.56+q.y*.27;
                    float burn=.03+.33*erupt+.46*smoothstep(.0,.58,tail)+.27*finale+.05*split;
                    if(seal>.5)burn=.085+.14*erupt+.67*smoothstep(.02,.54,tail);
                    float distance_to_ash=cinder-burn;
                    float page=smoothstep(-.008,.009,rect)*open;
                    float intact=smoothstep(-.023,.013,distance_to_ash)*page;
                    float line=abs(fract((q.y+q.x*.03)*12.)-.5);
                    float ink=(1.-smoothstep(.067,.145,line))*smoothstep(.035,.08,q.x)*(1.-smoothstep(.29,.43,q.x));
                    vec3 paper=mix(vec3(.84,.49,.19),vec3(1.,.88,.58),soft(.33+q.x+.24*holes));
                    paper=mix(paper,vec3(.22,.084,.075),.92*ink);
                    // On the last beat the two scorched covers compress along the
                    // spine. A molten brass inlay breaks up with the same burn mask.
                    if(seal>.5) {
                        float bevel=1.-smoothstep(.009,.025,abs(rect-.038));
                        float inlay=1.-smoothstep(.007,.023,abs(abs(q.x)+1.38*abs(q.y-.16)-.18));
                        paper=mix(vec3(.144,.048,.102),vec3(.37,.083,.079),holes);
                        paper=mix(paper,vec3(1.,.71,.23),max(bevel,inlay));
                    }
                    paper=mix(vec3(.102,.04,.07),paper,smoothstep(.035,.142,distance_to_ash));
                    front=(1.-smoothstep(.006,.053,abs(distance_to_ash)))*page;
                    paper=mix(paper,vec3(1.,.39,.03),front);
                    col=over(col,paper,intact);
                    col.rgb+=front*vec3(1.,.47,.08)*1.3;
                    feed*=1.-(.8+.19*seal)*intact;
                }
                float fire_alpha=smoothstep(-.064,.016,warm)*feed;
                vec3 flame=mix(vec3(.59,.036,.021),vec3(1.,.165,.013),smoothstep(-.03,.096,warm));
                flame=mix(flame,vec3(1.,.62,.035),smoothstep(.083,.29,warm));
                flame=mix(flame,vec3(1.,.956,.48),smoothstep(.31,.60,warm+.18*pool));
                flame=mix(flame,vec3(1.,1.,.91),smoothstep(.67,1.05,warm+.25*pool));
                col=over(col,flame,fire_alpha);
                col.rgb+=vec3(1.,.24,.012)*feed*(.16*exp(-abs(warm)*6.)+.17*flare);
                // Distinct, transient ground shock for the two final beats.
                if(hit>.5 && finale+seal>.5) {
                    float r=length(vec2(p.x,(p.y-.08)*3.12));
                    float wave=(1.-smoothstep(.014,.074,abs(r-.19-.70*fan+.06*curl.x)))*(1.-fan);
                    col.rgb+=vec3(1.,.68,.21)*wave*1.6;
                    if(seal>.5) {
                        float stroke=abs(p.y-.16-p.x*.085+.034*curl.x);
                        float weld=exp(-31.*stroke-5.*p.x*p.x);
                        col.rgb+=vec3(1.,.71,.32)*weld*2.2*(1.-smoothstep(.06,.55,tail));
                    }
                }
            }
            COLOR=col*cue.w*edge;
        }
        """;
}

