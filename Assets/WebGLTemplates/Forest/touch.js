// The canvas keeps handling menu taps. Only the thumb controls own their pointers.
function installForestTouch(canvas){
  const coarse=matchMedia('(pointer:coarse)');
  let enabled=coarse.matches||new URLSearchParams(location.search).get('touch')==='1';
  const sheet=document.createElement('style');
  sheet.textContent=`
  body.touching #full{bottom:auto;top:max(8px,env(safe-area-inset-top));right:max(8px,env(safe-area-inset-right));opacity:.75}
  #pad{--u:clamp(42px,11vh,64px);--edge:max(12px,env(safe-area-inset-bottom));position:fixed;inset:0;pointer-events:none;z-index:4;user-select:none;-webkit-user-select:none;-webkit-touch-callout:none}
  #pad [hidden]{display:none}
  #pad button,#stick{position:absolute;pointer-events:auto;touch-action:none;border-radius:50%;border:1px solid #4a321e99;background:#fff5dbdb;color:#3e291c;box-shadow:0 2px 4px #38241026,inset 0 0 0 3px #fff5dc99,inset 0 0 0 4px #74462940}
  #pad button{width:var(--u);height:var(--u);padding:0;font:bold calc(var(--u)*.295) Georgia,serif;bottom:var(--edge);right:max(12px,env(safe-area-inset-right));-webkit-tap-highlight-color:transparent}
  #pad button.ink{background:#873c26e6;color:#fff7de}
  #pad button.down{transform:scale(.91);background:#412c22;color:white}
  #pad .up{bottom:calc(var(--edge) + var(--u)*1.19)}
  #pad .left{right:calc(max(12px,env(safe-area-inset-right)) + var(--u)*1.22)}
  #pad .side{bottom:42%;border-radius:8px;width:42px;height:40px;font-size:16px}
  #pad .lang{bottom:calc(42% + 48px);font-size:14px}
  #pad .word{width:calc(var(--u)*1.85);border-radius:35px}
  #stick{bottom:var(--edge);left:max(14px,env(safe-area-inset-left));width:calc(var(--u)*2.4);aspect-ratio:1;background:#f9efcf87}
  #stick:before,#stick:after{content:"";position:absolute;inset:12% 49.5%;background:#6543325e}
  #stick:after{transform:rotate(90deg)}
  #stick i{position:absolute;inset:29%;border-radius:50%;background:#593926dc;border:2px solid #fff5dd;box-shadow:0 2px 4px #422b2566;z-index:1}
  #pad .rotate{display:none}
  @media(orientation:portrait){#pad .rotate{display:block;position:absolute;top:12%;width:100%;text-align:center;color:#61422c;font:16px Georgia,serif}}
  `;
  document.head.append(sheet);
  const pad=document.createElement('div');
  pad.id='pad';pad.hidden=true;
  pad.innerHTML='<div class="rotate"></div><div id="stick"><i></i></div>';
  document.body.append(pad);
  const stick=pad.querySelector('#stick'),nub=stick.firstChild;
  const actions=[
    [4,'跳','Jump','up','156'],[5,'挥斧','Axe','left','16'],[6,'互动','Act','ink','15'],
    [7,'Ⅱ','Ⅱ','side','12345678'],[8,'EN','中','side lang','012345678'],
    [9,'继续','Next','ink word','2'],[10,'入画','Edit','word','4']
  ];
  let layout=-1,language=-1,stickId=null,dir=0,taps=0;
  const held=new Map();
  const keys=actions.map(([bit])=>{
    const b=document.createElement('button');pad.append(b);
    b.onpointerdown=e=>{
      if(e.button!==0)return;
      e.preventDefault();b.setPointerCapture(e.pointerId);
      held.set(e.pointerId,1<<bit);taps|=1<<bit;b.classList.add('down');
    };
    return b;
  });
  function release(e){
    if(e.pointerId===stickId){stickId=null;dir=0;nub.style.transform='';}
    held.delete(e.pointerId);
    e.target.classList.remove('down');
  }
  function clear(){
    held.clear();taps=dir=0;stickId=null;nub.style.transform='';
    keys.forEach(b=>b.classList.remove('down'));
  }
  function move(e){
    if(e.pointerId!==stickId)return;
    const r=stick.getBoundingClientRect(),x=e.clientX-r.left-r.width/2,y=e.clientY-r.top-r.height/2;
    const d=Math.hypot(x,y),k=Math.min(1,r.width*.31/(d||1));
    nub.style.transform='translate('+x*k+'px,'+y*k+'px)';
    dir=d<r.width*.095?0:(Math.abs(x)>d*.38?(x<0?2:8):0)|(Math.abs(y)>d*.38?(y<0?1:4):0);
  }
  stick.onpointerdown=e=>{
    if(stickId!==null)return;
    e.preventDefault();stickId=e.pointerId;stick.setPointerCapture(stickId);move(e);
  };
  stick.onpointermove=move;
  for(const type of ['pointerup','lostpointercapture','pointercancel'])pad.addEventListener(type,release);
  for(const type of ['touchstart','touchmove','touchend','touchcancel','contextmenu'])
    pad.addEventListener(type,e=>{e.stopPropagation();if(e.cancelable)e.preventDefault();},{passive:false});
  window.addEventListener('blur',clear);
  document.addEventListener('visibilitychange',clear);
  window.addEventListener('resize',clear);
  canvas.style.touchAction='none';
  window.addEventListener('pointerdown',e=>{if(e.pointerType==='touch')enabled=true;},true);
  canvas.forestReadTouch=(mode,zh)=>{
    if(!enabled)return 0;
    if(layout!==mode||language!==zh){
      if(layout!==mode)clear();
      layout=mode;language=zh;pad.hidden=false;document.body.classList.add('touching');
      stick.hidden=![1,3,5,6].includes(mode);
      pad.firstChild.textContent=zh?'横屏游玩效果更佳':'Rotate for landscape play';
      keys.forEach((b,i)=>{
        const [bit,cn,en,style,modes]=actions[i];
        b.hidden=!modes.includes(String(mode));b.className=style;
        if(bit===5&&mode===6)b.className='ink';
        b.textContent=bit===7&&(mode===4||mode===7)?'↩':bit===10&&mode===4?(zh?'入画 / 收起':'Edit'):zh?cn:en;
      });
    }
    let mask=dir|taps;taps=0;
    for(const key of held.values())mask|=key;
    return mask;
  };
}
