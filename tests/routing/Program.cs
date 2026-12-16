using UnityEngine;
namespace Wayfinder;

public sealed partial class Survey {
    readonly GameManager gm = new();
    readonly Atlas a = new();
    readonly SceneData sd = new();
    Room room;
    int seatIndex;
    bool travelling;
    Seat confirmSeat;
    Seat SelectedSeat => choices.ElementAtOrDefault(seatIndex);
    int optionIndex;
    void CancelRematch() {}
    static void Check(bool test, string label) {
        if(!test) throw new Exception(label);
    }
    void Scan() {
        room = a.rooms["Town"];
        a.Scan(gm.playerData,sd,room,"");
        routesDirty = true;
        UpdateSeats();
    }
    void TestHistory() {
        GameManager.UnsafeInstance = gm;
        ObserveSaves(gm);
        var p = gm.playerData;
        p.scenesVisited.AddRange(a.rooms.Keys);
        Scan();
        Check(choices.Count==0,"visits must not unlock benches");
        p.respawnScene="Town"; p.respawnMarkerName="RestBench"; p.respawnType=1; p.atBench=true;
        Scan();
        Check(choices.Single().place.id=="Town","current checkpoint");
        gm.Save();
        var bench = GameObject.Point.bench;
        bench.ActiveStateName="Save Game";
        gm.RespawningHero=true; gm.Save(); gm.RespawningHero=false;
        gm.IsInSceneTransition=true; gm.Save(); gm.IsInSceneTransition=false;
        p.respawnMarkerName="Wrong"; gm.Save(); Scan();
        Check(choices.Count==0,"wrong marker");
        p.respawnMarkerName="RestBench"; p.respawnType=0; gm.Save(); Scan();
        Check(choices.Count==0 && p.scenesEncounteredBench.Count==0,"wrong type or automatic save");
        p.respawnType=1; gm.Save(); gm.Save();
        Check(p.scenesEncounteredBench.Single()=="Town","one record per bench");
        gm.playerData = new();
        Scan();
        Check(choices.Count==0,"no cross-save history");
        ObserveSaves(null);
        p=gm.playerData;
        p.scenesEncounteredBench.AddRange(seats.Select(s=>s.place.id));
        Scan();
        Check(choices.All(s=>s.place.id!="Hive_01" && s.place.id!="Abyss_18"),"progress gates");
        p.tollBenchAbyss=p.tollBenchCity=p.tollBenchQueensGardens=p.defeatedMantisLords=p.openedBlackEggDoor=true;
        sd.persistentBoolItems.AddRange([new("Hive_01","Hive Bench"),new("Fungus1_31","Toll Gate Machine (1)"),
                                        new("Mines_18","Battle Scene")]);
        Scan();
        travelling=true; confirmSeat=SelectedSeat; a.target=null;
        UpdateSeats();
        Check(Best==null && SelectedSeat==confirmSeat,"no target or lost selection");
        travelling=false;
        Console.WriteLine("PASS bench history, checkpoint, gates and slot isolation");
    }

    // Independent forward BFS over (room, entry). The mod searches backwards from the goal.
    readonly HashSet<(string,string,string)> turns = Atlas.Rows("turns").Select(f=>(f[0],f[1],f[2])).ToHashSet();
    Dictionary<Goal,(int,Edge)> Forward(Room start,string gate,ILookup<Room,Goal> goals) {
        var paths = new Dictionary<Goal,(int,Edge)>();
        var seen = new HashSet<(Room,string)>{(start,gate)};
        var queue = new Queue<(Room,string,int,Edge)>();
        queue.Enqueue((start,gate,0,null));
        while(queue.Count>0) {
            var (r,entry,hops,first)=queue.Dequeue();
            foreach(var g in goals[r])
                if(a.Fits(g,entry)) paths.TryAdd(g,(hops,first));
            foreach(var e in r.exits) {
                if(turns.Contains((r.id,entry,e.exit)) || e.locked || a.avoid.Contains(e)) continue;
                if(seen.Add((e.b,e.entry))) queue.Enqueue((e.b,e.entry,hops+1,first??e));
            }
        }
        return paths;
    }
    int pairs;
    void Compare(string label) {
        var goals=a.goals.Concat(a.percent).Where(g=>g.room!=null).ToList();
        var lookup=goals.ToLookup(g=>g.room);
        var truth=seats.ToDictionary(s=>s,s=>Forward(s.place,
            s.place.id is "Hive_01" or "Ruins1_18" ? "right2" : "",lookup));
        foreach(var id in new[]{"Town","White_Palace_01","GG_Atrium"}) {
            room=a.rooms[id];
            var legal=seats.Where(s=>s.place.area==room.area ||
                (id=="Town" && s.place.area is not ("白色宫殿" or "神居"))).ToHashSet();
            var here=Forward(room,"",lookup);
            foreach(var g in goals) {
                a.target=g; g.done=false; routesDirty=true; UpdateSeats();
                Check(legal.SetEquals(choices),label+" realm "+id);
                Check(fromHere==here.GetValueOrDefault(g,(9999,null)).Item1,label+" walking");
                int best=9999, previous=0;
                foreach(var s in choices) {
                    var expected=truth[s].GetValueOrDefault(g,(9999,null));
                    if((s.steps,s.first)!=expected) throw new Exception($"{label} {s.place.id} -> {g.title}");
                    Check(s.steps>=previous,"sort order");
                    previous=s.steps;
                    best=Math.Min(best,s.steps);
                    pairs++;
                }
                Check((Best?.steps??9999)==best,"recommendation");
            }
        }
    }
    static void Main() => new Survey().Run();
    void Run() {
        LoadTravel();
        TestDeath();
        TestHistory();
        Compare("gated");
        var p=gm.playerData;
        p.hasSuperDash=p.hasDash=p.hasDreamNail=p.hasLantern=p.hasDoubleJump=p.hasWalljump=p.hasTramPass=p.hasAcidArmour=true;
        p.openedGreenpath=p.openedRoyalGardens=p.openedCrossroads=p.openedHiddenStation=p.openedRestingGrounds=p.openedFungalWastes=p.openedRuins1=p.openedRuins2=p.openedDeepnest=true;
        p.stationsOpened=10;
        Scan(); Compare("mobility");
        foreach(var e in a.edges) e.locked=false;
        Compare("open");
        foreach(var e in a.edges) e.locked=e.stag;
        Compare("no transport");
        foreach(var e in a.edges) e.locked=false;
        a.avoid.Add(a.rooms["Town"].exits.Single(e=>e.exit=="bot1"));
        Compare("avoid well");
        a.avoid.Clear();
        foreach(var e in a.edges.Where(e=>e.exit=="right2" && e.a.id is "Hive_01" or "Ruins1_18")) a.avoid.Add(e);
        Compare("isolated");
        var rng=new Random(191128);
        for(int i=0;i<3;i++) {
            a.avoid.Clear();
            foreach(var e in a.edges) {
                e.locked=rng.NextDouble()<.11;
                if(!e.locked && rng.NextDouble()<.065) a.avoid.Add(e);
            }
            Compare("mixed "+i);
        }
        foreach(var e in a.edges) e.locked=true;
        Compare("closed");
        Check(pairs>0,"No paths compared");
        Console.WriteLine($"PASS {pairs:N0} bench and goal pairs across 10 route scenarios");
    }
}
