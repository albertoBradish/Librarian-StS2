using Godot;

namespace Librarian.Mechanics;

public partial class LibrarianCardFlightVfx
{
    // Captured when one due window is removed from ChargedStrikePower. Other windows may
    // still be counting their own damage, including damage done by this very payout.
    internal decimal RecordedDamage { get; init; }

    private static readonly Color Vellum = new("eed7a4"), PageShadow = new("a28366");
    private static readonly Color Etching = new("352d39");
    private static readonly Color Sapwood = new("cca667"), EndGrain = new("815046");

    private void EatMargin(Vector2 center, float u, float t, float tail, float a, bool detail)
    {
        float unroll = Beat(.02f, .46f, t);
        float crawl = Beat(.19f, .79f, t);
        float close = Beat(.63f, 1, t);
        float rip = Beat(.05f, .61f, tail);
        float openHole = .42f * close + .58f * Beat(0, .29f, tail);
        float width = 2 + 40 * unroll;
        var pivot = center + new Vector2(-26 + 33 * unroll - 4 * rip, 2 - 10 * unroll) * u;
        var down = Vector2.Down.Rotated(.22f - .48f * unroll + .14f * rip);
        var across = new Vector2(down.Y, -down.X);
        // One edge rolls out from the spine. The far edge curls back toward the viewer.
        Vector2 P(float x, float y)
        {
            float f = x / width;
            float camber = MathF.Sin(f * Mathf.Pi) * (3 + 4 * (1 - unroll));
            float lift = f * (1 - unroll) * 11 + f * f * 3.6f;
            return pivot + (across * (x - 21 + 3 * rip * f) + down * (y + camber - lift)) * u;
        }
        float holeY = -4;
        float radiusY = 19f * openHole, radiusX = 20f * openHole;
        float centerX = width * .68f;
        float extent(float y)
        {
            if (radiusY < .01f) return 0;
            float v = Math.Abs((y - holeY) / radiusY);
            if (v >= 1) return 0;
            return radiusX * MathF.Sqrt(1 - v * v) * (.97f + .07f * MathF.Cos(y * .68f));
        }
        void Face(float y, float next, float left, float right, float topLeft, float topRight, Color shade)
        {
            if (right - left <= .01f || topRight - topLeft <= .01f) return;
            Panel(P(left,y), P(right,y), P(topRight,next), P(topLeft,next), A(shade,a));
        }
        // A real aperture. Nothing is painted in the middle, so whatever is behind the
        // scroll remains visible through it on bright battlefields and on dark ones.
        for (int band = 0; band < 32; band++)
        {
            float y = -32 + 2 * band, next = y + 2;
            float hole = extent(y), nextHole = extent(next);
            Color page = band < 2 || band > 29 ? GoldLeaf : Vellum;
            if (hole + nextHole < .001f)
                Face(y,next,0,width,0,width,page);
            else
            {
                Face(y,next,0,centerX-hole,0,centerX-nextHole,page);
                Face(y,next,centerX+hole,width,centerX+nextHole,width,page);
                DrawLine(P(centerX-hole,y),P(centerX-nextHole,next),A(PageShadow,a),1.7f*u,true);
                if (centerX + Math.Max(hole,nextHole) < width) DrawLine(P(centerX+hole,y),P(centerX+nextHole,next),A(Etching,a*.83f),1.6f*u,true);
            }
        }
        DrawLine(P(0,-31),P(0,33),A(Etching,a),2.3f*u,true);
        if (unroll > .13f)
        {
            // Uneaten parts of the rubric stay pinned to the paper. Letter fragments
            // missing from the aperture appear in the wake of the bite.
            for (int line = 0; line < 6; line++)
            {
                float y = -23 + line * 8;
                float inner = width * .12f;
                float end = width * (line % 3 == 0 ? .71f : .88f);
                float hole = extent(y);
                float firstEnd = hole > 0 ? Math.Min(end,centerX-hole-1.3f) : end;
                if (firstEnd > inner) DrawLine(P(inner,y), P(firstEnd,y), A(line==0?ClaspCopper:Etching,a), (line==0?2.5f:1.7f)*u,true);
                float run = centerX + hole + 1.5f;
                if (hole > 0 && end > run) DrawLine(P(run,y),P(end,y),A(Etching,a),1.6f*u,true);
                if (line is 2 or 4)
                    DrawLine(P(width*.14f,y+2),P(width*.14f,y-2),A(Etching,a),1.5f*u,true);
            }
        }
        // A gilt roller, with a short dark crease beneath it, marks the loose edge.
        var roller = P(width,0);
        float rollerWidth = (4.2f - 2f * unroll) * u;
        if(openHole < .64f)
        {
            PrintedRibbon(P(width,-32),roller + across * 2 * u,P(width,34),rollerWidth,A(PageShadow,a));
            DrawLine(P(width,-30),P(width,29),A(Parchment,a*.94f),1.65f*u,true);
        }
        else
        {
            DrawLine(P(width,-30),P(width,-20),A(Parchment,a),2*u,true);
            DrawLine(P(width,11),P(width,29),A(Parchment,a),2*u,true);
        }
        if (crawl > 0)
        {
            var pathStart = P(width+9,28);
            var pathEnd = P(centerX+7.5f,holeY-1);
            var head = pathStart.BezierInterpolate(P(width+28,9),P(width+12,-11),pathEnd,crawl)
                + across * (27 * rip * u) + down * (14 * rip * u);
            var jaw = new Vector2(-1,-.06f).Rotated(.84f*(1-crawl) + .46f*rip);
            MarginWorm(head,jaw,u*(.32f+.72f*Beat(.12f,.56f,t)-.32f*rip),t+tail,detail,a);
        }
        if (!HasContact) return;
        float tumble = Beat(0,.69f,tail);
        var holeCenter = P(centerX,holeY);
        int fragments = detail ? 5 : 3;
        for (int n = 0; n < fragments; n++)
        {
            float angle = -.68f + n * .69f;
            var ray = Vector2.FromAngle(angle);
            var fleck = holeCenter + ray * (9 + tumble * (14 + (n%2)*7)) * u
                + down * (5 * tumble * tumble * u);
            var serif = across.Rotated(.62f * n - .47f * tumble);
            PrintedFacet(fleck-serif*4.2f*u,fleck+serif*5.2f*u,Perp(serif)*2.1f*u,A(Etching,a));
            if (detail && n%2==0)
                DrawLine(fleck,fleck + Perp(serif)*3.6f*u,A(Vellum,a),1.2f*u,true);
        }
    }

