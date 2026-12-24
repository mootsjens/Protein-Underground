// The intro's seven scenes. Loaded after ../Propaganda/draw.js, whose helpers, Minister Thyme and citizens it reuses. W x H = 1280 x 720.
const X={skin:['#F1C09A','#C98A5E','#8A5636','#E8B08A','#6B4029'],shirt:['#D8432F','#3E7CB1','#E8A33D','#7A4FA3','#4C9A5B','#D9698B','#2F4858']};
const KEV={skin:'#E8B08A',shirt:'#33BFB3',hair:'#5a3a26',pants:'#2c3448'};
const cut=(t,a,b)=>t>=a&&t<b;
function cam(x,y,z,f){g.save();g.translate(W/2,H/2);g.scale(z,z);g.translate(-x,-y);f();g.restore()}
const talk=(L,t,who)=>{for(const l of L)if(l.who==who&&t>=l.s&&t<l.e)return l.mouth[Math.floor((t-l.s)*24)]||0;return 0};
function shade(a,col='8,14,40'){g.fillStyle=`rgba(${col},${a})`;g.fillRect(-W,-H,W*3,H*3)}
function limb(a,b,l1,l2,bend,w1,w2,col,col2){const dx=b[0]-a[0],dy=b[1]-a[1],d=clamp(Math.hypot(dx,dy),Math.abs(l1-l2)+1,l1+l2-1),q=Math.atan2(dy,dx),k=Math.acos(clamp((l1*l1+d*d-l2*l2)/(2*l1*d),-1,1))*bend;
 const e=[a[0]+l1*Math.cos(q+k),a[1]+l1*Math.sin(q+k)],h=[a[0]+d*Math.cos(q),a[1]+d*Math.sin(q)];Ln([e,h],w2,col2||col);Ln([a,e],w1,col);return h}

// ---- Big Ron: purple singlet, gold chain, shades, flat top. Origin: his feet.
function ron(x,y,s,o={}){const t=o.t||0,m=o.mouth||0,sk='#CC8156',pu='#783BA2',br=Math.sin(t*2)*1.2;at(x,y,s,o.r||0,()=>{
 for(const q of[-1,1]){P([[q*4,-104],[q*30,-104],[q*29,-10],[q*9,-10]],'#55287D');Ln([[q*27,-98],[q*26,-14]],3.4,'#FFF4DF');R(q*19-15,-13,30,13,6,'#FFF4DF')}
 const rh=o.R||[-72,-86],lh=o.L||[72,-86],A=(q,h,b)=>{const p=limb([q*50,-178],h,50,46,b,31,23,sk);E(q*50,-180,21,19,sk);E(p[0],p[1],13,12,sk);Ln([[p[0]-7,p[1]-3],[p[0]-7,p[1]+4]],1.6,'#a8623c');Ln([[p[0],p[1]-3],[p[0],p[1]+5]],1.6,'#a8623c');return p};
 const back=()=>{const a=A(-1,rh,o.Rb||1),b=A(1,lh,o.Lb||-1);if(o.prop)o.prop(a,b)};if(!o.front)back();
 blob([[-56,-196],[-60,-166+br],[-44,-132],[-32,-98],[32,-98],[44,-132],[60,-166+br],[56,-196],[24,-206],[-24,-206]],sk);
 blob([[-34,-204],[-46,-164],[-46,-140],[-34,-96],[34,-96],[46,-140],[46,-164],[34,-204],[24,-184],[0,-170],[-24,-184]],pu);R(-33,-108,66,8,3,'#311F4C');R(-7,-111,14,13,2,C.gold);
 Ln([[-36,-154],[-16,-142],[-2,-154]],3,'#5b2a80',1);Ln([[36,-154],[16,-142],[2,-154]],3,'#5b2a80',1);
 Ln([[-22,-200],[0,-150],[22,-200]],4.4,C.gold,1);E(0,-168,10,10,'#BB6923');E(0,-169,9,9,C.gold);R(-5,-170,10,2.4,1,'#311F4C');for(const q of[-1,1])R(q*5-1.6,-173.5,3.2,9,1,'#311F4C');
 R(-15,-216,30,20,8,'#b8704a');
 at(0,-236+m*-1.4,1,(o.tilt||0)+Math.sin(t*2.1)*.02,()=>{for(const q of[-1,1])E(q*25,2,5,7,sk);
  blob([[-24,-20],[-26,2],[-21,18],[-12,28],[12,28],[21,18],[26,2],[24,-20],[0,-26]],sk);blob([[-26,-8],[-27,-34],[-22,-40],[22,-40],[27,-34],[26,-8],[22,-18],[-22,-18]],'#30202A');
  E(0,6,5.5,4.6,'#b8704a');
  Ln([[-25,-4],[25,-4]],2.4,C.gold);for(const q of[-1,1]){R(q*11.5-10,-10,20,14,4,C.gold);R(q*11.5-8.6,-8.8,17.2,11.4,3,'#1E1929');Ln([[q*11.5-3,0],[q*11.5+3,-7]],2,(o.glint||0)>.1?'#fff':'#808BA9')}
  if(o.glint>0)sparkle(13,-8,20*o.glint,'#fff');
  E(1,17+m*1.5,9.5,3.4+m*5,'#4a141c');R(-6,14,14,3.4,1.5,'#FFF4DF');R(4,14,3.4,3.4,.6,C.gold);
  for(const q of[-1,1])blob([[0,9],[q*8,9],[q*14,15],[q*13,20],[q*9,14],[0,13]],'#30202A');E(0,27+m*3,6,4,'#30202A')});
 if(o.front)back()})}

// ---- the six vegans, as in the game: 0 Sage, 1 River, 2 Kale, 3 Willow, 4 Clover, 5 Zephyr
const VG=[{h:'#2F7BFF',sk:'#E3A57C',top:'#C9502F',kind:'poncho',legs:'#5a4a33'},{h:'#35D04A',sk:'#A9683F',top:'#6d35a8',kind:'dye',legs:'#33558a',specs:C.ink},{h:'#E0202E',sk:'#D99C74',top:'#7a4a26',kind:'vest',legs:'#4f7a33',specs:'#F5A623'},
 {h:'#FF4FC0',sk:'#9A5A38',top:'#3d9152',kind:'dress',band:C.gold},{h:'#18C9C4',sk:'#7a4326',top:'#e0457b',kind:'dye',legs:'#4a3566'},{h:'#9A3FF0',sk:'#5c321c',top:'#EE8230',kind:'dress',band:'#2FA79B',specs:'#2FA79B'}];
