function nebula(A) {
  'use strict'
  const doc = document, html = doc.documentElement
  if (doc.getElementById('nebula-stage') || !doc.body) return
  const make = (kind, cl, into) => {
    const node = doc.createElement(kind)
    if (cl) node.className = 'nb-' + cl
    into.append(node)
    return node
  }
  const stage = make('div', '', doc.body)
  stage.id = 'nebula-stage'
  stage.setAttribute('aria-hidden','true')
  const grid = make('div','grid',stage)
  const seal = make('div','seal',stage)
  const ghost = make('img','',seal)
  ghost.src = A.seal
  const film = make('video','',seal)
  film.muted = film.playsInline = true
  film.preload = 'auto'
  const ring = make('div','ticks',seal)
  let ticks = ''
  for (let i=0; i<120; i++) {
    const major=i%10===0
    ticks += '<path transform="rotate('+ (i*3) +')" stroke="'+(major?'#505050':'#282828')+'" stroke-width="1.35" d="M0 -612V-'+(major?632:624)+'"/>'
  }
  ring.innerHTML = '<svg viewBox="-640 -640 1280 1280" xmlns="http://www.w3.org/2000/svg">'+ticks+'</svg>'
  const log = make('canvas','log',stage)
  const hud = make('div','hud',stage)
  const corners = [0,1,2,3].map(i => {
    const c = make('i','notch',hud)
    c.style.transform = 'scale('+(i%2?-1:1)+','+(i>1?-1:1)+')'
    return c
  })
  const nw = make('div','tag',hud)
  nw.textContent = A.log[0][1]+'\nTERMINAL 09 .... ONLINE'
  const ne = make('div','tag',hud)
  ne.classList.add('nb-e')
  const foot = make('div','tag',hud)
  foot.classList.add('nb-foot')
  foot.textContent = 'NOS MUNDUM CREAVIMUS'
  const title = make('canvas','title',stage)
  title.width=1440; title.height=236
  const ink=title.getContext('2d'), ctx=log.getContext('2d')
  const type=new Image(), halo=new Image()
  type.src=A.type; halo.src=A.halo
  const clamp = x => Math.max(0,Math.min(1,x))
  const smooth = x => (x=clamp(x), x*x*(3-2*x))
  const mix = (a,b,f) => a+(b-a)*f
  const px = x => x.toFixed(2)+'px'
  const two = x => String(Math.floor(x)).padStart(2,'0')
  const chatSelector = '[data-conversation-content][data-conversation-variant="main"]'
  const phase = s => { html.dataset.nebula=s }
  let w=0, h=0, chat, seat, hero, started, raf, timer, timeout, cover
  let epoch=0, pauseAt=0,  busy=false, dirty=true, lastMain=0, lastStamp=''
  let priorDraw=0, useLoop=null, lastTelemetry=-1, subtitlePx=22
  const invalidate=()=>{
    dirty=true
    if (!busy && !doc.hidden && stage.isConnected) wake()
  }
  const ro=new ResizeObserver(invalidate)
  const observe = () => {
    const panel=doc.querySelector(chatSelector)
    const holder=panel?.querySelector('[data-composer-seat]')
    const empty=panel?.dataset.contentPhase==='hero'
    if (chat===panel && seat===holder && hero===empty) return
    ro.disconnect()
    chat=panel; seat=holder; hero=empty
    if(chat) ro.observe(chat)
    if(seat) ro.observe(seat)
    dirty=true
  }
  // Only structural changes can replace the conversation panel. Streaming
  // message text never enters the animator or gets written to disk.
  const mo=new MutationObserver(records=>{
    if (!chat?.isConnected || !seat?.isConnected ||
        records.some(r=>r.attributeName==='data-content-phase' || r.attributeName==='data-windows-titlebar')) {
      observe()
      invalidate()
    }
  })
  function geometry(width,height) {
    const s=height/1080, x=width/2
    const u=Math.max(.001,Math.min(s+Math.max(0,.74-s)*(1-smooth((width/height-1.23)/.51)),width/864,height/760))
    const compact=1-smooth((width/u-1220)/290)
    const y=height/2+19*compact*u, progress=height-128*compact*u
    const space=(a,b)=>Math.hypot(Math.max(0,a),Math.max(0,b))-5*u
    const available=Math.min(space(x-368*u,y-234*u),space(x-396*u,height-152*u-y),progress-64*u-y)
    const scale=Math.max(.001,Math.min(s,width/1250,available/476))
    return {x,y,u,progress,scale}
  }
  let origin
  function layout(f) {
    const bar=html.hasAttribute('data-windows-titlebar') ?
      (parseFloat(getComputedStyle(html).getPropertyValue('--dsh-windows-titlebar-height'))||40) : 0
    const fullW=Math.max(innerWidth,1), fullH=Math.max(1,innerHeight-bar)
    const box=chat?.getBoundingClientRect()
    const hasBox=box?.width>4 && box.height>4
    const left=hasBox?box.left*f:0, top=hasBox?mix(bar,box.top,f):bar
    w=hasBox?mix(fullW,box.width,f):fullW
    h=hasBox?mix(fullH,box.height,f):fullH
    origin=geometry(fullW,fullH)
    const size=mix(origin.scale*960,Math.min(h*1.093,w*1.13),f)
    Object.assign(stage.style, {left:px(left),top:px(top),width:px(w),height:px(h)})
    stage.style.setProperty('--g',px(Math.max(24,Math.min(52,Math.min(w/34,h/27)))))
    Object.assign(seal.style,{width:px(size),height:px(size),top:px(mix(origin.y,h/2,f))})
    const unit=Math.max(.45,Math.min(w/1200,h/800,1.4))
    const m=Math.max(10,Math.min(36*unit,w/25,h/23)), arm=70*unit
    corners.forEach((c,i)=>{
      Object.assign(c.style,{width:px(arm),height:px(arm),borderWidth:(unit>=.9?2:1)+'px 0 0 '+(unit>=.9?2:1)+'px'})
      c.style[i%2?'right':'left']=px(m)
      c.style[i>1?'bottom':'top']=px(m)
    })
    const font=Math.max(9,Math.min(17*h/1080,17*w/1450,19))
    const inset=m*2
    hud.style.fontSize=px(font)
    nw.style.left=ne.style.right=foot.style.right=px(inset)
    nw.style.top=ne.style.top=foot.style.bottom=px(inset*.89)
    ne.style.display=w>font*27+inset*2?'block':'none'
    nw.style.display=foot.style.display=h>225 && w>font*16+inset*2?'block':'none'
    // Reserve the actual occupied area, including multi-line drafts and the
    // native project selector. The line of type never pushes controls down.
    const occupied=seat?.getBoundingClientRect()
    const ceiling=(h>225?inset*.89+font*2.82:m)+10
    const bottom=hero && occupied?.height ? occupied.top-top-16 : h*.55
    const room=bottom-ceiling
    const bright=hero && room>=Math.min(58,.137*w) && h>240
    const span=Math.max(1,Math.min(w*(w<750 ? .917 : .797),h*1.55,bright?room*6.08:Infinity,1680))
    const pos=bright?ceiling+room*.5:h*.47
    const letterSize=Math.min(38,Math.max(22,Math.round(10.5*1440/span)))
    if (letterSize!==subtitlePx) { subtitlePx=letterSize; lastStamp='' }
    title.style.width=px(span)
    title.style.top=px(pos)
    title.style.opacity=busy?'0':bright?'.96':'.074'
    hud.style.opacity=busy?'0':hero ? '.76' : '.32'
    seal.style.opacity=String(mix(1,hero?1:.75,f))
    if(f<1) {
      const ratio=Math.min(2,devicePixelRatio,2800/fullW,1900/fullH)
      const cw=Math.round(fullW*ratio),ch=Math.round(fullH*ratio)
      if(log.width!==cw || log.height!==ch) {log.width=cw; log.height=ch}
      ctx.setTransform(ratio,0,0,ratio,0,0)
    }
    dirty=false
  }
  function drawIntro(t) {
    const {x,y,u,progress,scale:s}=origin
    const c=ctx, W=w/u, H=h/u
    c.clearRect(0,0,w,h)
    c.save()
    c.scale(u,u)
    c.textBaseline='top'
    c.font='17px Consolas,monospace'
    const line=(a,b,d,e,width,color)=>{
      c.beginPath(); c.strokeStyle=color; c.lineWidth=width
      c.moveTo(a,b); c.lineTo(d,e); c.stroke()
    }
    const len=70*(1-Math.pow(1-clamp((t-.1)/.6),3))
    if(len>0) for(const dx of [-1,1]) for(const dy of [-1,1]) {
      const l=dx>0?36:W-36, b=dy>0?36:H-36
      line(l,b,l+len*dx,b,2,'#ddd'); line(l,b,l,b+len*dy,2,'#ddd')
      c.fillStyle='#ddd'; c.fillRect(l+dx*8-2,b+dy*8-2,5,5)
    }
    for(const [i,[at,txt]] of A.log.entries()) {
      const f=clamp((t-at)/.25)
      c.fillStyle=txt.includes('OK')?'#ebebeb':'#d2d2d2'
      if(f>0)c.fillText(txt.slice(0,Math.floor(txt.length*f))+(f<1?'_':''),72,64+24*i)
    }
    c.textAlign='right'; c.fillStyle='#bebebe'
    if(t>.4) [
      'T+ 00:'+two(t)+'.'+two(t*100%100),
      'LAT '+(23.4+.013*t).toFixed(4).padStart(8,'0')+'  LON '+(113.27+.021*t).toFixed(4),
      'FREQ '+(432+6*Math.sin(t*3)).toFixed(3)+' MHz',
      'SIG  '+'|'.repeat(6+Math.floor(6*Math.abs(Math.sin(t*5))))
    ].forEach((v,i)=>c.fillText(v,W-72,64+i*24))
    c.textAlign='left'
    if(t>.6) {
      let seed=1+Math.floor(t*15)
      for(let i=0;i<4;i++) {
        const v=Array.from({length:6},()=>((seed=16807*seed%2147483647)&65535).toString(16).padStart(4,'0')).join(' ')
        c.fillStyle='hsl(0 0% '+(35+10*i)+'%)'; c.fillText(v.toUpperCase(),72,H-140+i*22)
      }
      c.fillStyle='#aaa'
      for(let i=0;i<24;i++)c.fillRect(W-72-(24-i)*12,H-50,7,-6-46*Math.abs(Math.sin(t*4.3+i*.7)*Math.sin(t*1.7+i*.33)))
    }
    if(t>.3) {
      const p=smooth((t-.3)/3.7), yy=progress/u-34
      c.fillStyle='#3c3c3c';c.fillRect(W/2-200,yy-1,400,3)
      c.fillStyle='#f0f0f0';c.fillRect(W/2-200,yy-2,400*p,5)
      c.font='bold 19px Consolas,monospace'
      if(t<4.1 || t>4.6 || Math.floor(t*6)%2)c.fillText(t>4.1?'SYSTEM ONLINE':'INITIALIZING',W/2-200,yy-28)
      c.textAlign='right';c.fillText(Math.floor(p*100)+'%',W/2+200,yy-28)
    }
    c.restore()
    const run=x-567*s
    if(run<2 || t<.9)return
    for(const dir of [-1,1]) {
      const start=x+dir*497*s
      for(let i=0;i<3;i++) {
        const span=run*smooth((t-.9-i*.15)/.9)*[1,.66,.38][i]
        const end=start+dir*span
        if(span<=0)continue
        if(i) {
          for(const d of [-1,1]) {
            const yy=y+16*i*d*s, color=i===1?'#bbb':'#888'
            line(start,yy,end,yy,Math.max(.7,s),color)
            c.fillStyle=color;c.beginPath();c.arc(end,yy,2.3*s,0,Math.PI*2);c.fill()
          }
        } else {
          line(start,y,end,y,3*s,'#fff')
          for(let k=1;k*48*s<span-20*s;k++) {
            const xx=start+dir*k*48*s
            for(const dy of [-1,1])line(xx,y+3*s*dy,xx,y+(k%4?7:13)*s*dy,Math.max(.75,s),'#999')
          }
          c.save();c.translate(end,y);c.rotate(Math.PI/4)
          c.fillStyle='black';c.fillRect(-5*s,-5*s,10*s,10*s)
          c.strokeStyle='white';c.strokeRect(-5*s,-5*s,10*s,10*s);c.restore()
          if(t>3.3 && t<4.1) {
            const q=smooth((t-3.3)/.8), xx=start+dir*run*q
            c.save();c.shadowColor='white';c.shadowBlur=9;c.globalAlpha=Math.sin(q*Math.PI)
            line(xx-dir*90*s,y,xx,y,s*5,'white');c.restore()
          }
        }
      }
    }
  }

  function wallpaper(elapsed) {
    if(!type.naturalWidth || !halo.naturalWidth)return
    const t=elapsed%A.loop, frame=Math.floor(t*30), tenth=Math.floor(elapsed*10)
    if(tenth!==lastTelemetry) {
      const secs=tenth/10
      ne.textContent='UPTIME '+two(secs/60%100)+':'+two(secs%60)+'.'+tenth%10+
        '\nFREQ '+(432+4*Math.sin(2*Math.PI*t/A.loop)).toFixed(3)+' MHz'
      lastTelemetry=tenth
    }
    const del=t>=A.erase
    const n=del?Math.max(0,A.text.length-Math.floor((t-A.erase)/A.step)):A.times.filter(tm=>tm<=t).length
    const ns=Math.min(A.sub.length,Math.max(0,del?A.sub.length-Math.floor((t-A.erase)/.012):Math.floor((t-A.sub0)/.028)+1))
    const typing=(t>=A.times[0]&&t<A.typed) || (del && n>0)
    const cursor=typing || Math.floor(t*2.2)%2===0
    const glitch=Math.abs(t-A.typed)<.07 || Math.abs(t-A.erase)<.05
    const stamp=[n,ns,cursor,glitch||(!del && n>0 && t-A.times[n-1]<.35)?frame:'-'].join('/')
    if(stamp===lastStamp)return
    lastStamp=stamp
    const c=ink, xx=720-A.width/2, yy=68
    c.clearRect(0,0,1440,236)
    c.fillStyle='#464646'
    for(const y of [16,220]){
      c.fillStyle='#464646'; c.fillRect(20,y,1400,1.6)
      c.fillStyle='#a0a0a0';for(const x of [20,1420])c.fillRect(x-2,y-2,5,5)
    }
    const bx=n<A.x.length?A.x[n]:A.width+15
    if(n) {
      const crop=40+bx-7
      c.save(); c.globalAlpha=.55
      c.drawImage(halo,0,0,crop,146,xx-40,yy-40,crop,146)
      for(let i=n-1; !del && i>=0 && t-A.times[i]<.35; i--) {
        const start=40+A.x[i]-7, len=(A.x[i+1]??(A.width+15))-A.x[i]
        c.globalAlpha=1-(t-A.times[i])/.35
        c.drawImage(halo,start,0,len,146,xx+A.x[i]-7,yy-40,len,146)
      }
      c.restore()
      c.drawImage(type,0,0,crop,146,xx-40,yy-40,crop,146)
    }
    if(cursor) {
      c.save();c.fillStyle='#ebebeb';c.shadowColor='#aaa';c.shadowBlur=14
      c.fillRect(xx+bx,yy,28,66);c.restore()
    }
    if(ns) {
      c.font=subtitlePx+'px Consolas,monospace'; c.textBaseline='middle'; c.fillStyle='#aaa'
      c.fillText(A.sub.slice(0,ns),720-c.measureText(A.sub).width/2,176)
    }
    if(glitch) {
      for(let i=0;i<6;i++) {
        const y=34+(i*37+frame*23)%161, height=3+(frame+i*7)%12, offset=Math.sin(frame*3+i*7)*24
        c.drawImage(title,0,y,1440,height,offset,y,1440,height)
      }
    }
  }
  function release() {
    clearTimeout(timeout)
    cover?.remove()
    doc.removeEventListener('keydown',skip,true)
    film.pause()
    film.removeAttribute('src')
    film.load()
    film.remove()
    log.remove()
    // Discard the large source and backing store once the handoff has finished.
    log.width=log.height=1
    A.video=null
  }
  function fail(err) {
    cancelAnimationFrame(raf); clearTimeout(timer)
    mo.disconnect(); ro.disconnect(); release()
    delete html.dataset.nebula
    stage.remove()
    console.warn('[nebula-live] Standard interface restored.',err)
  }
  function skip(e) {
    if(e?.type==='keydown' && e.key!=='Escape')return
    if(!busy)return
    e?.stopImmediatePropagation(); e?.preventDefault()
    endIntro(performance.now(),true)
  }
  function endIntro(now,fast) {
    if(!busy)return
    busy=false
    release()
    observe()
    layout(1)
    epoch=now
    lastStamp=''
    if(fast) {
      ghost.style.opacity=ring.style.opacity=grid.style.opacity='1'
      phase('compose')
      epoch-=510
    } else phase('reveal')
    pauseAt=doc.hidden?now:0
    wallpaper(0)
    if(!doc.hidden) wake()
  }
  function ambient(now) {
    if(now-lastMain>1200) {
      observe()
      lastMain=now
    }
    if(dirty)layout(1)
    const elapsed=(now-epoch)/1000
    if(html.dataset.nebula==='reveal' && elapsed>=.5)phase('compose')
    if(html.dataset.nebula==='compose' && elapsed>=1.13)phase('live')
    if(useLoop!==!!chat) {
      useLoop=!!chat
      stage.style.visibility=useLoop?'visible':'hidden'
      stage.toggleAttribute('data-paused',!useLoop)
    }
    if(!useLoop && elapsed>1.2) return 350
    if(!chat || chat.clientWidth===0 || chat.clientHeight===0) return 70
    wallpaper(elapsed)
    const t=elapsed%A.loop
    return (t>.8 && t<A.sub0+1.09) || (t>9.5 && t<10.59) ? 23 : 78
  }
  function transition(now) {
    if(!started && film.ended)started=now
    if(!started) {
      if(dirty)layout(0)
      if(film.currentTime>.01 && now-priorDraw>25) {
        priorDraw=now
        grid.style.opacity=String(1-(1-clamp(film.currentTime/1.2))**3)
        drawIntro(film.currentTime)
      }
      return
    }
    const v=clamp((now-started)/1080), f=smooth(v)
    if(html.dataset.nebula==='boot')phase('morph')
    if(v>=1) { endIntro(now,false);return }
    layout(f)
    // The square video and the wallpaper use the same radial coordinates.
    // Both stay registered while the central DSH wordmark falls away.
    film.style.opacity=String((1-f)**2)
    ghost.style.opacity=String(f)
    log.style.opacity=String(1-smooth(v/.52))
    ring.style.opacity=String(smooth((v-.14)/.78))
    hud.style.opacity=String((hero ? .76 : .32)*smooth((v-.25)/.72))
    if(v>.62 && html.dataset.nebula==='morph')phase('shell')
  }
  function update(now) {
    if(doc.hidden || !stage.isConnected)return
    try {
      if(busy) {
        transition(now)
        if(busy)raf=requestAnimationFrame(update)
      } else {
        const wait=ambient(now)
        timer=setTimeout(()=>{raf=requestAnimationFrame(update)},wait)
      }
    } catch(err) {fail(err)}
  }
  function wake() {
    if(!stage.isConnected || doc.hidden)return
    cancelAnimationFrame(raf); clearTimeout(timer)
    raf=requestAnimationFrame(update)
  }
  function visibility() {
    if(!stage.isConnected)return
    if(doc.hidden) {
      pauseAt=performance.now()
      if(busy) film.pause()
      clearTimeout(timer);cancelAnimationFrame(raf)
      stage.setAttribute('data-paused','')
    } else {
      if(pauseAt) {
        const diff=performance.now()-pauseAt
        if(started)started+=diff
        if(!busy)epoch+=diff
        pauseAt=0
      }
      if(busy&&!started)film.play().catch(()=>skip())
      stage.removeAttribute('data-paused')
      dirty=true;wake()
    }
  }
  try {
    if(!ctx || !ink) throw new Error('Canvas unavailable')
    observe()
    mo.observe(doc.body,{subtree:true,childList:true,attributes:true,attributeFilter:['data-content-phase']})
    mo.observe(html,{attributes:true,attributeFilter:['data-windows-titlebar']})
    window.addEventListener('resize',invalidate,{passive:true})
    doc.addEventListener('visibilitychange',visibility)
    doc.addEventListener('keydown',skip,true)
    cover=make('div','',doc.body)
    cover.id='nebula-skip'
    cover.setAttribute('aria-hidden','true')
    cover.addEventListener('click',skip)
    busy=true
    phase('boot')
    layout(0)
    ghost.style.opacity=ring.style.opacity=grid.style.opacity=hud.style.opacity=title.style.opacity='0'
    timeout=setTimeout(()=>skip(),10000)
    film.addEventListener('error',()=>skip(),{once:true})
    film.src=A.video
    film.play().catch(()=>skip())
    wake()
  } catch(err) {fail(err)}
}
