using Godot;

namespace Librarian.Mechanics;

public partial class LibrarianCardVisualRemasterMark
{
    private void DrawBinding(Vector2 at, float t, float fade, bool reduced)
    {
        float open = reduced ? 1 : Mathf.SmoothStep(0, .42f, t);
        float fall = reduced ? 0 : 1 - open;
        Vector2 seat = at + new Vector2(0, -13 * fall);
        switch (BookmarkSource)
        {
            case "EternalGrimoire":
                // A dark bound cover opens about a fixed gilt spine. Each leaf
                // reveals a ruled face before the clasp ribbons settle below it.
                Vector2 hinge = seat + new Vector2(-1, 9);
                var left = new Vector2(-9 - 17 * open, -23 + 5 * open);
                var right = new Vector2(6 + 18 * open, -24 + 7 * open);
                var leather = new Color("423347");
                PageLeaf(hinge + new Vector2(-2, 2), left + new Vector2(-3, 0), 9, leather, Gold, fade);
                PageLeaf(hinge + new Vector2(2, 2), right + new Vector2(2, 0), 9, leather, Gold, fade);
                for (int i = -1; i <= 1; i++)
                {
                    var axis = new Vector2(i * (3 + 19 * open), -28 + 6 * i * i);
                    PageLeaf(hinge, axis, i == 0 ? 3.1f : 5.8f, i == 0 ? Gold : Cream, i == 0 ? Cream : Gold, fade);
                    if (i == 0) continue;
                    var n = axis.Orthogonal().Normalized();
                    for (int line = 0; line < 3; line++)
                    {
                        var p = hinge + axis * (.34f + .16f * line);
                        DrawLine(p - n * 2.8f, p + n * (line == 2 ? 1.3f : 3.1f), Ink(leather, fade), 1.25f, true);
                    }
                }
                var tag = hinge + new Vector2(5 - 6 * open, 10 + 4 * open);
                InkRibbon(hinge, hinge + new Vector2(6, 3), tag + new Vector2(3, -3), tag,
                    0, 1, 2.3f, Gold, fade);
                return;
            case "FuelTheFire":
                for(int line=0;line<3;line++)
                    PageLeaf(seat+new Vector2(-17,-8+6*line),new(32,-3),3.5f,Umber,Cream,fade);
                var bottom=seat+new Vector2(-19+16*open,11);
                PageLeaf(bottom,new(36,1),4.5f,Soot,Honey,fade);
                InkRibbon(bottom,bottom+new Vector2(22,3),bottom+new Vector2(44,-8),
                    bottom+new Vector2(41,-21),0,1,4.6f,Vermilion,fade);
                return;
            case "ToBeContinued":
                // Stacked leaves fan open about the spine. The individual rule is stamped on top.
                for (int i = -1; i <= 1; i++)
                {
                    Vector2 axis = new Vector2(i * (4 + 11 * open), -19 + 5 * i * i);
                    PageLeaf(seat + new Vector2(0, 9), axis, 5, i == 0 ? Gold : Umber, Cream, fade * .8f);
                }
                break;
            case "RingCurriculum":
            case "Lifeline":
            case "CropRotation":
                for (int i = -1; i <= 1; i += 2)
                {
                    var start = seat + new Vector2(i * 3, 12);
                    var end = seat + new Vector2(i * (12 + 6 * open), -6 - 9 * open);
                    InkRibbon(start, start + new Vector2(i * 11, 1), end + new Vector2(i * 4, 4),
                        end, 0, 1, 2.6f, Fern, fade);
                    Facet(end + new Vector2(-i * 5, 6), end + new Vector2(i * 2, -4), 2.9f, Ink(Sap, fade));
                }
                break;
            case "TreeRingBurst":
                // A ruled brass dial is wound beside the wrist when the damage-
                // recording window opens. The unbroken rings pay out on a later turn.
                var dial=seat + new Vector2(0,-1);
                float winding=reduced ? 1 : Mathf.SmoothStep(.04f,.72f,t);
                DrawArc(dial,18,-2.65f,-2.65f+5.56f*(.08f+.92f*winding),42,Ink(Bark,fade),3.7f,true);
                DrawArc(dial,18,-2.65f,-2.65f+5.56f*(.08f+.92f*winding),42,Ink(Gold,fade),1.8f,true);
                for(int tick=0;tick<5;tick++)
                {
                    var spoke=Vector2.FromAngle(-2.6f+tick*1.26f);
                    DrawLine(dial+spoke*16,dial+spoke*(tick%2==0?21:19),Ink(Cream,fade),1.55f,true);
                }
                var pointer=Vector2.FromAngle(Mathf.Lerp(-2.65f,.97f,winding));
                DrawArc(dial,12,-2.65f,3.10f,28,Ink(Umber,fade),2.5f,true);
                DrawArc(dial,7,-2.65f,3.10f,22,Ink(Gold,fade),1.5f,true);
                Facet(dial-pointer*4,dial+pointer*21,4.4f,Ink(Vermilion,fade));
                DrawLine(dial,dial+pointer*19,Ink(Cream,fade),1.4f,true);
                return;
            case "SpacetimeTwist":
            case "OverlimitForm":
                DrawBookmark(seat,open,fade*.67f);
                return;
            case "AncientCatalog":
                for (int i = -1; i <= 1; i += 2)
                {
                    var p = seat + new Vector2(i * (19 + fall * 8), -13);
                    Curve(p + new Vector2(-i * 6, -4), p, p + new Vector2(i * 1, 15),
                        p + new Vector2(-i * 1, 22), Ink(Amethyst, fade), 2.3f);
                    Facet(p + new Vector2(-i * 4, 24), p + new Vector2(i * 1, 16), 3, Ink(Lilac, fade));
                }
                break;
            case "BlazingChapter":
            case "EmberBookmark":
            case "MultiplayerPlaceholderA":
                for (int i = -1; i <= 1; i += 2)
                {
                    var p = seat + new Vector2(i * 12, 8);
                    InkRibbon(p, p + new Vector2(i * 18, -4), p + new Vector2(i * 1, -15),
                        p + new Vector2(i * 7, -18 - 11 * open), 0, 1, 4, Vermilion, fade);
                }
                break;
            case "Sedimentation":
            case "EndlessTide":
            case "TidalMark":
                for (int i = -1; i <= 1; i += 2)
                {
                    var p = seat + new Vector2(i * 22, 5);
                    InkRibbon(p + new Vector2(-5, -4), p + new Vector2(5, -13), p + new Vector2(-9, 11),
                        seat + new Vector2(i * 3, 13), 0, 1, 2.9f, Aqua, fade);
                }
                break;
            case "ShiftingPages":
                PageLeaf(seat + new Vector2(0, 10), new Vector2(-14 * open, -27), 5, Ocean, Aqua, fade);
                PageLeaf(seat + new Vector2(2, 9), new Vector2(13 * open, -28), 6, Umber, Cream, fade);
                break;
        }
        DrawBookmark(seat, open, fade);
    }

