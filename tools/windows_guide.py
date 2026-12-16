"""Build the Windows booklet from repository screenshots on macOS with ReportLab."""
from pathlib import Path
from reportlab.pdfgen import canvas
from reportlab.pdfbase import pdfmetrics as fm
from reportlab.pdfbase.ttfonts import TTFont
from reportlab.lib.colors import HexColor
from reportlab.lib.pagesizes import A4

root=Path(__file__).resolve().parents[1]
out=root/'docs/windows'
dest=out/'安装与使用说明.pdf'
for key,f,n in [('H','STHeiti Medium.ttc',1),('L','STHeiti Light.ttc',1),('S','Supplemental/Songti.ttc',1),('B','Supplemental/Baskerville.ttc',4),('I','Supplemental/Baskerville.ttc',2)]:
    fm.registerFont(TTFont(key,'/System/Library/Fonts/'+f,subfontIndex=n))
W,H=A4
c=canvas.Canvas(str(dest),pagesize=A4,pageCompression=1,invariant=1)
c.setCreator('Lantern')
c.setTitle('寻路手札 1.4.1-preview.2 ｜ 安装与使用说明');c.setAuthor('寻路手札');c.setSubject('Steam Windows 1.5.12620')
ink='#102437';text='#233946';soft='#445F69';paper='#FAF9F4';blue='#2F5966';gold='#876126';rule='#B9C9C8';cream='#EFDEB1';white='#FFFFFF';lt='#E8F0EE'
l=40;r=W-40;m=W/2;bw=r-l
def color(a):return HexColor(a)
def box(x,y,w,h,k):
    c.setFillColor(color(k));c.rect(x,H-y-h,w,h,fill=1,stroke=0)
def line(x,y,x2,y2,k=rule,w=.55):
    c.setStrokeColor(color(k));c.setLineWidth(w);c.line(x,H-y,x2,H-y2)
def t(x,y,s,f='L',sz=11,k=text,a='left',width=None):
    w=fm.stringWidth(s,f,sz)
    if width and w>width: sz*=width/w; w=width
    if a=='center':x-=w*.5
    if a=='right':x-=w
    if x+w>r+1 or x<l-1 or sz<8.8:raise ValueError((round(x+w,1),sz,s))
    bad=set(i for i in s if ord(i) not in fm.getFont(f).face.charWidths)
    if bad:raise ValueError((f,bad))
    c.setFont(f,sz);c.setFillColor(color(k));c.drawString(x,H-y,s)
def lines(x,y,ss,wd=bw,sz=11,dy=18,f='L',k=text):
    for i,s in enumerate(ss): t(x,y+i*dy,s,f,sz,k,width=wd)
def mark(x,y,d,k,filled=False):
    p=c.beginPath();p.moveTo(x,H-y+d);p.lineTo(x+d*.69,H-y);p.lineTo(x,H-y-d);p.lineTo(x-d*.69,H-y);p.close()
    c.setLineWidth(.9);c.setFillColor(color(k));c.setStrokeColor(color(k));c.drawPath(p,stroke=1,fill=int(filled))
def motif(x,y,k):
    for s in [1,-1]:
        line(x+8*s,y,x+s*32,y,k,.4)
        p=c.beginPath();p.moveTo(x+4*s,H-y);p.curveTo(x+13*s,H-y+13,x+20*s,H-y-6,x+25*s,H-y);p.curveTo(x+20*s,H-y+6,x+13*s,H-y-13,x+4*s,H-y);c.setStrokeColor(color(k));c.setLineWidth(.55);c.drawPath(p)
    mark(x,y,6,k);mark(x,y,1.7,k,True)
def base(page,title,sec):
    box(0,0,W,H,paper);box(0,0,W,108,ink)
    t(l,29,'L A N T E R N     /     1.4.1-preview.2','B',10,cream)
    t(r,29,'HOLLOW KNIGHT     ·     STEAM   /   WINDOWS','B',9,cream,'right')
    line(l,42,m-41,42,'#627D89',.5);motif(m,42,cream);line(m+41,42,r,42,'#627D89',.5)
    t(l,83,title,'S',27,white)
    t(r,82,sec,'H',11.5,cream,'right')
    line(l,795,r,795)
    t(l,817,'寻路手札   /   空洞骑士     1.5.12620','L',9,soft)
    motif(m,813,gold)
    t(r,817,'0'+str(page)+'    /    06','B',11,blue,'right')
    c.bookmarkPage(str(page));c.addOutlineEntry(title,str(page))
