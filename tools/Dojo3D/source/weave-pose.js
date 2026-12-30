// Pose the actual skinned sword cat: feet and hips follow the current
// movement, while hand, wrist and shoulder follow the attack timeline.
function makeWeavePoser(cat){
 const M=moonMotion,clamp=x=>Math.max(0,Math.min(1,x));
 const sm=(t,a,b)=>{let f=clamp((t-a)/(b-a));return f*f*(3-2*f)};
 const lerp=(a,b,k)=>a+(b-a)*k;
 const fit=weaveRankMotion.createFitter(cat);
 let plan,active;
 const iai=iaiChoreography({cat:{...cat,pose(mode,t,w,r,run,a){
  if(active&&a?.mode==='iai')layer(a,active);
  return cat.pose(mode,t,w,r,run,a);
 }}});
 function set(list,params={}){
  plan=weaveTimeline(list,params,iai);return plan;
 }
 function layer(s,f){
  const {n,u,t,height,air,j}=f;
  const body=s.body;
  if(n.dash){
   const d=M.dodge(.31*clamp(u/n.slide)+Math.max(0,u-n.slide));
   const w=sm(u,0,.052)*(1-sm(u,n.slide*.78,n.slide+.191));
   for(const i of [4,5,6,7,8,9,17])body[i]=lerp(body[i],d.body[i],w);
   body[0]=lerp(body[0],.64,w*(n.key==='cleave'?.43:.81));
   body[1]=lerp(body[1],.60,w*.55);
   body[3]-=.045*w;
   s.dash=f.dash;
  }
  if(j&&t<j.land+.2){
   const q=plan.flightClock(j,t),elapsed=t-j.land;
   const ratio=q/j.flight;
   const pose=M.jump(M.lift+(M.fall-M.lift)*ratio+Math.max(0,elapsed));
   const weight=sm(height,0,.135)*(n.dash?.42:1);
   for(const i of [4,5,6,7,8,9,17])body[i]=lerp(body[i],pose.body[i],weight);
   body[0]=lerp(body[0],pose.body[0],weight*.63);
   if(n.recipe?.id==='JD'){
    body[1]-=.09*weight;
    if(elapsed>=0)body[0]-=.06*Math.sin(Math.PI*clamp(elapsed/.172));
   }else if(elapsed>0&&elapsed<.184){
    // Absorb the landing with the knees without driving the edge through the floor.
    body[0]-=(n.key==='cleave'?.053:.114)*Math.sin(Math.PI*elapsed/.184);
   }
  }
  if(n.recipe?.id==='JH'||n.recipe?.id==='JR'){
   const sign=n.key==='slash'?1:-1;
   const curl=sm(u,.075,.263)*(1-sm(u,.42,.627));
   body[4]+=.32*sign*curl;body[7]-=.32*sign*curl;
   body[3]-=.129*sign*curl;
   s.blade.pitch+=(.07-.31*sm(u,.26,.434))*curl;
  }
  if(n.recipe?.id==='JP')body[1]+=.21*sm(u,.105,.236)*(1-sm(u,.34,.56));
  s.height=height;
 }
 function localPose(f){
  const {n,t,u,age,a,j}=f;
  // Both IK and cached trails are in local facing space, even when the
  // previous render placed the skeleton high above the floor.
  cat.j.Root.position.set(0,0,0);
  cat.j.Moon_Blade.position.set(0,0,0);
  cat.j.Blade_Edge.scale.setScalar(1);
  const pose=s=>cat.pose('walk',0,0,0,0,s);
  if(!n)return pose(null);
  if(a){
   active=f;
   iai.pose(a,false);
   active=null;
   if(!n.release&&!n.follow&&u>n.join){
    // Without a draw attack, unwind into a neutral grip. Do not replay
    // the finishing pose of the attack that preceded the charge.
    const relax=sm(u,n.join+.14,n.duration);
    if(relax>0){
     if(!plan.rest){
      const here=snapshot();localPose({});plan.rest=snapshot();
      blend(here,1);
     }
     blend(plan.rest,relax);
    }
   }
   return;
  }
  if(n.motion){
   const s=weaveRankMotion.sample(n,age);
   layer(s,f);pose(s);fit(n,age,s,f);
  }else if(n.clip){
   const s=M.sample(n.clip,age);
   layer(s,f);pose(s);
  }else if(n.key==='guard'){
   const miss=n.outcome==='miss',age=u-n.contact;
   const s=M.block(miss?Math.max(0,age):u,u-n.join,miss?-1:age,n.outcome==='perfect');
   if(miss&&age>=0){
    const hit=sm(age,0,.085)*(1-sm(age,.11,.444));
    s.body[1]-=.43*hit;s.body[2]-=.57*hit;s.body[0]-=.185*hit;
    s.blade.ue+=.56*hit;s.blade.pitch-=.68*hit;
   }
   layer(s,f);pose(s);
  }else if(n.jump){
   const arc=n.flight;
   const local=t<arc.lift?M.lift*clamp(u/(arc.lift-n.start)):
    M.lift+(M.fall-M.lift)*plan.flightClock(arc,t)/arc.flight+Math.max(0,t-arc.land);
   const s=M.jump(local);
   if(n.boost){
    const kick=sm(u,0,.078)*(1-sm(u,.174,.4));
    s.body[4]+=.38*kick;s.body[7]-=.36*kick;s.body[8]+=.145*kick;
    s.body[2]-=.41*kick;
   }
   if(n.dash){layer(s,f);s.body[1]+=.166*f.dash}
   pose(s);
  }else{
   const s=M.dodge(u,n.chain?0:Infinity);
   if(j&&t<=j.land+.1)layer(s,f);
   pose(s);
  }
 }
 const snapshot=()=>cat.bones.map(b=>[b.position.clone(),b.quaternion.clone(),b.scale.clone()]);
 function blend(target,weight){
  cat.bones.forEach((b,i)=>{
   const [p,q,s]=target[i];
   b.position.lerp(p,weight);b.quaternion.slerp(q,weight);b.scale.lerp(s,weight);
  });
  cat.mesh.updateMatrixWorld(true);cat.mesh.skeleton.update();
 }
 function pose(f){
  const {n,u}=f;
  const weight=n&&u<n.blend?1-sm(u,0,n.blend):0;
  if(weight&&!n.inPose){
   const prev=plan.moves[n.index-1];
   localPose(prev?plan.at(n.start,prev):{});
   n.inPose=snapshot();
  }
  localPose(f);
  if(weight)blend(n.inPose,weight);
 }
 return {set,pose};
}
