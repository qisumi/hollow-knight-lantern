using System;
using System.Collections.Generic;
using UnityEngine;
using SM=UnityEngine.SceneManagement.SceneManager;

namespace Wayfinder {
public sealed partial class Survey {
    // Each of the 47 fixed seats occupies a different scene. Native history
    // stores only scene names. A checkpoint needs all three fields to match.
    static bool Checkpoint(Seat b,PlayerData p)=>p.respawnType==b.kind
        &&p.respawnScene==b.place.id&&p.respawnMarkerName==b.marker;
    static bool Recorded(Seat b,PlayerData p)=>p.scenesEncounteredBench!=null
        &&p.scenesEncounteredBench.Contains(b.place.id);

    GameManager saveOwner;
    void ObserveSaves(GameManager next){
        if(ReferenceEquals(saveOwner,next))return;
        if(!ReferenceEquals(saveOwner,null))saveOwner.SavePersistentObjects-=RecordRest;
        saveOwner=next;
        if(saveOwner)saveOwner.SavePersistentObjects+=RecordRest;
    }

    // SaveLevelState runs synchronously before SaveGame serializes PlayerData.
    // It also runs on room changes. Only a real bench in its Save Game state
    // can add a record. Init Resting, travel, and ordinary saves do not qualify.
    void RecordRest(){
        try{
            var g=saveOwner;
            if(!g||g!=GameManager.UnsafeInstance||g.IsInSceneTransition||g.RespawningHero
                ||!g.HasFinishedEnteringScene)return;
            var p=g.playerData;
            if(p==null||!p.atBench||p.bossRushMode||p.permadeathMode!=0)return;
            var scene=SM.GetActiveScene();
            if(scene.name!=p.respawnScene)return;
            foreach(var b in seats){
                if(!Checkpoint(b,p))continue;
                if(Recorded(b,p))return;
                foreach(var point in GameObject.FindGameObjectsWithTag("RespawnPoint")){
                    if(point.scene!=scene||point.name!=b.marker)continue;
                    foreach(var fsm in point.GetComponents<PlayMakerFSM>()){
                        if(!fsm.isActiveAndEnabled||fsm.FsmName!="Bench Control"||fsm.ActiveStateName!="Save Game")continue;
                        if(g.GetSceneNameString()!=b.place.id)return;
                        if(p.scenesEncounteredBench==null)p.scenesEncounteredBench=new List<string>();
                        g.AddToBenchList();
                        routesDirty=true;
                        return;
                    }
                }
                return;
            }
        }catch(Exception e){
            // A listener must never interrupt the game's own save chain.
            Debug.LogWarning("[Lantern] Could not record bench: "+e.Message);
        }
    }
}
}
