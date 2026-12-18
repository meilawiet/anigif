const {spawn}=require('child_process'),fs=require('fs'),path=require('path'),{pathToFileURL}=require('url');
const root=path.resolve(__dirname,'..','..'),out=__dirname,profile=path.join(root,'build-temp','design-browser');fs.mkdirSync(profile,{recursive:true});
const chrome=spawn('C:/Program Files/Google/Chrome/Application/chrome.exe',['--headless','--disable-gpu','--hide-scrollbars','--no-first-run','--disable-background-networking','--disable-sync','--disable-breakpad','--disable-crash-reporter','--remote-debugging-pipe','--user-data-dir='+profile,'about:blank'],{stdio:['ignore','ignore','pipe','pipe','pipe'],windowsHide:true,env:{...process.env,TEMP:profile,TMP:profile}});
let seq=0,buf=Buffer.alloc(0),pending=new Map(),sid;
chrome.stdio[4].on('data',data=>{buf=Buffer.concat([buf,data]);let pos;while((pos=buf.indexOf(0))>=0){let o=JSON.parse(buf.subarray(0,pos));buf=buf.subarray(pos+1);if(pending.has(o.id)){const [ok,bad]=pending.get(o.id);pending.delete(o.id);o.error?bad(o.error):ok(o.result)}}});
function send(method,params={},sessionId){return new Promise((ok,bad)=>{let id=++seq;pending.set(id,[ok,bad]);chrome.stdio[3].write(JSON.stringify({id,method,params,sessionId})+'\0')})}
async function evaluate(expression){const r=await send('Runtime.evaluate',{expression,returnByValue:true,awaitPromise:true},sid);if(r.exceptionDetails)throw Error(JSON.stringify(r.exceptionDetails));return r.result.value}
const sleep=ms=>new Promise(r=>setTimeout(r,ms));
(async()=>{let target=(await send('Target.getTargets')).targetInfos.find(x=>x.type==='page');if(!target)target=await send('Target.createTarget',{url:'about:blank'});sid=(await send('Target.attachToTarget',{targetId:target.targetId,flatten:true})).sessionId;
await send('Emulation.setDeviceMetricsOverride',{width:1440,height:859,deviceScaleFactor:1,mobile:false},sid);
await send('Page.navigate',{url:pathToFileURL(path.join(out,'看设计.html')).href},sid);
for(let i=0;i<60 && !(await evaluate("typeof choose==='function' && document.querySelector('#art')!==null"));i++)await sleep(100);
for(let n=0;n<3;n++){
 const title=await evaluate("choose("+n+");names[theme]");await sleep(150);
 const ok=await evaluate(`(()=>{const b=document.querySelector('#live button');b.click();if(frame!==19 || hi!==43)return false;choose(theme);return true})()`);if(!ok)throw Error("idle");
 const shot=await send('Page.captureScreenshot',{format:'png'},sid);
 fs.writeFileSync(path.join(out,title+'.png'),Buffer.from(shot.data,'base64'));
 let state=await evaluate(`(()=>{let click=k=>document.querySelector('[data-act='+k+']').click(); if(theme!==2)click("caption");let x=document.querySelector(theme===2?".insfields .entry":"#pop .entry");x.value='海风';x.dispatchEvent(new Event("input",{bubbles:true}));if(theme!==2){click('dismiss');click('rate')}let y=document.querySelector(theme===2?".insfields select":"#pop select");y.value='1.5';y.dispatchEvent(new Event("input",{bubbles:true}));if(theme!==2)click('dismiss');click("save");let result=[speed,document.querySelector("#subtitle").textContent,document.querySelector("#pop").innerText];click("output");choose(theme);return result})()`);if(state[0]!==1.5||state[1]!=='海风'||!state[2].includes('38 帧'))throw Error(JSON.stringify(state));
 const track=await evaluate("(()=>{let r=document.querySelector('#left').getBoundingClientRect();return [r.x+4,r.y+19]})()");
 for(const [type,dx] of [['mousePressed',0],['mouseMoved',107],['mouseReleased',107]])await send('Input.dispatchMouseEvent',{type,x:track[0]+dx,y:track[1],button:'left',buttons:type==='mouseReleased'?0:1,clickCount:1},sid);
 if(!await evaluate("lo>6 && hi===43"))throw Error("trim");
 let pos=await evaluate(`(()=>{document.querySelector('.fly [data-act=manual]').click();document.querySelector('.fly [data-act=new]').click();let r=document.querySelector('#select').getBoundingClientRect();return [r.x+45,r.y+60]})()`);
 for(const [type,dx] of [['mousePressed',0],['mouseMoved',169],['mouseReleased',169]])await send('Input.dispatchMouseEvent',{type,x:pos[0]+dx,y:pos[1]+dx,button:'left',buttons:type==='mouseReleased'?0:1,clickCount:1},sid);
 await sleep(320);let check=await evaluate(`(()=>{let good=run==='capture' && document.querySelector('#live button').innerText==='结束录制';document.querySelector('#live button').click();return [good,run,total,document.querySelector('.app').scrollWidth]})()`);console.log(title,check);if(!check[0]||check[1]||check[2]<2)throw Error('flow');
}
})().catch(e=>{console.error(e);process.exitCode=1}).finally(()=>chrome.kill());
const timeout=setTimeout(()=>{chrome.kill();process.exit(2)},45000);timeout.unref();