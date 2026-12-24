const {chromium}=require('playwright');const fs=require('fs');
const setup=()=>{
  const ph=document.querySelector('.thg').closest('.phone'),H=ph.offsetHeight;
  document.body.innerHTML='';document.body.style.cssText=`width:432px;height:${H+32}px;padding:0;margin:0;display:block;position:relative;overflow:hidden`;
  ph.style.cssText=`position:absolute;left:16px;top:16px;width:400px;margin:0;height:${H}px`;document.body.append(ph);
  const pv=ph.querySelector('.pv2'),wc=pv.querySelector('.wc'),old=pv.querySelector('.pvadd');
  const P=pv.getBoundingClientRect(),O=old.getBoundingClientRect(),cardH=wc.offsetHeight,W0=O.width,top=O.top-P.top,H0=P.height,H1=cardH+28;
  old.remove();pv.style.position='relative';pv.style.overflow='hidden';wc.style.position='relative';
  const glow=document.createElement('div');glow.style.cssText='position:absolute;inset:14px 14px auto 14px;border-radius:24px;box-sizing:border-box';glow.style.height=cardH+'px';pv.prepend(glow);
  const bt=document.createElement('div');bt.style.cssText=`position:absolute;left:50%;top:${top}px;height:44px;border-radius:22px;overflow:hidden;font-weight:750;font-size:15px;box-shadow:0 2px 10px #3a2a2026`;pv.append(bt);
  const sv=(d,x)=>`<svg viewBox="0 0 24 24" width="20" height="20" style="position:absolute;top:12px;fill:none;stroke:currentColor;stroke-width:2.2;stroke-linecap:round;stroke-linejoin:round">${d}</svg>`;
  bt.innerHTML=`<div class="g">${sv('<path d="M12 5.5v13M5.5 12h13"/>')}</div><div class="g">${sv('<path pathLength="1" stroke-dasharray="1 2" d="M5.5 12.5l4 4 9-9"/>')}</div><div class="l">Додати на головний екран</div><div class="l">Додано</div>`;
  const [plus,chk,la,lb]=bt.children;for(const l of [la,lb])l.style.cssText='position:absolute;top:0;line-height:44px;white-space:nowrap';
  const wa=la.getBoundingClientRect().width,wb=lb.getBoundingClientRect().width,W1=wb+26+40;
  const scr=document.createElement('div');scr.style.cssText='position:absolute;inset:0;background:#0007;z-index:5';ph.append(scr);
  const sh=document.createElement('div');sh.style.cssText='position:absolute;left:10px;right:10px;bottom:12px;z-index:6;background:#F3F3F5;color:#1b1b1f;border-radius:28px;padding:22px 20px 18px;font-size:14px';
  sh.innerHTML='<div style="font-size:11px;font-weight:700;letter-spacing:.6px;color:#77777f;margin-bottom:8px">ВІКНО ANDROID</div><div style="font-size:19px;font-weight:700">Додати віджет?</div><div style="color:#55555c;margin:6px 0 16px;line-height:1.4">Світлограф хоче додати віджет на головний екран.</div><div style="height:96px;border-radius:18px;background:#E3E3E8;display:grid;place-items:center;margin-bottom:16px" class="mini"></div><div style="display:flex;gap:10px"><div style="flex:1;height:46px;border-radius:23px;background:#E3E3E8;display:grid;place-items:center;font-weight:650">Скасувати</div><div class="ok" style="flex:1;height:46px;border-radius:23px;background:#3D5AFE;color:#fff;display:grid;place-items:center;font-weight:650">Додати</div></div>';ph.append(sh);
  const mini=wc.cloneNode(true);mini.style.cssText='width:344px;zoom:.46';sh.querySelector('.mini').append(mini);
  const oR=sh.querySelector('.ok').getBoundingClientRect(),shH=sh.offsetHeight+30;
  const dot=document.createElement('div');dot.style.cssText='position:absolute;z-index:9;width:44px;height:44px;margin:-22px;border-radius:50%;background:#3a2a2055;border:2px solid #fff9';document.body.append(dot);
  const tag=document.createElement('div');tag.textContent='повільно ×0,4';tag.style.cssText='position:absolute;z-index:9;left:0;right:0;margin:auto;width:max-content;top:30px;background:#3A2A20;color:#FFF7F0;padding:7px 14px;border-radius:16px;font-size:13px;font-weight:650';document.body.append(tag);
  const spring=(t,k,z)=>{if(t<=0)return 0;const w=Math.sqrt(k);if(z>=1)return 1-Math.exp(-w*t)*(1+w*t);const d=w*Math.sqrt(1-z*z);return 1-Math.exp(-z*w*t)*(Math.cos(d*t)+z*w/d*Math.sin(d*t))};
  const mix=(a,b,p)=>a+(b-a)*p,c=x=>Math.max(0,Math.min(1,x));
  // s: seconds since the sheet opened (<0 = not yet); t: seconds since the widget was added (<0 = not yet)
  window.seek=({s,t,press,ok,dotA,slow})=>{
    const inn=spring(s,380,.9),out=t>=0?spring(t,500,1):0,v=c(inn)*(1-out);
    scr.style.opacity=v;sh.style.transform=`translateY(${(1-(inn-out))*shH}px)`;sh.style.visibility=inn-out<.002?'hidden':'visible';
    sh.querySelector('.ok').style.transform=`scale(${1-.05*ok})`;
    const m=spring(t-.18,380,.75),f=c(spring(t-.18,1200,1)),g=spring(t-1.35,300,.85),ge=c(spring(t-1.35,900,1));
    const w=mix(W0,W1,m);bt.style.width=w+'px';bt.style.marginLeft=-w/2+'px';
    bt.style.background=`color-mix(in srgb,var(--primary) ${f*100}%,#FFF8F2)`;bt.style.color='var(--onpc)';
    bt.style.transform=`scale(${(1-.05*press)*(1-.5*ge)})`;bt.style.opacity=1-ge;
    const x0=(w-(wa+26))/2,x1=(w-(wb+26))/2,ix=mix(x0,x1,c(m));
    plus.style.cssText=`position:absolute;left:${ix}px;top:0;width:20px;height:44px;transform:rotate(${90*f}deg) scale(${1-f});opacity:${1-f}`;
    chk.style.cssText=`position:absolute;left:${ix}px;top:0;opacity:${f>.02?1:0}`;
    chk.querySelector('path').style.strokeDashoffset=1-c((t-.28)/.25);
    la.style.left=x0+26+'px';la.style.opacity=c(1-2*f);lb.style.left=x1+26+'px';lb.style.opacity=c(2*f-1);
    // the widget lands: comes in slightly large, settles with a bounce, and sends one glow through the frame
    const L=t-.12,land=L<=0?0:Math.exp(-7*L)*Math.sin(15*L);wc.style.transform=`scale(${1+.05*land})`;
    const q=c((t-.2)/.7),e=1-(1-q)**3;glow.style.border=`${mix(3,1,e)}px solid #fff`;glow.style.transform=`scale(${1+.09*e},${1+.2*e})`;glow.style.opacity=q>0&&q<1?(1-q)*.95:0;
    pv.style.height=mix(H0,H1,g)+'px';
    const on=s<0?{x:O.left+O.width*.6,y:O.top+22}:{x:oR.left+oR.width/2,y:oR.top+oR.height/2};dot.style.left=on.x+'px';dot.style.top=on.y+'px';dot.style.opacity=dotA;tag.style.opacity=slow;
  };return H+32};
