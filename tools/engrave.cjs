// Original pen drawings. Run with Node and @resvg/resvg-js 2.6.2 under .tools/render.
// Only the rasterized sheets are loaded by the game. No online or OS font dependencies.
const { Resvg } = require('../.tools/render/node_modules/@resvg/resvg-js')
const fs = require('node:fs')
const out = __dirname + '/../src/art/'
fs.mkdirSync(out,{recursive:true})
let seed=1475
const random=()=> (seed=Math.imul(1664525,seed)+1013904223>>>0)/4294967296
const group=(tr,data,attr='')=>`<g transform="${tr}" ${attr}>${data}</g>`
const at=(x,y,s,a,data)=>group(`translate(${x} ${y}) rotate(${a}) scale(${s})`,data)
const both=data=>data+group('scale(-1 1)',data)
const repeat=(n,cb)=>Array.from({length:n},(_,i)=>cb(i)).join('')
const path=(d,w=1,c='#fff',a=1,f='none')=>`<path d="${d}" stroke="${c}" fill="${f}" stroke-width="${w}" opacity="${a}"/>`
const fill=(d,c='#fff',a=1)=>path(d,0,'none',a,c)
const dot=(x,y,r,c='#fff',a=1)=>`<circle cx="${x}" cy="${y}" r="${r}" fill="${c}" opacity="${a}"/>`
const ring=(r,w,c='#fff',a=1,extra='')=>`<circle r="${r}" fill="none" stroke-width="${w}" stroke="${c}" opacity="${a}" ${extra}/>`
const gem=(x,y,r,c='#fff')=>at(x,y,r,0,fill('M0-1 Q.09-.13 .78 0 Q.09 .13 0 1 Q-.09 .13-.78 0 Q-.09-.13 0-1',c))
function save(name,w,h,data,scale=2){
  const svg=`<svg xmlns="http://www.w3.org/2000/svg" width="${w*scale}" height="${h*scale}" viewBox="0 0 ${w} ${h}" stroke-linecap="round" stroke-linejoin="round">${data}</svg>`
  fs.writeFileSync(out+name+'.png',new Resvg(svg).render().asPng())
}
const ivory='#fff',night='#0a1525'
const wing=fill('M0 0 Q-5 -12 5 -27 Q11 -9 0 0 M0 0 Q6 -12 5 -27 Q4 -15 0 0',ivory,.78)
const drop=path('M0 0 Q-8 -9 0 -19 Q8 -9 0 0',1.4)+dot(0,-9,1.8)
const fancy=both(path('M0 16 C15 6 16 -2 0 -20 M0 26 Q20 8 20 -9 Q15 -4 13 -11 Q11 -19 19 -22 C18 -14 24 -11 26 -14',1.75)+
 fill('M1 18 Q9 14 16 3 Q14 16 1 18 M4 20 Q14 18 20 11 Q14 23 4 20')+dot(21,7,1.8)+dot(26,2,1.15))+
 gem(0,-3,9)+gem(0,26,5)
