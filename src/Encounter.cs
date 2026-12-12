using System;
using System.Collections.Generic;
using UnityEngine;

namespace Wayfinder {
public sealed partial class Survey {
    // The base game keeps several encounters in additive *_boss scenes. Match
    // their exact HealthManager roots, never use HP as a proxy for boss identity.
    sealed class ArenaRule {
        public string title,control;
        public string[] actors;
        public bool retry;
    }
    static readonly Dictionary<string,ArenaRule> arenaRules=BuildArenas();
    static Dictionary<string,ArenaRule> BuildArenas(){
        var result=new Dictionary<string,ArenaRule>(StringComparer.Ordinal);
        void Add(string scenes,string title,string actors,string control="Control",bool retry=true){
            foreach(var s in scenes.Split('|')){
                var spec=new ArenaRule{title=title,control=control,actors=actors.Split('|'),
                    retry=retry&&!s.StartsWith("GG_",StringComparison.Ordinal)&&!s.StartsWith("Dream_",StringComparison.Ordinal)};
                result.Add(s,spec);
            }
        }
        Add("Crossroads_04|GG_Gruz_Mother|GG_Gruz_Mother_V","格鲁兹之母","Giant Fly","Big Fly Control");
        Add("Crossroads_09|GG_Brooding_Mawlek|GG_Brooding_Mawlek_V","躁郁的毛里克","Mawlek Body","Mawlek Control");
        Add("Crossroads_10|GG_False_Knight","假骑士","False Knight New","FalseyControl");
        Add("Dream_01_False_Knight|GG_Failed_Champion","失败冠军","False Knight Dream","FalseyControl");
        Add("Fungus1_04|GG_Hornet_1","大黄蜂","Hornet Boss 1");
        Add("Deepnest_East_Hornet|GG_Hornet_2","大黄蜂","Hornet Boss 2");
        Add("Fungus1_20_v02","复仇蝇之王","Giant Buzzer","Big Buzzer");
        Add("GG_Vengefly|GG_Vengefly_V|Room_Colosseum_Bronze","复仇蝇之王","Giant Buzzer Col|Giant Buzzer Col (1)","Big Buzzer",false);
        Add("Fungus1_29|GG_Mega_Moss_Charger","大型苔藓冲锋者","Mega Moss Charger","Mossy Control");
        Add("Fungus2_15|GG_Mantis_Lords","螳螂领主","Mantis Lord|Mantis Lord S1|Mantis Lord S2","Mantis Lord");
        Add("GG_Mantis_Lords_V","战斗姐妹","Mantis Lord|Mantis Lord S1|Mantis Lord S2|Mantis Lord S3","Mantis Lord");
        Add("Fungus3_23|GG_Traitor_Lord","叛徒领主","Mantis Traitor Lord","Mantis");
        Add("Ruins1_23|Ruins1_31b|GG_Mage_Knight|GG_Mage_Knight_V","灵魂战士","Mage Knight","Mage Knight");
        Add("Ruins1_24|GG_Soul_Master","灵魂大师","Mage Lord|Mage Lord Phase2","Mage Lord");
        Add("Dream_02_Mage_Lord|GG_Soul_Tyrant","灵魂暴君","Dream Mage Lord|Dream Mage Lord Phase2","Mage Lord");
        Add("Ruins2_03|GG_Watcher_Knights","守望者骑士","Black Knight 1|Black Knight 2|Black Knight 3|Black Knight 4|Black Knight 5|Black Knight 6","Black Knight");
        Add("Ruins2_11|GG_Collector|GG_Collector_V","收藏家","Jar Collector");
        Add("Mines_18|GG_Crystal_Guardian","水晶守卫","Mega Zombie Beam Miner (1)","Beam Miner");
        Add("Mines_32|GG_Crystal_Guardian_2","暴怒守卫","Zombie Beam Miner Rematch","Beam Miner");
        Add("Deepnest_32|GG_Nosk|GG_Nosk_V","诺斯克","Mimic Spider","Mimic Spider");
        Add("GG_Nosk_Hornet","有翼诺斯克","Hornet Nosk","Hornet Nosk");
        Add("Waterways_05|GG_Dung_Defender","粪虫防御者","Dung Defender","Dung Defender");
        Add("Dream_04_White_Defender|GG_White_Defender","白色防御者","White Defender","Dung Defender");
        Add("Waterways_12|GG_Flukemarm","吸虫之母","Fluke Mother","Fluke Mother");
        Add("Fungus3_archive_02|GG_Uumuu|GG_Uumuu_V","乌姆","Mega Jellyfish|Mega Jellyfish GG","Mega Jellyfish");
        Add("Hive_05|GG_Hive_Knight","蜂巢骑士","Hive Knight");
        Add("Abyss_19|GG_Broken_Vessel","残破容器","Infected Knight","IK Control");
        Add("Dream_03_Infected_Knight|GG_Lost_Kin","失落近亲","Lost Kin","IK Control");
        Add("Cliffs_02|GG_Ghost_Gorb|GG_Ghost_Gorb_V","戈布","Ghost Warrior Slug","Movement");
        Add("RestingGrounds_02|GG_Ghost_Xero|GG_Ghost_Xero_V","泽若","Ghost Warrior Xero","Movement");
        Add("Fungus3_40|GG_Ghost_Marmu|GG_Ghost_Marmu_V","马尔穆","Ghost Warrior Marmu");
        Add("Fungus2_32|GG_Ghost_Hu","胡长老","Ghost Warrior Hu","Movement");
        Add("Deepnest_40|GG_Ghost_Galien","加利安","Ghost Warrior Galien","Movement");
        Add("Fungus1_35|GG_Ghost_No_Eyes|GG_Ghost_No_Eyes_V","无眼","Ghost Warrior No Eyes","Movement");
        Add("Deepnest_East_10|GG_Ghost_Markoth|GG_Ghost_Markoth_V","马科斯","Ghost Warrior Markoth","Movement");
        Add("Grimm_Main_Tent|GG_Grimm","剧团团长格林","Grimm Boss");
        Add("Grimm_Nightmare|GG_Grimm_Nightmare","梦魇之王格林","Nightmare Grimm Boss",retry:false);
        Add("Dream_Mighty_Zote|GG_Grey_Prince_Zote","灰色王子左特","Grey Prince");
        Add("Room_Final_Boss_Core","空洞骑士","Hollow Knight Boss",retry:false);
        Add("Dream_Final_Boss","辐光","Radiance");
        Add("Room_Colosseum_Silver|GG_Oblobbles","奥波路波","Mega Fat Bee|Mega Fat Bee (1)","fat fly bounce",false);
        Add("Room_Colosseum_Gold|GG_God_Tamer","神之驯服者","Lobster|Lancer",retry:false);
        Add("GG_Lurker","苍白潜伏者","Pale Lurker","Lurker Control");
        Add("GG_Nailmasters","骨钉兄弟奥罗 & 马托","Oro|Mato","nailmaster");
        Add("GG_Painter","绘画大师席奥","Sheo Boss","nailmaster_sheo");
        Add("GG_Sly","伟大骨钉贤者斯莱","Sly Boss");
        Add("GG_Hollow_Knight","纯粹容器","HK Prime");
        Add("GG_Radiance","无上辐光","Absolute Radiance");
        return result;
    }
    static bool IsArena(string scene)=>scene!=null&&arenaRules.TryGetValue(scene,out var r)&&r.retry;

