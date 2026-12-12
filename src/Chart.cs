using System;
using System.Collections.Generic;
using UnityEngine;

namespace Wayfinder {
public sealed partial class Survey {
    static readonly Color gold=new Color(1,.859f,.514f),dusk=new Color(.07f,.075f,.105f);
    sealed class Sheet {
        public Rect box;
        public Room v;
        public int near;
        public float fade;
        public Vector2 p=>box.center;
    }
    readonly Dictionary<Room,Sheet> paper=new Dictionary<Room,Sheet>();
    readonly HashSet<Room> ribbon=new HashSet<Room>();
    readonly List<Vector2> penPath=new List<Vector2>();
    readonly List<Rect> placed=new List<Rect>();
    readonly Dictionary<Edge,Vector2> offsets=new Dictionary<Edge,Vector2>();
    struct Lane {public Vector2 from,to;public Color color;public float w;}
    readonly List<Lane> lanes=new List<Lane>();
    static string Caption(Room v)=>v.area==v.Name?v.Name:v.area+"   ·   "+v.Name;

    void ShowChart(float mid,float top){
        var aim=a.target;
        var dest=aim?.room;
        var r=new Rect(mid-676,top+115,1352,401);
        Title(Caption(room),mid-462,top+67,431,23,ivory);
        Title(dest!=null?Caption(dest):"附近通路",mid+462,top+67,431,23,pearl);
        Center(trail,mid-462,top+98,386,2,silver);
        Center(trail,mid+462,top+98,386,2,silver);
        var lo=room.xy-room.span*.5f;var hi=room.xy+room.span*.5f;
        ribbon.Clear();ribbon.Add(room);
        foreach(var e in a.route){
            lo=Vector2.Min(lo,e.b.xy-e.b.span*.5f);
            hi=Vector2.Max(hi,e.b.xy+e.b.span*.5f);
            ribbon.Add(e.b);
        }
        var size=hi-lo;
        bool narrow=size.y>size.x*.69f&&a.route.Count>=5;
        if(narrow){r.x+=68;r.width-=527;}
        float zoom=Mathf.Min((r.width-142)/Mathf.Max(narrow?145:365,size.x),(r.height-72)/Mathf.Max(134,size.y));
        float lateral=narrow?Mathf.Clamp((r.width-136)/(size.x*zoom),1,1.48f):1;
        var center=(lo+hi)*.5f;
        Vector2 Pos(Room v){
            var rel=(v.xy-center)*zoom;return r.center+new Vector2(rel.x*lateral,-rel.y);
        }
        if(paper.Count==0){
            foreach(var z in a.rooms.Values)paper[z]=new Sheet{v=z};
            foreach(var e in a.edges)offsets[e]=Passage(e.a,e.exit,e.xy);
        }
        foreach(var sh in paper.Values){
            var v=sh.v;var loc=Pos(v);var side=v.span*zoom;side.x*=lateral;
            sh.box=new Rect(loc-side*.5f,side);
            sh.near=ribbon.Contains(v)?0:8;
            sh.fade=0;
        }
        for(int d=0;d<3;d++)foreach(var e in a.edges){
            if(e.stag)continue;
            var x=paper[e.a];var y=paper[e.b];
            if(x.near==d&&y.near>d+1)y.near=d+1;
            if(y.near==d&&x.near>d+1)x.near=d+1;
        }
        foreach(var sh in paper.Values){
            if(sh.near==0){sh.fade=1;continue;}
            var loc=sh.p;
            float marginX=Math.Min(loc.x-r.x,r.xMax-loc.x)-.4f*sh.box.width;
            float marginY=Math.Min(loc.y-r.y,r.yMax-loc.y)-.4f*sh.box.height;
            float f=Mathf.Clamp01(Math.Min((marginX+4)/50,(marginY+3)/28));
            if(sh.near>3||f<=0)continue;
            float baseAlpha=sh.near==1?.64f:sh.near==2?.38f:.21f;
            sh.fade=baseAlpha*(sh.v.visited?1:.74f)*f;
        }
        // A quiet wash ties neighboring rooms together without implying new connections.
        foreach(var sh in paper.Values){
            if(sh.near>1||sh.fade<.15f)continue;
            var p=sh.p;
            Center(halo,p.x,p.y,sh.box.width+174,sh.box.height+150,Fade(Wash(sh.v),.103f*sh.fade));
        }
        lanes.Clear();
        foreach(var e in a.edges){
            var x=paper[e.a];var y=paper[e.b];
            if(e.stag||x.fade==0||y.fade==0||(x.near>=3&&y.near>=3))continue;
            var b=Opposite(e);
            if(b!=null&&String.CompareOrdinal(e.a.id,e.b.id)>0)continue;
            var start=Gate(e);var finish=b==null?y.p:Gate(b);
            bool door=e.exit.StartsWith("door")||e.entry.StartsWith("door")||e.exit.StartsWith("room")||e.entry.StartsWith("room");
            if(door){start=x.p;finish=y.p;}
            if((start-finish).magnitude>zoom*(door?73:54))continue;
            float alpha=Math.Min(x.fade,y.fade);
            var tint=Color.Lerp(Wash(x.v),Wash(y.v),.5f);
            lanes.Add(new Lane{from=Vector2.Lerp(start,x.p,.33f),to=Vector2.Lerp(finish,y.p,.33f),w=Mathf.Clamp(zoom*2.3f,1.8f,5.2f),color=Fade(tint,alpha*.86f)});
        }
        foreach(var g in lanes)Thread(g.from,g.to,Fade(silver,g.color.a*.63f),g.w+1.5f);
        foreach(var g in lanes)Thread(g.from,g.to,g.color,g.w);
        foreach(var sh in paper.Values){
            if(sh.fade<=0)continue;
            var z=sh.box;
            Image(Etch(sh.v),z,Fade(Color.white,sh.fade));
            if(sh.near!=0&&sh.fade>.30f&&sh.v.missed>0&&zoom>.84f)
                Pin(sh.p,3.45f,Fade(pearl,.9f),true);
        }
        var lit=aim!=null&&aim.Clear;
        var stroke=lit?gold:silver;
        penPath.Clear();
        foreach(var e in a.route){
            var x=paper[e.a];var y=paper[e.b];
            var back=Opposite(e);
            if(e.stag){
                Flush(stroke);
                var step=y.p-x.p;
                float len=step.magnitude;
                for(float i=10;i<len-9;i+=10){
                    var u=x.p+step*(i/len);
                    Center(orb,u.x,u.y,4,4,stroke);
                }
                continue;
            }
            var l=Gate(e);var t=back==null?Vector2.Lerp(x.p,y.p,.77f):Gate(back);
            if(penPath.Count==0)penPath.Add(x.p);
            if(!e.exit.StartsWith("door")&&!e.entry.StartsWith("door")&&!e.exit.StartsWith("room")&&!e.entry.StartsWith("room")){
                penPath.Add(Vector2.Lerp(l,x.p,.24f));
                penPath.Add(Vector2.Lerp(t,y.p,.24f));
            }
            penPath.Add(y.p);
        }
        Flush(stroke);
        for(int j=0;j<a.route.Count-1;j++){
            var v=a.route[j].b;var p=paper[v].p;
            Center(orb,p.x,p.y,7.2f,7.2f,Fade(dusk,.75f));
            Center(orb,p.x,p.y,4.4f,4.4f,lit?pearl:stroke);
        }
        placed.Clear();
        var here=paper[room].p;
        if(a.route.Count>0){
            var end=paper[dest].p;
            Center(halo,end.x,end.y,49,47,deep);
            Pin(end,12+wave,stroke);
            Pin(end,4,stroke,true);
            WriteCallout(dest,r,stroke,19,true);
        }
        if(a.route.Count>=2){
            var next=paper[a.Next.b].p;
            var v=(next-here).normalized;
            var n=new Vector2(v.y,-v.x);
            if((next-here).magnitude>27){
                var tip=next+v*4;
                Center(orb,next.x,next.y,17,17,dusk);
                Line(tip-v*8+n*5,tip,pearl,2.8f);Line(tip-v*8-n*5,tip,pearl,2.8f);
            }
        }
        Center(halo,here.x,here.y,50,50,deep);
        PlayerDot(here,7.7f);
        WriteCallout(room,r,ivory,19,true);
        if(a.route.Count>=4)WriteCallout(a.Next.b,r,pearl,17,false);
        if(a.route.Count>=7){
            int lastLabel=1;
            for(int j=2;j<a.route.Count-2;j++){
                var e=a.route[j];
                if(e.a.area==e.b.area||j-lastLabel<2)continue;
                if(WriteCallout(e.b,r,Color.Lerp(Wash(e.b),ivory,.67f),17,false))lastLabel=j;
            }
            if(a.route.Count>=12&&placed.Count<6){
                var v=a.route[a.route.Count/2].b;
                if(v.Name!=v.area)WriteCallout(v,r,silver,16,false);
            }
        }
        if(narrow)Directions(mid+396,top+169,stroke);
        var category=a.Tab=="就近"?"全部拾遗":a.Tab=="112%"?"完成度明细":a.Tab;
        Title(category,mid-492,top+652,270,25,ivory);
        Title(a.got[a.Tab]+"   /   "+a.totals[a.Tab],mid-492,top+692,270,20,pearl);
        Div(mid-492,top+728,218,.7f);
        Title("左右    翻阅类别",mid-492,top+762,285,18,silver);
        Title(filters[a.filter],mid+492,top+652,270,25,ivory);
        Title((a.Index+1)+"   /   "+a.view.Count,mid+492,top+692,270,20,pearl);
        Div(mid+492,top+728,218,.7f);
        Title("上下    切换目标",mid+492,top+762,285,18,silver);
    }
    void Directions(float cx,float y,Color tone){
        Title("沿  途  指  引",cx,y,308,23,ivory);
        Div(cx,y+34,231,.72f);
        int count=Math.Min(4,a.route.Count);
        for(int j=0;j<count;j++){
            var e=a.route[j];float py=y+79+j*58;
            var p=new Vector2(cx-146,py);
            if(j<count-1)Thread(p+new Vector2(0,10),p+new Vector2(0,48),Fade(silver,.48f),1.35f);
            Pin(p,j==0?7:4,j==0?tone:silver,j!=0);
            Text(e.Name,cx-121,py-14,127,30,17,j==0?tone:silver,TextAnchor.MiddleLeft);
            Title(e.b.Name,cx+96,py,189,18,j==0?ivory:silver);
        }
    }
    static Edge Opposite(Edge e){
        foreach(var rev in e.b.exits)if(rev.b==e.a&&rev.exit==e.entry)return rev;
        return null;
    }
    Vector2 Gate(Edge e){
        var sh=paper[e.a];
        return sh.p+Vector2.Scale(sh.box.size,offsets[e]);
    }
    readonly List<Vector2> smoothInk=new List<Vector2>();
    void Flush(Color col){
        if(penPath.Count<2)return;
        smoothInk.Clear();smoothInk.Add(penPath[0]);
        for(int i=1;i<penPath.Count-1;i++){
            var p=penPath[i];
            var u=Vector2.Lerp(p,penPath[i-1],.27f);
            var v=Vector2.Lerp(p,penPath[i+1],.27f);
            smoothInk.Add(u);smoothInk.Add(.5f*p+.25f*(u+v));smoothInk.Add(v);
        }
        smoothInk.Add(penPath[penPath.Count-1]);
        for(int pass=0;pass<2;pass++){
            float w=pass==0?5.2f:2.75f;
            Color c=pass==0?Fade(deep,.60f):col;
            for(int i=1;i<smoothInk.Count;i++){
                var q=smoothInk[i];var dir=(q-smoothInk[i-1]).normalized;
                Thread(smoothInk[i-1]-dir*.66f,q+dir*.66f,c,w);
            }
        }
        if(a.target!=null&&a.target.Clear){
            float travel=Mathf.Repeat(Time.unscaledTime*35,112);
            for(int i=1;i<smoothInk.Count;i++){
                var prev=smoothInk[i-1];var delta=smoothInk[i]-prev;
                float len=delta.magnitude;
                while(travel<len){
                    var pt=prev+delta*(travel/len);
                    Center(spark,pt.x,pt.y,18,21,Fade(pearl,.89f));
                    Center(orb,pt.x,pt.y,3.7f,3.7f,ivory);
                    travel+=112;
                }
                travel-=len;
            }
        }
        penPath.Clear();
    }
    static readonly Vector2[] calloutDirs={Vector2.down,Vector2.up,Vector2.left,Vector2.right,new Vector2(-1,-1),new Vector2(1,-1),new Vector2(-1,1),new Vector2(1,1)};
    bool WriteCallout(Room v,Rect map,Color ink,int font,bool force){
        var sh=paper[v];
        float w=v.Name.Length*font+12;
        var best=new Rect();float min=float.PositiveInfinity;
        foreach(var dir in calloutDirs){
            Vector2 p=sh.p+Vector2.Scale(dir,new Vector2(.37f*sh.box.width+w*.5f+7,.41f*sh.box.height+font+5));
            var b=new Rect(p.x-w*.5f,p.y-font*.8f,w,font*1.6f);
            b.x=Mathf.Clamp(b.x,map.x,map.xMax-b.width);b.y=Mathf.Clamp(b.y,map.y+1,map.yMax-b.height);
            float cost=(b.center-sh.p).magnitude*.012f;
            foreach(var prev in placed)if(b.Overlaps(prev))cost+=100;
            for(int j=0;j<a.route.Count;j++){
                var e=a.route[j];
                if(b.Contains((paper[e.a].p+paper[e.b].p)*.5f))cost+=11;
            }
            foreach(var other in paper.Values)if(other.fade>.1f&&b.Overlaps(other.box)){
                if(b.Contains(other.p)&&other.near==0)cost+=50;else cost+=other.near==0?5:other.fade;
            }
            if(cost<min){min=cost;best=b;}
        }
        if(min>=(force?98:5))return false;
        placed.Add(best);
        var pt=best.center;
        Center(halo,pt.x,pt.y,w*1.91f,font*3.8f,Fade(deep,.91f));
        Center(halo,pt.x,pt.y,w*1.86f,font*2.96f,Fade(deep,.72f));
        var anchor=new Vector2(Mathf.Clamp(sh.p.x,best.x+5,best.xMax-5),Mathf.Clamp(sh.p.y,best.y+3,best.yMax-3));
        Vector2 toward=anchor-sh.p;
        if(toward.magnitude>16){
            var n=toward.normalized;
            Thread(sh.p+n*(force?12:8),anchor-n*3,Fade(ink,.6f),1.23f);
            Center(orb,anchor.x-n.x*3,anchor.y-n.y*3,2.8f,2.8f,Fade(ink,.78f));
        }
        Title(v.Name,pt.x,pt.y,w,font,ink);
        return true;
    }
}
}
