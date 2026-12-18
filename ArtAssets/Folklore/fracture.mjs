// node ArtAssets/Folklore/fracture.mjs — deterministic material maps, no dependencies.
// Glass RG = signed refraction, B = edge glint, A = signed facet shading.
// The small atlas packs worn ink (top 3/4) and the active selection (bottom).
import {writeFileSync} from 'node:fs';
import {deflateSync,crc32} from 'node:zlib';
const output=new URL('../../ShiftInspection/Assets/Resources/',import.meta.url);
const int=n=>{const b=Buffer.alloc(4);b.writeUInt32BE(n);return b};
function chunk(name,payload){
  const data=Buffer.concat([Buffer.from(name),payload]);
  return Buffer.concat([int(payload.length),data,int(crc32(data))]);
}
let seed=317493;
const rand=()=>((seed=(Math.imul(seed,1664525)+1013904223)>>>0)/4294967296);
const range=(a,b)=>a+(b-a)*rand();
const byte=x=>Math.min(255,Math.max(0,Math.round(x)));
const color=(r,g,b,a)=>byte(r)|(byte(g)<<8)|(byte(b)<<16)|(byte(a)<<24);
const shift=([x,y],dx,dy)=>[x+dx,y+dy];
const towards=([x,y],[u,v],t)=>[x+(u-x)*t,y+(v-y)*t];
function canvas(w,h,s){
  const W=w*s,H=h*s,bits=new Uint32Array(W*H);
  function polygon(points,rgba){
    const scaled=points.map(([x,y])=>[x*s-.5,y*s-.5]);
    const ys=scaled.map(p=>p[1]),last=Math.min(H,Math.ceil(Math.max(...ys)));
    for(let y=Math.max(0,Math.ceil(Math.min(...ys)));y<last;y++){
      const cuts=[];
      let [a,b]=scaled.at(-1);
      for(const [c,d] of scaled){
        if((y<b)!=(y<d))cuts.push(Math.ceil(a+(c-a)*(y-b)/(d-b)));
        a=c;b=d;
      }
      cuts.sort((a,b)=>a-b);
      for(let j=0;j<cuts.length;j+=2){
        const lo=Math.max(0,cuts[j]),hi=Math.min(W,cuts[j+1]);
        if(hi>lo)bits.fill(rgba,W*y+lo,W*y+hi);
      }
    }
  }
  function stroke(a,b,width,end,c){
    const theta=Math.atan2(b[1]-a[1],b[0]-a[0]);
    const side=(p,w)=>shift(p,-Math.sin(theta)*w*.5,Math.cos(theta)*w*.5);
    polygon([side(a,width),side(a,-width),side(b,-end),side(b,end)],c);
  }
  function save(name){
    const out=Buffer.alloc(h*(w*4+1));
    let n=0;
    for(let y=0;y<h;y++){
      n++;
      for(let x=0;x<w;x++)for(let ch=0;ch<=24;ch+=8){
        let sum=0;
        for(let v=0;v<s;v++)for(let u=0;u<s;u++)sum+=(bits[(y*s+v)*W+x*s+u]>>>ch)&255;
        out[n++]=Math.round(sum/(s*s));
      }
    }
    writeFileSync(new URL(name+'.png',output),Buffer.concat([Buffer.from('89504e470d0a1a0a','hex'),
      chunk('IHDR',Buffer.concat([int(w),int(h),Buffer.from([8,6,0,0,0])])),
      chunk('IDAT',deflateSync(out,{level:9})),chunk('IEND',Buffer.alloc(0))]));
  }
  return {bits,polygon,stroke,save};
}
const glass=canvas(1920,1080,2);
const facet=(x,y,b=0,a=0)=>color(128+x,128+y,b,128+a);
glass.bits.fill(facet(0,0));
function crack(a,b,w,energy){
  const len=Math.hypot(a[0]-b[0],a[1]-b[1]);
  if(len>24){
    let mid=towards(a,b,range(.31,.69)),j=Math.min(6,len*.044);
    mid=shift(mid,range(-j,j),range(-j,j));
    crack(a,mid,w,energy);crack(mid,b,w*.95,energy);
    if(rand()<.15)crack(mid,shift(towards(mid,b,.38),range(-15,15),range(-15,15)),w*.45,.52);
    return;
  }
  const gleam=range(.38,1)*energy;
  glass.stroke(a,b,3.6*w,2.2*w,facet(0,0,0,-99));
  glass.stroke(a,b,1.8*w,range(.3,1.56)*w,facet(-6,0,245*gleam,-18));
  if(rand()<.33)glass.stroke(shift(a,1.5,1.8),b,w*.62,.1,facet(0,0,175*gleam,0));
}
function impact(x,y,scale,count,outer){
  const center=[x,y],rays=[],lines=[];
  for(let i=0;i<count;i++){
    const angle=2*Math.PI*(i+range(-.35,.35))/count;
    const ray=[center];
    let theta=angle;
    for(const r of [7,16,30,55,95,162,270,440,770,1400,2500]){
      theta=angle+range(-.050,.050);
      let l=r*scale*range(.83,1.17);
      ray.push(shift(center,Math.cos(theta)*l,Math.sin(theta)*l));
    }
    rays.push(ray);
  }
  for(let i=0;i<count;i++){
    const a=rays[i],b=rays[(i+1)%count];
    const tail=i%3==0?outer:Math.floor(range(4,outer+1));
    let material=facet(0,0);
    for(let j=tail;j>=1;j--){
      const strength=Math.min(1,1.13-j*.086);
      if(j<5 || rand()<.32){
        const m=(rand()<.15?115:58)*strength;
        material=facet(range(-m,m),range(-m,m),0,range(-85,62)*strength);
        lines.push([a[j],b[j],range(.44,1.1),strength]);
      }
      glass.polygon([a[j-1],b[j-1],b[j],a[j]],material);
      lines.push([a[j-1],a[j],range(.61,1.47),.45+strength*.66]);
      if(j>1 && rand()<.34){
        const tip=towards(b[j],a[j],range(.28,.96));
        glass.polygon([a[j-1],tip,a[j]],facet(range(-49,49),range(-69,69),0,range(-79,53)));
        lines.push([a[j-1],tip,.82,.9]);
      }
    }
  }
  for(const line of lines)crack(...line);
  for(let i=0;i<460;i++){
    const angle=range(0,Math.PI*2),radius=4+Math.pow(rand(),3)*144*scale;
    const u=Math.cos(angle),v=Math.sin(angle),p=shift(center,radius*u,radius*v);
    const len=range(.6,14),w=range(.4,3);
    glass.polygon([p,shift(p,w*v,-w*u),shift(p,len*u,len*v)],rand()<.45?facet(0,0,0,-127):facet(0,0,range(92,255),6));
  }
}
impact(1620,496,1,23,10);
impact(-15,27,.64,18,8);
impact(427,1115,.76,17,8);
glass.save('StationGlass');

