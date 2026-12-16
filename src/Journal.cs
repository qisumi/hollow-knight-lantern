using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using GlobalEnums;

namespace Wayfinder {
public sealed class JournalEntry:MonoBehaviour,ISubmitHandler,IPointerClickHandler {
    internal Survey owner;
    public void OnSubmit(BaseEventData ev){
        if(owner&&owner.isActiveAndEnabled&&GetComponent<MenuButton>().IsInteractable())owner.OpenBook(true,ev is PointerEventData);
    }
    public void OnPointerClick(PointerEventData ev){
        if(ev.button==PointerEventData.InputButton.Left)OnSubmit(ev);
    }
}
public sealed partial class Survey {
    // The game owns the pause, its transition, and the eventual resume.
    bool quick,closing,restoreActions,restoreMouse,restoreNavigation,restoreInput;
    int neutralFrames;
    float closeTime,hidePauseUntil;
    InputHandler heldInput;
    EventSystem heldSystem;
    GameObject priorFocus;
    bool InOptions => gm.ui.menuState==MainMenuState.OPTIONS_MENU;
    bool Ready(){
        var ui=gm.ui;var h=gm.inputHandler;
        if(!ui||!h||!h.acceptingInput||!h.pauseAllowed||!ui.inputModule||!EventSystem.current
            ||h.inputActions==null||ui.IsFadingMenu||ui.IsAnimatingMenus||gm.IsInSceneTransition)return false;
        if(gm.isPaused)return gm.gameState==GameState.PAUSED&&ui.uiState==UIState.PAUSED
            &&(InOptions||ui.menuState==MainMenuState.PAUSE_MENU);
        return gm.gameState==GameState.PLAYING&&ui.uiState==UIState.PLAYING&&!gm.playerData.disablePause
            &&!gm.TimeSlowed&&Time.timeScale>.99f;
    }
    internal void OpenBook(bool fromEntry=false,bool pointer=false){
        try{
            if(book||!active&&!arenaOnly||!script||!Ready()||departing!=null||landing!=null)return;
            var battle=BattleActive?ArenaNote(battleScene):null;
            if(!active&&battle==null)return;
            var h=gm.inputHandler;
            heldSystem=EventSystem.current;
            restoreActions=h.inputActions.Enabled;
            restoreNavigation=heldSystem.sendNavigationEvents;
            restoreInput=h.acceptingInput;
            restoreMouse=gm.ui.inputModule.allowMouseInput;
            quick=!gm.isPaused;
            priorFocus=quick?null:heldSystem.currentSelectedGameObject;
            if(quick){
                gm.StartCoroutine(gm.PauseGameToggle());
                if(!gm.isPaused)return;
            }
            if(fromEntry)padHints=present&&!pointer&&Keyboard.current?.anyKey.isPressed!=true;
            heldInput=h;
            battlePage=battle;
            browsing=null;
            book=true;closing=wide=overview=reading=travelling=false;confirmSeat=null;noticeUntil=0;
            Disarm();
            h.inputActions.ClearInputState();
            BlockInput();
        }catch(Exception e){Fault(e);}
    }
    void BlockInput(){
        if(!heldInput)return;
        heldInput.inputActions.Enabled=false;
        heldInput.acceptingInput=false;
        if(heldSystem)heldSystem.sendNavigationEvents=false;
        if(gm&&gm.ui&&gm.ui.inputModule)gm.ui.inputModule.allowMouseInput=false;
    }
    void CloseBook(){
        if(closing)return;
        if(gm.ui.uiAudioPlayer)gm.ui.uiAudioPlayer.PlayCancel();
        closing=true;closeTime=Time.unscaledTime;neutralFrames=0;
    }
    void WaitForRelease(PadState s){
        var k=Keyboard.current;
        bool held=k!=null&&(k.escapeKey.isPressed||k.gKey.isPressed||k.enterKey.isPressed||k.spaceKey.isPressed);
        neutralFrames=held||!s.released?0:neutralFrames+1;
        // Let the underlying pause menu finish its fade and discard the closing button.
        float elapsed=Time.unscaledTime-closeTime;
        if(quick&&(gm.ui.IsAnimatingMenus||gm.ui.IsFadingMenu||!heldInput.pauseAllowed
            ||gm.ui.menuState!=MainMenuState.PAUSE_MENU)){
            if(elapsed>(departing!=null?3.25f:2f))ReleaseBook(false);
            return;
        }
        if(neutralFrames>=2||elapsed>1.25f)ReleaseBook(quick&&neutralFrames>=2);
    }
    void ReleaseBook(bool resume){
        if(!book)return;
        if(!resume)CancelTrip();
        book=closing=quick=reading=travelling=false;battlePage=null;browsing=null;Disarm();
        var h=heldInput;heldInput=null;
        if(h){
            h.inputActions.ClearInputState();
            h.inputActions.Enabled=restoreActions;
            h.acceptingInput=restoreInput;
        }
        if(heldSystem)heldSystem.sendNavigationEvents=restoreNavigation;
        if(gm&&gm.ui&&gm.ui.inputModule)gm.ui.inputModule.allowMouseInput=restoreMouse;
        if(gm&&gm.isPaused&&gm.ui&&gm.gameState==GameState.PAUSED&&!gm.IsInSceneTransition){
            if(resume&&gm.ui.menuState==MainMenuState.PAUSE_MENU){
                gm.StartCoroutine(gm.PauseGameToggle());
                // Hide only the underlying pause sheet during the native fade back to play.
                if(!gm.isPaused)hidePauseUntil=Time.unscaledTime+.72f;
            }else if(priorFocus&&priorFocus.activeInHierarchy&&heldSystem){
                heldSystem.SetSelectedGameObject(priorFocus);
            }
        }
        priorFocus=null;
    }
    void OnDisable(){
        StopAim();StopReach();tempo?.Restore();tempo=null;pogo=null;
        WatchDeath(null);ObserveSaves(null);ReleaseBook(false);RemoveRow();
    }
    void LateUpdate(){
        EndAimFrame();
        AssistJump();
        try{
            if(book)BlockInput();
            if(hidePauseUntil>0){
                if(!gm||gm.isPaused||!gm.ui||Time.unscaledTime>=hidePauseUntil)hidePauseUntil=0;
                else if(gm.ui.pauseMenuScreen){
                    var sheet=gm.ui.pauseMenuScreen.screenCanvasGroup;
                    if(sheet)sheet.alpha=0;
                }
            }
            bool show=(active||arenaOnly)&&gm&&gm.ui&&gm.isPaused&&InOptions;
            if(show&&!entryFailed)OptionsRow();
            else if(row&&row.activeSelf&&(!gm||!gm.ui||!gm.isPaused||!gm.ui.optionsMenuScreen.gameObject.activeInHierarchy))RemoveRow();
        }catch(Exception e){
            entryFailed=true;RemoveRow();
            Debug.LogWarning("[Lantern] Options: "+e);
        }
    }

