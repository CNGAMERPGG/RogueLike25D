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
const height=world(j.Ear_R).y+.826*.746;
assert(skullWidth/height<.345 && skullWidth/height>.31,'head proportion');
console.log('Body height, cheek width, ratio:',height,skullWidth,skullWidth/height);
int(Object.keys(clips).length);
for(const clip of Object.values(clips)){
 const {id,duration,cuts}=clip;
 assert(cuts.every(c=>c.a<=c.hit&&c.hit<=c.b&&c.b<=clip.join&&clip.join<duration));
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
  const elbows=cat.limbs.map(({low})=>low.quaternion.clone());
  if(previousElbows) elbows.forEach((rotation,index)=>{
   assert(rotation.angleTo(previousElbows[index])<1.05,id+' elbow pole at frame '+k);
  });
  previousElbows=elbows;
 }
 console.log(id,'sole, staff clearance, wrist step (rad)',...[minFloor,minClearance,maxChange].map(n=>n.toFixed(4)));
 assert(minFloor>-.021 && minClearance>.56 && maxChange<.62,id+' pose constraint');
}
const file=path.join(__dirname,'../../../Assets/Resources/Dojo3D/Astral/model.bytes');
fs.writeFileSync(file,out.subarray(0,cursor));
console.log(bones.length,'joints',Object.keys(clips).length,'clips',cursor,'bytes');
