'use strict';
module.exports = function animator(T,cat){
const {mesh,j,restHip,hip,spine,head,panels,tailBones,halo,spin,focus,limbs,lengths,absQ,two,stepAt,runAt,sole,smooth}=cat;
const {sin,cos,PI}=Math, tau=2*PI;
const v=(...a)=>new T.Vector3(...a),q=()=>new T.Quaternion(),eul=(x,y,z)=>q().setFromEuler(new T.Euler(x,y,z,'YXZ'));
const clips={};
function clip(id,label,duration,join=duration,hit=0,damage=0) {
 const cuts=damage?[{a:hit-.04,b:hit+.05,hit,damage}]:[];
 for(let rank=1;rank<=(damage?3:1);rank++){
  const name=rank===1?id:id+rank;
  const data={id:name,key:id,label,duration,join,rank,contact:hit,cuts};
  clips[name]=data;
  if(damage||['hurt','charge','shield'].includes(id)){
   const variant='air'+name[0].toUpperCase()+name.slice(1);
   clips[variant]={...data,id:variant};
  }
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
 // Dual palm projection, then a raised sceptre / crossed-arm release.
 bolt2:[
  [.093,-.101,-.204,.082,.059,-.46,.196,.392,-.52,.746,.444,-.08,.343,.03],
  [.20,.122,.03,.016,.13,.074,.012,.853,.04,.026,-.109,.026,.82,.08],
  [.268,-.047,.109,-.058,.077,.024,.066,.766,.08,.133,-.057,.095,.718,.056],
  [.368,-.079,.214,-.049,.052,-.358,.054,.59,-.247,.497,.374,-.04,.559,.34]],
 bolt3:[
  [.088,-.176,-.319,.08,.092,-.508,.54,.215,-.54,1.06,-.177,-.22,.637,.05],
  [.20,.213,.32,.126,.167,.29,-.223,.758,-.004,.013,-.17,.19,.751,.1],
  [.277,.025,.342,.028,.073,.267,-.19,.627,.125,.239,.15,.24,.623,.02],
  [.366,-.091,.25,-.095,.02,-.272,.084,.602,-.332,.488,.632,.028,.261,.07]],
 // Ground-parallel crescent, then a diagonal rising cut into an open flourish.
 sweep2:[
  [.15,.203,-.817,-.14,.164,-.722,-.303,-.12,-1.42,-.46,-.273,.16,.616,.29],
  [.235,.149,-.483,-.11,.144,-.541,-.171,.611,-.791,-.222,-.113,.04,.71,.15],
  [.31,.031,.047,-.053,.04,.133,.035,.844,-.046,.12,.378,.032,.444,.02],
  [.441,-.141,1.09,.087,.041,.655,.341,.255,1.405,.42,.178,-.532,-.362,.26],
  [.535,-.083,.824,.117,.029,.611,.298,.34,1.231,.452,.157,-.511,-.259,.31]],
 sweep3:[
  [.138,-.125,-.827,-.127,.035,-.65,.402,-.146,-1.357,.653,-.32,-.205,.578,.01],
  [.226,-.087,-.56,-.138,.067,-.463,.4,.567,-.89,.515,.068,-.217,.729,.07],
  [.31,.116,.009,.007,.105,.056,.147,.835,-.078,-.068,.359,-.319,.524,.07],
  [.418,.256,.864,.183,.184,.622,-.384,.321,1.109,-.711,.43,-.178,-.361,.14],
  [.548,.079,.654,.139,.082,.401,-.473,.338,.934,-.425,.465,-.119,-.232,.33]],
 // Twin raised palms, then a low scoop and vertical reach over the shoulder.
 lift2:[
  [.145,.137,-.132,.029,.175,-.359,-.591,.265,-.304,-.28,.455,-.55,.33,.1],
  [.236,.209,-.072,.009,.229,-.164,-.684,.327,-.11,-.472,.111,-.625,.36,.3],
  [.36,-.029,.064,.051,.052,-.051,.16,.8,-.008,.545,.067,.119,.814,.02],
  [.463,-.167,.107,.022,.003,-.434,.62,.213,-.625,1.043,.403,.637,.215,.03],
  [.584,-.128,.067,.052,.023,-.566,.42,.236,-.714,.92,.578,.358,.289,.17]],
 lift3:[
  [.126,.117,.451,.12,.138,.305,-.497,.537,.77,-.477,.371,-.201,-.333,.14],
  [.24,.32,.616,.184,.267,.473,-.625,.265,1.108,-.746,.537,-.046,-.349,.43],
  [.36,-.066,-.203,.207,.043,-.158,.227,.789,-.106,.709,-.154,-.329,.61,.1],
  [.478,-.242,-.637,-.087,.005,-.332,.754,-.066,-1.36,1.44,.412,-.404,.137,.16],
  [.573,-.163,-.453,-.116,.022,-.429,.677,.022,-1.024,1.207,.514,-.472,.08,.39]],
 // Two arms summon a descending star. Mastery follows with a second palm drop.
 slam2:[
  [.149,-.073,.044,.017,.039,-.617,.157,.201,-.955,.846,.655,.116,.247,.06],
  [.288,-.216,-.047,.013,.014,-.322,.659,.337,-.276,1.286,.296,.687,.307,.08],
  [.42,.228,.066,.024,.184,.017,-.399,.749,.072,-.593,-.028,-.456,.694,.19],
  [.498,.358,.017,.019,.276,.071,-.761,.25,.149,-1.126,-.02,-.724,.248,.51],
  [.63,.267,.096,.037,.194,-.153,-.674,.389,-.079,-.76,.135,-.63,.335,.37]],
 slam3:[
  [.177,-.163,-.694,-.055,.037,-.537,.341,-.301,-.85,1.157,-.201,.065,.786,.05],
  [.306,-.244,-.597,-.149,.008,-.501,.595,.308,-.467,1.44,-.26,.275,.591,.04],
  [.42,.356,.368,.134,.214,.122,-.491,.691,.119,-.714,.412,.348,.065,.1],
  [.482,.376,.595,.165,.266,.287,-.723,.287,.31,-1.038,.456,.098,.032,.26],
  [.566,.33,.176,.071,.272,-.212,-.609,.211,-.427,-.68,-.017,-.614,.556,.39],
  [.661,.204,.014,-.041,.206,-.367,-.478,.387,-.433,-.429,-.063,-.626,.51,.4]],
 // Compress an orb between open arms, then twist shut from above and below.
 crush2:[
  [.131,-.023,-.043,.015,.046,-.487,-.26,.523,-.372,.689,.439,-.284,.49,.13],
  [.241,-.107,.017,.029,.025,-.718,-.038,.25,-.089,.295,.693,.013,.257,.02],
  [.35,.188,-.029,-.025,.139,.121,-.154,.782,.124,.222,-.19,-.117,.79,1],
  [.478,.149,.021,-.01,.116,.106,-.142,.676,.137,.297,-.17,-.137,.715,1],
  [.546,.052,.054,.01,.074,-.077,-.257,.515,.067,.524,.021,-.214,.608,.71]],
 crush3:[
  [.142,-.028,.491,.139,.075,-.534,.285,.282,-.107,.689,.267,-.448,.447,.11],
  [.235,-.119,.532,.19,.056,-.492,.545,.24,-.134,.542,.49,-.467,.228,.01],
  [.35,.190,-.329,-.21,.168,.021,-.489,.547,.374,.333,-.313,.157,.684,1],
  [.438,.167,-.472,-.117,.172,.087,-.577,.449,.385,.253,-.307,.073,.697,1],
  [.543,.036,-.241,.032,.086,-.271,-.355,.349,.124,.494,-.238,-.223,.477,.91]],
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
// On overhead gestures the hand crosses the neutral elbow plane. Guide the
// elbow through each arc and blend to the common neutral at both ends.
const elbowGuides={
 bolt3:[[-.88,-.35,-.7],[.59,-.15,-.73]],
 sweep2:[[-.28,-1.11,-.28],[.46,-.31,-.77]],
 sweep3:[[-.98,0,-.65],[.57,0,-.76]],
 lift2:[null,[.46,-.31,-.77]],
 lift3:[[-.83,0,-.83],[.67,.67,0]],
 slam2:[null,[.69,-.46,-.46]],
 slam3:[[-.77,-.46,-.77],[.49,-.49,-.65]],
 crush:[null,[.55,-.55,-.55]],
 crush3:[null,[.76,-.25,-.51]]
};
function gesture(clip){return clip.rank>1?clip.key+clip.rank:clip.key}
function guide(clip,t,right){
 const neutral=right?[-.83,-.57,-.61]:[.04,-.38,-.87];
 const target=elbowGuides[gesture(clip)]?.[right?0:1];
 if(!target)return neutral;
 const weight=smooth(4.2*Math.min(t,clip.duration-t)/clip.duration);
 return neutral.map((v,i)=>v+(target[i]-v)*weight);
}
function keyframe(clip,t){
 const list=keys[gesture(clip)];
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
 const fire=blink?pulse(.126,.205,.251,.37):dash?pulse(.057,.183,.35,.499):0;
 const catchup=blink?pulse(.24,.294,.312,.46):dash?pulse(.358,.459,.46,.56):0;
 const turn=blink?ease(.126,.293):dash?ease(.10,.47):0;
 return {w,slow,fast,cycle,a,r,swing,breath,air,launch,land,load,fire,catchup,turn};
}

function pose(id,time){
 const clip=clips[id],state=sample(clip,time),cast=keyframe(clip,time);
 const {w,slow,fast,cycle,a,r,swing,breath,air,launch,land,load,fire,catchup,turn}=state;
 const [_,bend,yaw,lean,lower,rx,ry,rz,az,el,lx,ly,lz,curl]=cast||[0,0,0,0,0];
 const bloom=clip.rank>1?(clip.rank-1)*sin(PI*time/clip.duration)**2:0;
 const dash=id==='dash', compression=.27*launch+.223*land+.15*load+.173*catchup*(1-air);
 const flow=fire*(dash?.975:.42)+.028*fast-.19*load-.182*catchup*air;
 const idle=1-w,pump=cos(a-.14),bob=idle*.021*breath+slow*(-.018*cos(a*2-.86)-.018)+fast*(-.039*cos(a*2-1.49)-.017);
 hip.position.set(.032*swing*w+.015*breath*idle+.039*air*sin(r)-.165*lean,restHip+bob-compression-lower*(1-.69*air),-load*.12+.093*catchup+.119*bend);
 hip.rotation.set(.019+flow*.18+.15*bend,-w*(.123*slow+.142*fast)*pump+.063*idle-.105*load+.236*yaw,.028*breath*idle-.028*swing*w-.12*fire+lean*.3,'YXZ');
 spine.rotation.set(.021+.012*slow+.042*fast+.021*breath*idle+.75*flow+.72*compression+.85*bend,
  -.174*idle-.12*w+(.175*slow+.218*fast)*cos(a+.08)-.34*load+.439*fire+.764*yaw,
  .036*w*swing-.035*breath*idle+.097*fire+lean*.7,'YXZ');
 head.rotation.set(-.145-.019*slow-.037*fast-.72*flow-.323*compression-.19*launch+.025*cos(r)*idle+.011*w*cos(a*2)-.649*bend,
  .19*idle+.137*w-.063*w*cos(a)-.187*fire+.251*load+.055*breath*idle-.765*yaw,-.034*w*swing+.04*breath*idle+.06*fire-.695*lean,'YXZ');
 for(const {s,leg,shin,foot,arm,low,hand,ear} of limbs){
  const right=s<0,u=(cycle+(right?.5:0))%1,g=stepAt(u),run=runAt(u);
  const floor=idle-air,rad=air*(.68+.155*s+.07*cos(2*r+s)+.299*fire);
  const pitch=g.pitch*slow+run.pitch*fast+rad;
  const hanging=right?.395:.033;
  const contact=sole(pitch);
  const ground=contact+Math.max(0,g.height-sole(g.pitch))*slow+Math.max(0,run.height-sole(run.pitch))*fast;
  const pos=v(s*(.185*floor+.115*fast+.124*slow+air*(.145+.042*sin(r+s))),
    (1-air)*ground+air*(.301+hanging+.06*sin(2*r+s)+.086*load+.178*fire-.025*bend+.046*s*bloom),
    s*.104*floor+g.z*slow+run.z*fast+air*((right?.13:-.335)-(right?.792:.564)*fire+.062*sin(2*r+s)+.067*bloom*s));
  two(leg,shin,lengths[0],lengths[1],pos,[s*(.287*idle+.12*w),0,1]);
  absQ(foot,eul(pitch,s*(.255*floor+.1*air+.066*w),-.065*s*air));
  const phase=-s*cos(a+.07),origin=arm.getWorldPosition(v());
  let off;
  const reachOut=air*(1-.8*fire)+launch*.27;
  if(cast)off=right?v(rx,ry,rz):v(lx,ly,lz);
  else if(right){
   off=v(-.32-.038*breath*idle-.268*reachOut-.103*load-.019*fire-.061*w,
      -.386+.052*breath*idle+.037*phase*w+.154*w+.419*reachOut+.167*load+.263*fire+.144*launch-.133*land,
      .469+.061*w*phase-.084*w+.397*fire-.07*load-.068*reachOut);
  }else{
   off=v(.336+.044*slow+.071*fast+.313*reachOut+.143*fire-.134*load,
    -.65+.109*slow+.211*fast+.035*breath*idle+.434*reachOut+.19*load+.264*fire+.137*launch+.125*catchup,
    .185+.206*phase*slow+.286*phase*fast-.215*slow-.317*fast-.138*air-.58*fire+.34*load);
  }
  // Reach is expressed in units of the sculpt's original arm length.
  off.multiplyScalar((lengths[2]+lengths[3])/.874);
  // A separate pole on the empty hand avoids flipping the elbow while blinking.
  two(arm,low,lengths[2],lengths[3],origin.add(off),guide(clip,time,right));
  if(right){
   const azimuth=cast?az:-.682-.044*breath*idle-.124*reachOut+.59*fire-.078*w;
   const elevation=cast?el:.718+.04*load-.73*fire+.047*w*phase+.133*w-.39*reachOut;
   const dir=v(sin(azimuth)*cos(elevation),sin(elevation),cos(azimuth)*cos(elevation));
   const x=v(cos(azimuth),0,-sin(azimuth)),z=x.clone().cross(dir).normalize();
   absQ(hand,q().setFromRotationMatrix(new T.Matrix4().makeBasis(x,dir,z)));
  }else{
   const openness=cast?1-curl:air+.35*w;
   hand.rotation.set(-.14-1.13*openness,-.1-.31*openness,.15+.22*air);
   hand.scale.set(1+.09*openness,1+.347*openness,1+.16*openness);
  }
  ear.rotation.set(-.038-.109*fast-.177*fire+.091*land+.035*sin(2*r+s)-.34*bend,.047*s,-s*(.051+.04*breath+.05*launch));
 }
 panels.forEach((b,i)=>{
  const s=i?1:-1;b.rotation.set(.111+.173*slow+.46*fast+.236*air+.376*flow+.167*land+.144*launch+.093*bloom+.072*sin(2*r+s)+.061*w*sin(a+s)+.148*bend,
   s*(.061+.086*air)-.112*w*pump-.274*yaw,s*(.014+.091*air+.061*fast),'YXZ');
 });
 tailBones.forEach((b,i)=>{
  const wave=sin(2*r-i*.385),trail=sin(a-.46*i);
  b.rotation.set(i===0?-.08+.159*air+.28*fast+.188*fire+.11*wave:.022*wave+.032*trail*w,
     i===0?-.062+.149*sin(r)+.266*fast+.383*fire-.14*yaw:.052*wave+.037*trail*w+.043*air,-.017*wave-.028*air-.018*fast);
 });
 halo.position.y=.364+.022*sin(2*r+.7)+.063*air+.091*load+.055*bloom;
 halo.rotation.set(-.047+.031*sin(2*r)+.085*fast,.04,.157+.067*sin(r)-.29*fire-.16*yaw+.132*bloom);
 spin.rotation.y=-r*(clip.duration>1?2:1)-tau*turn-tau*(clip.rank-1)*smooth(time/clip.duration);
 focus.rotation.y=r+.8*fire;
 mesh.updateMatrixWorld(true);
}
return {clips,pose};
};