    private void MarginWorm(Vector2 head, Vector2 jaw, float u, float phase, bool detail, float alpha)
    {
        var normal = Perp(jaw);
        for (int joint = 4; joint >= 0; joint--)
        {
            float radius = 13 - joint * 1.5f;
            var body = head - jaw*(11*joint*u) + normal*((7*Mathf.Sin(phase*8 - joint*.77f)+joint*(5-joint)*2.8f)*u);
            Oval(body,jaw,(radius+4)*u,radius*u,Etching,alpha);
            Oval(body-normal*1.5f*u,jaw,(radius+2)*u,(radius-1.8f)*u,new Color("743b77"),alpha);
            for (int wing=-1; wing<=1; wing+=2)
            {
                var shell = body+normal*(wing*radius*.31f*u);
                PrintedRibbon(shell-jaw*(radius-1)*u,shell+normal*(wing*radius*.65f*u),
                    shell+jaw*(radius+2)*u,(joint==0?4.6f:3.7f)*u,A(wing<0?new Color("d284b4"):new Color("532750"),alpha));
                if (detail && joint<3)
                {
                    var shin = body-jaw*5*u+normal*wing*radius*.66f*u;
                    PrintedRibbon(shin,shin-jaw*5*u+normal*wing*8*u,shin+jaw*3*u+normal*wing*11*u,
                        2*u,A(Etching,alpha));
                }
            }
            if (joint!=0) continue;
            var hinge=body+jaw*8*u;
            for (int tooth=-1;tooth<=1;tooth+=2)
            {
                var root=hinge+normal*(tooth*6*u);
                var tip=hinge+jaw*(18*u)+normal*(tooth*2*u);
                PrintedRibbon(root,root+jaw*9*u+normal*tooth*8*u,tip,3.5f*u,A(Parchment,alpha));
                Oval(body+jaw*4.8f*u+normal*tooth*6*u,jaw,2.5f*u,2*u,Etching,alpha);
            }
        }
    }

