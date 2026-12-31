// Baked in the same local +Z facing space as the other sword clips.
// The dominant move owns its clock and its hits, never the shape of the edge.
function bakeKatanaPairs({cat,poser,save,THREE}) {
 const pairs=[
  ['b1','slash','cleave','横斩＋下劈',125,0],
  ['b2','reverse','cleave','逆横斩＋下劈',110,0],
  ['b3','slash','rise','横斩＋上挑',110,0],
  ['b4','reverse','thrust','逆横斩＋突刺',78,.68],
  ['b5','thrust','cleave','突刺＋下劈',0,.63]
 ];
 const {min,max}=Math;
 const fit=weaveRankMotion.createFitter(cat);
 const D=THREE.MathUtils.DEG2RAD;
 const ease=(time,start,end)=>{
  const x=max(0,min(1,(time-start)/(end-start)));
  return x*x*(3-2*x);
 };

 // Monotone Hermite channels keep a planted stance still, but let the sword
 // pass through a hit key at speed. All angles are unwrapped degrees.
 function track(keys){
  const slopes=keys.map(([t,...pose],i)=>pose.map((p,k)=>{
   if(!i || i===keys.length-1)return 0;
   const left=keys[i-1],right=keys[i+1];
   const a=(p-left[k+1])/(t-left[0]),b=(right[k+1]-p)/(right[0]-t);
   return a*b>0?2*a*b/(a+b):0;
  }));
  return time=>{
   let i=0;
   while(i<keys.length-2 && keys[i+1][0]<time)i++;
   const [start,...a]=keys[i], b=keys[i+1],dt=b[0]-start;
   const x=max(0,min(1,(time-start)/dt)),w=x*x*(3-2*x);
   return a.map((v,k)=>v+(b[k+1]-v)*w+dt*x*(1-x)*((1-x)*slopes[i][k]-x*slopes[i+1][k]));
  };
 }

 // Do not skate the rear paw along a long sequence of thrusts. Each
 // alternating step has a world-space plant, then a separate recovery.
 function footwork(duration,join,cuts,distance){
  const start=cuts[0].hit*.25, stop=min(join,cuts.at(-1).hit+.065);
  const travel=t=>distance*ease(t,start,stop);
  const feet=[[[0,start,-.296,-.121]],[[0,start,.296,.121]]];
  const steps=Math.ceil(distance/.48), beat=(stop-start)/steps;
  for(let i=0;i<steps;i++){
   const leg=i%2,land=start+(i+1)*beat;
   feet[leg].at(-1)[1]=land-beat;
   feet[leg].push([land,land,(leg ? .292 : -.292),travel(land)+.16]);
  }
  const settle=(duration-join)*.46;
  for(let i=0;i<2;i++){
   const leg=(steps+i)%2,sign=leg?1:-1;
   feet[leg].at(-1)[1]=join+i*settle;
   feet[leg].push([join+(i+1)*settle,duration,.296*sign,distance+.121*sign]);
  }
  return {travel,feet};
 }

 function choreograph(key,dominant,rank,duration,join,cuts){
  const tier=rank===6?2:rank>=3?1:0;
  const heavy=dominant==='cleave',flurry=dominant==='thrust';
  const frames=[];
  // pelvis turn, height, lean, ribcage turn, bank, absolute blade yaw and
  // elevation, grip bearing, vertical offset, extension, offhand lock,
  // blade roll. Negative X is the sword hand in the source skeleton.
  function keyframe(t,yaw,hip,lean,twist,bank,edge,pitch,bearing,drop,reach,lock,roll){
   if(frames.length && frames.at(-1)[0]>=t)throw Error(key+' '+dominant+' phase order '+t);
   frames.push([t,yaw,hip,lean,twist,bank,edge-yaw,pitch,bearing,drop,reach,lock,
    -yaw*.45-twist*.12,-twist/50,roll]);
  }
  const ready=t=>keyframe(t,0,1.01,3,-6,0,-65,-17,-43,-.35,.59,0,36);
  ready(0);
  for(let i=0;i<cuts.length;i++){
   const h=cuts[i].hit, last=i===cuts.length-1;
   const before=i?h-cuts[i-1].hit:h;
   const after=last?join-h:cuts[i+1].hit-h;
   const fast=i>0 && before<.22;
   const wind=h-min(.195,before*(i ? .34 : .54));
   const follow=h+min(.142,after*(last ? (key==='b5' ? .53 : .78) : .25));
   const accent=last && tier===2;
   const power=tier+(heavy ? .44 : 0);
   const side=i%2?1:-1;
   const fold=before<.27 ? .66 : 1-(i%2)*.3;
   const grip=heavy||accent ? 1 : tier ? .32 : 0;
   const bend=.82-.053*power;
   // Load from the legs before the first arc. Fast repeats recover through
   // the centre with a smaller loop than a full shoulder reset.
   if(i===0 && wind>.155){
    const outward=key==='b2'||key==='b4';
    const high=key==='b1'||key==='b2'||key==='b5';
    const s=outward?1:-1;
    keyframe(wind*.53,6*s,.91,10,17*s,-5*s,32*s,high?11:-22,s*16,-.20,.58,grip*.4,56);
   }
   if(i>0 && before>.22 && key!=='b3'){
    const t=h-before*.53;
    if(key==='b1'||key==='b2'){
     const s=key==='b1'?1:-1;
     // Roll up over the near shoulder, keeping the edge ahead of the face.
     keyframe(t,2*s,.88,8,6*s,-4*s,s*8,25,-5,.04,.66,grip,s>0?69:104);
    } else if(key==='b4')keyframe(t,1,.83,11,1,1,-9,15,-13,-.17,.54,0,34);
    else keyframe(t,-6,.90,10,-9,3,-20,2,-12,.09,.57,1,92);
   }
   switch(key){
    case 'b1':
    case 'b2': {
     // Right shoulder to scabbard, or a folded left-to-right back cut.
     // B2 changes the reach as well as handedness to keep the elbow in.
     const near=key==='b1',s=near?1:-1;
     const span=near ? 1 : .83;
     const width=last ? 1 : .72;
     keyframe(wind,-s*(9+power*3),.92+.018*power,6,-s*(22+7*fold),s*5,
      -s*(49+8*power)*fold,30+8*power,-s*span*10,.04+.05*power,.59,grip,near?48:123);
     keyframe(h,-s*2,.87-.025*power,15+power*2,s*3,-s*2,
      near?-4:-14,heavy?-11:-5,near?0:-7,-.12,.735,grip,near?50:127);
     keyframe(follow,14*s,bend,19+power*2,35*s,-7*s,
      s*(59+7*power)*width,-19-2*power,s*(near?8:15),-.30,.60,grip,near?55:131);
     break;
    }
    case 'b3': {
     // Knees lead a low sweep; the second lift is steeper and narrower.
     const span=i ? .57 : 1;
     keyframe(wind,-11*span,bend,20+3*power,-24*span,8,-72*span,-20,-18*span,-.28,.61,grip,27);
     keyframe(h-(h-wind)*.36,-4,.73-.04*power,21,-11*span,5,-28*span,-32,-7,-.21,.64,grip,45);
     keyframe(h,3,.85,10,10*span,0,7*span,-1,-2,-.06,.72,grip,66);
     keyframe(follow,7,1.01,-11,12*span,-4,33*span,62+7*power,-8,.24,.68,grip,82);
     break;
    }
    case 'b4': {
     // Short point first. Release the wrist across the sword-hand flank.
     // Five-hit thrusts use small hooks before the broad terminal hook.
     const full=!flurry||last, span=full?1:.35, height=side*(full ? .035 : .092);
     keyframe(wind,9,.80,11,21,-5,fast?7:i?14:full?30:9,7-4*side,full?-9:-36,-.19+height,.46,0,18);
     keyframe(h,-4,.83,20,-8,3,-5,1,-1,-.15+height,.734,0,15);
     keyframe(follow,-14*span,.78,17,-31*span,7,-(66+6*power)*span,full?8:-7*side,-14*span,-.17,.62,0,21);
     break;
    }
    case 'b5': {
     // Re-aim above each short puncture. Only the terminal point meets
     // the floor, and the hilt starts upward again before the join.
     const height=last ? .13 : .04;
     if(fast)keyframe(wind,-4,.88,14,-7,2,-6,-8,-8,.061,.53,1,87);
     else {
      keyframe(wind,-7,.94,7,-16,4,-14*fold,18+8*power,-9,.18+height,.57,1,87);
      keyframe(h-(h-wind)*.32,-4,.89,13,-4,0,-3,-18,1,.08,.69,1,92);
     }
     keyframe(h,3,bend,25+power*3,6,-3,1,last?-44:-27+side*5,-5,last?-.20:-.04,.69,1,93);
     keyframe(follow,4,bend-.03,26+power*2,8,-3,4,last?-48:-29+side*5,-6,last?-.14:-.02,.61,1,94);
     break;
    }
   }
  }
  // Hold the exit direction until the next action may legally begin.
  switch(key){
   case 'b1':keyframe(join,10,.81,16,36,-7,70,-24,5,-.31,.56,0,50);break;
   case 'b2':keyframe(join,-11,.81,14,-32,6,-74,-22,-20,-.29,.61,0,129);break;
   case 'b3':keyframe(join,5,.982,-8,9,-4,26,74,-11,.22,.68,.67,82);break;
   case 'b4':keyframe(join,-12,.81,14,-34,8,-79,1,-19,-.19,.61,0,22);break;
   case 'b5':keyframe(join,-3,.84,15,-6,2,-12,-22,-7,.04,.56,1,91);break;
  }
  ready(duration);
  const pose=track(frames);
  const stride=flurry?[.43,.87,key==='b4'?2.18:1.72][tier]:
   [heavy ? .26 : .32,heavy ? .56 : .74,heavy ? .93 : 1.29][tier];
  return {pose,end:duration,...footwork(duration,join,cuts,stride)};
 }

 for(const [key,left,right,label,angle,width] of pairs){
  for(const dominant of [left,right])for(let rank=1;rank<=6;rank++){
   const plan=poser.set([[dominant]],{ranks:[rank]}),n=plan.moves[0];
   const {duration,join,stats}=n;
   // Match Bake.cjs exactly, including the distinct rise and cleave accents.
   const cuts=plan.cuts.map(({a,b,hit,damage})=>({
    a,b,hit:hit??(dominant==='cleave'?max(a,b-.06):a+(b-a)*(dominant==='rise'?.43:.54)),
    damage:damage||n.damage
   }));
   const id=key+dominant[0].toUpperCase()+dominant.slice(1)+rank;
   const meta={id,key,label,rank,dominant,angle,width,duration,join,cuts,
    reach:stats.reach,lift:key==='b3'?weaveRanks.get('rise',rank).lift:0,
    hang:key==='b3'?weaveRanks.get('rise',rank).hang:0};
   const motion=choreograph(key,dominant,rank,duration,join,cuts);
   const rig={key:key==='b3'?'rise':'cleave',motion};
   save(meta,t=>{
    const state=weaveRankMotion.sample(rig,t);
    state.blade.roll=motion.pose(t)[13]*D;
    state.amount=ease(t,0,min(.20,cuts[0].hit*.55))*(1-ease(t,duration-.18,duration-.010));
    cat.j.Moon_Blade.position.set(0,0,0);
    cat.j.Blade_Edge.scale.setScalar(1);
    cat.pose('walk',0,0,0,0,state);
    fit(rig,t,state,{});
    return [motion.travel(t),0];
   });
  }
 }
}
