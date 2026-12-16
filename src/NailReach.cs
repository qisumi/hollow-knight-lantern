using UnityEngine;

namespace Wayfinder {
public sealed partial class Survey {
    readonly SlashSize[] sizes=new SlashSize[5];
    // NailSlash.StartSlash reads this base once per swing, then applies the
    // equipped charms to both the slash sprite and its polygon collider.
    struct SlashSize {
        NailSlash slash;
        Vector3 normal,extended;
        public void Bind(NailSlash next){
            if(ReferenceEquals(next,slash))return;
            if(slash&&slash.scale.Equals(extended))slash.scale=normal;
            slash=next;
            if(!next)return;
            normal=next.scale;
            extended=new Vector3(normal.x*1.12f,normal.y*1.12f,normal.z);
            next.scale=extended;
        }
    }
    bool reaching;
    void StopReach(){
        if(!reaching)return;
        for(int i=0;i<sizes.Length;i++)sizes[i].Bind(null);
        reaching=false;
    }
    void SyncReach(){
        var h=gm?gm.hero_ctrl:null;
        if(!reachEnabled||!h){StopReach();return;}
        reaching=true;
        sizes[0].Bind(h.normalSlash);
        sizes[1].Bind(h.alternateSlash);
        sizes[2].Bind(h.upSlash);
        sizes[3].Bind(h.downSlash);
        sizes[4].Bind(h.wallSlash);
    }
}
}
