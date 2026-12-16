using System;
using System.Collections.Generic;
using UnityEngine;

namespace Wayfinder {
public sealed partial class Survey {
    void ChartMarks(Rect r,float zoom){
        painted.Clear();
        int limit=zoom>1.6f?11:9;
        for(int k=0;k<4;k++){
            foreach(var n in a.notes){
                if(n.Priority!=k||!n.Mapped)continue;
                var sh=paper[n.room];
                if(sh.fade<.30f||n.room==room||n.room==a.target?.room)continue;
                if(n.chapter==Note.Boss&&(sh.near==0||!n.room.visited||zoom<1.1f))continue;
                if(n.chapter==Note.Bench&&n.room.notes.Exists(x=>x.chapter==Note.Transit||x.chapter==Note.Place))continue;
                if(n.chapter==Note.Boss&&n.room.notes.Find(x=>x.chapter==Note.Boss)!=n)continue;
                bool label=n.chapter==Note.Place&&k<2&&zoom>1.20f;
                if(PlaceInk(n,sh.p,r,zoom>1.30f?30:25,label,true)&&painted.Count>=limit)return;
            }
        }
    }
    void RouteFooter(float mid,float top,Color stroke){
        float y=top+594;
        PlayerDot(new Vector2(mid-300,y),5.5f);
        Title("所在",mid-258,y,61,18,silver);
        Pin(new Vector2(mid-176,y),6,gold);
        Title("目的地",mid-123,y,80,18,silver);
        Emblem("bench",mid-40,y,28,ivory);
        Title("长椅",mid+4,y,70,18,silver);
        Emblem("stag",mid+77,y,27,aqua);
        Title("车站",mid+122,y,70,18,silver);
        Title((padHints?icons[0]:"V")+"   返回手札",mid+256,y,162,18,pearl);
        Div(mid,top+629,481,.84f);
        var g=a.target;
        string line=g==null?"在手札里选择目的地":g.done?"已收集":g.room==null?"累计完成":
            g.path==null?"暂无通路":g.path.obstruction??(g.ready?Step():"尚缺条件");
        if(g!=null&&g.Clear&&g.Distance>0&&!g.done)line+="   ·   余 "+g.Distance+" 室";
        Title(g?.title??"自由探索",mid,top+671,641,29,ivory);
        Title(line,mid,top+716,700,22,stroke);
        if(g!=null)Text(g.hint,mid-346,top+742,692,55,g.hint.Length>64?16:18,silver,TextAnchor.UpperCenter,true);
        float lx=mid-506,rx=mid+506;
        string cat=a.Following?"旅人笔记":a.Tab=="就近"?"全部拾遗":a.Tab;
        Title(cat,lx,top+659,259,23,ivory);
        Div(lx,top+695,229,.7f);
        Title(a.Following?g.cat:a.got[a.Tab]+"   /   "+a.totals[a.Tab],lx,top+736,256,21,pearl);
        Title(a.Following?"标记地点":filters[a.filter],rx,top+659,258,23,ivory);
        Div(rx,top+695,229,.7f);
        Title(a.Following?g.room.area:(a.Index+1)+"   /   "+a.view.Count,rx,top+736,261,21,pearl);
    }
    struct RegionLabel { public Room region; public Rect box; }
    readonly List<RegionLabel> regionLabels=new List<RegionLabel>(16);
    void DrawKingdom(float mid,float top,Rect r){
        FocusPin(r);
        regionLabels.Clear();
        // Each label sits at its region's visual centre. Leave the selected trail legible.
        void Area(string id,float dx=0,float dy=0){
            var v=a.rooms[id];var sh=paper[v];var p=sh.p+new Vector2(dx,dy);
            float w=v.area.Length*18+9;
            for(int i=0;i<25;i++){
                var point=p+(i==0?Vector2.zero:inkOffsets[(i-1)%8]*(19+14*((i-1)/8)));
                var b=Around(point,w,25);
                if(!Free(b,placed)||!r.Contains(b.min)||!r.Contains(b.max))continue;
                regionLabels.Add(new RegionLabel{region=v,box=b});
                placed.Add(b);return;
            }
        }
        Area("Town",0,-18);Area("Crossroads_10");Area("Fungus1_06",-22,0);
        Area("Fungus2_18");Area("Mines_18",9,-10);Area("Ruins1_05b",5,-14);
        Area("Deepnest_30",-38,0);Area("Fungus3_23",38,11);Area("Cliffs_02");
        Area("Abyss_04");Area("Waterways_05",-25,-5);Area("RestingGrounds_07",9,-3);
        Area("White_Palace_03_hub");Area("GG_Atrium",-16,21);Area("Deepnest_East_03",18,0);Area("Fungus3_03",0,-16);
        LayerMarks(r);
        // Leader lines through crowded areas pass *under* the lettering.
        foreach(var label in regionLabels){
            var v=label.region;var point=label.box.center;float w=label.box.width;
            Center(halo,point.x,point.y,w*2.18f,59,Fade(deep,.86f));
            Center(halo,point.x,point.y,w*1.81f,47,Fade(deep,.83f));
            Title(v.area,point.x,point.y,w,18,room.area==v.area?gold:Color.Lerp(Wash(v),ivory,.80f));
        }
        LayerLegend(mid,top);
    }
}
}
