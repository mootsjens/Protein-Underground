const W=1024,H=512,PI=Math.PI;
const C={coat:'#14433F',lapel:'#297062',silk:'#FFFAE1',gold:'#FFBF35',wine:'#9F2342',skin:'#F1B98C',blush:'#D88765',hair:'#352530',ink:'#191D2A',
 leaf:'#6EAD49',kale:'#34804D',cream:'#F6EFD9',red:'#D8432F',sky:'#A9D6D5',dark:'#0F2B28',mint:'#BFDDB0'};
let g;
const clamp=(x,a=0,b=1)=>Math.max(a,Math.min(b,x)), lerp=(a,b,t)=>a+(b-a)*t;
const ss=(a,b,t)=>{t=clamp((t-a)/(b-a));return t*t*(3-2*t)};
const pop=(a,t,d=.45)=>{let u=clamp((t-a)/d);if(u<=0)return 0;if(u>=1)return 1;return 1+Math.pow(2,-9*u)*Math.sin((u*10-.75)*2*PI/3)*-1*-1};
function at(x,y,s,r,f){g.save();g.translate(x,y);if(r)g.rotate(r);if(Array.isArray(s))g.scale(s[0],s[1]);else g.scale(s,s);f();g.restore()}
function P(pts,fill,close=true){g.beginPath();pts.forEach((p,i)=>i?g.lineTo(p[0],p[1]):g.moveTo(p[0],p[1]));if(close)g.closePath();g.fillStyle=fill;g.fill()}
function blob(pts,fill){ // smooth closed shape
 g.beginPath();const n=pts.length,m=(a,b)=>[(a[0]+b[0])/2,(a[1]+b[1])/2];let s=m(pts[n-1],pts[0]);g.moveTo(...s);
 for(let i=0;i<n;i++){const e=m(pts[i],pts[(i+1)%n]);g.quadraticCurveTo(pts[i][0],pts[i][1],e[0],e[1])}g.closePath();g.fillStyle=fill;g.fill()}
function E(x,y,rx,ry,fill,r=0){g.beginPath();g.ellipse(x,y,Math.max(0,rx),Math.max(0,ry),r,0,2*PI);g.fillStyle=fill;g.fill()}
function R(x,y,w,h,r,fill){g.beginPath();g.roundRect(x,y,w,h,r);g.fillStyle=fill;g.fill()}
function Ln(pts,w,col,curve){g.beginPath();g.moveTo(...pts[0]);if(curve&&pts.length==3)g.quadraticCurveTo(...pts[1],...pts[2]);else pts.slice(1).forEach(p=>g.lineTo(...p));g.lineWidth=w;g.strokeStyle=col;g.lineCap=g.lineJoin='round';g.stroke()}
function T(s,x,y,size,col,o={}){g.font=`${o.f==='n'?'700 ':''}${size}px ${o.f==='n'?'Barlow':'Bowlby'}`;g.textAlign=o.a||'center';g.textBaseline='middle';
 let w=g.measureText(s).width,k=o.max&&w>o.max?o.max/w:1;g.save();g.translate(x,y);if(o.r)g.rotate(o.r);g.scale(k,k);
 if(o.st){g.lineJoin='round';g.lineWidth=o.sw||10;g.strokeStyle=o.st;g.strokeText(s,0,0)}g.fillStyle=col;g.fillText(s,0,0);g.restore()}
function rays(cx,cy,a,b,t,n=14){g.fillStyle=a;g.fillRect(0,0,W,H);g.fillStyle=b;for(let i=0;i<n;i++){const u=i/n*2*PI+t*.06,d=PI/n/1;g.beginPath();g.moveTo(cx,cy);g.lineTo(cx+1300*Math.cos(u),cy+1300*Math.sin(u));g.lineTo(cx+1300*Math.cos(u+d),cy+1300*Math.sin(u+d));g.fill()}}
function leaf(x,y,s,r,col){at(x,y,s,r,()=>{g.beginPath();g.moveTo(0,0);g.quadraticCurveTo(14,-16,0,-40);g.quadraticCurveTo(-14,-16,0,0);g.fillStyle=col;g.fill()})}
function broccoli(x,y,s,main=C.gold,stem=C.gold){at(x,y,s,0,()=>{P([[-9,34],[9,34],[7,4],[20,-8],[12,-14],[0,-2],[-12,-14],[-20,-8],[-7,4]],stem);[[-24,-14,15],[24,-14,15],[-13,-30,17],[13,-30,17],[0,-18,17]].forEach(q=>E(q[0],q[1],q[2],q[2],main))})}
function sparkle(x,y,s,col='#fff'){if(s<=0)return;P([[x,y-s],[x+s*.2,y-s*.2],[x+s,y],[x+s*.2,y+s*.2],[x,y+s],[x-s*.2,y+s*.2],[x-s,y],[x-s*.2,y-s*.2]],col)}

// ---- Minister Thyme: the widths and heights are the game model's, drawn flat from the front. Origin: his feet.
function arm(sh,hand,bend,front){const L1=31,L2=31;let dx=hand[0]-sh[0],dy=hand[1]-sh[1],d=Math.min(Math.hypot(dx,dy),61);const a=Math.atan2(dy,dx),k=Math.acos(clamp((L1*L1+d*d-L2*L2)/(2*L1*d),-1,1))*bend;
 const el=[sh[0]+L1*Math.cos(a+k),sh[1]+L1*Math.sin(a+k)],h=[sh[0]+d*Math.cos(a),sh[1]+d*Math.sin(a)];
 const u=[(h[0]-el[0])/L2,(h[1]-el[1])/L2],q=n=>[el[0]+u[0]*n,el[1]+u[1]*n];
 Ln([sh,el,q(25)],9.4,'#0d322f');Ln([sh,el,q(25)],8,C.coat);Ln([q(25),q(27)],8,C.gold);Ln([q(28.5),q(30)],7,C.silk);return{h:[el[0]+u[0]*35,el[1]+u[1]*35],a:Math.atan2(u[1],u[0])}}
