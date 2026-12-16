using UnityEngine;
namespace Wayfinder {
public sealed partial class Survey {
    bool retryEnabled,barEnabled,swarmEnabled,keepGeo,aimEnabled,reachEnabled,tempoEnabled,pogoEnabled;
    const int SettingCount=8;
    const string aimKey="Lantern.NailAim.1";
    const string reachKey="Lantern.NailReach.1",pogoKey="Lantern.Pogo.1";
    const string tempoKey="Lantern.NailTempo.1";
    const string keepGeoKey="Lantern.KeepGeo.1";
    const string optionsKey="Lantern.Options.1";
    void ReadSettings(){
        aimEnabled=PlayerPrefs.GetInt(aimKey,1)==1;
        reachEnabled=PlayerPrefs.GetInt(reachKey,1)==1;
        tempoEnabled=PlayerPrefs.GetInt(tempoKey,1)==1;
        pogoEnabled=PlayerPrefs.GetInt(pogoKey,1)==1;
        keepGeo=PlayerPrefs.GetInt(keepGeoKey,1)!=0;
        int bits=PlayerPrefs.GetInt(optionsKey,7);
        retryEnabled=(bits&1)!=0;barEnabled=(bits&2)!=0;swarmEnabled=(bits&4)!=0;
    }
    bool Setting(int n)=>n switch {
        0=>swarmEnabled,1=>keepGeo,2=>retryEnabled,3=>barEnabled,4=>aimEnabled,
        5=>reachEnabled,6=>tempoEnabled,7=>pogoEnabled,_=>false
    };
    static void Flip(string key,ref bool option){
        option=!option;
        PlayerPrefs.SetInt(key,option?1:0);
        PlayerPrefs.Save();
    }
    void ToggleSetting(){
        switch(optionIndex){
            case 0:swarmEnabled=!swarmEnabled;break;
            case 1:keepGeo=!keepGeo;break;
            case 2:retryEnabled=!retryEnabled;CancelRematch();break;
            case 3:barEnabled=!barEnabled;break;
            case 4:Flip(aimKey,ref aimEnabled);return;
            case 5:Flip(reachKey,ref reachEnabled);return;
            case 6:Flip(tempoKey,ref tempoEnabled);return;
            case 7:Flip(pogoKey,ref pogoEnabled);return;
            default:return;
        }
        PlayerPrefs.SetInt(keepGeoKey,keepGeo?1:0);
        PlayerPrefs.SetInt(optionsKey,(retryEnabled?1:0)|(barEnabled?2:0)|(swarmEnabled?4:0));
        PlayerPrefs.Save();
    }
}
}