const icons={
  bench:both(path('M0 -14 Q15 -13 17 -5 V6 H0 M0 -14 Q6 -21 13 -16 C23 -11 10 1 8 -7 Q7 -12 12 -10 M0 0 H17 M16 4 Q18 -9 24 -5 Q28 -2 23 0 M19 6 Q14 8 18 16 H22 M0 7 Q12 6 11 14',2.65)+fill('M0 2 H20 V6 H0'))+gem(0,-9,6),
  stag:both(fill('M2 2 Q18 -2 17 -16 L23 -22 L21 -12 Q29 -17 30 -22 C30 -10 24 -1 12 0 Q23 0 27 -5 Q23 5 8 6 Z M0 4 L14 9 Q9 23 0 24 L3 11 Z')+path('M3 -2 Q15 -6 11 -19 Q6 -11 0 -9 M3 -2 Q16 -2 22 -8',2.3)+dot(11,5,1.8))+gem(0,-4,9)+path('M0 7 V20',2),
  tram:both(path('M0 -20 Q18 -20 18 -10 V10 Q18 14 0 14 M0 -11 H12 V0 H0 M14 14 L21 21 M0 21 H25 M0 17 H13',2.7)+dot(10,7,3))+path('M0 -11V0 M-5 -24 H5',2.7),
  shop:both(fill('M0 -19 Q4 -11 9 -4 Q6 4 0 0 Z M4 -19 L12 -18 L24 -4 Q19 4 12 -2 Z M18 1 L21 0 V18 L0 18 V13 H17 Z')+path('M0 -21 H12 M0 7 Q7 3 10 9 V14',2.3))+dot(0,-25,2),
  forge:fill('M-25 1 L-7 4 L-5 0 L23 0 L23 7 Q8 9 6 13 L8 17 L15 18 L17 23 H-15 L-13 18 L-7 17 L-5 11 Q-19 10 -25 1')+at(-4,-13,1,32,fill('M-13 -7 H6 L10 -10 L14 -9 L13 4 H-11 Z M-4 2 H1 L1 17 H-4Z'))+gem(16,-13,7)+gem(21,-20,3.4),
  spring:both(path('M0 9 C21 9 29 3 16 1 M0 19 Q16 19 22 12 M0 14 Q12 14 15 10',2.3)+fill('M12 4 C20 -9 5 -8 14 -19 C-1 -8 14 -6 12 4'))+fill('M1 4 C8 -10 -5 -10 4 -24 C-13 -8 3 -7 1 4'),
  grub:both(path('M0 -18 C23 -18 20 6 0 6 M15 -1 Q18 9 8 10 M12 8 Q11 15 3 16 M7 15 L3 20 H0 M4 -18 Q10 -25 14 -23',2.4)+dot(7,-7,3.2)+dot(15,-23,1.9))+path('M-3 0 Q0 -2 3 0 M-7 11 H7',1.9),
  dream:both(path('M0 17 C17 1 15 -5 0 -22 M0 7 C-15 -6 4 -6 12 3 Q17 9 5 12 M3 15 Q23 12 20 -5 Q19 -12 14 -17',2.1)+dot(22,5,2.3))+gem(0,16,10)+gem(0,-10,5),
  relic:both(path('M0 22 C16 15 19 8 15 -2 L11 -7 Q14 -16 9 -17 M0 -10 H10 Q24 -16 13 -21 Q7 -24 0 -21 M0 16 Q11 9 10 0 Q9 -5 4 -5 Q1 -4 5 1',2.2)+dot(20,2,2.1))+gem(0,6,6),
  quill:at(0,0,1,39,fill('M0 -25 C-11 -19 -15 -7 -12 3 L-6 5 L-12 6 Q-8 12 -3 14 L0 -21 L2 12 Q11 5 11 1 L7 0 L12 -4 Q13 -15 0 -25')+path('M0 4 L-2 27',2.8))+path('M-23 20 H-8 M-5 20 H15',2),
  blade:at(0,0,1,36,path('M0 -28 Q-8 -12 -6 8 H6 Q9 -15 0 -28 M0 -19 V7 M-12 5 Q-7 13 0 10 Q7 13 12 5 M0 10 V22',2.6)+dot(0,23,3.7))+gem(-15,-11,6),
  flower:repeat(6,i=>at(0,0,1,i*60,path('M0 -6 Q-11 -14 0 -24 Q11 -14 0 -6',2.1)))+gem(0,0,5),
  stage:both(path('M0 -21 Q18 -17 22 -22 C25 -1 17 13 0 21 M0 -15 Q9 -12 17 -16 M0 12 L4 9',2.4)+fill('M4 3 Q5 -7 16 -7 Q15 1 4 3')+dot(18,11,2))+gem(0,-10,4),
  gate:both(path('M0 -23 Q19 -10 17 16 H22 M0 -15 Q11 -3 10 16 H0 M20 -16 Q16 -11 20 -6 M4 17 V10',2.4)+dot(18,-20,2))+gem(0,2,6),
  boss:both(fill('M0 -11 Q11 -5 23 -24 C22 -14 19 -5 14 -2 Q27 -4 28 -12 Q29 -2 15 4 Q14 16 4 21 L0 14 L3 8 Q12 9 11 4 L2 0 Z')+path('M0 -9 V12 M6 18 L10 11 M12 -9 L9 -19 L3 -15',2.2))+gem(0,-19,5),
}
Object.entries(icons).forEach(([id,g])=>save('sign-'+id,64,64,at(32,32,1,0,g),2))
const curl=path('M4 8 C57 -54 58 36 98 6 C112 -4 89 -16 88 -4 Q87 1 92 0 M39 -7 Q67 -22 84 -12 Q67 -14 57 -5 M22 7 C38 -2 66 29 65 2',1.5)
  +fill('M25 -7 Q56 -4 68 8 Q51 -13 25 -7 M66 9 Q98 25 134 -11 Q93 19 66 9 M125 -5 Q156 -18 181 -4 Q152 -13 125 -5')
  +path('M102 2 Q123 -7 157 0 T272 0',1.2)+gem(144,-2,6)+gem(199,3,3.5)