    sealed class Combatant {
        public HealthManager body,head;
        public PlayMakerFSM control;
        public string name;
        public bool engaged,exposed;
        public int maxHp,maxHead,previous;
        public float amount=1,echo=1,flash;
        // Positive states only. In particular, a closed gate, inactive child or
        // sleeping boss in a room shared with ordinary enemies isn't enough.
        bool Attacks(string state){
            switch(state){
                case "Idle": return name!="Fluke Mother"&&name!="Pale Lurker";
                case "Fly": case "Charge": case "Start Fall": case "Activate": case "Start Arena":
                case "Wake": case "Wake Sound": case "Wake Pause": case "Refight Wake":
                case "Roar": case "Roar Start": case "Roar End": case "Roar Init": case "Roar Loop":
                case "Intro Roar": case "Intro Roar Antic": case "First Idle": case "Sub Idle":
                case "Choice": case "Move Choice": case "Attack Choice": case "Choose Attack":
                case "Attack Antic": case "Jump Antic": case "Dash Antic": case "Beam Antic":
                case "Rage": case "Emerge": case "Emerge Dust": case "Erupt Out":
                case "Arena 1 Idle": case "Arena 1 Start": case "Intro Attack": case "Casting":
                case "Bow": case "GG Bow": case "Tele Out": case "Arrive Pause": case "Launch":
                case "Warp In": case "Hover": case "Attacking": case "Antic": case "Fire":
                case "Alert": case "Hop Air": case "Swoop In": case "Fly 2": case "Hit Up":
                case "Slash Antic": case "Slash1 Antic": case "Idle Stance": case "Spawning 1":
                    return true;
                default:return false;
            }
        }
        public bool Sample(float dt){
            if(!body||!body.gameObject.activeInHierarchy){engaged=false;return false;}
            int hp=body.hp;
            string state=control&&control.isActiveAndEnabled?control.ActiveStateName:"";
            if(!engaged){
                // Capture scaled health after the encounter's own setup rather
                // than using the prefab value in dreams or ascended fights.
                if(hp>0&&!body.isDead&&body.isActiveAndEnabled){
                    bool hit=hp<previous&&previous>0&&state!="Sleep"&&state!="Dormant"&&state!="Rest";
                    engaged=Attacks(state)||hit;
                    maxHp=hit?previous:hp;
                }
                previous=hp;
                if(!engaged)return false;
            }
            bool open=head&&head.gameObject.activeInHierarchy&&head.hp>0&&
                (hp<=0||state=="Opened"||state=="Opened 2"||state=="Hit"||state=="Hit 2");
            if(!open&&(body.isDead||hp<=0||state=="Defeat"||state=="Death Start"||state=="Death Anim Start")){
                engaged=false;previous=0;return false;
            }
            if(open){hp=head.hp;maxHead=Math.Max(hp,maxHead);}
            else maxHp=Math.Max(hp,maxHp);
            float f=Mathf.Clamp01((float)hp/Math.Max(1,open?maxHead:maxHp));
            if(open!=exposed||f>amount){exposed=open;echo=f;flash=0;}
            else if(f<amount)flash=1;
            else flash=Mathf.Max(0,flash-dt*4.8f);
            amount=f;
            if(flash<.48f)echo=Mathf.MoveTowards(echo,f,dt*1.7f);
            return true;
        }
    }
    readonly List<Combatant> combatants=new List<Combatant>(6),fighting=new List<Combatant>(3);
    ArenaRule arena;
    string battleScene,additiveArena;
    int arenaHandle;
    float nextCheck,healthFade,battleGrace,fightTime;
    bool BattleActive { get; set; }
    bool EncounterVisible=>BattleActive&&healthFade>0&&fighting.Count>0;
    void FindCombatants(){
        var all=UnityEngine.Object.FindObjectsByType<HealthManager>(FindObjectsInactive.Include,FindObjectsSortMode.None);
        foreach(var h in all){
            if(!h)continue;
            string scene=h.gameObject.scene.name;
            if(scene!=battleScene&&scene!=additiveArena)continue;
            string n=h.name;
            if(n.EndsWith("(Clone)",StringComparison.Ordinal))n=n.Substring(0,n.Length-7);
            if(Array.IndexOf(arena.actors,n)<0)continue;
            bool seen=false;
            foreach(var c in combatants)if(c.body==h){seen=true;break;}
            if(seen)continue;
            var b=new Combatant{body=h,name=n,previous=h.hp,maxHp=h.hp};
            var fsm=n.EndsWith(" Phase2",StringComparison.Ordinal)?"Mage Lord 2":arena.control;
            foreach(var f in h.GetComponents<PlayMakerFSM>())if(f.FsmName==fsm){b.control=f;break;}
            if(fsm=="FalseyControl")foreach(var part in h.GetComponentsInChildren<HealthManager>(true)){
                if(part!=h&&part.name=="Head"){b.head=part;b.maxHead=part.hp;break;}
            }
            combatants.Add(b);
        }
    }
    void TickEncounter(string scene){
        int handle=UnityEngine.SceneManagement.SceneManager.GetActiveScene().handle;
        if(battleScene!=scene||arenaHandle!=handle){
            battleScene=scene;arenaHandle=handle;
            arenaRules.TryGetValue(scene,out arena);
            additiveArena=arena==null?null:scene+"_boss";
            nextCheck=healthFade=battleGrace=fightTime=0;BattleActive=false;
            combatants.Clear();fighting.Clear();
        }
        if(arena==null||!gm.hero_ctrl||gm.hero_ctrl.cState==null||gm.playerData==null||gm.IsInSceneTransition||!gm.HasFinishedEnteringScene||gm.isPaused)return;
        // Keep the encounter latch during the normal death animation, when
        // enemies can already be disappearing but a retry may still be valid.
        if(gm.hero_ctrl.cState.dead||(gm.playerData.health<=0&&gm.playerData.healthBlue<=0)){healthFade=0;return;}
        if(Time.unscaledTime>=nextCheck&&fighting.Count==0){
            FindCombatants();
            nextCheck=Time.unscaledTime+(combatants.Count==0?1.1f:3f);
        }
        float dt=Mathf.Min(.1f,Time.deltaTime);
        fighting.Clear();
        foreach(var b in combatants)if(b.Sample(dt))fighting.Add(b);
        if(fighting.Count>0){
            if(!fog)CreateArt();
            if(!script)PickFont();
            if(!lifeFrame)CreateLifeFrame();
            healthFade=Mathf.MoveTowards(healthFade,1,dt*4.5f);
            if(battleGrace==0)fightTime=0;
            fightTime+=dt;battleGrace=2.5f;
        }else{
            healthFade=0;
            battleGrace=Mathf.Max(0,battleGrace-dt);
        }
        BattleActive=battleGrace>0;
    }
    Texture2D lifeFrame,lifeInk;
    // Ivory filaments and a pair of mirrored, tapering shell curls. All
    // measurements use the same virtual canvas as the rest of the journal.
    void CreateLifeFrame(){
        lifeInk=Make(8,36,(x,y)=>Mathf.Clamp01((1-Mathf.Abs(y))*7)*(.85f+.15f*Bell(y*2)));
        lifeFrame=Make(1140,112,(x,y)=>{
            x=Mathf.Abs(x)*285;y*=28;
            float a=0;
            void Stroke(float cy,float r,float tint=1){
                a=Mathf.Max(a,Mathf.Clamp01(r+.48f-Mathf.Abs(y-cy))*tint);
            }
            void Leaf(float left,float span,float y0,float y1,float bow,float weight){
                float u=(x-left)/span;
                if(u<0||u>1)return;
                float k=Mathf.Sin(u*Mathf.PI);
                Stroke(Mathf.Lerp(y0,y1,u)+k*bow,.28f+weight*k*k);
            }
            if(x<=202f){
                float u=x/202f;
                float rim=6.3f+u*u*u*1.9f;
                Stroke(rim,.58f+.32f*u);
                Stroke(-rim,.58f+.32f*u);
                if(x>145)Stroke(rim+3,.48f*(x-145)/57f,.62f);
            }else if(x<209){
                float taper=8.2f*(209-x)/7;
                Stroke(taper,.92f);Stroke(-taper,.92f);
            }
            if(x>180){
                Leaf(183,36,7,20,-3,1.2f);
                Leaf(202,17,8,20,1,1.55f);
                Leaf(187,35,-7,-14,3.7f,1.34f);
                Leaf(202,20,-8,-14,-2.2f,1.2f);
                Leaf(213,36,0,21,2.5f,1.43f);
                Leaf(213,36,0,21,-5.8f,1.16f);
                Leaf(213,46,0,-12,-2,1.14f);
                Leaf(213,46,0,-12,5.7f,.86f);
                Leaf(209,72,0,3,1.1f,.57f);
                if(x<215&&x>207)Stroke(0,5.5f-1.45f*Mathf.Abs(x-211));
                if(x>238&&x<242)Stroke(-11,1.8f-Mathf.Abs(x-240));
                if(x>252&&x<256)Stroke(10,1.7f-Mathf.Abs(x-254));
            }
            return a;
        });
    }
    void DrawEncounter(){
        if(!EncounterVisible||!lifeFrame||book||!gm||gm.isPaused||gm.IsInSceneTransition||!gm.hero_ctrl||gm.hero_ctrl.cState==null||gm.hero_ctrl.cState.dead||gm.gameState!=GlobalEnums.GameState.PLAYING)return;
        float a=healthFade,mid=width*.5f,y=height-47+(1-a)*6;
        Center(fog,mid,y-7,744,128,Fade(deep,.86f*a));
        Center(fog,mid,y-1,628,64,Fade(deep,.82f*a));
        Center(lifeFrame,mid,y+1.4f,572,58,Fade(Color.black,.9f*a));
        Center(lifeFrame,mid,y,570,56,Fade(ivory,.95f*a));
        int n=fighting.Count;
        float stride=406f/n;
        for(int i=0;i<n;i++){
            float x=mid-203+stride*i+3;
            float w=stride-6;
            var b=fighting[i];
            if(i>0)Pin(new Vector2(x-3,y),4,Fade(pearl,a),true);
            Image(lifeInk,new Rect(x,y-4,w,8),Fade(ash,.2f*a));
            if(b.echo>b.amount)Image(lifeInk,new Rect(x,y-4,w*b.echo,8),Fade(new Color(1,.61f,.31f),(.59f+.32f*b.flash)*a));
            Image(lifeInk,new Rect(x,y-4,w*b.amount,8),Fade(b.exposed?pearl:ivory,a));
            Center(spark,x+w*b.amount,y,18+22*b.flash,29+29*b.flash,Fade(ivory,a*(.42f+.54f*b.flash)));
        }
        // Leave space for the game's introductory title before adding a caption.
        float nameAlpha=Mathf.Clamp01((fightTime-10f)*2.5f);
        if(nameAlpha>0)Title(arena.title,mid,y-28,404,21,Fade(ivory,a*nameAlpha));
    }
}
}