function vegan(x,y,s,i,o={}){const v=VG[i],t=(o.t||0)+i*1.7;at(x,y,s,(o.r||0)+Math.sin(t*1.6)*.015,()=>{
 const loc=[0,2,4,5].includes(i);
 if(loc)for(const q of[-1,1])for(let j=0;j<4;j++)Ln([[q*(9+j*3.6),-196],[q*(17+j*3)+Math.sin(t*2+j)*1.5,-158],[q*(18+j*2.6)+Math.sin(t*2+j)*2.5,-126-j*4]],7,v.h,1);
 if(v.kind=='dress'){P([[-13,-112],[13,-112],[34,-8],[-34,-8]],v.top);P([[-23,-62],[23,-62],[26,-46],[-26,-46]],v.band);P([[-32,-20],[32,-20],[34,-8],[-34,-8]],v.band)}
 else for(const q of[-1,1]){P([[q*2,-100],[q*13,-100],[q*11,-50],[q*22,-8],[q*3,-8],[q*3,-50]],v.legs)}
 for(const q of[-1,1])E(q*12,-4,11,4.5,'#7b4a2a');
 const A=(q,h,b)=>{const p=limb([q*16,-146],h,34,34,b,v.kind=='dye'?8:7.4,6.4,v.kind=='poncho'?v.top:v.sk,v.sk);E(p[0],p[1],5,5,v.sk);return p};
 const a=A(-1,o.R||[-27,-84],o.Rb||1),b=A(1,o.L||[27,-84],o.Lb||-1);
 if(v.kind=='poncho'){blob([[-10,-156],[-34,-134],[-37,-108],[0,-88],[37,-108],[34,-134],[10,-156]],v.top);Ln([[-33,-120],[0,-104],[33,-120]],6,'#2f8f7b',1);Ln([[-34,-110],[0,-94],[34,-110]],3,C.cream,1)}
 else{blob([[-17,-152],[-18,-130],[-13,-98],[13,-98],[18,-130],[17,-152],[0,-158]],v.kind=='vest'?'#EADFBF':v.top);
  if(v.kind=='vest')for(const q of[-1,1])P([[q*18,-152],[q*6,-154],[q*9,-98],[q*17,-88]],v.top);if(v.kind=='dye')[['#fff',12],[C.gold,9],['#E0457B',6],['#3E7CB1',3]].forEach(c=>E(0,-126,c[1],c[1]*.95,c[0]))}
 Ln([[-9,-152],[0,-120],[9,-152]],2,'#6b3d1f',1);E(0,-131,5,5,C.gold);Ln([[0,-135],[0,-127]],1,C.ink);
 R(-5,-170,10,20,4,v.sk);
 at(0,-190,1,(o.tilt||0),()=>{for(const q of[-1,1])E(q*17,2,3.4,5,v.sk);blob([[-16,-18],[-17,2],[-9,17],[0,23],[9,17],[17,2],[16,-18],[0,-22]],v.sk);
  if(i==1){for(let j=0;j<5;j++)P([[-7+j*2.4,-19],[-3+j*2.4,-46+Math.abs(j-2)*5],[1+j*2.4,-19]],v.h)}else blob([[-19,2],[-20,-20],[0,-32],[20,-20],[19,2],[13,-13],[-13,-13]],v.h);
  if(i==3){for(const q of[-1,1])E(q*14,-29,10,10,v.h);for(let j=-2;j<=2;j++)E(j*7,-17-Math.abs(j)*-1.4,3.6,3.6,j%2?C.gold:'#fff')}if(i==4)R(-18,-17,36,6,3,'#E0457B');if(i==0||i==2)blob([[-10,15],[0,19],[10,15],[5,30],[-5,30]],v.h);
  const bl=(t%3.3)<.12?.1:1;for(const q of[-1,1]){E(q*7,-2,4.6,4.8*bl,'#fff');E(q*7+(o.look||0)*2,-1.6+(o.ly||0)*2,2,2.4*bl,C.ink);Ln([[q*3,-9+(o.mean||0)*3],[q*11,-9-(o.mean||0)*3]],2,v.h);if(v.specs){g.beginPath();g.arc(q*7,-2,6.4,0,2*PI);g.lineWidth=1.8;g.strokeStyle=v.specs;g.stroke()}}
  Ln([[0,1],[2,6]],1.6,'rgba(60,20,10,.5)');if(o.talk)E(0,12,4,1+o.talk*4,'#4a141c');else Ln([[-5,11+(o.mean?1:0)],[0,o.mean?13.5:12],[6,o.mean?8.5:11]],1.8,'#4a141c',1);if(o.face)o.face()});
 if(o.prop)o.prop(a,b)})}

// ---- Chancellor Verdana Kale
function chancellor(x,y,s,o={}){const t=o.t||0,m=o.mouth||0;at(x,y,s,o.r||0,()=>{P([[-17,-116],[17,-116],[25,-22],[-25,-22]],'#23603f');for(const q of[-1,1]){R(q*9-5,-24,10,20,3,'#d8a583');P([[q*3,-8],[q*18,-8],[q*20,0],[q*3,0]],C.ink)}
 for(const q of[-1,1]){const p=limb([q*22,-158],q<0?(o.R||[-30,-92]):(o.L||[30,-92]),36,35,q<0?1:-1,11,9,'#2f7a50');E(p[0],p[1],5.5,5.5,'#EFC4A0')}
 blob([[-25,-166],[-24,-138],[-15,-112],[15,-112],[24,-138],[25,-166],[0,-172]],'#2f7a50');P([[-8,-168],[8,-168],[0,-134]],C.cream);for(const q of[-1,1])blob([[q*4,-166],[q*20,-172],[q*24,-196],[q*12,-184]],C.leaf);for(let i=-3;i<=3;i++)E(i*4.4,-158+(9-i*i)*1.1,3,3,'#A8D86A');
 R(-5.5,-186,11,20,4,'#dcae88');at(0,-204-m,1,o.tilt||0,()=>{for(let i=-4;i<=4;i++){E(i*7,-24-(16-i*i)*1.0,10,12,i%2?C.kale:C.leaf,i*.25)}for(let i=-2;i<=2;i++)E(i*7,-42-(4-i*i)*2,8,9,i%2?C.leaf:C.kale);
  blob([[-17,-20],[-18,2],[-10,18],[0,24],[10,18],[18,2],[17,-20],[0,-24]],'#EFC4A0');Ln([[-15,-15],[0,-20],[15,-15]],5,C.kale,1);
  for(const q of[-1,1]){E(q*7.5,-1,4.8,3.4,'#fff');E(q*7.5+(o.look||0)*2,-.8,2,2.5,C.ink);Ln([[q*3,-6],[q*13,-10]],2.4,C.dark);P([[q*2,-4],[q*14,-8],[q*13,3],[q*4,4]],'rgba(255,255,255,.12)')}
  Ln([[0,1],[-1.6,7],[1.6,8]],1.5,'#c08a66');if(m>.12)E(0,14,5,1.4+m*3.6,'#7a1f33');else Ln([[-6,13],[0,14.5],[6,12]],2.6,'#B5304F',1);for(const q of[-1,1])E(q*18,8,2.6,3.4,C.gold)})})}