save('quills',570,70,at(285,33,1,0,both(curl)+at(0,-2,.78,0,fancy)))
save('seal',200,200,at(100,100,1,0,
 ring(69,1.5)+ring(64,.75,ivory,.84)+ring(75,1,ivory,.82,'stroke-dasharray="1 6"')+
 repeat(4,i=>at(0,0,1,i*90,gem(0,-78,16)+both(path('M0 -74 C15 -56 31 -89 47 -64 Q38 -70 34 -66 Q20 -54 4 -64',1.2)+dot(14,-79,1.5))))+
 repeat(4,i=>at(0,0,1,i*90+45,at(0,-69,.65,180,drop)))))

// Ink-wash panorama. The city, ferns and dripping vaults recede behind live terrain.
const defs=`<defs>
<radialGradient id="sky" cx=".5" cy=".45" r=".6">
<stop stop-color="#233749"/><stop offset=".6" stop-color="#111e2f"/><stop offset="1" stop-color="#060b16"/></radialGradient>
<radialGradient id="mist"><stop stop-color="#76bcda" stop-opacity=".5"/><stop offset=".55" stop-color="#527b9a" stop-opacity=".15"/><stop offset="1" stop-color="#43617b" stop-opacity="0"/></radialGradient>
<linearGradient id="spire" x2="0" y2="1"><stop stop-color="#7790a7" stop-opacity=".28"/><stop offset=".5" stop-color="#4e708b" stop-opacity=".13"/><stop offset="1" stop-color="#66809f" stop-opacity="0"/></linearGradient>
<linearGradient id="shore" x2="0" y2="1"><stop stop-color="#030610" stop-opacity=".2"/><stop offset=".55" stop-color="#040810" stop-opacity=".76"/><stop offset="1" stop-color="#050914"/></linearGradient>
<linearGradient id="cliff"><stop stop-color="#04060e"/><stop offset=".65" stop-color="#091020"/><stop offset="1" stop-color="#121e2b"/></linearGradient>
</defs>`
const mist=(x,y,w,h,a)=>at(x,y,w+' '+h,0,dot(0,0,1,'url(#mist)',a))
const op=(n,data)=>group('',data,`opacity="${n}"`)
function spire(w,h){
  const window=fill('M-2 0 Q-2 -10 0 -14 Q2 -10 2 0Z','#95bfd4',.65)
  return group(`scale(${w/45} ${h/170})`,
    fill('M-22 170 L-18 50 Q-12 48 -13 40 L-22 38 Q-6 24 0 0 Q6 24 22 38 L13 40 Q12 48 18 50 L22 170Z','url(#spire)')+
    both(path('M0 -17 C0 6 6 27 21 37 Q23 39 24 33 M2 4 Q6 26 14 36 L0 35 M0 39 Q22 39 18 44 Q13 45 12 39 M18 49 Q20 56 19 90',1.1,'#5a7690',.35)+dot(0,-6,1.8,'#455f79',.62))+
    repeat(4,j=>repeat(3,i=>op(.15+random()*.65,at((i-1)*9,65+j*24,.75,0,window)))))
}
function skyline(start,end,level,scale){
  let result=''
  for(let x=start;x<end;){
    const w=(14+random()*32)*scale,h=(80+random()*90)*scale
    result+=at(x,level-h-random()*24,1,0,spire(w,h))
    x+=w*(.74+random()*.35)
  }
  return result
}
function fern(x,y,s,a,tone){
  let v=path('M0 0 Q-4 -94 27 -171',2,tone)
  for(let i=0;i<11;i++){
    const t=(i+.6)/11,xx=-8*t+35*t*t,yy=-188*t+17*t*t
    v+=at(xx,yy,1.28-t*.74,16*t,both(fill('M0 0 C3 -19 20 -21 22 -34 Q23 -11 0 0',tone)))
  }
  return at(x,y,s,a,v+at(27,-171,1,16,fill('M0 0 Q-8 -16 0 -38 Q8 -14 0 0',tone)))
}
function bank(){
  let f=''
  for(let i=0;i<26;i++){
    const x=random()*495
    f+=fern(x,958,.46+random()*(1-x/500)*1.4,random()*72-42,random()>.4?'#080f1c':'#0d1724')
  }
  return f
}
const hanging=repeat(31,i=>{
  let x=15+i*14+random()*10, y=Math.max(0,165-10*Math.sqrt(x)*.88)*(.25+.91*random())
  return path(`M${x-14} 0 Q${x} 5 ${x} ${y} Q${x+4} 20 ${x+20} 0`,0,'none',.32,'#010611')+dot(x,y+14,1.9,'#7192ad',.15)
})
const haze=repeat(42,i=>mist(random()*1500,100+random()*792,70+random()*300,35+random()*135,random()*.17))
const stars=repeat(760,i=>{
  let x=random()*1500,y=random()*932,s=random()
  return dot(x,y,.19+1.65*s*s,'#b5cfe2',.04+random()*.31)+(i%29?'':op(.45,gem(x,y,3+random()*4,'#b5d3f0')))
})
const ruins=repeat(12,i=>at(35+i*131,760+Math.cos(i)*28,1,0,fill('M-4 170 L-4 -4 L136 -4 L136 170 H125 Q124 39 65 13 Q6 39 6 170Z','#030713',.45)+path('M-8 0H140 M9 130 Q13 44 65 22 Q117 44 121 130',1,'#7593a4',.18)))
const panorama=defs+`<rect width="1500" height="900" fill="url(#sky)"/>`+
  mist(735,425,880,350,.38)+mist(440,560,570,268,.22)+mist(1120,455,430,488,.32)+
  op(.6,skyline(-30,1570,862,1.16))+op(.88,skyline(-30,1530,958,1.43))+
  op(.81,at(976,516,1.82,0,spire(41,220))+at(1040,620,1.34,0,spire(40,245))+at(909,648,1.6,0,spire(40,180)))+
  ruins+haze+`<rect y="655" height="260" width="1500" fill="url(#shore)"/>`+
  op(.7,bank()+group('translate(1500 0) scale(-1 1)',bank()))+hanging+group('translate(1500 0) scale(-1 1)',hanging)+stars
