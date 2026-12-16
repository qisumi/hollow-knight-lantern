using System;
using HutongGames.PlayMaker;
using UnityEngine;

namespace Wayfinder {
public sealed partial class Survey {
    // The hero owns this FSM even while the death animation object is inactive.
    GameObject deathObject;
    Fsm deathFsm;
    FsmStateAction pausedCounter;
    PlayerData transferring,protectedWallet;
    int balance;

    void WatchDeath(HeroController hero){
        var obj=hero?hero.heroDeathPrefab:null;
        if(ReferenceEquals(deathObject,obj))return;
        if(deathFsm!=null)deathFsm.StateChanged-=DeathStep;
        ResumeCounter();
        transferring=protectedWallet=null;
        deathObject=obj;deathFsm=null;
        if(!obj)return;
        foreach(var f in obj.GetComponents<PlayMakerFSM>()){
            if(f.FsmName!="Hero Death Anim")continue;
            deathFsm=f.Fsm;
            deathFsm.StateChanged+=DeathStep;
            break;
        }
    }

    void ResumeCounter(){
        if(pausedCounter!=null)pausedCounter.Enabled=true;
        pausedCounter=null;
    }

    // StateChanged runs immediately before OnEnter. The original Remove Geo
    // moves geo to geoPool, then enters Limit Soul in the same event chain.
    // Only reverse that exact transfer. Never credit a previously lost shade.
    void DeathStep(FsmState state){
        try{
            ResumeCounter();
            var owner=transferring;
            transferring=null;
            var p=gm?gm.playerData:null;
            if(!keepGeo||p==null||p.bossRushMode||p.permadeathMode!=0||!gm.hero_ctrl||
               gm.hero_ctrl.heroDeathPrefab!=deathObject||gm.hero_ctrl.cState==null||!gm.hero_ctrl.cState.dead){
                protectedWallet=null;return;
            }
            switch(state.Name){
                case "Map Zone":
                    protectedWallet=null;
                    break;
                case "Remove Geo":
                    protectedWallet=null;
                    if(p.geo>0){transferring=p;balance=p.geo;}
                    break;
                case "Limit Soul":
                    if(ReferenceEquals(owner,p)&&p.geo==0&&p.geoPool==balance){
                        p.geoPool=0;
                        p.geo=balance;
                        protectedWallet=p;
                    }
                    break;
                case "Notify Geo Counter":
                    if(!ReferenceEquals(protectedWallet,p))break;
                    protectedWallet=null;
                    // Skip only the HUD's TO ZERO event, for this state alone.
                    var actions=state.Actions;
                    if(actions.Length==3&&actions[2].Enabled&&actions[2].GetType().Name=="SendEventByName"){
                        pausedCounter=actions[2];pausedCounter.Enabled=false;
                    }
                    break;
            }
        }catch(Exception ex){
            ResumeCounter();
            transferring=protectedWallet=null;
            Debug.LogWarning("[Lantern] Death event: "+ex.Message);
        }
    }
}
}
