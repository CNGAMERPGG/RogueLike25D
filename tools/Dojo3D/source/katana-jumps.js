// Jump attacks inherit the source damage and carry every stroke through one arc.
function bakeKatanaJumps({cat,poser,save,THREE,base}) {
 const {min,max,sin,cos,sqrt,PI}=Math;
 const v=(...p)=>new THREE.Vector3(...p), q=()=>new THREE.Quaternion();
 const j=cat.j,down=v(0,-1,0),right=v(1,0,0);
 const pos=b=>b.getWorldPosition(v()), rotation=b=>b.getWorldQuaternion(q());
 const mix=(a,b,k)=>a+(b-a)*k;
 const clamp=x=>max(0,min(1,x));
 function ease(x,start,end){
  const s=clamp((x-start)/(end-start));
  return s*s*(3-2*s);
 }
 // Frames at 60 Hz: toe-off, apex, plant, height, forward distance,
 // then each contact. The descending slam and terminal ground pin share
 // their final damage event with the plant. Neither adds a landing hit.
 const attacks={
  slash:  [[6,21,39,.765,.58,18], [7,25,45,.83,.82,24], [7,35,60,.90,1.21,24,48]],
  reverse:[[6,20,36,.765,.58,15], [6,22,40,.82,.69,14,30], [6,28,53,.91,.93,14,24,33,45]],
  rise:   [[6,23,41,.90,.45,15], [8,26,47,.96,.61,17], [7,39,58,.99,.88,15,35]],
  cleave: [[7,18,27,.619,.54,27], [8,22,35,.69,.65,35], [8,27,47,.76,.92,32,47]],
  thrust: [[6,20,39,.675,1.65,17], [6,29,60,.72,1.89,15,23,31,39,49], [7,25,61,.79,4.40,19,26,33,40,47]]
 };
 const codes={slash:'H',reverse:'R',rise:'U',cleave:'D',thrust:'P'};
 function route(key,dominant,tier){
  const [start,peak,end,height,travel,...hits]=attacks[dominant][tier];
  const last=hits.at(-1);
  switch(key){
   // Drive diagonally out of the shoulder. The feet catch the low exit.
   case 'b1': return [start,max(start+12,last-(hits.length===1?7:15)),last+9,.72+.043*tier,.58+.20*tier,...hits];
   case 'b2': return [start,hits.length===1?max(start+11,last-5):Math.round((hits[0]+last)*.5),
                      last+11,.73+.044*tier,.59+.16*tier,...hits];
   // A sweeping first slash can wind up longer than a plain uppercut.
   case 'b3': return [start,last+4,last+22,.88+.05*tier,.55+.22*tier,...hits];
   case 'b4': return [start,peak,last+12,height,dominant==='thrust'?[1.1,1.56,2.01][tier]:travel,...hits];
   case 'b5': {
    // Leave the single thrust time to clear the shoulder before pinning.
    if(last<24)hits[0]=26;
    const pin=hits.at(-1);
    return [start,hits.length===1?pin-10:pin-16,pin,.65+.044*tier,.61+.364*tier,...hits];
   }
   default:return [start,peak,end,height,travel,...hits];
  }
 }

 // One strictly increasing clock for pose, contact and trail bounds. Soft
 // slopes across a knot avoid halting the hands between repeated thrusts.
 function retime(source,frames){
  const slopes=frames.map((t,i)=>{
   const l=max(0,i-1),r=min(frames.length-1,i+1);
   const a=(source[l+1]-source[l])/(frames[l+1]-frames[l]);
   const b=(source[r]-source[r-1])/(frames[r]-frames[r-1]);
   return 2*a*b/(a+b);
  });
  function seconds(f){
   let i=0;
   while(i<frames.length-2&&f>frames[i+1])i++;
   const dt=frames[i+1]-frames[i],s=clamp((f-frames[i])/dt);
   return mix(source[i],source[i+1],s*s*(3-2*s))+
    dt*s*(1-s)*((1-s)*slopes[i]-s*slopes[i+1]);
  }
  function time(secondsInClip){
   let a=0,b=frames.at(-1);
   for(let i=0;i<32;i++){
    const mid=(a+b)/2;
    if(seconds(mid)<secondsInClip)a=mid;else b=mid;
   }
   return (a+b)/120;
  }
  return {seconds,time};
 }

 // Replant both legs in the rotating hip frame. The shin and thigh follow
 // fixed-length IK with a forward knee pole, independently of blade pitch.
 function leg(side,foot,pitch,bank,weight){
  const tag=side<0?'R':'L',upper=j['Thigh_'+tag],lower=j['Shin_'+tag],paw=j['Paw_'+tag];
  const a=lower.position.length(),b=paw.position.length();
  const root=rotation(j.Root),u=foot.applyQuaternion(root).sub(pos(upper));
  const span=max(.08,min(a+b-.0004,u.length()));
  u.normalize();
  const bend=v(.27*side,0,1).applyQuaternion(root);
  bend.addScaledVector(u,-u.dot(bend)).normalize();
  const h=(a*a-b*b+span*span)/(2*span);
  const thigh=u.clone().multiplyScalar(h).addScaledVector(bend,sqrt(max(0,a*a-h*h)));
  const shin=u.multiplyScalar(span).sub(thigh);
  const point=(bone,aim)=>bone.quaternion.slerp(rotation(bone.parent).invert().multiply(aim),weight);
  point(upper,q().setFromUnitVectors(down,thigh.normalize()));
  point(lower,q().setFromUnitVectors(down,shin.normalize()));
  point(paw,root.multiply(q().setFromEuler(new THREE.Euler(pitch,.174*side,bank,'YXZ'))));
 }

 function bake(ground){
  const {meta}=ground,{key,id,rank}=meta;
  const dominant=meta.dominant||key,tier=rank===6?2:rank>=3?1:0;
  const [start,peak,end,height,distance,...hits]=route(key,dominant,tier);
  const last=hits.at(-1),rise=key==='rise'||key==='b3',pin=key==='b5';
  const slam=key==='cleave'||pin,ride=key==='thrust'&&rank===6;
  const outward=key==='reverse'||key==='b2'||key==='b4';
  const jumpId=codes[key]?'J'+codes[key]+rank:'J'+id;
  if(hits.length!==meta.cuts.length || !(start<peak&&peak<end&&last<=end))
   throw Error('Invalid leap timeline: '+jumpId);
  const ready=max(meta.join,meta.cuts.at(-1).b);
  const join=end+(slam?10:7)+tier*2;
  let finish=join+max(13,Math.round((meta.duration-ready)*46));
  if(finish/60*60>finish)finish++; // Keep the bake on integral frame boundaries.
  // A standing cleave intersects the upper body before the low finish.
  // In a plunge the final hit sits at the bottom of the arc, on the floor.
  const contacts=meta.cuts.map((c,i)=>key==='cleave' ? c.b-(i===hits.length-1 ? .001 : .016) : c.hit);
  const clock=retime([0,...contacts,ready,meta.duration],[0,...hits,join,finish]);
  const grip=key==='thrust' && rank>=3 ? makeKatanaThrustGrip(cat,THREE,ground,ride) : null;
  const cuts=meta.cuts.map((c,i)=>({...c,a:clock.time(c.a),hit:hits[i]/60,b:min(join/60,clock.time(c.b))}));
  const jump={...meta,id:jumpId,label:'跳跃＋'+meta.label,dominant,motion:'jump',
   landing:end/60,join:join/60,duration:finish/60,cuts};
  save(jump,t=>{
   const f=t*60,source=clock.seconds(f);
   ground.sample(source);
   if(grip)grip(source);
   const phase=(f-peak)/(f<peak?peak-start:end-peak);
   // A short suspension at the top of a rising cut, then a committed fall.
   const altitude=height*max(0,1-phase*phase)*(rise?1+.22*phase*phase:1);
   const u=clamp((f-start)/(end-start)),d=clamp(phase);
   const flight=ease(f,start,start+5)*(1-ease(f,end-6,end));
   const wind=ease(f,0,start*.72)*(1-ease(f,start*.72,start+4));
   const plant=ease(f,end-1,end+3)*(1-ease(f,end+3,join+2));
   const catchBlade=slam?ease(f,peak,last)*(1-ease(f,last,join)):0;
   const twist=(outward?-1:1)*sin(PI*u);
   // Smooth accelerated take-off and deceleration around a nearly ballistic
   // traverse. Thrust flight shares the same arc as the rider and sword.
   const speed=ride ? .46 : slam ? .18 : .28;
   const travel=distance*(u-speed*sin(2*PI*u)/(2*PI));
   if(ride){
    // The source rider already lifts its feet above the floor. Subtract
    // this built-in clearance before applying the one runtime jump arc.
    const foot=min(pos(j.Paw_R).y,pos(j.Paw_L).y);
    const heightInPose=max(0,foot-.157);
    j.Hips.position.y-=heightInPose;
    const pitch=.15*flight*d;
    j.Hips.quaternion.premultiply(q().setFromAxisAngle(right,pitch));
    j.Head.rotation.x-=pitch*.73;
   }else{
    const knee=1-ease(f,finish-4,finish);
    const coil=sin(PI*u);
    const low=slam ? .83 : rise ? .91 : .865;
    j.Hips.position.y=mix(j.Hips.position.y,low+.047*coil,flight*.72)-.152*wind-.128*plant;
    const lead=.11*wind+.035*plant+(slam ? .21*d : rise ? -.085 : .047)*flight+.045*catchBlade;
    j.Chest.rotation.x+=lead;
    j.Head.rotation.x-=lead*.62;
    j.Chest.rotation.z-=.092*twist;
    // Fold the ribcage over the contact. Both grips move together, and
    // neither the plunge nor the pin can lever the feet off the surface.
    const contact=slam && Math.abs(f-end)<.001;
    for(let k=0;k<3;k++){
     const point=j.Blade_Edge.localToWorld(v(.113,1.286,0));
     const delta=.025-point.y-altitude;
     if(Math.abs(delta)<.001 || (!contact && delta<0))break;
     const torso=pos(j.Chest);
     const sweep=v(point.z-torso.z,0,torso.x-point.x);
     const angle=max(-.05,min(.32,delta/max(.1,sweep.length())));
     const adjust=q().setFromAxisAngle(sweep.normalize(),-angle).multiply(rotation(j.Chest));
     j.Chest.quaternion.copy(rotation(j.Hips).invert().multiply(adjust));
    }
    // Exchange the knees once around the apex. A spinning cut draws in the
    // trailing foot, while a plunge tucks both feet under the pelvis.
    const change=1-2*ease(f,peak-5,peak+5);
    const tuck=flight*(.80+.20*coil);
    for(const side of [-1,1]){
     const leadLeg=side*(outward?1:-1)*change;
     const lift=tuck*((slam ? .21 : .15)+.062*leadLeg+.025*tier);
     const pitch=tuck*(.41-.20*leadLeg);
     const spread=mix(.293,slam ? .277 : .217,tuck);
     const stride=mix(.121*side,(slam ? .13 : .235)*leadLeg-.14,tuck);
     const y=.157*cos(pitch)+.263*sin(pitch)+lift;
     leg(side,v(side*spread,y,stride),pitch,-side*.108*tuck,knee);
    }
   }
   // Scarf and tail respond to vertical acceleration and counter the cut.
   j.Tail_0.rotation.x+=.39*flight-.25*wind+.19*plant;
   j.Tail_0.rotation.y-=.35*twist;
   for(const s of ['A','B']){
    j['Scarf_'+s+'_0'].rotation.x+=.27*flight*phase-.14*plant;
    j['Scarf_'+s+'_0'].rotation.y+=.19*twist;
   }
   j.Root.updateMatrixWorld(true);
   return [travel,altitude];
  });
 }

 for(const entry of base.values()){
  const {id,key}=entry.meta;
  if((codes[key] && id===key+entry.meta.rank) || /^b[1-5][A-Z]/.test(id))bake(entry);
 }
}
