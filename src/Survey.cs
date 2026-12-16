using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using SM=UnityEngine.SceneManagement.SceneManager;
namespace Wayfinder {
public static class Loader {
    static bool started;
    [RuntimeInitializeOnLoadMethod]
    public static void Load(){
        if(started||Application.version!="1.5.12620")return;
        started=true;
        var o=new GameObject("Wayfinder.Lantern");
        UnityEngine.Object.DontDestroyOnLoad(o);
        o.AddComponent<Survey>();
        Debug.Log("[Lantern] Loaded 1.4.1-preview.2 / "+Application.version);
    }
}
public sealed partial class Survey:MonoBehaviour {
    Atlas a;
    GameManager gm;
    Room room;
    bool active,book,wide,failed;
    int mode;
    float due,noticeUntil,entryTime;
    string msg="",last="";
    Vector2 hero;
    readonly List<Func<bool>> liveChecks=new List<Func<bool>>();
    readonly List<string> liveKeys=new List<string>();
    readonly HashSet<string> taken=new HashSet<string>();
    static readonly string[] filters={"未收集","本区遗漏","可尝试","已收集"};
    void Notice(string t){if(book)return;msg=t;noticeUntil=Time.unscaledTime+2.8f;}
    void Fault(Exception ex){if(!failed)Debug.LogException(ex);failed=true;enabled=false;}
    void Start(){
        try{a=new Atlas();LoadTravel();Debug.Log("[Lantern] Rooms "+a.rooms.Count+", entries "+a.goals.Count+", checks "+a.percent.Count);}
        catch(Exception e){Fault(e);}
    }
    void Update(){
        if(failed)return;
        try{Tick();if(!active&&!arenaOnly&&wasReading){Disarm();ReleaseBook(false);}wasReading=active||arenaOnly;}catch(Exception e){Fault(e);}
    }
    void Tick(){
        active=arenaOnly=false;
        gm=GameManager.UnsafeInstance;
        SyncReach();
        SyncTempo();
        SyncAim();
        ObserveSaves(gm);
        WatchDeath(gm?gm.hero_ctrl:null);
        if(gm==null)return;
        string id=SM.GetActiveScene().name;
        TickEncounter(id);
        TickRematch(id);
        TickTravel(id);
        TickSwarm(id);
        if(id=="Menu_Title"){last="";a.p=null;return;}
        if(gm.IsInSceneTransition||gm.playerData==null||gm.hero_ctrl==null||!gm.HasFinishedEnteringScene)return;
        if(!a.rooms.TryGetValue(id,out var here)){
            if(arena!=null&&BattleActive&&script){
                arenaOnly=true;
                ReadControls();
            }
            return;
        }
        hero=gm.hero_ctrl.transform.position;
        active=true;
        if(id!=last||a.p!=gm.playerData||roomHandle!=SM.GetActiveScene().handle){
            roomHandle=SM.GetActiveScene().handle;
            last=id;room=here;entryTime=Time.unscaledTime;
            liveChecks.Clear();liveKeys.Clear();taken.Clear();
            RefreshRoom(); BindLive();Scan();
            if(fog==null)CreateArt();
            if(!script)PickFont();
            Disarm();
        }
        if(Time.unscaledTime>=due){
            if(Time.unscaledTime-entryTime>1.5f&&!redrawn){RefreshRoom();redrawn=true;}
            Scan();
        }
        ReadControls();
        if(book&&!closing){UpdateSeats();WarmPlates();}
    }
    int roomHandle;
    bool told,redrawn;
    void Home(){a.StopFollowing();a.tab=a.filter=0;a.avoid.Clear();Scan();a.Select(0,true);Notice("就近寻路");}
    void Category(int by){a.tab=(a.tab+by+a.tabs.Count)%a.tabs.Count;a.Select(0,true);Notice(a.Tab+"    "+a.got[a.Tab]+" / "+a.totals[a.Tab]);}
    void Cycle(int by){a.Select(by);if(!book&&mode>0&&a.target!=null)Notice(a.target.title);}
    void Detour(){
        if(a.avoid.Count>0){a.avoid.Clear();Notice("恢复原有通路");}
        else if(a.Next!=null){
            a.avoid.Add(a.Next);Notice(padHints?"已避开此出口":"已避开此出口   ·   B 恢复");
        }else return;
        a.pinned=true;Scan();
    }
    void Scan(){
        due=Time.unscaledTime+.65f;
        var old=a.target;
        a.Scan(gm.playerData,gm.sceneData,room,CurrentGate(),ReadLive);
        if(!Shopping)browsing=null;
        routesDirty=true;
        if(old!=null&&old.done&&old!=a.target&&a.filter!=3)Notice("已收集   ·   "+old.title);
    }
    void BindLive(){
        redrawn=false;
        foreach(var obj in UnityEngine.Object.FindObjectsByType<PersistentBoolItem>(FindObjectsSortMode.None)){
            if(obj.gameObject.scene.name!=last||obj.persistentBoolData==null)continue;
            var d=obj.persistentBoolData;
            string key=(String.IsNullOrEmpty(d.sceneName)?last:d.sceneName)+":"+(String.IsNullOrEmpty(d.id)?obj.name:d.id);
            if(obj.name=="Dream Plant"){
                var plant=obj.GetComponent<DreamPlant>();
                var field=typeof(DreamPlant).GetField("completed",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
                if(plant&&field!=null){liveKeys.Add(key);liveChecks.Add(()=>plant&&(bool)field.GetValue(plant));}
                continue;
            }
            foreach(var f in obj.GetComponents<PlayMakerFSM>()){
                if(!f.enabled||f.FsmVariables==null)continue;
                var v=f.FsmVariables.FindFsmBool("Activated");
                if(v==null)continue;
                liveKeys.Add(key);liveChecks.Add(()=>v.Value);
                break;
            }
        }
        foreach(var obj in UnityEngine.Object.FindObjectsByType<GeoRock>(FindObjectsSortMode.None)){
            if(obj.gameObject.scene.name!=last||obj.geoRockData==null)continue;
            var d=obj.geoRockData;
            foreach(var f in obj.GetComponents<PlayMakerFSM>()){
                if(!f.enabled||f.FsmVariables==null)continue;
                var v=f.FsmVariables.FindFsmInt("Hits");if(v==null||v.Value<=0)continue;
                liveKeys.Add("#"+last+":"+(String.IsNullOrEmpty(d.id)?obj.name:d.id));liveChecks.Add(()=>v.Value==0);
                break;
            }
        }
    }
    void ReadLive(HashSet<string> flags,HashSet<string> rocks){
        for(int i=0;i<liveKeys.Count;i++)if(liveChecks[i]())taken.Add(liveKeys[i]);
        foreach(var k in taken)if(k.StartsWith("#"))rocks.Add(k.Substring(1));else flags.Add(k);
    }
    void OnGUI(){
        if(failed||(!active&&!EncounterVisible&&!book)||!script||!gm||Event.current.type!=EventType.Repaint)return;
        var mat=GUI.matrix;var color=GUI.color;var depth=GUI.depth;
        try{
            GUI.depth=-490;
            GUI.color=Color.white;
            var scale=Math.Min(Screen.width/1500f,Screen.height/900f);
            if(scale<=0)return;
            width=Screen.width/scale;height=Screen.height/scale;
            GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
            if(book)DrawBook();
            else if(!gm.isPaused&&Time.unscaledTime>=hidePauseUntil-.48f){
                if(EncounterVisible&&barEnabled){ DrawEncounter(); return; }
                if(!active)return;
                if(rematch!=null&&rematch.arrived){Toast();return;}
                if(mode==2){if(Time.unscaledTime<noticeUntil)Toast();return;}
                if(a.target!=null&&!a.target.done&&a.target.Clear)WorldSign();
                if(mode==0)DrawHUD();
                if(Time.unscaledTime<noticeUntil)Toast();
            }
        }catch(Exception ex){Fault(ex);}
        finally{GUI.matrix=mat;GUI.color=color;GUI.depth=depth;}
    }
}
}
