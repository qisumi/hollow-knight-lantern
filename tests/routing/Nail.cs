using UnityEngine;
namespace Wayfinder;

public sealed partial class Survey {
    void TestNail(){
        static NailSlash[] Swings(HeroController h)=>[h.normalSlash,h.alternateSlash,h.upSlash,h.downSlash,h.wallSlash];
        static float[] Times(HeroController h)=>[h.ATTACK_COOLDOWN_TIME,h.ATTACK_COOLDOWN_TIME_CH,h.ATTACK_DURATION,h.ATTACK_DURATION_CH];
        var original=gm.hero_ctrl;
        var baseSize=Swings(original).Select(x=>x.scale).ToArray();
        var baseTime=Times(original);
        void AssertState(HeroController h,bool reach,bool fast){
            float size=reach?1.12f:1f,rate=fast?.85f:1f;
            Check(Times(h).SequenceEqual(baseTime.Select(x=>x*rate)),"both timing paths, no accumulated speed");
            Check(Swings(h).Select(s=>s.scale).SequenceEqual(baseSize.Select(s=>new Vector3(s.x*size,s.y*size,s.z))),
                "signed sizes and depth, no accumulated reach");
        }
        for(int step=0;step<64;step++){
            reachEnabled=(step&2)==0;tempoEnabled=(step&4)==0;
            SyncTempo();SyncReach();SyncTempo();SyncReach();
            AssertState(original,reachEnabled,tempoEnabled);
        }
        tempoEnabled=reachEnabled=true;
        SyncReach();SyncTempo();
        var other=gm.hero_ctrl=new HeroController();
        SyncTempo();SyncReach();
        AssertState(original,false,false);AssertState(other,true,true);
        var retired=other.downSlash;
        other.downSlash=new NailSlash(1,2,3);
        SyncReach();
        Check(retired.scale==baseSize[3]&&other.downSlash.scale==new Vector3(1.12f,2.24f,3),"replace a slash at runtime");
        other.normalSlash.scale=new Vector3(3,3,7);
        other.ATTACK_DURATION=.45f;
        gm.hero_ctrl=null;SyncReach();SyncTempo();
        Check(other.normalSlash.scale==new Vector3(3,3,7)&&other.ATTACK_DURATION==.45f,"retain later external changes");
        Check(other.downSlash.scale==new Vector3(1,2,3)&&other.ATTACK_COOLDOWN_TIME==baseTime[0],"release owned values");
        gm.hero_ctrl=original;
        ReadSettings();
        Console.WriteLine("PASS reach, tempo, independent toggles, scene lifetime and exact restoration");
    }
}
