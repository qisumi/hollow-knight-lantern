using System;
using System.Reflection;
using UnityEngine;
using GlobalEnums;

namespace Wayfinder {
public sealed partial class Survey {
    PogoAssist pogo;
    bool pogoFault;
    void AssistJump(){
        if(!pogoEnabled){pogo=null;pogoFault=false;return;}
        if(pogoFault||!gm||!gm.hero_ctrl||book||gm.gameState!=GameState.PLAYING||
            gm.isPaused||gm.IsInSceneTransition||!gm.HasFinishedEnteringScene||
            gm.RespawningHero||Time.timeScale<=0||!gm.inputHandler||!gm.inputHandler.acceptingInput)return;
        try{
            var input=gm.inputHandler.inputActions;
            if(input==null||!input.Enabled||!input.jump.IsPressed||input.jump.WasPressed||
                input.attack.IsPressed||input.attack.WasReleased||input.up.IsPressed||input.moveVector.Vector.y>.5f||
                input.dash.WasPressed||input.cast.IsPressed||input.quickCast.IsPressed||
                input.superDash.IsPressed||input.dreamNail.IsPressed)return;
            var h=gm.hero_ctrl;
            if(pogo==null||pogo.Hero!=h)pogo=new PogoAssist(h);
            pogo.TrySwing();
        }catch(Exception ex){
            pogoFault=true;
            Debug.LogWarning("[Lantern] Pogo assist suspended: "+ex);
        }
    }
}

// Run after player input. Use the game's own attack gate and full attack
// sequence. Only an actual hit can produce the bounce and refresh aerial moves.
internal sealed class PogoAssist {
    internal readonly HeroController Hero;
    readonly Rigidbody2D body;
    readonly Func<bool> canAttack;
    readonly Action doAttack;
    readonly ContactFilter2D surfaces,terrain;
    readonly RaycastHit2D[] hits=new RaycastHit2D[16],blocker=new RaycastHit2D[1];
    internal PogoAssist(HeroController h){
        Hero=h;
        body=h.GetComponent<Rigidbody2D>();
        const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
        canAttack=(Func<bool>)Delegate.CreateDelegate(typeof(Func<bool>),h,typeof(HeroController).GetMethod("CanAttack",flags));
        doAttack=(Action)Delegate.CreateDelegate(typeof(Action),h,typeof(HeroController).GetMethod("DoAttack",flags));
        surfaces=new ContactFilter2D{useTriggers=true};
        surfaces.SetLayerMask((1<<(int)PhysLayers.HERO_ATTACK)|(1<<(int)PhysLayers.INTERACTIVE_OBJECT)|
            (1<<(int)PhysLayers.ENEMIES));
        terrain=new ContactFilter2D{useTriggers=false};
        terrain.SetLayerMask(1<<(int)PhysLayers.TERRAIN);
    }
    static bool Spring(Collider2D surface){
        if(!surface||!surface.isActiveAndEnabled)return false;
        if(surface.TryGetComponent<NonBouncer>(out var stop)&&stop.active)return false;
        if(surface.TryGetComponent<BounceShroom>(out var mushroom))return mushroom.active;
        // Two platforming creatures. A wounded Wingmould switches off its
        // collider until it recovers. Never extend that window or hit other mobs.
        if(surface.gameObject.layer==(int)PhysLayers.ENEMIES){
            if(surface.TryGetComponent<BigBouncer>(out _))return true;
            if(!surface.gameObject.scene.name.StartsWith("White_Palace_",StringComparison.Ordinal)||
                !surface.name.StartsWith("White Palace Fly",StringComparison.Ordinal))return false;
            return surface.TryGetComponent<HealthManager>(out var hp)&&hp.isActiveAndEnabled&&!hp.isDead&&hp.hp>0;
        }
        // The live 1.5.12620 spike and saw colliders use DamageHero type 2
        // plus TinkEffect. Ignore acid, thorns, breakables and ordinary foes.
        return surface.gameObject.layer==(int)PhysLayers.HERO_ATTACK&&
            surface.TryGetComponent<DamageHero>(out var hazard)&&hazard.isActiveAndEnabled&&
            hazard.hazardType==2&&surface.TryGetComponent<TinkEffect>(out _);
    }
    bool WithinReach(Vector2 at,Vector2 speed){
        // NailSlash enables its collider on the second physics tick. Look a
        // short way ahead along the fall, without changing position or speed.
        float lead=Time.fixedDeltaTime*2;
        var start=at+new Vector2(speed.x*lead,-.65f);
        float depth=2.5f-speed.y*lead;
        int n=Physics2D.BoxCast(start,new Vector2(1.16f,.1f),0,Vector2.down,surfaces,hits,depth);
        for(int i=0;i<n;i++){
            var hit=hits[i];
            if(hit.distance<=0||hit.normal.y<.25f||!Spring(hit.collider))continue;
            if(Physics2D.Linecast(at,hit.point,terrain,blocker)==0)return true;
        }
        return false;
    }
    internal void TrySwing(){
        var h=Hero;
        var c=h.cState;
        if(!body||!h.isActiveAndEnabled||!h.acceptingInput||h.controlReqlinquished||
            h.hero_state!=ActorStates.airborne||c==null||c.onGround||c.dead||c.hazardDeath||
            c.hazardRespawning||c.transitioning||c.bouncing||c.shroomBouncing||c.recoiling||
            c.recoilFrozen||c.casting||c.spellQuake||c.focusing||c.nailCharging||c.swimming||
            c.superDashing||c.backDashing||c.wallSliding||c.wallJumping||h.wallLocked||
            c.touchingWall||h.touchingWallL||h.touchingWallR||!h.downSlash)return;
        var speed=body.linearVelocity;
        if(speed.y>=0||!canAttack()||!WithinReach(body.position,speed))return;
        var before=h.vertical_input;
        try{h.vertical_input=-1;doAttack();}
        finally{h.vertical_input=before;}
    }
}
}