function hand(p,point){E(p.h[0],p.h[1],4.8,4.6,C.skin);const f=(da,l,w)=>Ln([p.h,[p.h[0]+l*Math.cos(p.a+da),p.h[1]+l*Math.sin(p.a+da)]],w,C.skin);if(point){f(0,11,2.8);f(1.4,5,2.8)}else{f(-.35,7.5,2.9);f(0,8,2.9);f(.35,7.5,2.9);f(-1.3,6.5,2.7)}}
function thyme(x,y,s,o={}){const m=o.mouth||0,t=o.t||0,sw=Math.sin(t*1.7)*.012;at(x,y,s,(o.lean||0)+sw,()=>{
 const Rh=o.R||[-24,-84],Lh=o.L||[24,-84];
 let back=null;if(o.Lback)back=arm([15.6,-141],Lh,-1);
 if(!o.noLegs){R(-13,-95,11,95,3,C.ink);R(2,-95,11,95,3,C.ink)}
 blob([[-15,-86],[-14,-100],[-10.6,-117],[-13.5,-134],[-18,-145],[-9,-153],[9,-153],[18,-145],[13.5,-134],[10.6,-117],[14,-100],[15,-86],[8,-86],[-8,-86]],C.coat);
 R(-4.6,-170,9.2,24,2,'#D99E72');P([[0,-115],[9,-150],[-9,-150]],C.silk);P([[-1.6,-144],[1.6,-144],[2.4,-122],[0,-117],[-2.4,-122]],C.wine);E(0,-146,3,2.8,C.wine);
 for(const q of[-1,1]){P([[q*7,-152],[q*14,-146],[q*10,-138],[q*12,-134],[0,-113],[q*2,-122]],C.lapel);blob([[q*1,-150],[q*8,-153],[q*7,-145],[q*3,-144]],C.silk);R(q*8-3.7,-103,7.4,2,1,C.lapel)}
 Ln([[-14,-143],[-3,-133],[11,-119]],5,'#D88C24',1);Ln([[-14,-144],[-3,-134],[11,-120]],2,C.gold,1);
 for(let i=0;i<4;i++)E(0,-111+i*7,1.2,1.2,C.gold);E(8.5,-138,3.2,3.6,C.wine);at(8.5,-138,.075,0,()=>broccoli(0,4,1));
 // head
 at(0,-184+m*-1.1,1,(o.tilt||0)+Math.sin(t*2.3)*.02+m*.018,()=>{const lx=(o.look||0)*1.6;
  E(-13.4,2,3.2,5,C.skin,.2);E(13.4,2,3.2,5,C.skin,-.2);E(-13.8,2,1.6,3,C.blush);E(13.8,2,1.6,3,C.blush);
  R(-13.4,-15,26.8,20,8,C.hair);R(-13.2,-6,3,9,1.4,'#B6A499');R(10.2,-6,3,9,1.4,'#B6A499');
  blob([[-12,-14],[-13.4,-4],[-13,4],[-9.6,10],[-8,15],[-5.5,21+m*2.4],[5.5,21+m*2.4],[8,15],[9.6,10],[13,4],[13.4,-4],[12,-14],[0,-17]],C.skin);
  blob([[-13,-15],[-11,-8],[-2,-10],[7,-12],[13,-9],[13,-17],[0,-19]],C.hair);
  const bl=o.blink??((t%3.7)<.12?1:0);for(const q of[-1,1]){const e=q*5.6;E(e,0,4.3,(q>0?2.9:2.5)*(1-bl),C.silk);if(!bl){E(e+lx,0,1.9,1.9,'#627443');E(e+lx,0,1.15,1.3,C.ink);E(e+lx-.5,-.7,.45,.45,'#fff')}
   Ln([[e-4.4,-.4],[e,-3.2+bl*3.2],[e+4.4,-.6]],.8,C.hair,1)}
  const b=(o.brow||0)*3.4;Ln([[-10,-6.4],[-7,-8.6],[-2.2,-5.6]],2.1,C.hair,1);Ln([[2.2,-6-b*.6],[6.5,-11-b*1.4],[10,-6.6-b*.4]],2.1,C.hair,1);
  blob([[-1.8,-3],[1.8,-3],[3.4,5],[0,8],[-3.4,5]],'#E0A376');E(0,5,3,2.4,'#E8AE80');
  // mouth, then the moustache on top
  if(m>.12){E(.6,12.2+m*1.6,3.6+m*.8,.8+m*3.2,'#5a1822');E(.6,13.4+m*2.6,2.2,.4+m*1.3,'#c9505a');R(-1.9,10.4,5,1.1,.5,C.silk)}else Ln([[-4,11.6],[1,13],[6,9.8]],.9,C.blush,1);
  const mz=m*.9;for(const q of[-1,1]){g.beginPath();g.moveTo(0,7.2);g.quadraticCurveTo(q*5,7.4-mz,q*9.4,8.2-mz);g.quadraticCurveTo(q*12,7,q*11.4,4-mz*1.5);g.quadraticCurveTo(q*11,10-mz,q*6,10.4-mz);g.quadraticCurveTo(q*2,10.2,0,9.4);g.fillStyle=C.hair;g.fill()}
  // hat
  E(0,-15,20.5,3.6,'#0d1018');P([[-13,-16],[-15.4,-39],[15.4,-39],[13,-16]],C.ink);P([[-13,-16],[-13.6,-21.4],[13.6,-21.4],[13,-16]],C.wine);E(0,-39,15.4,2.4,'#2a3044');E(0,-15,20.5,1.8,C.ink);E(0,-15.8,13,1.3,C.wine);
  for(let i=0;i<5;i++)leaf(13+i*.5,-20-i*4,.24,(i%2?-1:1)*.9,i%2?C.kale:C.leaf);
 });
 const pr=arm([-15.6,-141],Rh,o.Rb||1);if(o.prop)o.prop(pr);hand(pr,o.point);
 if(!back){back=arm([15.6,-141],Lh,o.Lb||-1)}hand(back,o.pointL);
})}
// ---- citizens
function guy(x,y,s,o={}){const k=o.k||0,t=o.t||0;at(x,y,s,o.r||0,()=>{const sk=o.skin||'#E8B08A',sh=o.shirt||'#5B8FB0',sw=lerp(24,66,k),aw=lerp(12,40,k),hy=-150-k*8;
 for(const q of[-1,1]){R(q*13-9,-52,18,48,6,o.pants||'#4a4a63');R(q*14-13,-8,26,9,4,'#33283a')}
 if(o.armsUp==null&&o.flexUp==null){for(const q of[-1,1]){const sx=q*(sw+aw*.1),a=lerp(.12,.75,k)+(o.reach&&q>0?o.reach:0)*1.1;at(sx,-112,1,-q*a,()=>{R(-aw/2,-4,aw,56,aw/2,sk);if(k>.1){E(q*aw*.12,20,aw*.6,20*k+8,sk);Ln([[-aw*.2,6],[q*aw*.5,18],[aw*.1,34]],2.5*k,'#c98b62',1)}at(0,50,1,q*a*lerp(.2,1.6,k),()=>{R(-aw*.38,-6,aw*.76,lerp(44,40,k),aw*.35,sk);E(0,lerp(42,38,k),9,9,sk)});if(!o.sleeveless)R(-aw/2-2,-8,aw+4,lerp(26,18,k),8,sh)})}}
 blob([[-sw,-122],[-sw-4,-104],[lerp(-23,-34,k),-72],[-23,-46],[23,-46],[lerp(23,34,k),-72],[sw+4,-104],[sw,-122],[10,-130],[-10,-130]],sh);
 if(k>.15){Ln([[0,-116],[0,-86]],3*k,'rgba(0,0,0,.25)');Ln([[-sw*.7,-92],[-sw*.3,-80],[0,-88]],3*k,'rgba(0,0,0,.25)',1);Ln([[sw*.7,-92],[sw*.3,-80],[0,-88]],3*k,'rgba(0,0,0,.25)',1)}
 if(o.sleeveless){E(-sw+2,-118,10,12,sk);E(sw-2,-118,10,12,sk)}
 if(o.scarf){R(-22,-138,44,14,7,C.red);R(6,-130,13,40,5,C.red)}
 R(-9-k*14,-138-k*4,18+k*28,20,6,sk);
 if(o.armsUp!=null){const u=o.armsUp,hy2=lerp(-92,-222,u);for(const q of[-1,1]){Ln([[q*26,-116],[q*lerp(50,46,u),lerp(-84,-160,u)],[q*46,hy2]],13,sk);E(q*46,hy2,9,9,sk);Ln([[q*22,-116],[q*lerp(36,34,u),lerp(-102,-134,u)]],19,sh)}}
 if(o.flexUp!=null){const u=o.flexUp;for(const q of[-1,1]){const a=[q*(sw-4),-112],e=[q*(sw+44+k*14),lerp(-84,-116,u)],h=[q*(sw+30+k*4),lerp(-40,-172,u)];Ln([a,e],16+k*12,sk);Ln([e,h],14+k*9,sk);E((a[0]+e[0])/2,(a[1]+e[1])/2-(8+k*8)*u,17+k*7,(9+k*16)*(.5+.5*u),sk);E(h[0],h[1],10+k*2,10+k*2,sk);E(a[0],a[1],14+k*6,14+k*4,o.sleeveless?sk:sh)}}
 at(0,hy,1,o.nod||0,()=>{E(-25,2,5,8,sk);E(25,2,5,8,sk);blob([[-26,-24],[-27,8],[-14,28],[14,28],[27,8],[26,-24],[0,-34]],sk);
  if(!o.bald)blob([[-28,-8],[-27,-34],[0,-42],[27,-34],[28,-8],[18,-18],[-16,-20]],o.hair||'#6b4a32');
  if(o.beanie){R(-28,-40,56,26,12,C.wine);E(0,-42,7,7,C.silk)}
  const bl=(t+1.3)%3.1<.12?.1:1;for(const q of[-1,1]){E(q*10,-3,5.6,6.4*bl,'#fff');E(q*10+(o.look||0)*2.6,-3+(o.ly||0)*2.5,2.6,3*bl,C.ink);Ln([[q*4,-14-(o.worry||0)*3],[q*16,-13+(o.worry||0)*3]],2.6,o.hair||'#6b4a32')}
  E(0,5,4.4,4,'#d3936a');const w=o.worry||0;if(o.talk)E(0,17,7,3+o.talk*5,'#5a1822');else Ln([[-9,17+w*3],[0,17+lerp(6,-5,w)],[9,17+w*3]],2.6,'#7c3a32',1)});
 if(o.over)o.over()})}
function barbell(x,y,s=1){at(x,y,s,0,()=>{R(-108,-3,216,6,3,'#8d93a0');for(const q of[-1,1]){R(q*76-7,-32,14,64,5,C.ink);R(q*92-6,-24,12,48,5,'#3a4056')}})}
function carton(x,y,s,o={}){at(x,y,s,o.r||0,()=>{P([[-44,-120],[-28,-158],[28,-158],[44,-120]],'#e7dcc0');R(-30,-172,60,16,3,C.kale);R(-44,-122,88,122,4,C.silk);R(-44,-46,88,46,4,C.leaf);P([[44,-122],[58,-130],[58,-8],[44,0]],'#d9ceb2');T('OAT',0,-100,28,C.coat);T('MILK*',0,-72,19,C.kale);
 const b=((o.t||0)%2.9)<.12?.1:1;E(-14,-34,4,5*b,C.ink);E(14,-34,4,5*b,C.ink);E(-24,-24,6,4,'#8fca6a');E(24,-24,6,4,'#8fca6a');Ln([[-10,-22],[0,-12],[10,-22]],3,C.ink,1);
 T('*WE HAVE DECIDED',0,-6,7.5,C.silk,{f:'n'})})}
function steak(x,y,s,o={}){const t=o.t||0,f=o.flex||0;at(x,y,s,Math.sin(t*6)*.03*f,()=>{for(const q of[-1,1]){const el=[q*(82+f*6),-18];Ln([[q*52,-8],el,[q*(78),-18-lerp(-30,40,f)]],15,'#b13a35');E(q*(68+f*2),-20-f*6,12+f*4,9+f*9,'#c24a42');E(q*78,-18-lerp(-30,40,f),11,11,'#c24a42')}
 blob([[-62,-34],[-34,-62],[14,-54],[54,-44],[70,-4],[52,40],[10,52],[-36,46],[-66,14]],'#f3d9c4');blob([[-52,-28],[-28,-50],[12,-43],[45,-34],[58,-4],[43,31],[8,41],[-30,36],[-54,10]],'#c24a42');Ln([[-40,14],[-24,28],[-6,22]],4,'#e89a8c',1);Ln([[20,-32],[36,-22],[40,-6]],4,'#e89a8c',1);
 for(const q of[-1,1]){E(q*16-2,-8,8,8,'#fff');E(q*16-2+q*-1.5,-7,3.6,4,C.ink);Ln([[q*28-2,-24],[q*8-2,-16]],5,'#6a1a1e')}Ln([[-14,14],[0,20],[16,10]],4,'#6a1a1e',1)})}
function kale(x,y,s,o={}){const t=o.t||0;at(x,y,s,Math.sin(t*2)*.03,()=>{for(let i=-2;i<=2;i++){at(i*9,34,1,i*.36+Math.sin(t*2+i)*.03,()=>{Ln([[0,0],[0,-92]],7,'#cfe3a6');for(let j=0;j<6;j++){const yy=-34-j*12,r=20-Math.abs(j-2.2)*2.4;E(-r*.72,yy,r*.72,11,i%2?C.kale:C.leaf,.4);E(r*.72,yy,r*.72,11,i%2?C.kale:C.leaf,-.4)}E(0,-104,13,12,i%2?C.kale:C.leaf);Ln([[0,-20],[0,-100]],3.4,'#cfe3a6')})}
 R(-26,14,52,30,8,C.wine);E(-13,-34,6,7,'#fff');E(13,-34,6,7,'#fff');E(-12,-33,2.8,3.4,C.ink);E(14,-33,2.8,3.4,C.ink);Ln([[-10,-20],[0,-10],[10,-20]],3.6,C.dark,1)
 if(o.halo)Ln([[-26,-124+Math.sin(t*3)*2],[0,-114+Math.sin(t*3)*2],[26,-124+Math.sin(t*3)*2]],5,C.gold,1)})}
