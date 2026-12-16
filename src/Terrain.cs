using System;
using System.Collections.Generic;
using UnityEngine;
namespace Wayfinder {
public sealed partial class Survey {
    Vector2 roomSize;
    readonly RoomInk roomInk=new RoomInk();

    void RefreshRoom(){
        roomSize=new Vector2(Math.Max(15,gm.sceneWidth),Math.Max(10,gm.sceneHeight));
        roomInk.Begin(roomSize);
        int layer=LayerMask.NameToLayer("Terrain");
        foreach(var co in UnityEngine.Object.FindObjectsByType<Collider2D>(FindObjectsSortMode.None)){
            if(co.gameObject.layer!=layer||co.gameObject.scene.name!=last||!co.enabled||co.isTrigger)continue;
            if(co is EdgeCollider2D e)roomInk.Path(e,e.points,false);
            else if(co is PolygonCollider2D p){
                for(int i=0;i<p.pathCount;i++)roomInk.Path(p,p.GetPath(i),true);
                roomInk.Fill();
            }else if(co is BoxCollider2D b){
                var d=b.size*.5f;
                roomInk.Path(b,new[]{d,new Vector2(-d.x,d.y),-d,new Vector2(d.x,-d.y)},true);
                roomInk.Fill();
            }
        }
        roomInk.Seed(hero);
        foreach(var exit in room.exits)roomInk.Seed(exit.xy);
        roomInk.Finish(ref terrain,Wash(room));
    }

    // Bake once per scene refresh. Every line begins on a real collider.
    // Closed solids are unioned. Open edges never gain an artificial closing line.
    sealed class RoomInk {
        const int MaxW=768,MaxH=332;
        readonly byte[] solid=new byte[MaxW*MaxH],dist=new byte[MaxW*MaxH];
        readonly int[] flood=new int[MaxW*MaxH];
        readonly List<float>[] spans=new List<float>[MaxH];
        readonly float[] ripple=new float[MaxW],tilt=new float[MaxH];
        Color32[] pixels;
        int w,h,tail,lo,hi;
        float sx,sy;

