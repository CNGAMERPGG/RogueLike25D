// A charge changes timing and power, the outgoing attack owns the draw tier.
const weaveRanks=(()=>{
 const meta={
  charge:{names:['蓄力收刀','蓄力收刀','蓄力收刀']},
  guard:{names:['格挡','格挡','格挡']},
  thrust:{names:['直刺','五月雨突','御剑飞行'],damage:[105,135,225,265,310,400],distance:[.4,.8,4],last:[65,75,80,85,95]},
  slash:{names:['普通横斩','回身横斩','双重回旋斩'],damage:[100,128,185,218,250,325],arc:['120°','132°','270°','282°','282°','270°＋360°'],distance:[.3,1,1.6],last:[135,190]},
  reverse:{names:['普通逆横斩','双月反斩','乱月连斩'],damage:[100,132,205,241,278,365],arc:['120°','128°','141°＋137°','141°＋137°','141°＋137°','141°＋137°＋147°＋165°'],distance:[.2,.4,.8],last:[70,75,85,135]},
  rise:{names:['普通上挑','破空挑','双重升月'],damage:[95,121,165,190,218,275],distance:[.2,.6,1],last:[110,165],
   lift:[.3,.8,1.5],hang:[.45,.85,1.35],poise:[85,100,135,150,170,205]},
  cleave:{names:['普通下劈','沉锋劈','崩山连劈'],damage:[115,149,220,258,295,440],distance:[.2,.5,.9],last:[220,220],
   poise:[120,155,220,240,300,440]}
 };
 function get(key,count=1){
  const spec=meta[key];if(!spec)return null;
  const rank=Math.min(6,Math.max(1,Math.trunc(Number(count))||1)),tier=rank===6?2:rank>=3?1:0;
  if(key==='charge'||key==='guard'){
   const bonus=key==='charge'?[0,10,20,30,40,60]:[10,15,20,25,30,40];
   return {name:spec.names[tier],tier,rank,damage:0,hits:0,parts:[],arc:'',distance:0,bonus:bonus[rank-1],
    reduction:key==='charge'?(rank-1)*10:0,stagger:key==='guard'?[100,115,130,150,175,200][rank-1]:0};
  }
  const damage=spec.damage[rank-1],first=Math.floor(damage*.46);
  const parts=tier===2?spec.last.slice():key==='thrust'&&tier===1?[[30,35,40,45,75],[35,40,50,55,85],[40,45,55,65,105]][rank-3]:key==='reverse'&&tier===1?[first,damage-first]:[damage];
  return {rank,tier,name:spec.names[tier],damage,parts,hits:parts.length,distance:spec.distance[tier],
   arc:spec.arc?.[rank-1]||(key==='thrust'?'直线':'纵向'),reach:[1,1.06,1.10,1.16,1.16,1.20][rank-1],
   lift:spec.lift?.[tier]||0,hang:spec.hang?.[tier]||0,poise:spec.poise?.[rank-1]||0,
   brake:(key==='thrust'?[.06,.16,.285]:key==='cleave'?[.08,.21,.38]:[.05,.15,.27])[tier],sheath:[.18,.24,.32][tier]};
 }
 function iai(key,rank,chargeRank=1){
  if(key!=='reverse'&&key!=='rise')return null;
  const attack=get(key,rank),charge=get('charge',chargeRank),up=key==='rise',i=attack.tier;
  const name=(up?['破空','断流','天隙']:['一闪','弦月','镜花水月'])[i];
  const base=(up?[210,260,340,396,462,550]:[190,235,310,365,425,500])[attack.rank-1];
  const damage=Math.round(base*(1+charge.bonus/100));
  return {name,rank:attack.rank,tier:i,damage,parts:[damage],hits:1,chargeRank:charge.rank,bonus:charge.bonus,
   distance:(up?[2,3.2,4.5]:[.5,.8,1])[i],arc:up?'直线':[160,270,360][i]+'°',
   angle:up?0:[160,270,360][i],radius:up?0:[1.8,2.5,3.2][i],width:up?[.8,1.2,1.8][i]:0,
   lift:up?[.5,1,1.8][i]:0,hang:up?[.66,.99,1.42][i]:0,
   brake:(up?[.22,.34,.52]:[.18,.30,.48])[i]};
 }
 return {get,iai};
})();