    private void CompressRings(Vector2 center, float w, float u, float t, float tail, float a, bool detail)
    {
        // Severity changes weight, not the number of attacks or the gameplay value.
        float weight = (float)Math.Min(RecordedDamage, 96m) / 96f;
        int rings = RecordedDamage >= 42 ? 5 : RecordedDamage >= 14 ? 4 : 3;
        float wind = Beat(0,.50f,t);
        float crunch = Beat(.54f,1,t);
        float burst = Beat(0,.41f,tail);
        float recoil = Beat(.40f,1f,tail);
        float broad = Math.Clamp(w * (1+.14f*weight),33,72);
        var direction = Vector2.Right.Rotated(-.18f);
        var pointer=Vector2.FromAngle(.97f-.88f*crunch);
        var seat=center+pointer*((broad+5)*u*(1-.59f*crunch));
        PrintedFacet(seat-pointer*17*u,seat+pointer*10*u,Perp(pointer)*8*u,A(Coals,a*(1-burst)));
        DrawLine(center,seat,A(GoldLeaf,a*(1-burst)),3*u,true);
        // Draw the near and far halves separately. They meet to compress the annual
        // rings, then shear along the same diagonal fracture as the copper binding.
        for (int side = -1; side <= 1; side += 2)
        {
            Vector2 shard = center + new Vector2(side * burst*(16+13*weight),-side*burst*8 + recoil*recoil*10) * u;
            for (int i = 0; i < rings; i++)
            {
                float phase = Beat(i*.038f,.46f+i*.03f,t);
                float radius = ((.47f+.53f*phase)*(broad*(.52f+.12f*i))+6*wind) * (1-.66f*crunch) + burst*(15+3*i);
                var ink = i==0 ? Parchment : i==rings-1 ? Sapwood : i%2==0 ? EndGrain : GoldLeaf;
                var knot = shard + new Vector2(-3 + i*1.35f,2f - i*.68f) * u;
                var bearing = direction.Rotated(side*(.16f*wind - .19f*crunch + .22f*burst));
                float start = side<0 ? 1.40f : -1.78f;
                // Fine interruptions make the inner whorls read as cut timber instead of a reticle.
                Bow(knot,bearing,radius*u,radius*.77f*u,start,2.85f-.08f*i,
                    (i==rings-1?5.6f:2.5f)*u,ink,a*phase);
                if (i==rings-1)
                {
                    Bow(knot,bearing,(radius+4)*u,(radius*.77f+3)*u,start+.38f,1.44f,
                        2.0f*u,Etching,a*phase);
                    // Three short rays of medullary grain stay attached to either chunk.
                    for (int cut = 0; cut < 3; cut++)
                    {
                        float phi = start+.28f+cut*.86f;
                        var radial = bearing * Mathf.Cos(phi) + Perp(bearing)*(.77f*Mathf.Sin(phi));
                        DrawLine(knot+radial*(radius-2)*u,knot+radial*(radius+3+cut%2*3)*u,
                            A(Parchment,a*.82f*phase),2.1f*u,true);
                    }
                }
            }
            if (HasContact)
            {
                // Exposed end grain, a narrow gold lip and splinters stay on the same split faces.
                var origin = shard + new Vector2(-side*3,side*2)*u;
                var tip = origin + new Vector2(side*(15+10*weight), -side*25) * u;
                var knee = origin + new Vector2(side*7, -side*7)*u;
                PrintedFacet(origin,tip,Perp((tip-origin).Normalized())*(4.7f+2f*weight)*u,A(EndGrain,a));
                DrawLine(origin,knee,A(Parchment,a),2.8f*u,true);
                DrawLine(knee,tip,A(GoldLeaf,a),2.1f*u,true);
                int chips = detail ? 3 : 1;
                for (int j=0;j<chips;j++)
                {
                    var axis = Vector2.FromAngle(side<0 ? -2.75f+.50f*j : -.8f+.58f*j);
                    var chip = center + axis*((11 + (30+16*weight+8*j)*burst)*u)
                        + Vector2.Down*(19*recoil*recoil*u);
                    PrintedFacet(chip-axis*8*u,chip+axis*(3+j)*u,Perp(axis)*(2.3f+.45f*j)*u,
                        A(j==1?Sapwood:GoldLeaf,a*(1-.36f*recoil)));
                }
            }
        }
        float cutaway = HasContact ? 1-.66f*burst : Beat(.52f,.98f,t);
        if (cutaway>.01f)
        {
            var ray = Vector2.FromAngle(-.98f);
            float length = (6+15*cutaway+8*weight) * u;
            var notch = center + ray*2*u;
            PrintedRibbon(notch-ray*length,notch+Perp(ray)*5*u,notch+ray*length,
                (2.2f + 3.5f*cutaway)*u,A(HasContact?Parchment:EndGrain,a));
        }
    }
}
