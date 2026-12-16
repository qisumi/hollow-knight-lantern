using System;
using UnityEngine;
using GlobalEnums;

namespace Wayfinder {
public sealed partial class Survey {
    bool travelling,optionsPage;
    int seatIndex,optionIndex;
    Seat confirmSeat,departing,landing;
    PlayerData traveller;
    string travelStart;
    float travelLimit;
    Seat SelectedSeat=>seatIndex>=0&&seatIndex<choices.Count?choices[seatIndex]:null;
    string BlockReason(Seat s){
        if(s==null||!Available(s))return "此处尚无可用的长椅";
        var h=gm.hero_ctrl;var p=gm.playerData;
        if(p==null||!h||p!=a.p||gm.IsInSceneTransition||gm.RespawningHero||!gm.HasFinishedEnteringScene
            ||p.disablePause||h.cState==null||h.IsEnteringDream||h.IsDreamReturning||landing!=null)return "请等待场景稳定";
        if(BattleActive||BossSequenceController.IsInSequence||BossSceneController.IsBossScene)return "战斗结束后才能启程";
        if(p.hasXunFlower&&!p.xunFlowerBroken)return "携带娇嫩的花时无法启程";
        if(p.bossRushMode||p.permadeathMode!=0)return "仅普通冒险存档可以传送";
        if(room.id=="Deepnest_Spider_Town"&&p.spiderCapture&&!p.hegemolDefeated)return "先离开野兽巢穴";
        if(room.id=="Crossroads_ShamanTemple"&&p.fireballLevel>0&&!a.Test("@Crossroads_ShamanTemple:Bone Gate")())return "先完成蜗牛萨满的试炼";
        var c=h.cState;
        if(c.dead||(p.health<1&&p.healthBlue<1)||c.hazardDeath||c.hazardRespawning||c.transitioning||c.superDashing
            ||c.spellQuake||c.recoiling||c.recoilFrozen||c.casting||c.attacking||c.focusing||c.dashing
            ||(!p.atBench&&(!c.onGround||h.controlReqlinquished)))return "请在安全处站稳，或坐在长椅上";
        if(s.place==room&&(p.atBench||Vector2.Distance(s.xy,h.transform.position)<2f))return "你已在这张长椅旁";
        return null;
    }
    int MapSeat(){
        if(!overview||SelectedPin?.chapter!=Note.Bench)return -1;
        for(int i=0;i<choices.Count;i++)if(choices[i].place==SelectedPin.room)return i;
        return -1;
    }
    void OpenTravel(){
        routesDirty=true;UpdateSeats();
        int position=MapSeat();
        if(overview&&SelectedPin?.chapter==Note.Bench&&position<0)return;
        travelling=true;optionsPage=false;seatIndex=Math.Max(0,position);optionIndex=0;confirmSeat=null;
    }
    void TravelBack(){
        if(confirmSeat!=null)confirmSeat=null;
        else travelling=false;
    }
    void TravelMove(int delta,bool horizontal=false){
        if(confirmSeat!=null)return;
        if(horizontal){optionsPage=!optionsPage;return;}
        if(optionsPage)optionIndex=(optionIndex+Math.Sign(delta)+SettingCount)%SettingCount;
        else if(choices.Count>0)seatIndex=(seatIndex+delta%choices.Count+choices.Count)%choices.Count;
    }
    void TravelAccept(){
        if(optionsPage){ToggleSetting();return;}
        var s=SelectedSeat;
        if(BlockReason(s)!=null){confirmSeat=null;return;}
        if(confirmSeat!=s){confirmSeat=s;return;}
        CancelRematch();
        departing=s;traveller=a.p;travelStart=room.id;
        travelLimit=Time.unscaledTime+4;
        confirmSeat=null;
        // Let the game's own options menu unwind behind the opaque book.
        if(InOptions)gm.ui.UILeaveOptionsMenu();
        quick=true;CloseBook();
    }
    void CancelTrip(){
        departing=null;confirmSeat=null;
        if(book&&closing)quick=false;
    }
    void TickTravel(string id){
        if(landing!=null){
            if(gm.playerData!=traveller||id=="Menu_Title"){landing=null;return;}
            if(!gm.IsInSceneTransition&&Time.unscaledTime>travelLimit&&id!=landing.place.id){landing=null;return;}
            if(gm.IsInSceneTransition||gm.RespawningHero||!gm.HasFinishedEnteringScene||id!=landing.place.id)return;
            var reached=landing;landing=null;
            gm.SetCurrentMapZoneAsRespawn();
            // The travel transition uses a normal door fade, while Respawn()
            // only signals a death fade. Complete the door fade explicitly.
            gm.FadeSceneIn();
            Notice("已抵达   ·   "+reached.label);
            Debug.Log("[Lantern] Arrived "+id);
            return;
        }
        if(departing==null)return;
        if(Time.unscaledTime>travelLimit||gm.playerData!=traveller||gm.IsInSceneTransition||travelStart!=id
            ||(book&&!quick)){CancelTrip();return;}
        if(book)return;
        if(gm.isPaused){CancelTrip();return;}
        if(gm.gameState!=GameState.PLAYING||Time.timeScale<.99f||!gm.HasFinishedEnteringScene)return;
        var s=departing;departing=null;
        string blocked=BlockReason(s);
        if(blocked!=null){Notice(blocked);return;}
        BeginTravel(s);
    }
    void BeginTravel(Seat s){
        var p=gm.playerData;
        string savedRoom=p.respawnScene,savedMarker=p.respawnMarkerName;
        int savedKind=p.respawnType;bool savedRight=p.respawnFacingRight;
        try{
            gm.RespawningHero=true;
            p.respawnScene=s.place.id;p.respawnMarkerName=s.marker;p.respawnType=s.kind;p.respawnFacingRight=s.right;
            gm.BeginSceneTransition(new GameManager.SceneLoadInfo {
                SceneName=s.place.id,EntryGateName="",HeroLeaveDirection=GatePosition.door,
                WaitForSceneTransitionCameraFade=true,AlwaysUnloadUnusedAssets=true
            });
        }catch(Exception ex){Debug.LogWarning("[Lantern] Travel: "+ex.Message);}
        if(!gm.IsInSceneTransition){
            gm.RespawningHero=false;
            p.respawnScene=savedRoom;p.respawnMarkerName=savedMarker;p.respawnType=savedKind;p.respawnFacingRight=savedRight;
            Notice("未能启程，仍在原地");return;
        }
        landing=s;travelLimit=Time.unscaledTime+30;
        if(a.target!=null&&!a.target.done){
            a.pinned=true;
            if(a.filter==1&&a.target.room?.area!=s.place.area)a.filter=0;
            if(a.filter==2&&s.steps==Infinity)a.filter=0;
        }
        Debug.Log("[Lantern] Departing "+s.place.id);
    }
}
}
