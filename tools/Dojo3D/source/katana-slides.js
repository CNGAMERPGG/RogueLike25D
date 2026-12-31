// A dash replaces the grounded travel channel. Sample only the source blade
// and body clock, then plant a new pair of feet under the moving attack.
function bakeKatanaSlides({cat,poser,save,THREE,base}){
 const {min,max,sqrt,PI}=Math,j=cat.j;
 const v=(...xyz)=>new THREE.Vector3(...xyz),q=()=>new THREE.Quaternion();
 const pos=b=>b.getWorldPosition(v()),rot=b=>b.getWorldQuaternion(q());
 const orient=(b,r)=>b.quaternion.copy(rot(b.parent).invert().multiply(r));
 const clamp=x=>max(0,min(1,x));
 const ease=(x,start,end)=>{const r=clamp((x-start)/(end-start));return r*r*(3-2*r)};
 const code={slash:'H',reverse:'R',rise:'U',cleave:'D',thrust:'P'};
 const pairs={b1:['slash','cleave'],b2:['reverse','cleave'],b3:['slash','rise'],
  b4:['reverse','thrust'],b5:['thrust','cleave']};
 const down=v(0,-1,0);
 // An integrated trapezoid: accelerate once, coast through each hit, brake
 // once. In particular there is no second impulse when the sword takes off.
 function coast(x,accel,brake){
  x=clamp(x);
  const area=1-(accel+brake)*.5;
  return x<accel?x*x/(2*accel*area):x>1-brake?1-(1-x)**2/(2*brake*area):(x-accel*.5)/area;
 }

 // Fit the underside of the front paw to the floor. The rear paw can trail
 // on the toe, pivot around the front leg and step back into the catch.
 function soleHeight(r){
  return -min(v(0,-.157,-.135).applyQuaternion(r).y,
   v(0,-.157,.263).applyQuaternion(r).y,v(0,-.136,.296).applyQuaternion(r).y);
 }
 function plant(side,lead,pose,weight,stride,bank,step){
  const sign=side==='R'?-1:1;
  const thigh=j['Thigh_'+side],shin=j['Shin_'+side],paw=j['Paw_'+side];
  const roll=lead?-.045*stride:.58*stride+.19*step;
  const footQ=rot(paw).slerp(rot(j.Root).multiply(q().setFromEuler(
   new THREE.Euler(roll,.2*sign+bank*.15,0,'YXZ'))),weight);
  const offset=v(sign*(.28-.057*stride),0,lead?.24+.15*stride:-.21-.327*stride);
  const target=pose.p.clone().lerp(offset.applyQuaternion(rot(j.Root)),weight);
  target.y=soleHeight(footQ)+max(0,pose.clearance)*(1-weight)**2+(lead?0:.113*step*weight);
  const hip=pos(thigh),a=shin.position.length(),b=paw.position.length();
  const delta=target.sub(hip);
  const reach=sqrt(max(.001,(a+b-.001)**2-delta.y*delta.y));
  const limit=min(1,reach/max(.001,Math.hypot(delta.x,delta.z)));
  delta.x*=limit;delta.z*=limit;
  const len=min(a+b-.0005,delta.length()),axis=delta.normalize();
  const pole=v(sign*.36,0,1).applyQuaternion(rot(j.Hips));
  pole.addScaledVector(axis,-axis.dot(pole)).normalize();
  const u=(a*a-b*b+len*len)/(2*len);
  const upper=axis.clone().multiplyScalar(u).addScaledVector(pole,sqrt(max(0,a*a-u*u)));
  const lower=axis.clone().multiplyScalar(len).sub(upper);
  orient(thigh,q().setFromUnitVectors(down,upper.normalize()));
  orient(shin,q().setFromUnitVectors(down,lower.normalize()));
  orient(paw,footQ);
 }
 function solePose(paw){
  const p=pos(paw),r=rot(paw);
  return {p,clearance:p.y-soleHeight(r)};
 }

 function bake(key,dominant,rank){
  const pair=key!==dominant,tier=rank===6?2:rank>=3?1:0;
  const sourceId=(pair?key+dominant[0].toUpperCase()+dominant.slice(1):key)+rank;
  const id='F'+(pair?sourceId:code[key]+rank),entry=base.get(sourceId);
  const ground=entry.meta,ride=key==='thrust'&&tier===2;
  const grip=key==='thrust'&&tier>0?makeKatanaThrustGrip(cat,THREE,entry,ride):null;
  const pivot=key==='reverse'&&tier>0;
  // Compress the preparation only. Every interval between blade impacts,
  // the cut windows and the grounded recovery keep their native cadence.
  const wind=ground.cuts[0].a;
  const opening=dominant==='cleave'?.179:dominant==='reverse'?.207:.139;
  const advanced=dominant==='slash'||dominant==='cleave'?.306:.204;
  const lead=ride?wind:min(wind,tier===0?opening:advanced);
  const trim=wind-lead;
  const cuts=ground.cuts.map(({a,b,hit,damage},i)=>({a:a-trim,b:b-trim,hit:hit-trim,damage,
   yaw:pivot&&i===ground.cuts.length-1?180:0}));
  const first=cuts[0],last=cuts.at(-1);
  const duration=ground.duration-trim;
  const begin=.018;
  // Each shape has its own relationship to the end of the slide: a rising
  // blade needs a brace, a hook extends past the stop, a hammer needs a plant.
  let stop;
  switch(key){
   case 'slash':stop=tier===0?first.hit+.105:tier===1?first.hit-.016:first.b+.235;break;
   case 'reverse':stop=pivot?last.hit-.064:first.hit+.111;break;
   case 'rise':stop=last.hit-.022;break;
   case 'cleave':stop=last.hit-.087;break;
   case 'thrust':stop=last.hit+(ride?.135:tier?.076:.106);break;
   case 'b1':case 'b2':stop=last.hit-.013;break;
   case 'b3':stop=last.hit-.029;break;
   case 'b4':stop=last.hit+.035;break;
   case 'b5':stop=last.hit-.065;break;
  }
  const join=max(ground.join-trim,last.b+(pivot?.216:.024),stop+.078);
  const old=base.get('F'+code[dominant]);
  const distance=ride?2.43:key==='b5'?1.21:old.sample(old.meta.duration)[0];
  const meta={...ground,id,key,rank,dominant,motion:'dash',duration,join,cuts};
  const turnStart=pivot?cuts.at(-2).hit+.022:0;
  const rightLead=key==='reverse'||key==='b2'||key==='b4';
  const side=rightLead?-1:1;
  save(meta,t=>{
   // The end of the remapped anticipation has unit speed into the first cut.
   const s=clamp(t/lead),age=t+trim*s*s*(3-2*s);
   entry.sample(age);
   if(grip)grip(age);
   const fade=(a,b)=>ease(t,a,b);
   const x=clamp((t-begin)/(stop-begin));
   const travelled=distance*coast(x,ride?.47:pivot?.284:.19,.27);
   const slide=fade(0,min(.116,stop*.44))*(1-fade(stop-.048,stop+.073));
   const stride=ease(x,0,.34)*(1-ease(x,.61,1));
   const bank=side*stride;
   const turn=pivot?fade(turnStart,last.hit-.019)+fade(last.b,join):0;
   const step=pivot?Math.sin(PI*turn)**2:fade(stop-.065,stop)*(1-fade(stop,stop+.116));
   const footWeight=fade(0,.087)*(1-fade(pivot?join-.067:stop+.027,join));
   if(ride){
    // Both feet, hand and blade are already constrained to the board. Bank
    // the entire mount together, from the initial tangent to the straight run.
    j.Root.rotation.y+=.275*fade(0,.132)*(1-fade(.132,.331));
    j.Head.rotation.y-=.18*slide;
   }else if(footWeight>0){
    const left=solePose(j.Paw_L),right=solePose(j.Paw_R);
    const hip=j.Hips,body=j.Chest;
    const tip=j.Blade_Edge.localToWorld(v(.113,1.286,0)).y;
    // Preserve the grounded contact of low arcs and the terminal B5 stab.
    const room=ease(tip,.055,.66);
    const lean=key==='b4'||dominant==='thrust'?.205:key==='cleave'?.064:.122;
    const crouch=key==='rise'||key==='b3'?.63-.027*tier:.671;
    const dip=slide*(.58+.42*stride)*room;
    hip.position.y-=max(0,hip.position.y-crouch)*dip;
    hip.position.x+=.068*bank;
    hip.position.z+=.075*stride;
    body.rotateX(lean*dip);
    body.rotateZ((key==='b1'||key==='b2'?.19:.09)*bank*room);
    j.Head.rotation.x-=lean*dip*.75;
    // The returning cut faces the approach while its damage window is live.
    // Turn back over the same planted foot before permitting the next input.
    j.Root.rotation.y-=turn*PI;
    j.Head.rotation.y-=pivot?.37*Math.sin(turn*PI):.11*bank;
    plant('R',rightLead,right,footWeight,stride,bank,step);
    plant('L',!rightLead,left,footWeight,stride,bank,step);
   }
   // Cloth and tail trail acceleration, then carry through the catch.
   const drag=slide-.32*step;
   j.Tail_0.rotation.x+=.245*slide;
   j.Tail_0.rotation.y-=.23*bank;
   for(const tag of ['A','B']){
    j['Scarf_'+tag+'_0'].rotation.y+=.38*drag;
    j['Scarf_'+tag+'_0'].rotation.x-=.12*stride;
   }
   cat.mesh.updateMatrixWorld(true);cat.mesh.skeleton.update();
   return [travelled,0];
  });
 }
 for(let rank=1;rank<=6;rank++){
  for(const key of Object.keys(code))bake(key,key,rank);
  for(const [key,actions] of Object.entries(pairs))for(const dominant of actions)bake(key,dominant,rank);
 }
}

