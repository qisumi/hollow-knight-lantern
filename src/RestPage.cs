using System;
using UnityEngine;
namespace Wayfinder {
public sealed partial class Survey {
    string TravelHint(){
        string s=(padHints?icons==playstation?"R3":"按下右摇杆":"T")+"   长椅与设置";
        var b=Best;
        if(b==null)return s;
        if(fromHere<=b.steps)return s+(fromHere==b.steps?"      ·      无需传送":"      ·      直接走更近");
        return s+"      ·      推荐 "+b.label+"   余 "+b.steps+" 室";
    }
    void TravelPage(float mid,float top){
        string yes=padHints?icons[0]:"回车",no=padHints?icons[1]:"Esc";
        bool confirming=confirmSeat!=null||departing!=null;
        Title(confirming?"启  程":optionsPage?"旅  途  设  置":"长  椅  传  送",mid,top+75,540,39,ivory);
        Div(mid,top+125,496);
        if(confirming){
            var b=confirmSeat??departing;
            DrawSeat(mid,top+304,1.28f,pearl);
            Title(b.place.area,mid,top+422,580,23,silver);
            Title(b.label,mid,top+480,660,35,ivory);
            Title("前往这张长椅，并将它设为新的重生点？",mid,top+568,920,25,pearl);
            Title("抵达后恢复体力，清空灵魂。原有暗影仍留在原处。",mid,top+626,960,20,silver);
            Div(mid,top+704,369,.77f);
            Title(departing!=null?"启程中…":yes+"    确认启程               "+no+"    留在这里",mid,top+786,790,23,ivory);
            return;
        }
        string help;
        if(optionsPage){
            Title("所有存档共用，随时可以开关",mid,top+159,820,19,silver);
            DrawSetting(mid,top,0,"自动拾取吉欧","让小虫拾回掉落的吉欧，沿用蜂群集结的拾取范围。");
            DrawSetting(mid,top,1,"死亡保留吉欧","倒下时保留随身吉欧。暗影仍会出现，击败它可修复灵魂容器。");
            DrawSetting(mid,top,2,"首领快速重试","战败后照常复活。十五秒内起身就回到战场入口，暂停可取消。");
            DrawSetting(mid,top,3,"首领血条","战斗时隐去地图，显示当前阶段的生命。多位首领同时出战时分段显示。");
            DrawSetting(mid,top,4,"骨钉自动锁定","挥击时瞄准最近的敌人，移动方向不变。按住上或下可自行瞄准。");
            DrawSetting(mid,top,5,"骨钉延伸","普通挥击的刀光和攻击范围放大 12%，可与修长之钉、骄傲印记叠加。");
            DrawSetting(mid,top,6,"攻击间隔缩短","连续挥击的间隔缩短 15%，可与快速劈砍叠加。仍需逐次按下攻击。");
            DrawSetting(mid,top,7,"辅助下劈","按住跳跃，落向可反弹的尖刺、锯片或紫蘑菇时自动下劈。松手即停。");
            help="左右   返回长椅           上下   选择设置           "+yes+"   切换           "+no+"   返回手札";
        }else{
            float left=mid-312,right=mid+300;
            Title("可用的长椅    "+(SelectedSeat==null?0:seatIndex+1)+"  /  "+choices.Count,left,top+194,520,25,ivory);
            Center(trail,left,top+231,548,2.5f,silver);
            int start=Mathf.Clamp(seatIndex-3,0,Math.Max(0,choices.Count-8));
            for(int i=start;i<choices.Count&&i<start+8;i++){
                var s=choices[i];float y=top+274+64*(i-start);
                bool sel=i==seatIndex;
                if(sel){
                    Center(fog,left,y,617,92,Fade(ice,.15f));
                    Pin(new Vector2(left-251,y),7,pearl);
                }
                Text(s.label,left-224,y-21,189,42,sel?24:22,sel?ivory:silver,TextAnchor.MiddleLeft);
                Text(s.place.area,left-19,y-21,171,42,19,sel?pearl:Fade(silver,.8f),TextAnchor.MiddleLeft);
                string dist=s.steps==Infinity?"—":s.steps==0?"同室":s.steps+" 室";
                Text(dist,left+122,y-21,112,42,20,s==Best?gold:silver,TextAnchor.MiddleRight);
            }
            if(choices.Count==0){
                DrawSeat(mid,top+380,1.05f,silver);
                Title("坐下休息，手札便会记下这张长椅",mid,top+504,980,25,pearl);
            }
            var b=SelectedSeat;
            if(b!=null){
                DrawSeat(right,top+286,1.05f,b==Best?pearl:silver);
                Title(b.label,right,top+383,527,30,ivory);
                Title(Recorded(b,a.p)?(Checkpoint(b,a.p)?"已记下   ·   当前重生点":"已记下这张长椅"):"当前重生点   ·   坐下休息后记入手札",right,top+429,545,19,silver);
                Div(right,top+478,352,.71f);
                bool hasGoal=ranked!=null&&!ranked.done&&ranked.room!=null;
                Title(hasGoal?"前往   "+ranked.title:"自由探索",right,top+533,545,24,ivory);
                string next=b.steps==Infinity?"尚无已知的畅通路线":b.steps==0?"目标就在长椅所在房间":"从此处出发    "+b.steps+" 室";
                if(b==Best&&b.steps<fromHere)next="推荐    ·    "+next+(fromHere==Infinity?"":"    ·    少走 "+(fromHere-b.steps)+" 室");
                else if(b.steps<Infinity&&b.steps>=fromHere)next+=b.steps==fromHere?"    ·    与现在等距":"    ·    直接走更近";
                Title(hasGoal?next:"先在手札里选择一件遗漏物品，即可比较路程",right,top+582,567,21,pearl);
                string step=b.first==null?"":b.first.Name+"    ·    "+b.first.b.Name;
                if(hasGoal&&!ranked.ready)step+=(step.Length==0?"":"    ·    ")+"尚缺获取条件";
                Title(step,right,top+627,570,20,silver);
                string why=BlockReason(b);
                Title(why??(yes+"    前往此处"),right,top+715,550,why==null?25:19,why==null?ivory:silver);
            }
            help="左右   旅途设置         上下   选择长椅         "+(padHints?icons[4]:"PgUp / PgDn")+"   翻页         "+yes+"   选择         "+no+"   返回手札";
        }
        Center(trail,mid,top+795,1260,2.7f,silver);
        Title(help,mid,top+835,1360,21,ivory);
        Title("游戏已暂停",mid,top+876,660,17,silver);
    }
    void DrawSetting(float x,float top,int i,string title,string hint){
        float y=top+217+i*75;
        bool focus=i==optionIndex,on=Setting(i);
        if(focus){
            Center(fog,x,y+1,1110,89,Fade(ice,.14f));
            Pin(new Vector2(x-432,y-13),7,pearl);
        }
        Text(title,x-392,y-35,500,42,focus?27:24,focus?ivory:silver,TextAnchor.MiddleLeft);
        Text(on?"开":"关",x+232,y-35,150,42,25,on?pearl:silver,TextAnchor.MiddleRight);
        if(on)Pin(new Vector2(x+328,y-14),4.5f,pearl,true);
        Text(hint,x-392,y+1,825,32,18,focus?pearl:silver,TextAnchor.MiddleLeft);
        if(i<SettingCount-1)Center(trail,x,y+38,977,1.8f,Fade(silver,.57f));
    }
    Texture2D seatPrint;
    void DrawSeat(float cx,float y,float scale,Color col){
        if(!seatPrint)seatPrint=EngraveSeat();
        Center(halo,cx,y-27*scale,397*scale,255*scale,Fade(ice,.11f));
        Center(trail,cx,y+55*scale,382*scale,3*scale,Fade(silver,.65f));
        Center(seatPrint,cx,y-12*scale,256*scale,152*scale,col);
        for(int side=-1;side<=1;side+=2)Center(spark,cx+side*90*scale,y-51*scale,37,54,Fade(pearl,.52f));
        Center(spark,cx,y-77*scale,51+7*wave,70+8*wave,Fade(pearl,.81f));
    }
    // A small original etching, rasterized once at triple size to keep
    // the tight scrolls and tapered stems smooth at different UI scales.
    Texture2D EngraveSeat(){
        const int W=768,H=456;
        var pixels=new Color32[W*H];
        Vector2 P(float x,float y)=>new Vector2(W/2+3*x,H/2-3*(y+12));
        void Stroke(Vector2 u,Vector2 v,float w,float t=1){
            float rad=1.5f*w;
            int xs=Math.Max(0,(int)(Mathf.Min(u.x,v.x)-rad-1)),xe=Math.Min(W-1,(int)(Mathf.Max(u.x,v.x)+rad+1));
            int ys=Math.Max(0,(int)(Mathf.Min(u.y,v.y)-rad-1)),ye=Math.Min(H-1,(int)(Mathf.Max(u.y,v.y)+rad+1));
            var d=v-u;float k=1/Mathf.Max(.0001f,d.sqrMagnitude);
            for(int y=ys;y<=ye;y++)for(int x=xs;x<=xe;x++){
                var p=new Vector2(x+.5f,y+.5f)-u;
                float gap=(p-d*Mathf.Clamp01(Vector2.Dot(p,d)*k)).magnitude;
                byte a=(byte)(255*t*Mathf.Clamp01(rad+.5f-gap));
                int index=y*W+x;
                if(a>pixels[index].a)pixels[index]=new Color32(255,255,255,a);
            }
        }
        for(int side=-1;side<=1;side+=2){
            Vector2 F(float x,float h)=>P(x*side,h);
            void Curl(Vector2 a,Vector2 b,Vector2 c,Vector2 d,float w,float glow=1){
                var prev=a;
                for(int k=1;k<=27;k++){
                    float u=k/27f,t=1-u;
                    var v=a*(t*t*t)+3*b*(t*t*u)+3*c*(t*u*u)+d*(u*u*u);
                    Stroke(prev,v,w*(.63f+.55f*Mathf.Sin(u*Mathf.PI)),glow);prev=v;
                }
            }
            Curl(F(0,-63),F(39,-64),F(42,-37),F(93,-42),2.6f);
            Curl(F(0,-57),F(39,-59),F(36,-31),F(88,-36),1.3f,.8f);
            Curl(F(0,6),F(55,-10),F(50,-53),F(23,-37),2.35f);
            Curl(F(23,-37),F(12,-25),F(32,-20),F(29,-31),2.1f);
            Curl(F(30,6),F(50,-2),F(57,-28),F(47,-39),1.67f);
            Curl(F(88,6),F(51,0),F(50,-33),F(70,-29),2.45f);
            Curl(F(70,-29),F(85,-24),F(71,-10),F(69,-20),2);
            Curl(F(85,-35),F(81,-13),F(82,-6),F(68,5),1.25f);
            Curl(F(2,-7),F(25,-12),F(10,-40),F(0,-48),1.83f);
            Curl(F(38,2),F(57,-18),F(60,-6),F(59,4),1.6f);
            Stroke(F(0,-39),F(5,-28),1.64f);Stroke(F(5,-28),F(0,-18),1.64f);
            Stroke(F(89,-42),F(89,11),2.5f);
            Stroke(F(90,-56),F(90,-46),4.5f);Stroke(F(90,-47),F(90,-41),1.6f);
            Curl(F(95,14),F(121,1),F(115,-26),F(102,-19),2.65f);
            Curl(F(102,-19),F(90,-12),F(101,0),F(106,-10),2.4f);
            Curl(F(87,17),F(95,37),F(75,44),F(95,55),3.55f);
            Curl(F(84,20),F(80,40),F(57,42),F(64,27),2.4f);
            Curl(F(84,16),F(60,24),F(42,15),F(0,28),1.7f);
            Curl(F(1,28),F(16,23),F(12,41),F(4,33),1.53f);
        }
        for(int i=0;i<3;i++)Stroke(P(-102,7+4*i),P(102,7+4*i),i==2?2.7f:1.67f);
        var tex=new Texture2D(W,H,TextureFormat.RGBA32,true);
        tex.wrapMode=TextureWrapMode.Clamp;tex.filterMode=FilterMode.Trilinear;
        tex.SetPixels32(pixels);tex.Apply(true,true);
        return tex;
    }
}
}