function cow(x,y,s,o={}){const t=o.t||0,w=o.walk?Math.sin(t*9):0;at(x,y+Math.abs(w)*-3,s,0,()=>{for(const [lx,p] of[[-52,1],[-34,-1],[34,-1],[52,1]])at(lx,-46,1,w*p*.35,()=>{R(-8,0,16,42,5,'#fff');R(-9,36,18,10,3,'#5b4a4a')});Ln([[-74,-92],[-96,-70+w*6],[-90,-44]],5,'#fff',1);E(-91,-42,6,9,'#5b4a4a');
 R(-78,-108,156,72,32,'#fff');blob([[-60,-108],[-20,-106],[-22,-72],[-50,-66],[-70,-84]],'#4b3d45');blob([[14,-104],[40,-106],[44,-80],[22,-76]],'#4b3d45');E(-14,-38,18,9,'#f3a9a4');
 at(84,-116,1,(o.nod||0),()=>{Ln([[-16,-24],[-22,-40]],7,'#e9dcc0');Ln([[14,-26],[20,-42]],7,'#e9dcc0');E(-28,-14,13,7,'#4b3d45',.4);R(-20,-32,44,52,18,'#fff');R(-16,4,48,24,12,'#f3a9a4');E(0,15,3,4,'#a55e5e');E(18,15,3,4,'#a55e5e');E(-6,-10,4,5,C.ink);E(12,-10,4,5,C.ink);Ln([[-12,-20],[-2,-22]],3,C.ink);Ln([[8,-23],[18,-19]],3,C.ink);E(-5,0+((t*1.2)%1)*14,3,4*(1-((t*1.2)%1)*.4),'#7cc7e6')});
 if(o.case){R(96,-56,60,42,6,'#9a6236');R(116,-66,20,12,5,'#6d4323');R(96,-38,60,5,0,'#6d4323');E(140,-24,6,6,C.gold)}})}
function chair(x,y,s){at(x,y,s,0,()=>{R(-74,-168,148,150,26,C.wine);R(-66,-160,132,100,20,'#b5304f');for(const a of[-34,0,34])for(const b of[-138,-104])E(a,b,4,4,'#7c1831');R(-62,-22,14,22,4,'#5a3a22');R(48,-22,14,22,4,'#5a3a22')})}
function chairFront(x,y,s){at(x,y,s,0,()=>{R(-64,-72,128,52,14,'#b5304f');R(-88,-98,30,82,13,C.wine);R(58,-98,30,82,13,C.wine)})}
function egg(x,y,s,o={}){const t=o.t||0,w=o.worry||0;at(x+(w>.5?Math.sin(t*40)*1.6*w:0),y,s,0,()=>{E(0,-46,36,46,'#E9D3B0');E(-3,-49,33,42,'#FBEBD0');E(-14,-72,7,11,'rgba(255,255,255,.75)',.4);const b=(t%2.7)<.12?.1:1;for(const q of[-1,1]){E(q*12,-46,7,8*b,'#fff');E(q*12+(o.look||0)*2.6,-45,3,3.6*b,C.ink);Ln([[q*5,-60-w*4],[q*18,-58+w*4]],3,'#8a5a3a')}Ln([[-8,-26+w*2],[0,-26-w*4],[8,-26+w*2]],3,'#7c3a32',1);
 for(const [i,q] of[[0,-24],[1,25]]){const u=(t*.8+i*.5)%1;if(w>.2)E(q,-66+u*34,3,5*(1-u*.3),'#7cc7e6')}
 if(o.crack>0){const n=Math.ceil(o.crack*6),z=[[-36,-58],[-24,-68],[-16,-54],[-4,-70],[6,-56],[18,-70],[34,-60]].slice(0,n+1);Ln(z,3.4,'#6b4a32');if(o.crack>=1){E(20,-24,9,6,'#FFBF35');E(24,-12,5,9,'#FFBF35')}}})}
function dumbbell(x,y,s,r=0){at(x,y,s,r,()=>{R(-34,-6,68,12,4,'#8d93a0');for(const q of[-1,1]){R(q*34-10,-26,20,52,6,C.ink);R(q*50-7,-19,14,38,5,'#3a4056')}})}
function loaf(x,y,s,o={}){const t=o.t||0;at(x,y,s,0,()=>{E(0,6,128,20,'#d9ceb2');E(0,0,128,20,'#fff');R(-88,-74,176,74,24,'#7a4f30');R(-88,-74,176,30,22,'#935f39');for(let i=0;i<22;i++)E(-76+(i*47%154),-62+(i*29%54),4,3.2,i%3?'#5d3a22':C.leaf);const b=o.eyes||0;if(b>0)for(const q of[-1,1]){E(q*20,-38,10,11*b,'#fff');E(q*20+(o.look||0)*4,-37,4.4,5*b,C.ink)}
 for(let i=0;i<3;i++){const u=(t*.4+i/3)%1;g.globalAlpha=(1-u)*.5;Ln([[-40+i*40,-84-u*40],[-30+i*40+Math.sin(t*3+i)*8,-98-u*40],[-40+i*40,-112-u*40]],6,'#fff',1);g.globalAlpha=1}})}
function chickpea(x,y,s,o={}){const t=o.t||0;at(x,y,s,o.r||0,()=>{blob([[-30,-104],[-66,-70+Math.sin(t*6)*6],[-84,-14+Math.sin(t*6+1)*8],[-40,-20],[10,-40],[30,-104]],C.wine);for(const q of[-1,1]){Ln([[q*18,-14],[q*20,8]],9,'#b98a4e');E(q*24,10,13,7,C.wine)}
 E(0,-60,52,50,'#D9A95F');E(-4,-64,46,43,'#EBC27C');blob([[-6,-112],[2,-122],[12,-112],[4,-104]],'#D9A95F');Ln([[4,-108],[14,-88],[6,-72]],3,'#c08f4b',1);
 for(const q of[-1,1]){const h=o.arms||0,e=[q*lerp(74,70,h),lerp(-50,-84,h)],p=[q*lerp(52,66,h),lerp(-30,-120,h)];Ln([[q*46,-62],e,p],9,'#b98a4e');E(...p,8,8,C.wine)}
 R(-44,-80,88,22,11,C.kale);const b=(t%2.6)<.12?.1:1;for(const q of[-1,1]){E(q*15,-69,8,8*b,'#fff');E(q*15+(o.look||0)*3,-68,3.6,4*b,C.ink)}Ln([[-14,-46],[0,-32],[14,-46]],4,'#7c3a32',1);E(0,-24,0,0,C.gold);T('C',0,-22,20,C.wine)})}
function duvet(x,y,s,o={}){const t=o.t||0,b=o.bulge||0;at(x,y,s,o.r||0,()=>{const w=74,h=46+b*16,z=Math.sin(t*5)*2*b;
 blob([[-w,-h+6],[-w*.5,-h-6-b*8],[0,-h+2-b*12-z],[w*.5,-h-6-b*8],[w,-h+6],[w+7+b*6,-h*.4],[w,4],[w*.5,10],[0,5],[-w*.5,10],[-w,4],[-w-7-b*6,-h*.4]],'#DCE8F5');
 for(let i=-1;i<=1;i++)Ln([[i*37,-h-b*8],[i*41,-h*.4],[i*37,4]],3,'#a9c0da',1);Ln([[-w,-h*.45],[0,-h*.38+b*4],[w,-h*.45]],3,'#a9c0da',1);
 for(let i=0;i<8;i++)E(-58+(i*47%118),-h+14+(i*23%(h-14)),4.5,4.5,'#7fa3cc');
 if(b>.3){for(const q of[-50,8,46]){E(q,-h-b*7,11,6*b,'#E6CF9B');E(q+3,-h+4+((t*14+q)%10+10)%10,4,8*b,'#E6CF9B')}}})}
function bowl(x,y,s,o={}){const t=o.t||0;at(x,y,s,o.r||0,()=>{if(!o.empty){E(0,-44,52,14,'#E6CF9B');E(-10,-48,30,8,'#F1E0B8');for(const q of[-24,6,28])E(q,-45,3.4,2.4,'#c9a662')}g.beginPath();g.moveTo(-56,-42);g.quadraticCurveTo(-46,0,-18,0);g.lineTo(18,0);g.quadraticCurveTo(46,0,56,-42);g.quadraticCurveTo(0,-24,-56,-42);g.fillStyle=C.kale;g.fill();R(-20,-3,40,7,3,C.lapel);
 if(!o.empty&&!o.r)for(let i=0;i<3;i++){const u=(t*.45+i/3)%1;g.globalAlpha=(1-u)*.6;Ln([[-22+i*22,-62-u*30],[-14+i*22+Math.sin(t*3+i)*6,-74-u*30],[-22+i*22,-86-u*30]],5,'#fff',1);g.globalAlpha=1}})}
function flame(x,y,s,t,i){const f=1+Math.sin(t*13+i*2)*.16,w=Math.sin(t*9+i)*7;at(x,y,[s,s*f],0,()=>{blob([[-20,0],[-23,-26],[-8,-44],[w,-84],[10,-46],[24,-24],[20,0],[0,8]],'#E8542E');blob([[-12,2],[-13,-18],[-3,-28],[w*.6,-54],[7,-28],[13,-16],[12,2],[0,6]],C.gold);blob([[-6,3],[-6,-9],[w*.3,-26],[6,-9],[6,3]],'#FFF3C0')})}
function oven(x,y,s,o={}){const t=o.t||0,h=o.heat||0,sh=h>.5?Math.sin(t*46)*2.6*h:0;at(x+sh,y,s,0,()=>{R(-86,-214,172,214,10,'#EDE6D2');R(-86,-214,172,40,10,'#d3c9ae');for(const q of[-56,-24,8])E(q,-194,9,9,C.ink);R(34,-204,40,20,4,C.ink);T(h>.1?'!!!':'OK',54,-193,16,h>.1?C.red:C.leaf,{f:'n'});
 R(-68,-160,136,118,8,'#2a2226');if(h>0){g.globalAlpha=h*(.75+.25*Math.sin(t*17));R(-68,-160,136,118,8,'#E8542E');g.globalAlpha=1}
 if(o.inside){g.save();g.beginPath();g.rect(-68,-160,136,118);g.clip();duvet(0,-50,.82,{t,bulge:1});for(let i=0;i<4;i++)if(h>.4)flame(-48+i*32,-40,.62*h,t,i);g.restore()}
 if(o.open){P([[-68,-42],[68,-42],[82,-8],[-82,-8]],'#c9bfa4');P([[-54,-38],[54,-38],[64,-14],[-64,-14]],'#4a4046')}else{g.globalAlpha=.25;R(-68,-160,136,118,8,'#CDE8EA');g.globalAlpha=1;R(-74,-166,148,130,9,'rgba(0,0,0,0)');g.lineWidth=11;g.strokeStyle='#c9bfa4';g.beginPath();g.roundRect(-72,-164,144,126,9);g.stroke();R(-52,-172,104,9,4,C.ink)}
 R(-86,-8,172,8,2,'#a89e84')})}
