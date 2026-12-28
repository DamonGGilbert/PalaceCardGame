const fs=require('fs');
const b64=f=>'data:image/png;base64,'+fs.readFileSync(__dirname+'/../../CourtCards/2-transparent-background/'+f).toString('base64');
const SU={s:'M0 -30C8 -14 28 -4 28 12C28 26 12 30 4 18C5 26 8 30 12 34L-12 34C-8 30 -5 26 -4 18C-12 30 -28 26 -28 12C-28 -4 -8 -14 0 -30Z',h:'M0 32C-10 16 -30 6 -30 -10C-30 -28 -8 -32 0 -14C8 -32 30 -28 30 -10C30 6 10 16 0 32Z',d:'M0 -34Q9 -14 25 0Q9 14 0 34Q-9 14 -25 0Q-9 -14 0 -34Z',c:'M-4 4A14.5 14.5 0 1 1 -9 -7A14.5 14.5 0 1 1 9 -7A14.5 14.5 0 1 1 4 4Q5 24 13 33L-13 33Q-5 24 -4 4Z'};
const red=k=>k=='h'||k=='d';
const pip=(k,x,y,s,f)=>`<path transform="translate(${x} ${y}) rotate(${f?180:0}) scale(${s})" d="${SU[k]}" fill="url(#${red(k)?'red':'blk'})"/>`;
const rows4=[62,152,242,332],L=88,R=192;
const lay={2:[[140,62],[140,332]],5:[[L,62],[R,62],[140,197],[L,332],[R,332]],7:[[L,62],[R,62],[140,130],[L,197],[R,197],[L,332],[R,332]],9:[...rows4.flatMap(y=>[[L,y],[R,y]]),[140,197]],10:[...rows4.flatMap(y=>[[L,y],[R,y]]),[140,107],[140,287]]};
const blank=`<rect width="280" height="392" rx="20" fill="url(#paper)"/><rect width="280" height="392" rx="20" filter="url(#fibre)" opacity=".5"/><rect x="1.5" y="1.5" width="277" height="389" rx="19" fill="none" stroke="#a98f62" stroke-width="3"/><rect x="9" y="9" width="262" height="374" rx="13" fill="none" stroke="#c9b68c" stroke-width="1.6"/>`;
const face=(r,k,img)=>{const c=`<g fill="${red(k)?'#a3171a':'#1d1512'}"><text x="35" y="64" text-anchor="middle" font-size="${r=='10'?56:62}" letter-spacing="${r=='10'?-3:0}" class="t">${r}</text></g>`+pip(k,35,94,.56);
 let m=r=='A'?pip(k,140,196,2.7)+`<path transform="translate(140 196) scale(2.7)" d="M-22 -10C-22 -20 -12 -24 -7 -17" fill="none" stroke="#fff" stroke-opacity=".28" stroke-width="4" stroke-linecap="round"/>`:img?`<image href="${b64(img)}" x="61" y="69" width="158" height="254" preserveAspectRatio="none"/>`:lay[r].map(([x,y])=>pip(k,x,y,.74,y>200)).join('');
 return blank+m+c+`<g transform="rotate(180 140 196)">${c}</g>`};
