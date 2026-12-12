using UnityEngine;
using GlobalEnums;

namespace Wayfinder {
public sealed partial class Survey {
    // A one-shot trip, scoped to the dying save. Never override the checkpoint,
    // the death coroutine, the shade, or the game's save operation.
    sealed class RematchPlan {
        public PlayerData owner;
        public int slot;
        public string arena,gate,bench,marker;
        public float deadline,settleUntil;
        public bool respawning,arrived;
    }
    RematchPlan rematch;
    const string risePrompt="起身返回首领房间    ·    暂停取消";
    void CancelRematch(){
        if(rematch!=null&&msg==risePrompt)noticeUntil=0;
        rematch=null;
    }

    bool ValidRematchGate(string scene,HeroController knight,out string gate){
        gate=null;
        var point=knight.sceneEntryGate;
        if(!point||point.gameObject.scene.name!=scene)return false;
        // A hazard respawn clears gm.entryGateName. The original physical
        // transition point survives, so use that and verify it against the map.
        gate=point.name;
        foreach(var e in a.edges)
            if(!e.stag&&e.b.id==scene&&e.entry==gate&&gate!="door_dreamReturn")return true;
        return false;
    }

    void TickRematch(string scene){
        var p=gm.playerData;
        if(!retryEnabled||p==null||p.permadeathMode!=0||p.bossRushMode||gm.profileID<0||
           gm.isPaused||book||scene=="Menu_Title"||gm.gameState==GameState.MAIN_MENU||
           gm.gameState==GameState.CUTSCENE){CancelRematch();return;}
        var knight=gm.hero_ctrl;
        var plan=rematch;
        if(plan==null){
            // Dream/Godhome losses and ordinary spike/acid resets don't set
            // cState.dead. A standard, known bench is required for this trip.
            if(!knight||knight.cState==null||!knight.cState.dead||!BattleActive||
               gm.IsInSceneTransition||gm.RespawningHero||!gm.HasFinishedEnteringScene||
               gm.gameState!=GameState.PLAYING||!IsArena(scene)||p.respawnType!=1||
               string.IsNullOrEmpty(p.respawnMarkerName)||string.IsNullOrEmpty(p.respawnScene)||
               p.respawnScene==scene||!a.rooms.ContainsKey(p.respawnScene)||
               !ValidRematchGate(scene,knight,out var gate))return;
            rematch=new RematchPlan {
                owner=p,slot=gm.profileID,arena=scene,gate=gate,
                bench=p.respawnScene,marker=p.respawnMarkerName,
                deadline=Time.realtimeSinceStartup+30f
            };
            Debug.Log("[Lantern] Rematch queued "+scene+"/"+gate);
            return;
        }
        float now=Time.realtimeSinceStartup;
        if(plan.owner!=p||gm.profileID!=plan.slot||plan.bench!=p.respawnScene||
           plan.marker!=p.respawnMarkerName||p.respawnType!=1||now>plan.deadline){
            CancelRematch();return;
        }
        // PlayerDead saves before ReadyForRespawn. Observe that transition
        // first, then wait for the native bench FSM to give control back.
        if(!plan.arrived){
            if(gm.RespawningHero){plan.respawning=true;return;}
            if(!plan.respawning){
                if(scene!=plan.arena||gm.IsInSceneTransition)CancelRematch();
                return;
            }
            if(gm.IsInSceneTransition||!gm.HasFinishedEnteringScene)return;
            if(scene!=plan.bench){CancelRematch();return;}
            plan.arrived=true;plan.settleUntil=now+.45f;plan.deadline=now+15f;
            Notice(risePrompt);noticeUntil=Time.unscaledTime+15f;
        }
        if(scene!=plan.bench||gm.IsInSceneTransition||gm.RespawningHero||!knight||
           knight.cState==null||knight.cState.dead||knight.cState.hazardDeath||
           knight.cState.hazardRespawning||knight.IsEnteringDream){
            CancelRematch();return;
        }
        if(now<plan.settleUntil||p.atBench||!knight.CanInput()||knight.controlReqlinquished||
           knight.cState.transitioning||p.disablePause||!gm.HasFinishedEnteringScene||!Ready())return;
        CancelRematch();
        if(knight.cState.superDashing||knight.cState.spellQuake||knight.IsDreamReturning)return;
        // Clear the one-shot request before the engine can synchronously unload.
        try{
            Debug.Log("[Lantern] Rematch returning "+plan.arena+"/"+plan.gate);
            gm.BeginSceneTransition(new GameManager.SceneLoadInfo {
                SceneName=plan.arena,EntryGateName=plan.gate,HeroLeaveDirection=GatePosition.door,
                WaitForSceneTransitionCameraFade=true
            });
        }catch(System.Exception ex){Debug.LogWarning("[Lantern] Rematch: "+ex.Message);}
    }
}
}