def heading(y,s):
    mark(l+4,y-5,5.9,gold,True);t(l+19,y,s,'S',16.5,ink)
def shot(x,y,w,name):
    h=w*.625
    c.drawImage(str(root/'docs/screenshots'/(name+'.png')),x,H-y-h,w,h)
    key='zoom-'+name
    c.bookmarkPage(key,fit='FitR',left=x-2,bottom=H-y-h-2,right=x+w+2,top=H-y+2)
    c.linkRect('',key,(x,H-y-h,x+w,H-y),relative=0,thickness=0)
    c.setStrokeColor(color('#A78C51'));c.setLineWidth(.55);c.rect(x-2,H-y-h-2,w+4,h+4,fill=0,stroke=1)
def item(y,no,title,body):
    t(l,y+2,no,'I',20,gold)
    t(l+37,y,title,'H',13,ink)
    lines(l+37,y+20,body,bw-37,10.9,17)
def label(y,title,desc):
    t(l,y,title,'H',11.3,blue)
    lines(l+103,y,desc,bw-103,10.8,17)
def note(top,h,title,body):
    box(l,top,bw,h,lt);box(l,top,2,h,blue)
    t(l+14,top+20,title,'H',11.8,blue)
    lines(l+14,top+39,body,bw-28,10.5,16.5)

def pair(y, first, second):
    w=(bw-21)/2
    for x,(image,caption) in zip([l+2,r-w-2],[first,second]):
        shot(x,y,w,image)
        t(x+w/2,y+w*.625+20,caption,'L',10.2,soft,'center',w)
def table(y,rows,step=25):
    for j,row in enumerate(rows):
        v=y+step*j
        if not j:box(l,v,bw,step,blue)
        elif j%2:box(l,v,bw,step,'#EEF2EF')
        for i,word in enumerate(row):
            t([l+12,l+225,l+374][i],v+step*.68,word,'H' if not j else 'L',10.5,
              white if not j else text,width=[208,142,131][i])
    line(l,y+step*len(rows),r,y+step*len(rows))
def end():c.showPage()

base(1,'寻路手札','安装与使用说明   /   开始')
heading(144,'先确认游戏版本')
lines(l,169,['适用于 Windows x64 的 Steam 版《空洞骑士》1.5.12620。建议将游戏语言设为简体中文。',
 '安装器未签名，运行前请确认试用包来源可信。无需安装 Python、.NET 或第三方 Mod 管理器。'])
line(l,207,r,207)
item(234,'01','完全退出游戏，解压 ZIP',['右键压缩包，选择「全部解压」。打开解压后的「寻路手札」文件夹。'])
item(292,'02','双击 Lantern.exe，确认目录',['确认目录后选「是」。支持升级手札 1.3.1、1.3.2、1.4.0 和 1.4.1-aim.1。',
 '没找到游戏时，在 Steam 库右键游戏，选「管理 → 浏览本地文件」，手动选择 hollow_knight.exe。'])
item(368,'03','从 Steam 正常启动',['读档后按 G 或短按左摇杆，打开手札会自动暂停。以后无需重复运行安装器。'])
shot(l+2,419,252,'options')
t(l+279,443,'也可以从暂停菜单打开','S',15.1,ink)
t(l+279,472,'暂停  →  选项  →  寻路手札','H',12.2,blue)
lines(l+279,501,['在「键盘」下方找到手札。','从这里进入，退出后会回到选项页。','过场、标题画面和禁止暂停时不可用。'],bw-279,10.6,18)
t(l+279,558,'配图来自 macOS 隔离游戏副本。','L',9.7,soft)
t(l+279,575,'部分阅读器支持点击截图放大。','L',9.7,soft)
heading(618,'回退、修复与卸载')
label(647,'版本不匹配',['请检查 Steam 分支。旧版 1.5.78.11833 不适用。已有其他加载器时，',
 '先通过原管理器恢复原版。安装器不会读取玩家存档。'])
