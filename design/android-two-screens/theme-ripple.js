const {chromium}=require('playwright');const fs=require('fs');
const css=fs.readFileSync('/mnt/project-files/theme-renders/themes-source.html','utf8');
const map={onPrimary:'onp',onPc:'onpc',onSc:'onsc',scl:'card',sch:'high',schh:'hh',outline:'out',onEc:'onec'};
const vars=n=>css.match(new RegExp(`^\\.${n}\\{(.*)\\}`,'m'))[1].split(';').filter(Boolean).map(d=>{const i=d.indexOf(':'),k=d.slice(2,i);return[`--${map[k]??k}`,d.slice(i+1)]});
const themes={warm:vars('warm'),neon:vars('neon'),bluey:vars('bluey')};
const setup=themes=>{
  const src=document.querySelector('.thg').closest('.phone'),H=src.offsetHeight;
  document.body.innerHTML='';document.body.style.cssText=`width:432px;height:${H+32}px;padding:0;margin:0;display:block;position:relative;overflow:hidden`;
  const tileOf={warm:0,bluey:2,neon:3},L={};
  for(const n in themes){const p=src.cloneNode(true);p.style.cssText='position:absolute;left:16px;top:16px;width:400px;margin:0;color:var(--on)';
    themes[n].forEach(([k,v])=>p.style.setProperty(k,v));
    p.querySelectorAll('.tile').forEach((t,i)=>t.classList.toggle('sel',i===tileOf[n]));document.body.append(p);L[n]=p}
  const ring=document.createElement('div');ring.style.cssText='position:absolute;border-radius:50%;box-sizing:border-box';
  const clip=document.createElement('div');clip.style.cssText=`position:absolute;z-index:5;left:24px;top:24px;width:384px;height:${H-16}px;border-radius:28px;overflow:hidden`;clip.append(ring);document.body.append(clip);
  const dot=document.createElement('div');dot.style.cssText='position:absolute;z-index:9;width:44px;height:44px;margin:-22px;border-radius:50%;background:#8886;border:2px solid #fff9';document.body.append(dot);
  const tag=document.createElement('div');tag.textContent='повільно ×0,25';tag.style.cssText='position:absolute;z-index:9;left:0;right:0;margin:auto;width:max-content;top:30px;background:#3A2A20;color:#FFF7F0;padding:7px 14px;border-radius:16px;font-size:13px;font-weight:650';document.body.append(tag);
  const C={};for(const n in L){const r=L[n].querySelectorAll('.tile')[tileOf[n]].getBoundingClientRect();C[n]={x:r.left+r.width/2,y:r.top+r.height/2}}
  window.seek=({from,to,p,press,dotA,slow})=>{
    for(const n in L){L[n].style.zIndex=n===to?2:n===from?1:0;L[n].style.visibility=n===to||n===from?'visible':'hidden';L[n].style.clipPath='none';
      L[n].querySelectorAll('.tile').forEach((t,i)=>t.style.transform=i===tileOf[to]?`scale(${1-.06*press})`:'')}
    const c=C[to],R=Math.max(...[[16,16],[416,16],[16,H+16],[416,H+16]].map(([x,y])=>Math.hypot(x-c.x,y-c.y)))+30,r=R*p;
    if(p<1)L[to].style.clipPath=`circle(${r}px at ${c.x-16}px ${c.y-16}px)`;
    const col=L[to].style.getPropertyValue('--primary'),rr=r+10;
    ring.style.cssText+=`;left:${c.x-24-rr}px;top:${c.y-24-rr}px;width:${2*rr}px;height:${2*rr}px;border:20px solid color-mix(in srgb,${col} 45%,transparent);filter:blur(6px);opacity:${p<=0||p>=1?0:Math.min(1,p*8)*(1-p)}`;
    dot.style.left=c.x+'px';dot.style.top=c.y+'px';dot.style.opacity=dotA;tag.style.opacity=slow;
  };return H+32};
const bez=(x1,y1,x2,y2)=>x=>{let a=0,b=1,t=.5;const f=(t,p,q)=>3*(1-t)**2*t*p+3*(1-t)*t*t*q+t**3;for(let i=0;i<30;i++){t=(a+b)/2;f(t,x1,x2)<x?a=t:b=t}return f(t,y1,y2)};
const ease=bez(.35,0,.25,1);
(async()=>{const b=await chromium.launch();const pg=await b.newPage({viewport:{width:1780,height:1000},deviceScaleFactor:2});
await pg.goto('file:///mnt/project-files/split-screen-renders/source.html');let h=await pg.evaluate(setup,themes);h+=h%2;await pg.setViewportSize({width:432,height:h});
const FPS=60,END=9,D=.7;let last='',buf;
const ev=[{t:.8,to:'neon',k:1},{t:2.3,to:'bluey',k:1},{t:3.8,to:'warm',k:1},{t:5.5,to:'neon',k:.25}];
for(let i=0;i<END*FPS;i++){const T=i/FPS;let idx=-1;ev.forEach((v,j)=>{if(T>=v.t-.18)idx=j});
 const e=ev[Math.max(idx,0)],from=idx>0?ev[idx-1].to:'warm',x=Math.max(0,Math.min(1,(T-e.t)*e.k/D));
 const a=idx<0?0:T<e.t?Math.min(1,(T-e.t+.18)/.08):Math.max(0,1-(T-e.t)/.15);
 const st={from,to:e.to,p:ease(x)>.9995?1:ease(x),press:a,dotA:a,slow:T>5?Math.min(1,(T-5)/.2):0};
 const key=JSON.stringify(st);if(key!==last){await pg.evaluate(s=>seek(s),st);buf=await pg.screenshot({type:'jpeg',quality:93});last=key}
 fs.writeFileSync(`/tmp/fr/${String(i).padStart(4,'0')}.jpg`,buf)}
await b.close()})();
