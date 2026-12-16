using System;
using System.IO;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Linq;
using UnityEngine;

namespace Wayfinder {
internal sealed class Room {
    public string id,area,title;
    public Vector2 xy,span,bounds;
    public readonly List<Note> notes=new List<Note>();
    public List<Edge> exits=new List<Edge>();
    public HashSet<string> forbidden;
    public bool visited;
    public int missed, count;
    public Path path;
    public string Name => title;
}
internal sealed class Edge {
    public Room a,b;
    public string exit,entry,note;
    public Vector2 xy;
    public Func<bool> test;
    public bool locked;
    public bool stag;
    public Path dest;
    public string Name {
        get {
            if(stag)return exit=="stag"?"乘鹿角虫":"乘电车";
            if(exit=="door_dreamReturn")return "挥梦之钉";
            if(exit=="elev_entrance")return "乘升降机";
            if(exit.StartsWith("door")||exit.StartsWith("room")||exit.StartsWith("Door"))return "进门";
            if(a.id=="Town"&&exit=="bot1")return "从井口下去";
            string head=exit.TrimEnd('1','2','3','4');
            string d=head=="top"?"上":head=="bot"?"下":head=="left"?"左":"右";
            int n=0,rank=1;
            foreach(var x in a.exits)if(x.exit.StartsWith(head)){
                n++;
                if(head=="top"||head=="bot"?x.xy.x<xy.x:x.xy.y>xy.y)rank++;
            }
            if(n<2)return "往"+d+"走";
            return d+"侧"+(head=="top"||head=="bot"?"从左":"从上")+"第"+"一二三四五"[Math.Min(rank-1,4)]+"个出口";
        }
    }
}
internal sealed class Path {
    public Room r; public string entry;
    public int cost,steps;
    public bool enqueued;
    public Path prev;
    public Edge via;
    public string obstruction;
}
internal sealed class Goal {
    public Note note;
    public ShopList group;
    public Offer offer;
    public ShopList Vendor=>offer!=null&&offer.shop.room==room?offer.shop:null;
    public string cat,title,hint,rule,need,baseHint;
    public Room room,origin;
    public Vector2 xy,initial;
    public Func<bool> check,req,shop;
    public int points,order;
    public bool done,ready;
    public Path path;
    public int Distance => path?.steps??9999;
    public bool Clear => ready && path!=null && path.obstruction==null;
    public int Score => (path?.cost??9000000)+(ready?0:500000)+(cat=="腐臭蛋"||cat=="绘图工具"?40:0);
}
internal sealed partial class Atlas {
    public Dictionary<string,Room> rooms=new Dictionary<string,Room>();
    public List<Goal> goals=new List<Goal>(),percent=new List<Goal>(),view=new List<Goal>();
    public List<string> tabs=new List<string>{"就近","幼虫","护符","面具碎片","容器碎片","苍白矿石","能力","地图","低语之根"};
    public List<Edge> route=new List<Edge>();
    public Dictionary<string,int> totals=new Dictionary<string,int>(),got=new Dictionary<string,int>();
    public List<Path> states=new List<Path>();
    public List<Edge> edges=new List<Edge>();
    public HashSet<Edge> avoid=new HashSet<Edge>();
    public Room here;
    public PlayerData p;
    public SceneData sd;
    public Goal target;
    public int tab,points,filter;
    public bool pinned;
    public string Tab=>tabs[tab];
    public Edge Next=>route.Count==0?null:route[0];
    public string Info=>target==null?"":target.room==null?target.hint:target.path==null?"该地点暂无步行路线":target.path.obstruction??(!target.ready?"尚缺条件 · "+target.hint:target.hint);
    public int Index=>target==null?-1:view.IndexOf(Following?previous:target);
    public int mainTotal,mainGot;
    readonly HashSet<string> flags=new HashSet<string>(),rocks=new HashSet<string>();
    readonly Dictionary<string,Func<bool>> checks=new Dictionary<string,Func<bool>>();
    readonly Dictionary<string,object> values=new Dictionary<string,object>();
    readonly Queue<Path> queue=new Queue<Path>();
    readonly List<Goal> tower=new List<Goal>();
    internal static IEnumerable<string[]> Rows(string file){
        using(var stream=typeof(Atlas).Assembly.GetManifestResourceStream(file+".tsv"))
        using(var reader=new StreamReader(stream)){
            reader.ReadLine();
            string s;
            while((s=reader.ReadLine())!=null)if(s.Length>1)yield return s.Split('\t');
        }
    }
    internal static Vector2 Pos(string[] fields,int start){
        if(fields.Length<start+2||string.IsNullOrEmpty(fields[start])||string.IsNullOrEmpty(fields[start+1]))return new Vector2(float.NaN,float.NaN);
        return new Vector2(float.Parse(fields[start],CultureInfo.InvariantCulture),float.Parse(fields[start+1],CultureInfo.InvariantCulture));
    }
    public Atlas(){
        foreach(var f in Rows("rooms"))rooms.Add(f[0],new Room{id=f[0],area=f[1],title=f[2],xy=Pos(f,3),span=Pos(f,5),bounds=Pos(f,7)});
        foreach(var f in Rows("edges"))Link(rooms[f[0]],rooms[f[2]],f[1],f[3],Pos(f,4));
        foreach(var f in Rows("turns")){
            var r=rooms[f[0]];
            if(r.forbidden==null)r.forbidden=new HashSet<string>();
            r.forbidden.Add(f[1]+"/"+f[2]);
        }
        foreach(var id in new[]{"Abyss_19","Mines_04","Fungus1_28","Fungus2_25"})
            if(rooms[id].forbidden==null)rooms[id].forbidden=new HashSet<string>();
        foreach(var f in Rows("gates")){
            var e=rooms[f[0]].exits.Find(x=>x.exit==f[1]);
            if(e!=null){e.test=Test(f[2].Replace(',','&'));e.note=f[3];}
        }
        foreach(var filename in new[]{"items","gear","boss","geo","completion"})
        foreach(var f in Rows(filename)){
            var g=new Goal{cat=f[0],title=f[1],origin=f[2]==""?null:rooms[f[2]],room=f[2]==""?null:rooms[f[2]],rule=f[3],baseHint=f[4],hint=f[4],initial=Pos(f,5),xy=Pos(f,5),need=f.Length>=8?f[7]:"",order=goals.Count};
            g.check=Test(g.rule);g.req=Test(g.need);
            if(g.cat=="地图"&&g.rule.StartsWith("b:map")&&g.room.id!="Room_mapper"){
                var map=g.rule.Substring(5);
                g.shop=Test("corn_"+char.ToLowerInvariant(map[0])+map.Substring(1)+"Left");
            }
            if(filename=="completion"){g.order=percent.Count;g.points=int.Parse(f[8]);percent.Add(g);continue;}
            if(g.cat=="幼虫"&&g.room.id=="Ruins2_11")tower.Add(g);
            if(filename=="geo")g.cat="吉欧矿";
            if(!tabs.Contains(g.cat))tabs.Add(g.cat);
            goals.Add(g);
        }
        tabs.Add("112%");
        // Explicit links are only present in route planning after unlocking both stations.
        foreach(var f in Rows("transport"))foreach(var h in Rows("transport")){
            if(f[0]==h[0]||f[4]!=h[4])continue;
            var e=Link(rooms[f[0]],rooms[h[0]],f[4],h[4],Pos(f,2));
            e.stag=true;e.test=Test(f[1]+"&"+h[1]);
        }
        var paths=new Dictionary<string,Path>();
        foreach(var e in edges){
            var k=e.b.id+(e.b.forbidden!=null?"/"+e.entry:"");
            if(!paths.TryGetValue(k,out var q)){q=new Path{r=e.b,entry=e.entry};paths[k]=q;states.Add(q);}
            e.dest=q;
        }
        tabs.RemoveAll(t=>t!="就近"&&t!="112%"&&!goals.Any(x=>x.cat==t));
        foreach(var t in tabs){totals[t]=0;got[t]=0;}
        foreach(var x in goals){totals[x.cat]++; if(x.cat!="吉欧矿")mainTotal++;}
        totals["就近"]=mainTotal;totals["112%"]=112;
        Guides();
        BindShops();
    }
    Edge Link(Room a,Room b,string exit,string entry,Vector2 xy){
        var e=new Edge{a=a,b=b,exit=exit,entry=entry,xy=xy}; a.exits.Add(e);edges.Add(e);return e;
    }
    internal Func<bool> Test(string rule){
        if(rule==""||rule=="-")return ()=>true;
        if(checks.TryGetValue(rule,out var t))return t;
        return checks[rule]=Build(rule);
    }
    Func<bool> Build(string rule){
        if(rule.Contains("|")){
            var tests=rule.Split('|').Select(Test).ToArray();
            return ()=>{foreach(var c in tests)if(c())return true;return false;};
        }
        if(rule.Contains("&")){
            var tests=rule.Split('&').Select(Test).ToArray();
            return ()=>{foreach(var c in tests)if(!c())return false;return true;};
        }
        if(rule.StartsWith("!")){var check=Test(rule.Substring(1));return ()=>!check();}
        if(rule.StartsWith("@"))rule="s:"+rule.Substring(1);
        var f=rule.Split(':');
        if(f[0]=="s"){
            string k=rule.Substring(2);
            if(k=="Waterways_03:Shiny Item")return ()=>flags.Contains(k);
            if(f[2].StartsWith("Grub Bottle") && f[1]!="Ruins2_11")return ()=>flags.Contains(k)||p.scenesGrubRescued.Contains(f[1]);
            return ()=>flags.Contains(k);
        }
        if(f[0]=="g"){string k=rule.Substring(2);return ()=>rocks.Contains(k);}
        if(rule=="b:tukDungEgg")return ()=>p.permadeathMode>0?flags.Contains("Waterways_03:Shiny Item"):p.tukDungEgg;
        string key=f.Length==1?rule:f[1];
        var parts=key.Split('.');
        var field=typeof(PlayerData).GetField(parts[0]);
        if(field==null){Debug.LogWarning("[Lantern] Unknown rule "+rule);return ()=>false;}
        var sub=parts.Length==2?field.FieldType.GetField(parts[1]):null;
        object Value(){
            if(values.TryGetValue(key,out var v))return v;
            v=field.GetValue(p);
            if(sub!=null&&v!=null)v=sub.GetValue(v);
            return values[key]=v;
        }
        if(f[0]=="l")return ()=>Value() is List<string> ls && ls.Contains(f[2]);
        if(f[0]=="i"){int n=int.Parse(f[2]);return ()=>Convert.ToInt32(Value())>=n;}
        return ()=>{var v=Value();return v is bool b?b:Convert.ToInt32(v)>0;};
    }
    void Alternate(Goal x){
        if(x.rule=="i:royalCharmState:3"||x.rule=="b:gotCharm_40"){
            x.room=x.origin;x.xy=x.initial;x.hint=x.baseHint;
            if(x.rule=="i:royalCharmState:3"&&p.gotKingFragment&&!p.gotQueenFragment){
                x.room=rooms["Room_Queen"];x.xy=new Vector2(70.23f,14.92f);x.ready=p.hasShadowDash;
            }
            if(x.rule=="b:gotCharm_40"&&p.nymmInTown&&!x.done){
                x.room=rooms["Town"];x.xy=new Vector2(137.51f,11.75f);
                x.hint="在小镇长椅旁与尼姆交谈，取得无忧旋律。";
            }
        }
    }
    public void Scan(PlayerData player,SceneData scene,Room current,string entry,Action<HashSet<string>,HashSet<string>> live=null){
        if(p!=player){target=previous=null;avoid.Clear();pinned=false;filter=tab=0;}
        bool nearby=current!=here&&tab==0&&!pinned;
        p=player;sd=scene;here=current;
        values.Clear();flags.Clear();rocks.Clear();
        if(sd!=null){
            foreach(var f in sd.persistentBoolItems)if(f!=null&&f.activated)flags.Add(f.sceneName+":"+f.id);
            foreach(var f in sd.geoRocks)if(f!=null&&f.hitsLeft<=0)rocks.Add(f.sceneName+":"+f.id);
        }
        live?.Invoke(flags,rocks);
        foreach(var r in rooms.Values){r.missed=r.count=0;r.visited=false;}
        foreach(string s in p.scenesVisited)if(rooms.TryGetValue(s,out var z))z.visited=true;
        here.visited=true;
        foreach(var e in edges)e.locked=e.test!=null&&!e.test();
        Plan(entry);
        foreach(var t in tabs)got[t]=0;
        points=0;mainGot=0;
        foreach(var x in percent){x.done=x.check();x.ready=x.req();Alternate(x);x.path=TargetPath(x);if(x.done)points+=x.points;}
        int n=0;
        foreach(var x in goals){
            x.done=x.check();x.ready=x.req()||(x.rule=="s:Abyss_04:Vessel Fragment"&&p.fountainGeo+p.geo>=3000);
            Alternate(x);
            if(x.cat=="幼虫"&&x.done&&x.room.id!="Ruins2_11")n++;
            if(x.shop!=null){
                bool moved=x.shop()&&!x.done;
                x.room=moved?rooms["Room_mapper"]:x.origin;
                x.xy=moved?new Vector2(19.84f,7.25f):x.initial;
                x.hint=moved?"柯尼法已离开。在德特茅斯的地图店向伊塞尔达购买。":x.baseHint;
                if(moved)x.ready=p.openedMapperShop&&p.geo>=MapPrice(x.rule);
            }
        }
        int missing=p.grubsCollected-n;
        if(missing>=0&&missing<=tower.Count&&tower.Count(x=>x.done)!=missing){
            foreach(var x in tower){x.done=missing-->0;x.hint="爱之塔顶还有幼虫，请检查全部三个玻璃瓶。";}
        }
        foreach(var x in goals){
            x.path=TargetPath(x);
            if(x.done)got[x.cat]++;
            if(x.cat!="吉欧矿"){
                x.room.count++;if(!x.done)x.room.missed++;else mainGot++;
            }
        }
        foreach(var note in notes)note.goal.path=TargetPath(note.goal);
        got["112%"]=points;got["就近"]=mainGot;
        Select(0,nearby);
    }
    internal bool Fits(Goal g,string entry){
            if(string.IsNullOrEmpty(entry)||entry=="door1"&&g.room.id=="Fungus1_13")return true;
            if(g.note!=null){
                if(g.note.chapter==Note.Bench&&(g.room.id=="Hive_01"||g.room.id=="Ruins1_18"))return entry=="right2";
                // The dream return point is below the broken floor. The first encounter is upstairs.
                if(g.room.id=="Ruins1_24"&&g.title=="灵魂暴君")return entry=="left2"||entry=="right2"||entry=="door_dreamReturn";
                if(g.room.id=="Abyss_19")return entry=="bot1"||flags.Contains("Abyss_19:One Way Wall");
                if(g.room.id=="Fungus1_13")return entry=="right1";
            }
            switch(g.room.id){
                case "Fungus1_28":return g.cat!="幼虫"||entry=="left1";
                case "Mines_04":return g.cat!="幼虫"||entry=="top1";
                case "Fungus2_25":return g.cat!="面具碎片"||entry=="top2";
                case "Ruins1_24":return entry=="left1"||entry=="right1";
                case "Abyss_19":return g.title!="残破容器"||entry=="bot1"||flags.Contains("Abyss_19:One Way Wall");
                case "Hive_01":return g.cat!="吉欧矿"||entry!="right2";
                case "Fungus1_13":return g.cat=="低语之根"?entry=="left1":entry=="right1";
                case "Ruins2_03":return (g.cat=="幼虫")== (entry=="bot2");
                case "Hive_03":return (g.cat=="幼虫"||g.cat=="吉欧矿"&&g.xy.y>120)== (entry=="top1");
                case "Fungus3_48":return (g.cat=="幼虫"||g.cat=="古董"||g.cat=="吉欧矿")== (entry=="bot1"||entry=="right2");
                default:return true;
            }
        }
    Path TargetPath(Goal g){
        if(g.room==null)return null;
        var c=g.room.path;
        if(c==null||g.room.forbidden==null)return c;
        if(Fits(g,c.entry))return c;
        Path best=null;
        foreach(var v in states)if(v.r==g.room&&v.cost!=int.MaxValue&&Fits(g,v.entry)&&(best==null||v.cost<best.cost))best=v;
        return best;
    }
    static int MapPrice(string rule){
        switch(rule.Substring(5)){
            case "Crossroads":return 40;case "Greenpath":return 80;case "FungalWastes":return 100;
            case "City":return 120;case "Deepnest":return 50;case "Mines":return 150;case "RoyalGardens":return 200;case "Cliffs":return 100;
            case "Outskirts":return 150;case "FogCanyon":return 200;case "Waterways":return 100;default:return 150;
        }
    }
    void Plan(string entry){
        foreach(var r in rooms.Values)r.path=null;
        foreach(var st in states){st.cost=int.MaxValue;st.prev=null;st.enqueued=false;}
        queue.Clear();
        var start=new Path{r=here,entry=entry}; here.path=start;queue.Enqueue(start);
        while(queue.Count>0){
            var a=queue.Dequeue();a.enqueued=false;
            foreach(var e in a.r.exits){
                if(avoid.Contains(e)||(e.stag&&e.locked))continue;
                if(a.r.forbidden!=null&&a.r.forbidden.Contains(a.entry+"/"+e.exit))continue;
                var b=e.dest;
                int d=a.cost+(e.stag?20:10)+(e.locked?100000:0)+(e.b.visited?0:1);
                if(d>=b.cost||b.r==here&&here.forbidden==null)continue;
                b.prev=a;b.cost=d;b.via=e;b.steps=a.steps+1;b.obstruction=a.obstruction??(e.locked?e.note:null);
                if(b.r.path==null||b.r.path.cost>d)b.r.path=b;
                if(!b.enqueued){queue.Enqueue(b);b.enqueued=true;}
            }
        }
    }
    public void Select(int delta=0,bool renew=false){
        var list=Tab=="112%"?percent:goals;
        view.Clear();
        foreach(var x in list){
            if(Tab=="就近"?x.cat=="吉欧矿":Tab!="112%"&&x.cat!=Tab)continue;
            if(filter==1 && x.room?.area!=here.area)continue;
            if(filter==2 && !x.Clear)continue;
            if(filter==3?!x.done:x.done)continue;
            view.Add(x);
        }
        view.Sort((a,b)=>a.Score!=b.Score?a.Score.CompareTo(b.Score):a.order.CompareTo(b.order));
        GroupPurchases();
        if(Following){
            if(!renew&&delta==0){Trace();return;}
            target=previous;previous=null;pinned=previousPin;
        }
        if(renew||target==null||!view.Contains(target)||(!pinned&&!target.Clear&&view.Count>0&&view[0].Clear)){
            pinned=false;target=view.Count==0?null:view[0];
        }
        if(delta!=0&&view.Count>0){target=view[(Index+delta%view.Count+view.Count)%view.Count];pinned=true;}
        Trace();
    }
}
}
