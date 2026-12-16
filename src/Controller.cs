using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Wayfinder {
public sealed partial class Survey {
    [Flags] enum Press { Map=1, Return=2, Filter=4, Nearest=8, Back=16, Forward=32, Display=64, Bypass=128, Travel=256 }
    struct PadState {
        public bool present,l,r;
        public Press buttons;
        public Vector2 stick;
        public bool released => !l&&!r&&buttons==0;
        public void Push(Vector2 v){if(v.sqrMagnitude>stick.sqrMagnitude)stick=v;}
        public void Add(bool pressed,Press button){if(pressed)buttons|=button;}
    }
    bool padHints,present,armed,lDown,rDown,lUsed,rUsed,needCenter;
    bool ignoreNative,ignoreUnity,wasReading,overview;
    bool northHeld;
    float northAt;
    void SwapMap(){wide=!wide;overview=false;}
    void ZoomChart(){
        wide=true;overview=!overview;
        if(overview)OpenLayer();
    }
    void LeaveGuide(){
        if(reading){reading=false;Disarm();}
        else OpenNotes();
    }
    int direction;
    Press held;
    float lAt,rAt,repeatAt,axisAt;
    const float HoldTime=.55f;
    static readonly string[] displays={"完整指引","仅路标","隐藏指引"};
    static readonly string[] keyboard={"V","Esc","/","R","PgUp / PgDn","H","B"};
    static readonly string[] standard={"A","B","X","Y","LB / RB","LT","RT"};
    static readonly string[] playstation={"×","○","□","△","L1 / R1","L2","R2"};
    static readonly string[] nintendo={"B","A","Y","X","L / R","ZL","ZR"};
    string[] icons=standard;
    void ChooseIcons(string name){
        name=(name??"").ToLowerInvariant();
        icons=name.Contains("dual")||name.Contains("playstation")||name.Contains("ps4")||name.Contains("ps5")?playstation:
              name.Contains("switch")||name.Contains("nintendo")?nintendo:standard;
    }
    PadState ReadPad(){
        var s=new PadState();
        if(!ignoreUnity)try{
            var d=Gamepad.current;
            if(d!=null&&d.added&&d.enabled){
                s.present=true;
                if(!present)ChooseIcons(d.layout+" "+d.displayName);
                s.l=d.leftStickButton.isPressed||d.leftStickButton.wasPressedThisFrame;
                s.r=d.rightStickButton.isPressed||d.rightStickButton.wasPressedThisFrame;
                if(book){
                    s.Push(d.dpad.ReadValue());s.Push(d.leftStick.ReadValue());s.Push(d.rightStick.ReadValue());
                    s.Add(d.buttonSouth.isPressed,Press.Map);
                    s.Add(d.buttonEast.isPressed||d.startButton.isPressed,Press.Return);
                    s.Add(d.buttonWest.isPressed,Press.Filter);s.Add(d.buttonNorth.isPressed,Press.Nearest);
                    s.Add(d.leftShoulder.isPressed,Press.Back);s.Add(d.rightShoulder.isPressed,Press.Forward);
                    s.Add(d.leftTrigger.isPressed,Press.Display);s.Add(d.rightTrigger.isPressed,Press.Bypass);
                }
            }
        }catch(Exception e){ignoreUnity=true;Debug.LogWarning("[Lantern] Gamepad: "+e.Message);}
        // Merge Unity's gamepad with the game's own controller driver before edge detection.
        if(!ignoreNative)try{
            if(InControl.InputManager.IsSetup){
                var n=InControl.InputManager.ActiveDevice;
                if(n!=null&&n.IsAttached&&n.DeviceClass==InControl.InputDeviceClass.Controller){
                    if(!s.present&&!present)ChooseIcons(n.DeviceStyle+" "+n.Name);
                    s.present=true;
                    s.l|=n.LeftStickButton.IsPressed;s.r|=n.RightStickButton.IsPressed;
                    if(book){
                        s.Push(n.DPad.Vector);s.Push(n.LeftStick.Vector);s.Push(n.RightStick.Vector);
                        s.Add(n.Action1.IsPressed,Press.Map);s.Add(n.Action2.IsPressed||n.CommandIsPressed,Press.Return);
                        s.Add(n.Action3.IsPressed,Press.Filter);s.Add(n.Action4.IsPressed,Press.Nearest);
                        s.Add(n.LeftBumper.IsPressed,Press.Back);s.Add(n.RightBumper.IsPressed,Press.Forward);
                        s.Add(n.LeftTrigger.IsPressed,Press.Display);s.Add(n.RightTrigger.IsPressed,Press.Bypass);
                    }
                }
            }
        }catch(Exception e){ignoreNative=true;Debug.LogWarning("[Lantern] InControl: "+e.Message);}
        return s;
    }
    bool Bound(bool left){
        var h=gm.inputHandler;
        return h&&h.mappableControllerActions!=null&&h.GetActionForMappableControllerButton(
            left?InControl.InputControlType.LeftStickButton:InControl.InputControlType.RightStickButton)!=null;
    }
    void Disarm(){
        lDown=rDown=lUsed=rUsed=armed=needCenter=northHeld=false;
        direction=0;held=0;
    }
    void OnApplicationFocus(bool focused){if(!focused){Disarm();CancelTrip();if(book)quick=false;}}
    void ChangeDisplay(){
        mode=(mode+1)%3;
        Notice(mode==0?"展开小地图":mode==1?"只留路标":"指引已隐去");
    }
    void Range(){
        a.filter=(a.filter+1)%4;a.Select(0,true);Notice(filters[a.filter]);
    }
    bool Keys(){
        var k=Keyboard.current;
        if(k==null)return false;
        if(k.gKey.wasPressedThisFrame||(book&&k.escapeKey.wasPressedThisFrame)){
            if(book&&Shopping&&k.escapeKey.wasPressedThisFrame)browsing=null;
            else if(book&&reading&&k.escapeKey.wasPressedThisFrame)LeaveGuide();
            else if(book&&travelling&&k.escapeKey.wasPressedThisFrame)TravelBack();
            else if(book)CloseBook();else OpenBook();
        }
        else if(!book&&gm.isPaused)return false;
        else if(book&&battlePage!=null){
            if(!k.vKey.wasPressedThisFrame&&!k.enterKey.wasPressedThisFrame)return false;
            BattleBack();
        }
        else if(!active)return false;
        else if(book&&Shopping){
            if(k.upArrowKey.wasPressedThisFrame)Browse(-1);
            else if(k.downArrowKey.wasPressedThisFrame)Browse(1);
            else if(k.pageUpKey.wasPressedThisFrame)Browse(-8);
            else if(k.pageDownKey.wasPressedThisFrame)Browse(8);
            else if(k.enterKey.wasPressedThisFrame||k.vKey.wasPressedThisFrame)ShopRoute();
            else if(k.mKey.wasPressedThisFrame)ShopRoute(true);
            else return false;
        }
        else if(book&&reading){
            if(k.fKey.wasPressedThisFrame)LeaveGuide();
            else if(k.rKey.wasPressedThisFrame&&a.Following)AcceptDestination(a.target.note);
            else if(k.enterKey.wasPressedThisFrame||k.vKey.wasPressedThisFrame)AcceptNote();
            else if(k.upArrowKey.wasPressedThisFrame)NoteMove(-1);
            else if(k.downArrowKey.wasPressedThisFrame)NoteMove(1);
            else if(k.leftArrowKey.wasPressedThisFrame)NoteMove(-1,true);
            else if(k.rightArrowKey.wasPressedThisFrame)NoteMove(1,true);
            else if(k.pageUpKey.wasPressedThisFrame)NoteMove(-8);
            else if(k.pageDownKey.wasPressedThisFrame)NoteMove(8);
            else return false;
        }
        else if(book&&k.tKey.wasPressedThisFrame){
            if(travelling)TravelBack();else OpenTravel();
        }
        else if(book&&travelling){
            if(k.enterKey.wasPressedThisFrame||k.vKey.wasPressedThisFrame)TravelAccept();
            else if(k.upArrowKey.wasPressedThisFrame)TravelMove(-1);
            else if(k.downArrowKey.wasPressedThisFrame)TravelMove(1);
            else if(k.leftArrowKey.wasPressedThisFrame||k.rightArrowKey.wasPressedThisFrame)TravelMove(1,true);
            else if(k.pageUpKey.wasPressedThisFrame)TravelMove(-8);
            else if(k.pageDownKey.wasPressedThisFrame)TravelMove(8);
            else return false;
        }
        else if(book&&k.fKey.wasPressedThisFrame)OpenNotes();
        else if(book&&k.mKey.wasPressedThisFrame)ZoomChart();
        else if(book&&overview){
            if(k.leftArrowKey.wasPressedThisFrame)LayerMove(-1,true);
            else if(k.rightArrowKey.wasPressedThisFrame)LayerMove(1,true);
            else if(k.upArrowKey.wasPressedThisFrame)LayerMove(-1);
            else if(k.downArrowKey.wasPressedThisFrame)LayerMove(1);
            else if(k.pageUpKey.wasPressedThisFrame)LayerMove(-8);
            else if(k.pageDownKey.wasPressedThisFrame)LayerMove(8);
            else if(k.enterKey.wasPressedThisFrame)AcceptDestination(SelectedPin);
            else if(k.vKey.wasPressedThisFrame)SwapMap();
            else if(k.hKey.wasPressedThisFrame)ChangeDisplay();
            else return false;
        }
        else if(k.hKey.wasPressedThisFrame)ChangeDisplay();
        else if(k.leftBracketKey.wasPressedThisFrame||(book&&k.leftArrowKey.wasPressedThisFrame))Category(-1);
        else if(k.rightBracketKey.wasPressedThisFrame||(book&&k.rightArrowKey.wasPressedThisFrame))Category(1);
        else if(k.commaKey.wasPressedThisFrame||(book&&k.upArrowKey.wasPressedThisFrame))Cycle(-1);
        else if(k.periodKey.wasPressedThisFrame||(book&&k.downArrowKey.wasPressedThisFrame))Cycle(1);
        else if(k.slashKey.wasPressedThisFrame)Range();
        else if(k.rKey.wasPressedThisFrame)Home();
        else if(k.bKey.wasPressedThisFrame){padHints=false;Detour();}
        else if(book&&k.enterKey.wasPressedThisFrame&&CanBrowse)OpenShop();
        else if(book&&(k.vKey.wasPressedThisFrame||k.enterKey.wasPressedThisFrame))SwapMap();
        else if(book&&k.pageDownKey.wasPressedThisFrame)Cycle(8);
        else if(book&&k.pageUpKey.wasPressedThisFrame)Cycle(-8);
        else return false;
        if(book&&!closing&&!k.gKey.wasPressedThisFrame)TickSound();
        padHints=false;Disarm();return true;
    }
    void TickSound(){
        if(gm.ui.uiAudioPlayer)gm.ui.uiAudioPlayer.PlaySelect();
    }
    void ReadControls(){
        var s=ReadPad();
        if(present!=s.present){
            bool lost=present;
            present=padHints=s.present;
            Disarm();
            if(lost){CancelTrip();if(book){quick=false;}else Notice("手柄已断开    ·    按 G 查看手札");}
            else if(present&&told)Intro();
        }
        if(book){
            if(!gm.isPaused||gm.gameState!=GlobalEnums.GameState.PAUSED){ReleaseBook(false);return;}
            BlockInput();
            if(closing){WaitForRelease(s);return;}
        }else if(!Ready()){Disarm();return;}
        if(!told&&active){Intro();told=true;}
        if(Keys()||!present)return;
        if(!armed){
            // Ignore held buttons on open/reconnect. A drifting stick must not trap the reader.
            armed=s.released;needCenter=s.stick.sqrMagnitude>=.1156f;return;
        }
        float now=Time.unscaledTime;
        if(book){BookControls(s,now);return;}
        if((s.l&&!lDown&&Bound(true))||(s.r&&!rDown&&Bound(false))||(s.l&&s.r)){
            Disarm();return;
        }
        if(s.l&&!lDown){lDown=true;lAt=now;lUsed=false;padHints=true;}
        if(!active){
            if(!s.l&&lDown){lDown=false;OpenBook();}
            return;
        }
        if(s.r&&!rDown){rDown=true;rAt=now;rUsed=false;padHints=true;}
        if(lDown&&s.l&&!lUsed&&now-lAt>=HoldTime&&!gm.isPaused){lUsed=true;ChangeDisplay();}
        if(rDown&&s.r&&!rUsed&&now-rAt>=HoldTime&&!gm.isPaused){rUsed=true;Cycle(-1);}
        if(!s.l&&lDown){lDown=false;if(!lUsed)OpenBook();lUsed=false;}
        if(!s.r&&rDown){rDown=false;if(!rUsed&&!gm.isPaused)Cycle(1);rUsed=false;}
    }
    void BookControls(PadState s,float now){
        if(s.l)s.buttons|=Press.Return;
        if(s.r)s.buttons|=Press.Travel;
        Press tap=s.buttons&~held;held=s.buttons;
        if(battlePage!=null){
            if(tap!=0)padHints=true;
            if((tap&Press.Return)!=0)CloseBook();
            else if((tap&Press.Map)!=0)BattleBack();
            return;
        }
        if(northHeld){
            if((held&Press.Nearest)==0){northHeld=false;OpenNotes();TickSound();return;}
            if(now-northAt>=HoldTime){northHeld=false;Home();TickSound();}
            if(tap==0)return;
            northHeld=false;
        }
        if(tap!=0){
            padHints=true;
            if((tap&Press.Return)!=0){
                if(Shopping&&!s.l)browsing=null;
                else if(reading&&!s.l)LeaveGuide();
                else if(travelling&&!s.l)TravelBack();else CloseBook();
            }
            else if(Shopping){
                if((tap&Press.Map)!=0)ShopRoute();
                else if((tap&Press.Filter)!=0)ShopRoute(true);
                else if((tap&Press.Back)!=0)Browse(-8);
                else if((tap&Press.Forward)!=0)Browse(8);
            }
            else if(reading){
                if((tap&Press.Map)!=0)AcceptNote();
                else if((tap&Press.Nearest)!=0)LeaveGuide();
                else if((tap&Press.Filter)!=0&&a.Following)AcceptDestination(a.target.note);
                else if((tap&Press.Back)!=0)NoteMove(-8);
                else if((tap&Press.Forward)!=0)NoteMove(8);
            }
            else if((tap&Press.Travel)!=0){if(travelling)TravelBack();else OpenTravel();}
            else if(travelling){
                if((tap&Press.Map)!=0)TravelAccept();
                else if((tap&Press.Back)!=0)TravelMove(-8);
                else if((tap&Press.Forward)!=0)TravelMove(8);
            }
            else if(overview){
                if((tap&Press.Map)!=0)AcceptDestination(SelectedPin);
                else if((tap&Press.Filter)!=0)ZoomChart();
                else if((tap&Press.Nearest)!=0)OpenNotes();
                else if((tap&Press.Back)!=0)LayerMove(-8);
                else if((tap&Press.Forward)!=0)LayerMove(8);
                else if((tap&Press.Display)!=0)ChangeDisplay();
            }
            else if((tap&Press.Map)!=0){if(CanBrowse)OpenShop();else SwapMap();}
            else if((tap&Press.Filter)!=0){if(wide)ZoomChart();else Range();}
            else if((tap&Press.Nearest)!=0){northHeld=true;northAt=now;}
            else if((tap&Press.Back)!=0)Cycle(-8);
            else if((tap&Press.Forward)!=0)Cycle(8);
            else if((tap&Press.Display)!=0)ChangeDisplay();
            else if((tap&Press.Bypass)!=0)Detour();
            if(!closing)TickSound();
            direction=0;return;
        }
        Vector2 v=s.stick;
        if(v.sqrMagnitude<.1156f){direction=0;needCenter=false;return;}
        if(needCenter)return;
        float x=Mathf.Abs(v.x),y=Mathf.Abs(v.y);
        int next=x>=.59f&&x>y*1.10f?(v.x>0?1:-1):y>=.59f&&y>x*1.10f?(v.y>0?-2:2):0;
        if(next==0)return;
        if(direction!=0){
            if(next!=direction){needCenter=true;return;}
            if(now<repeatAt)return;
            repeatAt=now+(now-axisAt>1.2f?.095f:.145f);
        }else{direction=next;repeatAt=now+.42f;axisAt=now;}
        padHints=true;
        if(Shopping){if(Math.Abs(next)==1)return;Browse(next/2);}
        else if(reading)NoteMove(Math.Abs(next)==1?next:next/2,Math.Abs(next)==1);
        else if(travelling){
            TravelMove(Math.Abs(next)==1?next:next/2,Math.Abs(next)==1);
            if(Math.Abs(next)==1)needCenter=true;
        }
        else if(overview)LayerMove(Math.Abs(next)==1?next:next/2,Math.Abs(next)==1);
        else if(Math.Abs(next)==1)Category(next);else Cycle(next/2);
        TickSound();
    }
    void Intro(){
        Notice(padHints?"按下左摇杆    ·    暂停并查看手札":"G   暂停并查看手札       H   切换指引");
        noticeUntil+=3;
    }
}
}
