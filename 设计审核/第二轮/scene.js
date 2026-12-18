const coverArt=new Image();
coverArt.onload=()=>{if(typeof theme!=='undefined'&&theme===2){tape();draw()}};
coverArt.src='../../assets/holo.png';
// Original cel artwork for the three editor previews.
function cel(canvas,theme,t){
const g=canvas.getContext('2d'), sin=Math.sin, cos=Math.cos;
const night=theme==1, peach=theme==2;
g.save();g.scale(canvas.width/1000,canvas.height/500);
function shape(d,fill,stroke,width=1.5){
 const p=new Path2D(d);if(fill){g.fillStyle=fill;g.fill(p)}
 if(stroke){g.lineWidth=width;g.strokeStyle=stroke;g.lineCap='round';g.lineJoin='round';g.stroke(p)}
}
function oval(x,y,r,s,c){g.beginPath();g.ellipse(x,y,r,s,0,0,7);g.fillStyle=c;g.fill()}
function rect(x,y,w,h,c){g.fillStyle=c;g.fillRect(x,y,w,h)}
function grad(y1,y2,...colors){let gr=g.createLinearGradient(0,y1,0,y2);colors.forEach((x,i)=>gr.addColorStop(i/(colors.length-1),x));return gr}
if(peach){
 if(coverArt.naturalWidth)g.drawImage(coverArt,0,0,1000,500);
 g.restore();return
}
let sky=night?['#24234e','#524b98','#ef97a8']:peach?['#f79d90','#ffcca3','#fff1c9']:['#449dd2','#77c7e1','#feeac4'];
rect(0,0,1000,500,grad(0,390,...sky));
let haze=night?'#efb6c9':'#fff4d3',foam=night?'#9d84c3':peach?'#fff0ce':'#ffffed';
if(night){
 for(let i=1;i<145;i++)oval((i*217.64)%1000,(i*i*17.13)%328,i%6?1:1.8,i%6?1:1.8,i%3?'#ffecceaa':'#fff5de');
 oval(204,112,44,44,'#ffedbf');oval(219,99,40,40,'#353068');
 shape('M-20 190Q180 135 412 -8M244 173L414 94',null,'#ffc9e18a',1.5)
}else if(peach){oval(213,237,83,83,'#ffefbc');oval(213,237,95,95,'#fff0c425')}
function cloud(x,y,w,h){
 g.save();g.translate(x,y);g.scale(w,h);
 shape('M0 0Q20 -26 49 -19C60 -59 104 -60 117 -48Q155 -90 177 -51Q195 -68 216 -50Q234 -52 241 -29Q288 -32 307 -10L358 -3Q326 5 267 5L148 9Z',foam);
 shape('M13 0Q47 -15 84 -11Q132 -31 166 -28Q207 -38 215 -22L277 -12L307 -5L157 6Z',night?'#6862a7':peach?'#f3b69e':'#c4e4e6');g.restore();
}
cloud(-97+t*6,108,1.02,.66);cloud(206+t*3,62,.55,.23);cloud(768+t*5,128,1.22,1.05);
cloud(-49+t*5,270,1.11,1.38);cloud(270+t*4,247,.64,.5);cloud(92+t*4,284,.94,.61);
for(let i=0;i<17;i++)rect((i*113)%540,257+i*4,22+17*(i%5),i%3?1:2,haze+'96');
shape('M0 318Q65 279 127 302L222 323L318 310Q385 280 464 310L713 318V378H0Z',night?'#534884':peach?'#d6968c':'#77a7bb');
shape('M0 318L31 310L78 324L132 323L167 337L256 331L343 318L435 323L531 304V381H0Z',night?'#383c70':peach?'#b98383':'#548ca5');
rect(0,344,1000,156,grad(344,500,...(night?['#7d6da6','#2a315b']:peach?['#f5b498','#be8294']:['#6dcbcf','#217f9c'])));
for(let i=0;i<155;i++){let x=(i*23.67+t*(i%4+1)*4)%650;rect(x,347+(i*37.1)%146,3+(i*7.31)%52,i%4?1:2,i%3?'#fffbd675':'#fffef2aa')}
for(let i=0;i<80;i++)rect(206+sin(i*3.7)*i*1.45,346+(i*51.32)%151,14+i%22,1.7,haze);
for(let i=0;i<4;i++){g.save();g.translate(80+i*51,176+sin(i*4)*13-t);g.scale(1-i*.14,1-i*.14);shape('M-13 -6Q-2 -3 0 2Q4 -7 17 -8Q8 -5 1 6Q-3 0 -13 -6Z',night?'#efdee7':'#4b6d88');g.restore()}
let rail=night?'#262745':peach?'#7c5667':'#2e5a70';
shape('M-5 409L433 388M-4 417L441 396',null,rail,4);
for(let i=0;i<6;i++)rect(i*106-14,411-i*5,6,100,rail);
shape('M0 26Q218 165 513 169M0 15Q212 140 529 148',null,rail+'a6',1.4);
g.save();g.translate(22+sin(t*1.57)*6,8+sin(t*2)*2);
const ink=night?'#211d38':peach?'#472e41':'#232c49',hair=night?'#4c426e':peach?'#984e58':'#364567',light=night?'#8573b2':peach?'#d37b73':'#527099',rim=night?'#c9b8fe':peach?'#ffdaa1':'#94d5dd',skin=night?'#ffdbc9':'#ffe3cc',shade=night?'#d98d99':'#efa18b';
const coat=night?'#594b87':peach?'#a33b52':'#285771',scarf=night?'#f4bc6d':peach?'#ffefa9':'#e95d50';
function draw(d,c,w=2){shape(d,c,ink,w)}
// Back hair and loose strands in the wind.
g.save();g.translate(0,5*sin(t*3));
draw('M528 116Q607 -60 754 36C849 96 874 188 1011 172Q962 201 874 174Q938 232 1056 226C972 272 902 226 870 231Q973 310 1041 287Q972 318 862 282Q910 329 1005 341Q944 372 813 313L857 365Q755 365 683 308C621 314 561 316 528 276Q543 250 528 116Z',ink);
shape('M680 10Q812 15 860 139Q922 197 998 178Q928 212 858 168Q914 231 1030 226Q962 265 821 202L744 192Z',hair);
shape('M811 180Q921 255 990 249Q946 263 860 241L915 276Q826 249 811 180M740 234Q870 336 947 333Q900 349 823 312Z',light);
shape('M733 40C853 67 861 175 983 150M810 261C897 333 984 309 1020 303M642 298Q690 349 788 360',null,hair,2.4);
g.restore();
// Coat, collar and scarf.
draw('M609 282Q592 330 489 383L425 508H900L847 400Q810 355 710 320L703 240Z',coat);
draw('M615 247Q631 315 564 344L636 394L738 342Q674 297 709 221Z',skin);
shape('M605 269L689 218L711 287L632 343L584 334Q624 313 605 269',shade);
draw('M572 322Q607 348 655 343Q738 333 759 301L789 326L759 395L662 422L544 372Z',scarf);
shape('M572 335Q634 372 724 337L689 367L762 343Q686 399 555 363Z',night?'#c17b60':peach?'#dfa467':'#a7384b');
draw('M503 378Q574 377 637 404Q768 372 791 330L830 363L687 474L525 410Z',night?'#d2cce5':'#fff0d4');
shape('M506 388L632 420Q701 405 800 352L763 398L678 463L602 418Z',night?'#9788be':'#a8c4cc');
draw('M564 375L514 400L475 504H733L729 456Q801 421 827 393L880 444L923 522H428L449 442Z',coat);
shape('M494 406Q541 391 624 430L565 421L519 448L493 494L435 510Z',light);
shape('M742 462Q802 391 836 393L815 420L785 423L765 459L839 413L892 510H713Z',ink);
shape('M479 493Q511 426 573 435M501 500Q537 442 595 449',null,rim,3);
g.save();g.translate(0,sin(t*2)*5);
draw('M741 335Q829 303 866 343Q914 397 1014 371L1050 434Q955 460 872 387Q819 344 765 369Z',scarf);
shape('M811 327Q845 325 866 347Q960 414 1016 384L998 397Q945 420 880 372Z','#fff4c766');g.restore();
// Face silhouette with profile, ear and layered fringe.
draw('M512 114Q490 162 495 211L475 244Q471 251 492 257L496 272L492 277L499 285Q500 323 533 323L625 302Q715 270 736 161L671 64L565 47Z',skin,2.5);
shape('M492 195Q507 135 550 129L532 160L591 122L589 177L617 145Q635 207 672 244L643 285L603 308L665 283L721 227L693 95L547 52Z',shade);
shape('M497 275Q505 271 519 274Q507 279 498 278Z','#bc686b');
shape('M492 254L486 245L495 236',null,'#d88976',1.2);
oval(535,247,22,8,'#ed887445');
for(let i=0;i<6;i++)shape('M'+(513+i*6)+' 243l-4 7',null,'#d97c73',1.1);
// Eye and catchlights.
shape('M510 201Q522 171 561 188Q564 213 539 223Q512 225 510 201Z','#fff9ec');
g.save();g.translate(537,202);g.scale(1,Math.max(.08,1-1.05*Math.pow(Math.max(0,cos((t-2.5)*1.6)),85)));g.translate(-537,-202);
oval(528,201,14.6,20.9,ink);oval(528,205,12,15,night?'#b0a1eb':peach?'#ea9e46':'#368f9d');oval(528,197,7,15,ink);
shape('M518 209Q526 218 539 206Q533 223 522 217Z',night?'#d1c6ff':peach?'#ffdb74':'#8af5d1');
oval(536,191,5.6,4.6,'#fffef8');oval(521,211,2.6,2.6,'#fff');
shape('M503 196Q521 165 562 187L577 180L565 192Q535 176 513 195L509 207Z',ink);
shape('M533 219L543 218M550 186L563 178M519 181L510 174',null,ink,2);g.restore();
shape('M507 165Q534 151 564 166',null,ink,2.8);
draw('M640 211Q664 177 685 199Q703 222 661 249Q639 261 633 230Z',skin);
shape('M649 222Q674 191 677 210L660 235Q662 217 649 222Z',shade);
shape('M652 223Q673 197 678 212',null,'#b26065',2);
draw('M467 159Q477 47 553 14Q670 -39 757 14Q835 48 855 124L866 172Q842 161 812 119Q855 210 927 250Q852 234 808 192Q815 249 866 280Q805 266 766 228Q771 281 823 312Q740 290 719 227Q707 262 752 319Q691 299 676 258L668 201Q648 196 637 227L638 278Q637 302 616 321Q624 304 610 274L602 175L582 214L589 121Q540 177 512 180L538 126Q509 165 471 184L491 135Z',hair);
shape('M480 128Q495 47 589 18L549 52Q631 -3 695 12L636 47L682 38Q599 68 543 126L568 78L506 147L522 94Z',light);
shape('M593 113Q608 89 625 73Q610 156 636 199Q627 162 652 124Q651 190 675 197Q694 211 693 258L738 302Q693 271 717 206Q737 247 765 248Q729 199 734 134Q775 224 831 240Q798 201 787 149Q842 218 894 235Q816 178 801 112L749 70Q769 144 740 111L688 70Q661 40 632 53Z',ink);
shape('M488 106L497 79L513 68L509 80L549 52L547 68L571 47L558 68L527 87L522 82L505 98L510 83Z',rim);
shape('M673 17Q757 26 794 90L756 70L769 91L720 63L737 66Z',light);
shape('M465 169Q480 58 565 9M570 77Q524 154 473 183M645 102Q621 195 661 254M604 133Q588 240 625 292M733 62Q765 128 838 157M718 20Q822 6 889 118',null,ink,1.8);
shape('M462 148Q488 29 570 15M481 147Q510 93 539 81M608 156Q597 217 615 246',null,rim,2.3);
shape('M686 118l44 29M678 129l39 29',null,'#f1c678',5);
oval(655,246,5,5,'#ffe19d');shape('M655 248v23',null,'#e1ae64',2);shape('M655 262L659 272 666 276 659 280 655 290 651 280 644 276 651 272Z','#ffeaa3','#b58065',.8);
g.restore();
for(let i=0;i<19;i++){g.save();g.translate((113*i+42*t)%1060,50+((371*i+12*t)%420));g.rotate(i+t);oval(0,0,3+(i%4),1.3+i%2,i%3?'#fffad9d9':'#ffd2bb');g.restore()}
g.restore();
}
