// C study. Palm geometry is built around the weapon socket rather than an open mitten.
// Grip Y runs down the tang, X points back along the wrist. The blade has no animation tracks.
function fitPaw(h,s){
 if(s<0){
  ball(h,P.night,[.077,-.015,-.019],[.102,.129,.096],10,6);
  ball(h,P.fur,[.028,-.009,-.068],[.104,.117,.063],10,6);
  for(let k=-1;k<=1;k++){
   const y=.063*k-.005,x=.003*k;
   ball(h,P.fur2,[x-.055,y,-.051],[.059,.039,.061],9,5);
   ball(h,P.fur,[x-.074,y,.019],[.046,.037,.059],9,5);
   ball(h,P.fur2,[x-.034,y,.069],[.042,.033,.031],8,4);
  }
  ball(h,P.fur2,[.056,.048,.073],[.056,.062,.057],10,5);
  line(h,P.fur2,[.069,.071,.07],[-.027,.087,.066],.046,.042);
  ball(h,P.slate,[-.034,.085,.073],[.039,.03,.03],8,4);
 }else{
  ball(h,P.fur,[0,.034,0],[.097,.122,.1],9,6);
  for(let k=-1;k<=1;k++){
   ball(h,P.fur2,[.015,-.043,.061*k],[.076,.081,.043],8,5);
   ball(h,P.fur,[-.033,-.076,.06*k],[.06,.048,.04],8,5);
  }
  ball(h,P.fur2,[-.062,.008,.066],[.052,.076,.059],9,5);
 }
}
// Continuous skinned chains. Each ring is shared by the neighbouring facets.
function chain(parent,name,coords,wide,thin,colors,kind){
 const points=coords.map(V),nodes=[],sections=[];
 for(let i=0;i<points.length;i++){
  const bone=joint(name+'_'+i,i?nodes.at(-1):parent,i?points[i].clone().sub(points[i-1]):points[i]);
  nodes.push(bone);
 }
 const binding=nodes[0],root=points[0],n=kind==='tail'?10:8;
 binding.skin=p=>{
  const rest=p.clone().add(root);
  const ds=points.map((a,i)=>[i,rest.distanceToSquared(a)]).sort((a,b)=>a[1]-b[1]);
  const a=ds[0][0],b=ds[1][0],t=Math.min(.14,ds[0][1]/(ds[0][1]+ds[1][1])*.32);
  return [nodes[a].userData.slot,nodes[b].userData.slot,1-t,t];
 };
 for(let i=0;i<points.length;i++){
  const a=points[i].clone().sub(root),tangent=points[Math.min(i+1,points.length-1)].clone().sub(points[Math.max(0,i-1)]).normalize();
  const up=kind==='tail'?AZ.clone():v(.06,.97,Math.sin(i*.7)*.35);
  const right=up.clone().cross(tangent).normalize(),normal=tangent.clone().cross(right).normalize();
  const ring=Array.from({length:n},(_,j)=>{
   const u=j*tau/n;
   const pt=a.clone().addScaledVector(normal,wide[i]*cos(u)).addScaledVector(right,thin[i]*sin(u));
   if(kind!=='tail')pt.y+=Math.abs(sin(u))*.021;
   return pt;
  });
  if(i>0)for(let k=0;k<n;k++){
   const l=(k+1)%n,prev=sections[i-1];
   quad(binding,colors(i,k),prev[k],prev[l],ring[l],ring[k],true);
  }
  sections.push(ring);
 }
 polygon(binding,colors(0,0),sections[0]);polygon(binding,colors(points.length-1,0),sections.at(-1),true);
 return nodes;
}
const tailPts=[[.01,-.048,-.15],[.042,-.158,-.39],[.112,-.336,-.61],[.284,-.46,-.756],[.502,-.507,-.84],[.753,-.453,-.909],[.983,-.311,-.941],[1.069,-.088,-.933],[1.03,.114,-.936],[.886,.223,-.938],[.72,.193,-.967],[.64,.117,-.982]];
const radii=[.08,.077,.082,.086,.091,.102,.111,.113,.115,.102,.079,.011];
tailBones.push(...chain(hip,'Tail',tailPts,radii,radii,(i,k)=>i===6?P.bronze:i===7?P.gold:i===11?P.slate:k===7||k===8?P.fur2:P.fur,'tail'));
streamers.push(chain(spine,'Scarf_A',[[.067,.672,-.323],[.181,.748,-.471],[.308,.824,-.601],[.502,.867,-.742],[.701,.842,-.853],[.953,.815,-.946],[1.187,.846,-1.007],[1.39,.934,-1.033],[1.528,1.032,-1.053]],
 [.055,.126,.131,.121,.117,.125,.112,.069,.004],[.055,.052,.058,.043,.028,.033,.033,.021,.002],
 (i,j)=>j===0||j===7?P.silk:j===3||j===4?P.shade:j===1||j===6?P.scarlet:P.cloth,'cloth'));
