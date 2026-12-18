 // Pure route-time math. Local operating day in seconds, independent of time zones and playback speed.
// A speed change closes a segment at its elapsed journey time. Preserve prior travel for seeking.
const tripMath=(()=>{
 const day=86400,defaultStart=9*3600,pad=n=>String(n).padStart(2,'0');
 function wall(s){
  const t=Math.max(0,Math.round(s)),d=Math.floor(t/day);
  return (d?'+'+d+' ':'')+pad(Math.floor(t/3600)%24)+':'+pad(Math.floor(t/60)%60)+':'+pad(t%60)
 }
 function parse(s){
  const p=/^(?:\+(\d{1,6})[ T])?([01]?\d|2[0-3]):([0-5]\d)(?::([0-5]\d))?$/.exec(String(s).trim());
  if(!p)throw Error('时刻用 HH:MM 或 HH:MM:SS，次日加前缀 +1 ');
  return +(p[1]||0)*day + +p[2]*3600 + +p[3]*60 + +(p[4]||0)
 }
 function duration(s){
  const n=Math.max(0,Math.round(s)),h=Math.floor(n/3600),m=Math.floor(n%3600/60);
  return (h?h+'时':'')+(m||h?m+'分':'')+(n%60||!n?n%60+'秒':'')
 }
 function valid(x){return Number.isInteger(x)&&x>=0&&x<day*2}
 function build(t,length){
  const start=valid(t.depart)?t.depart:defaultStart;
  let s=0,m=0;
  const segments=[];
  // Only parse on load or edit, never on animation frames.
  if(Array.isArray(t.pace)&&t.pace.length<=1024)for(const p of t.pace){
   if(!Array.isArray(p)||p.length!==2||!Number.isFinite(p[0])||p[0]<=s||!Number.isFinite(p[1])||p[1]<1||p[1]>1200)break;
   const stop=m+(p[0]-s)*p[1]/3.6;
   if(stop>=length)break;
   segments.push({start:s,at:m,speed:p[1],end:p[0]});s=p[0];m=stop
  }
  const seconds=s+(length-m)*3.6/t.speed;
  segments.push({start:s,at:m,speed:t.speed,end:seconds});
  return {t,length,start,seconds,end:start+seconds,segments}
 }
 function segment(q,elapsed){
  const a=q.segments;
  let lo=0,hi=a.length-1;
  while(lo<hi){const j=(lo+hi)>>1;if(a[j].end<=elapsed)lo=j+1;else hi=j}
  return a[lo]
 }
 function distance(q,at){
  if(at<=q.start)return 0;
  if(at>=q.end)return q.length;
  const s=at-q.start,p=segment(q,s);
  return Math.min(q.length,p.at+(s-p.start)*p.speed/3.6)
 }
 function timeFor(q,m){
  for(const p of q.segments)if(m<=p.at+(p.end-p.start)*p.speed/3.6)return q.start+p.start+Math.max(0,m-p.at)*3.6/p.speed;
  return q.end
 }
 function edit(q,at,v){
  const elapsed=at-q.start;
  if(at>=q.end)throw Error('该路线已到达，请先回到起点再调速');
  const cuts=[];
  if(elapsed>0)for(const p of q.segments){
   if(p.start>=elapsed)break;
   const end=Math.min(p.end,elapsed);
   if(cuts.length&&cuts.at(-1)[1]===p.speed)cuts.at(-1)[0]=end;
   else cuts.push([end,p.speed])
  }
  if(cuts.length&&cuts.at(-1)[1]===v)cuts.pop();
  if(cuts.length>1024)throw Error('调速记录已满，请回到起点重新设置');
  if(cuts.length)q.t.pace=cuts;else delete q.t.pace
 }
 return {valid,defaultStart,day,wall,parse,duration,build,distance,segment,timeFor,edit}
})();