        public RoomInk(){
            for(int y=0;y<MaxH;y++){
                spans[y]=new List<float>(8);
                tilt[y]=.7f*Mathf.Sin(y*.19f)+.27f*Mathf.Sin(y*.43f);
            }
            for(int x=0;x<MaxW;x++)ripple[x]=.65f*Mathf.Sin(x*.107f)+.35f*Mathf.Sin(x*.31f);
        }
        public void Begin(Vector2 size){
            float aspect=Mathf.Clamp(size.x/size.y,.9f,4.6f);
            w=Math.Min(MaxW,Mathf.RoundToInt(MaxH*aspect));
            h=Math.Min(MaxH,Mathf.RoundToInt(MaxW/aspect));
            sx=(w-1)/size.x;sy=(h-1)/size.y;
            tail=0;lo=h;hi=-1;
            Array.Clear(solid,0,w*h);
            for(int i=0;i<w*h;i++)dist[i]=255;
            if(pixels==null||pixels.Length!=w*h)pixels=new Color32[w*h];
        }
        public void Path(Collider2D co,Vector2[] path,bool closed){
            if(path==null||path.Length<2)return;
            Transform t=co.transform;
            Vector2 offset=co.offset;
            Vector2 Project(Vector2 v){
                var p=t.TransformPoint(v+offset);
                return new Vector2(p.x*sx,p.y*sy);
            }
            Vector2 prev=Project(path[closed?path.Length-1:0]);
            for(int i=closed?0:1;i<path.Length;i++){
                Vector2 next=Project(path[i]);
                Stroke(prev,next);
                if(closed&&next.y!=prev.y){
                    int bot=Math.Max(0,Mathf.CeilToInt(Math.Min(prev.y,next.y)));
                    int top=Math.Min(h,Mathf.CeilToInt(Math.Max(prev.y,next.y)));
                    float dx=(next.x-prev.x)/(next.y-prev.y);
                    for(int y=bot;y<top;y++)spans[y].Add(prev.x+(y-prev.y)*dx);
                    lo=Math.Min(lo,bot);hi=Math.Max(hi,top-1);
                }
                prev=next;
            }
        }
        // Even-odd scan conversion respects holes in multi-path polygons.
        public void Fill(){
            for(int y=lo;y<=hi;y++){
                var row=spans[y];row.Sort();
                for(int k=1;k<row.Count;k+=2){
                    int left=Math.Max(0,Mathf.CeilToInt(row[k-1]));
                    int right=Math.Min(w,Mathf.CeilToInt(row[k]));
                    for(int x=left;x<right;x++)solid[y*w+x]=1;
                }
                row.Clear();
            }
            lo=h;hi=-1;
        }
        void Stroke(Vector2 a,Vector2 b){
            if(Math.Max(a.x,b.x)<-1||Math.Min(a.x,b.x)>w||Math.Max(a.y,b.y)<-1||Math.Min(a.y,b.y)>h)return;
            int n=Math.Min(3200,Math.Max(1,Mathf.CeilToInt(1.6f*Math.Max(Math.Abs(b.x-a.x),Math.Abs(b.y-a.y)))));
            var d=(b-a)/n;
            for(int i=0;i<=n;i++){
                float x=a.x+i*d.x,y=a.y+i*d.y;
                int x0=(int)Math.Floor(x),y0=(int)Math.Floor(y);
                for(int v=y0;v<=y0+1;v++)for(int u=x0;u<=x0+1;u++){
                    if(u<0||v<0||u>=w||v>=h)continue;
                    int idx=v*w+u;
                    int dx=(int)(8*Math.Sqrt((u-x)*(u-x)+(v-y)*(v-y))+.5);
                    if(dx<dist[idx])dist[idx]=(byte)dx;
                }
            }
        }
        // A wash on the player's side of the ink separates the room from
        // the rock. This flood is only for tinting, never for pathfinding.
        void Add(int i){
            if(solid[i]==0&&dist[i]>7){solid[i]=2;flood[tail++]=i;}
        }
        public void Seed(Vector2 p){
            if(float.IsNaN(p.x)||float.IsNaN(p.y))return;
            int x=Mathf.Clamp(Mathf.RoundToInt(p.x*sx),0,w-1);
            int y=Mathf.Clamp(Mathf.RoundToInt(p.y*sy),0,h-1);
            int n=tail;
            for(int r=0;r<=5&&tail==n;r++){
                for(int v=Math.Max(0,y-r);v<=Math.Min(h-1,y+r);v++)
                    for(int u=Math.Max(0,x-r);u<=Math.Min(w-1,x+r);u++)Add(v*w+u);
            }
        }
        Color32 tint;
        public void Finish(ref Texture2D dest,Color wash){
            tint=wash;
            for(int j=0;j<tail;j++){
                int i=flood[j],x=i%w;
                if(x>0)Add(i-1);
                if(x+1<w)Add(i+1);
                if(i>=w)Add(i-w);
                if(i+w<w*h)Add(i+w);
            }
            // Tile seams lie behind the actual cave wall. Keep the rim on the air side
            // and preserve a platform wherever either face borders open space.
            bool filled=tail>w*h/75;
            for(int y=0;y<h;y++)for(int x=0;x<w;x++){
                int i=y*w+x;
                if(dist[i]==255)continue;
                if(x==0||x==w-1||y==0||y==h-1){dist[i]=255;continue;}
                if(!filled)continue;
                bool air=false;
                for(int dy=-2;dy<=2&&!air;dy++){
                    if(y+dy<0||y+dy>=h)continue;
                    for(int dx=-2;dx<=2;dx++){
                        if(x+dx<0||x+dx>=w)continue;
                        if(solid[i+dy*w+dx]==2){air=true;break;}
                    }
                }
                if(!air)dist[i]=255;
            }
            // Two chamfer passes in eighth-pixel units give even nib widths
            // on steep, tall and very wide rooms with no per-frame work.
            for(int y=0;y<h;y++)for(int x=0;x<w;x++){
                int i=y*w+x,d=dist[i];
                if(x>0)d=Math.Min(d,dist[i-1]+8);
                if(y>0){
                    d=Math.Min(d,dist[i-w]+8);
                    if(x>0)d=Math.Min(d,dist[i-w-1]+11);
                    if(x+1<w)d=Math.Min(d,dist[i-w+1]+11);
                }
                dist[i]=(byte)d;
            }
            for(int y=h-1;y>=0;y--)for(int x=w-1;x>=0;x--){
                int i=y*w+x,d=dist[i];
                if(x+1<w)d=Math.Min(d,dist[i+1]+8);
                if(y+1<h){
                    d=Math.Min(d,dist[i+w]+8);
                    if(x>0)d=Math.Min(d,dist[i+w-1]+11);
                    if(x+1<w)d=Math.Min(d,dist[i+w+1]+11);
                }
                dist[i]=(byte)d;
                pixels[i]=Shade(i,x,y,d*.125f);
            }
            if(!dest)dest=new Texture2D(w,h,TextureFormat.RGBA32,true);
            else if(dest.width!=w||dest.height!=h)dest.Reinitialize(w,h);
            dest.wrapMode=TextureWrapMode.Clamp;dest.filterMode=FilterMode.Trilinear;
            dest.SetPixels32(pixels);dest.Apply();
        }
        Color32 Shade(int i,int x,int y,float d){
            bool air=solid[i]==2;
            if(!air&&d>31.5f)return default;
            float sway=ripple[x]+tilt[y];
            int hash=unchecked((x*374761393+y*668265263)*1274126177);
            float grain=((hash>>22)&63)*.13f-4;
            float rim=Mathf.Clamp01((2.12f+.21f*sway-d)*.91f);
            float fade=Mathf.Clamp01(1-d*.032f),shade=fade*fade;
            float dark,weight,alpha;
            if(air){
                // Soft colour across open space, a pale band against the cave wall.
                float band=Mathf.Clamp01(1.7f-Math.Abs(d-4.7f-sway*.48f));
                float slope=(float)y/h;
                weight=.47f+.28f*slope+.19f*shade;
                dark=grain+5*shade+7*band+2*sway;
                float inset=Math.Min(Math.Min(x,w-1-x),Math.Min(y,h-1-y));
                alpha=(139+69*fade)*Mathf.Clamp01((inset+29*fade)/42);
            }else{
                float cut=Math.Abs(((x*3+y*2+5)&31)-16+sway*1.6f);
                float hatch=Mathf.Clamp01((5.7f-cut)*.37f);
                float band=Mathf.Clamp01(1.6f-Math.Abs(d-5.4f-sway*.68f));
                dark=15+25*shade+23*band+(sway+3)*10*hatch+grain;
                weight=.28f;
                alpha=232*Mathf.Clamp01(fade*1.37f);
            }
            float fill=1-rim;
            return new Color32((byte)((dark+tint.r*weight)*fill+(235+grain)*rim),
                (byte)((dark+7+tint.g*weight)*fill+(234+grain)*rim),
                (byte)((dark+15+tint.b*weight)*fill+(223+grain)*rim),
                (byte)(alpha*fill+254*rim));
        }
    }
}
}
