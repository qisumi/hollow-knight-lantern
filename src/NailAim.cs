using System;
using System.Collections.Generic;
using System.Reflection;
using GlobalEnums;
using InControl;
using UnityEngine;

namespace Wayfinder {
public sealed partial class Survey {
    NailAim nailAim;
    bool aimFault;
    void SyncAim(){
        if(!aimEnabled)aimFault=false;
        if(!aimEnabled||aimFault||!gm||!gm.hero_ctrl||!InControl.InputManager.IsSetup){
            StopAim();
            return;
        }
        if(nailAim!=null&&nailAim.Hero==gm.hero_ctrl)return;
        StopAim();
        try{
            nailAim=new NailAim(gm.hero_ctrl);
            InControl.InputManager.OnUpdate+=AimOnInput;
        }catch(Exception e){AimError(e);}
    }
    void StopAim(){
        if(nailAim==null)return;
        InControl.InputManager.OnUpdate-=AimOnInput;
        EndAimFrame();
        nailAim=null;
    }
    void AimOnInput(ulong tick,float dt){
        try{
            if(aimEnabled&&!aimFault&&!book&&gm&&gm.hero_ctrl==nailAim.Hero)
                nailAim.OnInput(gm);
        }catch(Exception e){AimError(e);}
    }
    void EndAimFrame(){
        try{nailAim?.Restore();}
        catch(Exception e){AimError(e);}
    }
    void AimError(Exception e){
        if(!aimFault)Debug.LogWarning("[Lantern] Nail aim suspended: "+e);
        aimFault=true;
    }
}

// 1.5.12620 updates InControl actions before HeroController.LookForInput.
// Let LookForQueueInput / DoAttack start the actual swing, once, on the
// original schedule. Never call Attack, synthesize a button, or deal damage.
internal sealed class NailAim {
    internal readonly HeroController Hero;
    readonly Func<bool> canAttack;
    const BindingFlags Private=BindingFlags.NonPublic|BindingFlags.Instance;
    static readonly FieldInfo queued=typeof(HeroController).GetField("attackQueuing",Private),
        elapsed=typeof(HeroController).GetField("attackQueueSteps",Private),
        limit=typeof(HeroController).GetField("ATTACK_QUEUE_STEPS",Private),
        cooldown=typeof(HeroController).GetField("attack_cooldown",Private),
        swingTime=typeof(HeroController).GetField("attack_time",Private),
        duration=typeof(HeroController).GetField("attackDuration",Private),
        vector=typeof(TwoAxisInputControl).GetField("thisValue",Private);
    readonly List<Collider2D> nearby=new List<Collider2D>(24);
    readonly RaycastHit2D[] wall=new RaycastHit2D[1];
    readonly ContactFilter2D enemies,terrain;
    bool buffering,turned,returnRight;
    TwoAxisInputControl adjusted;
    Vector2 original;
    float vertical;
    ulong changedAt;

    internal NailAim(HeroController h){
        Hero=h;
        var method=typeof(HeroController).GetMethod("CanAttack",Private);
        if(method==null||vector?.FieldType!=typeof(Vector2)||queued==null||elapsed==null||limit==null)
            throw new MissingMemberException("HeroController / InControl");
        canAttack=(Func<bool>)Delegate.CreateDelegate(typeof(Func<bool>),h,method);
        enemies=Filter(PhysLayers.ENEMIES,true);
        terrain=Filter(PhysLayers.TERRAIN,false);
    }
    static ContactFilter2D Filter(PhysLayers layer,bool triggers){
        var f=new ContactFilter2D { useTriggers=triggers };
        f.SetLayerMask(1<<(int)layer);
        return f;
    }

