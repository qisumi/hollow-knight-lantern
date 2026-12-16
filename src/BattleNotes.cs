using UnityEngine;

namespace Wayfinder {
public sealed partial class Survey {
    // Dream battles and the Hall of Gods have no navigable atlas room.
    // Allow the one read-only sheet there, with no map or travel commands.
    Note battlePage;
    bool arenaOnly;
    Note ArenaNote(string id){
        if(id==null||!arenaRules.TryGetValue(id,out var rule))return null;
        string key=rule.title;
        if(key=="大黄蜂")key=id=="Deepnest_East_Hornet"||id=="GG_Hornet_2"?"大黄蜂·哨兵":"大黄蜂·守护者";
        if(id=="GG_Nailmasters")key="骨钉兄弟奥罗与马托";
        foreach(var n in a.notes)if(n.chapter==Note.Boss&&n.title==key)return n;
        return null;
    }
    void BattleBack(){
        if(!active){CloseBook();return;}
        battlePage=null;
        Disarm();
    }
    void BattleCard(float mid,float top){
        var page=battlePage;
        Title("战  斗  笔  记",mid,top+83,480,35,ivory);
        Div(mid,top+130,490);
        Center(halo,mid,top+240,621,321,Fade(coral,.15f));
        Center(seal,mid,top+237,162,162,Fade(coral,.86f));
        Emblem("boss",mid,top+237,91,coral);
        Title(page.title,mid,top+361,646,37,ivory);
        Center(trail,mid,top+405,958,2.5f,silver);
        Center(Plate("leaves"),mid-539,top+652,257,198,Fade(pearl,.28f));
        Center(Plate("stones"),mid+539,top+652,257,198,Fade(ice,.29f));
        void Entry(int i,string caption,string text){
            float y=top+441+107*i;
            Pin(new Vector2(mid-415,y+17),5,pearl);
            Text(caption,mid-389,y,95,48,23,gold,TextAnchor.UpperLeft);
            Text(text,mid-280,y,685,101,24,ivory,TextAnchor.UpperLeft,true);
        }
        string cue=page.cue;
        if(page.title=="守望者骑士")cue="它缩成球之前会收起骨钉。看清是贴地滚来还是向上弹起，再决定往哪边走。";
        Entry(0,"辨招",cue);
        Entry(1,"应对",page.tip);
        Entry(2,"留意",page.rest);
        Div(mid,top+767,521,.86f);
        string back=quick?"继续战斗":InOptions?"返回选项":"返回暂停菜单";
        string more=active?"             "+(padHints?icons[0]:"V")+"    查看手札":"";
        Title((padHints?icons[1]:"Esc")+"    "+back+more,mid,top+835,900,21,pearl);
    }
}
}
