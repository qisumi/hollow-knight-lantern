using System;
using System.Collections.Generic;
using UnityEngine;

namespace Wayfinder {
public sealed partial class Survey {
    bool reading;
    int chapter,noteIndex;
    readonly List<Note> contents=new List<Note>();
    Note OpenNote=>contents.Count==0?null:contents[noteIndex];
    void OpenNotes(){
        reading=true;
        var pin=overview?SelectedPin:null;
        chapter=pin?.chapter??Note.Local;
        a.ReadChapter(chapter,contents);
        noteIndex=Math.Max(0,contents.IndexOf(pin));
        Disarm();
    }
    void NoteMove(int by,bool turn=false){
        if(turn){
            int count=Note.Chapters.Length;
            chapter=(chapter+count+by)%count;noteIndex=0;
            a.ReadChapter(chapter,contents);
        }else if(contents.Count>0)noteIndex=(noteIndex+contents.Count+by%contents.Count)%contents.Count;
    }
    void AcceptNote()=>AcceptDestination(OpenNote);
    void AcceptDestination(Note n){
        if(n==null)return;
        if(n.goal==a.target)a.StopFollowing();
        else a.Follow(n);
        reading=false;wide=a.Following&&a.route.Count>0;
        overview=false;routesDirty=true;
    }
    static string DistanceText(Goal g)=>g.path==null?"暂无通路":g.path.obstruction!=null?"尚缺条件":
        g.Distance==0?"就在这里":g.Distance+" 室";
    string TravelTip(Note n){
        if(!pogoEnabled||pogoFault||n.chapter!=Note.Trail)return n.tip;
        switch(n.room.id){
            case "Crossroads_31":return "从小平台起跳，按住跳跃向左走。靠近尖刺时会自动下劈，弹过最后一根就松手落地。";
            case "Fungus2_18":return "按住跳跃，对准紫色菇盖落下。自动下劈会把你弹高，再向侧面移动，把冲刺留给最后一段。";
            case "Fungus1_13":return "按住跳跃，随甲壳移动。落到它上方会自动下劈，接近岸边再松手。酸水本身不能反弹。";
            case "White_Palace_03_hub":return "按住跳跃落向锯片或飞虫，借自动下劈反弹。飞虫挨打后会短暂缩起，尽快移向下个落点。";
            default:return n.tip;
        }
    }
    string NoteFacts(Note n){
        if(n.chapter==Note.Transit)return !n.Accessible?n.icon=="stag"?"尚未开通":"需要电车通行证":n.icon=="stag"?"已开通":"已有通行证";
        if(n.chapter==Note.Bench){
            var seat=seats.Find(x=>x.place==n.room);
            if(seat==null)return "";
            if(Recorded(seat,a.p))return "已记下这张长椅";
            if(Checkpoint(seat,a.p))return "当前重生点";
            return n.Accessible?"尚未记下":"长椅尚未开放";
        }
        if(n.chapter==Note.Boss){
            if(n.room.id=="GG_Workshop")return "诸神堂练习";
            if(n.room.id=="Room_Colosseum_01")return "斗兽场试炼";
            foreach(var g in a.goals)if(g.title==n.title&&g.room==n.room&&g.done)return "已完成";
            if((n.title=="失败冠军"||n.title=="失落近亲"||n.title=="灵魂暴君"||n.title=="白色防御者"||
                n.title=="灰色王子左特"||n.title=="梦魇之王格林")&&!a.p.hasDreamNail)return "入梦需梦之钉";
            return "战斗笔记";
        }
        switch(n.room.id){
            case "Crossroads_38":return "已救幼虫  "+a.p.grubsCollected+" / 46";
            case "Room_nailsmith":
                int i=Mathf.Clamp(a.p.nailSmithUpgrades,0,4);
                if(i==4)return "已铸成纯粹骨钉";
                return "下次  "+new[]{250,800,2000,4000}[i]+" 吉欧"+(i>0?"  ·  "+i+" 块矿石":"");
            case "Room_Charm_Shop":return "已有护符  "+a.p.charmsOwned+" / 40";
            case "RestingGrounds_07":return "精华  "+a.p.dreamOrbs;
            case "Abyss_04":return "已投入  "+a.p.fountainGeo+" / 3000";
        }
        return n.room.visited?"已到访":"未到访";
    }
    void DrawNotes(float mid,float top){
        float left=mid-610,cx=mid+214;
        var yes=padHints?icons[0]:"回车";
        var back=padHints?icons[1]:"Esc";
        string ret=overview?"全境":wide?"舆图":"手札";
        Title("旅  人  笔  记",mid,top+76,480,36,ivory);
        Div(mid,top+120,465);
        for(int i=0;i<Note.Chapters.Length;i++){
            bool chosen=i==chapter;
            float x=mid+(i-2.5f)*193;
            if(chosen){
                Center(fog,x,top+167,216,65,Fade(ice,.21f));
                Pin(new Vector2(x-77,top+167),6,gold);
                Pin(new Vector2(x+77,top+167),6,gold);
            }
            Title(Note.Chapters[i],x,top+167,147,chosen?25:21,chosen?pearl:silver);
        }
        Center(trail,mid,top+201,1330,2.6f,silver);
        int offset=Mathf.Clamp(noteIndex-3,0,Math.Max(0,contents.Count-8));
        for(int j=0;j<8&&j+offset<contents.Count;j++){
            var n=contents[j+offset];
            float y=top+249+65*j;
            bool chosen=j+offset==noteIndex;
            if(chosen){
                Center(fog,left+188,y,492,78,Fade(ice,.19f));
                Pin(new Vector2(left-17,y),7,gold);
            }
            Emblem(n.icon,left+19,y,chosen?41:32,chosen?pearl:Fade(MarkColor(n),.82f));
            Text(n.title,left+50,y-20,245,40,chosen?23:20,chosen?ivory:silver,TextAnchor.MiddleLeft);
            Text(n==a.target?.note?"引路中":DistanceText(n.goal),left+296,y-20,92,40,17,chosen?pearl:silver,TextAnchor.MiddleRight);
        }
        Title((noteIndex+1)+"  /  "+contents.Count,left+185,top+766,208,19,pearl);
        Center(trail,left+70,top+766,114,2,silver);Center(trail,left+302,top+766,114,2,silver);
        var pivot=mid-183;
        Line(new Vector2(pivot,top+229),new Vector2(pivot,top+751),Fade(silver,.25f),1);
        Pin(new Vector2(pivot,top+228),4,linen);
        Pin(new Vector2(pivot,top+751),4,linen);
        var page=OpenNote;
        if(page!=null){
            var g=page.goal;
            var tone=MarkColor(page);
            Center(halo,cx,top+295,658,272,Fade(Wash(page.room),.24f));
            Center(seal,cx-268,top+288,155,155,Fade(tone,.80f));
            Emblem(page.icon,cx-268,top+288,86,tone);
            Title(page.title,cx+46,top+263,519,34,ivory);
            Title(page.room.area+"   ·   "+NoteFacts(page),cx+46,top+318,567,21,pearl);
            Div(cx,top+371,616,.74f);
            bool boss=page.chapter==Note.Boss;
            void LineOfText(string head,string body,float y){
                Text(head,cx-325,y+1,90,36,20,linen,TextAnchor.UpperLeft);
                Text(body,cx-232,y,570,99,22,ivory,TextAnchor.UpperLeft,true);
            }
            float first=top+(boss?400:418);
            LineOfText(boss?"辨招":page.chapter==Note.Trail?"观察":"用途",page.cue,first);
            LineOfText(boss?"应对":page.chapter==Note.Trail?"走法":"提示",TravelTip(page),first+99);
            if(boss)LineOfText("留意",page.rest,first+198);
            else if(page.chapter==Note.Bench||page.chapter==Note.Transit)
                LineOfText("引路",page.chapter==Note.Bench?"标记后会带你走到长椅。想直接传送，请返回手札打开长椅页。":"标记后会带你走到车站。沿途若有已开通的线路，舆图上会用点线标出。",first+198);
            if(page.chapter==Note.Trail||page.chapter==Note.Place)Vista(page.room,cx+15,top+638,201,.56f);
            Center(trail,cx,top+697,721,2.2f,Fade(silver,.8f));
            string where=page.room.Name+(page.room.Name==page.title?"附近":"");
            string info=g.path?.obstruction??DistanceText(g);
            Title(where+"   ·   "+info,cx,top+726,735,19,silver);
            Title(yes+"    "+(a.target==g?"恢复收集目标":g.path==null?"标记此地":g.Distance==0?"标记本室":"在舆图上引路"),cx,top+768,573,24,gold);
        }
        Center(trail,mid,top+808,1360,2.6f,silver);
        string undo=a.Following?"        "+(padHints?icons[2]:"R")+"   恢复收集目标":"";
        Title("左右   换章        上下   翻阅        "+(padHints?icons[4]:"PgUp / PgDn")+"   翻页"+undo+"        "+back+"   返回"+ret,mid,top+839,1280,20,ivory);
    }
}
}
