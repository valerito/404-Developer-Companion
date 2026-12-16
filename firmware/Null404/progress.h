#pragma once
#include <stdint.h>
#include <string.h>

// The first 64 KiB of the otherwise unused data partition are reserved for Null.
// Records are appended, verified by readback and rotated one sector at a time.
// The previous good record is never in the sector we erase.
struct SaveRecord {
  uint32_t magic=0x34304c4e, version=1, seq=0, xp=0, cups=0, focus=0;
  uint32_t light=35, slot=0, pending=0, commits=0, lastTotal=0xffffffff;
  uint32_t spare[4]={}, crc=0;
};
static_assert(sizeof(SaveRecord)==64,"Save format");
inline uint32_t nullCrc(const void *src,size_t len,uint32_t crc=0){
  const uint8_t *p=(const uint8_t*)src;
  while(len--){
    crc^=*p++;
    for(int j=0;j<8;j++)crc=(crc>>1)^((crc&1)?0xedb88320u:0);
  }
  return crc;
}
inline uint32_t saveCrc(const SaveRecord &s){return ~nullCrc(&s,sizeof(s)-4,0xffffffff);}
inline bool validSave(const SaveRecord &s){
  return s.magic==SaveRecord().magic && s.version==1 && s.xp<=9999 && s.cups<=9999 &&
    s.light>=5 && s.light<=50 && s.slot<=1 && s.pending<=1 && s.crc==saveCrc(s);
}
inline bool blankSave(const SaveRecord &s){
  const uint8_t *p=(const uint8_t*)&s;
  for(size_t i=0;i<sizeof(s);i++)if(p[i]!=255)return false;
  return true;
}
template<class Flash> struct ProgressLog {
  enum {Sector=4096,Count=16,Slots=Sector*Count/sizeof(SaveRecord),PerSector=Sector/sizeof(SaveRecord)};
  Flash flash;
  SaveRecord saved;
  int latest=-1;
  bool ready=false;
  bool open(){
    ready=false;latest=-1;bool used=false;
    for(int i=0;i<Slots;i++){
      SaveRecord r;
      if(!flash.read(i*sizeof(r),&r,sizeof(r)))return false;
      if(blankSave(r))continue;
      used=true;
      if(r.magic==SaveRecord().magic && r.version!=1 && r.crc==saveCrc(r))return false;
      if(validSave(r) && (latest<0 || (int32_t)(r.seq-saved.seq)>0)){saved=r;latest=i;}
    }
    // Never format an existing filesystem or initialize on unreadable data.
    if(latest<0 && (used || !flash.unusedTail(Sector*Count)))return false;
    ready=true;return true;
  }
  bool store(SaveRecord next){
    if(!ready)return false;
    next.seq=latest<0?1:saved.seq+1;
    next.crc=saveCrc(next);
    if(!validSave(next))return false;
    int pos=(latest+1)%Slots;
    SaveRecord check;
    for(int n=0;n<PerSector+1;n++,pos=(pos+1)%Slots){
      if(!flash.read(pos*sizeof(next),&check,sizeof(check)))return false;
      if(blankSave(check))break;
      if(pos%PerSector==0){
        if(latest<0 || pos/PerSector==latest/PerSector || !flash.erase(pos*sizeof(next),Sector))return false;
        break;
      }
    }
    if(!flash.write(pos*sizeof(next),&next,sizeof(next)) ||
       !flash.read(pos*sizeof(next),&check,sizeof(check)) || memcmp(&check,&next,sizeof(next)))return false;
    latest=pos;saved=next;return true;
  }
  bool beginBoot(SaveRecord &s,bool &show){
    if(!ready)return false;
    if(latest<0)return store(s); // Remember first use BEFORE the animation.
    s=saved;show=false;
    if(!s.pending)return true;
    SaveRecord fresh;
    fresh.slot=s.slot; // The card and gallery are not game progress.
    if(!store(fresh))return false;
    s=fresh;show=true;return true;
  }
};
inline bool countCommits(SaveRecord &s,uint32_t total){
  if(s.lastTotal==total)return false;
  bool increase=s.lastTotal!=0xffffffff && total>s.lastTotal;
  if(increase)s.commits+=total-s.lastTotal;
  s.lastTotal=total;
  return increase;
}
