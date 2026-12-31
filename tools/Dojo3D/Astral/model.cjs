module.exports = function astralCat(T){
const v=(x=0,y=0,z=0)=>new T.Vector3(x,y,z), V=p=>p.isVector3?p.clone():v(...p);
const {sin,cos,PI,sqrt}=Math, tau=2*PI, dirY=v(0,1,0), down=v(0,-1,0), AX=v(1,0,0),AZ=v(0,0,1);
const q=()=>new T.Quaternion(), eul=(x,y,z)=>q().setFromEuler(new T.Euler(x,y,z,'YXZ'));
const mid=(a,b,t=.5)=>V(a).lerp(V(b),t), clamp=(x,l=0,h=1)=>Math.min(h,Math.max(l,x)),sides=[-1,1];
const P={ink:0x100f20, fur:0x24233b, fur2:0x33314c,slate:0x434462, crown:0x3f3e5f, cheek:0x26243e, muzzle:0x47425c,ear:0x9b475c,rose:0xe98683,
 night:0x18182c,robe:0x2b3347, lapel:0x425066, wrap:0x673239, steel:0x546986, light:0xa4bad1,
 leather:0x412831,leather2:0x6c3940, wine:0x661330, shade:0x921632, cloth:0xc51338,scarlet:0xf02f41, silk:0xff6055,
 bone:0xd4bfaa,cream:0xffebc8,ivory:0xfff4da,brass:0x8d492a,bronze:0xc97936,gold:0xffbd53,sun:0xffe39b,teal:0x49dfdd};
const bones=[],j={},parts=[],palette=new Map();
function joint(name,parent,pos){
 const b=new T.Bone();b.name=name;b.position.copy(V(pos));b.userData.slot=bones.length;
 if(parent)parent.add(b);bones.push(b);j[name]=b;return b
}
const base=joint('Root',null,[0,0,0]),hip=joint('Hips',base,[0,1.01,0]),spine=joint('Chest',hip,[0,.12,0]),head=joint('Head',spine,[0,.975,.06]);
const lengths=[.47,.46,.394,.39],limbs=[];
for(const sign of sides){
 const tag=sign<0?'R':'L';
 const leg=joint('Thigh_'+tag,hip,[sign*.18,-.017,0]),shin=joint('Shin_'+tag,leg,[0,-lengths[0],0]),foot=joint('Paw_'+tag,shin,[0,-lengths[1],0]);
 const arm=joint('Arm_'+tag,spine,[sign*.325,.444,0]),low=joint('Forearm_'+tag,arm,[0,-lengths[2],0]),hand=joint('Hand_'+tag,low,[0,-lengths[3],0]);
 const ear=joint('Ear_'+tag,head,[sign*.382,.275,-.01]);
 limbs.push({leg,shin,foot,arm,low,hand,ear,s:sign});
}
const wand=joint('Star_Wand',j.Hand_R,[0,0,0]);
const tailBones=[];
const color=c=>{if(!palette.has(c))palette.set(c,new T.Color(c));return palette.get(c)};
function tri(b,c,a,d,e,rev=false){
 if(rev)[d,e]=[e,d];
 const p=V(a),r=V(d),s=V(e),normal=V(r).sub(p).cross(V(s).sub(p)).normalize();
 if(normal.lengthSq()<.5)return;
 parts.push({b,points:[p,r,s],normal,c:color(c)})
}
function quad(b,c,a,d,e,f,rev=false){tri(b,c,a,d,e,rev);tri(b,c,a,e,f,rev)}
function polygon(b,c,points,reverse=false){
 const m=points.reduce((a,p)=>a.add(V(p)),v()).multiplyScalar(1/points.length);
 for(let i=0;i<points.length;i++)tri(b,c,m,points[i],points[(i+1)%points.length],reverse)
}
function loft(b,c,rows,n=12,rot=0,facet=null){
 const rings=rows.map(([y,xr,zr,cx=0,cz=0])=>Array.from({length:n},(_,i)=>{
  const a=rot+tau*i/n;return v(cx+xr*sin(a),y,cz+zr*cos(a))
 }));
 for(let r=1;r<rings.length;r++)for(let i=0;i<n;i++){
  const k=(i+1)%n,L=rings[r-1],H=rings[r];
  quad(b,facet?facet(r-1,i,c):c,L[i],L[k],H[k],H[i]);
 }
 polygon(b,c,rings[0],true);polygon(b,c,rings.at(-1));return rings;
}
function ball(b,c,center,r,n=10,m=6,spin=null){
 const rows=[];
 for(let i=0;i<=m;i++){
  const a=(i/m-.5)*PI;
  rows.push([center[1]+sin(a)*r[1],Math.max(.0002,cos(a)*r[0]),Math.max(.0002,cos(a)*r[2]),center[0],center[2]]);
 }
 if(!spin)return loft(b,c,rows,n);
 const start=parts.length;loft(b,c,rows,n);
 for(const f of parts.slice(start)){for(const p of f.points)p.sub(V(center)).applyQuaternion(spin).add(V(center));f.normal.applyQuaternion(spin)}
}
function line(b,c,A,B,ra,rb=ra,n=8){
 A=V(A);B=V(B);const d=B.clone().sub(A).normalize();
 const U=(Math.abs(d.y)<.92?dirY:AZ).clone().cross(d).normalize(),W=d.clone().cross(U);
 const ring=(p,r)=>Array.from({length:n},(_,i)=>p.clone().addScaledVector(U,r*cos(tau*i/n)).addScaledVector(W,r*sin(tau*i/n)));
 const a=ring(A,ra),z=ring(B,rb);
 for(let i=0;i<n;i++){const k=(i+1)%n;quad(b,c,a[i],a[k],z[k],z[i])}
 polygon(b,c,a,true);polygon(b,c,z);
}
function strip(b,c,ps,r,n=6){for(let i=1;i<ps.length;i++)line(b,c,ps[i-1],ps[i],Array.isArray(r)?r[i-1]:r,Array.isArray(r)?r[i]:r,n)}
function gem(b,c,p,rx,ry,d=.01){
 const [x,y,z]=p,a=[[x,y+ry,z],[x-rx,y,z],[x,y-ry,z],[x+rx,y,z]];
 for(let i=0;i<4;i++)tri(b,c,[x,y,z+d],a[i],a[(i+1)%4])
}
function tuft(b,c,A,B,C,D){
 const ring=[A,B,C].map(V),tip=V(D),inward=V(A).sub(V(C)).cross(V(B).sub(V(C))).dot(tip.clone().sub(V(C)))>0;
 polygon(b,c,ring,inward);
 for(let i=0;i<3;i++)tri(b,c,ring[i],ring[(i+1)%3],tip,!inward);
}
function bake(){
 base.updateMatrixWorld(true);const geo=new T.BufferGeometry(),pos=[],nor=[],col=[],index=[],weight=[];
 for(const f of parts)for(const a of f.points){
  const b=f.b,slot=b.userData.slot;
  pos.push(...a.clone().applyMatrix4(b.matrixWorld).toArray());nor.push(...f.normal.clone().transformDirection(b.matrixWorld).toArray());
  col.push(...f.c.toArray());
  const skin=b.skin?b.skin(a):[slot,0,1,0];index.push(skin[0],skin[1],0,0);weight.push(skin[2],skin[3],0,0);
 }
 const F=T.Float32BufferAttribute;
 geo.setAttribute('position',new F(pos,3));geo.setAttribute('normal',new F(nor,3));geo.setAttribute('color',new F(col,3));
 geo.setAttribute('skinIndex',new T.Uint16BufferAttribute(index,4));geo.setAttribute('skinWeight',new F(weight,4));
 const mat=new T.MeshStandardMaterial({name:'Moonwell_Palette',vertexColors:true,roughness:.79,metalness:.035,side:T.DoubleSide});
 const mesh=new T.SkinnedMesh(geo,mat);mesh.name='Aster';mesh.frustumCulled=false;
 mesh.add(base);mesh.bind(new T.Skeleton(bones));
 return mesh;
}

Object.assign(P,{fur:0x898bb4,fur2:0xaeaecd,slate:0x474a75,crown:0x33365f,cheek:0xe7e2ec,muzzle:0xfff5f1,night:0x202040,robe:0x32305d,lapel:0x434779,leather:0x292449,leather2:0x645489,bone:0x8fe7df,shade:0x52baa9,gold:0xffcd68,bronze:0xb5773a});
const recolor={0x302f49:0x9c9ec5,0x2b2a45:0x999bc4,0x302e49:0x575579,0x2c2a46:0x565473,0x713148:0xb56c82,0x8e394f:0xdd9299,0xbe5362:0xf2afab,0xe37224:0x0886ad,0xffc13a:0x07eada,0xffed8c:0xa7ffff,0x37364f:0x494a70,0x383650:0xfffafa,0x35324b:0xfff7ee};
for(const [c,hex] of Object.entries(recolor))palette.set(+c,new T.Color(hex));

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
 // Swept-back temple and cheek tufts, visible from 3/4 rear as well.
 for(const [y,l,z] of [[.02,.736,-.163],[-.108,.772,-.076],[-.208,.669,-.134]]){
  tuft(head,y>0?P.fur2:P.cheek,[s*.425,y+.108,z+.315],[s*.49,y-.117,z+.27],[s*.47,y-.032,z-.129],[s*l,y+(y>0?.064:-.029),z-.025]);
 }
 tuft(head,P.cheek,[s*.312,-.284,-.22],[s*.431,-.115,-.26],[s*.24,-.123,-.396],[s*.537,-.232,-.42]);
 const eye=(c,p,l)=>marking(s,c,p,l+.009);
 // Angular teal almond, dark kohl edge and a tapered cat pupil.
 eye(0x0d0a1c,[[.049,-.078],[.118,-.183],[.272,-.197],[.397,-.151],[.472,-.051],[.526,.122],[.374,.08],[.17,.024]],.012);
 eye(0xe37224,[[.087,-.092],[.17,-.165],[.31,-.164],[.406,-.088],[.472,.067],[.264,.027]],.022);
 eye(0xffc13a,[[.107,-.101],[.186,-.154],[.293,-.155],[.389,-.09],[.45,.032],[.3,.019]],.031);
 eye(0xffed8c,[[.127,-.108],[.214,-.146],[.3,-.136],[.377,-.071],[.417,.007],[.286,-.034]],.039);
 eye(P.ink,[[.211,-.045],[.234,-.148],[.262,-.048],[.259,-.018],[.22,-.036]],.047);
 eye(0xfffce9,[[.277,-.033],[.307,-.059],[.328,-.032],[.304,-.014]],.052);
 eye(0x37364f,[[.108,.028],[.337,.085],[.473,.128],[.337,.149],[.202,.088]],.011);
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

function fitPaw(h,s){
 if(s<0){
  ball(h,P.night,[.077,-.015,-.019],[.102,.129,.096],10,6);
  ball(h,P.muzzle,[.028,-.009,-.068],[.104,.117,.063],10,6);
  for(let k=-1;k<=1;k++){
   const y=.063*k-.005,x=.003*k;
   ball(h,P.cheek,[x-.055,y,-.051],[.059,.039,.061],9,5);
   ball(h,P.muzzle,[x-.074,y,.019],[.046,.037,.059],9,5);
   ball(h,P.cheek,[x-.034,y,.069],[.042,.033,.031],8,4);
  }
  ball(h,P.cheek,[.056,.048,.073],[.056,.062,.057],10,5);
  line(h,P.cheek,[.069,.071,.07],[-.027,.087,.066],.046,.042);
  ball(h,P.slate,[-.034,.085,.073],[.039,.03,.03],8,4);
 }else{
  ball(h,P.muzzle,[0,.034,0],[.097,.122,.1],9,6);
  for(let k=-1;k<=1;k++){
   ball(h,P.cheek,[.015,-.043,.061*k],[.076,.081,.043],8,5);
   ball(h,P.muzzle,[-.033,-.076,.06*k],[.06,.048,.04],8,5);
  }
  ball(h,P.cheek,[-.062,.008,.066],[.052,.076,.059],9,5);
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

for(const {leg,shin,foot,arm,low,hand,s} of limbs){
 loft(leg,P.night,[[-.473,.096,.099],[-.368,.128,.134],[-.224,.159,.165],[-.124,.163,.157],[.035,.124,.123]],10);
 loft(leg,P.lapel,[[-.373,.135,.143],[-.315,.143,.151]],10);
 loft(leg,P.bone,[[-.369,.138,.144],[-.343,.143,.15]],10);
 ball(shin,P.robe,[0,0,0],[.124,.127,.133]);
 loft(shin,P.leather,[[-.452,.09,.1],[-.391,.106,.114],[-.172,.123,.133],[-.123,.103,.12]]);
 loft(shin,P.robe,[[-.386,.109,.112],[-.206,.147,.148],[-.089,.126,.132]]);
 loft(shin,P.bronze,[[-.224,.149,.148],[-.189,.151,.154],[-.16,.14,.145]]);
 loft(shin,P.bone,[[-.183,.143,.15],[-.117,.139,.14]]);
 loft(shin,P.gold,[[-.121,.14,.143],[-.105,.14,.141]]);
 loft(shin,P.ink,[[-.409,.119,.124],[-.368,.122,.125]]);
 ball(shin,P.lapel,[0,-.019,.101],[.101,.115,.047],8,4);
 gem(shin,P.gold,[0,-.028,.151],.035,.046,.005);
 loft(foot,P.ink,[[-.156,.127,.199,0,.064],[-.135,.149,.227,0,.069],[-.089,.15,.23,0,.066]],12);
 loft(foot,P.cheek,[[-.093,.151,.223,0,.066],[-.041,.149,.217,0,.071],[.037,.119,.141,0,.013],[.126,.113,.118]],12);
 loft(foot,P.gold,[[.07,.125,.147,0,.008],[.182,.141,.147]],12);
 for(let n=-1;n<=1;n++)ball(foot,P.muzzle,[n*.074,-.055,.223-Math.abs(n)*.013],[.056,.046,.072],8,4);
 ball(arm,P.robe,[0,-.079,0],[.16,.184,.16]);
 loft(arm,P.night,[[-.399,.105,.108],[-.199,.123,.123],[-.056,.139,.132]]);
 loft(arm,P.lapel,[[-.2,.16,.168],[-.146,.163,.174],[-.022,.148,.165],[.044,.11,.123]],10);
 loft(arm,P.bronze,[[-.208,.161,.171],[-.185,.167,.178]],10);
 loft(arm,P.gold,[[-.195,.165,.182],[-.18,.167,.18]],10);

 ball(low,P.fur,[0,.001,0],[.109,.121,.108]);
 loft(low,P.leather,[[-.38,.086,.093],[-.258,.116,.119],[-.124,.124,.123],[-.063,.097,.11]]);
 loft(low,P.robe,[[-.296,.12,.124],[-.142,.137,.14],[-.074,.119,.124]],10);
 loft(low,P.gold,[[-.33,.119,.125],[-.287,.125,.13]]);
 loft(low,P.brass,[[-.334,.122,.128],[-.318,.125,.13]]);
 loft(low,P.shade,[[-.138,.139,.143],[-.108,.134,.136]],10);
 loft(low,P.bone,[[-.091,.129,.134],[-.047,.119,.121]],10);

 fitPaw(hand,s);}
const moon=0x64f4ee, jade=0x43bcba;
for(const {ear,s} of limbs){
 tuft(ear,P.crown,[s*.138,.472,-.08],[s*.27,.523,-.13],[s*.19,.458,.01],[s*.367,.826,-.175]);
 tuft(ear,P.cheek,[s*.03,.042,.17],[s*.14,.12,.15],[s*.25,.078,.05],[s*.185,.257,.127]);
 tuft(head,P.cheek,[s*.137,-.288,.39],[s*.455,-.134,.336],[s*.371,-.369,.204],[s*.701,-.321,.166]);
 marking(s,P.slate,[[.122,.34],[.21,.315],[.184,.179]],.012);
 marking(s,P.cheek,[[.005,-.228],[.185,-.175],[.309,-.183],[.481,-.148],[.371,-.296],[.152,-.373],[.005,-.341]],.015);
}
loft(hip,P.night,[[-.19,.265,.2],[-.06,.323,.233],[.153,.232,.167]]);
loft(spine,P.robe,[[-.17,.281,.208],[.13,.256,.19],[.373,.349,.22],[.45,.36,.2],[.566,.216,.136]]);
loft(spine,P.night,[[.43,.29,.22],[.655,.48,.379],[.692,.473,.379]],12);
loft(spine,P.gold,[[.616,.46,.361],[.65,.488,.387]]);
loft(hip,P.leather,[[-.047,.337,.249],[.068,.328,.25]]);
loft(hip,P.gold,[[-.039,.34,.254],[-.012,.34,.254]]);
for(const [b,y,z,k] of [[hip,.035,.27,.106],[spine,.418,.28,.144]]){
 gem(b,P.gold,[0,y,z],k,k*1.26,.032);gem(b,moon,[0,y,z+.033],k*.59,k*.83,.015);
}
function star(b,p,w,h,c,rz=0){
 const pos=(x,y)=>V(p).add(v(x*w,y*h,0).applyAxisAngle(AZ,rz));
 for(let i=0;i<8;i++){
  const pt=k=>pos(cos(k*PI/4)*(k%2?.34:1),sin(k*PI/4)*(k%2?.34:1));
  tri(b,i%2?P.sun:c,V(p).add(v(0,0,-.012)),pt(i),pt(i+1));
 }
}
const panels=[];
for(const s of sides){
 const b=joint('Cape'+(s>0?'L':'R'),spine,[0,.493,-.214]);panels.push(b);
 const panel=(x,y)=>v(s*x,-y,-.06-.33*y);
 const edge=[[.006,0],[.316,.05],[.491,.5],[.772,1.1],[.463,.8],[.308,1.074],[.009,.768]];
 const pts=edge.map(([x,y])=>panel(x,y));
 for(let i=0;i<pts.length;i++){
  const a=pts[i],d=pts[(i+1)%pts.length],m=panel(.286,.463);
  tri(b,i===1?0x47b7ae:i>=5?0x248b97:0x5fd4bf,m,a,d);
  line(b,P.gold,a,d,.015);
 }
 const m=panel(.31,.56);m.z-=.085;
 star(b,m,.187,.238,P.gold,s*.09);
 line(spine,P.gold,[0,.411,.279],[s*.377,.471,.108],.024);
 const trim=[[0,.418,.25],[s*.325,.289,.221],[s*.536,.382,.054],[s*.478,.401,-.231],[s*.24,.412,-.323],[0,.42,-.332]];
 for(let k=0;k<5;k++){
  tri(spine,k<2?0x6bdecb:jade,[s*.145,.581,-.04],trim[k],trim[k+1]);
  line(spine,P.gold,trim[k],trim[k+1],.016);
 }
 const lower=[[s*.047,0,.23],[s*.285,0,.16],[s*.31,0,-.161],[s*.11,0,-.199]];
 const hem=[[s*.175,-.295,.267],[s*.42,-.424,.169],[s*.442,-.378,-.22],[s*.091,-.308,-.306]];
 for(let k=0;k<3;k++){quad(hip,P.robe,lower[k],hem[k],hem[k+1],lower[k+1]);line(hip,P.gold,hem[k],hem[k+1],.014)}
}
const radii=[.084,.09,.1,.105,.115,.12,.123,.129,.134,.137,.115,.018];
tailBones.push(...chain(hip,'Tail',tailPts,radii,radii,i=>i>=10?P.cheek:i%4<2?P.fur:P.slate,'tail'));
function orbit(b,y,r,a,w,n){
 const p=i=>v(r*cos(i*tau/n),0,r*sin(i*tau/n)).applyAxisAngle(AZ,a).add(v(0,y,0));
 for(let i=0;i<n;i++)line(b,i%n<n/2?P.gold:P.bronze,p(i),p(i+1),w,w,5);
}
const halo=joint('Halo',head,[0,.476,0]),spin=joint('Orbit',halo,[0,0,0]);
orbit(halo,0,.906,0,.018,52);
for(const s of sides){
 const p=joint('Polaris'+s,spin,[s*.905,0,0]);
 ball(p,P.gold,[0,0,0],[.066,.136,.062],4,2);
 ball(p,P.sun,[0,0,0],[.118,.043,.053],4,2);
 ball(spin,P.sun,[0,0,s*.906],[.041,.041,.041],7,4)
}
loft(wand,P.night,[[-.287,.039,.039],[.312,.045,.045]],10);
for(const [y,w] of [[-.253,.07],[-.171,.052],[.158,.061],[.301,.079],[.371,.096]])loft(wand,P.gold,[[y-.03,w*.85,w*.85],[y,w,w],[y+.032,w,w]]);
const focus=joint('Wand_Gem',wand,[0,.579,0]);
loft(focus,moon,[[-.222,.002,.002],[0,.157,.157],[.218,.002,.002]],6,0,(r,i)=>[0x048aa9,0x09cdd7,0x68ffff,0xd5ffff][(i%3)+r]);
orbit(focus,0,.247,.91,.021,22);orbit(focus,0,.23,-.65,.014,22);
ball(focus,P.sun,[.152,.192,0],[.043,.043,.043],6,4);


// Rest-space garment and bone tailoring. Never apply a running Transform
// scale: paw IK, the wand socket and the orbit retain orthonormal frames.
const sizes = new Map();
function fit(joint, x, y, z=x) { sizes.set(joint, v(x,y,z)); }
// A little taller than the swordsman. Mid-stance must leave enough knee
// flexion to keep the toe planted, even at a full diagonal stick tilt.
const restHip = 1.191;
hip.position.y = restHip;
head.position.y = .963;
fit(head,.795,.8,.8);
fit(hip,.79,1,.812);
fit(spine,.826,1,.856);
const [oldThigh,oldShin,upper,forearm]=lengths;
lengths.splice(0,4,.562,.551,.384,.39);
for(const {s,ear,leg,shin,foot,arm,low,hand} of limbs){
 ear.position.multiply(sizes.get(head));
 fit(ear,.8,.8,.8);
 leg.position.x=s*.138;
 arm.position.set(s*.277,.431,0);
 fit(leg,.866,lengths[0]/oldThigh,.883);
 fit(shin,.805,lengths[1]/oldShin,.802);
 fit(foot,.782,.813,.79);
 fit(arm,.78,lengths[2]/upper,.79);
 fit(low,.78,lengths[3]/forearm,.79);
 fit(hand,.93,.945,.93);
 shin.position.y=-lengths[0];foot.position.y=-lengths[1];
 low.position.y=-lengths[2];hand.position.y=-lengths[3];
}
fit(halo,.858,.858);
halo.position.y=.33;
for(const s of sides)j['Polaris'+s].position.x*=.858;
fit(spin,.858,.858);
for(const cape of panels) {
 cape.position.z=-.139;
 fit(cape,.968,1.04,1.04);
}
for(const face of parts){
 const size=sizes.get(face.b);
 if(!size)continue;
 for(const point of face.points) point.multiply(size);
 face.normal.divide(size).normalize();
}

const mesh=bake();
const worldQ=node=>node.getWorldQuaternion(q());
function absQ(node,rot){node.quaternion.copy(worldQ(node.parent).invert().multiply(rot))}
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
const runSpeed=4.1,runStride=durations.run*runSpeed;
const smooth=u=>{const x=clamp(u);return x*x*(3-2*x)};
function stepAt(u){
 const stance=.558,travel=(1-stance)*stride;
 const reach=.398;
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
 const height=sole(pitch)+clearance;
 z+=pivotZ(pitch);
 return {height,z,pitch};
}
// A near-silent, toe-led travelling step. Keep the foot near the ground,
// with a short suspension instead of the swordsman's forceful heel kick.
const toeOff=.348,reach=.333,roll=.564,plant=.114;
const pivot=p=>(p<0?-.135:.263)*.79;
const sole=p=>Math.max(.157*.813*cos(p)+pivot(p)*sin(p),.136*.813*cos(p)+.296*.79*sin(p));
const pivotZ=p=>pivot(p)*(1-cos(p))+.156*.813*sin(p);
// phase, ankle z, sole clearance, pitch, dz, dclearance, dpitch
const runningSwing=[
 [toeOff,reach-runStride*toeOff+pivotZ(roll),0,roll,-runStride,0,0],
 [.433,-.562,.047,.836,-.88,.96,2.55],
 [.533,-.552,.136,.927,1.30,.55,-1.23],
 [.630,-.313,.157,.710,3.59,-.17,-3.07],
 [.722,.042,.125,.402,3.89,-.39,-3.37],
 [.822,.359,.101,.139,2.35,-.26,-1.3],
 [.890,.472,.079,.065,0,-.79,0],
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


return {mesh,j,bones,restHip,hip,spine,head,panels,tailBones,halo,spin,focus,limbs,lengths,absQ,two,stepAt,runAt,sole,smooth};
};
