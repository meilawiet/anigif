function scene(canvas,k,t){
const c=canvas.getContext('2d');c.save();c.scale(canvas.width/900,canvas.height/350);
function rect(x,y,w,h,f){c.fillStyle=f;c.fillRect(x,y,w,h)}
function oval(x,y,a,b,f){c.fillStyle=f;c.beginPath();c.ellipse(x,y,a,b,0,0,7);c.fill()}
function path(d,f,s,n){const p=new Path2D(d);if(f){c.fillStyle=f;c.fill(p)}if(s){c.strokeStyle=s;c.lineWidth=n||1;c.lineJoin='round';c.lineCap='round';c.stroke(p)}}
function sky(a,b){let g=c.createLinearGradient(0,0,0,350);g.addColorStop(0,a);g.addColorStop(1,b);rect(0,0,900,350,g)}
function cloud(x,y,z){c.save();c.translate(x,y);c.scale(z,z);path('M-110 20 Q-105 2 -84 7 Q-79 -28 -46 -16 Q-22 -65 23 -45 Q46 -41 51 -20 Q84 -35 96 0 Q122 -5 133 20Z','#fbf6df');c.restore()}
if(k===0){sky('#62a9d1','#dfeddf');[[15,70,.7],[740,56,.42],[200,115,.32],[590,156,.78],[120,227,1.18],[855,193,1.4]].forEach(v=>cloud(v[0]+t*6,v[1],v[2]));
path('M0 250L102 214 214 243 326 199 412 227 513 190 610 212 714 173 900 215V350H0Z','#92b5ac');path('M0 285L150 241 225 268 360 229 462 254 640 210 710 236 900 210V350H0Z','#719c96');
for(let i=0;i<22;i++){let x=i*43,y=274+Math.sin(i*2)*15;rect(x,y,40,60,'#cbceb5');path('M'+(x-4)+' '+y+'l22 -12 24 12Z',i%3?'#5b8183':'#ac8278');for(let j=0;j<3;j++)rect(x+5+j*10,y+7,5,8,'#689195')}
path('M0 321 Q213 280 420 316 T900 261 V350 H0Z','#467a74');rect(786,76,8,274,'#365965');rect(768,93,49,5,'#365965');
for(let i=0;i<3;i++){c.save();c.translate(0,i*9);path('M-10 12Q390 155 790 84L915 40',null,'#517887',1.4);c.restore()}
c.translate(378+t*20,131+Math.sin(t*2)*9);c.rotate(-.12);
path('M-229 68C-117 94 -165 4 -116 15S-104 53 -48 25',null,'#f1f9ee',2);
path('M-80 -15L93 -43 -19 48 -24 14Z','#fff8db','#557b82',2);
path('M-24 14L93 -43 -11 26 -19 48Z','#a9c8c4','#577d83',1.5);
}else if(k===1){sky('#f3d6bf','#fae8cc');rect(0,0,301,222,'#c4d7be');for(let i=0;i<20;i++)oval(i*16,165+Math.cos(i*2)*18,27,28,'#a3bc9e');rect(121,0,7,221,'#f8edd8');rect(0,90,301,6,'#f8edd8');rect(0,218,305,10,'#967f73');path('M0 249L900 196V350H0Z','#c89a7f');path('M41 279L570 222 760 320 169 365Z','#fbe7c7','#a78674',2);
c.save();c.translate(480,210+Math.sin(t*2)*2);c.scale(1.22,1.22);
path('M-112 18C-105 -54 -29 -87 52 -63C117 -45 142 22 96 46C43 76 -109 68 -112 18Z','#fff0d7','#57474b',3);
path('M5 -64Q82 -79 117 -4Q126 36 83 18C63 9 75 -33 40 -35Q16 -36 5 -64Z','#c87a52');path('M50 -61Q104 -58 118 -2Q91 -9 76 -36Z','#514a52');
path('M-126 25Q-151 5 -140 -23L-141 -69Q-141 -75 -110 -49Q-90 -53 -71 -48L-47 -70Q-40 -76 -44 -29C-20 18 -82 50 -126 25Z','#fff0d7','#57474b',3);
path('M-135 -60L-116 -47 -134 -39Z M-65 -43L-49 -61 -51 -38Z','#d18d88');path('M-137 -30Q-122 -55 -103 -46Q-100 -21 -123 -13Q-136 -9 -137 -30Z','#ce8259');
path('M-126 -8q7 8 14 -1M-85 -8q7 8 14 -1',null,'#554249',3);path('M-106 0l9 -1 -4 6Z','#ab706b');
for(let q of [-1,1])for(let j=0;j<3;j++)path('M'+(-101+q*26)+' '+(5+j*4)+'l'+(q*23)+' '+(j*4-4),null,'#79645e',1.3);
path('M107 10C150 51 68 74 12 62C-29 54 -14 34 11 41Q81 63 89 22','#d18b60','#604c48',3);c.restore();
for(let i=0;i<4;i++)path('M'+(688+i*16)+' '+(282+i*4)+'l70 -19',null,['#ab6258','#4f7e7d','#d9b05b','#735967'][i],4);
for(let i=0;i<13;i++){let x=17+i*75+Math.sin(i+t)*8,y=14+(i*39+t*9)%280;c.save();c.translate(x,y);c.rotate(i);oval(0,0,6,2.4,'#de9b96');c.restore()}
}else{sky('#18233f','#686982');oval(653,67,40,40,'#ffebbe');oval(637,58,36,36,'#26304a');for(let i=0;i<77;i++)oval((i*137)%900,(i*i*19+11)%170,i%9?1:2,i%9?1:2,'#ead9b9');
for(let i=0;i<25;i++){let x=i*39,y=215-Math.abs(Math.sin(i*12))*71;rect(x,y,33,170,'#434b67');for(let a=0;a<7;a++)for(let b=0;b<3;b++)if((a+b+i)%3===0)rect(x+b*9+2,y+a*11+5,3,3,'#b7a289')}
path('M0 259L190 218 380 247 580 194 703 207 900 175V350H0Z','#313d55');c.save();c.translate(0,275);c.transform(1,-.062,0,1,0,0);rect(0,18,900,10,'#222a40');for(let i=0;i<7;i++){rect(i*139,28,11,104,'#272d44');path('M'+(i*139)+' 89l120 -60',null,'#282f44',5)}
c.translate(t*25-42,0);for(let i=0;i<4;i++){let x=72+i*151;rect(x,-38,147,53,'#cfbea8');rect(x,-1,147,8,'#aa6563');for(let j=0;j<7;j++){rect(x+7+j*20,-29,14,18,'#625766');rect(x+8+j*20,-28,12,15,j%3?'#dfbd8d':'#f5d991');if(j%2===0)oval(x+15+j*20,-15,3.4,4,'#776b70')}oval(x+19,15,8,4,'#242738');oval(x+126,15,8,4,'#242738')}c.restore();
for(let i=0;i<4;i++){let x=26+i*273,y=152-i*10;rect(x,y,3,176,'#252d43');path('M'+(x-14)+' '+(y+3)+'h34M'+x+' '+y+'q134 24 273 -10',null,'#30374e',1.5)}
}c.restore()}