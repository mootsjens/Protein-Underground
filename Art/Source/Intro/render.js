// node render.js sheet <out.jpg> <second> ...   |   node render.js clip <first frame> <last frame> <out.mjpeg>
const {chromium}=require('playwright'),fs=require('fs'),P=__dirname+'/../Propaganda/';const [mode,a,...rest]=process.argv.slice(2);
(async()=>{const b=await chromium.launch(),p=await b.newPage();p.on('pageerror',e=>console.log('ERR',e.message));p.on('console',m=>console.log(m.text()));
const f=n=>fs.readFileSync(P+n).toString('base64'),S=+process.env.SCALE||1;
await p.setContent(`<style>@font-face{font-family:Bowlby;src:url(data:font/woff2;base64,${f('bowlby-one-latin-400-normal.woff2')})}@font-face{font-family:Barlow;font-weight:700;src:url(data:font/woff2;base64,${f('barlow-condensed-latin-700-normal.woff2')})}</style><canvas id=c width=${1280*S} height=${720*S}></canvas>`);
await p.addScriptTag({content:`const SCALE=${S},ROUGH=${process.env.ROUGH!=='0'};\n`+fs.readFileSync(P+'draw.js','utf8').replace('W=1024,H=512','W=1280,H=720')+'\n'+fs.readFileSync(__dirname+'/scenes.js','utf8')});
await p.evaluate(async tl=>{await document.fonts.load('40px Bowlby');await document.fonts.load('700 40px Barlow');window.TL=tl;window.cx=c.getContext('2d',{willReadFrequently:true})},JSON.parse(fs.readFileSync(__dirname+'/timeline.json')));
if(mode=='sheet'){const u=await p.evaluate(s=>{const o=document.createElement('canvas'),cols=3;o.width=cols*640;o.height=Math.ceil(s.length/cols)*364;const q=o.getContext('2d');s.forEach((t,i)=>{try{introFrame(cx,+t)}catch(e){console.log('ERR',t,e.message)}q.drawImage(c,(i%cols)*640,Math.floor(i/cols)*364,636,358)});return o.toDataURL('image/jpeg',.85)},rest);fs.writeFileSync(a,Buffer.from(u.split(',')[1],'base64'))}
else{const n=+rest[0],o=fs.openSync(rest[1],'w');for(let i=+a;i<n;i+=12){const r=await p.evaluate(([i,n])=>{const o=[];for(let k=i;k<Math.min(n,i+12);k++){introFrame(cx,k/24);o.push(c.toDataURL('image/jpeg',.93).split(',')[1])}return o},[i,n]);r.forEach(d=>fs.writeSync(o,Buffer.from(d,'base64')))}}
await b.close()})();
