using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
namespace Wayfinder {
public sealed partial class Survey {
    static readonly Color deep=new Color(.014f,.023f,.046f,1),ink=new Color(.022f,.04f,.073f,.96f);
    float wave=>.5f+.5f*Mathf.Sin(Time.unscaledTime*2.6f);
    string Step(){
        var x=a.target;var e=a.Next;
        if(x==null)return a.filter==2?"暂无可尝试的目标":"此页已清";
        if(x.done)return "已收集";
        if(x.room==null)return "见碎片清单";
        if(x.path==null)return "暂无通路";
        if(!x.Clear)return x.path.obstruction??"尚缺条件";
        if(e==null)return "就在此处";
        return e.Name+"   ·   "+e.b.Name;
    }
    void Toast(){
        float x=width*.5f,y=height-65;
        float alpha=Mathf.Clamp01((noticeUntil-Time.unscaledTime)*3);
        Center(fog,x,y,560,90,Fade(deep,.8f*alpha));
        Title(msg,x,y,436,20,Fade(ivory,alpha));
    }
    void WorldSign(){
        var cam=GameCameras.instance?.mainCamera;
        if(!cam||!cam.enabled)return;
        var t=a.Next?.xy??a.target.xy;
        if(float.IsNaN(t.x))return;
        var w=cam.WorldToScreenPoint(new Vector3(t.x,t.y,0));
        if(w.z<=0)return;
        var raw=new Vector2(w.x/Screen.width*width,(1-w.y/Screen.height)*height);
        var center=new Vector2(width/2,height/2);
        var offset=raw-center;
        bool outside=raw.x<42||raw.x>width-42||raw.y<40||raw.y>height-50;
        if(outside)raw=center+offset/Mathf.Max(Mathf.Abs(offset.x)/(center.x-45),Mathf.Abs(offset.y)/(center.y-53));
        else raw.y=Math.Max(36,raw.y-47-4*wave);
        if(raw.x>width-350&&raw.y<238&&mode==0)raw.y=247;
        if(raw.x<337&&raw.y<140)raw.y=152;
        float x=raw.x,y=raw.y;
        Center(fog,x,y,80,85,Fade(deep,.55f));
        Center(spark,x,y,52+wave*9,72+wave*8,Fade(pearl,.75f));
        Pin(raw,8.4f,pearl);
        Vector2 dir=outside?offset.normalized:Vector2.up;
        Vector2 n=new Vector2(dir.y,-dir.x);
        var tip=raw+dir*(22+wave*3);
        Line(tip-dir*8+n*8,tip,ivory,2);Line(tip-dir*8-n*8,tip,ivory,2);
    }
    void LocalMap(Rect r,bool big){
        Rect frame=r;
        float aspect=Mathf.Clamp(roomSize.x/roomSize.y,.9f,4.6f);
        if(aspect>r.width/r.height){float h=r.width/aspect;r.y+=(r.height-h)*.5f;r.height=h;}
        else{float w=r.height*aspect;r.x+=(r.width-w)*.5f;r.width=w;}
        Vector2 Map(Vector2 v)=>new Vector2(r.x+r.width*Mathf.Clamp01(v.x/roomSize.x),r.yMax-r.height*Mathf.Clamp01(v.y/roomSize.y));
        Center(halo,r.center.x,r.center.y,r.width*1.42f,r.height*1.6f,Fade(Wash(room),big?.22f:.12f));
        Image(terrain,r,Color.white);
        if(big)Landmarks(r);
        foreach(var e in room.exits){
            if(e.stag||float.IsNaN(e.xy.x+e.xy.y))continue;
            var pt=Map(e.xy);
            Center(orb,pt.x,pt.y,big?9:6,big?9:6,deep);
            Center(orb,pt.x,pt.y,big?6:4,big?6:4,e.locked?Fade(ash,.67f):ivory);
        }
        foreach(var x in a.goals){
            if(x.room!=room||x.done||float.IsNaN(x.xy.x)||x.cat=="吉欧矿"&&a.Tab!="吉欧矿")continue;
            Pin(Map(x.xy),big?5:3.5f,Fade(pearl,x.ready?.97f:.4f),true);
        }
        var p=Map(hero);var target=a.target;
        var anchor=target!=null&&!target.done&&target.Clear?a.Next?.xy??target.xy:new Vector2(float.NaN,float.NaN);
        LocalPins(r,frame,big,p,Map(anchor));
        if(target!=null&&!target.done&&target.Clear){
            var xy=a.Next?.xy??target.xy;
            if(!float.IsNaN(xy.x)){
                var end=Map(xy);var d=end-p;
                float len=d.magnitude;
                for(float i=9;i<len-9;i+=8){
                    Vector2 q=p+d*(i/len);
                    Center(orb,q.x,q.y,2.6f,2.6f,Fade(pearl,.9f));
                }
                Pin(end,(big?10:7)+wave*1.3f,gold);
                if(big&&a.Next!=null){
                    var name=a.Next.b.Name;
                    float span=17*name.Length+16;
                    float xx=Mathf.Clamp(end.x,r.center.x-295+span*.5f,r.center.x+295-span*.5f);
                    float sign=end.y<r.center.y-15?1:-1;
                    float offset=room.id=="Town"?95:62;
                    float yy=Mathf.Clamp(end.y+sign*offset,frame.y+5,frame.yMax-4);
                    if(!Free(new Rect(xx-span*.5f,yy-12,span,24),reserved)){
                        float test=yy;
                        for(int i=1;i<=4;i++){
                            float option=yy+sign*i*24;
                            if(option<frame.y||option>frame.yMax)continue;
                            if(Free(new Rect(xx-span*.5f,option-12,span,24),reserved)){test=option;break;}
                        }
                        yy=test;
                    }
                    var foot=new Vector2(xx,yy-sign*12);
                    Thread(end+new Vector2(0,sign*16),foot,Fade(pearl,.75f),1.25f);
                    Center(halo,xx,yy,span*2.4f,63,deep);
                    Center(halo,xx,yy,span*1.9f,48,deep);
                    Title(name,xx,yy,span,17,pearl);
                }
            }
        }
        PlayerDot(p,big?6.6f:4.4f);
    }
    void DrawHUD(){
        var g=a.target;
        float cx=width-191;
        bool hint=g!=null&&!g.done&&(a.Next==null||!g.Clear);
        float h=hint?330:276;
        Center(fog,cx,h*.5f-7,460,h+55,Fade(deep,.94f));
        Center(fog,cx,h*.5f-7,395,h+22,Fade(ink,.51f));
        Center(halo,cx,108,341,242,Fade(Wash(room),.24f));
        Title(room.Name,cx,35,280,23,ivory);
        Div(cx,60,268,.94f);
        LocalMap(new Rect(cx-141,80,282,92),false);
        Title(Step(),cx,198,317,20,ivory);
        var name=g==null?"":g.title;
        string more=a.route.Count>1?"   ·   余 "+a.route.Count+" 室":"";
        Title(name+more,cx,228,310,18,pearl);
        if(hint){
            var clue=g.note!=null&&g.room==room&&a.Next==null?TravelTip(g.note):g.hint;
            Text(clue,cx-157,246,314,80,clue.Length>54?14:16,silver,TextAnchor.UpperCenter,true);
        }
    }
    void DrawBook(){
        float mid=width*.5f, top=(height-900)*.5f, left=mid-680,right=mid+365;
        PaperGround(mid,top);
        if(battlePage!=null){BattleCard(mid,top);return;}
        if(Shopping){ShopPage(mid,top);return;}
        if(reading){DrawNotes(mid,top);return;}
        if(travelling){TravelPage(mid,top);return;}
        Title(wide?overview?"圣  巢  全  境":"圣  巢  舆  图":"寻  路  手  札",mid,top+73,480,37,ivory);
        Div(mid,top+116,481);
        if(wide)ShowChart(mid,top);
        else {
            Title("圣巢拾遗",left+145,top+102,278,28,ivory);
            Title("完成度   "+a.points+"%    /    112%",left+145,top+143,278,20,pearl);
            Center(trail,left+144,top+175,276,2.5f,silver);
            int begin=Mathf.Clamp(a.tab-6,0,Math.Max(0,a.tabs.Count-14));
            for(int n=0;n<14&&n+begin<a.tabs.Count;n++){
                int i=n+begin;string t=a.tabs[i];float y=top+204+n*39;
                bool sel=i==a.tab;var col=sel?ivory:silver;
                if(sel){Center(fog,left+149,y,325,55,Fade(ice,.15f));Pin(new Vector2(left+12,y),6,pearl);}
                Text(t=="就近"?"全部拾遗":t=="112%"?"完成度明细":t,left+32,y-20,169,40,sel?23:20,col,TextAnchor.MiddleLeft);
                Text(a.got[t]+" / "+a.totals[t],left+194,y-20,87,40,19,sel?pearl:silver,TextAnchor.MiddleRight);
            }
            Div(left+145,top+746,260,.83f);
            Title("左右    翻阅类别",left+145,top+781,300,18,silver);
            if(a.Following)ReadingRibbon(mid,top);else{
            Title(filters[a.filter],right+163,top+102,300,28,ivory);
            Title((a.Index+1)+"   /   "+a.view.Count,right+163,top+143,295,20,pearl);
            Center(trail,right+163,top+175,310,2.5f,silver);
            int offset=Mathf.Clamp(a.Index-3,0,Math.Max(0,a.view.Count-8));
            for(int j=0;j<8&&offset+j<a.view.Count;j++){
                var x=a.view[offset+j];bool sel=x==a.target;float y=top+208+68*j;
                if(sel){Center(fog,right+167,y+9,384,86,Fade(ice,.15f));Pin(new Vector2(right+10,y),7,pearl);}
                Text(x.title,right+30,y-19,292,35,sel?22:20,sel?ivory:silver,TextAnchor.MiddleLeft);
                string status=x.done?"已收集":x.room==null?"累计":x.path==null?"无通路":!x.Clear?"尚缺条件":x.Distance==0?"就在此处":x.Distance+" 室";
                if(x.group!=null&&x.Clear&&!x.done)
                    status+="   ·   "+(x.group.buyable==x.group.items.Count?"可买齐":"可买 "+x.group.buyable+" 件");
                string detail=(x.room?.area??"碎片")+"   ·   "+status+(x.points==0?"":"   +"+x.points+"%");
                Text(detail,right+31,y+11,286,28,16,sel?pearl:Fade(silver,.84f),TextAnchor.MiddleLeft);
            }
            if(a.view.Count==0)Title("此页暂无记录",right+155,top+350,290,20,silver);
            Div(right+162,top+746,270,.83f);
            Title(CanBrowse?"上下   切换目标      "+(padHints?icons[0]:"回车")+"   看清单":"上下    切换目标",right+162,top+781,300,18,CanBrowse?pearl:silver);
            }
            Title(room.area==room.Name?room.area:room.area+"   ·   "+room.Name,mid,top+160,626,27,ivory);
            Title((a.Tab=="吉欧矿"?"本室矿堆 "+a.goals.Count(x=>x.cat==a.Tab&&x.room==room&&!x.done):"本室遗漏 "+room.missed)+"    ·    "+"此地地形",mid,top+201,610,18,silver);
            var plot=new Rect(mid-299,top+244,598,258);
            if(roomSize.x/roomSize.y>=2.5f)Vista(room,mid,top+343,464,.38f);
            else{
                Compass(mid,top+373,160,.070f);
                Vista(room,mid,top+381,525,.25f);
            }
            LocalMap(plot,true);
        }
        if(!wide){
        PlayerDot(new Vector2(mid-192,top+544),4.5f);
        Title("所在",mid-155,top+544,80,17,silver);
        Pin(new Vector2(mid-67,top+544),5,pearl,true);
        Title("遗漏",mid-30,top+544,80,17,silver);
        Pin(new Vector2(mid+52,top+544),6,gold);
        Title(wide?"目的地":"下一步",mid+106,top+544,90,17,silver);
        Title(padHints&&CanBrowse?icons[0]+"   商店清单":(padHints?icons[0]:"V")+"   查看路线",mid+226,top+544,135,17,silver);
        Div(mid,top+584,403,.82f);
        var g=a.target;
        if(g!=null){
            Title(g.title,mid,top+633,617,29,ivory);
            string s=g.done?"已收集":g.room==null?"累计完成":g.path==null?"暂无通路":g.path.obstruction??(g.ready?Step():"尚缺条件");
            if(g.room!=null&&g.room!=room&&g.Clear&&!g.done)s+="    ·    余 "+g.Distance+" 室";
            Title(s,mid,top+682,602,22,pearl);
            if(g.group!=null){
                Title(g.group.contents,mid,top+725,600,19,silver);
                Title(g.group.budget,mid,top+761,608,19,g.done?silver:gold);
            }else{
            string how=(g.room!=null&&g.room!=room?g.room.Name+"   ·   ":"")+g.hint;
            int point=how.Length>75?17:how.Length>55?19:20;
            float run=wide?685:602;
            int measure=0;
            foreach(char ch in how)measure+=ch<128?point/2:point;
            if(measure>run+16&&measure<run*1.28f)run=measure*.57f;
            Text(how,mid-run/2,top+708,run,104,point,silver,TextAnchor.UpperCenter,true);
            }
        }else Title("试试其他类别或范围",mid,top+682,625,24,silver);
        }
        var key=padHints?icons:keyboard;
        if(overview){LayerFooter(mid,top,key);return;}
        string back=quick?"继续游戏":InOptions?"返回选项":"返回暂停菜单";
        string turn=a.avoid.Count==0?"避开出口":"恢复通路";
        string zoom=wide?(padHints?key[2]:"M")+"  全境":key[2]+"  范围";
        string reset=padHints?"长按 "+key[3]:"R";
        Center(trail,mid,top+801,1344,2.5f,silver);
        Title(key[1]+"  "+back+"      "+(padHints?key[3]:"F")+"  旅人笔记      "+zoom+"      "+reset+"  就近      "+key[6]+"  "+turn+"      "+key[5]+"  指引",mid,top+830,1300,19,ivory);
        Title(displays[mode]+"          "+TravelHint(),mid,top+868,1260,18,pearl);
    }
}
}