    private void PageLeaf(Vector2 root, Vector2 axis, float width, Color face, Color edge, float alpha)
    {
        var n = axis.Orthogonal().Normalized() * width;
        var tip = root + axis;
        _facet[0] = root - n * .75f;
        _facet[1] = root + n;
        _facet[2] = tip + n * .65f + new Vector2(0, -2);
        _facet[3] = tip - n;
        DrawColoredPolygon(_facet, Ink(face, alpha));
        DrawLine(_facet[1], _facet[2], Ink(edge, alpha), 1.8f, true);
        DrawLine(_facet[2], _facet[3], Ink(edge, alpha), 1.35f, true);
    }

    private void DrawWorkingPages(float t, float fade, bool reduced)
    {
        float open = reduced ? .94f : Mathf.SmoothStep(0, .53f, t);
        float tuck = reduced ? 0 : Mathf.SmoothStep(.57f, 1, t);
        bool index = BookmarkSource is "ZeroSearch" or "DryBranchSearch";
        bool copy = BookmarkSource == "Transcribe";
        int count = copy ? 2 : BookmarkSource is "Springwater" or "CirculationNotes" ? 1 : 3;
        var hinge = new Vector2(-5, 12 - 6 * open);
        if (BookmarkSource=="CirculationNotes")
        {
            float fan=reduced?1:Mathf.SmoothStep(.21f,.65f,t);
            // Only fan out cards the recipient actually drew, including partial hands.
            int leaves=Math.Clamp(PageCount,1,4);
            for(int i=0;i<leaves;i++)
            {
                float lane=i-(leaves-1)*.5f;
                var basePt=hinge+new Vector2(lane*14*fan-33*(1-open),4);
                if(i!=0 && fan<.12f)continue;
                var thrust=new Vector2(17+lane*24*fan,-42+6*lane*lane);
                PageLeaf(basePt,thrust,leaves==1?15:12,Cream,Ocean,fade);
                DrawLine(basePt+thrust*.3f,basePt+thrust*.78f,Ink(Deep,fade),3,true);
            }
            return;
        }
        for (int i = 0; i < count; i++)
        {
            float spread = count == 1 ? -.45f : i / (count - 1f) * 2 - 1;
            var origin = hinge + new Vector2(spread * (copy ? 21 : 8) * open, (i - 1) * 3);
            var axis = new Vector2(spread * (8 + 22 * open - 4 * tuck), -34 + 8 * spread * spread);
            if (BookmarkSource == "Calibrate") { origin.X += i * 4 * open; axis.X *= .54f; }
            var tone = index ? Sap : BookmarkSource is "ChannelFlow" or "CirculationNotes" ? Aqua : Cream;
            PageLeaf(origin, axis, 9.5f, i == 1 ? Gold.Darkened(.27f) : new Color("775e50"), tone, fade);
            var normal = axis.Orthogonal().Normalized();
            for (int line = 0; line < 2; line++)
            {
                var p = origin + axis * (.47f + line * .16f);
                DrawLine(p - normal * 5, p + normal * (line == 0 ? 5 : 2), Ink(tone, fade * .88f), 1.9f, true);
            }
            if (index || copy)
                Facet(origin + axis * .87f, origin + axis + normal * 9 + Vector2.Up * 3, 4, Ink(index ? Fern : Lilac, fade));
        }
        if (BookmarkSource is "Springwater" or "ChannelFlow" or "CirculationNotes")
            InkRibbon(new(-28, 10), new(-50, -9), new(-8, -16), new(-19, -42),
                0, .31f + .69f * open, 4, BookmarkSource == "Springwater" ? Gold : Aqua, fade);
    }

