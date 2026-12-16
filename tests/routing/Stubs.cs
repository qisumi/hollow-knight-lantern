// No save file or Unity runtime. Only expose the API surface the tested sources use.
namespace UnityEngine {
    public readonly record struct Vector2(float x, float y);
    public readonly record struct Vector3(float x, float y, float z);
    public static class Debug {
        public static void Log(string text) => Console.WriteLine(text);
        public static void LogWarning(string text) => throw new Exception(text);
    }
    namespace SceneManagement {
        public record struct Scene(string name);
        public static class SceneManager {
            public static Scene GetActiveScene() => new("Town");
        }
    }
    public static class PlayerPrefs {
        public static Dictionary<string,int> values=new();
        public static int GetInt(string k,int d)=>values.GetValueOrDefault(k,d);
        public static void SetInt(string k,int v)=>values[k]=v;
        public static void Save(){}
    }
    public class GameObject {
        public static implicit operator bool(GameObject o)=>o!=null;
        public static readonly GameObject Point = new();
        public string name = "RestBench";
        public SceneManagement.Scene scene = SceneManagement.SceneManager.GetActiveScene();
        public PlayMakerFSM bench = new();
        public static GameObject[] FindGameObjectsWithTag(string tag) => tag=="RespawnPoint" ? [Point] : [];
        public T[] GetComponents<T>() => new[] {bench}.OfType<T>().ToArray();
    }
}
namespace HutongGames.PlayMaker {
    public class Fsm {
        public Action<FsmState> StateChanged;
        public void Enter(string name, params FsmStateAction[] actions)=>StateChanged?.Invoke(new(name,actions));
    }
    public record FsmState(string Name,FsmStateAction[] Actions);
    public class FsmStateAction { public bool Enabled=true; }
    public class SendEventByName:FsmStateAction {}
}
public class NailSlash(float x,float y,float z) {
    public static implicit operator bool(NailSlash n)=>n!=null;
    public UnityEngine.Vector3 scale=new(x,y,z);
}
public class HeroController {
    public static implicit operator bool(HeroController h)=>h!=null;
    public float ATTACK_COOLDOWN_TIME=.41f, ATTACK_COOLDOWN_TIME_CH=.25f,
                 ATTACK_DURATION=.35f, ATTACK_DURATION_CH=.28f;
    public NailSlash normalSlash=new(1.6f,1.65f,0),alternateSlash=new(1.26f,1.42f,0),
        upSlash=new(1.15f,1.4f,1),downSlash=new(1.13f,1.28f,1),wallSlash=new(-1.62f,1.65f,1);
    public UnityEngine.GameObject heroDeathPrefab=new();
    public class HeroState {public bool dead=true;}
    public HeroState cState=new();
}
public class PlayMakerFSM {
    public HutongGames.PlayMaker.Fsm Fsm=new();
    public bool isActiveAndEnabled = true;
    public string FsmName = "Bench Control", ActiveStateName = "Init Resting";
}
public class GameManager {
    public HeroController hero_ctrl=new();
    public static GameManager UnsafeInstance;
    public static implicit operator bool(GameManager g) => g!=null;
    public bool IsInSceneTransition, RespawningHero, HasFinishedEnteringScene = true;
    public string entryGateName = "";
    public PlayerData playerData = new();
    public event Action SavePersistentObjects;
    public void Save() => SavePersistentObjects?.Invoke();
    public string GetSceneNameString() => UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
    public void AddToBenchList() => playerData.scenesEncounteredBench.Add(GetSceneNameString());
}
public class SceneData {
    public List<Persist> persistentBoolItems = new(), geoRocks = new();
}
public record Persist(string sceneName, string id, bool activated = true, int hitsLeft = 0);
public struct State { public bool completed; }

