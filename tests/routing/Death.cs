using HutongGames.PlayMaker;
using UnityEngine;
namespace Wayfinder;
public sealed partial class Survey {
    void TestDeath() {
        // An existing player with the other three options switched off.
        PlayerPrefs.SetInt(optionsKey,0);
        ReadSettings();
        Check(Setting(1)&&!Setting(0)&&!Setting(2)&&!Setting(3),"upgrade defaults");
        var actor=gm.hero_ctrl;
        var host=actor.heroDeathPrefab.bench;
        host.FsmName="Hero Death Anim";
        var f=host.Fsm;
        WatchDeath(actor);WatchDeath(actor);
        void Die(int amount,bool protect) {
            var p=gm.playerData;
            p.geo=amount;
            f.Enter("Map Zone");
            f.Enter("Remove Geo");
            p.geoPool=p.geo; p.geo=0;
            f.Enter("Limit Soul");
            Check(p.geo==(protect?amount:0)&&p.geoPool==(protect?0:amount),"wallet transfer");
            var action=new SendEventByName();
            f.Enter("Notify Geo Counter",new(),new(),action);
            Check(action.Enabled==(!protect||amount==0),"geo animation");
            f.Enter("Drain Soul");
            Check(action.Enabled,"restore counter");
            p.geo+=p.geoPool; p.geoPool=0;
            Check(p.geo==amount,"shade recovery must not duplicate");
        }
        Die(500,true);Die(0,true);
        gm.playerData.geoPool=987;
        f.Enter("Anim Start");
        Check(gm.playerData.geoPool==987,"dream death must not consume earlier shade");
        Die(121,true);
        optionIndex=1;ToggleSetting();ReadSettings();
        Check(!Setting(1),"persistent off");
        Die(203,false);
        ToggleSetting();ReadSettings();Die(17,true);
        gm.playerData.permadeathMode=1;Die(50,false);
        gm.playerData=new(){bossRushMode=true};Die(30,false);
        gm.playerData=new(){geo=222};f.Enter("Remove Geo");
        gm.playerData=new(){geoPool=222};f.Enter("Limit Soul");
        Check(gm.playerData.geo==0&&gm.playerData.geoPool==222,"separate saves");
        WatchDeath(null);Die(99,false);
        gm.playerData=new();
        Console.WriteLine("PASS death settings, transfer, HUD, shade recovery, modes and save isolation");
    }
}