// ---- Main Street. p: 0 = before the election, 1 = a year later.
const NEW={bacon:.1,eggs:.27,meat:.16,east:.42,west:.56,box:.62,gate:.7,stay:.82};
function flip(p,at0,a,b,x,y,f){const d=(p-at0)/.014,k=d<=-1||d>=1?1:Math.abs(d);at(x,y,[1,Math.max(.03,k)],0,()=>f(d<0?a:b,d>=0))}
function shop(x,w,h,wall,trim,f){R(x,560-h,w,h,4,wall);R(x-8,552-h,w+16,20,5,trim);const n=Math.floor(w/90);for(let r=0;r<(h>330?2:1);r++)for(let i=0;i<n;i++){const wx=x+w*(i+.5)/n;R(wx-24,590-h+r*86,48,58,5,'#F3E3C0');R(wx-19,595-h+r*86,38,48,3,'#77b1bd');Ln([[wx-8,632-h+r*86],[wx+8,604-h+r*86]],4,'rgba(255,255,255,.4)')}f&&f()}
function awning(x,y,w,a,b){const n=Math.round(w/28);for(let i=0;i<n;i++){const q=w/n;P([[x+i*q+8*(1-i/n*2),y],[x+(i+1)*q+8*(1-(i+1)/n*2),y],[x+(i+1)*q,y+38],[x+i*q,y+38]],i%2?a:b);E(x+(i+.5)*q,y+38,q/2,9,i%2?a:b)}}
function boards(x,y,w,h,s1,s2){R(x,y,w,h,0,'#3a3430');for(let i=0;i<4;i++)at(x+w/2,y+h*(i+.5)/4,1,(i%2?1:-1)*.05,()=>{R(-w/2-6,-13,w+12,26,3,i%2?'#a9763f':'#94652f');E(-w/2+6,0,2.4,2.4,C.ink);E(w/2-6,0,2.4,2.4,C.ink)});at(x+w/2,y+h/2,1,-.05,()=>{R(-w*.4,-32,w*.8,64,6,C.cream);T(s1,0,-11,25,C.red,{max:w*.72});T(s2,0,16,20,C.ink,{f:'n',max:w*.72})})}
function gymWindow(x,y,w,h,t,n,col){g.save();g.beginPath();g.rect(x,y,w,h);g.clip();R(x,y,w,h,0,'#ffe2a0');for(let i=0;i<n;i++){const u=.5+.5*Math.sin(t*3.4+i*2),cx=x+w*(i+.5)/n;guy(cx,y+h+18,.62,{t:t+i,k:1.1,armsUp:u,shirt:X.shirt[(i*2+col)%7],skin:X.skin[(i+col)%5],hair:'#3a2a22'});barbell(cx,y+h+18-.62*lerp(92,222,u),.5)}g.restore();g.lineWidth=7;g.strokeStyle=C.cream;g.strokeRect(x,y,w,h)}
function street(t,p,o={}){const gr=(a,b)=>{const q=s=>[1,3,5].map(i=>parseInt(s.substr(i,2),16)),u=q(a),v=q(b);return `rgb(${u.map((c,i)=>Math.round(lerp(c,v[i],p)))})`};
 g.fillStyle=gr('#8FD3EE','#A9B59B');g.fillRect(-200,-200,W+400,900);
 at(1120,lerp(90,130,p),1,0,()=>{g.globalAlpha=1-p*.75;for(let i=0;i<12;i++)at(0,0,1,i*PI/6+t*.12,()=>P([[-9,-56],[9,-56],[0,-84]],'#FFD66B'));E(0,0,46,46,'#FFD66B');g.globalAlpha=1});
 for(let i=0;i<4;i++){const cx=((i*390+t*(9+p*160))%1700)-200;for(const q of[[0,0,34],[38,-13,42],[80,0,32]])E(cx+q[0],70+i*31%80+q[1],q[2],q[2]*.62,gr('#ffffff','#CDD2C0'))}
 for(let i=0;i<9;i++)R(-120+i*170,300-(i*67%110),150,300,3,gr('#B9D9D2','#93A08C'));
 g.fillStyle=gr('#D9CDB4','#B4B29C');g.fillRect(-200,556,W+400,70);g.fillStyle=gr('#CBBB9D','#A3A18B');g.fillRect(-200,618,W+400,10);g.fillStyle=gr('#6E6470','#5E605E');g.fillRect(-200,628,W+400,300);for(let i=-1;i<9;i++)R(i*170+30,686,84,8,2,'#F2E3B8');
 // butcher -> co-op
 shop(16,286,300,gr('#D98A6A','#7FA36F'),gr('#F3E3C0','#DDE3C4'),()=>{const on=p>NEW.bacon;R(34,404,170,120,4,on?'#cfe6c0':'#ffe9c9');
  if(!on){for(let i=0;i<4;i++){Ln([[56+i*42,404],[56+i*42,424]],3,'#7a6a5a');if(i%2)at(56+i*42,452,1,0,()=>{E(0,0,15,26,'#c24a42');E(0,-4,9,17,'#e58a7d');R(-4,22,8,18,3,C.cream)});else for(let j=0;j<4;j++)E(56+i*42+(j%2?4:-4),434+j*19,8,11,'#b5472f')}}
  else for(let i=0;i<3;i++)kale(66+i*52,514,.62,{t:t+i});R(218,416,66,144,5,on?C.kale:'#8b2f2a');R(226,426,50,60,3,'#77b1bd');E(274,500,4,4,C.gold);
  awning(26,366,266,on?C.kale:C.red,C.cream);flip(p,NEW.bacon,'BUTCHER','GREEN LEAF CO-OP',159,342,(s,n)=>{R(-128,-24,256,48,7,n?C.coat:'#7c1f1c');T(s,0,1,32,C.cream,{max:234})})});
 // Westside Gym
 shop(330,310,350,gr('#E8A33D','#A9A06C'),gr('#7c3a32','#5d6450'),()=>{const shut=p>NEW.west;if(shut)boards(352,420,268,136,'CLOSED','FOR YOUR HEALTH');else{gymWindow(352,410,180,122,t,2,0);R(548,408,72,152,5,'#7c3a32');R(556,418,56,64,3,'#ffe2a0');E(558,506,4,4,C.gold)}
  flip(p,NEW.west,'WESTSIDE GYM','CHAIR MUSEUM',485,366,(s,n)=>{R(-140,-27,280,54,8,n?C.coat:C.ink);T(s,0,1,34,n?C.mint:C.gold,{max:256})})});
 // Eastside Club
 shop(668,290,300,gr('#4FA6A0','#83A08A'),gr('#F3E3C0','#DDE3C4'),()=>{const shut=p>NEW.east;if(shut)boards(686,430,254,126,'CLOSED','BY POPULAR DEMAND*');else{gymWindow(686,424,168,112,t+1,2,3);R(872,416,68,144,5,C.ink);R(880,426,52,60,3,'#ffe2a0')}
  flip(p,NEW.east,'EASTSIDE CLUB','CLUB FOR NAPS',813,384,(s,n)=>{R(-130,-25,260,50,8,n?C.coat:'#1f4a6b');T(s,0,1,32,n?C.mint:'#fff',{max:236})})});
 // Dairy and eggs
 shop(986,280,330,gr('#C97BA0','#94A583'),gr('#F3E3C0','#DDE3C4'),()=>{const on=p>NEW.eggs;R(1002,430,118,92,4,'#fff3d6');for(let i=0;i<3;i++)on?R(1012+i*36,462,26,58,4,[C.leaf,C.silk,C.kale][i]):egg(1024+i*36,518,.42,{t:t+i});
  if(o.hole!=1){R(1146,380,96,180,6,'#F3E3C0');R(1154,388,80,172,4,on?C.kale:'#3E7CB1');R(1164,398,60,66,3,'#77b1bd');E(1224,480,5,5,C.gold)}else{P([[1132,560],[1126,470],[1140,430],[1128,384],[1160,352],[1200,362],[1240,346],[1262,392],[1252,440],[1266,500],[1258,560]],'#4a2a36')}
  flip(p,NEW.eggs,'EGGS & MILK','OATS & BEANS',1064,372,(s,n)=>{R(-76,-22,152,44,7,n?C.coat:'#3E7CB1');T(s,0,1,24,C.cream,{max:138})})});
 // billboard
 R(618,176,12,60,2,C.ink);R(700,176,12,60,2,C.ink);const bb=p<NEW.meat?0:p<NEW.stay?1:2,bd=Math.min(Math.abs(p-NEW.meat),Math.abs(p-NEW.stay))/.014;at(665,108,[1,clamp(bd,.03,1)],0,()=>{R(-190,-76,380,152,8,C.ink);R(-182,-68,364,136,5,[C.gold,C.leaf,C.coat][bb]);if(bb==0){steak(-108,6,.72,{t,flex:.5+.5*Math.sin(t*4)});T('EAT BIG',64,-16,46,C.wine,{max:200});T('LIFT BIG',64,32,40,C.ink,{max:200})}else if(bb==1){T('MEAT IS',-50,-28,46,C.cream,{max:210});T('DEFEAT!',-50,26,56,C.cream,{max:230});broccoli(122,8,1.25,C.kale,C.cream)}else{T('STAY WEAK.',0,-28,48,C.gold);T('STAY COMPLIANT.',0,26,40,C.cream,{max:330})}});
 // lamps, snitch box, checkpoint
 for(const x of[312,972]){at(x,622,1,x==972&&o.lean?o.lean:0,()=>{R(-5,-232,10,232,3,C.coat);R(-14,-14,28,16,3,C.coat);R(-15,-262,30,34,6,'#ffe9a8');P([[-20,-260],[20,-260],[0,-280]],C.coat);if(p>.33){P([[6,-214],[50,-214],[50,-140],[28,-154],[6,-140]],C.kale);broccoli(28,-182,.42)}})}
 if(p>NEW.box)at(652,622,pop(NEW.box,p,.02),0,()=>{R(-5,-60,10,60,2,C.ink);R(-28,-124,56,68,6,C.red);R(-18,-108,36,6,2,C.ink);T('SNITCH',0,-88,15,C.cream);T('HERE',0,-70,15,C.cream)});
 }
