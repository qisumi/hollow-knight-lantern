using System;
using System.Collections.Generic;
using UnityEngine;

namespace Wayfinder {
public sealed partial class Survey {
    sealed class Seat {
        public Room place;
        public string marker,label;
        public bool right;
        public int kind;
        public Vector2 xy;
        public Func<bool> usable;
        public int steps;
        public Edge first;
        public string gate=>BenchSide(place.id);
    }
    static string BenchSide(string id)=>(id=="Ruins1_18"||id=="Hive_01")?"right2":"";
    string CurrentGate(){
        var p=gm.playerData;
        var gate=gm.entryGateName;
        if((string.IsNullOrEmpty(gate)||p.atBench)&&p.respawnType==1&&p.respawnScene==room.id&&BenchSide(room.id)!="")return BenchSide(room.id);
        return gate;
    }
    readonly List<Seat> seats=new List<Seat>(),choices=new List<Seat>();
    readonly Dictionary<Room,List<Edge>> incoming=new Dictionary<Room,List<Edge>>();
    readonly Dictionary<Edge,int> remaining=new Dictionary<Edge,int>();
    readonly Queue<Edge> frontier=new Queue<Edge>();
    bool routesDirty=true;
    Goal ranked;
    const int Infinity=9999;
    int fromHere;
    Seat Best=>choices.Count>0&&choices[0].steps!=Infinity?choices[0]:null;
    void LoadTravel(){
        foreach(var r in a.rooms.Values)incoming[r]=new List<Edge>();
        foreach(var e in a.edges)incoming[e.b].Add(e);
        foreach(var f in Atlas.Rows("benches")){
            if(!a.rooms.TryGetValue(f[0],out var r))continue;
            seats.Add(new Seat{place=r,marker=f[1],kind=int.Parse(f[2]),right=f[3]=="1",label=f[5],
                xy=Atlas.Pos(f,6),usable=a.Test(f[8])});
        }
        ReadSettings();
        Debug.Log("[Lantern] Benches "+seats.Count);
    }
    static int Realm(Room r)=>r.area=="白色宫殿"?1:r.area=="神居"?2:0;
    bool Available(Seat s){
        if(s==null||a.p==null||room==null||Realm(room)!=Realm(s.place)||!s.usable())return false;
        return Checkpoint(s,a.p)||Recorded(s,a.p);
    }
    // One reverse search for all unlocked seats. Keep each entry gate distinct,
    // so routes cannot cross isolated parts of the same room.
    void UpdateSeats(){
        if(!routesDirty&&ranked==a.target)return;
        var selected=travelling?SelectedSeat:null;
        routesDirty=false;ranked=a.target;
        Goal target=ranked?.room!=null&&!ranked.done?ranked:null;
        remaining.Clear();frontier.Clear();choices.Clear();
        void Push(Edge e,int dist){
            if(e.locked||a.avoid.Contains(e)||remaining.ContainsKey(e))return;
            remaining[e]=dist;frontier.Enqueue(e);
        }
        if(target!=null)foreach(var e in incoming[target.room])if(a.Fits(target,e.entry))Push(e,1);
        while(frontier.Count>0){
            var walk=frontier.Dequeue();
            foreach(var e in incoming[walk.a]){
                if(walk.a.forbidden!=null&&walk.a.forbidden.Contains(e.entry+"/"+walk.exit))continue;
                Push(e,remaining[walk]+1);
            }
        }
        int From(Room r,string gate,out Edge next){
            next=null;
            if(target==null)return Infinity;
            if(target.room==r&&a.Fits(target,gate))return 0;
            int n=Infinity;
            foreach(var e in r.exits){
                if(!remaining.TryGetValue(e,out var dist)||dist>=n)continue;
                if(r.forbidden!=null&&r.forbidden.Contains(gate+"/"+e.exit))continue;
                n=dist;next=e;
            }
            return n;
        }
        fromHere=From(room,CurrentGate(),out _);
        foreach(var s in seats)if(Available(s)){
            s.steps=From(s.place,s.gate,out s.first);
            choices.Add(s);
        }
        choices.Sort((x,y)=>{
            int q=x.steps.CompareTo(y.steps);if(q!=0)return q;
            if(x.steps<Infinity){
                int u=(x.first!=null&&x.first.stag?1:0)-(y.first!=null&&y.first.stag?1:0);
                if(u!=0)return u;
                if(x.place==room&&y.place!=room)return -1;
                if(y.place==room&&x.place!=room)return 1;
            }
            return String.CompareOrdinal(x.place.id,y.place.id);
        });
        seatIndex=selected==null?0:Math.Max(0,choices.IndexOf(selected));
        if(selected!=null&&selected!=SelectedSeat)confirmSeat=null;
    }
}
}
