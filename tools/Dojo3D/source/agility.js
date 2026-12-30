// Timelines used both for interactive input and deterministic clip export.
// Ground motion is resolved by the courtyard. The gallery and GLB retain root motion.
const moonMotion=(()=>{
 const cut=x=>Math.min(1,Math.max(0,x)),mix=(a,b,t)=>a+(b-a)*t;
 const ease=x=>{x=cut(x);return x*x*(3-2*x)};
 const fade=(x,a,b)=>ease((x-a)/(b-a));
 const ramp=(t,k=.2)=>t<=0?0:t>=1?1:t<k?t*t/(2*k*(1-k)):t>1-k?1-(1-t)**2/(2*k*(1-k)):(t-.5*k)/(1-k);
 const durations={jump:1.25,doubleJump:1.65,dodge:.80,chain:1.10};
 const lift=.116,gravity=22.4,v0=7.1,v1=6.77,fall=lift+2*v0/gravity,firstTime=.455,chainTime=.31;
 const heightAt=t=>Math.max(0,(t-lift)*(v0-.5*gravity*(t-lift)));
 const landAt=t=>Number.isFinite(t)?t+(v1+Math.sqrt(v1*v1+2*gravity*heightAt(t)))/gravity:fall;
 const isJump=k=>k==='jump'||k==='doubleJump',cue={doubleJump:firstTime,chain:chainTime};
 // Monotone Hermite curves. Foot contacts are flat, arm velocity is continuous.
 function at(keys,t){
  let k=1;while(k<keys.length-1&&t>keys[k][0])k++;
  const a=keys[k-1],b=keys[k],len=b[0]-a[0],x=cut((t-a[0])/len);
  const tangent=(p,l,m)=>{if(!p||!m)return 0;
   const a=(l[1]-p[1])/(l[0]-p[0]),b=(m[1]-l[1])/(m[0]-l[0]);
   return a*b>0?2*a*b/(a+b):0};
  return a.slice(1).map((start,i)=>{
   const j=i+1,row=n=>keys[n]&&[keys[n][0],keys[n][j]];
   return mix(start,b[j],ease(x))+len*x*(1-x)*((1-x)*tangent(row(k-2),row(k-1),row(k))-x*tangent(row(k-1),row(k),row(k+1)));
  });
 }
 // t / pelvis, lean, shoulder turn, bank / R and L ankle (stride, lift, roll)
 // / sword arm, support arm (upper, lower) / blade pitch, reach, abduction, stance.
 const rest=[1.01,.061,-.10,0, -.121,0,0,.121,0,0, -.124,.88,-.198,.604,-.439,.562,.692,.296];
 const crouch=[.733,.44,-.153,.041, -.182,0,.15,.184,0,0, -.872,.405,-.57,.59,-.091,.31,.72,.286];
 const open=[.98,.15,.058,-.03, -.226,.051,.48,.204,.078,.39, -.431,.477,.029,1.11,-.215,.483,.775,.246];
 const jumpKeys=[
  [0,...rest],[.068,...crouch],
  [lift,.961,.195,-.11,.03, -.231,0,.48,.156,.06,.266, -.774,.269,-.162,1.004,-.149,.392,.736,.239],
  [.207,1.038,.063,.115,-.08, -.362,.041,.9,.359,.298,.16, -.266,.687,.36,1.849,-.039,.512,.804,.196],
  [.391,.987,.161,.238,-.138, -.417,.151,.964,.421,.391,.318, .07,1.02,.403,1.684,.086,.476,.883,.207],
  [.539,.965,.203,.185,-.061, -.371,.126,.837,.392,.264,.218, .127,1.017,.244,1.238,.021,.349,.863,.214],
  [.681,...open],[fall,.955,.238,-.055,0, -.167,0,.149,.223,0,-.057,-.59,.34,-.195,.757,-.219,.384,.754,.257]
 ];
 // The second impulse swaps the raised knee. Remain tucked during the turn,
 // then reach down into the same landing pose used for a late second jump.
 const flip=[
  [0,.87,.31,-.184,.054, -.214,.162,.52,.263,.213,.333, -.59,.636,-.28,1.163,-.126,.269,.71,.211],
  [.18,.932,.211,-.259,.15, .269,.31,.534,-.288,.155,.88, -.126,1.056,.21,1.462,.101,.328,.752,.211],
  [.41,.883,.365,-.232,.175, .39,.32,.46,-.283,.221,.95, -.041,1.264,.205,1.583,.186,.456,.628,.193],
  [.61,.911,.288,.052,.069, .447,.31,.381,-.327,.145,.724, -.053,1.187,-.031,1.256,.112,.424,.695,.207],
  [.807,.986,.139,.192,-.061, .286,.15,.159,-.264,.073,.592, -.311,.724,-.131,.833,-.073,.393,.869,.226],
  [1,.956,.236,.116,-.06, .19,0,-.041,-.187,0,.18, -.58,.382,-.21,.82,-.164,.349,.796,.27]
 ];
 function jump(t,boost=Infinity){
  const second=t>=boost,land=landAt(boost),dt=t-boost;
  let height=second?Math.max(0,heightAt(boost)+dt*(v1-.5*gravity*dt)):heightAt(t),turn=0;
  const hit=t-land,lo=second?flip.at(-1).slice(1):jumpKeys.at(-1).slice(1);
  let body;
  if(hit>=0){
   const hold=crouch.slice();
   hold[0]=.692;
   if(second){hold[4]=.176;hold[7]=-.168;hold[6]=0;hold[9]=.131;hold[2]=.126}
   body=at([[0,...lo],[.065,...hold],[.236,...rest]],hit);
  }else if(second){
   const u=cut(dt/(land-boost)),p=at(jumpKeys,Math.min(t,fall)),jump2=at(flip,u);
   body=p.map((a,i)=>mix(a,jump2[i],fade(dt,0,.113)));
   turn=2*Math.PI*ramp((u-.04)/.836,.234);
  }else body=at(jumpKeys,t);
  if(hit>=0&&second)turn=Math.PI*2;
  const amount=fade(t,0,.074)*(1-fade(hit,.059,.235));
  const state=hit>.235?'待机':hit>=0?'落地缓冲':t<lift?'屈膝':second?(dt<.16?'空中蹬跃':dt<(land-boost)*.72?'转身收膝':'准备落地'):t<lift+v0/gravity?'起跳':'下落';
  return {body,amount,state,height,turn,travel:0,air:t>=lift&&t<land,second,dash:0,
   kind:'jump',airTime:t-lift,land,ring:second?dt:-1,ringY:second?heightAt(boost):0,hit,boost};
 }
 const slideA=[
  [0,...rest],
  [.058,.743,.519,-.192,.109, -.263,.01,.365,.192,0,.018, -.907,.299,-.163,1.15,-.07,.233,.761,.228],
  [.139,.633,.854,-.201,.151, -.661,.051,.791,.367,.107,.452, -1.32,-.486,.321,1.43,-.025,.012,.676,.216],
  [.218,.697,.739,-.086,.103, -.683,.068,.974,.512,.043,-.084, -1.152,-.316,.224,1.382,-.136,.084,.708,.231],
  [.31,.693,.491,.137,-.047, -.338,.011,.478,.247,0,-.023, -.573,.497,-.413,.79,-.067,.342,.742,.287],
  [.468,...rest]
 ];
 const slideB=[
  [0,...slideA[4].slice(1)],
  [.058,.671,.6,.201,-.154, .032,.089,.266,-.146,0,.381,-.451,.814,-1.061,-.028,-.062,.306,.726,.243],
  [.137,.639,.867,.24,-.187, .417,.135,.264,-.453,.042,.86,-.154,1.024,-1.283,-.314,-.087,.479,.709,.205],
  [.22,.691,.743,.184,-.156, .455,.039,-.067,-.488,.025,.733,-.041,1.235,-1.096,.116,-.152,.429,.676,.232],
  [.306,.694,.475,-.101,.02, .226,0,-.025,-.336,.014,.427,-.234,.899,-.701,.456,-.146,.339,.763,.273],
  [.502,...rest]
 ];
 const dashDistance=t=>2.76*ramp((t-.024)/.286,.24);
 const dashWeight=t=>fade(t,.022,.095)*(1-fade(t,.201,.335));
 function dodge(t,next=Infinity){
  const second=t>=next,since=t-next,age=second?since:t;
  const a=at(slideA,t),b=second?at(slideB,age):a;
  const blend=second?fade(age,0,.085):0;
  const body=a.map((x,i)=>mix(x,b[i],blend));
  const weight=fade(t,0,.067)*(1-fade(t,.293,.468));
  const amount=weight+(1-weight)*(second?fade(age,0,.067)*(1-fade(age,.298,.502)):0);
  const dash=dashWeight(t)+(1-dashWeight(t))*(second?dashWeight(age):0);
  const state=age>(second?.502:.468)?'待机':age>.275?'刹步':second?'换步再闪':age<.06?'压低重心':'滑步闪避';
  return {kind:'dash',body,amount,dash,age,elapsed:t,state,second,turn:0,height:0,air:false,
   travel:dashDistance(t)+(second?dashDistance(age):0),hit:-1,ring:-1};
 }
 // One-handed blade. Yaw is measured from forward. The two strokes share
 // the contact and catch keys. The standalone return cut has its own pickup.
 // t / hips, lean, chest yaw, bank / upper arm azimuth, elevation /
 // blade azimuth, elevation, grip roll, wrist cant / counter arm poses.
 const guard=[1.01,.061,-.1,0, -1.70,-.796, -1.129,-.295,.645,.578, -.198,.604];
 const load=[.842,.188,-.69,.099, -2.01,-.396, -2.02,.171,.336,.525, .372,1.337];
 const close=[.817,.265,.882,-.133, .205,-.397, 1.277,-.126,.375,.546, -.934,.008];
 const strike=[
  [0,...guard],
  [.102,.922,.118,-.41,.063, -1.883,-.529, -1.61,.022,.48,.547, .115,.969],
  [.195,...load],
  [.251,.854,.234,-.38,.046, -1.32,-.384, -1.85,.198,.211,.55, .291,1.29],
  [.302,.894,.265,.133,-.04, -.657,-.318, -1.033,.141,.176,.577, -.036,.855],
  [.347,.871,.274,.59,-.107, -.224,-.277, -.012,.045,.186,.57, -.632,.34],
  [.402,.813,.267,.853,-.15, .164,-.358, 1.091,-.085,.303,.543, -.895,.075],
  [.446,...close]
 ];
 const catchAt=.446;
 const settle=[
  [.538,.839,.221,.735,-.113, .049,-.453, 1.107,-.284,.524,.548, -.754,.133],
  [.659,.956,.146,.236,-.065, -.842,-.654, .127,-.456,.651,.544, -.43,.432],
  [.779,.994,.078,-.088,0, -1.566,-.765, -1.018,-.364,.678,.563, -.213,.593],
  [.858,...guard]
 ];
 const gather=[
  [0,...guard],
  [.14,.917,.144,.267,-.044, -.793,-.521, -.292,-.434,.68,.541, -.467,.417],
  [.254,.854,.236,.714,-.094, -.043,-.426, .858,-.272,.493,.536, -.795,.147],
  [.341,...close]
 ];
 const riposte=[
  [.087,.767,.289,.993,-.134, .327,-.408, 1.412,-.174,.431,.527, -1.014,-.101],
  [.139,.804,.255,.758,-.077, -.002,-.451, 1.176,-.134,.446,.501, -.749,.019],
  [.201,.891,.189,.082,.029, -.75,-.452, .302,-.036,.427,.55, -.168,.648],
  [.253,.919,.14,-.441,.102, -1.223,-.327, -.902,.11,.276,.539, .228,1.136],
  [.319,.884,.113,-.76,.135, -1.923,-.289, -1.943,.254,.188,.523, .292,1.31],
  [.38,.854,.112,-.726,.127, -2.122,-.373, -2.149,.301,.193,.522, .262,1.239],
  [.47,.875,.152,-.552,.078, -2.05,-.469, -1.993,.151,.298,.541, .099,1.084],
  [.629,.997,.086,-.155,.019, -1.735,-.692, -1.218,-.236,.568,.558, -.156,.666],
  [.72,...guard]
 ];
 const follow=(prefix)=>prefix.concat(riposte.map(([t,...d])=>[prefix.at(-1)[0]+t,...d]));
 const blades={slash:strike.concat(settle),reverse:follow(gather),combo:follow(strike)};
 Object.assign(durations,{slash:.9,reverse:1.1,combo:1.22});cue.combo=catchAt;
 const isSword=key=>Object.hasOwn(blades,key)||isVertical(key)||['thrust','guard','parry'].includes(key);
 function swordMove(key,t){
  const solo=key==='reverse',combo=key==='combo',join=solo?.341:catchAt;
  const after=t-join,second=key!=='slash'&&after>=0;
  const readPose=u=>key==='slash'?at(blades.slash,u):u>=join?
   at([[0,...close],...riposte],u-join):at(solo?gather:blades.slash,u);
  const pose=readPose(t);
  const [hip,lean,twist,bank,ua,ue,yaw,pitch,roll,cant,other,elbow]=pose;
  // World-space foot targets. The front step is caught by the bent knee,
  // the rear foot takes weight for the return before settling into guard.
  const f=solo?fade(t,.076,.299):fade(t,.161,.354);
  const back=key==='slash'?0:fade(after,.082,.254);
  const travel=.36*f+.28*back;
  const end=key==='slash'?fade(t,.648,.845):fade(after,.405,.698);
  const rightPlant=solo?fade(t,.067,.289):fade(t,.139,.341);
  const leftPlant=key==='slash'?fade(t,.473,.642):fade(after,.055,.257);
  const rightZ=mix(-.121+.71*rightPlant-travel,-.121,end);
  const leftZ=.121+(key==='slash'?.36:.64)*leftPlant-travel;
  const raise=u=>4*u*(1-u);
  const body=[hip,lean,twist,bank,
   rightZ,.104*raise(rightPlant)+.065*raise(end),.16*raise(rightPlant),
   leftZ,.096*raise(leftPlant),.183*raise(leftPlant),
   0,0,other,elbow,0,0,.68,.296];
  const amount=fade(t,0,.123)*(1-fade(t,blades[key].at(-1)[0]-.14,blades[key].at(-1)[0]));
  const state=second?(after<.108?'换步蓄势':after<.183?'反手起刀':after<.33?'逆横斩':after<.467?'随势收刀':'回正'):
   solo?'引剑过身':t<.208?'沉肩蓄势':t<.287?'转腰送剑':t<.403?'横斩':t<.543?'收势':'回正';
  return {kind:'slash',mode:key,amount,body,travel,elapsed:t,second,state,air:false,height:0,dash:0,turn:0,
    blade:{ua,ue,yaw,pitch,roll,cant,lag:readPose(t-.108)[2]-twist},stroke:second?2:1,
    // During the backswing the first afterimage decays independently.
    strokes:[...(!solo?[[.237,.438,0]]:[]),...(key!=='slash'?[[join+.114,join+.341,1]]:[])]};
 }
 // Single sword vertical cuts. Reuse the upward path THROUGH the handoff:
 // the shoulders settle first while the tip continues past the wrist.
 const high=[.989,-.092,.096,-.094, -1.201,.552, .057,1.982,2.279,.47, -.815,.117];
 const liftCut=[
  [0,...guard],
  [.097,.902,.221,-.32,.135, -1.874,-.747, -1.257,-.384,.86,.538, .02,.852],
  [.19,.743,.368,-.536,.186, -1.365,-.306, -.932,-.442,1.13,.46, .395,1.36],
  [.249,.767,.342,-.422,.155, -.837,-.247, -.575,-.484,1.244,.46, .361,1.28],
  [.303,.853,.175,-.084,.059, -.38,-.101, -.229,-.188,1.326,.514, .112,1.057],
  [.351,.944,.023,.207,.007, -.265,.159, -.075,.499,1.559,.555, -.29,.618],
  [.406,.992,-.068,.246,-.048, -.748,.43, -.071,1.453,1.951,.53, -.66,.263],
  [.47,...high],
  [.53,.97,-.111,-.079,-.106, -1.33,.62, .065,2.193,2.335,.435, -.611,.316]
 ];
 const drawUp=[
  [0,...guard],
  [.093,.938,.114,-.236,.038, -1.774,-.434, -1.51,.041,.904,.565, -.073,.769],
  [.194,.935,.079,-.435,.029, -1.514,.086, -1.083,.784,1.452,.54, .178,1.012],
  [.288,.984,-.024,-.135,-.065, -1.19,.448, -.31,1.602,2.016,.514, -.257,.669],
  [.363,...high],
  [.423,...liftCut.at(-1).slice(1)]
 ];
 // Return along the outside shoulder on a standalone rising cut.
 const lowerGuard=[
  [0,...liftCut.at(-1).slice(1)],
  [.094,.939,-.033,-.228,-.025, -1.388,.419, -.484,1.736,2.009,.476, -.32,.483],
  [.196,.94,.101,-.291,.014, -1.416,-.089, -1.348,.843,1.418,.51, -.069,.802],
  [.337,.974,.135,-.145,.022, -1.52,-.644, -1.347,-.056,.894,.545, -.104,.702],
  [.452,...guard]
 ];
 const plant=[.713,.491,.526,-.129, -.218,-.19, .087,-.531,1.39,.492, -.94,-.095];
 const downCut=[
  [0,...liftCut.at(-1).slice(1)],
  [.075,.944,-.122,-.225,-.116, -1.425,.687, .109,2.354,2.345,.391, -.202,.725],
  [.124,.941,-.066,-.174,-.117, -1.249,.609, .085,2.239,2.271,.438, -.08,.99],
  [.172,.912,.08,.052,-.097, -.764,.437, -.047,1.724,2.051,.512, -.211,.748],
  [.22,.823,.299,.347,-.081, -.273,.111, -.172,.759,1.663,.562, -.621,.187],
  [.267,.73,.47,.518,-.121, -.169,-.143, .052,-.394,1.359,.543, -.915,-.047],
  [.29,...plant],
  [.332,...plant],
  [.406,.772,.403,.471,-.094, -.373,-.272, .028,-.438,1.342,.514, -.748,.051],
  [.546,.898,.187,.08,-.004, -.997,-.495, -.42,-.288,1.074,.566, -.431,.351],
  [.689,.986,.084,-.103,.017, -1.554,-.716, -1.028,-.253,.721,.569, -.219,.571],
  [.764,...guard]
 ];
 const verticalKeys=['rise','cleave','riseCombo'];
 const isVertical=k=>verticalKeys.includes(k);
 Object.assign(durations,{rise:1.04,cleave:1.24,riseCombo:1.35});
 cue.riseCombo=.449;
 function verticalMove(mode,t){
  const down=mode==='cleave',linked=mode==='riseCombo',solo=mode==='rise';
  const pre=down?drawUp:liftCut,post=solo?lowerGuard:downCut;
  const pivot=pre.at(-1)[0],u=t-pivot;
  const read=s=>s<pivot?at(pre,s):at(post,s-pivot);
  const [hip,lean,twist,bank,ua,ue,yaw,pitch,roll,cant,other,elbow]=read(t);
  const duration=pivot+post.at(-1)[0],amount=fade(t,0,.108)*(1-fade(t,duration-.128,duration));
  const leg=fade(t,down?.096:.164,down?.295:.36);
  const first=fade(t,down?.122:.187,down?.323:.377);
  const second=linked&&t>=cue.riseCombo;
  const follow=solo?0:fade(u,.092,.276);
  const travel=.325*first+.323*follow;
  const front=solo?fade(u,.035,.197):fade(u,.061,.262);
  const recover=solo?fade(u,.219,.426):fade(u,.435,.716);
  const arc=x=>4*x*(1-x);
  const zR=mix(-.121+.656*leg-travel,-.121,recover);
  const zL=.121+(solo?.325:.648)*front-travel;
  const body=[hip,lean,twist,bank,zR,.118*arc(leg)+.067*arc(recover),.216*arc(leg),
    zL,(solo?.079:.146)*arc(front),.224*arc(front),
    0,0,other,elbow,0,0,.68,.296];
  const state=t>=duration?'待机':u<0?(down?'举剑蓄势':
   t<.229?'沉身压剑':t<.31?'蹬地起剑':!second?'上挑': '高位接刀'):
   solo?(u<.121?'顺势卸力':'收剑回正'):
   u<.117?'换重心':u<.183?'踏步压肩':u<.29?'下劈':u<.397?'落刃制动':u<.56?'卸力':'收剑回正';
  return {kind:'slash',mode,amount,body,travel,elapsed:t,second,state,height:0,dash:0,air:false,turn:0,
   stride:solo?.325:.648,blade:{ua,ue,yaw,pitch,roll,cant,lag:read(t-.106)[2]-twist},
   impact:solo?null:pivot+.29,
   strokes:[...(!down?[[.24,.488,0]]:[]),...(!solo?[[pivot+.12,pivot+.29,1]]:[])]};
 }
 // The point stays level through the committed portion of the lunge. The
 // rear heel unweights as the front paw catches the full forward transfer.
 const thrustKeys=[
  [0,...guard],
  [.124,.875,.149,-.521,.056, -2.187,-.51, -.673,-.029,.625,.515, .281,1.148],
  [.222,.773,.218,-.694,.123, -1.902,-.391, -.536,.148,.826,.548, .474,1.406],
  [.259,.761,.267,-.456,.087, -1.48,-.315, -.268,.106,.785,.571, .213,1.117],
  [.314,.747,.405,.287,-.052, -.606,-.235, .08,.064,.437,.56, -.66,.265],
  [.357,.698,.522,.701,-.142, -.272,-.163, -.026,.013,.455,.59, -1.344,-.347],
  [.402,.697,.518,.685,-.134, -.298,-.175, -.024,.011,.45,.59, -1.33,-.369],
  [.491,.746,.466,.535,-.097, -.584,-.288, .078,-.027,.548,.569, -1.04,-.254],
  [.619,.856,.254,.146,-.029, -1.536,-.406, -.244,-.079,.673,.524, -.424,.404],
  [.772,.964,.092,-.212,.023, -1.901,-.657, -.894,-.171,.676,.551, -.06,.768],
  [.91,...guard]
 ];
 function thrust(t){
  const [hip,lean,twist,bank,ua,ue,yaw,pitch,roll,cant,other,elbow]=at(thrustKeys,t);
  const push=fade(t,.214,.367),front=fade(t,.168,.348),rear=fade(t,.454,.691);
  const withdraw=fade(t,.694,.91),arc=u=>4*u*(1-u);
  const travel=.787*push;
  const heel=.492*fade(t,.234,.345)*(1-fade(t,.553,.667));
  const toePivot=.263*(1-Math.cos(heel))+.156*Math.sin(heel);
  const body=[hip,lean,twist,bank,
   mix(-.121+1.329*front-travel,-.121,withdraw),.14*arc(front)+.075*arc(withdraw),.302*arc(front),
   .121+.787*rear-travel+toePivot,.119*arc(rear),heel,
   0,0,other,elbow,0,0,.68,.296];
  const state=t<.207?'收剑蓄势':t<.265?'后脚蹬地':t<.358?'突刺':t<.45?'定锋':t<.715?'撤剑跟步':t<.91?'回正':'待机';
  return {kind:'slash',mode:'thrust',amount:fade(t,0,.118)*(1-fade(t,.794,.91)),body,
   travel,stride:.787,elapsed:t,second:false,state,height:0,dash:0,air:false,turn:0,strokes:[],
   blade:{ua,ue,yaw,pitch,roll,cant,lag:at(thrustKeys,t-.125)[2]-twist}};
 }
 // Raise the blade across the chest. Holding keeps the arm braced; recoil
 // is additive so a hit never resets the entering or releasing wrist pose.
 const brace=[.843,.168,.296,-.046, -.571,-.706, -1.89,2.291,.094,.456, -.325,1.14];
 const readySword=[
  [0,...guard],
  [.055,.913,.138,.077,-.019, -1.085,-.678, -1.476,.665,.469,.484, -.32,.876],
  [.119,.85,.172,.287,-.054, -.618,-.692, -1.868,2.156,.186,.47, -.357,1.143],
  [.155,...brace]
 ];
 function block(age,releaseAge=-1,hitAge=-1,perfect=false){
  const released=releaseAge>=0,held=age-Math.max(0,releaseAge);
  const back=released?fade(releaseAge,0,.22):0;
  const wind=Math.min(.155,Math.max(0,held))*(1-back);
  const received=hitAge>=0,dt=hitAge;
  const recoil=received?fade(dt,0,.064)*(1-fade(dt,.064,perfect?.136:.211)):0;
  const deflect=received&&perfect?fade(dt,.034,.157)*(1-fade(dt,.187,.427)):0;
  const breath=.011*Math.sin(5.2*age),engage=fade(wind,0,.055);
  let [hip,lean,twist,bank,ua,ue,yaw,pitch,roll,cant,other,elbow]=at(readySword,wind);
  hip+=breath-.099*recoil+.071*deflect;
  lean-=.082*recoil+.237*deflect;
  twist-=.077*recoil+.304*deflect;
  bank+=.104*deflect;
  ua-=.053*recoil+.345*deflect;
  ue+=.094*recoil+.406*deflect;
  yaw+=-.056*recoil+.332*deflect;
  pitch+=.085*recoil-1.03*deflect;
  roll+=.158*deflect;
  other-=.271*recoil+.297*deflect;
  elbow+=.105*recoil-.617*deflect;
  const body=[hip,lean,twist,bank,-.121,0,0,.121,0,0,0,0,other,elbow,0,0,.68,.296];
  const state=released?(releaseAge>=.22?'待机':'解除格挡'):received&&dt<.33?
    (perfect?'完美弹反':'格挡成功'):age<.11?'举剑':'维持格挡';
  return {kind:'slash',mode:perfect?'parry':'guard',amount:engage,body,travel:0,stride:0,
   elapsed:age,second:false,state,height:0,dash:0,air:false,turn:0,strokes:[],
   hitAge,perfect,blade:{ua,ue,yaw,pitch,roll,cant,lag:.299*deflect}};
 }
 function blockClip(key,t){
  const parry=key==='parry',start=parry?.367:.082,hit=cue[key],release=parry?1.002:1.124;
  const move=block(Math.max(0,t-start),t-release,t-hit,parry);
  if(t<start)move.state=parry?'观察来袭':'待机';
  move.incoming=t<hit?hit-t:null;
  return move;
 }
 Object.assign(durations,{thrust:.96,guard:1.45,parry:1.33});
 Object.assign(cue,{guard:.659,parry:.51});
 function sample(key,t){
  if(key==='thrust')return thrust(t);
  if(key==='guard'||key==='parry')return blockClip(key,t);
  if(isVertical(key))return verticalMove(key,t);
  if(isSword(key))return swordMove(key,t);
  return isJump(key)?jump(t,cue[key]):dodge(t,cue[key]);
 }
 return {jump,dodge,block,durations,firstTime,chainTime,landAt,fall,lift,dashDistance,cue,sample,isJump,isSword,isVertical};
})();
