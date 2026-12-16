using System;
using UnityEngine;

namespace Wayfinder {
public sealed partial class Survey {
    // In a busy village the service belongs at its door. Inside the shop or
    // station its point is the service itself, never the abstract map centre.
    void LocalPins(Rect r,Rect frame,bool big,Vector2 player,Vector2 end){
        reserved.Clear();painted.Clear();
        float margin=big?18:12;
        reserved.Add(Around(player,margin,margin));
        if(!float.IsNaN(end.x+end.y))reserved.Add(Around(end,margin*1.4f,margin*1.4f));
        Vector2 Project(Vector2 v)=>new Vector2(r.x+r.width*Mathf.Clamp01(v.x/roomSize.x),r.yMax-r.height*Mathf.Clamp01(v.y/roomSize.y));
        var box=frame;
        if(big){box.y-=13;box.height+=24;}
        else{box.y-=6;box.height+=10;}
        // The town's three central doors are less than one badge apart.
        // Fan their captions out above the street, leaving the well uncluttered.
        if(big&&room.id=="Town"){
            foreach(var e in room.exits){
                float column;string word;
                switch(e.exit){
                    case "room_divine":column=-253;word="迪万";break;
                    case "room_grimm":column=-180;word="剧团";break;
                    case "door_sly":column=-105;word="斯莱";break;
                    case "door_station":column=-22;word="鹿角虫";break;
                    case "door_mapper":column=58;word="地图店";break;
                    case "door_jiji":column=234;word="吉吉";break;
                    default:continue;
                }
                if(e.locked&&e.exit.StartsWith("room"))continue;
                var n=e.b.notes.Find(x=>x.chapter==Note.Place||x.chapter==Note.Transit);
                if(n==null)continue;
                var pt=Project(e.xy);
                var at=new Vector2(frame.center.x+column,frame.y+64);
                bool chosen=e==a.Next;
                var col=chosen?gold:e.locked?ash:MarkColor(n);
                var dir=(at-pt).normalized;
                Thread(pt,at-dir*18,deep,3.8f);
                Thread(pt,at-dir*18,Fade(col,.84f),1.4f);
                Center(orb,pt.x,pt.y,5,5,col);
                Insignia(n,at,31,chosen);
                Title(word,at.x,at.y-34,75,17,col);
                reserved.Add(Around(at-new Vector2(0,12),73,72));painted.Add(n);
            }
        }
        void Draw(Note n,Vector2 xy,bool door){
            if(n==null||!n.Mapped||float.IsNaN(xy.x+xy.y)||n.chapter==Note.Boss&&(!big||door))return;
            if(!big&&painted.Count>=4)return;
            var pt=Project(xy);
            bool name=big&&(n.chapter==Note.Place||n.chapter==Note.Transit||n.goal==a.target);
            if(big&&room.id=="Town"&&n.chapter==Note.Bench){
                var pos=pt+new Vector2(-14,42);
                if(Free(Around(pos,39,39),reserved)){
                    Thread(pt,pos,silver,1.3f);
                    Insignia(n,pos,29,n.goal==a.target);
                    reserved.Add(Around(pos,39,39));painted.Add(n);return;
                }
            }
            PlaceInk(n,pt,box,big?31:18,name,false,n.goal==a.target);
        }
        if(a.Following&&a.target.room==room)Draw(a.target.note,a.target.xy,false);
        foreach(var n in room.notes)if(n.chapter!=Note.Boss)Draw(n,n.goal.xy,false);
        foreach(var e in room.exits){
            if(e.stag||!e.exit.StartsWith("door",StringComparison.OrdinalIgnoreCase)&&!e.exit.StartsWith("room",StringComparison.Ordinal))continue;
            if(e.locked&&(e.exit=="room_grimm"||e.exit=="room_divine"))continue;
            foreach(var n in e.b.notes)if(n.chapter==Note.Place||n.chapter==Note.Transit){Draw(n,e.xy,true);break;}
        }
        if(big)foreach(var n in room.notes)if(n.chapter==Note.Boss&&n.Mapped){
            bool completed=false;
            foreach(var g in a.goals)if(g.room==room&&g.title==n.title&&g.done){completed=true;break;}
            if(!completed)Draw(n,n.goal.xy,false);
            break;
        }
    }
    void ReadingRibbon(float mid,float top){
        var n=a.target.note;
        var color=MarkColor(n);
        float cx=mid+518;
        Title("地 标 引 路",cx,top+112,280,27,ivory);
        Div(cx,top+171,292,.73f);
        Center(seal,cx,top+283,156,156,Fade(color,.79f));
        Emblem(n.icon,cx,top+283,88,color);
        Title(n.title,cx,top+409,274,24,pearl);
        Title(n.room.area,cx,top+452,282,19,silver);
        Text(TravelTip(n),cx-135,top+499,270,183,19,ivory,TextAnchor.UpperCenter,true);
        Div(cx,top+700,257,.74f);
        Title((padHints?icons[3]+" 后按 "+icons[2]:"F 后按 R")+"   恢复收集目标",cx,top+756,278,17,silver);
    }
}
}
