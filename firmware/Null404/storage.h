#pragma once
#include <esp_partition.h>
#include "progress.h"

struct BoardFlash {
  const esp_partition_t *part=nullptr;
  const void *mapped=nullptr;
  esp_partition_mmap_handle_t handle=0;
  bool map(const esp_partition_t *p){
    part=p;op='m';
    return p && (result=esp_partition_mmap(p,0,p->size,ESP_PARTITION_MMAP_DATA,&mapped,&handle))==ESP_OK;
  }
  int result=-1;unsigned last=0;char op='-';
  bool read(size_t offset,void *out,size_t len){
    op='r';last=offset;
    if(!mapped || offset+len>part->size)return false;
    memcpy(out,(const uint8_t*)mapped+offset,len);
    return true;
  }
  bool write(size_t offset,const void *src,size_t len){
    op='w';last=offset;return part && (result=esp_partition_write(part,offset,src,len))==ESP_OK;
  }
  bool erase(size_t offset,size_t len){
    op='e';last=offset;return part && (result=esp_partition_erase_range(part,offset,len))==ESP_OK;
  }
  bool unusedTail(size_t offset){
    uint8_t bytes[512];
    while(offset<part->size){
      if(!read(offset,bytes,sizeof(bytes)))return false;
      for(unsigned i=0;i<sizeof(bytes);i++)if(bytes[i]!=255){last+=i;return false;}
      offset+=sizeof(bytes);
    }
    return true;
  }
};
ProgressLog<BoardFlash> journal;
SaveRecord game;
bool saveOK=false;
char bootToken[17];

// Only for migration when the system's NVS cannot open. Recover a previously
// acknowledged welcome from live, CRC-checked NVS entries. Never read tombstones.
bool oldWelcome(){
  auto p=esp_partition_find_first(ESP_PARTITION_TYPE_DATA,ESP_PARTITION_SUBTYPE_DATA_NVS,"nvs");
  BoardFlash legacy;
  if(!legacy.map(p))return false;
  struct Unmap {esp_partition_mmap_handle_t h; ~Unmap(){esp_partition_munmap(h);}} release{legacy.handle};
  uint8_t ns=0,header[64],row[32];
  for(int pass=0;pass<2;pass++){
    for(size_t base=0;base+4096<=p->size;base+=4096){
      if(!legacy.read(base,header,64))return false;
      if(header[0]!=0xfe && header[0]!=0xfc)continue;
      for(int i=0;i<126;i++){
        if(((header[32+i/4]>>(2*(i%4)))&3)!=2)continue;
        if(!legacy.read(base+64+32*i,row,32))return false;
        if(row[0]!=ns || row[1]!=1 || row[2]!=1)continue;
        uint32_t crc=~nullCrc(row+8,24,nullCrc(row,4));
        if(memcmp(&crc,row+4,4))continue;
        if(pass==0 && !memcmp(row+8,"null404",8)){ns=row[24];break;}
        if(pass==1 && !memcmp(row+8,"welcomed",9))return row[24]==1;
      }
      if(!pass && ns)break;
    }
    if(!ns)return false;
  }
  return false;
}
void loadProgress(){
  snprintf(bootToken,sizeof(bootToken),"%08lx%08lx",(unsigned long)esp_random(),(unsigned long)esp_random());
  auto p=esp_partition_find_first(ESP_PARTITION_TYPE_DATA,ESP_PARTITION_SUBTYPE_DATA_SPIFFS,"spiffs");
  bool ok=journal.flash.map(p) && journal.open();
  if(journal.latest<0){
    Preferences old;
    bool opened=old.begin("null404",true);
    bool welcomed=opened && old.getBool("welcomed",false);
    if(!welcomed)welcomed=oldWelcome();
    if(opened){
      game.xp=constrain(old.getInt("xp",0),0,9999);
      game.cups=constrain(old.getInt("cups",0),0,9999);
      game.focus=max(0,(int)old.getInt("focus",0));
      game.light=constrain(old.getInt("light",35),5,50);
      game.slot=old.getBool("slot",false);
      old.end();
    }
    intro=!welcomed && !game.xp && !game.cups && !game.focus;
    if(!intro)game.lastTotal=0;
  }
  saveOK=ok && journal.beginBoot(game,intro);
  if(!saveOK)intro=false;
  experience=game.xp;coffees=game.cups;sessions=game.focus;
  brightness=game.light;commits=game.commits;
}
bool saveProgress(){
  game.xp=experience;game.cups=coffees;game.focus=sessions;game.light=brightness;
  saveOK=journal.store(game);
  return saveOK;
}
// Commands are accepted only on USB, and only for this boot. The idempotent
// set/cancel command cannot apply a reset to a new boot after reconnecting.
void progressStatus(){
  if(!saveOK){
    auto &f=journal.flash;
    Serial.printf("STORE_ERR part=%x op=%c offset=%x err=%d ready=%d latest=%d\n",
      f.part?(unsigned)f.part->address:0,f.op,f.last,f.result,(int)journal.ready,journal.latest);
  }
  Serial.printf("SAVE1 %s %d %d %d %d %d %d %d\n",bootToken,(int)saveOK,(int)game.pending,
    coffees,sessions,experience,commits,(int)intro);
}
void planReset(const char *token,int choice){
  if(strcmp(token,bootToken) || (choice!=0 && choice!=1))return;
  uint32_t old=game.pending;
  game.pending=choice;
  if(!saveProgress())game.pending=old;
  progressStatus();
}