let fl='';for(let i=0;i<8;i++){const a=(i*45-22.5)*Math.PI/180,b=(i*45+22.5)*Math.PI/180;fl+=(i?'':`M${46*Math.cos(a)} ${46*Math.sin(a)}`)+`A17.9 17.9 0 0 1 ${46*Math.cos(b)} ${46*Math.sin(b)}`}
let hatch='';for(let i=-14;i<28;i++)hatch+=`M${i*26} 30L${i*26+260} 362M${i*26} 362L${i*26+260} 30`;
const back=`<rect width="280" height="392" rx="20" fill="url(#paper)"/><rect x="1" y="1" width="278" height="390" rx="19" fill="none" stroke="#a98f62" stroke-width="2.4"/><rect x="13" y="13" width="254" height="366" rx="10" fill="url(#wine)"/><g clip-path="url(#bk)"><path d="${hatch}" stroke="#c79a56" stroke-opacity=".3" stroke-width="1.3" fill="none"/></g><g fill="none" stroke="url(#gold)"><rect x="22" y="22" width="236" height="348" rx="6" stroke-width="3.6"/><rect x="30" y="30" width="220" height="332" rx="2" stroke-width="1.6"/><g transform="translate(140 196)"><circle r="82" fill="#5a0f10" stroke="none"/><circle r="75" stroke-width="3"/><path d="${fl}Z" stroke-width="3.6"/><circle r="24" stroke-width="3.4"/></g></g><g transform="translate(140 196)" fill="url(#gold)"><circle r="8.5"/>${[...Array(16)].map((_,i)=>`<circle cx="${91*Math.cos(i*Math.PI/8)}" cy="${91*Math.sin(i*Math.PI/8)}" r="3.8"/>`).join('')}</g>`;
const put=(x,y,w,g,rot=0,sh=1)=>`<g filter="url(#${sh?'sh':'sh2'})"><g transform="translate(${x} ${y}) rotate(${rot}) scale(${w/280}) translate(-140 -196)">${g}</g></g>`; // x,y: its middle
const st=(h,extra)=>`<rect x="${90-h}" y="${472-h}" width="${820+2*h}" height="${2*h}" rx="${h}" ${extra}/>`;
let s=`<svg xmlns="http://www.w3.org/2000/svg" width="1000" height="1000" viewBox="0 0 1000 1000"><defs><style>.t{font-family:A;font-weight:600}</style>
<linearGradient id="paper" x1="0" y1="0" x2=".5" y2="1"><stop offset="0" stop-color="#fff8e6"/><stop offset="1" stop-color="#eedfbd"/></linearGradient>
<linearGradient id="red" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#c62524"/><stop offset="1" stop-color="#8c1013"/></linearGradient>
<linearGradient id="blk" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#3a2d28"/><stop offset="1" stop-color="#120c0a"/></linearGradient>
<radialGradient id="wine" cx=".5" cy=".45" r=".75"><stop offset="0" stop-color="#7d1819"/><stop offset="1" stop-color="#430a0c"/></radialGradient>
<linearGradient id="gold" gradientUnits="userSpaceOnUse" x1="-100" y1="-100" x2="260" y2="380"><stop offset="0" stop-color="#f3d58c"/><stop offset=".35" stop-color="#b58a43"/><stop offset=".6" stop-color="#f0d088"/><stop offset="1" stop-color="#a27835"/></linearGradient>
<radialGradient id="felt" gradientUnits="userSpaceOnUse" cx="500" cy="440" r="620"><stop offset="0" stop-color="#35906a"/><stop offset=".55" stop-color="#1f6647"/><stop offset="1" stop-color="#0c3323"/></radialGradient>
<radialGradient id="lamp" gradientUnits="userSpaceOnUse" cx="500" cy="420" r="560"><stop offset="0" stop-color="#ffe9b0" stop-opacity=".20"/><stop offset="1" stop-color="#ffe9b0" stop-opacity="0"/></radialGradient>
<radialGradient id="vig" gradientUnits="userSpaceOnUse" cx="500" cy="500" r="760"><stop offset=".6" stop-color="#000" stop-opacity="0"/><stop offset="1" stop-color="#000" stop-opacity=".6"/></radialGradient>
<clipPath id="bk"><rect x="31" y="31" width="218" height="330"/></clipPath><clipPath id="fc">${st(323,'')}</clipPath>
<clipPath id="ring"><path clip-rule="evenodd" d="M${90} 85H910A387 387 0 0 1 910 859H90A387 387 0 0 1 90 85ZM90 149A323 323 0 0 0 90 795H910A323 323 0 0 0 910 149Z"/></clipPath>
<filter color-interpolation-filters="sRGB" id="fibre" x="0" y="0" width="1" height="1"><feTurbulence type="fractalNoise" baseFrequency=".05 .5" numOctaves="3" seed="4"/><feColorMatrix values="0 0 0 0 .55  0 0 0 0 .42  0 0 0 0 .22  .55 0 0 0 -.2"/><feComposite in2="SourceGraphic" operator="in"/></filter>
<filter color-interpolation-filters="sRGB" id="wood" x="0" y="0" width="1" height="1"><feTurbulence type="fractalNoise" baseFrequency=".0035 .11" numOctaves="5" seed="11"/><feColorMatrix values="1.5 0 0 0 -.2  1.02 0 0 0 -.2  .62 0 0 0 -.17  0 0 0 0 1"/></filter>
<filter color-interpolation-filters="sRGB" id="floor" x="0" y="0" width="1" height="1"><feTurbulence type="fractalNoise" baseFrequency=".09 .003" numOctaves="4" seed="3"/><feColorMatrix values=".16 0 0 0 0  .09 0 0 0 0  .055 0 0 0 0  0 0 0 0 1"/></filter>
<filter color-interpolation-filters="sRGB" id="sweep" x="0" y="0" width="1" height="1"><feTurbulence type="fractalNoise" baseFrequency=".002 .03" numOctaves="4" seed="8" result="n"/><feTurbulence type="fractalNoise" baseFrequency=".0035" numOctaves="2" seed="21" result="w"/><feDisplacementMap in="n" in2="w" scale="340" xChannelSelector="R" yChannelSelector="G"/><feColorMatrix values="0 0 0 0 .62  0 0 0 0 1  0 0 0 0 .76  2.6 0 0 0 -1.15"/></filter>
<filter color-interpolation-filters="sRGB" id="nap" x="0" y="0" width="1" height="1"><feTurbulence type="fractalNoise" baseFrequency=".75" numOctaves="3" seed="5"/><feColorMatrix values="0 0 0 0 0  0 0 0 0 .08  0 0 0 0 .04  1.5 0 0 0 -.62"/></filter>
<filter color-interpolation-filters="sRGB" id="sh" x="-.3" y="-.3" width="1.6" height="1.7"><feDropShadow dx="0" dy="7" stdDeviation="8" flood-color="#000" flood-opacity=".55"/></filter>
<filter color-interpolation-filters="sRGB" id="sh2" x="-.2" y="-.2" width="1.4" height="1.4"><feDropShadow dx="0" dy="1.5" stdDeviation="2" flood-color="#000" flood-opacity=".5"/></filter>
<filter color-interpolation-filters="sRGB" id="b4" x="-.1" y="-.1" width="1.2" height="1.2"><feGaussianBlur stdDeviation="5"/></filter><filter color-interpolation-filters="sRGB" id="b14" x="-.1" y="-.1" width="1.2" height="1.2"><feGaussianBlur stdDeviation="16"/></filter></defs>
<rect x="-300" y="-300" width="1600" height="1600" filter="url(#floor)"/><g filter="url(#b14)">${st(392,'fill="none" stroke="#000" stroke-width="46" opacity=".8"')}</g>
<g clip-path="url(#ring)"><rect x="-300" y="60" width="1600" height="830" filter="url(#wood)"/>
<g filter="url(#b4)">${st(386,'fill="none" stroke="#160802" stroke-width="22" opacity=".85"')}${st(365,'fill="none" stroke="#ffcf94" stroke-width="12" opacity=".5"')}${st(328,'fill="none" stroke="#1a0a03" stroke-width="26" opacity=".7"')}</g></g>
${st(323,'fill="url(#felt)"')}<g clip-path="url(#fc)"><rect x="-400" y="-300" width="1800" height="1600" filter="url(#sweep)" opacity=".17"/><rect x="-300" y="-300" width="1600" height="1600" filter="url(#nap)" opacity=".4"/><rect x="-300" y="-300" width="1600" height="1600" fill="url(#lamp)"/>
<g filter="url(#b14)">${st(325,'fill="none" stroke="#02140c" stroke-width="46" opacity=".75"')}</g></g>
${st(322,'fill="none" stroke="url(#gold)" stroke-width="5"')}${st(249,'fill="none" stroke="#cfeac8" stroke-opacity=".42" stroke-width="3.4"')}${st(241,'fill="none" stroke="#cfeac8" stroke-opacity=".25" stroke-width="1.5"')}`;
for(const x of [382,500,618])s+=put(x,212,108,back);
s+=put(382,123,108,face('A','h'))+put(500,123,108,face('9','d'))+put(618,123,108,face('J','h','court_jack_hearts.png'));
for(let i=3;i>=0;i--)s+=put(387+i*1.6,466+i*2.4,129,back,0,i==3);
s+=put(608,468,129,blank,-6)+put(614,470,129,blank,4.5,0)+put(611,466,129,blank,-3,0)+put(614,466,129,face('2','s'),1.5);
for(const x of [495,600,706])s+=put(x,724,97,back);
s+=put(495,646,97,face('10','h'))+put(600,646,97,face('5','s'))+put(706,646,97,face('J','c','court_jack_clubs.png'));
s+=put(342,912,146,face('7','d'),-4)+put(500,908,146,face('10','c'))+put(658,912,146,face('Q','h','court_queen_hearts.png'),4);
s+=`<rect x="-300" y="-300" width="1600" height="1600" fill="url(#vig)"/></svg>`;
const page=(b,f)=>fs.writeFileSync(__dirname+"/"+f,`<meta charset=utf8><style>@font-face{font-family:A;src:url(../../../Assets/Palace/Fonts/Alegreya.ttf);font-weight:400 900}body{margin:0}svg{display:block}</style>${b}`);
page(s,"logo.html");
page(s.replace("viewBox=\"0 0 1000 1000\"","viewBox=\"-250 -250 1500 1500\""),"wide.html");
page(`<div style="width:953px;height:953px;margin:23.5px;border-radius:186px;overflow:hidden;position:absolute"><div style="margin:-23.5px">${s}</div></div><div style="position:absolute;left:23.5px;top:23.5px;width:953px;height:953px;border-radius:186px;box-sizing:border-box;border:10px solid #E8C05A"></div>`,"tile.html");