label(698,'回退至 1.4.0',['退出游戏，再次运行本包安装器。在已安装提示中选「否」，再确认回退。',
 '选「取消」保持现状。如检测到安装不完整，请按提示修复。'])
label(749,'卸载手札',['在已安装提示中选「是」。游戏进度与已记录的长椅会保留。',
 '请保留游戏目录下的 Lantern-1.5.12620.backup.json 原版清单备份。'])
end()

base(2,'跟着出口找收集品','导航   /   按键速查')
heading(144,'拿到冲刺能力')
lines(l,168,['在手札里左右翻到「能力」，上下选「蛾翼披风」，选中即追踪。按 V 或手柄 A 查看房间路线。',
 '合上手札，跟着金色空心菱形找出口。换房后会重新寻路。白点是你，小菱形是遗漏的物品。'])
pair(211,('journal','本室地形  /  右侧选目标'),('waypoint','游戏画面  /  看右上小地图和出口箭头'))
heading(424,'平时最常用的按键')
table(442,[
 ('操作','键盘','手柄 · Xbox 布局'),
 ('打开手札 / 返回','G / Esc','短按左摇杆 / B'),
 ('切换类别 / 选择目标','左右 / 上下方向键','十字键或摇杆'),
 ('切换本室图与舆图 / 商店详见第 6 页','V','A，合并店铺按两次'),
 ('本室图切换收集范围','斜线键 /','X'),
 ('舆图与全境图之间切换','M','X'),
 ('打开旅人笔记 / 翻 8 项','F / PgUp 或 PgDn','短按 Y / LB 或 RB'),
 ('进长椅页，更改设置','T','按下右摇杆'),
 ('避开出口，再按恢复','B','RT'),
 ('清除绕行，恢复就近推荐','R','长按 Y'),
 ('切换小地图、仅路标或隐藏指引','H','LT')],22)
note(703,74,'没看到小地图？',['在能自由行动的房间按 H，或在手札中按 LT，切到「完整指引」。首领血条出现时小地图会让位。',
 '若摇杆按键已绑定原版动作，请从暂停菜单进入。PlayStation 的 ×、○、□、△ 对应 A、B、X、Y。'])
end()

base(3,'一眼找到常去的地方','全境图   /   地标引路')
heading(145,'按 M，或依次按手柄 A 和 X')
lines(l,169,['左右切换图层，上下选择地点。预览时不会改变原收集目标。按 M 或 X 回到舆图。'])
shot(l+2,193,bw-4,'overview')
t(m,534,'图中选中幼虫之家，右侧显示已救数量、地点用途和距离。','L',10.3,soft,'center')
label(568,'五个图层',['常去地点 28 处、交通 16 站、长椅 47 张、探索技巧 28 条、首领打法 47 篇。',
 '图上含尚未探索的区域，多个首领共用战场时会共用一个图标。'])
label(618,'先看通路',['金线表示可以尝试，灰线会提示缺少的条件，点线表示乘车。跨区图是示意图，',
 '只表示会经过哪些房间。实际跳法请看本室地形和门口路标。'])
label(668,'确认引路',['按回车或 A 才会改变目标。想先看细节，按 F 或轻按 Y 查看所选地点的笔记。',
 '例如骨钉匠会显示下次强化的价格，护符店会显示已经拥有的护符数。'])
note(711,66,'办完事，接着找之前的收集品',['回到手札，按 F 再按 R，或按 Y 再按 X。若原目标已完成，手札会按当前筛选重新推荐。'])
end()

base(4,'卡住时翻一页','旅人笔记   /   战斗笔记')
heading(144,'探索时，先看「此地」')
lines(l,168,['从本室图或舆图按 F 或轻按 Y。笔记优先列出当前房间、目标和附近线索。左右换章，上下翻阅。',
 '地图上的提示指到房间后，留意小地图下方的动作说明。读笔记、去过地标都不会增加完成度。'])
