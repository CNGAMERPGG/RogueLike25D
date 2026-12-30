function swordCat(T){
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
const sword=joint('Moon_Blade',j.Hand_R,[0,0,0]),sheath=joint('Scabbard',hip,[.365,.072,.08]);
const tailBones=[],streamers=[];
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
function buckle(b,x,y,z,r){
 line(b,P.ink,[x,y,z-.03],[x,y,z],r*1.14,r*1.14,8);
 line(b,P.bronze,[x,y,z-.01],[x,y,z+.014],r,r,8);
 line(b,P.gold,[x,y,z+.014],[x,y,z+.027],r,r*.84,8);
 line(b,P.brass,[x,y,z+.028],[x,y,z+.032],r*.60,r*.54,8);
 gem(b,P.sun,[x,y,z+.033],r*.27,r*.46,r*.06);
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
 const mesh=new T.SkinnedMesh(geo,mat);mesh.name='Soot';mesh.frustumCulled=false;
 mesh.add(base);mesh.bind(new T.Skeleton(bones));
 return mesh;
}
