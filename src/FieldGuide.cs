using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Wayfinder {
// Guide entries have route endpoints, never completion checks. Looking at a
// page cannot change the active route. A confirmed detour keeps the old goal.
internal sealed class Note {
    public const int Local=0, Place=1, Transit=2, Bench=3, Trail=4, Boss=5;
    public static readonly string[] Chapters={"此地","常去地点","交通","长椅","探索","首领"};
    public int chapter;
    public string icon, cue, tip, rest;
    public Goal goal;
    public Func<bool> open;
    public bool Accessible=>open==null||open();
    public Room room=>goal.room;
    public string title=>goal.title;
    public string Landmark=>chapter==Bench?"长椅":icon=="stag"?"鹿角虫":icon=="tram"?"电车":icon=="spring"?"温泉":title;
    public int Priority=>chapter==Transit?0:chapter==Place?1:chapter==Bench?2:chapter==Boss?3:4;
    public bool Mapped=>chapter!=Trail && (chapter!=Boss||room.id!="GG_Workshop"&&room.id!="Room_Colosseum_01");
}
internal sealed partial class Atlas {
    public readonly List<Note> notes=new List<Note>();
    public readonly Dictionary<string,List<Note>> nearby=new Dictionary<string,List<Note>>();
    public bool Following=>target?.note!=null;
    Goal previous;
    bool previousPin;
    void Guides(){
        Note Add(int chapter,string scene,string icon,string title,Vector2 xy,string cue,string tip,string rest=null){
            var r=rooms[scene];
            var n=new Note{chapter=chapter,icon=icon,cue=cue,tip=tip,rest=rest};
            n.goal=new Goal{room=r,origin=r,note=n,title=title,cat=Note.Chapters[chapter],hint=cue,
                baseHint=cue,ready=true,xy=xy,initial=xy,order=notes.Count,rule="",need=""};
            notes.Add(n);
            r.notes.Add(n);
            if(!nearby.TryGetValue(r.area,out var list))nearby[r.area]=list=new List<Note>();
            list.Add(n);
            return n;
        }
        foreach(var row in Rows("places"))Add(Note.Place,row[0],row[1],row[2],Pos(row,3),row[5],row[6]);
        foreach(var row in Rows("transport")){
            bool stag=row[4]=="stag";
            string name=rooms[row[0]].Name;
            if(name=="电车站")name=rooms[row[0]].area+"电车站";
            if(stag){
                name=name.Replace("鹿角虫站","");
                if(name=="小镇"||name=="")name="德特茅斯";
                if(!name.EndsWith("站")&&!name.EndsWith("巢穴"))name+="站";
            }
            var n=Add(Note.Transit,row[0],stag?"stag":"tram",name,Pos(row,2),
                stag?"鹿角虫站 · 乘车前先摇铃":row[4]=="tramUpper"?"上层电车 · 十字路与安息之地":"下层电车 · 深巢、盆地与王国边缘",
                stag?"站台已开通时，在铃前召唤鹿角虫。只有两端都开通，路线才会带你乘车。":
                "带上废弃电车道的通行证，在站台呼叫电车。上车后在控制台选方向，抵达后从车门离开。");
            n.open=Test(row[1]);
        }
        foreach(var row in Rows("benches")){
            var n=Add(Note.Bench,row[0],"bench",row[5],Pos(row,6),"在长椅上主动坐下，记住位置。",
                "坐下休息会记录重生点，也可以在这里调整护符。只经过长椅、读档或传送到这里都不会新增休息记录。");
            n.open=Test(row[8]);
        }
        foreach(var row in Rows("trails"))
            Add(Note.Trail,row[0],"quill",row[1],new Vector2(float.NaN,float.NaN),row[2],row[3]);
        foreach(var row in Rows("tactics")){
            var xy=Pos(row,2);
            if(float.IsNaN(xy.x))xy=goals.First(g=>g.title==row[1]&&g.room.id==row[0]).xy;
            Add(Note.Boss,row[0],"boss",row[1],xy,row[4],row[5],row[6]);
        }
        foreach(var r in rooms.Values)r.notes.Sort((l,h)=>l.Priority!=h.Priority?l.Priority.CompareTo(h.Priority):l.goal.order.CompareTo(h.goal.order));
    }
    public void ReadChapter(int chapter,List<Note> output){
        output.Clear();
        if(chapter==Note.Local){
            void Include(Note n){if(n!=null&&!output.Contains(n))output.Add(n);}
            void InRoom(Room r){
                if(r==null)return;
                foreach(var n in r.notes)if(n.chapter==Note.Boss&&n.Mapped)Include(n);
                foreach(var n in r.notes)Include(n);
            }
            if(target?.room==here)Include(target.note);
            // A nearby encounter takes priority over an unrelated pinned errand.
            foreach(var n in here.notes)if(n.chapter==Note.Boss&&n.Mapped)Include(n);
            if(here.id=="Ruins1_31b")Include(notes.Find(n=>n.title=="灵魂战士"));
            if(target!=null)foreach(var n in notes)if(n.title==target.title&&n.room==target.room&&n.chapter==Note.Boss)Include(n);
            foreach(var n in here.notes)if(n.chapter==Note.Trail)Include(n);
            InRoom(here);
            Include(target?.note);
            InRoom(target?.room);
            if(nearby.TryGetValue(here.area,out var area)){
                foreach(var n in area)if(n.chapter==Note.Trail)Include(n);
                foreach(var n in area)if(n.chapter!=Note.Bench)Include(n);
            }
            return;
        }
        foreach(var n in notes)if(n.chapter==chapter)output.Add(n);
        output.Sort((l,r)=>{
            int by=l.goal.Score.CompareTo(r.goal.Score);
            return by!=0?by:l.goal.order.CompareTo(r.goal.order);
        });
    }
    public void Follow(Note n){
        if(n==null)return;
        if(!Following){previous=target;previousPin=pinned;}
        target=n.goal;pinned=true;
        Trace();
    }
    public void StopFollowing(){
        if(!Following)return;
        // Restoring is an explicit choice. A newly reachable nearby pickup
        // must not displace the restored goal on the next periodic scan.
        target=previous;previous=null;pinned=target!=null;
        Select();
    }
    void Trace()=>RouteTo(target,route);
    internal static void RouteTo(Goal end,List<Edge> path){
        path.Clear();
        if(end==null||end.done||end.room==null)return;
        for(var r=end.path;r?.via!=null;r=r.prev)path.Add(r.via);
        path.Reverse();
    }
}
}
