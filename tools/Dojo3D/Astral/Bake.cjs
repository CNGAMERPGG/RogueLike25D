'use strict';
// Run node Astral/Bake.cjs after installing the parent tools/Dojo3D dependencies.
// Three r160 is used offline for IK only. There is no browser or engine dependency.
const fs = require('node:fs');
const path = require('node:path');
const assert = require('node:assert/strict');
const T = require(process.env.ASTRAL_THREE || 'three');
assert.equal(T.REVISION,'160');
const cat = require('./model.cjs')(T);
const {pose,clips} = require('./motion.cjs')(T,cat);
const {j,bones,mesh} = cat, g=mesh.geometry.attributes, skeleton=mesh.skeleton;
const out=Buffer.alloc(16*1024*1024);
let cursor=0;
function int(n) { out.writeInt32LE(n,cursor); cursor+=4; }
function float(n){ assert(Number.isFinite(n)); out.writeFloatLE(n,cursor); cursor+=4; }
function string(s){ int(Buffer.byteLength(s)); cursor+=out.write(s,cursor); }
function vector(v){float(-v.x);float(v.y);float(v.z)}
const vec=()=>new T.Vector3();
const world=b=>b.getWorldPosition(vec());
const pawVerts=[];
let skullWidth=0;
int(305);
int(bones.length);
// Reflect X for Unity, including bind matrices and triangle winding.
bones.forEach((bone,k)=>{
 string(bone.name);int(bones.indexOf(bone.parent));
 skeleton.boneInverses[k].elements.forEach((n,l)=>float((l%4===0)!==(l<4)?-n:n));
});
assert(g.position.count<65536);
int(g.position.count);
for(let p=0;p<g.position.count;p++){
 const pos=vec().fromBufferAttribute(g.position,p);
 const bone=g.skinIndex.getX(p);
 if(bones[bone]===j.Head)skullWidth=Math.max(skullWidth,2*Math.abs(pos.x));
 if(/^Paw_/.test(bones[bone].name))pawVerts.push([bones[bone],pos.clone().applyMatrix4(skeleton.boneInverses[bone])]);
 vector(pos); vector(vec().fromBufferAttribute(g.normal,p));
 for(let n=0;n<3;n++)float(g.color.array[3*p+n]);
 for(let n=0;n<4;n++){ int(g.skinIndex.array[4*p+n]); float(g.skinWeight.array[4*p+n]); }
}
int(g.position.count);
for(let p=0;p<g.position.count;p+=3){int(p);int(p+2);int(p+1)}
const height=world(j.Ear_R).y+.826*.8;
assert(skullWidth/height<.407 && skullWidth/height>.38,'head proportion');
console.log('Body height, cheek width, ratio:',height,skullWidth,skullWidth/height);
// At game speed the sole under load should not slide, and neither a late
// cycle wrap nor a full-speed stride should make the mage stoop or snap.
function verifyStride(id,speed,contact,reach) {
 const {duration}=clips[id],frames=Math.ceil(duration*60);
 pose(id,0);
 const start=bones.map(b=>[b.position.clone(),b.quaternion.clone()]);
 let drift=0,minY=Infinity,maxY=0,tilt=0;
 for(let i=0;i<=frames;i++){
  const phase=i/frames;
  pose(id,duration*phase);
  tilt=Math.max(tilt,world(j.Head).sub(world(j.Chest)).angleTo(vec().set(0,1,0)));
  maxY=Math.max(maxY,cat.hip.position.y);
  minY=Math.min(minY,cat.hip.position.y);
  for(const {s,foot} of cat.limbs){
   const u=(phase+(s<0?.5:0))%1;
   if(u>contact)continue;
   const {pitch}=id==='run'?cat.runAt(u):cat.stepAt(u);
   const pivot=(pitch<0?-.135:.263)*.79;
   const at=foot.localToWorld(vec().set(0,-.156*.813,pivot));
   drift=Math.max(drift,Math.abs(at.z+speed*duration*u-reach-pivot));
  }
 }
 for(const [i,b] of bones.entries()){
  assert(b.position.distanceTo(start[i][0])<.00001 && b.quaternion.angleTo(start[i][1])<.00001,id+' loop: '+b.name);
 }
 console.log(id,'stride, foot drift, hip bounce, tilt (deg)',speed*duration,drift,maxY-minY,tilt*180/Math.PI);
 assert(drift<.003 && maxY-minY<.082 && tilt<.19,id+' stance');
}
verifyStride('walk',1.95,.558,.398);
verifyStride('run',4.1,.348,.333);
int(Object.keys(clips).length);
for(const clip of Object.values(clips)){
 const {id,duration,cuts}=clip;
 assert(cuts.every(c=>c.a<=c.hit&&c.hit<=c.b&&c.b<=clip.join&&clip.join<duration));
 if(clip.rank>1){
  const base=clips[clip.key];
  assert(base.duration===duration && base.join===clip.join && base.contact===clip.contact);
  pose(base.id,base.contact);
  const baseL=world(j.Hand_L),baseR=world(j.Hand_R);
  pose(id,base.contact);
  assert(baseL.distanceTo(world(j.Hand_L))+baseR.distanceTo(world(j.Hand_R))>.2,id+' distinct gesture');
 }
 const frames=Math.ceil(duration*60)+1;
 string(JSON.stringify(clip)); int(frames);
 let previousElbows;
 let minFloor=Infinity,minClearance=Infinity,maxChange=0,prev=null;
 for(let k=0;k<frames;k++){
  pose(id,duration*k/(frames-1));
  float(0);float(0); // locomotion is applied exactly once by MoonDojo
  for(const {position,quaternion:q,scale} of bones){
   vector(position);float(q.x);float(-q.y);float(-q.z);float(q.w);
   float(scale.x);float(scale.y);float(scale.z);
  }
  for(const [bone,pt] of pawVerts){
   const m=bone.matrixWorld.elements;
   minFloor=Math.min(minFloor,pt.x*m[1]+pt.y*m[5]+pt.z*m[9]+m[13]);
  }
  assert(world(j.Star_Wand).distanceTo(world(j.Hand_R))<.0001);
  const tip=world(j.Wand_Gem);
  assert(tip.distanceTo(j.Star_Wand.localToWorld(vec().set(0,.579,0)))<.0001);
  minClearance=Math.min(minClearance,tip.distanceTo(world(j.Head)));
  const rot=j.Star_Wand.getWorldQuaternion(new T.Quaternion());
  if(prev)maxChange=Math.max(maxChange,prev.angleTo(rot));
  prev=rot;
  const elbows=cat.limbs.flatMap(({arm,low,leg,shin})=>[arm,low,leg,shin].map(b=>b.quaternion.clone()));
  if(previousElbows) elbows.forEach((rotation,index)=>{
   assert(rotation.angleTo(previousElbows[index])<1.05,id+' limb pole at frame '+k);
  });
  previousElbows=elbows;
 }
 console.log(id,'sole, staff clearance, wrist step (rad)',...[minFloor,minClearance,maxChange].map(n=>n.toFixed(4)));
 assert(minFloor>-.021 && minClearance>.56 && maxChange<.62,id+' pose constraint');
}
const file=path.join(__dirname,'../../../Assets/Resources/Dojo3D/Astral/model.bytes');
fs.writeFileSync(file,out.subarray(0,cursor));
console.log(bones.length,'joints',Object.keys(clips).length,'clips',cursor,'bytes');
