using UnityEngine;
namespace Wayfinder {
public sealed partial class Survey {
    bool retryEnabled,barEnabled,swarmEnabled,keepGeo;
    const int SettingCount=4;
    const string keepGeoKey="Lantern.KeepGeo.1";
    const string optionsKey="Lantern.Options.1";
    void ReadSettings(){
        keepGeo=PlayerPrefs.GetInt(keepGeoKey,1)!=0;
        int bits=PlayerPrefs.GetInt(optionsKey,7);
        retryEnabled=(bits&1)!=0;barEnabled=(bits&2)!=0;swarmEnabled=(bits&4)!=0;
    }
    bool Setting(int n)=>n==0?swarmEnabled:n==1?keepGeo:n==2?retryEnabled:barEnabled;
    void ToggleSetting(){
        switch(optionIndex){
            case 0:swarmEnabled=!swarmEnabled;break;
            case 1:keepGeo=!keepGeo;break;
            case 2:retryEnabled=!retryEnabled;CancelRematch();break;
            case 3:barEnabled=!barEnabled;break;
        }
        PlayerPrefs.SetInt(keepGeoKey,keepGeo?1:0);
        PlayerPrefs.SetInt(optionsKey,(retryEnabled?1:0)|(barEnabled?2:0)|(swarmEnabled?4:0));
        PlayerPrefs.Save();
    }
}
}