const ink=canvas(960,384,2);
// Original condensed lettering in a 480 x 144 design space.
const paper=color(237,232,211,255),red=color(190,33,22,243),soot=0;
const letters={
  L:[[0,0],[18,0],[18,90],[40,90],[40,106],[0,106]],
  A:[[0,106],[11,0],[39,0],[50,106],[32,106],[30,84],[20,84],[18,106]],
  S:[[0,9],[9,0],[36,0],[45,9],[45,32],[28,32],[28,16],[17,16],[17,41],
     [36,46],[45,55],[45,97],[36,106],[9,106],[0,97],[0,73],[17,73],[17,90],
     [28,90],[28,63],[9,58],[0,49]],
  T:[[0,0],[44,0],[44,16],[31,16],[31,106],[13,106],[13,16],[0,16]],
  H:[[0,0],[18,0],[18,43],[29,43],[29,0],[47,0],[47,106],[29,106],[29,60],[18,60],[18,106],[0,106]],
  I:[[0,0],[18,0],[18,106],[0,106]],
  F:[[0,0],[40,0],[40,16],[18,16],[18,45],[37,45],[37,61],[18,61],[18,106],[0,106]]
};
let left=22;
for(const c of "LAST SHIFT"){
  if(c===" "){left+=17;continue}
  const xy=([x,y])=>[2*(left+x),2*(y+19)];
  ink.polygon(letters[c].map(xy),paper);
  if(c==="A")ink.polygon([[21,69],[24,18],[26,18],[29,69]].map(xy),0);
  left+=Math.max(...letters[c].map(p=>p[0]))+6;
}
// Shear two narrow strips across the wordmark and expose its red underprint.
const stride=1920,original=ink.bits.slice(0,stride*576);
for(let y=0;y<576;y++)for(let x=0;x<stride;x++){
  const i=y*stride+x;
  const d=y/4-(x<878?52+x*.041:107-x*.024);
  const offset=x<878?24:-29;
  if(d>=0 && d<8) ink.bits[i]=(d>.9 && d<7.2)?original[i-offset]:0;
  if(d>-3 && d<12 && !ink.bits[i] && original[i+offset])ink.bits[i]=red;
}
for(let i=0;i<4300;i++){
  const p=[range(0,960),range(0,280)],r=.36+Math.pow(rand(),6)*3.3;
  ink.stroke(p,shift(p,r*range(.5,2.5),-r),r*1.4,r*.35,soot);
}
for(let i=0;i<52;i++){
  const p=[range(0,960),range(0,260)];
  ink.stroke(p,shift(p,range(-25,66),range(-24,2)),range(.4,2.8),0,soot);
}
for(const [x,y,l,h] of [[72,220,163,-104],[271,189,274,-74],[525,226,153,-108],[713,119,170,26]]){
  const p=[x,y],q=[x+l,y+h];
  ink.stroke(p,q,1,6,soot);
  ink.stroke(shift(p,22,-2),shift(q,10,0),2,0,red);
}
for(let i=0;i<98;i++){
  const y=range(307,367),x=range(11,78);
  ink.stroke([x,y],[range(430,661),y-range(5,16)],range(1,13),range(0,6),
    color(range(121,212),range(20,43),19,range(154,236)));
}
ink.polygon([[24,311],[494,304],[440,316],[575,312],[452,356],[12,368]],red);
for(let i=0;i<800;i++){
  const p=[range(6,690),range(299,378)];
  ink.stroke(p,shift(p,range(1,16),range(-2,0)),range(.6,3),.35,rand()<.66?0:red);
}
ink.save('StationInk');