    // Reuse the live menu's typography, focus animation and sound. Keep the game's
    // keyboard settings handlers and localization events off the new selectable.
    GameObject row;
    MenuButton entry;
    Selectable before,after;
    bool entryFailed;
    void OptionsRow(){
        var screen=gm.ui.optionsMenuScreen;
        if(!screen||!screen.gameObject.activeInHierarchy)return;
        if(!row){
            var content=screen.transform.Find("Content");
            var source=content?.Find("KeyboardOptions/KeyboardOptionsButton")?.GetComponent<MenuButton>();
            var back=screen.transform.Find("Controls/ApplyButton")?.GetComponent<MenuButton>();
            if(!source||!back)return;
            after=back;
            row=new GameObject("LanternRow",typeof(RectTransform));
            row.SetActive(false);
            row.transform.SetParent(content,false);
            var rect=(RectTransform)row.transform;
            rect.sizeDelta=((RectTransform)source.transform.parent).sizeDelta;
            entry=Instantiate(source,row.transform,false);
            entry.name="LanternButton";
            entry.GetComponent<EventTrigger>()?.triggers.Clear();
            foreach(var loc in entry.GetComponentsInChildren<AutoLocalizeTextUI>(true))loc.enabled=false;
            var label=entry.GetComponentInChildren<UnityEngine.UI.Text>(true);
            if(script&&(!label.font||!label.font.HasCharacter('寻')))label.font=script;
            label.text="寻路手札";
            entry.buttonType=MenuButton.MenuButtonType.Activate;
            entry.gameObject.AddComponent<JournalEntry>().owner=this;
            row.SetActive(true);
            label.GetComponent<FixVerticalAlign>()?.AlignText();
        }
        if(!row.activeSelf)row.SetActive(true);
        var nav=after.navigation;
        if(nav.selectOnUp!=entry&&nav.selectOnUp)before=nav.selectOnUp;
        if(!before)return;
        var prev=before.navigation;var here=entry.navigation;
        if(prev.selectOnDown==entry&&nav.selectOnUp==entry&&here.selectOnUp==before&&here.selectOnDown==after)return;
        prev.selectOnDown=entry;before.navigation=prev;
        nav.selectOnUp=entry;after.navigation=nav;
        here.mode=Navigation.Mode.Explicit;here.selectOnUp=before;here.selectOnDown=after;entry.navigation=here;
    }
    void RemoveRow(){
        if(!row)return;
        if(before&&before.navigation.selectOnDown==entry){var n=before.navigation;n.selectOnDown=after;before.navigation=n;}
        if(after&&after.navigation.selectOnUp==entry){var n=after.navigation;n.selectOnUp=before;after.navigation=n;}
        row.SetActive(false);
    }
}
}