    internal void OnInput(GameManager g){
        if(adjusted!=null)RestoreAxis();
        var handler=g.inputHandler;
        var a=handler?handler.inputActions:null;
        if(a==null||!a.Enabled||!a.attack.IsPressed){buffering=false;return;}
        bool first=a.attack.WasPressed;
        if(!first&&!buffering)return;
        buffering=false;
        var h=Hero;
        var c=h.cState;
        if(!h.isActiveAndEnabled||!h.acceptingInput||!handler.acceptingInput||g.isPaused||
            g.gameState!=GameState.PLAYING||g.IsInSceneTransition||!g.HasFinishedEnteringScene||
            g.RespawningHero||Time.timeScale<=0||c==null||c.dead||c.hazardDeath||c.hazardRespawning||
            c.transitioning||c.recoiling||c.recoilFrozen||c.casting||c.spellQuake||c.focusing||
            c.superDashing||c.backDashing||c.wallSliding||c.wallJumping||h.wallLocked||
            (!c.onGround&&(c.touchingWall||h.touchingWallL||h.touchingWallR))||h.controlReqlinquished)return;
        var move=a.moveVector.Vector;
        if(AimChoice.Manual(move.y,a.up.IsPressed,a.down.IsPressed)||a.dash.WasPressed||
            a.cast.WasPressed||a.quickCast.WasPressed||a.dreamNail.WasPressed||a.superDash.WasPressed)return;
        // Only follow a held button while the original input buffer is live.
        if(!first&&(!(bool)queued.GetValue(h)||(int)elapsed.GetValue(h)>(int)limit.GetValue(h)))return;
        if(!canAttack()&&!FinishingSwing(h)){buffering=true;return;}

        var side=Nearest(h);
        if(side==NailSide.None)return;
        if(side==NailSide.Left||side==NailSide.Right){
            bool right=side==NailSide.Right;
            // A direction pressed on the attack frame may not yet have
            // reached FixedUpdate. Keep this movement intent for neutral dash.
            returnRight=Math.Abs(move.x)>.3f?move.x>0:c.facingRight;
            turned=returnRight!=right;
            if(c.facingRight!=right)Face(right);
            return;
        }
        // LookForInput reads only moveVector.Vector. Keep x, the individual
        // bindings, thresholds, button history and all actual devices intact.
        adjusted=a.moveVector;
        // Axis ticks only advance when the vector changes. A held direction
        // may be many input ticks older than this particular attack.
        changedAt=adjusted.UpdateTick;
        original=move;
        vertical=side==NailSide.Up?1f:-1f;
        vector.SetValue(adjusted,new Vector2(move.x,vertical));
    }

    // With Quick Slash the cooldown ends *before* the swing does. The hero
    // consumes the buffered press in the same Update that clears attacking,
    // between reading the axes and decrementing the cooldown. Aim on that
    // last frame but leave both the timers and the actual queue untouched.
    static bool FinishingSwing(HeroController h){
        return h.cState.attacking&&!h.cState.dashing&&h.hero_state!=ActorStates.no_input&&
            h.hero_state!=ActorStates.hard_landing&&h.hero_state!=ActorStates.dash_landing&&
            cooldown!=null&&swingTime!=null&&duration!=null&&(float)cooldown.GetValue(h)<=0&&
            (float)swingTime.GetValue(h)+Time.deltaTime>=(float)duration.GetValue(h);
    }
    void Face(bool right){
        if(right)Hero.FaceRight();else Hero.FaceLeft();
    }
    void RestoreAxis(){
        var axis=adjusted;
        adjusted=null;
        var now=axis.Vector;
        if(axis.UpdateTick!=changedAt||now.x!=original.x||now.y!=vertical)return;
        vector.SetValue(axis,original);
        if(Hero&&Hero.vertical_input==vertical)Hero.vertical_input=0;
    }
    internal void Restore(){
        if(adjusted!=null)RestoreAxis();
        if(!turned)return;
        var h=Hero;
        var c=h?h.cState:null;
        if(c==null||!h.isActiveAndEnabled||h.controlReqlinquished||c.dead||c.hazardDeath||
            c.transitioning||c.wallSliding||c.wallJumping||c.recoiling||c.casting||c.superDashing||
            c.facingRight==returnRight||c.upAttacking||c.downAttacking||
            (h.move_input!=0&&(h.move_input>0)==c.facingRight)){
            turned=false;
            return;
        }
        // Native movement turns the hero after recovery. At rest, return
        // only when the swing is over, before physics resolves a neutral dash.
        if(c.attacking)return;
        turned=false;
        if(!c.dashing||h.move_input==0)Face(returnRight);
    }

    NailSide Nearest(HeroController h){
        // The hero's pivot is above the middle of the forward slash.
        Vector2 origin=(Vector2)h.transform.position+Vector2.down*.4f;
        var choice=new AimChoice(!h.cState.onGround&&h.hero_state==ActorStates.airborne,h.cState.facingRight);
        Physics2D.OverlapCircle(origin,AimChoice.Radius,enemies,nearby);
        foreach(var col in nearby){
            if(!col||!col.isActiveAndEnabled)continue;
            var hp=col.GetComponentInParent<HealthManager>();
            if(!hp||!hp.isActiveAndEnabled||hp.isDead||hp.hp<=0)continue;
            var point=col.ClosestPoint(origin);
            var delta=point-origin;
            float d=delta.sqrMagnitude;
            if(d<.0001f)delta=(Vector2)col.bounds.center-origin;
            var side=choice.Direction(delta.x,delta.y);
            if(!choice.Closer(d,side)||hp.IsBlockingByDirection((int)side,AttackTypes.Nail))continue;
            if(d>.0001f&&Physics2D.Linecast(origin,point,terrain,wall)>0)continue;
            choice.Accept(d,side);
        }
        nearby.Clear();
        return choice.Side;
    }
}
}
