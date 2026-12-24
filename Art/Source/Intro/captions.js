// node captions.js <outdir>: one transparent 1920x1080 PNG per spoken line, and overlay.txt, the ffmpeg filter that shows each at its time.
const {chromium}=require('playwright'),fs=require('fs'),d=process.argv[2];fs.mkdirSync(d,{recursive:true});
(async()=>{const b=await chromium.launch(),p=await b.newPage(),font=fs.readFileSync(__dirname+'/../Propaganda/barlow-condensed-latin-700-normal.woff2').toString('base64');
await p.setContent(`<style>@font-face{font-family:Barlow;font-weight:700;src:url(data:font/woff2;base64,${font})}</style><canvas id=c width=1920 height=1080></canvas>`);await p.evaluate(()=>document.fonts.load('700 66px Barlow'));
let i=0,f='',last='v';for(const s of JSON.parse(fs.readFileSync(__dirname+'/timeline.json')))for(const l of s.lines){
 const u=await p.evaluate(l=>{const g=c.getContext('2d');g.clearRect(0,0,1920,1080);g.font='700 66px Barlow';g.textAlign='center';g.textBaseline='middle';const w=g.measureText(l.cap).width;g.fillStyle='rgba(12,18,28,.82)';g.beginPath();g.roundRect(960-w/2-39,960,w+78,93,21);g.fill();g.fillStyle={ron:'#FFE2A0',thyme:'#D6F0C0',river:'#D6F0C0'}[l.who]||'#fff';g.fillText(l.cap,960,1008);return c.toDataURL().split(',')[1]},l);
 fs.writeFileSync(`${d}/${String(i).padStart(2,'0')}.png`,Buffer.from(u,'base64'));i++;f+=`[${last}][${i}:v]overlay=enable='between(t,${(s.start+l.s-.08).toFixed(3)},${(s.start+l.e+.4).toFixed(3)})'[o${i}];`;last='o'+i}
fs.writeFileSync(d+'/overlay.txt',f+`[${last}]format=yuv420p[out]`);await b.close()})();
