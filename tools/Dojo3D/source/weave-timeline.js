// One deterministic clock for the two review panes, the court and frame stepping.
function weaveTimeline(list,params,iai){
 const M=moonMotion,B=weaveBook,{moves,warnings}=B.decode(list);
 const {min,max,sqrt,abs}=Math,clamp=x=>max(0,min(1,x)),lerp=(a,b,t)=>a+(b-a)*t;
 const smooth=(x,a,b)=>{const f=clamp((x-a)/(b-a));return f*f*(3-2*f)};
 const joins={slash:.446,reverse:.682,rise:.449,cleave:.768,thrust:.406};
 const slices={slash:[.237,.438],reverse:[.455,.682],rise:[.24,.488],cleave:[.543,.713],thrust:[.26,.411]};
 const attacks=k=>Object.hasOwn(joins,k);
 const flights=[],signals=[],cuts=[],marks=[];
 const apex=7.1**2/44.8;
 function flightAt(t){
  for(let i=flights.length-1;i>=0;i--)if(t>=flights[i].lift)return flights[i];
 }
 function flightClock(j,t){
  let q=t-j.lift;
  for(const [start,bonus] of j.holds)q-=bonus*clamp((t-start)/(bonus+.099));
  return min(j.flight,max(0,q));
 }
 function elevation(t){
  const j=flightAt(t);
  if(!j||t>=j.land)return 0;
  const q=flightClock(j,t),d=q-j.peakAt;
  return max(0,j.peak-(d<0?11.2:j.down)*d*d);
 }
 // Back-to-back jumps retain the takeoff height, while airtime from cuts
 // diminishes until the next landing. A plunge has a shorter, faster descent.
 function launch(n){
  const plunge=n.recipe?.id==='JD',y=elevation(n.start);
  const lift=n.start+(y>.01?.055:.116),base=elevation(lift);
  const peak=base+apex*(n.recipe?.height||1),peakAt=sqrt((peak-base)/11.2);
  const down=plunge?26.4:11.2,flight=peakAt+sqrt(peak/down);
  const parent=flightAt(lift),chain=base>0&&parent;
  const j={lift,peak,peakAt,down,flight,base,plunge,holds:[],land:lift+flight,spent:chain?parent.spent:0};
  n.boost=!!chain;n.flight=j;flights.push(j);
  signals.push([lift,chain?'boost':'jump']);
 }
 function hang(n){
  const j=flightAt(n.start);
  if(!j||j.land-n.start<.07||j.plunge)return;
  const bonus=[.22,.16,.10,.05][j.spent++]||0;
  if(bonus){j.holds.push([n.start,bonus]);j.land+=bonus}
 }
 function join(p,n){
  if(!p)return 0;
  const a=p.key,b=n.key,pair=a+' '+b;
  if(a==='charge'&&!p.follow)return p.join+.19;
  if(p.release){
   if(p.cfg.up&&b==='cleave'||!p.cfg.up&&b==='slash')return p.join;
   return b==='dash'||b==='guard'?p.join:p.duration-.03;
  }
  if(p.recipe||p.jump||p.dash||a==='charge'||a==='guard'){
   if(p.jump&&!p.recipe&&n.jump)return .444;
   return p.join;
  }
  if(b==='charge'&&!n.recipe&&Object.hasOwn(iaiLeads,a)&&!p.airStrike)return p.join;
  if(b==='dash'||b==='guard'||p.airStrike)return p.join;
  if(['slash reverse','reverse slash','reverse rise','reverse thrust','rise cleave','cleave rise','cleave slash','cleave thrust','thrust slash','thrust rise','thrust reverse'].includes(pair))return p.join;
  return max(p.join,p.duration-.055);
 }
 function clipClock(n,u){
  const fast=n.fast;
  let q=u;
  // Perfect guard shortens only the anticipation. Contact and follow-through
  // keep the unmodified blade speed.
  if(fast)q+=fast*clamp(u/(n.motion?n.motion.windows[0][0]-fast:fast*3/7));
  return n.offset+q*n.speed;
 }
 function local(n,clipT){return (clipT-n.offset)/n.speed-n.fast}
 function iaiState(n,u){
  const cfg=n.cfg;
  let t=n.release?cfg.draw+u:cfg.fold+min(1,u/n.seat)*(cfg.sheathed-cfg.fold)+max(0,min(.072,u-n.seat));
  if(!n.release&&!n.follow&&u>n.join)t=lerp(cfg.draw,cfg.fold,smooth(u,n.join,n.duration));
  return iai.clock(cfg,t);
 }
 function dist(n,u){
  if(n.motion)return (n.motion.travel(clipClock(n,u))-n.initialTravel)*n.travelScale*(n.airStrike?.48:1);
  if(n.release){const s=iaiState(n,u);return s.progress*s.distance*1.2}
  if(n.dash)return (n.recipe?.distance||1)*M.dashDistance(.31*clamp(u/n.slide));
  if(n.recipe?.id==='JP')return 1.65*smooth(u,.083,.421);
  if(n.recipe?.id==='JD')return .54*smooth(u,.07,n.flight.land-n.start);
  if(n.recipe?.id==='JH'||n.recipe?.id==='JR')return .58*smooth(u,.075,.467);
  if(n.recipe?.id==='JU')return .45*smooth(u,.08,.353);
  if(n.key==='guard'&&n.outcome==='miss')return -.46*smooth(u,.123,.317);
  if(!n.clip)return 0;
  const step=M.sample(n.clip,clipClock(n,u)).travel-n.initialTravel;
  return step*(n.airStrike?.48:1)*(n.travelScale||1);
 }
 function setup(n,i){
  const p=moves[i-1],after=moves[i+1],k=n.key,r=n.recipe?.id;
  const upgraded=(n.ids.length===1||k==='charge')&&weaveRanks.get(k,params?.ranks?.[i]);
  n.rank=upgraded?.rank||1;n.tier=upgraded?.tier||0;
  n.stats=upgraded||null;
  n.index=i;n.start=p?max(p.start+join(p,n),params?.notBefore?.[i]||0):0;marks.push(n.start);
  n.origin=p?p.origin+dist(p,n.start-p.start):0;
  n.airStrike=elevation(n.start)>.02&&!n.jump;
  const late=p&&n.start>p.impact+.085;
  const powered=!late&&p?.outcome==='perfect',lead=!late&&p&&!p.recipe&&!p.release&&!p.airStrike&&iaiLeads[p.key]&&p.key!=='charge'?p.key:'charge';
  n.blend=p?.release?.15:.106;
  const parry=p?.key==='guard'?p:k!=='charge'&&p?.follow?moves[i-2]:null;
  n.guardBonus=parry?.key==='guard'&&parry.outcome!=='miss'&&!late?parry.stats.bonus:0;
  if(n.jump)launch(n);
  if(n.dash){
   n.slide=.31*(r?n.recipe.distance:1);
   n.inv=.164*(n.recipe?.immune||1);n.chain=p?.dash&&!p.recipe;
   signals.push([n.start,n.chain?'chain':'dash']);
  }
  if(k==='charge'){
   const enter=r?'charge':lead;
   const stat=n.stats,draw=after&&!after.recipe&&(after.key==='reverse'||after.key==='rise');
   // Handedness of the previous cut still matters. A roll or jump that
   // shares this slot uses its own (shorter) seating gesture.
   const base=r==='JC'?.306:r==='FC'?.296:enter==='slash'?p.stats.sheath:
    enter==='cleave'?[.20,.26,.34][p.tier]:enter==='thrust'?[.32,.38,.55][p.tier]:
    !late&&p?.key==='reverse'?.60:!late&&p?.key==='rise'?.62:.55;
   n.seat=max(.10,base*(1-stat.reduction/100)*(powered?.30:1));
   n.join=max(n.seat+.072,n.dash?n.slide:0);
   n.follow=!!draw&&(params?.notBefore?.[i+1]||0)<=n.start+n.join+.055;
   const form=weaveRanks.iai(after?.key==='rise'?'rise':'reverse',n.follow?params?.ranks?.[i+1]:1,n.rank);
   n.cfg=weaveDrawSpec(iai,enter,after?.key==='rise',form);
   n.duration=n.join+(n.follow?0:.395);
   n.blend=min(n.seat*.65,enter==='charge'?.106:p?.motion?.106:.06);
  }else if(p?.follow&&!late){
   const cfg=n.cfg=p.cfg;
   n.release=true;n.blend=0;n.stats=cfg.form;n.name=n.stats.name;
   n.duration=cfg.total-cfg.draw;n.join=cfg.recoverStart+n.stats.brake;
   n.turnBack=cfg.up&&after?.key==='cleave'&&!after.recipe;
   cfg.followThrough=n.turnBack||!cfg.up&&after?.key==='slash'&&!after.recipe;
   cuts.push({n,a:n.start+cfg.trailA,b:n.start+cfg.trailB,hit:n.start+cfg.resolve,
     type:'iai',strike:1,damage:n.stats.damage});
   if(n.airStrike)hang(n);
  }else if(n.tier&&attacks(k)){
   const m=n.motion=weaveRankMotion.clip(k,n.tier);
   n.name=upgraded.name;n.speed=1;
   const counter=!late&&p&&!p.recipe&&!p.release&&p.key!==k&&p.stats&&attacks(p.key);
   const linked=p?.release&&!late&&((k==='cleave'&&p.cfg.up)||(k==='slash'&&!p.cfg.up));
   const link=counter||linked?(p.key+' '+k):'';
   const easeIn={'slash reverse':.168,'reverse slash':.073,'rise cleave':.338,'cleave rise':.197,'cleave slash':.072,'reverse rise':.091};
   n.offset=easeIn[link]||0;
   n.initialTravel=m.travel(n.offset);
   const path=m.travel(m.end);
   n.travelScale=path/(path-n.initialTravel);
   n.fast=powered?m.windows[0][0]*.30:0;
   n.blend=n.offset?(k==='reverse'?.10:k==='cleave'?.122:.14):p?.key==='guard'?.108:.132;
   if(n.airStrike)hang(n);
   if(k==='thrust')n.blend=powered?.055:.08;
   n.duration=local(n,m.end);
   n.join=local(n,m.windows.at(-1)[1]+upgraded.brake);
   for(const [idx,[a,b]] of m.windows.entries()){
    const strike=idx+1,finish=n.tier===2&&strike===m.windows.length;
    // The damage arc is a subset of the sword's full wind-up and recovery.
    const wider=(n.rank===4||n.rank===5) ? .014 : 0;
    cuts.push({n,a:n.start+local(n,a-wider),b:n.start+local(n,b),type:k,strike,finish,damage:upgraded.parts[idx]});
   }
  }else if(attacks(k)){
   const turn=!late&&p&&!p.recipe&&p.key+' '+k;
   n.clip=k;n.offset=0;n.speed=1;n.fast=0;
   if(!r&&p?.release&&turn==='rise cleave'){n.offset=.287;n.blend=.15}
   else if(!r&&turn==='slash reverse'){
    n.clip='combo';n.offset=.446;n.blend=.045;
   }else if(!r&&turn==='rise cleave'){
    n.clip='riseCombo';n.offset=.449;n.blend=.04;
   }else if(!r&&turn==='reverse slash')n.offset=.185;
   else if(!r&&turn==='reverse rise')n.offset=.153;
   else if(!r&&turn==='cleave rise')n.offset=.177;
   else if(!r&&turn==='thrust slash')n.offset=.125;
   else if(!r&&turn==='thrust rise')n.offset=.125;
   else if(!r&&n.airStrike)n.offset={slash:.106,reverse:.302,cleave:.302,thrust:.107,rise:.13}[k];
   if(n.airStrike)hang(n);
   if(r){
    const data={FH:[.135,1.11],FR:[.36,1.14],FU:[.161,1.09],FD:[.405,1.25],FP:[.185,1.08],JU:[.069,1],JD:[.076,1],JP:[.06,1.04],JH:[.014,1.04],JR:[.204,1.04]}[r];
    [n.offset,n.speed]=data;
    if(r==='JD')n.speed=(.713-n.offset)/(n.flight.land-n.start);
   }
   if(!r&&n.clip==='cleave'&&n.airStrike)n.blend=.166;
   if(!r&&turn==='thrust slash')n.blend=.122;
   if(p?.motion)n.blend=Math.max(n.blend,k==='cleave'?.099:.116);
   n.initialTravel=M.sample(n.clip,n.offset).travel;
   if(n.stats){
    const span=M.sample(n.clip,M.durations[n.clip]).travel-n.initialTravel;
    if(span>.01)n.travelScale=1.2*n.stats.distance/span;
   }
   let [a,b]=n.clip==='combo'?[.56,.787]:n.clip==='riseCombo'?[.569,.739]:slices[k];
   if(n.stats&&(k==='slash'||k==='reverse')){
    const plus=n.rank===2;
    [a,b]=k==='slash'?(plus?[.273,.404]:[.281,.394]):(plus?[.507,.635]:[.515,.63]);
    if(n.clip==='combo'){a+=.105;b+=.105}
   }
   if(powered)n.fast=.70*max(0,(a-n.offset)/n.speed);
   const exit=n.clip==='combo'?.82:n.clip==='riseCombo'?.788:joins[k];
   n.join=local(n,exit);
   n.duration=local(n,M.durations[n.clip]);
   if(n.jump)n.join=max(n.join,n.flight.land-n.start+(r==='JD'?.157:-.165));
   if(n.dash)n.join=max(n.join,n.slide+.045);
   if(n.dash||n.jump)n.duration=max(n.duration,n.join+.212);
   if(r&&!p)n.blend=.117;
   cuts.push({n,a:n.start+local(n,a),b:n.start+local(n,b),type:k,strike:1,damage:n.stats?.damage});
  }else if(k==='guard'){
   n.outcome=params?.guard||'block';
   n.contact=n.outcome==='miss'?.115:n.outcome==='perfect'?.145:.29;
   n.join=n.contact+(n.outcome==='perfect'?.112:n.outcome==='miss'?.45:.18);
   n.duration=n.join+.228;
  }else if(n.jump){
   n.join=r==='JF'?.352:n.boost?.27:.334;
   n.duration=n.flight.land-n.start+.24;
  }else{
   n.join=.314;n.duration=.472;
  }
  if(n.dash&&!n.clip&&!n.cfg)n.join=max(n.join,n.slide);
  if(n.stats?.damage){
   n.damage=Math.round(n.stats.damage*(1+n.guardBonus/100));
   const slices=cuts.filter(c=>c.n===n);
   let sum=0;
   slices.forEach((c,j)=>{
    c.damage=j===slices.length-1?n.damage-sum:Math.round(c.damage*(1+n.guardBonus/100));
    sum+=c.damage;
   });
  }
  n.reviewSign=p?p.reviewSign*(p.turnBack?-1:1):1;
  n.reviewOrigin=p?p.reviewOrigin+(n.origin-p.origin)*p.reviewSign:0;
  n.pierce=!!(n.release&&n.cfg.up||k==='thrust'&&n.tier===2);
  if(k==='guard'&&n.outcome!=='miss'){
   n.stagger=n.stats.stagger;
   n.staggerTime=.22*n.stagger/100;
  }
  n.impact=n.start+n.join;
 }
 moves.forEach(setup);
 for(const j of flights){
  if(flightAt(j.land)===j)signals.push([j.land,'land']);
 }
 const end=moves.at(-1),actionEnd=max(.45,end?end.start+end.duration:0,(flights.at(-1)?.land||0)+.236);
 const guards=moves.filter(n=>n.staggerTime);
 const positions=moves.map(n=>n.reviewOrigin+n.reviewSign*dist(n,n.duration));
 const reviewCenter=(min(0,...positions)+max(0,...positions))/2;
 const dummy=weaveTargetTrack(cuts),total=max(actionEnd,dummy.end);
 const floorPeak=max(0,...flights.map(j=>j.peak));
 const distance=end?end.origin+dist(end,actionEnd-end.start):0;
 function at(t,override){
  t=max(0,min(t,total));
  let i=moves.length-1;
  while(i>0&&t<moves[i].start)i--;
  const n=override||moves[i];
  if(!n)return {phase:'待机',t,index:0,height:0,travel:0,air:false,dash:0,invincible:false,events:[],impact:0};
  const u=max(0,t-n.start),height=elevation(t),j=flightAt(t),air=height>.0001;
  const a=n.cfg?iaiState(n,u):null;
  const age=n.clip||n.motion?clipClock(n,u):0;
  const dash=n.dash?smooth(u,0,.04)*(1-smooth(u,n.slide*.68,n.slide+.045)):0;
  const invincible=!!(n.dash&&u>=.018&&u<.018+n.inv);
  let phase=n.motion?weaveRankMotion.phase(n,age):n.name;
  if(n.release)phase=n.name+' · '+(u<n.cfg.trailA?'拔刀':u<n.cfg.trailB?(n.cfg.up?'破阵上挑':'挥斩'):
   u<n.cfg.resolve?'留痕':u<n.cfg.resolve+.126?'斩开':n.turnBack&&u<n.join?'回身追击':'收势');
  else if(n.key==='charge')phase=u<n.seat?(n.recipe?n.name:'蓄力收刀'):u<=n.join?'入鞘待发':'解除蓄力';
  else if(n.key==='guard')phase=u<n.contact?'举剑格挡':n.outcome==='miss'?'受击僵直':n.outcome==='perfect'?'完美格挡':'格挡僵直';
  else if(n.boost&&!n.recipe)phase='二段跳';
  else if(n.chain&&!n.recipe)phase='连续闪避';
  else if(n.airStrike)phase='空中'+phase;
  if(n.jump&&!n.recipe&&!air&&t>n.flight.land)phase='落地缓冲';
  if(n.recipe?.id==='JD'&&t>=n.flight.land)phase='砸地冲击';
  if(t>=n.start+n.duration-1e-6&&!air)phase='收势';
  const localZ=dist(n,u),reviewZ=n.reviewOrigin+n.reviewSign*localZ;
  const turn=n.turnBack?smooth(u,n.cfg.recoverStart+.057,n.join-.012):0;
  const target=dummy.at(t);
  for(const g of guards){
   const dt=t-g.start-g.contact;
   if(dt<0||dt>=g.staggerTime||target.age<dt)continue;
   target.label='僵直 · '+g.stagger+'%';
   target.stun=Math.min(1,dt/.03)*(1-smooth(dt,g.staggerTime*.67,g.staggerTime));
   target.age=dt;
   target.strength=.28;
  }
  const lane=n.pierce?n:n.follow&&moves[i+1]?.pierce?moves[i+1]:null;
  if(lane){
   const span=lane.stats.distance*1.2;
   const offset=lane.release?min(1.78,span*.48):span*.50;
   const reach=span-(lane.turnBack?1.74:1.98);
   const throwTime=t-lane.start-(lane.release?lane.cfg.resolve:.41);
   const pushed=lane.release?max(0,reach-offset)*smooth(throwTime,0,.238):0;
   const next=moves[lane.index+1],reset=next&&!lane.turnBack?smooth(t,lane.start+lane.join-.245,next.start):0;
   target.offset=n.reviewSign*lerp(offset+pushed-(lane===n?localZ:0),1.74,reset);
  }else target.offset=1.74*n.reviewSign;
  return {t,n,u,target,reviewZ,turn,i:n.index,index:n.index,impact:n.impact,phase,age,a,height,j,air,dash,invincible,
    second:!!(n.boost||n.chain),travel:n.origin+localZ,events:[]};
 }
 return {total,reviewCenter,actionEnd,targetPeak:dummy.peak,moves,marks,warnings,at,signals,cuts,flights,flightClock,distance,floorPeak};
}
// Author target motion from the actual cut windows. Sampling never mutates
// the track, including when scrubbing backward or baking a blade trail.
function weaveTargetTrack(cuts){
 const events=[],{min,max}=Math;
 let peak=0,land=0;
 function at(time){
  let i=events.length-1;
  while(i>=0&&events[i].hit>time)i--;
  const e=events[i];
  if(!e)return {time,height:0,age:Infinity,impact:Infinity,label:'',bounce:false};
  const {key,strength,hit,from,top,up,down,ground}=e;
  const age=time-hit,impact=time>=ground?time-ground:Infinity;
  let height=0,label=e.label,bounce=false;
  if(key==='cleave'){
   if(time<ground)height=from*(1-(age/(ground-hit))**2);
   else if(e.rebound&&time<down){
    const p=impact/(down-ground);
    height=4*p*(1-p)*top;bounce=true;label='弹地';
   }else if(impact>.32)label='';
  }else if(time<down){
   if(time<up)height=top-(top-from)*((up-time)/(up-hit))**2;
   else height=top*(1-((time-up)/(down-up))**2);
   if(time>up+.095)label='下落';
  }else if(impact<.17)label='落地';
  else if(age>.215)label='';
  return {time,key,height:max(0,height),age,impact,label,bounce,strength};
 }
 for(const c of cuts){
  const {n,a,b,type,strike}=c;
  const key=type==='iai'&&n.cfg.up?'rise':type;
  const lift=key==='rise',slam=key==='cleave';
  const hit=c.hit??(slam?max(a,b-.060):a+(b-a)*(lift?.43:.54)),prev=at(hit),from=prev.height;
  const e={key,hit,from,top:0,ground:Infinity,down:0,strength:.5+.25*n.tier,label:'受击'};
  if(lift){
   const first=!n.release&&n.tier===2&&strike===1;
   e.top=max(from+.08,1.2*(first?.8:n.stats?.lift||.3));
   e.down=e.ground=hit+(first?.85:n.stats?.hang||.45);
   e.up=hit+(e.down-hit)*.43;
   e.label=n.release?n.name+' · 挑飞':strike===2?'二次挑高':'挑飞';
  }else if(slam){
   e.ground=b;
   e.rebound=n.tier===2&&strike===1&&from>.005;
   e.down=e.ground+(e.rebound?.46:0);
   e.top=e.rebound?.55:0;
   e.label=from>.005?(prev.bounce?'二次砸落':'击落'):n.tier?'重劈':'劈落';
  }else if(from>0){
   e.top=from+.046;e.up=hit+.061;
   e.down=e.ground=max(hit+.16,land+.06);e.label='空中追击';
  }else if(key==='reverse')e.label='反切 · '+strike;
  else if(key==='iai')e.label=n.name;
  else if(key==='thrust')e.label=(n.tier===2?'贯穿':'刺击')+' · '+strike;
  events.push(e);land=e.down;peak=max(peak,e.top);
 }
 return {at,peak,end:land?land+.15:0};
}
// The charge is time-scaled independently. The six cuts below retain
// their own anticipation, blade timing, hit instant and recovery.
function weaveDrawSpec(iai,enter,up,form){
 const i=form.tier,proto=iai.spec('A',up?'up':'wide',enter);
 const cfg={...proto,form,evolution:true,up,heavy:i===1,late:i===2,
  distance:form.distance,angle:form.angle,radius:form.radius,width:form.width};
 const draw=cfg.draw;
 cfg.pivot=(up?[.105,.207,.236]:[.090,.104,.104])[i];
 cfg.trailA=cfg.pivot*.80;
 cfg.trailB=cfg.exit=(up?[.317,.416,.427]:[.281,.362,.432])[i];
 cfg.resolve=(up?[.208,.367,.487]:[.171,.229,.552])[i];
 cfg.recoverStart=Math.max(cfg.exit,cfg.resolve);
 cfg.stop=draw+(up?[.313,.363,.301]:[.168,.207,.232])[i];
 cfg.hit=draw+cfg.resolve;cfg.hitEnd=cfg.hit+.09;
 cfg.total=draw+cfg.recoverStart+form.brake+.335;
 return cfg;
}
