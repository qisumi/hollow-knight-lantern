using System;
using System.Collections.Generic;
using System.Linq;

namespace Wayfinder {
// A purchase stays an ordinary goal. Its price and non-monetary requirements
// come from the same rules used for routing, including the map shop fallback.
internal sealed class Offer {
    internal ShopList shop;
    internal Func<bool> available;
    internal int price;
}

// The summary exists only in the filtered view. It never enters the completion,
// item, room or bench tables. Keep a stable row for periodic scans and detours.
internal sealed class ShopList {
    internal readonly Note place;
    internal Room room=>place.room;
    internal readonly Goal row;
    internal readonly List<Goal> items=new List<Goal>();
    internal int fee,stock,buyable,cost;
    internal string budget,contents;
    internal ShopList(Note note){
        place=note;
        row=new Goal {group=this,room=room,origin=room,xy=note.goal.xy};
    }
    internal int Price(Goal item,PlayerData p){
        int price=item.offer.price;
        if(room.id=="Fungus2_26"&&p.equippedCharm_10)price=price*4/5;
        return price;
    }
    internal void Summarize(PlayerData p){
        // Preserve the position, path and category of the best original entry.
        var first=items[0];
        row.path=first.path;row.ready=first.ready;row.cat=first.cat;
        row.done=first.done;row.order=first.order;row.points=0;
        row.title=place.title+"   ·   "+items.Count+" 件";
        fee=room.id=="Fungus2_26"&&!p.paidLegEater?86:0;
        stock=buyable=cost=0;
        // Spend the wallet just once. Later tiers count only when their
        // previous purchases have registered. The viewing fee is paid once.
        items.Sort((l,r)=>{
            int unlocked=r.offer.available().CompareTo(l.offer.available());
            if(unlocked!=0)return unlocked;
            int price=l.offer.price.CompareTo(r.offer.price);
            return price!=0?price:l.order.CompareTo(r.order);
        });
        foreach(var x in items){
            row.points+=x.points;
            if(row.done||!x.offer.available())continue;
            cost+=Price(x,p)+(stock==0?fee:0);
            stock++;
            if(cost<=p.geo)buyable++;
        }
        if(row.done)budget="已收集这 "+items.Count+" 件物品";
        else if(stock==0)budget="尚未解锁，打开清单查看条件";
        else if(buyable==stock)budget=(stock==items.Count?"可全部买下":"可买齐现货 "+stock+" 件")+"，共 "+cost+" 吉欧";
        else if(buyable==0)budget="最便宜的一件还差 "+(Price(items[0],p)+fee-p.geo)+" 吉欧";
        else budget="从低价买起可买 "+buyable+" 件，买齐现货还差 "+(cost-p.geo)+" 吉欧";
        var categories=items.GroupBy(x=>x.cat).OrderByDescending(x=>x.Count()).Take(3).ToArray();
        int rest=items.Count-categories.Sum(x=>x.Count());
        contents=string.Join("  ·  ",categories.Select(x=>x.Key+" "+x.Count()))+(rest>0?"  ·  另 "+rest+" 件":"");
        row.hint=budget+"。";
    }
}

internal sealed partial class Atlas {
    readonly List<ShopList> shops=new List<ShopList>();
    void BindShops(){
        foreach(var note in notes){
            if(note.chapter!=Note.Place)continue;
            if(note.icon=="shop"||note.icon=="forge"||note.room.id=="Room_mapper")
                shops.Add(new ShopList(note));
        }
        foreach(var x in goals.Concat(percent)){
            if(x.shop!=null){
                x.offer=new Offer{shop=shops.Single(s=>s.room.id=="Room_mapper"),
                    price=MapPrice(x.rule),available=()=>p.openedMapperShop};
                continue;
            }
            if(!x.need.Contains("i:geo:"))continue;
            var shop=shops.Find(s=>s.room==x.origin);
            if(shop==null)continue;
            var branches=x.need.Split('|').Select(b=>b.Split('&')).ToArray();
            var unlocked=Test(string.Join("|",branches.Select(b=>string.Join("&",b.Where(t=>!t.StartsWith("i:geo:"))))));
            // Leg Eater has four branches. Read the undiscounted price after
            // the entry fee, so the fee and discount can be applied separately.
            var normal=shop.room.id=="Fungus2_26"?
                branches.Single(b=>b.Contains("b:paidLegEater")&&!b.Contains("b:equippedCharm_10")):branches[0];
            int price=int.Parse(normal.Single(t=>t.StartsWith("i:geo:")).Substring(6));
            x.offer=new Offer{shop=shop,price=price,available=unlocked};
        }
    }
    void GroupPurchases(){
        foreach(var s in shops)s.items.Clear();
        int count=0;
        for(int i=0;i<view.Count;i++){
            var x=view[i];var s=x.Vendor;
            if(s==null){view[count++]=x;continue;}
            s.items.Add(x);
            if(s.items.Count==1)view[count++]=s.row;
        }
        view.RemoveRange(count,view.Count-count);
        for(int i=0;i<count;i++){
            var s=view[i].group;
            if(s==null)continue;
            if(s.items.Count==1)view[i]=s.items[0];
            else s.Summarize(p);
        }
        // Keep a shop selected through a purchase, even on the last item.
        Goal Resolve(Goal x){
            if(x?.group!=null&&x.group.items.Count==1)return x.group.items[0];
            if(x?.Vendor is ShopList shop&&shop.items.Count>1&&shop.items.Contains(x))return shop.row;
            return x;
        }
        target=Resolve(target);
        previous=Resolve(previous);
    }
}
}
