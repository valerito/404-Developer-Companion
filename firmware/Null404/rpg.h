#pragma once
#include <stdint.h>

namespace Guild {
constexpr int Levels[]={1,5,15,30,50,75,99};
const char *const Titles[]={"Becario","Junior","Senior","Arquitecto","Maestro","Leyenda","Gato mitico"};
constexpr int Goals[3][3]={{3,10,30},{1,5,20},{1,10,50}};
const char *const Badges[3][3]={
  {"Barista","Doble carga","Cafe infinito"},
  {"Sin distracciones","Modo monje","Maestro zen"},
  {"Primera rama","Revisor","Guardian de main"}
};
enum Source {Coding,Commit,Focus,Coffee};
inline int level(int xp){return xp>=1960?99:1+xp/20;}
inline int rank(int lvl){int n=0;while(n<6 && Levels[n+1]<=lvl)n++;return n;}
inline int tier(int track,int count){
  int n=0;while(n<3 && count>=Goals[track][n])n++;return n;
}
inline int medals(int cups,int focus,int commits){
  return tier(0,cups)+tier(1,focus)+tier(2,commits);
}
inline int target(int track,int count){
  int t=tier(track,count);return t==3?0:Goals[track][t];
}
struct Award {
  int before,after,bonus,track,badge;
  Source source;
  bool demo;
  bool promoted()const{return level(after)>level(before);}
  uint32_t duration()const{return promoted()?6600:badge>=0?4800:3300;}
};
inline Award makeAward(int xp,Source source,int from=0,int to=0){
  int track=source==Coffee?0:source==Focus?1:source==Commit?2:-1;
  int base=source==Coffee?0:source==Commit?5:source==Focus?10:1;
  int bonus=0,badge=-1;
  if(track>=0 && to>from){
    bonus=5*(tier(track,to)-tier(track,from));
    if(bonus)badge=tier(track,to)-1;
  }
  int after=xp+base+bonus;
  if(after>9999)after=9999;
  return {xp,after,after-xp>base?after-xp-base:0,track,badge,source,false};
}

// Time is charged only while the notice is actually visible.
struct Feed {
  Award queue[8]={};
  int count=0;
  uint32_t elapsed=0,stamp=0;
  bool running=false;
  void add(Award a){
    if(a.after==a.before && a.badge<0)return;
    if(count==8){
      int drop=1;
      while(drop<8 && (queue[drop].promoted() || queue[drop].badge>=0))drop++;
      if(drop==8)return;
      for(int i=drop;i<7;i++)queue[i]=queue[i+1];
      count--;
    }
    queue[count++]=a;
  }
  void preview(){
    for(int i=0;i<count;i++)if(queue[i].demo)return;
    Award a=makeAward(75,Commit,3,4);a.demo=true;add(a);
  }
  const Award *tick(uint32_t t,bool blocked){
    if(!count || blocked){running=false;return nullptr;}
    if(running)elapsed+=t-stamp;
    stamp=t;running=true;
    if(elapsed>=queue[0].duration()){
      for(int i=1;i<count;i++)queue[i-1]=queue[i];
      count--;elapsed=0;
      if(!count){running=false;return nullptr;}
    }
    return queue;
  }
};
}
