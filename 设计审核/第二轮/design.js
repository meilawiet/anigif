const $=s=>document.querySelector(s),all=s=>Array.from(document.querySelectorAll(s));
const names=['潮汐放映社','星屑剧场','莓果手帐'],descs=['竖排工具，画面优先','暗场观影，悬浮播放','边看边改，参数常驻'];
let theme=0,frame=19,lo=6,hi=43,total=48,speed=1,mode='timed',seconds=4,fps=12,clipFps=12,caption='',playing=false,drag='',run='',time0=0,origin,base,job;
function mascot(canvas){
 let g=canvas.getContext('2d');canvas.width=canvas.height=160;g.scale(1.6,1.6);g.lineJoin='round';g.lineCap='round';
 let ink=['#164e50','#292344','#502d3a'][theme],cream='#fff8e9';
 function p(d,c,s=ink,n=3){let q=new Path2D(d);if(c){g.fillStyle=c;g.fill(q)}if(s){g.strokeStyle=s;g.lineWidth=n;g.stroke(q)}}
 function dot(x,y,r,c){g.beginPath();g.arc(x,y,r,0,7);g.fillStyle=c;g.fill()}
 if(theme==0){
 p('M25 47C5 18 25 1 39 34L43 40Q50 38 54 39C57 7 83 1 73 39L70 44Q90 54 84 72C78 92 22 92 15 70Q9 54 25 47Z',cream);
 p('M29 35Q17 16 27 22L35 36M61 35Q68 15 69 24L65 36','#f8b6a5',null);
 p('M19 69Q40 83 79 70L69 83L39 87L24 81Z','#73c3ba',null);
 p('M16 71Q43 85 79 71M45 58Q49 64 52 58',null);dot(33,55,3.6,ink);dot(65,55,3.6,ink);dot(26,63,4,'#f5ae9a');dot(72,63,4,'#f5ae9a');p('M70 34L75 26L79 34L88 36L81 42L82 49L75 45L68 49L69 41L63 35Z','#ffc755',ink,2)
 }else if(theme===1){
 p('M17 56L14 23Q15 16 23 20L42 32Q54 30 60 33L80 19Q86 15 86 24L83 54C100 93 1 94 17 56Z','#bdacef');
 p('M21 47L20 28L35 37M67 37L81 27L79 48','#ecb9cf',null);
 p('M27 54Q46 38 72 53C95 85 6 85 27 54Z','#3d375f',null);
 p('M44 60Q49 66 54 60',null,cream,2);dot(35,57,3.2,cream);dot(65,57,3.2,cream);
 p('M51 9L55 21L67 25L55 30L51 42L47 30L35 25L47 21Z','#ffd494',ink,2);
 p('M6 61Q-2 82 54 76Q100 68 95 47Q94 44 89 43',null,'#ffda92',2.8)
 }else{
 p('M20 33Q50 22 80 33Q101 53 66 85Q49 99 30 79Q0 51 20 33Z','#f36b6d');
 p('M48 32Q15 12 24 29L31 36Q5 39 22 45L39 42Q51 63 57 42L79 43Q96 39 69 35Q87 8 52 30L55 15Q49 7 45 17Z','#7fb793');
 p('M25 55Q49 43 74 55C91 82 16 94 25 55Z',cream,ink,2.5);
 dot(38,62,3.5,ink);dot(62,62,3.5,ink);p('M46 66Q50 72 54 66',null);dot(30,69,3,'#f29087');dot(70,69,3,'#f29087')
 }
}
const lineIcons={new:'M9 3H4Q3 3 3 4V9M15 3H21V9M21 15V21H15M9 21H3V15M12 7A5 5 0 1 0 12.01 7Z',trim:'M8 8L20 20M8 16L20 4M5 3A3 3 0 1 0 5.01 3ZM5 15A3 3 0 1 0 5.01 15Z',caption:'M4 8V5H20V8M12 5V20M8 20H16',rate:'M4 18A10 10 0 1 1 20 18M12 14L17 8M11 14A1 1 0 1 0 13 14A1 1 0 1 0 11 14',save:'M12 3V16M7 11L12 16L17 11M4 16V21H20V16',setup:'M3 7H8M12 7H21M3 17H13M17 17H21M10 4A3 3 0 1 0 10.01 4ZM15 14A3 3 0 1 0 15.01 14Z',prev:'M6 5V19M18 5L9 12 18 19Z',next:'M18 5V19M6 5L15 12 6 19Z',play:'M7 4L20 12 7 20Z',pause:'M8 5V19M16 5V19'};
function icons(){
 all('.icon').forEach(x=>x.remove());
 all('button[data-act]').forEach(b=>{let k=b.dataset.act;if(k=='play'&&playing)k='pause';if(!lineIcons[k])return;
 const span=document.createElement('span');span.className='icon';let ca=document.createElement('canvas');ca.width=ca.height=72;span.append(ca);b.prepend(span);let g=ca.getContext('2d');g.scale(3,3);g.lineCap=g.lineJoin='round';g.lineWidth=k=='pause'?3:1.9;g.strokeStyle=g.fillStyle=getComputedStyle(b).color;
 const path=new Path2D(lineIcons[k]);g.stroke(path);if(k=='play')g.fill(path)})
}
function resize(){let s=Math.min(innerWidth/1440,innerHeight/859);$('#board').style.zoom=Math.max(.46,s)}
onresize=resize;
function setup(){return '<div class="tabs"><button data-act="timed">定时</button><button data-act="manual">手动结束</button></div><div class="row"><span>录制时长</span><b class="snum"></b></div><input aria-label="录制时长" data-f="seconds" type="range" min="1" max="15"><div class="row"><span>帧率</span><b class="fnum"></b></div><input aria-label="录制帧率" data-f="fps" type="range" min="2" max="24">'}
function sync(){
 all('.snum').forEach(b=>b.textContent=mode=='timed'?seconds+' 秒':'点结束停止');
 all('.fnum').forEach(b=>b.textContent=fps+' FPS');
 all('[data-f=seconds]').forEach(i=>{i.value=seconds;i.disabled=mode!='timed'});all('[data-f=fps]').forEach(i=>i.value=fps);
 all('.tabs button').forEach(b=>b.classList.toggle('active',b.dataset.act==mode))
}
function fields(type){
 if(type=='trim')return '<div class="fields"><label>起始帧<input type="number" min="1" max="'+total+'" data-f="lo" value="'+(lo+1)+'"></label><label>结束帧<input type="number" min="1" max="'+total+'" data-f="hi" value="'+(hi+1)+'"></label></div>';
 if(type=='rate')return '<select data-f="speed" aria-label="播放速度">'+[.5,.75,1,1.25,1.5,2].map(x=>'<option value="'+x+'" '+(speed==x?'selected':'')+'>'+x+' ×</option>').join('')+'</select>';
 if(type=='caption')return '<input class="entry" placeholder="添加底部字幕" data-f="text" aria-label="字幕" maxlength="60">';
}
function buildFields(){
 $('.insfields').innerHTML=fields('trim')+'<label>播放速度'+fields('rate')+'</label><label>字幕'+fields('caption')+'</label><button class="reset" data-act="reset">重置剪辑</button>';
 all('[data-f=text]').forEach(x=>x.value=caption)
}
function popup(title,html,confirm){
 let p=$('#pop');p.hidden=false;p.innerHTML='<button class="dismiss" data-act="dismiss">×</button><h3>'+title+'</h3>'+html+'<button class="confirm" data-act="'+(confirm||'dismiss')+'">'+(confirm=='new'?'选区录制':confirm=='output'?'模拟导出':'完成')+'</button>';sync();all('[data-f=text]').forEach(x=>x.value=caption)
}
function hidepop(){$('#pop').hidden=true;$('#pop').innerHTML=''}
function tape(){
 $('#frames').innerHTML='';for(let i=0;i<10;i++){let c=document.createElement('canvas');c.width=240;c.height=120;cel(c,theme,i*.48);$('#frames').append(c)}
 $('.ticks').innerHTML=Array.from({length:6},(_,i)=>'<span>'+(total/clipFps*i/5).toFixed(1)+'s</span>').join('')
}
function draw(){
 cel($('#art'),theme,frame/clipFps);$('#subtitle').textContent=caption;
 $('.time').innerHTML='<b>'+((frame-lo)/clipFps/speed).toFixed(2)+'</b> / '+((hi-lo+1)/clipFps/speed).toFixed(2)+' 秒';
 $('#stat').textContent='第 '+(frame+1)+' / '+total+' 帧';$('#detail').textContent='已选 '+(hi-lo+1)+' 帧　　'+speed+'×　　循环播放';
 $('#range').style.left=(lo/total*100)+'%';$('#range').style.right=(100-(hi+1)/total*100)+'%';$('#head').style.left=((frame+.5)/total*100)+'%';
 all('[data-f=lo]').forEach(x=>{if(x!=document.activeElement)x.value=lo+1});all('[data-f=hi]').forEach(x=>{if(x!=document.activeElement)x.value=hi+1})
}
function halt(){clearInterval(job);playing=false;icons()}
function choose(n){
 halt();hidepop();run='';drag='';theme=n;lo=6;hi=43;frame=19;caption='';speed=1;origin=null;total=48;clipFps=fps=12;seconds=4;mode='timed';
 document.body.className=['day','night','sun'][n];$('.smallview').hidden=$('#select').hidden=$('#box').hidden=true;
 $('#headline').textContent=names[n];$('#blurb').textContent=descs[n];$('.filename').textContent=['海风来信.gif','星夜来信.gif','麦穗与苹果.png'][n];
 all('nav button').forEach((b,i)=>b.classList.toggle('active',i==n));
 $('.settings').innerHTML=setup();$('.recording strong').textContent='00:03.2';$('#live p').textContent='录制时常驻，点一下结束';
 all('.symbol,.ball').forEach(x=>{x.innerHTML='<canvas></canvas>';mascot(x.firstChild)});sync();buildFields();icons();tape();draw()
}
function setFrame(n){frame=Math.max(lo,Math.min(hi,n));draw()}
function playback(){if(playing){halt();return}playing=true;icons();job=setInterval(()=>{frame=frame>=hi?lo:frame+1;draw()},1000/clipFps/speed)}
function valChange(el){
 let k=el.dataset.f,v=Number(el.value);
 if(k=='seconds')seconds=v;if(k=='fps')fps=v;if(k=='text')caption=el.value;
 if(k=='speed'){halt();speed=v}if(k=='lo'||k=='hi'){
 let index=Math.max(0,Math.min(total-1,Math.round(v||1)-1));if(k=='lo')lo=Math.min(hi,index);else hi=Math.max(lo,index);frame=k=='lo'?lo:hi;el.value=frame+1
 }
 sync();draw()
}
document.oninput=e=>{if(e.target.dataset.f && e.target.type!='number')valChange(e.target)};
document.onchange=e=>{if(e.target.type=='number')valChange(e.target)};
function begin(){
 halt();hidepop();document.body.classList.remove('large','collapsed');$('.smallview').hidden=true;document.body.classList.add('busy','activeLive');
 run='select';$('#select').hidden=false;$('.recording strong').textContent='选取区域';$('#live button').textContent='取消选区';$('#live p').textContent='在插画上拖出录制区域'
}
function finish(cancel){
 let active=run==='capture',elapsed=(performance.now()-time0)/1000;
 halt();run='';origin=null;$('#select').hidden=$('#box').hidden=true;document.body.classList.remove('busy','activeLive');
 $('#live button').textContent='结束录制';$('#live p').textContent='录制时常驻，点一下结束';$('.recording strong').textContent='00:03.2';
 if(active&&!cancel){total=Math.max(1,Math.round((mode=='timed'?Math.min(seconds,elapsed):elapsed)*fps));clipFps=fps;lo=frame=0;hi=total-1;speed=1;caption='';buildFields();tape()}
 draw()
}
function point(e,el){let r=el.getBoundingClientRect();return [Math.min(1,Math.max(0,(e.clientX-r.left)/r.width)),Math.min(1,Math.max(0,(e.clientY-r.top)/r.height))]}
$('#select').onpointerdown=e=>{origin=point(e,$('#select'));e.target.setPointerCapture(e.pointerId)};
$('#select').onpointermove=e=>{if(!origin)return;let [x,y]=point(e,$('#select'));let b=$('#box');b.hidden=false;Object.assign(b.style,{left:Math.min(x,origin[0])*100+'%',top:Math.min(y,origin[1])*100+'%',width:Math.abs(x-origin[0])*100+'%',height:Math.abs(y-origin[1])*100+'%'})};
$('#select').onpointercancel=()=>{origin=null;$('#box').hidden=true};
$('#select').onpointerup=e=>{if(!origin)return;let [x,y]=point(e,$('#select'));if(Math.abs(x-origin[0])<.02||Math.abs(y-origin[1])<.02){origin=null;$('#box').hidden=true;return}
 origin=null;run='capture';$('#select').hidden=true;$('#live button').textContent='结束录制';$('#live p').textContent='录制中　·　Esc 也可结束';time0=performance.now();job=setInterval(()=>{let t=(performance.now()-time0)/1000;$('.recording strong').textContent=String(Math.floor(t/60)).padStart(2,'0')+':'+(t%60).toFixed(1).padStart(4,'0');cel($('#art'),theme,t);if(mode=='timed'&&t>=seconds)finish(false)},50)};
