using System;
using UnityEngine;

namespace Wayfinder {
public sealed partial class Survey {
    ShopList browsing;
    int product;
    bool CanBrowse=>!wide&&a.target?.group!=null;
    bool Shopping=>browsing!=null&&a.target==browsing.row&&browsing.items.Count>1;
    void OpenShop(){
        browsing=a.target.group;
        product=0;
    }
    void Browse(int by){
        int n=browsing.items.Count;
        product=(product+by%n+n)%n;
    }
    void ShopRoute(bool kingdom=false){
        browsing=null;
        if(kingdom)ZoomChart();
        else {a.pinned=true;SwapMap();}
    }
    static string ProductName(Goal g){
        if(g.rule=="b:slyRancidEgg")return "腐臭蛋";
        if(g.rule=="b:slySimpleKey")return "简单钥匙";
        if(g.rule.StartsWith("b:slyShellFrag")||g.rule.StartsWith("b:slyVesselFrag"))
            return g.cat+"   ·   第"+"一二三四"[g.rule[g.rule.Length-1]-'1']+"块";
        if(g.cat=="护符槽")return "护符槽   ·   第"+"一二三四"[g.rule[g.rule.Length-1]-'1']+"个";
        return g.title;
    }
    void ShopPage(float mid,float top){
        var shop=browsing;var list=shop.items;
        product=Math.Min(product,list.Count-1);
        var pick=list[product];
        var p=a.p;
        float left=mid-622,right=mid+306;
        string yes=padHints?icons[0]:"回车",no=padHints?icons[1]:"Esc";
        Title("商  店  清  单",mid,top+76,490,37,ivory);
        Div(mid,top+121,488);
        Title(shop.place.title,mid-390,top+94,339,25,pearl);
        Title("随身吉欧    "+p.geo,mid+390,top+94,339,23,pearl);
        Title(shop.room.area+"    ·    "+(shop.row.done?"已收集":DistanceText(shop.row))+"    ·    "+list.Count+" 件",mid,top+167,835,21,silver);
        Center(trail,mid,top+201,1356,2.4f,silver);
        void Label(string s,float x,float y,float w,int size,Color col,bool end=false)=>
            Text(s,left+x,top+y-19,w,38,size,col,end?TextAnchor.MiddleRight:TextAnchor.MiddleLeft);
        Label("物品",32,237,245,18,pearl);
        Label("吉欧",314,237,89,18,pearl,true);
        Label("单件条件",417,237,123,18,pearl,true);
        int first=Mathf.Clamp(product-3,0,Math.Max(0,list.Count-8));
        for(int j=0;j<8&&first+j<list.Count;j++){
            var item=list[first+j];bool focus=item==pick;
            float y=288+j*60;
            if(focus){
                Center(fog,left+276,top+y,639,79,Fade(ice,.18f));
                Pin(new Vector2(left+5,top+y),7,gold);
            }
            int price=shop.Price(item,p);
            string status=item.done?"已收集":item.ready?"可买":!item.offer.available()?"尚缺条件":"差 "+(price+shop.fee-p.geo);
            Label(ProductName(item),32,y,282,focus?23:21,focus?ivory:silver);
            Label(price.ToString(),313,y,90,20,focus?gold:pearl,true);
            Label(status,411,y,129,18,item.ready&&!item.done?pearl:silver,true);
        }
        Title((product+1)+"   /   "+list.Count,left+280,top+761,235,19,pearl);
        Center(trail,left+161,top+761,113,2,silver);
        Center(trail,left+399,top+761,113,2,silver);
        var edge=new Vector2(mid-44,top+235);
        Line(edge,edge+Vector2.up*521,Fade(silver,.25f),1);
        Pin(edge,4,linen);Pin(edge+Vector2.up*521,4,linen);
        Center(halo,right,top+313,576,255,Fade(Wash(shop.room),.22f));
        Center(seal,right,top+300,148,148,Fade(pearl,.76f));
        Emblem(shop.place.icon,right,top+300,79,pearl);
        Title(ProductName(pick),right,top+401,567,32,ivory);
        Title(pick.cat+"    ·    "+shop.Price(pick,p)+" 吉欧"+(pick.points>0?"    ·    "+pick.points+"%":""),right,top+455,546,21,pearl);
        Div(right,top+500,390,.78f);
        Text(ProductTip(pick,p),right-275,top+530,550,108,21,ivory,TextAnchor.UpperCenter,true);
        Center(trail,right,top+648,590,2,silver);
        Title(shop.budget,right,top+689,631,21,gold);
        string tip=shop.row.done?"仅列出当前筛选内的物品":shop.fee>0?"看货费 86 吉欧只计一次":shop.stock<list.Count?
            "暂不计入尚未解锁的物品":"按当前清单估算，购买后自动更新";
        Title(tip,right,top+735,603,18,silver);
        Center(trail,mid,top+800,1356,2.4f,silver);
        Title("上下   翻阅        "+(padHints?icons[4]:"PgUp / PgDn")+"   翻页        "+yes+"   查看路线        "+
            (padHints?icons[2]:"M")+"   全境        "+no+"   返回手札",mid,top+838,1288,21,ivory);
    }
    string ProductTip(Goal x,PlayerData p){
        if(x.done)return x.hint;
        switch(browsing.room.id){
            case "Room_shop":
                if(!p.slyRescued)return "先到遗忘十字路东南角，在格鲁兹之母下方的旧屋里叫醒斯莱。";
                break;
            case "Room_mapper":
                if(!p.openedMapperShop)return "先在野外遇见柯尼法，再回德特茅斯找伊塞尔达。";
                break;
            case "Fungus2_26":
                if(!p.hasDash)return "先取得蛾翼披风，再去真菌荒地找食腿者。";
                return (p.equippedCharm_10?"已按防御者纹章的折扣计价。":"装备防御者纹章可打八折。")+
                    (browsing.fee>0?"首次看货另付 86 吉欧。":"")+"升级为坚固护符后仍算收集。";
        }
        return x.hint;
    }
}
}