    private void DrawWaveSpell(float t,float fade,bool detail,bool reduced)
    {
        float rise=reduced?1:Mathf.SmoothStep(0,.48f,t);
        float retreat=reduced?0:Mathf.SmoothStep(.53f,.98f,t);
        float wet=.18f+.82f*rise-.45f*retreat;
        // One swept sheet with independent foam and shade boundaries.
        void Sheet(Vector2 a, Vector2 b, Vector2 c, Vector2 d, float width)
        {
            var line=Vector2.Up*width*.86f;
            InkRibbon(a,b,c,d,0,1,width*1.17f,Deep,fade*.94f);
            InkRibbon(a,b+line*.32f,c+line*.32f,d,0,1,width*.92f,Ocean,fade*.91f);
            InkRibbon(a,b+line,c+line,d,0,1,width*.38f,Aqua,fade);
            InkRibbon(a,b+line*1.23f,c+line*1.23f,d,.12f,.94f,2.4f,Foam,fade);
        }
        switch(BookmarkSource)
        {
            case "BuildCanal":
                for(int s=-1;s<=1;s+=2)
                {
                    var root=new Vector2(s*119,-22);
                    var tip=new Vector2(s*(36-32*rise),-39*wet);
                    Sheet(root,new(s*90,9),new(s*25,3),tip,12);
                    InkRibbon(root+Vector2.Down*6,new(s*79,18),new(s*31,4),tip,0,.91f,3.5f,Gold,fade);
                }
                Facet(new(0,-7),new(0,-13-46*wet),7,Ink(Foam,fade));
                break;
            case "WaveCurtain":
                // A tall curling breaker on the outside of the casting hand.
                var heel=new Vector2(-73,7);
                var lip=new Vector2(114-22*retreat,-105*wet);
                Sheet(heel,new(97,10),new(32,-112*wet),lip,32*wet+7);
                Sheet(new(-46,12),new(122,13),new(62,-77*wet),new(124,-72*wet),12*wet);
                InkRibbon(lip-new Vector2(28,-5),lip+new Vector2(51,-20),lip+new Vector2(28,36),
                    lip+new Vector2(10,21),0,1,9*wet,Aqua,fade);
                if(detail) for(int i=0;i<3;i++)
                {
                    var tip=lip+new Vector2(5+17*i,-(22-4*i)*rise+45*retreat);
                    Facet(tip,tip+new Vector2(12,-7),3.3f,Ink(Foam,fade));
                }
                break;
            case "DeepSeaBarrier":
                // Successful exhausted cards thicken one broad low shelf, never duplicate it.
                float depth=14+3*Math.Min(5,PageCount);
                var start=new Vector2(-116,10);
                var end=new Vector2(116,10);
                float crest=-(32+30*wet);
                Sheet(start,new(-62,crest),new(62,crest),end,depth*wet);
                InkRibbon(start,new(-56,crest*.54f),new(58,crest*.56f),end,.1f,.9f,6,Deep,fade);
                for(int i=0;i<Math.Min(PageCount,4);i++)
                {
                    float x=(i%2==0?-1:1)*(45+13*i);
                    float sink=reduced?.65f:Mathf.SmoothStep(.05f*i,.58f+.05f*i,t);
                    var page=new Vector2(x,-85+sink*62);
                    PageLeaf(page,new(15-7*sink,-11-9*sink),7,Cream,Aqua,fade*(1-.88f*sink));
                }
                break;
            case "OpeningTide":
                for(int s=-1;s<=1;s+=2)
                {
                    float width=33+76*rise;
                    Sheet(new(s*2,-22),new(s*30,13),new(s*width,-5),new(s*width,-62*wet),19);
                    InkRibbon(new(s*width,-56*wet),new(s*(width+12),-77*wet),new(s*(width+38),-45*wet),
                        new(s*(width+22),-34*wet),0,1,6.1f,Foam,fade);
                }
                break;
            default:
                for(int s=-1;s<=1;s+=2)
                {
                    var edge=new Vector2(s*(72+13*rise),-39*(.16f+.84f*rise));
                    var a=new Vector2(s*3,4);var b=new Vector2(s*53,12);
                    var c=edge+new Vector2(-s*4,-26*(.16f+.84f*rise));
                    InkRibbon(a,b,c,edge,0,1,11.9f,Deep,fade);
                    InkRibbon(a,b,c,edge,0,1,8.8f,Ocean,fade);
                    InkRibbon(a,b+Vector2.Up*7.3f,c+Vector2.Up*7.3f,edge,0,1,2.9f,Aqua,fade);
                    InkRibbon(a,b+Vector2.Up*7.3f,c+Vector2.Up*7.3f,edge,.48f,.97f,1.75f,Foam,fade);
                    if(detail) InkRibbon(edge,edge+new Vector2(s*8,-5),edge+new Vector2(s*12,15),
                        edge+new Vector2(s*3,15),0,1,3.4f,Foam,fade);
                }
                break;
        }
    }

}
