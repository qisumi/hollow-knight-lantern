namespace Wayfinder;

public sealed partial class Survey {
    void TestShops(){
        var t=new Atlas();
        var p=new PlayerData{geo=50000,hasDash=true,openedMapperShop=true,slyRescued=true};
        void See(string tab="就近",int filter=0){
            t.Scan(p,null,t.rooms["Town"],"");
            t.tab=t.tabs.IndexOf(tab);t.filter=filter;t.Select(0,true);
        }
        ShopList Shop(string id)=>t.view.Single(g=>g.room?.id==id&&g.group!=null).group;
        See();
        int total=t.mainTotal;
        var sly=Shop("Room_shop");
        var mapper=Shop("Room_mapper");
        var charms=Shop("Room_Charm_Shop");
        Check(sly.items.Count==14&&charms.items.Count==10&&mapper.items.Count==15,"one row per merchant");
        Check(sly.stock==7&&sly.buyable==7&&sly.cost==4010,"locked tiers and shopkeeper key");
        p.charmsOwned=40;
        p.slyShellFrag1=p.slyShellFrag2=p.hasSlykey=true;See();
        Check(!charms.items.Single(x=>x.rule=="b:salubraBlessing").ready,"blessing needs the fourth notch");
        Check(!sly.items.Single(x=>x.rule=="b:slyShellFrag3").ready,"Sly must receive the key");
        p.salubraNotch4=p.gaveSlykey=true;See();
        Check(charms.items.Single(x=>x.rule=="b:salubraBlessing").ready&&
            sly.items.Single(x=>x.rule=="b:slyShellFrag3").ready,"second stock unlocked");
        p.slyShellFrag1=p.slyShellFrag2=p.hasSlykey=p.salubraNotch4=p.gaveSlykey=false;
        p.charmsOwned=0;See();
        Check(t.view.Count(x=>x.room==sly.room)==2&&t.view.Contains(t.goals.Single(x=>x.rule=="b:gaveSlykey")),"non-purchase quest is separate");
        Check(t.view.Single(x=>x.rule=="b:mapCrossroads").room.id=="Crossroads_33","map still on the road");
        Check(t.view.Single(x=>x.rule=="s:Abyss_04:Vessel Fragment").group==null,"fountain excluded");
        p.corn_crossroadsLeft=true;p.corn_greenpathLeft=true;
        See("地图");
        Check(mapper.items.Count==3&&mapper.stock==2&&mapper.cost==120&&mapper.items[0].offer.price==40,"moved maps use town prices");
        p.geo=100;
        See("地图",2);
        Check(mapper.items.Count==2&&mapper.buyable==1&&mapper.stock==2&&mapper.cost==120,"one shared wallet, no unlocked-but-expensive map");
        p.geo=39;
        See("地图");
        Check(mapper.buyable==0&&mapper.budget.Contains("差 1 "),"display shortage");
        p.openedMapperShop=false;
        See("地图");
        Check(mapper.stock==0&&mapper.buyable==0,"closed shop");
        p.openedMapperShop=true;p.geo=766;p.equippedCharm_10=true;
        See("护符");
        var leg=Shop("Fungus2_26");
        Check(leg.fee==86&&leg.cost==1046&&leg.buyable==2&&leg.Price(leg.items[0],p)==200,"Leg Eater fee once with discount");
        p.paidLegEater=true;p.equippedCharm_10=false;p.geo=1200;
        See("护符");
        Check(leg.cost==1200&&leg.buyable==3&&leg.fee==0,"regular leg eater");
        p.geo=99999;
        See("112%");
        Check(sly.row.points==4&&sly.items.Count==4&&t.view.Sum(x=>x.points)==112-t.points,"112% rows remain additive");
        See("容器碎片");
        int sum=t.mainGot;
        t.Select(t.view.Count+t.view.IndexOf(sly.row)-t.Index);
        Check(t.target==sly.row&&t.pinned&&t.Next.b==sly.room,"route to the store");
        var old=t.target;
        t.Scan(p,null,t.rooms["Town"],"");
        Check(t.target==old&&t.Index>=0&&t.route.Count==1,"stable selection and route");
        t.Follow(t.notes.First(n=>n.chapter==Note.Bench));
        p.slyVesselFrag1=true;
        t.Scan(p,null,t.rooms["Town"],"");
        Check(t.Following&&t.Index>=0&&t.mainGot==sum+1,"purchase registered during guide detour");
        t.StopFollowing();
        Check(t.target.rule=="b:slyVesselFrag2"&&t.pinned&&t.target.group==null,"collapse to remaining product, restore route");
        p.slyVesselFrag2=true;
        t.Scan(p,null,t.rooms["Town"],"");
        Check(t.mainGot==sum+2&&t.mainTotal==total&&t.target?.room!=sly.room,"remove empty shop");
        See("容器碎片",3);
        Check(sly.row.done&&sly.items.Count==2&&t.route.Count==0,"collected group");
        int scenarios=0;
        foreach(int geo in new[]{0,98,250,1000,100000}){
            p.geo=geo;p.hasSlykey=geo>98;p.gaveSlykey=geo>250;p.charmsOwned=geo/100;
            p.hasDreamNail=geo>=250;p.corn_deepnestLeft=geo>=1000;p.gotCharm_1=geo>1000;
            foreach(var tab in t.tabs)for(int f=0;f<4;f++){
                See(tab,f);
                var source=tab=="112%"?t.percent:t.goals;
                var expect=source.Where(x=>tab=="就近"?x.cat!="吉欧矿":tab=="112%"||x.cat==tab)
                    .Where(x=>(f!=1||x.room?.area==t.here.area)&&(f!=2||x.Clear)&&x.done==(f==3)).ToHashSet();
                var real=t.view.SelectMany(x=>x.group?.items??new List<Goal>{x}).ToList();
                Check(expect.SetEquals(real)&&expect.Count==real.Count,"no omissions or duplicates "+tab+" "+f);
                Check(t.view.Where(x=>x.group!=null).GroupBy(x=>x.room).All(x=>x.Count()==1),"unique merchant");
                foreach(var g in t.view.Where(x=>x.group!=null)){
                    var market=g.group;
                    Check(market.items.Count>1&&market.items.All(x=>x.Vendor==market&&x.room==g.room&&x.path==g.path),"correct routing");
                    Check(g.ready==market.items.Any(x=>x.ready)&&g.points==market.items.Sum(x=>x.points),"accurate summary");
                    Check(market.items.All(x=>x.ready==(x.offer.available()&&p.geo>=market.Price(x,p)+market.fee)),"eligibility "+market.place.title);
                }
                scenarios++;
            }
        }
        Console.WriteLine($"PASS shops, wallet, tier gates, detours, map resale, purchases and {scenarios} filter cases");
    }
}
