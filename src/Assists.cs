using System;
using System.Collections;
using System.Reflection;
using UnityEngine;
using GlobalEnums;
namespace Wayfinder {
// GeoControl instances are pooled. Their coroutine reference can remain set
// after collection, so track the enable lifetime instead of that reference.
internal sealed class SwarmTicket:MonoBehaviour {
    public bool issued;
    void OnDisable(){issued=false;}
}
public sealed partial class Survey {
    bool retryEnabled,barEnabled,swarmEnabled;
    const string optionsKey="Lantern.Options.1";
    void ReadSettings(){
        int bits=PlayerPrefs.GetInt(optionsKey,7);
        retryEnabled=(bits&1)!=0;barEnabled=(bits&2)!=0;swarmEnabled=(bits&4)!=0;
    }
    bool Setting(int n)=>n==0?swarmEnabled:n==1?retryEnabled:barEnabled;
    void ToggleSetting(){
        switch(optionIndex){
            case 0:swarmEnabled=!swarmEnabled;break;
            case 1:retryEnabled=!retryEnabled;CancelRematch();break;
            case 2:barEnabled=!barEnabled;break;
        }
        PlayerPrefs.SetInt(optionsKey,(retryEnabled?1:0)|(barEnabled?2:0)|(swarmEnabled?4:0));
        PlayerPrefs.Save();
    }
    const BindingFlags PrivateDrop=BindingFlags.NonPublic|BindingFlags.Instance;
    static readonly MethodInfo collect=typeof(GeoControl).GetMethod("Getter",PrivateDrop);
    static readonly FieldInfo collected=typeof(GeoControl).GetField("activated",PrivateDrop),
        moving=typeof(GeoControl).GetField("attracted",PrivateDrop),
        pickupHandle=typeof(GeoControl).GetField("getterRoutine",PrivateDrop);
    float checkDrops;
    bool dropError;
    void TickSwarm(string id){
        if(dropError||!swarmEnabled||GeoControl.ActiveCount==0||Time.time<checkDrops||gm.isPaused||
            gm.IsInSceneTransition||gm.gameState!=GameState.PLAYING||!gm.HasFinishedEnteringScene||
            !gm.hero_ctrl||gm.playerData==null||(gm.playerData.health<1&&gm.playerData.healthBlue<1)||gm.hero_ctrl.cState==null||gm.hero_ctrl.cState.dead)return;
        checkDrops=Time.time+.18f;
        // Match the base game's Gathering Swarm exceptions, including Grubhome.
        try{
            if(id=="Crossroads_38"||gm.GetCurrentMapZone()=="COLOSSEUM"||BossSceneController.IsBossScene)return;
            foreach(var drop in UnityEngine.Object.FindObjectsByType<GeoControl>(FindObjectsSortMode.None)){
                if(!drop||!drop.isActiveAndEnabled)continue;
                var ticket=drop.GetComponent<SwarmTicket>();
                if(ticket&&ticket.issued)continue;
                if(!ticket)ticket=drop.gameObject.AddComponent<SwarmTicket>();
                ticket.issued=true;
                if(gm.playerData.equippedCharm_1||(bool)collected.GetValue(drop)||(bool)moving.GetValue(drop))continue;
                // The original coroutine handles the bug, sound, physics, pickup,
                // acid and despawn. Do not credit the player or change any charm.
                pickupHandle.SetValue(drop,drop.StartCoroutine((IEnumerator)collect.Invoke(drop,null)));
            }
        }catch(Exception e){dropError=true;Debug.LogWarning("[Lantern] Swarm stopped: "+e.Message);}
    }
}
}