function gate(p,t){if(p>NEW.gate){const u=pop(NEW.gate,p,.03);at(110,650,u,0,()=>{R(-34,-150,68,150,6,C.coat);R(-26,-138,52,54,4,'#ffe9a8');T('PROTEIN',0,-66,14,C.gold);T('CHECK',0,-50,14,C.gold);at(34,-70,1,-.04+Math.sin(t*2)*.03,()=>{for(let i=0;i<7;i++)R(i*24,-6,24,12,0,i%2?C.cream:C.red)})})}}
function walker(i,x,y,s,t,o){const st=t*7+i;guy(x,y-Math.abs(Math.sin(st))*5*s,s,{t:t+i,skin:X.skin[i%5],shirt:X.shirt[i%7],hair:['#3a2a22','#c98f3c','#1d1a22','#8b3f22','#d9d4d0'][(i*3)%5],r:Math.sin(st)*.045,...o})}

function subtitle(L,t){const c=L.find(l=>t>=l.s-.08&&t<=l.e+.4);if(!c)return;g.font='700 44px Barlow';const w=Math.min(1200,g.measureText(c.cap).width);R(W/2-w/2-26,640,w+52,62,14,'rgba(12,18,28,.82)');T(c.cap,W/2,672,44,{ron:'#FFE2A0',thyme:'#D6F0C0',river:'#D6F0C0',kale:'#D6F0C0'}[c.who]||'#fff',{f:'n',max:1200})}
function banner(s,x,y,w,h,a,b,size,r=0){at(x,y,1,r,()=>{R(-w/2,-h/2,w,h,8,a);T(s,0,2,size,b,{max:w-36})})}
function box(x,y,s,name,o={}){at(x,y,s,o.r||0,()=>{if(o.back)o.back();R(-62,-104,124,104,5,'#a9763f');R(-62,-104,124,14,4,'#8a5c2e');R(-30,-101,60,7,2,C.ink);if(name){R(-48,-74,96,48,4,C.cream);T(name,0,-49,name=='RON'?34:27,name=='RON'?'#783BA2':C.kale,{max:86})}if(o.front)o.front()})}
function ballot(x,y,s,r,who){at(x,y,s,r,()=>{R(-15,-20,30,40,2,'#fffdf0');Ln([[-9,-10],[1,-10]],2,'#999');Ln([[-9,4],[1,4]],2,'#999');const q=who=='R'?-10:4;if(who){Ln([[5,q-4],[12,q+4]],2.4,C.red);Ln([[12,q-4],[5,q+4]],2.4,C.red)}})}

