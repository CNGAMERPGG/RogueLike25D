// Hand-keyed turn, weight transfer and blade trajectories for the katana.
// Yaw is deliberately unwrapped so the second sweep carries the first one's momentum.
const weaveRankMotion=(()=>{
 const {sin,cos,min,max,PI,sqrt}=Math,D=PI/180;
 const cut=x=>min(1,max(0,x)),mix=(a,b,t)=>a+(b-a)*t;
 const fade=(t,a,b)=>{let x=cut((t-a)/(b-a));return x*x*(3-2*x)};
 // Monotone cubic interpolation: preserve still holds and avoid overshoot at
 // a foot plant, while passing through consecutive keys at nonzero velocity.
 function curve(keys){
  const m=keys.map((row,i)=>row.map((v,k)=>{
   if(!i||i+1===keys.length)return 0;
   const p=keys[i-1],n=keys[i+1],a=(v-p[k])/(row[0]-p[0]),b=(n[k]-v)/(n[0]-row[0]);
   return a*b>0?2*a*b/(a+b):0;
  }));
  return t=>{
   let i=0;while(i<keys.length-2&&t>keys[i+1][0])i++;
   const a=keys[i],b=keys[i+1],span=b[0]-a[0],x=cut((t-a[0])/span),s=x*x*(3-2*x);
   const out=[];
   for(let k=1;k<a.length;k++)out.push(mix(a[k],b[k],s)+span*x*(1-x)*((1-x)*m[i][k]-x*m[i+1][k]));
   return out;
  };
 }
 // Time, pelvis yaw, height, forward lean, torso turn, bank,
 // blade yaw and elevation, hilt angle from chest, hilt drop and reach,
 // support-hand weight, head lead, scabbard-side shoulder drag.
 const neutral=(t,turn=0)=>[t,turn,1.01,3,-6,0,-65,-17,-43,-.35,.59,0,0,0];
 const sweep=[
  neutral(0),
  [.092, -9,.91,12,-22,  4, -98,  7,-47,-.26,.61,0,  3, .1],
  [.194, 31,.77,18,-35,  8,-122, 14,-48,-.17,.60,0, 20,-.45],
  [.303,139,.81,22,-24,  9,-120,  3,-40,-.21,.66,0, 53,-.93],
  [.384,222,.85,20,-23,  4,-111, -6,-37,-.26,.62,0, 64,-1],
  [.450,275,.82,16,-29,  4,-103,-11,-34,-.23,.64,0, 52,-1],
  [.525,319,.78,14,-19,  6, -82, -8,-32,-.21,.68,0, 36,-.78],
  [.590,342,.85,12, 10,  0, -36, -4,-17,-.23,.72,0, 14,-.72],
  [.637,354,.88,12, 24, -5,   3, -2,  1,-.22,.74,0,  0,-.61],
  [.695,362,.81,17, 42, -9,  58, -5, 10,-.26,.70,0, -7,-.70],
  [.745,369,.73,19, 49,-10,  78,-10,  8,-.31,.61,0,-13,-.62]
 ];
 const lowFinish=[
  [.806,372,.70,23, 48,-11, 86,-13, 11,-.33,.58,0,-17,-.39],
  [.893,363,.79,16, 48, -8, 75, -8,  6,-.29,.57,0, -6, .19],
  [1.04,359,.86,12, 25, -4, 29,-15, -5,-.34,.57,0,  2, .21],
  neutral(1.28,360)
 ];
 const orbit=[
  [.800,386,.72,18, 42, -8, 78, -9,  7,-.25,.57,.32, -5,-.62],
  [.900,466,.85,12, 18, -1, 46,  2, -3,-.15,.59,1, 26,-.88],
  [.985,548,.95, 8,  4,  5, 21, 12, -5,-.08,.59,1, 54,-1],
  [1.065,629,.94, 8, -8,  4,  0, 15, -9,-.05,.60,1, 49,-1],
  [1.129,677,.93,10,  7,  2, 10, 11, -6,-.06,.62,1, 23,-.84],
  [1.202,695,.94,10, 19,  0, 17,  8, -3,-.07,.64,1, 12,-.65],
  [1.253,714,.79,16, 34, -7, 51,  2,  3,-.14,.63,1, -5,-.87],
  [1.314,730,.69,21, 45,-10, 80, -9,  9,-.22,.58,1,-15,-.92],
  [1.403,740,.64,24, 48,-11, 90,-15, 12,-.29,.55,1,-24,-.54],
  [1.490,734,.69,22, 46, -9, 84,-13, 10,-.29,.58,.64,-16,-.17],
  [1.582,723,.78,17, 46, -7, 73, -8,  6,-.27,.59,.05, -4,.28],
  [1.756,718,.86,10, 21, -4, 13,-15,-10,-.33,.56,0,  6,.21],
  neutral(2.006,720)
 ];
 // Counter cuts stay in front of the fighter. Only the low-to-high and
 // high-to-low *return* strokes are live. The short wrist loops are harmless.
 const moons=[
  neutral(0),
  [.080,  6,.944, 9, 14,-4,-20,-17,-10,-.32,.57,0,-2,-.4],
  [.153, 11,.875,13, 36,-7, 42,-21,  7,-.31,.56,0,-6,-.6],
  [.218, 12,.822,16, 42,-8, 68,-22, 15,-.34,.57,0,-9,-.15],
  [.266,  6,.847,14, 23,-5, 51,-14, 10,-.27,.64,0,-4,.55],
  [.312, -3,.905, 9, -6, 1,  1,  5, -4,-.18,.73,0, 6,.8],
  [.370,-10,.931, 6,-29, 7,-63, 26,-15,-.02,.66,0, 9,.53],
  [.406,-10,.900, 7,-23, 4,-73, 49,-19, .04,.59,0, 8,.28],
  [.445, -2,.894, 8,  6,-1, -8, 59,-12, .02,.691,0, 0,-.27],
  [.502, 11,.905, 9, 31,-6, 66, 23, 10, .04,.56,0,-9,-.55],
  [.538,  8,.878, 9, 23,-4, 54, 17,  8, .02,.61,0,-6,.15],
  [.582, -2,.843,15, -6, 2, -3, -2, -6,-.14,.72,0, 5,.88],
  [.639,-13,.761,19,-35, 6,-66,-19,-19,-.29,.64,0,11,.68]
 ];
 const moonEnd=[
  [.695,-15,.744,18,-38,7,-77,-20,-21,-.29,.63,0,14,.35],
  [.789, -8,.829,12,-29,5,-83,-12,-25,-.21,.61,0,11,-.09],
  [.890, -4,.898, 9,-23,3,-78,-12,-34,-.29,.57,0, 9,-.16],
  neutral(1.109)
 ];
 const flurry=[
  [.670,-11,.787,18,-21, 3,-69,  1,-25,-.25,.55,0, 8,.42],
  [.712,  0,.815,14,  6,-2, -4, 47,-12,-.20,.53,0, 1,-.23],
  [.762, 10,.850,13, 33,-6, 71,  6, 12,-.22,.56,0,-7,-.56],
  [.817, -2,.841,10, -1, 0,  0,  3, -4,-.21,.72,0, 4,.87],
  [.872,-12,.802,11,-32, 5,-68,  1,-19,-.23,.64,0, 9,.65],
  [.919, -8,.790,12,-16, 2,-72, 37,-18,-.18,.52,.24, 6,.17],
  [.969,  1,.754,15, 18,-4,  6, 51,  0,-.19,.56,.77,-5,-.46],
  [1.027,14,.721,18, 43,-9, 81,-10, 12,-.25,.52,1,-9,-.43],
  [1.073,10,.747,16, 34,-8, 69, -7,  8,-.20,.58,1,-6,.31],
  [1.137,-5,.852,10,-10, 1, -8,  7, -6,-.15,.65,1, 4,.98],
  [1.178,-8,.859, 9,-17, 3,-23, 10, -9,-.13,.64,1, 7,.83],
  [1.242,-19,.785,12,-44, 8,-78, 12,-14,-.08,.58,1,15,.81],
  [1.334,-21,.726,14,-46, 9,-93, 13,-18,-.11,.51,1,17,.48],
  [1.512,-11,.857, 8,-37, 6,-94,  9,-20,-.16,.51,.22,9,-.26],
  [1.67, -6,.943, 6,-19, 3,-78, -5,-29,-.22,.57,0,5,-.12],
  neutral(1.873)
 ];
 // The hands, not the pelvis, follow the rising edge. Keep a planted
 // support foot under the body through both lifts, even at the apex.
 const lift=[
  neutral(0),
  [.113, -6,.852,15,-14, 6,-44,-18,-19,-.27,.52,.42, 5,.38],
  [.207,-10,.675,27,-21, 8,-22,-27, -8,-.23,.53,1, 7,.43],
  [.295, -9,.610,32,-14, 6,-10,-34, -5,-.17,.58,1, 8,.19],
  [.354, -6,.638,28, -7, 3, -4,-33, -2,-.18,.62,1, 4,-.10],
  [.412, -2,.762,17,  4, 1,  1,-19, -1,-.12,.65,1, 1,-.41],
  [.469,  4,.886, 2, 11,-3,  4, 16, -7, .07,.64,1,-4,-.66],
  [.518,  7,.999,-9,  8,-6,  4, 65, -9, .30,.57,1,-5,-.62],
  [.588,  8,1.020,-14,0,-6, 21,96,-10, .34,.68,1,-6,-.37]
 ];
 const liftEnd=[
  [.647, 7,1.013,-13,-5,-5,25,97,-10,.34,.68,1,-5,-.11],
  [.738, 4,.975,-7,-8,-4,17,86,-11,.255,.718,.93,-3,.18],
  [.852,-3,.910, 4,-16,2,-30,61,-23,.18,.692,.35,6,.24],
  [.997,-6,.896,12,-22,4,-69,12,-34,-.19,.58,0,9,.31],
  neutral(1.184)
 ];
 const relift=[
  [.641, 7,.996,-9,-7,-7,-26,86,-23,.25,.71,.52,-3,.08],
  [.706, 1,.920, 0,-17,1,-66, 57,-40,.23,.681,0, 1,.22],
  [.771,-7,.792,13,-26,8,-87, 10,-40,-.08,.50,0, 7,.56],
  [.832,-10,.665,24,-21,8,-59,-23,-24,-.23,.51,.33,8,.41],
  [.898,-8,.606,30,-14,5,-13,-33,-8,-.17,.55,1,7,.15],
  [.956,-5,.673,26, -8,4, -5,-30,-2,-.17,.60,1,5,-.15],
  [1.009,1,.798,12, 4,1,1,-10,-2,-.07,.64,1,0,-.43],
  [1.063,6,.939,-3,11,-4,  3, 38,-8,.17,.62,1,-4,-.77],
  [1.123,8,1.026,-15,7,-6, 6, 82,-9,.32,.676,1,-6,-.56],
  [1.191,7,1.038,-18,-2,-7,20,98,-9,.35,.667,1,-7,-.39],
  [1.292,5,1.017,-16,-4,-6,16,99,-9,.34,.675,1,-6,-.08],
  [1.461,2,.951,-8,-6,-4,8,90,-10,.30,.697,1,-2,.23],
  [1.581,-3,.902,6,-15,2,-37,60,-26,.19,.688,.29,5,.26],
  [1.706,-5,.899,11,-20,4,-72,6,-36,-.20,.59,0,7,.30],
  neutral(1.884)
 ];
 // The first full cleave is shared exactly. For the double, the rebound
 // runs to the OUTSIDE of the right shoulder; there is no reset to idle.
 const sink=[
  neutral(0),
  [.126, -4,.946,10,-16,5,-48, 17,-16,-.14,.57,.55, 6,.30],
  [.241, -7,.984, -1,-11,4,-22, 69, -8, .14,.705,1, 5,.19],
  [.336, -8,1.007,-8,-5,2,11,89,-3, .28,.688,1,4,.13],
  [.413, -9,1.018,-16,-4,3,23,99,-3,.3,.71,1,3,.03],
  [.483, -7,1.003,-12,-6,4,21,95,-4,.285,.712,1,4,-.20],
  [.526, -4,.967, -7,-1,4,  6, 81, 0,.24,.702,1,0,-.32],
  [.568,  2,.842, 15, 8,0, -3, 42,-5,.15,.66,1,-4,-.47],
  [.598,  5,.715, 32, 9,-5,-5, -5,-8,-.05,.64,1,-6,-.59],
  [.628,  8,.621, 40,10,-6,-6,-32,-9,-.20,.58,1,-6,-.44],
  [.673,  8,.621, 40,10,-6,-6,-32,-9,-.20,.58,1,-6,-.42]
 ];
 const sinkEnd=[
  [.752, 7,.637,38,11,-5,-6,-32,-8,-.20,.57,1,-6,-.12],
  [.838, 5,.725,29, 9,-5,-12,-30,-7,-.23,.57,1,-4,.08],
  [.966,0,.852,19,1,0,-29,-19,-12,-.25,.55,.54,0,.24],
  [1.093,-4,.948,11,-9,3,-55,-14,-27,-.31,.56,0,3,.11],
  neutral(1.219)
 ];
 const crush=[
  [.708, 3,.701,31,-8, 2,-39,-19,-10,-.18,.56,1,3,.35],
  [.745,-7,.808,13,-27,9,-72,10,-14,-.01,.54,.90,8,.66],
  [.786,-10,.927,-3,-19,7,-42,61,-10,.188,.672,1,7,.50],
  [.842,-9,1.005,-16,-9,4,14,98,-5,.29,.71,1,3,.26],
  [.878,-8,.990,-13,-8,4,16,93,-4,.28,.714,1,2,-.21],
  [.917,-2,.916, -1, -3,3, 4, 69,0,.22,.70,1,1,-.33],
  [.948, 1,.781,25, 6,-1,-3, 26,-5,.11,.63,1,-4,-.54],
  [.968, 4,.675,37, 8,-4,-5,-10,-6,-.06,.63,1,-6,-.65],
  [.988, 6,.565,43,12,-6,-8,-32,-9,-.13,.58,1,-6,-.56],
  [1.058, 6,.565,43,12,-6,-8,-32,-9,-.13,.58,1,-6,-.53],
  [1.166, 6,.595,42,11,-5,-9,-32,-9,-.14,.57,1,-6,-.26],
  [1.255, 6,.624,40,11,-5,-8,-32,-9,-.18,.57,1,-6,-.01],
  [1.368, 4,.720,30, 9,-4,-12,-29,-7,-.23,.59,1,-4,.07],
  [1.552,-2,.838,19,-2,0,-31,-19,-15,-.28,.58,.60,2,.21],
  [1.677,-4,.938,11,-8,3,-52,-16,-28,-.32,.57,0,4,.15],
  neutral(1.82)
 ];
 // Footwork is authored separately from the sword. Each new support foot
 // touches down before the other lifts. Forward offsets are world distances.
 function sequence(body,windows,steps,phases){
  const end=body.at(-1)[0],pose=curve(body),distance=curve(steps);
  return {windows,end,pose,travel:t=>distance(t)[0],phases};
 }
 const hStep=[[0,0],[.128,.028],[.27,.32],[.428,.593],[.638,.98],[.745,1.11]];
 const hStart=[[0,'交叉步'],[.198,'转背蓄势'],[.426,'回身横扫']];
 const hLow=sequence(sweep.concat(lowFinish),[[.432,.745]],hStep.concat([[.847,1.2],[1.28,1.2]]),
  hStart.concat([[.745,'制动回腰'],[.90,'回正']]));
 const hHigh=sequence(sweep.concat(orbit),[[.432,.745],[.754,1.314]],hStep.concat([[.866,1.2],[1.045,1.43],[1.20,1.72],[1.391,1.90],[1.49,1.92],[2.006,1.92]]),
  hStart.concat([[.745,'换轴合握'],[.901,'第二圈'],[1.129,'终结横扫'],[1.314,'滑步制动'],[1.59,'回正']]));
 const rStep=[[0,0],[.176,.022],[.311,.19],[.462,.241],[.584,.394],[.639,.435]];
 const rStart=[[0,'引刀过身'],[.213,'第一刀 · 斜挑'],[.37,'翻腕回绕'],[.505,'第二刀 · 斜落']];
 const rLow=sequence(moons.concat(moonEnd),[[.223,.362],[.526,.637]],
  rStep.concat([[.738,.48],[1.109,.48]]),rStart.concat([[.64,'右腰收势'],[.79,'复位']]));
 const rHigh=sequence(moons.concat(flurry),[[.223,.362],[.526,.637],[.767,.87],[1.066,1.236]],
  rStep.concat([[.716,.489],[.84,.608],[.99,.666],[1.139,.845],[1.267,.953],[1.297,.96],[1.873,.96]]),
  rStart.concat([[.642,'翻腕换步'],[.764,'第三刀 · 平切'],[.88,'合握'],[1.058,'第四刀 · 终斩'],[1.242,'卸力'],[1.51,'回正']]));
 const liftStep=[[0,0],[.10,.012],[.295,.37],[.415,.559],[.578,.684]];
 const liftStart=[[0,'屈膝合握'],[.156,'滑步压刀'],[.365,'蹬地上挑']];
 const uLow=sequence(lift.concat(liftEnd),[[.35,.588]],liftStep.concat([[.695,.72],[1.184,.72]]),
  liftStart.concat([[.59,'举刀后仰'],[.754,'回正']]));
 const uHigh=sequence(lift.concat(relift),[[.35,.588],[.931,1.191]],
  liftStep.concat([[.708,.734],[.884,.918],[1.066,1.134],[1.191,1.2],[1.884,1.2]]),
  liftStart.concat([[.59,'松手绕刀'],[.788,'跟步再沉身'],[.931,'第二挑 · 送高'],[1.191,'高位收势'],[1.466,'回正']]));
 const dStep=[[0,0],[.193,.054],[.415,.133],[.516,.274],[.604,.55],[.628,.566],[.673,.566]];
 const dStart=[[0,'双手举刀'],[.325,'展肩跨步'],[.48,'重劈'],[.628,'触地顿帧']];
 const dLow=sequence(sink.concat(sinkEnd),[[.49,.628]],dStep.concat([[.758,.60],[1.219,.6]]),
  dStart.concat([[.673,'沉身制动'],[.84,'提刀复位']]));
 const dHigh=sequence(sink.concat(crush),[[.49,.628],[.88,.988]],
  dStep.concat([[.782,.757],[.877,.871],[.981,1.078],[.988,1.08],[1.82,1.08]]),
  dStart.concat([[.673,'借势回刀'],[.788,'换脚举刀'],[.88,'第二次重劈'],[.988,'触地顿帧'],[1.058,'低位制动'],[1.368,'提刀复位']]));
 // Four alternating, shoulder-led jabs and a distinct two-handed drive.
 // The tip pulls back *along* the attack line before changing its height.
 const needles=sequence([
  neutral(0),
  [.084,  7,.875,13, 16, -7,-34,-11,-67,-.27,.49,0, -2,-.42],
  [.162, 11,.723,12, 27, -9,  6,  8,-119,-.24,.52,0, -8,-.69],
  [.191, 10,.747,14, 21, -7, -1,  7,-101,-.24,.51,0, -6,-.35],
  [.255, -7,.834,23,-18,  6, 14,  2, 12,-.19,.72,0,  7, .89],
  [.272, -8,.833,24,-21,  6, 15,  2, 13,-.18,.72,0,  7, .76],
  [.329,  9,.786,12, 22, -5, -2, 13,-112,-.08,.49,0, -6,-.37],
  [.406, -7,.901,16,-15,  5, 10,  7,  8,-.03,.74,0,  6, .76],
  [.421, -8,.893,17,-19,  6, 10,  7, 11,-.04,.73,0,  6, .62],
  [.477,  8,.757,15, 20, -5,  9, -2,-109,-.27,.47,0, -7,-.49],
  [.552, -8,.768,25,-23,  4, 18, -3, 14,-.25,.72,0,  8, .87],
  [.568, -9,.771,26,-24,  4, 18, -3, 15,-.24,.72,0,  9, .71],
  [.626, 10,.768,13, 22, -6, -7, 12,-104,-.15,.48,0, -6,-.48],
  [.697, -7,.856,20,-16,  4,  8,  4, 13,-.13,.73,0,  6, .87],
  [.712, -8,.857,20,-18,  4,  9,  4, 14,-.13,.73,0,  6, .68],
  [.775,  7,.72, 14, 23, -9,  1,  4,-78,-.23,.44,.34,-7,-.56],
  [.838, 10,.643,13, 22, -7, -1,  6,-50,-.23,.36,1,-8,-.85],
  [.906,  2,.712,22, 10, -3, -1,  3,-20,-.19,.56,1,-2,-.21],
  [.962, -7,.707,36, -6,  1,  8,  1,  9,-.10,.71,1, 6, .97],
  [1.013,-7,.707,36, -6,  1,  8,  1,  9,-.10,.71,1, 6, .97],
  [1.118,-4,.77, 27, -6,  1,  6,  0, -3,-.16,.59,1, 4, .54],
  [1.243, 4,.902,14,  6, -4, -8, -6,-34,-.28,.48,.25,-3,-.47],
  neutral(1.429)
 ],[[.18,.271],[.34,.42],[.486,.567],[.633,.711],[.83,.971]],
 [[0,0],[.17,.012],[.25,.154],[.41,.248],[.552,.313],[.715,.373],[.839,.422],[.971,.95],[1.014,.95],[1.17,.96],[1.429,.96]],
 [[0,'压身引刀'],[.18,'第一刺 · 平刺'],[.34,'第二刺 · 高刺'],[.486,'第三刺 · 低刺'],[.633,'第四刺 · 追身'],[.727,'双手合握'],[.83,'第五刺 · 蹬地贯穿'],[1.014,'抽刀复位']]);
 needles.feet=[[[0,.082,-.296,-.121],[.253,.751,-.246,.567],[.969,1.11,-.217,1.492],[1.286,10,-.296,.839]],
               [[0,.285,.296,.121],[.486,.973,.316,.303],[1.105,1.29,.318,.856],[1.392,10,.296,1.081]]];
 // Sword flight. During the release the katana stays in the same skeleton
 // and gets a world-space constraint relative to the right boot. Its grip
 // is back in the hand before the first possible combo transition.
 const ride=sequence([
  neutral(0),
  [.078,  4,.773,23, 10, -4,-19,-18,-87,-.42,.51,0,-3,-.45],
  [.117,  7,.680,29, 12, -6, -7,-21,-102,-.48,.5,0,-5,-.58],
  [.178, 10,.99, 15,  3, -6, -4,  1,-115,-.34,.585,0,-8,-.43],
  [.233,  3,1.254, 6, -9,  2, -4,  0,-99,-.15,.65,0,0,.33],
  [.271, -8,1.156,21,-12,  5,  3,  0,-88,-.27,.69,0,6,.44],
  [.314,-12,1.093,34, -3,  8, 10,  1,-91,-.2,.66,0,9,.71],
  [.433,-13,1.241,40, -5,  5, 11,  1,-100,-.12,.65,0,10,.68],
  [.625,-10,1.307,32,-10,  2, 10, -1,-103,-.21,.62,0,7,.86],
  [.793,-14,1.219,37,-10,  6, 11,  1,-93,-.17,.65,0,11,.83],
  [.9,-13,1.169,28,-16,7,6,4,-81,-.23,.64,0,11,.72],
  [.97, -9,1.329,17,-14,  6, 10, -4,-85,-.30,.64,0,6,.48],
  [1.026,-6,1.417,8,-8,  4, -5, -9,-90,-.46,.61,0,6,.33],
  [1.105, 2,1.008,18, 3, -4,-20,-14,-90,-.51,.5,0,0,-.33],
  [1.16,  5,.678,32, 9, -5,-32,-11,-88,-.4,.53,0,-3,-.64],
  [1.225, 6,.728,22, 8, -4,-46,-11,-79,-.36,.56,0,-5,-.43],
  neutral(1.37)
 ],[[.33,.425],[.453,.55],[.58,.675],[.706,.8],[.83,.921]],
 [[0,0],[.107,.013],[.228,.12],[.27,.154],[.37,.47],[.606,1.998],[.898,3.907],[.991,4.41],[1.114,4.719],[1.222,4.8],[1.37,4.8]],
 [[0,'屈膝起剑'],[.114,'松手腾身'],[.215,'踏剑'],[.27,'压低加速'],[.37,'御剑飞行'],[.921,'跃下'],[1.036,'探手接剑'],[1.122,'滑步落地'],[1.222,'收势']]);
 // Height of the upper edge where the front boot rests. The trailing
 // leg unfolds backward; the free arm swings out to balance the turn.
 const hover=curve([[0,.29],[.188,.31],[.27,.416],[.314,.384],[.433,.50],[.625,.516],[.793,.43],[.903,.442],[.978,.501],[1.105,.402]]);
 const board=curve([
  [0,-.296,.157,-.121,0,.296,.157,.121,0],
  [.092,-.285,.157,-.149,0,.28,.157,.11,0],
  [.143,-.236,.34,-.032,.17,.27,.172,.054,.04],
  [.211,-.133,.727,.176,.14,.32,.535,-.319,.46],
  [.268,-.075,.574,.283,0,.41,.74,-.625,.77],
  [.325,-.075,.548,.283,0,.43,.808,-.726,.79],
  [.458,-.075,.66,.283,0,.41,.916,-.742,.91],
  [.651,-.075,.68,.283,0,.32,.853,-.727,.89],
  [.819,-.075,.586,.283,0,.395,.883,-.74,.92],
  [.923,-.075,.613,.283,0,.44,.823,-.657,.74],
  [.978,-.055,.779,.367,-.08,.39,.713,-.49,.56],
  [1.02,-.086,.865,.43,-.14,.328,.667,-.308,.34],
  [1.08,-.122,.545,.489,-.076,.232,.36,-.33,.22],
  [1.135,-.183,.157,.47,0,.23,.172,-.467,.045],
  [1.175,-.196,.157,.407,0,.268,.157,-.442,0],
  [1.236,-.23,.157,.27,0,.29,.157,-.353,0],
  [1.318,-.292,.157,-.097,0,.296,.212,.029,.14],
  [1.37,-.296,.157,-.121,0,.296,.157,.121,0]]);
 const clips={slash:[hLow,hHigh],reverse:[rLow,rHigh],rise:[uLow,uHigh],cleave:[dLow,dHigh],thrust:[needles,ride]};
 function clip(k,tier){return clips[k][tier-1]}
 function phase(n,t){
  let label='';
  for(const [start,title] of n.motion.phases)if(t>=start)label=title;
  return label;
 }
 // [plant time, release time, lateral offset, lane position]. At the end
 // of a pivot the boot can turn on its ball without the contact drifting.
 // Alternate support through the crossing step, spin and recovery. The
 // leading paw stays down until the rear paw has caught up to the hips.
 const H=[[[0,.046,-.296,-.121],[.252,.396,.14,.40]],
          [[0,.252,.296,.121],[.39,.568,-.202,.561]]];
 hLow.feet=[H[0].concat([[.564,.823,-.29,1.28],[.994,10,-.296,1.079]]),
            H[1].concat([[.713,.998,.284,.837],[1.168,10,.296,1.321]])];
 hHigh.feet=[H[0].concat([[.564,.73,-.29,1.28],[.905,1.073,.191,1.379],[1.218,1.704,-.312,2.19],[1.871,10,-.296,1.799]]),
            H[1].concat([[.713,.91,.284,.837],[1.065,1.221,-.245,1.451],[1.347,1.515,.287,1.636],[1.7,10,.296,2.041]])];
 // Support foot remains on the ground throughout a riposte or heavy cut.
 rLow.feet=[[[0,.30,-.296,-.121],[.488,.714,-.254,.346],[.893,10,-.296,.359]],
            [[0,.092,.296,.121],[.286,.49,.283,.471],[.673,.899,.292,.67],[1.047,10,.296,.601]]];
 rHigh.feet=[[[0,.30,-.296,-.121],[.488,.682,-.254,.346],[.856,1.03,-.295,.794],[1.229,1.525,-.264,.752],[1.698,10,-.296,.839]],
             [[0,.092,.296,.121],[.286,.49,.283,.471],[.673,.87,.292,.67],[1.027,1.235,.293,.856],[1.342,1.704,.296,1.223],[1.858,10,.296,1.081]]];
 uLow.feet=[[[0,.319,-.296,-.121],[.552,.735,-.278,.517],[.917,10,-.296,.599]],
            [[0,.091,.296,.121],[.306,.555,.235,.727],[.673,.93,.267,.887],[1.08,10,.296,.841]]];
 uHigh.feet=[[[0,.319,-.296,-.121],[.552,.735,-.278,.517],[.918,1.206,-.264,1.267],[1.429,1.622,-.252,1.018],[1.787,10,-.296,1.079]],
             [[0,.091,.296,.121],[.306,.555,.235,.727],[.673,.93,.267,.887],[1.17,1.461,.281,1.32],[1.602,10,.296,1.321]]];
 dLow.feet=[[[0,.217,-.296,-.121],[.573,.855,-.257,1.014],[1.088,10,-.296,.479]],
            [[0,.579,.296,.121],[.80,1.09,.302,.562],[1.189,10,.296,.721]]];
 dHigh.feet=[[[0,.217,-.296,-.121],[.573,.965,-.257,1.014],[1.084,1.361,-.316,.692],[1.56,10,-.296,.959]],
             [[0,.579,.296,.121],[.926,1.17,.271,1.493],[1.344,1.573,.297,1.42],[1.756,10,.296,1.201]]];
 function step(track,t){
  let i=0;
  while(i<track.length-1&&t>=track[i+1][0])i++;
  const start=track[i],next=track[i+1]||start;
  const u=next===start?0:fade(t,start[1],next[0]),lift=4*u*(1-u);
  return [mix(start[2],next[2],u),mix(start[3],next[3],u),lift];
 }
 function sample(n,t){
  const m=n.motion,turn=m.pose(t);
  const [yaw,hip,lean,twist,bank,blade,pitch,bearing,drop,reach,support,look,drag]=turn;
  const body=[hip,lean*D,twist*D,bank*D,-.121,0,0,.121,0,0,0,0,
    -.29+.60*drag,.71+.46*drag,0,0,.68,.296];
  const amount=m===ride?fade(t,0,.076)*(1-fade(t,1.222,1.366)):fade(t,0,m===needles?.092:.142)*(1-fade(t,m.end-.274,m.end-.017));
  return {kind:'slash',mode:n.key,amount,body,elapsed:t,turn:yaw*D,height:0,dash:0,air:false,
   blade:{ua:(blade*.73-25)*D,ue:-.36,yaw:blade*D,pitch:pitch*D,roll:(n.key==='rise'||n.key==='cleave'?1.50:.48),cant:.58,lag:.59*drag},
   bearing:bearing*D,drop,reach,support,look:look*D,drag,twist:twist*D,strokes:[]};
 }
 function createFitter(cat){
  const T=THREE,Q=T.Quaternion,V=T.Vector3,j=cat.j,v=(...p)=>new V(...p);
  const getP=b=>b.getWorldPosition(v()),getQ=b=>b.getWorldQuaternion(new Q());
  const dir=(angle,pitch=0)=>v(sin(angle)*cos(pitch),sin(pitch),cos(angle)*cos(pitch));
  const down=v(0,-1,0);
  function orient(b,q,w){
   const local=getQ(b.parent).invert().multiply(q);
   b.quaternion.slerp(local,w);
  }
  function solve(first,lower,target,pole,w){
   const lenA=lower.position.length(),lenB=lower.children[0].position.length();
   const ray=target.clone().sub(getP(first)),span=max(.032,min(ray.length(),lenA+lenB-.0003));ray.normalize();
   const bend=pole.addScaledVector(ray,-ray.dot(pole)).normalize();
   const h=(lenA*lenA-lenB*lenB+span*span)/(2*span);
   const top=ray.clone().multiplyScalar(h).addScaledVector(bend,sqrt(max(0,lenA*lenA-h*h)));
   const bottom=ray.multiplyScalar(span).sub(top);
   const q1=new Q().setFromUnitVectors(down,top.normalize());
   const q2=new Q().setFromUnitVectors(down,bottom.normalize());
   orient(first,q1,w);lower.quaternion.slerp(q1.invert().multiply(q2),w);
  }
  function feet(m,t,state,w){
   const z=m.travel(t);
   const angle=state.turn+state.twist*.17;
   for(const [i,side] of ['R','L'].entries()){
    const s=i===0?-1:1,foot=j['Paw_'+side];
    const [x,f,lift]=step(m.feet[i],t),tip=.253*lift;
    const goal=v(x,.157*cos(tip)+.263*sin(tip)+.132*lift,f-z);
    const thigh=j['Thigh_'+side],shin=j['Shin_'+side];
    const hip=getP(thigh),dx=goal.x-hip.x,dz=goal.z-hip.z;
    const limit=sqrt(max(.006,.928**2-(goal.y-hip.y)**2));
    const k=min(1,limit/max(.0001,Math.hypot(dx,dz)));
    goal.x=hip.x+k*dx;goal.z=hip.z+k*dz;
    solve(thigh,shin,goal,dir(angle+s*.31),w);
    orient(foot,new Q().setFromEuler(new T.Euler(tip,angle+s*.18,0,'YXZ')),w);
   }
  }
  function sail(t,s){
   const boardContact=fade(t,.212,.268)*(1-fade(t,.924,.975)),deck=hover(t)[0];
   const free=fade(t,.107,.186)*(1-fade(t,1.034,1.107));
   const riding=fade(t,.139,.337)*(1-fade(t,.903,1.1));
   const bootWeight=fade(t,0,.08)*(1-fade(t,1.313,1.363));
   const p=board(t);
   p[1]=mix(p[1],deck+.157,boardContact);
   for(const [i,side] of ['R','L'].entries()){
    const q=i*4,foot=j['Paw_'+side],thigh=j['Thigh_'+side],shin=j['Shin_'+side];
    const aim=v(p[q],p[q+1],p[q+2]),angle=s.turn+(i?.44:-.36);
    solve(thigh,shin,aim,dir(angle),bootWeight);
    orient(foot,new Q().setFromEuler(new T.Euler(p[q+3],angle*(i?.81:.49),0,'YXZ')),bootWeight);
   }
   if(free>0){
    const shoulder=getP(j.Arm_L);
    const counter=shoulder.clone().add(v(.55,-.3+.232*riding,-.32-.108*riding));
    solve(j.Arm_L,j.Forearm_L,counter,dir(1.49,-.27),free);
    orient(j.Hand_L,getQ(j.Forearm_L),free);
    const rear=getP(j.Arm_R).add(v(-.404,-.152,-.492-.094*riding));
    solve(j.Arm_R,j.Forearm_R,rear,dir(-1.87,-.55),riding);
    orient(j.Hand_R,getQ(j.Forearm_R),riding);
    // Slide the sword across only after both feet leave the floor.
    // On dismount move back round the right knee before regaining the grip.
    const align=fade(t,.175,.259)*(1-fade(t,.93,1.022));
    const x=mix(-.76,-.075,align),y=deck-.082+.08*(1-align);
    const z=mix(-.245,-.439,align);
    const hand=getP(j.Hand_R),hq=getQ(j.Hand_R).invert();
    const blade=j.Moon_Blade;
    blade.position.copy(v(x,y,z).sub(hand).applyQuaternion(hq)).multiplyScalar(free);
    const tip=dir((1-align)*(t<.55?.22:-.29)),side=v(0,1,0);
    const aim=new Q().setFromRotationMatrix(new T.Matrix4().makeBasis(side,tip,side.clone().cross(tip)));
    blade.quaternion.identity().slerp(hq.multiply(aim),free);
    // Let the scabbard lift clear of the trailing foot as the coat fans out.
    j.Scabbard.quaternion.premultiply(new Q().setFromAxisAngle(v(1,0,0),.116*riding));
    for(const side of ['R','L'])j['Ear_'+side].rotation.x-=.25*riding;
   }
  }
  return (n,t,s,f)=>{
   const w=s.amount;if(w<.00001)return;
   const a=s.turn+s.twist,forward=s.turn+s.blade.yaw;
   const axis=dir(forward,s.blade.pitch),cross=dir(forward+PI/2);
   const tangent=cross.clone().multiplyScalar(-cos(s.blade.roll))
    .addScaledVector(axis.clone().cross(cross),sin(s.blade.roll));
   const grip=new Q().setFromRotationMatrix(new T.Matrix4().makeBasis(tangent,axis,tangent.clone().cross(axis)));
   const oR=getP(j.Arm_R),oL=getP(j.Arm_L);
   const target=oR.clone().lerp(oL,.5).addScaledVector(dir(a+s.bearing),s.reach);
   target.y+=s.drop;
   // The edge is slightly curved: solve its actual tip height, not the
   // pommel height, so a compressed stance can never drive it below ground.
   if(n.key==='rise'||n.key==='cleave')target.y=max(target.y,.027-1.592*axis.y-.113*tangent.y);
   const off=axis.clone().multiplyScalar(-.17);
   // Project the grip into the reach of both arms. The off hand stays on
   // the end of the hilt through the low cut and the follow-through.
   for(let k=0;k<4;k++){
    for(const center of [oR,...(s.support>.03?[oL.clone().sub(off)]:[])]){
     const d=target.distanceTo(center);if(d>.779)target.lerp(center,1-.779/d);
    }
   }
   solve(j.Arm_R,j.Forearm_R,target,dir(a-1.3,-.96),w);
   orient(j.Hand_R,grip,w);
   const lock=w*s.support;
   if(lock>.0001){
    const support=getP(j.Hand_R).add(off);
    solve(j.Arm_L,j.Forearm_L,support,dir(a+1.36,-.81),lock);
    const q=grip.clone().multiply(new Q().setFromAxisAngle(v(0,1,0),PI-.36));
    orient(j.Hand_L,q,lock);
   }
   const footLock=fade(t,0,.142)*(1-fade(t,n.motion.end-.115,n.motion.end-.019));
   if(n.motion===ride)sail(t,s);
   else if(!f.air)feet(n.motion,t,s,footLock*(f.j?fade(f.t,f.j.land,f.j.land+.125):1));
   j.Head.rotation.y+=s.look*w;
   j.Tail_0.rotation.y+=.49*s.drag*w;
   j.Tail_2.rotation.x+=.21*w*(s.body[0]-.84);
   for(let i=0;i<4;i++){
    for(const tag of ['A','B'])j['Scarf_'+tag+'_'+i].rotation.y+=s.drag*w*(i?.071:.49);
   }
   cat.mesh.updateMatrixWorld(true);cat.mesh.skeleton.update();
  };
 }
 return {clip,phase,sample,createFitter};
})();
