// Isolated motion study. No injection into the editable combat demo.
// The charge node owns the whole seating movement. Unmodified attacks in
// moonMotion have no auto-sheathing frame and can still chain normally.
const iaiLeads={
 slash:{label:'横斩',fold:.446,ms:180,style:'A',hint:'横斩停在鞘侧，蓄力时顺势入鞘。'},
 cleave:{label:'下劈',fold:.768,ms:200,style:'A',hint:'保持低重心，贴腰转刃入鞘。'},
 thrust:{label:'突刺',fold:.406,ms:300,style:'A',hint:'先沿刺击方向回抽，再转腕收刀。'},
 charge:{label:'正常持刀',fold:.29,ms:450,style:'B',hint:'从持刀站姿沉身、扶鞘、对刃，再收刀。'}
};
function iaiChoreography(studio){
 const T=THREE,V=T.Vector3,Q=T.Quaternion,M=moonMotion,cat=studio.cat,j=cat.j;
 const v=(...p)=>new V(...p),pi=Math.PI,down=v(0,-1,0);
 const {sin,cos,atan2,hypot,min,max}=Math;
 const cut=x=>min(1,max(0,x)),mix=(a,b,u)=>a+(b-a)*u;
 const f=(t,a,b)=>{const r=cut((t-a)/(b-a));return r*r*(3-2*r)};
 const wpos=node=>node.getWorldPosition(new V()),wq=node=>node.getWorldQuaternion(new Q());
 const setQ=(n,q)=>n.quaternion.copy(wq(n.parent).invert().multiply(q));
 const direction=(a,e)=>v(sin(a)*cos(e),sin(e),cos(a)*cos(e));
 function swordQ(y,roll,yaw=atan2(y.x,y.z)){
  const side=v(cos(yaw),0,-sin(yaw));
  const x=side.clone().multiplyScalar(-cos(roll)).addScaledVector(y.clone().cross(side),sin(roll));
  return new Q().setFromRotationMatrix(new T.Matrix4().makeBasis(x,y,x.clone().cross(y)));
 }
 function arm(which,target,bend,blend){
  const u=j['Arm_'+which],l=j['Forearm_'+which],o=wpos(u);
  const r=target.clone().sub(o),len=min(.783,max(.025,r.length()));r.normalize();
  const normal=bend.addScaledVector(r,-bend.dot(r)).normalize();
  const z=(.394*.394-.39*.39+len*len)/(2*len);
  const a=r.clone().multiplyScalar(z).addScaledVector(normal,Math.sqrt(max(0,.394*.394-z*z)));
  const b=r.multiplyScalar(len).sub(a);
  const old1=wq(u),old2=wq(l);
  setQ(u,old1.slerp(new Q().setFromUnitVectors(down,a.normalize()),blend));
  setQ(l,old2.slerp(new Q().setFromUnitVectors(down,b.normalize()),blend));
 }
 // Distance, reach, arc, lunge, path width, travel times and release notes.
 const schemes={
  A:[.75,1.8,200,3.6,1,.185,.325,'踏出短步，从鞘侧反向横扫。','擦地穿过目标，移动中由低向高提刃。'],
  B:[1.05,2.05,240,4.1,1.25,.223,.39,'沉肩踏步，转腰逆横斩，扇面更宽。','后脚蹬地冲入敌群，末段挺身挑起，收势较重。'],
  C:[.85,1.95,210,4.5,.9,.158,.255,'先错步离开原位，落脚后刀痕再次显形，结算一次。','先穿过整条路线，随后留痕从起点依次斩开。']
 };
 function spec(option,move,opener){
  const lead=iaiLeads[opener];
  option=option==='C'?'C':lead.style;
  const [h,radius,angle,z,width,slide,run,first,last]=schemes[option];
  const up=move==='up',late=option==='C',heavy=option==='B';
  const distance=up?z:h,fold=lead.fold;
  // Identical catch time after seating isolates only the cost of sheathing.
  const sheathed=fold+lead.ms/1000,wait=.072;
  const draw=sheathed+wait,motion=up?run:slide,stop=draw+motion;
  const hit=late?stop+.088:draw+(up?.068:heavy?.139:.114);
  const hitEnd=up?(late?hit+.205:stop+.038):hit+(heavy?.195:.156);
  const total=hitEnd+(heavy?.73:late?.572:.593);
  return {option,move,opener,up,heavy,late,total,fold,sheathed,draw,stop,hit,hitEnd,distance,radius,angle,width,
   summary:lead.hint+(up?last:first),area:up?'沿途 · 宽 '+width+' 身位':angle+'° · 半径 '+radius+' 身位'};
 }
 function clock(config,t,fxEnabled=true){
  const {option,up,late,heavy,hit,hitEnd,stop,draw,distance,fold,sheathed,opener}=config;
  const progress=f(t,draw+(up?.032:.024),stop);
  const reach=late?(distance+.5)*f(t,hit,hitEnd):Math.min(distance+.5,(distance*progress+.5)*f(t,hit,hit+.05));
  const phase=t<fold?(opener==='charge'?'持刀待机':iaiLeads[opener].label):t<sheathed?'蓄力收刀':t<draw?'入鞘待发':
   t<hit?(t>=stop?'留痕待发':'拔刀移步'):t<hitEnd?(late?'刀痕斩开':up?'沿途上挑':'逆横斩'):t<hitEnd+.212?'卸力停步':'收势回正';
  return {...config,t,fxEnabled,progress,reach,phase};
 }
 const rest=[1.01,.061,-.1,0,-.121,0,0,.121,0,0,0,0,-.198,.604,0,0,.68,.296];
 const idleBlade={ua:-1.70,ue:-.796,yaw:-1.129,pitch:-.295,roll:.645,cant:.578,lag:0};
 // Sample the unmodified slash up to its catch pose. Only the explicit
 // charge routes the hand to the scabbard; ordinary follow-ups stay free.
 const leadPose=(key,t)=>key==='charge'?null:M.sample(key,t);
 const startPose=key=>leadPose(key,iaiLeads[key].fold)||{body:rest,blade:idleBlade,travel:0,strokes:[]};
 const catPose=(a,render)=>render?studio.pose('walk',0,0,0,0,a):cat.pose('walk',0,0,0,0,a);
 const snap=a=>{catPose(a,false); return {r:wpos(j.Hand_R),l:wpos(j.Hand_L),e:wpos(j.Forearm_R),q:wq(j.Hand_R)}};
 const open=new Map();
 function openPose(key){
  if(!open.has(key)){
   const act=startPose(key),hand=snap(key==='charge'?null:act);
   open.set(key,{act,hand});
  }
  return open.get(key);
 }
 function reset(){j.Blade_Edge.scale.setScalar(1)}
 const vecMix=(p,q,s)=>p.clone().lerp(q,s);
 function pose(s,render=true){
  const {opener,t,fold,draw,sheathed,heavy,late,up,stop,hitEnd,progress}=s;
  reset();
  if(t<fold){
   const a=leadPose(opener,t);
   catPose(a,render);return;
  }
  const {act,hand}=openPose(opener);
  const post=t-draw,delta=t-hitEnd,charging=sheathed-fold;
  const u=cut((t-fold)/charging),settle=f(u,opener==='charge'?.31:.53,1);
  const compression=opener==='charge'?1:.24;
  const fwd=post>0?post/(stop-draw):0;
  const pivot=s.evolution?s.pivot:up?(heavy?.194:late?.102:.137):heavy?.138:late?.077:.099;
  const exit=s.evolution?s.exit:up?(heavy?.411:late?.256:.345):heavy?.358:late?.216:.293;
  const cutPhase=f(post,pivot,exit);
  const recover=s.evolution?f(post,s.recoverStart+(s.followThrough?s.form.brake-.047:.078),s.total-draw-.021):f(delta,.084,heavy?.645:late?.479:.52);
  const tier=s.evolution?s.form.tier:0;
  const push=f(post,0,pivot);
  const arc=x=>4*x*(1-x);
  const stab=opener==='thrust',lowCut=opener==='cleave',fromRest=opener==='charge';
  const prep=fromRest?.557:stab?.526:lowCut?.445:.47;
  const place=f(u,.01,fromRest?.93:.825),locked=f(u,prep-.031,1),align=f(u,0,prep);
  const drawSlide=f(post,0,pivot*.98);
  const gather=1-f(t,draw,draw+pivot);
  const start=act.body;
  const low=.843-.161*compression*settle;
  const ready=[low,.234+.267*compression*settle,.818+.185*compression*settle,-.114,
    .198,0,0,-.276,0,.126,0,0,-.437,.305,0,0,.68,.287];
  // Copy the outgoing attack on the first recovery frame; the receiving
  // side closes over the scabbard before the weapon is seated.
  const body=start.map((x,i)=>mix(x,ready[i],place));
  const bankAt=up?-.102:.117;
  // Exit on the standalone reverse stroke, from the scabbard towards -X.
  const final=up?M.sample('rise',.485):M.sample('reverse',.689);
  const drive=up?f(post,0,pivot*.74)*(1-f(post,pivot+.015,exit)):arc(cutPhase);
  if(post>=0){
   const wideLow=heavy?.686:late?.705:.779;
   const root=up?mix(.675,.979,cutPhase):wideLow+.089*arc(cutPhase);
   body[0]=mix(body[0],root,push);
   body[1]=mix(body[1],up?mix(.71,-.103,cutPhase):.275-.179*cutPhase,push);
   body[2]=mix(body[2],up?mix(.324,.032,cutPhase):mix(.528,heavy?-1.083:-.762,cutPhase),push);
   body[3]=mix(body[3],mix(-.068,bankAt,cutPhase),push);
   const front=f(fwd,0,.82),rear=f(fwd,.58,1.51);
   body[4]=.198+.239*arc(front)-.121*rear;
   body[5]=.132*arc(front);body[6]=.184*arc(front);
   body[7]=-.276-(up?.33:.235)*arc(front)+.161*rear;
   body[8]=.117*arc(rear);body[9]=.126*(1-rear)+.553*arc(front);
   body[12]=mix(-.437,up?-.941:.188,cutPhase);
   body[13]=mix(.305,up?.179:1.118,cutPhase);
   body[17]=.287-(up?.052*drive:0);
  }else {
   // Distinct weight transfer before both branches share a seated pose.
   const transfer=arc(f(u,0,.83));
   if(lowCut){body[0]-=.057*transfer;body[1]+=.067*transfer}
   if(stab){body[2]-=.21*transfer;body[1]-=.115*transfer}
   if(fromRest)body[2]-=.196*transfer;
   if(opener!=='slash'){
    body[5]+=.063*arc(f(u,.04,.498));body[8]+=.076*arc(f(u,.5,.856));
   }
  }
  if(s.evolution&&post>0){
   const driveIn=f(post,0,pivot),cut=cutPhase;
   const landing=f(post,exit-.025,exit+.082)*(1-f(post,exit+.105,exit+.393));
   if(up){
    // A long, grounded pass under the opponent. Only the edge launches.
    const load=driveIn*(1-cut);
    body[0]-=(.024+.036*tier)*load+.052*landing;
    body[1]+=(.08+.083*tier)*load-.037*tier*cut;
    body[4]+=.104*tier*load;body[7]-=.111*tier*load;
    body[3]-=.081*tier*load;
    body[12]-=.18*load*tier;
   }else{
    const arc=f(cut,.12,.92);
    body[0]-=.045*tier*driveIn+.053*landing;
    body[1]+=.065*tier*driveIn+.129*landing;
    body[3]-=.126*driveIn*tier*(1-arc);
    body[4]+=.122*tier*arc;body[7]-=.084*tier*arc;
    body[8]+=.16*sin(pi*arc);body[9]+=.39*sin(pi*arc);
   }
  }
  body.forEach((n,i)=>body[i]=mix(n,rest[i],recover));
  const blade={};
  for(const prop of Object.keys(idleBlade))blade[prop]=mix(mix(act.blade[prop],final.blade[prop],cutPhase),idleBlade[prop],recover);
  blade.lag=blade.lag*(1-place)+.58*drive;
  const a={kind:'slash',mode:'iai',amount:opener==='charge'?f(u,0,.41)*(1-recover):1-recover,
   elapsed:t,body,blade,strokes:[],travel:0,stride:0,height:0,dash:0,turn:0,air:false};
  // Let the previous slash's ribbon fade at the catch without restarting it.
  if(opener==='slash'&&t<fold+.14){
   a.mode='slash';a.strokes=act.strokes;a.travel=act.travel;
  }
  // Use the original pose function for the torso, knees, cape and tail,
  // then solve the constrained guard-to-scabbard trajectory.
  catPose(a,render);
  const baseHip=wpos(j.Hips).y;
  const guide=1-f(post,exit-.014,exit+.089);
  const easeArm=align*guide;
  const mouthBind=wpos(j.Scabbard),mouthRot=wq(j.Scabbard);
  const mouth0=v(.646,baseHip+.025,.067);
  const held=v(.466,baseHip+.015,.147);
  const track=locked*gather;
  const mouth=vecMix(mouth0,held,track);
  const active=f(post,pivot*.77,exit+.095);
  const sheathAmp=align*(1-active);
  const m=vecMix(mouthBind,mouth,sheathAmp);
  j.Scabbard.position.copy(j.Hips.worldToLocal(m.clone()));
  const regular=v(-.583,baseHip+.20,.872);
  const turn=arc(align);
  if(lowCut){regular.y-=.221*turn;regular.z+=.08*turn}
  if(stab){regular.x-=.125*turn;regular.z-=.435*turn}
  if(fromRest){regular.y+=.18*turn;regular.z-=.092*turn}
  const tucked=held.clone().sub(v(.151,-.045,-.253));
  const armPose=vecMix(regular,tucked,track);
  const other=mouth.clone().add(v(.065,-.004,-.068));
  const lPrev=wq(j.Hand_L);
  const lTarget=vecMix(hand.l,other,align);
  arm('L',lTarget,v(1,-.42,-.47),sheathAmp);
  setQ(j.Hand_L,lPrev.slerp(wq(j.Forearm_L),sheathAmp*.77));
  const belt=mouth.clone().sub(armPose).normalize();
  const scabbardQ=swordQ(belt,.931);
  setQ(j.Scabbard,mouthRot.slerp(scabbardQ,sheathAmp));
  const origR=wq(j.Hand_R);
  const action=mix(0,1,cutPhase);
  const mid=up?v(-.682,baseHip+.19,.79):v(-.268,baseHip+.32,.961);
  const rightFinal=up?v(-.87,baseHip+1.051,.251):v(-1.02,baseHip+.399,-.15);
  const swing=vecMix(armPose,rightFinal,action);
  swing.addScaledVector(mid.clone().sub(vecMix(armPose,rightFinal,.5)),arc(action));
  // Bend out to clear the hip as the thumb seats the last inch of blade.
  const rTarget=opener==='slash'?swing:vecMix(hand.r,swing,align);
  const rPole=vecMix(v(-1,-.257,.616),up?v(-1,-.6,.317):v(-.52,-.829,-.319),cutPhase);
  arm('R',rTarget,rPole,easeArm);
  const handPos=wpos(j.Hand_R);
  const direct=m.clone().sub(handPos),dist=direct.length();
  const yDir=direct.clone().normalize();
  const yawStart=opener==='charge'?-1.129:act.blade.yaw;
  const aimYaw=atan2(yDir.x,yDir.z);
  const aimPitch=Math.asin(max(-1,min(1,yDir.y)));
  // Bring the blade tip forward and out before lining it up with the mouth.
  const windYaw=mix(yawStart,aimYaw,align);
  const lowDip=sin(pi*align)*(lowCut?.32:stab?.41:fromRest?1:.62);
  const through=up?f(post,pivot*.768,exit-.077):f(post,pivot*.61,exit);
  const rise=up?f(post,pivot+.018,exit):0;
  const aim=up?mix(mix(aimYaw,-.15,through),.065,rise):mix(aimYaw,heavy?-2.245:final.blade.yaw,through);
  const yaw=post>0?aim:windYaw;
  const pitch=post>0?(up?mix(mix(aimPitch,-.441,arc(through)),s.evolution?1.755:2.076,rise):
    mix(aimPitch,heavy?.271:.14,through)+.054*arc(through)):
    mix(act.blade.pitch,aimPitch,align)+.238*lowDip;
  const roll=mix(mix(act.blade.roll,.931,align),up?2.252:.251,through);
  const targetQ=swordQ(direction(yaw,pitch),roll,yaw);
  setQ(j.Hand_R,origR.slerp(targetQ,guide*(opener==='charge'?f(u,0,.19):1)));
  const insertion=f(u,prep-.073,prep+.044)*(1-f(post,pivot*.514,pivot*.776));
  const exposed=mix(1,cut((dist-.298)/1.286),insertion);
  j.Blade_Edge.scale.set(max(.012,Math.sqrt(exposed)),max(.0001,exposed),1);
  const wind=drive*(up?1:.7);
  j.Scarf_A_0.rotation.y+=.35*wind;j.Scarf_B_0.rotation.y+=.361*wind;
  j.Tail_0.rotation.y+=.132*drive;
  if(s.evolution&&post>0){
   const pulse=sin(pi*cutPhase);
   if(!up){
    // The edge sweeps opposite the previous horizontal cut. Use a full
    // root turn for the final tier, keeping the sword in the hand.
    const w=f(post,pivot*.72,exit+.055);
    const turn=tier===2?-pi*2*f(post,pivot*.55,exit+.112):tier===1?-.89*w*(1-recover):0;
    j.Root.rotation.y+=turn;
    j.Head.rotation.y-=tier*.23*pulse;
    j.Tail_0.rotation.y+=.28*tier*pulse;
    for(const tag of ['A','B'])j['Scarf_'+tag+'_0'].rotation.y+=.44*tier*pulse;
   }else{
    j.Head.rotation.x-=.12*tier*drive;
    j.Tail_0.rotation.x-=.18*tier*drive;
   }
  }
  cat.mesh.updateMatrixWorld(true);cat.mesh.skeleton.update();
 }
 return {spec,clock,pose};
}