// Fields accessed through Atlas.Build's reflection rules. Values start empty or false.
public class PlayerData {
    public List<string> scenesEncounteredBench = new(), scenesGrubRescued = new(), scenesVisited = new();
    public State bossDoorStateTier1, bossDoorStateTier2, bossDoorStateTier3, bossDoorStateTier4;
    public bool abyssGateOpened, abyssLighthouse, atBench, bathHouseOpened, bathHouseWall,
        blueRoomDoorUnlocked, blueVineDoor, bossRushMode, brettaRescued, city2_sewerDoor, cityLift1,
        collectorDefeated, colosseumBronzeCompleted, colosseumBronzeOpened, colosseumGoldCompleted,
        colosseumGoldOpened, colosseumSilverCompleted, colosseumSilverOpened, corn_abyssLeft, corn_cityLeft,
        corn_cliffsLeft, corn_crossroadsLeft, corn_deepnestLeft, corn_fogCanyonLeft, corn_fungalWastesLeft,
        corn_greenpathLeft, corn_minesLeft, corn_outskirtsLeft, corn_royalGardensLeft, corn_waterwaysLeft,
        crossroadsInfected, crossroadsMawlekWall, deepnest26b_switch, deepnestWall, defeatedDungDefender,
        defeatedMantisLords, defeatedMegaBeamMiner, defeatedMegaBeamMiner2, defeatedMegaJelly,
        destroyedNightmareLantern, divineInTown, dreamNailUpgraded, dreamReward1, dreamReward3,
        dreamReward5, dreamReward6, dreamReward7, dungDefenderWallBroken, equippedCharm_10,
        equippedCharm_27, falseKnightDefeated, fountainVesselSummoned, fragileGreed_unbreakable,
        fragileHealth_unbreakable, fragileStrength_unbreakable, gaveFragileGreed, gaveFragileHeart,
        gaveFragileStrength, gaveSlykey, gladeDoorOpened, godseekerUnlocked, gotCharm_1, gotCharm_10,
        gotCharm_11, gotCharm_12, gotCharm_13, gotCharm_14, gotCharm_15, gotCharm_16, gotCharm_17,
        gotCharm_18, gotCharm_19, gotCharm_2, gotCharm_20, gotCharm_21, gotCharm_22, gotCharm_23,
        gotCharm_24, gotCharm_25, gotCharm_26, gotCharm_27, gotCharm_28, gotCharm_29, gotCharm_3,
        gotCharm_30, gotCharm_31, gotCharm_32, gotCharm_33, gotCharm_34, gotCharm_35, gotCharm_37,
        gotCharm_38, gotCharm_39, gotCharm_4, gotCharm_40, gotCharm_5, gotCharm_6, gotCharm_7, gotCharm_8,
        gotCharm_9, gotGrimmNotch, gotKingFragment, gotLurkerKey, gotQueenFragment, gotShadeCharm,
        hasAcidArmour, hasAllNailArts, hasCityKey, hasCyclone, hasDash, hasDashSlash, hasDoubleJump,
        hasDreamGate, hasDreamNail, hasGodfinder, hasHuntersMark, hasJournal, hasKingsBrand, hasLantern,
        hasLoveKey, hasMarker_b, hasMarker_r, hasMarker_w, hasMarker_y, hasMenderKey, hasPinBench,
        hasPinBlackEgg, hasPinCocoon, hasPinDreamPlant, hasPinGhost, hasPinGrub, hasPinGuardian, hasPinShop,
        hasPinSpa, hasPinStag, hasPinTram, hasQuill, hasShadowDash, hasSlykey, hasSuperDash, hasTramPass,
        hasUpwardSlash, hasWalljump, hasWhiteKey, hegemolDefeated, hornet1Defeated, hornetOutskirtsDefeated,
        jijiDoorUnlocked, killedBigFly, killedBlackKnight, killedDungDefender, killedFalseKnight,
        killedGhostAladar, killedGhostGalien, killedGhostHu, killedGhostMarkoth, killedGhostMarmu,
        killedGhostNoEyes, killedGhostXero, killedGrimm, killedHiveKnight, killedInfectedKnight,
        killedJarCollector, killedMageLord, killedMantisLord, killedMawlek, killedMegaJellyfish,
        killedMimicSpider, killedNightmareGrimm, killedTraitorLord, lurienDefeated, mapAbyss, mapCity,
        mapCliffs, mapCrossroads, mapDeepnest, mapFogCanyon, mapFungalWastes, mapGreenpath, mapMines,
        mapOutskirts, mapRestingGrounds, mapRoyalGardens, mapWaterways, mawlekDefeated, menderDoorOpened,
        metGrimm, metStag, mineLiftOpened, monomonDefeated, mothDeparted, nightmareLanternLit,
        notchFogCanyon, notchShroomOgres, nymmInTown, oneWayArchive, openedBlackEggDoor, openedCityGate,
        openedCrossroads, openedDeepnest, openedFungalWastes, openedGardensStagStation, openedGreenpath,
        openedHiddenStation, openedLoveDoor, openedMageDoor, openedMageDoor_v2, openedMapperShop,
        openedRestingGrounds, openedRestingGrounds02, openedRoyalGardens, openedRuins1, openedRuins2,
        openedStagNest, openedTownBuilding, openedWaterwaysManhole, outskirtsWall, paidLegEater,
        restingGroundsCryptWall, salubraBlessing, salubraNotch1, salubraNotch2, salubraNotch3,
        salubraNotch4, shamanPillar, slyRancidEgg, slyRescued, slyShellFrag1, slyShellFrag2, slyShellFrag3,
        slyShellFrag4, slySimpleKey, slyVesselFrag1, slyVesselFrag2, tollBenchAbyss, tollBenchCity,
        tollBenchQueensGardens, troupeInTown, tukDungEgg, unlockedCompletionRate, usedWhiteKey,
        vesselFragStagNest, visitedRestingGrounds, waterwaysAcidDrained, waterwaysGate, whitePalaceOrb_1,
        whitePalaceOrb_2, whitePalaceOrb_3, xunFlowerGiven, xunRewardGiven, zoteDefeated;
    public int MPReserveMax, charmsOwned, dreamOrbs, fireballLevel, flamesCollected, fountainGeo, geo, geoPool,
        grimmChildLevel, grubsCollected, guardiansDefeated, healthBlue, journalNotesCompleted,
        maxHealthBase, nailSmithUpgrades, ore, permadeathMode, quakeLevel, respawnType, royalCharmState,
        screamLevel, simpleKeys, stationsOpened;
    public string respawnMarkerName, respawnScene;
}