streamers.push(chain(spine,'Scarf_B',[[.069,.624,-.313],[.174,.625,-.511],[.307,.614,-.741],[.458,.532,-.903],[.605,.431,-1.033],[.821,.402,-1.147],[1.08,.448,-1.245],[1.243,.532,-1.296]],
 [.053,.088,.104,.102,.094,.092,.071,.004],[.035,.037,.033,.045,.036,.043,.027,.002],
 (i,j)=>j===0||j===7?P.scarlet:j===3||j===4?P.wine:i===6?P.bronze:P.cloth,'cloth'));
const mesh=bake();
const worldQ=node=>node.getWorldQuaternion(q());
function absQ(node,rot){node.quaternion.copy(worldQ(node.parent).invert().multiply(rot))}
function aimBlade(b,d,reference,roll){
 const y=V(d).normalize(),x=y.clone().cross(V(reference)).normalize(),z=x.clone().cross(y).normalize();
 absQ(b,q().setFromRotationMatrix(new T.Matrix4().makeBasis(x,y,z)).multiply(q().setFromAxisAngle(dirY,roll)));
}
function two(first,second,l1,l2,goal,pole){
 const origin=first.getWorldPosition(v()),delta=V(goal).sub(origin);
 const dist=clamp(delta.length(),Math.abs(l1-l2)+.001,l1+l2-.0002);
 delta.normalize();
 const aim=V(pole);aim.addScaledVector(delta,-aim.dot(delta)).normalize();
 const h=(l1*l1-l2*l2+dist*dist)/(2*dist);
 const ab=delta.clone().multiplyScalar(h).addScaledVector(aim,sqrt(Math.max(0,l1*l1-h*h)));
 const bc=delta.clone().multiplyScalar(dist).sub(ab);
 absQ(first,q().setFromUnitVectors(down,ab.normalize()));absQ(second,q().setFromUnitVectors(down,bc.normalize()));
}