pair(210,('trails','紫色蘑菇  /  按住跳跃，对准菇盖'),('places','常去地点  /  看用途、费用和通行条件'))
line(l,406,r,406)
heading(444,'首领战中，直接看当前对手')
lines(l,469,['手札识别到首领且游戏允许暂停时，按 G 或短按左摇杆。先认出招，再找反击和恢复的机会。',
 '按 Esc 或 B 返回。普通房间还可以按 V 或 A 转到完整手札。梦境等没有地图的战斗房只开放笔记。'])
pair(514,('tactics','首领篇  /  可提前查阅想挑战的对手'),('battle-guide','毛里克实战  /  暂停查看辨招与应对'))
note(711,66,'攻略里提到的战场怎么去？',['在笔记里按回车或 A 引路。梦境标记指向入梦处，诸神堂里的挑战指向大厅。'])
end()

base(5,'长椅传送与旅途设置','休息   /   便利功能')
heading(145,'先选目的地，再看哪张长椅更近')
lines(l,169,['手札里按 T 或按下右摇杆，按上下键选择长椅。全境图的长椅层也能用同一按键选中可用长椅。',
 '按回车或 A 查看目的地，再按一次才会启程。确认前按 Esc 或 B 可取消。'])
pair(211,('bench','长椅页  /  比较出发后还要走多少间房'),('settings','旅途设置  /  八项功能可单独切换'))
note(407,72,'旧存档里没有记下的长椅，请起身再坐一次',['手札只会记下主动坐过的固定长椅。当前长椅重生点可以临时使用，重新坐下后才能长期保留。',
 '路过、读档和死亡复活不会新增记录。长椅名单随每份存档独立保存。'])
lines(l,504,['传送会更新重生点、恢复体力并清空灵魂，原有暗影留在原地。请先在安全位置站稳。',
 '战斗中、切换场景或携带完好的娇嫩的花时不能传送。钢魂和神居专用档禁用传送与重试。'],bw,10.5,18)
heading(562,'切换旅途设置')
lines(l,585,['长椅页按左或右进入设置，上下选择，回车或 A 切换。八项默认开启，各档共用，保留已有选择。'],bw,10.5)
line(l,602,r,602)
label(623,'自动拾取吉欧',['小虫会拾取已掉落的吉欧。换房前稍等片刻，让吉欧先入账。'])
label(654,'死亡保留吉欧',['死亡时保留身上的吉欧，新暗影仍会出现。击败它可修复灵魂容器。',
 '关闭后恢复原版规则。旧暗影里的钱不会自动返还，请在再次死亡前取回。'])
label(703,'首领快速重试',['支持的战斗中，复活提示出现后 15 秒内起身返回入口，按暂停可取消。'])
label(736,'首领血条',['战斗时收起地图，显示当前阶段的生命。多名首领会分段显示。'])
label(768,'骨钉自动锁定',['普通挥击瞄准最近的敌人，可边退边打。按住上或下时优先听从手动输入。'])
end()

base(6,'商店清单与跳跃辅助','购物   /   骨钉')
heading(144,'同一家店只占一行')
lines(l,168,['选中合并的店铺，按回车或 A 展开清单。上下看条件，再按回车或 A 看路线。Esc 或 B 返回。',
 '按价格从低到高估算能买几件，只算当前筛选中已解锁的现货。手札不会自动购买。'])
pair(210,('shop-list','斯莱商店  /  14 件商品合成一行'),('shop-detail','随身 1550 吉欧  /  从低价买起可买 5 件'))
line(l,406,r,406)
heading(444,'按住跳跃，左右控制落点')
lines(l,469,['起跳后按住跳跃，落向可反弹的尖刺、锯片或紫蘑菇时会自动下劈。继续按住就能连跳，松手停止。',
 '用方向键或摇杆调整落点。必须命中才能反弹，落点偏了或刚出过刀仍会受伤。酸液和荆棘不能弹。'])
pair(514,('pogo','尖刺走廊  /  起跳后按住跳跃向左走'),('pogo-shroom','紫蘑菇  /  弹起后再移向下一个落点'))
note(711,66,'骨钉延伸与攻击间隔缩短可分别开关',['普通挥击的刀光和判定放大 12%，可叠加修长之钉、骄傲印记。连续挥击间隔缩短 15%，',
 '可与快速劈砍叠加。仍要逐次按攻击，单次伤害和蓄力时间保持原样。'])
end()
c.save()
