// node render.js sheet <out.jpg> id:t ...   |   node render.js clip <id> <outdir>
const {chromium}=require('playwright'),fs=require('fs');const [mode,a,...rest]=process.argv.slice(2);
(async()=>{const b=await chromium.launch(),p=await b.newPage();p.on('pageerror',e=>console.log('ERR',e.message));p.on('console',m=>console.log(m.text()));
const f=n=>fs.readFileSync(__dirname+'/'+n).toString('base64');
await p.setContent(`<style>@font-face{font-family:Bowlby;src:url(data:font/woff2;base64,${f('bowlby-one-latin-400-normal.woff2')})}@font-face{font-family:Barlow;font-weight:700;src:url(data:font/woff2;base64,${f('barlow-condensed-latin-700-normal.woff2')})}</style><canvas id=c width=1024 height=512></canvas>`);
await p.addScriptTag({path:__dirname+'/draw.js'});
await p.evaluate(async tl=>{await document.fonts.load('40px Bowlby');await document.fonts.load('700 40px Barlow');window.TL=tl;window.cx=c.getContext('2d',{willReadFrequently:true})},JSON.parse(fs.readFileSync(__dirname+'/timeline.json')));
if(mode=='sheet'){const u=await p.evaluate(s=>{const n=s.length,cols=3,rw=Math.ceil(n/cols),o=document.createElement('canvas');o.width=cols*640;o.height=rw*324;const q=o.getContext('2d');s.forEach((e,i)=>{const [id,t]=e.split(':');frame(cx,id,+t,TL[id]);q.drawImage(c,(i%cols)*640,Math.floor(i/cols)*324,636,318)});return o.toDataURL('image/jpeg',.85)},rest);fs.writeFileSync(a,Buffer.from(u.split(',')[1],'base64'))}
else{const n=await p.evaluate(i=>Math.round(TL[i].dur*24),a);fs.mkdirSync(rest[0],{recursive:true});for(let i=0;i<n;i+=24){const r=await p.evaluate(([id,i,n])=>{const o=[];for(let k=i;k<Math.min(n,i+24);k++){frame(cx,id,k/24,TL[id]);o.push(c.toDataURL('image/jpeg',.95).split(',')[1])}return o},[a,i,n]);r.forEach((d,k)=>fs.writeFileSync(`${rest[0]}/${String(i+k).padStart(5,'0')}.jpg`,Buffer.from(d,'base64')))}}
await b.close()})();