(async()=>{const b=await chromium.launch();const pg=await b.newPage({viewport:{width:1780,height:1000},deviceScaleFactor:2});
await pg.goto('file:///mnt/project-files/split-screen-renders/source.html');let h=await pg.evaluate(setup);h+=h%2;await pg.setViewportSize({width:432,height:h});
const FPS=60,END=10.5;let last='',buf;
const tap=(T,at)=>T<at-.18||T>at+.15?0:T<at?Math.min(1,(T-at+.18)/.08):1-(T-at)/.15;
for(let i=0;i<END*FPS;i++){const T=i/FPS;let st;
 if(T<4.7)st={s:Math.min(2,T-.85),t:Math.min(2.3,T-2.2),press:tap(T,.8),ok:tap(T,2.15),slow:0};
 else st={s:2,t:Math.min(2.3,(T-5.4)*.4),press:0,ok:tap(T,5.35),slow:1};
 st.s=Math.max(-1,st.s);st.t=Math.max(-1,st.t);st.dotA=Math.max(st.press,st.ok);
 const key=JSON.stringify(st);if(key!==last){await pg.evaluate(s=>seek(s),st);buf=await pg.screenshot({type:'jpeg',quality:93});last=key}
 fs.writeFileSync(`/tmp/fr/${String(i).padStart(4,'0')}.jpg`,buf)}
await b.close()})();