save('nocturne',1500,900,panorama,1)
const lamp=both(path('M0 22 Q17 7 12 -6 Q9 -17 0 -20 Q5 -8 3 4 Q2 10 0 17 M0 -18 Q15 -12 16 -3 Q19 -13 10 -18 Q4 -22 3 -29 M0 22 Q11 18 15 8',1.8)+dot(14,12,1.7)+fill('M0 15 Q9 10 8 -6 Q8 7 0 20'))+
 gem(0,1,10)+gem(0,-26,6)+gem(0,28,5)
const corner=both(at(700,-409,1,0,
  path('M0 0 L-392 0 M-444 0 H-500 M0 0 V195 M0 247 V325 M0 403 V585',1,ivory,.39)+
  path('M-180 -5 Q-55 -4 -34 12 Q-6 28 -5 146 M0 79 Q0 37 -75 4 M0 28 Q-14 10 -34 0',1.3,ivory,.62)+
  fill('M-113 0 Q-13 7 0 105 Q-4 5 -113 0',ivory,.84)+
  path('M-165 -6 C-150 16 -101 -24 -70 -3 Q-54 7 -72 9 Q-80 6 -74 2 M-144 -2 Q-116 8 -106 -4 M-2 51 C-30 26 -11 12 -9 29 Q-9 31 -12 30 M-7 -10 C-35 -5 -23 30 -5 12 C5 0 -10 -3 -11 6 M-40 -7 Q-7 -5 -8 59 M5 86 Q-2 111 -5 87',1.55)+
  at(-2,-3,1,30,wing)+at(-19,9,.63,-71,wing)+gem(-4,2,6)+gem(0,217,6)+
  dot(-73,3,2)+dot(-49,0,2.6)+dot(-59,0,1.4)+gem(-275,0,5)+gem(-409,0,5)+
  at(-3,94,.62,0,drop)+path('M0 135 V215 M-9 86 V133 M-9 141 V156',1)+
  at(0,183,.7,0,lamp)+dot(0,235,2)+gem(-9,136,5)+dot(0,359,2)+gem(0,378,6)
))
const base=both(at(700,400,1,0,path('M0 -205 L0 0 L-382 0 M-395 0 H-480 M-5 -110 Q-7 -8 -107 -5 M-15 -48 Q-8 -14 -82 -2',1,ivory,.54)+
  path('M-8 -94 C4 -61 -28 -56 -9 -33 C-5 -26 -14 -19 -18 -25 C-21 -30 -15 -32 -15 -29 M-11 -49 Q-7 -33 4 -28 C-6 -44 7 -73 -6 -91 M-73 -6 Q-6 2 -7 -66 M0 -13 Q-10 10 -32 -6 C-55 -17 -59 1 -47 0 Q-43 0 -43 -3',1.4)+
  at(-26,0,.68,-96,wing)+gem(-73,0,6)+gem(0,-129,6)+dot(-8,-9,3)+dot(-9,-16,1.8)+dot(-15,-8,1.6)))