function tick(x,y,s,col){Ln([[x-10*s,y],[x-2*s,y+9*s],[x+12*s,y-12*s]],6*s,col)}

// ---- frame furniture
function caption(L,t){let c=L.find(l=>t>=l.s-.1&&t<=l.e+.45);g.fillStyle=C.dark;g.fillRect(0,432,W,80);g.fillStyle=C.gold;g.fillRect(0,428,W,5);if(!c)return;T(c.cap,W/2,474,48,C.cream,{f:'n',max:970})}
function bug(t){R(796,14,214,34,17,'rgba(15,43,40,.88)');T('MINISTRY TV',878,32,24,C.cream,{f:'n'});if(t%1.2<.8)E(950,31,6,6,C.red);T('LIVE',989,32,20,C.cream,{f:'n'})}
function ident(t){rays(W/2,232,C.coat,'#1b534d',t*3);const k=pop(.05,t,.6);at(W/2,205,k*2.5,0,()=>{E(0,-6,54,54,C.gold);E(0,-6,48,48,C.wine);broccoli(0,-2,.92)});T('MINISTRY OF NUTRITION',W/2,390,48,C.cream,{max:900});T('MANDATORY VIEWING',W/2,444,34,C.gold,{f:'n'})}
function endcard(a,b,t,small){rays(W/2,250,C.wine,'#b22c4c',t*2);const k=pop(0,t,.5),k2=pop(.35,t,.5);at(W/2,b?170:215,k,-.02,()=>T(a,0,0,80,C.cream,{max:930,st:C.ink,sw:16}));if(b)at(W/2,280,k2,-.02,()=>T(b,0,0,80,C.gold,{max:930,st:C.ink,sw:16}));if(t>.8)T(small,W/2,410,38,C.cream,{f:'n',max:960})}
function room(t,a='#7FB59A',b='#74AA90'){rays(W/2,300,a,b,t,12);g.fillStyle='#3c6e5c';g.fillRect(0,384,W,128)}
const mouthAt=(L,t)=>{for(const l of L)if(t>=l.s&&t<l.e){const i=(t-l.s)*24,k=Math.floor(i);return l.mouth[k]||0}return 0};
const on=(l,t,p=.35)=>ss(l.s-p,l.s,t);

