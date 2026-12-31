// I3..I6 are exits from an already seated blade. The previous slot owns the
// jump or slide. All coordinates here are local to the new facing, in metres.
function bakeKatanaDraws({cat,poser,save,THREE}){
 const {sin,cos,atan2,PI,sqrt,min,max}=Math;
 const v=(...p)=>new THREE.Vector3(...p), q=()=>new THREE.Quaternion();
 const getP=b=>b.getWorldPosition(v()), getQ=b=>b.getWorldQuaternion(q());
 const orient=(b,world)=>b.quaternion.copy(getQ(b.parent).invert().multiply(world));
 const mix=(a,b,t)=>a+(b-a)*t, clamp=t=>min(1,max(0,t));
 const smooth=(t,a,b)=>{const x=clamp((t-a)/(b-a));return x*x*(3-2*x)};
 const arch=t=>4*t*(1-t);
 const j=cat.j, down=v(0,-1,0);
 const snapshot=()=>cat.bones.map(b=>[b.position.clone(),b.quaternion.clone(),b.scale.clone()]);
 function blend(pose,k){
  if(k<=0)return;
  cat.bones.forEach((b,i)=>{
   const [p,r,s]=pose[i];
   b.position.lerp(p,k);b.quaternion.slerp(r,k);b.scale.lerp(s,k);
  });
 }
 // Keep limb lengths fixed. The grip is solved on the hand socket, never
 // translated away from the palm to reach a distant target.
 function arm(side,goal,pole){
  const top=j['Arm_'+side],lower=j['Forearm_'+side],hand=j['Hand_'+side];
  const a=lower.position.length(),b=hand.position.length();
  const ray=goal.clone().sub(getP(top)),d=min(a+b-.0006,max(.02,ray.length()));
  ray.normalize();pole.addScaledVector(ray,-pole.dot(ray)).normalize();
  const u=(a*a-b*b+d*d)/(2*d);
  const elbow=ray.clone().multiplyScalar(u).addScaledVector(pole,sqrt(max(0,a*a-u*u)));
  const fore=ray.multiplyScalar(d).sub(elbow);
  orient(top,q().setFromUnitVectors(down,elbow.normalize()));
  orient(lower,q().setFromUnitVectors(down,fore.normalize()));
 }
 function frame(yaw,pitch,roll){
  const y=v(sin(yaw)*cos(pitch),sin(pitch),cos(yaw)*cos(pitch));
  const side=v(cos(yaw),0,-sin(yaw));
  const x=side.clone().multiplyScalar(-cos(roll)).addScaledVector(y.clone().cross(side),sin(roll));
  return q().setFromRotationMatrix(new THREE.Matrix4().makeBasis(x,y,x.clone().cross(y)));
 }

 // Seconds from the exit input: clear the sheath, strike, finish the edge
 // path, plant (dive only). Every variant retains one iai damage event.
 const times={
  iaiReturn:[[.125,.213,.315],[.143,.257,.387],[.166,.356,.566]],
  iaiTurn:  [[.116,.245,.347],[.145,.323,.445],[.172,.397,.536]],
  iaiAir:   [[.100,.178,.260],[.119,.213,.318],[.134,.294,.454]],
  iaiDive:  [[.130,.276,.381,.203],[.164,.349,.482,.264],[.185,.413,.566,.302]]
 };
 const neutral=()=>{j.Blade_Edge.scale.setScalar(1);j.Moon_Blade.position.set(0,0,0);cat.pose('walk',0,0,0,0);return snapshot()};
 const rest=neutral();
 for(const key of Object.keys(times))for(let rank=1;rank<=6;rank++){
  const back=key==='iaiReturn',air=key==='iaiAir',dive=key==='iaiDive';
  const up=dive||key==='iaiTurn';
  const path=poser.set([[air||dive?'jump':'dash','charge'],[up?'rise':'reverse']],{ranks:[1,rank]});
  const [charge,release]=path.moves,form=release.stats,k=form.tier;
  // Take only the exact incoming frame and the shared rank table. Footwork,
  // cutting arcs, hand targets and follow-through below belong to this exit.
  poser.pose(path.at(charge.start+charge.join,charge));
  const seat=snapshot();
  const [clear,hit,exit,landing=0]=times[key][k];
  const join=exit+form.brake*(air?.42:1),duration=join+(air?.24:.335);
  const distance=back?0:air?[.39,.62,.84][k]:form.distance*(dive?1.05:1.2);
  const stop=air?hit+.026:hit-.018;
  const meta={key,id:key+rank,label:release.name,rank,duration,join,landing,contact:0,seat:0,
   reach:0,radius:form.radius,angle:form.angle,width:form.width,lift:form.lift,hang:form.hang,
   cuts:[{a:clear,b:exit,hit,damage:form.damage}]};
  save(meta,t=>{
   const fade=(a,b)=>smooth(t,a,b),recover=fade(join-.042,duration);
   const draw=fade(0,clear),cut=fade(clear,exit),pass=fade(clear,hit);
   const sweep=arch(cut),catchStep=fade(hit-.04,exit+.026);
   const travel=distance*fade(dive?.014:clear*.25,stop);
   const low=.68-.047*k;
   // [hips, lean, twist, bank, right stride/lift/pitch, left stride/lift/pitch,
   //  arm guides (overridden below), stance]. Feet use the rig's two-link IK.
   const body=[low,.48,1,-.114,.198,0,0,-.276,0,.126,0,0,0,0,0,0,.68,.287];
   let turn=0,drag=0;
   if(back){
    // Catch the weight over a planted leading paw. The rear foot steps
    // around the pivot instead of sliding the root back down the approach.
    const plant=fade(0,hit),pivot=fade(clear*.74,exit+.024);
    body[0]=mix(.682,low-.048,draw)+.162*sweep+.104*catchStep;
    body[1]=.5-.25*cut+.13*draw*(1-cut);
    body[2]=1-.26*draw-(1.53+.135*k)*cut;
    body[3]=-.114+.235*cut-.122*sweep;
    body[4]=.198-.084*plant;body[7]=-.276+.208*pivot;
    body[8]=(.09+.081*k)*arch(pivot);body[9]=.126*(1-pivot)+.42*arch(pivot);
    body[17]=.287+.107*catchStep-(k===2?.175*arch(pivot):0);
    turn=k===2?-2*PI*pivot:-.16*k*sweep;
    drag=arch(pivot);
   }else if(air){
    // Exchange knees in the air, trail the tail against the turn and
    // open the free arm over the high side of the horizontal cut.
    const coil=fade(0,hit),kick=fade(clear*.62,exit);
    body[0]=.868-(.13+.047*k)*arch(coil)+.052*cut;
    body[1]=.50-.39*cut;body[2]=1-.49*draw-1.39*cut;
    body[3]=-.114-(.18+.054*k)*sweep+.266*cut;
    body[4]=-.412+.83*kick;body[5]=.19+.205*coil;body[6]=.93-.76*kick;
    body[7]=.417-.983*kick;body[8]=.42-.27*kick;body[9]=.29+.79*kick;
    body[17]=.207+.075*sweep;
    turn=k===2?-2*PI*fade(clear*.72,exit):-.34*k*sweep;
    drag=arch(kick);
   }else if(dive){
    // Drop the leading foot before the edge turns up. Compress on actual
    // contact, then extend the hips, leaving the sword high for a cleave.
    const land=fade(0,landing),plant=fade(landing-.083,landing);
    const launch=fade(landing+.016,exit),crush=fade(landing-.068,landing+.018)*(1-launch);
    body[0]=.868-.111*land-(.148+.028*k)*crush+.224*launch;
    body[1]=.50+.447*draw-.20*plant-.86*launch;
    body[2]=1-.57*draw-.65*launch;body[3]=-.114-.126*draw+.307*launch;
    body[4]=-.412+.87*land-.292*launch;body[5]=.19*(1-plant);body[6]=.93*(1-land);
    body[7]=.417-.894*land+.353*launch;body[8]=.42*(1-land);body[9]=.29+.57*arch(land)-.29*launch;
    body[17]=.207+.121*plant;drag=draw*(1-launch);
   }else{
    // Load across the new line, push from the rear foot, then let the
    // trailing knee overtake the plant during the upward change of edge.
    const sink=draw*(1-catchStep),stamp=fade(clear*.74,hit);
    body[0]=.682-(.074+.046*k)*sink+.271*catchStep;
    body[1]=.50+.29*sink-.55*catchStep;body[2]=1-.77*draw-.47*cut;
    body[3]=-.114+.286*sink+.15*catchStep;
    body[4]=.198+.36*arch(draw)-.425*stamp;body[5]=.144*arch(fade(0,clear*.74));body[6]=.39*arch(stamp);
    body[7]=-.276-.285*arch(draw)+.587*stamp;body[8]=.175*arch(stamp);body[9]=.126+.51*arch(draw)-.126*stamp;
    body[17]=.287-.082*sink;drag=sink;
   }
   cat.pose('walk',0,0,0,0,{kind:'slash',amount:1,body,elapsed:t,height:0,turn:0,dash:0});
   const hip=getP(j.Hips).y;
   // Pull the saya back with the off hand as the hilt travels forward.
   // While seated, aim the actual blade down the saya and reveal only the
   // segment between the guard and the mouth.
   const free=fade(clear-.016,hit+.021);
   const mouth=v(.466+.264*draw,hip+.015-.026*draw,.147-.396*draw);
   const ready=v(.315-.366*draw,hip+.06+.132*draw,.40+.595*draw);
   const rise=up?fade(dive?landing:clear+.026,exit):0;
   const goal=up?v(-.702-.138*sweep,hip+.053+1.032*rise,.792-.591*rise)
    :v(-.981-.077*sweep,hip+(air?.584:.284)+.162*sweep,-.139);
   const hand=ready.lerp(goal,cut);
   hand.z+=(up?.127:.471)*sweep;
   hand.x-=(up?.158:.025)*sweep;
   if(dive)hand.y-=.127*arch(pass);
   const pole=v(-1,-.257-.46*pass,.616-.468*pass);
   arm('R',hand,pole);
   const delta=mouth.clone().sub(getP(j.Hand_R));
   const yaw=atan2(delta.x,delta.z),pitch=atan2(delta.y,Math.hypot(delta.x,delta.z));
   const socket=frame(yaw,pitch,.931);
   j.Scabbard.position.lerp(j.Hips.worldToLocal(mouth.clone()),1-free);
   j.Scabbard.quaternion.slerp(getQ(j.Hips).invert().multiply(socket),1-free);
   const brace=mouth.clone().add(v(.065,-.004,-.068));
   const reach=air?v(.95,hip+.755,-.24):up?v(.86,hip+.106,-.50):v(.96,hip+.253,-.23);
   arm('L',brace.lerp(reach,free),v(1-.58*draw,-.42-.04*draw,-.47-.59*draw));
   orient(j.Hand_L,getQ(j.Forearm_L));
   const expose=mix(clamp((delta.length()-.306)/1.286),1,fade(clear*.88,clear));
   j.Blade_Edge.scale.set(max(.012,sqrt(expose)),max(.0001,expose),1);
   const aim=up?fade(clear*.87,dive?landing:hit-.025):cut;
   const edgeYaw=up?mix(yaw,dive?.11:-.28,aim)+.262*rise:mix(yaw,-2.355-.14*k,aim);
   const edgePitch=up?mix(pitch,dive?-.415:-.285,aim)+2.018*rise:mix(pitch,air?.219:.106,aim)+.073*sweep;
   orient(j.Hand_R,frame(edgeYaw,edgePitch,mix(.931,up?2.172:.213,aim)));
   j.Root.rotation.y=turn;
   j.Head.rotation.y-=.23*sweep;
   j.Tail_0.rotation.y+=(air?.54:.32)*drag;
   j.Tail_0.rotation.x+=.225*drag+.88*max(0,.69-body[0]);
   for(const s of ['A','B']){
    j['Scarf_'+s+'_0'].rotation.y+=(up?.28:.52)*drag;
    j['Scarf_'+s+'_0'].rotation.x-=(dive?.44:.084)*drag;
   }
   blend(seat,1-fade(0,clear*.47));
   blend(rest,recover);
   cat.mesh.updateMatrixWorld(true);cat.mesh.skeleton.update();
   // Unity owns the inherited flight altitude, including I6's descent.
   return [travel,0];
  });
 }
}
