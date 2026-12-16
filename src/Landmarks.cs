using System;
using UnityEngine;

namespace Wayfinder {
public sealed partial class Survey {
    Texture2D cottage,post,well,arch;
    // Small pen sketches for confirmed landmarks. Transparent inside, so that
    // the terrain, gates and the player's marker are always readable.
    static Texture2D Vignette(int kind){
        const int w=144,h=144;
        var pixels=new Color32[w*h];
        void ink(float x,float y,float r,float opacity){
            x=x*3+72;y=y*3+5;r*=3;
            int radius=(int)Math.Ceiling(r+1);
            for(int v=Math.Max(0,(int)y-radius);v<=Math.Min(h-1,(int)y+radius);v++)
            for(int u=Math.Max(0,(int)x-radius);u<=Math.Min(w-1,(int)x+radius);u++){
                int i=v*w+u;
                byte a=(byte)(255*opacity*Mathf.Clamp01(r+.55f-Mathf.Sqrt(Sq(x-u)+Sq(y-v))));
                if(a>pixels[i].a)pixels[i]=new Color32(255,255,255,a);
            }
        }
        void arc(float x,float y,float a,float b,float u,float v,float size=.72f,float opacity=1){
            for(int i=0;i<=72;i++){
                float t=i/72f,k=1-t;
                ink(x*k*k+2*a*k*t+u*t*t,y*k*k+2*b*k*t+v*t*t,size*(.62f+t*k*1.75f),opacity);
            }
        }
        void lamp(float x,float y,float s){
            for(int d=-1;d<=1;d+=2){
                arc(x,y+7*s,x+6*d*s,y+4*s,x,y-4*s,1);
                arc(x+4*d*s,y+4*s,x+2*d*s,y+4*s,x,y+8*s,.8f);
                arc(x,y+3*s,x+d*s*2,y+2*s,x,y-1*s,1);
            }
            ink(x,y-5*s,.86f,1);
        }
        if(kind==0){
            for(int d=-1;d<=1;d+=2){
                arc(d*18,2,d*23,20,0,35,1.23f);
                arc(d*22,14,d*13,24,0,35,.77f);
                arc(d*16,13,d*14,26,0,35,.54f,.75f);
                arc(d*21,13,d*14,12,0,20,.82f);
                arc(d*5,2,d*6,15,0,16,.86f);
                arc(d*8,9,d*12,11,d*15,8,.73f);
                arc(d*8,9,d*12,6,d*15,8,.82f);
                arc(d*18,2,d*14,4,d*6,2,.61f);
                arc(0,34,d*5,35,d*6,40,.73f);
            }
            ink(0,39,1.25f,.9f);
        }else if(kind==1){
            arc(0,0,-3,31,2,38,1.12f);arc(2,38,9,45,16,36,1.12f);
            arc(1,28,3,36,13,36,.66f);arc(1,35,-6,44,-9,34,.78f);
            arc(15,36,14,33,14,30,.73f);lamp(14,22,1.12f);
            arc(-4,1,0,6,3,1,1.38f);ink(-8,33,1.13f,1);
        }else if(kind==2){
            for(int d=-1;d<=1;d+=2){
                arc(d*14,2,d*15,7,d*14,11,.9f);
                arc(d*17,11,d*15,16,0,16,.91f);
                arc(d*17,11,d*12,9,0,9,1.03f);
                arc(d*9,15,d*10,33,0,32,1);
                arc(d*10,23,d*3,22,0,23,.8f);
                arc(0,26,d*2,23,0,18,1);
                arc(d*15,5,d*9,3,0,4,.58f);
            }
        }else{
            for(int d=-1;d<=1;d+=2){
                arc(d*18,2,d*22,29,0,39,1.4f);
                arc(d*13,2,d*15,26,0,34,.88f);
                arc(0,39,d*7,35,d*12,39,.72f);
                arc(d*10,29,d*16,27,d*21,30,.83f);
                arc(d*20,3,d*15,6,d*10,3,1.13f);
            }
            lamp(0,20,.85f);
        }
        var t=new Texture2D(w,h,TextureFormat.RGBA32,true);
        t.wrapMode=TextureWrapMode.Clamp;t.filterMode=FilterMode.Trilinear;
        t.SetPixels32(pixels);t.Apply(true,true);
        return t;
    }
    void Landmarks(Rect r){
        if(!cottage){cottage=Vignette(0);post=Vignette(1);well=Vignette(2);arch=Vignette(3);}
        foreach(var e in room.exits){
            if(e.stag||float.IsNaN(e.xy.x))continue;
            bool shaft=room.id=="Town"&&e.exit=="bot1";
            bool door=e.exit.StartsWith("door")&&!e.exit.Contains("dream");
            if(!shaft&&!door)continue;
            if(room.id!="Town"&&e.b.notes.Exists(n=>n.chapter==Note.Place||n.chapter==Note.Transit))continue;
            float w=shaft?42:room.id=="Town"?33:36;
            float x=r.x+r.width*Mathf.Clamp01(e.xy.x/roomSize.x);
            float y=r.yMax-r.height*Mathf.Clamp01(e.xy.y/roomSize.y);
            if(y-r.y<34||x<r.x+13||x>r.xMax-13)continue;
            bool selected=e==a.Next;
            var tint=selected?pearl:silver;
            float fade=selected?.82f:e.locked?.26f:.45f;
            var plate=shaft?well:e.exit=="door_station"?arch:room.id=="Town"?cottage:arch;
            Center(plate,x,y-w*.5f,w,w,Fade(tint,fade));
            if(shaft)Center(post,x+21,y-35,39,39,Fade(tint,.47f));
            if(room.id=="Town"&&e.exit=="door_sly")Center(post,x-26,y-22,43,43,Fade(tint,.61f));
        }
    }
}
}