save('vellum',1500,900,at(750,450,1,0,corner+base),1.4)
const rose=ring(89,1.7)+ring(83,.85)+ring(71,1.15)+ring(64,.8)+ring(53,1,ivory,.77,'stroke-dasharray="2 5"')
 +repeat(48,i=>at(0,0,1,7.5*i,path('M0 -82 V-76',i%3?1:2)))+
 repeat(8,i=>at(0,0,i%2?.68:1,i*45,fill('M0 -106 L12 -30 L0 -11 Z')+path('M0 -106 L-12 -30 L0 -11 M-3 -74 L-7 -35 L-2 -26',2)+gem(0,-108,7)))+
 dot(0,0,19,night)+ring(18,1.8)+ring(13,1)+gem(0,0,12)
save('rose',240,240,at(120,120,1,0,rose))
save('lamp',72,90,at(36,45,1.27,0,lamp))

// Small landscape etchings in the margins. Transparent pen work, tinted in-engine.
const grass=repeat(26,i=>at((random()-.5)*194,random()*7,random()*.82+.34,random()*100-50,wing))
const grassline=path('M-127 0 Q-76 -4 -51 -1 T70 0 L118 3 M-88 9 Q-51 5 20 9 M-31 15 L58 12',1.6)
const shroom=path('M-12 -4 Q-3 -22 -6 -54 Q-14 -46 -37 -47 Q-57 -56 -36 -68 Q-8 -91 0 -104 Q15 -86 36 -77 Q59 -67 39 -54 Q22 -44 6 -49 Q6 -16 16 -4 M-44 -51 Q-28 -71 1 -62 T44 -62 M-35 -61 Q-24 -52 -5 -53 M0 -47 Q4 -24 -3 -4 M6 -57 Q25 -51 38 -61',2.2)
 +fill('M-10 -51 Q-2 -41 -13 -3 L-4 -3 L0 -40 L-2 -51 M-46 -57 Q-29 -81 0 -104 Q-32 -82 -46 -57 M-11 -91 Q-16 -77 -31 -69 Q-14 -73 -11 -91',ivory,.65)
 +repeat(14,i=>at((i-6)*5,-61+Math.sin(i*.45)*-3,.9,(i-7)*-7,path('M0 0 L0 7',.95)))+
 dot(2,-92,2.4)+dot(6,-83,1.9)+dot(12,-87,1.2)+dot(25,-71,2.8)+dot(31,-70,1.3)+dot(-18,-74,1.6)
