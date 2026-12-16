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

    readonly List<Edge> previewPath=new List<Edge>();
    void ShowChart(float mid,float top){
        var aim=overview?SelectedPin?.goal:a.target;
        if(overview)Atlas.RouteTo(aim,previewPath);
        var route=overview?previewPath:a.route;
        var dest=aim?.room;
        var r=overview?new Rect(mid-440,top+125,880,649):new Rect(mid-659,top+141,1318,422);
        Title(Caption(room),mid-451,top+81,410,22,ivory);
        Title(overview&&SelectedPin!=null?Caption(SelectedPin.room):dest!=null?Caption(dest):"附近通路",mid+451,top+81,410,22,pearl);
        Center(trail,mid-451,top+112,350,2,silver);
        Center(trail,mid+451,top+112,350,2,silver);
        var lo=room.xy-room.span*.5f;var hi=room.xy+room.span*.5f;
        ribbon.Clear();ribbon.Add(room);
        foreach(var e in route){
            lo=Vector2.Min(lo,e.b.xy-e.b.span*.5f);
            hi=Vector2.Max(hi,e.b.xy+e.b.span*.5f);
            ribbon.Add(e.b);
        }
        if(overview)foreach(var v in a.rooms.Values){
            lo=Vector2.Min(lo,v.xy-v.span*.5f);hi=Vector2.Max(hi,v.xy+v.span*.5f);
        }
        var size=hi-lo;
        bool narrow=!overview&&(size.y>size.x*.63f||size.x<211)&&route.Count>=2;
        if(narrow){r.width-=421;}
        float zoom=overview?Mathf.Min((r.width-82)/size.x,(r.height-36)/size.y):
            Mathf.Min((r.width-126)/Mathf.Max(narrow?168:348,size.x),(r.height-89)/Mathf.Max(narrow?163:145,size.y));
        float lateral=overview?Mathf.Min(1.48f,(r.width-59)/(size.x*zoom)):
            narrow?Mathf.Clamp((r.width-136)/(size.x*zoom),1,1.45f):1;
        if(overview){
            var site=SelectedPin?.room??room;
            Vista(site,mid-243,top+660,283,.70f);
            Title(site.area,mid-243,top+754,212,19,pearl);
            Center(trail,mid-347,top+754,82,2,pearl);
            Center(trail,mid-139,top+754,82,2,pearl);
            Center(Plate("stones"),mid+290,top+213,138,107,Fade(ice,.24f));
        }else{
            Compass(r.center.x,r.center.y,202,.063f);
            Center(Plate(room.area=="真菌荒地"?"grove":"leaves"),r.x+91,r.yMax-75,186,144,Fade(aqua,.21f));
            Center(Plate("stones"),r.xMax-88,r.yMax-64,169,130,Fade(ice,.18f));
        }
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
        for(int d=0;d<5;d++)foreach(var e in a.edges){
            if(e.stag)continue;
            var x=paper[e.a];var y=paper[e.b];
            if(x.near==d&&y.near>d+1)y.near=d+1;
            if(y.near==d&&x.near>d+1)x.near=d+1;
        }
        foreach(var sh in paper.Values){
            if(sh.near==0){sh.fade=1;continue;}
            if(overview){sh.fade=sh.v.visited?.99f:.79f;continue;}
            var loc=sh.p;
            float marginX=Math.Min(loc.x-r.x,r.xMax-loc.x)-.4f*sh.box.width;
            float marginY=Math.Min(loc.y-r.y,r.yMax-loc.y)-.4f*sh.box.height;
            float f=Mathf.Clamp01(Math.Min((marginX+4)/50,(marginY+3)/28));
            if(sh.near>5||f<=0)continue;
            float baseAlpha=sh.near==1?.86f:sh.near==2?.65f:sh.near==3?.47f:sh.near==4?.30f:.20f;
            sh.fade=baseAlpha*(sh.v.visited?1:.79f)*f;
        }
        // A quiet wash ties neighboring rooms together without implying new connections.
        foreach(var sh in paper.Values){
            if((!overview&&sh.near>2)||sh.fade<.15f)continue;
            var p=sh.p;
            Center(halo,p.x,p.y,sh.box.width+107,sh.box.height+98,Fade(Wash(sh.v),(overview?.073f:.155f)*sh.fade));
        }
        lanes.Clear();
        foreach(var e in a.edges){
            var x=paper[e.a];var y=paper[e.b];
            if(e.stag||x.fade==0||y.fade==0||(!overview&&x.near>=4&&y.near>=4))continue;
            var b=Opposite(e);
            if(b!=null&&String.CompareOrdinal(e.a.id,e.b.id)>0)continue;
            var start=Gate(e);var finish=b==null?y.p:Gate(b);
            bool door=e.exit.StartsWith("door")||e.entry.StartsWith("door")||e.exit.StartsWith("room")||e.entry.StartsWith("room");
            if(door){start=x.p;finish=y.p;}
            if((start-finish).magnitude>zoom*(door?73:54))continue;
            float alpha=Math.Min(x.fade,y.fade);
            var tint=Color.Lerp(Wash(x.v),Wash(y.v),.5f);
            lanes.Add(new Lane{from=Vector2.Lerp(start,x.p,.33f),to=Vector2.Lerp(finish,y.p,.33f),w=Mathf.Clamp(zoom*3.2f,1.5f,6.2f),color=Fade(tint,alpha*.86f)});
        }
        foreach(var g in lanes)Thread(g.from,g.to,Fade(silver,g.color.a*.63f),g.w+1.5f);
        foreach(var g in lanes)Thread(g.from,g.to,g.color,g.w);
        foreach(var sh in paper.Values){
            if(sh.fade<=0)continue;
            DrawRoom(sh);
            if(sh.near!=0&&sh.fade>.30f&&sh.v.missed>0&&zoom>.84f&&sh.v.notes.Count==0)
                Pin(sh.p,3.45f,Fade(pearl,.9f),true);
        }
        var lit=aim!=null&&aim.Clear;
        var stroke=lit?gold:silver;
        placed.Clear();
        penPath.Clear();
        foreach(var e in route){
            var x=paper[e.a];var y=paper[e.b];
            var back=Opposite(e);
            if(e.stag){
                Flush(stroke);
                var step=y.p-x.p;
                float len=step.magnitude;
                ReserveLine(x.p,y.p);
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
        for(int j=0;j<route.Count-1;j++){
            var v=route[j].b;var p=paper[v].p;
            Center(orb,p.x,p.y,7.2f,7.2f,Fade(dusk,.75f));
            Center(orb,p.x,p.y,4.4f,4.4f,lit?pearl:stroke);
        }
        var here=paper[room].p;
        placed.Add(Around(here,29,29));
        if(route.Count>0){
            var end=paper[dest].p;
            placed.Add(Around(end,28,33));
            Center(halo,end.x,end.y,49,47,deep);
            Pin(end,12+wave,stroke);
            Pin(end,4,stroke,true);
            if(!overview)WriteCallout(dest,r,stroke,20,true);
        }
        if(route.Count>=2){
            var next=paper[route[0].b].p;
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
        if(overview){DrawKingdom(mid,top,r);return;}
        WriteCallout(room,r,ivory,20,true);
        if(route.Count>=4)WriteCallout(a.Next.b,r,pearl,17,false);
        if(route.Count>=7){
            int lastLabel=1;
            for(int j=2;j<route.Count-2;j++){
                var e=route[j];
                if(e.a.area==e.b.area||j-lastLabel<2)continue;
                if(WriteCallout(e.b,r,Color.Lerp(Wash(e.b),ivory,.67f),17,false))lastLabel=j;
            }
            if(route.Count>=12){
                var v=route[route.Count/2].b;
                if(v.Name!=v.area)WriteCallout(v,r,silver,16,false);
            }
        }
        ChartMarks(r,zoom);
        if(narrow){
            Directions(mid+441,top+207,stroke);
            if(route.Count<4)Vista(dest,mid+441,top+500,193,.48f);
        }
        RouteFooter(mid,top,stroke);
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
    void ReserveLine(Vector2 a,Vector2 b){
        int count=Math.Min(150,Math.Max(1,Mathf.CeilToInt((a-b).magnitude/10f)));
        for(int j=0;j<count;j++)placed.Add(Around(Vector2.Lerp(a,b,(float)j/count),11,11));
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
        for(int i=1;i<smoothInk.Count;i++)ReserveLine(smoothInk[i-1],smoothInk[i]);
        for(int pass=0;pass<3;pass++){
            float w=(pass==0?6.6f:pass==1?4.2f:1.8f)*(overview?.66f:1);
            Color c=pass==0?Fade(deep,.84f):pass==1?Color.Lerp(col,new Color(.79f,.52f,.21f),col==gold?.49f:0):Color.Lerp(col,ivory,.56f);
            for(int i=1;i<smoothInk.Count;i++){
                var q=smoothInk[i];var dir=(q-smoothInk[i-1]).normalized;
                Thread(smoothInk[i-1]-dir*.66f,q+dir*.66f,c,w);
            }
        }
        if(col==gold){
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