function scrub(e){let n=Math.min(total-1,Math.floor(point(e,$('#strip'))[0]*total));if(drag=='left')lo=Math.min(hi,n);if(drag=='right')hi=Math.max(lo,n);setFrame(n)}
$('#strip').onpointerdown=e=>{halt();drag=e.target.id||'scrub';$('#strip').setPointerCapture(e.pointerId);scrub(e)};
$('#strip').onpointermove=e=>{if(drag)scrub(e)};$('#strip').onlostpointercapture=()=>drag='';
document.onclick=e=>{
 let b=e.target.closest('[data-act]');if(!b)return;let op=b.dataset.act;if(run&&op!='finish')return;
 if(['caption','rate','trim'].includes(op)){halt();popup({caption:'编辑字幕',rate:'播放速度',trim:'按帧裁剪'}[op],fields(op));return}
 if(op=='new')begin();
 if(op=='finish'){if(run)finish(false);else{$('#live p').textContent='点上方「选区录制」开始试用';document.body.classList.remove('collapsed')}}
 if(op=='manual'||op=='timed'){mode=op;sync()}
 if(op=='dismiss')hidepop();
 if(op=='setup')popup('录制设置','<div class="settings">'+setup()+'</div>','new');
 if(op=='play')playback();if(op=='prev'||op=='next'){halt();setFrame(frame+(op=='prev'?-1:1))}
 if(op=='save'){halt();popup('导出 GIF','640 × 320　/　'+(hi-lo+1)+' 帧　/　'+((hi-lo+1)/clipFps/speed).toFixed(2)+' 秒<p>循环播放　·　保存至 exports</p>','output')}
 if(op=='output'){hidepop();$('#stat').textContent='已完成导出演示'}
 if(op=='min'||op=='close'){halt();hidepop();$('.smallview').hidden=false;document.body.classList.remove('large');document.body.classList.add('collapsed')}
 if(op=='full')document.body.classList.toggle('large');
 if(op=='back')$('.smallview').hidden=true;
 if(op=='orb'){if($('.smallview').hidden)document.body.classList.toggle('collapsed');else document.body.classList.remove('collapsed');}if(op=='fold')document.body.classList.add('collapsed');
 if(op=='reset'){halt();lo=frame=0;hi=total-1;speed=1;caption='';buildFields();draw()}
};
document.onkeydown=e=>{if(e.key=='Escape'){if(run)finish(false);else hidepop();return}if(run||/INPUT|SELECT/.test(e.target.tagName))return;
 if(e.code=='Space'){e.preventDefault();playback()}if(e.key=='ArrowLeft'||e.key=='ArrowRight'){halt();setFrame(frame+(e.key=='ArrowLeft'?-1:1))}};
names.forEach((name,i)=>{let b=document.createElement('button');b.textContent=name;b.onclick=()=>choose(i);$('nav').append(b)});
resize();choose(2);