const spores=repeat(22,i=>at((random()-.5)*220,random()*-142,1,0,i%4===0?gem(0,0,4):dot(0,0,.6+random()*1.3)))
const grove=at(-21,0,1.55,-11,shroom)+at(38,-4,.94,15,shroom)+at(66,1,.59,22,shroom)+at(-60,3,.48,-13,shroom)
const crag=path('M-9 -1 L-17 -97 L-3 -133 L14 -104 L14 -19 L0 -1 Z M-17 -97 L-3 -82 L14 -104 M-3 -82 L-1 -12 M-3 -133 L-3 -82 M10 -86 L10 -53 M-12 -88 L-9 -26',2)+
 fill('M-17 -97 L-3 -133 L-3 -82 Z M-3 -82 L14 -104 L0 -15 Z M-6 -72 L-1 -12 L-9 -18Z',ivory,.45)+path('M-11 -63 L-12 -53 M-9 -47 L-8 -38')
const stones=at(19,-4,1.32,13,crag)+at(-25,-2,1.06,-13,crag)+at(-48,2,.68,-24,crag)+at(55,0,.59,29,crag)+at(-3,0,.46,2,crag)
function shoot(){
  const leaf=path('M0 0 Q2 -16 34 -26 Q13 -24 18 -45 Q-8 -24 0 0 M0 -3 Q2 -24 18 -45',1.38)+fill('M0 0 Q4 -13 34 -26 Q15 -16 1 -4')
  return path('M0 0 C-24 -45 50 -74 26 -137',2.5)+at(27,-115,.89,-14,leaf)+
     repeat(5,i=>at(i*7-5,-25-i*15,1.24-.09*i,13-i*6,i%2?leaf:group('scale(-1 1)',leaf)))
}
const leaves=at(-15,2,1.07,-24,shoot())+at(23,-3,.89,17,shoot())+at(-36,3,.63,-45,shoot())
for(const [key,data] of Object.entries({grove,stones,leaves})){
  save(key,280,216,at(140,188,1,0,op(.71,spores)+data+op(.65,grass)+grassline))
}

// Regional landscapes. Each is composed on the same baseline to fit the
// unused south-west margin of the world sheet as well as the room journal.
const cut=(d,w=1.8)=>path(d,w,ivory,1,night)
const stone=both(cut('M0 1 H32 L29 -13 Q29 -29 0 -49',1.8)+path('M30 -11 Q24 -6 16 -8 M8 -3 C12 -18 12 -37 0 -49 M16 -12 Q16 -28 0 -49',1.3)+dot(22,-17,1.5))
const boulder=at(2,0,1,0,stone)+at(30,3,.73,0,stone)+at(-25,0,.46,0,stone)
const tower=both(cut('M0 0 L20 0 L19 -49 L26 -51 Q13 -59 12 -74 Q10 -96 0 -113')+
 path('M18 -49 Q12 -55 0 -49 M21 -54 Q16 -64 0 -56 M13 -60 Q6 -83 0 -113 M14 -10 L14 -31 Q14 -39 0 -48 M0 -35 Q10 -30 6 -5 H0 M19 -44 V-39',1.5)+
 fill('M0 -111 L0 -77 L4 -71 Q4 -96 0 -111 M12 -45 L18 -47 L17 -32 Z')+dot(11,-47,1.3))
 +gem(0,-115,5)+gem(0,-27,4)
const windowRose=both(path('M0 4 Q13 -5 0 -19 Q-2 -3 16 -15 Q13 4 0 4',1.4)+dot(15,0,1.5))
const arcade=both(cut('M0 -63 Q27 -54 46 -62 L44 -51 L42 -51 L42 0 L34 0 L33 -26 Q27 -42 0 -48')+
 path('M45 -55 Q27 -48 0 -58 M29 -24 L29 -4 M38 -33 Q34 -46 14 -49 M41 -44 L41 -37 M35 -4 H43 M31 -29 Q28 -37 8 -43',1.6))