const S={
gary(t,L){room(t);const m=mouthAt(L,t),k=ss(L[1].e+.15,L[1].e+1.3,t),jig=k>0&&k<1?Math.sin(t*50)*4:0;
 // the poster-like wall sign
 R(498,330,10,76,3,C.ink);R(436,290,134,54,7,C.coat);T('EXHIBIT A',503,318,30,C.gold,{f:'n'});
 const scoop=t>L[1].s+.6&&t<L[1].e+.3,r3=on(L[2],t)*(1-ss(L[2].e,L[2].e+.3,t)),mum=ss(L[3].s-.3,L[3].s+.7,t);
 E(710,404,120,14,'rgba(0,0,0,.2)');
 guy(710+jig,404,1.75,{k,t,worry:Math.max(k,.0),reach:r3*(.65+.35*Math.sin(t*14)),ly:r3?1:0,shirt:'#D98A3D',look:scoop?-.9:mum>.5?1:0});
 if(scoop){const u=ss(L[1].s+.6,L[1].e,t);at(lerp(560,672,u),lerp(250,150,u),1.2,lerp(0,.5,u),()=>{Ln([[-44,0],[0,0]],8,'#8d93a0');E(12,0,20,14,'#8d93a0');E(12,-8,18,12,C.silk)})}
 if(mum>0){guy(lerp(1090,948,mum)+Math.sin(t*10)*4*(mum<1?0:1),404,1.05,{t,shirt:'#9a78b8',pants:'#6d5488',hair:'#d9d4d0',look:-1,worry:.8,armsUp:.45});}
 if(r3>.5)T('?',860,120,70,C.gold,{st:C.ink,sw:10,r:Math.sin(t*5)*.15});
 const p=t<L[1].e?1:.4;thyme(235,668,2.75,{t,mouth:m,noLegs:1,look:1,Lb:1,brow:ss(L[1].e,L[1].e+.4,t),L:t>L[4].s?[40,-186+Math.sin(t*12)*3]:[52,-150+Math.sin(t*2)*3],pointL:1,R:[-22,-104],tilt:k?.04:0})},
tofu(t,L){const gr=g.createRadialGradient(W/2,230,20,W/2,230,620);gr.addColorStop(0,'#31665b');gr.addColorStop(1,'#071715');g.fillStyle=gr;g.fillRect(0,0,W,H);
 // drapes
 for(let i=0;i<6;i++)for(const q of[-1,1]){const x=W/2+q*(520-i*34);R(x-20,-10,40,540,18,i%2?'#113b36':'#0d2f2b')}
 const beam=g.createLinearGradient(0,0,0,400);beam.addColorStop(0,'rgba(255,246,205,.42)');beam.addColorStop(1,'rgba(255,246,205,0)');P([[W/2-50,0],[W/2+50,0],[W/2+230,410],[W/2-230,410]],beam);
 E(W/2,392,190,34,'#c8b98c');E(W/2,380,190,34,'#efe3bd');E(W/2,376,150,24,'#fff7dc');
 const a=t*.7,z=t<L[3].s?1:lerp(1,1.12,ss(L[3].s,L[3].s+1,t)),r=92*z,cy=250+Math.sin(t*1.3)*7,q=.34,h=118*z,pt=i=>[W/2+r*Math.cos(a+i*PI/2),r*q*Math.sin(a+i*PI/2)];
 const p=[0,1,2,3].map(pt);const f=[];for(let i=0;i<4;i++){const j=(i+1)%4,my=(p[i][1]+p[j][1]);if(my>0)f.push([i,j,my,(p[i][0]+p[j][0])/2-W/2])}
 f.sort((u,v)=>u[2]-v[2]);for(const [i,j,,mx] of f){const l=clamp(.5-mx/r*.6),c=[lerp(196,250,l),lerp(184,243,l),lerp(152,222,l)].map(Math.round);P([[p[i][0],cy+h/2+p[i][1]],[p[j][0],cy+h/2+p[j][1]],[p[j][0],cy-h/2+p[j][1]],[p[i][0],cy-h/2+p[i][1]]],`rgb(${c})`)}
 P(p.map(v=>[v[0],cy-h/2+v[1]]),'#fffdf0');
 for(let i=0;i<9;i++){const u=(t*.45+i*.37)%1;sparkle(W/2+Math.cos(i*2.4)*(130+i*16),cy+Math.sin(i*1.9)*110,14*Math.sin(u*PI),i%3?'#fff':C.gold)}
 const w=(l,s,x,y)=>{const o=ss(l.s-.1,l.s+.6,t)*(1-ss(l.e+.3,l.e+.7,t));if(o>0){g.globalAlpha=o;T(s,x,y,46,C.gold,{});g.globalAlpha=1}};
 if(t>L[0].s-.3)at(W/2,64,lerp(.96,1,ss(L[0].s-.3,L[0].s+1,t)),0,()=>{g.globalAlpha=ss(L[0].s-.3,L[0].s+.4,t);T('T  O  F  U',0,0,66,C.cream);g.globalAlpha=1});
 const s2=(l,d,s,x,y,r)=>{const o=ss(l.s+d,l.s+d+.3,t);if(o>0)at(x,y,pop(l.s+d,t,.4),r,()=>{R(-108,-30,216,60,30,C.kale);T(s,0,1,27,C.silk,{max:190})})};
 s2(L[1],0,'NO SMELL',200,170,-.06);s2(L[1],1.3,'NO TASTE',824,170,.06);s2(L[2],.8,'NO OPINIONS',200,290,.05);if(t>L[3].s)s2(L[3],.2,'NO GAINS',824,290,-.05)},
gym(t,L){room(t,'#86A9B5','#7B9FAC');const m=mouthAt(L,t),sit=t>L[3].s-.5;
 if(!sit){const cyc=((t-1.5)%3.2)/3.2,u=cyc<.4?ss(0,.4,cyc):cyc<.55?1:1-ss(.55,.9,cyc),puff=u>.05&&u<.95;
  E(700,404,130,14,'rgba(0,0,0,.2)');guy(700,404,1.42,{t,armsUp:u,worry:.9,shirt:'#C9563F',pants:'#3a4056',ly:-u});barbell(700,404-1.42*lerp(92,222,u),1.42*.95);
  if(puff)for(const q of[-1,1])E(700+q*(70+(t*60)%24),190-(t*40)%20,4,6,'#7cc7e6');
  if(t>L[2].s-.2){at(700,250,pop(L[2].s-.2,t),-.04,()=>{R(-250,-62,500,124,12,C.ink);T('DISTANCE TRAVELLED',0,-32,28,C.cream,{f:'n'});T('0.00 km',0,20,58,C.red)})}
  else if(t>L[0].s+1.4){R(866,96,130,76,10,C.ink);T('ROUND TRIPS',931,114,20,C.cream,{f:'n'});T(''+Math.floor((t-1.5)/3.2+412),931,146,32,C.gold)}
  thyme(225,668,2.75,{t,mouth:m,noLegs:1,look:1,Lb:1,brow:ss(L[1].e-.8,L[1].e,t)*(.9),L:[50,-150-u*14],pointL:1,R:[-24,-100]})
 }else{const k=ss(L[3].s-.5,L[3].s+.1,t);R(60,70,330,250,14,C.coat);R(70,80,310,230,10,C.cream);T('SITTING',225,112,34,C.coat);['FREE','QUIET','LEGAL'].forEach((s,i)=>{if(t>L[3].s+.5+i*.7){tick(110,166+i*50,1.2,C.kale);T(s,140,166+i*50,38,C.ink,{a:'left',f:'n'})}});
  const y=lerp(330,404,k);E(700,408,170,16,'rgba(0,0,0,.2)');chair(700,404,1.9);
  g.save();g.beginPath();g.rect(0,0,W,340);g.clip();thyme(700,y+84,1.95,{t,mouth:m,noLegs:1,look:-.3,brow:.5+.5*Math.sin(t*1.5),R:t>L[4].s?[-38,-140]:[-13,-97],L:[13,-97],point:t>L[4].s,tilt:-.03});g.restore();
  chairFront(700,404,1.9);for(const q of[-1,1]){Ln([[700+q*24,300],[700+q*(26+(q>0?10:0)),340],[700+q*24,396]],26,C.ink);R(700+q*30-24,388,48,18,8,'#502F2D')}
  }},
test(t,L){room(t,'#D9B45B','#D2AB4F');const m=mouthAt(L,t),a=on(L[1],t),b=on(L[2],t),win=on(L[3],t);
 R(300,12,480,38,8,C.coat);T('INDEPENDENT TEST · BY THE MINISTRY · FOR THE MINISTRY',540,32,24,C.cream,{f:'n',max:460});
 const st=(x,h,c,n)=>{R(x-100,404-h,200,h,8,c);R(x-108,398-h,216,16,6,C.cream);T(n,x,432-h+12,28,C.cream)};
 st(490,lerp(96,134,win),C.kale,'KALE');st(830,lerp(96,62,win),C.wine,'STEAK');
 kale(490,404-lerp(96,134,win)-44,1.28*(1+.06*Math.sin(t*10)*win),{t,halo:a});steak(830,404-lerp(96,62,win)-60,1.12,{t,flex:b*(.55+.45*Math.sin(t*7))*(1-win*.8)});
 if(t>L[1].e-1.4)at(618,236,pop(L[1].e-1.4,t),-.1,()=>{E(0,0,47,47,C.gold);T('10',0,-6,38,C.ink);T('OUT OF 10',0,22,16,C.ink,{f:'n'})});
 if(t>L[2].e-1.0)at(950,176,pop(L[2].e-1.0,t),.1,()=>{E(0,0,47,47,C.ink);T('0',0,-6,38,C.red);T('OUT OF 10',0,22,16,C.cream,{f:'n'})});
 if(win>0)for(let i=0;i<46;i++){const u=((t-L[3].s)*.5+i*.137)%1;at(330+(i*97%640),lerp(-20,430,u),1,t*4+i,()=>{g.fillStyle=[C.leaf,C.kale,C.gold,C.cream][i%4];g.fillRect(-6,-4,12,8)})}
 thyme(190,668,2.75,{t,mouth:m,noLegs:1,look:1,Lb:1,brow:b*(1-win),L:win?[46,-186+Math.sin(t*9)*4]:b&&t<L[2].e?[34,-122]:[52,-150],pointL:!win,R:[-22,-100],prop:null,tilt:b*(1-win)*-.07})},
oat(t,L){const up=ss(1.4,3.4,t);g.fillStyle='#BFE3E0';g.fillRect(0,0,W,H);const sy=lerp(330,150,up);for(let i=0;i<16;i++)at(250,sy,1,i*PI/8+t*.15,()=>P([[-12,-84],[12,-84],[0,-126]],C.gold));E(250,sy,72,72,'#FFD66B');E(228,sy-6,6,8,C.ink);E(272,sy-6,6,8,C.ink);Ln([[226,sy+18],[250,sy+38],[274,sy+18]],6,C.ink,1);
 for(let i=0;i<3;i++){const x=(i*420+t*14)%1250-110;for(const q of[[0,0,34],[34,-12,40],[74,0,32]])E(x+q[0],90+i*24+q[1],q[2],q[2]*.7,'#fff')}
 blob([[-100,560],[-60,330],[260,290],[560,360],[800,300],[1120,350],[1120,560]],C.leaf);blob([[-100,560],[-60,400],[300,360],[700,400],[1120,380],[1120,560]],'#5d9a3e');
 for(let i=0;i<13;i++){const x=40+i*82;Ln([[x,428],[x+Math.sin(t*1.5+i)*5,376]],4,'#d9b55a');for(let j=0;j<4;j++)E(x+Math.sin(t*1.5+i)*5+(j%2?5:-5),372+j*8,5,8,'#e9c96e',j%2?.4:-.4)}
 const c3=L[2],go=ss(c3.s+1.35,c3.e+1.3,t),inn=t>c3.s-.5;
 const cx=c3?lerp(lerp(-160,560,ss(c3.s-.6,c3.s+.7,t)),1250,go):0;if(inn&&t<c3.e+1.4){cow(cx,424,1.25,{t,walk:(t<c3.s+.7||go>0),case:t>c3.s+1.2,nod:t<c3.s+1.3?Math.sin(t*4)*.05:.12});if(t>c3.s+.5&&t<c3.s+1.6)at(560,190,pop(c3.s+.5,t),-.05,()=>{R(-120,-34,240,68,34,C.cream);T('THANK YOU',0,1,31,C.kale)})}
 const cs=pop(L[1].s-.4,t,.6),last=t>L[3].s-.6,hx=last?lerp(810,W/2,ss(L[3].s-.6,L[3].s,t)):810;if(cs>0&&!(inn&&!last)||last)carton(hx,430,1.75*cs*(1+Math.sin(t*5)*.012),{t,r:Math.sin(t*2.5)*.04});
 else if(inn&&!last){const o=1-ss(c3.s-.5,c3.s,t);if(o>0)carton(810,430+(1-o)*340,1.75,{t})}
 if(t>L[0].s-.2&&t<L[1].e)at(t<L[1].s-.2?650:545,130,pop(L[0].s-.2,t),-.03,()=>T(t<L[1].s-.2?'GOOD MORNING!':'IT IS MILK.',0,0,58,C.wine,{st:C.cream,sw:14}));
 if(last&&t>L[3].s+1){g.save();T('ASKS NO',235,320,44,C.wine,{st:C.cream,sw:12});T('QUESTIONS',235,370,44,C.wine,{st:C.cream,sw:12});if(t>L[3].s+2.3){T('NEITHER',800,320,44,C.wine,{st:C.cream,sw:12});T('SHOULD YOU',800,370,44,C.wine,{st:C.cream,sw:12})}g.restore()}},
neighbour(t,L){const n=t<L[1].s-.25?0:t<L[2].s-.25?1:t<L[3].s-.25?2:t<L[4].s-.25?3:4,m=mouthAt(L,t);
 g.fillStyle='#5a7fa0';g.fillRect(0,0,W,H);for(let i=0;i<40;i++){E((i*173+Math.sin(t+i)*20)%W,(i*61+t*45*(1+i%3*.3))%430,3.4,3.4,'#eef6ff')}
 // the house next door
 R(560,70,420,340,4,'#C98A5B');P([[530,84],[770,-40],[1010,84]],'#7c3a32');R(600,120,110,100,6,C.cream);R(608,128,94,84,4,'#f5cf73');R(830,120,110,100,6,C.cream);R(838,128,94,84,4,'#8fc3cf');R(720,232,104,178,6,C.coat);E(806,326,6,6,C.gold);g.fillStyle='#e8f0f4';g.fillRect(0,396,W,40);
 const k=[.12,.45,.7,.95,.95][n],step=(a)=>pop(a-.25,t,.5),o={t,k,sleeveless:1,shirt:'#E9E2CC',pants:'#6b6f7d',scarf:n<2,hair:'#a8703a'};
 const px=770,s0=n?step(L[Math.min(n,3)].s):1;
 o.beanie=n==1;o.talk=n==3?Math.abs(Math.sin(t*11)):0;
 E(px,408,120,12,'rgba(0,0,0,.2)');at(px,406,lerp(.92,1,s0),0,()=>guy(0,0,1.42,o));
 if(n==2){for(const q of[-1,1])for(let i=0;i<5;i++)at(px+q*(128+i*13),330+(i%2)*10,1,Math.sin(t*4+i)*.06,()=>{Ln([[0,-26],[0,0]],3,'#eee');R(-17,0,34,46,6,['#6EAD49','#FFBF35','#D8432F','#F6EFD9','#297062'][i])})}
 if(n==3){for(let i=0;i<3;i++)if(t>L[3].s+.35+i*.45)at([905,600,930][i],[90,130,190][i],pop(L[3].s+.35+i*.45,t),[.1,-.12,-.05][i],()=>{R(-62,-30,124,60,26,'#fff');T('BRO!',0,1,38,C.ink)})}
 if(n>0&&n<4){R(300,56,232,170,10,C.coat);R(308,64,216,154,7,C.cream);['SLEEVES','SHOPPING','"BRO"'].forEach((s,i)=>{Ln([[326,96+i*46],[326,96+i*46]],1,C.ink);R(322,84+i*46,26,26,4,'#d9ceb2');T(s,360,98+i*46,32,C.ink,{a:'left',f:'n'});if(n>i&&t>L[i+1].s+.5)Ln([[324,86+i*46],[346,108+i*46]],6,C.red),Ln([[346,86+i*46],[324,108+i*46]],6,C.red)})}
 if(n==4){g.save();const r=.5+.5*Math.sin(t*9);g.fillStyle=`rgba(216,67,47,${.12+.16*r})`;g.fillRect(0,0,W,430);at(420,120,pop(L[4].s+1.1,t),-.05,()=>{R(-140,-54,280,108,14,C.red);T('CALL US.',0,-14,44,C.cream);T('WE ARE ALREADY OUTSIDE',0,30,25,C.cream,{f:'n'})});g.restore()}
 const glass=pr=>{const a=pr.a-.2,q=n=>[pr.h[0]+n*Math.cos(-PI/2),pr.h[1]+n*Math.sin(-PI/2)];Ln([q(-7),q(14)],3.4,C.ink);g.beginPath();g.arc(...q(26),12,0,2*PI);g.fillStyle='rgba(220,245,255,.45)';g.fill();g.lineWidth=2.6;g.strokeStyle=C.gold;g.stroke()};
 thyme(165,668,2.75,{t,mouth:m,noLegs:1,look:1,Lb:1,brow:n%2?1:.25,Rb:1,R:[lerp(-7,-27,ss(L[1].s-.4,L[1].s,t)),lerp(-156,-128,ss(L[1].s-.4,L[1].s,t))],prop:glass,L:n==4?[50,-166]:[40,-124],pointL:1,tilt:n==3?-.06:0})},
egg(t,L){const m=mouthAt(L,t),cr=ss(L[3].s+1.1,L[3].e+.1,t),ask=t>L[1].s,late=t>L[3].s-.4;g.fillStyle='#12211f';g.fillRect(0,0,W,H);for(let i=0;i<7;i++)R(20+i*146,-8,132,400,0,i%2?'#1a2f2c':'#172926');
 const sw=Math.sin(t*1.1)*.05;at(690,-10,1,sw,()=>{Ln([[0,0],[0,70]],5,'#0a1110');P([[-30,92],[30,92],[250,460],[-250,460]],'rgba(255,238,170,.23)');P([[-14,66],[14,66],[44,96],[-44,96]],C.kale);E(0,96,20,9,'#FFE9A0')});
 // clock on the wall: the hands run while the captions say four hours
 E(925,112,44,44,C.gold);E(925,112,38,38,C.cream);const h=late?ss(L[3].s-.4,L[3].s+1.1,t)*4:0;Ln([[925,112],[925+18*Math.sin(h*PI/6+1),112-18*Math.cos(h*PI/6+1)]],6,C.ink);Ln([[925,112],[925+28*Math.sin(h*2*PI),112-28*Math.cos(h*2*PI)]],4,C.wine);
 R(440,330,500,24,6,'#8a5a3a');R(440,350,500,90,0,'#6b432a');egg(690,332,2.0+.0*m,{t,worry:ask?ss(L[1].s,L[1].s+1,t)*(cr>=1?.6:1):.25,look:ask?-1:0,crack:cr});
 R(800,286,70,44,4,C.cream);T('EGG',835,302,18,C.ink);T('NO. 1',835,320,15,C.wine,{f:'n'});
 if(t>L[2].s-.7&&t<L[2].s+1.2)at(800,190,pop(L[2].s-.7,t),.05,()=>{R(-52,-32,104,62,28,'#fff');T('. . .',0,-6,34,C.ink)});
 if(t>L[4].s)at(690,80,pop(L[4].s,t),-.05,()=>T('CRACKED!',0,0,54,C.gold,{st:C.ink,sw:14}));
 const near=ss(L[1].s-.3,L[1].s+.4,t)*(1-ss(L[1].e+.2,L[1].e+.7,t));thyme(230+near*70,668,2.75+near*.2,{t,mouth:m,noLegs:1,look:1,Lb:1,brow:ask?1:.2,lean:near*.07,L:t>L[4].s?[40,-186]:[50,-146+Math.sin(t*3)*3],pointL:1,R:[-22,-104]})},
lentil(t,L){g.fillStyle='#E8B86B';g.fillRect(0,0,W,H);for(let i=0;i<16;i++)R(i*68,0,34,H,0,'#E3AF5D');R(0,300,W,140,0,'#8a5a3a');
 const bd=t>L[3].s-.3,last=t>L[4].s-.2,n=t<L[2].s-.2?0:t<L[3].s-.2?1:2,day=['TONIGHT','TOMORROW','BIRTHDAY'][n],fl=n?pop(L[n+1].s-.25,t,.5):pop(1.5,t,.5);
 // the family, eyes on the loaf
 const sm=last?-.9:0;guy(200,470,1.55,{t,shirt:C.kale,worry:last?0:n*.35,look:1,ly:.6,beanie:bd,talk:0});guy(824,470,1.55,{t:t+1.2,shirt:'#9a78b8',hair:'#3a2a22',worry:last?0:n*.4,look:-1,ly:.6,beanie:bd});
 R(60,352,904,26,8,C.cream);for(let i=0;i<15;i++)E(92+i*60,378,30,13,i%2?C.wine:C.cream);R(60,390,904,50,0,'#6b432a');
 loaf(W/2,350,1.45*(1+(last?.05*Math.sin(t*5):0)),{t,eyes:ss(L[4].s+.7,L[4].s+1,t),look:Math.sin(t*1.8)});if(bd){for(const q of[-50,0,50]){R(W/2+q-4,206,8,38,3,q?C.red:C.kale);E(W/2+q,198+Math.sin(t*12+q)*1.5,6,10,'#FFBF35')}}
 if(!last)at(W/2,102,[1,Math.max(.05,fl)],0,()=>{R(-150,-62,300,124,12,C.cream);R(-150,-62,300,38,12,C.wine);T(day,0,-43,27,C.cream);T('LENTIL LOAF',0,18,34,C.coat,{max:270})});
 if(t>L[1].s&&t<L[2].s-.3)['SOFT','BROWN','RELIABLE'].forEach((s,i)=>{const a=L[1].s+i*(L[1].e-L[1].s)/3;if(t>a)at([190,190,834][i],[66,134,108][i],pop(a,t),[-.06,.05,-.04][i],()=>{R(-98,-28,196,56,28,C.kale);T(s,0,1,28,C.silk,{max:170})})});
 if(last)at(W/2,90,pop(L[4].s,t),-.03,()=>T('SMILE!',0,0,70,C.wine,{st:C.cream,sw:16}))},
mirror(t,L){room(t,'#B58FA8','#AD869F');const m=mouthAt(L,t),fx=ss(L[1].s+1.5,L[1].s+2.1,t),named=t>L[2].s,kl=t>L[3].s-.4,k=lerp(.1,.62,fx),cov=ss(L[4].s+.2,L[4].s+1.1,t);
 const mx=lerp(845,845,0);R(740,52,216,362,108,C.gold);R(752,64,192,350,96,'#CDE8EA');g.save();g.beginPath();g.roundRect(752,64,192,350,96);g.clip();
 if(!kl)guy(848,436,1.12,{t,k:k,flexUp:fx,sleeveless:1,shirt:'#E9E2CC',look:-.6,ly:fx?-.3:0});Ln([[770,190],[860,80]],10,'rgba(255,255,255,.55)');Ln([[790,220],[890,96]],5,'rgba(255,255,255,.55)');g.restore();
 if(!kl){E(566,408,96,12,'rgba(0,0,0,.2)');guy(566,404,1.36,{t,k,flexUp:fx,sleeveless:1,shirt:'#E9E2CC',look:1,nod:fx*Math.sin(t*3)*.05});
  if(fx>=1&&!named)for(let i=0;i<4;i++)sparkle(566+[-150,150,-120,126][i],[180,176,260,250][i],14*Math.abs(Math.sin(t*4+i)),C.gold);
  if(named)[['TODD',418,.05],['BIG TODD',690,.55]].forEach(([s,x,dl],i)=>{const a=L[2].s+.9+dl;if(t>a)at(x,132,pop(a,t),i?.05:-.05,()=>{R(-72,-24,144,48,8,C.cream);R(-72,-24,144,14,6,C.wine);T(s,0,9,24,C.ink,{max:128});P([[-10,24],[10,24],[0,40]],C.cream)})})}
 else{const a=ss(L[3].s-.4,L[3].s+.1,t);E(566,408,120,12,'rgba(0,0,0,.2)');kale(566,lerp(620,352,a),1.7,{t,halo:1});if(t>L[3].s+1.6&&!cov)at(566,86,pop(L[3].s+1.6,t),-.03,()=>T('I AM KALE.',0,0,40,C.kale,{st:C.cream,sw:12}))}
 if(cov>0){const y=lerp(-380,40,cov);blob([[728,y],[848,y-22],[968,y],[978,y+372],[930,y+392],[880,y+374],[830,y+394],[780,y+374],[720,y+390]],C.kale);for(const x of[782,842,902])Ln([[x,y+26],[x+6,y+340]],6,'#2a6a3e');broccoli(848,y+170,1.1)}
 thyme(195,668,2.75,{t,mouth:m,noLegs:1,look:1,Lb:1,brow:fx&&!kl?1:.2,tilt:fx&&!kl?-.06:0,L:t>L[4].s?[50,-172]:[52,-148],pointL:1,R:[-22,-104]})},
chickpea(t,L){const g2=g.createLinearGradient(0,0,0,430);g2.addColorStop(0,'#5CB7C9');g2.addColorStop(1,'#F6E3A8');g.fillStyle=g2;g.fillRect(0,0,W,H);
 for(let i=0;i<14;i++){const h=70+(i*67%130);R(i*78-20,430-h,70,h+20,0,i%2?'#3f8f96':'#4b9fa4');for(let a=0;a<2;a++)for(let b=0;b<Math.floor(h/34);b++)R(i*78-8+a*28,430-h+12+b*32,14,16,2,(i+a+b)%3?'#FFE9A0':'#2f7a82')}
 const c=L[1],mid=c.s+(c.e-c.s)*.5,fly=t>c.s-.1&&t<mid,lift=t>=mid&&t<L[2].s-.3,fib=t>=L[2].s-.3&&t<L[3].s-.3,end=t>=L[3].s-.3;
 let x=W/2,y=404,r=0,arms=.9,s=1.9;const inn=ss(1.5,2.3,t);if(t<c.s-.1){y=lerp(-80,404,inn);y-=Math.abs(Math.sin(t*5))*16*(inn>=1?1:0)}
 if(fly){const u=clamp((t-c.s)/(mid-c.s-.15));x=360+u*170;y=404-Math.sin(PI*clamp(u*1.5))*90;r=u>.66?ss(.66,.8,u)*1.45:u*.3;arms=1;y-=ss(.66,.8,u)*82}
 if(lift){x=430;arms=.0;s=1.75}
 if(fib){r=Math.sin(t*4)*.13;x=W/2+Math.sin(t*4)*20}
 if(end){x=330;s=1.7;y=404-Math.abs(Math.sin(t*5))*14}
 if(t<c.s-.1){for(let i=0;i<18;i++){const u=i/18*2*PI+t*.3;P([[W/2+120*Math.cos(u),270+120*Math.sin(u)],[W/2+520*Math.cos(u-.07),270+520*Math.sin(u-.07)],[W/2+520*Math.cos(u+.07),270+520*Math.sin(u+.07)]],'rgba(255,255,255,.35)')}at(W/2,104,pop(L[0].s+.5,t),-.03,()=>T('CAPTAIN CHICKPEA!',0,0,60,C.wine,{st:C.cream,sw:16,max:760}))}
 if(fly){Ln([[60,300],[60,404]],6,C.ink);at(130,320,1,0,()=>{R(-92,-34,184,56,8,C.ink);T('FLIGHT: 1.2 m',0,-5,30,C.gold,{f:'n'})});}
 if(lift){const q=Math.sin(t*30)*2;dumbbell(620+q,372,1.3);Ln([[520,352],[566,366]],8,'#b98a4e');at(700,170,pop(mid,t),.05,()=>{R(-120,-34,240,64,10,C.ink);T('LIFTED: 0 kg',0,-1,34,C.red,{f:'n'})})}
 E(x,410,70*s/1.9,9,'rgba(0,0,0,.2)');chickpea(x,y,s,{t,r,arms,look:lift?1:end?1:0});
 if(fib){[['ROUND',190,150,.4],['FIBRE!',838,150,1.9]].forEach(([w,a,b,dl])=>{if(t>L[2].s+dl)at(a,b,pop(L[2].s+dl,t),a<500?-.07:.07,()=>{E(0,0,104,60,C.gold);T(w,0,2,40,C.wine,{max:180})})})}
 if(end){const u=ss(L[3].s,L[3].s+1.5,t);E(740,410,90,10,'rgba(0,0,0,.2)');guy(740,404,1.36,{t,k:lerp(.8,0,u),worry:u,sleeveless:1,shirt:'#E9E2CC',look:-1,ly:u*.5});if(u>=1)at(850,110,pop(L[3].s+1.5,t),.05,()=>{R(-92,-34,184,64,10,C.ink);T('EXPIRED',0,-1,32,C.red)});if(t>L[3].s+1.9)at(330,130,pop(L[3].s+1.9,t),-.05,()=>T('FOR EVER!',0,0,48,C.kale,{st:C.cream,sw:14}))}},
dumbbell(t,L){room(t,'#8FA7B8','#869EAF');const m=mouthAt(L,t),n=t<L[1].s-.3?0:t<L[2].s-.3?1:t<L[3].s-.3?2:t<L[4].s-.3?3:4,a=n?pop(L[n].s-.3,t,.5):1;
 if(n==0){R(500,60,440,70,12,C.coat);T('JOB CENTRE',720,96,44,C.gold);for(let i=0;i<3;i++){const x=580+i*140;R(x-52,300,104,104,6,'#8a5a3a');dumbbell(x,274+Math.abs(Math.sin(t*4+i))*-8,.95);at(x,330,1,0,()=>T('0'+(i+1),0,18,34,C.cream))}}
 if(n==1)at(720,404,a,0,()=>{R(-104,-330,208,330,6,C.cream);R(-90,-316,180,316,3,'#20343a');P([[-90,-316],[-20,-292],[-20,12],[-90,0]],C.wine);E(-34,-146,6,8,C.gold);dumbbell(34,-28,1.05);T('GOOD DUMBBELL',0,-352+4,0,C.ink);at(196,-210,1,.05,()=>{E(0,0,60,60,C.gold);T('DOOR',0,-12,26,C.ink);T('MANAGER',0,16,24,C.ink,{f:'n'})})});
 if(n==2)at(720,404,a,0,()=>{R(-200,-110,400,18,6,'#8a5a3a');R(-180,-94,20,94,3,'#6b432a');R(160,-94,20,94,3,'#6b432a');for(let i=0;i<9;i++)R(-86+(i%2)*6,-122-i*10,172,9,2,i%2?C.cream:'#e3d9b9');at(0,-236,1,0,()=>{dumbbell(0,0,1.25)});T('EAT LEAVES',4,-160,0,C.kale);for(let i=0;i<4;i++){const u=(t*.35+i/4)%1;at(-230+i*150,-300+u*60,1,Math.sin(t*3+i)*.5,()=>{R(-22,-15,44,30,2,C.cream);R(-14,-7,28,4,1,C.kale);R(-14,1,20,4,1,C.kale)})}});
 if(n==3)at(720,404,a,0,()=>{R(-180,-330,360,330,8,'#2b3440');R(-164,-314,328,298,4,'#46525f');R(-120,-70,240,14,4,'#8a5a3a');const q=Math.sin(t*13)*3;at(q,-120,1.5,Math.sin(t*13)*.04,()=>{dumbbell(0,0,1);for(const s of[-1,1]){E(s*10,-6,7,7,'#fff');E(s*10,-5,3,3,C.ink);Ln([[s*18,-18],[s*4,-12]],4,C.red)}});for(let i=0;i<7;i++)R(-150+i*46,-330,12,330,4,'#aab4bf');R(-178,-376,180,40,6,C.wine);T('NO REMORSE',-88,-355,24,C.cream,{max:166})});
 if(n==4){const u=ss(L[4].s+.2,L[4].s+1.2,t),f=ss(L[4].s+1.6,L[4].e+.6,t);R(812,284,130,124,8,C.kale);R(800,270,154,20,6,C.lapel);T('WEIGHTS',877,344,26,C.cream,{max:112});dumbbell(lerp(600,877,u),lerp(210,250,u)-Math.sin(u*PI)*110+ss(.9,1,u)*60*(u>=1?1:0),u>=1?0.001:1.1,u*5);E(600,408,80*(1-f*.4),10,'rgba(0,0,0,.2)');guy(600,404-f*150-Math.sin(t*3)*6*f,1.36,{t,armsUp:lerp(.5,.75,f),worry:1-f,shirt:'#D98A3D'})}
 thyme(195,668,2.75,{t,mouth:m,noLegs:1,look:1,Lb:1,brow:n==3?1:.25,tilt:n==3?-.05:0,L:n==4?[46,-184+Math.sin(t*8)*3]:[52,-150+Math.sin(t*2)*3],pointL:n<4,R:[-22,-104]})},
weather(t,L){g.fillStyle='#173F4A';g.fillRect(0,0,W,H);for(let i=0;i<14;i++)R(0,i*32,W,1.5,0,'rgba(255,255,255,.06)');const m=mouthAt(L,t),n=t<L[1].s-.2?0:t<L[2].s-.2?1:t<L[3].s-.2?2:3;
 // the town as the Ministry draws it
 const land=n==2?'#6f9a58':C.leaf;blob([[400,120],[520,56],[690,84],[850,60],[968,150],[940,280],[980,370],[820,412],[640,392],[470,410],[392,300],[430,210]],'#0f2f38');blob([[396,112],[520,46],[690,76],[850,50],[964,142],[934,272],[972,360],[820,402],[640,382],[470,400],[386,290],[424,202]],land);
 Ln([[690,82],[668,230],[700,384]],7,'#cfe3a6',1);Ln([[424,250],[680,230],[940,262]],7,'#cfe3a6',1);
 for(const [s,x,y] of[['MAPLE HEIGHTS',560,128],['THE BURROWS',690,330],['CROWN PARK',858,180]]){T(s,x,y,21,C.cream,{st:'#2a5a34',sw:6})}
 const tag=(s,x,y,a,c)=>{if(t>a)at(x,y,pop(a,t),0,()=>{R(-46,-24,92,48,10,c||C.kale);T(s,0,1,28,C.cream,{max:80})})};
 if(n==0){['GREEN','GREEN','GREENER'].forEach((s,i)=>tag(s,[560,858,690][i],[172,224,284][i],L[0].s+1.9+i*.25))}
 if(n==1)for(let i=0;i<12;i++){const u=(t*.55+i*.29)%1,x=440+(i*83%480),y=lerp(-20,230,u);g.globalAlpha=1-ss(.85,1,u);at(x,y,.8,Math.sin(t*2+i)*.6,()=>{for(const q of[-.7,0,.7])leaf(0,14,.9,q,i%2?C.kale:'#a5d67d')});g.globalAlpha=1}
 if(n==2){const u=ss(L[2].s-.2,L[2].s+1,t),x=lerp(1160,690,u);at(x,236,1+Math.sin(t*2)*.03,0,()=>{for(const q of[[-86,8,48],[-34,-22,62],[36,-18,58],[88,10,46],[0,16,60]])E(q[0],q[1],q[2],q[2]*.72,'#F4EAD2');for(const q of[-1,1]){E(q*22,-4,8,9,C.ink);Ln([[q*36,-24],[q*12,-16]],6,C.ink)}Ln([[-20,22],[0,14],[20,22]],6,C.ink,1);for(let i=0;i<12;i++){const v=(t*.8+i*.31)%1;E(-90+i*16,40+v*70,3.4,3.4,'#fffaf0')}});if(t>L[2].s+2.2&&t%.7<.45)at(690,96,1,0,()=>{R(-150,-30,300,60,10,C.red);T('DO NOT BULK',0,1,34,C.cream)})}
 if(n==3){const wind=t>L[3].s+1.5;for(let i=0;i<3;i++){const x=[560,858,690][i],y=[186,236,284][i],p=pop(L[3].s+.4+i*.2,t);at(x+(wind?Math.sin(t*22+i)*3:0),y,p*1.45,.4,()=>{E(0,0,30,19,'#9A4A32');E(-6,-5,12,5,'#c97a5c');E(4,7,12,6,land)})}
  if(wind)for(let i=0;i<7;i++){const u=(t*.9+i*.37)%1,x=lerp(330,1000,u),y=90+i*46;g.globalAlpha=Math.sin(u*PI);Ln([[x-90,y],[x,y]],6,'#eaffd0');g.beginPath();g.arc(x,y-14,14,PI/2,-PI*.9,true);g.lineWidth=6;g.strokeStyle='#eaffd0';g.stroke();g.globalAlpha=1}}
 const wn=n==3&&t>L[3].s+1.5;thyme(185,668,2.75,{t,mouth:m,noLegs:1,look:n==0?0:1,Lb:1,brow:n==2?1:wn?.9:.2,lean:wn?-.05+Math.sin(t*9)*.012:0,L:[[34,-118],[52,-176],[54,-146],[52,-150]][n],pointL:n>0,R:[-22,-104]})},
porridge(t,L){const m=mouthAt(L,t),n=t<L[1].s-.35?0:t<L[2].s-.35?1:t<L[5].s-.5?2:3;
 // a kitchen
 g.fillStyle='#D8C7A0';g.fillRect(0,0,W,H);for(let i=0;i<17;i++)for(let j=0;j<7;j++)R(i*64-6,j*58-10,60,54,3,(i+j)%2?'#E2D3AF':'#DDCDA6');R(0,384,W,60,0,'#8a5a3a');
 const freak=(x,o)=>guy(x,404,1.18,{t:t+x*.01,k:.62,sleeveless:1,shirt:x<600?C.red:'#4a5fa0',pants:'#3a4056',hair:x<600?'#3a2a22':'#c98a3a',...o,over:null});
 if(n==0){const a=pop(L[0].s+1.0,t,.5),b=pop(L[0].s+2.6,t,.5);R(400,320,230,84,6,'#8a5a3a');R(730,320,230,84,6,'#8a5a3a');R(390,308,250,18,5,'#a87048');R(720,308,250,18,5,'#a87048');
  if(a)at(515,308,a,0,()=>duvet(0,0,1.2,{t}));if(b)at(845,308,b,0,()=>bowl(0,0,1.5,{t}));if(a)at(515,366,a,0,()=>T('DUVET',0,0,34,C.cream));if(b)at(845,366,b,0,()=>T('PORRIDGE',0,0,34,C.cream))}
 if(n==1){const c=L[1],bl=ss(c.s+1.2,c.e+.2,t);oven(916,404,.95,{t});E(450,408,80,10,'rgba(0,0,0,.2)');E(706,408,80,10,'rgba(0,0,0,.2)');
  freak(450,{flexUp:.25+.1*Math.sin(t*9),look:1,talk:.5+.5*Math.sin(t*11)});freak(706,{flexUp:.8,look:-1});
  duvet(578,404,1.05,{t,bulge:bl});
  // the bowl goes over, and the porridge flies
  const tip=ss(c.s+.3,c.s+1,t);bowl(706-46,162+Math.sin(t*8)*3,.95,{t,r:-tip*2.0,empty:tip>.6});
  if(tip>.5)for(let i=0;i<14;i++){const u=((t-c.s)*1.15+i*.137)%1;if(t<c.e+.25)E(lerp(620,566+(i*31%60),u),lerp(180,336,u*u)+0,12-(i%3)*2.5,15-(i%3)*2,i%2?'#E6CF9B':'#F1E0B8')}}
 if(n==2){const c=L[2],thr=ss(c.s+.7,c.s+1.45,t),inn=t>c.s+1.5,shut=t>c.s+1.9,heat=ss(c.s+1.9,L[3].e,t),foam=ss(L[4].e+.05,L[4].e+.85,t),gains=t>L[3].s+1.35&&t<L[4].s-.1,boom=t>L[4].s;
  if(heat>.3)for(let i=0;i<9;i++){const u=(t*.42+i*.113)%1;g.globalAlpha=(1-u)*.55*heat;E(860+Math.sin(i*2+t)*46+u*30,200-u*230,20+u*44,18+u*36,'#4a4446');g.globalAlpha=1}
  if(boom)for(let i=0;i<6;i++)flame(794+i*36,212+(i%2)*6,(.85+(i%3)*.25)*(1-foam),t,i+3);
  oven(884,404,1.02,{t,heat:heat*(1-foam),open:!shut,inside:inn});if(boom)for(const q of[-1,1])flame(884+q*92,404,.95*(1-foam),t,q+7);
  E(446,408,80,10,'rgba(0,0,0,.2)');E(664,408,80,10,'rgba(0,0,0,.2)');
  const up=t<c.s+.7?.35:1;freak(446,{flexUp:gains||!boom?up:.4,look:1,worry:boom?1:0,talk:gains?Math.abs(Math.sin(t*10)):0});freak(664,{flexUp:gains||!boom?up:.4,look:1,worry:boom?1:0,talk:gains?Math.abs(Math.sin(t*10+1)):0});
  if(!inn){const x=lerp(560,884,thr),y=lerp(300,350,thr)-Math.sin(thr*PI)*170;duvet(x,y,lerp(1,.82,thr),{t,bulge:1,r:thr*5.2*(thr<1?1:0)})}
  if(gains)[[446,82,-.07,1.35],[690,72,.06,1.6]].forEach(([x,y,q,dl])=>at(x,y,pop(L[3].s+dl,t),q,()=>{R(-84,-32,168,64,28,'#fff');T('GAINS!',0,1,38,C.ink)}));
  if(boom&&!foam&&t%.5<.32)at(560,96,1,-.03,()=>{R(-168,-40,336,80,12,C.red);T('FIRE HAZARD!',0,1,44,C.cream,{max:310})});
  if(foam>0){for(let i=0;i<26;i++){const u=clamp((t-L[4].e-.05)*1.5-i*.02);E(lerp(215,780+(i*53%215),u),lerp(370,165+(i*71%245),u)-Math.sin(u*PI)*70,(8+(24+(i%4)*10)*u)*(u>0?1:0),(8+(20+(i%4)*9)*u)*(u>0?1:0),i%3?'#fff':'#e6f1f5')}}}
 if(n==3){const a=pop(L[5].s-.3,t,.5);for(let i=0;i<14;i++){const u=i/14*2*PI+t*.25;P([[690,280],[690+640*Math.cos(u-.09),280+640*Math.sin(u-.09)],[690+640*Math.cos(u+.09),280+640*Math.sin(u+.09)]],'rgba(255,255,255,.3)')}
  R(500,340,380,18,5,'#a87048');R(520,356,340,80,0,'#8a5a3a');at(690,340,a,0,()=>bowl(0,0,2.5,{t}));Ln([[646,112+Math.sin(t*3)*3],[690,124+Math.sin(t*3)*3],[734,112+Math.sin(t*3)*3]],7,C.gold,1);if(t>L[5].s+.9){tick(880,190,3.2,C.kale)}}
 const ex=n==2&&t>L[4].s,nz=ex?pr=>{at(pr.h[0]+3,pr.h[1]+9,1,0,()=>{R(-6,-4,13,34,5,C.red);R(-3,-10,7,7,2,C.ink);Ln([[3,-8],[16,-10],[22,-4]],3,C.ink,1);R(-4,6,9,9,1,C.cream)})}:null;
 thyme(180,668,2.75,{t,mouth:m,noLegs:1,look:1,Lb:1,brow:n==0?.2:n==3?.1:1,tilt:n==2&&!ex?-.06:0,lean:ex?.03:0,L:n==3?[52,-160]:[52,-148+Math.sin(t*2)*3],pointL:1,R:ex?[-3,-112]:[-22,-104],prop:nz})}
};
const ENDS={gary:['ONE SCOOP TOO MANY','IS ONE SCOOP TOO FAR!','NO GARYS WERE HELPED IN THE MAKING OF THIS FILM'],tofu:['TOFU.','IT AGREES.','APPROVED BY THE MINISTRY. SO IS NOT LIKING IT.*  (*IT IS NOT)'],
 gym:['STAY WEAK.','STAY SEATED.','A MESSAGE FROM THE MINISTRY OF NUTRITION'],test:['KALE WINS!','AGAIN!','9 OF 10 DOCTORS AGREE. THE TENTH IS ON A LONG HOLIDAY.'],
 oat:['OAT MILK.','IT IS MILK.','THE COW COULD NOT BE REACHED FOR COMMENT'],egg:['DO NOT TALK','TO EGGS.','THE EGG HAS BEEN SCRAMBLED TO A SECRET LOCATION'],lentil:['LENTIL LOAF.','AGAIN.','SECOND HELPINGS ARE NOT OPTIONAL'],mirror:['LOOK AWAY','FROM YOURSELF!','TODD AND BIG TODD ARE HELPING US WITH OUR ENQUIRIES'],
 chickpea:['CAPTAIN CHICKPEA!','HE DOES HIS BEST.','CAPES SOLD SEPARATELY. CHICKPEAS ISSUED WEEKLY.'],dumbbell:['WEIGHTS ARE','A BURDEN!','COLLECTION POINTS ARE OPEN. SO IS THE DOOR.'],porridge:['PORRIDGE BELONGS','IN A BOWL!','DUVETS ARE FOR SLEEPING. OVENS ARE FOR LENTIL LOAF.'],weather:['OUTLOOK:','OBEDIENT.','THE WIND IS NATURAL. DO NOT REPORT THE WIND.'],
 neighbour:['SEE A BICEP?','SAY SOMETHING!','SNITCH BOXES ARE OPEN DAY AND NIGHT']};