// Heel contact / planted foot / toe-off / swing. Stance moves exactly as far
// backwards as the courtyard advances. The end pivots are on the sole.
const durations={idle:3.6,walk:.8,run:.60},speed=1.95,stride=durations.walk*speed;
if(typeof moonMotion!=='undefined')Object.assign(durations,moonMotion.durations);
const runSpeed=4.1,runStride=durations.run*runSpeed;
const smooth=u=>{const x=clamp(u);return x*x*(3-2*x)};
function stepAt(u){
 const stance=.558,travel=(1-stance)*stride;
 const reach=.410;
 let pitch,z,clearance=0;
 if(u<stance){
  pitch=-.158*(1-smooth(u/.105))+.455*smooth((u-.409)/.149);
  z=reach-stride*u;
 }else{
  const t=(u-stance)/(1-stance);
  pitch=.455*(1-smooth((t-.07)/.69))-.158*smooth((t-.64)/.36);
  z=reach-stance*stride+stride*t*t*(3-2*t)-travel*t;
  clearance=.134*sin(t*PI)**2;
 }
 const pivot=pitch<0?-.135:.263;
 const height=.157*cos(pitch)+pivot*sin(pitch)+clearance;
 z+=pivot*(1-cos(pitch))+.156*sin(pitch);
 return {height,z,pitch};
}
// Support occupies 38% of a stride. The two flight intervals are followed by
// a low catch, a toe push, heel recovery and a forward reach. Tangents are
// in units per stride so the foot is already travelling backwards at landing.
const toeOff=.38,reach=.302,roll=.646,plant=-.073;
const sole=p=>Math.max(.157*cos(p)+(p<0?-.135:.263)*sin(p),.136*cos(p)+.296*sin(p));
const pivotZ=p=>(p<0?-.135:.263)*(1-cos(p))+.156*sin(p);
// phase, ankle z, sole clearance, pitch, dz, dclearance, dpitch
const runningSwing=[
 [toeOff,reach-runStride*toeOff+pivotZ(roll),0,roll,-runStride,0,0],
 [.451,-.639,.081,1.020,-1.30,1.84,5.51],
 [.525,-.665,.214,1.173,.81,1.05,-1.22],
 [.603,-.468,.230,.974,3.74,-.44,-4.56],
 [.704,-.038,.147,.471,4.27,-.59,-5.25],
 [.805,.356,.132,.042,2.58,-.215,-2.55],
 [.888,.476,.092,-.131,0,-1.044,0],
 [1,reach+pivotZ(plant),0,plant,-runStride,0,0]
];
function runAt(u){
 if(u<=toeOff){
  const pitch=plant*(1-smooth(u/.069))+roll*smooth((u-.178)/(toeOff-.178));
  return {pitch,z:reach-runStride*u+pivotZ(pitch),height:sole(pitch)};
 }
 let n=1;while(n<runningSwing.length-1&&runningSwing[n][0]<u)n++;
 const p=runningSwing[n-1],q=runningSwing[n],span=q[0]-p[0],t=(u-p[0])/span;
 const interp=i=>p[i]+(q[i]-p[i])*smooth(t)+span*t*(1-t)*((1-t)*p[i+3]-t*q[i+3]);
 const pitch=interp(3);
 return {pitch,z:interp(1),height:sole(pitch)+interp(2)};
}
function alignArm(b,x,pitch){
 const a=sqrt(1-x*x),dir=v(x,-a*cos(pitch),a*sin(pitch));
 absQ(b,q().setFromUnitVectors(down,dir));
 return dir;
}
// Orient the upper arm, then derive the forearm and closed fist from the
// plane of the cutting edge. A bounded grip angle keeps the cap off the cuff.
function bladeSwing(arm,low,hand,blade,w){
 const {ua,ue,yaw,pitch,roll,cant}=blade;
 const dir=(a,e)=>v(sin(a)*cos(e),sin(e),cos(a)*cos(e));
 const upper=dir(ua,ue),y=dir(yaw,pitch);
 const tangent=v(cos(yaw),0,-sin(yaw));
 const normal=y.clone().cross(tangent);
 const x=tangent.multiplyScalar(-cos(roll)).addScaledVector(normal,sin(roll));
 const z=x.clone().cross(y);
 const fwd=y.clone().multiplyScalar(sin(cant)).addScaledVector(x,-cos(cant));
 const uq=worldQ(arm),lq=worldQ(low),hq=worldQ(hand);
 absQ(arm,uq.slerp(q().setFromUnitVectors(down,upper),w));
 absQ(low,lq.slerp(q().setFromUnitVectors(down,fwd),w));
 absQ(hand,hq.slerp(q().setFromRotationMatrix(new T.Matrix4().makeBasis(x,y,z)),w));
}
function pose(mode='idle',time=0,moving=mode==='idle'?0:1,breathTime=mode==='idle'?time:0,runBlend=mode==='run'?1:0,action=null){
 let cancel=null;
 if(action?.cancelFrom){
  pose(mode,time,moving,breathTime,runBlend,action.cancelFrom);
  cancel=bones.map(b=>[b.position.clone(),b.quaternion.clone()]);
 }
 const clip=typeof moonMotion!=='undefined'&&Object.hasOwn(moonMotion.durations,mode);
 if(clip){action=moonMotion.sample(mode,time);mode='idle';time=moving=breathTime=runBlend=0}
 // All IK is in facing space. Apply the boost spin and the clip translation
 // last so the hands never have to compensate for movement of the root.
 base.quaternion.identity();
 const k=action?.amount||0,d=action?.body,into=(value,key)=>k?value+(d[key]-value)*k:value;
 const dash=action?.dash||0,air=action?.kind==='jump'?k*smooth((action.airTime+.054)/.16)*smooth(-action.hit/.164):0;
 const w=clamp(moving),fast=w*clamp(runBlend),slow=w-fast;
 const cycle=time/(mode==='run'?durations.run:durations.walk);
 const a=cycle*tau,r=breathTime*tau/durations.idle;
 const step=cos(a),balance=sin(a-.156),bounce=-cos(a*2-.86);
 const calm=sin(r-.42)*(1-w),rest=(1-w);
 const sway=.042*balance*slow+.034*sin(a+.39)*fast+.009*sin(r)*rest;
 const push=-cos(2*a-1.709);
 base.position.set(0,0,0);
 hip.position.set(sway,1.010+.018*calm+slow*(.027*bounce-.014)+fast*(.079*push-.052),.004*calm);
 hip.rotation.set(.018+.048*w+.035*fast,-slow*.179*step-.211*fast*cos(a+.286)+.043*rest-.012*calm,-.046*w*balance+.014*calm,'YXZ');
 spine.rotation.set(.061+.078*w+.211*fast+.013*calm+.033*fast*cos(2*a-1.29),
    slow*.318*cos(a-.12)+fast*.451*cos(a+.054)-.145*rest-.024*calm,
    .075*w*balance-.025*calm+.038*fast*sin(a+.155),'YXZ');
 head.position.y=1.021;
 head.rotation.set(-.14+w*(-.061+.022*cos(2*a-1.55))+.021*cos(r)*rest-fast*(.169+.039*cos(2*a-1.05)),
   .192*rest-.114*w*cos(a-.01)-.095*fast*cos(a-.035)+.046*sin(r-.63)*rest,.03*rest+.015*calm-.018*w*balance-.04*fast*sin(a),'YXZ');
 if(k){
  hip.position.set(sway*(1-k)-.24*d[3]*k,into(hip.position.y,0),hip.position.z*(1-k));
  hip.rotation.set(.018+(hip.rotation.x-.018)*(1-k),hip.rotation.y*(1-k)+.20*d[2]*k,hip.rotation.z*(1-k),'YXZ');
  spine.rotation.set(into(spine.rotation.x,1),spine.rotation.y*(1-k)+.8*d[2]*k,into(spine.rotation.z,3),'YXZ');
  head.rotation.set(head.rotation.x*(1-k)+k*(-.105-.73*d[1]-.125*air+.045*dash),
    head.rotation.y*(1-k)-.63*d[2]*k,head.rotation.z*(1-k)-.56*d[3]*k,'YXZ');
 }
 // The rear mount clears the trouser panel, the left hand and the tail.
 sheath.position.set(.327,.052,-.053);
 aimBlade(sheath,v(.142+(.024*w*step-.11*fast)*(1-k)-.106*k,-.257+(-.023*w*cos(2*a-1.37)+.044*fast)*(1-k)+.122*k,-.95),[1,0,0],-.24);
 for(const {s,leg,shin,foot,arm,low,hand,ear} of limbs){
  const u=((cycle+(s>0?0:.5))%1+1)%1;
  const g=stepAt(u),h=runAt(u),yaw=s*(.32*rest+.077*slow+.045*fast);
  const legKey=s<0?4:7,pitch=into(g.pitch*slow+h.pitch*fast,legKey+2);
  const fp=v(s*into(.296*rest+.184*slow+.159*fast,17),
    Math.max(sole(pitch),(.157*rest+g.height*slow+h.height*fast)*(1-k)+k*(sole(pitch)+(d?.[legKey+1]||0))),
    into(s*.121*rest+g.z*slow+h.z*fast,legKey));
  two(leg,shin,lengths[0],lengths[1],fp,[s*((.474*rest+.185*slow+.1*fast)*(1-k)+.286*k),0,1]);
  absQ(foot,eul(pitch,yaw*(1-k)+s*.138*k,0));
  // Asymmetric arm swing. Fixed segment lengths, continuously varying shoulder
  // and elbow flexion, with no singular pole vector at the back of the stride.
  const R=s<0,phase=-s*cos(a-.31);
  const pump=-s*cos(a+.079);
  const upper=R?-.124+(.224*phase-.075)*slow+.042*calm+fast*(-.396+.41*pump):
                 -.198+(.515*phase-.009)*slow-.036*calm+fast*(-.237+.704*pump);
  const lower=upper+(R?1.004+.048*w*sin(a-.5)-.018*calm+.046*fast:
                 .802-.096*slow-.123*cos(a-.77)*slow+.018*calm+fast*(.448+.175*pump));
  const sideR=.692+.028*w*cos(a-.46)+.014*calm,sideL=.521+.036*w*sin(a);
  alignArm(arm,s*(R?into(sideR,16):sideL*(1-k)+k*(.582+.133*air)),into(upper,R?10:12));
  const fwd=alignArm(low,s*(R?.054-.048*w*step*(1-k):.337+.024*w*phase+.075*k),into(lower,R?11:13));
  if(R){
   // A closed grip and the sword share a rigid frame. Slightly trail the
   // upper arm with the wrist, while keeping the pommel outside the cuff.
   const target=v(-.775-.114*k,into(-.439-.022*calm-.035*w*sin(a-.416)-.066*fast,14),into(.562+.048*w*phase-.15*fast,15)).normalize();
   const side=target.clone().addScaledVector(fwd,-target.dot(fwd)).normalize();
   const tilt=(.58-.035*w*sin(a-.21))*(1-k)+(.36-.209*dash-.084*air)*k;
   const y=side.multiplyScalar(cos(tilt)).addScaledVector(fwd,sin(tilt));
   const z=y.clone().cross(fwd).normalize(),x=y.clone().cross(z).normalize();
   absQ(hand,q().setFromRotationMatrix(new T.Matrix4().makeBasis(x,y,z)));
   sword.quaternion.identity();
   if(action?.blade&&k)bladeSwing(arm,low,hand,action.blade,k);
  }else{
   // Free fingers point down the forearm, thumb inward, palm relaxed.
   absQ(hand,worldQ(low).multiply(eul(-.081-.048*phase*w,.125,.123+.029*calm)));
  }
  const flick=Math.pow(Math.max(0,cos(r-s*1.82)),20);
  ear.rotation.set(-.058+.026*calm+.102*flick*rest+.031*w*sin(a*2-.69)-.104*fast,-.19*s,s*(.019+.098*flick*rest)+.018*w*balance);
  ear.rotation.x-=.176*dash+.071*air;
 }
 for(let i=0;i<tailBones.length;i++){
  const a0=r-.52*i,a1=a-.402*i;
  // Lift and trail the tail through the centreline before the heels recover.
  tailBones[i].rotation.set((i?.029:.064)*(cos(a0)*rest+.67*w*sin(a1-.51))+(i===0?.338:i===2?-.48:0)*fast,
   (i?.028:.087)*sin(a0)*rest+(i?.026:.071)*w*cos(a1-.25)+(i===0?.205:0)*fast,
   (.029*sin(a0+.76)*rest+.021*w*cos(a1-1.51))+(i===2?-.491:i===5?.427:0)*fast);
  if(k){
   const b=tailBones[i].rotation;
   b.set(b.x*(1-k)+k*((i===0?.313:i===2?-.476:0)+.014*sin(.55*i-6*action.height)),
    b.y*(1-k)+k*((i===0?.157:0)+.024*sin(.47*i+3*d[1])),
    b.z*(1-k)+k*((i===2?-.464:i===5?.44:0)+.017*cos(i*.62-d[1])));
  }
 }
 for(const [m,list] of streamers.entries())for(let i=0;i<list.length;i++){
  const t=r*2-i*.76-m,b=a*2-i*.79-m;
  list[i].rotation.set(.031*sin(t)*rest+.031*w*sin(b-.45)+(i===0?-.214:0)*fast+.009*fast*sin(b-.12),
   .047*cos(t)*rest+(i===0?.375:0)*w+.045*w*cos(a-i*.52-m)+(i===0?.111:0)*fast,
   .06*sin(t-.48)*rest+.041*w*sin(b-1.35)+.016*fast*sin(b-1.1));
  if(k){
   const a=list[i].rotation;
   const wind=action.kind==='jump'?action.airTime*11:action.elapsed*14;
   const drop=action.kind==='jump'?-.25*sin(wind)+.10*air:0;
   a.set(a.x*(1-k)+k*(.038*sin(wind-i*.89-m)+(i===0?-.87*d[1]+drop:0)),
      a.y*(1-k)+k*(.039*cos(wind-i*.54-m)+(i===0?.263+.367*dash+.155*air:0)),
      a.z*(1-k)+k*.064*sin(wind-i*.96-m));
   // Let the silk trail the chest, then catch up during the weight shift.
   if(action.blade)a.y+=k*action.blade.lag*(i===0?.29:.042);
  }
 }
 if(action){
  base.rotation.y=action.turn;
  if(clip)base.position.set(0,action.height,action.travel);
 }
 if(cancel)bones.forEach((b,i)=>{
  b.position.lerp(cancel[i][0],action.cancelWeight);
  b.quaternion.slerp(cancel[i][1],action.cancelWeight);
 });
 mesh.updateMatrixWorld(true);mesh.skeleton.update();
 return action;
}
pose();
return {mesh,bones,pose,durations,j,speed,stride,runSpeed,runStride};
}