const orbLight=both(path('M0 -18 Q13 -12 9 1 L0 10 M8 -11 L0 -7 M0 -5 Q4 -3 0 3',1.7))+gem(0,-2,6)+dot(0,14,1.2)
const lightPost=path('M-10 0 Q-4 -8 -5 -28 T-7 -86 C-7 -114 32 -108 22 -86 M-5 -71 Q-3 -97 13 -94 M-6 -88 Q-26 -101 -19 -80',2.8)+
 at(21,-70,1.1,3,orbLight)+dot(-17,-83,2.2)+path('M-7 -72 Q-11 -8 -16 -2 M-13 -7 L-24 0 L1 0',1.2)
const house=both(cut('M0 0 L38 -1 Q45 -33 27 -46 Q5 -63 0 -82')+
 path('M0 -83 Q28 -37 8 -31 L6 -27 Q9 -55 0 -81 M26 -17 Q16 -19 18 -28 Q31 -27 26 -17 M0 -23 Q14 -23 11 -3 M0 -28 Q18 -28 16 -4 M29 -35 Q37 -20 33 -9 Q29 -6 23 -8 M25 -13 L27 -13',1.63)+
 gem(23,-23,4)+dot(10,-32,1.1))
const bell=both(cut('M0 -95 Q23 -95 23 -65 Q23 -43 33 -41 Q25 -36 21 -38 Q19 -31 12 -36 Q8 -31 0 -33')+
 path('M0 -95 Q-15 -64 1 -51 M0 -94 Q-27 -72 -20 -57 M4 -36 C3 -21 11 -23 7 -6 M13 -33 Q12 -22 20 -23 T23 -4 M25 -38 C26 -29 36 -29 31 -20',1.6)+dot(17,-73,2.4)+dot(15,-80,1.6))
const bloom=repeat(6,i=>at(0,0,1,i*60,cut('M0 0 Q-13 -17 -3 -25 Q14 -27 0 0',1.5)))+ring(5,3)+gem(0,0,9)
const flower=path('M0 0 Q-11 -19 0 -40 Q11 -58 0 -72',2)+at(0,-72,1,20,bloom)+at(0,-9,.91,18,wing)+at(0,-26,.97,-49,wing)
const leafBed=at(-72,0,.61,-13,leaves)+at(74,2,.72,25,leaves)+op(.67,grass)
const fanCity=at(0,0,1.19,0,tower)+both(at(39,0,.89,0,tower)+at(94,0,.72,0,tower)+at(72,0,.51,0,arcade))
const drip=repeat(31,i=>{let x=random()*250-125,y=-136+random()*105;return path(`M${x} ${y}l-4 ${9+random()*25}`,random()+.6)})
const clouds=repeat(10,i=>at((random()-.5)*250,-70-random()*54,.45+random()*.65,0,
 path('M-52 0 C-30 -5 19 2 51 -7 M-17 5 Q-3 2 23 2',1.4)))
const moon=ring(45,1.5)+ring(39,.77)+repeat(28,i=>at(0,0,1,i*360/28,path(i%2?'M0 -47 L0 -54':'M0 -48 L0 -64',1.5)))
const cobweb=repeat(12,i=>at(0,0,1,i*30,path('M0 0 L0 -81',1)+repeat(5,j=>{
 let r=10+j*14;return path(`M0 ${ -r } Q4 ${-r*.67} ${r*.5} ${-r*.866}`,1.4)})))
const needles=repeat(14,i=>at((random()-.5)*232,0,.25+random()*.47,random()*16-8,crag))
const shell=both(cut('M0 -106 Q46 -118 48 -57 Q43 -21 0 -9')+path('M0 -106 Q39 -108 37 -57 T0 -9 M0 -106 Q31 -82 24 -57 T0 -10 M0 -106 Q9 -68 0 -12',1.8)+
 path('M43 -68 Q23 -48 0 -52 M44 -76 Q27 -57 0 -59',1.4)+dot(38,-81,1.7))
