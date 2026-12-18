'use strict';
const $=q=>document.querySelector(q), names=['晴空放映室','猫耳作画台','月轨'], notes=['纸飞机藏在浅蓝玻璃球里。展开后设置贴着球下缘浮出，编辑器沿用 Windows 的标题栏与横向命令栏。','三花猫收成一团，点它展开纸色面板。编辑器左手边是工具，右侧的画稿和连续小样留给画面。','月牙球在暗背景上只留一圈微光。播放器占据窗口上部，播放控制悬在画面边缘，剪辑命令沉到底部。'];
let k=0,position=1.35,sec=4,fps=12,clip=4,clipRate=12,rate=1,start=0,end=4,running=false,mode='',timer=0,previous=0,origin=null,fromBall=false;
const art=$('#art'),ball=$('#orb'),fly=$('.fly'),pop=$('.popup'),sel=$('#selection'),rubber=$('#box');
function mark(){return '<span aria-hidden="true" class="sphere"><i class="face"></i></span>'}
function expanded(show){fly.hidden=!show;ball.setAttribute('aria-expanded',String(show))}
function message(s){$('#info').textContent=s}
function visible(show){$('.window').hidden=!show;$('.restore').hidden=show}
function render(){scene(art,k,position);$('.time').textContent=position.toFixed(2)+' 秒';$('#endtime').textContent=end.toFixed(2)+' 秒';$('#seek').value=end>start?100*(position-start)/(end-start):0;$('#play').textContent=running?'Ⅱ':'▶'}
function film(){const f=$('.film');f.innerHTML='';for(let i=0;i<8;i++){let el=document.createElement('canvas');el.width=181;el.height=70;scene(el,k,start+(end-start)*i/8);f.appendChild(el)}$('#count').textContent=Math.max(1,Math.round((end-start)*clipRate))+' 帧'}
function choose(n){
clearInterval(timer);mode='';origin=null;sel.hidden=true;rubber.style.display='none';k=n;document.body.className=['a','b','c'][k];$('.workspace').style.gridColumn='';
document.querySelectorAll('nav button').forEach((b,i)=>{b.className=i===k?'chosen':'';b.setAttribute('aria-pressed',String(i===k))});
$('#scheme').textContent=names[k];$('#direction').textContent=['浅色云母 · 横向命令栏','手绘纸感 · 侧边画具','深色影院 · 悬浮播放控件'][k];
$('#docname').textContent=['海边来信','午睡原画','末班电车'][k]+'.gif';$('#designnote').textContent=notes[k];
$('.sample').innerHTML=ball.innerHTML=mark();visible(true);expanded(true);pop.hidden=true;$('#overlayText').textContent='';rate=1;clip=sec=4;clipRate=fps=12;start=0;end=4;position=1.35;running=false;$('#seconds').value=4;$('#fps').value=12;settings();message('预览中');film();render()
}
function settings(){sec=+$('#seconds').value;fps=+$('#fps').value;$('#sout').textContent=sec;$('#fout').textContent=fps}
function tick(ts){if(running){if(previous)position+=(ts-previous)/1000*rate;if(position>end)position=start;render()}previous=ts;requestAnimationFrame(tick)}
function revealDemo(){visible(false);expanded(false);pop.hidden=true;running=false;ball.focus()}
function stopDemo(canceled){clearInterval(timer);mode='';origin=null;rubber.style.display='none';sel.hidden=true;
if(canceled){message('已取消');if(fromBall){visible(false);expanded(true)}return}
clip=sec;clipRate=fps;start=0;end=clip;position=0;rate=1;$('#overlayText').textContent='';visible(true);message('演示片段已回到编辑器');film();render()}
function selectArea(floating){fromBall=floating;running=false;render();pop.hidden=true;visible(true);expanded(false);mode='select';sel.hidden=false;message('在插画上拖框，预演选区录制')}
sel.onpointerdown=e=>{if(mode!=='select')return;let r=sel.getBoundingClientRect();origin=[e.clientX-r.left,e.clientY-r.top];sel.setPointerCapture(e.pointerId);rubber.style.display='block';box(e)};
function box(e){if(!origin)return;let r=sel.getBoundingClientRect(),x=Math.max(0,Math.min(r.width,e.clientX-r.left)),y=Math.max(0,Math.min(r.height,e.clientY-r.top));Object.assign(rubber.style,{left:Math.min(origin[0],x)+'px',top:Math.min(origin[1],y)+'px',width:Math.abs(x-origin[0])+'px',height:Math.abs(y-origin[1])+'px'})}
sel.onpointermove=box;sel.onpointerup=e=>{if(!origin)return;box(e);origin=null;if(rubber.offsetWidth<8||rubber.offsetHeight<8){rubber.style.display='none';return}mode='record';sel.hidden=true;let now=performance.now();message('演示录制中');timer=setInterval(()=>{let elapsed=(performance.now()-now)/1000;scene(art,k,elapsed);message('演示录制中　'+Math.min(sec,elapsed).toFixed(1)+' / '+sec+' 秒');if(elapsed>=sec)stopDemo(false)},50)};
function popup(markup,apply){if(mode)return;running=false;render();pop.innerHTML=markup;pop.hidden=false;let ok=pop.querySelector('button');ok.onclick=()=>{apply();pop.hidden=true;render()};pop.querySelector('input,select,button').focus()}
$('#trim').onclick=()=>popup('<label>起始帧 <input id="lo" type="number" min="1" value="'+(Math.round(start*clipRate)+1)+'"></label><label>结束帧 <input id="hi" type="number" value="'+Math.round(end*clipRate)+'"></label><button>应用</button>',()=>{const total=clip*clipRate;let lo=Math.max(1,Math.min(total,Math.round(+$('#lo').value)||1));let hi=Math.max(lo,Math.min(total,Math.round(+$('#hi').value)||total));start=(lo-1)/clipRate;end=hi/clipRate;position=start;film();message('选段已更新')});
$('#speed').onclick=()=>{popup('<label>播放速度 <select id="factor">'+[.5,.75,1,1.25,1.5,2].map(x=>'<option>'+x+'</option>').join('')+'</select></label><button>应用</button>',()=>{rate=+$('#factor').value;message('播放速度　'+rate+'×')});if($('#factor'))$('#factor').value=rate};
$('#sub').onclick=()=>{popup('<label>底部字幕 <input id="text" maxlength="40"></label><button>应用</button>',()=>{$('#overlayText').textContent=$('#text').value;message('字幕已更新')});if($('#text'))$('#text').value=$('#overlayText').textContent};
$('#export').onclick=()=>popup('导出预览　'+Math.round((end-start)*clipRate)+' 帧 · '+((end-start)/rate).toFixed(2)+' 秒 <button>完成</button>',()=>message('已预演 GIF 导出'));
$('#mainrec').onclick=()=>{if(!mode)selectArea(false)};$('#floatrec').onclick=()=>{if(!mode)selectArea(true)};ball.onclick=()=>{if(!mode)expanded(fly.hidden)};
$('#seconds').oninput=$('#fps').oninput=settings;$('#min').onclick=$('#close').onclick=()=>{if(!mode)revealDemo()};$('.restore button').onclick=()=>{visible(true);expanded(false);render()};$('#wide').onclick=()=>{let w=$('.workspace');w.style.gridColumn=w.style.gridColumn?'':'1 / -1'};
$('#seek').oninput=()=>{if(mode)return;running=false;position=start+(end-start)*+$('#seek').value/100;render()};$('#play').onclick=()=>{if(!mode){running=!running;previous=0;render()}};
document.onkeydown=e=>{if(e.key==='Escape'){if(mode)stopDemo(true);else if(!pop.hidden)pop.hidden=true;else expanded(false)}};
names.forEach((name,i)=>{let b=document.createElement('button');b.textContent=name;b.onclick=()=>{history.replaceState(null,'','#'+(i+1));choose(i)};$('nav').appendChild(b)});
choose(Math.max(0,Math.min(2,(+location.hash.slice(1)||1)-1)));requestAnimationFrame(tick);