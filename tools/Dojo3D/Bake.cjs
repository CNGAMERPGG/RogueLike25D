'use strict';
// node Bake.cjs   (CPU only, no browser, build or network)
const assert=require('node:assert/strict'),fs=require('node:fs'),path=require('node:path');
const T=require('three');
const source=['agility','rig','face','costume','locomotion','iai-choreo','weave-ranks','weave-book',
 'weave-ranked-motion','weave-timeline','weave-pose','katana-pairs','katana-draws','katana-jumps','katana-slides'].map(k=>fs.readFileSync(path.join(__dirname,"source",k+'.js'),'utf8')).join('\n');
const {cat,poser,ranks,book,bakeKatanaPairs,bakeKatanaDraws,bakeKatanaJumps,bakeKatanaSlides}=Function('THREE',source+';const cat=swordCat(THREE);return {cat,poser:makeWeavePoser(cat),ranks:weaveRanks,book:weaveBook,bakeKatanaPairs,bakeKatanaDraws,bakeKatanaJumps,bakeKatanaSlides}')(T);

const out=Buffer.alloc(64*1024*1024);let p=0;
function i(n){out.writeInt32LE(n,p);p+=4}
function f(n){assert(Number.isFinite(n));out.writeFloatLE(n,p);p+=4}
function str(s){i(Buffer.byteLength(s));p+=out.write(s,p)}
const sk=cat.mesh.skeleton,b=sk.bones,g=cat.mesh.geometry,a=g.attributes;
i(305);i(b.length);
b.forEach((bone,j)=>{
 str(bone.name);i(b.indexOf(bone.parent));
 sk.boneInverses[j].elements.forEach((x,k)=>f(((k%4===0)!=(k<4))?-x:x));
});
i(a.position.count);
for(let j=0;j<a.position.count;j++){
 for(let att of [a.position,a.normal]){f(-att.getX(j));f(att.getY(j));f(att.getZ(j))}
 for(let k=0;k<3;k++)f(a.color.array[j*a.color.itemSize+k]);
 for(let k=0;k<4;k++){i(a.skinIndex.array[j*4+k]);f(a.skinWeight.array[j*4+k])}
}
let ind=g.index?.array||Array.from({length:a.position.count},(_,j)=>j);i(ind.length);
for(let j=0;j<ind.length;j+=3){i(ind[j]);i(ind[j+2]);i(ind[j+1])}
let count=0,ad=p;i(0);
// Sample a baked source, never the previous fusion. Ground motion and every
// combined motion share exactly the same local joints and weapon attachment.
const ids=new Set(),base=new Map();
function sourceMotion(meta,start,num){
 const stride=2+b.length*10;
 const frames=new Float32Array(num*stride);
 for(let k=0;k<frames.length;k++)frames[k]=out.readFloatLE(start+4*k);
 const temp=new T.Quaternion();
 function sample(t){
  const frame=Math.max(0,Math.min(1,t/meta.duration))*(num-1);
  const whole=Math.min(num-2,Math.floor(frame)), u=frame-whole;
  let k=whole*stride;
  const channel=()=>{const a=frames[k],z=frames[k+stride];k++;return a+(z-a)*u};
  const root=[channel(),channel()];
  for(const bone of b){
   bone.position.set(-channel(),channel(),channel());
   // Quaternion sign can change across a turn. Interpolate along the short arc.
   const q=k;k+=4;
   bone.quaternion.set(frames[q],-frames[q+1],-frames[q+2],frames[q+3]);
   const n=q+stride;
   temp.set(frames[n],-frames[n+1],-frames[n+2],frames[n+3]);
   bone.quaternion.slerp(temp,u).normalize();
   bone.scale.set(channel(),channel(),channel());
  }
  b[0].updateMatrixWorld(true);
  return root;
 }
 return {meta,sample};
}
function checkMobile(meta){
 const {id,key,dominant,rank,motion,cuts,landing}=meta;
 const jump=motion==='jump';
 assert(jump || motion==='dash',id);
 const single=base.get(dominant+rank).meta;
 const code={slash:'H',reverse:'R',rise:'U',cleave:'D',thrust:'P'}[dominant];
 const source=key===dominant?single:base.get(id.slice(1)).meta;
 assert.equal(id,(jump?'J':'F')+(key===dominant?code+rank:source.id));
 assert.equal(key,source.key,id);
 assert.deepEqual(cuts.map(c=>c.damage),single.cuts.map(c=>c.damage),id+' must preserve each cut');
 assert(cuts.at(-1).b<=meta.join+.0001,id+' joins too early');
 if(jump)assert(landing>0 && landing<=meta.join+.0001,id+' lands too late');
}
function save(meta,sample){
 assert(meta.id && !ids.has(meta.id), 'Duplicate motion '+meta.id);
 ids.add(meta.id);
 assert(meta.duration>0 && Number.isFinite(meta.duration),meta.id);
 if(meta.dominant || /^iai(Return|Air|Turn|Dive)/.test(meta.id)){
  assert(meta.cuts.length && meta.join<=meta.duration,meta.id);
  let prev=-1;
  for(const {a,b,hit,damage} of meta.cuts){
   assert(a>=0 && a<=hit && hit<=b && b<=meta.duration && hit<=meta.join &&
     hit>prev && Number.isInteger(damage) && damage>0,meta.id+' strike '+hit);
   prev=hit;
  }
 }
 const num=Math.ceil(meta.duration*60)+1;str(JSON.stringify(meta));i(num);count++;
 const start=p;
 if(meta.motion)checkMobile(meta);
 let last,max=0;
 for(let j=0;j<num;j++){
  const [travel,height]=sample(meta.duration*j/(num-1));last=travel;max=Math.max(max,height);f(travel);f(height);
  for(const o of b){
   const v=o.position,q=o.quaternion,s=o.scale;
   f(-v.x);f(v.y);f(v.z);f(q.x);f(-q.y);f(-q.z);f(q.w);f(s.x);f(s.y);f(s.z);
  }
 }
 if(!meta.motion)base.set(meta.id,sourceMotion(meta,start,num));
 else if(meta.motion==='jump')assert(max>0 && max<1.126,meta.id+' jump height');
 else assert(last>0 && last<2.76,meta.id+' slide distance');
 if(meta.rank===1||meta.rank===6)console.log(meta.id,meta.key,meta.label,meta.duration.toFixed(2),meta.cuts?.length,last.toFixed(2),max.toFixed(2));
}