const I={
town(t,L){
 if(t<L[0].e+.5){ // everyone is enormous
  const z=lerp(1.0,1.1,ss(0,5,t)),ln=.10+.16*ss(2.6,3.8,t);cam(W/2+lerp(-30,40,t/5),lerp(330,372,t/5),z,()=>{street(t,0,{lean:ln});
  walker(1,((t*95+200)%1500)-120,618,1.02,t,{k:1.15});walker(4,1390-((t*80+150)%1600),622,1.05,t,{k:1.05,sleeveless:1});
  at(980+ln*180,628,1.12,0,()=>guy(0,0,1,{t,k:1.2,shirt:'#3E7CB1',pants:'#26406b',skin:X.skin[1],r:-.14,over:()=>{R(-30,-196,60,18,6,'#26406b');R(-34,-182,68,7,3,C.ink);T('POST',0,-187,13,C.gold)}}));
  const gx=lerp(-260,820,t/5.2),b=Math.abs(Math.sin(t*6))*6;guy(gx,690-b,1.3,{t,k:1.1,armsUp:1,shirt:'#9a78b8',pants:'#6d5488',hair:'#e6e1dc',r:Math.sin(t*6)*.03,over:()=>{E(0,-208,16,13,'#e6e1dc');for(const q of[-1,1]){g.beginPath();g.arc(q*10,-161,7.5,0,2*PI);g.lineWidth=2.4;g.strokeStyle=C.ink;g.stroke()}}});
  at(gx,690-b-1.3*226,1.25,Math.sin(t*6)*.03,()=>{R(-120,-74,240,64,18,C.wine);R(-138,-52,34,56,12,'#b5304f');R(104,-52,34,56,12,'#b5304f');R(-104,-26,208,28,10,'#b5304f');for(const q of[-1,1])R(q*108-5,2,10,14,2,'#5a3a22');E(30,-66,20,13,'#e8a33d');E(48,-74,10,9,'#e8a33d');P([[42,-80],[44,-90],[49,-82]],'#e8a33d');Ln([[12,-66],[0,-84+Math.sin(t*4)*5]],5,'#e8a33d')})});
  if(t<2.2){shade(1-ss(0,.7,t),'0,0,0')}
 }else if(t<L[1].e+.35){const u=t-L[0].e-.5,q=ss(1.2,1.9,u);cam(lerp(645,240,q),lerp(420,430,q),1.75,()=>{street(t,0);walker(2,lerp(1000,560,u/3),626,1.0,t,{k:1.2});
   at(250,640,1,0,()=>{guy(0,0,1.05,{t,k:1.1,shirt:'#fff',skin:X.skin[3],armsUp:.75+.1*Math.sin(t*6),over:()=>{P([[-26,-112],[26,-112],[30,-50],[-30,-50]],C.red);R(-22,-196,44,20,6,'#fff')}});at(-52,-218,1,-.4+Math.sin(t*6)*.1,()=>{E(0,-14,20,30,'#c24a42');E(0,-18,12,20,'#e58a7d');R(-5,12,10,26,4,C.cream)});at(50,-214,1,.3-Math.sin(t*6)*.1,()=>{E(0,-14,20,30,'#c24a42');E(0,-18,12,20,'#e58a7d');R(-5,12,10,26,4,C.cream)})})})
 }else{const s=L[2].s,h=t>s-.35,j=h?Math.sin((t-s+.35)*50)*7*Math.max(0,1-(t-s+.35)*2.4):0;cam(1130+j,430,1.8,()=>{street(t,0,{hole:h?1:0});
   if(h){const u=ss(s-.35,s+.5,t),x=lerp(1196,1150,u),b=Math.abs(Math.sin(t*6))*4*(t<s+.6?1:0),sc=lerp(.95,1.12,u),wv=ss(s+.9,s+1.2,t);
     guy(x,lerp(566,634,u)-b,sc,{t,k:1.2,...KEV,worry:ss(s+.7,s+1,t)*.8,look:wv?.8:0,ly:wv});
     at(x,lerp(566,634,u)-b-sc*92,sc,Math.sin(t*6)*.02,()=>{g.lineWidth=15;g.strokeStyle='#F3E3C0';g.strokeRect(-88,-104,176,170);at(88,-104,1,-.25+Math.sin(t*5)*.12,()=>{R(0,0,74,164,4,'#3E7CB1');R(10,10,54,58,3,'#77b1bd');E(64,90,5,5,C.gold)})});
     for(let i=0;i<16;i++){const w=t-s+.35,a=i*2.4,d=w*(120+i*13%90);if(w<1.2)at(1196+Math.cos(a)*d,470+Math.sin(a)*d+w*w*330,1,a+w*6,()=>R(-9,-6,18,12,2,i%2?'#C97BA0':'#a85f82'))}
     for(let i=0;i<5;i++){const w=(t-s+.35)*1.4-i*.06;if(w>0&&w<1){g.globalAlpha=1-w;E(1130+i*36,560-w*50,30+w*30,20+w*22,'#efe3d0');g.globalAlpha=1}}
     if(wv>0)T('OOPS.',x-10,lerp(566,634,1)-sc*262,34,C.cream,{st:C.ink,sw:9})}
   else{for(let i=0;i<3;i++)if(Math.sin(t*16)>.2)Ln([[1140-i*7,400+i*50],[1128-i*7,396+i*50]],4,C.ink)}})}
 },

campaign(t,L){
 if(t<L[1].s-.25){rays(W/2,330,'#E8A33D','#F0B550',t,18);const f=ss(L[0].e-.35,L[0].e+.15,t),b=Math.sin(t*9)*5;banner("BIG RON: HE'LL CARRY US",W/2,58,820,76,'#55287D',C.gold,50,-.01);R(330,569,620,200,8,'#7c3a32');R(320,559,640,22,5,'#a9552f');
  const up=lerp(-196,-236,f)+Math.sin(t*5)*4;ron(640,562,1.34,{t,mouth:talk(L,t,'ron'),R:[-100,up],L:[100,up],Rb:1,Lb:-1,glint:Math.max(0,Math.sin((t-L[0].e)*4))*(t>L[0].e?1:0)});
  for(const q of[-1,1]){const x=640+q*134,y=562+1.34*up-14;R(x-44,y-30,88,9,3,C.ink);for(const w of[-34,30])R(x+w,y-24,5,26,2,C.ink);guy(x,y-6,.5,{t:t+q,k:.35,shirt:q<0?'#D9698B':'#4C9A5B',skin:X.skin[q<0?0:2],hair:q<0?'#c98f3c':'#1d1a22',armsUp:.6+.4*Math.sin(t*8+q)})}
  for(let i=0;i<11;i++){const x=20+i*124,y=742+(i%2)*24+Math.sin(t*9+i*1.3)*9;blob([[x-74,y+40],[x-70,y-66],[x-26,y-96],[x+26,y-96],[x+70,y-66],[x+74,y+40]],['#3b2a4d','#4a3158','#352643'][i%3]);E(x,y-116,31,35,['#2b1d38','#3a2545','#271a33'][i%3]);const h=y-190-Math.abs(Math.sin(t*4.5+i))*34;if(i%2){Ln([[x+62,y-60],[x+74,y-120],[x+58,h]],25,'#4a3158');dumbbell(x+58,h-4,.72,Math.sin(t*6+i)*.3)}}
 }else{const v=t>L[2].s-.15;g.fillStyle='#BFD0C4';g.fillRect(0,0,W,H);for(let i=0;i<9;i++)R(i*160-40,250-(i*53%90),146,320,3,'#A9BFB2');g.fillStyle='#9CB08F';g.fillRect(0,548,W,200);
  banner('THYME FOR CHANGE',560,96,640,78,C.coat,C.gold,48,.015);Ln([[250,60],[250,548]],7,'#5a4a33');Ln([[870,60],[870,548]],7,'#5a4a33');
  [0,1,2,3,4,5].forEach((q,i)=>vegan([150,262,364,756,858,966][i],[572,560,566,566,560,572][i],1.32,q,{t,look:i<3?.6:-.6,...(v?{L:[36,-204+Math.sin(t*12+i)*6],R:[-36,-204+Math.sin(t*12+i+1)*6],Lb:1,Rb:-1}:{})}));
  const z=v?1.95:1.85;thyme(560,640,z,{t,mouth:talk(L,t,'thyme'),brow:v?1:.4,L:v?[46,-196]:[24,-112],pointL:v,R:[-24,-112],Lb:1,noLegs:1});
  R(380,516,360,18,4,'#a9763f');for(const x of[400,706])Ln([[x,532],[x+(x<500?-14:14),640]],9,'#8a5c2e');R(388,532,344,54,3,C.cream);T('FREE CELERY',560,560,32,C.kale);
  const gone=t>L[2].e+.75;for(let i=0;i<4;i++)if(!(gone&&i==3))at(640+i*17,516,1,-.2+i*.13,()=>{Ln([[0,0],[0,-44]],8,'#9CCB62');leaf(0,-36,.5,-.4,C.kale);leaf(0,-36,.5,.4,C.leaf)});
  // the whole audience: one pigeon
  const a=L[2].e+.3,fl=t>a+.45,u=clamp((t-a)/.45),w=clamp((t-a-.45)/1.0);const px=fl?lerp(692,1330,w):lerp(1130,692,ss(0,1,u)),py=fl?lerp(486,150,w):lerp(640,486,u)-Math.sin(u*PI)*70;
  at(px,py,1.25,fl?-.3:0,()=>{const d=fl?1:-1;g.scale(d,1);E(0,-24,30,19,'#8391a6');P([[-24,-26],[-54,-16],[-26,-14]],'#66738a');E(24,-46,12,12,'#66738a');R(17,-42,14,16,6,'#5fa58c');P([[34,-48],[46,-43],[34,-40]],C.gold);E(27,-49,2.6,2.6,C.ink);if(t>a)at(-4,-30,1,Math.sin(t*34)*.9,()=>E(0,-16,11,26,'#66738a'));else{Ln([[-4,-8],[-4,2]],3,'#c9705a');Ln([[6,-8],[6,2]],3,'#c9705a')}if(fl)Ln([[44,-62],[46,-20]],7,'#9CCB62')});
  if(!v)T('(crowd)',1130,540,26,C.coat,{f:'n'})}},

vote(t,L){const a=L[0].e+.35,b=a+2.35;
 if(t<a){rays(W/2,200,'#F1DDB0','#EBD39C',t,16);g.fillStyle='#B98A5A';g.fillRect(0,560,W,200);banner('ELECTION DAY',W/2,70,560,82,C.wine,C.cream,52);
  for(let i=0;i<3;i++){const x=250+i*390,wb=Math.sin(t*(7+i)+i)*.03;at(x,606,1,wb,()=>{guy(0,14,1.35,{t,k:1.2,shirt:X.shirt[i*2],skin:X.skin[i],hair:['#3a2a22','#c98f3c','#1d1a22'][i],look:0,ly:1,worry:.5});R(-88,-296,176,20,4,'#3E7CB1');R(-88,-280,12,284,2,'#2f628e');R(76,-280,12,284,2,'#2f628e');for(let j=0;j<6;j++)R(-76+j*25.4,-168,25,96+Math.sin(t*6+j)*5,3,j%2?'#D8432F':'#B93526');R(-60,-322,120,30,5,C.cream);T('VOTE HERE',0,-306,19,C.ink)})}
 }else if(t<b){const u=t-a;g.fillStyle='#8a5c2e';g.fillRect(0,0,W,H);for(let i=0;i<6;i++)Ln([[0,60+i*130],[W,40+i*130]],4,'#7a4f26');at(600,350,1,-.03,()=>{R(-300,-300,600,620,6,'#fffdf0');T('BALLOT PAPER',0,-240,46,C.ink);Ln([[-250,-205],[250,-205]],4,C.ink);[['BIG RON','#783BA2',-100],['BASIL THYME',C.kale,80]].forEach(q=>{T(q[0],-250,q[2],50,q[1],{a:'left',max:340});g.lineWidth=7;g.strokeStyle=C.ink;g.strokeRect(150,q[2]-50,100,100)})});
  const d=ss(.75,1.0,u),lift=ss(1.45,1.9,u);if(u>.98){at(800,244,1,-.03,()=>{E(0,0,66,82,'#4b2a7a');for(let i=1;i<6;i++){g.beginPath();g.ellipse(0,8,11*i,14*i,0,0,2*PI);g.lineWidth=4;g.strokeStyle='#8f6cc0';g.stroke()}})}
  if(u<.75){const s=ss(.35,.42,u);at(820-u*20,240+u*10,1,.6,()=>{R(-7,-150,14,s?70:130,2,C.gold);if(!s)P([[-7,-20],[7,-20],[0,0]],C.ink);else at(30,-10,1,1.1,()=>{R(-7,-60,14,56,2,C.gold)})});if(s)T('SNAP!',1040,190,64,C.red,{st:C.cream,sw:12,r:.1})}
  const ty=lerp(lerp(620,0,d),700,lift),sh=u>1&&u<1.2?Math.sin(u*90)*5:0;at(800+sh,250+ty,1,0,()=>{blob([[-78,-60],[-60,-110],[60,-110],[78,-60],[90,120],[150,560],[-150,560],[-90,120]],KEV.skin);blob([[-50,-70],[-40,-100],[40,-100],[50,-70],[46,0],[-46,0]],'#f6d3bb');Ln([[-60,120],[0,134],[60,120]],6,'#c98b62',1)})
 }else{const u=t-b;rays(W/2,300,'#F1DDB0','#EBD39C',t,16);g.fillStyle='#B98A5A';g.fillRect(0,570,W,200);
  box(400,630,2.5,'RON',{r:Math.sin(t*18)*.008,back:()=>{for(let i=0;i<22;i++)ballot(-60+i*41%122,-108-(i*29%34),.95,(i*1.9)%1.6-.8,'R')}});for(let i=0;i<9;i++)ballot(130+(i*83%560),650+(i*31%50),1.5,i*1.3,'R');
  for(let i=0;i<7;i++){const w=(u*.9+i*.143)%1;ballot(400+Math.sin(i*2.1)*150*(1-w)+Math.sin(w*9+i)*14,lerp(-40,350,w),1.7,w*5+i,'R')}
  box(930,630,1.75,'THYME',{back:()=>{ballot(-14,-106,.8,-.2,'T');leaf(16,-92,1,.35,C.leaf)}});T('6 votes and a leaf',930,392,34,C.coat,{f:'n'});}},

cheat(t,L){const m=talk(L,t,'thyme');const wall=(a='#2c3a55',b='#27334c')=>{g.fillStyle=a;g.fillRect(0,0,W,H);for(let i=0;i<9;i++)R(i*160,0,80,560,0,b);g.fillStyle='#3a3040';g.fillRect(0,560,W,200)};
 const torch=(x,y,r)=>{const q=g.createRadialGradient(x,y,r*.35,x,y,r);q.addColorStop(0,'rgba(6,9,26,0)');q.addColorStop(1,'rgba(6,9,26,.72)');g.fillStyle=q;g.fillRect(0,0,W,H)};
 if(t<4.4){wall();R(900,90,190,150,6,'#101a33');E(1040,140,24,24,'#F5EFC9');E(1030,134,22,22,'#101a33');R(990,90,8,150,0,'#5a4a33');
  const k=ss(1.2,2.0,t);
  at(860,640,1.5,0,()=>{R(-86,-120,172,120,10,C.kale);R(-94,-132,188,18,6,C.coat);T('COMPOST',0,-60,32,C.cream);for(let i=0;i<8;i++)leaf(-66+i*19,-128,.7,(i-4)*.2,i%2?C.leaf:'#5a7a33')});
  vegan(560,640,1.9,0,{t,look:1,mean:1,L:[40,-138],R:[14,-128],Rb:-1});
  box(lerp(690,742,k),lerp(430,405,k),1.3,'RON',{r:lerp(0,1.95,k),back:()=>{for(let i=0;i<9;i++)ballot(-46+i*37%92,-108,.8,i*.7-.8,'R')}});
  if(k>.5)for(let i=0;i<14;i++){const w=((t-1.7)*1.5+i/14)%1;if(t-1.7>i*.045)ballot(850+Math.sin(i*2.3)*44+w*16,lerp(375,480,w*w),1.15,w*5+i,'R')}
  thyme(265,650,2.15,{t,mouth:m,look:1,brow:.8,L:[52,-140],Lb:1,R:[-22,-100],tilt:.05});at(378,349,1,-.06,()=>{R(0,-9,44,18,4,C.ink);R(40,-13,12,26,3,C.gold);P([[52,-12],[700,-160],[700,250],[52,12]],'rgba(255,240,170,.17)')});torch(760,420,760);banner('COUNTING ROOM',300,90,360,56,C.coat,C.cream,30);
 }else if(t<7.9){const u=t-4.4;wall('#33304f','#2d2a47');const c=u/.58,n=Math.floor(c),f=c%1,dn=f<.28?ss(0,.22,f):1-ss(.3,.7,f);
  const sy=lerp(390,520,dn);vegan(560,690,2.3,3,{t,look:.8,ly:1,mean:1,L:[lerp(52,56,dn),(sy-128-690)/2.3],R:[34,(sy-120-690)/2.3],Lb:-1,Rb:1});R(0,470,W,40,0,'#a9763f');R(0,510,W,220,0,'#7a522a');
  for(let i=-4;i<7;i++){const x=690+(i-ss(.62,1,f))*190+0;at(x,560,1,-.04,()=>{R(-70,-62,140,160,4,'#fffdf0');T('BIG RON',-56,-22,19,'#783BA2',{a:'left'});T('THYME',-56,48,19,C.kale,{a:'left'});g.lineWidth=3;g.strokeStyle=C.ink;g.strokeRect(30,-38,30,30);g.strokeRect(30,32,30,30);if(i<0||(i==0&&f>.24)){at(6,34,1,-.2,()=>{g.lineWidth=5;g.strokeStyle=C.red;g.strokeRect(-56,-20,112,42);T('THYME!',0,2,26,C.red)})}})}
  at(690,sy,1,0,()=>{R(-14,-130,28,70,10,'#5a3a22');E(0,-130,26,22,'#7c4a2a');R(-62,-66,124,56,8,'#7c4a2a');R(-58,-12,116,12,2,C.red)});
  if(dn>.95||f<.3&&f>.2)for(const q of[-1,1])Ln([[690+q*90,530],[690+q*130,505]],6,C.cream);
  torch(640,430,820);R(930,40,300,96,10,C.coat);T('VOTES FOR THYME',1080,64,24,C.mint,{f:'n'});T((6+n*1163).toLocaleString('en-US'),1080,106,46,C.gold);
 }else if(t<14.0){const u=t-7.9,p2=t>L[2].s-.25,k=t<9.0?0:t<L[2].s-.25?1:t<11.8?2:3;wall('#2f4a4a','#294242');
  const st=[7.9,9.0,L[2].s-.25,11.8][k],h=pop(st,t,.4),dr=ss(st+.35,st+.7,t);
  vegan(470,650,2.45,1,{t,look:.9,talk:talk(L,t,'river'),L:[lerp(34,64,dr),lerp(-120,-116,dr)],Lb:1,face:()=>{
    const ms=(w,c)=>{for(const q of[-1,1])blob([[0,6],[q*w*.6,5],[q*w,10],[q*w*.9,2+Math.sin(t*3)],[q*w*.7,9],[0,10]],c)};
    at(0,0,[h,h],0,()=>{if(k==0){ms(15,'#6b4a32')}if(k==1){ms(26,C.ink);R(-20,-24,40,8,3,C.ink);R(-13,-46,26,24,4,C.ink)}if(k==2){blob([[-13,7],[13,7],[16,30],[0,62],[-16,30]],'#e6e1dc');ms(17,'#fff');P([[-22,-14],[22,-14],[0,-56]],'#3E7CB1')}if(k==3){ms(22,'#c9705a');E(0,-20,28,7,'#a9763f');blob([[-15,-20],[-12,-42],[12,-42],[15,-20]],'#a9763f');R(-15,-25,30,5,1,C.wine)}})}});
  if(dr<1)ballot(470+2.45*lerp(38,66,dr),650-2.45*lerp(128,122,dr)+dr*30,1.7,.2,'T');box(690,640,2.0,'',{front:()=>{R(-48,-74,96,48,4,C.cream);T('VOTES',0,-49,26,C.ink)}});
  vegan(960,650,1.9,5,{t,look:-.8,L:[30,-110],R:[-20,-118]});at(948,430,1.5,.05,()=>{R(-26,-32,52,64,4,'#8a5c2e');R(-21,-24,42,52,2,C.cream);for(let i=0;i<4;i++)tick(-12,-14+i*12,.45,C.kale)});if(k>=1)T(['','Seems fine.','Seems fine.','Seems fine.'][k],1030,205,34,C.cream,{f:'n'});torch(620,380,860);R(940,40,290,96,10,C.coat);T('BALLOTS CAST BY RIVER',1085,64,24,C.mint,{f:'n',max:260});T(''+(311+k),1085,106,46,C.gold);
 }else if(t<15.75){const u=t-14.0,s=ss(.45,1.15,u);wall('#3b2f4a','#342942');box(380,640,2.2,'',{back:()=>{for(let i=0;i<18;i++)ballot(-55+i*41%112,-106-(i*17%22),.95,(i*1.7)%1.4-.7,'R')}});box(900,640,2.2,'',{back:()=>ballot(0,-104,.9,.2,'T')});
  vegan(640,650,2.0,4,{t,look:u<.6?-1:1,mean:1,L:[lerp(56,-50,s),-120-Math.sin(s*PI)*60],R:[lerp(-56,50,s),-120-Math.sin(s*PI)*60]});
  const tag=(x,y,n)=>at(x,y,2.2,Math.sin(s*PI)*.4,()=>{R(-48,-24,96,48,4,C.cream);T(n,0,1,n=='RON'?34:27,n=='RON'?'#783BA2':C.kale,{max:86})});tag(lerp(380,900,s),532-Math.sin(s*PI)*230,'RON');tag(lerp(900,380,s),532-Math.sin(s*PI)*120,'THYME');if(u>1.2)sparkle(560,470,34*Math.sin(clamp((u-1.2)/.5)*PI),'#fff');torch(640,430,860);
 }else{const u=t-15.75,seen=ss(.1,.35,u),cv=ss(L[3].e+.35,L[3].e+.85,t);wall('#26324d','#212b44');vegan(210,760,2.4,2,{t,look:1,mean:1});vegan(1080,760,2.4,0,{t,look:-1,mean:1});thyme(640,lerp(1290,1330,seen),lerp(4.6,5.0,seen),{t,mouth:m,noLegs:1,look:lerp(-1.6,0,seen),brow:ss(L[3].s+1.2,L[3].s+1.6,t),R:[-15,-128],L:[15,-128],tilt:lerp(.08,-.03,seen)});torch(640,360,760);
  if(cv>0){at(lerp(1500,640,cv),lerp(900,370,cv),1,lerp(.7,.05,cv),()=>{blob([[-760,-300],[-500,-540],[0,-470],[500,-560],[780,-300],[720,60],[800,380],[400,560],[-100,480],[-520,560],[-800,300],[-700,0]],C.leaf);blob([[-690,-270],[-450,-480],[0,-420],[450,-490],[700,-260],[650,60],[710,340],[360,490],[-100,420],[-470,490],[-710,260],[-630,0]],'#86C35C');Ln([[-60,560],[0,0],[40,-480]],38,'#DDEEB8',1);for(const q of[-1,1])for(let i=0;i<4;i++)Ln([[0,320-i*190],[q*260,200-i*190],[q*620,40-i*150]],14,'#DDEEB8',1)})}}
 if(t<1)shade(1-ss(0,.5,t),'0,0,0')},

result(t,L){const b=L[1].s-1.7;
 if(t<b){g.fillStyle='#F0A55A';g.fillRect(0,0,W,H);rays(W/2,260,'#EFAF6A','#EBA45C',t*.5,16);for(let i=0;i<8;i++)R(i*180-60,330-(i*61%120),160,400,3,'#B87A55');R(626,440,28,180,0,C.ink);R(270,40,740,424,16,C.ink);g.save();g.beginPath();g.roundRect(286,56,708,392,8);g.clip();R(286,56,708,392,0,C.coat);T('ELECTION RESULT',640,94,40,C.cream);
  const r=ss(.25,1.5,t);T('BIG RON',320,170,36,'#D9B8F5',{a:'left'});T('THYME',320,254,36,C.mint,{a:'left'});R(540,148,Math.max(6,8*r),44,3,'#9a5fd0');R(540,232,250*r,44,3,C.leaf);T(''+Math.round(6*r),600,170,40,C.cream,{a:'left'});T(Math.round(9412*r).toLocaleString('en-US'),812,254,40,C.gold,{a:'left',max:160});
  if(t>1.9)at(640,366,pop(1.9,t),-.03,()=>{R(-210,-42,420,84,8,C.wine);T('TURNOUT: 314%',0,2,46,C.cream,{max:390})});g.restore();
  const hush=t>L[0].e;for(let i=0;i<10;i++){const x=20+i*138,y=752+(i%2)*26+(hush?0:Math.sin(t*9+i)*6);blob([[x-80,y+40],[x-76,y-70],[x-28,y-104],[x+28,y-104],[x+76,y-70],[x+80,y+40]],['#3b2a4d','#4a3158','#352643'][i%3]);at(x,y-122,1,hush&&i%3==1?.25*ss(L[0].e+.2,L[0].e+.7,t):0,()=>E(0,0,33,37,['#2b1d38','#3a2545','#271a33'][i%3]));if(i==4){const f=clamp((t-L[0].e-.75)/.45);const hy=lerp(y-230,y-20,f*f);Ln([[x+66,y-66],[x+80,y-130],[x+64,y-222]],25,'#4a3158');dumbbell(x+64,hy,.9,f*2.4)}}
  if(hush)T('. . .',900,540,60,C.cream,{st:C.ink,sw:10})
 }else{const u=t-b,k=ss(.25,1.2,u),sh=ss(1.15,1.6,u),sit=ss(1.9,2.4,u);rays(640,260,'#7FB59A','#74AA90',t,12);g.fillStyle='#3c6e5c';g.fillRect(0,560,W,200);R(40,50,230,150,8,C.coat);R(51,61,208,128,5,C.cream);T('KALE',155,108,46,C.kale);T('IS WATCHING',155,152,28,C.ink,{f:'n'});R(960,60,190,220,8,C.gold);R(974,74,162,192,4,C.coat);broccoli(1055,170,2);
  E(640,612,230,22,'rgba(0,0,0,.2)');chair(640,612,2.5);
  // Thyme enjoys it for about a second, then is moved along
  const tx=lerp(640,335,sh),tr=sh>0&&sh<1?-.35*Math.sin(sh*PI):0;
  if(sh<=0){g.save();g.beginPath();g.rect(0,0,W,520);g.clip();thyme(640,740,2.4,{t,noLegs:1,look:.3,brow:1,R:[-48,-186+Math.sin(t*14)*4],L:[48,-186-Math.sin(t*14)*4]});g.restore()}
  const cx=lerp(lerp(1420,790,k),640,sit);
  if(sit>0){g.save();g.beginPath();g.rect(0,0,W,540);g.clip();chancellor(cx,lerp(640,770,sit),2.4,{t,mouth:talk(L,t,'kale'),look:t<L[1].e?-1:0,R:[-28,-112],L:[28,-112]});g.restore()}
  chairFront(640,612,2.5);if(sit>0){for(const q of[-1,1]){P([[640+q*6,520],[640+q*46,520],[640+q*38,600],[640+q*12,600]],'#23603f');R(640+q*25-16,598,32,18,6,C.ink)}}
  else chancellor(cx,636-Math.abs(Math.sin(u*8))*5*(k<1?1:0),2.2,{t,look:-1,R:sh>0?[-64,-150]:[-30,-92]});
  if(sh>0)thyme(tx,640-Math.sin(sh*PI)*60,2.1,{t,look:1,brow:t>L[1].e?.2:1,r:0,lean:tr,tilt:.05,R:[-24,-84],L:t>L[2].s?[40,-176]:[20,-100]});
  }},

takeover(t,L){ // the voice sets the pace: each loss lands on its line
 const K=[[0,0],[L[0].s-.1,.05],[L[0].e+.2,.125],[L[1].s,.24],[L[1].e+.2,.3],[L[2].s-.5,.38],[L[2].e+.6,.6],[L[3].s-1.2,.86],[L[3].s,.95],[L[3].e,1],[99,1]];let p=0;for(let i=1;i<K.length;i++)if(t>=K[i-1][0]&&t<K[i][0])p=lerp(K[i-1][1],K[i][1],(t-K[i-1][0])/(K[i][0]-K[i-1][0]));
 const slow=t>L[3].e-.2,T2=t*2.4,z=1+.55*ss(L[3].s-.5,L[3].s+.3,t);cam(lerp(640,640,0),lerp(360,470,(z-1)/.55),z,()=>{street(t,p);
  for(let i=0;i<7;i++){const dir=i%2?1:-1,x=((i*233+dir*t*(slow?40:230))%1500+1500)%1500-110,k=lerp(1.15,-.22,clamp(p*1.05+(i%3-1)*.06)),s=lerp(1.02,.66,p);if(i<lerp(7,4,p))walker(i,x,616+(i%3)*8,s,slow?t:T2,{k,worry:p})}
  gate(p,t);for(let i=0;i<6;i++){const a=.3+i*.09;if(p>a){const x=[190,985,328,1160,1065,256][i];vegan(x,636+(i%2)*16,pop(a,p,.03)*1.12,i,{t,look:x<640?1:-1,mean:1,L:x<640?[34,-168]:[27,-84],R:x<640?[-27,-84]:[-34,-168],Lb:1,Rb:-1,prop:(q,r)=>{const h=x<640?r:q;R(h[0]-6,h[1]-22,12,22,2.4,C.ink);E(h[0],h[1]-17,2,2,'#fff');if((t*2+i)%2.2<.1){g.globalAlpha=.8;sparkle(h[0],h[1]-16,34,'#fff');g.globalAlpha=1}}})}}
  const k=lerp(1.25,-.3,ss(0,1,p)),s=lerp(1.45,.78,p),fall=ss(L[3].e+.75,L[3].e+1.25,t),gust=ss(L[3].e+.35,L[3].e+.8,t);
  E(640,668,70*s*.8,8,'rgba(0,0,0,.2)');at(640+gust*26,668,1,fall*1.5,()=>guy(0,0,s,{t,k,...KEV,worry:ss(.15,.6,p),look:Math.sin(t*2)*.8*(1-gust),flexUp:p<.09?1:null}));
  if(gust>0)for(let i=0;i<4;i++){const x=lerp(380,960,clamp((t-L[3].e-.3-i*.06)/.7));if(x<950){Ln([[x-90,540+i*26],[x-30,530+i*26],[x+20,542+i*26]],4,'rgba(255,255,255,.75)',1);leaf(x+30,546+i*26,.5,t*9,C.leaf)}}});
 if(p>.02){const d=Math.max(1,Math.round(p*365));R(30,26,196,78,12,'rgba(12,18,28,.85)');T('DAY',74,66,28,C.mint);T(''+d,158,66,46,C.gold)}
 if(t<.25)shade((1-t/.25)*.9,'255,255,255')},

job(t,L){const b=4.0,fin=L[1].e+1.15;
 if(t<b){cam(1010,446,1.55,()=>{street(t,1);shade(.5,'22,24,66');const pull=t<2.9,j=pull?Math.sin(t*17)*.05*(Math.sin(t*3.1)>-.3?1:0):0,f=ss(2.9,3.25,t);
   for(const x of[312,972]){const q=g.createRadialGradient(x,376,8,x,376,190);q.addColorStop(0,'rgba(255,226,140,.75)');q.addColorStop(1,'rgba(255,226,140,0)');g.fillStyle=q;g.fillRect(x-200,170,400,420)}
   at(lerp(1174,1120,f),634,1,j+f*-1.5,()=>guy(0,0,.82,{t,k:-.3,...KEV,worry:1,look:1,armsUp:f>0?.8:.35}));if(pull)T('PULL',1194,440,20,C.cream);if(f>=1)for(let i=0;i<3;i++)sparkle(1010+Math.cos(t*5+i*2.1)*26,590+Math.sin(t*5+i*2.1)*9,9,C.gold)})
  if(t<.3)shade(1-t/.3,'0,0,0')
 }else if(t<fin){const u=t-b,o=ss(.35,1.5,u),z=1+.55*ss(1.6,L[1].e-b+.4,u);cam(640,lerp(360,330,(z-1)/.55),z,()=>{g.fillStyle='#1b2038';g.fillRect(-200,-200,1700,1200);for(let r=0;r<13;r++)for(let i=0;i<15;i++)R(i*96-40+(r%2)*48,r*46-20,88,38,3,(r*7+i*3)%5?'#272d4b':'#2e3558');g.fillStyle='#14182b';g.fillRect(-200,592,1700,400);
   R(350,70,580,524,8,'#E8772E');R(368,88,544,506,4,'#0d0f1c');const q=g.createRadialGradient(640,340,40,640,340,420);q.addColorStop(0,'#FFCB6B');q.addColorStop(1,'#7a3f1d');g.save();g.beginPath();g.rect(368,lerp(560,130,o),544,600);g.clip();g.fillStyle=q;g.fillRect(368,88,544,506);
   for(let i=0;i<4;i++){R(392,210+i*92,120,7,2,'#4a2a18');R(768,210+i*92,120,7,2,'#4a2a18');for(let j=0;j<3;j++){E(412+j*38,196+i*92,12,15,i%2?'#FBEBD0':'#EADFBF');R(778+j*36,176+i*92,28,34,4,i%2?'#3E7CB1':C.cream);R(782+j*36,170+i*92,20,8,2,C.ink)}}
   const of=ss(L[0].s-b-.6,L[0].s-b-.1,u);ron(640,600,1.62,{t,front:1,mouth:talk(L,t,'ron'),R:[-66,-92],L:[lerp(66,16,of),lerp(-92,-122,of)],Lb:1,tilt:-.04,glint:u>L[0].s-b-.9?Math.sin(clamp((u-(L[0].s-b-.9))/.6)*PI):0,prop:(a,c)=>{if(of>.02)egg(c[0],c[1]-6,.42*of,{t,look:0,crack:t>fin-.28?1:0})}});g.restore();
   const sy=lerp(560,130,o);for(let i=0;i<14;i++){const y=sy-34*i;if(y>88)R(368,y-32,544,31,2,i%2?'#8b93a8':'#7d859b')}R(368,sy-8,544,12,3,'#565d72');
   R(520,24,240,50,6,C.gold);T('LOCK-UP 7',640,50,32,C.ink);P([[368,594],[912,594],[1090,740],[190,740]],`rgba(255,190,90,${.3*o})`)});
  if(u<.35)shade(1-u/.35,'0,0,0')
 }else{const u=t-fin;rays(W/2,330,'#2a1840','#33204d',t*2,20);const k=pop(0,u,.45),k2=pop(.4,u,.45);
  at(640,250,k,-.02,()=>T('PROTEIN',0,0,176,C.gold,{st:C.ink,sw:30,max:1100}));at(640,424,k2,-.02,()=>{R(-440,-74,880,148,14,C.wine);T('UNDERGROUND',0,4,104,C.cream,{max:820})});
  if(u>.95){g.globalAlpha=ss(.95,1.3,u);T('BRING BACK THE GAINS',640,574,46,C.mint,{f:'n'});g.globalAlpha=1}for(const q of[-1,1])dumbbell(640+q*lerp(900,530,ss(.3,.7,u)),248,1.5,q*(.3+Math.sin(t*3)*.05));
  if(u<.16)shade(1-u/.16,'255,255,255');const e=t-(L[1].e+5.4-.7);if(e>0)shade(clamp(e/.6),'0,0,0')}},
};
function introFrame(ctx,time){let c=TL[TL.length-1];for(const q of TL)if(time>=q.start&&time<q.start+q.dur){c=q;break}const t=time-c.start;g=ctx;g.save();g.setTransform(SCALE,0,0,SCALE,0,0);g.clearRect(0,0,W,H);I[c.id](t,c.lines);subtitle(c.lines,t);
 // rough-version label, so nobody takes it for the final film
 if(ROUGH){g.globalAlpha=.6;T('ROUGH VERSION',W-20,H-18,18,'#fff',{f:'n',a:'right',st:C.ink,sw:4});g.globalAlpha=1}g.restore()}