// The five-thrust clip retracts across a forearm pole. Interpolating that
// roll and the counter-rotation of the paw separately can turn a straight
// stab backwards. Interpolate the grip in facing space between exact source
// frames and refit the elbow on one side of the shoulder throughout.
function makeKatanaThrustGrip(cat,THREE,entry,ride){
 const {min,max,sqrt}=Math,j=cat.j;
 const v=(...xyz)=>new THREE.Vector3(...xyz),q=()=>new THREE.Quaternion();
 const pos=b=>b.getWorldPosition(v()),rot=b=>b.getWorldQuaternion(q());
 const down=v(0,-1,0),clamp=x=>max(0,min(1,x));
 const ease=(x,a,b)=>{const r=clamp((x-a)/(b-a));return r*r*(3-2*r)};
 const {meta,sample}=entry,N=Math.ceil(meta.duration*60);
 const anchors=Array.from({length:N+1},(_,i)=>{
  sample(i*meta.duration/N);
  return {grip:pos(j.Moon_Blade),aim:rot(j.Moon_Blade)};
 });
 const forward=v(0,0,1),foreBasis=q().setFromUnitVectors(down,forward);
 return age=>{
  const frame=clamp(age/meta.duration)*N,i=min(N-1,Math.floor(frame)),f=frame-i;
  const grip=anchors[i].grip.clone().lerp(anchors[i+1].grip,f);
  const aim=anchors[i].aim.clone().slerp(anchors[i+1].aim,f);
  if(ride){
   // The sword becomes the footrest while riding. Preserve its world
   // transform through the hand-off and the dismount, then lock the hilt.
   j.Hand_R.quaternion.copy(rot(j.Forearm_R).invert().multiply(aim));
   j.Moon_Blade.quaternion.identity();
   j.Moon_Blade.position.copy(j.Hand_R.worldToLocal(grip));
   if(age<.132||age>1.107)j.Moon_Blade.position.setScalar(0);
   return;
  }
  const blend=ease(age,0,.10)*(1-ease(age,meta.join,meta.duration-.015));
  if(!blend)return;
  const a=j.Forearm_R.position.length(),b=j.Hand_R.position.length();
  const ray=grip.sub(pos(j.Arm_R)),len=max(.01,min(ray.length(),a+b-.0005));
  const pole=v(-.9,-.77,-.32);
  ray.normalize();pole.addScaledVector(ray,-pole.dot(ray)).normalize();
  const d=(a*a-b*b+len*len)/(2*len);
  const top=ray.clone().multiplyScalar(d).addScaledVector(pole,sqrt(max(0,a*a-d*d)));
  const fore=ray.multiplyScalar(len).sub(top);
  const u=q().setFromUnitVectors(down,top.normalize());
  const l=q().setFromUnitVectors(forward,fore.normalize()).multiply(foreBasis);
  j.Arm_R.quaternion.slerp(rot(j.Chest).invert().multiply(u),blend);
  j.Forearm_R.quaternion.slerp(u.invert().multiply(l),blend);
  j.Hand_R.quaternion.slerp(l.invert().multiply(aim),blend);
 };
}
