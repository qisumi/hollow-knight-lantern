using UnityEngine;
namespace Wayfinder;
public sealed partial class Survey {
    void TestAim(){
        PlayerPrefs.values.Clear();
        ReadSettings();
        Check(SettingCount==8&&Enumerable.Range(0,8).All(Setting),"all assists default on");
        PlayerPrefs.SetInt(aimKey,0);
        ReadSettings();
        Check(!aimEnabled&&reachEnabled&&tempoEnabled&&pogoEnabled,"keep explicit aim opt-out on upgrade");
        for(int mask=0;mask<16;mask++){
            PlayerPrefs.SetInt(aimKey,mask&1);
            PlayerPrefs.SetInt(reachKey,(mask>>1)&1);
            PlayerPrefs.SetInt(tempoKey,(mask>>2)&1);
            PlayerPrefs.SetInt(pogoKey,(mask>>3)&1);
            ReadSettings();
            for(int index=4;index<8;index++){
                optionIndex=index;
                var before=Enumerable.Range(0,8).Select(Setting).ToArray();
                ToggleSetting();ReadSettings();
                Check(Enumerable.Range(0,8).All(i=>Setting(i)==(before[i]^(index==i))),"only chosen option changes");
                ToggleSetting();ReadSettings();
                Check(Enumerable.Range(0,8).Select(Setting).SequenceEqual(before),"toggle back");
            }
        }
        PlayerPrefs.SetInt(aimKey,0);
        for(int mask=0;mask<8;mask++){
            PlayerPrefs.SetInt(optionsKey,mask);
            PlayerPrefs.SetInt(keepGeoKey,mask&1);
            ReadSettings();
            var other=Enumerable.Range(0,4).Select(Setting).ToArray();
            optionIndex=4;
            foreach(bool enabled in new[]{true,false}){
                ToggleSetting();ReadSettings();
                Check(aimEnabled==enabled&&Setting(4)==enabled,"remember nail aim");
                Check(Enumerable.Range(0,4).Select(Setting).SequenceEqual(other),"preserve old settings");
                optionIndex=3;
                ToggleSetting();ReadSettings();
                Check(Setting(4)==enabled,"other settings preserve aim");
                ToggleSetting();optionIndex=4;
            }
        }
        var floor=new AimChoice(false,true);
        var air=new AimChoice(true,false);
        Check(floor.Side==NailSide.None&&floor.Direction(0,-2)==NailSide.None,"nothing / below floor");
        Check(floor.Direction(.25f,2)==NailSide.Up&&air.Direction(.25f,-2)==NailSide.Down,"vertical");
        Check(floor.Direction(-2,-.5f)==NailSide.Left&&air.Direction(2,1)==NailSide.Right,"horizontal");
        Check(air.Direction(0,0)==NailSide.Left&&floor.Direction(0,0)==NailSide.Right,"overlap");
        Check(!AimChoice.Manual(.5f,false,false)&&AimChoice.Manual(-.51f,false,false)&&
            AimChoice.Manual(.51f,false,false)&&AimChoice.Manual(.25f,true,false)&&
            AimChoice.Manual(0,false,true),"manual direction and dead zone");
        Check(!air.Closer(40,NailSide.Down)&&!air.Closer(0,NailSide.None),"outside range / invalid");
        foreach(var reverse in new[]{false,true}){
            var best=new AimChoice(true,reverse);
            var options=new[]{(9f,NailSide.Up),(5f,NailSide.Right),(5f,NailSide.Left)};
            foreach(var (d,side) in reverse?options.Reverse():options)
                if(best.Closer(d,side))best.Accept(d,side);
            Check(best.Side==(reverse?NailSide.Right:NailSide.Left),"tie by facing");
            Check(best.Closer(4.99f,NailSide.Down)&&!best.Closer(5.01f,NailSide.Down),"nearest wins");
        }
        Console.WriteLine("PASS eight defaults, persisted opt-out, independent toggles, priority, range, four directions and ties");
    }
}