ENDS.tofu[2]='DISLIKING TOFU IS LEGAL UNTIL FURTHER NOTICE';
let VIG;
function frame(ctx,id,t,c){g=ctx;g.setTransform(1,0,0,1,0,0);g.globalAlpha=1;const I=1.5;
 if(t<I)ident(t);else if(t<c.end){S[id](t,c.lines);caption(c.lines,t);bug(t)}else{endcard(...ENDS[id].slice(0,2),t-c.end,ENDS[id][2]);bug(t)}
 // green leaf-coloured wipe between the parts
 for(const w of[I,c.end]){const u=(t-w+.22)/.44;if(u>0&&u<1){const x=lerp(-1500,1100,u);P([[x,0],[x+1300,0],[x+1200,H],[x-100,H]],C.leaf);P([[x+60,0],[x+1240,0],[x+1140,H],[x-40,H]],C.kale)}}
 if(!VIG){VIG=document.createElement('canvas');VIG.width=W;VIG.height=H;const v=VIG.getContext('2d'),r=v.createRadialGradient(W/2,H/2,300,W/2,H/2,640);r.addColorStop(0,'rgba(0,20,15,0)');r.addColorStop(1,'rgba(0,20,15,.34)');v.fillStyle=r;v.fillRect(0,0,W,H);v.fillStyle='rgba(0,0,0,.045)';for(let y=0;y<H;y+=4)v.fillRect(0,y,W,2)}
 g.drawImage(VIG,0,0);
 const f=t<.18?t/.18:t>c.dur-.25?(c.dur-t)/.25:1;if(f<1){g.fillStyle=`rgba(0,0,0,${1-clamp(f)})`;g.fillRect(0,0,W,H)}}
