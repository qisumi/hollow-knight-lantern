using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace Wayfinder {
public sealed partial class Survey {
    static readonly Color ivory=new Color(.99f,.985f,.947f),silver=new Color(.78f,.827f,.882f),pearl=new Color(.98f,.934f,.788f),ash=new Color(.49f,.56f,.65f),ice=new Color(.65f,.847f,.94f);
    static Color Fade(Color c,float a){c.a*=a;return c;}
    Texture2D fog,orb,spark,flourish,trail,vignette,terrain;
    Font script;
    float width,height;
    readonly Dictionary<int,GUIStyle> styles=new Dictionary<int,GUIStyle>();
    void PickFont(){
        script=Resources.FindObjectsOfTypeAll<Font>().FirstOrDefault(f=>f.name=="NotoSerifCJKsc-Regular");
        if(!script)script=Font.CreateDynamicFontFromOSFont(new[]{"SimSun","宋体","Microsoft YaHei","Microsoft YaHei UI","微软雅黑","SimHei","Songti SC","Heiti SC","Arial Unicode MS"},30);
        styles.Clear();
    }
    static Texture2D Make(int w,int h,Func<float,float,float> opacity){
        Color32[] px=new Color32[w*h];
        for(int y=0;y<h;y++)for(int x=0;x<w;x++)px[y*w+x]=new Color32(255,255,255,(byte)(255*Mathf.Clamp01(opacity(2f*x/(w-1)-1,2f*y/(h-1)-1))));
        var img=new Texture2D(w,h,TextureFormat.RGBA32,false);
        img.wrapMode=TextureWrapMode.Clamp;img.filterMode=FilterMode.Bilinear;img.SetPixels32(px);img.Apply(false,true);
        return img;
    }
    static float Sq(float a)=>a*a;
    static float Bell(float a)=>Mathf.Exp(-a*a);
    Texture2D thread,halo;
    void Thread(Vector2 x,Vector2 y,Color col,float size){
        var d=y-x;float len=d.magnitude;
        if(len<.15f)return;
        var m=GUI.matrix;
        GUI.matrix=m*Matrix4x4.TRS(x,Quaternion.Euler(0,0,Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg),Vector3.one);
        Image(thread,new Rect(0,-size,len,size*2),col);GUI.matrix=m;
    }
    void CreateArt(){
        thread=Make(4,24,(x,y)=>1-Mathf.SmoothStep(0,1,Mathf.Clamp01((Math.Abs(y)-.08f)*1.42f)));
        halo=Make(112,112,(x,y)=>Mathf.Exp(-3.7f*(x*x+y*y)));
        fog=Make(180,136,(x,y)=>1-Mathf.SmoothStep(0,1,Mathf.Pow(x*x*x*x+y*y*y*y,.73f)));
        orb=Make(64,64,(x,y)=>1-Mathf.SmoothStep(0,1,Mathf.Clamp01((x*x+y*y-.72f)*4)));
        spark=Make(80,96,(x,y)=>Mathf.Exp(-7*(x*x+y*y))*.38f+Bell(x*23)*Bell(y*2.6f)+Bell(y*27)*Bell(x*3.1f)+Mathf.Exp(-42*(x*x+y*y)));
        vignette=Make(260,150,(x,y)=>.86f+.1f*(x*x+y*y)+.012f*Mathf.PerlinNoise(6*x,6*y));
        trail=Make(256,6,(x,y)=>Mathf.Pow(1-x*x,.86f)*(1-y*y));
        flourish=Make(980,124,(x,y)=>{
            x=Math.Abs(x)*490f;y*=62f;
            float v=0;
            void stroke(float cy,float r,float strength=1){v=Math.Max(v,Bell((y-cy)/r)*strength);}
            if(x<14)stroke((14-x)*1.45f,2.1f);
            if(x<14)stroke(-(14-x)*1.45f,2.1f);
            if(x<4)stroke(0,6-x);
            if(x>17&&x<490)stroke(0,2*Mathf.Pow((490-x)/473,.6f)+.32f);
            if(x>20&&x<147){
                float u=(x-20)/127;
                float bump=(float)Math.Sin(Math.PI*u);
                stroke(26*bump*Bell(u*1.85f),1+3.6f*bump*bump);
                stroke(-21*bump*Bell(u*2.3f),1+2.8f*bump*bump);
            }
            if(x>26&&x<89){
                float u=(x-26)/63;
                stroke(10+35*u-13*u*u,1+3.4f*Mathf.Sin(Mathf.PI*u));
                stroke(10+22*u-8*Mathf.Sin(Mathf.PI*u),1.3f);
            }
            if(x>90&&x<223){
                float u=(x-90)/133;
                stroke(25*Mathf.Sin(Mathf.PI*u)*Bell(u*1.5f),1+1.45f*Mathf.Sin(Mathf.PI*u));
            }
            if(x>64&&x<96)stroke(-9-10*Mathf.Sin(Mathf.PI*(x-64)/32),1.7f);
            if(x>168&&x<184)stroke(0,8-Mathf.Abs(x-176)+.1f);
            return v;
        });
    }
    void Image(Texture2D tex,Rect r,Color c){
        GUI.color=c;GUI.DrawTexture(r,tex);GUI.color=Color.white;
    }
    void Center(Texture2D img,float x,float y,float w,float h,Color col)=>Image(img,new Rect(x-w*.5f,y-h*.5f,w,h),col);
    void Line(Vector2 x,Vector2 y,Color col,float size=1.4f){
        var d=y-x;float len=d.magnitude;
        if(len<.1f)return;
        var m=GUI.matrix;float angle=Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg;
        GUI.matrix=m*Matrix4x4.TRS(x,Quaternion.Euler(0,0,angle),Vector3.one);
        Image(Texture2D.whiteTexture,new Rect(0,-size*.5f,len,size),col);GUI.matrix=m;
    }
    void Pin(Vector2 p,float r,Color col,bool fill=false){
        Center(spark,p.x,p.y,5.7f*r,7*r,Fade(col,fill?.7f:.28f));
        if(fill){
            var m=GUI.matrix;GUI.matrix=m*Matrix4x4.TRS(p,Quaternion.Euler(0,0,45),Vector3.one);
            Center(Texture2D.whiteTexture,0,0,r*1.33f,r*1.33f,col);GUI.matrix=m;
        }else{
            Vector2 h=new Vector2(r*.8f,0),v=new Vector2(0,r*1.22f);
            Line(p+h,p+v,col,1.6f);Line(p-h,p+v,col,1.6f);Line(p-h,p-v,col,1.6f);Line(p+h,p-v,col,1.6f);
        }
    }
    void PlayerDot(Vector2 p,float r){
        Center(orb,p.x,p.y,r*2+5,r*2+5,new Color(.025f,.04f,.075f));
        Center(spark,p.x,p.y,r*8,r*10,ice);Center(orb,p.x,p.y,r*2,r*2,ivory);
    }
    void Text(string s,float x,float y,float w,float h,int size,Color c,TextAnchor align=TextAnchor.MiddleCenter,bool wrap=false){
        int key=size*100+(int)align*2+(wrap?1:0);
        if(!styles.TryGetValue(key,out var style)){
            style=new GUIStyle{font=script,fontSize=size,alignment=align,wordWrap=wrap,richText=false,clipping=TextClipping.Clip};
            style.normal.textColor=Color.white;styles[key]=style;
        }
        Rect r=new Rect(x,y,w,h);
        if(!wrap&&size>13&&style.CalcSize(new GUIContent(s)).x>w+1){Text(s,x,y,w,h,size-1,c,align,false);return;}
        GUI.color=new Color(0,0,0,c.a*.84f);GUI.Label(new Rect(x+1,y+1.5f,w,h),s,style);
        GUI.color=c;GUI.Label(r,s,style);GUI.color=Color.white;
    }
    void Title(string s,float cx,float y,float w,int sz,Color c)=>Text(s,cx-w*.5f,y-sz,w,sz*2,sz,c);
    void Div(float cx,float y,float w,float a=1)=>Center(flourish,cx,y,w,w*.1265f,Fade(ivory,a));
}
}
