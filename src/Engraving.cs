using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Wayfinder {
public sealed partial class Survey {
    readonly Dictionary<string,Texture2D> stamps=new Dictionary<string,Texture2D>();
    Texture2D nocturne,border,rose,seal,lamp;
    static readonly Color linen=new Color(1f,.9f,.69f),aqua=new Color(.63f,.94f,.93f),coral=new Color(1,.69f,.59f);
    Texture2D Plate(string key){
        if(stamps.TryGetValue(key,out var tex)&&tex)return tex;
        using(var str=typeof(Survey).Assembly.GetManifestResourceStream(key+".png")){
            if(str==null)return null;
            using(var buffer=new MemoryStream()){
                str.CopyTo(buffer);
                tex=new Texture2D(2,2,TextureFormat.RGBA32,true);
                if(!ImageConversion.LoadImage(tex,buffer.ToArray(),true)){Destroy(tex);return null;}
            }
        }
        tex.name="Lantern / "+key;
        tex.wrapMode=TextureWrapMode.Clamp;tex.filterMode=FilterMode.Trilinear;
        stamps[key]=tex;return tex;
    }
    static string Landscape(string area){
        switch(area){
            case "德特茅斯":return "scene-town";
            case "遗忘十字路":return "scene-crossroads";
            case "苍绿之径":return "scene-green";
            case "雾之峡谷":return "scene-fog";
            case "王后花园":return "scene-gardens";
            case "真菌荒地":return "scene-fungal";
            case "水晶山峰":return "scene-mines";
            case "泪水之城":return "scene-city";
            case "皇家水道":return "scene-water";
            case "呼啸悬崖":return "scene-cliffs";
            case "安息之地":return "scene-rest";
            case "深邃巢穴":return "scene-depths";
            case "王国边缘":return "scene-edge";
            case "古老盆地":return "scene-basin";
            case "白色宫殿":return "scene-palace";
            case "神居":return "scene-gods";
            default:return null;
        }
    }
    void Vista(Room v,float x,float y,float w,float strength){
        var name=Landscape(v.area);
        if(name==null)return;
        var sketch=Plate(name);
        var tint=Color.Lerp(Wash(v),linen,.67f);
        Center(halo,x,y,w*1.6f,w*.8f,Fade(Wash(v),strength*.22f));
        if(sketch)Center(sketch,x,y,w,w*.51744f,Fade(tint,strength));
    }
    void SealArt(){
        flourish=Plate("quills");rose=Plate("rose");seal=Plate("seal");lamp=Plate("lamp");
        foreach(var n in a.notes)Plate("sign-"+n.icon);
    }
    void PaperGround(float mid,float top){
        if(!nocturne){nocturne=Plate("nocturne");border=Plate("vellum");}
        Image(Texture2D.whiteTexture,new Rect(0,0,width,height),deep);
        Image(nocturne,new Rect(0,0,width,height),new Color(.72f,.77f,.84f));
        Image(border,new Rect(mid-750,top,1500,900),Fade(pearl,.65f));
        Center(fog,mid,top+447,1440,888,Fade(deep,.29f));
        for(int j=1;j<=44;j++){
            float x=Mathf.Repeat(j*618.1f,1410)-705,y=Mathf.Repeat(j*159.76f,797);
            float s=Mathf.Sin(j+Time.unscaledTime*.5f),r=2.5f+(j%8);
            Center(spark,mid+x,top+45+y+4*s,r,r*1.24f,Fade(ice,.37f+.21f*s));
        }
    }
    void Emblem(string icon,float x,float y,float scale,Color tone){
        var texture=Plate("sign-"+icon);
        if(texture)Center(texture,x,y,scale,scale,tone);
    }
    static Color MarkColor(Note n){
        switch(n.icon){
            case "stag":case "tram":case "spring":return aqua;
            case "bench":return ivory;
            case "boss":return coral;
            case "dream":return new Color(.89f,.78f,1);
            default:return linen;
        }
    }
    void Insignia(Note n,Vector2 p,float size,bool selected=false){
        float x=p.x,y=p.y;
        var inkColor=selected?gold:MarkColor(n);
        if(!selected&&n.chapter==Note.Transit&&!n.Accessible)inkColor=Color.Lerp(inkColor,ash,.70f);
        Center(halo,x,y,size*2.1f,size*2.1f,deep);
        Center(orb,x,y,size*1.16f,size*1.16f,Fade(inkColor,selected?.97f:.62f));
        Center(orb,x,y,size*1.06f,size*1.06f,ink);
        Emblem(n.icon,x,y,size,inkColor);
    }
    void Compass(float x,float y,float radius,float alpha){
        Center(rose,x,y,radius*2,radius*2,Fade(linen,alpha));
    }
    // Reuse a single sheet for both the HUD and the journal. The anchor is
    // always a measured room or door position; only the drawing may move.
    readonly List<Rect> reserved=new List<Rect>();
    readonly HashSet<Note> painted=new HashSet<Note>();
    static readonly Vector2[] inkOffsets={new Vector2(0,-1),new Vector2(-.88f,-.75f),new Vector2(.88f,-.75f),
        new Vector2(-1.12f,-.15f),new Vector2(1.12f,-.15f),new Vector2(0,1),new Vector2(-.85f,.86f),new Vector2(.85f,.86f)};
    static Rect Around(Vector2 c,float w,float h)=>new Rect(c.x-w/2,c.y-h/2,w,h);
    static bool Free(Rect b,List<Rect> used){
        for(int i=0;i<used.Count;i++)if(b.Overlaps(used[i]))return false;
        return true;
    }
    static readonly Vector2[] outerAngles={new Vector2(-.43f,-.90f),new Vector2(.43f,-.90f),new Vector2(-.90f,-.43f),new Vector2(.90f,-.43f),
        new Vector2(-.43f,.90f),new Vector2(.43f,.90f),new Vector2(-.90f,.43f),new Vector2(.90f,.43f)};
    bool PlaceInk(Note n,Vector2 pt,Rect bounds,float size,bool label,bool chart,bool selected=false){
        if(float.IsNaN(pt.x+pt.y)||painted.Contains(n))return false;
        var avoidBoxes=chart?placed:reserved;
        float radius=size*.61f;
        var color=selected?gold:MarkColor(n);
        string caption=label?n.Landmark:"";
        float w=label?caption.Length*16+12:0;
        for(int modeIndex=label?0:1;modeIndex<=1;modeIndex++){
            bool words=modeIndex==0;
            int passes=chart&&overview?9:1;
            for(int i=chart?-1:0;i<inkOffsets.Length*passes;i++){
                var dirs=i>=8&&i/8%2==1?outerAngles:inkOffsets;
                int ring=(i+8)/16;
                var offset=i<0?Vector2.zero:dirs[i%8]*(radius+(chart?10:size*.52f)+14*ring);
                var p=pt+offset;
                var box=Around(p,radius*2+3,radius*2+3);
                if(words){
                    box.y-=21;box.height+=21;box.width=Math.Max(w,box.width);box.x=p.x-box.width*.5f;
                }
                if(box.x<bounds.x||box.xMax>bounds.xMax||box.y<bounds.y||box.yMax>bounds.yMax||!Free(box,avoidBoxes))continue;
                if(i>=0){
                    var tip=p-offset.normalized*(radius-1);
                    Thread(pt,tip,Fade(color,.7f),1.45f);
                    Center(orb,pt.x,pt.y,3.6f,3.6f,color);
                }
                Insignia(n,p,size,selected);
                if(words){
                    Center(halo,p.x,p.y-radius-11,w*2.29f,58,Fade(deep,.99f));
                    Center(halo,p.x,p.y-radius-11,w*1.93f,51,Fade(deep,.90f));
                    Title(caption,p.x,p.y-radius-11,w,16,color);
                }
                avoidBoxes.Add(box);painted.Add(n);return true;
            }
        }
        return false;
    }
}
}
