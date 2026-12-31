'use strict';
module.exports = function animator(T,cat){
const {mesh,j,restHip,hip,spine,head,panels,tailBones,halo,spin,focus,limbs,lengths,absQ,two,stepAt,runAt,sole,smooth}=cat;
const {sin,cos,PI}=Math, tau=2*PI;
const v=(...a)=>new T.Vector3(...a),q=()=>new T.Quaternion(),eul=(x,y,z)=>q().setFromEuler(new T.Euler(x,y,z,'YXZ'));
const clips={};
function clip(id,label,duration,join=duration,hit=0,damage=0) {
 const cuts=damage?[{a:hit-.04,b:hit+.05,hit,damage}]:[];
 const data={id,key:id,label,duration,join,rank:1,contact:hit,cuts};
 clips[id]=data;
 if(damage||['hurt','charge','shield'].includes(id)){
  const variant='air'+id[0].toUpperCase()+id.slice(1);
  clips[variant]={...data,id:variant};
 }
}
clip('idle','待机',3.6);
clip('walk','步行',.8);
clip('run','奔跑',.6);
clip('fly','起飞',.52);
clip('hover','悬浮',1.8);
clip('land','落地',.38);
clip('blink','跃迁',.46);
clip('dash','空中冲刺',.56);
clip('charge','聚能',.70);
clip('shield','魔法护盾',.46);
clip('hurt','受伤',.38);
clip('bolt','推射',.52,.34,.2,32);
clip('sweep','横挥',.70,.46,.31,37);
clip('lift','上托',.79,.54,.36,47);
clip('slam','下压',.88,.61,.42,56);
clip('crush','握爆',.74,.51,.35,48);

// Offset each body part in a shared facing space. The hand targets are
// relative to the moving shoulders; wrist pitch is independent of the torso.
// time   bend yaw lean crouch    R x/y/z      wand yaw/pitch    L x/y/z    curl
const keys={
 bolt:[
  [.105,-.12,-.47,.04,.105, -.26,-.18,.26, -.31,.66, .01,-.22,.69,.16],
  [.20,.24,.29,-.08,.064, .18,-.05,.836, .06,.028, .51,-.35,-.27,.70],
  [.275,.19,.29,-.062,.046, .15,.005,.73, .09,.21, .54,-.29,-.29,.6],
  [.392,.077,.17,.01,.032, -.11,-.27,.623, .11,.42, .493,-.388,-.116,.41]],
 sweep:[
  [.157,-.063,-.65,-.125,.094, -.665,-.122,.20,-1.17,.189, -.143,-.247,.65,.33],
  [.31,.213,.156,-.104,.121, .077,-.115,.848, -.035,.01, .42,-.252,.302,.34],
  [.435,.206,.91,.088,.136, .601,-.218,.471, 1.14,-.09, .482,-.315,-.266,.31],
  [.523,.143,.77,.043,.087, .513,-.345,.462, 1.02,-.15, .425,-.442,-.208,.31]],
 lift:[
  [.205,.258,-.306,.194,.248, -.225,-.728,.266,-.277,-.50, .56,-.105,.221,.51],
  [.36,.014,.208,.105,.079, -.125,.042,.832,-.09,.505, .655,-.197,.001,.25],
  [.463,-.196,.09,-.129,.014, -.446,.529,.388,-.182,1.154, .73,-.27,-.118,.1],
  [.56,-.125,-.09,-.089,.024, -.524,.498,.388,-.358,1.102, .619,-.307,-.11,.1]],
 slam:[
  [.22,-.207,-.26,.059,.045, -.419,.554,.249,-.32,1.125, .318,.307,.487,.16],
  [.295,-.22,-.30,.04,.035, -.443,.578,.156,-.315,1.24, .335,.38,.437,.16],
  [.42,.385,.173,.128,.247, -.059,-.561,.584, .017,-.63, .438,-.56,.325,.59],
  [.485,.443,.228,.104,.283, -.074,-.678,.435, .021,-.928, .551,-.576,.286,.89],
  [.593,.395,.192,.091,.235, -.14,-.611,.438, -.068,-.812, .543,-.572,.148,.77]],
 crush:[
  [.162,-.053,.353,-.074,.063, -.52,.057,.348, -.51,.864, -.12,.005,.747,.04],
  [.261,.126,-.281,.061,.119, -.501,.054,.354, -.63,.708, -.053,.019,.835,0],
  [.35,.217,-.334,.127,.164, -.153,-.31,.596, .336,.307, -.204,-.097,.64,1],
  [.449,.079,-.03,.04,.117, -.117,-.343,.563, .28,.288, -.245,-.119,.512,1],
  [.517,-.038,.025,.03,.086, -.178,-.33,.471, .197,.399, -.237,-.183,.465,1]],
 charge:[
  [.234,.146,-.161,.028,.162, -.271,-.412,.412,-.26,.51, .091,-.306,.453,.72],
  [.7,-.067,-.282,.103,.066, -.318,-.013,.43,.341,.648, -.13,-.123,.692,.053]],
 shield:[
  [.135,.172,-.37,.12,.147, -.032,-.244,.637,.113,.576, .072,-.117,.72,.03],
  [.221,.06,-.437,.046,.093, -.196,-.251,.503,-.006,.82, -.02,0,.788,.02],
  [.46,.088,-.392,.051,.128, -.165,-.245,.477,.071,.804, -.113,-.04,.68,.04]],
 hurt:[
  [.075,-.248,.351,-.182,.199, -.462,-.267,.121,-.656,.841, .386,-.209,.13,.628],
  [.148,-.199,.192,-.155,.237, -.524,-.349,.035,-.795,.642, .485,-.353,.038,.664]]
};
function keyframe(clip,t){
 const list=keys[clip.key];
 if(!list)return null;
 const neutral=[0,0,0,0,0,-.32,-.386,.469,-.682,.718,.336,-.65,.185,.6];
 const end=[...neutral];end[0]=clip.duration;
 let a=neutral,b=end;
 for(const sample of list) { if(t<sample[0]){b=sample;break}a=sample; }
 if(a[0]===b[0])return a;
 const s=smooth((t-a[0])/(b[0]-a[0]));
 return a.map((value,i)=>value+s*(b[i]-value));
}
function sample(clip,t){
 const mode=clip.key;
 const ease=(a,b)=>smooth((t-a)/(b-a)),pulse=(a,b,c,d)=>ease(a,b)-ease(c,d);
 const fly=mode==='fly',blink=mode==='blink',dash=mode==='dash';
 const w=+(mode==='walk'||mode==='run'),fast=+(mode==='run'),slow=w-fast,cycle=t/(fast?.60:.80);
 const a=cycle*tau,r=t*tau/clip.duration,swing=sin(a-.19),breath=sin(r*2)*.5+sin(r)*.5;
 const air=fly?ease(.12,.48):mode==='land'?1-ease(.003,.24):+(dash||mode==='hover'||clip.id.startsWith('air'));
 const launch=fly?pulse(0,.121,.123,.28):0,land=mode==='land'?pulse(.08,.223,.235,.38):0;
 const load=blink?pulse(0,.118,.124,.196):dash?pulse(0,.079,.084,.142):0;
 const fire=blink?pulse(.126,.205,.251,.37):dash?pulse(.074,.15,.35,.484):0;
 const catchup=blink?pulse(.24,.294,.312,.46):dash?pulse(.358,.459,.46,.56):0;
 const turn=blink?ease(.126,.293):dash?ease(.10,.47):0;
 return {w,slow,fast,cycle,a,r,swing,breath,air,launch,land,load,fire,catchup,turn};
}

function pose(id,time){
 const clip=clips[id],state=sample(clip,time),cast=keyframe(clip,time);
 const {w,slow,fast,cycle,a,r,swing,breath,air,launch,land,load,fire,catchup,turn}=state;
 const [_,bend,yaw,lean,lower,rx,ry,rz,az,el,lx,ly,lz,curl]=cast||[0,0,0,0,0];
 const dash=id==='dash', compression=.27*launch+.223*land+.15*load+.173*catchup*(1-air);
 const flow=fire*(dash?.975:.42)+.11*fast-.19*load-.182*catchup*air;
 const idle=1-w,pump=cos(a-.14),bob=idle*.021*breath+slow*(-.033*cos(a*2-.86)-.02)+fast*(-.109*cos(a*2-1.709)-.072);
 hip.position.set(.026*swing*w+.015*breath*idle+.039*air*sin(r)-.165*lean,restHip+bob-compression-lower*(1-.69*air),-load*.12+.093*catchup+.119*bend);
 hip.rotation.set(.019+flow*.18+.15*bend,-w*(.16*slow+.2*fast)*pump+.063*idle-.105*load+.236*yaw,.028*breath*idle-.036*swing*w-.12*fire+lean*.3,'YXZ');
 spine.rotation.set(.041+.065*slow+.255*fast+.021*breath*idle+.75*flow+.72*compression+.85*bend,
  -.174*idle+(.272*slow+.382*fast)*cos(a+.08)-.34*load+.439*fire+.764*yaw,
  .068*w*swing-.035*breath*idle+.097*fire+lean*.7,'YXZ');
 head.rotation.set(-.165-.078*slow-.23*fast-.72*flow-.323*compression-.19*launch+.025*cos(r)*idle+.024*w*cos(a*2)-.649*bend,
  .19*idle-.13*w*cos(a)-.187*fire+.251*load+.055*breath*idle-.765*yaw,-.034*w*swing+.04*breath*idle+.06*fire-.695*lean,'YXZ');
 for(const {s,leg,shin,foot,arm,low,hand,ear} of limbs){
  const right=s<0,u=(cycle+(right?.5:0))%1,g=stepAt(u),run=runAt(u);
  const floor=idle-air,rad=air*(.68+.155*s+.07*cos(2*r+s)+.299*fire);
  const pitch=g.pitch*slow+run.pitch*fast+rad;
  const hanging=right?.395:.033;
  const heel=pitch<0?-.135:.294;
  const contact=.157*.805*cos(pitch)+heel*.717*sin(pitch);
  const ground=contact+Math.max(0,g.height-sole(g.pitch))*slow+Math.max(0,run.height-sole(run.pitch))*fast;
  const pos=v(s*(.188*floor+.122*fast+.13*slow+air*(.145+.042*sin(r+s))),
    (1-air)*ground+air*(.301+hanging+.06*sin(2*r+s)+.086*load+.333*fire-.025*bend),
    s*.104*floor+g.z*slow+run.z*fast+air*((right?.13:-.335)-(right?.792:.564)*fire+.062*sin(2*r+s)));
  two(leg,shin,lengths[0],lengths[1],pos,[s*(.287*idle+.12*w),0,1]);
  absQ(foot,eul(pitch,s*(.255*floor+.1*air+.066*w),-.065*s*air));
  const phase=-s*cos(a+.07),origin=arm.getWorldPosition(v());
  let off;
  const reachOut=air*(1-.8*fire)+launch*.27;
  if(cast)off=right?v(rx,ry,rz):v(lx,ly,lz);
  else if(right){
   off=v(-.32-.038*breath*idle-.268*reachOut-.103*load-.019*fire,
      -.386+.052*breath*idle+.138*phase*w+.419*reachOut+.167*load+.263*fire+.144*launch-.133*land,
      .469+.141*w*phase-.078*fast+.397*fire-.07*load-.068*reachOut);
  }else{
   off=v(.336+.084*slow+.128*fast+.313*reachOut+.143*fire-.134*load,
    -.65+.153*fast+.035*breath*idle+.434*reachOut+.19*load+.264*fire+.137*launch+.125*catchup,
    .185+.43*phase*slow+.585*phase*fast-.068*fast-.138*air-.58*fire+.34*load);
  }
  // A separate pole on the empty hand avoids flipping the elbow while blinking.
  two(arm,low,lengths[2],lengths[3],origin.add(off),right?[-.83,-.57,-.61]:[.04,-.38,-.87]);
  if(right){
   const azimuth=cast?az:-.682-.044*breath*idle-.124*reachOut+.59*fire+.241*fast;
   const elevation=cast?el:.718+.04*load-.73*fire+.05*w*phase-.279*fast-.39*reachOut;
   const dir=v(sin(azimuth)*cos(elevation),sin(elevation),cos(azimuth)*cos(elevation));
   const x=v(cos(azimuth),0,-sin(azimuth)),z=x.clone().cross(dir).normalize();
   absQ(hand,q().setFromRotationMatrix(new T.Matrix4().makeBasis(x,dir,z)));
  }else{
   const openness=cast?1-curl:air;
   hand.rotation.set(-.14-1.13*openness,-.1-.31*openness,.15+.22*air);
   hand.scale.set(1+.09*openness,1+.347*openness,1+.16*openness);
  }
  ear.rotation.set(-.038-.109*fast-.177*fire+.091*land+.035*sin(2*r+s)-.34*bend,.047*s,-s*(.051+.04*breath+.05*launch));
 }
 panels.forEach((b,i)=>{
  const s=i?1:-1;b.rotation.set(.111+.156*slow+.329*fast+.236*air+.376*flow+.167*land+.144*launch+.072*sin(2*r+s)+.099*w*sin(a+s)+.148*bend,
   s*(.061+.086*air)-.112*w*pump-.274*yaw,s*(.014+.091*air+.061*fast),'YXZ');
 });
 tailBones.forEach((b,i)=>{
  const wave=sin(2*r-i*.385),trail=sin(a-.46*i);
  b.rotation.set(i===0?-.08+.159*air+.28*fast+.188*fire+.11*wave:.022*wave+.032*trail*w,
     i===0?-.062+.149*sin(r)+.266*fast+.383*fire-.14*yaw:.052*wave+.037*trail*w+.043*air,-.017*wave-.028*air-.018*fast);
 });
 halo.position.y=.331+.028*sin(2*r+.7)+.063*air+.091*load;
 halo.rotation.set(-.047+.031*sin(2*r)+.085*fast,.04,.157+.067*sin(r)-.29*fire-.16*yaw);
 spin.rotation.y=-r*(clip.duration>1?2:1)-tau*turn;
 focus.rotation.y=r+.8*fire;
 mesh.updateMatrixWorld(true);
}
return {clips,pose};
};
