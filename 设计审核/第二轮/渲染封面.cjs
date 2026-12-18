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
await evaluate("coverArt.decode().then(()=>{choose(2);return true})");
await sleep(150);
const shot=await send('Page.captureScreenshot',{format:'png'},sid);
fs.writeFileSync(path.join(out,'莓果手帐.png'),Buffer.from(shot.data,'base64'));
})().catch(e=>{console.error(e);process.exitCode=1}).finally(()=>chrome.kill());
const timeout=setTimeout(()=>{chrome.kill();process.exit(2)},45000);timeout.unref();