for(const id of ['idle','run'])save({id,duration:id==='run'?cat.durations.run:3.6,cuts:[]}, t=>{cat.pose(id,t);return [0,0]});
function bake(id,list,r=1,opt={},index=0){
 const plan=poser.set(list,{ranks:list.map((_,j)=>j===index?r:1),...opt}),n=plan.moves[index],s=n.stats||{};
 // Take the airborne kick from the staged jump without baking the previous jump's altitude.
 if(id==='airJump')n.boost=true;
 let key=n.release?(n.key==='reverse'?'iaiWide':'iaiUp'):n.key;
 const cuts=plan.cuts.filter(c=>c.n===n).map(c=>({a:c.a-n.start,b:c.b-n.start,hit:(c.hit??(key==='cleave'?Math.max(c.a,c.b-.060):c.a+(c.b-c.a)*(key==='rise'?.43:.54)))-n.start,damage:c.damage||n.damage||100}));
 const meta={id,key,label:n.name,rank:r,duration:n.duration,join:n.join,seat:n.seat||0,contact:n.contact||0,reach:s.reach||0,radius:s.radius||0,angle:s.angle||0,width:s.width||0,lift:s.lift||0,hang:s.hang||0,cuts};
 if(n.key!=='charge'&&!n.release)n.blend=0;
 save(meta,t=>{const x=plan.at(n.start+t,n);poser.pose(x);return [x.travel-n.origin,x.height]});
}
for(let r=1;r<=6;r++){
 for(const k of ['slash','reverse','rise','cleave','thrust'])bake(k+r,[[k]],r);
 for(const k of ['reverse','rise'])bake((k==='rise'?'iaiUp':'iaiWide')+r,[['charge'],[k]],r,{},1);
}
for(const id of ['jump','dash','guard'])bake(id,[[id]]);
for(const guard of ['miss','perfect'])bake(guard,[['guard']],1,{guard});
bake('charge',[['charge'],['reverse']]);
for(const {id,one,two} of new Set(book.recipes.values()))bake(id,[[one,two],...([one,two].includes('charge')?[['reverse']]:[])]);
bake('dashLink',[['dash'],['dash']],1,{},1);
bake('airJump',[['jump']]);
const baseCount=count;
const context={cat,poser,save,THREE:T};
bakeKatanaPairs(context);
assert.equal(count-baseCount,60);
bakeKatanaDraws(context);
assert.equal(count-baseCount,84);
out.writeInt32LE(count,ad);
// Keep the base model byte-compatible. Only publish after all mobility
// validation passes. A custom output path also redirects the sibling file.
const target=process.argv[2] || path.join(__dirname,'../../Assets/Resources/Dojo3D/Soot.bytes');
const original=Buffer.from(out.subarray(0,p));
p=count=0;
i(306);i(b.length);
for(const bone of b)str(bone.name);
const index=p;i(0);
bakeKatanaJumps({...context,base});
assert.equal(count,90);
bakeKatanaSlides({...context,base});
assert.equal(count,180);
out.writeInt32LE(count,index);
fs.writeFileSync(target,original);
fs.writeFileSync(path.join(path.dirname(target),'SootMobility.bytes'),out.subarray(0,p));
console.log('Model',base.size,original.length,'Mobility',count,p);
