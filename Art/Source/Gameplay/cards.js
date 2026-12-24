// node cards.js <folder with caps.json>: a transparent picture per caption, and the title and end cards.
const {chromium}=require('playwright'),fs=require('fs'),d=process.argv[2],P=__dirname+'/../Propaganda/';
const font=(n,f)=>`@font-face{font-family:${n};src:url(data:font/woff2;base64,${fs.readFileSync(P+f).toString('base64')})}`;
(async()=>{const b=await chromium.launch(),p=await b.newPage({viewport:{width:1920,height:1080}});
await p.setContent(`<style>${font('Bowl','bowlby-one-latin-400-normal.woff2')}${font('Barlow','barlow-condensed-latin-700-normal.woff2')}
body{margin:0;width:1920px;height:1080px;overflow:hidden;background:transparent}#r{width:1920px;height:1080px;position:relative}
.cap{position:absolute;left:50%;bottom:150px;transform:translateX(-50%);white-space:nowrap;font:700 68px Barlow;padding:10px 38px 14px;border-radius:21px;background:rgba(12,18,28,.86)}
.card{height:100%;background:radial-gradient(circle at 50% 45%,#2c6a4d,#123328 75%);display:flex;flex-direction:column;align-items:center;justify-content:center;color:#FFE2A0;text-align:center}
.card h1{font:400 190px/1 Bowl;margin:0;text-shadow:0 12px 0 #0b1f18}.card h1 span{color:#fff}.card p{font:700 72px Barlow;margin:56px 0 0;color:#D6F0C0}</style><div id=r></div>`);
await p.evaluate(()=>Promise.all([document.fonts.load('100px Bowl'),document.fonts.load('700 60px Barlow')]));
const C={ron:'#FFE2A0',law:'#A9D4FF',town:'#fff'};let i=0;
for(const c of JSON.parse(fs.readFileSync(d+'/caps.json'))){await p.evaluate(([t,k])=>{r.innerHTML='<div class=cap></div>';r.firstChild.textContent=t;r.firstChild.style.color=k},[c.cap,C[c.who]]);await p.screenshot({path:`${d}/cap${i++}.png`,omitBackground:true})}
for(const [n,h] of [['title','<h1><span>PROTEIN</span><br>UNDERGROUND</h1>'],['end','<h1><span>PROTEIN</span><br>UNDERGROUND</h1><p>Co-op for 1 to 4 players</p>']]){await p.evaluate(h=>{r.innerHTML='<div class=card>'+h+'</div>'},h);await p.screenshot({path:`${d}/${n}.png`})}
await b.close()})();