const banner=both(path('M8 -6 Q8 -67 11 -116 Q18 -105 43 -101 Q24 -89 14 -95 L10 -12',2))
const surf=repeat(20,i=>at((random()-.5)*230,-random()*21,.4+random()*.39,0,path('M-51 -1 Q-19 -6 43 -4',1.9)))
const stonework=repeat(9,i=>at(i*30-122,1,(random()+.32)*.79,random()*18-9,stone))
const gatefold=at(0,0,1.36,0,arcade)+at(-111,1,1.17,0,arcade)+at(110,0,1.17,0,arcade)
const scenes={
    town:op(.27,clouds)+at(34,0,1.37,0,house)+at(-31,0,.8,0,house)+at(91,1,.71,0,house)+at(-75,1,1.18,-3,lightPost),
    crossroads:op(.39,stonework)+at(-62,1,.85,0,arcade)+at(28,1,1.23,0,arcade)+at(85,1,1.1,0,lightPost)+at(-91,0,1,0,boulder)+at(26,-54,1.13,0,orbLight),
    green:op(.61,at(0,-20,.95,0,arcade))+at(-76,0,.66,0,flower)+at(24,0,1.37,-4,flower)+leafBed+at(-15,0,.69,0,flower),
    fog:op(.33,surf)+at(-83,-5,.73,-22,bell)+at(0,-5,1.42,11,bell)+at(59,-61,.56,24,bell)+at(99,-2,.46,5,bell)+op(.4,spores),
    gardens:op(.36,both(at(28,0,.62,0,tower)))+at(0,0,1.39,0,arcade)+at(0,-94,1.67,0,windowRose)+leafBed+both(at(60,0,.75,20,flower)),
    fungal:op(.28,at(-1,-21,.84,0,leaves))+at(-12,0,.84,0,grove)+at(92,1,.72,13,shroom)+at(-90,3,.42,-12,shroom),
    mines:op(.42,needles)+at(-16,0,.82,0,stones)+at(86,0,.64,28,crag)+at(58,0,.64,-19,crag),
    city:op(.45,drip)+op(.72,fanCity)+at(0,0,.66,0,gatefold)+at(-62,-29,.82,0,tower)+at(27,-36,.55,0,lightPost)+op(.58,drip),
    water:op(.39,at(0,-30,.69,0,gatefold))+at(0,1,.76,0,gatefold)+at(0,-24,.75,0,orbLight)+surf+op(.37,drip),
    cliffs:op(.51,clouds)+at(-72,0,1.04,-11,boulder)+at(18,0,.89,0,boulder)+at(6,-39,.76,-8,lightPost)+at(71,1,.63,0,leaves)+op(.49,clouds),
    rest:op(.46,at(-7,-74,.92,0,moon))+at(-39,0,.67,-8,boulder)+at(82,1,.89,7,boulder)+at(0,-9,1.03,0,shell)+at(0,-80,.85,0,windowRose)+at(0,1,.48,0,leaves),
    depths:op(.57,at(-33,-66,.92,11,cobweb))+op(.36,at(63,-41,.84,-6,cobweb))+at(81,0,.61,0,leaves)+at(-81,0,.78,-7,lightPost)+op(.5,stonework),
    edge:op(.34,clouds)+at(-24,1,1.01,0,shell)+at(45,1,.71,10,boulder)+at(77,0,.81,0,banner)+at(-86,1,.83,-17,leaves)+op(.79,spores),
    basin:op(.6,at(0,-18,.89,0,shell))+op(.87,at(4,0,.81,0,gatefold))+both(at(66,0,.56,16,stones))+op(.57,surf),
    palace:op(.58,at(0,-71,1.13,0,moon))+fanCity+at(0,3,.63,0,gatefold)+at(0,-35,.88,0,windowRose)+op(.36,clouds),
    gods:at(0,-75,1.06,0,moon)+both(at(55,0,1.12,0,banner))+at(0,-75,1.35,0,fancy)+at(0,1,.63,0,gatefold)+op(.45,clouds)
}
for(const [name,data] of Object.entries(scenes)){
 const view=op(.52,spores)+data+op(.48,grass)+grassline
 save('scene-'+name,344,178,at(172,153,1,0,view),1.5)
}
