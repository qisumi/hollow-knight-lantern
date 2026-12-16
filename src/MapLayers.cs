using System;
using System.Collections.Generic;
using UnityEngine;

namespace Wayfinder {
public sealed partial class Survey {
    static readonly string[] layerSigns={"","shop","stag","bench","quill","boss"};
    readonly List<Note> layerNotes=new List<Note>();
    int layer=Note.Place,focus;
    Note SelectedPin=>layerNotes.Count==0?null:layerNotes[focus];
    void OpenLayer(){
        var prior=SelectedPin;
        if(a.Following){prior=a.target.note;layer=prior.chapter;}
        a.ReadChapter(layer,layerNotes);
        focus=Math.Max(0,layerNotes.IndexOf(prior));
    }
    void LayerMove(int by,bool turn=false){
        if(turn){
            int count=Note.Chapters.Length-1;
            layer=(layer-1+count+by)%count+1;
            a.ReadChapter(layer,layerNotes);
            focus=0;
        }else if(layerNotes.Count>0)focus=(focus+layerNotes.Count+by%layerNotes.Count)%layerNotes.Count;
    }
    // Multiple encounters can share an arena. Keep one mark on the map and
    // make every entry individually selectable from the margin.
    readonly HashSet<Room> markedRooms=new HashSet<Room>();
    void LayerMarks(Rect r){
        var n=SelectedPin;
        if(n==null)return;
        markedRooms.Clear();markedRooms.Add(n.room);
        foreach(var f in layerNotes){
            if(!markedRooms.Add(f.room))continue;
            var p=paper[f.room].p;
            if(!PlaceInk(f,p,r,layer==Note.Bench?20:22,false,true)&&!PlaceInk(f,p,r,16,false,true)){
                // Town and the Cliffs can fit several services in the same
                // corner. Search the remaining gaps for a smaller badge.
                float best=10000;Vector2 q=default;
                for(int dy=-96;dy<=96;dy+=6)for(int dx=-96;dx<=96;dx+=6){
                    float cost=dx*dx+dy*dy;
                    if(cost>=best)continue;
                    var pos=p+new Vector2(dx,dy);
                    var box=Around(pos,21,21);
                    if(!r.Contains(box.min)||!r.Contains(box.max)||!Free(box,placed))continue;
                    q=pos;best=cost;
                }
                if(best>=10000)continue;
                Thread(p,q,Fade(MarkColor(f),.62f),1.2f);
                Insignia(f,q,16);
                placed.Add(Around(q,21,21));painted.Add(f);
            }
        }
    }
    void FocusPin(Rect r){
        var n=SelectedPin;
        painted.Clear();if(n==null)return;
        Vector2 at=paper[n.room].p;
        for(int i=0;i<24;i++){
            Vector2 delta=inkOffsets[i%8]*(38+14*(i/8));
            var p=at+delta;
            var box=Around(p,44,44);
            if(!r.Contains(box.min)||!r.Contains(box.max)||!Free(box,placed))continue;
            placed.Add(box);
            painted.Add(n);
            Vector2 dir=delta.normalized;
            var start=at+dir*12;
            Thread(start,p-dir*14,deep,4);
            Thread(start,p-dir*14,gold,1.9f);
            if(n.room!=room&&previewPath.Count==0)Pin(at,4.5f,gold,true);
            Center(halo,p.x,p.y,77,77,Fade(gold,.33f));
            Center(seal,p.x,p.y,66+3*wave,66+3*wave,gold);
            Insignia(n,p,30,true);
            return;
        }
        Center(seal,at.x,at.y,54,54,gold);
        placed.Add(Around(at,47,47));
    }
    void LayerLegend(float mid,float top){
        float x=mid-552;
        Compass(x,top+225,88,.83f);
        Title("图   层",x,top+344,200,23,ivory);
        Div(x,top+378,213,.83f);
        for(int j=Note.Place;j<=Note.Boss;j++){
            float y=top+424+48*(j-1);
            bool on=layer==j;
            if(on){
                Center(fog,x,y,253,59,Fade(ice,.18f));
                Pin(new Vector2(x-102,y),6,gold);
            }
            Emblem(layerSigns[j],x-62,y,on?36:28,on?gold:silver);
            Text(Note.Chapters[j],x-27,y-21,128,42,on?22:19,on?pearl:silver,TextAnchor.MiddleLeft);
        }
        Div(x,top+658,181,.72f);
        PlayerDot(new Vector2(x-61,top+698),5);
        Pin(new Vector2(x-61,top+744),7,gold);
        Text("当前位置",x-28,top+677,128,42,18,ivory,TextAnchor.MiddleLeft);
        Text("预览终点",x-28,top+723,128,42,18,ivory,TextAnchor.MiddleLeft);
        var n=SelectedPin;
        if(n==null)return;
        float east=mid+550;
        var tone=MarkColor(n);
        Center(halo,east,top+230,240,230,Fade(Wash(n.room),.36f));
        Center(seal,east,top+230,154,154,Fade(tone,.86f));
        Emblem(n.icon,east,top+230,78,tone);
        Title(n.title,east,top+350,218,24,ivory);
        Title(n.room.area,east,top+390,211,20,pearl);
        Div(east,top+425,211,.79f);
        Title(NoteFacts(n),east,top+474,210,19,aqua);
        Text(n.cue,east-100,top+503,200,136,n.cue.Length>32?17:19,ivory,TextAnchor.UpperCenter,true);
        var barrier=n.goal.path?.obstruction;
        if(barrier==null)Title(DistanceText(n.goal),east,top+669,207,21,pearl);
        else Text(barrier,east-106,top+621,212,78,17,pearl,TextAnchor.MiddleCenter,true);
        Center(trail,east,top+705,199,2.4f,silver);
        Title((focus+1)+"   /   "+layerNotes.Count,east,top+747,198,18,silver);
    }
    void LayerFooter(float mid,float top,string[] key){
        Center(trail,mid,top+801,1344,2.5f,silver);
        string act=a.Following&&a.target.note==SelectedPin?"恢复收集目标":"引路";
        Title("左右   切换图层        上下   选择地点        "+key[4]+"   翻页        "+(padHints?key[3]:"F")+"   查看笔记        "+(padHints?key[0]:"回车")+"   "+act,mid,top+830,1300,19,ivory);
        string seat=MapSeat()<0?"":(padHints?"按下右摇杆":"T")+"   在传送页选中这张长椅           ";
        Title(seat+(padHints?key[2]:"M")+"   返回路线           "+key[1]+"   合上手札",mid,top+867,1190,18,pearl);
    }
}
}
