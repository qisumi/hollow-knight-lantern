using System;
using System.Collections.Generic;
using UnityEngine;

namespace Wayfinder {
public sealed partial class Survey {
    // The plates are drawn from door locations and inferred room proportions.
    // No artwork or map screenshots are stored with the mod.
    static Color Wash(Room v) {
        switch(v.area){
        case "德特茅斯":return new Color(.43f,.43f,.57f);
        case "遗忘十字路":return new Color(.31f,.50f,.65f);
        case "苍绿之径":return new Color(.28f,.55f,.42f);
        case "水晶山峰":return new Color(.59f,.37f,.58f);
        case "雾之峡谷":return new Color(.54f,.39f,.61f);
        case "王后花园":return new Color(.31f,.55f,.55f);
        case "深邃巢穴":return new Color(.36f,.38f,.51f);
        case "皇家水道":return new Color(.23f,.46f,.52f);
        case "真菌荒地":return new Color(.54f,.53f,.29f);
        case "安息之地":return new Color(.45f,.48f,.65f);
        case "泪水之城":return new Color(.36f,.38f,.61f);
        case "王国边缘":return new Color(.61f,.49f,.39f);
        case "呼啸悬崖":return new Color(.40f,.50f,.55f);
        case "古老盆地":return new Color(.40f,.42f,.54f);
        case "神居":return new Color(.67f,.53f,.32f);
        case "白色宫殿":return new Color(.66f,.69f,.79f);
        default:return new Color(.54f,.53f,.59f);
        }
    }
    static int Seed(string key){
        int n=17;foreach(char c in key)n=unchecked(n*37+c);
        return n&0x7fffffff;
    }
    static Vector2 Passage(Room v,string name,Vector2 xy){
        if(float.IsNaN(xy.x+xy.y))return Vector2.zero;
        float x=Mathf.Clamp(xy.x/v.bounds.x-.5f,-.33f,.33f);
        float y=Mathf.Clamp(.5f-xy.y/v.bounds.y,-.33f,.33f);
        if(name.StartsWith("left"))x=-.5f;
        else if(name.StartsWith("right"))x=.5f;
        else if(name.StartsWith("top"))y=-.5f;
        else if(name.StartsWith("bot"))y=.5f;
        return new Vector2(x,y);
    }
    readonly Dictionary<Room,Texture2D> engravings=new Dictionary<Room,Texture2D>();
    // Prime nearby rooms while the journal is open. Movement outside the journal
    // never pays for generating the world chart.
    Queue<Room> plates;
    Texture2D draft;
    // The overview can be requested on the very first paused frame. Use a
    // lightweight ink wash for distant rooms until their plates are ready.
    void DrawRoom(Sheet sh){
        var z=sh.box;
        if(!engravings.TryGetValue(sh.v,out var plate)||!plate){
            if(overview||sh.near>1){
                if(!draft)draft=Make(72,50,(x,y)=>{
                    float t=Sq(x*x)+Sq(y*y);
                    return Mathf.Clamp01((.91f-t)*6)*(.94f-y*.06f);
                });
                Image(draft,new Rect(z.x+z.width*.08f,z.y+z.height*.08f,z.width*.84f,z.height*.84f),Fade(Wash(sh.v),sh.fade));
                return;
            }
            plate=Etch(sh.v);
        }
        Image(plate,new Rect(z.x+1,z.y+(overview?1.5f:3.5f),z.width,z.height),Fade(deep,.82f*sh.fade));
        Image(plate,z,Fade(Color.white,sh.fade));
    }
    void WarmPlates(){
        if(engravings.Count>=a.rooms.Count)return;
        if(plates==null){
            plates=new Queue<Room>();var seen=new HashSet<Room>();
            void Add(Room v){if(seen.Add(v))plates.Enqueue(v);}
            Add(room);
            foreach(var e in a.route)Add(e.b);
            foreach(var v in a.rooms.Values)if(v.area==room.area)Add(v);
            foreach(var v in a.rooms.Values)if(v.visited)Add(v);
            foreach(var v in a.rooms.Values)Add(v);
        }
        float start=Time.realtimeSinceStartup;
        while(plates.Count>0){
            var v=plates.Dequeue();
            if(engravings.ContainsKey(v))continue;
            Etch(v);
            if(Time.realtimeSinceStartup-start>(wide?.004f:.0023f))break;
        }
    }
    // Uneven stone steps and tapered arches on each side, interrupted at the actual gates.
    static float[] Profile(int n,int depth,int seed,bool arch){
        var pen=new float[n];
        var random=new System.Random(seed);
        float phase=(seed%23)*.59f;
        bool vault=arch&&seed%3!=1;
        int end=0;
        float step=0,baseHeight=0;
        float broad=.6f+.4f*Mathf.Clamp01((float)n/depth-1);
        for(int i=0;i<n;i++){
            if(i>=end){
                end=i+random.Next(17,Math.Max(32,depth/2+15));
                step=baseHeight;
                baseHeight=(float)random.NextDouble()*(vault?.155f:.18f)*broad;
            }
            float u=(2f*i-n)/n;
            // One side of a long room may form a high gallery with a lower
            // passage at either end. Keep a clear centre even in tiny chambers.
            float shelf=(seed%2==0?u:-u)>.15f+((seed>>6)%5)*.065f?.088f:0;
            float slope=(vault?.174f:.043f)*u*u;
            float notch=Math.Min(baseHeight,step+.105f);
            pen[i]=2.6f+depth*(notch+slope+shelf*broad+.012f*(1+Mathf.Sin(phase+i*.074f)))
                +.47f*Mathf.Sin(i*.15f+phase)+.28f*Mathf.Cos(i*.49f+.8f*phase);
        }
        return pen;
    }
    static void CutGate(float[] pen,float pos,float d){
        float radius=Mathf.Clamp(d*.126f,9,21);
        int start=Math.Max(0,(int)(pos-radius-2)),end=Math.Min(pen.Length,(int)(pos+radius+3));
        for(int i=start;i<end;i++){
            float t=Mathf.Clamp01((Mathf.Abs(i-pos)-radius*.65f)/(radius*.35f+1));
            pen[i]=1.6f+(pen[i]-1.6f)*t;
        }
    }
    Texture2D Etch(Room v){
        if(engravings.TryGetValue(v,out var tex)&&tex)return tex;
        int seed=Seed(v.id);
        int w=Mathf.CeilToInt(v.span.x*3.6f),h=Mathf.CeilToInt(v.span.y*3.6f),d=Math.Min(w,h);
        var west=Profile(h,d,seed,false);var east=Profile(h,d,seed^2735,false);
        var top=Profile(w,d,seed^731,true);var foot=Profile(w,d,seed^6198,false);
        foreach(var e in v.exits){
            if(e.stag)continue;
            var p=Passage(v,e.exit,e.xy);
            if(p.x==-.5f)CutGate(west,(p.y+.5f)*h,d);
            if(p.x==.5f)CutGate(east,(p.y+.5f)*h,d);
            if(p.y==-.5f)CutGate(top,(p.x+.5f)*w,d);
            if(p.y==.5f)CutGate(foot,(p.x+.5f)*w,d);
        }
        var rgba=new Color32[w*h];
        var wash=Wash(v);
        var outline=Color.Lerp(wash,new Color(.97f,.95f,.87f),.65f);
        float round=Math.Min(d*.22f,24);
        Color32 stroke=outline,baseInk=wash;
        var stripes=new float[h];
        for(int i=0;i<h;i++)stripes[i]=Mathf.Sin(i*.108f+(seed%29))*.96f+Mathf.Sin(i*.36f)*.36f;
        for(int y=0;y<h;y++)for(int x=0;x<w;x++){
            float x1=x-west[y],x2=w-1-x-east[y],y1=y-top[x],y2=h-1-y-foot[x];
            float side=Math.Min(x1,x2),roof=Math.Min(y1,y2);
            float edge=Math.Min(side,roof);
            float q=y<h*.5f?round:round*.44f;
            if(side<q&&roof<q)edge=q-Mathf.Sqrt(Sq(q-side)+Sq(q-roof));
            if(edge< -1.2f)continue;
            int noise=unchecked((x*374761393+y*668265263+seed)*1274126177);
            float grain=((noise>>22)&63)*.0014f;
            float hatch=Math.Max(0,1-Math.Abs(((x+y*2+seed%5)%21)-10+stripes[y])*.275f);
            float a=Mathf.Clamp01((18-edge)*.075f);
            float washWeight=.77f+.27f*(1f-y/(float)h)+grain-a*(.37f-.32f*hatch);
            float border=Mathf.Clamp01((4.6f+.34f*stripes[y]-edge)*.82f);
            float nib=.47f*Mathf.Clamp01(1.75f-Math.Abs(edge-7.3f-stripes[y]*.41f));
            float line=Math.Max(border,nib);
            float fill=washWeight*(1-line);
            float bloom=5f*(1f-y/(float)h)+grain*53;
            float alpha=Mathf.Clamp01((edge+1.1f)*.76f);
            rgba[(h-y-1)*w+x]=new Color32(
                (byte)(bloom+baseInk.r*fill+stroke.r*line),
                (byte)(bloom+baseInk.g*fill+stroke.g*line),
                (byte)(bloom+baseInk.b*fill+stroke.b*line),
                (byte)(255*alpha));
        }
        tex=new Texture2D(w,h,TextureFormat.RGBA32,true);
        tex.wrapMode=TextureWrapMode.Clamp;tex.filterMode=FilterMode.Trilinear;
        tex.SetPixels32(rgba);tex.Apply(true,true);
        engravings[v]=tex;
        return tex;
    }
}
}
