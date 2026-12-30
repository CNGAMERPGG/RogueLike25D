const skull=[
 [-.447,.102,.12,0,.088],[-.391,.319,.284,0,.066],[-.29,.493,.408,0,.038],
 [-.14,.615,.487,0,.016],[.045,.647,.525,0,-.005],[.212,.584,.487,0,-.018],
 [.35,.445,.381,0,-.039],[.425,.272,.254,0,-.048],[.464,.084,.105,0,-.047]];
const cranial=loft(head,P.fur,skull,20,0,(r,i)=>r<1?P.night:r>5?0x302f49:r==5?0x2b2a45:P.fur);
function faceZ(x,y){
 const i=clamp(skull.findIndex(a=>a[0]>=y),1,skull.length-1);
 const f=clamp((y-skull[i-1][0])/(skull[i][0]-skull[i-1][0]));
 let last=mid(cranial[i-1][0],cranial[i][0],f);
 for(let k=1;k<=5;k++){
  const next=mid(cranial[i-1][k],cranial[i][k],f);
  if(next.x>=Math.abs(x))return last.z+(next.z-last.z)*(Math.abs(x)-last.x)/(next.x-last.x);
  last=next;
 }
 return last.z;
}
function marking(s,c,pts,lift){
 const edges=pts.map(([x,y])=>[x*s,y]);
 const m=edges.reduce(([x,y],p)=>[x+p[0]/edges.length,y+p[1]/edges.length],[0,0]);
 const pos=([x,y])=>v(x,y,faceZ(x,y)+lift);
 for(let i=0;i<edges.length;i++){
  const a=edges[i],b=edges[(i+1)%edges.length];
  for(let t=0;t<5;t++){
   const interp=u=>[a[0]+u*(b[0]-a[0]),a[1]+u*(b[1]-a[1])];
   const p=interp(t/5),q=interp((t+1)/5);
   const from=(pt,u)=>pos([m[0]+(pt[0]-m[0])*u,m[1]+(pt[1]-m[1])*u]);
   for(let r=0;r<3;r++)quad(head,c,from(p,r/3),from(p,(r+1)/3),from(q,(r+1)/3),from(q,r/3),s<0);
  }
 }
}
for(const {ear,s} of limbs){
 // Thick, tapered ear with an inset pinna. All points in ear-local space.
 const ring=[[-.281,.015,.112],[-.02,-.086,.18],[.168,-.061,.105],[.234,.142,.006],[.276,.587,-.12],[.226,.568,-.082],[-.04,.355,.071]];
 const er=ring.map(([x,y,z])=>v(s*x,y,z));
 const inset=er.map((p,i)=>mid(p,[s*.104,.204,.132],.23).add(v(0,0,.018)));
 const inner=inset.map((p,i)=>mid(p,[s*.104,.204,.121],.094).add(v(0,0,-.043)));
 const tip=v(.125*s,.168,-.211);
 for(let i=0;i<er.length;i++){
  const k=(i+1)%er.length;
  tri(ear,i===2||i===3?P.crown:i===4?P.slate:i===5?P.fur2:P.fur,er[i],tip,er[k],s<0);
  quad(ear,i===3||i===4?P.slate:P.fur,er[i],er[k],inset[k],inset[i],s<0);
  quad(ear,P.ink,inset[i],inset[k],inner[k],inner[i],s<0);
  tri(ear,i<3?0x713148:i===6?0x8e394f:0xbe5362,inner[i],inner[k],v(s*.118,.162,.096),s<0);
 }
 const ep=(x,y,z)=>v(s*x,y,z);
 tri(ear,0xe77672,ep(.043,.24,.106),ep(.197,.43,.005),ep(.118,.214,.128),s>0);
 tuft(ear,P.fur2,ep(-.1,.00,.12),ep(.137,-.002,.19),ep(.098,-.08,.03),ep(.15,.178,.153));
 if(s===1){
  line(ear,P.bronze,ep(.206,.241,-.073),ep(.211,.298,-.091),.084,.082,9);
  line(ear,P.gold,ep(.206,.251,-.073),ep(.21,.291,-.09),.086,.083,9);
 }
 // Swept-back temple and cheek tufts, visible from 3/4 rear as well.
 for(const [y,l,z] of [[.02,.736,-.163],[-.108,.772,-.076],[-.208,.669,-.134]]){
  tuft(head,y>0?P.fur2:P.fur,[s*.425,y+.108,z+.315],[s*.49,y-.117,z+.27],[s*.47,y-.032,z-.129],[s*l,y+(y>0?.064:-.029),z-.025]);
 }
 tuft(head,P.cheek,[s*.312,-.284,-.22],[s*.431,-.115,-.26],[s*.24,-.123,-.396],[s*.537,-.232,-.42]);
 const eye=(c,p,l)=>marking(s,c,p,l+.009);
 // Angular golden almond, dark kohl edge and a tapered cat pupil.
 eye(0x0d0a1c,[[.049,-.092],[.118,-.183],[.272,-.197],[.397,-.151],[.472,-.051],[.526,.122],[.374,.08],[.17,-.015]],.012);
 eye(0xe37224,[[.087,-.092],[.17,-.165],[.31,-.164],[.406,-.088],[.472,.067],[.264,-.011]],.022);
 eye(0xffc13a,[[.107,-.101],[.186,-.154],[.293,-.155],[.389,-.09],[.45,.032],[.3,-.01]],.031);
 eye(0xffed8c,[[.127,-.108],[.214,-.146],[.3,-.136],[.377,-.071],[.417,.007],[.286,-.048]],.039);
 eye(P.ink,[[.211,-.045],[.234,-.148],[.262,-.048],[.259,-.018],[.22,-.036]],.047);
 eye(0xfffce9,[[.277,-.033],[.307,-.059],[.328,-.032],[.304,-.014]],.052);
 eye(0x37364f,[[.108,-.018],[.337,.085],[.473,.128],[.337,.149],[.202,.088]],.011);
 eye(P.slate,[[.391,-.182],[.515,-.129],[.464,-.196]],.009);
 eye(0x383650,[[.362,-.223],[.481,-.205],[.416,-.249]],.012);
 eye(0x35324b,[[.003,-.272],[.139,-.321],[.242,-.278],[.12,-.208],[.035,-.216]],.012);
 strip(head,0x131122,[[0,-.249,.456],[s*.053,-.284,.45],[s*.135,-.278,.437]],[.008,.007,.002]);
}
marking(1,0x393955,[[-.065,.272],[0,.126],[.065,.272],[0,.388]],.009);
tuft(head,P.ink,[-.073,-.202,.473],[.073,-.202,.473],[0,-.263,.452],[0,-.221,.507]);
tri(head,0xbd7072,[-.05,-.20,.482],[0,-.215,.505],[.049,-.20,.482]);
tuft(head,P.fur,[-.11,.423,.058],[.046,.419,.151],[.13,.396,-.093],[-.085,.543,-.09]);
tuft(head,P.fur2,[-.133,.418,-.107],[.076,.413,.013],[.157,.333,-.261],[.105,.495,-.22]);
for(const s of sides){
 tuft(head,0x302e49,[.04*s,.145,-.51],[.17*s,.281,-.452],[.303*s,.091,-.468],[.304*s,-.013,-.511]);
 tuft(head,0x2c2a46,[.057*s,-.115,-.478],[.263*s,.086,-.482],[.393*s,-.072,-.41],[.216*s,-.214,-.475]);
 tuft(head,P.fur2,[.388*s,.014,-.399],[.473*s,.084,-.339],[.557*s,-.069,-.261],[.596*s,-.135,-.343]);
}
